using System;
using System.Linq;
using static Awakening.Core.Rules.GameEngine;

namespace Awakening.Core.Rules
{
    /// <summary>Cthulhu wins only at the monthly reckoning, even if an offering completed the chant.</summary>
    public sealed class CthulhuRite : VictoryCondition
    {
        public override string Title => "The final rite";
        public override string Goal(GameState s) => s.Status == "playing" && s.ElapsedMonths == 0
            ? F("The alignment is {0} months away.", Balance.PreparationMonths) : Forecast.Ritual(s).Message;
        public override string VictoryReason => "Three surviving ritual sites opened the way. Cthulhu awakens.";
        public override string AwarenessReason => "The world knows. Every cell is hunted and the rite dies with them.";
        public override string DeadlineReason(GameState s) =>
            F("The alignment has passed. {0}/3 sites supported; final rite {1}/{2} months.", Derived.ReadySites(s), s.Cthulhu().FinalProgress, RiteMonthsFor(s));
        public override string ConcededReason => "The cult lets the stars pass unanswered. Its cells scatter into rumor, and in R'lyeh the dreamer sleeps on.";
        public override bool CanConcede(GameState s) => s.Status != "awakening" && !Forecast.Margin(s).Fits;
        public override bool CheckAfterCommands => false;

        public override void AdvanceMonth(GameState s)
        {
            Containment.Advance(s);
            if (InProcession(s)) s.Awareness = Derived.ClampPct(s.Awareness + Balance.ProcessionAwareness * ProcessionRegions(s));
            if (s.Status == "awakening" && Derived.ReadySites(s) >= Balance.RequiredSites)
                s.Cthulhu().FinalProgress = Math.Min(s.Cthulhu().RiteMonthsRequired, s.Cthulhu().FinalProgress + 1);
        }

        public override bool IsSatisfied(GameState s) =>
            (s.Status == "awakening" || s.Status == "won") && s.Cthulhu().FinalProgress >= s.Cthulhu().RiteMonthsRequired
                && Derived.ReadySites(s) >= Balance.RequiredSites;

        public override void AfterWorldTick(GameState s)
        {
            if (s.ElapsedMonths != Balance.PreparationMonths) return;
            s.Status = "alignment";
            s.Speed = 0;
            Derived.AddLog(s, F("The stars align. Time is paused. You have {0} months to complete the awakening.", Balance.AlignmentMonths));
        }

        // ---- The final rite (alignment-6) ----
        /// <summary>Regions with a cell that worships in public now.</summary>
        public static int ProcessionRegions(GameState s) => GameData.RegionIds.Count(id => s.Regions[id].Public && s.Regions[id].Population.Followers > 0);
        static int MissingPublicRegions(GameState s) => Math.Max(0, Balance.ProcessionPublicRegions - ProcessionRegions(s));
        internal static bool Started(GameState s) => s.Status == "awakening" || IsOver(s) && s.Cthulhu().RiteSites.Count > 0;
        /// <summary>Months the final rite needs: fixed once begun; before that, what it would need if begun now.</summary>
        public static int RiteMonthsFor(GameState s)
        {
            if (Started(s)) return s.Cthulhu().RiteMonthsRequired;
            return HasTalent(s, "great_procession") && MissingPublicRegions(s) == 0 ? Balance.ProcessionRiteMonths : Balance.FinalMonths;
        }
        /// <summary>Unbroken months with three ready altars before alignment that put the rite one month ahead, and the most that count.</summary>
        public const int WatchMonths = 8, FullWatch = Balance.FinalMonths / 4 * WatchMonths;
        /// <summary>Most months the watch can put the rite ahead: a quarter of it, so its first phase is always played.</summary>
        public static int MaxHeadStart(GameState s) => RiteMonthsFor(s) / 4;
        static int HeadStart(GameState s, int required) => Math.Min(required / 4, s.Cthulhu().Watch / WatchMonths);
        public static int HeadStart(GameState s) => HeadStart(s, RiteMonthsFor(s));
        /// <summary>Supported months the rite asks for once begun, after the watch's head start.</summary>
        public static int MonthsToHold(GameState s) => RiteMonthsFor(s) - HeadStart(s);
        internal static void KeepWatch(GameState s)
        {
            var p = s.Cthulhu();
            if (p.Legacy || s.ElapsedMonths > Balance.PreparationMonths || p.Watch >= FullWatch) return;
            if (Derived.ReadySites(s) >= Balance.RequiredSites)
            {
                if (++p.Watch % WatchMonths == 0)
                    Derived.AddLog(s, F("Three altars have kept their watch for {0} months. The dreamer stirs sooner.", p.Watch));
            }
            else if (p.Watch % WatchMonths > 0)
            {
                Derived.AddLog(s, F("An altar falls silent and the watch is broken. {0} months are lost.", p.Watch % WatchMonths));
                p.Watch -= p.Watch % WatchMonths;
            }
        }
        public static int LatestStart(GameState s) => Balance.Deadline - MonthsToHold(s);
        public static string ProcessionAdvice(GameState s, int shortfall = 0)
        {
            if (shortfall > 0) return F("The Great Procession needs {0} more Influence this month.", shortfall);
            if (HasTalent(s, "great_procession"))
                return F("Begin public worship in {0} regions for the {1}-month Great Procession.", Balance.ProcessionPublicRegions, Balance.ProcessionRiteMonths);
            return MissingPublicRegions(s) == 0
                ? F("Take The Great Procession for an {0}-month rite.", Balance.ProcessionRiteMonths)
                : F("Take The Great Procession and begin public worship in {0} regions.", Balance.ProcessionPublicRegions);
        }

        // Called after the normal deadline is missed. A nullable result distinguishes missing funds
        // from a closed window, spent seals or unavailable cells. Do not count future income.
        internal static int? ProcessionShortfall(GameState s, int start)
        {
            if (start > Balance.Deadline - Balance.ProcessionRiteMonths + HeadStart(s, Balance.ProcessionRiteMonths)) return null;
            int? talent = CapstoneCost(s, "great_procession");
            if (!talent.HasValue) return null;
            int needed = MissingPublicRegions(s);
            int price = s.God.Actions["reveal"].Influence;
            if (needed > 0)
            {
                // Check all nonfinancial blockers even when the first reveal is unaffordable.
                var preview = s;
                if (s.Influence < price)
                {
                    preview = s.Clone();
                    preview.Influence = price;
                }
                if (GameData.RegionIds.Count(id => PreviewAction(preview, "reveal", id).Ok) < needed) return null;
            }
            int cost = talent.Value + needed * price;
            return Math.Max(0, cost - (int)s.Influence);
        }
        /// <summary>The final rite is under way as The Great Procession.</summary>
        public static bool InProcession(GameState s) => s.Status == "awakening" && s.Cthulhu().RiteMonthsRequired < Balance.FinalMonths;
        /// <summary>Rite months a dream sacrifice here would carry (alignment-7): two where Madness reaches Balance.DreamsRiteMadness, else one; 0 when it does not carry.</summary>
        public static int DreamMonths(GameState s, string regionId)
        {
            if (!DreamAdvances(s, regionId)) return 0;
            int months = s.Regions[regionId].Madness >= Balance.DreamsRiteMadness ? Balance.DreamsMadRiteMonths : 1;
            return Math.Min(months, s.Cthulhu().RiteMonthsRequired - s.Cthulhu().FinalProgress);
        }
        /// <summary>With Dreams of R'lyeh, whether a sacrifice here now carries the rite forward: three supported sites must still stand after it.</summary>
        public static bool DreamAdvances(GameState s, string regionId)
        {
            if (s.Status != "awakening" || !HasTalent(s, "dreams_of_rlyeh") || s.Cthulhu().FinalProgress >= s.Cthulhu().RiteMonthsRequired) return false;
            var r = s.Regions[regionId];
            int ready = Derived.ReadySites(s);
            if (SiteReady(s, r) && r.Population.Followers - Balance.SacrificeFollowers < Derived.SiteRequirement(r)) ready--;
            return ready >= Balance.RequiredSites;
        }

        public static string AwakeningReason(GameState state)
        {
            if (!state.God.Victory.UsesRite) return "This cult has no final rite.";
            if (state.Status != "alignment") return state.Status == "playing" ? F("The stars align in {0} months.", Balance.PreparationMonths - state.ElapsedMonths) : "The final rite is not available now.";
            if (Derived.ReadySites(state) < Balance.RequiredSites) return F("Need {0} prepared sites, each supported by a quarter of its region.", Balance.RequiredSites);
            if (state.Dread < Balance.FinalDread) return F("Reserve {0} Dread for the final rite.", Balance.FinalDread);
            if (state.ElapsedMonths <= LatestStart(state)) return "";
            if (ProcessionShortfall(state, state.ElapsedMonths) is int missing)
                return ProcessionAdvice(state, missing);
            return F("Fewer than {0} months remain. The final rite can no longer finish in time.", MonthsToHold(state));
        }
        public static CommandResult StartAwakening(GameState state)
        {
            string reason = AwakeningReason(state);
            if (reason.Length != 0) return Fail(state, reason);
            var next = state.Clone();
            next.Dread -= Balance.FinalDread;
            next.Telemetry.DreadSpent += Balance.FinalDread;
            int required = RiteMonthsFor(state);
            next.Status = "awakening";
            next.Cthulhu().RiteMonthsRequired = required;
            next.Cthulhu().FinalProgress = HeadStart(state);
            int hold = MonthsToHold(state);
            next.Cthulhu().RiteSites = GameData.RegionIds.Where(id => SiteReady(next, next.Regions[id])).ToList();
            AddYield(next, "great_procession", Balance.FinalMonths - required);
            Derived.AddLog(next, required < Balance.FinalMonths
                ? F("The Great Procession begins: {0} regions walk in the open. Maintain three supported sites for {1} months.", ProcessionRegions(next), hold)
                : F("The final rite begins. Maintain three supported sites for {0} months.", hold));
            return Success(next);
        }
    }
}
