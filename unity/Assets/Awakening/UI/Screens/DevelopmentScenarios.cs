#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    internal static class DevelopmentScenarios
    {
        // --- Screenshot harness (development builds) -------------------------------------
        // --scenario relic alone opens an interactive, in-memory trial. Add --shot /tmp/a.png for automation.

        internal static Dictionary<string, string> ShotArgs()
        {
            var parsed = new Dictionary<string, string>();
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i].StartsWith("--", StringComparison.Ordinal) && args[i].Length > 2) parsed[args[i].Substring(2)] = args[i + 1];
            if (!Debug.isDebugBuild && !Application.isEditor) return new Dictionary<string, string>();
            if (parsed.ContainsKey("shot") || parsed.ContainsKey("layout-check")) return parsed;
            if (parsed.TryGetValue("scenario", out string scenario))
                return new Dictionary<string, string> { ["scenario"] = scenario, ["interactive"] = "1" };
            return new Dictionary<string, string>();
        }

        /// <summary>A run played by commands alone up to the month this agenda page opens, its earlier pages answered.</summary>
        internal static GameState AgendaState(string page, string home)
        {
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "ineZ"), home).State;
            while (Stories.Current(s)?.Id != page && s.ElapsedMonths < Balance.PreparationMonths)
            {
                if (Stories.Current(s) == null) { s = GameEngine.AdvanceSimulation(s, 1); continue; }
                Awakening.Core.Dev.Playthrough.ReadPages(() => s, (id, region) => s = GameEngine.PerformAction(s, id, region).State, new[] { "seed_shore", "inspire" });
            }
            return s;
        }

        // Match both trials down to Vale’s appointment. Only the open file differs.
        internal static GameState InquiryState(string scenario)
        {
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "relic-trial"), "africa").State;
            s.Speed = 0;
            s.ElapsedMonths = 96;
            s.Influence = 200;
            s.Dread = 120;
            s.Awareness = 30;
            foreach (string action in new[] { "claim_patron", "nurse_ward", "burn_canvas", "forge_census", "seal_door", "forge" })
                s.ActionCounts[action] = 1;
            s.Cthulhu().PainterRegion = "africa";
            s.Cthulhu().PainterReturn = 84;
            Ready("africa");
            Derived.Recruit(s.Regions["oceania"], 55);
            Derived.Recruit(s.Regions["middle_east"], 60);
            Investigation.CheckAltar(s);
            if (scenario == "relic") return s;
            s = GameEngine.PerformAction(s, "allow_inquiry", "africa").State;
            if (scenario == "trail") return s;
            Investigation.Intercept(s);
            if (scenario == "trail-clear")
            {
                Derived.AddLog(s, "The relic file is empty. Vale still plans his visit to Africa.");
                return s;
            }

            var p = s.Cthulhu();
            s.InspectorRegion = "";
            s.InspectorDue = Balance.Deadline;
            s.ElapsedMonths = 146;
            p.EvidenceRegions.AddRange(new[] { "africa", "oceania", "africa" });
            if (scenario == "revelation") return s;
            s.ActionCounts["read_wire"] = 1;
            p.EvidenceRegions.Add("oceania");
            s.ElapsedMonths = 170;
            p.Vigil = 74; // The first altar has stood since month 96.
            foreach (string id in new[] { "africa", "oceania", "europe" })
                p.CircleProgress[Array.IndexOf(GameData.RegionIds, id)] = Containment.Months;
            if (scenario == "translation")
            {
                p.CircleProgress[Array.IndexOf(GameData.RegionIds, "europe")] -= 6;
                return s;
            }

            // Isolate the two races at month 210. No random attack or phase page can steal a beat.
            s.ElapsedMonths = 210;
            p.Vigil = 0; // The first points of the seal spent it.
            s.Status = "awakening";
            s.Dread = 30;
            foreach (string action in new[] { "let_pass", "feed_dream", "ward", "patience" }) s.ActionCounts[action] = 1;
            Ready("oceania");
            Ready("middle_east");
            p.RiteSites.AddRange(new[] { "africa", "oceania", "middle_east" });
            foreach (string id in p.RiteSites) s.Regions[id].ThreatGraceUntil = Balance.Deadline;
            p.Containment = 30;
            p.FinalProgress = scenario == "seal-ahead" || scenario == "seal-threat" ? 7 : 4;
            if (scenario == "seal-threat")
            {
                s.Regions["africa"].Threat = new Threat { Kind = "occult", Severity = 2, DueMonth = 212 };
                s.Dread = GameEngine.SilenceCost(s, s.Regions["africa"]);
            }
            Derived.AddLog(s, Containment.Report(s));
            return scenario == "contained" ? GameEngine.AdvanceSimulation(s, 6) : s;

            void Ready(string id)
            {
                var cell = s.Regions[id];
                Derived.Recruit(cell, Derived.SiteRequirement(cell) + 60);
                cell.Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(s) };
            }
        }

        internal static GameState TightState()
        {
            var s = Awakening.Core.Dev.Playthrough.Play("early", "measure-781", Balance.PreparationMonths);
            var funded = GameData.RegionIds.Select(id => s.Regions[id]).Where(r => r.Site.Invested).ToList();
            for (int i = 3; i < funded.Count; i++) funded[i].Site = new Site();
            var margin = Forecast.Margin(s);
            funded[2].Site.Progress = GameEngine.SiteMonths(s) - (margin.LatestStart - s.ElapsedMonths - 2);
            funded[2].Madness = 0;
            return s;
        }

        internal static GameState DoomedState(int month = 200)
        {
            var s = Awakening.Core.Dev.Playthrough.Play("early", "measure-21", month);
            if (s.Status == "awakening") { s.Status = "alignment"; s.Cthulhu().FinalProgress = 0; s.Cthulhu().RiteSites.Clear(); s.Cthulhu().RiteMonthsRequired = Balance.FinalMonths; }
            if (!GameEngine.CanConcede(s))
            {
                var funded = GameData.RegionIds.Select(id => s.Regions[id]).Where(r => r.Site.Invested).ToList();
                for (int i = 2; i < funded.Count; i++) funded[i].Site = new Site();
                // Exercise the distinction between a funded altar and a finished one.
                funded[0].Site.Progress = GameEngine.SiteMonths(s);
                funded[1].Site.Progress = GameEngine.SiteMonths(s) - 1;
                foreach (var r in s.Regions.Values) { r.Opportunity = null; if (r.Figure != null) r.Figure.Revealed = true; }
            }
            return s;
        }

        internal static Dictionary<string, object> ShotLabOptions() => new Dictionary<string, object>
        {
            ["enabled"] = true, ["endpoint"] = "https://playtest.example.invalid/api/playtests/v1/batches/",
            ["collection_id"] = "10000000-0000-4000-8000-000000000001", ["build_id"] = "10000000-0000-4000-8000-000000000002",
            ["round_id"] = "10000000-0000-4000-8000-000000000003",
        };

        internal static System.Collections.IEnumerator Run(GameController controller, Dictionary<string, string> args)
        {
            if (args.ContainsKey("check-ui"))
            {
                yield return UiChecks.Run(controller);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(args["shot"]);
                yield return null;
                yield return null;
                Application.Quit();
                yield break;
            }
            string scenario = args.TryGetValue("scenario", out string s) ? s : "start";
            controller.TutorialComplete = scenario != "guide";
            controller.Settings.Hints = args.ContainsKey("hints") ? new List<string>() : new List<string> { "first_cell", "spread", "threat", "omen", "sites", "doctrine", "talents", "awareness", "unsupported", "sacrifice", "madness", Notes.TabsHintId };
            switch (scenario)
            {
                case "relic":
                case "trail":
                case "trail-clear":
                case "revelation":
                case "translation":
                case "seal":
                case "seal-ahead":
                case "seal-threat":
                case "contained":
                    controller.Settings.HideGoals = true;
                    controller.State = InquiryState(scenario);
                    controller.ShowGame();
                    ((GameScreen)controller.CurrentScreen).ShowPendingPage();
                    break;
                case "lost":
                    controller.State = Awakening.Core.Dev.Playthrough.Play("terror", "measure-22");
                    controller.ShowGame();
                    break;
                case "start":
                    controller.ShowStart();
                    break;
                case "consent":
                    controller.Lab.Configure(ShotLabOptions());
                    controller.Blocked = false;
                    controller.ShowStart();
                    ((StartScreen)controller.CurrentScreen).schedule.Execute(() => ((StartScreen)controller.CurrentScreen).Begin());
                    break;
                case "continue":
                case "replace":
                    controller.State = Awakening.Core.Dev.Playthrough.Play("early", "rlyeh", 96);
                    controller.ShowStart();
                    if (scenario == "replace") ((StartScreen)controller.CurrentScreen).schedule.Execute(() => ((StartScreen)controller.CurrentScreen).Begin());
                    break;
                case "annals":
                    // The record lives in this run's memory: screenshots never load or write the real save.
                    controller.State = DoomedState();
                    controller.Session.Concede();
                    controller.State = null;
                    controller.ShowStart();
                    ((Action)controller.CurrentScreen.Q<Button>("open-annals").userData)();
                    break;
                case "retired":
                    var retired = SaveData.DefaultSave();
                    retired.State = GameEngine.CreateGameState("normal", "retired");
                    retired.State.Ruleset = "alignment-2";
                    var decoded = SaveData.DecodeSave(SaveData.EncodeSave(retired));
                    controller.StorageNotice = SaveData.TakeRetiredNotice(decoded);
                    controller.State = decoded.State;
                    controller.LastResult = decoded.LastResult;
                    controller.ShowStart();
                    break;
                case "placing":
                case "guide":
                    controller.State = GameEngine.CreateGameState("normal", "omen");
                    controller.ShowGame();
                    break;
                case "early":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "omen"), "africa").State;
                    controller.State = GameEngine.PerformAction(controller.State, "recruit", "africa").State;
                    controller.State = GameEngine.AdvanceSimulation(controller.State, 12); // The first page is announced, not yet open.
                    controller.ShowGame();
                    break;
                case "painter":
                    controller.State = AgendaState("painter", "latin_america");
                    controller.ShowGame();
                    ((GameScreen)controller.CurrentScreen).OpenDialog("story");
                    break;
                case "pact":
                case "ward":
                case "census":
                case "visitor":
                    controller.State = AgendaState(scenario == "ward" ? "sleepless_ward" : scenario == "visitor" ? "thirteenth_visitor" : scenario, "africa");
                    controller.ShowGame();
                    ((GameScreen)controller.CurrentScreen).OpenDialog("story");
                    break;
                case "awakening":
                    // This seed's run reaches the final rite; month 206 is six months into it.
                    controller.State = Awakening.Core.Dev.Playthrough.Play("early", "measure-3", 206);
                    controller.ShowGame();
                    break;
                case "tight":
                    // Alignment opens with a 2-month rite margin: only three altars stand and one is behind.
                    controller.State = TightState();
                    controller.ShowGame();
                    break;
                case "doomed":
                    // Alignment opens with the final rite no longer able to fit (CanConcede is true).
                    controller.State = DoomedState(200);
                    controller.ShowGame();
                    break;
                case "conceded":
                    controller.State = GameEngine.Concede(DoomedState(200));
                    controller.ShowGame();
                    break;
                case "talents-empty":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "seals"), "africa").State;
                    controller.State.ElapsedMonths = 12;
                    controller.State.Influence = 60;
                    controller.ShowGame();
                    break;
                case "talents-seal":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "seals"), "africa").State;
                    controller.State.ElapsedMonths = 28;
                    controller.State.Influence = 120;
                    controller.ShowGame();
                    break;
                case "talents-branch":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "seals"), "africa").State;
                    controller.State.ElapsedMonths = 108;
                    controller.State.Influence = 260;
                    controller.State = GameEngine.TakeTalent(controller.State, "swelling_flock").State;
                    controller.State = GameEngine.TakeTalent(controller.State, "open_worship").State;
                    controller.ShowGame();
                    break;
                case "restore":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "restore-shot"), "africa").State;
                    controller.State.ElapsedMonths = 96;
                    controller.State.Influence = 220;
                    controller.State.Awareness = 46;
                    Derived.Recruit(controller.State.Regions["africa"], 360);
                    controller.State.Regions["africa"].Exposure = 45;
                    controller.State.Regions["africa"].Site = new Site { Invested = true, Progress = 14, Recoverable = 6 };
                    controller.ShowGame();
                    break;
                case "cornered":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "cornered-shot"), "africa").State;
                    controller.State.ElapsedMonths = 96;
                    controller.State.Influence = 160;
                    controller.State.Dread = 18;
                    Derived.Recruit(controller.State.Regions["africa"], 340);
                    controller.State.Regions["africa"].Site = new Site { Invested = true, Progress = 16 };
                    controller.State.Regions["africa"].Cooldowns["counter"] = 105;
                    controller.State.Regions["africa"].Threat = new Threat { Kind = "occult", Severity = 2, DueMonth = 101 };
                    controller.ShowGame();
                    break;
                case "capstones":
                    // Show all three branches with taken talents, live yields, Procession condition met, and world_forgets invocable.
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("easy", "capstones-shot"), "africa").State;
                    controller.State.ElapsedMonths = 190;
                    controller.State.Influence = 320;
                    controller.State.Awareness = 68;
                    foreach (string rid in new[] { "africa", "latin_america", "middle_east", "oceania", "south_asia" })
                    {
                        Derived.Recruit(controller.State.Regions[rid], 140);
                        controller.State.Regions[rid].Public = true;
                        controller.State.Regions[rid].Revealed = true;
                    }
                    controller.State.Regions["europe"].Threat = new Threat { Kind = "investigation", Severity = 2, DueMonth = 194 };
                    controller.State.Regions["africa"].Threat = new Threat { Kind = "raid", Severity = 2, DueMonth = 195 };
                    foreach (string tid in new[] { "swelling_flock", "open_worship", "great_procession", "quiet_friends", "sleeper_cells", "world_forgets" })
                        controller.State.Talents.Add(tid);
                    controller.State.TalentYield["swelling_flock"] = 184;
                    controller.State.TalentYield["open_worship"] = 37;
                    controller.State.TalentYield["great_procession"] = 0;
                    controller.State.TalentYield["quiet_friends"] = 120;
                    controller.State.TalentYield["sleeper_cells"] = 6;
                    controller.State.TalentYield["world_forgets"] = 0;
                    controller.ShowGame();
                    break;
                case "world-forgets":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "forgets-shot"), "africa").State;
                    controller.State.ElapsedMonths = 180;
                    controller.State.Influence = 240;
                    controller.State.Awareness = 74;
                    foreach (string rid in new[] { "africa", "latin_america", "oceania" }) Derived.Recruit(controller.State.Regions[rid], 240);
                    controller.State.Regions["africa"].Threat = new Threat { Kind = "raid", Severity = 2, DueMonth = 183 };
                    controller.State.Regions["latin_america"].Threat = new Threat { Kind = "occult", Severity = 2, DueMonth = 184 };
                    foreach (string tid in new[] { "quiet_friends", "sleeper_cells", "world_forgets" })
                    {
                        controller.State.Talents.Add(tid);
                        controller.State.TalentYield[tid] = tid == "quiet_friends" ? 90 : tid == "sleeper_cells" ? 3 : 0;
                    }
                    controller.ShowGame();
                    break;
                case "rite-halted":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "halted-shot"), "africa").State;
                    controller.State.ElapsedMonths = Balance.PreparationMonths;
                    controller.State.Status = "alignment";
                    controller.State.Influence = 260;
                    controller.State.Dread = 180;
                    foreach (string rid in new[] { "latin_america", "middle_east", "oceania" })
                    {
                        var r = controller.State.Regions[rid];
                        Derived.Recruit(r, Derived.SiteRequirement(r) + 60);
                        r.Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(controller.State) };
                    }
                    controller.State = CthulhuRite.StartAwakening(controller.State).State;
                    controller.State.Cthulhu().FinalProgress = 4;
                    controller.State.ElapsedMonths = Balance.PreparationMonths + 5;
                    controller.State.Regions["latin_america"].Scattered = true;
                    controller.State.Regions["latin_america"].ScatteredUntil = controller.State.ElapsedMonths + 5;
                    Derived.LoseFollowers(controller.State.Regions["middle_east"], controller.State.Regions["middle_east"].Population.Followers - (Derived.SiteRequirement(controller.State.Regions["middle_east"]) - 18));
                    controller.State.Regions["oceania"].Site.Dormant = true;
                    controller.ShowGame();
                    break;
                case "dreams-rite":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "dreams-shot"), "africa").State;
                    controller.State.ElapsedMonths = Balance.PreparationMonths;
                    controller.State.Status = "alignment";
                    controller.State.Influence = 240;
                    controller.State.Dread = 160;
                    controller.State.Awareness = 52;
                    Derived.Recruit(controller.State.Regions["africa"], 340);
                    controller.State.Regions["africa"].Madness = 45;
                    foreach (string rid in new[] { "latin_america", "middle_east", "oceania" })
                    {
                        var r = controller.State.Regions[rid];
                        Derived.Recruit(r, Derived.SiteRequirement(r) + 60);
                        r.Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(controller.State) };
                    }
                    foreach (string tid in new[] { "red_altars", "scapegoats", "dreams_of_rlyeh" })
                    {
                        controller.State.Talents.Add(tid);
                        controller.State.TalentYield[tid] = tid == "red_altars" ? 65 : tid == "scapegoats" ? 4 : 36;
                    }
                    controller.State.Cthulhu().DreamRiteMonths = 2;
                    controller.State = CthulhuRite.StartAwakening(controller.State).State;
                    controller.State.Cthulhu().FinalProgress = 3;
                    controller.State.ElapsedMonths = Balance.PreparationMonths + 2;
                    controller.ShowGame();
                    break;
                case "madness":
                    controller.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "madness-shot"), "africa").State;
                    controller.State.ElapsedMonths = 112;
                    controller.State.Influence = 210;
                    controller.State.Dread = 95;
                    controller.State.Awareness = 38;
                    Derived.Recruit(controller.State.Regions["africa"], 380);
                    controller.State.Regions["africa"].Madness = 60;
                    controller.State.Regions["africa"].Exposure = 45;
                    controller.State.Regions["africa"].Site = new Site { Invested = true, Progress = 12 };
                    controller.State.Regions["africa"].ThreatGraceUntil = controller.State.ElapsedMonths + 4;
                    Derived.Recruit(controller.State.Regions["latin_america"], 340);
                    controller.State.Regions["latin_america"].Madness = 35;
                    controller.State.Regions["latin_america"].Exposure = 40;
                    controller.State.Regions["latin_america"].Site = new Site { Invested = true, Progress = 10 };
                    Derived.Recruit(controller.State.Regions["europe"], 180);
                    controller.State.Regions["europe"].Madness = 20;
                    Derived.Recruit(controller.State.Regions["oceania"], 100);
                    controller.State.Regions["oceania"].Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(controller.State) };
                    foreach (string tid in new[] { "red_altars", "mute_witnesses", "dreams_of_rlyeh" })
                    {
                        controller.State.Talents.Add(tid);
                        controller.State.TalentYield[tid] = tid == "red_altars" ? 50 : tid == "mute_witnesses" ? 3 : 24;
                    }
                    controller.ShowGame();
                    break;
                default:
                    var months = new Dictionary<string, int> { ["mid"] = 96, ["late"] = 170, ["alignment"] = 200, ["won"] = Balance.Deadline };
                    string seed = scenario == "won" ? "measure-3" : "rlyeh";
                    controller.State = Awakening.Core.Dev.Playthrough.Play("early", seed, months.TryGetValue(scenario, out int m) ? m : 96);
                    controller.ShowGame();
                    break;
            }
            if (args.ContainsKey("comment") && controller.State != null && GameEngine.IsOver(controller.State))
            {
                controller.Lab.Configure(ShotLabOptions());
                controller.Lab.Accept();
                controller.Lab.StartRun(GameController.Capture(GameEngine.CreateGameState("normal", controller.State.Seed)));
                controller.Lab.EmitEvent("run_finished", new Dictionary<string, object>
                {
                    ["outcome"] = controller.State.Status, ["reason"] = controller.State.ResultCode ?? (controller.State.Status == "won" ? "awakened" : "deadline"),
                }, GameController.Capture(controller.State), "ended");
                ((GameScreen)controller.CurrentScreen).OpenDialog("end");
            }
            yield return null;
            if (controller.CurrentScreen is GameScreen game)
            {
                if (args.ContainsKey("crowd") && !args.ContainsKey("layout-check"))
                    yield return LayoutCheck.Crowd(controller, game);
                if (args.TryGetValue("select", out string region)) game.Select(region);
                if (args.TryGetValue("section", out string section) && game.Panel.Shown &&
                    (section == "threat" || section == "vale")) game.Panel.OpenSection(section);
                if (args.TryGetValue("choose", out string action) && game.Selected != "")
                {
                    foreach (var group in game.Panel.Groups)
                        if (group.actions.Contains(action)) game.Panel.LayoutSetGroup(group.name);
                    game.Panel.LayoutExplain(action);
                }
                if (args.TryGetValue("dialog", out string dialog))
                {
                    // --dialog none shows the screen without the dialog a phase opens by itself.
                    if (dialog == "none") game.Dialogs.Close();
                    else if (dialog.StartsWith("invoke-", StringComparison.Ordinal)) game.Dialogs.OpenInvoke(dialog.Substring("invoke-".Length));
                    else game.OpenDialog(dialog);
                }
            }
            if (args.ContainsKey("interactive")) yield break;
            for (int frame = 0; frame < 20; frame++) yield return null;
            if (args.ContainsKey("layout-check"))
            {
                yield return LayoutCheck.Run(controller, args.ContainsKey("crowd"));
                yield break;
            }
            if (args.ContainsKey("layout"))
                controller.CurrentScreen.Query<Label>().ForEach(label => Debug.Log($"UI_LAYOUT {label.text} rect={label.worldBound} font={label.resolvedStyle.fontSize}"));
            float wait = args.TryGetValue("wait", out string w) ? float.Parse(w, System.Globalization.CultureInfo.InvariantCulture) : 0.6f;
            yield return new WaitForSecondsRealtime(wait);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(args["shot"]);
            yield return null;
            yield return null;
            Application.Quit();
        }
    }
}
#endif
