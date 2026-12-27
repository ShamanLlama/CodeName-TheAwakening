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
            var e = new Event { type = type, mousePosition = at, button = 0, clickCount = 1 };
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
                (Classed("aw-row"), new Color(21 / 255f, 45 / 255f, 50 / 255f, .07f), new Color(21 / 255f, 45 / 255f, 50 / 255f, .07f)),
                (Classed("aw-tab"), new Color32(213, 199, 165, 255), new Color32(213, 199, 165, 255)),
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

        public static IEnumerator Run(GameController game)
        {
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
            Check(screen.Map.LayoutPicksValid(), "visible labels select their own region");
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
            Check(Notes.ActiveGoal(gState) == null, "goals clear once three sites are funded");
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
            Check(screen.Dialogs.IsOpen, "first guide waits for confirmation");
            screen.HandleKey(KeyCode.Return, false);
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
            Press(screen.Dialogs, "Back to menu");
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

            // Talent tree: (1) no seals open yet, (2) unbroken seal + first-time note, (3) taking root, middle & exclusion.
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
            Check(screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("0/5 SEALS OPEN") && screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("0 UNBROKEN"), "tree header reports 0 open seals");
            Check(screen.Dialogs.Q<Label>("talent-next-seal").text.Contains(Format.Date(24).ToUpperInvariant()), "tree header reports next seal calendar date");
            Check(screen.Dialogs.Q<Label>("talent-reason-swelling_flock") == null && screen.Dialogs.Q<Label>("talent-state-swelling_flock").text == "SEALED", "sealed root says SEALED once, without repeating the header's date");
            var swellingFlock = treeState.God.Tree.Talents["swelling_flock"];
            Check(screen.Dialogs.Q<Label>("talent-effect-swelling_flock").text == Notes.TalentEffect(swellingFlock) && screen.Dialogs.Q("talent-node-swelling_flock").tooltip == Prose.TalentDescription(swellingFlock), "talent card shows one plain line, full rule on hover");
            Check(screen.Dialogs.Q<Label>("talent-reason-open_worship").text == "Requires Swelling flock.", "tier 2 node explains root requirement");
            Check(screen.Dialogs.Q<Button>("take-swelling_flock") == null, "locked root has no Take button");
            screen.Dialogs.Close();
            yield return Layout();

            // First seal opens at month 24: ledger flags unbroken seal and first-time talents note explains tree cannot be completed.
            game.State.ElapsedMonths = 24;
            game.State.Influence = 200;
            screen.Refresh();
            yield return Layout();
            yield return Layout();
            Check(screen.Q<Button>("talents-button").text.Contains("Inf"), "a talent price names its currency");
            Check(screen.Q<Label>("talents-note").text == "1 SEAL UNBROKEN", "ledger shows unbroken seal notice");
            Check(screen.Query<Label>().ToList().Any(l => l.text.Contains("seals break across this chronicle")), "first-time talents note says how many seals open in this run");
            Check(game.HintSeen("talents"), "talents note marks talents hint seen");
            screen.HandleKey(KeyCode.N, false);
            yield return Layout();
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("1/5 SEALS OPEN") && screen.Dialogs.Q<Label>("talent-seals-summary").text.Contains("1 UNBROKEN"), "tree header shows 1 unbroken seal");
            var takeRoot = screen.Dialogs.Q<Button>("take-swelling_flock");
            Check(takeRoot != null && takeRoot.text == "Take · 40 Inf", "available root shows Take button with live price");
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
            Check(takeMid != null && takeMid.text == $"Take · {midCost} Inf", $"tier 2 middle becomes available at {midCost} Influence");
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
            Check(takeCap != null && takeCap.text == $"Take · {capCost} Inf", $"capstone unlocks after root and middle with {capCost} Inf price");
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
            screen.OpenDialog("alignment");
            yield return Layout();
            Check(screen.Dialogs.Q("alignment-procession-check") != null, "Alignment dialog shows Great Procession check");
            var beginProc = screen.Dialogs.Q<Button>("alignment-begin-rite");
            Check(beginProc != null && beginProc.text.Contains("Great Procession") && beginProc.text.Contains("8 mo"), "Alignment button reflects 8-month Great Procession");
            ((Action)beginProc.userData)();
            yield return Layout();
            Check(game.State.Status == "awakening" && game.State.Cthulhu().RiteMonthsRequired == Balance.ProcessionRiteMonths, "starting Procession fixes 8-month rite");
            Check(screen.Q<Label>("sites-value")?.text == "0/8", "active Procession displays Progress / 8");

            screen.ShowPendingPage();
            yield return Layout();
            Check(screen.Dialogs.Kind == "story" && game.ClockHeld, "first rite page pauses play");
            screen.HandleKey(KeyCode.Escape, false);
            Check(screen.Dialogs.Kind == "story", "Escape cannot discard a choice");
            Press(screen.Dialogs, "Feed the sleepers");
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
            Check(screen.Dialogs.Kind == "invoke" && game.ClockHeld, "ledger Invoke opens confirmation dialog and holds clock");
            Check(screen.Dialogs.Q<Label>("invoke-risk-text")?.text.Contains(Prose.InvokeRisk(game.State, "world_forgets")) == true, "Invoke confirmation displays InvokeRisk");
            Press(screen.Dialogs, "Cancel");
            yield return Layout();
            Check(!screen.Dialogs.IsOpen && !game.State.CapstonesUsed.Contains("world_forgets"), "Cancel leaves world_forgets unspent");
            screen.OpenDialog("talents");
            yield return Layout();
            Check(screen.Dialogs.Q<Label>("talent-yield-martyrs")?.text == "0 Dread reaped so far", "Martyrs displays 0 Dread so far yield");
            Check(screen.Dialogs.Q<Label>("talent-yield-quiet_friends")?.text == "60 Influence spared so far", "Quiet friends displays non-zero yield");
            var treeInvoke = screen.Dialogs.Q<Button>("invoke-world_forgets");
            Check(treeInvoke != null && treeInvoke.enabledSelf, "tree shows enabled Invoke button for world_forgets");
            ((Action)treeInvoke.userData)();
            yield return Layout();
            Check(screen.Dialogs.Kind == "invoke", "tree Invoke opens confirmation dialog");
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
            Check(Displayed(screen.Panel.Q("response-rite-halt-scatter")), "Threat displays the rite-halting scatter warning");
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
            Check(sacRow != null && sacRow.ClassListContains("aw-dream-ready") && sacRow.Query<Label>().ToList().Any(l => l.text == "+1 RITE MONTH"), "Dreams of R'lyeh highlights sacrifice row with +1 RITE MONTH");
            screen.Panel.LayoutExplain("sacrifice");
            yield return Layout();
            var dreamBanner = screen.Panel.Q("detail-dreams-banner");
            Check(dreamBanner != null && dreamBanner.Query<Label>().ToList().Any(l => l.text.Contains("ADVANCES RITE +1 MO")), "sacrifice detail shows Dreams of R'lyeh advance banner");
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
            Check(sacRow != null && sacRow.Query<Label>().ToList().Any(l => l.text == "+2 RITE MONTHS"), "Dreams of R'lyeh shows +2 RITE MONTHS when Madness >= 30");
            screen.Panel.LayoutExplain("sacrifice");
            yield return Layout();
            Check(screen.Panel.Q("detail-dreams-banner")?.Query<Label>().ToList().Any(l => l.text.Contains("ADVANCES RITE +2 MO")) == true, "sacrifice detail shows +2 MO Dreams advance at 30+ Madness");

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

            // Halt the rite with scattered, unsupported, dormant, and destroyed blockers.
            game.State.Regions["latin_america"].Scattered = true;
            game.State.Regions["latin_america"].ScatteredUntil = game.State.ElapsedMonths + 5;
            Derived.LoseFollowers(game.State.Regions["middle_east"], game.State.Regions["middle_east"].Population.Followers - (Derived.SiteRequirement(game.State.Regions["middle_east"]) - 10));
            game.State.Regions["oceania"].Site.Dormant = true;
            screen.Refresh();
            yield return Layout();
            var haltedBox = screen.Q("rite-halted-box");
            Check(haltedBox != null && Kit.IsVisible(haltedBox), "rite band displays RITE HALTED box when Forecast.Rite is not advancing");
            string haltedText = screen.Q<Label>("rite-halted-reasons")?.text ?? "";
            Check(haltedText.Contains("RITE HALTED") && haltedText.Contains("South America: dispersed") && haltedText.Contains("West Asia: lacks faithful") && haltedText.Contains("Oceania: dormant"), "rite halted box names all blocking regions and reasons: " + haltedText);
            Check(screen.Query<Label>().ToList().Any(l => l.text == "RITE HALTED") && screen.Q<Label>("sites-value")?.text == "3/12", "ledger sites caption shows RITE HALTED and Progress/Required large");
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
            Check(screen.Panel.Query<Label>().ToList().Any(l => l.text == "−7 WORLD AWARENESS"), "Bury detail includes the North America affinity");
            screen.Select("africa");
            yield return Layout();
            var buryRow = screen.Panel.Q<Button>("bury");
            Check(buryRow != null && buryRow.Query<Label>().ToList().Any(l => l.text == "50 INF") && buryRow.Query<Label>().ToList().Any(l => l.text == "−5 AWARENESS"), "CULT tab shows Bury the record with price and awareness effect");
            screen.Panel.LayoutExplain("bury");
            yield return Layout();
            var buryTexts = screen.Panel.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(buryTexts.Any(t => t.Contains("−5 world awareness")) && buryTexts.Any(t => t.Contains($"next buried dossier costs {Balance.BuryBaseCost + GameEngine.BuryStep(actionState)} Influence")), "Bury detail shows effect and rising cost risk from PreviewAction");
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
            Check(screen.Panel.Q<Button>("site-restore-stamp") != null, "site card shows direct restore stamp when Recoverable > 0");
            screen.Panel.LayoutExplain("restore");
            yield return Layout();
            var restoreTexts = screen.Panel.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(restoreTexts.Any(t => t.Contains("+3 altar months mended.")) && restoreTexts.Any(t => t.Contains("+10 Exposure.")), "Restore detail shows effect and risk from PreviewAction");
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
            corneredState.Regions["africa"].Threat.DueMonth = 86;
            screen.Refresh();
            var rebuilt = screen.Q<Button>("threat-card-africa");
            Check(rebuilt != null && !ReferenceEquals(rebuilt, clipping) && rebuilt.Query<Label>().ToList().Any(l => l.text == "6 mo"), "dispatch shows new deadline");
            ((Action)rebuilt.userData)();
            yield return Layout();
            Check(screen.Panel.Q("panel-threat-cornered") != null, "case file threat card shows CORNERED mark");
            var fileThreatTexts = screen.Panel.Query<Label>().ToList().Select(l => l.text).ToList();
            Check(fileThreatTexts.Any(t => t.Contains("Obstruct rests 9 more months") && t.Contains("40 INF SHORT")) && fileThreatTexts.Any(t => t.Contains("need 40 Dread")), "case file threat card shows Threats.Options reasons");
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
            Check(diversion.Ok && Prose.ActionRisk(waking, "prophecy", "latin_america", diversion).Contains("RAID in 7 months, Vale in 10 months"),
                "false prophecy shows both deadlines before the diversion");
            screen.HandleKey(KeyCode.Escape, false);
            screen.Select("latin_america");
            screen.Panel.LayoutSetGroup("DEEP");
            screen.Panel.LayoutExplain("prophecy");
            Check(Copy(screen.Panel).Contains("RAID in 7 months, Vale in 10 months"), "case file shows both diversion deadlines");
            waking.ElapsedMonths++;
            screen.Panel.Refresh();
            Check(Copy(screen.Panel).Contains("RAID in 6 months, Vale in 9 months"), "open diversion updates both deadlines");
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
            screen.HandleKey(KeyCode.Escape, false);
            ((Action)screen.Q<Button>("threat-card-africa").userData)();
            yield return Layout();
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
            Check(screen.Panel.Section == "threat" && screen.Panel.Q<Button>("answer-counter").ClassListContains("aw-marked"), "Down selects Obstruct without leaving the threat");
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(game.State.Regions["africa"].Threat == null && game.State.Influence == beforeInfluence - obstruct, $"Obstruct spends Influence in the open file ({beforeInfluence} → {game.State.Influence})");
            Check(Threats.Cornered(game.State, "south_asia") && !Notes.Cornered(game.State, "south_asia"), "basic responses exhausted but Deep can still answer");
            var raid = screen.Q<Button>("threat-card-south_asia");
            Check(raid != null && raid.Q("threat-cornered-south_asia") == null, "raid dispatch does not falsely claim CORNERED");
            ((Action)raid.userData)();
            yield return Layout();
            Check(screen.Panel.Q("panel-threat-cornered") == null && screen.Panel.Q<Button>("answer-devour").enabledSelf &&
                screen.Panel.Q<Button>("answer-prophecy").enabledSelf, "both legal powers appear in the threatened case file");
            int due = game.State.Regions["south_asia"].Threat.DueMonth;
            yield return ClickResponse(screen, "prophecy");
            Check(screen.Dialogs.Kind == "power" && screen.Dialogs.Query<Label>().ToList().Any(l => l.text.Contains("raid to Oceania (ready site)")),
                "confirmation warns about the ready altar");
            Press(screen.Dialogs, "Withdraw");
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
            screen.Panel.style.height = 360;
            screen.Panel.style.bottom = StyleKeyword.Auto;
            yield return Layout();
            yield return Layout();
            var reportScroll = screen.Panel.Q<ScrollView>();
            Check(Displayed(screen.Panel.Q("response-jump")), "short report offers a jump to responses");
            Press(screen.Panel, "View responses");
            yield return Layout();
            Check(reportScroll.scrollOffset.y > 0 && reportScroll.contentViewport.worldBound.Contains(screen.Panel.Q<Button>("answer-counter").worldBound.center)
                && game.State.Influence == beforeInfluence, "jump shows the first response without spending");
            Press(screen.Panel, "Back to report");
            yield return Layout();
            Check(reportScroll.scrollOffset.y < 1 && game.State.Regions["africa"].Threat != null, "jump returns to report without acting");
            screen.Panel.style.height = StyleKeyword.Null;
            screen.Panel.style.bottom = screen.Bottom;
            yield return Layout();
            yield return ClickResponse(screen, "counter");
            Check(game.State.Influence == beforeInfluence && game.State.Regions["africa"].Threat != null &&
                screen.Panel.Query<Button>().ToList().Any(b => Displayed(b) && b.text != null && b.text.StartsWith($"Perform · {obstruct} inf")),
                "touch opens the action detail before spending");
            Kit.Touch = wasTouch;
            Debug.Log("UI_CHECK: cornered threat, dispatch actions, diversion, and touch confirmation");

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
            Check(screen.Panel.Q<Button>("manifest")?.Query<Label>().ToList().Any(l => l.text == "+20 MADNESS") == false, "manifest row keeps one price; Madness waits in its explanation");
            screen.Panel.LayoutExplain("manifest");
            yield return Layout();
            Check(screen.Panel.Query<Label>().ToList().Any(l => l.text == "+20 MADNESS"), "manifest explanation shows +20 MADNESS");
            Check(screen.Panel.Query<Label>().ToList().Any(l => l.text.Contains("Madness here +20")), "manifest detail mentions Madness gain");
            screen.Panel.LayoutExplain("sacrifice");
            yield return Layout();
            Check(screen.Panel.Query<Label>().ToList().Any(l => l.text.Contains("Madness here +10")), "sacrifice detail mentions Madness gain");
            Check(screen.Map.ComparingSacrifice && screen.Map.Q<Label>("map-count-europe").text.Contains("100/325"), "chart previews the same sacrifice in Europe");
            screen.HandleKey(KeyCode.G, false);
            yield return Layout();
            var europeOffer = screen.Dialogs.Q<Button>("region-entry-europe");
            Check(europeOffer.Query<Label>().ToList().Any(l => l.text.Contains("100/325")), "G compares support in text");
            ((Action)europeOffer.userData)();
            yield return Layout();
            screen.HandleKey(KeyCode.Return, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "power" && game.State.Regions["europe"].Population.Followers == 140, "inspection and Enter leave the faithful alive until confirmation");
            Press(screen.Dialogs, "Withdraw");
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
            Check(screen.Panel.Query<Label>().ToList().Any(l => l.text == "Consecrated and waiting for the stars."), "Easy site at 20 months reads as ready");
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
            Check(start.panel.focusController.focusedElement == Find(start, "Play without sharing"), "no sharing is the default");
            start.HandleKey(KeyCode.Tab);
            Check(start.panel.focusController.focusedElement == Find(start, "Join the playtest & play"), "participation Tab reaches join");
            start.HandleKey(KeyCode.Tab);
            Check(start.panel.focusController.focusedElement == Find(start, "Back"), "consent offers a way back");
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
                game.State = Awakening.Core.Dev.Playthrough.Play("early", outcome == "won" ? "measure-3" : "measure-21", Balance.Deadline);
                Check(game.State.Status == outcome, outcome + " harness seed ends as " + outcome);
                game.Lab.StartRun(GameController.Capture(GameEngine.CreateGameState("normal", "ending")));
                game.Lab.EmitEvent("run_finished", new Dictionary<string, object> { ["outcome"] = outcome, ["reason"] = outcome == "won" ? "awakened" : "deadline" }, GameController.Capture(game.State), "ended");
                game.ShowGame();
                yield return Layout();
                screen = (GameScreen)game.CurrentScreen;
                Check(screen.Dialogs.Kind == "end" && game.ClockHeld, outcome + " opens ending");
                var ending = Notes.Ending(game.State);
                Check(!string.IsNullOrEmpty(ending.Fact), outcome + " derives a dated ending fact");
                Check(screen.Dialogs.Query<Label>().ToList().Any(l => l.text.Contains(ending.Fact)), outcome + " displays dated ending fact");
                Check(Find(screen.Dialogs, "Walk this world again") != null && Find(screen.Dialogs, "New Chronicle") != null, outcome + " offers retry and new world");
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
                Press(screen.Dialogs, "Back to results");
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
            Check(panelTexts.Any(t => t == expectedStamp) && panelTexts.Any(t => t.Contains($"World concealment returns in {Balance.ConcealWorldMonths} months.")), "conceal detail shows stamp and preview copy");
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
            Check(claimButton.enabledSelf && claimButton.text.Contains("20 INF") && claimButton.text.Contains("50 faithful"), "a poor cult reads both parts of the price: " + claimButton.text);
            Check(screen.Dialogs.Query<Label>().ToList().Any(l => l.text.Contains(Notes.PactRoute(agendaState)) && l.text.Contains("Altar support")), "steamer compares landing support and distance");
            Press(screen.Dialogs, claimButton.text);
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
            Press(screen.Dialogs, "Compare lists");
            yield return Layout();
            Press(screen.Dialogs, "Oceania");
            yield return Layout();
            screen.HandleKey(KeyCode.Escape, false);
            yield return Layout();
            Check(screen.Dialogs.Kind == "census" && Stories.Current(game.State)?.Id == "census", "withdrawing does not spend the list");
            Press(screen.Dialogs, "Oceania");
            yield return Layout();
            Press(screen.Dialogs, "Submit list · 40 faithful");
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
            Check(direct.text != "Compare lists" && direct.enabledSelf, "without an eligible alternative the original census remains one step");
            Press(screen.Dialogs, direct.text);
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
            ((Action)siteChips[1].userData)();
            yield return Layout();
            var siteDetail = screen.Q("rite-site-detail");
            Check(siteDetail != null && Kit.IsVisible(siteDetail), "clicking a site chip reveals site detail");
            string detailText = string.Join(" ", siteDetail.Query<Label>().ToList().Select(l => l.text));
            Check(detailText.Contains("faithful") && detailText.Contains("Dispersed"), "site detail reports followers and scattered status: " + detailText);
            ((Action)siteChips[1].userData)();
            yield return Layout();
            Check(!Kit.IsVisible(siteDetail), "clicking the same site chip collapses site detail");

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
            var concedeBtn = screen.Q<Button>("concede-button");
            Check(concedeBtn != null && Kit.IsVisible(concedeBtn), "concede button is visible when CanConcede is true");
            ((Action)concedeBtn.userData)();
            yield return Layout();
            Check(screen.Dialogs.Kind == "concede" && game.ClockHeld, "concede button opens confirmation dialog and holds clock");
            Press(screen.Dialogs, "Keep Watching");
            yield return Layout();
            Check(!screen.Dialogs.IsOpen && GameEngine.IsActive(game.State), "Keep Watching cancels conceding");
            ((Action)screen.Q<Button>("concede-button").userData)();
            yield return Layout();
            Press(screen.Dialogs, "LET THE STARS PASS");
            yield return Layout();
            Check(game.State.Status == "lost" && game.State.ResultCode == "conceded", "confirming concede ends run as conceded loss");
            Check(screen.Dialogs.Kind == "end" && game.ClockHeld, "conceding opens the ending sheet");
            var concededEnding = Notes.Ending(game.State);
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
            yield return CheckWitness(game);
            for (float waited = 0; !game.Music.Ready && waited < 20; waited += Time.unscaledDeltaTime) yield return null;
            Check(game.Music.Ready && game.Music.Clips.Count == 30, "music: every layer was synthesised");
            Debug.Log($"UI_CHECK: music synthesis {game.Music.RenderSeconds:0.00} s in all, longest frame {game.Music.RenderLongestFrame * 1000:0} ms");
            Debug.Log("UI_CHECKS_PASSED: music, start, difficulty rules, saved run, onboarding, goals, all sheets, clock, keyboard focus, participation, settings, talent tree, capstones, yields, world_forgets, rite halted, dreams, mysticism, bury, restore, cornered threat, abandon, endings, conceal stamp, rite margin, concede, retry");
        }
    }
}
#endif
