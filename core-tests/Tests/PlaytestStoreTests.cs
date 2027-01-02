using System;
using System.Collections.Generic;
using System.IO;
using Awakening.Core.Json;
using Awakening.Core.Playtest;
using Xunit;
using static Awakening.Core.Tests.PlaytestTestSupport;

namespace Awakening.Core.Tests
{
    public class PlaytestStoreTests
    {
        [Fact]
        public void RealGodotRecordKeepsPendingBatchesAndStartsANewAdapterCapture()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "godot-playtest.json");
            var stored = (Dictionary<string, object>)JsonReader.Parse(File.ReadAllText(path));
            var c = new PlaytestCapture(() => 1800000000);
            c.Configure(Configuration(), stored);
            Assert.False(c.Corrupt); Assert.False(c.Confirmed);
            Assert.Equal(JsonWriter.Write(stored), JsonWriter.Write(c.Snapshot()));
            Assert.NotSame(stored, c.Data);
            string body = (string)Item(stored, "jobs", 0)["body"];
            var state = State(); state.Seed = "godot-stored-fixture"; state.Ruleset = "alignment-3";
            Assert.Equal(stored["signature"], c.Data["signature"]);
            Assert.NotEqual(stored["signature"], PlaytestCapture.Signature(state));
            state.Ruleset = Rules.Balance.Ruleset;
            Assert.True(c.Restore()); c.Resume(state);
            Assert.NotEqual(stored["active"], c.Data["active"]);
            Assert.Equal("awakening-9", O(c.Active(), "context")["adapter"]);
            Assert.Equal("partial", O(c.Active(), "context")["coverage"]);
            Assert.Equal(body, Item(c.Data, "jobs", 0)["body"]);
            Assert.Equal(0, N(O(c.Active(), "clock"), "elapsed_ms"));
        }
        [Theory]
        [InlineData("alignment-10")]
        [InlineData("alignment-11")]
        [InlineData("alignment-12")]
        [InlineData("alignment-13")]
        public void MigratedRunPreservesPreviousQueueAndStartsSeparateCapture(string previous)
        {
            var r = new Rig();
            r.State.Ruleset = previous;
            r.Start();
            var stored = LegacyBatch(r, "awakening-8", previous);
            var body = Item(stored, "jobs", 0)["body"];
            var restored = new PlaytestCapture(() => r.Unix);
            restored.Configure(Configuration(), stored);
            Assert.True(restored.Restore());
            r.State.Ruleset = Rules.Balance.Ruleset;
            r.State.Legacy = true;
            restored.Resume(r.State);
            Assert.NotEqual(stored["active"], restored.Data["active"]);
            Assert.Equal(body, Item(restored.Data, "jobs", 0)["body"]);
            var start = O(Item(restored.Data, "staging", 0), "event");
            Assert.Equal("capture_started", start["type"]);
            Assert.Equal("awakening-9", O(restored.Active(), "context")["adapter"]);
            Assert.Equal("alignment-14", O(start, "data")["ruleset"]);
            Assert.Equal(true, O(start, "data")["legacy"]);
            Assert.Equal(body, restored.NextJob()["body"]);
            Assert.True(PlaytestCapture.ValidStore(restored.Snapshot(r.State)));
        }

        [Fact]
        public void UnsealedV8SnapshotKeepsItsOriginalFieldsAndAdapter()
        {
            var r = new Rig();
            r.Start();
            r.State.Status = "playing";
            r.Capture.EmitEvent("starting_region_selected", M("region", "africa"), r.State);
            r.State.ElapsedMonths = 12;
            r.Capture.EmitEvent("month_snapshot", M("awareness", 10, "influence", 0, "dread", 0, "followers", 100,
                "cells", 1, "funded_sites", 0, "ready_sites", 0, "talents", 0, "unused_slots", 0, "bury_uses", 0,
                "yields", M(), "madness", M("africa", 0), "madness_dread", 0, "quickened_sites", 0), r.State);
            var stored = Saved(r.Capture, r.State);
            O(SavedRun(stored), "context")["adapter"] = "awakening-8";
            var start = O(O(Item(stored, "staging", 0), "event"), "data");
            start.Remove("legacy");
            start["ruleset"] = "alignment-13";
            var restored = new PlaytestCapture(() => r.Unix);
            restored.Configure(Configuration(), stored);
            Assert.True(restored.Restore());
            r.State.Legacy = true;
            restored.Resume(r.State);
            var old = Body(restored.SealBatch());
            Assert.Equal("awakening-8", old["adapter"]);
            var snapshot = Item(old, "events", 3);
            Assert.Equal("month_snapshot", snapshot["type"]);
            Assert.False(O(snapshot, "data").ContainsKey("knowledge"));
            Assert.False(PlaytestCapture.ValidEvent(snapshot));
            Assert.Equal("awakening-9", Body(restored.SealBatch())["adapter"]);
            Assert.True(PlaytestCapture.ValidStore(restored.Data));
        }

        [Fact]
        public void PreviousAdapterQueueRetainsItsDoctrineAndImmutableBody()
        {
            var r = new Rig(); r.Start();
            r.State.Status = "playing";
            r.Capture.EmitEvent("doctrine_selected", M("doctrine", "terror", "spent", M("influence", 50, "dread", 0, "followers", 0)), r.State);
            var saved = LegacyBatch(r, "awakening-3", "alignment-4");
            string original = (string)Item(saved, "jobs", 0)["body"];
            var restored = new PlaytestCapture(() => r.Unix);
            restored.Configure(Configuration(), saved);
            Assert.False(restored.Corrupt);
            restored.Accept(); restored.Resume(r.State);
            Assert.Equal(original, Item(restored.Data, "jobs", 0)["body"]);
            Assert.Equal("awakening-9", O(restored.Active(), "context")["adapter"]);
            Assert.Equal("capture_started", O(Item(restored.Data, "staging", 0), "event")["type"]);
            Assert.True(PlaytestCapture.ValidStore(restored.Snapshot(r.State)));
        }

        [Fact]
        public void V4OfferingQueueRemainsImmutableWhenV5StartsAPartialCapture()
        {
            var rig = new Rig(); rig.State.Ruleset = "alignment-5"; rig.Start();
            rig.State.Status = "playing";
            rig.Capture.EmitEvent("threat_resolved", M("region", "africa", "kind", "occult", "severity", 2, "due_month", 20, "legal_responses", new List<object> { "scatter" }, "response", "offering", "losses", M("followers", 0, "preparation_months", 0, "income_per_month", 0, "cells", 0, "sites", 0)), rig.State);
            var saved = LegacyBatch(rig, "awakening-4", "alignment-5");
            string body = (string)Item(saved, "jobs", 0)["body"];
            var restored = new PlaytestCapture(() => rig.Unix);
            restored.Configure(Configuration(), saved);
            Assert.False(restored.Corrupt);
            rig.State.Ruleset = Rules.Balance.Ruleset;
            Assert.True(restored.Restore()); restored.Resume(rig.State);
            Assert.Equal(body, Item(restored.Data, "jobs", 0)["body"]);
            Assert.Equal("awakening-9", O(restored.Active(), "context")["adapter"]);
            Assert.Equal("capture_started", O(Item(restored.Data, "staging", 0), "event")["type"]);
            Assert.True(PlaytestCapture.ValidStore(restored.Snapshot(rig.State)));
        }

        [Fact]
        public void StoredJobCannotBorrowConsentFromAnotherRound()
        {
            var r = new Rig(); r.Start(); r.Capture.SealBatch();
            var stored = Saved(r.Capture, r.State);
            var options = Configuration();
            options["round_id"] = PlaytestCapture.Identifier();
            O(stored, "choices")[(string)Configuration()["round_id"]] = false;
            Item(stored, "jobs", 0)["round_id"] = options["round_id"];
            r.Capture.Configure(options, stored);
            r.Capture.Accept();
            r.Send();
            Assert.Empty(r.Transport.Sent);
            Assert.True(r.Capture.Corrupt);
            Assert.Same(stored, r.Capture.Snapshot());
        }

        [Fact]
        public void StoreValidationRejectsMalformedRecordsWithoutThrowingOrReplacingRawData()
        {
            var r = new Rig(); r.Start(); r.Capture.SealBatch();
            // Each case corrupts a different persisted boundary. Payload validation belongs to GTC.
            var mutations = new Action<Dictionary<string, object>>[]
            {
                s => s["version"] = 2,
                s => s["choices"] = new List<object>(),
                s => O(s, "choices")[(string)Configuration()["round_id"]] = 1,
                s => O(s, "testers")[(string)Configuration()["round_id"]] = "not-an-id",
                s => s["receipt"] = null,
                s => s["jobs"] = "broken",
                s => s["staging"] = false,
                s => s["active"] = "missing",
                s => s["signature"] = 0,
                s => s["losses"] = -1,
                s => SavedRun(s)["sequence"] = 20001,
                s => SavedRun(s)["sessions"] = 0,
                s => SavedRun(s)["sessions"] = 65,
                s => SavedRun(s)["comments"] = 11,
                s => SavedRun(s)["closed"] = 1,
                s => SavedRun(s)["stopped"] = null,
                s => SavedRun(s)["rejected"] = 1,
                s => SavedRun(s)["seen"] = "broken",
                s => SavedRun(s)["last_event"] = false,
                s => SavedRun(s)["last_session_id"] = 0,
                s => SavedRun(s)["session_id"] = "invalid",
                s => SavedRun(s)["endpoint"] = "http://example.invalid/api/playtests/v1/batches/",
                s => O(SavedRun(s), "context")["run_id"] = PlaytestCapture.Identifier(),
                s => O(SavedRun(s), "context")["schema_version"] = "2.0",
                s => O(SavedRun(s), "context")["adapter"] = "awakening-99",
                s => O(SavedRun(s), "context")["participation_version"] = "other",
                s => O(SavedRun(s), "context")["coverage"] = "unknown",
                s => O(SavedRun(s), "context")["tester_id"] = false,
                s => O(s, "testers")[(string)Configuration()["round_id"]] = PlaytestCapture.Identifier(),
                s => O(SavedRun(s), "clock")["elapsed_ms"] = 1,
                s => O(SavedRun(s), "clock")["background_ms"] = -1,
                s => O(SavedRun(s), "clock")["planning_ms"] = 0.5,
                s => O(SavedRun(s), "clock")["elapsed_ms"] = 604800001,
                s => SavedRun(s)["closed"] = true, // session_started is not terminal
                s => Item(s, "jobs", 0)["id"] = PlaytestCapture.Identifier(),
                s => Item(s, "jobs", 0)["round_id"] = "invalid",
                s => Item(s, "jobs", 0)["endpoint"] = "https://other.invalid/api/playtests/v1/batches/",
                s => A(s, "jobs").Add(Item(s, "jobs", 0)),
                s => Item(s, "jobs", 0)["run_id"] = "missing",
                s => Item(s, "jobs", 0)["body"] = "{",
                s => Item(s, "jobs", 0)["queued_at"] = double.PositiveInfinity,
                s => Item(s, "jobs", 0)["attempts"] = 1.5,
                s => Item(s, "jobs", 0)["next_retry"] = -1,
                s => Item(s, "jobs", 0)["blocked"] = "yes",
                s => ModifyBody(s, b => b["events"] = new List<object>()),
                s => ModifyBody(s, b => b["run_id"] = PlaytestCapture.Identifier()),
                s => ModifyBody(s, b => b["round_id"] = PlaytestCapture.Identifier()),
                s => ModifyBody(s, b => b["collection_id"] = PlaytestCapture.Identifier()),
                s => ModifyBody(s, b => b["tester_id"] = PlaytestCapture.Identifier()),
                s => ModifyBody(s, b => b["build_id"] = PlaytestCapture.Identifier()),
                s => ModifyBody(s, b => b["participation_version"] = "other"),
                s => ModifyBody(s, b => b["padding"] = new string('界', 22000)),
                s => ModifyBody(s, b => b["session_id"] = null),
                s => ModifyBody(s, b => Item(b, "events", 0)["sequence"] = 0),
                s => ModifyBody(s, b => Item(b, "events", 0)["game_month"] = 225),
                s => ModifyBody(s, b => Item(b, "events", 0)["phase"] = "won"),
                s => ModifyBody(s, b => Item(b, "events", 0)["type"] = "made_up"),
                s => ModifyBody(s, b => Item(b, "events", 0)["data"] = new List<object>()),
                s => ModifyBody(s, b => O(Item(b, "events", 0), "clock")["elapsed_ms"] = 1),
                s => A(s, "staging").Add(M("run_id", s["active"], "session_id", PlaytestCapture.Identifier(), "event", O(SavedRun(s), "last_event"), "created_at", -1)),
                s => A(s, "staging").Add(M("run_id", "missing")),
                s => A(s, "staging").Add(true),
            };
            foreach (var mutate in mutations)
            {
                var saved = Saved(r.Capture, r.State); mutate(saved);
                var c = new PlaytestCapture(); c.Configure(Configuration(), saved);
                Assert.True(c.Corrupt); Assert.Same(saved, c.Snapshot()); Assert.False(c.Accept());
            }
        }
        [Fact]
        public void StoredLegacyAdapterAndUnknownFieldsArePreserved()
        {
            var r = new Rig(); r.Start(); r.Capture.SealBatch(); var saved = Saved(r.Capture, r.State);
            O(SavedRun(saved), "context")["adapter"] = "awakening-1";
            ModifyBody(saved, b => b["adapter"] = "awakening-1");
            saved["future_metadata"] = M("keep", true);
            var c = new PlaytestCapture(); c.Configure(Configuration(), saved);
            Assert.False(c.Corrupt); Assert.Equal(JsonWriter.Write(saved), JsonWriter.Write(c.Snapshot()));
        }
        [Fact]
        public void DeclinedRoundsAlsoCountTowardsTheSavedChoiceLimit()
        {
            var saved = PlaytestCapture.Fresh();
            for (int i = 0; i < 64; i++) O(saved, "choices")[PlaytestCapture.Identifier()] = false;
            var c = new PlaytestCapture();
            c.Configure(Configuration(), saved);
            c.Decline();
            Assert.True(PlaytestCapture.ValidStore(c.Snapshot()));
            Assert.False(c.Accept());
            Assert.Contains("round limit", c.Warning);
            Assert.Empty(O(c.Data, "testers"));
            Assert.True(PlaytestCapture.ValidStore(c.Snapshot()));
        }
        [Fact]
        public void RoundAndRunLimitsRemainBounded()
        {
            var r = new Rig();
            for (int i = 0; i < 64; i++) r.Start();
            Assert.Equal(64, O(r.Capture.Data, "runs").Count);
            r.Start(); Assert.False(r.Capture.Capturing());
            Assert.True(PlaytestCapture.ValidStore(Saved(r.Capture, r.State)));
            var c = new PlaytestCapture(); var stored = PlaytestCapture.Fresh();
            for (int i = 0; i < 64; i++) O(stored, "testers")[PlaytestCapture.Identifier()] = PlaytestCapture.Identifier();
            c.Configure(Configuration(), stored); Assert.False(c.Accept()); Assert.Contains("round limit", c.Warning);
        }
        [Fact]
        public void ReceiptFieldsMustAllValidateBeforeRemoval()
        {
            var r = new Rig(); r.Start(); var job = r.Capture.SealBatch();
            foreach (var pair in new[] { M("batch_id", PlaytestCapture.Identifier()), M("receipt_id", "bad"), M("accepted_comment", 0), M("accepted_events", 3), M("accepted_events", -1), M("accepted_events", 0.5), M("run_expires_at", "2027-04-30T12:00:00+00:00"), M("run_expires_at", "badZ"), M("run_expires_at", "1960-01-01T00:00:00Z") })
            {
                var receipt = Receipt(job); foreach (var field in pair) receipt[field.Key] = field.Value;
                Assert.Empty(r.Capture.ConfirmJob(job, receipt)); Assert.Equal(2, r.Capture.PendingEvents());
            }
        }
        [Theory]
        [InlineData("2027-04-30T12:00:00Z")]
        [InlineData("2027-04-30 12:00:00Z")]
        [InlineData("2027-04-30T12:00:00.1Z")]
        [InlineData("2027-04-30Z")]
        public void ReceiptExpiryKeepsGodotAcceptedDateForms(string expiry)
        {
            var r = new Rig(); r.Start(); var job = r.Capture.SealBatch();
            var receipt = Receipt(job); receipt["run_expires_at"] = expiry;
            Assert.NotEmpty(r.Capture.ConfirmJob(job, receipt));
        }
        static void ModifyBody(Dictionary<string, object> s, Action<Dictionary<string, object>> modify)
        {
            var job = Item(s, "jobs", 0); var body = Body(job); modify(body); job["body"] = JsonWriter.Write(body);
        }
    }
}
