using System;
using System.Collections.Generic;
using System.Linq;
using static Awakening.Core.Json.JsonFields;

namespace Awakening.Core.Rules
{
    internal static class GameStateValidation
    {
        internal static bool TryValidate(Dictionary<string, object> v, OldGod god, out GodProgress progress)
        {
            progress = null;
            if (god == null || !Number(Get(v, "version"), 2) || N(v["version"]) != 2 || !Equals(Get(v, "ruleset"), Balance.Ruleset) || !(Get(v, "seed") is string)
                || !Integer(Get(v, "rngState"), 4294967295) || !Integer(Get(v, "elapsedMonths"), Balance.Deadline)
                || !OneOf(Get(v, "status"), GameData.Statuses) || !OneOf(Get(v, "difficulty"), GameData.DifficultyIds)
                || !Integer(Get(v, "speed"), 2) || !Number(Get(v, "influence"), Balance.InfluenceCap)
                || !Number(Get(v, "dread"), Balance.DreadCap) || !Number(Get(v, "awareness"), 100)
                || !Integer(Get(v, "inspectorDue"), Balance.Deadline + 24)
                || !Equals(Get(v, "inspectorRegion"), "") && !OneOf(Get(v, "inspectorRegion"), GameData.RegionIds)
                || !TalentsValid(god.Tree, Get(v, "talents"), Get(v, "difficulty") as string) || !Integer(Get(v, "buryUses"), 1000)
                || !Integer(Get(v, "nextLogId"), Derived.MaxLogEntries + 1) || N(v["nextLogId"]) == 0
                || !YieldsValid(Get(v, "talentYield"), Get(v, "talents")) || !CapstonesValid(god.Tree, Get(v, "capstonesUsed"), Get(v, "talents"))
                || Get(v, "resultReason") != null && !(v["resultReason"] is string) || Record(Get(v, "regions")) == null
                || Get(v, "worldConcealReadyAt") != null && !Integer(v["worldConcealReadyAt"], Balance.Deadline + GameData.Difficulties.Values.Max(d => d.ConcealWorldMonths))
                || !OutcomeValid(v)) return false;
            if (!RegionsValid(v, god) || !god.TryReadProgress(v, out progress)) return false;
            int entries = (int)N(v["nextLogId"]) - 1;
            double month = N(v["elapsedMonths"]);
            return ChronicleValid(Get(v, "log"), entries, month)
                && TelemetryValid(Record(Get(v, "telemetry")), god, entries, month);
        }

        static bool RegionsValid(Dictionary<string, object> v, OldGod god)
        {
            double month = N(v["elapsedMonths"]);
            var regions = Record(v["regions"]);
            foreach (string id in GameData.RegionIds)
            {
                var r = Record(Get(regions, id));
                if (r == null || Record(Get(r, "population")) == null || !(Get(r, "public") is bool) || !Number(Get(r, "exposure"), 100)
                    || !(Get(r, "revealed") is bool) || !(Get(r, "scattered") is bool) || !Integer(Get(r, "scatteredUntil"), Balance.Deadline + Balance.ScatterMonths)
                    || (bool)r["scattered"] != (month < N(r["scatteredUntil"]))
                    || !Number(Get(r, "madness"), 100) || !Integer(Get(r, "threatGraceUntil"), Balance.Deadline + Balance.SealedDoorGrace) || !Integer(Get(r, "backlashUntil")) || Record(Get(r, "cooldowns")) == null) return false;
                var population = Record(r["population"]);
                double sum = 0.0;
                foreach (string key in new[] { "unaware", "deniers", "believers", "followers", "losses" })
                {
                    if (!Number(Get(population, key))) return false;
                    sum += N(population[key]);
                }
                if (Math.Abs(sum - GameData.Regions[id].PopulationWeight * Balance.PopulationScale) > 0.00001) return false;
                foreach (var entry in Record(r["cooldowns"]))
                    if (!god.Actions.ContainsKey(entry.Key) || !Integer(entry.Value)) return false;
                object threat = Get(r, "threat");
                var t = Record(threat);
                if (threat != null && (t == null || !OneOf(Get(t, "kind"), GameData.ThreatKinds)
                    || !Integer(Get(t, "dueMonth")) || N(t["dueMonth"]) <= month || !Integer(Get(t, "severity"), 3) || N(t["severity"]) < 1)) return false;
                object opportunity = Get(r, "opportunity");
                var o = Record(opportunity);
                if (opportunity != null && (o == null || !OneOf(Get(o, "kind"), GameData.OpportunityKinds)
                    || !Integer(Get(o, "expiresMonth")) || N(o["expiresMonth"]) <= month)) return false;
                object figure = Get(r, "figure");
                var f = Record(figure);
                if (figure != null && (f == null || !OneOf(Get(f, "kind"), new[] { "celebrity", "politician" }) || !(Get(f, "revealed") is bool))) return false;
            }
            return true;
        }

        // AddLog assigns consecutive IDs from 1 and retains only the latest 100.
        static bool ChronicleValid(object value, int entries, double month)
        {
            if (!(value is List<object> log) || log.Count != Math.Min(entries, 100)) return false;
            int expectedId = entries - log.Count + 1;
            foreach (object item in log)
            {
                var entry = Record(item);
                if (entry == null || !Integer(Get(entry, "id")) || N(entry["id"]) != expectedId
                    || !Integer(Get(entry, "month"), month) || !(Get(entry, "message") is string)) return false;
                expectedId++;
            }
            return true;
        }

        static bool TelemetryValid(Dictionary<string, object> telemetry, OldGod god, int entries, double month)
        {
            if (telemetry == null || Record(Get(telemetry, "actions")) == null || Record(Get(telemetry, "revelations")) == null) return false;
            foreach (string key in new[] { "sacrificed", "raidLosses", "influenceEarned", "influenceSpent", "dreadEarned", "dreadSpent", "upkeepPaid", "madnessDread" })
                if (!Number(Get(telemetry, key))) return false;
            // Each accepted action writes a log entry. Each site can quicken at most once per month.
            if (!Integer(Get(telemetry, "threatsCountered"), entries)
                || !Integer(Get(telemetry, "quickenedMonths"), month * GameData.RegionIds.Length)) return false;
            foreach (var entry in Record(telemetry["actions"]))
                if (!god.Actions.ContainsKey(entry.Key) || !Integer(entry.Value, entries)) return false;
            foreach (var entry in Record(telemetry["revelations"]))
                if (!GameData.RegionIds.Contains(entry.Key) || !Integer(entry.Value, month)) return false;
            return true;
        }

        static bool OutcomeValid(Dictionary<string, object> state)
        {
            string status = (string)state["status"];
            double month = N(state["elapsedMonths"]);
            object code = Get(state, "resultCode");
            if (status != "won" && status != "lost")
                return code == null && month < Balance.Deadline && (status != "placing" || month == 0);
            if (N(state["speed"]) != 0) return false;
            // Saves without a result code predate alignment-4. An explicit code must match the reckoning.
            if (status == "won") return code == null || Equals(code, "awakened");
            if (Equals(code, "contained")) return Integer(Get(state, "containment"), Containment.Goal) && N(state["containment"]) == Containment.Goal;
            if (Equals(code, "conceded")) return month < Balance.Deadline;
            if (N(state["awareness"]) >= 100) return code == null || Equals(code, "world_awareness");
            return month == Balance.Deadline && (code == null || Equals(code, "deadline"));
        }

        /// <summary>Known, distinct talents that the tree allows in this order, within the difficulty's seals.</summary>
        static bool TalentsValid(TalentTree tree, object value, string difficulty)
        {
            if (!(value is List<object> list) || difficulty == null || !GameData.Difficulties.ContainsKey(difficulty)
                || list.Count > GameData.Difficulties[difficulty].TalentSlots) return false;
            var taken = new List<string>();
            foreach (object item in list)
            {
                if (!(item is string id) || tree.RequirementReason(taken, id).Length != 0) return false;
                taken.Add(id);
            }
            return true;
        }
        /// <summary>Yields only for taken talents, each a finite amount of at least zero.</summary>
        static bool YieldsValid(object value, object talents)
        {
            if (!(value is Dictionary<string, object> yields) || !(talents is List<object> taken)) return false;
            return yields.All(e => taken.Contains(e.Key) && Number(e.Value, 1e9));
        }
        /// <summary>Distinct invokable capstones the run has taken.</summary>
        static bool CapstonesValid(TalentTree tree, object value, object talents)
        {
            if (!(value is List<object> used) || !(talents is List<object> taken) || used.Distinct().Count() != used.Count) return false;
            return used.All(id => id is string s && tree.IsInvokable(s) && taken.Contains(s));
        }
    }
}
