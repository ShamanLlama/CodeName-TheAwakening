using System;
using System.Linq;

namespace Awakening.Core.Rules
{
    // The saved decision ledger also identifies unresolved pages after a reload.
    public sealed class Page
    {
        public readonly string Title, Text, Region;
        public readonly string[] Choices;
        public Page(string title, string text, string region, params string[] choices)
        {
            Title = title; Text = text; Region = region; Choices = choices;
        }
    }

    public static class Stories
    {
        public static bool IsChoice(string id) => id is "inspire" or "ordain" or "burn_canvas" or "open_door" or "seal_door" or "forge" or "bait" or "broadcast" or "blackout" or "feed_dream" or "veil_dream" or "ward" or "stand" or "yield_altar" or "hunger" or "patience";
        public static int Phase(GameState s) => s.Status != "awakening" ? 0 : s.FinalProgress * 3 < s.RiteMonthsRequired ? 1
            : s.FinalProgress * 3 < 2 * s.RiteMonthsRequired ? 2 : 3;
        public static string PhaseName(GameState s) => Phase(s) switch { 1 => "THE DREAMS", 2 => "THE BREACH", 3 => "THE WAKING", _ => "" };
        public static bool Chosen(GameState s, string id) => s.Telemetry.Actions.ContainsKey(id);
        public static int ProphetDread(GameState s) => s.PainterRegion != "" && Chosen(s, "ordain") && Deep.Present(s.Regions[s.PainterRegion]) ? 1 : 0;
        public static string Altar(GameState s) => GameData.RegionIds.Where(id => s.Regions[id].Site.Invested)
            .OrderByDescending(id => s.Regions[id].Site.Progress).ThenByDescending(id => s.Regions[id].Exposure).FirstOrDefault();
        public static int Damage(GameState s) => Math.Min(12, s.Regions[Altar(s)].Site.Progress);
        static int DiversPrice(RegionState r) => (int)Math.Floor(r.Population.Followers / (GameEngine.MadnessHigh(r) ? 3 : 6));
        public static Page Current(GameState s)
        {
            if (!GameEngine.IsActive(s)) return null;
            bool Done(params string[] ids) => ids.Any(id => Chosen(s, id));
            if (s.Status == "playing")
            {
                if (s.ElapsedMonths >= 24 && s.PainterRegion == "")
                {
                    string id = GameData.RegionIds.Where(n => Deep.Present(s.Regions[n]))
                        .OrderByDescending(n => n == "latin_america").ThenByDescending(n => s.Regions[n].Population.Followers).FirstOrDefault();
                    if (id != null)
                        return new Page(id == "latin_america" ? "The Painter of Buenos Aires" : "The Painter of the Drowned City",
                            "Inez has painted a city she has never seen. Last night twelve visitors dreamt of the same door. This morning a thirteenth name appeared in her guest book.",
                            id, "inspire", "ordain", "burn_canvas");
                }
                if (s.PainterRegion != "" && s.ElapsedMonths >= s.PainterReturn && !Done("open_door", "seal_door"))
                {
                    string memory = Chosen(s, "ordain") ? "The prophet has filled a church with copies of the door."
                        : Chosen(s, "inspire") ? "Every visitor has painted the same door at home." : "A perfect door of ash has risen on the gallery wall.";
                    return new Page("The Thirteenth Visitor", memory + " Inspector Vale is on the other side, knocking from beneath the sea.",
                        s.PainterRegion, "open_door", "seal_door");
                }
                if (s.InspectorRegion != "" && !Done("forge", "bait"))
                    return new Page("The Man with the Broken Watch", "Inspector Vale has matched the dates of the disappearances to the tides. His red pencil circles the next address. A clerk offers you the file.",
                        s.InspectorRegion, "forge", "bait");
                if (s.Awareness >= 40 && !Done("broadcast", "blackout"))
                {
                    string id = GameData.RegionIds.Where(n => Deep.Present(s.Regions[n])).OrderByDescending(n => s.Regions[n].Exposure).FirstOrDefault();
                    if (id != null) return new Page("The Wireless Choir", "Every station carries the same low note. A newsreader begins to recite the names of your faithful.", id, "broadcast", "blackout");
                }
            }
            if (s.Status != "awakening") return null;
            string altar = Altar(s);
            if (altar == null) return null;
            if (!Done("feed_dream", "veil_dream"))
                return new Page("I · The Dreams", "The faithful lie down facing the sea. The oldest voice asks what to send through the sleeping city. At the breach a ward woven over 48 months can shield the altars.",
                    altar, "feed_dream", "veil_dream");
            if (Phase(s) >= 2 && !Done("ward", "stand", "yield_altar"))
                return new Page("II · The Breach", $"The lodges move as one. Their divers have found the altar in {GameData.Regions[altar].Name}. All exposed altars without respite face an inquiry. Your ward holds {s.Ward}/{Deep.WardMonths} months.",
                    altar, "ward", "stand", "yield_altar");
            if (Phase(s) == 3 && !Done("hunger", "patience"))
                return new Page("III · The Waking", "The ocean withdraws. A congregation can now be consumed from the Rites tab. If a necessary altar perishes, the last beat must wait.",
                    altar, "hunger", "patience");
            return null;
        }

        internal static ActionPreview Preview(GameState s, string action, string id)
        {
            var page = Current(s);
            var a = GameData.Actions[action];
            var p = new ActionPreview { Effect = a.Description, Risk = "", Reason = "", Influence = a.Influence, Dread = a.Dread };
            bool otherAltar = action == "veil_dream" && s.RiteSites.Contains(id) && s.Regions[id].Site.Invested;
            if (page == null || page.Region != id && !otherAltar || !page.Choices.Contains(action)) p.Reason = "This page is closed.";
            else if (action == "ward" && s.Ward < Deep.WardMonths) p.Reason = "Keep a prepared altar for 48 months before alignment.";
            else if (action == "yield_altar") p.Effect = $"Lose {Damage(s)} months of preparation here. Every unprotected altar faces an inquiry.";
            else if (s.Influence < p.Influence) p.Reason = $"Need {p.Influence} Influence.";
            else if (s.Dread < p.Dread) p.Reason = $"Need {p.Dread} Dread.";
            if (action == "stand" && page != null && page.Choices.Contains(action))
            {
                p.Effect += " " + string.Join(" · ", s.RiteSites.Select(n =>
                {
                    var cell = s.Regions[n];
                    int cost = DiversPrice(cell);
                    bool falls = GameEngine.SiteReady(s, cell) && cell.Population.Followers - cost < Derived.SiteRequirement(cell);
                    return $"{GameData.Regions[n].Name} −{cost}" + (falls ? " (loses support)" : "");
                }));
            }
            p.Ok = p.Reason == "";
            return p;
        }

        internal static void Apply(GameState s, string action, string id)
        {
            var r = s.Regions[id];
            if (action == "inspire" || action == "ordain" || action == "burn_canvas")
            {
                s.PainterRegion = id;
                s.PainterReturn = s.ElapsedMonths + 24;
            }
            void Notice(int change) => s.Awareness = Derived.ClampPct(s.Awareness + change);
            switch (action)
            {
                case "inspire": Derived.Recruit(r, 80); r.Madness = Derived.ClampPct(r.Madness + 20); break;
                case "ordain": Notice(6); break;
                case "burn_canvas": r.Exposure = GameEngine.EvidenceFloor(r); Notice(-3); break;
                case "open_door": GameEngine.GrantDread(s, 45); Inspector.Follow(s, id); Notice(4); break;
                case "seal_door": Notice(-4); break;
                case "forge": s.InspectorDue += 12; break;
                case "bait": GameEngine.GrantDread(s, 25); r.Exposure = Derived.ClampPct(r.Exposure + 15); break;
                case "broadcast": Derived.Recruit(r, 100); Notice(6); break;
                case "blackout": Notice(-5); r.Exposure = Derived.ClampPct(r.Exposure + 15); break;
                case "feed_dream": GameEngine.GrantDread(s, 45); Notice(5); break;
                case "veil_dream": r.ThreatGraceUntil = s.ElapsedMonths + Balance.ThreatGraceMonths; break;
                case "ward": s.Ward = 0; break;
                case "stand":
                case "yield_altar":
                    if (action == "stand")
                    {
                        foreach (string n in s.RiteSites)
                            s.Telemetry.Sacrificed += Derived.LoseFollowers(s.Regions[n], DiversPrice(s.Regions[n]));
                    }
                    else
                    {
                        r.Site.Recoverable = Damage(s);
                        r.Site.Progress -= r.Site.Recoverable;
                    }
                    foreach (string n in GameData.RegionIds)
                        if (s.Regions[n].Site.Invested && Deep.Present(s.Regions[n]) && GameEngine.ThreatGraceLeft(s, n) == 0)
                            Director.ScheduleThreat(s, n, true);
                    break;
                case "hunger": GameEngine.GrantDread(s, 60); Notice(6); break;
                case "patience": Notice(-4); break;
            }
        }

        public static string Ending(GameState s) =>
            s.RiteMonthsRequired == Balance.ProcessionRiteMonths ? "The procession walks into the surf. By morning every church bell rings underwater."
            : GameEngine.HasTalent(s, "dreams_of_rlyeh") ? "The dreamers open their eyes together. The sea is inside the house."
            : GameEngine.HasTalent(s, "world_forgets") ? "Vale opens the last file. Every page is blank, including the one bearing his name."
            : "A black stair rises through the foam. The faithful hear the first breath.";
    }
}
