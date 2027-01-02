using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Awakening.Core.Playtest;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Awakening.Core.Session;
using Xunit;
using static Awakening.Core.Tests.PlaytestTestSupport;

namespace Awakening.Core.Tests
{
    public class Alignment8Tests
    {
        static GameState Act(GameState s, string id, string region = "africa")
        {
            var result = GameEngine.PerformAction(s, id, region);
            Assert.True(result.Ok, id + " " + result.Message);
            Assert.True(SaveData.IsGameState(result.State));
            return result.State;
        }

        [Fact]
        public void ARemoteDreamNeedsAnActiveSourceAndRespectsLocalCapacity()
        {
            var s = EngineTests.Start();
            Assert.False(GameEngine.PreviewAction(s, "whisper", "latin_america").Ok);
            var a = s.Regions["africa"];
            Derived.Recruit(a, 350);
            a.Site = new Site { Invested = true, Progress = 24 };
            Assert.False(GameEngine.PreviewAction(s, "link", "africa").Ok);
            Assert.False(GameEngine.PreviewAction(s, "whisper", "africa").Ok);
            var after = Act(s, "whisper", "latin_america");
            Assert.Equal(80, after.Regions["latin_america"].Population.Followers);
            Assert.Equal(15, after.Regions["africa"].Madness);
            Assert.Equal(0, a.Madness);
            after.Dread = 100;
            Assert.False(GameEngine.PreviewAction(after, "whisper", "latin_america").Ok);
            after.Regions["africa"].Site.Dormant = true;
            Assert.False(GameEngine.PreviewAction(after, "whisper", "north_america").Ok);
        }

        [Fact]
        public void SharedDreamLeavesAVisibleTrailAndTheVisionDrawsAnExtraordinaryInquiry()
        {
            var s = EngineTests.Ready();
            Derived.Recruit(s.Regions["middle_east"], 90);
            var joined = Act(s, "link", "middle_east");
            Assert.Equal(195, joined.Dread);
            Assert.Equal(20, joined.Regions["africa"].Madness);
            Assert.Equal(0, joined.Regions["latin_america"].Madness);
            Assert.Equal("middle_east", joined.InspectorRegion);
            var ocean = joined.Regions["oceania"];
            Derived.Recruit(ocean, 120);
            ocean.Site.Invested = true;
            var seen = Act(joined, "vision", "oceania");
            Assert.Equal(12, seen.Regions["oceania"].Site.Progress);
            Assert.Equal(3, seen.Regions["oceania"].Threat.Severity);
            Assert.Equal(0, ocean.Site.Progress);
        }

        [Fact]
        public void ValeTracksManifestationsAndCanBeBoughtOffOrMisdirected()
        {
            var s = EngineTests.Ready();
            s.Influence = 120;
            var shown = Act(s, "manifest");
            Assert.Equal(190, shown.Dread);
            Assert.Equal("africa", shown.InspectorRegion);
            Director.ScheduleThreat(shown, "africa");
            var moved = Act(shown, "prophecy");
            string next = moved.InspectorRegion;
            Assert.NotEqual("africa", next);
            Assert.Null(moved.Regions["africa"].Threat);
            Assert.Equal(shown.Regions["africa"].Threat.DueMonth, moved.Regions[next].Threat.DueMonth);
            Assert.Equal("africa", shown.InspectorRegion);
            var blank = Act(moved, "devour", next);
            Assert.Null(blank.Regions[next].Threat);
            Assert.Equal(40, blank.Telemetry.Sacrificed);
            var bribed = Act(blank, "corrupt", next);
            Assert.Empty(bribed.InspectorRegion);
            Assert.Equal(224, bribed.InspectorDue);
            Assert.Equal(120 - (next == "europe" ? 20 : 50), bribed.Influence);
        }

        [Fact]
        public void ValeInterruptsAnAltarButRespectsThePromisedRespite()
        {
            var s = EngineTests.Ready();
            s.InspectorRegion = "africa"; s.InspectorDue = 201;
            var hit = GameEngine.AdvanceSimulation(s, 1);
            Assert.Equal(21, hit.Regions["africa"].Site.Progress);
            Assert.NotEqual("africa", hit.InspectorRegion);
            s.Regions["africa"].ThreatGraceUntil = 203;
            Assert.Equal(24, GameEngine.AdvanceSimulation(s, 1).Regions["africa"].Site.Progress);
        }

        [Fact]
        public void ThePainterRemembersOneDecisionAcrossReloads()
        {
            var s = EngineTests.Start();
            s.ElapsedMonths = Balance.PactDeadline; s = Act(s, "refuse_both");
            s.ElapsedMonths += Balance.AgendaGap; s = Act(s, "nurse_ward");
            s.Regions["africa"].Madness = 0;
            s.ElapsedMonths += Balance.AgendaGap;
            Assert.False(GameEngine.PreviewAction(s, "ordain", "europe").Ok);
            var taken = Act(s, "ordain");
            Assert.False(GameEngine.PreviewAction(taken, "inspire", "africa").Ok);
            Assert.Equal(taken.Dread + 1, GameEngine.AdvanceSimulation(taken, 1).Dread);
            taken.ElapsedMonths += Balance.AgendaGap; taken = Act(taken, "yield_names");
            taken.ElapsedMonths = taken.Cthulhu().PainterReturn;
            var reloaded = SaveData.DecodeSave(SaveData.EncodeSave(new SaveEnvelope { State = taken })).State;
            Assert.Contains("prophet", Stories.Current(reloaded).Text);
            var answered = Act(reloaded, "open_door");
            Assert.Equal(1, Stories.ProphetDread(reloaded));
            Assert.Equal(0, Stories.ProphetDread(answered));
            Assert.Null(Stories.Current(answered));
            var invalid = GameStateJson.ToJson(taken);
            invalid["painterRegion"] = "nowhere";
            Assert.False(SaveData.IsGameState(invalid));
        }

        [Fact]
        public void EarlyPreparationShieldsTheBreachAndTheLastBeatNeedsThreeSites()
        {
            var s = EngineTests.Ready(199);
            s.Status = "playing"; s.Cthulhu().Ward = 47;
            var aligned = GameEngine.AdvanceSimulation(s, 1);
            Assert.Equal(48, aligned.Cthulhu().Ward);
            Assert.Equal("relic", Stories.Current(aligned).Id);
            aligned = Act(aligned, "allow_inquiry", Stories.Current(aligned).Region);
            var rite = CthulhuRite.StartAwakening(aligned).State;
            Assert.Equal(1, Stories.Phase(rite));
            var dream = Act(rite, "veil_dream", "europe");
            Assert.Equal(205, dream.Regions["europe"].ThreatGraceUntil);
            dream.Cthulhu().FinalProgress = 4;
            Assert.Equal(2, Stories.Phase(dream));
            var page = Stories.Current(dream);
            var shield = Act(dream, "ward", page.Region);
            Assert.Equal(0, shield.Cthulhu().Ward);
            dream.Cthulhu().Ward = 0;
            Assert.False(GameEngine.PreviewAction(dream, "ward", page.Region).Ok);
            Assert.Equal(12, Act(dream, "yield_altar", page.Region).Regions[page.Region].Site.Progress);
            Assert.False(GameEngine.PreviewAction(shield, "consume", "africa").Ok);
            shield.Cthulhu().FinalProgress = 10;
            Assert.Equal(3, Stories.Phase(shield));
            var last = Act(shield, "patience", Stories.Current(shield).Region);
            var halted = Act(last, "consume");
            Assert.False(halted.Regions["africa"].Site.Invested);
            Assert.Contains(Forecast.Rite(halted).Blockers, b => b.Region == "africa");
            Assert.NotEqual("won", GameEngine.AdvanceSimulation(halted, 1).Status);
            Derived.Recruit(last.Regions["south_asia"], 75);
            Assert.Equal("won", GameEngine.AdvanceSimulation(Act(last, "consume", "south_asia"), 1).Status);
        }

        [Fact]
        public void AUsableVisionKeepsALateAltarWithinReach()
        {
            var s = EngineTests.Ready(Balance.LatestRiteStart - 1);
            s.Regions["africa"].Site.Progress -= 9;
            Assert.False(GameEngine.CanConcede(s));
            s.Dread = 0;
            Assert.True(GameEngine.CanConcede(s));
        }

        [Fact]
        public void TheDiversDemandTwiceTheTollAtHighMadness()
        {
            var s = CthulhuRite.StartAwakening(EngineTests.Ready()).State;
            s = Act(s, "feed_dream", Stories.Current(s).Region);
            s.Cthulhu().FinalProgress = 4;
            s.Regions["europe"].Madness = Balance.MadnessHigh;
            string altar = Stories.Current(s).Region;
            double price = s.Cthulhu().RiteSites.Sum(n => Math.Floor(s.Regions[n].Population.Followers / (n == "europe" ? 3 : 6)));
            var paid = Act(s, "stand", altar);
            Assert.Equal(price, paid.Telemetry.Sacrificed);
            Assert.Equal(Derived.TotalFollowers(s) - price, Derived.TotalFollowers(paid));
            Assert.Equal(s.Dread - 80, paid.Dread);
        }

        [Fact]
        public void RegionalAdvantagesChangeTheRealCostOrYield()
        {
            var s = EngineTests.Start();
            s.Influence = 500; s.Awareness = 45;
            foreach (var region in new[] { "east_asia", "south_asia", "north_america" }) Derived.Recruit(s.Regions[region], 100);
            s.Regions["south_asia"].Public = true;
            Assert.Equal(175, Act(s, "recruit", "south_asia").Regions["south_asia"].Population.Followers);
            s.Regions["east_asia"].Exposure = 65;
            Assert.Equal(25, Act(s, "conceal", "east_asia").Regions["east_asia"].Exposure);
            Assert.Equal(38, Act(s, "bury", "north_america").Awareness);
        }

        [Fact]
        public void PlaytestAlignment8ExportsPowerResponses()
        {
            var game = new GameSession(SaveData.DefaultSave(), Configuration(), () => 0, _ => 1);
            game.SetParticipation(true);
            game.Begin("normal", "deep-powers"); game.Place("africa");
            var s = game.State;
            s.Dread = 300; s.Influence = 300;
            foreach (var id in new[] { "africa", "europe", "latin_america" })
            {
                var cell = s.Regions[id];
                Derived.Recruit(cell, 450);
                cell.Site = new Site { Invested = true, Progress = 24 };
            }
            game.Act("whisper", "oceania");
            game.Act("link", "africa");
            Director.ScheduleThreat(game.State, "africa");
            game.Act("prophecy", "africa");
            game.Act("devour", game.State.InspectorRegion);
            var events = A(game.Lab.Data, "staging").Cast<Dictionary<string, object>>().Select(e => O(e, "event")).ToList();
            Assert.Equal(new[] { "prophecy", "devour" }, events.Where(e => Equals(e["type"], "threat_resolved")).Select(e => (string)O(e, "data")["response"]));
            Assert.All(events, e => Assert.True(PlaytestCapture.ValidEvent(e)));
            var job = game.Lab.SealBatch();
            string output = Environment.GetEnvironmentVariable("AWAKENING_PLAYTEST_BATCH_OUTPUT");
            if (!string.IsNullOrEmpty(output)) File.WriteAllText(Path.Combine(output, "batch-deep-01.json"), (string)job["body"]);
        }
    }
}
