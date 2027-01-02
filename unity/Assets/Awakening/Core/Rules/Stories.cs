using System;
using System.Linq;

namespace Awakening.Core.Rules
{
    // The saved decision ledger also identifies unresolved pages after a reload.
    public sealed class Page
    {
        /// <summary>Stable id for playtest records.</summary>
        public readonly string Id;
        public readonly string Title, Text, Region;
        public readonly string[] Choices;
        public Page(string id, string title, string text, string region, params string[] choices)
        {
            Id = id; Title = title; Text = text; Region = region; Choices = choices;
        }
    }

    public static class Stories
    {
        static readonly ActionRules Rules = new ActionRules(ActionKind.Choice, Preview, Apply);
        internal static readonly ActionDefinition[] Actions =
        {
            Rules.Define("claim_patron", "Claim the patron", "A secret patron yields Influence every month.", influence: Balance.PactInfluence),
            Rules.Define("seed_shore", "Seed the distant shore", "A new cell across the sea, beyond any border you hold.", influence: 30),
            Rules.Define("refuse_both", "Answer neither", "Keep what you have. The patron leaves and the ship sails empty."),
            Rules.Define("harvest_ward", "Harvest the dream", "+30 Dread tonight. +5 awareness.", influence: 10),
            Rules.Define("nurse_ward", "Let it ripen", "+20 Madness here: a slow yield of Dread and a quicker altar."),
            Rules.Define("forge_census", "Forge the census", "Nobody is missing. +8 Exposure here.", influence: 25),
            Rules.Define("yield_names", "Yield forty names", "Forty faithful confess to an ordinary crime.", followers: Balance.CensusFollowers),
            Rules.Define("keep_silent", "Say nothing", "Pay nothing. Inspector Vale arrives here in 12 months."),
            Rules.Define("inspire", "Inspire the painter", "Up to 80 recruits here and +20 Madness."),
            Rules.Define("ordain", "Anoint a prophet", "+1 Dread each month while this cell is active. +6 awareness."),
            Rules.Define("burn_canvas", "Burn the canvases", "Remove local evidence down to its floor. Vale finds no trail before the summer of 1915."),
            Rules.Define("open_door", "Let him in", "+45 Dread and +4 awareness. The painter's bargain is called in."),
            Rules.Define("seal_door", "Brick up the door", "Lose 4 awareness. No new inquiry here for 12 months."),
            Rules.Define("forge", "Forge the date", "Delay Vale by 12 months.", influence: 25),
            Rules.Define("bait", "Leave the file", "+25 Dread and +15 Exposure in the marked cell."),
            Rules.Define("broadcast", "Sing their names", "Up to 100 recruits here and +6 awareness."),
            Rules.Define("blackout", "Cut the wires", "Lose 5 awareness. The saboteurs leave 15 Exposure here."),
            Rules.Define("kill_witnesses", "Silence the witnesses", "Destroy the testimony. +6 awareness.", followers: 40),
            Rules.Define("allow_inquiry", "Let Vale investigate", "Keep the congregation. Vale can verify the relic on his next visit."),
            Rules.Define("wake_relic", "Wake the relic", "Erase Vale’s testimony in a dream. +20 Madness here.", dread: 25),
            Rules.Define("read_wire", "Read the wire", "Vale now prioritizes altars. Intercept the next clue before the lodges learn the seal."),
            Rules.Define("take_manuscript", "Steal the translation", "The lodge needs six extra months to replace the manuscript.", influence: 50),
            Rules.Define("summon_storm", "Call a storm", "Forty lives to stop the ship. Delay Europe by 12 months.", followers: 40),
            Rules.Define("turn_bell", "Corrupt Professor Bell", "A false translation delays Europe by 18 months. +20 Madness here.", dread: 45),
            Rules.Define("let_pass", "Let the ship pass", "Keep your resources. Europe can finish its circle on time."),
            Rules.Define("feed_dream", "Feed the sleepers", "+45 Dread and +5 awareness."),
            Rules.Define("veil_dream", "Veil this altar", "No fresh inquiry here for 5 months. Existing threats remain."),
            Rules.Define("ward", "Break the ward", "Spend the ward to avert the coordinated strike."),
            Rules.Define("stand", "Pay the divers", "Keep your preparation. Give up a sixth of each founding flock, a third at 50+ Madness. Unprotected altars face inquiries.", dread: 80),
            Rules.Define("yield_altar", "Yield the plans", "Let the divers take the altar plans."),
            Rules.Define("hunger", "Answer the hunger", "+60 Dread and +6 awareness."),
            Rules.Define("patience", "Wait in silence", "Lose 4 awareness."),
        };

        /// <summary>Every page id, as playtest records name them.</summary>
        public static readonly string[] PageIds = { "pact", "sleepless_ward", "painter", "census", "thirteenth_visitor", "broken_watch", "wireless_choir", "relic", "revelation", "translation", "rite_dreams", "rite_breach", "rite_waking" };
        public static readonly string[] Patrons = { "Ilse Marrow, the contralto", "Corvin Ashgrove, the tragedian", "Teodora Linn, the violinist" };
        public const string PactTitle = "The Salon and the Steamer", WardTitle = "The Sleepless Ward", PainterTitle = "The Painter of the Drowned City",
            CensusTitle = "The Census of the Missing", VisitorTitle = "The Thirteenth Visitor";
        static string PatronName(GameState s) => Patrons[s.Cthulhu().Patron].Split(',')[0];

        /// <summary>Draws the pact's patron and port once the first cell stands, and announces both (alignment-10).</summary>
        internal static void Begin(GameState s, string home)
        {
            var ports = GameData.RegionIds.Where(id => id != home && !GameData.Regions[home].Adjacent.Contains(id)).ToArray();
            s.Cthulhu().PactRegion = ports[(int)Math.Floor(Director.Random(s) * ports.Length)];
            s.Cthulhu().Patron = (int)Math.Floor(Director.Random(s) * Patrons.Length);
            Derived.AddLog(s, $"Two mortals have heard you: {Patrons[s.Cthulhu().Patron]}, and a captain bound for {GameData.Regions[s.Cthulhu().PactRegion].Name}. They ask for your answer once you hold {Balance.PactInfluence} Influence, or in month {Balance.PactDeadline} at the latest.");
        }
        /// <summary>The steamer's port, or another empty shore if the cult already landed there.</summary>
        public static string Port(GameState s) => s.Regions[s.Cthulhu().PactRegion].Population.Followers <= 0 ? s.Cthulhu().PactRegion
            : GameData.RegionIds.FirstOrDefault(id => s.Regions[id].Population.Followers <= 0) ?? "";
        /// <summary>The cult chose the patron and the refused captain keeps this port closed for a time.</summary>
        public static bool ShoreClosed(GameState s, string id) => id == s.Cthulhu().PactRegion && Chosen(s, "claim_patron") && s.ElapsedMonths < Balance.ClosedShoreMonths;
        /// <summary>A patron the cult turned away remembers it.</summary>
        public static bool PatronSpurned(GameState s) => Chosen(s, "seed_shore") || Chosen(s, "refuse_both");
        public static bool PactAnswered(GameState s) => PatronSpurned(s) || Chosen(s, "claim_patron");
        static int AgendaResumes(GameState s) => s.Cthulhu().AgendaMonth + GameData.Difficulties[s.Difficulty].AgendaGap;
        // A resumed alignment-10 run can have answered a side page before the pact.
        public static bool CanOfferPactEarly(GameState s) => !PactAnswered(s) && (s.Cthulhu().AgendaMonth == 0 || s.ElapsedMonths >= AgendaResumes(s));
        static string LargestCell(GameState s) => GameData.RegionIds.Where(n => Derived.Present(s.Regions[n]))
            .OrderByDescending(n => s.Regions[n].Population.Followers).FirstOrDefault();

        /// <summary>
        /// The next page the calendar already holds, and the first month it can open; null when none is set. It never
        /// looks at chance: what the player reads here is what will happen.
        /// </summary>
        public static (string id, string title, int month)? Next(GameState s)
        {
            if (s.Status != "playing") return null;
            int after = AgendaResumes(s);
            if (!PactAnswered(s)) return ("pact", PactTitle, Math.Max(after, Balance.PactDeadline));
            if (!Chosen(s, "harvest_ward") && !Chosen(s, "nurse_ward")) return ("sleepless_ward", WardTitle, Math.Max(after, Balance.WardMonth));
            if (s.Cthulhu().PainterRegion == "") return ("painter", PainterTitle, Math.Max(after, Balance.PainterMonth));
            if (!Chosen(s, "forge_census") && !Chosen(s, "yield_names") && !Chosen(s, "keep_silent")) return ("census", CensusTitle, Math.Max(after, Balance.CensusMonth));
            if (!Chosen(s, "open_door") && !Chosen(s, "seal_door")) return ("thirteenth_visitor", VisitorTitle, Math.Max(after, s.Cthulhu().PainterReturn));
            return null;
        }
        public static int Phase(GameState s) => s.Status != "awakening" ? 0 : s.Cthulhu().FinalProgress * 3 < s.Cthulhu().RiteMonthsRequired ? 1
            : s.Cthulhu().FinalProgress * 3 < 2 * s.Cthulhu().RiteMonthsRequired ? 2 : 3;
        public static string PhaseName(GameState s) => Phase(s) switch { 1 => "THE DREAMS", 2 => "THE BREACH", 3 => "THE WAKING", _ => "" };
        public static bool Chosen(GameState s, string id) => s.ActionCounts.ContainsKey(id);
        public static int ProphetDread(GameState s) => s.Cthulhu().PainterRegion != "" && Chosen(s, "ordain") && !Chosen(s, "open_door") && Derived.Present(s.Regions[s.Cthulhu().PainterRegion]) ? 1 : 0;
        public static string Altar(GameState s) => GameData.RegionIds.Where(id => s.Regions[id].Site.Invested)
            .OrderByDescending(id => s.Regions[id].Site.Progress).ThenByDescending(id => s.Regions[id].Exposure).FirstOrDefault();
        public static int Damage(GameState s) => Math.Min(12, s.Regions[Altar(s)].Site.Progress);
        static int DiversPrice(RegionState r) => (int)Math.Floor(r.Population.Followers / (GameEngine.MadnessHigh(r) ? 3 : 6));
        public static Page Current(GameState s)
        {
            if (!GameEngine.IsActive(s)) return null;
            bool Done(params string[] ids) => ids.Any(id => Chosen(s, id));
            var p = s.Cthulhu();
            if (!p.Legacy && p.RelicRegion != "")
            {
                if (!Investigation.Answered(s))
                    return new Page("relic", "The Relic Beneath the Altar",
                        "A worshipper dug a stone from beneath the altar. His bed lies empty. Three photographs and a parcel wait in Vale’s office. From inside, a voice recites the names of those present.",
                        p.RelicRegion, "kill_witnesses", "allow_inquiry", "wake_relic");
                if (p.Knowledge >= 3 && !Chosen(s, "read_wire"))
                    return new Page("revelation", "They Know His Name",
                        "A telegram from the British Museum carries a word no living scholar should know. Cthulhu. The lodges are translating the remaining inscriptions.",
                        p.EvidenceRegions[2], "read_wire");
                if (p.Knowledge == 4 && !Done("take_manuscript", "summon_storm", "turn_bell", "let_pass")
                    && p.CircleProgress.Count(n => n == Containment.Months) == 2
                    && Containment.Progress(s, "europe") >= 0 && Containment.Progress(s, "europe") < Containment.Months)
                    return new Page("translation", "The Last Translation",
                        $"Two circles stand. Professor Arthur Bell sails for London with the final inscription. In {Containment.Months - Containment.Progress(s, "europe")} months the European lodge can finish the third circle.",
                        LargestCell(s) ?? p.RelicRegion, "take_manuscript", "summon_storm", "turn_bell", "let_pass");
            }
            if (s.Status == "playing")
            {
                if (Next(s) is (string next, _, int month) && (s.ElapsedMonths >= month || next == "pact" && CanOfferPactEarly(s) && s.Influence >= Balance.PactInfluence))
                {
                    string cell = LargestCell(s);
                    if (next == "thirteenth_visitor")
                    {
                        string memory = Chosen(s, "ordain") ? "The prophet has filled a church with copies of the door."
                            : Chosen(s, "inspire") ? "Every visitor has painted the same door at home." : "A perfect door of ash has risen on the gallery wall.";
                        return new Page("thirteenth_visitor", VisitorTitle, memory + " Someone is on the other side, knocking from beneath the sea.",
                            s.Cthulhu().PainterRegion, "open_door", "seal_door");
                    }
                    if (cell == null) return null;
                    if (next == "pact")
                    {
                        string port = Port(s);
                        if (port == "")
                            return new Page("pact", PactTitle, $"Every shore already bears your mark. {Patrons[s.Cthulhu().Patron]}, offers your name to a thousand silent faces.",
                                cell, "claim_patron", "refuse_both");
                        return new Page("pact", PactTitle, $"{Patrons[s.Cthulhu().Patron]}, offers your name to a thousand silent faces. At the quay a steamer raises its anchor for {GameData.Regions[port].Name}. Only one shall carry your dream.",
                            cell, "claim_patron", "seed_shore", "refuse_both");
                    }
                    if (next == "sleepless_ward")
                        return new Page("sleepless_ward", WardTitle, "Nineteen patients wake at the same minute and describe the same stair. The physicians have locked the doors and sent for no one.",
                            cell, "harvest_ward", "nurse_ward");
                    if (next == "census")
                        return new Page("census", CensusTitle, "A clerk has counted the beds that nobody sleeps in. "
                            + (PatronSpurned(s) ? $"{PatronName(s)}, whom you turned away, has offered to testify." : "The sum is on its way to the ministry."),
                            cell, "forge_census", "yield_names", "keep_silent");
                    string studio = Derived.Present(s.Regions["latin_america"]) ? "latin_america" : cell;
                    return new Page("painter", studio == "latin_america" ? "The Painter of Buenos Aires" : PainterTitle,
                        "Inez has painted a city she has never seen. Last night twelve visitors dreamt of the same door. This morning a thirteenth name appeared in her guest book.",
                        studio, "inspire", "ordain", "burn_canvas");
                }
                bool rested = PactAnswered(s) && s.ElapsedMonths >= AgendaResumes(s);
                if (rested && s.InspectorRegion != "" && !Done("forge", "bait"))
                    return new Page("broken_watch", "The Man with the Broken Watch", "Inspector Vale has matched the dates of the disappearances to the tides. His red pencil circles the next address. A clerk offers you the file.",
                        s.InspectorRegion, "forge", "bait");
                if (rested && s.Awareness >= 40 && !Done("broadcast", "blackout"))
                {
                    string id = GameData.RegionIds.Where(n => Derived.Present(s.Regions[n])).OrderByDescending(n => s.Regions[n].Exposure).FirstOrDefault();
                    if (id != null) return new Page("wireless_choir", "The Wireless Choir", "Every station carries the same low note. A newsreader begins to recite the names of your faithful.", id, "broadcast", "blackout");
                }
            }
            if (s.Status != "awakening") return null;
            string altar = Altar(s);
            if (altar == null) return null;
            if (!Done("feed_dream", "veil_dream"))
                return new Page("rite_dreams", "I · The Dreams", "The faithful lie down facing the sea. The oldest voice asks what to send through the sleeping city. At the breach a ward woven over 48 months can shield the altars.",
                    altar, "feed_dream", "veil_dream");
            if (Phase(s) >= 2 && !Done("ward", "stand", "yield_altar"))
                return new Page("rite_breach", "II · The Breach", $"The lodges move as one. Their divers have found the altar in {GameData.Regions[altar].Name}. All exposed altars without respite face an inquiry. Your ward holds {s.Cthulhu().Ward}/{Deep.WardMonths} months.",
                    altar, "ward", "stand", "yield_altar");
            if (Phase(s) == 3 && !Done("hunger", "patience"))
                return new Page("rite_waking", "III · The Waking", "The ocean withdraws. A congregation can now be consumed from the Rites tab. If a necessary altar perishes, the last beat must wait.",
                    altar, "hunger", "patience");
            return null;
        }

        static ActionPreview Preview(GameState s, string action, string id)
        {
            var page = Current(s);
            var a = s.God.Actions[action];
            var p = new ActionPreview { Effect = a.Description, Reason = "", Influence = a.Influence, Dread = a.Dread, Followers = a.Followers };
            bool otherAltar = action == "veil_dream" && s.Cthulhu().RiteSites.Contains(id) && s.Regions[id].Site.Invested;
            bool census = action == "yield_names" && page?.Id == "census";
            if (page == null || page.Region != id && !otherAltar && !census || !page.Choices.Contains(action)) p.Reason = "This page is closed.";
            else if (census && !Derived.Present(s.Regions[id])) p.Reason = "Choose an active cell.";
            else if (action == "ward" && s.Cthulhu().Ward < Deep.WardMonths) p.Reason = "Keep a prepared altar for 48 months before alignment.";
            else if (action == "yield_altar") p.Effect = $"Lose {Damage(s)} months of preparation here. Every unprotected altar faces an inquiry.";
            else if (Describe(s, action, id, p)) { }
            else if (s.Influence < p.Influence) p.Reason = $"Need {p.Influence} Influence.";
            else if (s.Dread < p.Dread) p.Reason = $"Need {p.Dread} Dread.";
            if (census && p.Reason == "")
            {
                var cell = s.Regions[id];
                p.Effect = Derived.SupportAfterLoss(cell, p.Followers);
                if (page.Region != id)
                    p.Effect += $" Filed for {GameData.Regions[page.Region].Name}. +{Js.Num(Math.Round(Math.Min(Balance.CensusTransferExposure, 100 - cell.Exposure), 2))} Exposure here.";
            }
            if (action == "stand" && page != null && page.Choices.Contains(action))
            {
                p.Effect += " " + string.Join(" · ", s.Cthulhu().RiteSites.Select(n =>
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

        /// <summary>
        /// Prices and words of the pages of the first years, whose terms depend on earlier choices. Returns true when
        /// the choice cannot be paid, with the reason already written.
        /// </summary>
        static bool Describe(GameState s, string action, string id, ActionPreview p)
        {
            var r = s.Regions[id];
            switch (action)
            {
                case "kill_witnesses":
                case "summon_storm":
                    p.Effect += " " + Derived.SupportAfterLoss(r, p.Followers);
                    break;
                case "allow_inquiry":
                    string target = s.InspectorRegion == "" ? id : s.InspectorRegion;
                    p.Effect = $"Vale visits {GameData.Regions[target].Name} in {InquiryMonths(s)} mo. Proof raises occult knowledge to Suspicion. Gather elsewhere to divert him once.";
                    break;
                case "wake_relic":
                    p.Effect = $"Vale loses the relic clue. Madness here {Js.Num(r.Madness)} → {Js.Num(Math.Min(100, r.Madness + 20))}.";
                    break;
                case "claim_patron":
                    p.Effect = $"{PatronName(s)} earns you +{Js.Num(Balance.PatronInfluence)} Influence a month in secret and can later hasten an altar here. +5 Exposure."
                        + (s.ElapsedMonths >= Balance.ClosedShoreMonths || s.Regions[s.Cthulhu().PactRegion].Population.Followers > 0 ? "" : $" The captain closes {GameData.Regions[s.Cthulhu().PactRegion].Name}: a cell there costs {Balance.ClosedShoreCost} Influence for {Balance.ClosedShoreMonths - s.ElapsedMonths} months.");
                    break;
                case "seed_shore":
                    p.Effect = $"{Balance.ShoreFollowers} faithful land in {GameData.Regions[Port(s)].Name}, beyond any border you hold. +2 awareness. {PatronName(s)} will not forget the slight.";
                    break;
                case "refuse_both":
                    p.Effect = $"Keep what you have. The ship sails empty and {PatronName(s)} will not forget the slight.";
                    break;
                case "forge_census":
                    if (PatronSpurned(s)) { p.Influence = Balance.CensusWitnessCost; p.Effect = $"Nobody is missing, and nobody believes {PatronName(s)}. +8 Exposure here."; }
                    break;
                case "open_door":
                    p.Effect = "+45 Dread and +4 awareness. " + (Chosen(s, "ordain") ? "The prophet walks through and is not seen again: the monthly Dread ends."
                        : Chosen(s, "inspire") ? $"{VisitorToll(r)} of the painter's faithful follow the voice down."
                        : "Vale smells the smoke of the burnt canvases and arrives in 6 months.");
                    break;
                case "burn_canvas":
                    if (s.InspectorRegion != "") p.Effect = $"Remove local evidence down to its floor. Vale loses {Balance.ValeBurntMonth - Balance.ValeMonth} months.";
                    break;
                case "seal_door":
                    if (Chosen(s, "ordain")) p.Effect += " The prophet stays.";
                    break;
            }
            // The pact's deadline never leaves the poor without a choice: what the purse lacks is paid in faithful.
            if ((action == "claim_patron" || action == "seed_shore") && s.Influence < p.Influence)
            {
                int purse = (int)Math.Floor(s.Influence);
                p.Followers = (p.Influence - purse) * Balance.FleshPerInfluence;
                p.Influence = purse;
                p.Effect += $" What the purse lacks is paid in flesh: {p.Followers} faithful here.";
            }
            if (p.Followers > 0 && r.Population.Followers < p.Followers + Balance.FleshKeep) p.Reason = $"Need {p.Followers + Balance.FleshKeep} local followers.";
            return p.Reason != "";
        }
        // Keep an appointment already promised by the census or watch, including a paid respite.
        static int InquiryMonths(GameState s) => s.InspectorRegion != "" ? s.InspectorDue - s.ElapsedMonths
            : Math.Max(12, s.InspectorDue - s.ElapsedMonths);
        static int VisitorToll(RegionState r) => (int)Math.Min(30, Math.Floor(r.Population.Followers / 2));

        static void Apply(GameState before, GameState s, string action, string id, ActionPreview preview)
        {
            int followers = preview.Followers;
            var r = s.Regions[id];
            if (followers > 0) s.Telemetry.Sacrificed += Derived.LoseFollowers(r, followers);
            // The investigation has its own deadlines and must not postpone the original agenda.
            if (s.Status == "playing" && Current(before)?.Id is not ("relic" or "revelation" or "translation"))
                s.Cthulhu().AgendaMonth = s.ElapsedMonths;
            if (action == "inspire" || action == "ordain" || action == "burn_canvas")
            {
                s.Cthulhu().PainterRegion = id;
                s.Cthulhu().PainterReturn = s.ElapsedMonths + Balance.PainterReturnMonths;
            }
            void Notice(int change) => s.Awareness = Derived.ClampPct(s.Awareness + change);
            switch (action)
            {
                case "inspire": Derived.Recruit(r, 80); r.Madness = Derived.ClampPct(r.Madness + 20); break;
                case "ordain": Notice(6); break;
                case "burn_canvas":
                    r.Exposure = GameEngine.EvidenceFloor(r);
                    if (s.InspectorRegion == "") s.InspectorDue = Math.Max(s.InspectorDue, Balance.ValeBurntMonth);
                    else s.InspectorDue += Balance.ValeBurntMonth - Balance.ValeMonth;
                    break;
                case "open_door":
                    GameEngine.GrantDread(s, 45); Notice(4);
                    if (Chosen(s, "inspire")) s.Telemetry.Sacrificed += Derived.LoseFollowers(r, VisitorToll(r));
                    else if (Chosen(s, "burn_canvas")) Inspector.Summon(s, id, 6);
                    break;
                case "seal_door": Notice(-4); r.ThreatGraceUntil = Math.Max(r.ThreatGraceUntil, s.ElapsedMonths + Balance.SealedDoorGrace); break;
                case "claim_patron":
                    r.Figure = new Figure { Kind = "celebrity" };
                    r.Exposure = Derived.ClampPct(r.Exposure + 5);
                    break;
                case "seed_shore":
                    var shore = s.Regions[Port(s)];
                    Derived.Recruit(shore, Balance.ShoreFollowers);
                    shore.Exposure = Derived.ClampPct(shore.Exposure + 3);
                    Notice((int)Balance.ShoreAwareness);
                    break;
                case "harvest_ward": GameEngine.GrantDread(s, 30); Notice(5); break;
                case "nurse_ward": r.Madness = Derived.ClampPct(r.Madness + 20); break;
                case "forge_census": r.Exposure = Derived.ClampPct(r.Exposure + 8); break;
                case "keep_silent": Inspector.Summon(s, id, 12); break;
                case "forge": s.InspectorDue += 12; break;
                case "bait": GameEngine.GrantDread(s, 25); r.Exposure = Derived.ClampPct(r.Exposure + 15); break;
                case "broadcast": Derived.Recruit(r, 100); Notice(6); break;
                case "blackout": Notice(-5); r.Exposure = Derived.ClampPct(r.Exposure + 15); break;
                case "kill_witnesses": Notice(6); break;
                case "allow_inquiry":
                    if (s.InspectorRegion == "")
                    {
                        s.InspectorRegion = id;
                        s.InspectorDue = s.ElapsedMonths + InquiryMonths(before);
                    }
                    Investigation.Open(s, true);
                    break;
                case "wake_relic":
                case "turn_bell":
                    r.Madness = Derived.ClampPct(r.Madness + 20);
                    if (action == "turn_bell") s.Cthulhu().TranslationDue = s.ElapsedMonths + 18;
                    break;
                case "take_manuscript": s.Cthulhu().TranslationDue = s.ElapsedMonths + 6; break;
                case "summon_storm": s.Cthulhu().TranslationDue = s.ElapsedMonths + 12; break;
                case "read_wire": case "let_pass": break;
                case "feed_dream": GameEngine.GrantDread(s, 45); Notice(5); break;
                case "veil_dream": r.ThreatGraceUntil = Math.Max(r.ThreatGraceUntil, s.ElapsedMonths + Balance.ThreatGraceMonths); break;
                case "ward": s.Cthulhu().Ward = 0; break;
                case "stand":
                case "yield_altar":
                    if (action == "stand")
                    {
                        foreach (string n in s.Cthulhu().RiteSites)
                            s.Telemetry.Sacrificed += Derived.LoseFollowers(s.Regions[n], DiversPrice(s.Regions[n]));
                    }
                    else
                    {
                        r.Site.Recoverable = Damage(s);
                        r.Site.Progress -= r.Site.Recoverable;
                    }
                    foreach (string n in GameData.RegionIds)
                        if (s.Regions[n].Site.Invested && Derived.Present(s.Regions[n]) && GameEngine.ThreatGraceLeft(s, n) == 0)
                            Director.ScheduleThreat(s, n, true);
                    break;
                case "hunger": GameEngine.GrantDread(s, 60); Notice(6); break;
                case "patience": Notice(-4); break;
                case "yield_names":
                    string origin = LargestCell(before);
                    if (origin != id)
                    {
                        s.Cthulhu().CensusFor = origin;
                        s.Cthulhu().CensusFrom = id;
                        r.Exposure = Derived.ClampPct(r.Exposure + Balance.CensusTransferExposure);
                    }
                    break;
                case "refuse_both": break;
                default: throw new InvalidOperationException("Missing story effect: " + action);
            }
        }

        /// <summary>Which of the four awakenings a won run tells.</summary>
        public static string Finale(GameState s) => s.Cthulhu().RiteMonthsRequired == Balance.ProcessionRiteMonths ? "procession"
            : GameEngine.HasTalent(s, "dreams_of_rlyeh") ? "dreams" : GameEngine.HasTalent(s, "world_forgets") ? "blank_file" : "black_stair";
        public static string Ending(GameState s)
        {
            string ending = Finale(s) switch
            {
                "procession" => "The procession walks into the surf. By morning every church bell rings underwater.",
                "dreams" => "The dreamers open their eyes together. The sea is inside the house.",
                "blank_file" => "Vale opens the last file. Every page is blank, including the one bearing his name.",
                _ => "A black stair rises through the foam. The faithful hear the first breath.",
            };
            if (s.Cthulhu().Legacy || !Investigation.Answered(s)) return ending;
            string memory = Chosen(s, "turn_bell") ? "Bell’s false inscription shines beneath the waves."
                : Chosen(s, "summon_storm") ? "Forty drowned voices call Bell’s ship home."
                : Chosen(s, "take_manuscript") ? "The missing translation lies beneath the altar."
                : Chosen(s, "let_pass") ? "Bell reads his translation aloud. The seal will not hold."
                : Chosen(s, "kill_witnesses") ? "The forty witnesses speak again."
                : Chosen(s, "wake_relic") ? "The stone wakes in Vale’s hand."
                : s.Regions.Values.Any(cell => cell.Revealed) ? "The faithful gather in the streets where Vale once photographed them."
                : "Vale opens the parcel. The voice knows his name.";
            return ending + " " + memory;
        }
    }
}
