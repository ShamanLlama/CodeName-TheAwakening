using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Core.Session;
using Awakening.UI.Map;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>
    /// A chart between the resource bar and the ritual ledger. Dispatches open the relevant
    /// page of a region's file without covering the chart or interrupting the clock.
    /// </summary>
    public sealed class GameScreen : VisualElement
    {
        public readonly float Top = Kit.Compact ? 82 : 94;
        public float Bottom { get; private set; } = Kit.Compact ? 64 : 110;
        /// <summary>Minimum touch target in layout units for at least 44 physical pixels.</summary>
        static float TouchTarget => Kit.Touch ? Mathf.Max(44f, Kit.Physical(44f)) : 0f;
        float DispatchHeight => Kit.Touch ? Mathf.Max(Kit.Compact ? 50 : 60, TouchTarget + 4) : (Kit.Compact ? 46 : 60);
        /// <summary>The brass moulding along the inner edge of each bar.</summary>
        static float Rail => Kit.Compact ? 6 : 9;
        /// <summary>How far the case file's folder and its index tab reach over the desk.</summary>
        const float FolderLip = 14, FolderTab = 58;
        Stack _topBar, _ledger, _riteBox, _wardBox;
        Label _fileNumber;
        Label _wardHead, _wardNote, _riteTermsCaption, _phase, _saveWarning;
        TermGauge _wardGauge;
        readonly GameController _game;
        public readonly WorldMap Map;
        public readonly RegionPanel Panel;
        public readonly Dialogs Dialogs;
        public string Selected = "";

        Label _date, _countdown, _influence, _influenceRate, _dread, _dreadRate, _followers, _talentsNote, _capstoneSub, _tickerHead, _ticker;
        readonly List<IconButton> _speed = new List<IconButton>();
        Button _talents, _capstoneInvoke, _rite, _resetView, _regionsBtn, _concede, _bannerToggle;
        Label _awarenessCaption, _awarenessValue, _sitesCaption, _sitesValue, _bannerHead, _bannerText, _bannerCause, _haltBandText;
        AwarenessGauge _awareness;
        SiteSeals _sites;
        VisualElement _sitesBox, _tickerBox, _riteGroove, _haltBand;
        Stack _capstoneBox;
        string _invokableId = "";
        Stack _threats;
        Stack _dispatchRow;
        Button _inquiry;
        Stack _toasts;
        Stack _banner, _bannerMain, _bannerActions, _bannerHeadRow, _desktopFoot, _prompt;
        Label _ritePhaseAction;
        SiteForecast _siteForecast;
        RiteTimeline _timeline;
        string _deadlineLevel = "calm";
        bool _hasLastReadouts;
        double _lastInfluence, _lastDread, _lastFollowers;
        int _lastAwareness;
        readonly Dictionary<Label, IVisualElementScheduledItem> _pulses = new Dictionary<Label, IVisualElementScheduledItem>();
        readonly Dictionary<Label, Color> _pulseRestColor = new Dictionary<Label, Color>();
        readonly Dictionary<Button, IVisualElementScheduledItem> _rowFlashes = new Dictionary<Button, IVisualElementScheduledItem>();
        readonly Dictionary<VisualElement, IVisualElementScheduledItem> _frameFlashes = new Dictionary<VisualElement, IVisualElementScheduledItem>();
        OrderRipple _orderRipple;
        RiteRule _riteRule;
        bool _bannerExpanded;
        IVisualElementScheduledItem _fileClose;
        Label _measureTitle, _measureSub, _measureDue;
        Stack _goals, _goalsBody;
        string _goalsShown = "";
        Stack _note;
        Label _noteBody;
        string _noteId = "";
        float _noteAt;
        bool _noting;
        string _lastStatus = "";
        string _riteTrack = "";
        bool _layoutPending;
        string _threatsShown = "";
        string _threatsStructure = "";
        bool _threatsInitialized;
        readonly HashSet<string> _seenDispatchIds = new HashSet<string>();
        string _tickerMessage = "";
        float _deferPageUntil;
        bool _wakeHold;
        const float TickerHeight = 24;
        const float HaltBandHeightDesktop = 34;
        const float HaltBandHeightCompact = 28;
        float HaltBandHeight => _haltBand != null && Kit.IsVisible(_haltBand) ? (Kit.Compact ? HaltBandHeightCompact : HaltBandHeightDesktop) : 0f;

        public GameScreen(GameController game)
        {
            _game = game;
            name = "game-screen";
            Kit.Fill(this);
            style.backgroundColor = Palette.Desk;
            Tile(this, "blotter");

            Map = new WorldMap();
            Map.AddToClassList("aw-chart");
            Map.style.position = Position.Absolute;
            Map.style.left = 0;
            Map.style.right = 0;
            Map.style.top = Top + DispatchHeight;
            Map.style.bottom = Bottom + 8;
            Add(Map);
            Map.RegionPressed += Select;
            Map.MarkerPressed += OpenMarker;
            Map.ValePressed += id => OpenDispatch(id, true);
            Map.ViewChanged += OnViewChanged;
            BuildTop();
            BuildBottom();
            BuildOverlays();
            _orderRipple = new OrderRipple();
            Add(_orderRipple);
            Panel = new RegionPanel(game, this);
            BindFile();
            Add(Panel);
            CastShadow();
            Dialogs = new Dialogs(game, this);
            Add(Dialogs);
            // One lamp lights the wood, the chart and every paper on them.
            var lamp = new VisualElement { pickingMode = PickingMode.Ignore, name = "lamp" };
            Kit.Fill(lamp);
            lamp.style.backgroundImage = PaperGrain.Lamp();
            lamp.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            Add(lamp);
            Map.LabelObstacles = VisibleMapOverlays;
            _game.Changed += Refresh;
            _game.Events += OnEvents;
            SheetUI.LegacyNavigation(this);
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                _game.Changed -= Refresh;
                _game.Events -= OnEvents;
                ReleaseWakeHold();
            });
            RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            _lastStatus = game.State.Status;
            _riteTrack = RiteTrackOf(game.State);
            Refresh();
            if (!game.TutorialComplete) OpenDialog("guide");
            else if (game.State.Status == "alignment") OpenDialog("alignment");
            else if (GameEngine.IsOver(game.State)) OpenDialog("end");
        }

        public void Select(string id)
        {
            BlurFocusedHud();
            bool closing = _fileClose != null;
            _fileClose?.Pause();
            _fileClose = null;
            bool opening = Selected == "";
            Selected = id;
            _fileNumber.text = (Array.IndexOf(GameData.RegionIds, id) + 1).ToString();
            // The file slides in while the chart makes room for it; Material.uss times both.
            if (opening && !closing && !Kit.Still) Panel.AddToClassList("aw-file-away");
            Panel.ShowRegion(id);
            if (opening || closing)
            {
                if (Kit.Still) Panel.RemoveFromClassList("aw-file-away");
                else Panel.schedule.Execute(() => Panel.RemoveFromClassList("aw-file-away")).StartingIn(16);
            }
            // Keep the whole world visible beside the panel.
            Map.style.right = Panel.Width + FolderLip;
            if (Kit.Compact && _bannerExpanded)
            {
                // On a phone the file and the forecast do not fit at once: the page just opened wins.
                _bannerExpanded = false;
                Refresh();
            }
            Map.SetState(_game.State, Selected);
            RefreshGoals(_game.State);
            QueueLayout();
        }

        /// <summary>Puts the region's page into a manila folder with a numbered index tab beside the dispatches.</summary>
        void BindFile()
        {
            Kit.Mount(Panel, Stock.Folder);
            Panel.AddToClassList("aw-file");
            var tab = new VisualElement { name = "file-tab", pickingMode = PickingMode.Ignore };
            tab.style.position = Position.Absolute;
            tab.style.left = -FolderTab;
            tab.style.top = Kit.Compact ? 0 : 3;
            tab.style.width = FolderTab - 11;
            tab.style.height = DispatchHeight - 6;
            tab.style.backgroundImage = Kit.Art("tab");
            tab.style.alignItems = Align.Center;
            tab.style.justifyContent = Justify.Center;
            if (!Kit.Compact) tab.Add(Kit.Label("No.", 13, Palette.BrassInk, Fonts.Italic));
            _fileNumber = Kit.Label("", Kit.Compact ? 20 : 24, Palette.BrassInk, Fonts.BodyBold);
            tab.Add(_fileNumber);
            Panel.hierarchy.Insert(0, tab);
        }

        /// <summary>The bar stands proud of the desk: its shadow falls on whatever lies below it.</summary>
        void CastShadow()
        {
            var shadow = new VisualElement { name = "bar-shadow", pickingMode = PickingMode.Ignore };
            shadow.style.position = Position.Absolute;
            shadow.style.left = shadow.style.right = 0;
            shadow.style.top = Top;
            shadow.style.height = 16;
            shadow.style.backgroundImage = Kit.Art("fall");
            shadow.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            Add(shadow);
        }

        static void Tile(VisualElement node, string art)
        {
            node.style.backgroundImage = Kit.Art(art);
            node.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            node.style.backgroundSize = new BackgroundSize(Length.Auto(), Length.Auto());
            node.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left);
            node.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top);
        }

        public void OpenDispatch(string id, bool vale)
        {
            string section = vale ? "vale" : "threat";
            Select(id);
            Panel.OpenSection(section);
            Panel.HoldDispatch(section);
        }

        void OpenMarker(string id, string section)
        {
            if (section == "threat" || section == "vale")
            {
                OpenDispatch(id, section == "vale");
                return;
            }
            Panel.Group = section.ToUpperInvariant();
            Select(id);
        }

        public void Deselect()
        {
            _fileClose?.Pause();
            _fileClose = null;
            bool wasOpen = Selected != "";
            Selected = "";
            Map.style.right = 0;
            Map.SetState(_game.State, Selected);
            RefreshGoals(_game.State);
            if (!wasOpen || Kit.Still)
            {
                Panel.RemoveFromClassList("aw-file-away");
                Panel.ShowRegion("");
            }
            else
            {
                // Slide the file out in step with Material.uss's 180 ms chart widening.
                Panel.AddToClassList("aw-file-away");
                _fileClose = Panel.schedule.Execute(() =>
                {
                    _fileClose = null;
                    if (Selected != "") return;
                    Panel.RemoveFromClassList("aw-file-away");
                    Panel.ShowRegion("");
                }).StartingIn(180);
            }
            QueueLayout();
        }

        public void OpenDialog(string kind) => Dialogs.Open(kind);

        GameState _readState;

        internal void OnRiteBegun()
        {
            Map.Open();
            if (Kit.Still) return;
            // Let the 1.2 s eye-opening shockwave play before I · The Dreams opens over the chart.
            _deferPageUntil = Time.unscaledTime + 1.25f;
            if (!_wakeHold)
            {
                _wakeHold = true;
                _game.Hold();
            }
            schedule.Execute(() =>
            {
                if (_deferPageUntil > 0f && Time.unscaledTime >= _deferPageUntil)
                {
                    _deferPageUntil = 0f;
                    ReleaseWakeHold();
                }
            }).StartingIn(1280);
        }

        void ReleaseWakeHold()
        {
            if (!_wakeHold) return;
            _wakeHold = false;
            _game.Release();
        }

        internal void ShowPendingPage()
        {
            if (_deferPageUntil > 0f)
            {
                if (Time.unscaledTime < _deferPageUntil) return;
                _deferPageUntil = 0f;
                ReleaseWakeHold();
            }
            if (Dialogs.IsOpen || _game.State == null || GameEngine.IsOver(_game.State) || ReferenceEquals(_game.State, _readState)) return;
            _readState = _game.State;
            if (_readState.God.CurrentPage(_readState) != null) OpenDialog("story");
        }

        /// <summary>Brief confirmation where the player acted (chart region + case-file row), off when Kit.Still.</summary>
        internal void ConfirmOrder(string actionId, string regionId)
        {
            if (Kit.Still) return;
            if (!string.IsNullOrEmpty(regionId) && _orderRipple != null)
            {
                Vector2 at = Map.ToScreen(Geo.Anchor(regionId)) + Map.layout.position;
                _orderRipple.Flash(at);
            }
            if (!string.IsNullOrEmpty(actionId) && Panel != null && Selected == regionId)
            {
                Button row = Panel.Q<Button>(actionId) ?? Panel.Q<Button>("answer-" + actionId);
                if (row != null) FlashRow(row);
            }
        }

        void FlashRow(Button row)
        {
            if (_rowFlashes.TryGetValue(row, out IVisualElementScheduledItem prior)) prior.Pause();
            row.AddToClassList("aw-order-done");
            _rowFlashes[row] = row.schedule.Execute(() =>
            {
                row.RemoveFromClassList("aw-order-done");
                _rowFlashes.Remove(row);
            }).StartingIn(240);
        }

        static string RiteTrackOf(GameState s)
        {
            if (s == null || !s.God.Victory.UsesRite || s.Status != "awakening") return "";
            return Forecast.Rite(s).Blockers.Count > 0 ? "halted" : "active";
        }

        /// <summary>Screen shortcuts; returns true when the key was used.</summary>
        public bool HandleKey(KeyCode key, bool shift)
        {
            if (Dialogs.IsOpen) return Dialogs.HandleKey(key);
            switch (key)
            {
                case KeyCode.Escape:
                    if (BlurFocusedHud()) return true;
                    if (Selected != "") Deselect();
                    else OpenDialog("menu");
                    return true;
                case KeyCode.Tab:
                    StepFocus(shift ? -1 : 1);
                    return true;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (ActivateFocusedHud()) return true;
                    return Selected != "" && Panel.HandleKey(key);
                case KeyCode.C:
                    OpenDialog("chronicle");
                    return true;
                case KeyCode.T:
                case KeyCode.D:
                    if (_game.State.Status != "placing") OpenDialog("talents");
                    return true;
                case KeyCode.H:
                    OpenDialog("guide");
                    return true;
                case KeyCode.G:
                    OpenDialog("regions");
                    return true;
                case KeyCode.A:
                    if (Notes.Deadlines(_game.State).Count > 0 || Notes.Herald(_game.State) != null || Notes.HasInquiry(_game.State)) OpenDialog("deadlines");
                    return true;
                case KeyCode.F:
                    if (_game.State.Status == "alignment") OpenDialog("alignment");
                    return true;
                case KeyCode.Equals:
                case KeyCode.Plus:
                case KeyCode.KeypadPlus:
                case KeyCode.Minus:
                case KeyCode.KeypadMinus:
                    bool outwards = key == KeyCode.Minus || key == KeyCode.KeypadMinus;
                    var center = Selected == "" ? Map.contentRect.center : Map.ToScreen(Geo.Anchor(Selected));
                    Map.ZoomAt(Map.contentRect.Contains(center) ? center : Map.contentRect.center, outwards ? .8f : 1.25f);
                    return true;
                case KeyCode.R:
                    Map.ResetView();
                    return true;
                case KeyCode.N:
                    if (_note == null) return false;
                    DismissNote();
                    return true;
                default:
                    return Selected != "" && Panel.HandleKey(key);
            }
        }

        /// <summary>Tab walks regions in map order, then every visible focusable HUD control.</summary>
        void StepFocus(int step)
        {
            var hud = HudControls();
            var focused = panel?.focusController?.focusedElement as VisualElement;
            int hudIndex = focused != null ? hud.IndexOf(focused) : -1;
            var ids = RegionOrder();
            if (hudIndex >= 0)
            {
                int next = hudIndex + step;
                if (next >= 0 && next < hud.Count)
                {
                    hud[next].Focus();
                    return;
                }
                focused.Blur();
                if (ids.Count > 0) Select(step > 0 ? ids[0] : ids[ids.Count - 1]);
                return;
            }
            if (Selected == "" && step < 0 && hud.Count > 0)
            {
                hud[hud.Count - 1].Focus();
                return;
            }
            int at = ids.IndexOf(Selected);
            int nextRegion = at >= 0 ? at + step : (step > 0 ? 0 : ids.Count - 1);
            if (nextRegion >= 0 && nextRegion < ids.Count)
            {
                Select(ids[nextRegion]);
                return;
            }
            if (hud.Count > 0)
            {
                if (Selected != "") Deselect();
                hud[step > 0 ? 0 : hud.Count - 1].Focus();
            }
            else if (ids.Count > 0)
            {
                Select(ids[((nextRegion % ids.Count) + ids.Count) % ids.Count]);
            }
        }

        List<string> RegionOrder()
        {
            GameState s = _game.State;
            var ids = GameData.RegionIds.ToList();
            if (s.Status != "placing")
                ids = ids.Where(id => s.Regions[id].Population.Followers > 0).Concat(ids.Where(id => s.Regions[id].Population.Followers <= 0)).ToList();
            return ids;
        }

        List<VisualElement> HudControls()
        {
            var list = new List<VisualElement>();
            foreach (VisualElement root in new VisualElement[] { _topBar, _dispatchRow, _resetView, _regionsBtn, _goals, _note, _ledger })
            {
                if (root == null || !Kit.IsVisible(root) || root.resolvedStyle.visibility == Visibility.Hidden) continue;
                CollectHudControls(root, list);
            }
            return list;
        }

        static void CollectHudControls(VisualElement node, List<VisualElement> list)
        {
            if (node.style.display == DisplayStyle.None || node.resolvedStyle.visibility == Visibility.Hidden) return;
            if (node.focusable && node.enabledInHierarchy && (node is Button || node.userData is Action))
            {
                list.Add(node);
                return;
            }
            foreach (var child in node.Children()) CollectHudControls(child, list);
        }

        bool ActivateFocusedHud()
        {
            var focused = panel?.focusController?.focusedElement as VisualElement;
            if (focused == null || !HudControls().Contains(focused)) return false;
            if (focused.userData is Action press)
            {
                press();
                return true;
            }
            return false;
        }

        bool BlurFocusedHud()
        {
            var focused = panel?.focusController?.focusedElement as VisualElement;
            if (focused == null || !HudControls().Contains(focused)) return false;
            focused.Blur();
            return true;
        }

        static void MakeFocusable(VisualElement node, Action action)
        {
            node.focusable = true;
            node.userData = action;
        }

        /// <summary>Keeps a brass plate at print height inside a full 44-physical-pixel touch hitbox.</summary>
        static void TouchPlate(Button plate, float faceHeight, float minHeight)
        {
            if (!Kit.Touch || minHeight <= faceHeight) return;
            plate.AddToClassList("aw-plate-touch");
            plate.style.height = plate.style.minHeight = minHeight;
            var face = new VisualElement { name = "plate-face", pickingMode = PickingMode.Ignore };
            face.AddToClassList("aw-plate-face");
            face.style.height = faceHeight;
            var label = new Label(plate.text) { name = "plate-label", pickingMode = PickingMode.Ignore };
            face.Add(label);
            plate.hierarchy.Add(face);
        }

        static void SetPlateText(Button plate, string text)
        {
            plate.text = text;
            Label label = plate.Q<Label>("plate-label");
            if (label != null) label.text = text;
        }

        // --- Layout ------------------------------------------------------------------------

        Stack Bar(bool top)
        {
            var bar = Kit.HBox(Kit.Compact ? 5 : 16);
            bar.name = top ? "top-bar" : "ledger";
            int side = Kit.Compact ? 8 : 20;
            float bottomPad = top ? Rail : (Kit.Compact ? (Kit.Touch ? 2 : 6) : 0);
            float topPad = top ? 0 : Rail;
            Kit.Box(bar, Palette.Walnut, Palette.Groove, 0, new Vector4(side, topPad, side, bottomPad));
            Tile(bar, "wood");
            var rail = new VisualElement { name = "rail", pickingMode = PickingMode.Ignore };
            rail.style.position = Position.Absolute;
            rail.style.left = rail.style.right = 0;
            rail.style.height = Rail;
            Tile(rail, "rail");
            rail.style.backgroundSize = new BackgroundSize(Length.Auto(), Length.Percent(100));
            if (top) rail.style.bottom = 0;
            else rail.style.top = 0;
            bar.hierarchy.Add(rail);
            bar.style.position = Position.Absolute;
            bar.style.left = bar.style.right = 0;
            if (top)
            {
                bar.style.top = 0;
                bar.style.height = Top;
            }
            else
            {
                bar.style.bottom = 0;
                bar.style.minHeight = Kit.Compact ? 0 : Bottom;
                bar.RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            }
            Add(bar);
            return bar;
        }

        // Caption, figure and note share three fixed lines, so every group in the bar sits on the same baselines.
        static float CaptionLine => Kit.Compact ? 23 : 20;
        static float FigureLine => Kit.Compact ? 32 : 37;
        static float NoteLine => Kit.Compact ? 21 : 20;

        static T Line<T>(T node, float height) where T : VisualElement
        {
            node.style.height = height;
            node.style.flexShrink = 0;
            node.style.unityTextAlign = TextAnchor.LowerLeft;
            return node;
        }

        void MakeTipReadout(VisualElement box)
        {
            box.pickingMode = PickingMode.Position;
            box.AddToClassList("aw-tip-tap");
            box.AddToClassList("aw-tip-readout");
            MakeFocusable(box, () => _game.ToggleTooltip(box));
            var frame = new VisualElement { name = "tip-frame", pickingMode = PickingMode.Ignore };
            frame.AddToClassList("aw-tip-frame");
            box.Insert(0, frame);
        }

        (Label value, Label sub) Readout(Stack parent, string caption, Color color, string hint)
        {
            Stack box = Kit.VBox(0);
            box.name = caption.ToLowerInvariant();
            box.style.minWidth = Kit.Compact ? 76 : 118;
            box.tooltip = hint;
            box.Add(Line(Kit.Label(caption.ToUpperInvariant(), Kit.Compact ? 14 : 13, Palette.LampDim, Fonts.TypeBold), CaptionLine));
            Label value = Line(Kit.Label("0", Kit.Compact ? 25 : 29, color, Fonts.BodyBold), FigureLine);
            value.AddToClassList("aw-readout");
            Label sub = Line(Kit.Label("", Kit.Compact ? 17 : 13, Palette.CultBright, Fonts.TypeBold), NoteLine);
            box.Add(value);
            box.Add(sub);
            MakeTipReadout(box);
            parent.Add(box);
            return (value, sub);
        }

        /// <summary>A saw cut in the wood: dark, with the lamp on its far lip.</summary>
        VisualElement Divider(bool ledger = false)
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore, name = "groove" };
            line.style.width = 3;
            line.style.height = Kit.Compact ? (ledger ? 46 : 56) : 66;
            line.style.backgroundColor = Palette.Groove;
            line.style.borderRightWidth = 1;
            line.style.borderRightColor = Palette.GrooveLight;
            line.style.flexShrink = 0;
            return line;
        }

        void BuildTop()
        {
            _topBar = Bar(true);
            var row = _topBar;
            row.style.justifyContent = Justify.SpaceBetween;
            var clock = Kit.VBox(0);
            clock.name = "clock";
            clock.style.minWidth = Kit.Compact ? 86 : 196;
            _phase = Line(Kit.Caption("", Palette.CultBright), CaptionLine);
            _phase.name = "clock-status";
            clock.Add(_phase);
            _date = Line(Kit.Label("", Kit.Compact ? 21 : 29, Palette.Lamp, Fonts.BodyBold), FigureLine);
            clock.Add(_date);
            _saveWarning = Kit.Caption("SAVE FAILED", Palette.DangerBright);
            _saveWarning.name = "save-warning";
            // The third line stays reserved, so the date never moves off the shared baseline.
            var warning = Line(new VisualElement { pickingMode = PickingMode.Ignore }, NoteLine);
            warning.Add(_saveWarning);
            clock.Add(warning);
            row.Add(clock);
            Stack speeds = Kit.HBox(Kit.Touch ? 6 : 4);
            speeds.name = "speeds";
            foreach (var (glyph, hint, speed) in new[] { ("pause", "Pause  (Space)", 0), ("play", "Normal speed  (1)", 1), ("fast", "Double speed  (2)", 2) })
            {
                int targetSpeed = speed;
                Action pickSpeed = () => _game.SetSpeed(targetSpeed);
                var button = new IconButton(glyph, hint, pickSpeed);
                MakeFocusable(button, pickSpeed);
                speeds.Add(button);
                _speed.Add(button);
            }
            row.Add(speeds);
            if (!Kit.Compact) row.Add(Divider());
            (_influence, _influenceRate) = Readout(row, "Influence", Palette.Lamp, "");
            (_dread, _dreadRate) = Readout(row, "Dread", Palette.OmenBright, "");
            _dreadRate.name = "dread-madness-rate";
            _followers = Readout(row, "Followers", Palette.CultBright, "Living devotees sworn to the dreamer across every realm.").value;
            Action openTalents = () => OpenDialog("talents");
            _talents = Kit.Plate("", openTalents);
            _talents.name = "talents-button";
            MakeFocusable(_talents, openTalents);
            _talents.tooltip = "Open the cult's talent tree.  (T)";
            _talentsNote = Line(Kit.Label("", 13, Palette.LampDim, Fonts.TypeBold), NoteLine);
            _talentsNote.name = "talents-note";
            Label talentsCap = Line(Kit.Caption("Talents", Palette.LampDim), CaptionLine);
            VisualElement talents;
            if (Kit.Touch)
            {
                var holder = new VisualElement { name = "talents" };
                holder.style.position = Position.Relative;
                holder.style.height = CaptionLine + FigureLine + NoteLine;
                holder.style.minWidth = Kit.Compact ? 156 : 168;
                holder.style.justifyContent = Justify.Center;
                holder.style.flexShrink = 0;
                _talents.style.minWidth = Kit.Compact ? 156 : 168;
                TouchPlate(_talents, FigureLine, Mathf.Max(66f, TouchTarget));
                holder.Add(_talents);
                talentsCap.style.position = Position.Absolute;
                talentsCap.style.left = 0;
                talentsCap.style.top = 0;
                holder.Add(talentsCap);
                _talentsNote.style.position = Position.Absolute;
                _talentsNote.style.left = 0;
                _talentsNote.style.bottom = 0;
                holder.Add(_talentsNote);
                talents = holder;
            }
            else
            {
                Stack col = Kit.VBox(0);
                col.name = "talents";
                col.Add(talentsCap);
                _talents.style.minWidth = Kit.Compact ? 112 : 158;
                _talents.style.height = _talents.style.minHeight = FigureLine;
                col.Add(_talents);
                col.Add(_talentsNote);
                talents = col;
            }
            if (!Kit.Compact) row.Add(Divider());
            row.Add(talents);

            _capstoneBox = Kit.VBox(0);
            _capstoneBox.name = "capstone-quick";
            _capstoneBox.Add(Line(Kit.Caption("Capstone", Palette.OmenBright), CaptionLine));
            Action openInvoke = () =>
            {
                if (_invokableId != "") Dialogs.OpenInvoke(_invokableId);
            };
            _capstoneInvoke = Kit.Plate("Invoke", openInvoke);
            _capstoneInvoke.name = "ledger-invoke-capstone";
            _capstoneInvoke.AddToClassList("aw-plate--omen");
            MakeFocusable(_capstoneInvoke, openInvoke);
            _capstoneInvoke.style.height = _capstoneInvoke.style.minHeight = FigureLine;
            _capstoneBox.Add(_capstoneInvoke);
            _capstoneSub = Line(Kit.Label("", 13, Palette.OmenBright, Fonts.TypeBold), NoteLine);
            _capstoneBox.Add(_capstoneSub);
            Kit.SetVisible(_capstoneBox, false);
            row.Add(_capstoneBox);
            if (!Kit.Compact) row.Add(Divider());

            Stack awareness = Kit.VBox(0);
            awareness.name = "awareness";
            awareness.tooltip = !_game.State.God.Victory.UsesRite
                ? "Awareness rises with cult growth and open worship. At 100% the network is hunted to extinction."
                : "How widely the cult is known. It rises with your share of mankind, with open worship, and with consecrated sites.\nIt chokes tribute and recruitment. At 100% the network is hunted to extinction.";
            _awarenessCaption = Line(Kit.Label(Kit.Compact ? "AWARENESS" : "WORLD AWARENESS", Kit.Compact ? 14 : 13, Palette.LampDim, Fonts.TypeBold), CaptionLine);
            _awareness = new AwarenessGauge();
            awareness.Add(_awarenessCaption);
            _awarenessValue = Line(Kit.Label("", Kit.Compact ? 25 : 29, Palette.Lamp, Fonts.BodyBold), FigureLine);
            _awarenessValue.name = "awareness-value";
            _awarenessValue.AddToClassList("aw-readout");
            awareness.Add(_awarenessValue);
            awareness.Add(_awareness);
            _awareness.style.marginTop = 3;
            _awareness.style.marginBottom = NoteLine - 15; // The scale stands in the third line.
            MakeTipReadout(awareness);
            row.Add(awareness);

            Action openMenu = () => OpenDialog("menu");
            var menu = new IconButton("menu", "Menu  (Esc)", openMenu);
            MakeFocusable(menu, openMenu);
            row.Add(menu);
            if (Kit.Touch)
            {
                // Keep speed and menu buttons >= 44 physical px while adapting to 1.6x and 2x scales.
                speeds.style.flexShrink = 1;
                float size = Mathf.Max(52f, TouchTarget + 2f);
                foreach (var control in _speed.Append(menu))
                {
                    control.style.width = control.style.height = size;
                    control.style.flexShrink = 1;
                }
            }
            else if (Kit.Compact)
                foreach (var control in _speed.Append(menu)) control.style.width = 42;
        }

        void BuildBottom()
        {
            _ledger = Bar(false);
            Stack sites = Kit.VBox(Kit.Compact ? 0 : 2);
            sites.name = "sites";
            _sitesBox = sites;
            _sitesCaption = Kit.Label("", Kit.Compact ? 12 : 13, Palette.LampDim, Fonts.TypeBold);
            _sites = new SiteSeals();
            if (Kit.Compact) _sites.style.height = 26;
            sites.Add(_sitesCaption);
            Stack sitesRow = Kit.HBox(Kit.Compact ? 6 : 8);
            sitesRow.style.alignItems = Align.Center;
            sitesRow.Add(_sites);
            _sitesValue = Kit.Label("", Kit.Compact ? 20 : 26, Palette.CultBright, Fonts.BodyBold);
            _sitesValue.name = "sites-value";
            sitesRow.Add(_sitesValue);
            Kit.SetVisible(sitesRow, _game.State.God.Victory.UsesRite);
            sites.Add(sitesRow);
            _countdown = Kit.Body("", Kit.Compact ? 13 : 14, Palette.LampDim, Fonts.TypeBold);
            _countdown.style.width = Kit.Compact ? 166 : 267;
            sites.Add(_countdown);
            _ledger.Add(sites);
            _ledger.Add(Divider(true));

            Action openAlignment = () => OpenDialog("alignment");
            _rite = Kit.Plate("Check Final Rite", openAlignment);
            _rite.name = "final-rite";
            if (!Kit.Compact) _rite.AddToClassList("aw-plate--large");
            MakeFocusable(_rite, openAlignment);
            TouchPlate(_rite, Kit.Compact ? 36f : 44f, TouchTarget);
        }

        void BuildOverlays()
        {
            _dispatchRow = Kit.HBox(Kit.Compact ? 6 : 16);
            _dispatchRow.name = "dispatches";
            _dispatchRow.AddToClassList("aw-dispatches");
            _dispatchRow.style.position = Position.Absolute;
            _dispatchRow.style.top = Top;
            _dispatchRow.style.left = _dispatchRow.style.right = 0;
            _dispatchRow.style.height = DispatchHeight;
            _dispatchRow.style.paddingLeft = _dispatchRow.style.paddingRight = Kit.Compact ? 8 : 16;
            Add(_dispatchRow);
            _threats = Kit.HBox(Kit.Compact ? 6 : 12);
            _threats.name = "threat-stack";
            _dispatchRow.Add(_threats);
            Action openInquiry = () => OpenDialog("inquiry");
            _inquiry = Kit.Plate("", openInquiry);
            _inquiry.name = "open-inquiry";
            _inquiry.style.width = 148;
            MakeFocusable(_inquiry, openInquiry);
            TouchPlate(_inquiry, 34f, TouchTarget);
            Kit.SetVisible(_inquiry, false);
            _dispatchRow.Add(_inquiry);
            Stack ticker = Kit.VBox(0);
            _tickerBox = ticker;
            ticker.style.flexGrow = 1;
            ticker.style.flexShrink = 1;
            // Like Godot's expand-fill: the chronicle takes the room left, and its text wraps in it.
            ticker.style.flexBasis = 0;
            ticker.style.minWidth = 0;
            ticker.style.justifyContent = Justify.Center;
            ticker.style.maxHeight = DispatchHeight - 2;
            ticker.style.overflow = Overflow.Hidden;
            ticker.pickingMode = PickingMode.Position;
            ticker.AddToClassList("aw-ticker");
            ticker.tooltip = "Open the chronicle  (C)";
            Action openTicker = () => OpenDialog(_game.State.Status == "placing" ? "guide" : "chronicle");
            MakeFocusable(ticker, openTicker);
            ticker.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0) openTicker();
            });
            _tickerHead = Kit.Caption("", Palette.LampDim);
            _ticker = Kit.Body("", Kit.Compact ? 16 : 17, Palette.Lamp, Fonts.Italic);
            _ticker.style.whiteSpace = WhiteSpace.Normal;
            _ticker.style.maxHeight = TickerHeight;
            _ticker.style.overflow = Overflow.Hidden;
            _ticker.style.textOverflow = TextOverflow.Clip;
            _ticker.RegisterCallback<GeometryChangedEvent>(_ => FitTicker());
            ticker.Add(_tickerHead);
            ticker.Add(_ticker);
            _dispatchRow.Add(ticker);
            _dispatchRow.RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            _measureTitle = HiddenMeasure(Kit.Compact ? 15 : 17, Kit.Compact ? Fonts.TypeBold : Fonts.BodyBold);
            _measureSub = HiddenMeasure(Kit.Compact ? 17 : 13, Kit.Compact ? Fonts.BodyBold : Fonts.TypeBold);
            _measureDue = HiddenMeasure(17, Fonts.TypeBold);
            _dispatchRow.Add(_measureTitle);
            _dispatchRow.Add(_measureSub);
            _dispatchRow.Add(_measureDue);

            _haltBand = new VisualElement { name = "rite-halted-banner", pickingMode = PickingMode.Ignore };
            _haltBand.AddToClassList("aw-halt-band");
            _haltBand.style.position = Position.Absolute;
            _haltBand.style.top = Top + DispatchHeight;
            _haltBand.style.left = _haltBand.style.right = 0;
            _haltBand.style.height = Kit.Compact ? HaltBandHeightCompact : HaltBandHeightDesktop;
            _haltBand.style.flexDirection = FlexDirection.Row;
            _haltBand.style.alignItems = Align.Center;
            _haltBand.style.justifyContent = Justify.Center;
            _haltBand.style.paddingLeft = _haltBand.style.paddingRight = Kit.Compact ? 8 : 16;
            _haltBandText = Kit.Label("", Kit.Compact ? 13 : 15, Palette.Lamp, Fonts.TypeBold);
            _haltBandText.name = "rite-halted-banner-text";
            _haltBand.Add(_haltBandText);
            Kit.SetVisible(_haltBand, false);
            Add(_haltBand);

            _toasts = Kit.VBox(6);
            _toasts.style.position = Position.Absolute;
            _toasts.style.top = Top + DispatchHeight + 12;
            _toasts.style.width = 600;
            _toasts.style.left = new StyleLength(new Length(50, LengthUnit.Percent));
            _toasts.style.translate = new Translate(-300, 0);
            _toasts.pickingMode = PickingMode.Ignore;
            Add(_toasts);

            // The ritual timetable and rite margin band: compact when calm, louder as margin shrinks.
            _banner = Kit.VBox(Kit.Compact ? 1 : 4);
            _banner.name = "rite-banner";
            _banner.style.flexGrow = 1;
            _banner.style.flexBasis = 0;
            _banner.style.minWidth = 0;
            _banner.style.paddingTop = _banner.style.paddingBottom = Kit.Compact ? 0 : 5;
            _banner.pickingMode = PickingMode.Position;
            Stack bannerTop = null;
            if (Kit.Compact)
            {
                bannerTop = Kit.HBox(8);
                bannerTop.style.alignItems = Align.Center;
                _bannerMain = Kit.VBox(1);
                _bannerMain.style.flexGrow = 1;
                _bannerMain.style.flexBasis = 0;
                _bannerMain.style.minWidth = 0;
                bannerTop.Add(_bannerMain);
                // Keep touch buttons beside the timetable so a 44-px target neither adds a row nor narrows site chips.
                _bannerActions = Kit.VBox(2);
                _bannerActions.style.flexShrink = 0;
                _bannerActions.style.justifyContent = Justify.Center;
                _banner.Add(bannerTop);
            }
            else
            {
                _bannerMain = _banner;
            }
            _bannerHeadRow = Kit.HBox(Kit.Compact ? 8 : 10);
            _bannerHeadRow.style.alignItems = Align.Center;
            if (Kit.Compact) _bannerHeadRow.style.marginBottom = 3;
            _bannerHead = Kit.Label("", Kit.Compact ? 14 : 19, Palette.WarnBright, Fonts.BodyBold);
            _bannerHead.style.whiteSpace = WhiteSpace.Normal;
            _bannerHead.style.flexGrow = 0;
            _bannerHead.style.flexShrink = 1;
            _bannerHead.style.unityTextAlign = TextAnchor.MiddleLeft;
            _ritePhaseAction = Kit.Body("", Kit.Compact ? 12 : 14, Palette.Brass, Fonts.TypeBold);
            _ritePhaseAction.name = "rite-phase-action";
            Kit.SetVisible(_ritePhaseAction, false);
            Action concedeAction = () => OpenDialog("concede");
            _concede = Kit.Plate("Let the stars pass", concedeAction);
            _concede.AddToClassList("aw-plate--danger");
            _concede.name = "concede-button";
            MakeFocusable(_concede, concedeAction);
            TouchPlate(_concede, 34f, TouchTarget);
            _concede.tooltip = "End this run as a loss now that the final rite can no longer finish.";
            Kit.SetVisible(_concede, false);
            Action toggleBanner = () =>
            {
                _bannerExpanded = !_bannerExpanded;
                _game.Sfx.Play("click");
                Refresh();
            };
            _bannerToggle = Kit.Plate("Forecast", toggleBanner);
            _bannerToggle.name = "rite-forecast-toggle";
            MakeFocusable(_bannerToggle, toggleBanner);
            TouchPlate(_bannerToggle, 34f, TouchTarget);
            Kit.SetVisible(_bannerToggle, false);
            _bannerHeadRow.Add(_bannerHead);
            if (Kit.Compact)
            {
                _ritePhaseAction.style.flexShrink = 1;
                _bannerHeadRow.Add(_ritePhaseAction);
                _bannerActions.Add(_concede);
                _bannerActions.Add(_bannerToggle);
            }
            else
            {
                _ritePhaseAction.style.marginLeft = 18;
                _ritePhaseAction.style.flexShrink = 1;
                _bannerHeadRow.Add(_ritePhaseAction);
                _bannerHeadRow.Add(Kit.Spacer());
                _bannerHeadRow.Add(_concede);
                _bannerHeadRow.Add(_bannerToggle);
            }
            _bannerMain.Add(_bannerHeadRow);
            // During the final rite the almanac rule becomes the engraved rite rule across its three phases.
            _riteRule = new RiteRule();
            _riteRule.tooltip = "Final rite progress across its three phases: The Dreams, The Breach, and The Waking.";
            Kit.SetVisible(_riteRule, false);
            _bannerMain.Add(_riteRule);
            _bannerCause = Kit.Body("", Kit.Compact ? 13 : 15, Palette.DangerBright, Fonts.BodyBold);
            _bannerCause.name = "rite-doomed-cause";
            Kit.SetVisible(_bannerCause, false);
            _bannerMain.Add(_bannerCause);
            _siteForecast = new SiteForecast(Refresh, id => OpenMarker(id, "rites"));
            _timeline = _siteForecast.Q<RiteTimeline>("rite-timeline");
            if (_timeline != null) _timeline.Changed += UpdateCountdownVisibility;
            if (!Kit.Compact)
            {
                // On desktop, pair the margin readout beside the site chips during the final rite so the taller brass rule keeps the ledger low.
                Label marginLine = _siteForecast.Q<Label>("rite-margin-line");
                VisualElement chips = _siteForecast.Q("rite-margin-sites");
                if (marginLine != null && chips != null)
                {
                    int insertAt = _siteForecast.IndexOf(marginLine);
                    marginLine.RemoveFromHierarchy();
                    chips.RemoveFromHierarchy();
                    _desktopFoot = Kit.VBox(4);
                    _desktopFoot.Add(marginLine);
                    _desktopFoot.Add(chips);
                    _siteForecast.Insert(insertAt, _desktopFoot);
                }
            }
            _bannerMain.Add(_siteForecast);
            _bannerText = Kit.Body("", Kit.Compact ? 14 : 15, Palette.LampDim);
            _bannerText.name = "rite-forecast-text";
            Kit.SetVisible(_bannerText, !Kit.Compact);
            _bannerMain.Add(_bannerText);
            if (Kit.Compact)
            {
                bannerTop.Add(_bannerActions);
                // Let site chips and their pinned detail span the full banner width below Forecast/Concede.
                VisualElement chips = _siteForecast.Q("rite-margin-sites");
                if (chips != null)
                {
                    chips.RemoveFromHierarchy();
                    _banner.Add(chips);
                }
                VisualElement detail = _siteForecast.Q("rite-site-detail");
                if (detail != null)
                {
                    detail.RemoveFromHierarchy();
                    _banner.Add(detail);
                }
            }
            _banner.tooltip = "Ritual timetable and rite margin";
            _ledger.Add(_banner);
            // Altars, then the time left, then what the rite asks for.
            _riteGroove = Divider(true);
            _ledger.Add(_riteGroove);
            _riteBox = Kit.VBox(Kit.Compact ? 1 : 2);
            _riteBox.name = "rite-terms";
            _riteBox.style.minWidth = Kit.Compact ? 126 : 224;
            if (Kit.Compact)
            {
                // Place rite Dread and Ward in the right column so phone screens keep a clear three-part ledger.
                _riteTermsCaption = Kit.Caption("Final rite", Palette.LampDim);
                _riteTermsCaption.name = "rite-terms-caption";
                _riteBox.Add(_riteTermsCaption);
                Label dreadBadge = _siteForecast.Q<Label>("rite-margin-dread");
                if (dreadBadge != null)
                {
                    dreadBadge.RemoveFromHierarchy();
                    dreadBadge.style.fontSize = 15;
                    dreadBadge.style.marginLeft = 0;
                    _riteBox.Add(dreadBadge);
                }
                _riteBox.Add(_siteForecast.DreadGauge);
            }
            else
            {
                _riteBox.Add(_siteForecast.Terms);
            }
            _wardBox = Kit.VBox(Kit.Compact ? 1 : 2);
            _wardBox.name = "ward";
            _wardBox.pickingMode = PickingMode.Position;
            _wardBox.AddToClassList("aw-ward");
            _wardBox.AddToClassList("aw-tip-tap");
            MakeFocusable(_wardBox, () => _game.ToggleTooltip(_wardBox));
            _wardHead = Kit.Label("", Kit.Compact ? 13 : 14, Palette.CultBright, Fonts.TypeBold);
            _wardBox.Add(_wardHead);
            _wardGauge = new TermGauge(Kit.Compact ? 6f : 7f, 4);
            _wardGauge.name = "ward-gauge";
            _wardBox.Add(_wardGauge);
            if (!Kit.Compact)
            {
                _wardNote = Kit.Label("", 14, Palette.LampDim, Fonts.Italic);
                _wardBox.Add(_wardNote);
            }
            _riteBox.Add(_wardBox);
            _riteBox.Add(_rite);
            _ledger.Add(_riteBox);
            _banner.RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());

            // Before the first cell the ledger has no timetable. Keep every shore visible.
            _prompt = Kit.VBox(3);
            _prompt.name = "foundation-prompt";
            _prompt.style.flexGrow = 1;
            _prompt.style.flexBasis = 0;
            _prompt.Add(Kit.Body("Choose a region for your first cell", Kit.Compact ? 19 : 25, Palette.CultBright, Fonts.Display));
            if (_game.State.God.Victory.UsesRite)
                _prompt.Add(Kit.Body("Smaller regions need fewer followers to sustain a ritual site.", 16, Palette.Lamp));
            _ledger.Add(_prompt);

            _goals = Kit.Panel(Palette.PaperLight, Palette.PaperEdge, new Vector4(12, 9, 12, 10), 0.1f, 3);
            _goals.name = "first-run-goals";
            _goals.style.borderLeftWidth = 4;
            _goals.style.position = Position.Absolute;
            _goalsBody = Kit.VBox(3);
            _goals.Add(_goalsBody);
            _goals.style.visibility = Visibility.Hidden;
            Kit.SetVisible(_goals, false);
            _goals.RegisterCallback<GeometryChangedEvent>(_ => { QueueLayout(); Map.RefreshLabels(); });
            Add(_goals);

            Action resetView = () =>
            {
                _game.Sfx.Play("click");
                Map.ResetView();
            };
            _resetView = Kit.Plate("Full chart", resetView);
            MakeFocusable(_resetView, resetView);
            TouchPlate(_resetView, 34f, TouchTarget);
            _resetView.tooltip = "Restore the whole chart  (R)";
            _resetView.style.position = Position.Absolute;
            _resetView.RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            Kit.SetVisible(_resetView, false);
            Add(_resetView);

            Action openRegions = () =>
            {
                _game.Sfx.Play("click");
                OpenDialog("regions");
            };
            _regionsBtn = Kit.Plate("Regions", openRegions);
            _regionsBtn.name = "regions-shortcut";
            MakeFocusable(_regionsBtn, openRegions);
            TouchPlate(_regionsBtn, 34f, TouchTarget);
            _regionsBtn.tooltip = "Open the list of regions  (G)";
            _regionsBtn.style.position = Position.Absolute;
            _regionsBtn.RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            Kit.SetVisible(_regionsBtn, Kit.Touch);
            Add(_regionsBtn);
        }

        void QueueLayout()
        {
            if (_layoutPending) return;
            _layoutPending = true;
            schedule.Execute(() =>
            {
                _layoutPending = false;
                LayoutOverlays();
            });
        }

        /// <summary>Reserve the dispatch row and the ledger before placing notes on the chart.</summary>
        void LayoutOverlays()
        {
            Rect screen = contentRect;
            if (screen.width <= 0 || _banner == null) return;
            float gap = Kit.Compact ? 8 : 12;
            if (_ledger.layout.height > 0) Bottom = Mathf.Ceil(_ledger.layout.height);
            float width = screen.width - (Selected == "" ? 0 : Panel.Width);
            _dispatchRow.style.right = screen.width - width + (Selected == "" ? 0 : FolderTab);
            float haltH = HaltBandHeight;
            float top = Top + DispatchHeight + haltH;
            if (_haltBand != null)
            {
                _haltBand.style.top = Top + DispatchHeight;
                _haltBand.style.right = Selected == "" ? 0 : Panel.Width + FolderLip;
            }
            Map.style.top = top;
            Panel.style.bottom = Map.style.bottom = Bottom;
            _toasts.style.top = top + 12;
            _toasts.style.width = Mathf.Min(600, width - 2 * gap);
            _toasts.style.left = width / 2;
            _toasts.style.translate = new Translate(-Mathf.Min(600, width - 2 * gap) / 2, 0);
            RebuildThreats(_game.State, DispatchWidth);
            if (Selected != "") width -= FolderLip;
            FitTicker();
            var area = new Rect(gap, top + gap, width - gap * 2, screen.height - top - Bottom - gap * 2);
            Vector2 regSize = _regionsBtn != null && Kit.IsVisible(_regionsBtn) ? _regionsBtn.layout.size : Vector2.zero;
            bool hasReg = _regionsBtn != null && Kit.IsVisible(_regionsBtn) && regSize.x > 0 && regSize.y > 0;
            if (_regionsBtn != null && Kit.IsVisible(_regionsBtn))
            {
                _regionsBtn.style.right = screen.width - area.xMax;
                _regionsBtn.style.top = area.y;
            }
            var regRect = hasReg ? new Rect(area.xMax - regSize.x, area.y, regSize.x, regSize.y) : Rect.zero;
            Vector2 button = Kit.IsVisible(_resetView) ? _resetView.layout.size : Vector2.zero;
            bool hasReset = Kit.IsVisible(_resetView) && button.x > 0 && button.y > 0;
            float resetOffset = hasReg ? regSize.x + 8f : 0f;
            _resetView.style.right = screen.width - area.xMax + resetOffset;
            _resetView.style.top = area.y;
            float topButtonsH = Mathf.Max(hasReset ? button.y : 0f, hasReg ? regSize.y : 0f);
            float belowButton = area.y + (topButtonsH > 0f ? topButtonsH + 8f : 0f);
            var resetRect = hasReset ? new Rect(area.xMax - resetOffset - button.x, area.y, button.x, button.y) : Rect.zero;
            bool Blocked(Rect rect)
            {
                if (rect.width <= 0 || rect.height <= 0 || float.IsNaN(rect.width) || float.IsNaN(rect.height)) return true;
                if (rect.yMax > area.yMax || rect.yMin < area.y || rect.xMin < area.x || rect.xMax > area.xMax) return true;
                Rect padded = Draw2D.Grow(rect, 2f);
                if (hasReset && padded.Overlaps(resetRect)) return true;
                if (hasReg && padded.Overlaps(regRect)) return true;
                return false;
            }
            Rect noteRect = Rect.zero;
            bool noteShown = false;
            if (_note != null && Kit.IsVisible(_note))
            {
                var noteSize = new Vector2(_note.resolvedStyle.width, _note.layout.height);
                var spot = new Rect(new Vector2(area.x, area.yMax - noteSize.y), noteSize);
                if (!Kit.Compact && spot.Overlaps(Sleeper)) spot.y = area.y;
                if (Kit.Compact || Blocked(spot)) spot.position = new Vector2(area.xMax - noteSize.x, belowButton);
                noteShown = !Blocked(spot) && (!_urgent || _noteId == "threat");
                _note.style.visibility = noteShown ? Visibility.Visible : Visibility.Hidden;
                if (noteShown)
                {
                    noteRect = Draw2D.Grow(spot, 2f);
                    if (!_game.HintSeen(_noteId))
                    {
                        _noting = true;
                        _game.MarkHint(_noteId);
                        _noting = false;
                    }
                    _note.style.left = spot.x;
                    _note.style.top = spot.y;
                }
            }
            if (_goals != null && Kit.IsVisible(_goals))
            {
                if (_urgent)
                {
                    _goals.style.visibility = Visibility.Hidden;
                }
                else
                {
                    var goalsSize = new Vector2(_goals.resolvedStyle.width, _goals.layout.height);
                    bool GoalsFit(Rect rect) => !Blocked(rect) && (!noteShown || !Draw2D.Grow(rect, 2f).Overlaps(noteRect));
                    // Open sea first: the empty corner under Alaska, then the upper edge of the chart.
                    var corner = new Rect(new Vector2(area.x, area.yMax - goalsSize.y), goalsSize);
                    var east = new Rect(new Vector2(area.xMax - goalsSize.x, belowButton), goalsSize);
                    var north = new Rect(area.position, goalsSize);
                    bool folded = Selected != "";
                    Rect chosen = folded ? north : corner.Overlaps(Sleeper) ? east : corner;
                    bool goalsShown = GoalsFit(chosen);
                    foreach (Rect next in new[] { east, corner, new Rect(new Vector2(east.x, noteRect.yMax + 6), goalsSize) })
                    {
                        if (goalsShown) break;
                        chosen = next;
                        goalsShown = GoalsFit(chosen);
                    }
                    _goals.style.visibility = goalsShown ? Visibility.Visible : Visibility.Hidden;
                    if (goalsShown)
                    {
                        _goals.style.left = chosen.x;
                        _goals.style.top = chosen.y;
                    }
                }
            }
            Map.RefreshLabels();
            Map.schedule.Execute(Map.RefreshLabels);
        }

        // The dispatches stop short of the open file's index tab.
        float DispatchWidth => contentRect.width - (Selected == "" ? 0 : Panel.Width + FolderTab);

        /// <summary>The eye of R'lyeh and its inscription, in this screen's units. Notes keep off it.</summary>
        Rect Sleeper
        {
            get
            {
                float radius = Mathf.Clamp(Map.contentRect.height * 0.115f, 14f, 78f);
                Vector2 at = Map.ToScreen(Geo.Project(-126.72, -47.15)) + Map.layout.position;
                return new Rect(at.x - radius * 1.05f, at.y - radius * 3, radius * 2.1f, radius * 3 + 24);
            }
        }

        internal IEnumerable<VisualElement> VisibleMapOverlays()
        {
            yield return _dispatchRow;
            yield return _haltBand;
            yield return _note;
            yield return _goals;
            yield return _resetView;
            yield return _regionsBtn;
            if (Selected != "") yield return Panel;
        }

        public void SetModalOpen(bool open)
        {
            GameState s = _game.State;
            if (s != null)
            {
                bool unsaved = _game.Blocked && !string.IsNullOrEmpty(_game.StorageNotice);
                bool held = open || Panel != null && Panel.HeldDispatch != "";
                _phase.text = s.Status == "placing" ? "FOUNDATION" : GameEngine.IsOver(s) ? "ARCHIVE" :
                    s.Speed == 0 || held ? "PAUSED" : s.Speed == 1 ? "▶  1×" : "▶▶  2×";
                Kit.SetVisible(_saveWarning, unsaved);
                // An open sheet or dispatch holds the clock, so pause is the key that is down.
                bool runs = s.Status != "placing" && !GameEngine.IsOver(s);
                for (int i = 0; i < _speed.Count; i++) _speed[i].Active = runs && (held ? 0 : s.Speed) == i;
                _phase.parent.tooltip = unsaved ? _game.StorageNotice : "";
            }
            _banner.style.visibility = open ? Visibility.Hidden : Visibility.Visible;
            if (_haltBand != null) _haltBand.style.visibility = open ? Visibility.Hidden : Visibility.Visible;
            QueueLayout();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal VisualElement LayoutTopBar => _topBar;
        internal (VisualElement node, string name)[] LayoutOverlaysToCheck => new[]
        {
            ((VisualElement)_banner, "timetable"), ((VisualElement)_note, "note"),
            ((VisualElement)_goals, "first-run goals"),
            ((VisualElement)_resetView, "whole-world button"), ((VisualElement)_regionsBtn, "regions button"),
            ((VisualElement)_dispatchRow, "dispatches"),
        };
        internal VisualElement LayoutDispatches => _dispatchRow;
        internal VisualElement LayoutLedgerBar => _ledger;
        internal Label LayoutTicker => _ticker;
        internal void LayoutSetTicker(LogEntry entry) => SetTicker(entry);
        internal VisualElement LayoutBanner => _banner;
        internal string LayoutCountdown => _countdown.text;
        internal void ExpandLayoutTimetable()
        {
            _bannerExpanded = true;
            Kit.SetVisible(_bannerText, true);
        }
#endif

        void OnViewChanged(bool freeView)
        {
            Kit.SetVisible(_resetView, freeView);
            QueueLayout();
        }

        // --- Refresh -----------------------------------------------------------------------

        public void Refresh()
        {
            if (_game.State == null) return;
            GameState s = _game.State;
            Map.SetState(s, Selected);
            bool placing = s.Status == "placing";
            bool over = GameEngine.IsOver(s);
            int month = s.ElapsedMonths;
            _date.text = Kit.Compact ? Format.DateShort(month) : Format.Date(month);
            // One clock: the deadline that matters now. Funding the sites comes due before the alignment.
            (string deadline, string deadlineLevel) = Notes.NextDeadline(s);
            _deadlineLevel = deadlineLevel;
            switch (s.Status)
            {
                case "placing":
                    _countdown.text = Kit.Compact && s.God.Victory.UsesRite
                        ? $"FUND {Balance.RequiredSites} ALTARS\nWITHIN {GameEngine.LatestSiteStart(s)}\u00a0MO"
                        : deadline;
                    break;
                case "playing": _countdown.text = deadline; break;
                case "alignment":
                case "awakening":
                    _countdown.text = Kit.Compact
                        ? $"{Math.Max(0, Balance.Deadline - month)}\u00a0MO LEFT"
                        : "ALIGNMENT · " + Format.Months(Balance.Deadline - month).ToUpperInvariant() + " LEFT";
                    break;
                default: _countdown.text = s.Status == "won" ? s.God.Name.ToUpperInvariant() + " AWAKENS" : "THE ARCHIVE CLOSES"; break;
            }
            bool usesRite = s.God.Victory.UsesRite;
            RiteStatus riteStatus = usesRite ? Forecast.Rite(s) : null;
            bool riteHalted = usesRite && s.Status == "awakening" && riteStatus.Blockers.Count > 0;
            Map.SetHalted(riteHalted);
            string riteNow = usesRite && s.Status == "awakening" ? (riteHalted ? "halted" : "active") : "";
            if (_riteTrack == "active" && riteNow == "halted")
            {
                _game.Sfx.Play("halt");
                if (_game.Music != null) _game.Music.Duck();
                // The first halt of a run stops the clock: the months lost to it can cost the game.
                // Next frame, because changing speed redraws this screen.
                if (!_game.HaltPaused)
                {
                    _game.HaltPaused = true;
                    schedule.Execute(() => { if (GameEngine.IsActive(s)) _game.Session.SetSpeed(0); });
                }
            }
            _riteTrack = riteNow;
            if (_haltBand != null)
            {
                Kit.SetVisible(_haltBand, riteHalted);
                if (riteHalted)
                {
                    int left = Math.Max(0, Balance.Deadline - month);
                    _haltBandText.text = Kit.Compact
                        ? $"◆ RITE HALTED · RESTORE 3 ALTARS · {left} MO LEFT"
                        : $"◆ RITE HALTED — {Format.Months(left).ToUpperInvariant()} LEFT IN ALIGNMENT · RESTORE THREE STANDING ALTARS TO RESUME";
                }
            }
            // The deadline brightens as it nears: amber when tight, red when doomed or halted, verdigris once aligned.
            bool playing = s.Status == "playing";
            _countdown.style.color = riteHalted || (s.Status != "won" && deadlineLevel == "doomed") ? Palette.DangerBright
                : s.Status == "alignment" || s.Status == "awakening" || s.Status == "won" ? Palette.CultBright
                : playing && deadlineLevel == "tight" ? Palette.WarnBright : Palette.LampDim;
            _countdown.tooltip = usesRite && (s.Status == "playing" || s.Status == "placing")
                ? $"The stars align from {Format.Date(Balance.PreparationMonths)} to {Format.Date(Balance.Deadline)}. Each unhallowed site requires {Format.Months(GameEngine.SiteMonths(s))} of consecration and must be raised beforehand."
                : "";
            if (s.Status == "awakening")
            {
                string phase = s.Progress is CthulhuProgress ? Stories.PhaseName(s) : "FINAL RITE";
                _countdown.text = Kit.Compact
                    ? (riteHalted ? $"CLOSES {Format.DateShort(Balance.Deadline).ToUpperInvariant()}" : $"{Math.Max(0, Balance.Deadline - month)}\u00a0MO LEFT")
                    : riteHalted
                        ? $"CLOSES {Format.DateShort(Balance.Deadline).ToUpperInvariant()}"
                        : $"{phase} · CLOSES {Format.DateShort(Balance.Deadline).ToUpperInvariant()}";
            }
            foreach (IconButton key in _speed) key.SetEnabled(!placing && !over);

            _influence.text = Format.Count(s.Influence);
            double upkeep = Derived.SiteUpkeep(s);
            double net = Derived.NetInfluencePerMonth(s);
            _influenceRate.text = Format.Rate(net) + (Kit.Compact ? " / MO" : " / MONTH");
            _influence.parent.tooltip = !usesRite ? "Tribute gathered each month by your faithful. Spend it on orders and talents."
                : $"Tribute gathered each month by your faithful{(upkeep > 0 ? $", less {Js.Num(upkeep)} for altar upkeep" : "")}.\nSpent on every worldly design. Keep a reserve for when the stars align.";
            _influenceRate.style.color = net < 0 ? Palette.DangerBright : Palette.CultBright;
            _dread.text = Format.Count(s.Dread);
            double madDread = Js.RoundHalfUp((GameEngine.MadnessDreadTotal(s) + (s.Progress is CthulhuProgress ? Stories.ProphetDread(s) : 0)) * 10) / 10;
            if (madDread > 0)
            {
                string rateNum = Js.Num(madDread);
                _dreadRate.text = Kit.Compact ? $"+{rateNum} / MO" : $"+{rateNum} / MONTH";
                _dreadRate.style.color = Palette.OmenBright;
                _dread.parent.tooltip = $"The dark currency of the rites. Madness and prophets currently yield +{rateNum} Dread/month.\nAlso reaped from sacrifice and omens. Sites demand 60, 100, and 160. The final rite demands 100.";
            }
            else
            {
                _dreadRate.text = "";
                _dreadRate.style.color = Palette.LampDim;
                _dread.parent.tooltip = $"The dark currency of the rites, distilled from sacrifice, regional Madness (Madness/{Js.Num(Balance.MadnessDreadDivisor)}/month), and omens.\nSites demand 60, 100, and 160. The final rite demands 100.";
            }
            if (!usesRite) _dread.parent.tooltip = $"Sacrifices, omens and Madness yield Dread. Each cell generates Madness/{Js.Num(Balance.MadnessDreadDivisor)} Dread per month.";
            double totalFollowers = Derived.TotalFollowers(s);
            _followers.text = Format.Count(totalFollowers);
            RefreshTalents(s, placing, over);
            if (Kit.Compact && _invokableId != "")
            {
                _talentsNote.text = "INVOKE READY";
                _talentsNote.style.color = Palette.OmenBright;
            }

            LogEntry last = s.Log.Count > 0 ? s.Log[s.Log.Count - 1] : null;
            SetTicker(last);

            _awareness.Value = s.Awareness;
            int awarenessPct = (int)Math.Floor(s.Awareness);
            _awarenessCaption.style.color = s.Awareness >= 60 ? Palette.DangerBright : Palette.LampDim;
            _awarenessValue.text = awarenessPct + "%";
            Color awarenessColor = s.Awareness >= 60 ? Palette.DangerBright : Palette.Lamp;
            _awarenessValue.style.color = awarenessColor;
            PulseChangedReadouts(s.Influence, s.Dread, totalFollowers, awarenessPct, awarenessColor);

            if (usesRite) RefreshRiteLedger(s, riteStatus, riteHalted, placing, over);
            else RefreshObjective(s, over);
            UpdateCountdownVisibility();
            SetModalOpen(Dialogs != null && Dialogs.IsOpen);
            Kit.SetVisible(_prompt, placing);
            RebuildThreats(s, DispatchWidth);
            if (Selected != "") Panel.Refresh();
            RefreshGoals(s);
            RefreshNote(s);
            QueueLayout();

            if (s.Status != _lastStatus)
            {
                _lastStatus = s.Status;
                if (s.Status == "alignment") OpenDialog("alignment");
                else if (GameEngine.IsOver(s)) OpenDialog("end");
            }
        }

        void RefreshObjective(GameState s, bool over)
        {
            string goal = s.God.Victory.Goal(s);
            _sitesCaption.text = s.God.Name.ToUpperInvariant();
            _sitesBox.tooltip = _banner.tooltip = s.God.Victory.Title;
            Kit.SetVisible(_riteBox, false);
            Kit.SetVisible(_riteGroove, false);
            Kit.SetVisible(_siteForecast, false);
            Kit.SetVisible(_riteRule, false);
            Kit.SetVisible(_ritePhaseAction, false);
            Kit.SetVisible(_bannerText, false);
            Kit.SetVisible(_banner, !over);
            bool canConcede = GameEngine.CanConcede(s);
            _bannerHead.text = goal;
            _bannerHead.style.color = canConcede ? Palette.DangerBright : Palette.CultBright;
            Kit.SetVisible(_concede, canConcede);
            if (_bannerActions != null) Kit.SetVisible(_bannerActions, canConcede);
            SetPlateText(_concede, "Concede");
            _concede.tooltip = "End this chronicle in defeat.";
        }

        void RefreshRiteLedger(GameState s, RiteStatus riteStatus, bool riteHalted, bool placing, bool over)
        {
            int ready = Derived.ReadySites(s);
            _sites.State = s;
            bool inRite = s.Status == "awakening";
            string sitesTitle = inRite ? "FINAL RITE" : "SITES READY";
            string sitesCount = inRite ? $"{riteStatus.Progress}/{riteStatus.Required}" : $"{ready}/{Balance.RequiredSites}";
            _sitesCaption.text = sitesTitle;
            _sitesCaption.style.color = riteHalted ? Palette.DangerBright : Palette.LampDim;
            _sitesValue.text = sitesCount;
            _sitesValue.style.color = riteHalted ? Palette.DangerBright : ready > 0 || inRite ? Palette.CultBright : Palette.Lamp;
            RitualForecast forecast = Forecast.Ritual(s);
            string forecastCopy = s.Status == "alignment" && ready >= Balance.RequiredSites && s.Dread < Balance.FinalDread
                ? Prose.AwakeningReason(s) : Prose.ForecastText(forecast.Message);
            string seal = over ? "" : Containment.Report(s);
            if (seal != "") forecastCopy += "\n" + seal;
            _sitesBox.tooltip = riteHalted
                ? "RITE HALTED — " + Notes.RiteHaltedSummary(riteStatus) + "\n" + forecastCopy
                : forecastCopy;
            RefreshRite(s);
            bool showWard = s.Status == "playing" && s.Progress is CthulhuProgress;
            Kit.SetVisible(_wardBox, showWard);
            bool terms = s.Status == "alignment" || s.Status == "playing";
            Kit.SetVisible(_riteBox, terms);
            Kit.SetVisible(_riteGroove, terms);
            if (_riteTermsCaption != null) Kit.SetVisible(_riteTermsCaption, s.Status == "playing");
            if (s.Progress is CthulhuProgress dreams)
            {
                bool complete = dreams.Ward >= Deep.WardMonths;
                int need = Deep.WardMonths - dreams.Ward;
                int prepLeft = Math.Max(0, Balance.PreparationMonths - s.ElapsedMonths);
                bool tooLate = !complete && prepLeft < need;
                Color wardColor = complete ? Palette.CultBright : tooLate ? Palette.WarnBright : ready > 0 ? Palette.CultBright : Palette.LampDim;
                _wardHead.text = Kit.Compact
                    ? $"WARD {dreams.Ward}/{Deep.WardMonths} MO"
                    : complete ? $"WARD · {dreams.Ward}/{Deep.WardMonths} MO · READY"
                    : ready > 0 && !tooLate ? $"WARD · {dreams.Ward}/{Deep.WardMonths} MO (+1/MO)"
                    : $"WARD · {dreams.Ward}/{Deep.WardMonths} MO";
                _wardHead.style.color = wardColor;
                _wardGauge.Set(dreams.Ward, Deep.WardMonths, wardColor);
                if (_wardNote != null)
                {
                    _wardNote.text = complete ? "Shields altars at Breach"
                        : tooLate ? "Too late before alignment"
                        : ready > 0 ? "Shields altars at Breach"
                        : "Needs 1 ready altar to charge";
                    _wardNote.style.color = tooLate ? Palette.WarnBright : Palette.LampDim;
                }
                string detail = complete
                    ? $"Ward complete ({Deep.WardMonths}/{Deep.WardMonths} mo). During II · The Breach in the final rite, Break the ward spends it to avert the lodges' coordinated strike — sparing your altars from inquiries, 80 Dread and faithful loss, or up to 12 mo of lost preparation."
                    : $"Weaves +1 mo each month before alignment while at least 1 altar stands ready ({dreams.Ward}/{Deep.WardMonths} mo, {need} mo left). Complete at {Deep.WardMonths} mo to unlock Break the ward in II · The Breach: averts the lodges' coordinated strike on your altars (saving 80 Dread + faithful or up to 12 mo of preparation).";
                if (tooLate)
                    detail += $" Only {Format.Months(prepLeft)} remain before alignment — not enough time left to complete it.";
                _wardBox.tooltip = detail;
            }
            RefreshBanner(s, forecast, forecastCopy, riteStatus, placing, over);
        }

        static string RitePhaseAction(GameState s, bool riteHalted)
        {
            if (s == null || s.Status != "awakening" || !(s.Progress is CthulhuProgress)) return "";
            if (riteHalted || s.Cthulhu().FinalProgress >= s.Cthulhu().RiteMonthsRequired) return "";
            int phase = Stories.Phase(s);
            bool canConsume = phase == 3 && GameData.RegionIds.Any(id => GameEngine.PreviewAction(s, "consume", id).Ok);
            bool canDream = GameEngine.HasTalent(s, "dreams_of_rlyeh") && GameData.RegionIds.Any(id => CthulhuRite.DreamAdvances(s, id));
            if (canConsume)
            {
                int mo = Math.Min(s.Cthulhu().RiteMonthsRequired - s.Cthulhu().FinalProgress, GameEngine.HasTalent(s, "dreams_of_rlyeh") ? 3 : 2);
                return canDream
                    ? (Kit.Compact
                        ? $"Rites: Consume the cell (+{mo} mo) or Sacrifice"
                        : $"The Waking · Rites: Consume the cell (+{mo} mo) or Sacrifice followers (+1–2 mo)")
                    : (Kit.Compact
                        ? $"Rites: Consume the cell (+{mo} mo)"
                        : $"The Waking · Rites: Consume the cell (+{mo} mo; keep 3 standing altars)");
            }
            if (canDream)
                return Kit.Compact
                    ? "Rites: Sacrifice (+1–2 mo)"
                    : "Dreams of R'lyeh · Rites: Sacrifice followers advances the rite (+1–2 mo)";
            Page page = s.God.CurrentPage(s);
            if (page?.Id == "rite_dreams")
                return Kit.Compact ? "The Dreams · Feed (+45 Dread) or Veil" : "The Dreams · Feed the sleepers (+45 Dread) or Veil an altar (5 mo)";
            if (page?.Id == "rite_breach")
                return s.Cthulhu().Ward >= Deep.WardMonths
                    ? (Kit.Compact ? "The Breach · Break the ward" : "The Breach · Break the ward to avert the lodges' strike")
                    : (Kit.Compact ? "The Breach · Divers (80 Dread) or Yield" : "The Breach · Pay the divers (80 Dread) or Yield the plans");
            return "";
        }

        void RefreshBanner(GameState s, RitualForecast forecast, string forecastCopy, RiteStatus riteStatus, bool placing, bool over)
        {
            RiteMargin margin = Forecast.Margin(s);
            string level = Notes.RiteBandLevel(s, margin, forecast);
            bool visible = !placing && !over;
            Kit.SetVisible(_banner, visible);
            if (!visible)
            {
                _siteForecast.ResetSelection();
                return;
            }
            bool rite = level == "rite";
            bool doomed = level == "doomed";
            bool quiet = level == "quiet" || level == "none";
            bool canConcede = GameEngine.CanConcede(s);
            bool riteHalted = rite && riteStatus.Blockers.Count > 0;

            Kit.SetVisible(_bannerHeadRow, !quiet || canConcede);
            if (riteHalted)
            {
                int left = Math.Max(0, Balance.Deadline - s.ElapsedMonths);
                int need = Math.Max(0, riteStatus.Required - riteStatus.Progress);
                string procPrefix = CthulhuRite.InProcession(s) ? "Great Procession · " : "";
                _bannerHead.text = Kit.Compact
                    ? $"{procPrefix}{riteStatus.Progress} of {riteStatus.Required} mo · {need} needed · {left} mo left"
                    : $"{procPrefix}{riteStatus.Progress} of {riteStatus.Required} months · {need} supported {(need == 1 ? "month" : "months")} needed · {Format.Months(left)} left";
            }
            else if (rite && Kit.Compact)
            {
                int left = Math.Max(0, Balance.Deadline - s.ElapsedMonths);
                int need = Math.Max(0, riteStatus.Required - riteStatus.Progress);
                int slack = left - need;
                string title = CthulhuRite.InProcession(s) ? "Great Procession" : "Final rite";
                string buffer = margin.Fits ? $"{slack} mo to spare" : $"{-slack} mo short";
                _bannerHead.text = Containment.FinishMonth(s) >= 0
                    ? $"{title} · {Notes.RiteMarginLine(s, margin, true)}"
                    : $"{title} · {riteStatus.Progress} of {riteStatus.Required} mo · {buffer}";
            }
            else
            {
                _bannerHead.text = Notes.ForecastHeadline(s, margin);
            }
            _bannerHead.style.color = doomed || riteHalted ? Palette.DangerBright : rite ? Palette.CultBright : Palette.WarnBright;
            Kit.SetVisible(_concede, canConcede);

            Kit.SetVisible(_riteRule, rite);
            if (rite) _riteRule.Set(riteStatus.Progress, riteStatus.Required, Math.Max(0, Balance.Deadline - s.ElapsedMonths), riteHalted);

            string phaseAction = rite ? RitePhaseAction(s, riteHalted) : "";
            Kit.SetVisible(_ritePhaseAction, !string.IsNullOrEmpty(phaseAction));
            if (!string.IsNullOrEmpty(phaseAction)) _ritePhaseAction.text = phaseAction;

            string haltedSummary = riteHalted ? Notes.RiteHaltedSummary(riteStatus, Kit.Compact) : "";

            Kit.SetVisible(_bannerCause, doomed);
            if (doomed) _bannerCause.text = Notes.RiteDoomedCause(s, margin);

            bool hasForecastDetail = (forecast.Urgent || rite) && !doomed && !quiet;
            Kit.SetVisible(_bannerToggle, hasForecastDetail);
            if (_bannerActions != null) Kit.SetVisible(_bannerActions, canConcede || hasForecastDetail);
            SetPlateText(_bannerToggle, _bannerExpanded ? (Kit.Compact ? "Hide" : "Hide forecast") : "Forecast");
            _bannerToggle.tooltip = _bannerExpanded ? "Hide ritual forecast" : "Show ritual forecast";
            bool showForecastText = hasForecastDetail && _bannerExpanded;
            Kit.SetVisible(_bannerText, showForecastText);
            _bannerText.text = forecastCopy;
            string haltTip = string.IsNullOrEmpty(haltedSummary)
                ? "RITE HALTED — sustain three consecrated sites to resume the chant."
                : "RITE HALTED — " + haltedSummary;
            _banner.tooltip = doomed ? _bannerHead.text + " — " + _bannerCause.text : riteHalted ? haltTip + "\n" + forecastCopy : forecastCopy;

            _siteForecast.RefreshSites(s, margin, riteStatus, level, haltedSummary);
            if (_desktopFoot != null)
            {
                // During the rite the right terms box is hidden, leaving ample width to keep margin and chips on one row.
                _desktopFoot.style.flexDirection = rite ? FlexDirection.Row : FlexDirection.Column;
                _desktopFoot.style.alignItems = rite ? Align.Center : Align.Stretch;
                Label marginLine = _desktopFoot.Q<Label>("rite-margin-line");
                VisualElement chips = _desktopFoot.Q("rite-margin-sites");
                if (marginLine != null) marginLine.style.marginRight = rite ? 14 : 0;
                if (chips != null)
                {
                    chips.style.marginTop = rite ? 0 : 4;
                    chips.style.flexGrow = rite ? 1 : 0;
                    chips.style.flexShrink = 1;
                }
                _banner.style.paddingTop = rite ? 2 : 5;
                _banner.style.paddingBottom = rite ? 4 : 5; // The chips wrap with a 4 px gap below that must stay inside the bar.
            }
            if (Kit.Compact)
            {
                Label marginLine = _siteForecast.Q<Label>("rite-margin-line");
                if (marginLine != null)
                {
                    int wardAt = marginLine.text.IndexOf(" · Ward ", StringComparison.Ordinal);
                    if (wardAt >= 0) marginLine.text = marginLine.text.Substring(0, wardAt);
                }
                // Move the Procession badge into the right terms column so the three site chips stay on one row.
                _riteBox.Q("rite-margin-procession")?.RemoveFromHierarchy();
                Label procBadge = _banner.Q<Label>("rite-margin-procession");
                if (procBadge != null)
                {
                    procBadge.RemoveFromHierarchy();
                    procBadge.style.fontSize = 14;
                    int at = _riteBox.IndexOf(_rite);
                    if (at >= 0) _riteBox.Insert(at, procBadge);
                    else _riteBox.Add(procBadge);
                }
            }
        }

        /// <summary>The talents button always opens the tree, and flags unbroken seals in the ledger.</summary>
        void RefreshTalents(GameState s, bool placing, bool over)
        {
            string readyCapstone = !placing && !over
                ? s.God.Tree.InvokableTalentIds.FirstOrDefault(id => GameEngine.HasTalent(s, id) && GameEngine.InvokeReason(s, id) == "") ?? ""
                : "";
            _invokableId = readyCapstone;
            // Phones keep the ledger narrow: the invocation lives in the talent tree and the ledger only flags it.
            Kit.SetVisible(_capstoneBox, readyCapstone != "" && !Kit.Compact);
            if (readyCapstone != "")
            {
                TalentDefinition cap = s.God.Tree.Talents[readyCapstone];
                _capstoneInvoke.tooltip = cap.Id == "world_forgets"
                    ? $"{cap.Name} (0 Influence): −{Balance.WorldForgetsAwareness} world awareness, dissolves all threats.\n{Prose.InvokeRisk(s, readyCapstone)}"
                    : Prose.TalentDescription(cap);
                _capstoneSub.text = cap.Id == "world_forgets" ? "WORLD FORGETS" : cap.Name.ToUpperInvariant();
            }

            _talents.SetEnabled(!placing);
            _talentsNote.text = "";
            int total = GameData.Difficulties[s.Difficulty].TalentSlots;
            int taken = s.Talents.Count;
            int unused = GameEngine.TalentSlotsUnused(s);
            int nextMonth = GameEngine.NextTalentSlotMonth(s);
            int cost = GameEngine.TalentCost(s);

            if (placing)
            {
                _talents.EnableInClassList("aw-unavailable", false);
                _talents.EnableInClassList("aw-on", false);
                SetPlateText(_talents, $"0/{total} seals");
                _talents.tooltip = $"Talents unlock as seals open ({total} in this difficulty).  (T)";
                return;
            }

            if (unused > 0 && !over)
            {
                int shortBy = cost - (int)Math.Floor(s.Influence);
                bool affordable = shortBy <= 0;
                SetPlateText(_talents, $"{taken}/{total} · {cost} Inf");
                _talents.EnableInClassList("aw-on", affordable);
                _talents.EnableInClassList("aw-unavailable", false);
                _talentsNote.text = unused == 1 ? "1 SEAL AVAILABLE" : $"{unused} SEALS AVAILABLE";
                _talentsNote.style.color = affordable ? Palette.CultBright : Palette.WarnBright;
                _talents.tooltip = affordable
                    ? $"{taken}/{total} seals taken · {unused} available · next talent costs {cost} Influence  (T)"
                    : $"{taken}/{total} seals taken · {unused} available · need {shortBy} more Influence (click to inspect)  (T)";
                return;
            }

            _talents.EnableInClassList("aw-on", false);
            _talents.EnableInClassList("aw-unavailable", false);
            SetPlateText(_talents, $"{taken}/{total} seals");
            if (!over)
            {
                if (nextMonth >= 0)
                {
                    int wait = nextMonth - s.ElapsedMonths;
                    _talentsNote.text = $"SEAL IN {wait} MO";
                    _talentsNote.style.color = Palette.LampDim;
                    _talents.tooltip = $"Inspect talent tree · next seal opens {Format.Date(nextMonth)} (in {Format.Months(wait)})  (T)";
                }
                else
                {
                    _talentsNote.text = "ALL SEALS SPENT";
                    _talentsNote.style.color = Palette.LampDim;
                    _talents.tooltip = $"Inspect talent tree · all {total} seals spent  (T)";
                }
            }
            else
            {
                _talents.tooltip = $"Inspect the {taken} talents taken in this run  (T)";
            }
        }

        /// <summary>During the alignment the rite button stays visible; it reads as ready only when it is.</summary>
        void RefreshRite(GameState s)
        {
            Kit.SetVisible(_rite, s.Status == "alignment");
            string reason = CthulhuRite.AwakeningReason(s);
            bool ready = string.IsNullOrEmpty(reason);
            int riteMonths = CthulhuRite.MonthsToHold(s);
            bool procession = GameEngine.HasTalent(s, "great_procession") && CthulhuRite.RiteMonthsFor(s) < Balance.FinalMonths;
            _rite.EnableInClassList("aw-on", ready);
            if (!ready)
            {
                SetPlateText(_rite, "Check Final Rite");
                _rite.tooltip = Prose.AwakeningReason(s);
            }
            else
            {
                SetPlateText(_rite, procession ? $"Procession · {riteMonths} mo" : "Begin Final Rite");
                _rite.tooltip = procession
                    ? $"The Great Procession stands ready ({CthulhuRite.ProcessionRegions(s)} open realms). Spend 100 Dread and sustain three altars for {riteMonths} months."
                    : $"The stars stand right. Spend 100 Dread and sustain three altars for {riteMonths} months.";
            }
        }

        void SetTicker(LogEntry entry)
        {
            _tickerHead.text = entry != null ? ("Chronicle · " + Format.Date(entry.Month)).ToUpperInvariant() : "FIRST STEPS";
            _tickerMessage = entry != null ? Prose.Chronicle(_game.State.God, entry.Message)
                : Kit.Touch ? "Tap a region to inspect it, then tap Plant the First Cell."
                : "Click a region to inspect it, then choose Plant the First Cell. Or use Tab to browse and Enter to plant.";
            _tickerBox.tooltip = _tickerMessage + (_game.State.Status == "placing" ? "\nOpen the guide  (H)" : "\nOpen the chronicle  (C)");
            FitTicker();
        }

        void FitTicker()
        {
            float width = _ticker.contentRect.width;
            if (!Kit.IsVisible(_tickerBox) || width <= 0 || float.IsNaN(width)) return;
            bool Fits(string text) => _ticker.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x <= width - 2;
            string copy = _tickerMessage;
            if (!Fits(copy))
            {
                int sentence = copy.IndexOf(". ", StringComparison.Ordinal);
                if (sentence >= 0) copy = copy.Substring(0, sentence + 1);
                if (!Fits(copy))
                {
                    while (!Fits(copy + "…") && copy.LastIndexOf(' ') > 0)
                        copy = copy.Substring(0, copy.LastIndexOf(' '));
                    copy = Fits(copy + "…") ? copy + "…" : "…";
                }
            }
            _ticker.text = copy;
        }

        bool _urgent;

        static Label HiddenMeasure(int size, string font)
        {
            Label probe = Kit.Label("", size, Palette.Text, font);
            probe.style.position = Position.Absolute;
            probe.style.visibility = Visibility.Hidden;
            probe.style.width = 0;
            probe.style.height = 0;
            return probe;
        }

        float MeasureLabel(Label probe, string text, float fallbackPerChar)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float measured = probe != null && probe.panel != null
                ? probe.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x
                : 0f;
            return measured > 0f ? Mathf.Ceil(measured) : Mathf.Ceil(text.Length * fallbackPerChar);
        }

        static string DispatchHeadline(GameState s, string id, bool vale)
        {
            if (!Kit.Compact) return Notes.Dispatch(s, id, vale);
            string kind = vale ? "VALE" : Notes.ThreatTag[s.Regions[id].Threat.Kind];
            string shortName = id switch
            {
                "north_america" => "N. America",
                "latin_america" => "S. America",
                "middle_east" => "W. Asia",
                "south_asia" => "S. Asia",
                "east_asia" => "E. Asia",
                _ => GameData.Regions[id].Name,
            };
            return (kind + " · " + shortName).ToUpperInvariant();
        }

        float EstimateDispatchWidth(string dueText, string title, string sub, bool hasIcon)
        {
            float dueW = MeasureLabel(_measureDue, dueText, 10.5f) + 14f;
            float titleW = MeasureLabel(_measureTitle, title, Kit.Compact ? 10.4f : 10.2f);
            float subW = MeasureLabel(_measureSub, sub, Kit.Compact ? 10.2f : 8.2f) + (hasIcon ? 18f : 0f);
            // Padding (10+12), copy marginLeft (8), open chevron (12+8), and small breathing margin.
            float natural = dueW + Mathf.Max(titleW, subW) + 56f;
            return Mathf.Max(Kit.Compact ? 0f : 260f, natural);
        }

        static bool DispatchRisksAltar(GameState s, string id, bool vale)
        {
            if (!s.God.Victory.UsesRite) return false;
            RegionState r = s.Regions[id];
            if (!r.Site.Invested) return false;
            if (vale)
            {
                bool noTrail = r.ThreatGraceUntil > s.InspectorDue || r.Population.Followers <= 0 || r.ScatteredUntil > s.InspectorDue;
                return !noTrail && r.Site.Progress > 0;
            }
            ThreatConsequences c = Threats.Consequences(s, r);
            return c.DestroysCell || c.InterruptsSite || c.PreparationLost > 0;
        }

        static string DispatchConsequence(GameState s, string id, bool vale, int months, bool cornered, out Color color, out string subName, out bool altarRisk)
        {
            altarRisk = DispatchRisksAltar(s, id, vale);
            string loss = Notes.DispatchLoss(s, id, vale, Kit.Compact || cornered);
            if (vale && Notes.HasTrail(s)) loss = (s.Cthulhu().ClueDiverted ? "Decoy" : "Clue") + " · " + loss;
            if (cornered)
            {
                subName = "threat-cornered-" + id;
                color = Palette.Danger;
                return $"Cornered · {loss}";
            }
            subName = months <= 3 ? "urgent-dispatch-" + id : "";
            color = altarRisk || months <= 3 ? Palette.Danger : Palette.Warn;
            return loss;
        }

        sealed class AltarRiskMark : VisualElement
        {
            public AltarRiskMark()
            {
                name = "dispatch-altar-icon";
                pickingMode = PickingMode.Ignore;
                style.width = style.height = 14;
                style.flexShrink = 0;
                style.marginRight = 4;
                generateVisualContent += context =>
                {
                    Painter2D p = context.painter2D;
                    Vector2 c = contentRect.size * 0.5f;
                    Draw2D.Ring(p, c, 5.8f, Palette.Danger, 1.3f);
                    var star = new Vector2[6];
                    for (int k = 0; k < 6; k++)
                        star[k] = c + Draw2D.FromAngle(-Mathf.PI / 2 + (k * 2 % 5) * Mathf.PI * 2 / 5f) * 4.2f;
                    Draw2D.Polyline(p, star, Palette.Danger, 1.0f);
                    Draw2D.Line(p, c + new Vector2(-5.5f, 5.5f), c + new Vector2(5.5f, -5.5f), Palette.PaperLight, 2.8f);
                    Draw2D.Line(p, c + new Vector2(-5.5f, 5.5f), c + new Vector2(5.5f, -5.5f), Palette.Danger, 1.6f);
                };
            }
        }

        sealed class DispatchChevron : VisualElement
        {
            Color _color = Palette.Muted;
            public Color Color
            {
                get => _color;
                set { if (_color != value) { _color = value; MarkDirtyRepaint(); } }
            }

            public DispatchChevron()
            {
                name = "dispatch-open";
                pickingMode = PickingMode.Ignore;
                AddToClassList("aw-dispatch-open");
                style.width = 12;
                style.height = 22;
                generateVisualContent += context =>
                {
                    Painter2D p = context.painter2D;
                    float cy = contentRect.height * 0.5f;
                    Draw2D.Line(p, new Vector2(1f, cy - 8f), new Vector2(1f, cy + 8f), Palette.Alpha(_color, 0.34f), 1f);
                    Draw2D.Polyline(p, new[] { new Vector2(5.5f, cy - 4.5f), new Vector2(10f, cy), new Vector2(5.5f, cy + 4.5f) }, _color, 1.7f);
                };
            }
        }

        // The first deadline is always visible. Pack cards at full text width and roll the overflow into All · N.
        void RebuildThreats(GameState s, float width)
        {
            if (s == null || !(width > 0)) return;
            var entries = Notes.Deadlines(s);
            _urgent = entries.Any(item => item.months <= 3 || !item.vale && Notes.Cornered(s, item.id));
            var herald = Notes.Herald(s);
            int totalItems = entries.Count + (herald != null ? 1 : 0);

            float padH = Kit.Compact ? 16f : 32f;
            float cardGap = Kit.Compact ? 6f : 12f;
            float inner = Math.Max(0f, width - padH);
            float allWidth = Kit.Touch ? Mathf.Max(104f, TouchTarget + 48f) : 96f;

            var meta = new (string title, string sub, Color color, string subName, bool altarRisk, float cardWidth)[entries.Count];
            for (int i = 0; i < entries.Count; i++)
            {
                var (id, vale, months) = entries[i];
                bool cornered = !vale && Notes.Cornered(s, id);
                string title = DispatchHeadline(s, id, vale);
                string subText = DispatchConsequence(s, id, vale, months, cornered, out Color subColor, out string subName, out bool altarRisk);
                string subDisplay = Kit.Compact ? subText : subText.ToUpperInvariant();
                float cw = EstimateDispatchWidth($"{months} mo", title, subDisplay, altarRisk);
                meta[i] = (title, subDisplay, subColor, subName, altarRisk, cw);
            }

            // Keep the nearest dispatch and its overflow control accessible in a narrow case file.
            float dispatchRoom = entries.Count == 0 ? (herald == null ? 0 : 360) :
                meta[0].cardWidth + (totalItems > 1 ? cardGap + allWidth : 0);
            float inquiryRoom = _inquiry.style.width.value.value + _dispatchRow.Gap;
            bool inquiry = Notes.HasInquiry(s) && GameEngine.IsActive(s) && inner >= dispatchRoom + inquiryRoom;
            Kit.SetVisible(_inquiry, inquiry);
            if (inquiry)
            {
                inner -= inquiryRoom;
                string seal = Containment.Report(s);
                int finish = seal == "" ? -1 : Containment.FinishMonth(s);
                string copy = finish >= 0 ? $"Seal in {finish - s.ElapsedMonths} mo"
                    : seal != "" ? $"Seal {s.Cthulhu().Containment}/{Containment.Goal}"
                    : $"Occult {s.Cthulhu().Knowledge}/4";
                SetPlateText(_inquiry, copy);
                _inquiry.EnableInClassList("aw-plate--danger", finish >= 0);
                _inquiry.EnableInClassList("aw-plate--omen", finish < 0);
                _inquiry.tooltip = Investigation.Report(s) + (seal == "" ? "" : "\n" + seal) + "\nOpen the lodges’ dossier";
            }

            int shown = 0;
            float used = 0f;
            for (int i = 0; i < entries.Count; i++)
            {
                float cw = meta[i].cardWidth;
                bool moreAfter = (i + 1) < totalItems;
                float nextUsed = used + (shown > 0 ? cardGap : 0f) + cw;
                float needed = nextUsed + (moreAfter ? cardGap + allWidth : 0f);
                if (shown > 0 && needed > inner) break;
                used = nextUsed;
                shown++;
            }

            bool showHerald = false;
            if (herald != null && shown == entries.Count)
            {
                var (hTitle, hMonths, _) = herald.Value;
                bool earlyPact = s.God == OldGods.Cthulhu && Stories.CanOfferPactEarly(s);
                string hSub = earlyPact ? $"OR AT {Balance.PactInfluence} INFLUENCE" : "";
                float hw = EstimateDispatchWidth($"{hMonths} mo", hTitle, hSub, false);
                float nextUsed = used + (shown > 0 ? cardGap : 0f) + hw;
                if (shown == 0 || nextUsed <= inner)
                {
                    showHerald = true;
                    used = nextUsed;
                }
            }

            int listed = totalItems, cards = shown + (showHerald ? 1 : 0);
            bool hasAll = listed > cards;
            float reserved = used + (hasAll ? (cards > 0 ? cardGap : 0f) + allWidth : 0f);
            bool showTicker = inner - reserved - (cards > 0 || hasAll ? (Kit.Compact ? 6f : 16f) : 0f) >= 340f;
            Kit.SetVisible(_tickerBox, showTicker);
            string Tooltip(string region, bool inspector) => inspector ? Prose.ValeRisk(s)
                + (Notes.HasTrail(s) ? "\n" + Investigation.Report(s) : "") :
                Prose.ThreatName(s.Regions[region].Threat.Kind) + "\nIf ignored: " + Prose.ThreatDescribe(s, s.Regions[region]);
            string key = shown + "|" + string.Join("|", entries.Select((item, i) =>
                $"{item.id}:{item.vale}:{item.months}:{meta[i].sub}:{meta[i].altarRisk}:{Tooltip(item.id, item.vale)}")) + "|" + showHerald + herald + "|" + hasAll + listed;
            if (_threatsShown == key) return;
            _threatsShown = key;

            string structure = string.Join("|", entries.Take(shown).Select(item => (item.vale ? "v:" : "t:") + item.id))
                + "|" + showHerald + "|" + hasAll;
            int expectedCount = cards + (hasAll ? 1 : 0);

            if (structure == _threatsStructure && _threats.childCount == expectedCount)
            {
                int index = 0;
                for (int i = 0; i < shown; i++)
                {
                    var (id, vale, months) = entries[i];
                    var m = meta[i];
                    Button button = (Button)_threats[index++];
                    button.EnableInClassList("aw-dispatch--altar", m.altarRisk);
                    Label due = button.Q<Label>("dispatch-due");
                    due.text = $"{months} mo";
                    due.style.backgroundColor = vale && months > 3 ? Palette.Text : Palette.Danger;
                    button.Q<Label>("dispatch-title").text = m.title;
                    VisualElement icon = button.Q("dispatch-altar-icon");
                    if (icon != null) Kit.SetVisible(icon, m.altarRisk);
                    Label sub = button.Q<Label>(className: "aw-dispatch-sub");
                    if (sub != null)
                    {
                        sub.name = m.subName;
                        sub.text = m.sub;
                        sub.style.color = m.color;
                    }
                    DispatchChevron arrow = button.Q<DispatchChevron>("dispatch-open");
                    if (arrow != null) arrow.Color = m.altarRisk ? Palette.Danger : Palette.Muted;
                    button.tooltip = Tooltip(id, vale);
                }
                if (showHerald)
                {
                    var (title, months, stake) = herald.Value;
                    Button button = (Button)_threats[index++];
                    button.Q<Label>("dispatch-due").text = $"{months} mo";
                    button.Q<Label>("dispatch-title").text = title;
                    Label sub = button.Q<Label>(className: "aw-dispatch-sub");
                    bool earlyPact = s.God == OldGods.Cthulhu && Stories.CanOfferPactEarly(s);
                    if (sub != null)
                    {
                        Kit.SetVisible(sub, earlyPact);
                        if (earlyPact) sub.text = $"OR AT {Balance.PactInfluence} INFLUENCE";
                    }
                    button.tooltip = stake;
                }
                if (hasAll)
                {
                    SetPlateText((Button)_threats[index], $"All · {listed}");
                }
                return;
            }

            // Preserve focus across structural rebuilds by region/type button name.
            var focusedEl = panel?.focusController?.focusedElement as VisualElement;
            string focusedName = null;
            if (focusedEl != null && _threats.Contains(focusedEl))
            {
                VisualElement cur = focusedEl;
                while (cur != null && cur.parent != _threats) cur = cur.parent;
                focusedName = cur?.name;
            }

            _threatsStructure = structure;
            var currentIds = new HashSet<string>();
            _threats.Clear();
            for (int i = 0; i < shown; i++)
            {
                var (id, vale, months) = entries[i];
                var m = meta[i];
                string dispatchKey = (vale ? "v:" : "t:") + id;
                currentIds.Add(dispatchKey);
                Action open = () => OpenDispatch(id, vale);
                var button = new Button(open) { name = vale ? "vale-dispatch" : "threat-card-" + id, userData = open, focusable = true };
                button.AddToClassList("aw-dispatch");
                button.EnableInClassList("aw-dispatch--altar", m.altarRisk);
                if (!Kit.Compact) button.style.minWidth = 260;
                button.style.height = DispatchHeight - 4;
                var due = Kit.Label($"{months} mo", 17, Palette.PaperLight, Fonts.TypeBold);
                due.name = "dispatch-due";
                due.style.backgroundColor = vale && months > 3 ? Palette.Text : Palette.Danger;
                due.style.paddingLeft = due.style.paddingRight = 7;
                due.style.paddingTop = due.style.paddingBottom = 4;
                due.style.flexShrink = 0;
                button.Add(due);
                var copy = Kit.VBox(Kit.Compact ? -3 : 0);
                copy.style.marginLeft = 8;
                copy.style.flexGrow = 1;
                var titleLabel = Kit.Compact
                    ? Kit.Label(m.title, 15, Palette.Muted, Fonts.TypeBold)
                    : Kit.Label(m.title, 17, Palette.Text, Fonts.BodyBold);
                titleLabel.name = "dispatch-title";
                var subRow = Kit.HBox(0);
                subRow.pickingMode = PickingMode.Ignore;
                subRow.style.alignItems = Align.Center;
                var icon = new AltarRiskMark();
                Kit.SetVisible(icon, m.altarRisk);
                subRow.Add(icon);
                // On phones, lead with the damage at reading size above the shortened event name.
                var sub = Kit.Compact
                    ? Kit.Label(m.sub, 17, m.color, Fonts.BodyBold)
                    : Kit.Label(m.sub, 13, m.color, Fonts.TypeBold);
                sub.name = m.subName;
                sub.AddToClassList("aw-dispatch-sub");
                subRow.Add(sub);
                if (Kit.Compact)
                {
                    copy.Add(subRow);
                    copy.Add(titleLabel);
                }
                else
                {
                    copy.Add(titleLabel);
                    copy.Add(subRow);
                }
                button.Add(copy);
                var arrow = new DispatchChevron { Color = m.altarRisk ? Palette.Danger : Palette.Muted };
                button.Add(arrow);
                button.tooltip = Tooltip(id, vale);
                _threats.Add(button);
                if (_threatsInitialized && !Kit.Still && !_seenDispatchIds.Contains(dispatchKey)) Dialogs.Land(button);
            }
            if (showHerald)
            {
                var (title, months, stake) = herald.Value;
                string heraldKey = "h:" + title;
                currentIds.Add(heraldKey);
                Action open = () => OpenDialog("deadlines");
                var button = new Button(open) { name = "herald-dispatch", userData = open, focusable = true, tooltip = stake };
                button.AddToClassList("aw-dispatch");
                if (!Kit.Compact) button.style.minWidth = 260;
                button.style.height = DispatchHeight - 4;
                var due = Kit.Label($"{months} mo", Kit.Compact ? 14 : 17, Palette.PaperLight, Fonts.TypeBold);
                due.name = "dispatch-due";
                due.style.backgroundColor = Palette.Omen;
                due.style.paddingLeft = due.style.paddingRight = 7;
                due.style.paddingTop = due.style.paddingBottom = 4;
                due.style.flexShrink = 0;
                button.Add(due);
                var copy = Kit.VBox(Kit.Compact ? -3 : 0);
                copy.style.marginLeft = 8;
                copy.style.flexGrow = 1;
                var titleLabel = Kit.Label(title, Kit.Compact ? 14 : 17, Palette.Text, Fonts.BodyBold);
                titleLabel.name = "dispatch-title";
                copy.Add(titleLabel);
                bool earlyPact = s.God == OldGods.Cthulhu && Stories.CanOfferPactEarly(s);
                var sub = Kit.Caption($"Or at {Balance.PactInfluence} Influence", Palette.Omen);
                sub.AddToClassList("aw-dispatch-sub");
                Kit.SetVisible(sub, earlyPact);
                copy.Add(sub);
                button.Add(copy);
                button.Add(new DispatchChevron { Color = Palette.Omen });
                _threats.Add(button);
                if (_threatsInitialized && !Kit.Still && !_seenDispatchIds.Contains(heraldKey)) Dialogs.Land(button);
            }
            if (hasAll)
            {
                Action openAll = () => OpenDialog("deadlines");
                var all = Kit.Plate($"All · {listed}", openAll);
                all.name = "all-deadlines";
                MakeFocusable(all, openAll);
                TouchPlate(all, 34f, TouchTarget);
                _threats.Add(all);
            }
            _seenDispatchIds.Clear();
            _seenDispatchIds.UnionWith(currentIds);
            _threatsInitialized = true;

            if (!string.IsNullOrEmpty(focusedName))
            {
                Button target = _threats.Q<Button>(focusedName) ?? (hasAll ? _threats.Q<Button>("all-deadlines") : null);
                target?.Focus();
            }
        }

        void OnEvents(List<GameEvent> entries)
        {
            foreach (GameEvent entry in entries)
            {
                string kind = entry.Refused ? "refused" : GameController.Classify(entry.Message);
                if (kind == "info" || kind == "faded") continue;
                Toast(entry.Refused ? Prose.BlockerLong(entry.Message) : Prose.Chronicle(_game.State.God, entry.Message), kind);
            }
        }

        /// <summary>A telegram strip: typed capitals on yellowed paper, marked in the colour of its news.</summary>
        void Toast(string message, string kind)
        {
            var accents = new Dictionary<string, Color>
            {
                ["threat"] = Palette.Danger, ["loss"] = Palette.Danger, ["omen"] = Palette.Omen, ["site"] = Palette.Cult,
                ["phase"] = Palette.Cult, ["end"] = Palette.Text, ["refused"] = Palette.Warn,
            };
            Color accent = accents.TryGetValue(kind, out Color found) ? found : Palette.Muted;
            Stack toast = Kit.Panel(Palette.Telegram, Palette.Telegram, new Vector4(16, 9, 14, 10));
            Kit.Mount(toast, Stock.Telegram);
            toast.pickingMode = PickingMode.Ignore;
            Stack row = Kit.HBox(12);
            row.style.alignItems = Align.Stretch;
            var stripe = new VisualElement();
            stripe.style.width = 4;
            stripe.style.backgroundColor = accent;
            row.Add(stripe);
            Label text = Kit.Body(message.ToUpperInvariant(), 14, Palette.Text, Fonts.Type);
            text.style.flexGrow = 1;
            text.style.flexShrink = 1;
            row.Add(text);
            toast.Add(row);
            _toasts.Add(toast);
            while (_toasts.childCount > 3) _toasts.RemoveAt(0);
            float shown = kind != "refused" ? 3.6f : 2.4f;
            toast.style.opacity = Kit.Still ? 1f : 0f;
            if (!Kit.Still) toast.style.translate = new Translate(0, -10);
            float started = Time.unscaledTime;
            IVisualElementScheduledItem fade = null;
            fade = toast.schedule.Execute(() =>
            {
                float t = Time.unscaledTime - started;
                float fadeIn = Kit.Still ? 0f : 0.18f;
                float fadeOut = Kit.Still ? 0.01f : 0.35f;
                if (t < fadeIn)
                {
                    toast.style.opacity = t / fadeIn;
                    toast.style.translate = new Translate(0, -10 * (1 - t / fadeIn));
                }
                else if (t < fadeIn + shown)
                {
                    toast.style.opacity = 1f;
                    toast.style.translate = StyleKeyword.Null;
                }
                else if (t < fadeIn + shown + fadeOut) toast.style.opacity = 1f - (t - fadeIn - shown) / fadeOut;
                else
                {
                    fade.Pause();
                    toast.RemoveFromHierarchy();
                }
            }).Every(16);
        }

        // --- First-time notes --------------------------------------------------------------

        /// <summary>
        /// One short note the first time a situation comes up, in the lower-left corner of the chart.
        /// It stays until dismissed and never pauses the clock.
        /// </summary>
        void RefreshNote(GameState s)
        {
            // Marking a note as seen saves the game, which refreshes this screen; ignore that echo.
            if (_noting) return;
            bool pastFirstChoice = s.ActionCounts.Count > 0 || s.Status != "playing";
            bool hasThreat = s.Regions.Values.Any(region => region.Threat != null);
            if (_note != null && (GameEngine.IsOver(s) || _noteId == "threat" && !hasThreat
                || _noteId == "first_cell" && pastFirstChoice
                || _noteId == "site_deadline" && !Notes.SitesRunningLate(s)))
            {
                _note.RemoveFromHierarchy();
                _note = null;
                _noteId = "";
            }
            // The deadline and response hint already sit on the dispatch. Keep the chart clear.
            if (Kit.Compact && hasThreat)
            {
                if (_note != null) _note.style.display = DisplayStyle.None;
                return;
            }
            if (_note != null) _note.style.display = DisplayStyle.Flex;
            bool showing = _note != null;
            if (showing && (_noteId == "first_cell" || _noteId == "site_deadline"))
                _noteBody.text = Notes.Hint(s, _noteId).text;
            string id = Notes.NextHint(s, h => _game.HintSeen(h) || h == _noteId || h == "first_cell" && pastFirstChoice);
            if (id == "") return;
            // A note left open for a while gives way to the next one instead of holding it back.
            if (showing)
            {
                if (Time.unscaledTime - _noteAt < 12f) return;
                _note.RemoveFromHierarchy();
                _note = null;
            }
            _noting = true;
            _noteAt = Time.unscaledTime;
            _noteId = id;
            var hint = Notes.Hint(s, id);
            _note = Kit.Panel(Palette.PaperLight, Palette.Cult, new Vector4(16, 12, 14, 12), 0.1f, 4);
            _note.style.borderLeftWidth = 4;
            _note.style.position = Position.Absolute;
            // On a full chart it fits the open sea west of the sleeper.
            _note.style.width = Kit.Compact ? 340 : 268;
            _note.style.visibility = Visibility.Hidden;
            Stack head = Kit.HBox(8);
            head.style.alignItems = Align.FlexStart;
            Stack titles = Kit.VBox(0);
            titles.style.flexGrow = 1;
            titles.style.flexShrink = 1;
            titles.Add(Kit.Caption("Note", Palette.Cult));
            titles.Add(Kit.Label(hint.title, 20, Palette.Text, Fonts.DisplaySc));
            head.Add(titles);
            var closeNote = new IconButton("close", "Dismiss", DismissNote, true);
            MakeFocusable(closeNote, DismissNote);
            head.Add(closeNote);
            _note.Add(head);
            _noteBody = Kit.Body(hint.text, 15, Palette.Text);
            _noteBody.name = "note-body";
            _note.Add(_noteBody);
            Button ok = Kit.Link(Kit.Touch ? "GOT IT" : "GOT IT  (N)", DismissNote);
            MakeFocusable(ok, DismissNote);
            ok.style.color = Palette.Cult;
            _note.Add(ok);
            Insert(IndexOf(Panel), _note);
            _note.RegisterCallback<GeometryChangedEvent>(_ => { QueueLayout(); Map.RefreshLabels(); });
            _noting = false;
            QueueLayout();
            if (!Kit.Still)
            {
                _note.style.opacity = 0;
                float started = Time.unscaledTime;
                Stack fading = _note;
                IVisualElementScheduledItem fade = null;
                fade = fading.schedule.Execute(() =>
                {
                    float t = (Time.unscaledTime - started) / 0.25f;
                    fading.style.opacity = Mathf.Clamp01(t);
                    if (t >= 1) fade.Pause();
                }).Every(16);
            }
        }

        void DismissNote()
        {
            string id = _noteId;
            _note?.RemoveFromHierarchy();
            _note = null;
            _noteId = "";
            if (id != "") _game.MarkHint(id);
            schedule.Execute(Refresh);
        }

        void RefreshGoals(GameState s)
        {
            if (_goals == null) return;
            // Beside an open file the goal keeps one line; a small chart needs all its room for the regions.
            bool folded = Selected != "";
            GoalStep active = _game.Settings.HideGoals || Kit.Compact ? null : Notes.ActiveGoal(s);
            if (active == null)
            {
                _goalsShown = "";
                Kit.SetVisible(_goals, false);
                _goals.style.visibility = Visibility.Hidden;
                return;
            }
            var all = Notes.FirstRunGoals(s);
            int done = all.Count(g => g.Done);
            string key = string.Join("|", active.Id, active.Title, active.Detail, active.Overdue, done, folded);
            Kit.SetVisible(_goals, true);
            if (key == _goalsShown) return;
            _goalsShown = key;
            _goalsBody.Clear();
            Color accent = active.Overdue ? Palette.Warn : Palette.Cult;
            _goals.style.borderLeftColor = accent;
            _goals.style.width = folded ? StyleKeyword.Auto : (StyleLength)246;
            _goals.style.paddingTop = _goals.style.paddingBottom = folded ? 5 : 9;
            Stack head = Kit.HBox(folded ? 12 : 8);
            Label cap = Kit.Caption(folded ? $"Goals · {done}/{all.Count}" : $"Suggested goals · {done}/{all.Count}", accent);
            head.Add(cap);
            bool shareFundDeadline = active.Id == "three_sites" && !active.Overdue;
            if (folded)
            {
                head.Add(Kit.Label(active.Title, 16, Palette.Text, Fonts.BodyBold));
                string left = active.Detail.Split('·').Last().Trim();
                if (active.Overdue) head.Add(Kit.Caption("Overdue", Palette.Warn));
                else if (!shareFundDeadline && left.EndsWith(" left")) head.Add(Kit.Label(left, 14, Palette.Muted));
            }
            else cap.style.flexGrow = 1;
            Action hideAction = () =>
            {
                _game.Sfx.Play("click");
                _game.SetHideGoals(true);
            };
            Button hide = Kit.Link("HIDE", hideAction);
            hide.name = "hide-goals";
            MakeFocusable(hide, hideAction);
            hide.tooltip = "Show goals again in Menu → Settings.";
            head.Add(hide);
            _goalsBody.Add(head);
            if (!folded)
            {
                _goalsBody.Add(Kit.Body(active.Title, 16, Palette.Text, Fonts.BodyBold));
                string detail = shareFundDeadline ? active.Detail.Split('·')[0].Trim() + " · Rites tab" : active.Detail;
                _goalsBody.Add(Kit.Body(detail, 14, active.Overdue ? Palette.Warn : Palette.Muted, Fonts.Body));
            }
            _goals.tooltip = string.Join("\n", all.Select(g => (g.Done ? "◆ " : "○ ") + g.Title)) + "\nShow or hide goals in Menu → Settings.";
        }

        /// <summary>Hides the seal footer only when the timetable strip already prints the funding date.</summary>
        void UpdateCountdownVisibility()
        {
            GameState s = _game.State;
            if (s == null || _countdown == null) return;
            bool stripShowsFund = s.Status == "playing" && s.God.Victory.UsesRite && _deadlineLevel != "doomed"
                && _timeline != null && Kit.IsVisible(_timeline) && _timeline.ShowsFundDate;
            Kit.SetVisible(_countdown, !stripShowsFund);
        }

        void PulseChangedReadouts(double influence, double dread, double followers, int awarenessPct, Color awarenessColor)
        {
            if (_hasLastReadouts && _game.IsCommanding && !Kit.Still)
            {
                if (Math.Floor(influence) != _lastInfluence) Pulse(_influence, Palette.Lamp, influence > _lastInfluence);
                if (Math.Floor(dread) != _lastDread) Pulse(_dread, Palette.OmenBright, dread > _lastDread);
                if (Math.Floor(followers) != _lastFollowers) Pulse(_followers, Palette.CultBright, followers > _lastFollowers);
                if (awarenessPct != _lastAwareness) Pulse(_awarenessValue, awarenessColor, awarenessPct < _lastAwareness);
            }
            _hasLastReadouts = true;
            _lastInfluence = Math.Floor(influence);
            _lastDread = Math.Floor(dread);
            _lastFollowers = Math.Floor(followers);
            _lastAwareness = awarenessPct;
        }

        void Pulse(Label label, Color restColor, bool positive)
        {
            if (_pulses.TryGetValue(label, out IVisualElementScheduledItem prior)) prior.Pause();
            _pulseRestColor[label] = restColor;
            label.RemoveFromClassList("aw-readout-up");
            label.RemoveFromClassList("aw-readout-down");
            label.AddToClassList(positive ? "aw-readout-up" : "aw-readout-down");
            label.style.color = positive ? Palette.Lightened(restColor, 0.55f) : Palette.WarnBright;
            _pulses[label] = label.schedule.Execute(() =>
            {
                label.RemoveFromClassList("aw-readout-up");
                label.RemoveFromClassList("aw-readout-down");
                if (_pulseRestColor.TryGetValue(label, out Color back)) label.style.color = back;
            }).StartingIn(150);
            VisualElement frame = label.parent?.Q("tip-frame");
            if (frame != null)
            {
                if (_frameFlashes.TryGetValue(frame, out IVisualElementScheduledItem priorFrame)) priorFrame.Pause();
                frame.AddToClassList("aw-tip-frame--hit");
                _frameFlashes[frame] = frame.schedule.Execute(() =>
                {
                    frame.RemoveFromClassList("aw-tip-frame--hit");
                    _frameFlashes.Remove(frame);
                }).StartingIn(220);
            }
        }

        /// <summary>Engraved ink ring that briefly confirms an executed order over its region (260 ms, off in Kit.Still).</summary>
        sealed class OrderRipple : VisualElement
        {
            const float Duration = 0.26f;
            Vector2 _at;
            float _t = 1f;
            IVisualElementScheduledItem _clock;

            public OrderRipple()
            {
                name = "order-ripple";
                pickingMode = PickingMode.Ignore;
                Kit.Fill(this);
                Kit.SetVisible(this, false);
                generateVisualContent += Draw;
            }

            public void Flash(Vector2 screenPoint)
            {
                if (Kit.Still) return;
                _at = screenPoint;
                _t = 0f;
                Kit.SetVisible(this, true);
                MarkDirtyRepaint();
                _clock?.Pause();
                float started = Time.unscaledTime;
                _clock = schedule.Execute(() =>
                {
                    _t = Mathf.Clamp01((Time.unscaledTime - started) / Duration);
                    MarkDirtyRepaint();
                    if (_t >= 1f)
                    {
                        _clock.Pause();
                        Kit.SetVisible(this, false);
                    }
                }).Every(16);
            }

            void Draw(MeshGenerationContext context)
            {
                if (_t >= 1f) return;
                float ease = 1f - (1f - _t) * (1f - _t);
                float alpha = (1f - _t) * (1f - _t);
                Painter2D p = context.painter2D;
                float r = Mathf.Lerp(12f, 38f, ease);
                Draw2D.Ring(p, _at, r, Palette.Alpha(Palette.PaperLight, 0.72f * alpha), Mathf.Lerp(5.2f, 2.2f, ease));
                Draw2D.Ring(p, _at, r, Palette.Alpha(Palette.Cult, 0.95f * alpha), Mathf.Lerp(3.2f, 1.3f, ease));
                Draw2D.Ring(p, _at, r * 0.58f, Palette.Alpha(Palette.Text, 0.75f * alpha), 1.4f);
            }
        }
    }
}
