using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Awakening.Core.Json;
using Awakening.Core.Playtest;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Awakening.Core.Session;
using Xunit;
using static Awakening.Core.Tests.PlaytestTestSupport;

namespace Awakening.Core.Tests
{
    public class PlaytestContractTests
    {
        static GameSession Session()
        {
            var game = new GameSession(SaveData.DefaultSave(), Configuration(), () => 0, _ => 1);
            game.SetParticipation(true);
            game.Begin("normal", "telemetry-alignment-14");
            game.Place("africa");
            return game;
        }

        static List<Dictionary<string, object>> Events(GameSession game, string kind) =>
            A(game.Lab.Data, "staging").Cast<Dictionary<string, object>>().Select(e => O(e, "event"))
                .Where(e => Equals(e["type"], kind)).ToList();

        [Fact]
        public void CurrentContractRequiresCampaignTypeAndBoundedInvestigationFields()
        {
            var game = Session();
            var start = Assert.Single(Events(game, "run_started"));
            Assert.Equal(false, O(start, "data")["legacy"]);
            O(start, "data").Remove("legacy");
            Assert.False(PlaytestCapture.ValidEvent(start));
            game.SetParticipation(false);
            game.State.Cthulhu().Legacy = true;
            game.SetParticipation(true);
            var partial = Assert.Single(Events(game, "capture_started"));
            Assert.Equal(true, O(partial, "data")["legacy"]);
            Assert.True(PlaytestCapture.ValidEvent(partial));
            O(partial, "data")["ruleset"] = "alignment-13";
            Assert.False(PlaytestCapture.ValidEvent(partial));

            game.Advance(12);
            var snapshot = Assert.Single(Events(game, "month_snapshot"));
            var change = new Dictionary<string, object>(snapshot)
            {
                ["type"] = "investigation_changed",
                ["data"] = M("knowledge", 4, "circles", 3, "containment", 48, "clue", "", "target", "europe", "due", 248, "diverted", false)
            };
            foreach (var entry in new[] { snapshot, change })
            {
                Assert.True(PlaytestCapture.ValidEvent(entry));
                var data = O(entry, "data");
                foreach (var pair in M("knowledge", 5, "circles", 4, "containment", 49, "clue", "moon", "target", null, "due", 249, "diverted", 1))
                {
                    if (!data.Remove(pair.Key, out var original)) continue;
                    Assert.False(PlaytestCapture.ValidEvent(entry));
                    data[pair.Key] = pair.Value;
                    Assert.False(PlaytestCapture.ValidEvent(entry));
                    data[pair.Key] = original;
                }
            }
            change["phase"] = "ended";
            Assert.False(PlaytestCapture.ValidEvent(change));
        }

        [Theory]
        [InlineData("europe")]
        [InlineData("africa")]
        public void RelicTrailRecordsTheOriginalClueAndValesActualDestination(string region)
        {
            var game = Session();
            var s = game.State;
            s.ElapsedMonths = 91;
            s.Influence = 200;
            s.InspectorRegion = "europe";
            s.InspectorDue = 98;
            Derived.Recruit(s.Regions["europe"], 90);
            Derived.Recruit(s.Regions["oceania"], 100);
            s.Regions["oceania"].Site = new Site { Invested = true, Progress = 23 };
            game.Advance(1);
            var page = O(Assert.Single(Events(game, "page_opened"), e => Equals(O(e, "data")["page"], "relic")), "data");
            Assert.Equal("oceania", page["region"]);
            Assert.Contains("allow_inquiry", A(page, "legal"));
            game.Act("allow_inquiry", "oceania");
            var opened = O(Assert.Single(Events(game, "investigation_changed")), "data");
            Assert.Equal("europe", opened["clue"]);
            Assert.Equal("europe", opened["target"]);
            Assert.Equal(98, N(opened, "due"));
            // One order, told apart by its region: the source of the clue, or the cell that fakes it.
            bool diverted = region != "europe";
            game.Act("intercept", region);
            var order = O(Events(game, "action_performed").Last(), "data");
            Assert.Equal("intercept", order["action"]);
            Assert.Equal(region, order["region"]);
            Assert.Equal(diverted ? Balance.DecoyInfluence : 30, N(O(order, "spent"), "influence"));
            var changes = Events(game, "investigation_changed");
            Assert.Equal(2, changes.Count);
            var updated = O(changes.Last(), "data");
            Assert.Equal(diverted ? "europe" : "", updated["clue"]);
            Assert.Equal(diverted ? "africa" : "europe", updated["target"]);
            Assert.Equal(98, N(updated, "due"));
            Assert.Equal(diverted, updated["diverted"]);
            Assert.Equal(0, N(updated, "knowledge"));
            PlaytestAlignment6Tests.Export(game, diverted ? "relic-decoy" : "relic-intercept");
        }

        [Theory]
        [InlineData(false, 216)]
        [InlineData(true, 219)]
        public void SealRaceReportsActiveCirclesAndEndsAfterTheLastObservation(bool sabotage, int finish)
        {
            var game = Session();
            var s = game.State;
            s.ElapsedMonths = 199;
            s.Influence = 500;
            s.Dread = 100;
            s.InspectorDue = 220;
            s.Cthulhu().RelicRegion = "africa";
            s.ActionCounts["allow_inquiry"] = s.ActionCounts["read_wire"] = s.ActionCounts["let_pass"] = 1;
            s.Cthulhu().EvidenceRegions.AddRange(new[] { "africa", "europe", "africa", "oceania" });
            foreach (string id in new[] { "africa", "europe", "oceania" })
            {
                var cell = s.Regions[id];
                Derived.Recruit(cell, Derived.SiteRequirement(cell) + 300);
                cell.Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(s) };
                cell.ThreatGraceUntil = 220;
                s.Cthulhu().CircleProgress[Array.IndexOf(GameData.RegionIds, id)] = Containment.Months - 1;
            }
            game.Advance(1);
            var first = Assert.Single(Events(game, "investigation_changed"));
            Assert.True(N(Assert.Single(Events(game, "phase_changed")), "sequence") < N(first, "sequence"));
            Assert.Equal(3, N(O(first, "data"), "circles"));
            if (sabotage)
            {
                game.Advance(10);
                game.Act("sabotage", "europe");
                var action = O(Assert.Single(Events(game, "action_performed")), "data");
                Assert.Equal("sabotage", action["action"]);
                Assert.Equal(30, N(O(action, "spent"), "dread"));
            }
            game.Advance(24);
            var changes = Events(game, "investigation_changed");
            Assert.Equal(sabotage ? new[] { 200, 210, finish } : new[] { 200 },
                changes.Select(e => (int)N(e, "game_month")));
            Assert.All(changes, e => Assert.Equal("alignment", e["phase"]));
            if (sabotage) Assert.Equal(2, N(O(changes[1], "data"), "circles"));
            var snapshot = O(Events(game, "month_snapshot").Last(), "data");
            Assert.Equal(4, N(snapshot, "knowledge"));
            Assert.Equal(sabotage ? 2 : 3, N(snapshot, "circles"));
            Assert.Equal(sabotage ? 42 : 48, N(snapshot, "containment"));
            if (sabotage) Assert.Equal(48, N(O(changes.Last(), "data"), "containment"));
            var terminal = Assert.Single(Events(game, "run_finished"));
            Assert.Equal("contained", O(terminal, "data")["reason"]);
            Assert.Equal("lost", O(terminal, "data")["outcome"]);
            Assert.Equal(finish, N(terminal, "game_month"));
            Assert.Equal(N(game.Lab.Active(), "sequence"), N(terminal, "sequence"));
            Assert.True(PlaytestCapture.ValidStore(game.Lab.Data));
            PlaytestAlignment6Tests.Export(game, "contained-" + finish);
            terminal["game_month"] = 215;
            Assert.False(PlaytestCapture.ValidEvent(terminal));
            terminal["game_month"] = 224;
            Assert.True(PlaytestCapture.ValidEvent(terminal));
            O(terminal, "data")["outcome"] = "won";
            Assert.False(PlaytestCapture.ValidEvent(terminal));
        }

        // Set AWAKENING_PLAYTEST_BATCH_OUTPUT to export the exact sealed body strings for validate.py.
        [Fact]
        public void SyntheticRunExportsSealedBatchesForTheRealGtcValidator()
        {
            var r = new Rig(); r.Start(); var c = r.Capture; var state = r.State;
            var bodies = new List<string>();
            Action seal = () => { while (A(c.Data, "staging").Count != 0) bodies.Add((string)c.SealBatch()["body"]); };
            seal();
            state.Status = "playing"; state.NextLogId++;
            c.Tick(1000, "planning"); c.EmitEvent("starting_region_selected", M("region", "africa"), state);
            c.Checkpoint("tutorial_completed", null, state);
            foreach (string action in new[] { "recruit", "expand", "sacrifice", "reveal", "hide", "conceal", "manifest", "prepare", "counter", "scatter", "silence", "exploit", "convert", "reveal_figure", "bury", "restore" })
            {
                state.ElapsedMonths++; state.NextLogId++;
                c.Tick(250, "simulation");
                if (state.ElapsedMonths == 12)
                    c.EmitEvent("month_snapshot", M("awareness", 25, "influence", 100, "dread", 70, "followers", 320, "cells", 3, "funded_sites", 2, "ready_sites", 1, "talents", 0, "unused_slots", 0, "bury_uses", 0, "yields", M(), "madness", M("africa", 0), "madness_dread", 0, "quickened_sites", 0, "knowledge", 0, "circles", 0, "containment", 0), state);
                var performed = M("action", action, "region", "africa", "spent", M("influence", action == "scatter" ? 0 : 12.5, "dread", action == "silence" ? 15 : 0, "followers", 0));
                if (action == "manifest" || action == "sacrifice") performed["madness_after"] = 20;
                c.EmitEvent("action_performed", performed, state);
            }
            var threat = M("region", "africa", "kind", "occult", "severity", 2, "due_month", 20);
            foreach (string response in new[] { "counter", "scatter", "silence", "ignored" })
            {
                var spawned = new Dictionary<string, object>(threat) { ["legal_responses"] = new List<object> { "counter", "scatter", "silence" }, ["cornered"] = false };
                c.EmitEvent("threat_spawned", spawned, state);
                if (response == "ignored") state.ElapsedMonths = 20;
                var resolved = new Dictionary<string, object>(threat);
                resolved["response"] = response;
                resolved["grace_months"] = response == "counter" || response == "silence" ? 5 : 0;
                resolved["legal_responses"] = new List<object> { "counter", "scatter", "silence" };
                resolved["losses"] = M("followers", response == "ignored" ? 24 : 0, "preparation_months", response == "ignored" ? 6 : 0, "income_per_month", response == "ignored" ? 0.48 : 0, "cells", 0, "sites", 0);
                c.EmitEvent("threat_resolved", resolved, state);
            }
            c.EmitEvent("speed_changed", M("previous", 0, "new", 2), state);
            c.EmitEvent("talent_taken", M("talent", "harbinger", "branch", "harbinger", "tier", 1, "slot", 1, "spent", M("influence", 50, "dread", 0, "followers", 0)), state);
            state.Status = "alignment";
            c.EmitEvent("phase_changed", M("from_phase", "playing"), state);
            c.Checkpoint("first_site_ready", "africa", state);
            c.Tick(2000, "background"); c.EmitEvent("time_checkpoint", M("reason", "visibility_changed"), state);
            c.Tick(400, "excluded"); c.EmitEvent("capture_gap", M("reason", "unknown_time", "missing_events", null), state);
            seal();
            string run = (string)c.Data["active"];
            var saved = Saved(c, state); c.Configure(Configuration(), saved); Assert.True(c.Restore()); c.Resume(state);
            Assert.Equal(run, c.Data["active"]);
            state.Status = "awakening";
            c.Tick(500, "planning");
            c.EmitEvent("awakening_started", M("spent", M("influence", 20, "dread", 35, "followers", 0), "required", 12), state);
            c.Tick(10000, "simulation"); state.ElapsedMonths = 210; state.Status = "won"; state.IsOver = true;
            c.EmitEvent("run_finished", M("outcome", "won", "reason", "awakened"), state);
            seal();
            Assert.True(c.QueueComment("Synthetic observation: dispersión y silencio 🐙"));
            var jobs = A(c.Data, "jobs");
            bodies.Add((string)((Dictionary<string, object>)jobs[jobs.Count - 1])["body"]);
            Assert.Equal(5, bodies.Count);
            Assert.All(bodies, body => Assert.True(System.Text.Encoding.UTF8.GetByteCount(body) <= PlaytestCapture.MaxBodyBytes));
            var events = bodies.Select(b => (Dictionary<string, object>)JsonReader.Parse(b)).SelectMany(b => A(b, "events")).Cast<Dictionary<string, object>>().ToList();
            Assert.All(events, e => Assert.True(PlaytestCapture.ValidEvent(e) && System.Text.Encoding.UTF8.GetByteCount(JsonWriter.Write(e)) <= 2048));
            Assert.Equal("run_finished", events.Last()["type"]);
            Assert.Equal(JsonWriter.Write(events[events.Count - 2]), JsonWriter.Write(events.Last()));
            Assert.Equal(Enumerable.Range(1, events.Count - 1), events.Take(events.Count - 1).Select(e => (int)N(e, "sequence")));
            string output = Environment.GetEnvironmentVariable("AWAKENING_PLAYTEST_BATCH_OUTPUT");
            if (string.IsNullOrEmpty(output)) return;
            Directory.CreateDirectory(output);
            for (int i = 0; i < bodies.Count; i++) File.WriteAllText(Path.Combine(output, $"batch-{i + 1:00}.json"), bodies[i]);
            var negative = (Dictionary<string, object>)JsonReader.Parse(bodies[1]); negative["adapter"] = "awakening-1";
            File.WriteAllText(Path.Combine(output, "invalid-awakening-1-scatter.json"), JsonWriter.Write(negative));
        }
    }
}
