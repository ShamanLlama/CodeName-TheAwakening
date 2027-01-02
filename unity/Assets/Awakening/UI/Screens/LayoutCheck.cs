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
            foreach (string stray in screen.Map.MarkerStrays())
                Fail($"map marker outside its region without a guide: {stray} (file {id})");
            if (screen.Map.LayoutWrongPick() is string wrong) Fail($"visible map labels or markers select the wrong region or section: {wrong} (file {id})");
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

        void CheckOrder(RegionPanel file, GameState state, string action)
        {
            if (!Kit.Touch) return;
            string context = $"order {file.Region}/{action}";
            var confirm = file.Q<Button>("perform-order");
            var preview = GameEngine.PreviewAction(state, action, file.Region);
            if (!preview.Ok)
            {
                if (Visible(confirm)) Fail($"{context} shows confirmation while blocked");
                return;
            }
            string expected = action == "sacrifice" ? "Review sacrifice" : "Perform · " + ChoiceRow.Price(state, action, preview);
            if (!Visible(confirm) || !confirm.enabledInHierarchy || confirm.text != expected)
            {
                Fail($"{context} missing {expected}");
                return;
            }
            Rect target = confirm.worldBound;
            var view = file.Q<ScrollView>().contentViewport.worldBound;
            var row = file.Q<Button>(action);
            if (!row.Query<Label>().ToList().Any(l => Visible(l) && l.text == ChoiceRow.Price(state, action, preview)))
                Fail($"{context} missing price");
            var detail = file.Q("order-detail");
            void InView(VisualElement item, string part)
            {
                if (!Visible(item) || !Contains(view, item.worldBound))
                    Fail($"{context} hides {part}: {item?.worldBound} / {view}");
            }
            InView(row, "price");
            if (preview.Awareness > 0 && !row.Query<Label>().ToList().Any(l => Visible(l) && l.text.Contains("AWARENESS")))
                Fail($"{context} hides awareness");
            var loss = detail.Q<Label>("order-loss");
            if (loss != null || Prose.OrderTerms(state, action, file.Region, preview).loss != "")
                InView(loss, "loss");
            if (preview.HaltsRite)
            {
                var halt = row.Q<Label>("order-note");
                InView(halt, "rite halt");
                if (halt?.text != "HALTS FINAL RITE") Fail($"{context} omits the rite halt");
            }
            if (action == "sacrifice")
                InView(detail.Q("sacrifice-changes")?[1], "income after sacrifice");
            var needed = confirm.MeasureTextSize(confirm.text, confirm.contentRect.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
            if (!Contains(file.worldBound, target) || target.yMin < view.yMax - 1 || confirm.isElided ||
                Mathf.RoundToInt(target.height * Kit.PixelScale) < 44 || needed.y > confirm.contentRect.height + 1)
                Fail($"{context} clips confirmation {expected}: {target} / {file.worldBound}, text {needed.y} / {confirm.contentRect.height}");
        }

        // One funded, threatened altar and one unfinished site let us price even the orders
        // that are locked in a typical playthrough. Only the development walk sees this copy.
        IEnumerator EveryOrder(GameController game, GameScreen screen)
        {
            var original = game.State;
            var s = game.State = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "file-layout"), "africa").State;
            s.Status = "awakening";
            s.ElapsedMonths = GameEngine.LatestSiteStart(s);
            s.Cthulhu().FinalProgress = Balance.FinalMonths - 1;
            s.Influence = Balance.InfluenceCap;
            s.Dread = Balance.DreadCap;
            s.Awareness = 48;
            s.Talents.AddRange(new[] { "red_altars", "mute_witnesses", "dreams_of_rlyeh" });
            foreach (var id in new[] { "africa", "europe", "oceania", "middle_east", "south_asia" })
            {
                var r = s.Regions[id];
                Derived.Recruit(r, Derived.SiteRequirement(r) - r.Population.Followers);
                if (id == "south_asia") continue;
                r.Site = new Site { Invested = true, Progress = GameEngine.SiteMonths(s) };
                if (id != "middle_east") s.Cthulhu().RiteSites.Add(id);
            }
            var home = s.Regions["africa"];
            home.Threat = new Threat { Kind = "occult", Severity = 3, DueMonth = s.ElapsedMonths + 3 };
            home.Public = true;
            home.Madness = Balance.MadnessHigh - 1;
            home.Figure = new Figure { Kind = "celebrity" };
            home.Opportunity = new Opportunity { Kind = "nightmare", ExpiresMonth = s.ElapsedMonths + 2 };
            s.InspectorRegion = "africa";
            s.InspectorDue = s.ElapsedMonths + 5;
            s.Regions["europe"].Opportunity = new Opportunity { Kind = "politician", ExpiresMonth = s.ElapsedMonths + 2 };
            s.Regions["middle_east"].Site.Progress -= 6;
            s.Regions["middle_east"].Site.Recoverable = 6;
            var file = screen.Panel;
            var targets = GameData.RegionIds.OrderByDescending(id => id == "africa").ToArray();
            foreach (var group in file.Groups)
            {
                foreach (string action in group.actions)
                {
                    // An open trail and a completed seal circle belong to different phases.
                    var state = game.State = action switch
                    {
                        "intercept" => DevelopmentScenarios.InquiryState("trail"),
                        "sabotage" => DevelopmentScenarios.InquiryState("seal"),
                        _ => s
                    };
                    string target = targets.FirstOrDefault(id => GameEngine.PreviewAction(state, action, id).Ok);
                    if (target == null)
                    {
                        Fail("order fixture cannot exercise " + action);
                        continue;
                    }
                    screen.Select(target);
                    file.LayoutSetGroup(group.name);
                    yield return Frames(2);
                    file.LayoutExplain(action);
                    yield return Frames(4);
                    CheckOrder(file, state, action);
                }
            }
            game.State = original;
            screen.Deselect();
        }

        void LedgerText(VisualElement node)
        {
            if (!Visible(node)) return;
            if (!Contains(_ledgerBounds, node.worldBound)) Fail($"ledger content outside its bar: {node.name}, {node.worldBound} / {_ledgerBounds}");
            if (node is TextElement text && !string.IsNullOrEmpty(text.text))
            {
                Within(text, $"ledger text {text.text}");
                if (text.isElided) Fail($"ledger text truncated with ellipsis: {text.text}");
                // Layout rounds widths to the pixel grid: remeasuring at the rounded width can wrap a line that is drawn whole.
                Vector2 needed = text.MeasureTextSize(text.text, text.contentRect.width + 1, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
                if (needed.y > text.contentRect.height + 1) Fail($"ledger text clipped vertically: {text.text}, needs {needed.y}, has {text.contentRect.height}");
                if (text.resolvedStyle.whiteSpace == WhiteSpace.NoWrap)
                {
                    needed = text.MeasureTextSize(text.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    if (needed.x > text.contentRect.width + 1) Fail($"ledger text clipped horizontally: {text.text}, needs {needed.x}, has {text.contentRect.width}");
                }
            }
            foreach (var child in node.Children()) LedgerText(child);
        }

        // Compare text in the same scrolling document, including the part below the fold.
        void SheetText(Dialogs dialogs)
        {
            string kind = dialogs.Kind;
            var box = dialogs.LayoutBox;
            var lines = new List<(ScrollView scroll, TextElement text)>();
            // A document may scroll, but its confirmation, dismissal and result actions must stay reachable.
            if (!Visible(box.Q<IconButton>("close"))) Fail($"{kind} has no close control");
            if (kind == "end" && box.Query<Button>(className: "aw-sheet-action").ToList().Count != 4)
                Fail("missing final actions or export link");
            foreach (var action in box.Query<Button>().ToList())
            {
                if (!Visible(action) || !(action is IconButton || action.ClassListContains("aw-sheet-action")
                    || kind == "end" && (action.name == "open-playtest" || action.ClassListContains("aw-primary")))) continue;
                Rect target = action.worldBound;
                if (!Contains(_bounds, target) || !Contains(box.worldBound, target) || target.height <= 0 || target.width <= 0)
                    Fail($"{kind} action outside sheet: {action.name} {action.text} {target}");
                for (var parent = action.parent; parent != null && parent != box; parent = parent.parent)
                    if (parent is ScrollView view && !Contains(view.contentViewport.worldBound, target))
                        Fail($"{kind} action outside viewport: {action.text} {target} / {view.contentViewport.worldBound}");
            }
            foreach (var text in box.Query<TextElement>().ToList())
            {
                if (!(text is Label || text is Button) || string.IsNullOrWhiteSpace(text.text) || !Visible(text)) continue;
                var scroll = text.GetFirstAncestorOfType<ScrollView>();
                if (scroll != null && !Contains(box.worldBound, scroll.contentViewport.worldBound))
                    Fail($"{kind} viewport outside sheet: {scroll.contentViewport.worldBound}");
                Rect area = scroll?.contentContainer.worldBound ?? box.worldBound;
                Rect rect = text.worldBound;
                if (scroll != null)
                {
                    Rect viewport = scroll.contentViewport.worldBound;
                    if (!(viewport.height > 0)) Fail($"{kind} has no viewport for {text.text}");
                    area.width = Mathf.Min(area.width, viewport.width);
                }
                if (!(rect.height > 0 && rect.width > 0) || text.isElided || !Contains(area, rect))
                    Fail($"{kind} missing or clipped: {text.text} {rect} / {area}");
                if (text is Label && text.resolvedStyle.whiteSpace == WhiteSpace.NoWrap)
                {
                    var natural = text.MeasureTextSize(text.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    if (natural.x > text.contentRect.width + 1)
                        Fail($"{kind} narrow label: {text.text} needs {natural.x}, has {text.contentRect.width}");
                }
                foreach (var other in lines)
                {
                    if (other.scroll != scroll) continue;
                    Rect b = other.text.worldBound;
                    if (Mathf.Min(rect.xMax, b.xMax) - Mathf.Max(rect.xMin, b.xMin) > 1 &&
                        Mathf.Min(rect.yMax, b.yMax) - Mathf.Max(rect.yMin, b.yMin) > 1)
                        Fail($"{kind} overlapping: {text.text} {rect} / {other.text.text} {b}");
                }
                lines.Add((scroll, text));
            }
            if (lines.Count == 0) Fail($"empty sheet: {kind}");
            if (kind == "end")
            {
                var grid = box.Q("end-statistics");
                var facts = lines.Where(line => grid != null && grid.Contains(line.text)).Select(line => line.text.text).ToArray();
                if (facts.Length != 12 || facts[0] != "MONTHS" || facts[2] != "FAITHFUL" ||
                    (facts[4] != "ALTARS HELD" && facts[4] != "AWARENESS") || facts[6] != "OFFERED" ||
                    facts[8] != "LOST TO HUNTERS" || facts[10] != "DEFENCES RAISED")
                    Fail("missing end statistics: " + string.Join(" / ", facts));
            }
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
                if (screen.Dialogs.IsOpen) SheetText(screen.Dialogs);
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
                    foreach (var button in screen.LayoutBanner.Query<Button>().ToList())
                    {
                        if (!Visible(button)) continue;
                        // Measure snapped pixel edges. At 390/562.5 scale a 44 px span converts back to 43.99999.
                        Rect target = button.worldBound;
                        int width = Mathf.RoundToInt(target.xMax * pixels) - Mathf.RoundToInt(target.xMin * pixels);
                        int height = Mathf.RoundToInt(target.yMax * pixels) - Mathf.RoundToInt(target.yMin * pixels);
                        if (width < 44 || height < 44)
                            Fail($"forecast target below 44 px: {button.name} {button.text} {width}×{height}");
                    }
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
                    // On a phone the first page folds the forecast, and the file settles after the bar shrinks.
                    yield return Frames(Kit.Compact ? 5 : 2);
                    Overlays(screen, id);
                    if (Kit.Compact && game.State.Status != "placing")
                    {
                        if (Visible(screen.Panel.Q("perform-order")))
                            Fail($"file {id} retained another region's confirmation");
                        var orders = screen.Panel.Query<Button>(className: "aw-row").ToList()
                            .Where(b => b.resolvedStyle.display != DisplayStyle.None).ToList();
                        var first = orders.FirstOrDefault();
                        if (orders.SkipWhile(b => !b.ClassListContains("aw-blocked")).Any(b => !b.ClassListContains("aw-blocked")))
                            Fail($"file {id} puts a blocked order before an available order");
                        if (first != null && (!Visible(first) || !Contains(screen.Panel.Q<ScrollView>().contentViewport.worldBound, first.worldBound)))
                            Fail($"file {id} clips first order: {first.name} {first.worldBound} / {screen.Panel.Q<ScrollView>().contentViewport.worldBound}");
                    }
                    if (game.State.Regions[id].Threat != null)
                    {
                        screen.Panel.OpenSection("threat");
                        yield return Frames(2);
                        if (screen.Panel.LayoutContentWidth > screen.Panel.Width + 1) Fail($"threat answers clipped in {id}");
                        if (Kit.Touch && Kit.Compact && screen.Panel.Q<ChoiceRow>() is ChoiceRow first)
                        {
                            var view = screen.Panel.Q<ScrollView>().contentViewport.worldBound;
                            if (!Visible(first) || !Contains(view, first.worldBound) && !Visible(screen.Panel.Q("response-jump")))
                                Fail($"file {id} hides the first response or its jump: {first.worldBound} / {view}");
                            var losses = screen.Panel.Q("threat-losses");
                            if (losses != null && first.worldBound.yMin - losses.worldBound.yMax > 8)
                                Fail($"file {id} leaves blank space above the response jump");
                        }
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
                        if (Visible(screen.Panel.Q("perform-order")))
                            Fail($"file {id} {group.name} retained another tab's confirmation");
                        foreach (string action in group.actions)
                        {
                            if (!screen.Panel.LayoutActionVisible(action)) continue;
                            screen.Panel.LayoutExplain(action);
                            yield return Frames(Kit.Touch && Visible(screen.Panel.Q("perform-order")) ? 4 : 2);
                            Within(screen.Panel, $"file {id} {group.name}/{action}");
                            CheckOrder(screen.Panel, game.State, action);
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
                if (GameEngine.IsActive(game.State) && Notes.HasInquiry(game.State)) kinds.Add("inquiry");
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
                    SheetText(screen.Dialogs);
                    if (kind == "settings" && game.AvailableUiScales().Length > 1)
                    {
                        var sizes = screen.Dialogs.Q("interface-sizes");
                        if (sizes.childCount != game.AvailableUiScales().Length || sizes.Children().Count(b => b.ClassListContains("aw-on")) != 1)
                            Fail("incorrect interface sizes or selection");
                        foreach (var option in sizes.Children())
                            if (Kit.Touch && Mathf.RoundToInt(option.worldBound.height * Kit.PixelScale) < 44)
                                Fail($"interface size below 44 pixels: {option.worldBound}");
                    }
                    if (kind == "chronicle" && screen.Dialogs.Q("chronicle-list") is VisualElement entries && entries.childCount > 0)
                    {
                        var doc = entries.GetFirstAncestorOfType<ScrollView>();
                        doc.verticalScroller.value = doc.verticalScroller.highValue;
                        yield return Frames(2);
                        if (!Contains(doc.contentViewport.worldBound, entries[entries.childCount - 1].worldBound))
                            Fail("chronicle clips its final entry");
                    }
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
                            SheetText(screen.Dialogs);
                        }
                    }
                    screen.Dialogs.Close();
                }
                if (Kit.Touch && Kit.Compact && crowded && game.State.God == OldGods.Cthulhu)
                    yield return EveryOrder(game, screen);
            }
            foreach (string failure in _failures) Debug.Log("LAYOUT_CHECK: " + failure);
            Debug.Log(_failures.Count == 0 ? "LAYOUT_CHECK_PASSED" : $"LAYOUT_CHECK_FAILED {_failures.Count}");
            Application.Quit(_failures.Count == 0 ? 0 : 1);
        }
    }
}
#endif
