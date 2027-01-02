using System;
using System.Collections.Generic;
using System.Linq;
using static Awakening.Core.Json.JsonFields;

namespace Awakening.Core.Rules
{
    public sealed partial class CthulhuProgress
    {
        // Existing campaigns keep their original ending. New campaigns start with no circles.
        public bool Legacy;
        public int Containment;
        /// <summary>Months an altar stood ready before alignment. Every Containment.VigilMonths hold back one point of the seal and are spent doing so.</summary>
        public int Vigil;
        /// <summary>Unbroken months three altars stood ready before alignment. Every CthulhuRite.WatchMonths put the rite one month ahead and are kept.</summary>
        public int Watch;
        public int[] CircleProgress = Enumerable.Repeat(-1, GameData.RegionIds.Length).ToArray();
        public int[] SuspendedUntil = new int[GameData.RegionIds.Length];

        void WriteCircles(Dictionary<string, object> data)
        {
            var circles = new Dictionary<string, object>();
            for (int i = 0; i < CircleProgress.Length; i++)
                if (CircleProgress[i] >= 0)
                    circles.Add(GameData.RegionIds[i], new Dictionary<string, object>
                    {
                        ["months"] = CircleProgress[i], ["until"] = SuspendedUntil[i]
                    });
            data.Add("circles", circles);
            data.Add("containment", Containment);
            if (Vigil > 0) data.Add("vigil", Vigil);
            if (Watch > 0) data.Add("watch", Watch);
        }

        bool ReadCircles(Dictionary<string, object> data)
        {
            int month = (int)N(data["elapsedMonths"]);
            var circles = Record(Get(data, "circles"));
            if (circles == null || circles.Count > 3 || circles.Count > 0 && Knowledge != 4
                || !Integer(Get(data, "containment"), Rules.Containment.Goal)) return false;
            Containment = (int)N(data["containment"]);
            if (data.ContainsKey("vigil"))
            {
                if (!Integer(data["vigil"], Math.Min(month, Balance.PreparationMonths)) || N(data["vigil"]) == 0) return false;
                Vigil = (int)N(data["vigil"]);
                if (Containment > 0 && Vigil >= Rules.Containment.VigilMonths) return false;
            }
            if (data.ContainsKey("watch"))
            {
                if (!Integer(data["watch"], Math.Min(month, CthulhuRite.FullWatch)) || N(data["watch"]) == 0) return false;
                Watch = (int)N(data["watch"]);
            }
            int capacity = 0;
            foreach (var pair in circles)
            {
                int i = Array.IndexOf(GameData.RegionIds, pair.Key);
                var circle = Record(pair.Value);
                if (i < 0 || !Integer(Get(circle, "months"), Math.Min(month, Rules.Containment.Months))
                    || !Integer(Get(circle, "until"), month + Rules.Containment.Interruption)) return false;
                CircleProgress[i] = (int)N(circle["months"]);
                SuspendedUntil[i] = (int)N(circle["until"]);
                if (CircleProgress[i] == Rules.Containment.Months) capacity++;
                else if (SuspendedUntil[i] != 0) return false;
            }
            if (Containment > capacity * Math.Max(0, month - Balance.PreparationMonths)) return false;
            if (Containment == Rules.Containment.Goal)
                return Equals(data["status"], "won") || Equals(Get(data, "resultCode"), "contained");
            return !Equals(Get(data, "resultCode"), "contained");
        }
    }

    /// <summary>Only completed, unsuspended circles contribute, at the 24 closings after alignment opens.</summary>
    public static class Containment
    {
        public const int Goal = 48, Months = 24, Interruption = 8, VigilMonths = 6;
        const int Crossing = 6;
        static readonly int Europe = Array.IndexOf(GameData.RegionIds, "europe");

        public static int Progress(GameState s, string id) =>
            s.Progress is CthulhuProgress p ? p.CircleProgress[Array.IndexOf(GameData.RegionIds, id)] : -1;

        /// <summary>Points of the seal the altars' vigil still holds back. An early altar starts the inquiry sooner, so it also resists longer.</summary>
        public static int Held(GameState s) => s.Progress is CthulhuProgress p ? p.Vigil / VigilMonths : 0;

        internal static void KeepVigil(GameState s)
        {
            if (!s.Cthulhu().Legacy && s.ElapsedMonths <= Balance.PreparationMonths && Derived.ReadySites(s) > 0) s.Cthulhu().Vigil++;
        }

        // The steamship arrives six months behind the other circles. Bell can delay it further.
        static int Wait(GameState s, int i)
        {
            if (i != Europe) return 0;
            var p = s.Cthulhu();
            return Math.Max(Math.Max(0, Crossing - p.CircleProgress.Max()), p.TranslationDue - s.ElapsedMonths);
        }

        internal static void Advance(GameState s)
        {
            var p = s.Cthulhu();
            if (p.Legacy || p.Knowledge < 4) return;
            if (p.CircleProgress.All(x => x < 0))
            {
                var sites = GameData.RegionIds.Where(id => id != "europe")
                    .OrderByDescending(id => p.EvidenceRegions.Contains(id))
                    .ThenByDescending(id => GameData.Regions[id].InstitutionalResistance).Take(2);
                foreach (string id in sites.Append("europe"))
                {
                    p.CircleProgress[Array.IndexOf(GameData.RegionIds, id)] = 0;
                    Derived.AddLog(s, $"A lodge in {GameData.Regions[id].Name} begins preparing the Elder Sign.");
                }
                return;
            }
            bool holdEurope = p.CircleProgress.Max() < Crossing || p.TranslationDue >= s.ElapsedMonths;
            for (int i = 0; i < p.CircleProgress.Length; i++)
            {
                if (p.CircleProgress[i] < 0 || p.CircleProgress[i] >= Months || i == Europe && holdEurope) continue;
                if (++p.CircleProgress[i] == Months)
                    Derived.AddLog(s, $"The containment circle in {GameData.Regions[GameData.RegionIds[i]].Name} is ready.");
            }
            if (s.ElapsedMonths > Balance.PreparationMonths)
            {
                int points = Active(s), held = Math.Min(points, Held(s));
                p.Vigil -= held * VigilMonths;
                p.Containment = Math.Min(Goal, p.Containment + points - held);
            }
        }

        public static int Active(GameState s)
        {
            if (!(s.Progress is CthulhuProgress p)) return 0;
            int count = 0;
            for (int i = 0; i < p.CircleProgress.Length; i++)
                if (p.CircleProgress[i] == Months && p.SuspendedUntil[i] < s.ElapsedMonths) count++;
            return count;
        }

        public static string RegionReport(GameState s, string id)
        {
            int progress = Progress(s, id);
            if (progress < 0) return "";
            int i = Array.IndexOf(GameData.RegionIds, id);
            if (progress < Months)
                return $"Circle {progress}/{Months} · ready in {Wait(s, i) + Months - progress} mo";
            int left = s.Cthulhu().SuspendedUntil[i] - s.ElapsedMonths;
            return left > 0 ? $"Circle halted · {left} mo left" : "Circle · ready";
        }

        // Forecast only known orders. A circle finishing this month contributes immediately.
        public static int FinishMonth(GameState s) => FinishMonth(s, -1);
        static int FinishMonth(GameState s, int interrupt)
        {
            if (!(s.Progress is CthulhuProgress p) || p.Knowledge < 4) return -1;
            if (p.Containment == Goal) return s.ElapsedMonths;
            int first = Math.Max(Balance.PreparationMonths, s.ElapsedMonths) + 1;
            var totals = new int[Balance.AlignmentMonths];
            for (int i = 0; i < p.CircleProgress.Length; i++)
            {
                if (p.CircleProgress[i] < 0) continue;
                int ready = s.ElapsedMonths + Months - p.CircleProgress[i] + Wait(s, i);
                int until = i == interrupt ? s.ElapsedMonths + Interruption : p.SuspendedUntil[i];
                for (int month = Math.Max(first, Math.Max(ready, until + 1)); month <= Balance.Deadline; month++)
                    totals[month - first]++;
            }
            int points = p.Containment - Held(s);
            for (int month = first; month <= Balance.Deadline; month++)
                if ((points += totals[month - first]) >= Goal) return month;
            return -1;
        }

        static string Deadline(GameState s, int month) => month < 0 ? "out of time"
            : month == s.ElapsedMonths ? "sealed" : $"closes in {month - s.ElapsedMonths} mo";

        public static string Report(GameState s) =>
            s.Progress is CthulhuProgress p && p.CircleProgress.Any(x => x >= 0)
                ? $"Seal {p.Containment}/{Goal}{(Held(s) > 0 ? $" · {Held(s)} held back" : "")} · {Active(s)} active · {Deadline(s, FinishMonth(s))}" : "";

        internal static string Preview(GameState s, string id) =>
            $"Halt this circle for {Interruption} months. Seal: {Deadline(s, FinishMonth(s))} → {Deadline(s, FinishMonth(s, Array.IndexOf(GameData.RegionIds, id)))}.";
    }
}
