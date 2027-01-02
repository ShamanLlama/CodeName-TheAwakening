#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Development-player integration checks: --shot /tmp/check.png --check-ui 1.</summary>
    internal static class UiChecks
    {
        // Development-only objective. No ritual, thresholds, or catalog entry.
        sealed class Witness : OldGod
        {
            sealed class GatheringObjective : VictoryCondition
            {
                public override string Title => "Gather the faithful";
                public override string Goal(GameState s) => IsSatisfied(s) ? "Gathering complete." : "Hold a clandestine gathering.";
                public override string VictoryReason => "The witness has arrived.";
                public override bool IsSatisfied(GameState s) => s.ActionCounts.ContainsKey("recruit");
            }

            public Witness() : base("ui_witness", "Witness", new GatheringObjective(),
                new TalentTree(Array.Empty<BranchDefinition>(), Array.Empty<TalentDefinition>()), Array.Empty<ActionDefinition>()) { }
        }

        static string Copy(VisualElement panel) => string.Join(" ", panel.Query<Label>().ToList().Select(label => label.text));

        static void CheckOrderTerms()
        {
            const string id = "africa";
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "order-terms"), id).State;
            s.Influence = 300;
            s.Dread = Balance.DreadCap;
            var cell = s.Regions[id];
            cell.Threat = new Threat { Kind = "raid", Severity = 2, DueMonth = s.ElapsedMonths + 4 };
            ActionPreview Preview(string order)
            {
                var p = GameEngine.PreviewAction(s, order, id);
                Check(p.Ok, order + " test fixture: " + p.Reason);
                return p;
            }
            var reveal = Preview("reveal");
            Check(Prose.ActionEffect(s, "reveal", id, reveal).Contains("×" + Js.Num(Balance.PublicRecruitment))
                && Prose.OtherRisk(s, "reveal", id, reveal).Contains($"+{Js.Num(reveal.Awareness)} world awareness"), "ordinary first public worship");
            s.Talents.Add("swelling_flock");
            s.Talents.Add("open_worship");
            reveal = Preview("reveal");
            var preaching = Prose.OrderTerms(s, "reveal", id, reveal);
            var after = GameEngine.PerformAction(s, "reveal", id).State.Regions[id];
            Check(preaching.brief.Contains("×" + Js.Num(Balance.OpenWorshipRecruitment)) && preaching.effect.Contains("×" + Js.Num(Balance.OpenWorshipRecruitment))
                && preaching.loss.Contains($"+{Js.Num(after.Exposure - cell.Exposure)} Exposure") && preaching.loss.Contains($"{after.BacklashUntil - s.ElapsedMonths} mo")
                && reveal.Awareness == 0 && !Prose.OtherRisk(s, "reveal", id, reveal).Contains("awareness"), "Open worship matches recruitment, backlash and zero toll");
            s.Talents.Clear();
            s.Talents.Add("red_altars");
            s.Talents.Add("mute_witnesses");
            var manifest = Preview("manifest");
            var silence = Preview("silence");
            Check(manifest.Dread == Balance.RedAltarsManifestDread && Prose.ActionEffect(s, "manifest", id, manifest).Contains($"+{s.God.ManifestDread(id)} Dread")
                && Prose.OtherRisk(s, "silence", id, silence).Contains($"+{Js.Num(silence.Awareness)} world awareness")
                && silence.Dread == Balance.SilenceSeverityDreadTerror * cell.Threat.Severity, "Red altars pays before the refund and Mute witnesses lowers the toll");
            s.Talents.Clear();
            s.Talents.Add("quiet_friends");
            s.Talents.Add("sleeper_cells");
            Check(ChoiceRow.Price(s, "scatter", Preview("scatter")) == $"{Balance.SleeperScatterMonths} MO DISPERSED", "Sleeper cells shortens dispersal");
            s.Talents.Remove("sleeper_cells");
            s.Talents.Add("contingency");
            cell.Site = new Site { Invested = true, Recoverable = 6 };
            var restore = Preview("restore");
            Check(Prose.ActionEffect(s, "restore", id, restore).Contains($"+{cell.Site.Recoverable} mo") && Prose.OtherRisk(s, "restore", id, restore) == "",
                "Contingency recovers all available preparation without Exposure");
            Debug.Log("UI_CHECK: order terms with talents");
        }

        static IEnumerator CheckWitness(GameController game)
        {
            game.State = GameEngine.CreateGameState("normal", "ui-witness", new Witness());
            game.ShowGame();
            var screen = (GameScreen)game.CurrentScreen;
            screen.OpenDialog("guide");
            yield return Layout();
            Check(Copy(screen.Dialogs).Contains("Hold a clandestine gathering.") && !Copy(screen.Dialogs).Contains("Three Altars"), "guide follows the selected objective");
            screen.Dialogs.Close();
            screen.Select("africa");
            game.Place("africa");
            game.SetSpeed(0);
            yield return Layout();
            Check(Copy(screen.LayoutBanner).Contains("Hold a clandestine gathering.") && !Displayed(screen.Q("rite-margin")), "objective replaces the rite forecast");
            Check(!screen.Panel.Groups.SelectMany(group => group.actions).Intersect(new[] { "prepare", "restore", "reveal_figure" }).Any(), "non-ritual gods omit site actions");
            game.Act("recruit", "africa");
            yield return Layout();
            Check(game.State.Status == "won" && game.State.ElapsedMonths == 0 && screen.Dialogs.Kind == "end", "command victory opens the ending immediately");
            string ending = Copy(screen.Dialogs);
            Check(ending.Contains("The witness has arrived.") && !ending.Contains("R'lyeh") && !ending.Contains("Altars held"), "ending follows the selected objective");
            Debug.Log("UI_CHECK: independent objective and command victory");
        }

        static IEnumerator CheckInquiry(GameController game)
        {
            game.State = DevelopmentScenarios.InquiryState("relic");
            game.ShowGame();
            var screen = (GameScreen)game.CurrentScreen;
            screen.ShowPendingPage();
            yield return Layout();
            Check(screen.Dialogs.Kind == "story" && game.ClockHeld && screen.Dialogs.Query<ChoiceRow>().ToList().Count == 3,
                "the first altar stops time for the three relic choices");
            Choose(screen.Dialogs, "decision-allow_inquiry");
            yield return Layout();
            int due = game.State.InspectorDue;
            var clear = DevelopmentScenarios.InquiryState("trail-clear");
            Check(Notes.HasTrail(game.State) && !Notes.HasTrail(clear) && clear.InspectorDue == due
                && clear.Awareness == game.State.Awareness && clear.Influence == game.State.Influence,
                "clearing the clue keeps the visit, awareness and resources");
            screen.Select("oceania");
            screen.Panel.LayoutSetGroup("DEEP");
            screen.Panel.LayoutExplain("intercept");
            yield return Layout();
            var decoy = GameEngine.PreviewAction(game.State, "intercept", "oceania");
            Check(decoy.Ok && Copy(screen.Panel.Q("order-detail")).Contains(decoy.Effect), "a false trail previews the new destination and deadline");
            game.Act("recruit", "oceania");
            Check(game.State.InspectorRegion == "africa" && !game.State.Cthulhu().ClueDiverted, "a gathering leaves the visit alone");
            game.Act("intercept", "oceania");
            Check(game.State.InspectorRegion == "oceania" && game.State.InspectorDue == due && game.State.Cthulhu().ClueDiverted,
                "a decoy redirects the visit without resetting its deadline");

            foreach (string scenario in new[] { "revelation", "translation" })
            {
                game.State = DevelopmentScenarios.InquiryState(scenario);
                game.ShowGame();
                screen = (GameScreen)game.CurrentScreen;
                screen.ShowPendingPage();
                yield return Layout();
                Check(screen.Dialogs.Query<ChoiceRow>().ToList().Count == (scenario == "revelation" ? 1 : 4),
                    scenario + " offers each answer exactly once");
                Choose(screen.Dialogs, scenario == "revelation" ? "decision-read_wire" : "decision-let_pass");
            }

            game.State = DevelopmentScenarios.InquiryState("relic");
            game.State.Status = "alignment";
            game.State.ElapsedMonths = Balance.PreparationMonths;
            game.ShowGame();
            screen = (GameScreen)game.CurrentScreen;
            yield return Layout();
            Choose(screen.Dialogs, "decision-wake_relic");
            Check(screen.Dialogs.Kind == "alignment" && game.ClockHeld, "a discovery on alignment day returns to the paused rite decision");
            screen.Dialogs.Close();

            game.State = DevelopmentScenarios.InquiryState("seal");
            game.ShowGame();
            screen = (GameScreen)game.CurrentScreen;
            yield return Layout();
            var dossier = screen.Q<Button>("open-inquiry");
            Check(Displayed(dossier) && dossier.text.Contains("6 mo"), "the chart names the seal deadline");
            Check(Notes.RiteMarginLine(game.State, Forecast.Margin(game.State)) == "8 months to finish · Seal in 6 months",
                "the timetable compares both deadlines instead of promising spare months");
            ((Action)dossier.userData)();
            yield return Layout();
            Check(Copy(screen.Dialogs).Contains("Awakening in 8 mo") && Copy(screen.Dialogs).Contains("30/48"),
                "the dossier compares both deadlines");
            ((Action)screen.Dialogs.Q<Button>("deep-europe").userData)();
            yield return Layout();
            Check(screen.Selected == "europe" && screen.Panel.LayoutActionVisible("sabotage"), "a circle without a cell still opens Deep");
            screen.Dialogs.OpenPower("sabotage", "europe");
            yield return Layout();
            Check(Copy(screen.Dialogs).Contains("closes in 9 mo") && game.State.Dread == 30,
                "sabotage previews the extra time before spending Dread");
            screen.Dialogs.Close();
            game.Act("sabotage", "europe");
            Check(Containment.FinishMonth(game.State) == 219 && game.State.Dread == 0, "the new forecast matches the order");
            Debug.Log("UI_CHECK: relic, trail, Bell, the seal and disruption without a local cell");
        }

        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("UI_CHECK_FAILED: " + message);
        }

        static bool Displayed(VisualElement node)
        {
            if (node?.panel == null) return false;
            for (; node != null; node = node.parent)
                if (node.resolvedStyle.display == DisplayStyle.None || node.resolvedStyle.visibility == Visibility.Hidden) return false;
            return true;
        }

        static IEnumerator ClickResponse(GameScreen screen, string action)
        {
            var button = screen.Panel.Q<Button>("answer-" + action);
            Check(Displayed(button) && button.enabledInHierarchy, action + " available in the active section");
            button.GetFirstAncestorOfType<ScrollView>().ScrollTo(button);
            yield return Layout();
            Vector2 at = button.worldBound.center;
            Send(screen, EventType.MouseMove, at);
            Send(screen, EventType.MouseDown, at);
            yield return Layout();
            Send(screen, EventType.MouseUp, at);
            Send(screen, EventType.MouseMove, new Vector2(2, 2));
            yield return Layout();
        }

        static void Finger(GameScreen screen, int id, TouchPhase phase, Vector2 point)
        {
            var finger = new Touch { fingerId = id, phase = phase, position = point };
            EventBase evt = phase == TouchPhase.Began ? PointerDownEvent.GetPooled(finger, EventModifiers.None)
                : phase == TouchPhase.Moved ? PointerMoveEvent.GetPooled(finger, EventModifiers.None)
                : (EventBase)PointerUpEvent.GetPooled(finger, EventModifiers.None);
            using (evt) screen.panel.visualTree.SendEvent(evt);
        }

        static IEnumerator MapInput(GameScreen screen)
        {
            var center = screen.Map.worldBound.center;
            float midY = screen.Map.contentRect.center.y;
            float anchorOffset = screen.Map.ToScreen(Vector2.zero).y - midY;
            Finger(screen, 0, TouchPhase.Began, center);
            Finger(screen, 1, TouchPhase.Began, center + Vector2.up * 60);
            Finger(screen, 1, TouchPhase.Moved, center + Vector2.up * 90);
            Finger(screen, 1, TouchPhase.Ended, center + Vector2.up * 90);
            Finger(screen, 0, TouchPhase.Ended, center);
            yield return Layout();
            Check(screen.Map.IsFreeView && screen.Selected == "", "pinching zooms without selecting land");
            Check(Mathf.Abs(screen.Map.ToScreen(Vector2.zero).y - midY - 1.5f * anchorOffset) < 1,
                "the point under the stationary finger stays fixed during an asymmetric pinch");
            float before = screen.Map.ToScreen(Vector2.zero).y;
            Finger(screen, 0, TouchPhase.Began, center);
            Finger(screen, 0, TouchPhase.Moved, center + Vector2.up * 45);
            Finger(screen, 0, TouchPhase.Ended, center + Vector2.up * 45);
            yield return Layout();
            Check(screen.Selected == "" && Mathf.Abs(screen.Map.ToScreen(Vector2.zero).y - before - 45) < 1,
                "a 45-unit touch drag pans by 45 without selecting");
            Send(screen, EventType.MouseDown, center);
            Send(screen, EventType.MouseMove, center - Vector2.up * 45);
            Send(screen, EventType.MouseUp, center - Vector2.up * 45);
            yield return Layout();
            Check(screen.Selected == "" && Mathf.Abs(screen.Map.ToScreen(Vector2.zero).y - before) < 1,
                "an opposite mouse drag returns to the same point without selecting");
            screen.Map.ResetView();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Layout();
            bool previousTouch = Kit.Touch;
            foreach (bool touch in new[] { false, true })
            foreach (string section in new[] { "rites", "omens", "threat" })
            {
                Vector2 at = screen.Map.LayoutMarker("africa", section);
                Kit.Touch = touch;
                if (touch)
                {
                    Finger(screen, 0, TouchPhase.Began, at);
                    yield return Layout();
                    Finger(screen, 0, TouchPhase.Ended, at);
                }
                else
                {
                    Send(screen, EventType.MouseMove, at);
                    Send(screen, EventType.MouseDown, at);
                    yield return Layout();
                    Send(screen, EventType.MouseUp, at);
                }
                yield return Layout();
                Check(screen.Selected == "africa" && (section == "threat" ? screen.Panel.Section == section :
                    screen.Panel.Section == "region" && screen.Panel.Group == section.ToUpperInvariant()), "map opens " + section);
                if (section == "threat") Check(screen.Panel.HeldDispatch == section && !screen.Dialogs.IsOpen && screen.Selected == "africa",
                    "marker holds the threat for review");
                screen.Deselect();
                yield return Layout();
            }
            Kit.Touch = previousTouch;
            Debug.Log("UI_CHECK: mouse and touch drag, pinch and marker destinations");
        }

        static IEnumerator Layout()
        {
            for (int i = 0; i < 2; i++) yield return null;
        }

        static Button Find(VisualElement root, string text) => root.Query<Button>().ToList().Single(b => b.text == text);

        static void Send(VisualElement root, EventType type, Vector2 at)
        {
            var e = new Event { type = type, mousePosition = at, delta = type == EventType.MouseMove ? Vector2.one : Vector2.zero, button = 0, clickCount = 1 };
            EventBase evt = type == EventType.MouseMove ? PointerMoveEvent.GetPooled(e)
                : type == EventType.MouseDown ? PointerDownEvent.GetPooled(e) : (EventBase)PointerUpEvent.GetPooled(e);
            using (evt) root.panel.visualTree.SendEvent(evt);
        }

        /// <summary>
        /// Every paper button keeps the game's own hover and pressed inks. Unity's default theme
        /// colours `:hover:enabled` and `:active:enabled`, which outrank a single pseudo-class.
        /// </summary>
        static IEnumerator ButtonStates(VisualElement root)
        {
            var probes = new (Button button, Color hover, Color down)[]
            {
                (Kit.Button("Probe"), new Color32(197, 181, 142, 255), new Color(18 / 255f, 96 / 255f, 82 / 255f, .14f)),
                (Kit.Primary("Probe"), new Color32(25, 117, 99, 255), new Color32(11, 73, 62, 255)),
                (Kit.Stamp("Probe", null, Accent.Danger), new Color(151 / 255f, 47 / 255f, 35 / 255f, .16f), new Color(151 / 255f, 47 / 255f, 35 / 255f, .28f)),
                (Kit.Link("Probe", null), Color.clear, Color.clear),
                (Classed("aw-row"), Palette.PaperLight, Palette.PaperShade),
                (Classed("aw-choice"), Palette.PaperLight, Palette.PaperShade),
                (Classed("aw-tab"), Palette.PaperLight, Palette.PaperShade),
            };
            foreach (var probe in probes)
            {
                Button b = probe.button;
                b.style.position = Position.Absolute;
                b.style.left = 40;
                b.style.top = 120;
                root.Add(b);
                yield return Layout();
                Vector2 at = b.worldBound.center;
                Send(root, EventType.MouseMove, at);
                yield return Layout();
                Color hover = b.resolvedStyle.backgroundColor;
                Send(root, EventType.MouseDown, at);
                yield return Layout();
                Color down = b.resolvedStyle.backgroundColor;
                Send(root, EventType.MouseUp, at);
                Send(root, EventType.MouseMove, new Vector2(2, 2));
                yield return Layout();
                Debug.Log($"UI_STATE {string.Join(" ", b.GetClasses())}: hover={hover} down={down} text={b.resolvedStyle.color}");
                Check(Close(hover, probe.hover), $"{string.Join(" ", b.GetClasses())} hover keeps the paper ink: {hover}");
                Check(Close(down, probe.down), $"{string.Join(" ", b.GetClasses())} press keeps the paper ink: {down}");
                b.RemoveFromHierarchy();
            }
        }

        static Button Classed(string name)
        {
            var button = new Button { text = "Probe", focusable = false };
            button.AddToClassList(name);
            return button;
        }

        static bool Close(Color a, Color b) => Mathf.Abs(a.r - b.r) < .02f && Mathf.Abs(a.g - b.g) < .02f && Mathf.Abs(a.b - b.b) < .02f && Mathf.Abs(a.a - b.a) < .02f;
        static void Press(VisualElement root, string text) => ((Action)Find(root, text).userData)();
        static void CloseSheet(Dialogs dialogs)
        {
            var close = dialogs.Q<IconButton>("close");
            Check(Displayed(close) && close.focusable, dialogs.Kind + " has a focusable close button");
            ((Action)close.userData)();
        }

        static void Choose(VisualElement root, string name)
        {
            var row = root.Q<ChoiceRow>(name);
            Check(Displayed(row) && row.enabledInHierarchy, name + " is selectable");
            ((Action)row.userData)();
        }

        static IEnumerator TypeIntoField(TextField field)
        {
            field.value = "";
            field.Focus();
            yield return Layout();
            const string text = "My first tdhcrn12 WASD wasd!?";
            string expected = "";
            foreach (char character in text)
            {
                // WebGL sends physical keys separately from printable characters. Dispatch
                // through the panel so the focused TextElement receives its normal editing events.
                KeyCode key = (KeyCode)char.ToLowerInvariant(character);
                using (var down = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, keyCode = key }))
                    field.panel.visualTree.SendEvent(down);
                using (var typed = KeyDownEvent.GetPooled(new Event { type = EventType.KeyDown, character = character }))
                    field.panel.visualTree.SendEvent(typed);
                // Legacy Input Manager also maps WASD to navigation, after the key events.
                Vector2 move = char.ToLowerInvariant(character) switch
                {
                    'w' => Vector2.up, 'a' => Vector2.left, 's' => Vector2.down, 'd' => Vector2.right,
                    _ => Vector2.zero,
                };
                if (move != Vector2.zero)
                    using (var navigation = NavigationMoveEvent.GetPooled(move))
                        field.panel.visualTree.SendEvent(navigation);
                yield return Layout();
                expected += character;
                Check(field.value == expected, $"text input retains every character: expected [{expected}], got [{field.value}]");
                var focused = field.panel.focusController.focusedElement as VisualElement;
                Check(focused == field || (focused != null && field.Contains(focused)), "legacy navigation keeps text input focused after " + character);
            }
            Debug.Log("UI_CHECK: text input [" + field.value + "]");
        }

        /// <summary>The adaptive score: each phase moves its layers the intended way, and every loop repeats without a click.</summary>
        static void MusicChecks()
        {
            Music.Mix menu = Music.Levels("menu", 0, 0, 0), calm = Music.Levels("prep", 20, 10, 120);
            Music.Mix tense = Music.Levels("prep", 85, 80, 190), align = Music.Levels("align", 85, 80, 215);
            Check(menu.DroneDark + menu.DroneBright == 0 && menu.Box > 0 && menu.Rise == 0 && menu.Clock == 0, "music: start screen is sea, harmonium and music box");
            Check(calm.DroneDark + calm.DroneBright > 0 && calm.Progression == Music.Calm, "music: preparation adds the drone in the calm progression");
            Check(tense.DroneDark + tense.DroneBright > calm.DroneDark + calm.DroneBright && tense.Sea < calm.Sea && tense.Whisper > 0 && tense.Tritone > 0, "music: high Awareness and Madness raise drone, tritone and whispers over the sea");
            Check(tense.DroneBright > calm.DroneBright && tense.Progression == Music.Tense && tense.ChordSeconds < calm.ChordSeconds, "music: tension brightens the drone and quickens the harmony");
            Check(align.Rise > 0 && align.Box == 0 && align.Progression == Music.Aligned && Music.Levels("rite", 85, 80, 210).Rise > align.Rise, "music: the alignment rises and the rite rises further");
            Check(Music.Heartbeat(1) < Music.Heartbeat(Balance.ThreatGraceMonths), "music: the heartbeat quickens as a threat's months run out");
            foreach ((string name, float[] loop) in new[] { ("sea", Music.Sea()), ("drone", Music.Drone(1400)), ("tritone", Music.Tritone()), ("chord", Music.Chord(new[] { 50, 57, 62, 65 })), ("rise", Music.Rise()) })
            {
                float peak = 0, jump = 0;
                for (int i = 1; i < loop.Length; i++) { peak = Mathf.Max(peak, Mathf.Abs(loop[i])); jump = Mathf.Max(jump, Mathf.Abs(loop[i] - loop[i - 1])); }
                float seam = Mathf.Abs(loop[0] - loop[loop.Length - 1]);
                Check(peak > 0.05f && peak <= 0.96f, $"music: {name} loop has level without clipping (peak {peak:0.000})");
                Check(seam <= Mathf.Max(0.02f, jump * 1.5f), $"music: {name} loop seam {seam:0.000} is no larger than its own steps ({jump:0.000})");
            }
        }

        static void CheckPrices()
        {
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "price-check"), "africa").State;
            s.ElapsedMonths = 100;
            s.Dread = Balance.DreadCap;
            s.Influence = 300;
            s.Awareness = 3;
            var checkedIds = new HashSet<string>();
            var announced = new HashSet<string>();
            void Verify(string action, string region)
            {
                var p = GameEngine.PreviewAction(s, action, region);
                if (!p.Ok) return;
                checkedIds.Add(action);
                var next = GameEngine.PerformAction(s, action, region).State;
                string price = ChoiceRow.Price(s, action, p);
                if (action == "open_door" && Stories.Chosen(s, "inspire"))
                    Check(price == "30 FAITHFUL", "the visitor collects the painter's toll");
                if (action == "harvest_ward")
                    Check(Notes.PageTerms(s, action, p.Effect).effect.Contains("+0 Dread"), "the ward cannot overfill Dread");
                if (action == "seal_door")
                    Check(Notes.PageTerms(s, action, p.Effect).effect.Contains("3% → 0%"), "relief stops at zero");
                if (s.God.NextPage(s) is (string scheduled, _, int due) && Stories.Current(s)?.Id == scheduled)
                {
                    var before = s.Clone();
                    before.Influence = 0;
                    before.ElapsedMonths = due - 1;
                    var notice = Notes.Herald(before);
                    Check(notice.HasValue && notice.Value.months == 1, "announcement before " + scheduled);
                    string stake = notice.Value.stake.ToUpperInvariant();
                    announced.Add(scheduled);
                    if (price != "FREE")
                        Check(stake.Contains(price.Replace(" INF", " INFLUENCE").Replace("PROPHET LOST", "PROPHET")),
                            $"{scheduled} overlooks the price of {action}: {price}");
                    if (next.Awareness > s.Awareness)
                        Check(stake.Contains($"+{Js.Num(next.Awareness - s.Awareness)} AWARENESS"), "announced awareness for " + action);
                    if (action == "ordain" || action == "keep_silent")
                        Check(Notes.PageTerms(s, action, p.Effect).risk == "", "price repeated as a loss for " + action);
                }
                if (price != "FREE") return;
                Check(next.Influence >= s.Influence && next.Dread >= s.Dread && next.Awareness <= s.Awareness &&
                    next.Cthulhu().Ward >= s.Cthulhu().Ward && Stories.ProphetDread(next) >= Stories.ProphetDread(s) &&
                    GameData.RegionIds.All(id =>
                    {
                        var before = s.Regions[id];
                        var after = next.Regions[id];
                        return after.Population.Followers >= before.Population.Followers && after.Site.Progress >= before.Site.Progress
                            && after.Exposure <= before.Exposure && Derived.RegionIncome(after) >= Derived.RegionIncome(before);
                    }), action + " marked FREE despite a loss in " + region);
            }
            void Page(string expected, string answer)
            {
                var page = Stories.Current(s);
                Check(page?.Id == expected, "price fixture for " + expected);
                foreach (string id in page.Choices) Verify(id, page.Region);
                s.ActionCounts[answer] = 1;
            }
            Page("pact", "claim_patron");
            Page("sleepless_ward", "nurse_ward");
            Page("painter", "inspire");
            s.Cthulhu().PainterRegion = "africa";
            s.Cthulhu().PainterReturn = Balance.PainterMonth + Balance.PainterReturnMonths;
            Page("census", "forge_census");
            Page("thirteenth_visitor", "open_door");
            s.ActionCounts.Remove("open_door");
            s.ActionCounts.Remove("inspire");
            s.ActionCounts["ordain"] = 1;
            Verify("open_door", "africa");
            s.ActionCounts.Remove("ordain");
            s.ActionCounts["burn_canvas"] = 1;
            Verify("open_door", "africa");
            Check(announced.Count == 5, "all five scheduled pages announce their prices");
            s.ActionCounts["seal_door"] = 1;
            s.InspectorRegion = "africa";
            s.InspectorDue = 105;
            Page("broken_watch", "forge");
            s.Awareness = 40;
            Page("wireless_choir", "broadcast");

            foreach (var id in new[] { "africa", "europe", "oceania", "middle_east", "south_asia" })
            {
                var cell = s.Regions[id];
                Derived.Recruit(cell, 450);
                cell.Exposure = 50;
                if (id == "south_asia") continue;
                cell.Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(s) };
                s.Cthulhu().RiteSites.Add(id);
            }
            var home = s.Regions["africa"];
            home.Threat = new Threat { Kind = "raid", Severity = 1, DueMonth = 103 };
            home.Figure = new Figure { Kind = "celebrity" };
            home.Public = true;
            home.Opportunity = new Opportunity { Kind = "nightmare", ExpiresMonth = 105 };
            s.Regions["europe"].Opportunity = new Opportunity { Kind = "politician", ExpiresMonth = 105 };
            s.Regions["middle_east"].Site.Progress -= 6;
            s.Regions["middle_east"].Site.Recoverable = 6;
            foreach (var a in s.God.Actions.Values.Where(a => a.Rules.Kind != ActionKind.Choice))
                foreach (var id in GameData.RegionIds) Verify(a.Id, id);
            s.Status = "awakening";
            s.Cthulhu().Ward = Deep.WardMonths;
            Page("rite_dreams", "feed_dream");
            s.Cthulhu().FinalProgress = 5;
            Page("rite_breach", "ward");
            s.Cthulhu().FinalProgress = 9;
            Page("rite_waking", "patience");
            Verify("consume", "africa");
            s.Regions["europe"].Threat = new Threat { Kind = "occult", Severity = 1, DueMonth = 103 };
            Check(Notes.Deadlines(s)[0].id == "europe" && Notes.DispatchLoss(s, "europe", false, true).Contains("Altar"),
                "at equal deadlines the interrupted altar takes precedence");
            s = DevelopmentScenarios.InquiryState("relic");
            Page("relic", "allow_inquiry");
            s = DevelopmentScenarios.InquiryState("trail");
            Verify("intercept", "africa");
            s = DevelopmentScenarios.InquiryState("revelation");
            Page("revelation", "read_wire");
            s = DevelopmentScenarios.InquiryState("translation");
            Page("translation", "let_pass");
            s = DevelopmentScenarios.InquiryState("seal");
            Verify("sabotage", "europe");
            Check(checkedIds.SetEquals(s.God.Actions.Keys), "unverified prices: " + string.Join(", ", s.God.Actions.Keys.Except(checkedIds)));
            Debug.Log($"UI_CHECK: {checkedIds.Count} action prices against Core");
        }

        public static IEnumerator Run(GameController game)
        {
            CheckPrices();
            MusicChecks();
            game.Blocked = true;
            game.TutorialComplete = true;
            game.State = null;
            game.ShowStart();
            yield return Layout();
            var start = (StartScreen)game.CurrentScreen;
            Check(start.panel.focusController.focusedElement == Find(start, "Begin"), "Begin receives focus");
            var ruleLabel = start.Q<Label>("difficulty-rule-text");
            Check(ruleLabel != null && ruleLabel.text.Contains(Prose.DifficultyRule("normal")), "start screen shows Normal difficulty rules");
            Press(start, "Easy");
            Check(ruleLabel.text.Contains(Prose.DifficultyRule("easy")), "start screen shows Easy difficulty rules");
            Press(start, "Hard");
            Check(ruleLabel.text.Contains(Prose.DifficultyRule("hard")), "start screen shows Hard difficulty rules");
            var seed = start.Q<TextField>();
            yield return TypeIntoField(seed);
            Find(start, "Begin").Focus();
            yield return Layout();
            seed.value = " keyboard seed ";
            Press(start, "130%");
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            Check(start.Q<TextField>().value == " keyboard seed " && start.Q<Label>("difficulty-rule-text").text.Contains(Prose.DifficultyRule("hard")), "changing size preserves new-game choices");
            game.SetUiScale(1f);
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            start.HandleKey(KeyCode.Return);
            Check(game.State.Difficulty == "hard" && game.State.Seed == "keyboard seed", "difficulty and seed reach Begin");
            game.ShowStart();
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            Check(start.panel.focusController.focusedElement == Find(start, "Continue"), "saved run focuses Continue");
            Check(start.Q<Label>("continue-summary")?.text.Contains("first cell") == true, "Continue explains unplaced run");
            var saved = game.State;
            if (start.Query<Button>().ToList().Any(b => b.text == "Quit to desktop"))
            {
                Press(start, "Quit to desktop");
                yield return Layout();
                Check(start.panel.focusController.focusedElement == Find(start, "Stay"), "quit defaults to staying in game");
                start.HandleKey(KeyCode.Return);
                yield return Layout();
                Check(start.Q("quit-sheet") == null && game.State == saved, "cancel quit keeps the run");
            }
            start.Begin();
            yield return Layout();
            Check(ReferenceEquals(game.State, saved) && start.Q("replace-sheet") != null, "Begin cannot silently replace a saved run");
            game.SetUiScale(1.3f);
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            Check(start.Q("replace-sheet") != null && ReferenceEquals(game.State, saved), "resizing preserves replacement confirmation");
            game.SetUiScale(1f);
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            start.HandleKey(KeyCode.Escape);
            yield return Layout();
            Check(start.Q("replace-sheet") == null && start.panel.focusController.focusedElement == Find(start, "Continue"), "cancel returns to Continue");
            Press(start, "Start new game");
            yield return Layout();
            start.HandleKey(KeyCode.Return);
            yield return Layout();
            Check(ReferenceEquals(game.State, saved) && game.CurrentScreen == start && start.Q("replace-sheet") == null, "Enter keeps the existing run by default");
            start.HandleKey(KeyCode.Return);
            Check(game.CurrentScreen is GameScreen && ReferenceEquals(saved, game.State), "Continue keeps the run");

            var screen = (GameScreen)game.CurrentScreen;
            yield return Layout();
            var promptTexts = screen.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(promptTexts.Any(t => t.Contains("Smaller regions need fewer followers to sustain a ritual site")), "placing subtitle explains the site support requirement");
            Check(!promptTexts.Any(t => t.Contains("small regions are easier to hold")), "placing subtitle no longer pushes starting in a small region");
            var africa = screen.Map.LayoutLabels.Single(label => label.text == GameData.Regions["africa"].Name);
            Check(screen.Map.LayoutWrongPick() == null, "visible labels select their own region");
            Vector2 edge = new Vector2(africa.worldBound.xMax - 2, africa.worldBound.center.y);
            Send(screen, EventType.MouseDown, edge);
            yield return Layout();
            Send(screen, EventType.MouseUp, edge);
            yield return Layout();
            Check(screen.Selected == "africa", "pressing the edge of the Africa label opens Africa");
            screen.HandleKey(KeyCode.Equals, false);
            Check(screen.Map.IsFreeView, "keyboard zoom enters free view");
            screen.HandleKey(KeyCode.Minus, false);
            Check(!screen.Map.IsFreeView, "keyboard zoom returns to full chart");
            // Dashes on very long lines once looped forever at full zoom: draw the closest view across the chart.
            for (int step = 0; step < 9; step++)
            {
                Vector2 frame = screen.Map.contentRect.size;
                screen.Map.ResetView();
                screen.Map.ZoomAt(new Vector2(frame.x * (.15f + .35f * (step % 3)), frame.y * (.15f + .35f * (step / 3))), 100f);
                yield return Layout();
                yield return null;
            }
            Check(screen.Map.IsFreeView, "the closest zoom draws everywhere on the chart");
            screen.Map.ResetView();
            Check(screen.Panel.Q<Label>("mysticism-note-profile")?.text == Notes.MysticismShort("africa") && screen.Panel.Q<Label>("mysticism-note-profile").tooltip == Prose.MysticismNote("africa"), "placing profile shows the short Mysticism line for Africa, full note on hover");
            screen.Select("europe");
            yield return Layout();
            Check(screen.Panel.Q<Label>("mysticism-note-profile")?.text == Notes.MysticismShort("europe"), "placing profile shows the short Mysticism line for Europe");
            screen.Deselect();
            yield return Layout();

            game.Settings.Hints.Clear();
            game.Settings.HideGoals = false;
            game.Place("africa");
            Debug.Log("UI_CHECK: start and Continue");
            yield return Layout();
            yield return Layout();
            string expectedEcon = $"You command {Format.Count(game.State.Influence)} Influence. A clandestine gathering costs {GameData.Actions["recruit"].Influence}; seeding a bordering cell costs {GameData.Actions["expand"].Influence}.";
            Check(screen.Query<Label>().ToList().Any(l => l.text.Contains(expectedEcon)), "first economic decision note reads live Influence and GameData costs");
            Check(game.HintSeen("first_cell"), "first economic note marks first_cell seen");
            game.State.Influence++;
            screen.Refresh();
            Check(screen.Q<Label>("note-body").text.Contains($"You command {Format.Count(game.State.Influence)} Influence"), "first note updates after a balance change");
            game.State.Influence--;
            screen.HandleKey(KeyCode.N, false);
            yield return Layout();
            var firstSlot = screen.Q<Button>("rite-site-0");
            ((Action)firstSlot.userData)();
            yield return Layout();
            string fundHelp = string.Join(" ", screen.Q("rite-site-detail").Query<Label>().ToList().Select(l => l.text));
            Check(fundHelp.Contains("Rites") && fundHelp.Contains("40 Influence") && fundHelp.Contains("60 Dread"), "first empty slot explains how and where to fund");
            ((Action)firstSlot.userData)();

            Check(!game.HintSeen(Notes.TabsHintId), "file_tabs hint starts unseen");
            screen.Select("africa");
            yield return Layout();
            var tabGuide = screen.Panel.Q("tab-guide");
            Check(tabGuide != null && Kit.IsVisible(tabGuide), "first region file open shows tab explanation");
            string tabCopy = string.Join(" ", tabGuide.Query<Label>().ToList().Select(l => l.text));
            Check(tabCopy.Contains("CULT") && tabCopy.Contains("RITES") && tabCopy.Contains("OMENS"), "tab explanation covers CULT, RITES, and OMENS");
            Check(game.HintSeen(Notes.TabsHintId), "opening region file marks file_tabs seen");
            screen.Deselect();
            yield return Layout();
            screen.Select("africa");
            yield return Layout();
            Check(!Kit.IsVisible(screen.Panel.Q("tab-guide")), "tab explanation does not reappear once seen");
            screen.Select("europe");
            yield return Layout();
            Check(screen.Panel.Q<Button>("expand").ClassListContains("aw-goal"), "the active goal marks Establish a cell in a neighbouring file");
            Check(!Kit.IsVisible(screen.Panel.Q<Button>("recruit")) && Kit.IsVisible(screen.Panel.Q("no-cell-note")), "a file without a cell shows Establish a cell and one note, not a column of NO CELL HERE");
            int fundLeft = GameEngine.LatestSiteStart(game.State) - game.State.ElapsedMonths;
            Check(screen.LayoutCountdown == "FUND BY " + Format.Date(game.State.ElapsedMonths + fundLeft).ToUpperInvariant()
                && screen.Q<Label>("rite-margin-line").text.Contains($"0 funded · 0 ready · fund the rest within {fundLeft} months"),
                "ledger pairs the funding date with the remaining months");
            screen.Deselect();
            yield return Layout();

            var goalsBox = screen.Q("first-run-goals");
            Check(goalsBox != null && Kit.IsVisible(goalsBox), "first-run goals appear during preparation");
            Check(goalsBox.Query<Label>().ToList().Any(l => l.text.Contains("Seed three cells")) && goalsBox.Query<Label>().ToList().Any(l => l.text.Contains(Format.Months(Format.MonthOf(1911) - game.State.ElapsedMonths) + " left")), "first goal counts months to 1911");
            // Verify chained progression and calendar overdue checks on isolated states.
            var gState = game.State.Clone();
            Check(Notes.ActiveGoal(gState).Id == "three_cells" && !Notes.ActiveGoal(gState).Overdue, "goal 1 active before 1911");
            gState.ElapsedMonths = Format.MonthOf(1911);
            Check(Notes.ActiveGoal(gState).Overdue, "goal 1 overdue in January 1911");
            gState.Regions["europe"].Population.Followers = 35;
            gState.Regions["latin_america"].Population.Followers = 35;
            Check(Notes.ActiveGoal(gState).Id == "first_sacrifice", "goal 2 active after three cells");
            gState.Telemetry.Sacrificed = Balance.SacrificeFollowers;
            gState.ActionCounts["sacrifice"] = 1;
            var g3 = Notes.ActiveGoal(gState);
            Check(g3.Id == "first_site" && g3.DeadlineMonth == Format.MonthOf(1917) && g3.Action == "prepare" && g3.Detail.ToLowerInvariant().Contains("smaller realms sustain altars cheaply"), "goal 3 targets 1917, points at Prepare and keeps the small-region hint");
            gState.ElapsedMonths = Format.MonthOf(1917);
            Check(Notes.ActiveGoal(gState).Overdue, "goal 3 overdue in January 1917");
            gState.Regions["oceania"].Site.Invested = true;
            var g4 = Notes.ActiveGoal(gState);
            int fundBy = GameEngine.LatestSiteStart(gState);
            Check(g4.Id == "three_sites" && g4.DeadlineMonth == fundBy, "goal 4 shares the timetable's site cutoff");
            gState.ElapsedMonths = fundBy;
            Check(Notes.ActiveGoal(gState).Overdue, "goal 4 overdue at the site cutoff");
            gState.Regions["africa"].Site.Invested = true;
            gState.Regions["europe"].Site.Invested = true;
            var g5 = Notes.ActiveGoal(gState);
            Check(g5.Id == "three_watch" && g5.DeadlineMonth == Balance.PreparationMonths && g5.Detail.Contains("0 of 3 ready"), "goal 5 asks for three ready altars before alignment");
            gState.Cthulhu().Watch = CthulhuRite.FullWatch - 1;
            Check(Notes.ActiveGoal(gState).Detail.Contains("23/24 mo kept") && Notes.ActiveGoal(gState).Detail.Contains("(2 of 3)"), "goal 5 counts the watch and its reward");
            var watched = gState.Clone();
            watched.ElapsedMonths = Balance.PreparationMonths - 24;
            watched.Influence = 200;
            foreach (string id in new[] { "oceania", "africa", "europe" })
            {
                watched.Regions[id].Site.Progress = Balance.SiteMonths;
                watched.Regions[id].Population.Followers = 3 * Derived.SiteRequirement(watched.Regions[id]);
                watched.Regions[id].Exposure = 50;
            }
            watched.Regions["africa"].Threat = new Threat { Kind = "raid", Severity = 1, DueMonth = watched.ElapsedMonths + 5 };
            var scatter = GameEngine.PreviewAction(watched, "scatter", "africa");
            string scatterRisk = Prose.ActionRisk(watched, "scatter", "africa", scatter);
            Check(scatterRisk.Contains("watch of three altars breaks: 7 mo. lost"), $"Scatter warns that it breaks the watch: {Derived.ReadySites(watched)} ready, {scatter.Reason} {scatterRisk}");
            gState.Cthulhu().Watch = CthulhuRite.FullWatch;
            Check(Notes.ActiveGoal(gState) == null, "goals clear once the watch is complete");
            Press(goalsBox, "HIDE");
            yield return Layout();
            Check(game.Settings.HideGoals && !Kit.IsVisible(goalsBox), "HIDE persists HideGoals and hides goals card");
            // Verify SaveData backwards compatibility and HideGoals persistence.
            var legacySave = SaveData.DecodeSave("{\"version\":2,\"state\":null,\"settings\":{\"muted\":true,\"volume\":40},\"tutorialComplete\":false,\"lastResult\":null}");
            Check(legacySave != null && !legacySave.Settings.HideGoals, "legacy save defaults HideGoals to false");
            legacySave.Settings.HideGoals = true;
            var roundTripped = SaveData.DecodeSave(SaveData.EncodeSave(legacySave));
            Check(roundTripped != null && roundTripped.Settings.HideGoals, "SaveData round-trips HideGoals");
            Debug.Log("UI_CHECK: onboarding notes, tab guide, and first-run goals");

            yield return ButtonStates(screen);
            Debug.Log("UI_CHECK: button hover and press inks");
            foreach (string kind in new[] { "menu", "talents", "chronicle", "guide", "alignment", "playtest" })
            {
                screen.OpenDialog(kind);
                yield return Layout();
                Check(screen.Dialogs.IsOpen && game.ClockHeld, kind + " holds the clock");
                var focused = screen.panel.focusController.focusedElement as VisualElement;
                Check(focused != null && screen.Dialogs.Contains(focused), kind + " focuses its own control");
                screen.HandleKey(KeyCode.Escape, false);
                Check(!screen.Dialogs.IsOpen && !game.ClockHeld, kind + " releases the clock");
            }
            game.TutorialComplete = false;
            screen.OpenDialog("guide");
            yield return Layout();
            screen.HandleKey(KeyCode.Escape, false);
            Check(!screen.Dialogs.IsOpen, "Escape dismisses the first guide");
            Check(game.TutorialComplete && !game.ClockHeld, "first guide releases the clock when acknowledged");
            Debug.Log("UI_CHECK: modal keyboard and clock");
            game.StorageNotice = "Saving is unavailable.";
            screen.Refresh();
            screen.OpenDialog("menu");
            yield return Layout();
            Check(screen.Q<Label>("clock-status").text == "PAUSED" && screen.Q<Label>("save-warning").resolvedStyle.display != DisplayStyle.None && screen.Dialogs.Q<Label>("save-status").text.Contains("Not saving"), "failed save is visible on chart and menu");
            game.StorageNotice = "";
            Check(screen.Dialogs.Q<Slider>(className: "aw-slider") == null, "pause keeps settings out of the main action list");
            Press(screen.Dialogs, "Settings");
            Check(screen.Dialogs.Kind == "settings" && game.ClockHeld, "settings keeps time held");
            Press(screen.Dialogs, "Sound On");
            Check(game.Settings.Muted, "sound toggle");
            screen.Dialogs.Q<Slider>(className: "aw-slider").value = 63;
            Check(Math.Abs(game.Settings.Volume - 63) < .01, "volume setting");
            Press(screen.Dialogs, "Reduced");
            Check(game.Settings.ReducedMotion && Kit.ReducedMotion, "reduced motion setting");
            Press(screen.Dialogs, "Shown");
            Check(!game.Settings.HideGoals, "menu restores first-run goals");
            screen.HandleKey(KeyCode.Escape, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "menu" && game.ClockHeld && screen.panel.focusController.focusedElement == Find(screen.Dialogs, "Settings"), "Escape returns to the menu and restores focus");
            Press(screen.Dialogs, "How to Play");
            yield return Layout();
            Check(SheetUI.Controls(screen.Dialogs).Contains(screen.Q<Button>("guide-keys-toggle")), "guide controls are keyboard accessible");
            CloseSheet(screen.Dialogs);
            Press(screen.Dialogs, "Chronicle");
            screen.HandleKey(KeyCode.Escape, false);
            Check(screen.Dialogs.Kind == "menu" && game.ClockHeld, "help and chronicle return to pause");
            Press(screen.Dialogs, "Export data");
            Check(screen.Dialogs.Kind == "playtest" && game.ClockHeld, "switching sheets preserves the hold");
            // The screenshot session deliberately has no native save directory.
            if (!Awakening.Platform.GameStorage.IsWeb)
            {
                var export = Find(screen.Dialogs, "Export Playtest Report");
                ((Action)export.userData)();
                Check(export.text.Contains("Export failed") && game.ClockHeld, "export failures are visible without leaving pause");
            }
            screen.Dialogs.Close();
            Check(!game.ClockHeld, "one release after switching sheets");

            // Talent tree: (1) no seals open yet, (2) available seal + first-time note, (3) taking root, middle & exclusion.
            var treeState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "tree-ui"), "africa").State;
            treeState.ElapsedMonths = 12;
            treeState.Influence = 120;
            game.Settings.Hints = new List<string> { "first_cell", "threat", "omen", "awareness", "sacrifice", "unsupported", "madness", Notes.TabsHintId };
            game.State = treeState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Check(screen.Q<Label>("talents-note").text == "SEAL IN 12 MO", "ledger shows months until first talent seal");
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("0/5 SEALS TAKEN") && screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("0 AVAILABLE"), "tree header reports no available seals");
            Check(screen.Dialogs.Q<Label>("talent-next-seal").text.Contains(Format.Date(24).ToUpperInvariant()), "tree header reports next seal calendar date");
            Check(screen.Dialogs.Q<Label>("talent-reason-swelling_flock") == null && screen.Dialogs.Q<Label>("talent-state-swelling_flock").text == "SEAL IN 12 MO", "locked root gives the wait for the next seal");
            var swellingFlock = treeState.God.Tree.Talents["swelling_flock"];
            Check(screen.Dialogs.Q<Label>("talent-effect-swelling_flock").text == Notes.TalentEffect(swellingFlock) && screen.Dialogs.Q("talent-node-swelling_flock").tooltip == Prose.TalentDescription(swellingFlock), "talent card shows one plain line, full rule on hover");
            Check(screen.Dialogs.Q<Label>("talent-reason-open_worship").text == "Requires Swelling flock.", "tier 2 node explains root requirement");
            Check(screen.Dialogs.Q<Button>("take-swelling_flock") == null, "locked root has no Take button");
            var quiet = screen.Dialogs.Q<Label>("talent-effect-quiet_friends");
            Check(Displayed(quiet), "the next tier shows full terms even when a seal is pending");
            var fork = screen.Dialogs.Q("talent-node-open_worship");
            var forkTerms = fork.Q<Label>("talent-effect-open_worship");
            Check(!Displayed(forkTerms) && Copy(fork).Contains("Terms ↓"), "later tiers advertise the full terms");
            fork.Focus();
            yield return Layout();
            Check(Displayed(forkTerms), "focused seal reveals the full terms");
            Check(screen.Dialogs.Q<Label>("talent-effect-quiet_friends").text.Contains("20 Influence instead of 30")
                && screen.Dialogs.Q<Label>("talent-effect-red_altars").text.Contains("13 Dread per severity"),
                "the cards print exact prices before purchase");
            screen.Dialogs.Close();
            yield return Layout();

            // First seal opens at month 24: ledger flags available seal and first-time talents note explains tree cannot be completed.
            game.State.ElapsedMonths = 24;
            game.State.Influence = 200;
            screen.Refresh();
            yield return Layout();
            yield return Layout();
            Check(screen.Q<Button>("talents-button").text.ToUpperInvariant().Contains("INF"), "a talent price names its currency");
            Check(screen.Q<Label>("talents-note").text == "1 SEAL AVAILABLE", "ledger shows available seal notice");
            Check(screen.Query<Label>().ToList().Any(l => l.text.Contains("seals become available in this chronicle")), "first-time talents note says how many seals open in this run");
            Check(game.HintSeen("talents"), "talents note marks talents hint seen");
            screen.HandleKey(KeyCode.N, false);
            yield return Layout();
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.panel.focusController.focusedElement == screen.Dialogs.Q("talent-node-swelling_flock"),
                "Talents starts on the first card, away from Close and Take");
            screen.HandleKey(KeyCode.Return, false);
            Check(game.State.Influence == 200 && game.State.Talents.Count == 0, "Enter on a card never spends a seal");
            Check(screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("0/5 SEALS TAKEN") && screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("1 AVAILABLE"), "tree header shows one available seal");
            bool wasCompact = Kit.Compact;
            Kit.Compact = true;
            screen.OpenDialog("talents");
            yield return Layout();
            var otherBranch = screen.Dialogs.Q<Button>("talent-tab-hidden_hand");
            otherBranch.Focus();
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(screen.panel.focusController.focusedElement == screen.Dialogs.Q<Button>("talent-tab-hidden_hand")
                && screen.Dialogs.Q<Button>("take-quiet_friends") != null, "switching branches keeps focus on the tab, away from Take");
            Kit.Compact = wasCompact;
            screen.OpenDialog("talents");
            yield return Layout();
            var takeRoot = screen.Dialogs.Q<Button>("take-swelling_flock");
            Check(takeRoot != null && takeRoot.text == "Take · 40 INF", "available root shows Take button with live price");
            ((Action)takeRoot.userData)();
            yield return Layout();
            Check(game.State.Talents.Contains("swelling_flock") && screen.Dialogs.IsOpen, "taking a talent records it and refreshes tree in place");
            Check(screen.Dialogs.Q<Label>("talent-state-swelling_flock").text.Contains("TAKEN"), "taken talent displays TAKEN state");
            Check(screen.Q<Label>("talents-note").text == "SEAL IN 40 MO", "ledger updates to next seal after spending seal");
            screen.Dialogs.Close();
            yield return Layout();

            // Second seal at month 64: taking Open worship closes Martyrs with its exact reason; third seal unlocks capstone.
            game.State.ElapsedMonths = 64;
            game.State.Influence = 300;
            screen.Refresh();
            screen.OpenDialog("talents");
            yield return Layout();
            var takeMid = screen.Dialogs.Q<Button>("take-open_worship");
            int midCost = GameEngine.TalentCost(game.State);
            Check(takeMid != null && takeMid.text == $"Take · {midCost} INF", $"tier 2 middle becomes available at {midCost} Influence");
            ((Action)takeMid.userData)();
            yield return Layout();
            Check(game.State.Talents.Contains("open_worship"), "middle talent recorded");
            Check(screen.Dialogs.Q<Label>("talent-state-martyrs").text.Contains("CLOSED"), "excluded sibling displays CLOSED badge");
            Check(screen.Dialogs.Q<Label>("talent-reason-martyrs").text == "Sealed shut: the cult swore Open worship.", "excluded sibling shows exact exclusion reason");
            Check(screen.Dialogs.Q<Label>("talent-yield-swelling_flock")?.text == Prose.TalentYield(game.State, "swelling_flock"), "taken root displays TalentYieldText");
            Check(screen.Dialogs.Q<Label>("talent-yield-open_worship")?.text == Prose.TalentYield(game.State, "open_worship"), "taken tier 2 displays TalentYieldText");
            foreach (string capId in new[] { "great_procession", "world_forgets", "dreams_of_rlyeh" })
                Check(screen.Dialogs.Q("capstone-rules-" + capId) != null, capId + " capstone displays structured condition/effect/cost");
            game.State.ElapsedMonths = 104;
            screen.Dialogs.Close();
            screen.OpenDialog("talents");
            yield return Layout();
            var takeCap = screen.Dialogs.Q<Button>("take-great_procession");
            int capCost = GameEngine.TalentCost(game.State);
            Check(takeCap != null && takeCap.text == $"Take · {capCost} INF", $"capstone unlocks after root and middle with {capCost} Inf price");
            ((Action)takeCap.userData)();
            yield return Layout();
            Check(game.State.Talents.Contains("great_procession"), "Great Procession capstone recorded");
            Check(screen.Dialogs.Q<Label>("procession-status")?.text.Contains("0 / 5") == true, "Great Procession shows 0/5 public regions before going public");
            screen.Dialogs.Close();
            Debug.Log("UI_CHECK: settings and talent tree");

            // Capstones: (1) Great Procession 5/5 public -> 8-month rite, (2) world_forgets tree + ledger + confirm + spent,
            // (3) Martyrs 0 Dread yield, (4) RITE HALTED with Forecast.Rite blockers + scatter halt warning, (5) Dreams of R'lyeh.
            var procState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "proc-ui"), "africa").State;
            procState.ElapsedMonths = Balance.PreparationMonths;
            procState.Status = "alignment";
            procState.Influence = 300;
            procState.Dread = 140;
            foreach (string tid in new[] { "swelling_flock", "open_worship", "great_procession" }) { procState.Talents.Add(tid); procState.TalentYield[tid] = 0; }
            foreach (string rid in new[] { "latin_america", "middle_east", "oceania" })
            {
                Derived.Recruit(procState.Regions[rid], Derived.SiteRequirement(procState.Regions[rid]) + 60);
                procState.Regions[rid].Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(procState) };
            }
            foreach (string rid in new[] { "africa", "latin_america", "middle_east", "oceania" })
            {
                Derived.Recruit(procState.Regions[rid], 80);
                procState.Regions[rid].Public = true;
                procState.Regions[rid].Revealed = true;
            }
            game.State = procState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            screen.Dialogs.Close();
            yield return Layout();
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("procession-status")?.text.Contains("4 / 5") == true, "Great Procession shows 4/5 public regions");
            screen.Dialogs.Close();
            Derived.Recruit(game.State.Regions["south_asia"], 120);
            game.State.Regions["south_asia"].Public = true;
            game.State.Regions["south_asia"].Revealed = true;
            screen.Refresh();
            yield return Layout();
            Check(screen.Q<Label>("rite-margin-procession")?.text.Contains("5/5") == true, "rite margin strip shows 5/5 Procession readiness");
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("procession-status")?.text.Contains("CONDITION MET NOW") == true, "Great Procession flags condition met at 5 public regions");
            screen.Dialogs.Close();
            procState.Regions["oceania"].Threat = new Threat { Kind = "occult", Severity = 1, DueMonth = procState.ElapsedMonths + 3 };
            screen.OpenDialog("alignment");
            yield return Layout();
            Check(Copy(screen.Dialogs).Contains("Site ready · Lodge in 3 mo breaks support"), "alignment warns before support breaks");
            procState.Regions["oceania"].Threat = null;
            Check(screen.Dialogs.Q("alignment-procession-check") != null, "Alignment dialog shows Great Procession check");
            var beginProc = screen.Dialogs.Q<Button>("alignment-begin-rite");
            Check(beginProc != null && beginProc.text.Contains("Great Procession") && beginProc.text.Contains("8 mo"), "Alignment button reflects 8-month Great Procession");
            screen.HandleKey(KeyCode.Return, false);
            beginProc.Focus();
            screen.HandleKey(KeyCode.Space, false);
            Check(screen.Dialogs.Kind == "alignment" && game.State == procState, "opening the alignment and pausing cannot start the rite");
            Check(screen.Dialogs.Q<Button>("alignment-answer-threat")?.enabledInHierarchy == true, "the alignment leads to the threat it warns about");
            ((Action)beginProc.userData)();
            yield return Layout();
            Check(game.State.Status == "awakening" && game.State.Cthulhu().RiteMonthsRequired == Balance.ProcessionRiteMonths, "starting Procession fixes 8-month rite");
            Check(screen.Q<Label>("sites-value")?.text == "0/8", "active Procession displays Progress / 8");

            screen.ShowPendingPage();
            yield return Layout();
            Check(screen.Dialogs.Kind == "story" && game.ClockHeld, "first rite page pauses play");
            screen.HandleKey(KeyCode.Escape, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "story" && game.ClockHeld && Displayed(screen.Dialogs.Q("resume-page")),
                "Escape reveals the chart without discarding a choice or releasing time");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(!Displayed(screen.Dialogs.Q("resume-page")) && game.ClockHeld, "return restores the unanswered page");
            Choose(screen.Dialogs, "decision-feed_dream");
            Check(!game.ClockHeld && Stories.Chosen(game.State, "feed_dream"), "choice is applied once and resumes play");
            screen.Select("north_america");
            screen.Panel.LayoutSetGroup("DEEP");
            yield return Layout();
            Check(screen.Panel.LayoutActionVisible("whisper"), "Deep powers reach a distant, empty shore");
            screen.Dialogs.OpenPower("whisper", "north_america");
            yield return Layout();
            Press(screen.Dialogs, "Invoke · 20 DREAD");
            Check(game.State.Regions["north_america"].Population.Followers >= 50 && !game.ClockHeld, "the remote cell receives the dream");
            screen.Deselect();

            // The world forgets: invocable from ledger quick access and tree, confirmation shows InvokeRisk, spent afterwards.
            var forgetsState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "forgets-ui"), "africa").State;
            forgetsState.ElapsedMonths = 160;
            forgetsState.Influence = 200;
            forgetsState.Awareness = 70;
            Derived.Recruit(forgetsState.Regions["africa"], 200);
            forgetsState.Regions["africa"].Threat = new Threat { Kind = "raid", Severity = 2, DueMonth = 164 };
            foreach (string tid in new[] { "swelling_flock", "martyrs", "quiet_friends", "sleeper_cells", "world_forgets" })
            {
                forgetsState.Talents.Add(tid);
                forgetsState.TalentYield[tid] = tid == "quiet_friends" ? 60 : 0;
            }
            game.State = forgetsState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            var ledgerInvoke = screen.Q<Button>("ledger-invoke-capstone");
            Check(ledgerInvoke != null && Kit.IsVisible(ledgerInvoke.parent), "ledger shows quick-access Invoke button when world_forgets is available");
            ((Action)ledgerInvoke.userData)();
            yield return Layout();
            Check(screen.Dialogs.Q<ScrollView>().verticalScroller.highValue <= 1, "the invocation fits the full sheet");
            Check(screen.panel.focusController.focusedElement == screen.Dialogs.Q("close"), "invocation starts on Close");
            Check(screen.Dialogs.Kind == "invoke" && game.ClockHeld, "ledger Invoke opens confirmation dialog and holds clock");
            Check(screen.Dialogs.Q<Label>("invoke-risk-text")?.text.Contains(Prose.InvokeRisk(game.State, "world_forgets")) == true, "Invoke confirmation displays InvokeRisk");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(!screen.Dialogs.IsOpen && !game.State.CapstonesUsed.Contains("world_forgets"), "initial Enter leaves world_forgets unspent");
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("talent-yield-martyrs")?.text == "0 Dread reaped so far", "Martyrs displays 0 Dread so far yield");
            Check(screen.Dialogs.Q<Label>("talent-yield-quiet_friends")?.text == "60 Influence spared so far", "Quiet friends displays non-zero yield");
            var treeInvoke = screen.Dialogs.Q<Button>("invoke-world_forgets");
            Check(treeInvoke != null && treeInvoke.enabledSelf, "tree shows enabled Invoke button for world_forgets");
            ((Action)treeInvoke.userData)();
            yield return Layout();
            Check(screen.Dialogs.Kind == "invoke" && screen.panel.focusController.focusedElement == screen.Dialogs.Q("close"),
                "tree Invoke opens on Close");
            var confirmInvoke = screen.Dialogs.Q<Button>("confirm-invoke");
            Check(confirmInvoke != null && confirmInvoke.enabledSelf, "confirmation dialog has enabled Invoke stamp");
            ((Action)confirmInvoke.userData)();
            yield return Layout();
            Check(game.State.CapstonesUsed.Contains("world_forgets") && Math.Abs(game.State.Awareness - 45) < 0.01 && game.State.Regions["africa"].Threat == null && game.State.Regions["africa"].Scattered, "confirming world_forgets drops awareness, dissolves threats, scatters cells");
            Check(!Kit.IsVisible(screen.Q("capstone-quick")), "ledger quick-access hides once world_forgets is spent");
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("talent-state-world_forgets")?.text.Contains("SPENT") == true, "world_forgets displays SPENT state in tree");
            Check(screen.Dialogs.Q("talent-spent-world_forgets") != null && screen.Dialogs.Q("invoke-world_forgets") == null, "spent world_forgets removes Invoke button");
            Check(screen.Dialogs.Q<Label>("talent-yield-world_forgets")?.text == "Invoked: −25 awareness erased", "spent world_forgets displays invoked yield");
            screen.Dialogs.Close();
            Debug.Log("UI_CHECK: capstones, yields, Procession, and world_forgets");

            // Rite halted band (Forecast.Rite blockers) and prominent scatter/sacrifice halt warnings + Dreams of R'lyeh.
            var riteState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "rite-dreams-ui"), "africa").State;
            riteState.ElapsedMonths = Balance.PreparationMonths;
            riteState.Status = "alignment";
            riteState.Influence = 260;
            riteState.Dread = 160;
            riteState.Awareness = 40;
            Derived.Recruit(riteState.Regions["africa"], 300);
            foreach (string rid in new[] { "latin_america", "middle_east", "oceania" })
            {
                Derived.Recruit(riteState.Regions[rid], Derived.SiteRequirement(riteState.Regions[rid]) + 60);
                riteState.Regions[rid].Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(riteState) };
            }
            foreach (string tid in new[] { "red_altars", "scapegoats", "dreams_of_rlyeh" }) { riteState.Talents.Add(tid); riteState.TalentYield[tid] = 0; }
            riteState = CthulhuRite.StartAwakening(riteState).State;
            riteState.Cthulhu().FinalProgress = 2;
            riteState.Regions["oceania"].Exposure = 5;
            riteState.Regions["oceania"].Threat = new Threat { Kind = "occult", Severity = 1, DueMonth = riteState.ElapsedMonths + 3 };
            game.State = riteState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Check(screen.Q("threat-card-oceania") != null, "dispatch row includes the threatened rite site");
            screen.OpenDispatch("oceania", false);
            yield return Layout();
            var impact = Threats.Consequences(riteState, riteState.Regions["oceania"]);
            var losses = screen.Panel.Q<Label>("threat-losses").text;
            Check(screen.Panel.Q<Label>("threat-impact").text.Contains("Site cannot support the rite") &&
                losses.Contains($"Site prep −{impact.PreparationLost} mo") &&
                losses.Contains($"Exposure +{Js.Num(Math.Round(impact.ExposureAdded, 2))}") &&
                losses.Contains($"−{Js.Fixed(impact.IncomeLost, 2)} Influence/mo"), "separate site risk from resource losses");
            var increase = screen.Panel.Q("answer-scatter").Query<Label>().ToList().Single(l => l.text.Contains("Exposure 5 → 40"));
            Check(increase.parent.Q<Label>().text == "LOSS", "Scatter classifies rising exposure as a loss");
            Check(Displayed(screen.Panel.Q("response-rite-halt-scatter")), "Threat displays the rite-halting scatter warning");
            var answers = screen.Panel.Query<ChoiceRow>().ToList();
            var viewport = screen.Panel.Q<ScrollView>().contentViewport.worldBound;
            Check(answers.Count == 5 && answers.All(row => row.worldBound.yMin >= viewport.yMin - 1 && row.worldBound.yMax <= viewport.yMax + 1),
                $"all five threat answers fit together at 1600×900 in {viewport}: " +
                string.Join(" / ", answers.Select(row => $"{row.name} {row.worldBound}")));
            screen.Panel.OpenSection("region");
            screen.Panel.LayoutExplain("scatter");
            yield return Layout();
            var scatterWarn = screen.Panel.Q("detail-rite-halt-warning");
            Check(scatterWarn != null && scatterWarn.Query<Label>().ToList().Any(l => l.text.Contains("The final rite halts while this altar hides")), "scatter detail displays prominent rite-halt callout");

            // Dreams of R'lyeh: sacrifice in Africa advances rite +1 mo; sacrifice in thin Oceania halts rite and does not advance.
            screen.Select("africa");
            yield return Layout();
            screen.Panel.LayoutSetGroup("RITES");
            yield return Layout();
            var sacRow = screen.Panel.Q<Button>("sacrifice");
            Check(sacRow != null && sacRow.ClassListContains("aw-dream-ready") && sacRow.Query<Label>().ToList().Any(l => l.text == "+1 RITE MO"), "Dreams of R'lyeh highlights sacrifice row with +1 RITE MO");
            screen.Panel.LayoutExplain("sacrifice");
            yield return Layout();
            var dreamBanner = screen.Panel.Q("detail-dreams-banner");
            Check(dreamBanner != null && dreamBanner.Query<Label>().ToList().Any(l => l.text.Contains("ADVANCES RITE +1\u00a0MO")), "sacrifice detail shows Dreams of R'lyeh advance banner");
            game.Act("sacrifice", "africa");
            yield return Layout();
            Check(game.State.Cthulhu().FinalProgress == 3 && Math.Abs(game.State.Awareness - 42) < 0.01, "Dreams sacrifice advances rite progress and adds +2 awareness");
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("talent-yield-dreams_of_rlyeh")?.text == "+10 Madness bled · 1 rite months dreamed forward", "Dreams of R'lyeh yield updates after advancing sacrifice: " + screen.Dialogs.Q<Label>("talent-yield-dreams_of_rlyeh")?.text);
            screen.Dialogs.Close();

            // Dreams of R'lyeh at 30+ Madness advances the rite by 2 months.
            game.State.Regions["africa"].Madness = 40;
            game.State.Regions["africa"].Cooldowns.Remove("sacrifice");
            screen.Refresh();
            yield return Layout();
            sacRow = screen.Panel.Q<Button>("sacrifice");
            Check(sacRow != null && sacRow.Query<Label>().ToList().Any(l => l.text == "+2 RITE MO"), "Dreams of R'lyeh shows +2 RITE MO when Madness >= 30");
            screen.Panel.LayoutExplain("sacrifice");
            yield return Layout();
            Check(screen.Panel.Q("detail-dreams-banner")?.Query<Label>().ToList().Any(l => l.text.Contains("ADVANCES RITE +2\u00a0MO")) == true, "sacrifice detail shows +2 MO Dreams advance at 30+ Madness");

            // Thin site sacrifice: does not advance dream and highlights rite-halt warning.
            var thinOc = game.State.Regions["oceania"];
            Derived.LoseFollowers(thinOc, thinOc.Population.Followers - (Derived.SiteRequirement(thinOc) + 10));
            screen.Select("oceania");
            yield return Layout();
            screen.Panel.LayoutSetGroup("RITES");
            yield return Layout();
            screen.Panel.LayoutExplain("sacrifice");
            yield return Layout();
            Check(screen.Panel.Q("detail-dreams-banner")?.Query<Label>().ToList().Any(l => l.text.Contains("DOES NOT ADVANCE")) == true, "thin-site sacrifice detail reports Dreams does not advance");
            Check(screen.Panel.Q("detail-rite-halt-warning")?.Query<Label>().ToList().Any(l => l.text.Contains("The final rite halts until this altar again holds")) == true, "thin-site sacrifice detail shows prominent rite-halt warning");
            screen.Deselect();

            // The first halt of a run stops the clock; later ones only warn.
            game.HaltPaused = false;
            game.State.Speed = 1;
            game.State.Regions["oceania"].Site.Dormant = true;
            screen.Refresh();
            yield return Layout();
            Check(game.State.Speed == 0 && game.HaltPaused, "the first rite halt pauses the clock");
            game.State.Regions["oceania"].Site.Dormant = false;
            screen.Refresh();
            game.State.Speed = 1;

            // Halt the rite with scattered, unsupported, dormant, and destroyed blockers.
            game.State.Regions["latin_america"].Scattered = true;
            game.State.Regions["latin_america"].ScatteredUntil = game.State.ElapsedMonths + 5;
            Derived.LoseFollowers(game.State.Regions["middle_east"], game.State.Regions["middle_east"].Population.Followers - (Derived.SiteRequirement(game.State.Regions["middle_east"]) - 10));
            game.State.Regions["oceania"].Site.Dormant = true;
            screen.Refresh();
            yield return Layout();
            Check(game.State.Speed == 1, "a later rite halt leaves the clock running");
            game.State.Speed = 0;
            string haltedText = string.Join(" ", screen.LayoutBanner.Query<Label>().ToList().Where(Displayed).Select(l => l.text));
            Check(haltedText.Contains("South America: dispersed") && haltedText.Contains("West Asia: lacks faithful") &&
                haltedText.Contains("Oceania: dormant"), "rite names all blocking regions and reasons: " + haltedText);
            Check(screen.Q<Label>("sites-value")?.text == "3/12" && haltedText.Contains("9 supported months needed") &&
                haltedText.Contains($"{Balance.Deadline - game.State.ElapsedMonths} months left") && !haltedText.Contains("to spare"),
                "halted rite separates supported months needed from the calendar: " + haltedText);
            var more = Find(screen.LayoutBanner, "Forecast");
            more.Focus();
            yield return Layout();
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(more.text == "Hide forecast" && Displayed(screen.Q("rite-forecast-text")), "Enter opens Forecast");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(more.text == "Forecast" && !Displayed(screen.Q("rite-forecast-text")), "Enter closes Forecast");
            Debug.Log("UI_CHECK: rite halted, scatter/sacrifice halt warnings, and Dreams of R'lyeh");

            // Mysticism in active file, Bury the record, and Restore the site (highlight only when recoverable).
            var actionState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "bury-restore-ui"), "africa").State;
            actionState.ElapsedMonths = 90;
            actionState.Influence = 300;
            actionState.Awareness = 42;
            Derived.Recruit(actionState.Regions["africa"], 340);
            Derived.Recruit(actionState.Regions["europe"], 100);
            Derived.Recruit(actionState.Regions["north_america"], 100);
            actionState.Regions["africa"].Site = new Site { Invested = true, Progress = 14, Recoverable = 0 };
            game.State = actionState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            screen.Select("africa");
            yield return Layout();
            Check(!Kit.IsVisible(screen.Panel.Q("mysticism-panel")), "Mysticism stays out of the CULT tab");
            screen.Panel.LayoutSetGroup("RITES");
            yield return Layout();
            Check(screen.Panel.Q<Label>("mysticism-note")?.text == Notes.MysticismShort("africa") && screen.Panel.Q<Label>("mysticism-note").tooltip == Prose.MysticismNote("africa"), "RITES tab shows the short Mysticism line for Africa, full note on hover");
            screen.Select("europe");
            yield return Layout();
            Check(screen.Panel.Q<Label>("mysticism-note")?.text == Notes.MysticismShort("europe"), "RITES tab shows the short Mysticism line for Europe");
            screen.Panel.LayoutSetGroup("CULT");
            screen.Select("north_america");
            screen.Panel.LayoutExplain("bury");
            yield return Layout();
            Check(screen.Panel.Query<Label>().ToList().Any(l => l.text == "−7 AWARENESS"), "Bury detail includes the North America affinity");
            screen.Select("africa");
            yield return Layout();
            var buryRow = screen.Panel.Q<Button>("bury");
            Check(buryRow != null && buryRow.Query<Label>().ToList().Any(l => l.text == "50 INF") && buryRow.Query<Label>().ToList().Any(l => l.text == "−5 AWARENESS"), "CULT tab shows Bury the record with price and awareness effect");
            screen.Panel.LayoutExplain("bury");
            yield return Layout();
            var buryTexts = screen.Panel.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(buryTexts.Any(t => t.Contains("−5 AWARENESS")) && buryTexts.Any(t => t.Contains($"next buried dossier costs {Balance.BuryBaseCost + GameEngine.BuryStep(actionState)} Influence")), "Bury detail shows effect and rising cost risk from PreviewAction");
            game.Act("bury", "africa");
            yield return Layout();
            Check(game.State.BuryUses == 1 && Math.Abs(game.State.Awareness - 37) < 0.01, "performing Bury lowers awareness and increments BuryUses");

            screen.Panel.LayoutSetGroup("RITES");
            yield return Layout();
            var restoreRow = screen.Panel.Q<Button>("restore");
            Check(restoreRow != null && !restoreRow.ClassListContains("aw-restore-ready") && restoreRow.Query<Label>().ToList().Any(l => l.text == "NO LOST PREP"), "Restore row is muted when no recoverable months exist");
            Check(screen.Panel.Q<Button>("site-restore-stamp") == null, "site card omits restore stamp when Recoverable is 0");
            game.State.Regions["africa"].Site.Recoverable = 6;
            screen.Refresh();
            yield return Layout();
            restoreRow = screen.Panel.Q<Button>("restore");
            Check(restoreRow.ClassListContains("aw-restore-ready") && restoreRow.Query<Label>().ToList().Any(l => l.text == "90 INF") && restoreRow.Query<Label>().ToList().Any(l => l.text == "+3 MO RESTORED"), "Restore row highlights with cost and months when Recoverable > 0");
            Check(screen.Panel.Q<Button>("site-restore-stamp") is Button stamp && stamp.focusable && stamp.userData is Action,
                "site card offers a keyboard restore stamp when Recoverable > 0");
            screen.HandleKey(KeyCode.UpArrow, false);
            yield return Layout();
            Check(screen.panel.focusController.focusedElement == screen.Panel.Q<Button>("site-restore-stamp"),
                "Up reaches the last available card stamp");
            screen.HandleKey(KeyCode.DownArrow, false);
            screen.Panel.LayoutExplain("restore");
            yield return Layout();
            var restoreTexts = screen.Panel.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(restoreTexts.Any(t => t.Contains("+3 MO RESTORED")) && restoreTexts.Any(t => t.Contains("+10 Exposure.")), "Restore detail shows effect and risk from PreviewAction");
            game.Act("restore", "africa");
            yield return Layout();
            Check(game.State.Regions["africa"].Site.Progress == 17 && game.State.Regions["africa"].Site.Recoverable == 0 && !screen.Panel.Q<Button>("restore").ClassListContains("aw-restore-ready"), "performing Restore recovers months and clears highlight");
            screen.Deselect();
            Debug.Log("UI_CHECK: mysticism, bury, and restore");

            // Cornered threat: Threats.Options reasons + Threats.Cornered mark in both clipping and case file.
            var corneredState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "cornered-ui"), "africa").State;
            corneredState.ElapsedMonths = 80;
            corneredState.Influence = 200;
            corneredState.Dread = 18;
            corneredState.Regions["africa"].Exposure = 7;
            Derived.Recruit(corneredState.Regions["africa"], 300);
            corneredState.Regions["africa"].Cooldowns["counter"] = 89;
            corneredState.Regions["africa"].Threat = new Threat { Kind = "occult", Severity = 2, DueMonth = 85 };
            Check(Threats.Cornered(corneredState, "africa"), "staged threat is cornered");
            game.State = corneredState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            var clipping = screen.Q("threat-card-africa");
            Check(clipping != null && clipping.Q("threat-cornered-africa") != null, "threat clipping shows CORNERED mark");
            // A refresh that changes nothing on the clipping keeps the same cards on screen (no blink).
            screen.Refresh();
            Check(ReferenceEquals(screen.Q("threat-card-africa"), clipping), "unchanged refresh keeps the threat clipping");
            string initialLoss = clipping.tooltip;
            Derived.Recruit(corneredState.Regions["africa"], 100);
            corneredState.Influence = 20;
            screen.Refresh();
            var updated = screen.Q("threat-card-africa");
            Check(updated.tooltip != initialLoss && updated.tooltip.Contains(Prose.ThreatDescribe(corneredState, corneredState.Regions["africa"])),
                "same deadline reflects changed losses after recruitment");
            for (int i = 0; i < 32 && screen.panel.focusController.focusedElement != clipping; i++)
            {
                screen.HandleKey(KeyCode.Tab, false);
                yield return Layout();
            }
            Check(screen.panel.focusController.focusedElement == clipping, "Tab reaches the live dispatch");
            corneredState.ElapsedMonths++;
            screen.Refresh();
            yield return Layout();
            Check(screen.panel.focusController.focusedElement == screen.Q("threat-card-africa") &&
                screen.Q("threat-card-africa").Query<Label>().ToList().Any(l => l.text == "4 mo"),
                "monthly dispatch update retains focus and shows the new deadline");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(game.ClockHeld && screen.Panel.Section == "threat", "Enter opens the updated dispatch and holds time");
            Check(screen.Panel.Q("panel-threat-cornered") != null, "case file threat card shows CORNERED mark");
            Check(Copy(screen.Panel.Q("answer-scatter")).Contains("Exposure 7 → 0"), "scatter shows the actual change when little evidence remains");
            var fileThreatTexts = screen.Panel.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(fileThreatTexts.Any(t => t.Contains("Obstruct · 60 INF · IN 8 MO · 40 INF SHORT")) &&
                fileThreatTexts.Any(t => t.Contains("Silence · 40 DREAD · 22 DREAD SHORT")), "locked answers keep price, cooldown and shortfall");
            Check(screen.Panel.Q<ChoiceRow>().name == "answer-scatter" && screen.Panel.Q<ScrollView>().verticalScroller.highValue <= 1,
                "available answer comes first and every response fits the desktop file");
            screen.Deselect();
            // Spending Influence elsewhere leaves two legal Deep answers in South Asia.
            var waking = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "diversion-ui"), "africa").State;
            waking.ElapsedMonths = Balance.PreparationMonths;
            waking.Status = "alignment";
            waking.Influence = 60;
            waking.Dread = 35;
            foreach (string id in new[] { "africa", "latin_america", "oceania" })
            {
                var r = waking.Regions[id];
                Derived.Recruit(r, Derived.SiteRequirement(r) + 60);
                r.Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(waking) };
            }
            Derived.Recruit(waking.Regions["south_asia"], 200);
            waking.Regions["africa"].Threat = new Threat { Kind = "investigation", Severity = 1, DueMonth = waking.ElapsedMonths + 4 };
            waking.Regions["south_asia"].Threat = new Threat { Kind = "raid", Severity = 2, DueMonth = waking.ElapsedMonths + 5 };
            waking.InspectorRegion = "latin_america";
            waking.InspectorDue = waking.ElapsedMonths + 10;
            double beforeInfluence = waking.Influence, beforeDread = waking.Dread;
            int obstruct = GameEngine.CounterCost(waking, waking.Regions["africa"]);
            game.State = waking;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            screen.Dialogs.Close();
            yield return Layout();
            Check(Prose.ForecastText("Funded sites need up to 1 more preparation months. ").Contains("1 more month."), "singular preparation forecast");
            waking.Regions["latin_america"].Threat = new Threat { Kind = "raid", Severity = 2, DueMonth = waking.ElapsedMonths + 7 };
            screen.HandleKey(KeyCode.G, false);
            yield return Layout();
            Check(game.ClockHeld && screen.Dialogs.Kind == "regions" &&
                GameData.RegionIds.All(id => screen.Dialogs.Q<Button>("region-entry-" + id) != null), "G lists every region while time is held");
            string regionalWarnings = Copy(screen.Dialogs.Q<Button>("region-entry-latin_america"));
            Check(regionalWarnings.Contains("VALE · 10 MO") && regionalWarnings.Contains("RAID · 7 MO"), "both deadlines in one region");
            var diversion = GameEngine.PreviewAction(waking, "prophecy", "latin_america");
            Check(diversion.Ok && Prose.ActionRisk(waking, "prophecy", "latin_america", diversion).Contains("RAID in 7 mo, Vale in 10 mo"),
                "false prophecy shows both deadlines before the diversion");
            screen.HandleKey(KeyCode.Escape, false);
            screen.Select("latin_america");
            screen.Panel.LayoutSetGroup("DEEP");
            screen.Panel.LayoutExplain("prophecy");
            Check(Copy(screen.Panel).Contains("RAID in 7 mo, Vale in 10 mo"), "case file shows both diversion deadlines");
            waking.ElapsedMonths++;
            screen.Panel.Refresh();
            Check(Copy(screen.Panel).Contains("RAID in 6 mo, Vale in 9 mo"), "open diversion updates both deadlines");
            waking.ElapsedMonths--;
            waking.Regions["latin_america"].Threat = null;
            screen.Deselect();
            screen.OpenDialog("menu");
            Press(screen.Dialogs, "Regions");
            yield return Layout();
            screen.HandleKey(KeyCode.Escape, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "menu" && game.ClockHeld && screen.panel.focusController.focusedElement == Find(screen.Dialogs, "Regions"), "region directory returns to pause");
            Press(screen.Dialogs, "Regions");
            ((Action)screen.Dialogs.Q<Button>("region-entry-africa").userData)();
            yield return Layout();
            Check(screen.Selected == "africa" && !game.ClockHeld && game.State.Influence == beforeInfluence && game.State.Dread == beforeDread,
                "directory inspects a region without giving orders");
            screen.Deselect();
            screen.HandleKey(KeyCode.F, false);
            Check(screen.Dialogs.Kind == "alignment", "F reopens the final rite");
            screen.HandleKey(KeyCode.Escape, false);
            screen.HandleKey(KeyCode.A, false);
            Check(screen.Dialogs.Kind == "deadlines", "A lists dispatches");
            yield return Layout();
            Check(screen.Dialogs.Q<Button>("dispatch-africa")?.text.Contains(Format.DateShort(waking.ElapsedMonths + 4)) == true,
                "dispatch index shows the due date");
            Check(screen.Dialogs.Q<Button>("dispatch-vale") != null, "Vale remains a separate dispatch");
            Check(Copy(screen.Dialogs).Contains("12 Exposure") && Copy(screen.Dialogs).Contains("3 months of site preparation") &&
                Copy(screen.Dialogs).Contains("trigger a local threat"),
                "Vale dispatch explains the risk to exposure and preparation");
            game.State.Speed = 0;
            ((Action)screen.Dialogs.Q<Button>("dispatch-vale").userData)();
            Check(game.ClockHeld && screen.Panel.Section == "vale", "Vale inherits the Dispatches hold");
            screen.Deselect();
            Check(!game.ClockHeld && game.State.Speed == 0, "closing a dispatch preserves manual pause");
            game.State.Speed = 1;
            screen.HandleKey(KeyCode.A, false);
            ((Action)screen.Dialogs.Q<Button>("dispatch-africa").userData)();
            Check(game.ClockHeld && game.State.Speed == 1 && screen.Q<Label>("clock-status").text == "PAUSED",
                "the comparison holds time without overwriting the chosen speed");
            yield return Layout();
            Check(screen.Q<RiteTimeline>("rite-timeline").Ready, "timeline knows all three sites are ready");
            Check(screen.Q<Label>("rite-margin-line").text.Contains("65 more Dread"), "the calendar cannot start a rite without enough Dread");
            screen.OpenDialog("menu");
            Press(screen.Dialogs, "Settings");
            game.SetUiScale(1.3f);
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Check(screen.Dialogs.Kind == "settings" && screen.Selected == "africa" && screen.Panel.Section == "threat", "resizing preserves an open threat and settings");
            game.SetUiScale(1f);
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            screen.HandleKey(KeyCode.Escape, false);
            Check(screen.Dialogs.Kind == "menu" && game.ClockHeld, "resizing retains parent menu");
            screen.HandleKey(KeyCode.Escape, false);
            yield return Layout();
            screen.HandleKey(KeyCode.DownArrow, false);
            Check(game.ClockHeld, "rebuilding the file keeps time held across settings");
            Check(screen.Panel.Section == "threat" && screen.Panel.Q<Button>("answer-counter").ClassListContains("aw-marked"), "Down selects Obstruct without leaving the threat");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(!game.ClockHeld && game.State.Speed == 1, "answering releases only the dispatch hold");
            game.State.Speed = 0;
            Check(game.State.Regions["africa"].Threat == null && game.State.Influence == beforeInfluence - obstruct, $"Obstruct spends Influence in the open file ({beforeInfluence} → {game.State.Influence})");
            Check(Threats.Cornered(game.State, "south_asia") && !Notes.Cornered(game.State, "south_asia"), "basic responses exhausted but Deep can still answer");
            var raid = screen.Q<Button>("threat-card-south_asia");
            Check(raid != null && raid.Q("threat-cornered-south_asia") == null, "raid dispatch does not falsely claim CORNERED");
            ((Action)raid.userData)();
            yield return Layout();
            Check(screen.Panel.Q("panel-threat-cornered") == null && screen.Panel.Q<Button>("answer-devour").enabledSelf &&
                screen.Panel.Q<Button>("answer-prophecy").enabledSelf, "both legal powers appear in the threatened case file");
            string devour = Copy(screen.Panel.Q("answer-devour"));
            Check(devour.Contains("raid") && devour.Contains("40\u00a0FAITHFUL") && !devour.Contains("Lose 40") && !devour.Contains("RISK"), "Devour charges faithful once");
            int due = game.State.Regions["south_asia"].Threat.DueMonth;
            yield return ClickResponse(screen, "prophecy");
            Check(screen.Dialogs.Kind == "power" && screen.Dialogs.Query<Label>().ToList().Any(l => l.text.Contains("raid to Oceania (ready site)")),
                "confirmation warns about the ready altar");
            CloseSheet(screen.Dialogs);
            yield return Layout();
            Check(game.State.Dread == beforeDread && game.State.Regions["south_asia"].Threat != null, "withdraw leaves the raid and resources intact");
            yield return ClickResponse(screen, "prophecy");
            Press(screen.Dialogs, "Invoke · 30 DREAD");
            yield return Layout();
            Check(game.State.Dread == beforeDread - 30 && game.State.Regions["south_asia"].Threat == null &&
                game.State.Regions["oceania"].Threat?.DueMonth == due && Displayed(screen.Q("threat-card-oceania")) &&
                screen.Q("threat-card-south_asia") == null, "prophecy pays once, moves the deadline, and refreshes the dispatches");
            ((Action)screen.Q<Button>("vale-dispatch").userData)();
            yield return Layout();
            Check(screen.Selected == game.State.InspectorRegion && screen.Panel.Q("answer-corrupt") != null, "Vale opens his own response page");
            // A tap on a basic answer must reveal the price and require confirmation.
            bool wasTouch = Kit.Touch;
            Kit.Touch = true;
            game.State = waking;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            screen.Dialogs.Close();
            yield return Layout();
            var mapTest = waking.Clone();
            mapTest.Regions["africa"].Opportunity = new Opportunity { Kind = "eclipse", ExpiresMonth = waking.ElapsedMonths + 5 };
            game.State = mapTest;
            screen.Refresh();
            yield return Layout();
            yield return MapInput(screen);
            game.State = waking;
            screen.Refresh();
            screen.OpenDispatch("africa", false);
            screen.Panel.style.height = 260;
            screen.Panel.style.bottom = StyleKeyword.Auto;
            yield return Layout();
            yield return Layout();
            var reportScroll = screen.Panel.Q<ScrollView>();
            foreach (string id in Notes.Responses)
                Check(Copy(screen.Panel.Q("answer-" + id)).Contains(Prose.ReturnTime(game.State, id)),
                    id + " names its local return separately from the duration");
            Check(Displayed(screen.Panel.Q("response-jump")), "short report offers a jump to responses");
            var clipped = screen.Panel.Q<Button>("answer-counter");
            float nearBottom = reportScroll.contentViewport.worldBound.yMax - 12;
            reportScroll.verticalScroller.value += clipped.worldBound.yMin - nearBottom;
            yield return Layout();
            var touchPoint = new Vector2(clipped.worldBound.center.x, clipped.worldBound.yMin + 6);
            Check(reportScroll.contentViewport.worldBound.Contains(touchPoint) && clipped.worldBound.yMax > reportScroll.contentViewport.worldBound.yMax, "response header alone is visible");
            Send(screen, EventType.MouseDown, touchPoint);
            Send(screen, EventType.MouseUp, touchPoint);
            yield return Layout();
            Check(screen.Panel.Section == "threat" && clipped.ClassListContains("aw-marked") && game.State.Influence == beforeInfluence,
                "touching an incomplete response reveals its terms without leaving the report");
            reportScroll.scrollOffset = Vector2.zero;
            yield return Layout();
            Press(screen.Panel, "View responses");
            yield return Layout();
            Check(reportScroll.scrollOffset.y > 0 && reportScroll.contentViewport.worldBound.Contains(screen.Panel.Q<Button>("answer-counter").worldBound.center)
                && game.State.Influence == beforeInfluence, "jump shows the first response without spending");
            var consequence = screen.Panel.Q<Label>("threat-impact");
            Check(Displayed(consequence) && consequence.worldBound.yMax <= reportScroll.contentViewport.worldBound.yMin + 1,
                "jump keeps the principal loss visible above the responses");
            Press(screen.Panel, "Back to report");
            yield return Layout();
            Check(reportScroll.scrollOffset.y < 1 && game.State.Regions["africa"].Threat != null, "jump returns to report without acting");
            screen.Panel.style.height = StyleKeyword.Null;
            screen.Panel.style.bottom = screen.Bottom;
            yield return Layout();
            yield return ClickResponse(screen, "counter");
            Check(game.State.Influence == beforeInfluence && game.State.Regions["africa"].Threat != null &&
                screen.Panel.Query<Button>().ToList().Any(b => Displayed(b) && b.text != null && b.text.StartsWith($"Perform · {obstruct} INF")),
                "touch opens the action detail before spending");
            Kit.Touch = wasTouch;
            Debug.Log("UI_CHECK: cornered threat, dispatch actions, diversion, and touch confirmation");

            CheckOrderTerms();
            yield return CheckInquiry(game);
            // Madness UI (ledger Dread/mo, region panel MadnessText + quickened site + action previews), threat grace, and Easy 20-month sites.
            var madState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("easy", "madness-ui"), "africa").State;
            madState.ElapsedMonths = 96;
            madState.Influence = 220;
            madState.Dread = 80;
            Derived.Recruit(madState.Regions["africa"], 340);
            madState.Regions["africa"].Madness = 60;
            madState.Regions["africa"].Site = new Site { Invested = true, Progress = 12 };
            madState.Regions["africa"].ThreatGraceUntil = madState.ElapsedMonths + Balance.ThreatGraceMonths;
            Derived.Recruit(madState.Regions["europe"], 140);
            madState.Regions["europe"].Madness = 20;
            game.State = madState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Check(screen.Q<Label>("dread-madness-rate")?.text == "+4 / MONTH", "ledger shows total Madness Dread per month: " + screen.Q<Label>("dread-madness-rate")?.text);
            screen.Select("africa");
            yield return Layout();
            Check(screen.Panel.Q<Label>("stat-madness-value")?.text == "60%", "region panel shows Madness percentage");
            Check(!Prose.MadnessText(game.State, "europe").Contains("draws occultists"), "low Madness does not claim occultists");
            string expectedMadText = Prose.MadnessText(game.State, "africa");
            Check(screen.Panel.Q<Label>("madness-text")?.text.Contains(expectedMadText) == true, "region panel shows MadnessText: " + screen.Panel.Q<Label>("madness-text")?.text);
            Check(screen.Panel.Q<Label>("region-threat-grace")?.text == $"Hushed for {Format.Months(Balance.ThreatGraceMonths)}", "region panel shows threat grace when ThreatGraceLeft > 0");
            Check(screen.Panel.Q<Label>("site-progress-label")?.text == "12 / 20 MO", "Easy site card uses 20 site months: " + screen.Panel.Q<Label>("site-progress-label")?.text);
            Check(screen.Panel.Q<Label>("site-madness-quickened") != null, "preparing site with Madness displays quickened note");
            screen.Panel.LayoutSetGroup("RITES");
            yield return Layout();
            Check(Displayed(screen.Panel.Q<Button>("manifest").Q("order-effect")), "manifest shows its effect before a click");
            var manifest = screen.Panel.Q<Button>("manifest");
            var beforePreview = game.State;
            Send(screen, EventType.MouseMove, manifest.worldBound.center);
            screen.HandleKey(KeyCode.Return, false);
            Check(game.State == beforePreview && !screen.Dialogs.IsOpen, "hover alone cannot authorize an order");
            Send(screen, EventType.MouseMove, screen.Map.worldBound.center);
            screen.Panel.LayoutExplain("manifest");
            yield return Layout();
            string manifestLoss = screen.Panel.Q<Label>("order-loss").text;
            Check(manifestLoss.Contains("+20 Madness") && manifestLoss.Contains("+15 Exposure")
                && !manifestLoss.Contains("+6 world awareness") && Copy(manifest).Contains("+6 AWARENESS"),
                "manifest shows Exposure and Madness, with the immediate Awareness toll only on the order");
            screen.HandleKey(KeyCode.UpArrow, false);
            yield return Layout();
            var selected = screen.Panel.Q<Button>("sacrifice");
            var details = screen.Panel.Q("order-detail");
            Check(selected.parent[selected.parent.IndexOf(selected) + 1] == details && selected.ClassListContains("aw-marked"),
                "keyboard selection pairs the order and its terms");
            Send(screen, EventType.MouseMove, manifest.worldBound.center);
            Check(screen.Panel.Q<ScrollView>().contentViewport.worldBound.Contains(manifest.worldBound.center)
                && selected.ClassListContains("aw-marked") && details.Q("sacrifice-changes") != null && !Copy(details).Contains(manifestLoss),
                "moving over Manifest leaves the keyboard choice and its consequences together");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "power" && screen.Dialogs.Q("sacrifice-changes") != null && game.State == beforePreview,
                "Enter with the pointer over Manifest opens the displayed sacrifice without spending");
            CloseSheet(screen.Dialogs);
            Send(screen, EventType.MouseMove, screen.Map.worldBound.center);
            yield return Layout();
            var fileScroll = screen.Panel.Q<ScrollView>();
            screen.HandleKey(KeyCode.PageUp, false);
            float fileTop = fileScroll.scrollOffset.y;
            screen.HandleKey(KeyCode.PageDown, false);
            Check(fileScroll.scrollOffset.y > fileTop && selected.ClassListContains("aw-marked"), "paging leaves the selected order intact");
            var changes = details.Q("sacrifice-changes");
            Check(changes != null && changes.Query<Label>().ToList().Count(l => l.text == "→") == 4 &&
                Copy(changes).Contains(Js.Fixed(game.State.Regions["africa"].Madness + GameEngine.SacrificeMadness(game.State), 1)),
                "sacrifice compares four values and shows local Madness after the offering");
            Check(!Copy(details).Contains("STOP"), "a chart with no unsupported altar needs no STOP legend");
            Check(screen.Map.ComparingSacrifice && screen.Map.Q<Label>("map-count-europe").text.Contains("100/325"), "chart previews the same sacrifice in Europe");
            screen.HandleKey(KeyCode.G, false);
            yield return Layout();
            var europeOffer = screen.Dialogs.Q<Button>("region-entry-europe");
            Check(europeOffer.Query<Label>().ToList().Any(l => l.text.Contains("100/325")), "G compares support in text");
            ((Action)europeOffer.userData)();
            yield return Layout();
            Send(screen, EventType.MouseMove, screen.Panel.Q<Button>("manifest").worldBound.center);
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "power" && screen.panel.focusController.focusedElement == screen.Dialogs.Q("close")
                && game.State.Regions["europe"].Population.Followers == 140, "inspection and Enter leave the faithful alive until confirmation");
            CloseSheet(screen.Dialogs);
            screen.Panel.LayoutSetGroup("CULT");
            yield return Layout();
            Check(!screen.Map.ComparingSacrifice && screen.Map.Q<Label>("map-count-europe").text == "140", "leaving Rites restores counts");
            screen.Select("africa");
            yield return Layout();
            game.State.Regions["africa"].Site.Progress = 20;
            game.State.Regions["africa"].ThreatGraceUntil = 0;
            screen.Refresh();
            yield return Layout();
            Check(!Kit.IsVisible(screen.Panel.Q("region-threat-grace")), "threat grace hides when ThreatGraceLeft == 0");
            Check(screen.Panel.Query<Label>().ToList().Any(l => l.text == "The site is ready."), "Easy site at 20 months reads as ready");
            screen.OpenDialog("guide");
            yield return Layout();
            var guideTexts = screen.Dialogs.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(guideTexts.Any(t => t.Contains("20 months")) && !guideTexts.Any(t => t.Contains("24 months")), "Easy guide displays 20 months, not 24");
            screen.Dialogs.Close();
            var easyLoss = madState.Clone();
            easyLoss.Status = "lost";
            easyLoss.ElapsedMonths = Balance.Deadline;
            var easyEnding = Notes.Ending(easyLoss);
            Check(easyEnding.Advice.Any(a => a.Contains("20 months")) && !easyEnding.Advice.Any(a => a.Contains("24 months")), "Easy ending advice uses 20 months");
            screen.Deselect();
            Debug.Log("UI_CHECK: madness, threat grace, and Easy site months");
            // A fresh configured round: Escape cancels without answering; Tab stays in the sheet.
            game.Lab.Configure(DevelopmentScenarios.ShotLabOptions());
            game.State = null;
            game.ShowStart();
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            Check(Copy(start).Contains("clears unsent records"), "title explains the effect of stopping participation");
            start.AskParticipation();
            yield return Layout();
            game.SetUiScale(1.3f);
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            Check(start.Q("participation-sheet") != null && !game.Lab.Answered(), "resizing leaves consent undecided");
            game.SetUiScale(1f);
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            var privatePlay = Find(start, "Play without sharing");
            var sharedPlay = Find(start, "Join the playtest & play");
            Check(start.panel.focusController.focusedElement == privatePlay, "no sharing is the default");
            Check(Mathf.Abs(privatePlay.worldBound.width - sharedPlay.worldBound.width) <= 1 &&
                Mathf.Abs(privatePlay.worldBound.height - sharedPlay.worldBound.height) <= 1 &&
                Close(privatePlay.resolvedStyle.backgroundColor, sharedPlay.resolvedStyle.backgroundColor),
                "both consent options have equal size and ink");
            start.HandleKey(KeyCode.Tab);
            Check(start.panel.focusController.focusedElement == Find(start, "Join the playtest & play"), "participation Tab reaches join");
            start.HandleKey(KeyCode.Tab);
            Check(start.panel.focusController.focusedElement == start.Q("participation-sheet").Q<IconButton>("close"),
                "consent offers the same close button as other sheets");
            start.HandleKey(KeyCode.Tab);
            Check(start.panel.focusController.focusedElement == Find(start, "Play without sharing"), "participation traps focus");
            start.HandleKey(KeyCode.RightArrow);
            Check(start.panel.focusController.focusedElement == Find(start, "Join the playtest & play"), "participation right reaches join");
            start.HandleKey(KeyCode.LeftArrow);
            Check(start.panel.focusController.focusedElement == Find(start, "Play without sharing"), "participation left reaches skip");
            start.HandleKey(KeyCode.Escape);
            yield return Layout();
            Check(!game.Lab.Answered() && !game.Lab.Confirmed && start.Q("participation-sheet") == null, "Escape makes no participation choice");
            Check(start.panel.focusController.focusedElement == Find(start, "Begin"), "Escape restores form focus");
            start.AskParticipation();
            yield return Layout();
            start.HandleKey(KeyCode.Return);
            Check(game.State != null && game.Lab.Answered() && !game.Lab.Confirmed, "skip starts a run and remembers decline");

            screen = (GameScreen)game.CurrentScreen;
            screen.OpenDialog("menu");
            Press(screen.Dialogs, "ABANDON THIS RUN");
            Check(game.State != null && screen.Dialogs.IsOpen, "abandon requires confirmation");
            yield return Layout();
            screen.HandleKey(KeyCode.Return, false);
            Check(screen.Dialogs.Kind == "menu" && game.State != null, "abandon defaults to cancel");
            var retained = game.State;
            Press(screen.Dialogs, "Return to title");
            yield return Layout();
            Check(game.CurrentScreen is StartScreen && game.State == retained && !game.ClockHeld, "return to title retains the run");
            game.Blocked = false;
            ((StartScreen)game.CurrentScreen).Begin();
            yield return Layout();
            Check(game.CurrentScreen.Q<Label>("run-warning").text.Contains("cannot undo"), "replacement explains permanent loss");
            game.Session.Process(0, storageFailed: true);
            yield return Layout();
            Check(game.CurrentScreen.Q<Label>("run-warning").text.Contains("earlier save"), "open replacement follows storage failure");
            ((StartScreen)game.CurrentScreen).HandleKey(KeyCode.Escape);
            yield return Layout();
            Check(game.CurrentScreen.Q<Label>("storage-notice")?.text.Contains("Saving is unavailable") == true, "late failure reaches the title without a rebuild");
            Press(game.CurrentScreen, "Continue");
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Check(game.State == retained && screen.Q<Label>("clock-status").text == "FOUNDATION" && screen.Q<Label>("save-warning").resolvedStyle.display != DisplayStyle.None, "Continue preserves the run and the save warning");
            screen.OpenDialog("menu");
            game.Blocked = false;
            Press(screen.Dialogs, "ABANDON THIS RUN");
            Check(screen.Dialogs.Q<Label>("run-warning").text.Contains("cannot continue"), "abandon explains permanent loss");
            game.Session.Process(0, storageFailed: true);
            Check(screen.Dialogs.Q<Label>("run-warning").text.Contains("earlier save"), "open abandonment follows storage failure");
            Press(screen.Dialogs, "CONFIRM ABANDON");
            game.StorageNotice = "";
            Check(game.State == null && game.CurrentScreen is StartScreen && !game.ClockHeld, "abandon returns to start");

            game.Blocked = false;
            // The accepted branch is independent of the remembered decline.
            game.Lab.Configure(DevelopmentScenarios.ShotLabOptions());
            game.ShowStart();
            yield return Layout();
            start = (StartScreen)game.CurrentScreen;
            start.AskParticipation();
            yield return Layout();
            start.HandleKey(KeyCode.Tab);
            start.HandleKey(KeyCode.Return);
            Check(game.Lab.Confirmed && game.State != null, "join starts a run and records consent");

            foreach (string outcome in new[] { "won", "lost" })
            {
                game.State = outcome == "won"
                    ? Awakening.Core.Dev.Playthrough.Play("early", "measure-3")
                    : Awakening.Core.Dev.Playthrough.Play("terror", "measure-22");
                Check(game.State.Status == outcome, outcome + " harness seed ends as " + outcome);
                game.Lab.StartRun(GameController.Capture(GameEngine.CreateGameState("normal", "ending")));
                game.Lab.EmitEvent("run_finished", new Dictionary<string, object> { ["outcome"] = outcome, ["reason"] = game.State.ResultCode }, GameController.Capture(game.State), "ended");
                game.ShowGame();
                yield return Layout();
                screen = (GameScreen)game.CurrentScreen;
                Check(screen.Dialogs.Kind == "end" && game.ClockHeld, outcome + " opens ending");
                var ending = Notes.Ending(game.State);
                if (outcome == "lost")
                    Check(game.State.ResultCode == "contained" && game.State.Cthulhu().FinalProgress > 0
                        && !ending.Checks.Single(c => c.name == "Final rite").ok && Copy(screen.Dialogs).Contains("The Seal Holds"),
                        "containment names the seal and gives a partial chant no success diamond");
                Check(!string.IsNullOrEmpty(ending.Fact), outcome + " derives a dated ending fact");
                Check(screen.Dialogs.Query<Label>().ToList().Any(l => l.text.Contains(ending.Fact)), outcome + " displays dated ending fact");
                Check(Find(screen.Dialogs, "Walk this world again") != null && Find(screen.Dialogs, "New Chronicle") != null, outcome + " offers retry and new world");
                Check(Find(screen.Dialogs, "New Chronicle").worldBound.xMax < Find(screen.Dialogs, "Walk this world again").worldBound.xMin,
                    outcome + " keeps the new run to the left of retry");
                var pinned = screen.Dialogs.Query<Button>(className: "aw-sheet-action").ToList();
                Check(pinned.Count == 4 && pinned.All(b => b.GetFirstAncestorOfType<ScrollView>() == null &&
                    screen.Dialogs.LayoutBox.worldBound.Contains(b.worldBound.center)), outcome + " pins actions and export outside the narrative");
                var comment = screen.Dialogs.Q<TextField>();
                Check(comment != null && comment.maxLength == 1000, outcome + " offers optional comment");
                yield return TypeIntoField(comment);
                int pending = game.Lab.PendingEvents();
                comment.value = "A comment from the UI integration check.";
                game.SetUiScale((float)game.Settings.UiScale);
                yield return Layout();
                screen = (GameScreen)game.CurrentScreen;
                Check(screen.Dialogs.Q<TextField>().value == "A comment from the UI integration check.", "rebuilding preserves the comment draft");
                ((Action)screen.Dialogs.Q<Button>("open-playtest").userData)();
                yield return Layout();
                CloseSheet(screen.Dialogs);
                yield return Layout();
                Check(screen.Dialogs.Q<TextField>().value == "A comment from the UI integration check." && game.Lab.PendingEvents() == pending,
                    "exports preserve a private comment draft without queuing it");
                Press(screen.Dialogs, "Queue Comment");
                // The screenshot harness queues in memory but always rejects persistence.
                Check(game.Blocked && screen.Dialogs.Q<TextField>().value == "A comment from the UI integration check." &&
                    Copy(screen.Dialogs).Contains("Comment queued in memory only"), "save failure keeps the draft available for recovery");
                Check(game.Lab.PendingEvents() == pending + 1, outcome + " queues the comment");
                Press(screen.Dialogs, "Survey the Chart");
                Check(!screen.Dialogs.IsOpen && !game.ClockHeld && game.State.Status == outcome, outcome + " keeps finished map");
            }

            // Conceal global cooldown stamp on the action row and detail pane.
            var concealState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "conceal-ui"), "africa").State;
            Derived.Recruit(concealState.Regions["europe"], 100);
            concealState.Awareness = 40;
            concealState.Influence = 200;
            concealState.Regions["africa"].Exposure = 30;
            concealState.Regions["europe"].Exposure = 30;
            game.State = concealState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            screen.Select("africa");
            yield return Layout();
            var concealRow = screen.Panel.Q<Button>("conceal");
            Check(concealRow != null && !concealRow.Query<Label>().ToList().Any(l => l.text.Contains("GLOBAL EFFECT IN")), "conceal row omits global cooldown stamp before concealing");
            game.Act("conceal", "africa");
            yield return Layout();
            Check(GameEngine.ConcealWorldCooldown(game.State) == Balance.ConcealWorldMonths, "concealing starts global awareness cooldown");
            screen.Select("europe");
            yield return Layout();
            concealRow = screen.Panel.Q<Button>("conceal");
            string expectedStamp = $"GLOBAL EFFECT IN {Balance.ConcealWorldMonths} MO";
            Check(!concealRow.Query<Label>().ToList().Any(l => l.text == expectedStamp), "conceal row leaves the global cooldown stamp to its explanation");
            screen.Panel.LayoutExplain("conceal");
            yield return Layout();
            var panelTexts = screen.Panel.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(panelTexts.Count(t => t == expectedStamp) == 1 && !Copy(screen.Panel.Q("order-detail")).Contains("−3 Awareness"),
                "conceal detail shows the global cooldown once and promises no world reduction");
            screen.Deselect();
            Debug.Log("UI_CHECK: conceal global cooldown stamp");

            // Agenda (alignment-10): the next page is announced beside the threats, and its prices name every part.
            var agendaState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "agenda-ui"), "africa").State;
            game.State = agendaState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            var heraldCard = screen.Q<Button>("herald-dispatch");
            Check(heraldCard != null && heraldCard.Query<Label>().ToList().Any(l => l.text == Stories.PactTitle), "the first pact is announced from the first month");
            Check(heraldCard.tooltip.Contains("45 Influence") && heraldCard.tooltip.Contains(GameData.Regions[agendaState.Cthulhu().PactRegion].Name), "the announcement names its price and its port");
            ((Action)heraldCard.userData)();
            yield return Layout();
            Check(screen.Dialogs.Kind == "deadlines" && screen.Dialogs.Q("herald") != null, "the announcement opens the dispatches with its terms");
            screen.Dialogs.Close();
            game.State = agendaState = agendaState.Clone();
            agendaState.ElapsedMonths = Balance.PactDeadline;
            agendaState.Influence = 20;
            screen.Refresh();
            screen.ShowPendingPage();
            yield return Layout();
            Check(screen.Dialogs.Kind == "story" && screen.Q("herald-dispatch") == null, "the due page opens and its announcement leaves");
            var claimButton = screen.Dialogs.Q<Button>("decision-claim_patron");
            Check(claimButton.enabledSelf && Copy(claimButton).Contains("20 INF") && Copy(claimButton).Contains("50\u00a0FAITHFUL"), "a poor cult reads both parts of the price: " + claimButton.text);
            Check(screen.Dialogs.Query<Label>().ToList().Any(l => l.text.Contains(Notes.PactRoute(agendaState)) && l.text.Contains("Altar support")), "steamer compares landing support and distance");
            screen.HandleKey(KeyCode.Return, false);
            var shore = Copy(screen.Dialogs.Q("decision-seed_shore"));
            Check(shore.Contains("LOSS") && !shore.Contains("RISK") && shore.Contains("+2 awareness") &&
                Copy(screen.Dialogs.Q("decision-refuse_both")).Contains("FREE"), "pact distinguishes a certain loss and a free choice");
            claimButton.Focus();
            screen.HandleKey(KeyCode.Space, false);
            Check(game.State == agendaState && screen.Dialogs.Kind == "story", "neither default Enter nor Space spends on an unexpected page");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(!screen.Dialogs.IsOpen && Stories.Chosen(game.State, "claim_patron") && GameEngine.PreviewAction(game.State, "seed_shore", "africa").Ok == false, "one answer closes the other");
            Debug.Log("UI_CHECK: agenda announcement and pact");

            var censusState = game.State.Clone();
            censusState.ActionCounts["nurse_ward"] = 1;
            censusState.Cthulhu().PainterRegion = "africa";
            censusState.Cthulhu().PainterReturn = 52;
            censusState.ElapsedMonths = Balance.CensusMonth;
            Derived.Recruit(censusState.Regions["africa"], 180);
            Derived.Recruit(censusState.Regions["oceania"], 110);
            censusState.Regions["oceania"].Site = new Site { Invested = true, Progress = 5 };
            game.State = censusState;
            screen.Refresh();
            screen.ShowPendingPage();
            yield return Layout();
            var lists = Copy(screen.Dialogs.Q("decision-yield_names"));
            Check(lists.Contains("loses 40 faithful") && lists.Contains("+8 Exposure"), "census identifies who pays for another cell");
            Choose(screen.Dialogs, "decision-yield_names");
            yield return Layout();
            Choose(screen.Dialogs, "list-oceania");
            yield return Layout();
            screen.HandleKey(KeyCode.Escape, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "census" && Stories.Current(game.State)?.Id == "census", "withdrawing does not spend the list");
            Choose(screen.Dialogs, "list-oceania");
            yield return Layout();
            Press(screen.Dialogs, "Submit list · 40 FAITHFUL");
            yield return Layout();
            Check(screen.Selected == "oceania" && screen.Panel.Group == "RITES" && !Derived.Supported(game.State.Regions["oceania"])
                && screen.Panel.Query<Label>().ToList().Any(l => l.text.Contains("Gave 40 names for Africa")), "the census opens the interrupted altar and records the favor");
            var singleCell = censusState.Clone();
            Derived.LoseFollowers(singleCell.Regions["oceania"], 51);
            game.State = singleCell;
            screen.Refresh();
            screen.ShowPendingPage();
            yield return Layout();
            var direct = screen.Dialogs.Q<Button>("decision-yield_names");
            Check(!Copy(direct).Contains("Compare lists") && direct.enabledSelf, "without an eligible alternative the original census remains one step");
            Choose(screen.Dialogs, "decision-yield_names");
            yield return Layout();
            Check(!screen.Dialogs.IsOpen && game.State.Cthulhu().CensusFrom == "", "an ordinary census creates no favor");
            Debug.Log("UI_CHECK: census transfer, interrupted altar and ordinary census");

            // Rite margin strip: 3 sites, Dread/100, calendar dates, click-to-inspect detail, and negative-margin acceleration.
            var marginState = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "margin-ui"), "africa").State;
            marginState.ElapsedMonths = 185;
            marginState.Status = "playing";
            marginState.Dread = 85;
            marginState.Influence = 200;
            Derived.Recruit(marginState.Regions["oceania"], Derived.SiteRequirement(marginState.Regions["oceania"]) + 40);
            marginState.Regions["oceania"].Site = new Site { Invested = true, Progress = 24 };
            Derived.Recruit(marginState.Regions["middle_east"], Derived.SiteRequirement(marginState.Regions["middle_east"]) + 40);
            marginState.Regions["middle_east"].Site = new Site { Invested = true, Progress = 20 };
            marginState.Regions["middle_east"].Scattered = true;
            marginState.Regions["middle_east"].ScatteredUntil = 189;
            marginState.Regions["latin_america"].Population.Followers = 50;
            marginState.Regions["latin_america"].Site = new Site { Invested = true, Progress = 2 };
            game.State = marginState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            var riteBanner = screen.Q("rite-banner");
            Check(riteBanner != null && Kit.IsVisible(riteBanner), "rite margin strip appears when sites are funded");
            string marginLine = screen.Q<Label>("rite-margin-line").text;
            Check(marginLine.Contains("Rite can begin in 22 months") && marginLine.Contains("5 months to spare"), "rite margin line counts months from now: " + marginLine);
            Check(screen.Q<Label>("rite-margin-dread").text == "RITE · 85/100 DREAD", "rite margin strip displays Dread out of 100");
            Check(!Kit.IsVisible(screen.Q("concede-button")), "concede button stays hidden while the rite fits");
            Check(screen.LayoutCountdown == "ALIGNMENT · " + Format.Date(Balance.PreparationMonths).ToUpperInvariant(), "with three sites funded the ledger dates the alignment: " + screen.LayoutCountdown);
            var siteChips = Enumerable.Range(0, 3).Select(i => screen.Q<Button>("rite-site-" + i)).ToList();
            Check(siteChips.All(c => c != null), "rite margin strip renders three site chips");
            Check(siteChips.Any(c => c.text.Contains("dispersed")), "site chip flags scattered flock");
            Check(siteChips.Any(c => c.text.Contains("50/")), "site chip flags unsupported site followers/required");
            for (int i = 0; i < 8 && screen.panel.focusController.focusedElement != siteChips[1]; i++)
            {
                screen.HandleKey(KeyCode.Tab, true);
                yield return Layout();
            }
            Check(screen.panel.focusController.focusedElement == siteChips[1], "Shift+Tab reaches a funded altar from the map");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(screen.panel.focusController.focusedElement == screen.Q<Button>("rite-site-1") &&
                screen.Q<Button>("open-rites").focusable, "pinning an altar retains focus and exposes Open Rites");
            var siteDetail = screen.Q("rite-site-detail");
            Check(siteDetail != null && Kit.IsVisible(siteDetail), "clicking a site chip reveals site detail");
            string detailText = string.Join(" ", siteDetail.Query<Label>().ToList().Select(l => l.text));
            Check(detailText.Contains("faithful") && detailText.Contains("Dispersed"), "site detail reports followers and scattered status: " + detailText);
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(!Kit.IsVisible(siteDetail), "Enter on the same site collapses its detail");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            screen.HandleKey(KeyCode.Tab, false);
            yield return Layout();
            screen.HandleKey(KeyCode.Tab, false);
            yield return Layout();
            Check(screen.panel.focusController.focusedElement == screen.Q<Button>("open-rites"), "Tab reaches Open Rites");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(screen.Selected == "middle_east" && screen.Panel.Group == "RITES", "Open Rites follows the pinned region");

            // Negative margin with Fits == true (eclipse available) means acceleration needed, not doomed.
            var accelState = marginState.Clone();
            accelState.ElapsedMonths = 190;
            accelState.Regions["latin_america"].Site.Progress = 0;
            accelState.Regions["latin_america"].Opportunity = new Opportunity { Kind = "eclipse", ExpiresMonth = 195 };
            var accelMargin = Forecast.Margin(accelState);
            Check(accelMargin.Margin < 0 && accelMargin.Fits && !GameEngine.CanConcede(accelState), "eclipse makes negative-margin state still fit");
            game.State = accelState;
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Check(screen.Q<Label>("rite-margin-line").text.Contains("needs acceleration"), "negative margin with Fits explains acceleration is needed");
            Check(!Kit.IsVisible(screen.Q("concede-button")), "concede button stays hidden when acceleration can save the rite");
            Debug.Log("UI_CHECK: rite margin strip and site details");

            // Doomed warning, concede button, confirmation dialog, and conceded ending with DatedFact.
            game.State = DevelopmentScenarios.DoomedState(200);
            Check(!Forecast.Margin(game.State).Fits && GameEngine.CanConcede(game.State), "doomed harness state cannot fit and can concede");
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            screen.Dialogs.Close();
            yield return Layout();
            Check(screen.Q("rite-banner").Query<Label>().ToList().Any(l => l.text == Notes.RiteDoomedHeadline), "doomed state displays Lovecraftian warning headline");
            Check(Kit.IsVisible(screen.Q("rite-doomed-cause")) && !string.IsNullOrEmpty(screen.Q<Label>("rite-doomed-cause").text), "doomed state displays the cause");
            screen.OpenDialog("alignment");
            yield return Layout();
            Check(Copy(screen.Dialogs).Contains("2 altars funded, 1 ready") && !Copy(screen.Dialogs).Contains("Fund a site"),
                "the unfinished 23/24 altar counts only as funded and the advice respects the deadline");
            var missing = screen.Dialogs.Query<Label>(className: "aw-check-name").ToList().First(l => l.text == "Unfunded altar");
            var size = missing.MeasureTextSize(missing.text, missing.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
            Check(size.y <= missing.contentRect.height + 1 && missing.worldBound.xMax < missing.parent[2].worldBound.xMin,
                "the missing altar fits beside its explanation");
            screen.Dialogs.Close();
            var concedeBtn = screen.Q<Button>("concede-button");
            Check(concedeBtn != null && Kit.IsVisible(concedeBtn), "concede button is visible when CanConcede is true");
            ((Action)concedeBtn.userData)();
            yield return Layout();
            Check(screen.Dialogs.Kind == "concede" && game.ClockHeld, "concede button opens confirmation dialog and holds clock");
            CloseSheet(screen.Dialogs);
            yield return Layout();
            Check(!screen.Dialogs.IsOpen && GameEngine.IsActive(game.State), "Keep Watching cancels conceding");
            ((Action)screen.Q<Button>("concede-button").userData)();
            yield return Layout();
            Press(screen.Dialogs, "LET THE STARS PASS");
            yield return Layout();
            Check(game.State.Status == "lost" && game.State.ResultCode == "conceded", "confirming concede ends run as conceded loss");
            Check(screen.Dialogs.Kind == "end" && game.ClockHeld, "conceding opens the ending sheet");
            var concededEnding = Notes.Ending(game.State);
            Check(concededEnding.Cause.Contains("2 funded altars, 1 ready"), "the ending separates funding from consecration");
            Check(concededEnding.Fact.StartsWith("You yielded the alignment in " + Format.Date(game.State.ElapsedMonths), StringComparison.Ordinal), "conceded ending derives its own dated fact: " + concededEnding.Fact);
            var endLabels = screen.Dialogs.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(endLabels.Any(t => t.Contains("The Stars Passed Unanswered")), "conceded ending shows its own title");
            Check(endLabels.Any(t => t.Contains(concededEnding.Fact)), "conceded ending renders its dated fact");
            var postCutoff = GameEngine.Concede(DevelopmentScenarios.DoomedState(213));
            Check(postCutoff.ResultCode == "conceded" && Notes.DatedFact(postCutoff).Contains(Format.Date(213)), "post-cutoff conceded run derives a dated fact");
            Debug.Log("UI_CHECK: doomed warning, concede confirmation, and conceded ending");

            // Retry with the same seed and difficulty; also check awareness-loss dated fact and New World.
            var awareStart = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("hard", "retry-world"), "africa").State;
            awareStart.Awareness = 99.99;
            game.State = GameEngine.AdvanceSimulation(awareStart, 1);
            Check(game.State.Status == "lost" && !string.IsNullOrEmpty(Notes.Ending(game.State).Fact), "awareness loss produces a dated fact");
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Check(screen.Dialogs.Kind == "end", "awareness loss opens ending");
            Press(screen.Dialogs, "Walk this world again");
            yield return Layout();
            Check(game.CurrentScreen is GameScreen && game.State.Status == "placing" && game.State.ElapsedMonths == 0
                && game.State.Difficulty == "hard" && game.State.Seed == "retry-world", "Try this world again keeps seed and difficulty");
            game.State = Awakening.Core.Dev.Playthrough.Play("early", "measure-7", Balance.Deadline);
            game.ShowGame();
            yield return Layout();
            screen = (GameScreen)game.CurrentScreen;
            Press(screen.Dialogs, "New Chronicle");
            yield return Layout();
            Check(game.State == null && game.CurrentScreen is StartScreen && !game.ClockHeld, "New World returns to start screen");
            var annals = game.CurrentScreen.Q("annals");
            string recorded = $"{game.Annals.EndingCount} of {Annals.EndingTotal} endings";
            Check(game.Annals.HasEnding("conceded") && endLabels.Any(t => t.Contains(recorded)), "a finished run enters the record and its ending says so");
            Check(annals != null && !Kit.IsVisible(annals), "past chronicles start folded");
            Press(game.CurrentScreen, "+ Past chronicles · " + recorded);
            yield return Layout();
            Check(Kit.IsVisible(annals) && Copy(annals).Contains("The Stars Passed Unanswered") && Copy(annals).Contains("Not yet recorded")
                && !Copy(annals).Contains(Notes.EndingTitle("blank_file")), "past chronicles name the endings reached and hide the others");
            Press(game.CurrentScreen, "− Hide past chronicles");
            Check(!Kit.IsVisible(annals), "past chronicles fold again");
            yield return CheckWitness(game);
            for (float waited = 0; !game.Music.Ready && waited < 20; waited += Time.unscaledDeltaTime) yield return null;
            Check(game.Music.Ready && game.Music.Clips.Count == 30, "music: every layer was synthesised");
            Debug.Log($"UI_CHECK: music synthesis {game.Music.RenderSeconds:0.00} s in all, longest frame {game.Music.RenderLongestFrame * 1000:0} ms");
            Debug.Log("UI_CHECKS_PASSED: music, start, difficulty rules, saved run, onboarding, goals, all sheets, clock, keyboard focus, participation, settings, talent tree, capstones, yields, world_forgets, rite halted, dreams, mysticism, bury, restore, cornered threat, abandon, endings, conceal stamp, rite margin, concede, retry");
        }
    }
}
#endif
