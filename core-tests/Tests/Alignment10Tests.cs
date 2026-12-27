using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Xunit;

namespace Awakening.Core.Tests
{
    public class Alignment10Tests
    {
        static GameState Start(string difficulty = "normal", string seed = "agenda") =>
            GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState(difficulty, seed), "africa").State;
        static GameState Act(GameState s, string id, string region = "africa")
        {
            var result = GameEngine.PerformAction(s, id, region);
            Assert.True(result.Ok, id + " " + result.Message);
            Assert.True(SaveData.IsGameState(GameStateJson.ToJson(result.State)), id + " saves");
            return result.State;
        }
        static string Page(GameState s) => Stories.Current(s)?.Id;
        /// <summary>Answers the pages before <paramref name="stop"/>, each on its first month, without passing time.</summary>
        static GameState Until(string stop, string pact = "refuse_both", string painter = "burn_canvas", string difficulty = "normal")
        {
            var s = Start(difficulty);
            s.Influence = 0;
            foreach (string choice in new[] { pact, "nurse_ward", painter, "yield_names" })
            {
                s.ElapsedMonths = Math.Max(s.ElapsedMonths, Stories.Next(s).Value.month);
                if (Page(s) == stop) return s;
                Derived.Recruit(s.Regions["africa"], 60);
                s = Act(s, choice);
            }
            s.ElapsedMonths = Stories.Next(s).Value.month;
            Assert.Equal(stop, Page(s));
            return s;
        }

        [Fact]
        public void TheFirstCellAnnouncesAPactWithAPortBeyondItsBorders()
        {
            var ports = new HashSet<string>();
            for (int i = 0; i < 40; i++)
            {
                var s = Start(seed: "port-" + i);
                Assert.NotEqual("africa", s.Cthulhu().PactRegion);
                Assert.DoesNotContain(s.Cthulhu().PactRegion, GameData.Regions["africa"].Adjacent);
                Assert.Contains(GameData.Regions[s.Cthulhu().PactRegion].Name, s.Log.Last().Message);
                Assert.Equal(s.Cthulhu().PactRegion, Start(seed: "port-" + i).Cthulhu().PactRegion);
                ports.Add(s.Cthulhu().PactRegion);
            }
            Assert.True(ports.Count > 1);
        }

        [Fact]
        public void ThePactOpensWithThePurseOrAtItsDeadlineAndOneAnswerClosesTheOthers()
        {
            var s = Start();
            Assert.Null(Page(s));
            s.Influence = Balance.PactInfluence;
            Assert.Equal("pact", Page(s));
            s.Influence = 10; s.ElapsedMonths = Balance.PactDeadline - 1;
            Assert.Null(Page(s));
            s.ElapsedMonths++;
            Assert.Equal("pact", Page(s));
            s.Influence = 50;

            var patron = Act(s, "claim_patron");
            Assert.Equal(5, patron.Influence);
            Assert.Equal("celebrity", patron.Regions["africa"].Figure.Kind);
            Assert.Equal(Derived.InfluencePerMonth(s) + Balance.PatronInfluence, Derived.InfluencePerMonth(patron), 9);
            Assert.False(GameEngine.PreviewAction(patron, "seed_shore", "africa").Ok);
            Assert.Equal(Balance.ClosedShoreCost, GameEngine.ExpandCost(patron, s.Cthulhu().PactRegion));
            patron.ElapsedMonths = Balance.ClosedShoreMonths;
            Assert.Equal(30, GameEngine.ExpandCost(patron, s.Cthulhu().PactRegion));

            var shore = Act(s, "seed_shore");
            Assert.Equal(20, shore.Influence);
            Assert.Equal(Balance.ShoreFollowers, shore.Regions[s.Cthulhu().PactRegion].Population.Followers);
            Assert.Equal(s.Awareness + Balance.ShoreAwareness, shore.Awareness);
            Assert.False(GameEngine.PreviewAction(shore, "claim_patron", "africa").Ok);
        }

        [Fact]
        public void AResumedPactWithoutAnEmptyShoreStillOffersThePatronAndRefusal()
        {
            var s = Start();
            foreach (var r in s.Regions.Values) Derived.Recruit(r, 1);
            s.ElapsedMonths = Balance.PactDeadline;
            s.Influence = Balance.PactInfluence;
            s = GameStateJson.FromJson(GameStateJson.ToJson(s));
            Assert.Equal("pact", Page(s));
            Assert.False(GameEngine.PreviewAction(s, "seed_shore", "africa").Ok);
            Assert.True(Stories.PactAnswered(Act(s, "claim_patron")));
            Assert.True(Stories.PactAnswered(Act(s, "refuse_both")));
        }

        [Fact]
        public void AnEmptyPursePaysThePactInFaithfulAndRefusingIsAlwaysOpen()
        {
            var s = Start();
            s.ElapsedMonths = Balance.PactDeadline; s.Influence = 20.7;
            var price = GameEngine.PreviewAction(s, "claim_patron", "africa");
            Assert.Equal(20, price.Influence);
            Assert.Equal(25 * Balance.FleshPerInfluence, price.Followers);
            var paid = Act(s, "claim_patron");
            Assert.Equal(50, Derived.TotalFollowers(paid)); Assert.Equal(50, paid.Telemetry.Sacrificed);
            s.Regions["africa"].Population.Followers = 25;
            Assert.False(GameEngine.PreviewAction(s, "claim_patron", "africa").Ok);
            Assert.False(GameEngine.PreviewAction(s, "seed_shore", "africa").Ok);
            Assert.True(GameEngine.PreviewAction(s, "refuse_both", "africa").Ok);
        }

        [Theory]
        [InlineData("normal", 22, 30, 38, 54)]
        [InlineData("easy", 26, 38, 50, 62)]
        public void TheAgendaArrivesOnTheAnnouncedMonthsWithRoomBetweenPages(string difficulty, params int[] months)
        {
            var s = Start(difficulty);
            s.Influence = 0; s.ElapsedMonths = Balance.PactDeadline;
            s = Act(s, "refuse_both");
            var pages = new[] { ("sleepless_ward", "nurse_ward"), ("painter", "burn_canvas"), ("census", "yield_names"), ("thirteenth_visitor", "seal_door") };
            for (int i = 0; i < pages.Length; i++)
            {
                Derived.Recruit(s.Regions["africa"], 60);
                Assert.Equal(months[i], Stories.Next(s).Value.month);
                s.ElapsedMonths = months[i] - 1;
                Assert.Null(Page(s));
                s.ElapsedMonths++;
                Assert.Equal(pages[i].Item1, Page(s));
                s = Act(s, pages[i].Item2);
            }
            Assert.Null(Stories.Next(s));
        }

        [Fact]
        public void EveryAgendaPageKeepsALegalChoiceForAPoorCult()
        {
            foreach (string page in new[] { "pact", "sleepless_ward", "painter", "census", "thirteenth_visitor" })
            {
                var s = Until(page);
                s.Influence = 0; s.Dread = 0; s.Regions[Stories.Current(s).Region].Population.Followers = 10;
                Assert.Contains(Stories.Current(s).Choices, id => GameEngine.PreviewAction(s, id, Stories.Current(s).Region).Ok);
            }
        }

        [Theory]
        [InlineData("normal", 8)]
        [InlineData("easy", 12)]
        public void SidePagesWaitForThePactAndTheAgendaGap(string difficulty, int gap)
        {
            var s = Start(difficulty);
            s.Influence = 0;
            s.ElapsedMonths = gap;
            s.InspectorRegion = "africa";
            s.InspectorDue = 20;
            s.Awareness = 40;
            Assert.Null(Page(s));
            s.ElapsedMonths = Balance.PactDeadline;
            Assert.Equal("pact", Page(s));
            var answered = Act(s, "refuse_both");
            answered.ElapsedMonths += gap - 1;
            Assert.Null(Page(answered));

            // An older save may already have answered Vale before the pact.
            s.Cthulhu().AgendaMonth = gap;
            s.ActionCounts["bait"] = 1;
            s.Influence = Balance.PactInfluence;
            Assert.Equal(2 * gap, Stories.Next(s).Value.month);
            Assert.Null(Page(s));
            s.ElapsedMonths = 2 * gap;
            Assert.Equal("pact", Page(s));
        }

        [Theory]
        [InlineData("counter")]
        [InlineData("silence")]
        public void AnsweringAPendingThreatPreservesTheLongerSealedDoorRespite(string response)
        {
            var s = Until("thirteenth_visitor");
            s.Influence = 100; s.Dread = 100;
            Director.ScheduleThreat(s, "africa");
            s = Act(s, "seal_door");
            var preview = GameEngine.PreviewAction(s, response, "africa");
            Assert.Equal(Balance.SealedDoorGrace, preview.GraceMonths);
            Assert.Equal(preview.GraceMonths, GameEngine.ThreatGraceLeft(Act(s, response), "africa"));
        }

        [Fact]
        public void TheCensusRemembersTheRefusedPatronAndSilenceBringsVale()
        {
            var spurned = Until("census", "refuse_both");
            Assert.Equal(Balance.CensusWitnessCost, GameEngine.PreviewAction(spurned, "forge_census", "africa").Influence);
            Assert.Contains("testify", Stories.Current(spurned).Text);
            var kept = Until("census", "claim_patron");
            Assert.Equal(25, GameEngine.PreviewAction(kept, "forge_census", "africa").Influence);
            Assert.DoesNotContain("testify", Stories.Current(kept).Text);

            Assert.True(spurned.InspectorDue >= Balance.ValeBurntMonth);
            var silent = Act(spurned, "keep_silent");
            Assert.Equal("africa", silent.InspectorRegion);
            Assert.Equal(silent.ElapsedMonths + 12, silent.InspectorDue);
            var before = Derived.TotalFollowers(spurned);
            Assert.Equal(before - Balance.CensusFollowers, Derived.TotalFollowers(Act(spurned, "yield_names")));
        }

        [Theory]
        [InlineData(110, false, 0, 8)]
        [InlineData(120, true, 97, 100)]
        [InlineData(60, false, 40, 48)]
        public void CensusTransferRecordsBothCellsAndOnlyChargesThePayer(int followers, bool supported, int exposure, int expected)
        {
            var s = Until("census");
            var payer = s.Regions["oceania"];
            Derived.Recruit(payer, followers);
            payer.Exposure = exposure;
            payer.Site = new Site { Invested = true, Progress = 5 };
            var preview = GameEngine.PreviewAction(s, "yield_names", "oceania");
            Assert.True(preview.Ok);
            Assert.Contains((followers - 40) + "/75", preview.Effect);
            Assert.Contains("Africa", preview.Effect);
            var after = Act(s, "yield_names", "oceania");
            var paid = after.Regions["oceania"];
            Assert.Equal(s.Regions["africa"].Population.Followers, after.Regions["africa"].Population.Followers);
            Assert.Equal(s.Regions["africa"].Exposure, after.Regions["africa"].Exposure);
            Assert.Equal(followers - 40, paid.Population.Followers);
            Assert.Equal(Derived.Capacity(payer), Derived.Capacity(paid));
            Assert.Equal(5, paid.Site.Progress);
            Assert.Equal(supported, Derived.Supported(paid));
            Assert.Equal(expected, paid.Exposure);
            Assert.Equal(payer.Madness, paid.Madness);
            Assert.Equal(s.Dread, after.Dread);
            Assert.Equal(s.Awareness, after.Awareness);
            Assert.Contains(after.Log, e => e.Message.Contains("Oceania") && e.Message.Contains("Africa"));
            var save = GameStateJson.ToJson(after);
            var resumed = GameStateJson.FromJson(save);
            Assert.Equal("oceania", resumed.Cthulhu().CensusFrom);
            Assert.Equal("africa", resumed.Cthulhu().CensusFor);
            Assert.False(GameEngine.PerformAction(resumed, "yield_names", "africa").Ok);
            save["censusFor"] = "oceania";
            Assert.False(SaveData.IsGameState(save));
            save.Remove("censusFor");
            Assert.False(SaveData.IsGameState(save));
        }

        [Fact]
        public void CensusRejectsSmallOrScatteredCellsAndKeepsTheOriginalPriceAtHome()
        {
            var s = Until("census");
            var other = s.Regions["oceania"];
            Derived.Recruit(other, 59);
            Assert.False(GameEngine.PerformAction(s, "yield_names", "oceania").Ok);
            Derived.Recruit(other, 1);
            Assert.False(GameEngine.PreviewAction(s, "keep_silent", "oceania").Ok);
            other.Scattered = true;
            other.ScatteredUntil = s.ElapsedMonths + 2;
            Assert.False(GameEngine.PerformAction(s, "yield_names", "oceania").Ok);
            var after = Act(s, "yield_names");
            Assert.Equal(s.Regions["africa"].Exposure, after.Regions["africa"].Exposure);
            Assert.Equal("", after.Cthulhu().CensusFrom);
            Assert.DoesNotContain("censusFor", GameStateJson.ToJson(after).Keys);
            var early = Start();
            Derived.Recruit(early.Regions["oceania"], 120);
            Assert.False(GameEngine.PerformAction(early, "yield_names", "oceania").Ok);
        }

        [Theory]
        [InlineData(110, "70/75 STOP")]
        [InlineData(114.9, "74/75 STOP")]
        [InlineData(115, "75/75")]
        [InlineData(40, "CELL LOST")]
        public void SacrificeForecastMatchesTheImmediateNetRate(double followers, string label)
        {
            var s = Start();
            s.Awareness = 30;
            var r = s.Regions["oceania"];
            Derived.Recruit(r, followers);
            r.Site = new Site { Invested = true, Progress = 5 };
            var p = GameEngine.PreviewAction(s, "sacrifice", "oceania");
            Assert.True(p.Ok);
            Assert.Equal(label, Derived.SupportAfterLoss(r, p.Followers, true));
            Assert.Contains("Net Influence/mo now", p.Effect);
            double rate = Derived.NetIncomeAfterLoss(s, r, p.Followers, p.Awareness);
            Assert.Equal(followers, r.Population.Followers);
            Assert.True(r.Site.Invested);
            var after = Act(s, "sacrifice", "oceania");
            Assert.Equal(Derived.NetInfluencePerMonth(after), rate, 10);
            if (followers > 40) Assert.Equal(0.448, Derived.NetInfluencePerMonth(s) - rate, 10);
        }

        [Fact]
        public void TheVisitorCollectsWhatThePainterWasGiven()
        {
            var inspired = Until("thirteenth_visitor", painter: "inspire");
            Assert.Equal(Derived.TotalFollowers(inspired) - 30, Derived.TotalFollowers(Act(inspired, "open_door")));
            var ordained = Until("thirteenth_visitor", painter: "ordain");
            Assert.Equal(1, Stories.ProphetDread(ordained));
            Assert.Equal(0, Stories.ProphetDread(Act(ordained, "open_door")));
            Assert.Equal(1, Stories.ProphetDread(Act(ordained, "seal_door")));
            var burnt = Until("thirteenth_visitor", painter: "burn_canvas");
            var opened = Act(burnt, "open_door");
            Assert.Equal(burnt.ElapsedMonths + 6, opened.InspectorDue);
            Assert.Equal(Balance.SealedDoorGrace, GameEngine.ThreatGraceLeft(Act(burnt, "seal_door"), "africa"));
        }

        [Fact]
        public void EarlyThreatsComeOneAtATimeWithLongerWarnings()
        {
            Assert.Equal(new[] { 12, 10, 4 }, new[] { "easy", "normal", "hard" }.Select(d => Director.WarningMonths(Start(d))));
            var late = new[] { "easy", "normal", "hard" }.Select(d => { var s = Start(d); s.ElapsedMonths = Balance.EarlyThreatMonths; return Director.WarningMonths(s); });
            Assert.Equal(new[] { 12, 7, 4 }, late);
            int seen = 0;
            for (int i = 0; i < 40; i++)
            {
                var s = Start("hard", "one-" + i);
                foreach (var r in s.Regions.Values) { r.Population.Followers = 200; r.Exposure = 90; }
                while (s.ElapsedMonths < Balance.SingleThreatMonths - 1)
                {
                    foreach (var r in s.Regions.Values) r.Exposure = 90;
                    s = GameEngine.AdvanceSimulation(s, 1);
                    int pending = s.Regions.Values.Count(r => r.Threat != null);
                    Assert.True(pending <= 1);
                    seen += pending;
                }
            }
            Assert.True(seen > 0);
        }

        [Fact]
        public void OmensComeOnceAYearFromMonthSixtyAndAreAlwaysUsable()
        {
            int figures = 0;
            for (int i = 0; i < 20; i++)
            {
                var s = Start("normal", "omen-" + i);
                s.Influence = 0;
                while (s.ElapsedMonths < 150)
                {
                    int before = s.NextLogId;
                    s = GameEngine.AdvanceSimulation(s, 1);
                    var opened = s.Regions.Values.Where(r => r.Opportunity != null && r.Opportunity.ExpiresMonth == s.ElapsedMonths + 8).ToList();
                    Assert.True(opened.Count <= 1);
                    if (opened.Count == 0) continue;
                    Assert.True(s.ElapsedMonths >= Balance.OmenMonth && s.ElapsedMonths % Balance.OmenInterval == 0);
                    Assert.NotEqual("eclipse", opened[0].Opportunity.Kind); // No site was ever funded.
                    if (opened[0].Opportunity.Kind != "nightmare") { figures++; Assert.True(Director.Means(s) >= 45); }
                }
            }
            Assert.True(figures > 0);
            var poor = Start(); poor.Influence = 0;
            Assert.Equal(6 * Derived.NetInfluencePerMonth(poor), Director.Means(poor)); // Emptying the purse hides nothing.
        }

        [Fact]
        public void SavesRejectImpossibleAgendaValues()
        {
            var s = Until("census");
            Assert.True(SaveData.IsGameState(GameStateJson.ToJson(s)));
            foreach (var (key, value) in new (string, object)[] { ("pactRegion", ""), ("pactRegion", "atlantis"), ("patron", Stories.Patrons.Length), ("agendaMonth", s.ElapsedMonths + 1) })
            {
                var json = GameStateJson.ToJson(s);
                json[key] = value;
                Assert.False(SaveData.IsGameState(json), key + "=" + value);
            }
        }
    }
}
