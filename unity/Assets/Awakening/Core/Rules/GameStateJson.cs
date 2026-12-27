using System.Collections.Generic;
using System.Linq;
using System;
using static Awakening.Core.Json.JsonFields;

namespace Awakening.Core.Rules
{
    /// <summary>Explicit save-key mapping; no reflection or engine serializer.</summary>
    public static class GameStateJson
    {
        public static GameState FromJson(object value) => FromJson(value, OldGods.Find);

        public static GameState FromJson(object value, Func<string, OldGod> findGod)
        {
            if (!(value is Dictionary<string, object> data)) return null;
            var god = OldGods.FromSave(data, findGod);
            if (!GameStateValidation.TryValidate(data, god, out var progress)) return null;
            var state = ReadGameState(data, god, progress);
            return state.Status == "won" && !god.Victory.IsSatisfied(state) ? null : state;
        }
        static Dictionary<string, object> WriteCounts(Dictionary<string, int> counts) => counts.ToDictionary(e => e.Key, e => (object)e.Value);
        static Dictionary<string, int> ReadCounts(object value) => ((Dictionary<string, object>)value).ToDictionary(e => e.Key, e => (int)N(e.Value));

        public static Dictionary<string, object> ToJson(GameState value)
        {
            if (value == null) return null;
            var data = new Dictionary<string, object>
            {
                ["version"] = value.Version,
                ["ruleset"] = value.Ruleset,
                ["oldGod"] = value.God.Id,
                ["status"] = value.Status,
                ["difficulty"] = value.Difficulty,
                ["seed"] = value.Seed,
                ["rngState"] = value.RngState,
                ["elapsedMonths"] = value.ElapsedMonths,
                ["speed"] = value.Speed,
                ["influence"] = value.Influence,
                ["dread"] = value.Dread,
                ["awareness"] = value.Awareness,
                ["talents"] = value.Talents.Select(t => (object)t).ToList(),
                ["inspectorRegion"] = value.InspectorRegion,
                ["inspectorDue"] = value.InspectorDue,
                ["buryUses"] = value.BuryUses,
                ["talentYield"] = value.TalentYield.ToDictionary(e => e.Key, e => (object)e.Value),
                ["capstonesUsed"] = value.CapstonesUsed.Select(t => (object)t).ToList(),
                ["regions"] = value.Regions.ToDictionary(e => e.Key, e => (object)WriteRegion(e.Value, value.God.Victory.UsesRite)),
                ["log"] = value.Log.Select(e => (object)ToJson(e)).ToList(),
                ["nextLogId"] = value.NextLogId,
                ["resultReason"] = value.ResultReason,
                ["worldConcealReadyAt"] = value.WorldConcealReadyAt,
                ["resultCode"] = value.ResultCode,
                ["telemetry"] = WriteTelemetry(value.Telemetry, value.ActionCounts),
            };
            value.Progress?.WriteTo(data);
            return data;
        }

        static GameState ReadGameState(Dictionary<string, object> value, OldGod god, GodProgress progress)
        {
            return new GameState(god, progress)
            {
                Version = (int)N(Get(value, "version")),
                Ruleset = (string)Get(value, "ruleset"),
                Status = (string)Get(value, "status"),
                Difficulty = (string)Get(value, "difficulty"),
                Seed = (string)Get(value, "seed"),
                RngState = (uint)N(Get(value, "rngState")),
                ElapsedMonths = (int)N(Get(value, "elapsedMonths")),
                Speed = (int)N(Get(value, "speed")),
                Influence = N(Get(value, "influence")),
                Dread = N(Get(value, "dread")),
                Awareness = N(Get(value, "awareness")),
                Talents = ((List<object>)Get(value, "talents")).Cast<string>().ToList(),
                InspectorRegion = (string)Get(value, "inspectorRegion"),
                InspectorDue = (int)N(Get(value, "inspectorDue")),
                BuryUses = (int)N(Get(value, "buryUses")),
                TalentYield = ((Dictionary<string, object>)Get(value, "talentYield")).ToDictionary(e => e.Key, e => N(e.Value)),
                CapstonesUsed = ((List<object>)Get(value, "capstonesUsed")).Cast<string>().ToList(),
                Regions = ReadRegions(Get(value, "regions")),
                Log = ((List<object>)Get(value, "log")).Select(e => ReadLogEntry((Dictionary<string, object>)e)).ToList(),
                NextLogId = (int)N(Get(value, "nextLogId")),
                ResultReason = (string)Get(value, "resultReason"),
                // Absent before alignment-4: the world effect is available and no ending code was recorded.
                WorldConcealReadyAt = Get(value, "worldConcealReadyAt") == null ? 0 : (int)N(Get(value, "worldConcealReadyAt")),
                ResultCode = (string)Get(value, "resultCode"),
                ActionCounts = ReadCounts(Get((Dictionary<string, object>)value["telemetry"], "actions")),
                Telemetry = ReadTelemetry((Dictionary<string, object>)Get(value, "telemetry")),
            };
        }

        static Dictionary<string, object> WriteRegion(RegionState value, bool usesRite)
        {
            if (value == null) return null;
            var data = new Dictionary<string, object>
            {
                ["population"] = ToJson(value.Population),
                ["public"] = value.Public,
                ["revealed"] = value.Revealed,
                ["scattered"] = value.Scattered,
                ["scatteredUntil"] = value.ScatteredUntil,
                ["exposure"] = value.Exposure,
                ["madness"] = value.Madness,
                ["threatGraceUntil"] = value.ThreatGraceUntil,
                ["backlashUntil"] = value.BacklashUntil,
                ["cooldowns"] = WriteCounts(value.Cooldowns),
                ["threat"] = ToJson(value.Threat),
                ["opportunity"] = ToJson(value.Opportunity),
                ["figure"] = ToJson(value.Figure),
            };
            if (usesRite) data.Add("site", ToJson(value.Site));
            return data;
        }

        static RegionState ReadRegionState(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new RegionState
            {
                Population = ReadPopulation((Dictionary<string, object>)Get(value, "population")),
                Public = (bool)Get(value, "public"),
                Revealed = (bool)Get(value, "revealed"),
                Scattered = (bool)Get(value, "scattered"),
                ScatteredUntil = (int)N(Get(value, "scatteredUntil")),
                Exposure = N(Get(value, "exposure")),
                Madness = N(Get(value, "madness")),
                ThreatGraceUntil = (int)N(Get(value, "threatGraceUntil")),
                BacklashUntil = (int)N(Get(value, "backlashUntil")),
                Cooldowns = ReadCounts(Get(value, "cooldowns")),
                Site = ReadSite((Dictionary<string, object>)Get(value, "site")) ?? new Site(),
                Threat = ReadThreat((Dictionary<string, object>)Get(value, "threat")),
                Opportunity = ReadOpportunity((Dictionary<string, object>)Get(value, "opportunity")),
                Figure = ReadFigure((Dictionary<string, object>)Get(value, "figure")),
            };
        }

        public static Dictionary<string, object> ToJson(Population value)
        {
            if (value == null) return null;
            return new Dictionary<string, object>
            {
                ["unaware"] = value.Unaware,
                ["deniers"] = value.Deniers,
                ["believers"] = value.Believers,
                ["followers"] = value.Followers,
                ["losses"] = value.Losses,
            };
        }

        static Population ReadPopulation(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new Population
            {
                Unaware = N(Get(value, "unaware")),
                Deniers = N(Get(value, "deniers")),
                Believers = N(Get(value, "believers")),
                Followers = N(Get(value, "followers")),
                Losses = N(Get(value, "losses")),
            };
        }

        public static Dictionary<string, object> ToJson(Site value)
        {
            if (value == null) return null;
            return new Dictionary<string, object>
            {
                ["invested"] = value.Invested,
                ["progress"] = value.Progress,
                ["dormant"] = value.Dormant,
                ["recoverable"] = value.Recoverable,
                ["quickening"] = value.Quickening,
            };
        }

        static Site ReadSite(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new Site
            {
                Invested = (bool)Get(value, "invested"),
                Progress = (int)N(Get(value, "progress")),
                Dormant = (bool)Get(value, "dormant"),
                Recoverable = (int)N(Get(value, "recoverable")),
                Quickening = N(Get(value, "quickening")),
            };
        }

        public static Dictionary<string, object> ToJson(Threat value)
        {
            if (value == null) return null;
            return new Dictionary<string, object>
            {
                ["kind"] = value.Kind,
                ["dueMonth"] = value.DueMonth,
                ["severity"] = value.Severity,
            };
        }

        static Threat ReadThreat(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new Threat
            {
                Kind = (string)Get(value, "kind"),
                DueMonth = (int)N(Get(value, "dueMonth")),
                Severity = (int)N(Get(value, "severity")),
            };
        }

        public static Dictionary<string, object> ToJson(Opportunity value)
        {
            if (value == null) return null;
            return new Dictionary<string, object>
            {
                ["kind"] = value.Kind,
                ["expiresMonth"] = value.ExpiresMonth,
            };
        }

        static Opportunity ReadOpportunity(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new Opportunity
            {
                Kind = (string)Get(value, "kind"),
                ExpiresMonth = (int)N(Get(value, "expiresMonth")),
            };
        }

        public static Dictionary<string, object> ToJson(Figure value)
        {
            if (value == null) return null;
            return new Dictionary<string, object>
            {
                ["kind"] = value.Kind,
                ["revealed"] = value.Revealed,
            };
        }

        static Figure ReadFigure(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new Figure
            {
                Kind = (string)Get(value, "kind"),
                Revealed = (bool)Get(value, "revealed"),
            };
        }

        public static Dictionary<string, object> ToJson(LogEntry value)
        {
            if (value == null) return null;
            return new Dictionary<string, object>
            {
                ["id"] = value.Id,
                ["month"] = value.Month,
                ["message"] = value.Message,
            };
        }

        static LogEntry ReadLogEntry(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new LogEntry
            {
                Id = (int)N(Get(value, "id")),
                Month = (int)N(Get(value, "month")),
                Message = (string)Get(value, "message"),
            };
        }

        // Keep the save-v2 wire location for the action ledger.
        static Dictionary<string, object> WriteTelemetry(Telemetry value, Dictionary<string, int> actionCounts)
        {
            if (value == null) return null;
            return new Dictionary<string, object>
            {
                ["actions"] = WriteCounts(actionCounts),
                ["sacrificed"] = value.Sacrificed,
                ["raidLosses"] = value.RaidLosses,
                ["influenceEarned"] = value.InfluenceEarned,
                ["influenceSpent"] = value.InfluenceSpent,
                ["dreadEarned"] = value.DreadEarned,
                ["dreadSpent"] = value.DreadSpent,
                ["upkeepPaid"] = value.UpkeepPaid,
                ["threatsCountered"] = value.ThreatsCountered,
                ["madnessDread"] = value.MadnessDread,
                ["quickenedMonths"] = value.QuickenedMonths,
                ["revelations"] = WriteCounts(value.Revelations),
            };
        }

        static Telemetry ReadTelemetry(Dictionary<string, object> value)
        {
            if (value == null) return null;
            return new Telemetry
            {
                Sacrificed = N(Get(value, "sacrificed")),
                RaidLosses = N(Get(value, "raidLosses")),
                InfluenceEarned = N(Get(value, "influenceEarned")),
                InfluenceSpent = N(Get(value, "influenceSpent")),
                DreadEarned = N(Get(value, "dreadEarned")),
                DreadSpent = N(Get(value, "dreadSpent")),
                UpkeepPaid = N(Get(value, "upkeepPaid")),
                ThreatsCountered = (int)N(Get(value, "threatsCountered")),
                MadnessDread = N(Get(value, "madnessDread")),
                QuickenedMonths = (int)N(Get(value, "quickenedMonths")),
                Revelations = ReadCounts(Get(value, "revelations")),
            };
        }
        static RegionMap ReadRegions(object value)
        {
            var result = new RegionMap();
            var records = (Dictionary<string, object>)value;
            foreach (string id in GameData.RegionIds) result[id] = ReadRegionState((Dictionary<string, object>)records[id]);
            return result;
        }
    }
}
