using System.Linq;

namespace Awakening.Core.Rules
{
    public static class Inspector
    {
        public static string Report(GameState s)
        {
            if (s.InspectorRegion == "") return s.InspectorDue <= s.ElapsedMonths ? "" : $"Vale has no trail · {s.InspectorDue - s.ElapsedMonths} mo";
            return $"Vale · {GameData.Regions[s.InspectorRegion].Name} · {s.InspectorDue - s.ElapsedMonths} mo";
        }

        internal static void Follow(GameState s, string id)
        {
            if (Investigation.HasClue(s) || s.InspectorRegion == "" && s.InspectorDue > s.ElapsedMonths) return;
            if (s.InspectorRegion == "") s.InspectorDue = s.ElapsedMonths + 12;
            s.InspectorRegion = id;
            Investigation.Open(s);
            Derived.AddLog(s, $"Inspector Vale traces a dream to {GameData.Regions[id].Name}. He arrives in {s.InspectorDue - s.ElapsedMonths} months.");
        }

        /// <summary>A page puts Vale on this trail at once, even while he was bought off.</summary>
        internal static void Summon(GameState s, string id, int months)
        {
            Investigation.Intercept(s);
            s.InspectorRegion = id;
            s.InspectorDue = s.ElapsedMonths + months;
            Investigation.Open(s);
            Derived.AddLog(s, $"Inspector Vale takes the road to {GameData.Regions[id].Name}. He arrives in {months} months.");
        }

        static double Evidence(RegionState r) => r.Exposure + r.Madness + (r.Site.Invested ? 35 : 0)
            + (r.Cooldowns.ContainsKey("manifest") ? 30 : 0) + (r.Public ? 20 : 0);

        internal static void Tick(GameState s)
        {
            if (s.InspectorDue > s.ElapsedMonths || s.InspectorDue == 0 && s.Awareness < 25 && s.ElapsedMonths < Balance.ValeMonth) return;
            string here = s.InspectorRegion;
            if (here != "")
            {
                var r = s.Regions[here];
                bool reached = Derived.Present(r) && GameEngine.ThreatGraceLeft(s, here) == 0;
                Investigation.Visit(s, reached);
                if (reached)
                {
                    r.Exposure = Derived.ClampPct(r.Exposure + 12);
                    if (r.Site.Invested && r.Site.Progress > 0)
                    {
                        int loss = System.Math.Min(3, r.Site.Progress);
                        r.Site.Progress -= loss;
                        r.Site.Recoverable = loss;
                        Derived.AddLog(s, $"Vale seizes {loss} months of altar plans in {GameData.Regions[here].Name}.");
                    }
                    else Director.ScheduleThreat(s, here);
                }
                else Derived.AddLog(s, "Vale finds only an empty room and a broken watch.");
            }
            // Follow a neighbouring file before taking a fresh lead overseas.
            var candidates = GameData.RegionIds.Where(id => id != here && Derived.Present(s.Regions[id]));
            bool revealed = s.Progress is CthulhuProgress p && p.Knowledge >= 3;
            string target = candidates.OrderByDescending(id => revealed && s.Regions[id].Site.Invested)
                .ThenByDescending(id => here != "" && GameData.Regions[here].Adjacent.Contains(id))
                .ThenByDescending(id => Evidence(s.Regions[id])).FirstOrDefault();
            s.InspectorRegion = "";
            s.InspectorDue = 0;
            if (target != null) Follow(s, target);
            else if (here != "") s.InspectorDue = s.ElapsedMonths + 12;
        }
    }
}
