using System;
using System.Linq;

namespace Awakening.Core.Rules
{
    // Target a region on the existing chart. The preview names every other cell affected.
    public static class Deep
    {
        public const int WardMonths = 48;
        public static readonly string[] Powers = { "whisper", "link", "vision", "devour", "prophecy", "corrupt", "consume" };
        public static string Affinity(string id) => id switch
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

        public static int Gathering(RegionState r, string id) => Balance.RecruitAmount + (id == "south_asia" && r.Public ? 15 : 0);
        public static int Concealment(string id) => id == "east_asia" ? 40 : 25;
        public static int Burial(string id) => Balance.BuryAwareness + (id == "north_america" ? 2 : 0);
        public static bool Present(RegionState r) => r.Population.Followers > 0 && !r.Scattered;
        static string Source(GameState s, string target) => GameData.RegionIds.Where(id => id != target && GameEngine.SiteReady(s, s.Regions[id]))
            .OrderByDescending(id => s.Regions[id].Madness).FirstOrDefault();
        static string Decoy(GameState s, string target) => GameData.Regions[target].Adjacent
            .Where(id => Present(s.Regions[id]) && s.Regions[id].Threat == null && GameEngine.ThreatGraceLeft(s, id) == 0)
            .OrderBy(id => s.Regions[id].Site.Invested).ThenByDescending(id => s.Regions[id].Population.Followers).FirstOrDefault();
        static string[] Neighbours(GameState s, string target) => GameData.Regions[target].Adjacent.Where(id => Present(s.Regions[id])).ToArray();
        static int WhisperCount(string id) => id == "latin_america" ? 80 : 50;
        internal static int VisionMonths(GameState s, string id) => Math.Min(GameEngine.SiteMonths(s) - s.Regions[id].Site.Progress, id == "oceania" ? 12 : 8);
        static int LastOffering(GameState s) => Math.Min(s.RiteMonthsRequired - s.FinalProgress, GameEngine.HasTalent(s, "dreams_of_rlyeh") ? 3 : 2);
        public static int Tier(string action) => action switch
        {
            "whisper" or "vision" => 1,
            "link" => 2,
            "devour" or "prophecy" => 3,
            _ => 0
        };

        internal static ActionPreview Preview(GameState s, string action, string id)
        {
            var r = s.Regions[id];
            var a = GameData.Actions[action];
            var p = new ActionPreview { Reason = "", Effect = a.Description, Risk = "", Influence = a.Influence, Dread = a.Dread, Followers = a.Followers };
            void Require(bool condition, string reason) { if (!condition && p.Reason.Length == 0) p.Reason = reason; }
            Require(GameEngine.IsActive(s), "Requires an active cult.");
            int level = Tier(action);
            Require(Derived.ReadySites(s) >= level, $"Requires {level} prepared and supported altar(s).");
            Require(!r.Scattered && (action == "whisper" || Present(r)), "Requires a cell in the field.");
            int wait = GameEngine.Cooldown(r, action) - s.ElapsedMonths;
            Require(wait <= 0, $"Available in {wait} months.");
            switch (action)
            {
                case "whisper":
                    string source = Source(s, id);
                    Require(source != null, "The dream must come from another prepared altar.");
                    Require(Derived.Recruitable(r) >= 1, "No minds remain to hear the call.");
                    if (source != null) p.Effect = $"Up to {WhisperCount(id)} recruits, even without a border. The dream comes from {GameData.Regions[source].Name}.";
                    p.Risk = "+15 Madness here and at its source.";
                    break;
                case "link":
                    var near = Neighbours(s, id);
                    Require(near.Length > 0, "Needs a neighbouring cell in the field.");
                    p.Effect = "+20 Madness and up to 20 recruits in each linked cell. " + string.Join(", ", near.Select(n => GameData.Regions[n].Name)) + (id == "middle_east" ? " · +20 Dread" : "");
                    p.Risk = "+10 Exposure in every linked cell. Vale follows the connection here.";
                    break;
                case "vision":
                    Require(r.Site.Invested && r.Site.Progress < GameEngine.SiteMonths(s) && !r.Site.Dormant && Derived.Supported(r), "Needs an unfinished, supported altar.");
                    Require(r.Threat == null && GameEngine.ThreatGraceLeft(s, id) == 0, "Wait for the inquiry or its respite to end.");
                    p.Effect = $"Advance this altar by {VisionMonths(s, id)} months.";
                    p.Risk = "A severity 3 occult lodge opens an inquiry here immediately.";
                    break;
                case "devour":
                    Require(r.Threat != null || r.Exposure > GameEngine.EvidenceFloor(r), "No inquiry or removable evidence here.");
                    p.Risk = "Lose 40 faithful." + SupportRisk(s, r, p.Followers);
                    break;
                case "prophecy":
                    string other = Decoy(s, id);
                    Require(r.Threat != null || s.InspectorRegion == id, "No inquiry or investigator here.");
                    Require(other != null, "Needs a neighbouring cell without an inquiry or respite.");
                    if (other != null) p.Effect = "Divert the inquiry and any visiting investigator to " + GameData.Regions[other].Name + ".";
                    p.Risk = "The deadline follows the inquiry. The other cell gains 15 Exposure.";
                    break;
                case "corrupt":
                    Require(s.InspectorRegion == id, "Inspector Vale is not here.");
                    if (id == "europe") p.Influence = 20;
                    p.Awareness = 3;
                    p.Risk = "+3 world awareness. Existing inquiries remain.";
                    break;
                case "consume":
                    Require(s.Status == "awakening" && Stories.Phase(s) == 3 && s.FinalProgress < s.RiteMonthsRequired, "Only in the final phase of the rite.");
                    Require(Derived.ReadySites(s) >= Balance.RequiredSites, "Restore three altars first.");
                    p.Awareness = 5;
                    p.Effect = $"Advance the rite by {LastOffering(s)} months. The last beat still needs three standing altars.";
                    p.Risk = $"The entire cell ({Math.Ceiling(r.Population.Followers)} faithful) and its altar perish. +5 awareness." + SupportRisk(s, r, r.Population.Followers);
                    break;
            }
            Require(s.Influence >= p.Influence, $"Need {p.Influence} Influence.");
            Require(s.Dread >= p.Dread, $"Need {p.Dread} Dread.");
            Require(r.Population.Followers >= p.Followers, $"Need {p.Followers} local followers.");
            p.Ok = p.Reason.Length == 0;
            return p;
        }

        static string SupportRisk(GameState s, RegionState r, double loss)
        {
            if (!r.Site.Invested || r.Population.Followers - loss >= Derived.SiteRequirement(r)) return "";
            return GameEngine.SiteReady(s, r) && s.Status == "awakening" && Derived.ReadySites(s) == Balance.RequiredSites
                ? " The final rite halts until three altars stand again." : " This altar loses support.";
        }

        internal static void Apply(GameState s, string action, string id)
        {
            var r = s.Regions[id];
            switch (action)
            {
                case "whisper":
                    var source = s.Regions[Source(s, id)];
                    Derived.Recruit(r, WhisperCount(id));
                    source.Madness = Derived.ClampPct(source.Madness + 15);
                    r.Madness = Derived.ClampPct(r.Madness + 15);
                    break;
                case "link":
                    foreach (var n in Neighbours(s, id))
                    {
                        var cell = s.Regions[n];
                        cell.Madness = Derived.ClampPct(cell.Madness + 20);
                        cell.Exposure = Derived.ClampPct(cell.Exposure + 10);
                        Derived.Recruit(cell, 20);
                    }
                    if (id == "middle_east") GameEngine.GrantDread(s, 20);
                    Inspector.Follow(s, id);
                    break;
                case "vision":
                    r.Site.Progress += VisionMonths(s, id);
                    Director.ScheduleThreat(s, id, true, 3);
                    break;
                case "devour":
                    s.Telemetry.Sacrificed += Derived.LoseFollowers(r, GameData.Actions[action].Followers);
                    r.Exposure = GameEngine.EvidenceFloor(r);
                    r.Threat = null;
                    break;
                case "prophecy":
                    string other = Decoy(s, id);
                    var decoy = s.Regions[other];
                    decoy.Threat = r.Threat;
                    r.Threat = null;
                    decoy.Exposure = Derived.ClampPct(decoy.Exposure + 15);
                    if (s.InspectorRegion == id) s.InspectorRegion = other;
                    break;
                case "corrupt":
                    s.InspectorRegion = "";
                    s.InspectorDue = s.ElapsedMonths + 24;
                    break;
                case "consume":
                    s.FinalProgress += LastOffering(s);
                    s.Telemetry.Sacrificed += Derived.LoseFollowers(r, r.Population.Followers);
                    break;
            }
        }
    }
}
