using System.Collections.Generic;
using System.Linq;
using static Awakening.Core.Json.JsonFields;

namespace Awakening.Core.Rules
{
    /// <summary>Keep the original save-v2 keys so existing Cthulhu games resume at exactly the same page.</summary>
    public sealed partial class CthulhuProgress : GodProgress
    {
        public string PainterRegion = "";
        public int PainterReturn;
        /// <summary>Where the pact's steamer is bound (alignment-10; drawn when the run begins).</summary>
        public string PactRegion = "";
        /// <summary>Which patron hears the call: an index of Stories.Patrons.</summary>
        public int Patron;
        /// <summary>Month the last agenda page was answered.</summary>
        public int AgendaMonth;
        public string CensusFor = "", CensusFrom = "";
        public int Ward;
        /// <summary>Months the final rite needs: Balance.FinalMonths, or fewer with The Great Procession. Fixed when the rite begins.</summary>
        public int RiteMonthsRequired = Balance.FinalMonths;
        /// <summary>Regions whose prepared sites carried the final rite when it began (empty before), so a destroyed one can still be named.</summary>
        public List<string> RiteSites = new List<string>();
        public int FinalProgress;

        /// <summary>Rite months Dreams of R'lyeh carried forward by sacrifice (alignment-7; its TalentYield counts the Madness it spread).</summary>
        public int DreamRiteMonths;

        public override GodProgress Clone()
        {
            var copy = (CthulhuProgress)MemberwiseClone();
            copy.RiteSites = new List<string>(RiteSites);
            copy.CircleProgress = (int[])CircleProgress.Clone();
            copy.SuspendedUntil = (int[])SuspendedUntil.Clone();
            CloneInvestigation(copy);
            return copy;
        }

        public override void WriteTo(Dictionary<string, object> state)
        {
            state.Add("riteMonthsRequired", RiteMonthsRequired);
            state.Add("riteSites", RiteSites.Cast<object>().ToList());
            state.Add("finalProgress", FinalProgress);
            state.Add("painterRegion", PainterRegion);
            state.Add("painterReturn", PainterReturn);
            state.Add("pactRegion", PactRegion);
            state.Add("patron", Patron);
            state.Add("agendaMonth", AgendaMonth);
            if (CensusFrom != "")
            {
                state.Add("censusFrom", CensusFrom);
                state.Add("censusFor", CensusFor);
            }
            state.Add("legacy", Legacy);
            if (!Legacy)
            {
                WriteInvestigation(state);
                WriteCircles(state);
            }
            state.Add("ward", Ward);
            state.Add("dreamRiteMonths", DreamRiteMonths);
        }

        // Reserve the fields emitted by WriteTo even when loading a different god.
        // Otherwise a mismatched record could load and silently discard progress on the next save.
        internal static bool IsAbsentFrom(Dictionary<string, object> data)
        {
            if (data.ContainsKey("legacy") || data.ContainsKey("circles") || data.ContainsKey("containment") || data.ContainsKey("vigil") || data.ContainsKey("watch")
                || !InvestigationAbsent(data) || data["status"] is "alignment" or "awakening"
                || data.ContainsKey("riteMonthsRequired") || data.ContainsKey("riteSites") || data.ContainsKey("finalProgress")
                || data.ContainsKey("painterRegion") || data.ContainsKey("painterReturn") || data.ContainsKey("pactRegion")
                || data.ContainsKey("patron") || data.ContainsKey("agendaMonth") || data.ContainsKey("ward")
                || data.ContainsKey("censusFrom") || data.ContainsKey("censusFor") || data.ContainsKey("dreamRiteMonths")) return false;
            var regions = Record(data["regions"]);
            foreach (string id in GameData.RegionIds)
            {
                var region = Record(regions[id]);
                if (region.ContainsKey("site") || Equals(Get(Record(Get(region, "opportunity")), "kind"), "eclipse")) return false;
            }
            return true;
        }

        static bool SiteValid(Dictionary<string, object> site, int months)
        {
            if (!(Get(site, "invested") is bool invested) || !(Get(site, "dormant") is bool dormant)
                || !Integer(Get(site, "progress"), months) || !Integer(Get(site, "recoverable"), months)
                || !Number(Get(site, "quickening"), 1)) return false;
            return invested || !dormant && N(site["progress"]) == 0 && N(site["recoverable"]) == 0 && N(site["quickening"]) == 0;
        }

        public override bool TryRead(Dictionary<string, object> v)
        {
            string status = (string)v["status"];
            double month = N(v["elapsedMonths"]);
            var regions = Record(v["regions"]);
            int siteMonths = GameData.Difficulties[(string)v["difficulty"]].SiteMonths;
            foreach (string id in GameData.RegionIds)
                if (!SiteValid(Record(Get(Record(regions[id]), "site")), siteMonths)) return false;
            var talents = (List<object>)v["talents"];
            object required = Get(v, "riteMonthsRequired");
            if (!Integer(required, Balance.FinalMonths)
                || N(required) != Balance.FinalMonths && N(required) != Balance.ProcessionRiteMonths
                || N(required) == Balance.ProcessionRiteMonths && !talents.Contains("great_procession")
                || !Integer(Get(v, "finalProgress"), N(required))
                || !(Get(v, "riteSites") is List<object> sites) || sites.Count > GameData.RegionIds.Length
                || sites.Any(id => !OneOf(id, GameData.RegionIds)) || sites.Distinct().Count() != sites.Count
                || status == "playing" && month >= Balance.PreparationMonths
                || (status == "alignment" || status == "awakening" || status == "won") && month < Balance.PreparationMonths
                || (status == "awakening" || status == "won") && sites.Count == 0
                || sites.Count != 0 && (sites.Count < Balance.RequiredSites || month < Balance.PreparationMonths)
                || (status == "placing" || status == "playing" || status == "alignment") && sites.Count != 0
                || sites.Count == 0 && (N(required) != Balance.FinalMonths || N(v["finalProgress"]) != 0)
                || !Integer(Get(v, "ward"), Deep.WardMonths)
                || !Integer(Get(v, "painterReturn"), Balance.Deadline + 24)
                || !Equals(Get(v, "painterRegion"), "") && !OneOf(Get(v, "painterRegion"), GameData.RegionIds)
                || Equals(v["painterRegion"], "") != (N(v["painterReturn"]) == 0)
                || !Integer(Get(v, "patron"), Stories.Patrons.Length - 1) || !Integer(Get(v, "agendaMonth"), N(v["elapsedMonths"]))
                || !Equals(Get(v, "pactRegion"), "") && !OneOf(Get(v, "pactRegion"), GameData.RegionIds)
                || Equals(v["pactRegion"], "") != Equals(v["status"], "placing")
                || !Integer(Get(v, "dreamRiteMonths"), N(v["finalProgress"]))
                || N(v["dreamRiteMonths"]) > 0 && !talents.Contains("dreams_of_rlyeh")) return false;
            if (v.ContainsKey("censusFrom") || v.ContainsKey("censusFor"))
            {
                var actions = Record(Get(Record(Get(v, "telemetry")), "actions"));
                if (!OneOf(Get(v, "censusFrom"), GameData.RegionIds) || !OneOf(Get(v, "censusFor"), GameData.RegionIds)
                    || Equals(v["censusFrom"], v["censusFor"]) || month < Balance.CensusMonth
                    || !Number(Get(actions, "yield_names")) || N(actions["yield_names"]) != 1) return false;
                CensusFrom = (string)v["censusFrom"];
                CensusFor = (string)v["censusFor"];
            }
            RiteMonthsRequired = (int)N(required);
            RiteSites = sites.Cast<string>().ToList();
            FinalProgress = (int)N(v["finalProgress"]);
            PainterRegion = (string)v["painterRegion"];
            PainterReturn = (int)N(v["painterReturn"]);
            PactRegion = (string)v["pactRegion"];
            Patron = (int)N(v["patron"]);
            AgendaMonth = (int)N(v["agendaMonth"]);
            Ward = (int)N(v["ward"]);
            DreamRiteMonths = (int)N(v["dreamRiteMonths"]);
            if (!(Get(v, "legacy") is bool legacy)) return false;
            Legacy = legacy;
            if (legacy) return ReadInvestigation(v) && !v.ContainsKey("circles") && !v.ContainsKey("containment") && !v.ContainsKey("vigil") && !v.ContainsKey("watch")
                && !Equals(Get(v, "resultCode"), "contained");
            return ReadInvestigation(v) && ReadCircles(v);
        }
    }

    public static class CthulhuState
    {
        public static CthulhuProgress Cthulhu(this GameState state) => (CthulhuProgress)state.Progress;
    }
}
