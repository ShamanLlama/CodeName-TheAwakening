using System;
using System.Linq;

namespace Awakening.Core.Rules
{
    // Target a region on the existing chart. The preview names every other cell affected.
    public static class Deep
    {
        public const int WardMonths = 48;
        static readonly ActionRules Rules = new ActionRules(ActionKind.Power, Preview, Apply);
        internal static readonly ActionDefinition[] Actions =
        {
            Rules.Define("whisper", "Abyssal whispers", "Send a nightmare to a distant shore.", dread: 20, cooldown: 18),
            Rules.Define("link", "Shared dream", "Bind all neighbouring cells in a single dream.", dread: 25, cooldown: 18),
            Rules.Define("vision", "Vision of R'lyeh", "Hasten an unfinished altar.", dread: 30, cooldown: 24),
            Rules.Define("devour", "Devour memory", "Wipe out the inquiry and all removable Exposure here.", dread: 15, followers: 40, cooldown: 12),
            Rules.Define("prophecy", "False prophecy", "Send hunters down a false trail.", dread: 30, cooldown: 12),
            Rules.Define("corrupt", "Corrupt Vale", "Buy 24 months without Vale.", influence: 50),
            Rules.Define("intercept", "Intercept evidence", "Remove the proof from Vale’s file before his visit.", influence: 30),
            Rules.Define("sabotage", "Break the circle", "Suspend a lodge’s contribution to the Elder Sign.", dread: 30),
            Rules.Define("consume", "Consume the cell", "Sacrifice every faithful soul here."),
        };

        static string Source(GameState s, string target) => GameData.RegionIds.Where(id => id != target && GameEngine.SiteReady(s, s.Regions[id]))
            .OrderByDescending(id => s.Regions[id].Madness).FirstOrDefault();
        public static string Decoy(GameState s, string target) => GameData.Regions[target].Adjacent
            .Where(id => Derived.Present(s.Regions[id]) && s.Regions[id].Threat == null && GameEngine.ThreatGraceLeft(s, id) == 0)
            .OrderBy(id => s.Regions[id].Site.Invested).ThenByDescending(id => s.Regions[id].Population.Followers).FirstOrDefault();
        static string[] Neighbours(GameState s, string target) => GameData.Regions[target].Adjacent.Where(id => Derived.Present(s.Regions[id])).ToArray();
        static int WhisperCount(string id) => id == "latin_america" ? 80 : 50;
        internal static int VisionMonths(GameState s, string id) => Math.Min(GameEngine.SiteMonths(s) - s.Regions[id].Site.Progress, id == "oceania" ? 12 : 8);
        static int LastOffering(GameState s) => Math.Min(s.Cthulhu().RiteMonthsRequired - s.Cthulhu().FinalProgress, GameEngine.HasTalent(s, "dreams_of_rlyeh") ? 3 : 2);
        public static int Tier(string action) => action switch
        {
            "whisper" or "vision" => 1,
            "link" => 2,
            "devour" or "prophecy" or "sabotage" => 3,
            _ => 0
        };

        static ActionPreview Preview(GameState s, string action, string id)
        {
            var r = s.Regions[id];
            var a = s.God.Actions[action];
            var p = new ActionPreview { Reason = "", Effect = a.Description, Influence = a.Influence, Dread = a.Dread, Followers = a.Followers };
            void Require(bool condition, string reason) { if (!condition && p.Reason.Length == 0) p.Reason = reason; }
            Require(GameEngine.IsActive(s), "Requires an active cult.");
            int level = Tier(action);
            Require(Derived.ReadySites(s) >= level, $"Requires {level} prepared and supported altar(s).");
            Require(action is "intercept" or "sabotage" || !r.Scattered && (action == "whisper" || Derived.Present(r)), "Requires a cell in the field.");
            int wait = GameEngine.Cooldown(r, action) - s.ElapsedMonths;
            Require(wait <= 0, $"Available in {wait} months.");
            switch (action)
            {
                case "whisper":
                    string source = Source(s, id);
                    Require(source != null, "The dream must come from another prepared altar.");
                    Require(Derived.Recruitable(r) >= 1, "No minds remain to hear the call.");
                    if (source != null) p.Effect = $"Up to {WhisperCount(id)} recruits, even without a border. The dream comes from {GameData.Regions[source].Name}.";
                    if (Investigation.CanDelay(s, id)) p.Effect += " Delay Vale by 4 months.";
                    p.OtherRisk = "+15 Madness here and at its source.";
                    break;
                case "link":
                    var near = Neighbours(s, id);
                    Require(near.Length > 0, "Needs a neighbouring cell in the field.");
                    p.Effect = "+20 Madness and up to 20 recruits in each linked cell. " + string.Join(", ", near.Select(n => GameData.Regions[n].Name)) + (id == "middle_east" ? " · +20 Dread" : "");
                    p.OtherRisk = "+10 Exposure in every linked cell. " + (Investigation.HasClue(s)
                        ? Investigation.DecoyRisk(s, id) : "Vale follows the connection here.");
                    break;
                case "vision":
                    Require(r.Site.Invested && r.Site.Progress < GameEngine.SiteMonths(s) && !r.Site.Dormant && Derived.Supported(r), "Needs an unfinished, supported altar.");
                    Require(r.Threat == null && GameEngine.ThreatGraceLeft(s, id) == 0, "Wait for the inquiry or its respite to end.");
                    p.Effect = $"Advance this altar by {VisionMonths(s, id)} months.";
                    p.OtherRisk = "A severity 3 occult lodge opens an inquiry here immediately.";
                    break;
                case "devour":
                    Require(r.Threat != null || r.Exposure > GameEngine.EvidenceFloor(r), "No inquiry or removable evidence here.");
                    p.OtherRisk = "Lose 40 faithful.";
                    SupportRisk(s, r, p.Followers, p);
                    break;
                case "prophecy":
                    string other = Decoy(s, id);
                    Require(r.Threat != null || s.InspectorRegion == id, "No inquiry or investigator here.");
                    Require(other != null, "Needs a neighbouring cell without an inquiry or respite.");
                    if (other != null) p.Effect = "Divert the inquiry and any visiting investigator to " + GameData.Regions[other].Name + ".";
                    p.OtherRisk = "The deadline follows the inquiry. The other cell gains 15 Exposure.";
                    break;
                case "corrupt":
                    Require(s.InspectorRegion == id, "Inspector Vale is not here.");
                    if (Investigation.HasClue(s)) p.Effect += " The clue goes cold.";
                    if (id == "europe") p.Influence = 20;
                    p.Awareness = 3;
                    p.OtherRisk = "+3 world awareness. Existing inquiries remain.";
                    break;
                // In another cell the same file is fed a false trail instead. Recruiting never moves Vale by itself.
                case "intercept" when Investigation.CanDivert(s, id):
                    p.Influence = Balance.DecoyInfluence;
                    p.Effect = $"Vale visits {GameData.Regions[id].Name} in {s.InspectorDue - s.ElapsedMonths} mo instead. The clue goes cold.";
                    p.OtherRisk = $"+{Js.Num(Math.Min(Balance.DecoyExposure, 100 - r.Exposure))} Exposure here. Only one false trail per visit.";
                    break;
                case "intercept":
                    Require(Investigation.HasClue(s) && s.Cthulhu().ClueRegion == id && !s.Cthulhu().ClueDiverted,
                        "Requires a live clue from this region.");
                    p.OtherRisk = "Vale still visits. Confirmed discoveries remain.";
                    break;
                case "sabotage":
                    Require(Containment.Progress(s, id) == Containment.Months, "Requires a finished circle.");
                    Require(s.Cthulhu().SuspendedUntil[Array.IndexOf(GameData.RegionIds, id)] <= s.ElapsedMonths,
                        "This circle is already suspended.");
                    Require(s.ElapsedMonths + Containment.Interruption > Balance.PreparationMonths, "Wait until the halt can affect alignment.");
                    if (p.Reason == "") p.Effect = Containment.Preview(s, id);
                    p.OtherRisk = "+15 Madness here. Confirmed discoveries remain.";
                    break;
                case "consume":
                    Require(s.Status == "awakening" && Stories.Phase(s) == 3 && s.Cthulhu().FinalProgress < s.Cthulhu().RiteMonthsRequired, "Only in the final phase of the rite.");
                    Require(Derived.ReadySites(s) >= Balance.RequiredSites, "Restore three altars first.");
                    p.Awareness = 5;
                    p.Effect = $"Advance the rite by {LastOffering(s)} months. The last beat still needs three standing altars.";
                    p.OtherRisk = $"The entire cell ({Math.Ceiling(r.Population.Followers)} faithful) and its altar perish. +5 awareness.";
                    SupportRisk(s, r, r.Population.Followers, p);
                    break;
            }
            Require(s.Influence >= p.Influence, $"Need {p.Influence} Influence.");
            Require(s.Dread >= p.Dread, $"Need {p.Dread} Dread.");
            Require(r.Population.Followers >= p.Followers, $"Need {p.Followers} local followers.");
            p.Ok = p.Reason.Length == 0;
            return p;
        }

        static void SupportRisk(GameState s, RegionState r, double loss, ActionPreview p)
        {
            if (!r.Site.Invested || r.Population.Followers - loss >= Derived.SiteRequirement(r)) return;
            if (GameEngine.SiteReady(s, r) && s.Status == "awakening" && Derived.ReadySites(s) == Balance.RequiredSites)
                p.RiteWarning = "The final rite halts until three altars stand again.";
            else p.OtherRisk += " This altar loses support.";
        }

        static void Apply(GameState before, GameState s, string action, string id, ActionPreview preview)
        {
            var r = s.Regions[id];
            switch (action)
            {
                case "whisper":
                    var source = s.Regions[Source(s, id)];
                    if (Investigation.CanDelay(s, id)) Investigation.Delay(s);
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
                    if (Investigation.HasClue(s)) Investigation.Divert(s, id);
                    else Inspector.Follow(s, id);
                    break;
                case "vision":
                    r.Site.Progress += VisionMonths(s, id);
                    Director.ScheduleThreat(s, id, true, 3);
                    break;
                case "devour":
                    s.Telemetry.Sacrificed += Derived.LoseFollowers(r, preview.Followers);
                    r.Exposure = GameEngine.EvidenceFloor(r);
                    r.Threat = null;
                    break;
                case "prophecy":
                    string other = Decoy(s, id);
                    var decoy = s.Regions[other];
                    decoy.Threat = r.Threat;
                    r.Threat = null;
                    decoy.Exposure = Derived.ClampPct(decoy.Exposure + 15);
                    if (s.InspectorRegion == id)
                    {
                        Investigation.Intercept(s);
                        s.InspectorRegion = other;
                    }
                    break;
                case "corrupt":
                    Investigation.Intercept(s);
                    s.InspectorRegion = "";
                    s.InspectorDue = s.ElapsedMonths + 24;
                    break;
                case "intercept" when Investigation.CanDivert(before, id):
                    Investigation.Divert(s, id);
                    r.Exposure = Derived.ClampPct(r.Exposure + Balance.DecoyExposure);
                    break;
                case "intercept":
                    Investigation.Intercept(s);
                    break;
                case "sabotage":
                    s.Cthulhu().SuspendedUntil[Array.IndexOf(GameData.RegionIds, id)] = s.ElapsedMonths + Containment.Interruption;
                    r.Madness = Derived.ClampPct(r.Madness + 15);
                    break;
                case "consume":
                    s.Cthulhu().FinalProgress += LastOffering(s);
                    s.Telemetry.Sacrificed += Derived.LoseFollowers(r, r.Population.Followers);
                    break;
                default: throw new InvalidOperationException("Missing power effect: " + action);
            }
        }
    }
}
