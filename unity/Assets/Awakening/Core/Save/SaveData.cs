using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Json;
using Awakening.Core.Rules;
using static Awakening.Core.Json.JsonFields;

namespace Awakening.Core.Save
{
    public sealed class SaveSettings
    {
        /// <summary>New players start with sound on (0.11.2), so the score and the threat heartbeat are heard; a saved choice is kept.</summary>
        public bool Muted;
        public double Volume = 40;
        public double UiScale = 1.0;
        public bool ReducedMotion;
        public bool HideGoals;
        public List<string> Hints = new List<string>();
        internal Dictionary<string, object> Extra = new Dictionary<string, object>();
    }
    public sealed class SaveEnvelope
    {
        public int Version = 2;
        public GameState State;
        public SaveSettings Settings = new SaveSettings();
        public bool TutorialComplete;
        public Dictionary<string, object> LastResult;
        public Annals Annals = new Annals();
        // Opaque capture-owned JSON: no schema conversion or filtering here.
        public object Playtest;
        public string RetiredRuleset;
        internal Dictionary<string, object> Extra = new Dictionary<string, object>();
        internal string RawPlaytest, PlaytestAtDecode;
    }

    /// <summary>Pure save-v2 codec and validation, ported from godot/core/save_data.gd.</summary>
    public static class SaveData
    {
        public const int SaveVersion = 2;
        public static readonly string[] RetiredRulesets = { "alignment-1", "alignment-2", "alignment-3", "alignment-4", "alignment-5", "alignment-6", "alignment-7", "alignment-8", "alignment-9" };
        public const string RetiredNotice = "Your unfinished run used older rules (%s) and cannot continue under %s. Settings and playtest records are kept; start a new run.";
        public static SaveEnvelope DefaultSave() => new SaveEnvelope();
        static bool SettingsValid(object value)
        {
            var v = Record(value);
            if (v == null || !(Get(v, "muted") is bool) || !Number(Get(v, "volume"), 100)) return false;
            if (v.ContainsKey("uiScale") && !Number(v["uiScale"], 4)) return false;
            if (v.ContainsKey("reducedMotion") && !(v["reducedMotion"] is bool)) return false;
            if (v.ContainsKey("hideGoals") && !(v["hideGoals"] is bool)) return false;
            if (v.ContainsKey("hints") && (!(v["hints"] is List<object> hints) || hints.Any(h => !(h is string)))) return false;
            return true;
        }
        public static SaveSettings WithDefaultSettings(Dictionary<string, object> value)
        {
            return new SaveSettings
            {
                Muted = (bool)value["muted"], Volume = N(value["volume"]),
                UiScale = value.ContainsKey("uiScale") ? N(value["uiScale"]) : 1.0,
                ReducedMotion = value.ContainsKey("reducedMotion") && (bool)value["reducedMotion"],
                HideGoals = value.ContainsKey("hideGoals") && (bool)value["hideGoals"],
                Hints = value.ContainsKey("hints") ? ((List<object>)value["hints"]).Cast<string>().ToList() : new List<string>(),
                Extra = new Dictionary<string, object>(value)
            };
        }
        public static SaveSettings WithDefaultSettings(SaveSettings value) => new SaveSettings
        {
            Muted = value.Muted, Volume = value.Volume, UiScale = value.UiScale, ReducedMotion = value.ReducedMotion,
            HideGoals = value.HideGoals,
            Hints = new List<string>(value.Hints), Extra = new Dictionary<string, object>(value.Extra)
        };
        public static bool IsGameState(object value) =>
            GameStateJson.FromJson(value is GameState state ? GameStateJson.ToJson(state) : value) != null;

        public static SaveEnvelope DecodeSave(string raw) => DecodeSave(raw, OldGods.Find);

        /// <summary>Resolve both records against the same catalog without modifying the playable gods.</summary>
        public static SaveEnvelope DecodeSave(string raw, Func<string, OldGod> findGod)
        {
            if (!JsonReader.TryParse(raw, out object parsed)) return null;
            var v = Record(parsed);
            string retired = "";
            var state = Record(Get(v, "state"));
            if (state != null && OneOf(Get(state, "ruleset"), RetiredRulesets))
            {
                retired = (string)state["ruleset"];
                v["state"] = null;
            }
            if (v == null || !Number(Get(v, "version"), 2) || N(v["version"]) != 2 || !SettingsValid(Get(v, "settings")) || !(Get(v, "tutorialComplete") is bool)) return null;
            // Never infer supernatural evidence from an old run's action history.
            if (state != null && Get(state, "ruleset") is "alignment-10" or "alignment-11" or "alignment-12" or "alignment-13")
            {
                state["ruleset"] = Balance.Ruleset;
                if (!state.ContainsKey("oldGod") || Equals(state["oldGod"], OldGods.Cthulhu.Id))
                    state["legacy"] = true;
            }
            GameState decoded = GameStateJson.FromJson(Get(v, "state"), findGod);
            if (Get(v, "state") != null && decoded == null) return null;
            object lastResult = Get(v, "lastResult");
            var r = Record(lastResult);
            if (lastResult != null && !ResultValid(r, findGod)) return null;
            return new SaveEnvelope
            {
                Version = 2, State = decoded,
                Settings = WithDefaultSettings(Record(v["settings"])), TutorialComplete = (bool)v["tutorialComplete"],
                LastResult = r, Annals = Annals.FromJson(Get(v, "annals")), Playtest = Get(v, "playtest"), RetiredRuleset = retired.Length != 0 ? retired : Get(v, "retiredRuleset") as string,
                Extra = new Dictionary<string, object>(v), RawPlaytest = JsonReader.RawMember(raw, "playtest"), PlaytestAtDecode = JsonWriter.Write(Get(v, "playtest"))
            };
        }
        public static string EncodeSave(SaveEnvelope save)
        {
            var settings = new Dictionary<string, object>(save.Settings.Extra)
            {
                ["muted"] = save.Settings.Muted, ["volume"] = save.Settings.Volume, ["uiScale"] = save.Settings.UiScale,
                ["reducedMotion"] = save.Settings.ReducedMotion, ["hideGoals"] = save.Settings.HideGoals, ["hints"] = save.Settings.Hints
            };
            var envelope = new Dictionary<string, object>(save.Extra)
            {
                ["version"] = save.Version, ["state"] = GameStateJson.ToJson(save.State), ["settings"] = settings,
                ["tutorialComplete"] = save.TutorialComplete, ["lastResult"] = save.LastResult
            };
            if (!save.Annals.IsEmpty) envelope["annals"] = save.Annals.ToJson();
            if (save.Playtest != null || envelope.ContainsKey("playtest"))
                envelope["playtest"] = save.RawPlaytest != null && JsonWriter.Write(save.Playtest) == save.PlaytestAtDecode
                    ? (object)new RawJson(save.RawPlaytest) : save.Playtest;
            envelope.Remove("retiredRuleset");
            if (!string.IsNullOrEmpty(save.RetiredRuleset)) envelope["retiredRuleset"] = save.RetiredRuleset;
            return JsonWriter.Write(envelope);
        }
        public static string TakeRetiredNotice(SaveEnvelope decoded)
        {
            if (string.IsNullOrEmpty(decoded.RetiredRuleset)) return "";
            string ruleset = decoded.RetiredRuleset;
            decoded.RetiredRuleset = null;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                RetiredNotice.Replace("(%s)", "({0})").Replace("under %s", "under {1}"), ruleset, Balance.Ruleset);
        }
        static bool ResultValid(Dictionary<string, object> result, Func<string, OldGod> findGod)
        {
            if (result == null || !(OldGods.FromSave(result, findGod) is OldGod god)
                || !(Get(result, "won") is bool) || !Integer(Get(result, "month"), Balance.Deadline)
                || !Number(Get(result, "followers"), 10000) || !(Get(result, "seed") is string)) return false;
            return god.Victory.UsesRite
                ? Integer(Get(result, "sites"), GameData.RegionIds.Length)
                : !result.ContainsKey("sites");
        }

        public static Dictionary<string, object> ResultFor(GameState state)
        {
            var result = new Dictionary<string, object>
            {
                ["oldGod"] = state.God.Id, ["won"] = state.Status == "won", ["month"] = state.ElapsedMonths,
                ["followers"] = Derived.TotalFollowers(state), ["seed"] = state.Seed
            };
            if (state.God.Victory.UsesRite) result["sites"] = Derived.ReadySites(state);
            return result;
        }
    }
}
