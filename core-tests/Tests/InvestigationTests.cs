using System.Collections.Generic;
using Awakening.Core.Dev;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Xunit;

namespace Awakening.Core.Tests
{
    public class InvestigationTests
    {
        static GameState Act(GameState s, string action, string region)
        {
            var result = GameEngine.PerformAction(s, action, region);
            Assert.True(result.Ok, result.Message);
            Assert.True(SaveData.IsGameState(result.State));
            return result.State;
        }

        static GameState Load(GameState s) =>
            SaveData.DecodeSave(SaveData.EncodeSave(new SaveEnvelope { State = s })).State;

        static GameState FirstAltar()
        {
            var s = EngineTests.Start();
            s.ElapsedMonths = 91;
            s.Influence = 200;
            s.Dread = 100;
            s.InspectorRegion = "europe";
            s.InspectorDue = 98;
            Derived.Recruit(s.Regions["europe"], 90);
            Derived.Recruit(s.Regions["oceania"], 100);
            s.Regions["oceania"].Site = new Site { Invested = true, Progress = 23 };
            return GameEngine.AdvanceSimulation(s, 1);
        }

        [Fact]
        public void FirstAltarKeepsThePromisedVisitAndOnlyAFalseTrailDivertsItOnce()
        {
            var s = Load(FirstAltar());
            Assert.Equal("relic", Stories.Current(s).Id);
            Assert.Equal("oceania", Stories.Current(s).Region);
            var open = Act(s, "allow_inquiry", "oceania");
            Assert.Equal("europe", open.InspectorRegion);
            Assert.Equal(98, open.InspectorDue);
            Assert.Equal("europe", open.Cthulhu().ClueRegion);
            Assert.Equal("", GameEngine.PreviewAction(open, "recruit", "africa").OtherRisk);
            var gathered = Act(open, "recruit", "africa");
            Assert.Equal("europe", gathered.InspectorRegion);
            Assert.False(gathered.Cthulhu().ClueDiverted);
            var preview = GameEngine.PreviewAction(open, "intercept", "africa");
            Assert.Contains("Africa in 6 mo", preview.Effect);
            Assert.Equal(Balance.DecoyInfluence, preview.Influence);
            Assert.Equal(30, GameEngine.PreviewAction(open, "intercept", "europe").Influence);
            Assert.False(GameEngine.PreviewAction(open, "intercept", "south_asia").Ok);
            var decoy = Load(Act(open, "intercept", "africa"));
            Assert.Equal(open.Influence - Balance.DecoyInfluence, decoy.Influence);
            Assert.Equal(open.Regions["africa"].Exposure + Balance.DecoyExposure, decoy.Regions["africa"].Exposure);
            Assert.Equal("africa", decoy.InspectorRegion);
            Assert.Equal(98, decoy.InspectorDue);
            Assert.True(decoy.Cthulhu().ClueDiverted);
            Assert.False(GameEngine.PreviewAction(decoy, "intercept", "oceania").Ok);
            Assert.Equal(0, GameEngine.AdvanceSimulation(decoy, 6).Cthulhu().Knowledge);
            Assert.Equal(1, GameEngine.AdvanceSimulation(open, 6).Cthulhu().Knowledge);
        }

        [Fact]
        public void TheRelicCanOpenAfterAnOrderAndNeverReopensOnRecovery()
        {
            var s = EngineTests.Start();
            s.ElapsedMonths = 100;
            s.Influence = 200;
            var sea = s.Regions["oceania"];
            sea.Site = new Site { Invested = true, Progress = 24 };
            Derived.Recruit(sea, 46);
            s = Act(s, "recruit", "oceania");
            Assert.Equal("relic", Stories.Current(s).Id);
            var preview = GameEngine.PreviewAction(s, "kill_witnesses", "oceania");
            Assert.Contains("66/75", preview.Effect);
            var paid = Act(s, "kill_witnesses", "oceania");
            Assert.Equal(6, paid.Awareness);
            Assert.Equal(0, Derived.ReadySites(paid));
            Derived.Recruit(paid.Regions["oceania"], 10);
            Assert.Equal(1, Derived.ReadySites(paid));
            Assert.NotEqual("relic", Stories.Current(Load(GameEngine.AdvanceSimulation(paid, 1)))?.Id);
            Assert.False(Investigation.HasClue(paid));
            Assert.Contains("forty witnesses", Stories.Ending(paid));
        }

        [Fact]
        public void NoResourcesStillAllowsInquiryAndTheOriginalAgendaSurvives()
        {
            var s = FirstAltar();
            s.InspectorRegion = "";
            s.InspectorDue = s.ElapsedMonths + 19;
            s.Dread = s.Influence = 0;
            var open = Act(s, "allow_inquiry", "oceania");
            Assert.Equal("oceania", open.InspectorRegion);
            Assert.Equal(s.InspectorDue, open.InspectorDue);
            Assert.Equal("pact", Stories.Current(open).Id);
            open.Awareness = 100;
            Assert.Equal("world_awareness", GameEngine.AdvanceSimulation(open, 1).ResultCode);
        }

        [Fact]
        public void WhispersBuyTimeAndInterceptionStopsOnlyTheEvidence()
        {
            var s = FirstAltar();
            var quiet = Act(s, "wake_relic", "oceania");
            Assert.Equal(s.Dread - 25, quiet.Dread);
            Assert.Equal(20, quiet.Regions["oceania"].Madness);
            Assert.False(Investigation.HasClue(quiet));
            var open = Act(s, "allow_inquiry", "oceania");
            var dream = Load(Act(open, "whisper", "europe"));
            Assert.Equal(102, dream.InspectorDue);
            Assert.False(Investigation.CanDelay(dream, "europe"));
            var intercepted = Load(Act(dream, "intercept", "europe"));
            Assert.False(Investigation.HasClue(intercepted));
            Assert.Equal("europe", intercepted.InspectorRegion);
            Assert.Equal(dream.InspectorDue, intercepted.InspectorDue);
            Assert.False(GameEngine.PreviewAction(intercepted, "intercept", "europe").Ok);
        }

        [Fact]
        public void ConcurrentOccultSearchAndValeVisitDoNotTakeTheSameEvidenceTwice()
        {
            var s = FirstAltar();
            s.InspectorRegion = "oceania";
            s.InspectorDue = s.ElapsedMonths + 1;
            s = Act(s, "allow_inquiry", "oceania");
            s.Regions["oceania"].Threat = new Threat { Kind = "occult", DueMonth = s.InspectorDue, Severity = 1 };
            var next = Load(GameEngine.AdvanceSimulation(s, 1));
            Assert.Single(next.Cthulhu().EvidenceRegions);
            Assert.Empty(s.Cthulhu().EvidenceRegions);
            Assert.Equal(19, next.Regions["oceania"].Site.Progress);
            Assert.NotEmpty(next.InspectorRegion);
            Assert.Equal(next.ElapsedMonths + 12, next.InspectorDue);
        }

        [Fact]
        public void ConfiscationCannotOverdrawAndVerifiedEvidenceSurvivesInterception()
        {
            var s = Act(FirstAltar(), "allow_inquiry", "oceania");
            s.Cthulhu().EvidenceRegions.Add("africa");
            s.Dread = 10;
            s.InspectorDue = s.ElapsedMonths + 1;
            var next = Load(GameEngine.AdvanceSimulation(s, 1));
            Assert.Equal(2, next.Cthulhu().Knowledge);
            Assert.Equal(0, next.Dread);
            var stopped = Act(next, "intercept", next.InspectorRegion);
            Assert.Equal(2, stopped.Cthulhu().Knowledge);
        }

        [Fact]
        public void RejectsInconsistentInvestigationRecords()
        {
            var s = Act(FirstAltar(), "allow_inquiry", "oceania");
            var data = GameStateJson.ToJson(s);
            var clue = (Dictionary<string, object>)data["investigation"];
            clue["diverted"] = true;
            Assert.Null(GameStateJson.FromJson(data));
            clue["diverted"] = false;
            clue["evidence"] = new List<object> { "nowhere" };
            Assert.Null(GameStateJson.FromJson(data));
            data.Remove("investigation");
            Assert.Null(GameStateJson.FromJson(data));
            // A pre-D29 campaign cannot contain a decision from the new story.
            data["legacy"] = true;
            data.Remove("circles");
            data.Remove("containment");
            Assert.Null(GameStateJson.FromJson(data));
        }

        [Fact]
        public void SameSeedCanRaiseAllCirclesOrKeepTheSealUnknown()
        {
            var race = Playthrough.Play("race", "measure-0");
            Assert.True(Stories.Chosen(race, "allow_inquiry"));
            Assert.True(Stories.Chosen(race, "read_wire"));
            Assert.True(Stories.Chosen(race, "let_pass"));
            Assert.Equal(4, race.Cthulhu().Knowledge);
            Assert.Equal(3, Containment.Active(race));
            Assert.Contains("Bell", Stories.Ending(race));
            Assert.True(SaveData.IsGameState(race));
            var secret = Playthrough.Play("secrecy", "measure-0");
            Assert.True(Stories.Chosen(secret, "intercept"));
            Assert.True(secret.Cthulhu().Knowledge < 4);
            Assert.Equal(0, Containment.Active(secret));
            Assert.True(SaveData.IsGameState(secret));
        }
    }
}
