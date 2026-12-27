using System;
using System.Collections.Generic;
using Awakening.Core.Dev;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Awakening.Core.Session;
using Xunit;

namespace Awakening.Core.Tests
{
    public class OldGodTests
    {
        sealed class WitnessVictory : VictoryCondition
        {
            public override string Title => "Gather witnesses";
            public override string Goal(GameState s) => $"Witnesses: {Count(s)}/2";
            public override string VictoryReason => "The testimony is complete.";
            public override bool IsSatisfied(GameState s) => Count(s) >= 2 || Count(s) == 1 && s.ElapsedMonths >= Balance.Deadline;
            static int Count(GameState s) => s.ActionCounts.TryGetValue("witness", out int n) ? n : 0;
        }

        // Deliberately absent from the player catalog. A second implementation should need no engine edits.
        class TestGod : OldGod
        {
            static readonly ActionRules Orders = new ActionRules(ActionKind.Power,
                (s, action, region) => new ActionPreview
                {
                    Ok = GameEngine.IsActive(s) && s.Influence >= s.God.Actions[action].Influence,
                    Influence = s.God.Actions[action].Influence, Effect = "A new witness.", Reason = "Unavailable."
                },
                (before, next, action, region, preview) => Derived.Recruit(next.Regions[region], 1));

            public TestGod(string power = "witness") : base("test", "Witness", new WitnessVictory(),
                new TalentTree(new[] { new BranchDefinition("test", "Test", "") },
                    new[] { new TalentDefinition("test_cap", "test", 3, "Test capstone", "") },
                    new Invocation("test_cap", s => "", s => "Test risk", s => s.Dread += 10)),
                new[] { Orders.Define(power, "Witness", "One follower", influence: 3) }) { }

            public override void OnFounded(GameState s, string home) => s.Dread = 7;
            public override void OnMonth(GameState s) => s.Dread += 2;
            public override double PressureFactor(RegionDefinition region) => 0;
            public override int Gathering(RegionState r, string id) => 12;
        }

        sealed class HomeProgress : GodProgress
        {
            public string Home;
            public override GodProgress Clone() => new HomeProgress { Home = Home };
            public override void WriteTo(Dictionary<string, object> state) => state.Add("home", Home);
            public override bool TryRead(Dictionary<string, object> state)
            {
                if (!state.TryGetValue("home", out var value)) return false;
                if (Equals(state["status"], "placing")) return value == null;
                if (!(value is string id) || !GameData.Regions.ContainsKey(id)) return false;
                Home = id;
                return true;
            }
        }

        sealed class GodWithHome : TestGod
        {
            public override GodProgress CreateProgress() => new HomeProgress();
            public override void OnFounded(GameState s, string home) => ((HomeProgress)s.Progress).Home = home;
        }

        static GameState Start(OldGod god) =>
            GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "same-seed", god), "africa").State;

        [Fact]
        public void ACommandCanWinBeforeAlignmentAndRecordsTheResultOnce()
        {
            var game = new GameSession(new SaveEnvelope { State = Start(new TestGod()) }, null, () => 0, save => 1);
            foreach (string id in new[] { "prepare", "restore", "reveal_figure" })
                Assert.False(GameEngine.PreviewAction(game.State, id, "africa").Ok);
            Assert.Same(game.State, CthulhuRite.StartAwakening(game.State).State);
            game.Act("witness", "africa");
            var before = game.State;
            Assert.Equal("Witnesses: 1/2", Forecast.Ritual(before).Message);
            Assert.Null(game.LastResult);
            game.Act("witness", "africa");
            var won = game.State;
            Assert.Equal("playing", before.Status);
            Assert.Equal("won", won.Status);
            Assert.Equal(0, won.ElapsedMonths);
            Assert.Equal(0, won.Speed);
            Assert.Equal(won.God.Victory.VictoryReason, won.ResultReason);
            Assert.Equal(won.ResultReason, won.Log[^1].Message);
            Assert.Equal(true, game.LastResult["won"]);
            Assert.Equal(won.God.Id, game.LastResult["oldGod"]);
            Assert.DoesNotContain("sites", game.LastResult.Keys);
            var json = GameStateJson.ToJson(won);
            foreach (string key in new[] { "riteMonthsRequired", "riteSites", "finalProgress" })
                Assert.DoesNotContain(key, json.Keys);
            var regions = Assert.IsType<Dictionary<string, object>>(json["regions"]);
            Assert.DoesNotContain("site", Assert.IsType<Dictionary<string, object>>(regions["africa"]).Keys);
            game.Act("witness", "africa");
            game.Advance(1);
            Assert.Same(won, game.State);
            Assert.Same(won, GameEngine.Concede(won));
        }

        [Fact]
        public void ARunWithoutSitesSkipsAlignmentAndCanWinOnTheLastMonth()
        {
            var state = Start(new TestGod());
            state.ElapsedMonths = Balance.PreparationMonths - 1;
            var late = GameEngine.AdvanceSimulation(state, 2);
            Assert.Equal(Balance.PreparationMonths + 1, late.ElapsedMonths);
            Assert.Equal("playing", late.Status);
            Assert.False(Director.SiteHunt(late));
            Assert.False(GameEngine.CanConcede(late));
            Assert.False(Forecast.Rite(late).Started);
            late.ElapsedMonths = Balance.Deadline - 1;
            var lost = GameEngine.AdvanceSimulation(late, 1);
            Assert.Equal("deadline", lost.ResultCode);
            Assert.Contains("Witnesses: 0/2", lost.ResultReason);
            var heard = GameEngine.PerformAction(late, "witness", "africa").State;
            heard.Awareness = 100;
            var won = GameEngine.AdvanceSimulation(heard, 10);
            Assert.Equal("won", won.Status);
            Assert.Equal(Balance.Deadline, won.ElapsedMonths);
            Assert.Equal(0, Derived.ReadySites(won));
            late.Awareness = 100;
            Assert.Equal("world_awareness", GameEngine.AdvanceSimulation(late, 1).ResultCode);
        }

        [Fact]
        public void AClaimedCthulhuWinRequiresBothTheChantAndSurvivingSites()
        {
            var rite = CthulhuRite.StartAwakening(EngineTests.Ready()).State;
            var fake = rite.Clone();
            fake.Status = "won";
            fake.Speed = 0;
            fake.ResultCode = "awakened";
            Assert.False(SaveData.IsGameState(fake));
            fake.Cthulhu().FinalProgress = fake.Cthulhu().RiteMonthsRequired;
            Assert.True(SaveData.IsGameState(fake));
            fake.Regions["africa"].Site.Dormant = true;
            Assert.False(SaveData.IsGameState(fake));
            fake.Cthulhu().RiteSites.Clear();
            Assert.Equal(Balance.RequiredSites, rite.Cthulhu().RiteSites.Count);
        }

        [Fact]
        public void InterleavedRunsUseOnlyTheirOwnCatalogAndEffects()
        {
            var god = new TestGod();
            var other = Start(god);
            var original = Start(OldGods.Cthulhu);
            Assert.Null(other.Progress);
            Assert.Null(other.God.NextPage(other));
            Assert.NotNull(original.God.NextPage(original));
            Assert.Equal(7, other.Dread);
            Assert.Equal(0, Director.ThreatPressure(other, "africa"));
            Assert.True(Director.ThreatPressure(original, "africa") > 0);
            Assert.Equal(9, GameEngine.AdvanceSimulation(other, 1).Dread);
            Assert.Equal(7, other.Dread);

            foreach (var action in new[] { "vision", "refuse_both" })
            {
                Assert.False(GameEngine.PreviewAction(other, action, "africa").Ok);
                Assert.Same(other, GameEngine.PerformAction(other, action, "africa").State);
            }
            Assert.Same(original, GameEngine.PerformAction(original, "witness", "africa").State);
            var after = GameEngine.PerformAction(other, "witness", "africa").State;
            Assert.Same(god, after.God);
            Assert.Equal(other.Influence - 3, after.Influence);
            Assert.Equal(3, after.Telemetry.InfluenceSpent);
            Assert.Equal(1, after.ActionCounts["witness"]);
            Assert.Empty(other.ActionCounts);
            Assert.Equal(Derived.TotalFollowers(other) + 1, Derived.TotalFollowers(after));
            Assert.Contains("+12 followers", GameEngine.PreviewAction(after, "recruit", "africa").Effect);
            var gathered = GameEngine.PerformAction(after, "recruit", "africa").State;
            Assert.Equal(Derived.TotalFollowers(after) + 12, Derived.TotalFollowers(gathered));
            Assert.Equal(Derived.Capacity(other.Regions["africa"]), Derived.Capacity(gathered.Regions["africa"]));
            Assert.Throws<ArgumentException>(() => new TestGod("recruit"));
        }

        [Fact]
        public void InvocationsCannotLeakBetweenTrees()
        {
            var s = Start(new TestGod());
            s.ElapsedMonths = 24;
            s.Influence = 100;
            Assert.False(GameEngine.TakeTalent(s, "quiet_friends").Ok);
            var taken = GameEngine.TakeTalent(s, "test_cap").State;
            Assert.Equal("Test risk", GameEngine.InvokeRisk(taken, "test_cap"));
            var invoked = GameEngine.InvokeCapstone(taken, "test_cap").State;
            Assert.Equal(taken.Dread + 10, invoked.Dread);
            Assert.False(invoked.Regions["africa"].Scattered);
            Assert.Same(invoked, GameEngine.InvokeCapstone(invoked, "test_cap").State);
            Assert.False(GameEngine.TakeTalent(Start(OldGods.Cthulhu), "test_cap").Ok);
        }

        [Theory]
        [InlineData("procession")]
        [InlineData("dreams")]
        [InlineData("lost-before-alignment")]
        [InlineData("lost-with-two-sites")]
        public void ARecordedRiteRequiresItsOriginalConditions(string mutation)
        {
            var state = CthulhuRite.StartAwakening(EngineTests.Ready()).State;
            Assert.True(SaveData.IsGameState(state));
            if (mutation == "procession") state.Cthulhu().RiteMonthsRequired = Balance.ProcessionRiteMonths;
            else if (mutation == "dreams") state.Cthulhu().FinalProgress = state.Cthulhu().DreamRiteMonths = 1;
            else
            {
                state.Speed = 0;
                state.Status = "lost";
                state.Awareness = 100;
                state.ResultCode = "world_awareness";
                if (mutation == "lost-before-alignment") state.Log[^1].Month = state.ElapsedMonths = Balance.PreparationMonths - 1;
                else state.Cthulhu().RiteSites.RemoveAt(0);
            }
            Assert.False(SaveData.IsGameState(state));
        }

        [Fact]
        public void ProgressBelongsToTheSelectedGodAndIsValidatedBeforeResuming()
        {
            var god = new GodWithHome();
            var placing = GameEngine.CreateGameState("normal", "same-seed", god);
            var loadedMap = GameStateJson.FromJson(GameStateJson.ToJson(placing), id => god);
            Assert.Null(Assert.IsType<HomeProgress>(loadedMap.Progress).Home);
            var state = GameEngine.PlaceStartingFoothold(loadedMap, "africa").State;
            string raw = SaveData.EncodeSave(new SaveEnvelope { State = state });
            var loaded = SaveData.DecodeSave(raw, id => god).State;
            var progress = Assert.IsType<HomeProgress>(loaded.Progress);
            Assert.NotSame(state.Progress, progress);
            Assert.Equal("africa", progress.Home);
            ((HomeProgress)loaded.Clone().Progress).Home = "europe";
            Assert.Equal("africa", progress.Home);
            var data = GameStateJson.ToJson(state);
            data["home"] = "atlantis";
            Assert.Null(GameStateJson.FromJson(data, id => god));
            data.Remove("home");
            Assert.Null(GameStateJson.FromJson(data, id => god));
        }

        [Fact]
        public void IndependentCatalogRoundTripsTheRunAndPreviousResultSeparately()
        {
            var god = new TestGod();
            OldGod Resolve(string id) => id == god.Id ? god : OldGods.Find(id);
            var first = GameEngine.PerformAction(Start(god), "witness", "africa").State;
            var other = SaveData.ResultFor(GameEngine.Concede(EngineTests.Ready(220)));
            var raw = SaveData.EncodeSave(new SaveEnvelope { State = first, LastResult = other });
            Assert.Null(SaveData.DecodeSave(raw)); // The player catalog does not expose the test god.
            var resumed = SaveData.DecodeSave(raw, Resolve);
            Assert.Same(god, resumed.State.God);
            Assert.Null(resumed.State.Progress);
            Assert.Equal(raw, SaveData.EncodeSave(resumed));
            var won = GameEngine.PerformAction(resumed.State, "witness", "africa").State;
            Assert.Equal("won", won.Status);
            Assert.Equal(1, first.ActionCounts["witness"]);
            GoldenTraces.RequireEqual(GameStateJson.ToJson(GameEngine.PerformAction(first, "witness", "africa").State),
                GameStateJson.ToJson(won));

            var result = SaveData.ResultFor(won);
            var saved = new SaveEnvelope { State = won, LastResult = result };
            var complete = SaveData.DecodeSave(SaveData.EncodeSave(saved), Resolve);
            Assert.Equal("won", complete.State.Status);
            Assert.DoesNotContain("sites", complete.LastResult.Keys);
            saved.State = Start(OldGods.Cthulhu);
            Assert.Same(OldGods.Cthulhu, SaveData.DecodeSave(SaveData.EncodeSave(saved), Resolve).State.God);
            result["sites"] = 3;
            Assert.Null(SaveData.DecodeSave(SaveData.EncodeSave(saved), Resolve));
            Assert.Null(OldGods.Find(god.Id));
        }

        [Fact]
        public void NonRitualRunsRejectFalseVictoriesAndForeignProgress()
        {
            var god = new TestGod();
            var state = Start(god);
            string Raw() => SaveData.EncodeSave(new SaveEnvelope { State = state });
            Assert.NotNull(SaveData.DecodeSave(Raw(), id => god));
            Assert.Null(SaveData.DecodeSave(Raw(), id => OldGods.Cthulhu));
            var data = GameStateJson.ToJson(state);
            var fields = new Dictionary<string, object>();
            EngineTests.Start().Progress.WriteTo(fields);
            foreach (var entry in fields)
            {
                data[entry.Key] = entry.Value;
                Assert.Null(GameStateJson.FromJson(data, id => god));
                data.Remove(entry.Key);
            }
            var regions = (Dictionary<string, object>)data["regions"];
            var region = (Dictionary<string, object>)regions["africa"];
            region["site"] = GameStateJson.ToJson(new Site());
            Assert.Null(GameStateJson.FromJson(data, id => god));
            region.Remove("site");
            Assert.NotNull(GameStateJson.FromJson(data, id => god));
            state.Status = "won";
            state.ResultCode = "awakened";
            state.Speed = 0;
            Assert.Null(SaveData.DecodeSave(Raw(), id => god));
        }

        [Fact]
        public void EveryRegisteredGodResumesDeterministically()
        {
            foreach (var god in OldGods.All)
            {
                var state = GameEngine.AdvanceSimulation(Start(god), 14);
                var save = new SaveEnvelope { State = state };
                var loaded = SaveData.DecodeSave(SaveData.EncodeSave(save)).State;
                Assert.Same(god, loaded.God);
                Assert.Equal(god.Id, GameStateJson.ToJson(loaded)["oldGod"]);
                Assert.Equal(god.CurrentPage(state)?.Id, god.CurrentPage(loaded)?.Id);
                GoldenTraces.RequireEqual(GameStateJson.ToJson(GameEngine.AdvanceSimulation(state, 7)),
                    GameStateJson.ToJson(GameEngine.AdvanceSimulation(loaded, 7)));
            }
        }

        [Fact]
        public void LegacyRunsKeepTheirPactAndDecisionsButExplicitInvalidIdsFailClosed()
        {
            var s = GameEngine.AdvanceSimulation(Start(OldGods.Cthulhu), Balance.PactDeadline);
            var chosen = GameEngine.PerformAction(s, "refuse_both", s.God.CurrentPage(s).Region).State;
            var json = GameStateJson.ToJson(chosen);
            Assert.True(json.Remove("oldGod"));
            var loaded = GameStateJson.FromJson(json);
            Assert.Same(OldGods.Cthulhu, loaded.God);
            Assert.True(Stories.PactAnswered(loaded));
            Assert.Equal(s.Cthulhu().PactRegion, loaded.Cthulhu().PactRegion);
            var clone = loaded.Clone();
            clone.Cthulhu().Ward++;
            clone.ActionCounts.Clear();
            Assert.Equal(0, loaded.Cthulhu().Ward);
            Assert.True(Stories.PactAnswered(loaded));
            foreach (object invalid in new object[] { null, "", "unregistered", 42 })
            {
                json["oldGod"] = invalid;
                Assert.Null(GameStateJson.FromJson(json));
            }
        }
    }
}
