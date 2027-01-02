using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Awakening.Core.Rules
{
    public static class Director
    {
        static string F(string text, params object[] args) => string.Format(CultureInfo.InvariantCulture, text, args);
        public static double Random(GameState state)
        {
            var value = Rng.Next(state.RngState);
            state.RngState = value.State;
            return value.Value;
        }
        /// <summary>Months to answer a new threat before talents and ministers: longer on Easy and in Normal's first years (alignment-10).</summary>
        public static int WarningMonths(GameState state) => Balance.ThreatWarningMonths + GameData.Difficulties[state.Difficulty].Warning
            + (state.ElapsedMonths < Balance.EarlyThreatMonths && state.Difficulty == "normal" ? Balance.EarlyThreatWarning : 0);
        public static void ScheduleThreat(GameState state, string id, bool ritual = false, int minimumSeverity = 1)
        {
            var r = state.Regions[id];
            if (r.Threat != null || r.Population.Followers <= 0) return;
            int warning = WarningMonths(state)
                + (GameEngine.HasTalent(state, "quiet_friends") ? Balance.QuietFriendsWarning : 0)
                + (r.Figure != null && r.Figure.Kind == "politician" && !r.Figure.Revealed ? 2 : 0);
            // alignment-7: high Madness draws occultists to a hidden cell that has no site.
            string kind = ritual || r.Site.Invested ? "occult" : r.Public ? "raid" : GameEngine.MadnessHigh(r) ? "occult" : "investigation";
            int severity = (int)Derived.ClampPct(1 + Math.Floor((r.Exposure + state.Awareness) / 60.0), minimumSeverity, 3);
            r.Threat = new Threat { Kind = kind, DueMonth = state.ElapsedMonths + warning, Severity = severity };
            Derived.AddLog(state, GameData.ThreatNames[kind] + " in " + GameData.Regions[id].Name + F(". Respond within {0} months. If ignored: ", warning) + Threats.Describe(state, r));
        }
        public static void ResolveWorld(GameState state)
        {
            foreach (string id in GameData.RegionIds)
            {
                var r = state.Regions[id];
                string regionName = GameData.Regions[id].Name;
                if (r.Opportunity != null && r.Opportunity.ExpiresMonth <= state.ElapsedMonths)
                {
                    Derived.AddLog(state, GameData.OpportunityNames[r.Opportunity.Kind] + " passes in " + regionName + ".");
                    r.Opportunity = null;
                }
                if (r.Threat != null && r.Threat.DueMonth <= state.ElapsedMonths)
                {
                    var threat = r.Threat;
                    if (threat.Kind == "occult")
                    {
                        // A joint search at the same address produces a single piece of evidence.
                        if (Investigation.HasClue(state) && state.InspectorRegion == id && state.InspectorDue == state.ElapsedMonths)
                        {
                            Investigation.Intercept(state);
                            // Vale joined this search. His next appointment is still scheduled in Tick.
                            state.InspectorRegion = "";
                        }
                        Investigation.Verify(state, id, "occult inquiry");
                    }
                    var c = Threats.Consequences(state, r);
                    double loss = Derived.LoseFollowers(r, c.Followers);
                    state.Telemetry.RaidLosses += loss;
                    if (threat.Kind == "occult" && r.Site.Invested)
                    {
                        r.Site.Progress -= c.PreparationLost;
                        // Restore the site can buy back the latest loss; an older one is forgotten.
                        if (c.PreparationLost > 0) r.Site.Recoverable = c.PreparationLost;
                    }
                    r.Exposure = Derived.ClampPct(r.Exposure + 5);
                    state.Awareness = Derived.ClampPct(state.Awareness + c.AwarenessAdded);
                    r.Threat = null;
                    string detail = "";
                    if (c.DestroysCell) detail = state.God.Victory.UsesRite ? " The cell and any ritual site are destroyed." : " The cell is destroyed.";
                    else if (c.PreparationLost != 0) detail = F(" Ritual loses {0} preparation months.", c.PreparationLost);
                    if (!c.DestroysCell && c.InterruptsSite) detail += " Ritual support is interrupted.";
                    if (c.AwarenessAdded > 0) detail += " The blow makes the papers: +" + Js.Num(Math.Round(c.AwarenessAdded, 2)) + " world awareness.";
                    if (GameEngine.HasTalent(state, "martyrs") && loss > 0)
                    {
                        double before = state.Dread;
                        GameEngine.GrantDread(state, Js.RoundHalfUp(loss * Balance.MartyrDreadPerFollower));
                        GameEngine.AddYield(state, "martyrs", state.Dread - before);
                        if (state.Dread > before) detail += " The martyrs feed the dark: +" + Js.Fixed(state.Dread - before, 0) + " Dread.";
                        // The hunters have their bodies: a cell left to them buys quiet for the altars beside it.
                        var spared = GameData.Regions[id].Adjacent.Select(near => state.Regions[near]).Where(near => near.Population.Followers > 0).ToList();
                        foreach (var near in spared) near.ThreatGraceUntil = Math.Max(near.ThreatGraceUntil, state.ElapsedMonths + Balance.MartyrGraceMonths);
                        if (spared.Count > 0) detail += F(" The hunters are sated: neighbouring cells draw no new threat for {0} months.", Balance.MartyrGraceMonths);
                    }
                    if (GameEngine.HasTalent(state, "scapegoats") && state.Awareness > 0)
                    {
                        double before = state.Awareness;
                        state.Awareness = Derived.ClampPct(state.Awareness - Balance.ScapegoatSeverityAwareness * threat.Severity);
                        GameEngine.AddYield(state, "scapegoats", before - state.Awareness);
                        detail += " Scapegoats take the blame: −" + Js.Fixed(before - state.Awareness, 0) + " world awareness.";
                    }
                    Derived.AddLog(state, regionName + " loses " + Js.Fixed(loss, 0) + " followers to " + threat.Kind + "; income −" + Js.Fixed(c.IncomeLost, 2) + "/month." + detail);
                }
            }
        }
        public static bool SiteHunt(GameState state) => state.God.Victory.UsesRite && state.ElapsedMonths >= Balance.PreparationMonths;
        /// <summary>Chance that this region's cell draws a threat at the next random roll.</summary>
        public static double ThreatPressure(GameState state, string id)
        {
            var r = state.Regions[id];
            bool hunt = SiteHunt(state);
            double believers = r.Population.Believers / Math.Max(1.0, Derived.LivePopulation(r));
            return (0.02 + r.Exposure / 500.0 + (r.Public ? 0.1 : 0.0) + (r.Site.Invested ? 0.12 : 0.0) + (hunt && r.Site.Invested ? Balance.FinaleSitePressure : 0.0)
                + state.Awareness / 1500.0 + believers * 0.15 + r.Madness / Balance.MadnessPressureDivisor + (state.ElapsedMonths >= Balance.MidgamePressureMonth ? Balance.MidgamePressure : 0.0))
                * GameData.Difficulties[state.Difficulty].Pressure * state.God.PressureFactor(GameData.Regions[id]);
        }
        public static void Tick(GameState state)
        {
            Inspector.Tick(state);
            if (state.God.Victory.UsesRite && state.ElapsedMonths == Balance.PreparationMonths - Balance.FinaleWarningMonths)
                Derived.AddLog(state, F("The world senses the coming alignment. In {0} months threats against ritual sites will intensify; keep Influence in reserve.", Balance.FinaleWarningMonths));
            int interval = state.Difficulty == "normal" && !SiteHunt(state)
                ? Balance.NormalPreparationThreatMonths : Balance.ThreatRollMonths;
            if (state.ElapsedMonths % interval == 0)
            {
                var struck = new List<(string id, double pressure)>();
                foreach (string id in GameData.RegionIds)
                {
                    var r = state.Regions[id];
                    if (r.Population.Followers <= 0 || r.Threat != null || r.Scattered || state.ElapsedMonths < r.ThreatGraceUntil) continue;
                    double pressure = ThreatPressure(state, id);
                    if (Random(state) < pressure) struck.Add((id, pressure));
                }
                if (state.ElapsedMonths < Balance.SingleThreatMonths && struck.Count > 0)
                {
                    // alignment-10: the first years bring one threat at a time, where the cult is most exposed.
                    bool pending = GameData.RegionIds.Any(id => state.Regions[id].Threat != null);
                    struck = pending ? struck.Take(0).ToList() : struck.OrderByDescending(hit => hit.pressure).Take(1).ToList();
                }
                foreach (var hit in struck) ScheduleThreat(state, hit.id);
            }
            if (state.ElapsedMonths >= Balance.OmenMonth && state.ElapsedMonths % Balance.OmenInterval == 0) Omen(state);
        }
        /// <summary>
        /// One omen a year once the first pages are behind, always one the cult can use (alignment-10): the kinds take
        /// turns and an unusable one is passed over. Chance only picks the region.
        /// </summary>
        static void Omen(GameState state)
        {
            string[] Cells(Func<RegionState, bool> fits) => GameData.RegionIds.Where(id =>
                Derived.Present(state.Regions[id]) && state.Regions[id].Opportunity == null && fits(state.Regions[id])).ToArray();
            string figure = state.InspectorRegion != "" || state.Awareness >= 25 ? "politician" : "celebrity";
            bool affords = state.ElapsedMonths < Balance.FigureUntil && Means(state) >= GameData.Actions["convert"].Influence;
            var turns = new (string kind, string[] cells)[]
            {
                ("eclipse", Cells(r => r.Site.Invested && GameEngine.SiteMonths(state) - r.Site.Progress >= 8)),
                (figure, affords ? Cells(r => r.Figure == null) : new string[0]),
                ("nightmare", Cells(r => true)),
            };
            int turn = state.ElapsedMonths / Balance.OmenInterval;
            for (int i = 0; i < turns.Length; i++)
            {
                var (kind, cells) = turns[(turn + i) % turns.Length];
                if (cells.Length == 0) continue;
                string id = cells[(int)Math.Floor(Random(state) * cells.Length)];
                state.Regions[id].Opportunity = new Opportunity { Kind = kind, ExpiresMonth = state.ElapsedMonths + 8 };
                Derived.AddLog(state, GameData.OpportunityNames[kind] + " in " + GameData.Regions[id].Name + ". Opportunity lasts 8 months.");
                return;
            }
        }
        /// <summary>What the cult can muster: its purse or six months of income, so emptying the purse hides nothing.</summary>
        public static double Means(GameState state) => Math.Max(state.Influence, 6 * Derived.NetInfluencePerMonth(state));
    }
}
