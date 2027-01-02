using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>
    /// The selected region's case file: its people, what threatens it, and what the cult can do
    /// there. Port of godot/ui/region_panel.gd. With a mouse, hovering an action explains it and
    /// clicking performs it. On touch screens a tap only opens the explanation under that action,
    /// with a button to perform it, and the file scrolls by dragging. Actions come before the
    /// statistics so their text stays in view.
    /// </summary>
    public sealed class RegionPanel : VisualElement
    {
        public readonly (string name, string[] actions)[] Groups;

        public readonly float Width = Kit.Compact ? 372f : 462f;
        public string Region = "";
        public string Group = "CULT";

        readonly GameController _game;
        readonly GameScreen _screen;
        readonly ScrollView _scroll;
        readonly Label _scrollHint;
        bool _hintFits = true;
        readonly Button _responseJump;
        readonly VisualElement _headingRule, _folio;
        string _plateName = "";
        readonly Stack _head, _reportHead, _navigation;
        readonly Stack _body;
        readonly Label _file, _name, _stance, _grace;
        readonly VisualElement _stats;
        readonly Stack _people, _summary;
        readonly PopulationBar _population;
        readonly Stack _cards, _profile;
        readonly Stack _tabs;
        readonly Stack _tabGuide;
        readonly Stack _actions;
        readonly Stack _detail;
        readonly Stack _mysticism;
        readonly Label _noCell;
        readonly Dictionary<string, (Button button, Label title, Label cost, Label aware, Label note, Label brief)> _rows = new Dictionary<string, (Button, Label, Label, Label, Label, Label)>();
        string _selectedId = "";
        string _previewId = "";
        string DetailId => _selectedId != "" ? _selectedId : _previewId;
        Button _perform;
        string _detailShown = "";
        bool _tabGuideOpen;
        readonly Label _brief;
        readonly Stack _sections, _dispatch, _orders;
        readonly Button _threatTab, _regionTab, _valeTab;
        readonly List<(string id, Button stamp)> _answers = new List<(string, Button)>();
        string _answerId = "";
        string _section = "region";
        public string Section => _section;
        bool _markingTabs;
        internal string HeldDispatch { get; private set; } = "";
        GameState _previousDispatches;

        public RegionPanel(GameController game, GameScreen screen)
        {
            _game = game;
            var god = game.State.God;
            Groups = new (string name, string[] actions)[]
            {
                ("CULT", new[] { "recruit", "expand", "reveal", "hide", "conceal", "bury", "counter", "scatter", "silence" }),
                ("RITES", new[] { "sacrifice", "manifest", "prepare", "restore", "consume" }.Where(god.Actions.ContainsKey).ToArray()),
                ("DEEP", god.Powers.Where(id => id != "consume").OrderByDescending(id => id == "intercept" || id == "sabotage").ToArray()),
                ("OMENS", new[] { "exploit", "convert", "reveal_figure" }.Where(god.Actions.ContainsKey).ToArray()),
            }.Where(group => group.actions.Length > 0).ToArray();
            _screen = screen;
            _previousDispatches = game.State;
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (HeldDispatch != "") _game.Release();
            });
            name = "region-panel";
            Kit.Box(this, Palette.Paper, Palette.DeskEdge, 1, Vector4.zero);
            Kit.AddGrain(this, 0.14f);
            style.position = Position.Absolute;
            style.right = 0;
            style.width = Width;
            style.top = screen.Top;
            style.bottom = screen.Bottom;

            _scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            _scroll.AddToClassList("aw-scroll");
            _scroll.style.flexGrow = 1;
            _scroll.style.flexShrink = 1;
            _scroll.style.minHeight = 0;
            _scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            _reportHead = Kit.VBox(2);
            _reportHead.name = "dispatch-header";
            if (!Kit.Compact) _reportHead.style.marginTop = 8;
            _reportHead.style.marginLeft = _reportHead.style.marginRight = 14;
            Kit.SetVisible(_reportHead, false);
            Add(_reportHead);
            Add(_scroll);
            _scrollHint = Kit.Label("", 13, Palette.Text, Fonts.TypeBold);
            _scrollHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _scrollHint.name = "file-scroll-hint";
            _scrollHint.style.height = 22;
            _scrollHint.style.marginLeft = _scrollHint.style.marginRight = 14;
            _scrollHint.style.marginBottom = 6;
            _scrollHint.style.borderTopWidth = 1;
            _scrollHint.style.borderTopColor = Palette.PaperEdge;
            Kit.AddGrain(_scrollHint);
            _scrollHint.style.flexShrink = 0;
            Add(_scrollHint);
            _responseJump = Kit.Button("View responses", JumpInReport);
            _responseJump.name = "response-jump";
            _responseJump.userData = (Action)JumpInReport;
            _responseJump.style.height = Kit.Touch ? Kit.Physical(44) : 44;
            _responseJump.style.flexShrink = 0;
            Kit.SetVisible(_responseJump, false);
            _navigation = Kit.HBox(4);
            _navigation.style.marginLeft = _navigation.style.marginRight = 14;
            _navigation.style.marginBottom = 6;
            _navigation.Add(_responseJump);
            _responseJump.style.flexGrow = 1;
            Add(_navigation);
            _scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => ScrollHint());
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => ScrollHint());
            _scroll.verticalScroller.valueChanged += _ => schedule.Execute(ScrollHint);
            _body = Kit.VBox(Kit.Compact ? 5 : 8);
            // The legend wraps with a 12-unit overhang, as do the mounted card edges.
            _body.style.paddingLeft = _body.style.paddingRight = 14;
            _body.style.paddingTop = _body.style.paddingBottom = Kit.Compact ? 10 : 14;
            _scroll.Add(_body);

            _folio = new VisualElement { name = "file-plate", pickingMode = PickingMode.Ignore };
            if (!Kit.Compact)
            {
                _scroll.contentContainer.style.minHeight = Length.Percent(100);
                _folio.style.flexGrow = 1;
                _folio.RegisterCallback<GeometryChangedEvent>(_ => FitPlate());
                _scroll.Add(_folio);
            }
            _head = Kit.HBox(8);
            _head.style.alignItems = Align.FlexStart;
            Stack titles = Kit.VBox(0);
            titles.style.flexGrow = 1;
            titles.style.flexShrink = 1;
            _file = Kit.Caption("", Palette.Faint);
            _name = Kit.Body("", Kit.Compact ? 26 : 36, Palette.Text, Fonts.Display);
            _stance = Kit.Body("", 13, Palette.Cult, Fonts.TypeBold);
            _grace = Kit.Body("", 12, Palette.Cult, Fonts.TypeBold);
            _grace.name = "region-threat-grace";
            _grace.tooltip = "After Obstruct or Silence, hunters pass this cell over until the hush ends.";
            Kit.SetVisible(_grace, false);
            if (!Kit.Compact) titles.Add(_file);
            titles.Add(_name);
            if (!Kit.Compact)
            {
                titles.Add(_stance);
                titles.Add(_grace);
            }
            else _head.style.alignItems = Align.Center;
            _head.Add(titles);
            _head.Add(SheetUI.CloseButton(_screen.Deselect));
            _body.Add(_head);
            _headingRule = Kit.Rule();
            _body.Add(_headingRule);

            _stats = new VisualElement();
            _stats.style.flexDirection = FlexDirection.Row;
            _stats.style.flexWrap = Wrap.Wrap;

            _people = Kit.VBox(6);
            _people.Add(Kit.Caption("Souls · faithful in verdigris"));
            _population = new PopulationBar();
            _people.Add(_population);
            _people.pickingMode = PickingMode.Position;

            _sections = Kit.HBox(4);
            Button Section(string id, string title)
            {
                var button = new Button { name = "section-" + id, text = title, focusable = false };
                button.AddToClassList("aw-tab");
                if (Kit.Compact)
                {
                    button.style.fontSize = 16;
                    button.style.whiteSpace = WhiteSpace.Normal;
                    button.style.letterSpacing = 0;
                    button.style.paddingLeft = button.style.paddingRight = 3;
                }
                if (Kit.Touch) button.style.minHeight = Kit.Physical(44);
                Tap(button, () =>
                {
                    if (id == "region") OpenSection(id);
                    else _screen.OpenDispatch(Region, id == "vale");
                });
                _sections.Add(button);
                return button;
            }
            _threatTab = Section("threat", "Threat");
            _valeTab = Section("vale", "Vale");
            _regionTab = Section("region", "Region");
            _body.Add(_sections);
            _dispatch = Kit.VBox(4);
            _dispatch.RegisterCallback<GeometryChangedEvent>(_ => ScrollHint());
            _body.Add(_dispatch);
            _orders = Kit.VBox(Kit.Compact ? 5 : 8);
            _body.Add(_orders);
            _cards = Kit.VBox(10);
            _profile = Kit.VBox(Kit.Compact ? 6 : 10);
            _tabs = Kit.HBox(3);
            _tabs.style.alignItems = Align.Stretch;
            string TabHint(string group) => god.Victory.UsesRite || group == "CULT" ? Notes.TabDescriptions[group]
                : group == "RITES" ? "Offer followers for Dread and use manifestations to draw converts."
                : group == "OMENS" ? "Claim nightmares and people of note." : $"Invoke the powers of {god.Name}.";
            foreach (var group in Groups)
            {
                string groupName = group.name;
                var tab = new Button { text = Capitalize(groupName), focusable = false, name = groupName };
                tab.AddToClassList("aw-tab");
                if (Kit.Touch) tab.style.minHeight = Kit.Physical(44);
                Tap(tab, () => SetGroup(groupName));
                tab.tooltip = TabHint(groupName);
                _tabs.Add(tab);
            }
            _tabGuide = Kit.Panel(Palette.PaperLight, Palette.Cult, new Vector4(12, 8, 12, 9), 0.08f, 4);
            _tabGuide.name = "tab-guide";
            _tabGuide.style.borderLeftWidth = 3;
            Stack guideHead = Kit.HBox(8);
            Label guideTitle = Kit.Caption(Notes.TabsHintTitle, Palette.Cult);
            guideTitle.style.flexGrow = 1;
            guideHead.Add(guideTitle);
            Button guideOk = Kit.Link("GOT IT", null);
            guideOk.style.color = Palette.Cult;
            Tap(guideOk, DismissTabGuide);
            guideHead.Add(guideOk);
            _tabGuide.Add(guideHead);
            string guide = god.Victory.UsesRite ? Notes.TabsHintText : string.Join(" ", Groups.Select(g => g.name + " · " + TabHint(g.name)));
            _tabGuide.Add(Kit.Body(guide, 14, Palette.Text));
            Kit.SetVisible(_tabGuide, false);
            _actions = Kit.VBox(0);
            _detail = Kit.VBox(4);
            _detail.name = "order-detail";
            if (Kit.Compact) _detail.Gap = 2;
            _detail.AddToClassList("aw-order-detail");
            _mysticism = Kit.VBox(4);
            _mysticism.name = "mysticism-panel";

            // Site and omen reports can fill a short file by themselves. Keep the orders
            // above them, with pending deadlines on the tabs.
            _brief = Kit.Body("", 14, Palette.Omen);
            _orders.Add(_tabs);
            if (!Kit.Compact) _orders.Add(_tabGuide);
            _orders.Add(_actions);
            _noCell = Kit.Body("", 15, Palette.Muted);
            _noCell.name = "no-cell-note";
            if (Kit.Compact)
            {
                _orders.Add(_file);
                _orders.Add(_stance);
                _orders.Add(_grace);
            }
            _orders.Add(_noCell);
            _orders.Add(_brief);
            _orders.Add(_profile);
            if (Kit.Compact) _orders.Add(_tabGuide);
            _orders.Add(_cards);
            _orders.Add(_mysticism);
            _summary = Kit.VBox(8);
            if (Kit.Compact) _body.Add(_summary);
            else
            {
                _summary.style.paddingLeft = _summary.style.paddingRight = _summary.style.paddingBottom = 14;
                _summary.Add(Kit.Rule());
                Add(_summary);
            }
            _summary.Add(_stats);
            _summary.Add(_people);
            Kit.SetVisible(this, false);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void LayoutSetGroup(string group) => SetGroup(group);
        internal bool LayoutActionVisible(string action) => Kit.IsVisible(_rows[action].button);
        // Toolkit has no combined minimum size. Check the laid-out content and its descendants
        // instead, including horizontal overflow that a fixed-width ScrollView would clip.
        internal float LayoutContentWidth
        {
            get
            {
                Rect bounds = worldBound;
                float right = bounds.xMax;
                float left = bounds.xMin;
                void Visit(VisualElement node)
                {
                    if (node.resolvedStyle.display == DisplayStyle.None || node.resolvedStyle.visibility == Visibility.Hidden) return;
                    right = Mathf.Max(right, node.worldBound.xMax);
                    left = Mathf.Min(left, node.worldBound.xMin);
                    foreach (var child in node.Children()) Visit(child);
                }
                Visit(_body);
                Visit(_stats);
                Visit(_people);
                return right - left;
            }
        }
        internal void LayoutExplain(string action)
        {
            _selectedId = "";
            Choose(action);
        }
#endif

        static string Capitalize(string upper) => upper.Substring(0, 1) + upper.Substring(1).ToLowerInvariant();

        public bool Shown => !string.IsNullOrEmpty(Region);

        // The footer stays outside the ScrollView. A second tap can return to the report,
        // but never lands on a newly revealed response.
        float ResponseOffset => Mathf.Clamp(_answers[0].stamp.worldBound.yMin
            - _scroll.contentContainer.worldBound.yMin - 6, 0, _scroll.verticalScroller.highValue);

        // An illustration uses the leftover paper without pushing the orders below the fold.
        void FitPlate()
        {
            Rect paper = _folio.contentRect;
            if (_plateName == "" || !(paper.height >= 96 && paper.width > 0))
            {
                _folio.Clear();
                return;
            }
            var texture = Plates.Ink(_plateName);
            float width = Mathf.Floor(Mathf.Min(paper.width - 60, (paper.height - 22) * texture.width / texture.height));
            if (_folio.childCount == 1 && _folio[0].name == "plate-" + _plateName && _folio[0].style.width.value.value == width) return;
            _folio.Clear();
            var plate = Plates.Print(_plateName, width, Palette.Text);
            plate.style.position = Position.Absolute;
            plate.style.top = 10;
            plate.style.left = Mathf.Round((paper.width - width) / 2);
            _folio.Add(plate);
        }

        void ScrollHint()
        {
            bool overflow = _scroll.contentContainer.layout.height > _scroll.contentViewport.layout.height + 1;
            bool jump = Kit.Touch && overflow && _section != "region" && _answers.Count > 0;
            bool review = _section == "region" && _perform != null;
            Kit.SetVisible(_navigation, jump || review || Kit.Compact && _section != "region");
            Kit.SetVisible(_responseJump, jump);
            if (Kit.Compact && _section == "region")
            {
                // At the largest sizes the hint's own line is what cuts the first order: the scrollbar says enough there.
                // Rows rebuilt this frame have no size yet, and may never send an event: the last answer stands.
                const float HintSpace = 28;
                var order = _actions.Children().OfType<Button>().FirstOrDefault(Kit.IsVisible);
                float room = _scroll.contentViewport.layout.height - (Kit.IsVisible(_scrollHint) ? 0 : HintSpace);
                if (order != null && order.layout.height > 0)
                    _hintFits = order.worldBound.yMax - _scroll.contentContainer.worldBound.yMin <= room + 1;
            }
            Kit.SetVisible(_scrollHint, !review && _section == "region" && (!Kit.Compact || _hintFits));
            if (jump)
                _responseJump.text = _scroll.scrollOffset.y > 0 && _scroll.scrollOffset.y >= ResponseOffset - 1
                    ? "Back to report" : "View responses";
            _scrollHint.style.visibility = overflow ? Visibility.Visible : Visibility.Hidden;

            float bottom = _scroll.contentViewport.worldBound.yMax;
            if (Kit.Compact && _section == "region")
            {
                // Show an order or statistic as a unit when it crosses the bottom of the file.
                void KeepWhole(VisualElement item)
                {
                    Rect rect = item.worldBound;
                    bool cut = rect.yMin < bottom && rect.yMax > bottom + 1 &&
                        rect.height < _scroll.contentViewport.layout.height;
                    item.style.visibility = cut ? Visibility.Hidden : StyleKeyword.Null;
                }
                var first = _actions.Children().OfType<Button>().FirstOrDefault(Kit.IsVisible);
                foreach (var row in _rows.Values)
                {
                    if (row.button == first) row.button.style.visibility = StyleKeyword.Null;
                    else KeepWhole(row.button);
                }
                foreach (var cell in _stats.Children()) KeepWhole(cell);
            }
            // A partial response is safe to show. Its first tap calls RevealTerms before it can be signed.
            if (!overflow || jump || review || _section != "region") return;
            if (_scroll.scrollOffset.y >= _scroll.verticalScroller.highValue - 2)
                _scrollHint.text = "↑ Return to tabs";
            else if (_game.State.Status == "placing" && _profile.worldBound.yMax > bottom) _scrollHint.text = "↓ Regional traits";
            else
            {
                var below = new List<string>();
                if (Kit.IsVisible(_actions) && _actions.worldBound.yMax > bottom) below.Add("Orders");
                if (Kit.Compact && Kit.IsVisible(_stats) && _stats.worldBound.yMax > bottom)
                {
                    if (_stats.Q("stat-exposure")?.worldBound.yMax > bottom) below.Add("Exposure");
                    if (_stats.Q("stat-madness") != null) below.Add("Madness");
                }
                if (below.Count == 0) below.Add(Kit.Compact ? "Souls" : "Case notes");
                _scrollHint.text = "↓ " + string.Join(" · ", below);
            }
        }

        void JumpInReport()
        {
            if (_section == "region" || _answers.Count == 0) return;
            _answerId = "";
            foreach (var answer in _answers) MarkAnswer(answer.stamp, false);
            _game.Sfx.Play("tab");
            float target = ResponseOffset;
            _scroll.scrollOffset = _scroll.scrollOffset.y >= target - 1 ? Vector2.zero : new Vector2(0, target);
            ScrollHint();
        }

        internal void HoldDispatch(string section)
        {
            if (HeldDispatch == "") _game.Hold();
            HeldDispatch = section;
            ShowHold();
        }

        internal void ShowHold()
        {
            if (HeldDispatch == "") return;
            _screen.Q<Label>("clock-status").text = "PAUSED";
            foreach (var key in _screen.Q("speeds").Children().OfType<IconButton>()) key.Active = key.name == "pause";
        }

        void EndReview()
        {
            if (HeldDispatch == "") return;
            HeldDispatch = "";
            _game.Release();
            _screen.SetModalOpen(_screen.Dialogs.IsOpen);
        }

        public void ShowRegion(string id)
        {
            if (Shown && string.IsNullOrEmpty(id)) _game.Sfx.Play("click");
            if (id != Region) EndReview();
            bool compare = _selectedId == "sacrifice" && Group == "RITES";
            _previewId = "";
            if (!string.IsNullOrEmpty(id) && id != Region) _game.Sfx.Play("paper");
            Region = id ?? "";
            _section = "region";
            _answerId = "";
            _scroll.scrollOffset = Vector2.zero;
            Kit.SetVisible(this, Shown);
            _selectedId = compare && Shown ? "sacrifice" : "";
            if (!Shown)
            {
                _screen.Map.CompareSacrifice(false);
                _tabGuideOpen = false;
                Kit.SetVisible(_tabGuide, false);
                return;
            }
            BuildRows();
            Refresh();
            if (_selectedId != "") ScrollTo(_rows[_selectedId].button);
        }

        public void OpenSection(string section)
        {
            if (section != _section) _game.Sfx.Play("tab");
            _section = section;
            _previewId = "";
            _answerId = "";
            _selectedId = "";
            _scroll.scrollOffset = Vector2.zero;
            Refresh();
        }

        void DismissTabGuide()
        {
            _tabGuideOpen = false;
            Kit.SetVisible(_tabGuide, false);
            if (!_game.HintSeen(Notes.TabsHintId)) _game.MarkHint(Notes.TabsHintId);
        }

        void SetGroup(string groupName)
        {
            if (groupName != Group || _section != "region") _game.Sfx.Play("tab");
            _section = "region";
            _answerId = "";
            Group = groupName;
            _selectedId = "";
            _scroll.scrollOffset = Vector2.zero;
            BuildRows();
            Refresh();
        }

        /// <summary>
        /// Connects a button so that, on touch screens, a drag that scrolls the file does not also
        /// press whatever was under the finger.
        /// </summary>
        void Tap(Button button, Action action)
        {
            if (!Kit.Touch)
            {
                button.clicked += action;
                return;
            }
            float scrolledAt = 0;
            button.RegisterCallback<PointerDownEvent>(_ => scrolledAt = _scroll.scrollOffset.y, TrickleDown.TrickleDown);
            button.clicked += () =>
            {
                if (Mathf.Abs(_scroll.scrollOffset.y - scrolledAt) < 8) action();
            };
        }

        void Perform(string action)
        {
            if ((action == "sacrifice" || _game.State.God.Powers.Contains(action)) && GameEngine.PreviewAction(_game.State, action, Region).Ok)
                _screen.Dialogs.OpenPower(action, Region);
            else
            {
                // A tapped order is spent: leaving it open would show the price of something just bought.
                if (Kit.Touch) _selectedId = "";
                _game.Act(action, Region);
            }
        }

        // Card shortcuts must not bypass the touch preview that the same action has in its tab.
        void OrderShortcut(string action)
        {
            if (!Kit.Touch) Perform(action);
            else
            {
                SetGroup(Groups.First(g => g.actions.Contains(action)).name);
                Choose(action);
            }
        }

        // A phone only spends the spare height inside the existing tap target.
        void FitBrief(string action, Label title, Label brief)
        {
            bool show = !string.IsNullOrEmpty(brief.text);
            if (show && Kit.Touch && Kit.Compact)
            {
                float width = title.parent.contentRect.width;
                float Height(Label line) => line.MeasureTextSize(line.text, width - 1, MeasureMode.Exactly, 0, MeasureMode.Undefined).y;
                show = width > 1 && action != DetailId && Height(title) + Height(brief) + 9 <= Kit.Physical(44);
            }
            Kit.SetVisible(brief, show);
        }

        void BuildRows()
        {
            _actions.Clear();
            _rows.Clear();
            _detailShown = "";
            _previewId = "";
            foreach (VisualElement tab in _tabs.Children()) tab.EnableInClassList("aw-on", tab.name == Group);
            foreach (string id in Groups.First(g => g.name == Group).actions)
            {
                string action = id;
                var button = new Button { focusable = false, name = id };
                button.AddToClassList("aw-row");
                Tap(button, Kit.Touch ? (Action)(() => Choose(action)) : () => Perform(action));
                // Name on the left, price or the reason it is unavailable on the right.
                Label title = Kit.Label("", 18, Palette.Text, Fonts.Body);
                title.style.whiteSpace = WhiteSpace.Normal;
                title.style.unityTextAlign = TextAnchor.MiddleLeft;
                // The price, and under it the world awareness the action adds: that is a price too.
                Stack price = Kit.VBox(0);
                price.style.alignItems = Align.FlexEnd;
                price.style.marginLeft = 8;
                price.style.maxWidth = Length.Percent(51);
                price.pickingMode = PickingMode.Ignore;
                Label cost = Kit.Label("", 14, Palette.Muted, Fonts.TypeBold);
                cost.style.unityTextAlign = TextAnchor.MiddleRight;
                cost.style.whiteSpace = WhiteSpace.Normal;
                Label aware = Kit.Label("", 12, Palette.Danger, Fonts.TypeBold);
                aware.style.unityTextAlign = TextAnchor.MiddleRight;
                Label note = Kit.Label("", 12, Palette.Omen, Fonts.TypeBold);
                note.name = "order-note";
                note.style.unityTextAlign = TextAnchor.MiddleRight;
                price.Add(cost);
                price.Add(aware);
                price.Add(note);
                var caption = Kit.VBox(0);
                SheetUI.Equal(caption);
                caption.style.justifyContent = Justify.Center;
                caption.pickingMode = PickingMode.Ignore;
                caption.Add(title);
                Label brief = Kit.Body("", 15, Palette.Cult);
                brief.name = "order-effect";
                brief.style.unityTextAlign = TextAnchor.MiddleLeft;
                if (Kit.Touch && Kit.Compact)
                {
                    brief.style.fontSize = Mathf.Max(16, Kit.Physical(12));
                    caption.RegisterCallback<GeometryChangedEvent>(_ => FitBrief(action, title, brief));
                }
                caption.Add(brief);
                button.Add(caption);
                button.Add(price);
                if (!Kit.Touch)
                {
                    button.RegisterCallback<PointerMoveEvent>(e =>
                    {
                        // The tooltip can follow the mouse, but Enter owns the open detail.
                        if (_selectedId != "" || e.deltaPosition.sqrMagnitude == 0 || DetailId == action) return;
                        _previewId = action;
                        RefreshDetail();
                    });
                    button.RegisterCallback<PointerLeaveEvent>(_ =>
                    {
                        if (_previewId != action) return;
                        _previewId = "";
                        RefreshDetail();
                    });
                }
                _actions.Add(button);
                _rows[id] = (button, title, cost, aware, note, brief);
            }
        }

        public void Refresh()
        {
            GameState s = _game.State;
            if (_markingTabs || s == null) return;
            // Monthly updates replace all clippings. Only a newly issued dispatch lands.
            if (!ReferenceEquals(s, _previousDispatches))
            {
                if (!Kit.Still)
                {
                    foreach (var id in GameData.RegionIds)
                        if (s.Regions[id].Threat != null && _previousDispatches.Regions[id].Threat == null &&
                            _screen.Q<Button>("threat-card-" + id) is Button card) Dialogs.Land(card);
                    if (s.InspectorRegion != _previousDispatches.InspectorRegion &&
                        _screen.Q<Button>("vale-dispatch") is Button valeCard) Dialogs.Land(valeCard);
                }
                _previousDispatches = s;
            }
            if (!Shown) return;
            RegionState r = s.Regions[Region];
            bool placing = s.Status == "placing";
            bool over = GameEngine.IsOver(s);
            _file.text = !over && r.Opportunity != null
                ? $"OMENS · {r.Opportunity.ExpiresMonth - s.ElapsedMonths} MO LEFT"
                : "DOSSIER No. " + (Array.IndexOf(GameData.RegionIds, Region) + 1);
            _file.style.color = !over && r.Opportunity != null ? Palette.Omen : Palette.Faint;
            _name.text = GameData.Regions[Region].Name;
            string stance = "UNTOUCHED REALM";
            Color stanceColor = Palette.Muted;
            if (r.Population.Followers > 0)
            {
                stance = r.Public ? "OPEN CONGREGATION" : "CLANDESTINE CELL";
                stanceColor = Palette.Cult;
            }
            if (r.Scattered)
            {
                stance = $"DISPERSED  ·  {r.ScatteredUntil - s.ElapsedMonths} MO";
                stanceColor = Palette.Warn;
            }
            if (r.BacklashUntil > s.ElapsedMonths) stance += $"  ·  SCANDAL {r.BacklashUntil - s.ElapsedMonths} MO";
            if (s.God.Victory.UsesRite)
            {
                string support = (Kit.Compact && r.Site.Invested ? "SUPPORT " : "SITE SUPPORT ")
                    + $"{Format.Count(r.Population.Followers)}/{Derived.SiteRequirement(r)}";
                if (placing) stance = $"SITE NEEDS {Derived.SiteRequirement(r)} FOLLOWERS";
                else if (r.Site.Invested)
                {
                    stance += $" · {Notes.SiteState(s, r).ToUpperInvariant()}\n{support} · {r.Site.Progress}/{GameEngine.SiteMonths(s)} MO";
                    if (Notes.IsStalled(s, r)) stanceColor = Palette.Danger;
                }
                else stance += (Kit.Compact ? "\n" : " · ") + support;
            }
            _stance.text = stance;
            _stance.style.color = stanceColor;
            int grace = !placing && !over ? GameEngine.ThreatGraceLeft(s, Region) : 0;
            Kit.SetVisible(_grace, grace > 0);
            if (grace > 0) _grace.text = $"Hushed for {Format.Months(grace)}";
            _brief.text = s.God.Affinity(Region);
            if (s.Progress is CthulhuProgress history && history.CensusFrom == Region)
                _brief.text += $"\nCensus · Gave {Balance.CensusFollowers} names for {GameData.Regions[history.CensusFor].Name}.";
            bool threat = !over && r.Threat != null;
            bool vale = !over && s.InspectorRegion == Region;
            if ((_section == "vale" && !vale) || (_section == "threat" && !threat))
            {
                _section = "region";
                _answerId = "";
                _scroll.scrollOffset = Vector2.zero;
            }
            if ((HeldDispatch == "threat" && !threat) || (HeldDispatch == "vale" && !vale)) EndReview();
            ShowHold();
            bool shortReport = _section != "region";
            Kit.SetVisible(_head, !shortReport);
            Kit.SetVisible(_reportHead, shortReport);
            _body.style.paddingTop = shortReport ? 2 : Kit.Compact ? 4 : 14;
            if (!Kit.Compact)
            {
                string plate = placing ? "sleeper" : _section == "vale" ? "vale"
                    : shortReport ? Notes.ThreatTag[r.Threat.Kind].ToLowerInvariant()
                    : r.Population.Followers <= 0 ? "tide" : "";
                if (plate != _plateName)
                {
                    _plateName = plate;
                    FitPlate();
                }
            }
            Kit.SetVisible(_summary, !shortReport);
            var first = vale && (!threat || s.InspectorDue < r.Threat.DueMonth) ? _valeTab : _threatTab;
            if (_sections[0] != first)
            {
                first.SendToBack();
                _threatTab.style.marginLeft = _valeTab.style.marginLeft = 4;
                first.style.marginLeft = 0;
            }
            Kit.SetVisible(_file, !shortReport && (!Kit.Compact || (!over && r.Opportunity != null)));
            Kit.SetVisible(_stance, !shortReport);
            Kit.SetVisible(_headingRule, !shortReport && !Kit.Compact);
            if (Kit.Compact)
            {
                var host = shortReport ? _navigation : _head;
                if (_sections.parent != host) host.Insert(shortReport ? 0 : 1, _sections);
                _sections.style.marginTop = 0;
                _sections.style.width = threat && vale ? 166 : 106;
                Kit.SetVisible(_regionTab, shortReport);
            }
            else _sections.style.marginTop = shortReport ? 2 : _body.Gap;
            Kit.SetVisible(_sections, threat || vale);
            Kit.SetVisible(_threatTab, threat && !(Kit.Compact && _section == "threat"));
            Kit.SetVisible(_valeTab, vale && !(Kit.Compact && _section == "vale"));
            if (threat) _threatTab.text = (Kit.Compact ? Notes.ThreatTag[r.Threat.Kind] : "Threat") + $" {r.Threat.DueMonth - s.ElapsedMonths} mo";
            if (vale) _valeTab.text = $"Vale {s.InspectorDue - s.ElapsedMonths} mo";
            _threatTab.EnableInClassList("aw-on", _section == "threat");
            _valeTab.EnableInClassList("aw-on", _section == "vale");
            _regionTab.EnableInClassList("aw-on", _section == "region");
            Kit.SetVisible(_dispatch, _section != "region");
            Kit.SetVisible(_orders, _section == "region");
            if (!placing && s.God == OldGods.Cthulhu && (Group == "DEEP" || Group == "RITES"))
                _brief.text += $"\n{Derived.ReadySites(s)} ready · Ward {s.Cthulhu().Ward}/{Deep.WardMonths}. " +
                    (Group == "DEEP" ? "One altar sends dreams, two link cells, three turn inquiries aside." : "Each month with a ready altar before alignment weaves the ward.");
            if (!over && Notes.HasInquiry(s))
            {
                if (Group == "DEEP" || Group == "CULT" && Notes.HasTrail(s))
                    _brief.text += "\n" + Investigation.Report(s);
                if (Containment.Progress(s, Region) >= 0)
                    _brief.text += "\n" + Containment.RegionReport(s, Region) + (Group == "DEEP" ? "" : " · See Deep");
            }
            FillStats(s, r);
            _population.Population = r.Population;
            FillPopulationHint(r);
            var stamp = panel?.focusController.focusedElement as Button;
            string refocus = stamp != null && _cards.Contains(stamp) ? stamp.name : "";
            FillCards(s, r, shortReport);
            if (refocus != "") _cards.Q<Button>(refocus)?.Focus();
            ScrollHint();
            Kit.SetVisible(_profile, placing);
            Kit.SetVisible(_stats, !placing);
            Kit.SetVisible(_tabs, !placing);
            Kit.SetVisible(_actions, !placing);
            if (placing) Kit.SetVisible(_noCell, false);
            Kit.SetVisible(_detail, !placing && DetailId != "");
            Kit.SetVisible(_mysticism, !placing);
            if (placing)
            {
                Kit.SetVisible(_tabGuide, false);
                FillProfile(s);
                return;
            }
            FillMysticism();
            string goalAction = !over && !_game.Settings.HideGoals ? Notes.ActiveGoal(s)?.Action ?? "" : "";
            if (goalAction == "prepare" && r.Site.Invested) goalAction = "";
            if (!over && _section == "region" && !_tabGuideOpen && !_game.HintSeen(Notes.TabsHintId))
            {
                _tabGuideOpen = true;
                _markingTabs = true;
                _game.MarkHint(Notes.TabsHintId);
                _markingTabs = false;
            }
            Kit.SetVisible(_tabGuide, !over && _tabGuideOpen);
            Kit.SetVisible(_noCell, Group != "DEEP" && r.Population.Followers <= 0);
            if (r.Population.Followers <= 0 && Group != "DEEP")
            {
                string[] neighbors = GameData.Regions[Region].Adjacent;
                bool isolated = Derived.TotalFollowers(s) > 0 && !neighbors.Any(id => s.Regions[id].Population.Followers > 0);
                _noCell.text = isolated
                    ? "Reach this realm through a neighboring cell in " + string.Join(" or ", neighbors.Select(id => GameData.Regions[id].Name)) + "."
                    : Group == "CULT" ? "Seed a hidden cell here to unlock local orders." : "Open Cult and seed a hidden cell here first.";
                if (isolated && s.God.Powers.Contains("whisper") && GameEngine.PreviewAction(s, "whisper", Region).Ok)
                    _noCell.text += " Or use Abyssal whispers in Deep to cross the distance.";
                int landing = (int)Math.Min(Balance.ExpandAmount, Derived.Recruitable(r));
                _noCell.text += $"\n\nA new cell draws up to {landing} of {Format.Count(Derived.Recruitable(r))} potential recruits here.";
                if (s.God.Victory.UsesRite)
                    _noCell.text += $" It would need {Math.Max(0, Derived.SiteRequirement(r) - landing)} more faithful to support an altar.";
                _noCell.text += "\n" + Notes.MysticismShort(Region);
            }
            foreach (var pair in _rows)
            {
                string id = pair.Key;
                var row = pair.Value;
                ActionPreview preview = GameEngine.PreviewAction(s, id, Region);
                // On touch a blocked row still opens its explanation; only the perform button is off.
                row.button.SetEnabled(preview.Ok || Kit.Touch);
                // Rows that can never apply here are left out: worship already in its state, a cell
                // that already exists, or an answer to a threat when there is none.
                // Some Deep orders can reach a shore with no cell, even when the purse is short.
                bool hidden = id == "reveal" && r.Public || id == "hide" && !r.Public || id == "expand" && r.Population.Followers > 0
                    || Notes.Responses.Contains(id) && r.Threat == null
                    || id == "consume" && Stories.Phase(s) != 3
                    || id == "corrupt" && s.InspectorRegion != Region
                    || id == "intercept" && (!Notes.HasTrail(s) || s.Cthulhu().ClueDiverted
                        || s.Cthulhu().ClueRegion != Region && !Investigation.CanDivert(s, Region))
                    || id == "sabotage" && (!Notes.HasInquiry(s) || Containment.Progress(s, Region) != Containment.Months
                        || s.ElapsedMonths + Containment.Interruption <= Balance.PreparationMonths)
                    || id != "expand" && id != "whisper" && id != "intercept" && id != "sabotage" && r.Population.Followers <= 0 && !preview.Ok;
                Kit.SetVisible(row.button, !hidden);
                if (hidden && _selectedId == id) _selectedId = "";
                if (hidden && _previewId == id) _previewId = "";
                int restoreMonths = id == "restore" ? GameEngine.RestoreMonths(s, Region) : 0;
                bool restoreHighlight = id == "restore" && r.Site.Invested && r.Site.Recoverable > 0 && restoreMonths > 0;
                bool haltsRite = preview.Ok && preview.HaltsRite;
                bool dreamsActive = id == "sacrifice" && s.Status == "awakening" && GameEngine.HasTalent(s, "dreams_of_rlyeh") && s.Cthulhu().FinalProgress < s.Cthulhu().RiteMonthsRequired;
                int dreamMonths = dreamsActive && preview.Ok ? CthulhuRite.DreamMonths(s, Region) : 0;
                bool dreamAdvances = dreamMonths > 0;
                row.button.EnableInClassList("aw-restore-ready", restoreHighlight);
                row.button.EnableInClassList("aw-dream-ready", dreamAdvances);
                row.button.EnableInClassList("aw-halts-rite", haltsRite);
                row.button.EnableInClassList("aw-blocked", !preview.Ok);
                var blocked = Notes.Blocker(s, id, Region, preview);
                var terms = !hidden && (!Kit.Touch || preview.Ok)
                    ? Prose.OrderTerms(s, id, Region, preview) : default;
                row.brief.text = preview.Ok ? terms.brief : "";
                // Gains and costs share this line, so it stays neutral: green would call +18 Exposure good news.
                row.brief.style.color = Palette.Muted;
                if (!Kit.Touch && !hidden)
                {
                    string loss = Prose.WithAwareness(s, preview, terms.loss);
                    if (preview.HaltsRite) loss += " " + Prose.RiteWarning(preview);
                    string copy = (terms.effect + "\n" + loss).TrimEnd();
                    row.button.tooltip = preview.Ok ? copy : $"{blocked.longText} {OrderCost(id, preview)}\n{copy}";
                }
                bool marked = !haltsRite && !dreamAdvances && !restoreHighlight && goalAction == id;
                row.button.EnableInClassList("aw-goal", marked);
                row.title.text = Prose.OrderName(s, id, Region);
                Fonts.Apply(row.title, preview.Ok ? Fonts.BodyBold : Fonts.Body);
                row.title.style.color = !preview.Ok ? Palette.Faint : haltsRite ? Palette.Danger : dreamAdvances ? Palette.Omen : Palette.Text;
                Fonts.Apply(row.cost, preview.Ok ? Fonts.TypeBold : Fonts.Type);
                row.cost.style.fontSize = preview.Ok ? (Kit.Compact ? 16 : 14) : (Kit.Compact ? 14 : 13);
                row.cost.text = preview.Ok ? OrderCost(id, preview) : (!Kit.Compact && blocked.shortText.StartsWith("IN ", StringComparison.Ordinal) ? OrderCost(id, preview) + " · " + blocked.shortText
                        : Shortfall(s, preview, blocked.shortText).Replace(" · ", "\n"));
                bool showAware = preview.Ok && preview.Awareness > 0;
                bool showBuryGain = id == "bury" && preview.Ok;
                string subText = showAware ? AwarenessText(preview)
                    : showBuryGain ? $"−{BurialGain(s)} AWARENESS"
                    : restoreHighlight ? $"+{restoreMonths} MO RESTORED"
                    : "";
                row.aware.text = subText;
                row.aware.style.color = showAware ? Palette.Danger : Palette.Cult;
                row.aware.style.fontSize = Kit.Compact ? 14 : 13;
                Kit.SetVisible(row.aware, subText != "");
                string noteText = haltsRite ? "HALTS FINAL RITE"
                    : dreamAdvances ? $"+{dreamMonths} RITE MO"
                    : dreamsActive && preview.Ok ? "NO RITE ADVANCE"
                    : marked ? "GOAL" : "";
                row.note.text = noteText;
                row.note.style.color = marked ? Palette.Muted : haltsRite ? Palette.Danger : dreamAdvances ? Palette.Omen : Palette.Warn;
                row.note.style.fontSize = 13;
                Kit.SetVisible(row.note, noteText != "");
                bool threeLines = subText != "" && noteText != "";
                row.button.style.minHeight = Kit.Touch ? Kit.Physical(44) : threeLines ? 62 : 42;
                row.cost.style.color = !preview.Ok ? Palette.Faint : preview.Dread > 0 ? Palette.Omen : Palette.Text;
            }
            if (Kit.Compact)
            {
                // Keep keyboard and touch in the same order when availability changes.
                int index = 0;
                foreach (var row in _rows.Values.OrderBy(row => row.button.ClassListContains("aw-blocked")))
                {
                    if (_actions[index] == _detail) index++;
                    if (_actions[index] != row.button)
                    {
                        _actions.Insert(index, row.button);
                        _detailShown = "";
                    }
                    index++;
                }
            }
            foreach (Button tab in _tabs.Children())
            {
                bool suggested = goalAction != "" && tab.name != Group && Groups.First(g => g.name == tab.name).actions.Contains(goalAction);
                tab.EnableInClassList("aw-goal", suggested);
                tab.text = Capitalize(tab.name) + (suggested ? " ·" : "");
            }
            RefreshDetail();
        }

        void FillStats(GameState s, RegionState r)
        {
            _stats.Clear();
            // Support and its threshold are already paired in the heading.
            bool madness = r.Madness > 0 && r.Population.Followers > 0;
            var items = new List<(string name, string value, Color color)>
            {
                ("Followers", Format.Count(r.Population.Followers), Palette.Cult),
                ("Recruits", Format.Rate(Derived.RecruitmentPerMonth(s, r)) + "/mo", Palette.Text),
                ("Exposure", (int)Math.Round(r.Exposure, MidpointRounding.AwayFromZero) + "%", r.Exposure >= 60 ? Palette.Danger : r.Exposure >= 30 ? Palette.Warn : Palette.Text),
            };
            if (madness) items.Add(("Madness", (int)Math.Round(r.Madness, MidpointRounding.AwayFromZero) + "%", Palette.Omen));
            var hints = new Dictionary<string, string>
            {
                ["Followers"] = $"Sworn devotees in this realm. They yield {Format.Rate(Derived.RegionIncome(r))} Influence each month.",
                ["Exposure"] = "Rumors, clippings, and physical traces here. Deepens threat severity. Open worship holds it above 20%"
                    + (s.God.Victory.UsesRite ? ", a ritual site above 40%." : "."),
                ["Madness"] = !s.God.Victory.UsesRite
                    ? $"Manifestations and sacrifices raise Madness. It ebbs {Js.Num(Balance.MadnessDecay)}/month and yields Madness/{Js.Num(Balance.MadnessDreadDivisor)} Dread/month. At {Js.Num(Balance.MadnessHigh)}% it draws occultists."
                    : $"Raised by manifestations (+{Js.Num(Balance.ManifestMadness)}) and sacrifices (+{Js.Num(Balance.SacrificeMadness)}, ×{Js.Num(Balance.DreamsSacrificeMadness)} with Dreams of R'lyeh); ebbs {Js.Num(Balance.MadnessDecay)}/month.\nDistills Madness/{Js.Num(Balance.MadnessDreadDivisor)} Dread/month and fevers a consecrating altar by Madness%.\nRaises threat pressure; at {Js.Num(Balance.MadnessHigh)}%+ draws occultists and +{Js.Num(Balance.MadnessAwareness)} world awareness/month.",
                ["Recruits"] = "Automatic recruitment each month.",
            };
            for (int i = 0; i < items.Count; i++)
            {
                Stack cell = Kit.VBox(0);
                int columns = Kit.Compact && madness ? 2 : items.Count;
                cell.style.width = Length.Percent(100f / columns);
                if (i >= columns) cell.style.marginTop = 6;
                cell.tooltip = hints.TryGetValue(items[i].name, out string hint) ? hint : "";
                cell.name = "stat-" + items[i].name.ToLowerInvariant();
                cell.Add(Kit.Caption(items[i].name));
                Label val = Kit.Label(items[i].value, 20, items[i].color, Fonts.BodyBold);
                if (items[i].name == "Madness") val.name = "stat-madness-value";
                cell.Add(val);
                _stats.Add(cell);
            }
            string madnessText = Prose.MadnessText(s, Region);
            if (!string.IsNullOrEmpty(madnessText))
            {
                bool high = GameEngine.MadnessHigh(r);
                Stack madBox = Kit.VBox(0);
                madBox.name = "madness-summary";
                madBox.style.width = Length.Percent(100);
                madBox.style.marginTop = 6;
                madBox.style.backgroundColor = Palette.Alpha(Palette.Omen, high ? 0.12f : 0.07f);
                madBox.style.borderLeftWidth = 3;
                madBox.style.borderLeftColor = Palette.Omen;
                madBox.style.paddingLeft = madBox.style.paddingRight = 8;
                madBox.style.paddingTop = madBox.style.paddingBottom = 4;
                madBox.tooltip = hints["Madness"];
                Label madLine = Kit.Body("Madness · " + madnessText, Kit.Compact ? 12 : 14, high ? Palette.Omen : Palette.Text, Fonts.Body);
                madLine.name = "madness-text";
                madBox.Add(madLine);
                _stats.Add(madBox);
            }
        }

        void FillPopulationHint(RegionState r)
        {
            _people.tooltip = string.Join("\n", PopulationBar.Order.Select(key =>
                Capitalize(key.ToUpperInvariant()) + " " + Format.Count(PopulationBar.Value(r.Population, key))))
                + "\nThe unaware and credulous may be recruited; hardened deniers must first be broken by a manifestation.";
        }

        Stack Card(Color accent)
        {
            Stack card = Kit.Panel(Palette.PaperLight, accent, new Vector4(14, 11, 14, 12));
            card.style.borderLeftWidth = 4;
            Stack box = Kit.VBox(5);
            card.Add(box);
            _cards.Add(card);
            return box;
        }

        void FillCards(GameState s, RegionState r, bool pinned)
        {
            _cards.Clear();
            _reportHead.Clear();
            if (pinned)
            {
                bool vale = _section == "vale";
                var line = Kit.HBox(5);
                var region = Kit.Body(_name.text, Kit.Compact ? 23 : 32, Palette.Text, Fonts.Display);
                SheetUI.Equal(region);
                line.Add(region);
                string kind = vale ? (Kit.Compact ? "VALE" : "INSPECTOR VALE") : Notes.ThreatTag[r.Threat.Kind];
                _reportHead.tooltip = vale ? "" : Prose.ThreatName(r.Threat.Kind);
                int due = vale ? s.InspectorDue : r.Threat.DueMonth;
                line.Add(Kit.Label($"{kind} · {due - s.ElapsedMonths} MO\n{Format.DateShort(due)}", 14, Palette.Danger, Fonts.TypeBold));
                line.Add(SheetUI.CloseButton(_screen.Deselect));
                _reportHead.Add(line);
            }
            _dispatch.Clear();
            _answers.Clear();
            if (GameEngine.IsOver(s)) return;
            if (_section == "vale")
            {
                string risk = Kit.Compact && s.God.Victory.UsesRite
                    ? "Up to +12 Exposure and −3 months of preparation or a new threat." : Prose.ValeRisk(s);
                _reportHead.Add(Kit.Body(risk, 16, Palette.Danger));
                _dispatch.Add(Kit.Body("A dispersed cell or a local truce protects you if it lasts until he arrives.", 15, Palette.Muted));
                if (s.God == OldGods.Cthulhu)
                {
                    if (Notes.HasTrail(s))
                        _dispatch.Add(Kit.Body(Investigation.Report(s), 16, Palette.Omen, Fonts.BodyBold));
                    Responses(s, new[] { "intercept", "corrupt", "prophecy" }
                        .Where(id => id == "intercept" ? Notes.HasTrail(s) && !s.Cthulhu().ClueDiverted && s.Cthulhu().ClueRegion == Region
                            : Derived.ReadySites(s) >= Deep.Tier(id)));
                }
            }
            else if (_section == "threat" && r.Threat != null)
            {
                bool cornered = Notes.Cornered(s, Region);
                Stack box = _dispatch;
                Label badge = null;
                if (cornered)
                {
                    badge = Kit.Body(Notes.ThreatCorneredLabel(s, Region, Kit.Compact), 12, Palette.Danger, Fonts.TypeBold);
                    badge.name = "panel-threat-cornered";
                    badge.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.10f);
                    badge.style.borderTopWidth = badge.style.borderBottomWidth = badge.style.borderLeftWidth = badge.style.borderRightWidth = 1;
                    badge.style.borderTopColor = badge.style.borderBottomColor = badge.style.borderLeftColor = badge.style.borderRightColor = Palette.Alpha(Palette.Danger, 0.65f);
                    badge.style.paddingLeft = badge.style.paddingRight = 7;
                    badge.style.paddingTop = badge.style.paddingBottom = 3;
                    badge.tooltip = badge.text;
                    if (!Kit.Compact) box.Add(badge);
                }
                ThreatImpact(s, r, _reportHead, box);
                var options = Threats.Options(s, Region);
                var ids = options.Select(option => option.Response);
                if (s.God == OldGods.Cthulhu)
                    ids = ids.Concat(Notes.DeepAnswers.Where(id => Derived.ReadySites(s) >= Deep.Tier(id)));
                Responses(s, ids, options);
                // On a phone the dispatch above already says so; the answers get the height.
                if (badge != null && Kit.Compact) box.Add(badge);
            }
            if (_section != "region") return;
            if (r.Opportunity != null)
            {
                Opportunity omen = r.Opportunity;
                Stack box = Card(Palette.Omen);
                Stack head = Kit.HBox(8);
                Label title = Kit.Body(Prose.OpportunityName(omen.Kind), 21, Palette.Omen, Fonts.Display);
                title.style.flexGrow = 1;
                title.style.flexShrink = 1;
                head.Add(title);
                head.Add(Kit.Label(Format.Months(omen.ExpiresMonth - s.ElapsedMonths), 15, Palette.Omen, Fonts.TypeBold));
                box.Add(head);
                string action = omen.Kind == "nightmare" || omen.Kind == "eclipse" ? "exploit" : "convert";
                ActionPreview preview = GameEngine.PreviewAction(s, action, Region);
                var terms = Prose.OrderTerms(s, action, Region, preview);
                string effectCopy = (terms.effect + " " + terms.loss).TrimEnd();
                Button button = Kit.Stamp(Prose.ActionName(_game.State.God, action).ToUpperInvariant() + " · " + OrderCost(action, preview), null, Accent.Omen);
                button.name = "omen-" + action;
                CardOrder(button, action);
                button.SetEnabled(preview.Ok);
                button.tooltip = effectCopy + (!preview.Ok ? "\n" + Prose.BlockerLong(preview.Reason) : "");
                box.Add(Kit.Body(effectCopy, 15, Palette.Text, Fonts.Italic));
                box.Add(WithReason(button, Notes.Blocker(s, action, Region, preview).shortText));
            }
            if (r.Figure != null)
            {
                Stack box = Card(Palette.Omen);
                string who = r.Figure.Kind == "celebrity" ? "artist" : "minister";
                if (r.Figure.Revealed)
                {
                    box.Add(Kit.Label("Unmasked " + who, 20, Palette.Omen, Fonts.DisplaySc));
                }
                else
                {
                    box.Add(Kit.Label("Hidden " + who, 20, Palette.Omen, Fonts.DisplaySc));
                    box.Add(Kit.Body(who == "artist" ? $"+{Js.Num(Balance.PatronInfluence)} Influence each month from salons and patronage." : "Approaching inquiries are delayed by 2 months.", 15, Palette.Text, Fonts.Italic));
                }
            }
            if (r.Site.Invested)
            {
                int siteMonths = GameEngine.SiteMonths(s);
                string state = Notes.SiteState(s, r);
                Color accent = state == "ready" ? Palette.Cult : state == "preparing" ? Palette.Omen : Palette.Danger;
                Stack box = Card(accent);
                Stack head = Kit.HBox(8);
                Label title = Kit.Label("Ritual Site", 21, accent, Fonts.DisplaySc);
                title.style.flexGrow = 1;
                head.Add(title);
                Label siteProg = Kit.Label($"{r.Site.Progress} / {siteMonths} MO", 15, accent, Fonts.TypeBold);
                siteProg.name = "site-progress-label";
                head.Add(siteProg);
                box.Add(head);
                box.Add(new Bar(siteMonths, accent) { Value = r.Site.Progress });
                if (state == "preparing" && GameEngine.MadnessQuickens(s, Region))
                {
                    string haste = Js.Num(Js.RoundHalfUp(GameEngine.MadnessHaste(r) * 100));
                    Label quick = Kit.Body($"Fevered by Madness (+{haste}% consecration speed).", 14, Palette.Omen, Fonts.Italic);
                    quick.name = "site-madness-quickened";
                    box.Add(quick);
                }
                if (state == "dormant")
                    box.Add(Kit.Body($"Dormant. Monthly tribute of {Js.Num(Balance.SiteUpkeep)} Influence went unpaid; the altar lies silent.", 15, Palette.Danger, Fonts.Italic));
                else if (r.Scattered)
                    box.Add(Kit.Body($"Stalled. The faithful remain dispersed for {r.ScatteredUntil - s.ElapsedMonths} more months.", 15, Palette.Danger, Fonts.Italic));
                else if (state == "unsupported")
                    box.Add(Kit.Body($"Stalled. The altar demands {Format.Count(Derived.SiteRequirement(r))} living followers here.", 15, Palette.Danger, Fonts.Italic));
                else if (state == "ready")
                    box.Add(Kit.Body("The site is ready.", 15, Palette.Cult, Fonts.Italic));
                if (s.Status == "awakening")
                {
                    RiteStatus riteStatus = Forecast.Rite(s);
                    if (!riteStatus.Advancing && riteStatus.Blockers.Any(b => b.Region == Region))
                        box.Add(Kit.Body("HALTING THE FINAL RITE.", 13, Palette.Danger, Fonts.TypeBold));
                }
                int recoverable = GameEngine.RestoreMonths(s, Region);
                if (r.Site.Recoverable > 0 && recoverable > 0)
                {
                    ActionPreview restorePreview = GameEngine.PreviewAction(s, "restore", Region);
                    box.Add(Kit.Body($"{Format.Months(r.Site.Recoverable)} scarred away by occultists; {Format.Months(recoverable)} may yet be restored.", 14, Palette.Warn, Fonts.Italic));
                    Button restoreBtn = Kit.Stamp($"RESTORE · +{recoverable} MO · {restorePreview.Influence} INF", null, Accent.Cult);
                    restoreBtn.name = "site-restore-stamp";
                    CardOrder(restoreBtn, "restore");
                    restoreBtn.SetEnabled(restorePreview.Ok);
                    string rEff = Prose.ActionEffect(s, "restore", Region, restorePreview);
                    string rRisk = Prose.ActionRisk(s, "restore", Region, restorePreview);
                    restoreBtn.tooltip = restorePreview.Ok
                        ? rEff + (string.IsNullOrEmpty(rRisk) ? "" : "\n" + rRisk)
                        : Prose.BlockerLong(restorePreview.Reason);
                    box.Add(WithReason(restoreBtn, restorePreview.Ok ? "" : Notes.Blocker(s, "restore", Region, restorePreview).shortText));
                }
            }
        }

        // Keep the risk to the cell or rite above the figures, even on a narrow report.
        static void ThreatImpact(GameState s, RegionState r, Stack header, Stack report)
        {
            ThreatConsequences loss = Threats.Consequences(s, r);
            string headline = "If ignored";
            if (loss.DestroysCell) headline += r.Site.Invested ? " · Cell and site destroyed" : " · Cell destroyed";
            else if (loss.InterruptsSite) headline += " · Site cannot support the rite";
            else headline += $" · −{Format.Count(Math.Ceiling(loss.Followers))} faithful";
            var title = Kit.Body(headline, 15, loss.DestroysCell || loss.InterruptsSite ? Palette.Danger : Palette.Text, Fonts.BodyBold);
            title.name = "threat-impact";
            header.Add(title);

            double followers = Math.Ceiling(loss.Followers);
            string costs = $"−{Format.Count(followers)} {(followers == 1 ? "follower" : "followers")} · −{Js.Fixed(loss.IncomeLost, 2)} Influence/mo";
            if (!loss.InterruptsSite && !loss.DestroysCell) costs = $"−{Js.Fixed(loss.IncomeLost, 2)} Influence/mo";
            var local = new List<string>();
            if (loss.PreparationLost > 0) local.Add($"Site prep −{loss.PreparationLost} mo");
            if (loss.ExposureAdded > 0) local.Add("Exposure +" + Js.Num(Math.Round(loss.ExposureAdded, 2)));
            if (loss.AwarenessAdded > 0) local.Add("Awareness +" + Js.Num(Math.Round(loss.AwarenessAdded, 2)));
            if (local.Count > 0) costs += (!loss.InterruptsSite && !loss.DestroysCell ? " · " : "\n") + string.Join(" · ", local);
            var figures = Kit.Body((Kit.Compact ? "" : "Loss · ") + costs, 15, Palette.Text);
            figures.name = "threat-losses";
            report.Add(figures);
        }

        void CardOrder(Button stamp, string id)
        {
            Action order = () => OrderShortcut(id);
            stamp.focusable = true;
            stamp.userData = order;
            stamp.RegisterCallback<FocusInEvent>(_ => _scroll.ScrollTo(stamp));
            Tap(stamp, order);
        }

        void RegisterAnswer(Button stamp, string id)
        {
            stamp.name = "answer-" + id;
            _answers.Add((id, stamp));
            MarkAnswer(stamp, id == _answerId);
        }

        static void MarkAnswer(Button stamp, bool selected)
        {
            stamp.EnableInClassList("aw-marked", selected);
        }

        void Responses(GameState s, IEnumerable<string> ids, List<ThreatOption> options = null)
        {
            var choices = ids.Where(s.God.Actions.ContainsKey)
                .Select(id => (id, preview: GameEngine.PreviewAction(s, id, Region)))
                .OrderByDescending(choice => choice.preview.Ok);
            foreach (var (id, preview) in choices)
                Response(s, id, preview, options?.Find(option => option.Response == id));
        }

        void Response(GameState s, string id, ActionPreview p, ThreatOption option)
        {
            string blocked = "";
            if (!p.Ok)
            {
                string missing = ChoiceRow.Shortfall(s, Region, p);
                blocked = Notes.ShortReason(p);
                if (blocked == "UNAVAILABLE") blocked = p.Reason.TrimEnd('.');
                if (missing != "") blocked = blocked.StartsWith("NEED ") ? missing : blocked + " · " + missing;
            }
            if (!p.Ok && p.Awareness > 0) blocked += " · " + AwarenessText(p);
            string price = Kit.Compact && id == "scatter" ? $"{GameEngine.ScatterMonths(s)} MO" : OrderCost(id, p);
            var row = new ChoiceRow(Prose.ActionName(s.God, id), price, p.Ok, lockReason: blocked);
            RegisterAnswer(row, id);
            _dispatch.Add(row);
            if (!p.Ok)
            {
                row.tooltip = option == null ? p.Reason : Notes.ThreatOptionReason(option);
                return;
            }
            Tap(row, () =>
            {
                if (Kit.Touch && row.RevealTerms())
                {
                    _answerId = id;
                    foreach (var answer in _answers) MarkAnswer(answer.stamp, answer.id == id);
                    ScrollHint();
                    return;
                }
                if (option == null) Perform(id);
                else OrderShortcut(id);
            });
            var terms = Prose.OrderTerms(s, id, Region, p);
            string effect = terms.effect;
            string risk = Prose.WithAwareness(s, p, terms.loss);
            row.Fact("Effect", effect);
            // How long the order rests is a term of its use, not something the cult loses.
            string rest = Prose.ReturnTime(s, id);
            bool rests = risk.EndsWith(rest, StringComparison.Ordinal);
            row.Fact("Loss", rests ? risk.Substring(0, risk.Length - rest.Length).TrimEnd() : risk, Palette.Danger);
            if (rests) row.Fact("Terms", rest);
            if (p.HaltsRite) row.Fact("Halt", id == "scatter" ? $"Rite stalls for {GameEngine.ScatterMonths(s)} mo." : Prose.RiteWarning(p), Palette.Danger, "response-rite-halt-" + id);
        }

        void FillMysticism()
        {
            _mysticism.Clear();
            // Mysticism shapes manifestations, which live in the Rites tab; elsewhere it is noise.
            Kit.SetVisible(_mysticism, Group == "RITES");
            RegionDefinition def = GameData.Regions[Region];
            _mysticism.Add(Kit.Rule(Palette.Alpha(Palette.Text, 0.25f), false));
            Stack row = Kit.HBox(8);
            row.tooltip = "Openness to the impossible. Shapes awareness and conversions from Impossible manifestation.";
            Label label = Kit.Caption("Mysticism");
            label.style.width = 88;
            row.Add(label);
            var bar = new Bar(100, Palette.Omen) { Value = def.Mysticism };
            bar.style.flexGrow = 1;
            row.Add(bar);
            Label val = Kit.Label(def.Mysticism.ToString(), 12, Palette.Omen, Fonts.TypeBold);
            val.style.width = 26;
            val.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(val);
            _mysticism.Add(row);
            row.tooltip = Prose.MysticismNote(Region);
            Label note = Kit.Body(Notes.MysticismShort(Region), Kit.Compact ? 12 : 14, Palette.Muted, Fonts.Body);
            note.name = "mysticism-note";
            note.tooltip = Prose.MysticismNote(Region);
            note.pickingMode = PickingMode.Position;
            _mysticism.Add(note);
        }

        /// <summary>A stamp, with the short reason it is unavailable underneath.</summary>
        static VisualElement WithReason(Button stamp, string reason)
        {
            stamp.style.alignSelf = Align.FlexStart;
            if (Kit.Touch) stamp.style.minHeight = Kit.Physical(45);
            if (reason == "") return stamp;
            Stack column = Kit.VBox(4);
            column.Add(stamp);
            column.Add(Kit.Label(reason, 12, Palette.Warn, Fonts.TypeBold));
            return column;
        }

        void FillProfile(GameState s)
        {
            _profile.Clear();
            Button start = Kit.Primary("Plant the First Cell");
            if (Kit.Touch) start.style.minHeight = Kit.Physical(44);
            start.tooltip = "Enter";
            Tap(start, () => _game.Place(Region));
            start.SetEnabled(s.Status == "placing");
            _profile.Add(start);
            RegionDefinition def = GameData.Regions[Region];
            var r = s.Regions[Region];
            double pressure = s.God.PressureFactor(def);
            var facts = new (string name, int value, string note)[]
            {
                ("Skepticism", def.Skepticism, $"{Js.Num(Math.Round(r.Population.Deniers / Derived.Capacity(r) * 100, 1))}% resist recruitment."),
                ("Institutions", def.InstitutionalResistance, $"Threat pressure ×{Js.Fixed(pressure, 2)} · " + (pressure > 1 ? "more hunters" : pressure < 1 ? "fewer hunters" : "ordinary scrutiny")),
                ("Mysticism", def.Mysticism, Notes.MysticismShort(Region)),
            };
            foreach (var fact in facts)
            {
                var group = Kit.VBox(1);
                var row = Kit.HBox(10);
                var label = Kit.Caption(fact.name);
                label.style.width = 114;
                row.Add(label);
                var bar = new Bar(100, fact.name == "Mysticism" ? Palette.Omen : Palette.Muted) { Value = fact.value };
                bar.style.flexGrow = 1;
                row.Add(bar);
                row.Add(Kit.Label($"{fact.value}/100", 14, Palette.Text, Fonts.TypeBold));
                group.Add(row);
                var note = Kit.Body(fact.note, 16, Palette.Text);
                if (fact.name == "Mysticism")
                {
                    note.name = "mysticism-note-profile";
                    note.tooltip = Prose.MysticismNote(Region);
                    note.pickingMode = PickingMode.Position;
                }
                group.Add(note);
                _profile.Add(group);
            }
            var borders = def.Adjacent.Select(other => GameData.Regions[other].Name);
            _profile.Add(Kit.Body("Whispers carry to " + string.Join(", ", borders) + ".", 16, Palette.Muted, Fonts.Italic));
        }

        string AwarenessText(ActionPreview preview) => "+" + Prose.Gain(_game.State.Awareness, preview.Awareness) + " AWARENESS";

        string BurialGain(GameState s) => Js.Num(Math.Round(Math.Min(s.God.Burial(Region), s.Awareness), 2));

        string OrderCost(string id, ActionPreview preview) =>
            ChoiceRow.Price(_game.State, id, preview);

        /// <summary>For a price the cult cannot pay, how much is missing ("29 INF SHORT"); otherwise the blocker.</summary>
        string Shortfall(GameState s, ActionPreview preview, string blocker)
        {
            if (!preview.Reason.StartsWith("Need ", StringComparison.Ordinal) || blocker != Notes.ShortReason(preview)) return blocker;
            string missing = ChoiceRow.Shortfall(s, Region, preview);
            return missing == "" ? blocker : missing;
        }

        /// <summary>Touch: a tap opens the explanation right under the chosen action; tapping it again closes it.</summary>
        void Choose(string id)
        {
            _previewId = "";
            _selectedId = _selectedId == id ? "" : id;
            RefreshDetail();
            if (_selectedId != "") ScrollTo(_rows[_selectedId].button);
        }

        /// <summary>Brings the chosen action to the top of the file, so its explanation reads downwards.</summary>
        void ScrollTo(VisualElement row)
        {
            // The detail can be new and its row may not have received a first layout yet.
            schedule.Execute(() => schedule.Execute(() =>
            {
                if (row.panel == null || !Shown || (row.name != _selectedId && row.name != "answer-" + _answerId)) return;
                float top = row.worldBound.y - _scroll.contentContainer.worldBound.y;
                float bottom = row.parent == _actions ? _detail.worldBound.yMax : row.worldBound.yMax;
                if (row.worldBound.yMin < _scroll.contentViewport.worldBound.yMin || bottom > _scroll.contentViewport.worldBound.yMax)
                    _scroll.scrollOffset = new Vector2(0, Mathf.Max(0, top - 4));
            }));
        }

        /// <summary>
        /// Keyboard control of the open file: Up and Down pick an action, Enter performs it, Left and
        /// Right change the tab. While placing, Enter begins the cult here. Returns true if handled.
        /// </summary>
        public bool HandleKey(KeyCode key)
        {
            if (!Shown || _game.State == null) return false;
            if (key == KeyCode.PageUp || key == KeyCode.PageDown)
            {
                _scroll.verticalScroller.value += _scroll.contentViewport.layout.height * (key == KeyCode.PageDown ? .8f : -.8f);
                return true;
            }
            if ((key == KeyCode.Return || key == KeyCode.KeypadEnter) && panel.focusController.focusedElement is IconButton close && Contains(close))
            {
                _screen.Deselect();
                return true;
            }
            if (_game.State.Status == "placing")
            {
                if (key == KeyCode.Return || key == KeyCode.KeypadEnter)
                {
                    _game.Place(Region);
                    return true;
                }
                return false;
            }
            switch (key)
            {
                case KeyCode.UpArrow:
                case KeyCode.DownArrow:
                {
                    int step = key == KeyCode.DownArrow ? 1 : -1;
                    if (_section != "region")
                    {
                        if (_answers.Count == 0) return true;
                        int current = _answers.FindIndex(answer => answer.id == _answerId);
                        int next = current < 0 ? (step > 0 ? 0 : _answers.Count - 1) : (current + step + _answers.Count) % _answers.Count;
                        _answerId = _answers[next].id;
                        foreach (var answer in _answers) MarkAnswer(answer.stamp, answer.id == _answerId);
                        ScrollTo(_answers[next].stamp);
                        return true;
                    }
                    var orders = _actions.Children().OfType<Button>()
                        .Where(Kit.IsVisible).Concat(_cards.Query<Button>().ToList().Where(b => b.enabledInHierarchy)).ToList();
                    if (orders.Count == 0) return true;
                    _previewId = "";
                    var focused = panel.focusController.focusedElement as Button;
                    int at = focused != null && _cards.Contains(focused) ? orders.IndexOf(focused) : orders.FindIndex(b => b.name == _selectedId);
                    var order = orders[at >= 0 ? (at + step + orders.Count) % orders.Count : step > 0 ? 0 : orders.Count - 1];
                    _selectedId = _cards.Contains(order) ? "" : order.name;
                    RefreshDetail();
                    if (_selectedId == "") order.Focus();
                    else
                    {
                        focused?.Blur();
                        ScrollTo(order);
                    }
                    return true;
                }
                case KeyCode.LeftArrow:
                case KeyCode.RightArrow:
                {
                    var names = Groups.Select(g => g.name).ToList();
                    names.InsertRange(0, _sections.Children().Where(tab => tab != _regionTab && (Kit.IsVisible(tab) || tab.ClassListContains("aw-on")))
                        .Select(tab => tab == _valeTab ? "vale" : "threat"));
                    int next = names.IndexOf(_section == "region" ? Group : _section) + (key == KeyCode.RightArrow ? 1 : -1);
                    string tab = names[(next + names.Count) % names.Count];
                    if (tab == "threat" || tab == "vale") _screen.OpenDispatch(Region, tab == "vale");
                    else SetGroup(tab);
                    return true;
                }
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (_section != "region")
                    {
                        if (_answerId == "" && Kit.IsVisible(_responseJump)) JumpInReport();
                        else if (_answers.Any(answer => answer.id == _answerId && answer.stamp.enabledSelf)) Perform(_answerId);
                    }
                    else if (panel.focusController.focusedElement is Button stamp && _cards.Contains(stamp) &&
                        stamp.enabledInHierarchy && stamp.userData is Action sign) sign();
                    else if (_selectedId != "" && _rows.ContainsKey(_selectedId) && GameEngine.PreviewAction(_game.State, _selectedId, Region).Ok)
                        Perform(_selectedId);
                    return true;
            }
            return false;
        }

        void RefreshDetail()
        {
            _screen.Map.CompareSacrifice(DetailId == "sacrifice" && _section == "region" && GameEngine.IsActive(_game.State));
            foreach (var pair in _rows)
            {
                FitBrief(pair.Key, pair.Value.title, pair.Value.brief);
                pair.Value.button.EnableInClassList("aw-on", Kit.Touch && pair.Key == DetailId);
                pair.Value.button.EnableInClassList("aw-marked", pair.Key == _selectedId && !Kit.Touch);
            }
            ActionPreview preview = DetailId != "" && _game.State != null && _rows.ContainsKey(DetailId)
                ? GameEngine.PreviewAction(_game.State, DetailId, Region) : null;
            // The clock refreshes the file every month; rebuilding an unchanged explanation would
            // swallow a tap that lands between frames.
            int worldConcealCd = DetailId == "conceal" && _game.State != null ? GameEngine.ConcealWorldCooldown(_game.State) : 0;
            int recoverableMonths = DetailId == "restore" && _game.State != null ? GameEngine.RestoreMonths(_game.State, Region) : 0;
            int buryUses = DetailId == "bury" && _game.State != null ? _game.State.BuryUses : 0;
            bool hasDreams = DetailId == "sacrifice" && _game.State?.God == OldGods.Cthulhu && GameEngine.HasTalent(_game.State, "dreams_of_rlyeh");
            int dreamMonths = hasDreams ? CthulhuRite.DreamMonths(_game.State, Region) : 0;
            bool dreamAdvances = dreamMonths > 0;
            int regMadness = _game.State != null && _game.State.Regions.ContainsKey(Region) ? (int)Math.Round(_game.State.Regions[Region].Madness, MidpointRounding.AwayFromZero) : 0;
            double sacMadness = _game.State != null ? GameEngine.SacrificeMadness(_game.State) : Balance.SacrificeMadness;
            var terms = preview == null ? default : Prose.OrderTerms(_game.State, DetailId, Region, preview);
            string effectText = terms.effect;
            string riskText = preview == null || preview.Ok ? terms.loss : Prose.WithAwareness(_game.State, preview, terms.loss);
            bool sacrifice = preview != null && DetailId == "sacrifice";
            if (Kit.Touch && Kit.Compact && _rows.TryGetValue("sacrifice", out var order))
            {
                order.title.text = Prose.ActionName(_game.State.God, "sacrifice") + (sacrifice ? $" · {GameData.Regions[Region].Name}" : "");
            }
            bool stopped = sacrifice && GameData.RegionIds.Any(id => _screen.Map.Q<Label>("map-count-" + id)?.text.Contains("STOP") == true);
            var cell = sacrifice ? _game.State.Regions[Region] : null;
            string offering = sacrifice ? string.Join("|", cell.Population.Followers, cell.Madness, _game.State.Dread,
                Derived.NetInfluencePerMonth(_game.State), cell.Site.Invested, cell.Site.Dormant, cell.Scattered, stopped) : "";
            string shown = preview == null ? "" : string.Join("|", DetailId, offering, _previewId != "", Region, preview.Ok, preview.Reason, preview.Influence, preview.Dread,
                preview.Followers, preview.Awareness, effectText, riskText, preview.HaltsRite, worldConcealCd, recoverableMonths, buryUses,
                DetailId == "bury" ? BurialGain(_game.State) : "",
                _game.State.Status, hasDreams ? _game.State.Cthulhu().FinalProgress : 0, hasDreams ? _game.State.Cthulhu().RiteMonthsRequired : 0, hasDreams, dreamMonths, regMadness, sacMadness);
            if (preview != null && shown == _detailShown && _detail.childCount > 0) return;
            _detailShown = shown;
            _detail.Clear();
            _perform?.RemoveFromHierarchy();
            _perform = null;
            Kit.SetVisible(_detail, preview != null);
            if (Kit.Touch && preview?.Ok == true)
            {
                string id = DetailId;
                _perform = Kit.Primary(sacrifice ? "Review sacrifice" : "Perform · " + OrderCost(id, preview));
                _perform.name = "perform-order";
                _perform.style.fontSize = 18;
                _perform.style.letterSpacing = 0;
                _perform.style.minHeight = Kit.Physical(44);
                _perform.style.whiteSpace = WhiteSpace.Normal;
                _perform.style.flexGrow = 1;
                _perform.style.flexShrink = 1;
                Tap(_perform, () =>
                {
                    if (_section == "region" && _selectedId == id) Perform(id);
                });
                _navigation.Add(_perform);
                _perform.style.marginLeft = 0;
            }
            if (Kit.Touch) ScrollHint();
            if (preview == null) return;
            _detail.RemoveFromHierarchy();
            // Pointer previews also have a tooltip at the row. Keep the list still under the cursor.
            _actions.Insert(_previewId != "" ? _actions.childCount : _actions.IndexOf(_rows[DetailId].button) + 1, _detail);
            if (_previewId != "") _detail.Add(Kit.Body(Prose.OrderName(_game.State, DetailId, Region), 18, Palette.Text, Fonts.DisplaySc));
            // The full price stays in view even when something else blocks the action.
            string price = OrderCost(DetailId, preview);
            if (price != "FREE" && !preview.Ok)
                _detail.Add(Kit.Body("COST  " + price, 13, preview.Dread > 0 ? Palette.Omen : Palette.Text, Fonts.TypeBold));
            if (!preview.Ok && !preview.Reason.StartsWith("Available in ", StringComparison.Ordinal))
                _detail.Add(Kit.Body(Notes.Blocker(_game.State, DetailId, Region, preview).longText, 15, Palette.Warn, Fonts.BodyBold));
            if (!string.IsNullOrEmpty(riskText))
            {
                var loss = Kit.Body(riskText, 15, Palette.Danger, Fonts.BodyBold);
                loss.name = "order-loss";
                _detail.Add(loss);
            }
            if (DetailId == "conceal" && worldConcealCd > 0) _detail.Add(Kit.Label(Notes.ConcealGlobalStamp(_game.State), 13, Palette.Warn, Fonts.TypeBold));
            bool comparison = sacrifice && cell.Population.Followers >= preview.Followers;
            if (comparison) _detail.Add(ChoiceRow.Sacrifice(_game.State, Region, preview));
            if (preview.HaltsRite)
            {
                var halt = Kit.Body(Prose.RiteWarning(preview), 15, Palette.Danger, Fonts.BodyBold);
                var warning = Kit.VBox(0);
                warning.name = "detail-rite-halt-warning";
                warning.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.13f);
                warning.Add(halt);
                _detail.Add(warning);
            }
            if (!Kit.Compact && hasDreams && _game.State.Status == "awakening" && _game.State.Cthulhu().FinalProgress < _game.State.Cthulhu().RiteMonthsRequired)
            {
                Color accent = dreamAdvances ? Palette.Omen : Palette.Warn;
                var dreamBox = Kit.VBox(2);
                dreamBox.name = "detail-dreams-banner";
                dreamBox.style.backgroundColor = Palette.Alpha(accent, 0.11f);
                dreamBox.style.borderTopWidth = dreamBox.style.borderBottomWidth = dreamBox.style.borderRightWidth = 1;
                dreamBox.style.borderLeftWidth = 4;
                dreamBox.style.borderTopColor = dreamBox.style.borderBottomColor = dreamBox.style.borderRightColor = dreamBox.style.borderLeftColor = accent;
                dreamBox.style.paddingLeft = dreamBox.style.paddingRight = 9;
                dreamBox.style.paddingTop = dreamBox.style.paddingBottom = 6;
                dreamBox.Add(Kit.Body(dreamAdvances ? $"DREAMS OF R'LYEH · ADVANCES RITE +{dreamMonths}\u00a0MO" : "DREAMS OF R'LYEH · DOES NOT ADVANCE", 12, accent, Fonts.TypeBold));
                dreamBox.Add(Kit.Body(
                    dreamAdvances
                        ? $"Carries the final rite to {_game.State.Cthulhu().FinalProgress + dreamMonths}/{_game.State.Cthulhu().RiteMonthsRequired} months."
                        : "Three supported sites must stand after this sacrifice for the dream to carry the rite.",
                    14, Palette.Text, dreamAdvances ? Fonts.BodyBold : Fonts.Italic));
                _detail.Add(dreamBox);
            }
            if (!comparison && (DetailId != "restore" || !preview.Ok))
                _detail.Add(Kit.Body(DetailId == "bury" && preview.Ok ? "Concealment remains unspent." : effectText, 15, Palette.Text));
            if (sacrifice)
            {
                // A hover preview closes as the mouse leaves its row: a button there could never be reached.
                if (_previewId != "") _detail.Add(Kit.Body("Press G to compare regions on the chart.", 14, Palette.Text));
                else
                {
                    var compare = Kit.Button("Compare on chart · Regions (G)", null);
                    compare.style.whiteSpace = WhiteSpace.Normal;
                    if (Kit.Touch) compare.style.minHeight = Kit.Physical(44);
                    Tap(compare, () => _screen.OpenDialog("regions"));
                    _detail.Add(compare);
                }
                _detail.Add(Kit.Body("Chart · faithful left / altar target." + (stopped ? " STOP means no support." : ""), 14, Palette.Muted));
            }
        }
    }
}
