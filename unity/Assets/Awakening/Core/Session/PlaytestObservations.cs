using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Playtest;
using Awakening.Core.Rules;

namespace Awakening.Core.Session
{
    /// <summary>Translate accepted commands and state transitions into playtest events.
    /// Both snapshots belong to the caller. The observer never changes the game.</summary>
    internal sealed class PlaytestObservations
    {
        readonly PlaytestCapture _lab;

        internal PlaytestObservations(PlaytestCapture lab) => _lab = lab;

        // Only Cthulhu is represented in the awakening-9 event schema.
        bool Observing(GameState state) => state.God == OldGods.Cthulhu && _lab.Capturing();

        internal static CaptureState Capture(GameState s) => new CaptureState
        {
            Seed = s.Seed, Difficulty = s.Difficulty, Ruleset = s.Ruleset, Status = s.Status,
            ElapsedMonths = s.ElapsedMonths, NextLogId = s.NextLogId, IsOver = GameEngine.IsOver(s),
            Legacy = s.Progress is CthulhuProgress progress && progress.Legacy,
        };

        internal static Dictionary<string, object> Spent(GameState before, GameState after) => new Dictionary<string, object>
        {
            ["influence"] = Math.Max(0, after.Telemetry.InfluenceSpent - before.Telemetry.InfluenceSpent),
            ["dread"] = Math.Max(0, after.Telemetry.DreadSpent - before.Telemetry.DreadSpent),
            ["followers"] = Math.Max(0, after.Telemetry.Sacrificed - before.Telemetry.Sacrificed),
        };

        internal void Command(GameState before, GameState after, string kind, Dictionary<string, object> payload)
        {
            if (!Observing(after)) return;
            string response = null;
            if (kind == "capstone_invoked")
            {
                payload["awareness_before"] = before.Awareness;
                payload["awareness_after"] = after.Awareness;
                payload["threats_cancelled"] = GameData.RegionIds.Count(id => before.Regions[id].Threat != null && after.Regions[id].Threat == null);
                response = "forgotten";
            }
            else if (kind != "starting_region_selected")
            {
                payload["spent"] = Spent(before, after);
                if (kind == "awakening_started") payload["required"] = after.Cthulhu().RiteMonthsRequired;
                if (kind == "action_performed")
                {
                    response = (string)payload["action"];
                    if (response == "manifest" || response == "sacrifice")
                        payload["madness_after"] = after.Regions[(string)payload["region"]].Madness;
                    if (response == "sacrifice" && before.Status == "awakening")
                        payload["rite_advanced"] = after.Cthulhu().FinalProgress > before.Cthulhu().FinalProgress;
                }
            }
            _lab.EmitEvent(kind, payload, Capture(after), ObservationPhase(before, after));
            Transition(before, after, response);
        }

        static string ObservationPhase(GameState before, GameState after) => GameEngine.IsOver(after) ? before.Status : after.Status;

        internal void SpeedChanged(GameState before, GameState after)
        {
            if (before.Speed != after.Speed && Observing(after))
                _lab.EmitEvent("speed_changed", new Dictionary<string, object> { ["previous"] = before.Speed, ["new"] = after.Speed }, Capture(after), ObservationPhase(before, after));
        }

        static bool SameThreat(Threat a, Threat b) => a == null ? b == null : b != null && a.Kind == b.Kind && a.Severity == b.Severity && a.DueMonth == b.DueMonth;

        void ThreatChanges(GameState before, GameState after, string response)
        {
            foreach (string id in GameData.RegionIds)
            {
                RegionState previous = before.Regions[id], current = after.Regions[id];
                if (SameThreat(previous.Threat, current.Threat)) continue;
                if (previous.Threat != null)
                {
                    string answer = response == "counter" || response == "scatter" || response == "silence" || response == "forgotten" || response == "devour" || response == "prophecy" ? response : "ignored";
                    var legal = new List<object>();
                    foreach (string action in Threats.Responses)
                        if (GameEngine.PreviewAction(before, action, id).Ok) legal.Add(action);
                    var consequences = Threats.Consequences(before, previous);
                    bool ignored = answer == "ignored";
                    var data = ThreatData(id, previous.Threat);
                    data["response"] = answer;
                    data["legal_responses"] = legal;
                    data["grace_months"] = answer == "counter" || answer == "silence" ? GameEngine.ThreatGraceLeft(after, id) : 0;
                    // Loss counters exclude recruitment in this tick; preparation uses the
                    // consequence because upkeep/progress also changes during the month.
                    data["losses"] = new Dictionary<string, object>
                    {
                        ["followers"] = ignored ? Math.Max(0, current.Population.Losses - previous.Population.Losses) : 0,
                        ["preparation_months"] = ignored ? (consequences.DestroysCell && previous.Site.Invested ? previous.Site.Progress : consequences.PreparationLost) : 0,
                        ["income_per_month"] = ignored ? consequences.IncomeLost : 0,
                        ["cells"] = ignored && consequences.DestroysCell ? 1 : 0,
                        ["sites"] = ignored && consequences.DestroysCell && previous.Site.Invested ? 1 : 0,
                    };
                    _lab.EmitEvent("threat_resolved", data, Capture(after), ObservationPhase(before, after));
                }
                if (current.Threat != null)
                {
                    var data = ThreatData(id, current.Threat);
                    data["legal_responses"] = Threats.Options(after, id).Where(option => option.Ok).Select(option => (object)option.Response).ToList();
                    data["cornered"] = Threats.Cornered(after, id);
                    _lab.EmitEvent("threat_spawned", data, Capture(after), ObservationPhase(before, after));
                }
            }
        }

        static Dictionary<string, object> ThreatData(string region, Threat threat) => new Dictionary<string, object>
        {
            ["region"] = region, ["kind"] = threat.Kind, ["severity"] = threat.Severity, ["due_month"] = threat.DueMonth,
        };

        void InvestigationChanges(GameState before, GameState after, int circles)
        {
            var previous = before.Cthulhu();
            var current = after.Cthulhu();
            // Annual snapshots track points. Only changes to the investigation or active circles need an event.
            if (previous.Knowledge == current.Knowledge && previous.ClueRegion == current.ClueRegion
                && previous.ClueDiverted == current.ClueDiverted && before.InspectorRegion == after.InspectorRegion
                && before.InspectorDue == after.InspectorDue && Containment.Active(before) == circles) return;
            _lab.EmitEvent("investigation_changed", new Dictionary<string, object>
            {
                ["knowledge"] = current.Knowledge, ["circles"] = circles, ["containment"] = current.Containment,
                ["clue"] = current.ClueRegion, ["target"] = after.InspectorRegion,
                ["due"] = after.InspectorDue, ["diverted"] = current.ClueDiverted,
            }, Capture(after), ObservationPhase(before, after));
        }

        internal void Transition(GameState before, GameState after, string response = null)
        {
            if (!Observing(after)) return;
            if (before.Status == "playing" && after.Status == "alignment")
                _lab.EmitEvent("phase_changed", new Dictionary<string, object> { ["from_phase"] = "playing" }, Capture(after));
            int circles = Containment.Active(after);
            InvestigationChanges(before, after, circles);
            ThreatChanges(before, after, response);
            Page page = after.God.CurrentPage(after);
            if (page != null && before.God.CurrentPage(before)?.Id != page.Id)
                _lab.EmitEvent("page_opened", new Dictionary<string, object>
                {
                    ["page"] = page.Id, ["region"] = page.Region, ["influence"] = after.Influence,
                    ["choices"] = page.Choices.Select(c => (object)c).ToList(),
                    ["legal"] = page.Choices.Where(c => GameEngine.PreviewAction(after, c, page.Region).Ok).Select(c => (object)c).ToList(),
                }, Capture(after));
            if (before.Status == "awakening" && after.ElapsedMonths != before.ElapsedMonths)
            {
                bool advancing = after.Cthulhu().FinalProgress > before.Cthulhu().FinalProgress;
                // Inspect the resulting sites at this tick's boundary, rather than forecasting
                // their recovery next month. This includes threats and upkeep paid during the tick.
                var blockers = new List<RiteBlocker>();
                if (!advancing)
                {
                    var observed = after.Clone();
                    observed.Status = "awakening";
                    observed.ElapsedMonths--;
                    blockers = Forecast.Rite(observed).Blockers;
                }
                _lab.RiteMonth(new Dictionary<string, object>
                {
                    ["progress"] = after.Cthulhu().FinalProgress, ["required"] = after.Cthulhu().RiteMonthsRequired,
                    ["advancing"] = advancing,
                    ["blockers"] = blockers.Select(b => (object)new Dictionary<string, object> { ["region"] = b.Region, ["reason"] = b.Reason }).ToList(),
                }, Capture(after));
            }
            if (after.ElapsedMonths != before.ElapsedMonths && after.ElapsedMonths % 12 == 0)
                _lab.EmitEvent("month_snapshot", new Dictionary<string, object>
                {
                    ["awareness"] = after.Awareness, ["influence"] = after.Influence, ["dread"] = after.Dread,
                    ["followers"] = Derived.TotalFollowers(after),
                    ["cells"] = after.Regions.Values.Count(r => r.Population.Followers > 0),
                    ["funded_sites"] = after.Regions.Values.Count(r => r.Site.Invested),
                    ["ready_sites"] = Derived.ReadySites(after),
                    ["talents"] = after.Talents.Count,
                    ["unused_slots"] = GameEngine.TalentSlotsUnused(after),
                    ["bury_uses"] = after.BuryUses,
                    ["yields"] = after.Talents.ToDictionary(id => id, id => (object)GameEngine.TalentYieldOf(after, id)),
                    ["madness"] = after.Regions.Where(pair => pair.Value.Population.Followers > 0).ToDictionary(pair => pair.Key, pair => (object)pair.Value.Madness),
                    ["madness_dread"] = GameEngine.MadnessDreadTotal(after),
                    ["quickened_sites"] = GameData.RegionIds.Count(id => GameEngine.MadnessQuickens(after, id)),
                    ["knowledge"] = after.Cthulhu().Knowledge, ["circles"] = circles, ["containment"] = after.Cthulhu().Containment,
                }, Capture(after), ObservationPhase(before, after));
            SpeedChanged(before, after);
            if (GameEngine.IsOver(after))
            {
                _lab.EmitEvent("run_finished", new Dictionary<string, object>
                {
                    ["outcome"] = after.Status,
                    ["reason"] = after.ResultCode ?? (after.Status == "won" ? "awakened" : after.Awareness >= 100 ? "world_awareness" : "deadline"),
                }, Capture(after));
                return;
            }
            foreach (string id in GameData.RegionIds)
            {
                RegionState site = after.Regions[id];
                RegionState previous = before.Regions[id];
                if (GameEngine.SiteReady(after, site) && !GameEngine.SiteReady(before, previous))
                    _lab.Checkpoint("first_site_ready", id, Capture(after));
            }
        }
    }
}
