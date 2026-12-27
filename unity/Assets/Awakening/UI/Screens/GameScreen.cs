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
        public readonly float Top = Kit.Compact ? 78 : 94;
        public float Bottom { get; private set; } = Kit.Compact ? 74 : 110;
        float DispatchHeight => Kit.Compact ? 46 : 60;
        Stack _topBar, _ledger;
        Label _ward, _phase, _saveWarning;
        readonly GameController _game;
        public readonly WorldMap Map;
        public readonly RegionPanel Panel;
        public readonly Dialogs Dialogs;
        public string Selected = "";

        Label _date, _countdown, _influence, _influenceRate, _dread, _dreadRate, _followers, _talentsNote, _capstoneSub, _tickerHead, _ticker;
        readonly List<IconButton> _speed = new List<IconButton>();
        Button _talents, _capstoneInvoke, _rite, _resetView, _concede, _bannerToggle;
        Label _awarenessCaption, _awarenessValue, _sitesCaption, _sitesValue, _bannerHead, _bannerText, _bannerCause, _riteHaltedText;
        AwarenessGauge _awareness;
        SiteSeals _sites;
        VisualElement _sitesBox, _tickerBox;
        Stack _capstoneBox;
        string _invokableId = "";
        Stack _threats;
        Stack _dispatchRow;
        Stack _toasts;
        Stack _banner, _bannerHeadRow, _riteHaltedBox, _prompt;
        SiteForecast _siteForecast;
        Bar _riteBar;
        bool _bannerExpanded;
        Stack _goals;
        string _goalsShown = "";
        Stack _note;
        Label _noteBody;
        string _noteId = "";
        float _noteAt;
        bool _noting;
        string _lastStatus = "";
        bool _layoutPending;
        string _threatsShown = "";
        string _tickerMessage = "";
        const float TickerHeight = 24;

        public GameScreen(GameController game)
        {
            _game = game;
            name = "game-screen";
            Kit.Fill(this);
            style.backgroundColor = Palette.Desk;

            Map = new WorldMap();
            Map.style.position = Position.Absolute;
            Map.style.left = 0;
            Map.style.right = 0;
            Map.style.top = Top + DispatchHeight;
            Map.style.bottom = Bottom + 8;
            Add(Map);
            Map.RegionPressed += Select;
            Map.MarkerPressed += OpenMarker;
            Map.ViewChanged += OnViewChanged;
            var lamp = new VisualElement { pickingMode = PickingMode.Ignore, name = "lamp" };
            Kit.Fill(lamp);
            lamp.style.backgroundImage = PaperGrain.Lamp();
            lamp.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            Add(lamp);
            BuildTop();
            BuildBottom();
            BuildOverlays();
            Panel = new RegionPanel(game, this);
            Add(Panel);
            Dialogs = new Dialogs(game, this);
            Add(Dialogs);
            Map.LabelObstacles = VisibleMapOverlays;
            _game.Changed += Refresh;
            _game.Events += OnEvents;
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                _game.Changed -= Refresh;
                _game.Events -= OnEvents;
            });
            RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            _lastStatus = game.State.Status;
            Refresh();
            if (!game.TutorialComplete) OpenDialog("guide");
            else if (game.State.Status == "alignment") OpenDialog("alignment");
            else if (GameEngine.IsOver(game.State)) OpenDialog("end");
        }

        public void Select(string id)
        {
            Selected = id;
            Panel.ShowRegion(id);
            // Keep the whole world visible beside the panel.
            Map.style.right = Panel.Width;
            Map.SetState(_game.State, Selected);
            QueueLayout();
        }

        public void OpenDispatch(string id, bool vale)
        {
            Select(id);
            Panel.OpenSection(vale ? "vale" : "threat");
        }

        void OpenMarker(string id, string section)
        {
            if (section == "threat")
            {
                OpenDispatch(id, false);
                return;
            }
            Panel.Group = section.ToUpperInvariant();
            Select(id);
        }

        public void Deselect()
        {
            Selected = "";
            Panel.ShowRegion("");
            Map.style.right = 0;
            Map.SetState(_game.State, Selected);
            QueueLayout();
        }

        public void OpenDialog(string kind) => Dialogs.Open(kind);

        GameState _readState;
        internal void ShowPendingPage()
        {
            if (Dialogs.IsOpen || _game.State == null || GameEngine.IsOver(_game.State) || ReferenceEquals(_game.State, _readState)) return;
            _readState = _game.State;
            if (_readState.God.CurrentPage(_readState) != null) OpenDialog("story");
        }

        /// <summary>Screen shortcuts; returns true when the key was used.</summary>
        public bool HandleKey(KeyCode key, bool shift)
        {
            if (Dialogs.IsOpen) return Dialogs.HandleKey(key);
            switch (key)
            {
                case KeyCode.Escape:
                    if (Selected != "") Deselect();
                    else OpenDialog("menu");
                    return true;
                case KeyCode.Tab:
                    CycleRegion(shift ? -1 : 1);
                    return true;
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
                    if (Notes.Deadlines(_game.State).Count > 0 || Notes.Herald(_game.State) != null) OpenDialog("deadlines");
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

        /// <summary>Tab walks the regions in map order; the cult's own regions come first.</summary>
        void CycleRegion(int step)
        {
            GameState s = _game.State;
            var ids = GameData.RegionIds.ToList();
            if (s.Status != "placing")
                ids = ids.Where(id => s.Regions[id].Population.Followers > 0).Concat(ids.Where(id => s.Regions[id].Population.Followers <= 0)).ToList();
            int at = ids.IndexOf(Selected);
            Select(at >= 0 ? ids[((at + step) % ids.Count + ids.Count) % ids.Count] : ids[step > 0 ? 0 : ids.Count - 1]);
        }

        // --- Layout ------------------------------------------------------------------------

        Stack Bar(bool top)
        {
            var bar = Kit.HBox(Kit.Compact ? 5 : 16);
            bar.name = top ? "top-bar" : "ledger";
            int side = Kit.Compact ? 8 : 20;
            Kit.Box(bar, Palette.DeskRaised, Palette.PaperEdge, 0, new Vector4(side, 0, side, 0));
            bar.style.position = Position.Absolute;
            bar.style.left = bar.style.right = 0;
            if (top)
            {
                bar.style.top = 0;
                bar.style.height = Top;
                bar.style.borderBottomWidth = 2;
            }
            else
            {
                bar.style.bottom = 0;
                bar.style.minHeight = Bottom;
                bar.style.borderTopWidth = 3;
                bar.RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            }
            Add(bar);
            return bar;
        }

        (Label value, Label sub) Readout(Stack parent, string caption, Color color, string hint)
        {
            Stack box = Kit.VBox(0);
            box.name = caption.ToLowerInvariant();
            box.style.justifyContent = Justify.Center;
            box.style.minWidth = Kit.Compact ? 76 : 110;
            box.tooltip = hint;
            box.Add(Kit.Label(caption.ToUpperInvariant(), Kit.Compact ? 14 : 13, Palette.LampDim, Fonts.TypeBold));
            Label value = Kit.Label("0", Kit.Compact ? 25 : 29, color, Fonts.BodyBold);
            Label sub = Kit.Label("", Kit.Compact ? 18 : 13, Palette.CultBright, Fonts.TypeBold);
            sub.style.height = Kit.Compact ? 22 : 18;
            box.Add(value);
            box.Add(sub);
            parent.Add(box);
            return (value, sub);
        }

        VisualElement Divider()
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.width = 1;
            line.style.height = Kit.Compact ? 56 : 64;
            line.style.backgroundColor = Palette.DeskEdge;
            line.style.flexShrink = 0;
            return line;
        }

        void BuildTop()
        {
            _topBar = Bar(true);
            var row = _topBar;
            row.style.justifyContent = Justify.SpaceBetween;
            var clock = Kit.VBox(3);
            _phase = Kit.Caption("", Palette.CultBright);
            _phase.name = "clock-status";
            clock.Add(_phase);
            _date = Kit.Label("", Kit.Compact ? 20 : 27, Palette.Lamp, Fonts.BodyBold);
            clock.Add(_date);
            _saveWarning = Kit.Caption("SAVE FAILED", Palette.DangerBright);
            _saveWarning.name = "save-warning";
            clock.Add(_saveWarning);
            row.Add(clock);
            if (!Kit.Compact) row.Add(Divider());
            (_influence, _influenceRate) = Readout(row, "Influence", Palette.Lamp, "");
            (_dread, _dreadRate) = Readout(row, "Dread", Palette.OmenBright, "");
            _dreadRate.name = "dread-madness-rate";
            _followers = Readout(row, "Followers", Palette.CultBright, "Living devotees sworn to the dreamer across every realm.").value;
            Stack talents = Kit.VBox(0);
            talents.name = "talents";
            talents.Add(Kit.Caption("Talents", Palette.LampDim));
            _talents = Kit.Button("", () => OpenDialog("talents"));
            _talents.name = "talents-button";
            _talents.style.minWidth = Kit.Compact ? 108 : 146;
            _talents.style.fontSize = 18;
            Fonts.Apply(_talents, Fonts.BodyBold);
            _talents.tooltip = "Open the cult's talent tree.  (T)";
            _talents.style.paddingTop = _talents.style.paddingBottom = 2;
            _talents.style.paddingLeft = _talents.style.paddingRight = 5;
            _talents.style.minHeight = Kit.Touch ? 35 : 30;
            talents.Add(_talents);
            _talentsNote = Kit.Label("", 12, Palette.Warn, Fonts.TypeBold);
            _talentsNote.name = "talents-note";
            talents.Add(_talentsNote);
            row.Add(talents);

            _capstoneBox = Kit.VBox(2);
            _capstoneBox.name = "capstone-quick";
            _capstoneBox.Add(Kit.Caption("Capstone", Palette.OmenBright));
            Action openInvoke = () =>
            {
                if (_invokableId != "") Dialogs.OpenInvoke(_invokableId);
            };
            _capstoneInvoke = Kit.Stamp("INVOKE", openInvoke, Accent.Omen);
            _capstoneInvoke.name = "ledger-invoke-capstone";
            _capstoneInvoke.userData = openInvoke;
            _capstoneInvoke.style.fontSize = Kit.Compact ? 12 : 13;
            _capstoneInvoke.style.paddingLeft = _capstoneInvoke.style.paddingRight = Kit.Compact ? 6 : 10;
            _capstoneInvoke.style.minHeight = Kit.Touch ? 34 : 28;
            _capstoneInvoke.style.backgroundColor = Palette.Paper;
            _capstoneBox.Add(_capstoneInvoke);
            _capstoneSub = Kit.Label("", 12, Palette.OmenBright, Fonts.TypeBold);
            _capstoneBox.Add(_capstoneSub);
            Kit.SetVisible(_capstoneBox, false);
            row.Add(_capstoneBox);

            Stack awareness = Kit.VBox(2);
            awareness.name = "awareness";
            awareness.style.alignItems = Align.Center;
            awareness.tooltip = !_game.State.God.Victory.UsesRite
                ? "Awareness rises with cult growth and open worship. At 100% the network is hunted to extinction."
                : "How far waking humanity suspects the truth. It rises with your share of mankind, with open worship, and with consecrated sites.\nIt chokes tribute and recruitment. At 100% the network is hunted to extinction.";
            _awarenessCaption = Kit.Label(Kit.Compact ? "AWARENESS" : "WORLD AWARENESS", Kit.Compact ? 14 : 13, Palette.LampDim, Fonts.TypeBold);
            _awareness = new AwarenessGauge();
            awareness.Add(_awarenessCaption);
            // Losing and winning are the two numbers the ledger sets largest.
            Stack awarenessRow = Kit.Compact ? Kit.VBox(2) : Kit.HBox(8);
            awarenessRow.style.alignItems = Align.Center;
            if (!Kit.Compact) awarenessRow.Add(_awareness);
            _awarenessValue = Kit.Label("", Kit.Compact ? 25 : 27, Palette.Lamp, Fonts.BodyBold);
            _awarenessValue.name = "awareness-value";
            awarenessRow.Add(_awarenessValue);
            if (Kit.Compact) awarenessRow.Add(_awareness);
            awareness.Add(awarenessRow);
            row.Add(awareness);

            Stack right = Kit.HBox(Kit.Touch ? 6 : 0);
            var speeds = new[] { ("pause", "Pause  (Space)", 0), ("play", "Normal speed  (1)", 1), ("fast", "Double speed  (2)", 2) };
            foreach (var (glyph, hint, speed) in speeds)
            {
                var button = new IconButton(glyph, hint, () => _game.SetSpeed(speed));
                right.Add(button);
                _speed.Add(button);
            }
            var gap = new VisualElement();
            gap.style.width = Kit.Compact ? 0 : 12;
            right.Add(gap);
            right.Add(new IconButton("menu", "Menu  (Esc)", () => OpenDialog("menu")));
            if (Kit.Touch)
            {
                // Let the four targets share any width left after the resource counters.
                right.style.flexShrink = 1;
                float size = !Kit.Compact && Screen.height <= 540 ? 86 : 66;
                foreach (var control in right.Children().OfType<IconButton>())
                {
                    control.style.width = control.style.height = size;
                    control.style.flexShrink = 1;
                }
            }
            else if (Kit.Compact)
                foreach (var control in right.Children().OfType<IconButton>()) control.style.width = 44;
            row.Add(right);
        }

        void BuildBottom()
        {
            _ledger = Bar(false);
            Stack sites = Kit.VBox(2);
            sites.name = "sites";
            _sitesBox = sites;
            _sitesCaption = Kit.Label("", Kit.Compact ? 14 : 13, Palette.LampDim, Fonts.TypeBold);
            _sites = new SiteSeals();
            sites.Add(_sitesCaption);
            Stack sitesRow = Kit.HBox(8);
            sitesRow.style.alignItems = Align.Center;
            sitesRow.Add(_sites);
            _sitesValue = Kit.Label("", Kit.Compact ? 22 : 26, Palette.CultBright, Fonts.BodyBold);
            _sitesValue.name = "sites-value";
            sitesRow.Add(_sitesValue);
            Kit.SetVisible(sitesRow, _game.State.God.Victory.UsesRite);
            sites.Add(sitesRow);
            _countdown = Kit.Body("", Kit.Compact ? 17 : 14, Palette.LampDim, Fonts.TypeBold);
            _countdown.style.width = Kit.Compact ? 162 : 267;
            sites.Add(_countdown);
            _ledger.Add(sites);
            _ledger.Add(Divider());

            _rite = Kit.Primary("Final Rite", () => OpenDialog("alignment"));
            _rite.style.flexShrink = 0;

        }

        void BuildOverlays()
        {
            _dispatchRow = Kit.HBox(Kit.Compact ? 6 : 16);
            _dispatchRow.name = "dispatches";
            _dispatchRow.style.position = Position.Absolute;
            _dispatchRow.style.top = Top;
            _dispatchRow.style.left = _dispatchRow.style.right = 0;
            _dispatchRow.style.height = DispatchHeight;
            _dispatchRow.style.paddingLeft = _dispatchRow.style.paddingRight = Kit.Compact ? 8 : 16;
            _dispatchRow.style.backgroundColor = Palette.Desk;
            Add(_dispatchRow);
            _threats = Kit.HBox(Kit.Compact ? 6 : 12);
            _threats.name = "threat-stack";
            _dispatchRow.Add(_threats);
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
            ticker.tooltip = "Open the chronicle  (C)";
            ticker.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0) OpenDialog(_game.State.Status == "placing" ? "guide" : "chronicle");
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

            _toasts = Kit.VBox(6);
            _toasts.style.position = Position.Absolute;
            _toasts.style.top = Top + DispatchHeight + 12;
            _toasts.style.width = 600;
            _toasts.style.left = new StyleLength(new Length(50, LengthUnit.Percent));
            _toasts.style.translate = new Translate(-300, 0);
            _toasts.pickingMode = PickingMode.Ignore;
            Add(_toasts);

            // The ritual timetable and rite margin band: compact when calm, louder as margin shrinks.
            _banner = Kit.VBox(Kit.Compact ? 2 : 4);
            _banner.name = "rite-banner";
            _banner.style.flexGrow = 1;
            _banner.style.flexBasis = 0;
            _banner.style.minWidth = 0;
            _banner.style.paddingTop = _banner.style.paddingBottom = 6;
            _banner.pickingMode = PickingMode.Position;
            _bannerHeadRow = Kit.HBox(10);
            _bannerHeadRow.style.alignItems = Align.Center;
            _bannerHead = Kit.Label("", Kit.Compact ? 16 : 19, Palette.Warn, Fonts.BodyBold);
            _bannerHead.style.whiteSpace = WhiteSpace.Normal;
            _bannerHead.style.flexGrow = 1;
            _bannerHead.style.flexShrink = 1;
            _bannerHead.style.unityTextAlign = TextAnchor.MiddleLeft;
            Action concedeAction = () => OpenDialog("concede");
            _concede = Kit.Stamp("LET THE STARS PASS", concedeAction, Accent.Danger);
            _concede.name = "concede-button";
            _concede.userData = concedeAction;
            _concede.style.backgroundColor = Palette.PaperLight;
            _concede.style.fontSize = Kit.Compact ? 12 : 13;
            _concede.style.flexShrink = 0;
            if (Kit.Touch) _concede.style.minHeight = 32;
            _concede.tooltip = "End this run as a loss now that the final rite can no longer finish.";
            Kit.SetVisible(_concede, false);
            Action toggleBanner = () =>
            {
                _bannerExpanded = !_bannerExpanded;
                Refresh();
            };
            _bannerToggle = Kit.Link("MORE", toggleBanner);
            _bannerToggle.userData = toggleBanner;
            _bannerToggle.style.color = Palette.Lamp;
            _bannerToggle.style.flexShrink = 0;
            if (Kit.Compact)
            {
                _bannerToggle.style.fontSize = 16;
                _bannerToggle.style.paddingLeft = _bannerToggle.style.paddingRight = 8;
            }
            Kit.SetVisible(_bannerToggle, false);
            _bannerHeadRow.Add(_bannerHead);
            _bannerHeadRow.Add(_concede);
            _bannerHeadRow.Add(_bannerToggle);
            _banner.Add(_bannerHeadRow);
            // During the final rite the timetable becomes a progress bar that stays on screen.
            _riteBar = new Bar(Balance.FinalMonths, Palette.Cult, 8);
            Kit.SetVisible(_riteBar, false);
            _banner.Add(_riteBar);
            _riteHaltedBox = Kit.VBox(1);
            _riteHaltedBox.name = "rite-halted-box";
            _riteHaltedBox.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.12f);
            _riteHaltedBox.style.borderLeftWidth = 3;
            _riteHaltedBox.style.borderLeftColor = Palette.Danger;
            _riteHaltedBox.style.paddingLeft = _riteHaltedBox.style.paddingRight = 8;
            _riteHaltedBox.style.paddingTop = _riteHaltedBox.style.paddingBottom = Kit.Compact ? 2 : 4;
            _riteHaltedText = Kit.Body("", Kit.Compact ? 12 : 15, Palette.DangerBright, Fonts.BodyBold);
            _riteHaltedText.name = "rite-halted-reasons";
            _riteHaltedBox.Add(_riteHaltedText);
            Kit.SetVisible(_riteHaltedBox, false);
            _banner.Add(_riteHaltedBox);
            _bannerCause = Kit.Body("", Kit.Compact ? 12 : 15, Palette.DangerBright, Fonts.BodyBold);
            _bannerCause.name = "rite-doomed-cause";
            Kit.SetVisible(_bannerCause, false);
            _banner.Add(_bannerCause);
            _siteForecast = new SiteForecast(Refresh, id => OpenMarker(id, "rites"));
            _banner.Add(_siteForecast);
            _bannerText = Kit.Body("", Kit.Compact ? 14 : 15, Palette.LampDim);
            _bannerText.name = "rite-forecast-text";
            Kit.SetVisible(_bannerText, !Kit.Compact);
            _banner.Add(_bannerText);
            _banner.tooltip = "Ritual timetable and rite margin";
            _ledger.Add(_banner);
            _ward = Kit.Body("", 16, Palette.CultBright, Fonts.BodyBold);
            _ward.name = "ward";
            _ward.style.width = 196;
            _ledger.Add(_ward);
            _ledger.Add(_rite);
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
            _goals.style.width = Kit.Compact ? 276 : 292;
            _goals.style.visibility = Visibility.Hidden;
            Kit.SetVisible(_goals, false);
            _goals.RegisterCallback<GeometryChangedEvent>(_ => { QueueLayout(); Map.RefreshLabels(); });
            Add(_goals);

            _resetView = Kit.Button("Full chart", () => Map.ResetView());
            _resetView.tooltip = "Restore the whole chart  (R)";
            _resetView.style.fontSize = 17;
            _resetView.style.position = Position.Absolute;
            _resetView.RegisterCallback<GeometryChangedEvent>(_ => QueueLayout());
            Kit.SetVisible(_resetView, false);
            Add(_resetView);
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
            _dispatchRow.style.right = screen.width - width;
            Panel.style.bottom = Map.style.bottom = Bottom;
            _toasts.style.width = Mathf.Min(600, width - 2 * gap);
            _toasts.style.left = width / 2;
            _toasts.style.translate = new Translate(-Mathf.Min(600, width - 2 * gap) / 2, 0);
            RebuildThreats(_game.State, width);
            FitTicker();
            float top = Top + DispatchHeight;
            var area = new Rect(gap, top + gap, width - gap * 2, screen.height - top - Bottom - gap * 2);
            Vector2 button = Kit.IsVisible(_resetView) ? _resetView.layout.size : Vector2.zero;
            bool hasReset = Kit.IsVisible(_resetView) && button.x > 0 && button.y > 0;
            _resetView.style.right = screen.width - area.xMax;
            _resetView.style.top = area.y;
            float belowButton = area.y + (hasReset ? button.y + 8 : 0);
            var resetRect = hasReset ? new Rect(area.xMax - button.x, area.y, button.x, button.y) : Rect.zero;
            bool Blocked(Rect rect)
            {
                if (rect.width <= 0 || rect.height <= 0 || float.IsNaN(rect.width) || float.IsNaN(rect.height)) return true;
                if (rect.yMax > area.yMax || rect.yMin < area.y || rect.xMin < area.x || rect.xMax > area.xMax) return true;
                Rect padded = Draw2D.Grow(rect, 2f);
                if (hasReset && padded.Overlaps(resetRect)) return true;
                return false;
            }
            Rect noteRect = Rect.zero;
            bool noteShown = false;
            if (_note != null && Kit.IsVisible(_note))
            {
                var noteSize = new Vector2(_note.resolvedStyle.width, _note.layout.height);
                var spot = new Rect(new Vector2(area.x, area.yMax - noteSize.y), noteSize);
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
                if (_urgent || (Kit.Compact && noteShown))
                {
                    _goals.style.visibility = Visibility.Hidden;
                }
                else
                {
                    var goalsSize = new Vector2(_goals.resolvedStyle.width, _goals.layout.height);
                    bool GoalsFit(Rect rect) => !Blocked(rect) && (!noteShown || !Draw2D.Grow(rect, 2f).Overlaps(noteRect));
                    Rect chosen = new Rect(new Vector2(area.xMax - goalsSize.x, belowButton), goalsSize);
                    bool goalsShown = GoalsFit(chosen);
                    if (!goalsShown && noteShown)
                    {
                        chosen.position = new Vector2(area.xMax - goalsSize.x, noteRect.yMax + 6);
                        goalsShown = GoalsFit(chosen);
                    }
                    if (!goalsShown)
                    {
                        chosen.position = new Vector2(area.x, area.yMax - goalsSize.y);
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

        internal IEnumerable<VisualElement> VisibleMapOverlays()
        {
            yield return _dispatchRow;
            yield return _note;
            yield return _goals;
            yield return _resetView;
            yield return _toasts;
            yield return Panel;
        }

        public void SetModalOpen(bool open)
        {
            GameState s = _game.State;
            if (s != null)
            {
                bool unsaved = _game.Blocked && !string.IsNullOrEmpty(_game.StorageNotice);
                _phase.text = s.Status == "placing" ? "FOUNDATION" : GameEngine.IsOver(s) ? "ARCHIVE" :
                    s.Speed == 0 || open ? "PAUSED" : s.Speed == 1 ? "▶  1×" : "▶▶  2×";
                Kit.SetVisible(_saveWarning, unsaved);
                _phase.parent.tooltip = unsaved ? _game.StorageNotice : "";
            }
            _banner.style.visibility = open ? Visibility.Hidden : Visibility.Visible;
            QueueLayout();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal VisualElement LayoutTopBar => _topBar;
        internal (VisualElement node, string name)[] LayoutOverlaysToCheck => new[]
        {
            ((VisualElement)_banner, "timetable"), ((VisualElement)_note, "note"),
            ((VisualElement)_goals, "first-run goals"),
            ((VisualElement)_resetView, "whole-world button"), ((VisualElement)_dispatchRow, "dispatches"),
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
            switch (s.Status)
            {
                case "placing":
                case "playing": _countdown.text = deadline; break;
                case "alignment":
                case "awakening": _countdown.text = (Kit.Compact ? "" : "THE STARS ARE RIGHT · ") + Format.Months(Balance.Deadline - month).ToUpperInvariant() + " LEFT"; break;
                default: _countdown.text = s.Status == "won" ? s.God.Name.ToUpperInvariant() + " AWAKENS" : "THE ARCHIVE CLOSES"; break;
            }
            bool usesRite = s.God.Victory.UsesRite;
            RiteStatus riteStatus = usesRite ? Forecast.Rite(s) : null;
            bool riteHalted = usesRite && s.Status == "awakening" && riteStatus.Blockers.Count > 0;
            // The deadline brightens as it nears: amber when tight, red in the last year, verdigris once aligned.
            bool playing = s.Status == "playing";
            _countdown.style.color = riteHalted ? Palette.DangerBright
                : s.Status == "alignment" || s.Status == "awakening" || s.Status == "won" ? Palette.CultBright
                : playing && deadlineLevel == "doomed" ? Palette.DangerBright
                : playing && deadlineLevel == "tight" ? Palette.WarnBright : Palette.LampDim;
            _countdown.tooltip = usesRite && (s.Status == "playing" || s.Status == "placing")
                ? $"The stars align from {Format.Date(Balance.PreparationMonths)} to {Format.Date(Balance.Deadline)}. Each unhallowed site requires {Format.Months(GameEngine.SiteMonths(s))} of consecration and must be raised beforehand."
                : "";
            if (s.Status == "awakening")
            {
                string phase = s.Progress is CthulhuProgress ? Stories.PhaseName(s) : "FINAL RITE";
                _countdown.text = Kit.Compact ? phase + "\n" + _countdown.text
                    : $"{(riteHalted ? "RITE HALTED" : phase)} · CLOSES {Format.Date(Balance.Deadline).ToUpperInvariant()}";
            }
            for (int i = 0; i < _speed.Count; i++)
            {
                _speed[i].Active = s.Speed == i && !placing && !over;
                _speed[i].SetEnabled(!placing && !over);
            }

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
                _dreadRate.style.color = Palette.Muted;
                _dread.parent.tooltip = $"The dark currency of the rites, distilled from sacrifice, regional Madness (Madness/{Js.Num(Balance.MadnessDreadDivisor)}/month), and omens.\nSites demand 60, 100, and 160. The final rite demands 100.";
            }
            if (!usesRite) _dread.parent.tooltip = $"Sacrifices, omens and Madness yield Dread. Each cell generates Madness/{Js.Num(Balance.MadnessDreadDivisor)} Dread per month.";
            _followers.text = Format.Count(Derived.TotalFollowers(s));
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
            _awarenessValue.style.color = s.Awareness >= 60 ? Palette.DangerBright : Palette.Lamp;

            if (usesRite) RefreshRiteLedger(s, riteStatus, riteHalted, placing, over);
            else RefreshObjective(s, over);
            SetModalOpen(Dialogs != null && Dialogs.IsOpen);
            Kit.SetVisible(_prompt, placing);
            RebuildThreats(s, contentRect.width - (Selected == "" ? 0 : Panel.Width));
            Panel.Refresh();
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
            Kit.SetVisible(_rite, false);
            Kit.SetVisible(_ward, false);
            Kit.SetVisible(_siteForecast, false);
            Kit.SetVisible(_bannerText, false);
            Kit.SetVisible(_banner, !over);
            bool canConcede = GameEngine.CanConcede(s);
            _bannerHead.text = goal;
            _bannerHead.style.color = canConcede ? Palette.DangerBright : Palette.CultBright;
            Kit.SetVisible(_concede, canConcede);
            _concede.text = "CONCEDE";
            _concede.tooltip = "End this chronicle in defeat.";
        }

        void RefreshRiteLedger(GameState s, RiteStatus riteStatus, bool riteHalted, bool placing, bool over)
        {
            int ready = Derived.ReadySites(s);
            _sites.State = s;
            bool inRite = s.Status == "awakening";
            string sitesTitle = inRite ? (riteHalted ? "RITE HALTED" : "FINAL RITE") : "SITES READY";
            string sitesCount = inRite ? $"{riteStatus.Progress}/{riteStatus.Required}" : $"{ready}/{Balance.RequiredSites}";
            _sitesCaption.text = sitesTitle;
            _sitesCaption.style.color = riteHalted ? Palette.DangerBright : Palette.LampDim;
            _sitesValue.text = sitesCount;
            _sitesValue.style.color = riteHalted ? Palette.DangerBright : ready > 0 || inRite ? Palette.CultBright : Palette.Lamp;
            RitualForecast forecast = Forecast.Ritual(s);
            string forecastCopy = s.Status == "alignment" && ready >= Balance.RequiredSites && s.Dread < Balance.FinalDread
                ? Prose.AwakeningReason(s) : Prose.ForecastText(forecast.Message);
            _sitesBox.tooltip = riteHalted
                ? "RITE HALTED — " + Notes.RiteHaltedSummary(riteStatus) + "\n" + forecastCopy
                : forecastCopy;
            RefreshRite(s);
            Kit.SetVisible(_ward, !Kit.Compact && s.Status == "playing" && s.Progress is CthulhuProgress);
            if (s.Progress is CthulhuProgress dreams)
                _ward.text = $"Ward {dreams.Ward}/{Deep.WardMonths}\n" + (dreams.Ward >= Deep.WardMonths ? "Breach protected" :
                    ready > 0 ? "Weaving · +1/month" : "Hold one ready site");
            RefreshBanner(s, forecast, forecastCopy, riteStatus, placing, over);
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
            bool riteHealthy = margin.Fits && !riteHalted;

            Kit.SetVisible(_bannerHeadRow, !quiet || canConcede);
            _bannerHead.text = Notes.ForecastHeadline(s, margin);
            _bannerHead.style.color = doomed || riteHalted ? Palette.DangerBright : rite ? Palette.CultBright : Palette.WarnBright;
            Kit.SetVisible(_concede, canConcede);

            Kit.SetVisible(_riteBar, rite);
            _riteBar.Max = riteStatus.Required;
            _riteBar.Value = riteStatus.Progress;
            _riteBar.FillColor = riteHealthy ? Palette.CultBright : Palette.DangerBright;

            Kit.SetVisible(_riteHaltedBox, riteHalted);
            string haltedSummary = riteHalted ? Notes.RiteHaltedSummary(riteStatus, Kit.Compact) : "";
            if (riteHalted)
                _riteHaltedText.text = string.IsNullOrEmpty(haltedSummary)
                    ? "RITE HALTED — sustain three consecrated sites to resume the chant."
                    : "RITE HALTED — " + haltedSummary;

            Kit.SetVisible(_bannerCause, doomed);
            if (doomed) _bannerCause.text = Notes.RiteDoomedCause(s, margin);

            bool hasForecastDetail = (forecast.Urgent || rite) && !doomed && !quiet;
            Kit.SetVisible(_bannerToggle, hasForecastDetail);
            _bannerToggle.text = _bannerExpanded ? "LESS" : "MORE";
            bool showForecastText = hasForecastDetail && _bannerExpanded;
            Kit.SetVisible(_bannerText, showForecastText);
            _bannerText.text = forecastCopy;
            _banner.tooltip = doomed ? _bannerHead.text + " — " + _bannerCause.text : riteHalted ? _riteHaltedText.text + "\n" + forecastCopy : forecastCopy;

            _siteForecast.RefreshSites(s, margin, riteStatus, level, haltedSummary);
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
                _talents.text = $"0 / {total} seals";
                _talents.style.color = StyleKeyword.Null;
                _talents.tooltip = $"Talents unlock as seals open ({total} in this difficulty).  (T)";
                return;
            }

            if (unused > 0 && !over)
            {
                int shortBy = cost - (int)Math.Floor(s.Influence);
                bool affordable = shortBy <= 0;
                _talents.text = Kit.Compact ? $"{cost} Inf" : $"Choose · {cost} Inf";
                _talents.EnableInClassList("aw-on", affordable);
                _talents.EnableInClassList("aw-unavailable", !affordable);
                _talents.style.color = StyleKeyword.Null;
                _talentsNote.text = unused == 1 ? "1 SEAL UNBROKEN" : $"{unused} SEALS UNBROKEN";
                _talentsNote.style.color = affordable ? Palette.CultBright : Palette.WarnBright;
                _talents.tooltip = affordable
                    ? $"{unused} unbroken {(unused == 1 ? "seal" : "seals")} · next talent costs {cost} Influence  (T)"
                    : $"{unused} unbroken {(unused == 1 ? "seal" : "seals")} · need {shortBy} more Influence to take a talent  (T)";
                return;
            }

            _talents.EnableInClassList("aw-on", false);
            _talents.EnableInClassList("aw-unavailable", false);
            _talents.text = $"{taken} / {total} seals";
            _talents.style.color = taken > 0 ? Palette.Cult : StyleKeyword.Null;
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
            int riteMonths = CthulhuRite.RiteMonthsFor(s);
            bool procession = GameEngine.HasTalent(s, "great_procession") && riteMonths < Balance.FinalMonths;
            _rite.EnableInClassList("aw-primary", ready);
            _rite.EnableInClassList("aw-button", !ready);
            if (!ready)
            {
                _rite.text = Kit.Compact ? "Check Rite" : "Final Rite · unready";
                _rite.tooltip = Prose.AwakeningReason(s);
                _rite.style.color = Palette.Muted;
                _rite.style.paddingLeft = _rite.style.paddingRight = 18;
                _rite.style.paddingTop = 9;
                _rite.style.paddingBottom = 10;
                _rite.style.fontSize = 21;
            }
            else
            {
                _rite.text = procession
                    ? (Kit.Compact ? "Procession" : $"Lead Procession · {riteMonths} mo")
                    : (Kit.Compact ? "Begin Rite" : "Begin the Final Rite");
                _rite.tooltip = procession
                    ? $"The Great Procession stands ready ({CthulhuRite.ProcessionRegions(s)} open realms). Spend 100 Dread and sustain three altars for {riteMonths} months."
                    : $"The stars stand right. Spend 100 Dread and sustain three altars for {riteMonths} months.";
                _rite.style.color = StyleKeyword.Null;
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

        // The first deadline is always visible. The complete list holds the clock while browsing.
        void RebuildThreats(GameState s, float width)
        {
            if (s == null || !(width > 0)) return;
            var entries = Notes.Deadlines(s);
            _urgent = entries.Any(item => item.months <= 3 || !item.vale && Notes.Cornered(s, item.id));
            int slot = Kit.Compact ? 270 : 312;
            int limit = Math.Max(1, (int)((width - 120) / slot));
            int shown = Math.Min(entries.Count, limit);
            // The next page of the chronicle takes a free place after the threats; without one it waits in the full list.
            var herald = Notes.Herald(s);
            bool showHerald = herald != null && shown < limit;
            int listed = entries.Count + (herald != null ? 1 : 0), cards = shown + (showHerald ? 1 : 0);
            bool showTicker = width - cards * slot - (cards < listed ? 120 : 0) >= 350;
            Kit.SetVisible(_tickerBox, showTicker);
            string Tooltip(string region, bool inspector) => inspector ? Prose.ValeRisk(s) :
                Prose.ThreatName(s.Regions[region].Threat.Kind) + "\nIf ignored: " + Prose.ThreatDescribe(s, s.Regions[region]);
            string key = shown + "|" + string.Join("|", entries.Select(item =>
                $"{item.id}:{item.vale}:{item.months}:{(!item.vale && Notes.Cornered(s, item.id))}:{Tooltip(item.id, item.vale)}")) + "|" + showHerald + herald;
            if (_threatsShown == key) return;
            _threatsShown = key;
            _threats.Clear();
            foreach (var (id, vale, months) in entries.Take(shown))
            {
                bool cornered = !vale && Notes.Cornered(s, id);
                string title = Notes.Dispatch(s, id, vale);
                Action open = () => OpenDispatch(id, vale);
                var button = new Button(open) { name = vale ? "vale-dispatch" : "threat-card-" + id, userData = open, focusable = false };
                button.AddToClassList("aw-dispatch");
                button.style.minWidth = slot - 14; // A long title widens its card; the row keeps room for it.
                button.style.height = DispatchHeight - 4;
                var due = Kit.Label($"{months} mo", 17, vale ? Palette.Text : Palette.PaperLight, Fonts.TypeBold);
                due.style.backgroundColor = vale ? Palette.Paper : Palette.Danger;
                due.style.paddingLeft = due.style.paddingRight = 7;
                due.style.paddingTop = due.style.paddingBottom = 4;
                due.style.flexShrink = 0;
                button.Add(due);
                var copy = Kit.VBox(0);
                copy.style.marginLeft = 8;
                copy.Add(Kit.Label(title, 17, Palette.Lamp, Fonts.BodyBold));
                if (cornered || months <= 3)
                {
                    var warning = Kit.Caption(cornered ? "Cornered · Open" : "Urgent · Open", Palette.DangerBright);
                    warning.name = cornered ? "threat-cornered-" + id : "urgent-dispatch-" + id;
                    copy.Add(warning);
                }
                else if (Kit.Compact && shown == 1)
                    copy.Add(Kit.Caption(Kit.Touch ? "Tap to respond" : "Open to respond", Palette.CultBright));
                button.Add(copy);
                button.tooltip = Tooltip(id, vale);
                _threats.Add(button);
            }
            if (showHerald)
            {
                var (title, months, stake) = herald.Value;
                Action open = () => OpenDialog("deadlines");
                var button = new Button(open) { name = "herald-dispatch", userData = open, focusable = false, tooltip = stake };
                button.AddToClassList("aw-dispatch");
                button.style.minWidth = slot - 14;
                button.style.height = DispatchHeight - 4;
                var due = Kit.Label($"{months} mo", Kit.Compact ? 14 : 17, Palette.Text, Fonts.TypeBold);
                due.style.backgroundColor = Palette.Paper;
                due.style.paddingLeft = due.style.paddingRight = 7;
                due.style.paddingTop = due.style.paddingBottom = 4;
                due.style.flexShrink = 0;
                button.Add(due);
                var copy = Kit.VBox(0);
                copy.style.marginLeft = 8;
                copy.Add(Kit.Label(title, Kit.Compact ? 14 : 17, Palette.Lamp, Fonts.BodyBold));
                if (s.God == OldGods.Cthulhu && Stories.CanOfferPactEarly(s)) copy.Add(Kit.Caption($"Or at {Balance.PactInfluence} Influence", Palette.OmenBright));
                button.Add(copy);
                _threats.Add(button);
            }
            if (listed > cards)
            {
                var all = Kit.Button($"All · {listed}", () => OpenDialog("deadlines"));
                all.name = "all-deadlines";
                all.style.minHeight = Kit.Touch ? 42 : 34;
                all.style.fontSize = 16;
                _threats.Add(all);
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
            Stack toast = Kit.Panel(Palette.Hex("e3d5a6"), Palette.Alpha(Palette.PaperEdge, 0.8f), new Vector4(12, 8, 14, 9));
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
            float shown = kind != "refused" ? 4.5f : 2.5f;
            toast.style.opacity = Kit.ReducedMotion ? 1f : 0f;
            float started = Time.unscaledTime;
            IVisualElementScheduledItem fade = null;
            fade = toast.schedule.Execute(() =>
            {
                float t = Time.unscaledTime - started;
                float fadeIn = Kit.ReducedMotion ? 0f : 0.18f;
                float fadeOut = Kit.ReducedMotion ? 0.01f : 0.5f;
                if (t < fadeIn) toast.style.opacity = t / fadeIn;
                else if (t < fadeIn + shown) toast.style.opacity = 1f;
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
            _note.style.width = Kit.Compact ? 340 : 380;
            _note.style.visibility = Visibility.Hidden;
            Stack head = Kit.HBox(8);
            head.style.alignItems = Align.FlexStart;
            Stack titles = Kit.VBox(0);
            titles.style.flexGrow = 1;
            titles.style.flexShrink = 1;
            titles.Add(Kit.Caption("Note", Palette.Cult));
            titles.Add(Kit.Label(hint.title, 20, Palette.Text, Fonts.DisplaySc));
            head.Add(titles);
            head.Add(new IconButton("close", "Dismiss", DismissNote, true));
            _note.Add(head);
            _noteBody = Kit.Body(hint.text, 15, Palette.Text);
            _noteBody.name = "note-body";
            _note.Add(_noteBody);
            Button ok = Kit.Link(Kit.Touch ? "GOT IT" : "GOT IT  (N)", DismissNote);
            ok.style.color = Palette.Cult;
            _note.Add(ok);
            Insert(IndexOf(Panel), _note);
            _note.RegisterCallback<GeometryChangedEvent>(_ => { QueueLayout(); Map.RefreshLabels(); });
            _noting = false;
            QueueLayout();
            if (!Kit.ReducedMotion)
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
            GoalStep active = _game.Settings.HideGoals ? null : Notes.ActiveGoal(s);
            if (active == null)
            {
                _goalsShown = "";
                Kit.SetVisible(_goals, false);
                _goals.style.visibility = Visibility.Hidden;
                return;
            }
            var all = Notes.FirstRunGoals(s);
            int done = all.Count(g => g.Done);
            string key = string.Join("|", active.Id, active.Title, active.Detail, active.Overdue, done);
            Kit.SetVisible(_goals, true);
            if (key == _goalsShown && _goals.childCount > 0) return;
            _goalsShown = key;
            _goals.Clear();
            Color accent = active.Overdue ? Palette.Warn : Palette.Cult;
            _goals.style.borderLeftColor = accent;
            Stack head = Kit.HBox(8);
            Label cap = Kit.Caption($"Suggested goals · {done}/{all.Count}", accent);
            cap.style.flexGrow = 1;
            head.Add(cap);
            Action hideAction = () => _game.SetHideGoals(true);
            Button hide = Kit.Link("HIDE", hideAction);
            hide.userData = hideAction;
            hide.tooltip = "Show goals again in Menu → Settings.";
            head.Add(hide);
            _goals.Add(head);
            _goals.Add(Kit.Body(active.Title, Kit.Compact ? 14 : 16, Palette.Text, Fonts.BodyBold));
            _goals.Add(Kit.Body(active.Detail, Kit.Compact ? 12 : 14, active.Overdue ? Palette.Warn : Palette.Muted, Fonts.Body));
            _goals.tooltip = string.Join("\n", all.Select(g => (g.Done ? "◆ " : "○ ") + g.Title)) + "\nShow or hide goals in Menu → Settings.";
        }
    }
}
