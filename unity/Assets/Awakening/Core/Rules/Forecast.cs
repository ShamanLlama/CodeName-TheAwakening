using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Awakening.Core.Rules
{
    public static class Forecast
    {
        static string F(string text, params object[] args) => string.Format(CultureInfo.InvariantCulture, text, args);
        public static RitualForecast Ritual(GameState state)
        {
            if (GameEngine.IsOver(state)) return new RitualForecast { Urgent = false, Message = state.ResultReason ?? "Run complete." };
            if (!state.God.Victory.UsesRite) return new RitualForecast { Message = state.God.Victory.Goal(state) };
            var result = Timetable(state);
            int huntIn = Balance.PreparationMonths - state.ElapsedMonths;
            if (huntIn <= 0) result.Message += " The world hunts ritual sites; keep Influence and Dread to answer it.";
            else if (huntIn <= Balance.FinaleWarningMonths) result.Message += F(" Threats against ritual sites intensify in {0} months.", huntIn);
            if (Derived.NetInfluencePerMonth(state) < 0)
            {
                result.Urgent = true;
                result.Message += " Site upkeep exceeds income.";
            }
            return result;
        }
        // Gathering and upkeep precede site progress. A finished altar must still wait for that tick.
        static int MonthsToReady(GameState s, RegionState r, int preparation)
        {
            int hidden = r.Scattered ? Math.Max(0, r.ScatteredUntil - s.ElapsedMonths) : 0;
            if (!r.Site.Invested) return hidden + preparation;
            int delay = Math.Max(0, hidden - 1);
            return delay + Math.Max(preparation, r.Scattered || r.Site.Dormant ? 1 : 0);
        }
        /// <summary>
        /// The final rite's margin. EarliestStart and Margin assume each funded site keeps progressing with no acceleration.
        /// Fits is the optimistic test used to allow conceding: it counts affordable repairs, available visions, eclipses and secret figures
        /// and new sites, talent purchases and public worship available this month, but not future omens.
        /// </summary>
        public static RiteMargin Margin(GameState state)
        {
            if (!state.God.Victory.UsesRite) return new RiteMargin { Fits = !state.God.Victory.CanConcede(state) };
            int siteMonths = GameEngine.SiteMonths(state);
            var result = new RiteMargin { LatestStart = CthulhuRite.LatestStart(state), EarliestStart = -1, Started = state.Status == "awakening" };
            var best = new List<int>();
            foreach (string id in GameData.RegionIds)
            {
                var r = state.Regions[id];
                if (r.Site.Invested)
                {
                    int left = Math.Max(0, siteMonths - r.Site.Progress);
                    result.Sites.Add(new SiteMargin
                    {
                        Region = id, MonthsLeft = MonthsToReady(state, r, left), Supported = Derived.Supported(r), Scattered = r.Scattered,
                        Followers = (int)Math.Floor(r.Population.Followers), Required = (int)Derived.SiteRequirement(r)
                    });
                    int acceleration = left > 0 ? state.God.SiteAcceleration(state, id) : 0;
                    int preparation = Quickened(r, Math.Max(0, left - GameEngine.Acceleration(r) - acceleration));
                    best.Add(MonthsToReady(state, r, preparation));
                }
                else best.Add(MonthsToReady(state, r, NewSiteMonths(state, r)));
            }
            result.Sites = result.Sites.OrderBy(site => site.MonthsLeft).ToList();
            if (result.Sites.Count >= Balance.RequiredSites)
            {
                result.EarliestStart = Math.Max(Balance.PreparationMonths, state.ElapsedMonths + result.Sites[Balance.RequiredSites - 1].MonthsLeft);
                result.Margin = result.LatestStart - result.EarliestStart;
            }
            if (GameEngine.IsOver(state)) result.Fits = state.Status == "won";
            else if (result.Started) result.Fits = state.ElapsedMonths + state.Cthulhu().RiteMonthsRequired - state.Cthulhu().FinalProgress <= Balance.Deadline;
            else
            {
                best.Sort();
                int start = Math.Max(Balance.PreparationMonths, state.ElapsedMonths + best[Balance.RequiredSites - 1]);
                // The talent and public worship must be acquired before the shorter deadline applies.
                if (start > result.LatestStart) result.ProcessionInfluenceShortfall = CthulhuRite.ProcessionShortfall(state, start);
                result.Fits = start <= result.LatestStart || result.NeedsProcession;
            }
            return result;
        }
        /// <summary>Earliest preparation if current Madness holds and available bonuses are used.</summary>
        public static int NewSiteMonths(GameState state, RegionState r) =>
            Quickened(r, GameEngine.SiteMonths(state) - GameEngine.Acceleration(r));

        // Use the same additions as the simulation. A division rounded up at 0.84 + 0.16 would add a month.
        static int Quickened(RegionState r, int months)
        {
            if (r.Madness <= 0 || r.Population.Followers <= 0) return months;
            double credit = r.Site.Quickening, haste = r.Madness / Balance.MadnessQuickenFull;
            int elapsed = 0;
            while (months > 0)
            {
                elapsed++;
                months -= GameEngine.EarnBonusMonth(ref credit, haste) ? 2 : 1;
            }
            return elapsed;
        }
        /// <summary>
        /// The final rite as data (alignment-6). Advancing assumes nothing else happens before the month passes: cells whose
        /// scattering ends then count again. Blockers are listed only while the rite is under way and halted: the sites that
        /// carried it when it began, and any other prepared site, that do not count now.
        /// </summary>
        public static RiteStatus Rite(GameState state)
        {
            if (!state.God.Victory.UsesRite) return new RiteStatus();
            var result = new RiteStatus { Started = CthulhuRite.Started(state), Progress = state.Cthulhu().FinalProgress, Required = CthulhuRite.RiteMonthsFor(state) };
            if (state.Status != "awakening") return result;
            var reasons = new List<RiteBlocker>();
            int counting = 0;
            foreach (string id in GameData.RegionIds)
            {
                var r = state.Regions[id];
                bool candidate = state.Cthulhu().RiteSites.Contains(id) || r.Site.Invested && r.Site.Progress >= GameEngine.SiteMonths(state);
                if (!candidate) continue;
                string reason = BlockReason(state, r);
                if (reason == null) counting++;
                else reasons.Add(new RiteBlocker { Region = id, Reason = reason });
            }
            result.Advancing = counting >= Balance.RequiredSites && state.Cthulhu().FinalProgress < state.Cthulhu().RiteMonthsRequired;
            if (counting < Balance.RequiredSites) result.Blockers = reasons;
            return result;
        }
        /// <summary>Why this site will not count next month; null when it will.</summary>
        static string BlockReason(GameState state, RegionState r)
        {
            if (!r.Site.Invested) return "destroyed";
            if (r.Site.Dormant) return "dormant";
            if (r.Scattered && r.ScatteredUntil > state.ElapsedMonths + 1) return "scattered";
            if (r.Population.Followers < Derived.SiteRequirement(r)) return "unsupported";
            if (r.Site.Progress < GameEngine.SiteMonths(state)) return "unprepared";
            return null;
        }
        static RitualForecast Timetable(GameState state)
        {
            int ready = Derived.ReadySites(state);
            int riteMonths = CthulhuRite.MonthsToHold(state);
            if (state.Status == "awakening")
            {
                int remaining = state.Cthulhu().RiteMonthsRequired - state.Cthulhu().FinalProgress;
                int left = Balance.Deadline - state.ElapsedMonths;
                return new RitualForecast { Urgent = ready < Balance.RequiredSites || left <= remaining,
                    Message = F("Final rite: {0} supported months needed; {1} months remain.", remaining, left) + (ready < Balance.RequiredSites ? " Restore three supported sites now." : "") };
            }
            var margin = Margin(state);
            if (margin.ProcessionInfluenceShortfall is int missing)
                return new RitualForecast { Urgent = true, Message = CthulhuRite.ProcessionAdvice(state, missing) };
            if (margin.Sites.Count >= Balance.RequiredSites)
            {
                int preparation = margin.Sites[Balance.RequiredSites - 1].MonthsLeft;
                int unsupported = margin.Sites.Count(site => !site.Supported);
                bool aligned = state.Status == "alignment" && ready >= Balance.RequiredSites;
                if (aligned)
                {
                    string reason = CthulhuRite.AwakeningReason(state);
                    if (reason.Length != 0) return new RitualForecast { Urgent = true, Message = reason };
                }
                string message;
                if (margin.Margin < 0)
                    message = F("Preparation is too late: these sites need {0} months, then the final rite needs {2}. Accelerate preparation or the window closes {1} months too soon.", preparation, -margin.Margin, riteMonths);
                else
                    message = (aligned ? "The stars are right — begin the final rite. " : F("Funded sites need up to {0} more preparation months. ", preparation))
                        + F("The final rite needs {0} months and {1} Dread.", riteMonths, Balance.FinalDread) + (unsupported != 0 ? F(" Restore follower support at {0} site(s).", unsupported) : "");
                return new RitualForecast { Urgent = margin.Margin < 0 || unsupported > 0 || state.ElapsedMonths >= Balance.PreparationMonths, Message = message };
            }
            int monthsLeft = GameEngine.LatestSiteStart(state) - state.ElapsedMonths;
            string timing = monthsLeft >= 0 ? (monthsLeft <= 24 ? "Only " : "") + F("{0} months left to start new sites without acceleration. ", monthsLeft) : "New sites now need acceleration to finish in time. ";
            return new RitualForecast { Urgent = monthsLeft <= 24, Message = F("Fund {0} more ritual site(s). ", Balance.RequiredSites - margin.Sites.Count) + timing + F("Allow {0} months of preparation plus {1} for the final rite.", GameEngine.SiteMonths(state), riteMonths) };
        }
    }
}
