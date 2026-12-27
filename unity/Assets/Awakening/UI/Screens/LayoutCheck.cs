#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Windowed layout regression walk, ported from godot/dev/layout_check.gd.</summary>
    internal sealed class LayoutCheck
    {
        readonly List<string> _failures = new List<string>();
        Rect _bounds, _ledgerBounds;

        static IEnumerator Frames(int count = 4)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        void Fail(string what)
        {
            if (!_failures.Contains(what)) _failures.Add(what);
        }

        static bool Visible(VisualElement node)
        {
            if (node == null || node.panel == null) return false;
            for (var parent = node; parent != null; parent = parent.parent)
                if (parent.resolvedStyle.display == DisplayStyle.None || parent.resolvedStyle.visibility == Visibility.Hidden) return false;
            return node.resolvedStyle.visibility == Visibility.Visible;
        }

        void Within(VisualElement node, string what)
        {
            if (!Visible(node)) return;
            Rect rect = node.worldBound;
            // Godot deliberately checks left, right and bottom (not the top edge).
            if (rect.xMin < _bounds.xMin - 1 || rect.xMax > _bounds.xMax + 1 || rect.yMax > _bounds.yMax + 1)
                Fail($"{what} outside the canvas: {rect}, canvas {_bounds.size}");
            if (float.IsNaN(rect.x) || float.IsNaN(rect.y) || float.IsNaN(rect.width) || float.IsNaN(rect.height))
                Fail($"{what} has unresolved geometry: {rect}");
        }

        void Overlays(GameScreen screen, string id)
        {
            if (!screen.Map.LayoutGeometryValid) Fail("map has unresolved viewport or projection geometry");
            if (id == "" && !screen.Map.IsFreeView && screen.Map.LayoutMissingNames.Any())
                Fail("full chart missing " + string.Join(", ", screen.Map.LayoutMissingNames));
            if (id == "" && !screen.Map.LayoutNorthSouthValid()) Fail("Europe and Africa labels out of geographic order");
            if (!screen.Map.LayoutPicksValid()) Fail($"visible map labels or markers select the wrong region or section (file {id})");
            var shown = new List<(VisualElement node, string name)>();
            foreach (var pair in screen.LayoutOverlaysToCheck)
            {
                if (!Visible(pair.node) || pair.node.worldBound.height <= 0) continue;
                shown.Add(pair);
                Within(pair.node, pair.name);
                if (id != "" && Visible(screen.Panel) && pair.node.worldBound.Overlaps(screen.Panel.worldBound))
                    Fail($"{pair.name} under the file of {id}");
            }
            for (int i = 0; i < shown.Count; i++)
                for (int j = i + 1; j < shown.Count; j++)
                    if (shown[i].node.worldBound.Overlaps(shown[j].node.worldBound))
                        Fail($"{shown[i].name} covers {shown[j].name}{(id == "" ? "" : $" (file of {id} open)")}: {shown[i].node.worldBound} / {shown[j].node.worldBound}");
            _ledgerBounds = screen.LayoutDispatches.worldBound;
            LedgerText(screen.LayoutDispatches);
            foreach (var card in screen.LayoutDispatches.Query<Button>(className: "aw-dispatch").ToList())
                foreach (var label in card.Query<Label>().ToList())
                    if (Visible(label) && !Contains(card.worldBound, label.worldBound)) Fail($"dispatch text leaves its card: {label.text}, {label.worldBound} / {card.worldBound}");
            if (_ledgerBounds.yMax > screen.Map.worldBound.yMin + 1)
                Fail("dispatches cover the chart");
            foreach (var label in screen.Map.LayoutLabels)
            {
                if (!Visible(label)) continue;
                if (!Contains(screen.Map.worldBound, label.worldBound)) Fail($"map label {label.text} outside map viewport: {label.worldBound} / {screen.Map.worldBound}");
                foreach (var overlay in screen.VisibleMapOverlays())
                    if (Visible(overlay) && overlay.worldBound.width > 0 && overlay.worldBound.height > 0 && label.worldBound.Overlaps(overlay.worldBound))
                        Fail($"map label {label.text} intersects visible {overlay.name}: {label.worldBound} / {overlay.worldBound}");
            }
        }

        static bool Contains(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 1 && inner.yMin >= outer.yMin - 1
            && inner.xMax <= outer.xMax + 1 && inner.yMax <= outer.yMax + 1;

        void LedgerText(VisualElement node)
        {
            if (!Visible(node)) return;
            if (!Contains(_ledgerBounds, node.worldBound)) Fail($"ledger content outside its bar: {node.name}, {node.worldBound} / {_ledgerBounds}");
            if (node is TextElement text && !string.IsNullOrEmpty(text.text))
            {
                Within(text, $"ledger text {text.text}");
                if (text.isElided) Fail($"ledger text truncated with ellipsis: {text.text}");
                Vector2 needed = text.MeasureTextSize(text.text, text.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
                if (needed.y > text.contentRect.height + 1) Fail($"ledger text clipped vertically: {text.text}, needs {needed.y}, has {text.contentRect.height}");
                if (text.resolvedStyle.whiteSpace == WhiteSpace.NoWrap)
                {
                    needed = text.MeasureTextSize(text.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    if (needed.x > text.contentRect.width + 1) Fail($"ledger text clipped horizontally: {text.text}, needs {needed.x}, has {text.contentRect.width}");
                }
            }
            foreach (var child in node.Children()) LedgerText(child);
        }

        internal static IEnumerator Crowd(GameController game, GameScreen screen)
        {
            if (GameEngine.IsOver(game.State)) yield break;
            bool corneredSet = false;
            bool restoreSet = false;
            bool madnessHighSet = false;
            bool madnessLowSet = false;
            bool graceSet = false;
            foreach (string id in GameData.RegionIds)
            {
                var region = game.State.Regions[id];
                if (region.Population.Followers > 0 && region.Threat == null)
                    Director.ScheduleThreat(game.State, id, id.Length % 3 == 2);
                if (!corneredSet && region.Threat != null)
                {
                    region.Cooldowns["counter"] = game.State.ElapsedMonths + 8;
                    region.Cooldowns["silence"] = game.State.ElapsedMonths + 8;
                    corneredSet = true;
                }
                if (region.Population.Followers > 0)
                {
                    if (!madnessHighSet) { region.Madness = 60; madnessHighSet = true; }
                    else if (!madnessLowSet) { region.Madness = 30; madnessLowSet = true; }
                    if (!graceSet) { region.ThreatGraceUntil = game.State.ElapsedMonths + Balance.ThreatGraceMonths; graceSet = true; }
                }
                if (!restoreSet && region.Site.Invested && region.Site.Progress <= 20)
                {
                    region.Site.Recoverable = 6;
                    restoreSet = true;
                }
            }
            if (game.State.Status == "alignment" && !GameEngine.HasTalent(game.State, "world_forgets"))
            {
                // Exercise the fullest ledger (including capstone quick-access + Final Rite button) across every profile.
                game.State.Talents.Add("world_forgets");
                game.State.TalentYield["world_forgets"] = 0;
                if (game.State.Awareness <= 0) game.State.Awareness = 40;
            }
            game.Settings.Hints = new List<string>();
            screen.Map.ZoomAt(screen.Map.contentRect.size * .5f, 1.6f);
            screen.ExpandLayoutTimetable();
            screen.Refresh();
            yield return Frames(8);
        }

        public static IEnumerator Run(GameController game, bool crowded) => new LayoutCheck().Walk(game, crowded);

        IEnumerator Walk(GameController game, bool crowded)
        {
            // StageShot has already used the same scenario harness as screenshots.
            yield return Frames(20);
            if (!(game.CurrentScreen is GameScreen screen) || game.State == null)
            {
                Fail("layout check requires a staged game scenario");
            }
            else
            {
                _bounds = screen.worldBound;
                Debug.Log($"LAYOUT_CHECK_PROFILE: {Screen.width}x{Screen.height}, canvas {_bounds.size}, scale {game.Settings.UiScale}, touch {Kit.Touch}, crowded {crowded}, status {game.State.Status}");
                if (crowded && !GameEngine.IsOver(game.State))
                {
                    yield return Crowd(game, screen);
                }
                game.State.Speed = 0;
                screen.Dialogs.Close();
                yield return Frames();
                LogEntry longest = game.State.Log.OrderByDescending(entry => entry.Message.Length).FirstOrDefault();
                if (longest != null)
                {
                    screen.LayoutSetTicker(longest);
                    yield return Frames();
                    if (!screen.LayoutTicker.parent.tooltip.Contains(Prose.Chronicle(game.State.God, longest.Message))) Fail("ticker tooltip lost the full chronicle entry");
                    Debug.Log($"LAYOUT_CHRONICLE_LONGEST: {longest.Message.Length} characters: {longest.Message}");
                }
                _ledgerBounds = screen.LayoutLedgerBar.worldBound;
                var ledgerSlot = new Rect(_bounds.x, _bounds.yMax - screen.Bottom, _bounds.width, screen.Bottom);
                if (!Contains(ledgerSlot, _ledgerBounds)) Fail($"ledger outside its reserved bar: {_ledgerBounds} / {ledgerSlot}");
                LedgerText(screen.LayoutLedgerBar);
                _ledgerBounds = screen.LayoutTopBar.worldBound;
                Within(screen.LayoutTopBar, "top bar");
                LedgerText(screen.LayoutTopBar);
                if (Kit.Touch)
                {
                    float pixels = Screen.width / _bounds.width;
                    float last = float.NegativeInfinity;
                    foreach (var button in screen.LayoutTopBar.Query<IconButton>().ToList())
                    {
                        Rect rect = button.worldBound;
                        float gap = (rect.xMin - last) * pixels;
                        Debug.Log($"TOUCH_TARGET {button.name}: {rect.width * pixels:F1} x {rect.height * pixels:F1} px, gap {gap:F1}");
                        if (gap < 2 || rect.width < 42 || rect.height < 44)
                            Fail($"touch target cramped: {button.name} {rect} gap {gap}");
                        if (Screen.width == 844 && Screen.height == 390 && Kit.Compact &&
                            (rect.width * pixels < 44 || rect.height * pixels < 44))
                            Fail($"compact touch target below 44 px: {button.name}");
                        last = rect.xMax;
                    }
                }
                if (Kit.Compact)
                {
                    if (!Visible(screen.Q<Label>("awareness-value"))) Fail("compact chart hides awareness");
                    if (game.State.God.Victory.UsesRite && !Visible(screen.Q<Label>("sites-value"))) Fail("compact chart hides site count");
                    var chip = screen.Q<Button>("rite-site-0");
                    if (Visible(chip) && chip.resolvedStyle.fontSize < 16) Fail("compact rite chip below 16");
                }
                var firstDispatch = screen.LayoutDispatches.Q<Button>(className: "aw-dispatch");
                int dispatchCount = screen.LayoutDispatches.Query<Button>(className: "aw-dispatch").ToList().Count;
                Overlays(screen, "");
                foreach (string id in GameData.RegionIds)
                {
                    screen.Select(id);
                    yield return Frames(2);
                    Overlays(screen, id);
                    if (game.State.Regions[id].Threat != null)
                    {
                        screen.Panel.OpenSection("threat");
                        yield return Frames(2);
                        if (screen.Panel.LayoutContentWidth > screen.Panel.Width + 1) Fail($"threat answers clipped in {id}");
                    }
                    if (game.State.InspectorRegion == id)
                    {
                        screen.Panel.OpenSection("vale");
                        yield return Frames(2);
                        if (screen.Panel.LayoutContentWidth > screen.Panel.Width + 1) Fail($"Vale answers clipped in {id}");
                    }
                    if (game.State.Status == "placing")
                    {
                        Within(screen.Panel, $"file {id}");
                        continue;
                    }
                    foreach (var group in screen.Panel.Groups)
                    {
                        screen.Panel.LayoutSetGroup(group.name);
                        yield return Frames(2);
                        foreach (string action in group.actions)
                        {
                            if (!screen.Panel.LayoutActionVisible(action)) continue;
                            screen.Panel.LayoutExplain(action);
                            yield return Frames(2);
                            Within(screen.Panel, $"file {id} {group.name}/{action}");
                            if (screen.Panel.LayoutContentWidth > screen.Panel.Width + 1)
                                Fail($"file {id} {group.name}/{action} wider than {screen.Panel.Width}: {screen.Panel.LayoutContentWidth}");
                        }
                    }
                }
                screen.Deselect();
                yield return Frames(8);
                // Restoring chart width must bring back the same deadlines, without dropping the nearest one.
                if (screen.LayoutDispatches.Q<Button>(className: "aw-dispatch")?.name != firstDispatch?.name ||
                    screen.LayoutDispatches.Query<Button>(className: "aw-dispatch").ToList().Count != dispatchCount)
                    Fail("dispatch row failed to recover after closing a case file");
                var kinds = new List<string> { "menu", "regions", "settings", "abandon", "playtest", "talents", "chronicle", "guide" };
                if (firstDispatch != null) kinds.Add("deadlines");
                if (game.State.God.Tree.InvokableTalentIds.Any(id => GameEngine.HasTalent(game.State, id) && GameEngine.InvokeReason(game.State, id) == ""))
                    kinds.Add("invoke");
                if (game.State.Status == "alignment") kinds.Add("alignment");
                if (GameEngine.CanConcede(game.State)) kinds.Add("concede");
                if (GameEngine.IsOver(game.State)) kinds.Add("end");
                foreach (string kind in kinds)
                {
                    screen.OpenDialog(kind);
                    yield return Frames(6);
                    Within(screen.Dialogs.LayoutBox, $"dialog {kind}");
                    if (kind == "regions")
                        foreach (string id in GameData.RegionIds)
                        {
                            Button entry = screen.Dialogs.Q<Button>("region-entry-" + id);
                            if (entry == null || !Contains(screen.Dialogs.LayoutBox.worldBound, entry.worldBound) || entry.isElided)
                                Fail($"region index clips {id}");
                            if (entry == null) continue;
                            foreach (var label in entry.Query<Label>().ToList())
                                if (!Contains(entry.worldBound, label.worldBound) || label.isElided)
                                    Fail($"region index clips {id} / {label.text}");
                        }
                    if (Visible(screen.LayoutBanner)) Fail($"timetable visible over open modal {kind}");
                    if (kind == "talents" && Kit.Compact)
                    {
                        foreach (string branchId in game.State.God.Tree.BranchIds)
                        {
                            screen.Dialogs.LayoutSelectTalentBranch(branchId);
                            yield return Frames(2);
                            Within(screen.Dialogs.LayoutBox, $"dialog talents/{branchId}");
                        }
                    }
                    screen.Dialogs.Close();
                }
            }
            foreach (string failure in _failures) Debug.Log("LAYOUT_CHECK: " + failure);
            Debug.Log(_failures.Count == 0 ? "LAYOUT_CHECK_PASSED" : $"LAYOUT_CHECK_FAILED {_failures.Count}");
            Application.Quit(_failures.Count == 0 ? 0 : 1);
        }
    }
}
#endif
