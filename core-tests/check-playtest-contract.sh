#!/usr/bin/env bash
# Export synthetic and golden-through-session batches; validate each against the Playtest Lab
# contract and, for a playtest-lab checkout, post them through a throwaway receiver.
# Pass the gtc-web checkout as $1 to check the contract the live GTC receiver still uses.
set -euo pipefail
playtest_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
playtest_lab="${1:-/mnt/1tb-p/Proyects/GTC-page/playtest-lab}"
playtest_output="${2:-$(mktemp -d /tmp/awakening-playtest-batches.XXXXXX)}"
mkdir -p -- "$playtest_output"
playtest_output="$(cd -- "$playtest_output" && pwd)"
AWAKENING_PLAYTEST_BATCH_OUTPUT="$playtest_output" "${DOTNET:-$HOME/.dotnet/dotnet}" test "$playtest_root/core-tests/Tests" --filter 'FullyQualifiedName~PlaytestContractTests|FullyQualifiedName~PlaytestAlignment5Tests|FullyQualifiedName~PlaytestAlignment6Tests|FullyQualifiedName~PlaytestAlignment7Tests|FullyQualifiedName~PlaytestAlignment8Exports|FullyQualifiedName~GameSessionTests.GameCommandsEmitActualCostsAndPreserveGoldenOutcomes'
cd -- "$playtest_lab"
# Current GTC and standalone Lab both load the Awakening registry.
playtest_registry=()
if [[ -f adapters_builtin/awakening.registry.json ]]; then playtest_registry=(--registry adapters_builtin); fi
for playtest_batch in "$playtest_output"/batch-*.json; do
    PYTHONDONTWRITEBYTECODE=1 uv run --script contracts/playtests/validate.py "${playtest_registry[@]}" --json "$playtest_batch"
done
if PYTHONDONTWRITEBYTECODE=1 uv run --script contracts/playtests/validate.py "${playtest_registry[@]}" --json "$playtest_output/invalid-awakening-1-scatter.json"; then
    echo 'ERROR: awakening-1 accepted scatter/silence' >&2
    exit 1
else
    playtest_result=$?
    if [[ "$playtest_result" -ne 1 ]]; then exit "$playtest_result"; fi
fi
# Only standalone Lab provides the config.settings module used by the receiver check.
# GTC shares the playtests app but selects settings from a package.
if [[ -f config/settings.py ]]; then
    PYTHONDONTWRITEBYTECODE=1 uv run --frozen python -I "$playtest_root/core-tests/check-playtest-receiver.py" "$PWD" "$playtest_output"
fi
printf 'Validated batches and expected rejection in %s\n' "$playtest_output"
