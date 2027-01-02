using System.Linq;
using static Awakening.Core.Rules.GameEngine;
using static Awakening.Core.Rules.CthulhuRite;

namespace Awakening.Core.Rules
{
    internal sealed class CthulhuRules : OldGod
    {
        internal CthulhuRules() : base("cthulhu", "Cthulhu", new CthulhuRite(), CthulhuTalents.Create(), GameData.RitualActions.Concat(Deep.Actions).Concat(Stories.Actions)) { }

        public override GodProgress CreateProgress() => new CthulhuProgress();
        public override void OnFounded(GameState s, string home) => Stories.Begin(s, home);
        public override Page CurrentPage(GameState s) => Stories.Current(s);
        public override (string id, string title, int month)? NextPage(GameState s) => Stories.Next(s);
        public override string Ending(GameState s) => Stories.Ending(s);

        public override int ExpansionCost(GameState s, string id) => Stories.ShoreClosed(s, id) ? Balance.ClosedShoreCost : base.ExpansionCost(s, id);
        public override int SiteAcceleration(GameState s, string id)
        {
            int months = PreviewAction(s, "vision", id).Ok ? Deep.VisionMonths(s, id) : 0;
            if (s.Regions[id].Site.Recoverable > 0 && PreviewAction(s, "restore", id).Ok)
                months += RestoreMonths(s, id);
            return months;
        }
        public override int ManifestDread(string id) => id == "africa" ? 10 : 0;
        public override string Affinity(string id) => id switch
        {
            "oceania" => "Sunken stairs · A vision advances the altar 12 months instead of 8.",
            "europe" => "Secret societies · Corrupt Vale for 20 Influence instead of 50.",
            "north_america" => "Press syndicate · Burying a dossier here removes 2 extra awareness.",
            "latin_america" => "Dream prophets · Whispers recruit up to 80 instead of 50.",
            "africa" => "Speaking stones · Each manifestation returns 10 Dread.",
            "middle_east" => "Buried relics · A shared dream yields 20 Dread here.",
            "south_asia" => "Great assemblies · Public gatherings draw up to 15 extra followers.",
            "east_asia" => "Hidden routes · Concealment strips 15 extra Exposure here.",
            _ => ""
        };

        public override int Gathering(RegionState r, string id) => Balance.RecruitAmount + (id == "south_asia" && r.Public ? 15 : 0);
        public override int Concealment(string id) => id == "east_asia" ? 40 : 25;
        public override int Burial(string id) => Balance.BuryAwareness + (id == "north_america" ? 2 : 0);

        public override double SacrificeAwareness(GameState state, string regionId) =>
            DreamAdvances(state, regionId) ? Balance.DreamsAwareness : 0;

        public override void OnSacrifice(GameState before, GameState next, string regionId)
        {
            int months = DreamMonths(before, regionId);
            next.Cthulhu().FinalProgress += months;
            next.Cthulhu().DreamRiteMonths += months;
        }

        public override string TalentYieldText(GameState s, string id)
        {
            string n = Js.Fixed(TalentYieldOf(s, id), 0);
            switch (id)
            {
                case "swelling_flock": return "+" + n + " followers so far";
                case "open_worship": return n + " world awareness spared so far";
                case "martyrs": return n + " Dread so far";
                case "quiet_friends": return n + " Influence saved so far";
                case "sleeper_cells": return n + " months of hiding saved so far";
                case "contingency": return n + " more preparation months restored so far";
                case "red_altars": return n + " Dread gained or saved so far";
                case "mute_witnesses": return n + " world awareness spared so far";
                case "scapegoats": return n + " world awareness lifted so far";
                case "great_procession":
                    if (s.Status == "awakening" || IsOver(s) && s.Cthulhu().RiteSites.Count > 0)
                        return s.Cthulhu().RiteMonthsRequired < Balance.FinalMonths
                            ? F("The rite needs {0} months, not {1}", s.Cthulhu().RiteMonthsRequired, Balance.FinalMonths)
                            : F("Too few walked: the rite needs {0} months", s.Cthulhu().RiteMonthsRequired);
                    return F("{0} of {1} regions worship in public; the rite would need {2} months", ProcessionRegions(s), Balance.ProcessionPublicRegions, RiteMonthsFor(s));
                case "world_forgets": return s.CapstonesUsed.Contains(id) ? "Invoked: −" + n + " world awareness" : "Not yet invoked";
                case "dreams_of_rlyeh":
                    return s.Status == "awakening" || s.Cthulhu().DreamRiteMonths > 0
                        ? F("+{0} Madness spread · {1} rite months dreamed forward so far", n, s.Cthulhu().DreamRiteMonths)
                        : "+" + n + " Madness spread so far";
                default: return "";
            }
        }

        public override void OnMonth(GameState s)
        {
            if (s.Status != "awakening") Investigation.CheckAltar(s);
            if (s.ElapsedMonths <= Balance.PreparationMonths && s.Cthulhu().Ward < Deep.WardMonths && Derived.ReadySites(s) > 0)
                s.Cthulhu().Ward++;
            Containment.KeepVigil(s);
            KeepWatch(s);
            if (Stories.ProphetDread(s) > 0) GrantDread(s, 1);
            if (HasTalent(s, "dreams_of_rlyeh")) DreamSpread(s);
        }

        /// <summary>Dreams of R'lyeh: every region at Balance.DreamsSpreadFrom Madness or more passes some to each neighbouring cell.</summary>
        static void DreamSpread(GameState s)
        {
            var sources = GameData.RegionIds.Where(id => s.Regions[id].Madness >= Balance.DreamsSpreadFrom).ToList();
            foreach (string source in sources)
                foreach (string other in GameData.Regions[source].Adjacent)
                {
                    var r = s.Regions[other];
                    if (r.Population.Followers <= 0) continue;
                    double before = r.Madness;
                    AddMadness(r, Balance.DreamsSpread);
                    AddYield(s, "dreams_of_rlyeh", r.Madness - before);
                }
        }
    }
}
