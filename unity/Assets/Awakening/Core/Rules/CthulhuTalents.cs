using System;
using System.Globalization;
using System.Linq;

namespace Awakening.Core.Rules
{
    internal static class CthulhuTalents
    {
        static string F(string text, params object[] args) => string.Format(CultureInfo.InvariantCulture, text, args);
        static string Pct(double share) => Js.Num(Math.Round(share * 100.0)) + "%";

        internal static TalentTree Create() => new TalentTree(
            new[]
            {
                new BranchDefinition("congregation", "Congregation", "Multiply in the open streets, and let the waking cities hear the chant."),
                new BranchDefinition("hidden_hand", "Hidden hand", "Keep to locked parlors, and rot every inquiry from within."),
                new BranchDefinition("harbinger", "Harbinger", "Madness, Dread, and the sacrificial blade."),
            },
            new[]
            {
                new TalentDefinition("swelling_flock", "congregation", 1, "Swelling flock",
                    "The whisper passes from hearth to hearth. Automatic recruitment +" + Pct(Balance.SwellingFlockRecruitment) + "."),
                new TalentDefinition("open_worship", "congregation", 2, "Open worship",
                    F("Let them sing in the streets: one more creed among many. Public cells recruit ×{0} instead of ×{1}, world awareness no longer slows them, and the world stops counting their followers: they add nothing to world awareness month by month.",
                        Js.Num(Balance.OpenWorshipRecruitment), Js.Num(Balance.PublicRecruitment)), "martyrs", "swelling_flock"),
                new TalentDefinition("martyrs", "congregation", 2, "Martyrs",
                    F("Every believer the hunters take goes gladly into the dark. Followers lost to a threat yield 1 Dread for every {0}, and the sated hunters leave neighbouring cells without a new threat for {1} months.",
                        Js.Num(Math.Round(1.0 / Balance.MartyrDreadPerFollower)), Balance.MartyrGraceMonths),
                    "open_worship", "swelling_flock"),
                new TalentDefinition("great_procession", "congregation", 3, "The Great Procession",
                    F("Let the whole world watch them walk. If {0} or more regions worship in public when the final rite begins, it needs {1} months, not {2}. While it lasts, each public region adds +{3} world awareness a month, and no procession turns back underground.",
                        Balance.ProcessionPublicRegions, Balance.ProcessionRiteMonths, Balance.FinalMonths, Js.Num(Balance.ProcessionAwareness)),
                    null, "swelling_flock", "open_worship", "martyrs"),
                new TalentDefinition("quiet_friends", "hidden_hand", 1, "Quiet friends",
                    F("Clerks and constables owe you favours. Threats arrive {0} months later; obstructing them costs a third less.", Balance.QuietFriendsWarning)),
                new TalentDefinition("sleeper_cells", "hidden_hand", 2, "Sleeper cells",
                    F("The flock knows how to vanish and how to return. A scattered cell gathers again after {0} months, not {1}.", Balance.SleeperScatterMonths, Balance.ScatterMonths),
                    "contingency", "quiet_friends"),
                new TalentDefinition("contingency", "hidden_hand", 2, "Contingency",
                    "Copies of every rite are kept elsewhere. Restoring a site recovers every lost month, not half, and leaves no new trace.",
                    "sleeper_cells", "quiet_friends"),
                new TalentDefinition("world_forgets", "hidden_hand", 3, "The world forgets",
                    F("Invoke once per run. Files burn, witnesses doubt their own eyes: −{0} world awareness and every threat dissolves. Every cell goes to ground for {1} months: no recruits, no income, no site progress, and a final rite under way halts.",
                        Balance.WorldForgetsAwareness, Balance.WorldForgetsScatterMonths),
                    null, "quiet_friends", "sleeper_cells", "contingency"),
                new TalentDefinition("red_altars", "harbinger", 1, "Red altars",
                    F("Fear is a harvest. Sacrifices yield {0} Dread; manifestations cost {1} Dread; silencing witnesses costs a third less.", Balance.RedAltarsSacrificeDread, Balance.RedAltarsManifestDread)),
                new TalentDefinition("mute_witnesses", "harbinger", 2, "Mute witnesses",
                    F("Those who saw too much never speak again. Silencing adds {0} world awareness per severity, not {1}.", Js.Num(Balance.MuteWitnessesSeverityAwareness), Js.Num(Balance.SilenceSeverityAwareness)),
                    "scapegoats", "red_altars"),
                new TalentDefinition("scapegoats", "harbinger", 2, "Scapegoats",
                    F("Let the hunters find someone else to blame. A threat that lands lowers world awareness by {0} per severity.", Js.Num(Balance.ScapegoatSeverityAwareness)),
                    "mute_witnesses", "red_altars"),
                new TalentDefinition("dreams_of_rlyeh", "harbinger", 3, "Dreams of R'lyeh",
                    F("The dead priest dreams through the mad. Sacrifices leave twice the Madness, and every month each region at {1}+ Madness gives +{2} Madness to each neighbouring region with a cell. During the final rite, each sacrifice that leaves three supported sites carries the rite one month forward, {4} where Madness is {3}+, at +{0} world awareness.",
                        Js.Num(Balance.DreamsAwareness), Js.Num(Balance.DreamsSpreadFrom), Js.Num(Balance.DreamsSpread), Js.Num(Balance.DreamsRiteMadness), Balance.DreamsMadRiteMonths),
                    null, "red_altars", "mute_witnesses", "scapegoats"),
            },
            new Invocation("world_forgets", ForgetReason, ForgetRisk, Forget));

        static string ForgetReason(GameState s) =>
            s.Awareness <= 0 && GameData.RegionIds.All(id => s.Regions[id].Threat == null)
                ? "The world has nothing to forget yet." : "";

        static string ForgetRisk(GameState s)
        {
            string risk = F("Every cell goes to ground for {0} months: no recruits, no income, no site progress. Public worship ends.", Balance.WorldForgetsScatterMonths);
            if (s?.Status == "awakening") risk += F(" The final rite halts for {0} months.", Balance.WorldForgetsScatterMonths);
            return risk;
        }

        static void Forget(GameState next)
        {
            double before = next.Awareness;
            next.Awareness = Derived.ClampPct(next.Awareness - Balance.WorldForgetsAwareness);
            GameEngine.AddYield(next, "world_forgets", before - next.Awareness);
            int cancelled = 0;
            foreach (string id in GameData.RegionIds)
            {
                var r = next.Regions[id];
                if (r.Threat != null) { r.Threat = null; cancelled++; }
                if (r.Population.Followers <= 0) continue;
                r.Public = false; r.Scattered = true;
                r.ScatteredUntil = Math.Max(r.ScatteredUntil, next.ElapsedMonths + Balance.WorldForgetsScatterMonths);
            }
            Derived.AddLog(next, F("The world forgets: −{0} world awareness, {1} threat(s) dissolve. Every cell goes to ground for {2} months.",
                Js.Fixed(before - next.Awareness, 0), cancelled, Balance.WorldForgetsScatterMonths));
        }
    }
}
