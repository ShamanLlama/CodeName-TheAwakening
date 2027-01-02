using System;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Xunit;

namespace Awakening.Core.Tests
{
    public class ContainmentTests
    {
        static GameState Race(int rite = 4)
        {
            var s = CthulhuRite.StartAwakening(EngineTests.Ready(210)).State;
            s.InspectorDue = 230;
            foreach (var id in GameData.RegionIds) s.Regions[id].ThreatGraceUntil = 224;
            var p = s.Cthulhu();
            p.RelicRegion = "africa";
            s.ActionCounts["allow_inquiry"] = s.ActionCounts["read_wire"] = s.ActionCounts["let_pass"] = 1;
            p.EvidenceRegions.AddRange(new[] { "africa", "europe", "africa", "east_asia" });
            foreach (var id in new[] { "europe", "africa", "east_asia" })
                p.CircleProgress[Array.IndexOf(GameData.RegionIds, id)] = Containment.Months;
            p.FinalProgress = rite;
            p.Containment = 30;
            return s;
        }

        static GameState Before(int month)
        {
            var s = Race();
            s.ElapsedMonths = month;
            s.Status = "playing";
            foreach (var entry in s.Log) entry.Month = month;
            s.Cthulhu().RiteSites.Clear();
            s.Cthulhu().Containment = s.Cthulhu().FinalProgress = 0;
            return s;
        }

        [Theory]
        [InlineData(4, false, "contained", 216, 48)]
        [InlineData(4, true, "awakened", 218, 46)]
        [InlineData(6, false, "awakened", 216, 48)]
        [InlineData(7, false, "awakened", 215, 45)]
        [InlineData(7, true, "awakened", 215, 40)]
        public void TheSealCanBeStoppedOrOutrun(int rite, bool interrupt, string reason, int end, int points)
        {
            var s = Race(rite);
            Assert.Equal(216, Containment.FinishMonth(s));
            if (interrupt)
            {
                var next = GameEngine.PerformAction(s, "sabotage", "east_asia");
                Assert.True(next.Ok, next.Message);
                Assert.Equal(216, Containment.FinishMonth(s));
                Assert.Equal(219, Containment.FinishMonth(next.State));
                Assert.Equal(s.Dread - 30, next.State.Dread);
                Assert.False(GameEngine.PerformAction(next.State, "sabotage", "east_asia").Ok);
                s = GameStateJson.FromJson(GameStateJson.ToJson(next.State));
                Assert.NotNull(s);
            }
            var result = GameEngine.AdvanceSimulation(s, 14);
            Assert.Equal(reason, result.ResultCode);
            Assert.Equal(end, result.ElapsedMonths);
            Assert.Equal(points, result.Cthulhu().Containment);
            Assert.True(SaveData.IsGameState(result));
        }

        [Fact]
        public void SuspensionsDoNotEraseProgressAndAClosedCircleResumesAfterEightClosings()
        {
            var s = GameEngine.PerformAction(Race(0), "sabotage", "europe").State;
            var at218 = GameEngine.AdvanceSimulation(s, 8);
            Assert.Equal(46, at218.Cthulhu().Containment);
            Assert.Equal("contained", GameEngine.AdvanceSimulation(at218, 1).ResultCode);
        }

        [Fact]
        public void TheLodgesRunEvenBeforeTheCultStartsAndCannotWinEarly()
        {
            var s = Before(199);
            s = GameEngine.AdvanceSimulation(s, 1);
            Assert.Equal(0, s.Cthulhu().Containment);
            Assert.Equal(216, Containment.FinishMonth(s));
            Assert.NotNull(GameStateJson.FromJson(GameStateJson.ToJson(s)));
            var forged = GameStateJson.ToJson(s);
            forged["containment"] = 1;
            Assert.Null(GameStateJson.FromJson(forged));
            s.Cthulhu().SuspendedUntil[Array.IndexOf(GameData.RegionIds, "europe")] = 224;
            Assert.Equal(224, Containment.FinishMonth(s));
            Assert.Equal("contained", GameEngine.AdvanceSimulation(s, 24).ResultCode);
            s.Cthulhu().SuspendedUntil[Array.IndexOf(GameData.RegionIds, "africa")] = 224;
            Assert.Equal(-1, Containment.FinishMonth(s));
            Assert.Equal("deadline", GameEngine.AdvanceSimulation(s, 24).ResultCode);
        }

        [Fact]
        public void AnAltarKeptBeforeAlignmentHoldsBackTheSeal()
        {
            // A ready altar keeps the vigil each month until alignment opens, and never after.
            var s = Before(150);
            s = GameEngine.AdvanceSimulation(s, 50);
            Assert.Equal(50, s.Cthulhu().Vigil);
            Assert.Equal(8, Containment.Held(s));
            // 48 points at three a month would close at 216. Eight points held back: 219.
            Assert.Equal(219, Containment.FinishMonth(s));
            Assert.Contains("8 held back", Containment.Report(s));

            s = GameStateJson.FromJson(GameStateJson.ToJson(s));
            Assert.Equal(50, s.Cthulhu().Vigil);
            s = GameEngine.AdvanceSimulation(s, 3);
            Assert.Equal(1, s.Cthulhu().Containment);
            Assert.Equal(2, s.Cthulhu().Vigil);
            Assert.Equal(219, Containment.FinishMonth(s));
            var forged = GameStateJson.ToJson(s);
            forged["vigil"] = Containment.VigilMonths;
            Assert.Null(GameStateJson.FromJson(forged));
            s = GameEngine.AdvanceSimulation(s, 20);
            Assert.Equal("contained", s.ResultCode);
            Assert.Equal(219, s.ElapsedMonths);
        }

        [Fact]
        public void ThreeAltarsKeptBeforeAlignmentPutTheRiteAhead()
        {
            var s = GameEngine.AdvanceSimulation(Before(150), 23);
            Assert.Equal(23, s.Cthulhu().Watch);
            Assert.Equal(2, CthulhuRite.HeadStart(s));
            // Losing an altar costs the unfinished months and keeps those already earned.
            string altar = Stories.Altar(s);
            var broken = s.Clone();
            broken.Regions[altar].Site = new Site();
            foreach (var id in GameData.RegionIds)
                if (id != altar && Derived.ReadySites(broken) >= Balance.RequiredSites) broken.Regions[id].Site = new Site();
            broken = GameEngine.AdvanceSimulation(broken, 1);
            Assert.Equal(16, broken.Cthulhu().Watch);
            Assert.Contains(broken.Log, e => e.Message.Contains("7 months are lost"));

            s = GameEngine.AdvanceSimulation(s, 27);
            Assert.Equal(CthulhuRite.FullWatch, s.Cthulhu().Watch);
            Assert.Equal(Balance.Deadline - 9, CthulhuRite.LatestStart(s));
            s.Dread = 100;
            s = CthulhuRite.StartAwakening(s).State;
            Assert.Equal("awakening", s.Status);
            Assert.Equal((3, 12), (s.Cthulhu().FinalProgress, s.Cthulhu().RiteMonthsRequired));
            Assert.Equal(1, Stories.Phase(s));
            s = GameStateJson.FromJson(GameStateJson.ToJson(s));
            Assert.Equal(CthulhuRite.FullWatch, s.Cthulhu().Watch);

            // The head start counts once: nine months fit from 215 and no later.
            s.ElapsedMonths = 215;
            Assert.True(Forecast.Margin(s).Fits);
            s.ElapsedMonths = 216;
            Assert.False(Forecast.Margin(s).Fits);
        }

        [Fact]
        public void TheWatchIsOptionalInSavesAndNeverReachesLegacyCampaigns()
        {
            var s = Before(150);
            var old = GameStateJson.ToJson(s);
            Assert.False(old.ContainsKey("watch"));
            Assert.NotNull(GameStateJson.FromJson(old));
            foreach (int forged in new[] { 0, CthulhuRite.FullWatch + 1 })
            {
                old["watch"] = forged;
                Assert.Null(GameStateJson.FromJson(old));
            }
            s.Cthulhu().Legacy = true;
            Assert.Equal(0, GameEngine.AdvanceSimulation(s, 50).Cthulhu().Watch);
        }

        [Fact]
        public void TheWatchShortensTheProcessionByTwoMonthsAtMost()
        {
            var s = Before(199);
            s.Cthulhu().Watch = CthulhuRite.FullWatch;
            Assert.Equal((3, 9), (CthulhuRite.HeadStart(s), CthulhuRite.MonthsToHold(s)));
            s.Talents.Add("great_procession");
            foreach (var id in GameData.RegionIds.Take(Balance.ProcessionPublicRegions))
            {
                s.Regions[id].Public = true;
                s.Regions[id].Population.Followers = Math.Max(50, s.Regions[id].Population.Followers);
            }
            Assert.Equal((2, 6), (CthulhuRite.HeadStart(s), CthulhuRite.MonthsToHold(s)));
        }

        [Fact]
        public void NoAltarNoVigil()
        {
            var s = Before(150);
            foreach (var r in s.Regions.Values) r.Site = new Site();
            Assert.Equal(0, GameEngine.AdvanceSimulation(s, 50).Cthulhu().Vigil);
        }

        [Fact]
        public void DiscoverySelectsDistinctRegionsAndWaitsForTheTranslation()
        {
            var s = Race();
            s.ElapsedMonths = 150; s.Status = "playing";
            var p = s.Cthulhu();
            p.RiteSites.Clear();
            p.Containment = p.FinalProgress = 0;
            Array.Fill(p.CircleProgress, -1);
            s.ActionCounts.Remove("let_pass");
            s = GameEngine.AdvanceSimulation(s, 25);
            Assert.Equal(2, Containment.Active(s));
            Assert.Equal(18, Containment.Progress(s, "europe"));
            Assert.Equal(24, Containment.Progress(s, "africa"));
            Assert.Equal(24, Containment.Progress(s, "east_asia"));
            var page = Stories.Current(s);
            Assert.Equal("translation", page?.Id);
            var pass = GameEngine.PerformAction(s, "let_pass", page.Region);
            Assert.True(pass.Ok);
            Assert.Equal(3, Containment.Active(GameEngine.AdvanceSimulation(pass.State, 6)));
            var stop = GameEngine.PerformAction(s, "take_manuscript", page.Region);
            Assert.True(stop.Ok, stop.Message);
            Assert.Equal(2, Containment.Active(GameEngine.AdvanceSimulation(stop.State, 6)));
        }
    }
}
