"""Post the game's exported batches through a throwaway Playtest Lab receiver.

Run from a playtest-lab checkout (check-playtest-contract.sh does this):
  uv run --frozen python -I <game>/core-tests/check-playtest-receiver.py <lab-root> <batches-dir>

Uses a temporary SQLite database, a synthetic is_test round and raised rate limits; never
touches the lab's own database. Checks: paused round answers 503, CORS preflight from the
itch.io iframe origin, 201 with a receipt the game accepts, idempotent 200 retry, and an
adapter summary for every run.
"""

import json
import os
import re
import sys
import tempfile
import uuid
from collections import defaultdict
from datetime import timedelta
from pathlib import Path

lab, batches = Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve()
ORIGIN = "https://html-classic.itch.zone"
database = Path(tempfile.mkdtemp(prefix="awakening-lab-")) / "lab.sqlite3"
os.environ.update(
    DJANGO_SETTINGS_MODULE="config.settings",
    DJANGO_DEBUG="true",
    DATABASE_URL=f"sqlite:///{database}",
    PLAYTESTS_ADAPTER_REGISTRIES="adapters_builtin",
    PLAYTESTS_COLLECTION_ENABLED="true",
    PLAYTESTS_ALLOWED_ORIGINS=ORIGIN,
    # The client spaces sends 5 s apart; this check replays whole runs at once.
    PLAYTESTS_INGESTION_LIMITS=json.dumps(
        {
            "requests_global_per_minute": 100000,
            "requests_per_project_per_minute": 50000,
            "requests_per_run_per_minute": 10000,
            "requests_per_run_burst": 10000,
        }
    ),
)
sys.path.insert(0, str(lab))
os.chdir(lab)

import django  # noqa: E402

django.setup()
from django.core.management import call_command  # noqa: E402
from django.test import Client  # noqa: E402
from django.utils import timezone  # noqa: E402

from apps.playtests.configuration import create_game, set_collection  # noqa: E402
from apps.playtests.models import PlaytestBuild, PlaytestRound, PlaytestRun  # noqa: E402

call_command("migrate", verbosity=0)
# The lab refuses uploads until its retention maintenance has run once.
call_command("playtest_maintenance", "--once", stdout=open(os.devnull, "w"))

# Exported traces reuse deterministic test UUIDs; give each trace (one run) fresh ones.
UUID = re.compile(r"[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}")
traces, maps = defaultdict(list), defaultdict(dict)
for path in sorted(batches.glob("batch-*.json")):
    trace = re.sub(r"-\d+\.json$", "", path.name)
    ids = maps[trace]
    batch = json.loads(UUID.sub(lambda m: ids.setdefault(m.group(0), str(uuid.uuid4())), path.read_text()))
    traces[trace].append((path.name, batch))
if not traces:
    sys.exit(f"No batch-*.json in {batches}")
adapters = {batch["adapter"] for items in traces.values() for _, batch in items}
rulesets = {e["data"]["ruleset"] for items in traces.values() for _, b in items for e in b["events"] if "ruleset" in e.get("data", {})}
if len(adapters) != 1 or len(rulesets) != 1:
    sys.exit(f"Expected one adapter and ruleset, got {sorted(adapters)} / {sorted(rulesets)}")

project = create_game("The Awakening (synthetic receiver check)", studio_name="Synthetic")
build = PlaytestBuild.objects.create(
    project=project, adapter=adapters.pop(), ruleset=rulesets.pop(), label="Synthetic", source_revision="check"
)
round_ = PlaytestRound.objects.create(
    build=build,
    label="Synthetic",
    question="Receiver check",
    browser_origin=ORIGIN,
    require_browser_origin=True,
    closes_at=timezone.now() + timedelta(days=2),
    is_test=True,
)
target = {"collection_id": str(round_.collection_id), "build_id": str(build.pk), "round_id": str(round_.pk)}
client = Client(HTTP_HOST="127.0.0.1", HTTP_ORIGIN=ORIGIN)


def post(batch):
    return client.post("/api/playtests/v1/batches/", json.dumps(batch), content_type="application/json")


failures = []
first = next(iter(traces.values()))[0][1]
paused = post({**first, **target})
if paused.status_code != 503 or paused.json().get("error") != "collection_paused":
    failures.append(f"paused round: {paused.status_code} {paused.content[:200]!r}")
round_ = set_collection(round_, "open")
preflight = client.options(
    "/api/playtests/v1/batches/",
    HTTP_ACCESS_CONTROL_REQUEST_METHOD="POST",
    HTTP_ACCESS_CONTROL_REQUEST_HEADERS="content-type",
)
if preflight.status_code != 204 or preflight.headers.get("Access-Control-Allow-Origin") != ORIGIN:
    failures.append(f"preflight: {preflight.status_code}")

RECEIPT = {"receipt_id", "batch_id", "accepted_events", "accepted_comment", "run_expires_at"}
accepted = 0
for trace, items in traces.items():
    for name, batch in items:  # file order is send order
        batch = {**batch, **target}
        response = post(batch)
        receipt = response.json() if response.status_code == 201 else {}
        if (
            response.status_code != 201
            or set(receipt) != RECEIPT
            or receipt["batch_id"] != batch["batch_id"]
            or not receipt["run_expires_at"].endswith("Z")
            or response.headers.get("Access-Control-Allow-Origin") != ORIGIN
        ):
            failures.append(f"{name}: {response.status_code} {response.content[:200]!r}")
            continue
        retry = post(batch)
        if retry.status_code != 200 or retry.json().get("receipt_id") != receipt["receipt_id"]:
            failures.append(f"{name} retry: {retry.status_code}")
            continue
        accepted += 1

runs = PlaytestRun.objects.filter(round=round_)
unsummarized = [str(run.pk) for run in runs if not run.summary or run.rebuild_failed_at]
if runs.count() != len(traces) or unsummarized:
    failures.append(f"runs: {runs.count()} stored for {len(traces)} traces, {len(unsummarized)} without summary")
print(json.dumps({"adapter": build.adapter, "ruleset": build.ruleset, "runs": len(traces), "accepted_batches": accepted, "failures": failures}))
sys.exit(1 if failures else 0)
