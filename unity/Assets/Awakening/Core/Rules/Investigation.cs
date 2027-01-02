using System;
using System.Collections.Generic;
using System.Linq;
using static Awakening.Core.Json.JsonFields;

namespace Awakening.Core.Rules
{
    public sealed partial class CthulhuProgress
    {
        public string RelicRegion = "";
        // The trail starts in ClueRegion. Vale's destination and deadline remain on GameState.
        public string ClueRegion = "", ClueKind = "";
        public bool ClueDiverted, ClueDelayed;
        public List<string> EvidenceRegions = new List<string>();
        public int Knowledge => EvidenceRegions.Count;
        public int TranslationDue;

        internal void CloneInvestigation(CthulhuProgress copy) =>
            copy.EvidenceRegions = new List<string>(EvidenceRegions);

        internal void WriteInvestigation(Dictionary<string, object> state)
        {
            if (RelicRegion == "" && Knowledge == 0 && ClueRegion == "" && TranslationDue == 0) return;
            state.Add("investigation", new Dictionary<string, object>
            {
                ["relic"] = RelicRegion, ["origin"] = ClueRegion, ["kind"] = ClueKind,
                ["diverted"] = ClueDiverted, ["delayed"] = ClueDelayed,
                ["evidence"] = EvidenceRegions.Cast<object>().ToList(), ["translationDue"] = TranslationDue
            });
        }

        internal static bool InvestigationAbsent(Dictionary<string, object> state) => !state.ContainsKey("investigation");

        internal bool ReadInvestigation(Dictionary<string, object> v)
        {
            var actions = Record(Get(Record(Get(v, "telemetry")), "actions"));
            if (actions == null) return false;
            int Choices(params string[] ids)
            {
                int count = 0;
                foreach (var id in ids)
                {
                    if (!actions.TryGetValue(id, out object value)) continue;
                    if (!Integer(value, 1) || N(value) != 1) return 2;
                    count++;
                }
                return count;
            }
            int relic = Choices("kill_witnesses", "allow_inquiry", "wake_relic");
            int bell = Choices("take_manuscript", "summon_storm", "turn_bell", "let_pass");
            int wire = Choices("read_wire");
            if (InvestigationAbsent(v)) return relic == 0 && bell == 0 && wire == 0
                && !actions.ContainsKey("intercept") && !actions.ContainsKey("sabotage");
            int delay = actions.ContainsKey("turn_bell") ? 18 : actions.ContainsKey("summon_storm") ? 12
                : actions.ContainsKey("take_manuscript") ? 6 : 0;
            var info = Record(v["investigation"]);
            if (Legacy || info == null || !OneOf(Get(info, "relic"), GameData.RegionIds)
                || !(Get(info, "origin") is string origin) || !(Get(info, "kind") is string kind)
                || !(Get(info, "diverted") is bool diverted) || !(Get(info, "delayed") is bool delayed)
                || !(Get(info, "evidence") is List<object> evidence) || evidence.Count > 4
                || evidence.Any(id => !OneOf(id, GameData.RegionIds))
                || !Integer(Get(info, "translationDue"), N(v["elapsedMonths"]) + delay)
                || N(info["translationDue"]) < delay || delay == 0 && N(info["translationDue"]) != 0
                || Equals(v["status"], "placing") || relic > 1 || bell > 1 || wire > 1
                || evidence.Count > 0 && relic != 1 || wire == 1 && evidence.Count < 3
                || bell == 1 && (evidence.Count != 4 || wire != 1)) return false;
            if (origin == "")
            {
                if (diverted || delayed || kind != "") return false;
            }
            else if (!OneOf(origin, GameData.RegionIds) || !OneOf(kind, Investigation.Clues)
                || !OneOf(Get(v, "inspectorRegion"), GameData.RegionIds)
                || diverted == Equals(v["inspectorRegion"], origin) || relic != 1 || evidence.Count == 4
                || kind == "relic" && !actions.ContainsKey("allow_inquiry")) return false;
            RelicRegion = (string)info["relic"];
            ClueRegion = origin;
            ClueKind = kind;
            ClueDiverted = diverted;
            ClueDelayed = delayed;
            EvidenceRegions = evidence.Cast<string>().ToList();
            TranslationDue = (int)N(info["translationDue"]);
            return true;
        }
    }

    public static class Investigation
    {
        internal static readonly string[] Clues = { "relic", "photographs", "dreams", "missing names", "testimony", "letters" };
        const int ConfiscatedDread = 15;
        public static string Level(int knowledge) => knowledge switch
        {
            0 => "Ignorance", 1 => "Suspicion", 2 => "Evidence", 3 => "Revelation", _ => "Understanding"
        };

        public static void CheckAltar(GameState s, GameState before = null)
        {
            if (!(s.Progress is CthulhuProgress p) || p.Legacy || p.RelicRegion != "" || !GameEngine.IsActive(s)) return;
            foreach (var id in GameData.RegionIds)
            {
                if (!GameEngine.SiteReady(s, s.Regions[id]) || before != null && GameEngine.SiteReady(before, before.Regions[id])) continue;
                p.RelicRegion = id;
                Derived.AddLog(s, $"The first altar stands in {GameData.Regions[id].Name}. Vale receives a parcel.");
                break;
            }
        }

        public static bool HasClue(GameState s) => s.Progress is CthulhuProgress p && p.ClueRegion != "";
        public static string Report(GameState s)
        {
            if (!(s.Progress is CthulhuProgress p) || p.Legacy) return "";
            var result = $"Occult knowledge {p.Knowledge}/4 · {Level(p.Knowledge)}";
            if (p.Knowledge == 1) result += $" · next proof costs up to {ConfiscatedDread} Dread";
            if (!HasClue(s)) return result;
            return result + $" · {(p.ClueDiverted ? "decoy" : p.ClueKind)} in {GameData.Regions[s.InspectorRegion].Name} · {s.InspectorDue - s.ElapsedMonths} mo";
        }

        internal static bool Answered(GameState s) => Stories.Chosen(s, "allow_inquiry")
            || Stories.Chosen(s, "kill_witnesses") || Stories.Chosen(s, "wake_relic");

        // Each appointment has its own file. Repeated orders cannot repeatedly move the same appointment.
        internal static void Open(GameState s, bool relic = false)
        {
            if (!(s.Progress is CthulhuProgress p) || p.Legacy || p.Knowledge == 4
                || s.InspectorRegion == "" || !Answered(s) || HasClue(s)) return;
            p.ClueRegion = s.InspectorRegion;
            var r = s.Regions[p.ClueRegion];
            p.ClueKind = relic ? "relic" : r.Revealed ? "photographs" : r.Madness > 0 ? "dreams"
                : Stories.Chosen(s, "sacrifice") ? "missing names" : Stories.Chosen(s, "recruit") ? "testimony" : "letters";
            Derived.AddLog(s, $"Vale follows {p.ClueKind} in {GameData.Regions[p.ClueRegion].Name}. Verification in {s.InspectorDue - s.ElapsedMonths} months would reveal {Level(p.Knowledge + 1)}.");
        }

        public static void Intercept(GameState s)
        {
            if (!HasClue(s)) return;
            var p = s.Cthulhu();
            p.ClueRegion = p.ClueKind = "";
            p.ClueDiverted = p.ClueDelayed = false;
        }

        public static bool CanDivert(GameState s, string id) => HasClue(s) && !s.Cthulhu().ClueDiverted && id != s.InspectorRegion
            && Derived.Present(s.Regions[id]);
        public static void Divert(GameState s, string id)
        {
            if (!CanDivert(s, id)) return;
            s.InspectorRegion = id;
            s.Cthulhu().ClueDiverted = true;
            Derived.AddLog(s, $"Vale follows a decoy to {GameData.Regions[id].Name}. His deadline stands.");
        }

        public static string DecoyRisk(GameState s, string id)
        {
            if (!HasClue(s)) return "";
            var p = s.Cthulhu();
            string due = $"in {s.InspectorDue - s.ElapsedMonths} mo";
            if (CanDivert(s, id)) return $"Vale visits {GameData.Regions[id].Name} {due} instead. The clue goes cold. Only one decoy per trail.";
            if (p.ClueDiverted) return $"Decoy used. Vale visits {GameData.Regions[s.InspectorRegion].Name} {due}.";
            return $"Vale still visits here {due}.";
        }

        public static bool CanDelay(GameState s, string id) => HasClue(s) && id == s.InspectorRegion
            && !s.Cthulhu().ClueDelayed && !s.Cthulhu().ClueDiverted && s.InspectorDue + 4 <= Balance.Deadline + 24;
        public static void Delay(GameState s)
        {
            if (!CanDelay(s, s.InspectorRegion)) return;
            s.Cthulhu().ClueDelayed = true;
            s.InspectorDue += 4;
        }

        internal static void Visit(GameState s, bool reached)
        {
            if (!HasClue(s)) return;
            var p = s.Cthulhu();
            if (reached && !p.ClueDiverted) Verify(s, p.ClueRegion, p.ClueKind);
            else Derived.AddLog(s, $"Vale lost the trail in {GameData.Regions[p.ClueRegion].Name}. No new occult knowledge.");
            Intercept(s);
        }

        internal static void Verify(GameState s, string id, string source)
        {
            if (!(s.Progress is CthulhuProgress p) || p.Legacy || !Answered(s) || p.Knowledge >= 4) return;
            p.EvidenceRegions.Add(id);
            double seized = p.Knowledge == 2 ? Math.Min(s.Dread, ConfiscatedDread) : 0;
            s.Dread -= seized;
            string outcome = p.Knowledge switch
            {
                1 => "Vale tracks witnesses.", 2 => $"The lodges confiscate the relic. Lose {Js.Fixed(seized, 2)} Dread.",
                3 => "The lodges can identify altars.", _ => "The lodges can build containment circles."
            };
            Derived.AddLog(s, $"{Level(p.Knowledge)} · {source} verified in {GameData.Regions[id].Name}. {outcome}");
            if (p.Knowledge == 4) Intercept(s);
        }
    }
}
