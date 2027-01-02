using System;
using System.Globalization;
using Awakening.Core.Dev;
using Awakening.Core.Rules;

static class Program
{
    static int Main(string[] args)
    {
        if (args.Length >= 1 && args[0] == "measure" && args.Length <= 4)
        {
            int seeds = 24;
            bool includeD29 = false;
            string difficulty = "normal";
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--d29" && !includeD29) { includeD29 = true; continue; }
                if (args[i].StartsWith("--seeds=", StringComparison.Ordinal)
                    && int.TryParse(args[i].Substring(8), NumberStyles.None, CultureInfo.InvariantCulture, out seeds) && seeds >= 1) continue;
                if (args[i].StartsWith("--difficulty=", StringComparison.Ordinal) && Array.IndexOf(GameData.DifficultyIds, args[i].Substring(13)) >= 0)
                {
                    difficulty = args[i].Substring(13);
                    continue;
                }
                return Usage();
            }
            Measure.Run(seeds, null, difficulty, includeD29);
            return 0;
        }
        if (args.Length >= 3 && args.Length <= 4 && args[0] == "trace")
        {
            // trace <strategy> <seed> [difficulty]: every 6th month of one bot run, for tuning.
            string difficulty = args.Length == 4 ? args[3] : "normal";
            if (Array.IndexOf(GameData.DifficultyIds, difficulty) < 0 ||
                Array.IndexOf(Playthrough.Strategies, args[1]) < 0 && Array.IndexOf(Playthrough.D29Strategies, args[1]) < 0) return Usage();
            var previous = (0, 0, 0, 0);
            var end = Playthrough.Play(args[1], args[2], Balance.Deadline, s =>
            {
                var current = (s.Cthulhu().Knowledge, Containment.Active(s), Uses(s, "intercept"), Uses(s, "sabotage"));
                if (s.ElapsedMonths % 6 != 0 && s.Status != "awakening" && current == previous) return;
                previous = current;
                var parts = new System.Collections.Generic.List<string>();
                foreach (string id in GameData.RegionIds)
                {
                    var r = s.Regions[id];
                    if (r.Population.Followers <= 0) continue;
                    parts.Add(string.Format(CultureInfo.InvariantCulture, "{0}:{1:0}f M{2:0} E{3:0}{4}{5}{6}", id.Substring(0, 3), r.Population.Followers, r.Madness, r.Exposure,
                        r.Site.Invested ? " s" + r.Site.Progress : "", r.Threat != null ? " T" + r.Threat.Kind.Substring(0, 1) + r.Threat.Severity : "", r.Scattered ? " X" : ""));
                }
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "m{0} {1} I{2:0} D{3:0} A{4:0.0} rite{5} t[{6}] {8} | {7}", s.ElapsedMonths, s.Status, s.Influence, s.Dread, s.Awareness,
                    s.Cthulhu().FinalProgress, string.Join(",", s.Talents), string.Join(" | ", parts), Report(s)));
            }, difficulty);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "END m{0} {1} {2} A{3:0.0} D{4:0} rite{5}/{6} dreams{7} {8}", end.ElapsedMonths, end.Status, end.ResultCode, end.Awareness, end.Dread, end.Cthulhu().FinalProgress, end.Cthulhu().RiteMonthsRequired, end.Cthulhu().DreamRiteMonths, Report(end)));
            return 0;
        }
        if (args.Length == 2 && args[0] == "regenerate-goldens")
        {
            GoldenTraces.Regenerate(args[1], Console.Out);
            return 0;
        }
        return Usage();
    }
    static int Uses(GameState state, string id) => state.ActionCounts.TryGetValue(id, out int count) ? count : 0;
    static string Report(GameState s) => string.Format(CultureInfo.InvariantCulture,
        "knowledge{0} circles{1} seal{2}/{3} intercept{4} sabotage{5}",
        s.Cthulhu().Knowledge, Containment.Active(s), s.Cthulhu().Containment, Containment.Goal, Uses(s, "intercept"), Uses(s, "sabotage"));

    static int Usage()
    {
        Console.Error.WriteLine("Usage: measure [--d29] [--seeds=N] [--difficulty=easy|normal|hard] | trace <early|late|terror|secrecy|race|sabotage> <seed> [difficulty] | regenerate-goldens <dir>");
        return 2;
    }
}
