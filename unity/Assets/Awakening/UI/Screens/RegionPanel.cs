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
        readonly Button _responseJump;
        readonly VisualElement _headingRule;
        readonly Stack _body;
        readonly Label _file, _name, _stance, _grace;
        readonly VisualElement _stats;
        readonly Stack _people;
        readonly PopulationBar _population;
        readonly Flow _legend;
        readonly Stack _cards, _profile;
        readonly Stack _tabs;
        readonly Stack _tabGuide;
        readonly Stack _actions;
        readonly Stack _detail;
        readonly Stack _mysticism;
        readonly Label _noCell;
        readonly Dictionary<string, (Button button, Label title, Label cost, Label aware, Label note)> _rows = new Dictionary<string, (Button, Label, Label, Label, Label)>();
        string _detailId = "";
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

        public RegionPanel(GameController game, GameScreen screen)
        {
            _game = game;
            var god = game.State.God;
            Groups = new (string name, string[] actions)[]
            {
                ("CULT", new[] { "recruit", "expand", "reveal", "hide", "conceal", "bury", "counter", "scatter", "silence" }),
                ("RITES", new[] { "sacrifice", "manifest", "prepare", "restore", "consume" }.Where(god.Actions.ContainsKey).ToArray()),
                ("DEEP", god.Powers.Where(id => id != "consume").ToArray()),
                ("OMENS", new[] { "exploit", "convert", "reveal_figure" }.Where(god.Actions.ContainsKey).ToArray()),
            }.Where(group => group.actions.Length > 0).ToArray();
            _screen = screen;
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
            Add(_scroll);
            _scrollHint = Kit.Label("Scroll down · more case notes", 12, Palette.Text, Fonts.TypeBold);
            _scrollHint.style.unityTextAlign = TextAnchor.MiddleCenter;
            _scrollHint.style.height = 22;
            _scrollHint.style.flexShrink = 0;
            Add(_scrollHint);
            _responseJump = Kit.Button("View responses", JumpInReport);
            _responseJump.name = "response-jump";
            _responseJump.userData = (Action)JumpInReport;
            _responseJump.style.height = 44;
            _responseJump.style.flexShrink = 0;
            Kit.SetVisible(_responseJump, false);
            Add(_responseJump);
            _scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => ScrollHint());
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => ScrollHint());
            _scroll.verticalScroller.valueChanged += _ => ScrollHint();
            _body = Kit.VBox(Kit.Compact ? 10 : 8);
            int margin = 14;
            _body.style.paddingLeft = _body.style.paddingRight = _body.style.paddingTop = _body.style.paddingBottom = margin;
            _scroll.Add(_body);

            Stack head = Kit.HBox(8);
            head.style.alignItems = Align.FlexStart;
            Stack titles = Kit.VBox(0);
            titles.style.flexGrow = 1;
            titles.style.flexShrink = 1;
            _file = Kit.Caption("", Palette.Faint);
            _name = Kit.Label("", Kit.Compact ? 32 : 36, Palette.Text, Fonts.Display);
            _stance = Kit.Body("", 13, Palette.Cult, Fonts.TypeBold);
            _grace = Kit.Body("", 12, Palette.Cult, Fonts.TypeBold);
            _grace.name = "region-threat-grace";
            _grace.tooltip = "Having stifled or silenced a threat here, waking hunters pass this realm over while the hush endures.";
            Kit.SetVisible(_grace, false);
            titles.Add(_file);
            titles.Add(_name);
            titles.Add(_stance);
            titles.Add(_grace);
            head.Add(titles);
            head.Add(new IconButton("close", "Close  (Esc)", () => _screen.Deselect(), true));
            _body.Add(head);
            _headingRule = Kit.Rule();
            _body.Add(_headingRule);

            _stats = new VisualElement();
            _stats.style.flexDirection = FlexDirection.Row;
            _stats.style.flexWrap = Wrap.Wrap;

            _people = Kit.VBox(6);
            _people.Add(Kit.Caption("Souls · faithful in verdigris"));
            _population = new PopulationBar();
            _people.Add(_population);
            _legend = new Flow(6, 4);
            _people.pickingMode = PickingMode.Position;

            _sections = Kit.HBox(4);
            Button Section(string id, string title)
            {
                var button = new Button { name = "section-" + id, text = title, focusable = false };
                button.AddToClassList("aw-tab");
                if (Kit.Compact)
                {
                    button.style.fontSize = 16;
                    button.style.letterSpacing = 0;
                    button.style.paddingLeft = button.style.paddingRight = 3;
                }
                if (Kit.Touch) button.style.minHeight = 44;
                Tap(button, () => OpenSection(id));
                _sections.Add(button);
                return button;
            }
            _threatTab = Section("threat", "Threat");
            _regionTab = Section("region", "Region");
            _valeTab = Section("vale", "Vale");
            _body.Add(_sections);
            _dispatch = Kit.VBox(7);
            _body.Add(_dispatch);
            _orders = Kit.VBox(8);
            _body.Add(_orders);
            _cards = Kit.VBox(10);
            _profile = Kit.VBox(10);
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
                if (Kit.Touch) tab.style.minHeight = 44;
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
            _detail = Kit.VBox(6);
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
            _orders.Add(_noCell);
            _orders.Add(_detail);
            _orders.Add(_brief);
            _orders.Add(_profile);
            if (Kit.Compact) _orders.Add(_tabGuide);
            _orders.Add(_cards);
            _orders.Add(_mysticism);
            if (Kit.Compact)
            {
                _body.Add(_stats);
                _body.Add(_people);
            }
            else
            {
                // Keep the summary in a stable footer while actions and explanations use the
                // remaining height. Opening an explanation cannot push People out of the file.
                var summary = Kit.VBox(8);
                summary.style.paddingLeft = summary.style.paddingRight = summary.style.paddingBottom = 14;
                summary.Add(Kit.Rule());
                summary.Add(_stats);
                summary.Add(_people);
                Insert(IndexOf(_scrollHint), summary);
            }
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
            _detailId = "";
            if (Kit.Touch) Choose(action);
            else
            {
                _detailId = action;
                RefreshDetail();
            }
        }
#endif

        static string Capitalize(string upper) => upper.Substring(0, 1) + upper.Substring(1).ToLowerInvariant();

        public bool Shown => !string.IsNullOrEmpty(Region);

        // The footer stays outside the ScrollView. A second tap can return to the report,
        // but never lands on a newly revealed response.
        float ResponseOffset => Mathf.Clamp(_answers[0].stamp.worldBound.yMin
            - _scroll.contentContainer.worldBound.yMin - 6, 0, _scroll.verticalScroller.highValue);

        void ScrollHint()
        {
            bool overflow = _scroll.contentContainer.layout.height > _scroll.contentViewport.layout.height + 1;
            bool jump = Kit.Touch && overflow && _section != "region" && _answers.Count > 0;
            Kit.SetVisible(_responseJump, jump);
            Kit.SetVisible(_scrollHint, !jump);
            if (jump)
                _responseJump.text = _scroll.scrollOffset.y > 0 && _scroll.scrollOffset.y >= ResponseOffset - 1
                    ? "Back to report" : "View responses";
            _scrollHint.style.visibility = overflow ? Visibility.Visible : Visibility.Hidden;
            _scrollHint.text = _scroll.scrollOffset.y >= _scroll.verticalScroller.highValue - 2
                ? "Scroll up · return to tabs" : _section == "region" ? "Scroll down · more case notes" : "Scroll down · responses";
        }

        void JumpInReport()
        {
            if (_section == "region" || _answers.Count == 0) return;
            _answerId = "";
            foreach (var answer in _answers) MarkAnswer(answer.stamp, false);
            float target = ResponseOffset;
            _scroll.scrollOffset = _scroll.scrollOffset.y >= target - 1 ? Vector2.zero : new Vector2(0, target);
            ScrollHint();
        }

        public void ShowRegion(string id)
        {
            bool compare = _screen.Map.ComparingSacrifice && Group == "RITES";
            Region = id ?? "";
            _section = "region";
            _answerId = "";
            _scroll.scrollOffset = Vector2.zero;
            Kit.SetVisible(this, Shown);
            _detailId = compare && Shown ? "sacrifice" : "";
            if (!Shown)
            {
                _screen.Map.CompareSacrifice(false);
                _tabGuideOpen = false;
                Kit.SetVisible(_tabGuide, false);
                return;
            }
            BuildRows();
            Refresh();
        }

        public void OpenSection(string section)
        {
            _section = section;
            _answerId = "";
            _detailId = "";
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
            _section = "region";
            _answerId = "";
            Group = groupName;
            _detailId = "";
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
            else _game.Act(action, Region);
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

        void BuildRows()
        {
            if (_detail.parent == _actions)
            {
                _actions.Remove(_detail);
                _orders.Insert(_orders.IndexOf(_actions) + 1, _detail);
            }
            _actions.Clear();
            _rows.Clear();
            _detailShown = "";
            foreach (VisualElement tab in _tabs.Children()) tab.EnableInClassList("aw-on", tab.name == Group);
            foreach (string id in Groups.First(g => g.name == Group).actions)
            {
                string action = id;
                var button = new Button { focusable = false, name = id };
                button.AddToClassList("aw-row");
                Tap(button, Kit.Touch ? (Action)(() => Choose(action)) : () => Perform(action));
                // Name on the left, price or the reason it is unavailable on the right.
                Label title = Kit.Label("", 18, Palette.Text, Fonts.Body);
                title.style.flexGrow = 1;
                title.style.flexShrink = 1;
                title.style.overflow = Overflow.Hidden;
                title.style.textOverflow = TextOverflow.Ellipsis;
                title.style.unityTextAlign = TextAnchor.MiddleLeft;
                // The price, and under it the world awareness the action adds: that is a price too.
                Stack price = Kit.VBox(0);
                price.style.alignItems = Align.FlexEnd;
                price.style.marginLeft = 10;
                price.pickingMode = PickingMode.Ignore;
                Label cost = Kit.Label("", 14, Palette.Muted, Fonts.TypeBold);
                cost.style.unityTextAlign = TextAnchor.MiddleRight;
                Label aware = Kit.Label("", 12, Palette.Danger, Fonts.TypeBold);
                aware.style.unityTextAlign = TextAnchor.MiddleRight;
                Label note = Kit.Label("", 12, Palette.Omen, Fonts.TypeBold);
                note.style.unityTextAlign = TextAnchor.MiddleRight;
                price.Add(cost);
                price.Add(aware);
                price.Add(note);
                button.Add(title);
                button.Add(price);
                if (!Kit.Touch)
                    button.RegisterCallback<PointerEnterEvent>(_ =>
                    {
                        _detailId = action;
                        RefreshDetail();
                    });
                _actions.Add(button);
                _rows[id] = (button, title, cost, aware, note);
            }
        }

        public void Refresh()
        {
            if (_markingTabs || !Shown || _game.State == null) return;
            GameState s = _game.State;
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
            // In a short dispatch, leave the region summary on the Region tab so the player
            // sees the danger and can reach the first response without scrolling past it.
            bool shortReport = Kit.Compact && _section != "region";
            Kit.SetVisible(_file, !shortReport);
            Kit.SetVisible(_stance, !shortReport);
            Kit.SetVisible(_headingRule, !shortReport);
            _sections.style.marginTop = shortReport ? 2 : _body.Gap;
            Kit.SetVisible(_sections, threat || vale);
            Kit.SetVisible(_threatTab, threat);
            Kit.SetVisible(_valeTab, vale);
            if (threat) _threatTab.text = $"Threat {r.Threat.DueMonth - s.ElapsedMonths} mo";
            if (vale) _valeTab.text = $"Vale {s.InspectorDue - s.ElapsedMonths} mo";
            _threatTab.EnableInClassList("aw-on", _section == "threat");
            _valeTab.EnableInClassList("aw-on", _section == "vale");
            _regionTab.EnableInClassList("aw-on", _section == "region");
            Kit.SetVisible(_dispatch, _section != "region");
            Kit.SetVisible(_orders, _section == "region");
            if (!placing && s.God == OldGods.Cthulhu && (Group == "DEEP" || Group == "RITES"))
                _brief.text += $"\n{Derived.ReadySites(s)} ready · Ward {s.Cthulhu().Ward}/{Deep.WardMonths}. " +
                    (Group == "DEEP" ? "One altar sends dreams, two link cells, three turn inquiries aside." : "Each month with a ready altar before alignment weaves the ward.");
            FillStats(s, r);
            _population.Population = r.Population;
            FillLegend(r);
            FillCards(s, r);
            ScrollHint();
            Kit.SetVisible(_profile, placing);
            Kit.SetVisible(_stats, !placing);
            Kit.SetVisible(_tabs, !placing);
            Kit.SetVisible(_actions, !placing);
            if (placing) Kit.SetVisible(_noCell, false);
            Kit.SetVisible(_detail, !placing);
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
                // Without a cell only Establish a cell applies; the note below says so once.
                bool hidden = id == "reveal" && r.Public || id == "hide" && !r.Public || id == "expand" && r.Population.Followers > 0
                    || Notes.Responses.Contains(id) && r.Threat == null
                    || id == "consume" && Stories.Phase(s) != 3
                    || id == "corrupt" && s.InspectorRegion != Region
                    || id != "expand" && id != "whisper" && r.Population.Followers <= 0 && !preview.Ok;
                Kit.SetVisible(row.button, !hidden);
                if (hidden && _detailId == id) _detailId = "";
                int restoreMonths = id == "restore" ? GameEngine.RestoreMonths(s, Region) : 0;
                bool restoreHighlight = id == "restore" && r.Site.Invested && r.Site.Recoverable > 0 && restoreMonths > 0;
                bool haltsRite = preview.Ok && preview.HaltsRite;
                bool dreamsActive = id == "sacrifice" && s.Status == "awakening" && GameEngine.HasTalent(s, "dreams_of_rlyeh") && s.Cthulhu().FinalProgress < s.Cthulhu().RiteMonthsRequired;
                int dreamMonths = dreamsActive && preview.Ok ? CthulhuRite.DreamMonths(s, Region) : 0;
                bool dreamAdvances = dreamMonths > 0;
                row.button.EnableInClassList("aw-restore-ready", restoreHighlight);
                row.button.EnableInClassList("aw-dream-ready", dreamAdvances);
                row.button.EnableInClassList("aw-halts-rite", haltsRite);
                if (haltsRite)
                {
                    row.button.style.borderLeftWidth = 3;
                    row.button.style.borderLeftColor = Palette.Danger;
                    row.button.style.backgroundColor = (StyleColor)Palette.Alpha(Palette.Danger, 0.08f);
                }
                else if (dreamAdvances)
                {
                    row.button.style.borderLeftWidth = 3;
                    row.button.style.borderLeftColor = Palette.Omen;
                    row.button.style.backgroundColor = (StyleColor)Palette.Alpha(Palette.Omen, 0.10f);
                }
                else if (restoreHighlight)
                {
                    row.button.style.borderLeftWidth = 3;
                    row.button.style.borderLeftColor = Palette.Cult;
                    row.button.style.backgroundColor = (StyleColor)Palette.CultWash;
                }
                else
                {
                    row.button.style.borderLeftWidth = 0;
                    row.button.style.borderLeftColor = Color.clear;
                    row.button.style.backgroundColor = StyleKeyword.Null;
                }
                var blocked = Notes.Blocker(s, id, Region, preview);
                // A short file can put the explanation below the fold, especially with large text.
                row.button.tooltip = preview.Ok && !Kit.Touch
                    ? (Prose.ActionEffect(s, id, Region, preview) + "\n" + Prose.ActionRisk(s, id, Region, preview)).TrimEnd()
                    : blocked.longText;
                // Every name in the same roman; an unavailable row fades and says only what is missing.
                // Its other effects (Madness, the conceal rest) wait in the explanation below.
                bool marked = !haltsRite && !dreamAdvances && !restoreHighlight && goalAction == id;
                if (marked)
                {
                    row.button.style.borderLeftWidth = 3;
                    row.button.style.borderLeftColor = Palette.Cult;
                    row.button.style.backgroundColor = (StyleColor)Palette.CultWash;
                }
                row.button.EnableInClassList("aw-goal", marked);
                row.title.text = Prose.ActionName(_game.State.God, id);
                Fonts.Apply(row.title, Fonts.Body);
                row.title.style.color = haltsRite ? Palette.Danger : dreamAdvances ? Palette.Omen : restoreHighlight || marked ? Palette.Cult : preview.Ok ? Palette.Text : Palette.Muted;
                row.cost.text = preview.Ok ? OrderCost(id, preview) : Shortfall(s, preview, blocked.shortText);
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
                    : dreamAdvances ? $"+{dreamMonths} RITE {(dreamMonths == 1 ? "MONTH" : "MONTHS")}"
                    : dreamsActive && preview.Ok ? "NO RITE ADVANCE"
                    : "";
                row.note.text = noteText;
                row.note.style.color = haltsRite ? Palette.Danger : dreamAdvances ? Palette.Omen : Palette.Warn;
                row.note.style.fontSize = Kit.Compact ? 13 : 13;
                Kit.SetVisible(row.note, noteText != "");
                bool threeLines = subText != "" && noteText != "";
                row.button.style.height = threeLines ? (Kit.Touch ? 62 : 52) : StyleKeyword.Null;
                row.cost.style.color = !preview.Ok ? Palette.Warn : preview.Dread > 0 ? Palette.Omen : Palette.Text;
            }
            foreach (VisualElement tab in _tabs.Children())
                tab.EnableInClassList("aw-goal", goalAction != "" && tab.name != Group && Groups.First(g => g.name == tab.name).actions.Contains(goalAction));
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
                if (items[i].name == "Madness") cell.name = "stat-madness";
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

        /// <summary>The people bar's breakdown lives in its tooltip; the file shows the bar alone.</summary>
        void FillLegend(RegionState r)
        {
            _legend.Clear();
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

        void FillCards(GameState s, RegionState r)
        {
            _cards.Clear();
            _dispatch.Clear();
            _answers.Clear();
            if (GameEngine.IsOver(s)) return;
            if (_section == "vale")
            {
                _dispatch.Add(Kit.Body("Inspector Vale · Due " + Format.DateShort(s.InspectorDue), 21, Palette.Danger, Fonts.Display));
                _dispatch.Add(Kit.Body(Prose.ValeRisk(s), 16));
                _dispatch.Add(Kit.Body("A dispersed cell or a local truce protects you if it lasts until he arrives.", 15, Palette.Muted));
                if (s.God == OldGods.Cthulhu)
                {
                    PowerResponse(s, "corrupt");
                    if (Derived.ReadySites(s) >= Deep.Tier("prophecy")) PowerResponse(s, "prophecy");
                }
            }
            else if (_section == "threat" && r.Threat != null)
            {
                Threat threat = r.Threat;
                bool cornered = Notes.Cornered(s, Region);
                Stack box = _dispatch;
                Stack head = Kit.HBox(8);
                Label title = Kit.Body(Notes.ThreatTag[threat.Kind], 23, Palette.Danger, Fonts.DisplaySc);
                head.tooltip = Prose.ThreatName(threat.Kind);
                title.style.flexGrow = 1;
                title.style.flexShrink = 1;
                head.Add(title);
                head.Add(Kit.Label("Due " + Format.DateShort(threat.DueMonth), 15, Palette.Danger, Fonts.TypeBold));
                box.Add(head);
                if (cornered)
                {
                    Label badge = Kit.Body(Notes.ThreatCorneredLabel(s, Region), 12, Palette.Danger, Fonts.TypeBold);
                    badge.name = "panel-threat-cornered";
                    badge.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.10f);
                    badge.style.borderTopWidth = badge.style.borderBottomWidth = badge.style.borderLeftWidth = badge.style.borderRightWidth = 1;
                    badge.style.borderTopColor = badge.style.borderBottomColor = badge.style.borderLeftColor = badge.style.borderRightColor = Palette.Alpha(Palette.Danger, 0.65f);
                    badge.style.paddingLeft = badge.style.paddingRight = 7;
                    badge.style.paddingTop = badge.style.paddingBottom = 3;
                    badge.tooltip = badge.text;
                    box.Add(badge);
                }
                box.Add(ThreatImpact(s, r));
                foreach (ThreatOption opt in Threats.Options(s, Region)) box.Add(Response(s, r, opt));
                if (s.God == OldGods.Cthulhu)
                    foreach (string power in Notes.DeepAnswers)
                        if (Derived.ReadySites(s) >= Deep.Tier(power)) PowerResponse(s, power);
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
                string effectCopy = Prose.ActionEffect(s, action, Region, preview);
                Button button = Kit.Stamp(Prose.ActionName(_game.State.God, action).ToUpperInvariant() + " · " + CostText(preview), null, Accent.Omen);
                button.name = "omen-" + action;
                Tap(button, () => OrderShortcut(action));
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
                    box.Add(Kit.Body("Consecrated and waiting for the stars.", 15, Palette.Cult, Fonts.Italic));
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
                    Tap(restoreBtn, () => OrderShortcut("restore"));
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
        static Stack ThreatImpact(GameState s, RegionState r)
        {
            ThreatConsequences loss = Threats.Consequences(s, r);
            string headline = "If ignored";
            if (loss.DestroysCell) headline += r.Site.Invested ? " · Cell and site destroyed" : " · Cell destroyed";
            else if (loss.InterruptsSite) headline += " · Site cannot support the rite";

            var report = Kit.VBox(2);
            var title = Kit.Body(headline, 15, loss.DestroysCell || loss.InterruptsSite ? Palette.Danger : Palette.Text, Fonts.BodyBold);
            title.name = "threat-impact";
            report.Add(title);

            double followers = Math.Ceiling(loss.Followers);
            string costs = $"−{Format.Count(followers)} {(followers == 1 ? "follower" : "followers")} · −{Js.Fixed(loss.IncomeLost, 2)} Influence/mo";
            var local = new List<string>();
            if (loss.PreparationLost > 0) local.Add($"Site prep −{loss.PreparationLost} mo");
            if (loss.ExposureAdded > 0) local.Add("Exposure +" + Js.Num(Math.Round(loss.ExposureAdded, 2)));
            if (local.Count > 0) costs += "\n" + string.Join(" · ", local);
            var figures = Kit.Body(costs, 15, Palette.Text);
            figures.name = "threat-losses";
            report.Add(figures);
            return report;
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
            stamp.style.borderLeftWidth = selected ? 7 : StyleKeyword.Null;
            stamp.style.backgroundColor = selected ? (StyleColor)Palette.PaperShade : StyleKeyword.Null;
        }

        void PowerResponse(GameState s, string id)
        {
            if (!s.God.Powers.Contains(id)) return;
            var p = GameEngine.PreviewAction(s, id, Region);
            var stamp = Kit.Stamp(Prose.ActionName(_game.State.God, id).ToUpperInvariant() + " · " + CostText(p), null, Accent.Omen);
            RegisterAnswer(stamp, id);
            stamp.style.alignSelf = Align.FlexStart;
            stamp.style.whiteSpace = WhiteSpace.Normal;
            stamp.style.height = StyleKeyword.Auto;
            stamp.style.minHeight = Kit.Touch ? 44 : 32;
            stamp.SetEnabled(p.Ok);
            Tap(stamp, () => Perform(id));
            _dispatch.Add(stamp);
            string effect = Prose.ActionEffect(s, id, Region, p);
            string risk = Prose.ActionRisk(s, id, Region, p);
            string missing = !p.Ok && p.Reason.StartsWith("Need ", StringComparison.Ordinal) ? PriceShortfall(s, p) : "";
            if (p.Ok || missing != "")
                _dispatch.Add(Kit.Body((effect + " " + risk).TrimEnd(), 16, Palette.Omen));
            if (!p.Ok)
                _dispatch.Add(Kit.Body(missing == "" ? p.Reason : missing, 13, Palette.Warn, Fonts.TypeBold));
        }

        VisualElement Response(GameState s, RegionState r, ThreatOption opt)
        {
            ActionPreview preview = GameEngine.PreviewAction(s, opt.Response, Region);
            Button stamp = Kit.Stamp(Notes.ResponseStamp(s, preview, opt.Response), null, Accent.Danger);
            RegisterAnswer(stamp, opt.Response);
            Tap(stamp, () => OrderShortcut(opt.Response));
            stamp.SetEnabled(opt.Ok);
            string pEff = Prose.ActionEffect(s, opt.Response, Region, preview);
            string pRisk = Prose.ActionRisk(s, opt.Response, Region, preview);
            stamp.tooltip = !opt.Ok ? Prose.BlockerLong(opt.Reason) + " (" + opt.Cost + ")" : opt.Cost + "\n" + pEff + "\n" + pRisk;
            stamp.style.alignSelf = Align.FlexStart;
            if (Kit.Touch) stamp.style.minHeight = 44;
            Stack column = Kit.VBox(2);
            column.Add(stamp);
            if (opt.Ok)
            {
                string detail = opt.Response == "silence"
                    ? $"Dread {Format.Count(s.Dread)} → {Format.Count(s.Dread - preview.Dread)} · +{Js.Num(preview.Awareness)} awareness · +" + Js.Num(Balance.SilenceExposure) + " Exposure · hushed " + preview.GraceMonths + " mo"
                    : Notes.ResponseNote(r, preview, opt.Response);
                column.Add(Kit.Body(detail, 15, opt.Response == "silence" ? Palette.Danger : Palette.Muted));
                if (preview.HaltsRite)
                {
                    string halt = Prose.RiteWarning(preview);
                    var warn = Kit.VBox(1);
                    warn.name = "response-rite-halt-" + opt.Response;
                    warn.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.12f);
                    warn.style.borderLeftWidth = 3;
                    warn.style.borderLeftColor = Palette.Danger;
                    warn.style.paddingLeft = warn.style.paddingRight = 7;
                    warn.style.paddingTop = warn.style.paddingBottom = 3;
                    warn.Add(Kit.Body(halt, Kit.Compact ? 12 : 14, Palette.Danger, Fonts.BodyBold));
                    column.Add(warn);
                }
            }
            else
            {
                string reason = Notes.ThreatOptionReason(opt);
                string missing = PriceShortfall(s, preview);
                column.Add(Kit.Body(reason + (missing == "" ? "" : " · " + missing), 13, Palette.Warn, Fonts.TypeBold));
            }
            return column;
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
            if (Kit.Touch) stamp.style.minHeight = 44;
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
            start.tooltip = "Enter";
            Tap(start, () => _game.Place(Region));
            start.SetEnabled(s.Status == "placing");
            _profile.Add(start);
            RegionDefinition def = GameData.Regions[Region];
            var facts = new (string name, double value, string hint)[]
            {
                ("Skepticism", def.Skepticism, "Share of mortals who dismiss the dreams as mere fever."),
                ("Institutions", def.InstitutionalResistance, "How fiercely constables, press, and scholars close ranks."),
                ("Mysticism", def.Mysticism, "How thin the veil hangs over local minds."),
            };
            foreach (var fact in facts)
            {
                Stack row = Kit.HBox(10);
                row.tooltip = fact.hint;
                Label label = Kit.Caption(fact.name);
                label.style.width = 100;
                row.Add(label);
                var bar = new Bar(100, fact.name == "Mysticism" ? Palette.Omen : Palette.Muted) { Value = (float)fact.value };
                bar.style.flexGrow = 1;
                row.Add(bar);
                _profile.Add(row);
                if (fact.name == "Mysticism")
                {
                    Label mNote = Kit.Body(Notes.MysticismShort(Region), 14, Palette.Muted, Fonts.Body);
                    mNote.name = "mysticism-note-profile";
                    mNote.tooltip = Prose.MysticismNote(Region);
                    mNote.pickingMode = PickingMode.Position;
                    _profile.Add(mNote);
                }
            }
            var borders = def.Adjacent.Select(other => GameData.Regions[other].Name);
            _profile.Add(Kit.Body("Whispers carry to " + string.Join(", ", borders) + ".", 16, Palette.Muted, Fonts.Italic));
        }

        /// <summary>Every resource an action takes: "40 INF · 60 DREAD", or "" when it is free.</summary>
        static string PriceText(ActionPreview preview)
        {
            var parts = new List<string>();
            if (preview.Influence > 0) parts.Add(preview.Influence + " INF");
            if (preview.Dread > 0) parts.Add(preview.Dread + " DREAD");
            if (preview.Followers > 0) parts.Add(preview.Followers + " FOLLOWERS");
            return string.Join(" · ", parts);
        }

        static string AwarenessText(ActionPreview preview) => "+" + Js.Num(preview.Awareness) + " AWARENESS";

        string BurialGain(GameState s) => Js.Fixed(Math.Min(s.God.Burial(Region), s.Awareness), 0);

        string OrderCost(string id, ActionPreview preview) =>
            id == "scatter" ? $"{GameEngine.ScatterMonths(_game.State)} MO DISPERSED"
            : id == "consume" ? "ALL FOLLOWERS HERE" : CostText(preview);

        static string CostText(ActionPreview preview)
        {
            string reason = preview.Reason ?? "";
            if (reason.StartsWith("Available in", StringComparison.Ordinal))
                return reason.Substring("Available in ".Length).Replace(" months.", "") + " MO";
            var parts = new List<string>();
            if (preview.Influence > 0) parts.Add(preview.Influence + " INF");
            if (preview.Dread > 0) parts.Add(preview.Dread + " DREAD");
            if (preview.Followers > 0) parts.Add(preview.Followers + " FOLLOWERS");
            if (preview.Dread > 0 && preview.Followers > 0) return $"{preview.Dread} D · {preview.Followers} SOULS";
            return parts.Count > 0 ? string.Join("  ", parts) : preview.Awareness > 0 ? "NO TRIBUTE" : "FREE";
        }

        /// <summary>For a price the cult cannot pay, how much is missing ("29 INF SHORT"); otherwise the blocker.</summary>
        static string Shortfall(GameState s, ActionPreview preview, string blocker)
        {
            string reason = preview.Reason ?? "";
            // Notes.Blocker prioritizes missing prerequisites over a price the player can't pay yet.
            return reason.StartsWith("Need ", StringComparison.Ordinal) && blocker == Notes.ShortReason(preview)
                ? PriceShortfall(s, preview, blocker) : blocker;
        }

        static string PriceShortfall(GameState s, ActionPreview preview, string fallback = "")
        {
            int inf = preview.Influence - (int)Math.Floor(s.Influence);
            int dread = preview.Dread - (int)Math.Floor(s.Dread);
            if (inf > 0) return inf + " INF SHORT";
            if (dread > 0) return dread + " DREAD SHORT";
            return fallback;
        }

        /// <summary>Touch: a tap opens the explanation right under the chosen action; tapping it again closes it.</summary>
        void Choose(string id)
        {
            _detailId = _detailId == id ? "" : id;
            RefreshDetail();
            if (_detailId != "") ScrollTo(_rows[_detailId].button);
        }

        /// <summary>Brings the chosen action to the top of the file, so its explanation reads downwards.</summary>
        void ScrollTo(VisualElement row)
        {
            schedule.Execute(() =>
            {
                if (row.panel == null) return;
                float top = row.worldBound.y - _scroll.contentContainer.worldBound.y;
                _scroll.scrollOffset = new Vector2(0, Mathf.Max(0, top - 6));
            });
        }

        /// <summary>
        /// Keyboard control of the open file: Up and Down pick an action, Enter performs it, Left and
        /// Right change the tab. While placing, Enter begins the cult here. Returns true if handled.
        /// </summary>
        public bool HandleKey(KeyCode key)
        {
            if (!Shown || _game.State == null) return false;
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
                    var ids = Groups.First(g => g.name == Group).actions.Where(id => _rows.ContainsKey(id) && Kit.IsVisible(_rows[id].button)).ToList();
                    if (ids.Count == 0) return true;
                    int at = ids.IndexOf(_detailId);
                    _detailId = at >= 0 ? ids[((at + step) % ids.Count + ids.Count) % ids.Count] : ids[step > 0 ? 0 : ids.Count - 1];
                    RefreshDetail();
                    ScrollTo(_rows[_detailId].button);
                    return true;
                }
                case KeyCode.LeftArrow:
                case KeyCode.RightArrow:
                {
                    var names = Groups.Select(g => g.name).ToList();
                    if (Kit.IsVisible(_threatTab)) names.Insert(0, "threat");
                    if (Kit.IsVisible(_valeTab)) names.Add("vale");
                    int next = names.IndexOf(_section == "region" ? Group : _section) + (key == KeyCode.RightArrow ? 1 : -1);
                    string tab = names[(next + names.Count) % names.Count];
                    if (tab == "threat" || tab == "vale") OpenSection(tab);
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
                    else if (_detailId != "" && _rows.ContainsKey(_detailId) && GameEngine.PreviewAction(_game.State, _detailId, Region).Ok)
                        Perform(_detailId);
                    return true;
            }
            return false;
        }

        void RefreshDetail()
        {
            _screen.Map.CompareSacrifice(_detailId == "sacrifice" && _section == "region" && GameEngine.IsActive(_game.State));
            foreach (var pair in _rows)
            {
                pair.Value.button.EnableInClassList("aw-on", Kit.Touch && pair.Key == _detailId);
                // The explained row stays marked, whether it was reached by mouse or keyboard.
                pair.Value.button.EnableInClassList("aw-marked", pair.Key == _detailId && !Kit.Touch);
            }
            ActionPreview preview = _detailId != "" && _game.State != null && _rows.ContainsKey(_detailId)
                ? GameEngine.PreviewAction(_game.State, _detailId, Region) : null;
            // The clock refreshes the file every month; rebuilding an unchanged explanation would
            // swallow a tap that lands between frames.
            int worldConcealCd = _detailId == "conceal" && _game.State != null ? GameEngine.ConcealWorldCooldown(_game.State) : 0;
            int recoverableMonths = _detailId == "restore" && _game.State != null ? GameEngine.RestoreMonths(_game.State, Region) : 0;
            int buryUses = _detailId == "bury" && _game.State != null ? _game.State.BuryUses : 0;
            bool hasDreams = _detailId == "sacrifice" && _game.State?.God == OldGods.Cthulhu && GameEngine.HasTalent(_game.State, "dreams_of_rlyeh");
            int dreamMonths = hasDreams ? CthulhuRite.DreamMonths(_game.State, Region) : 0;
            bool dreamAdvances = dreamMonths > 0;
            int regMadness = _game.State != null && _game.State.Regions.ContainsKey(Region) ? (int)Math.Round(_game.State.Regions[Region].Madness, MidpointRounding.AwayFromZero) : 0;
            double sacMadness = _game.State != null ? GameEngine.SacrificeMadness(_game.State) : Balance.SacrificeMadness;
            string effectText = preview == null ? "" : Prose.ActionEffect(_game.State, _detailId, Region, preview);
            string riskText = preview == null ? "" : Prose.OtherRisk(_game.State, _detailId, Region, preview);
            string shown = preview == null ? "" : string.Join("|", _detailId, Region, preview.Ok, preview.Reason, preview.Influence, preview.Dread,
                preview.Followers, preview.Awareness, effectText, riskText, preview.HaltsRite, worldConcealCd, recoverableMonths, buryUses,
                _detailId == "bury" ? BurialGain(_game.State) : "",
                _game.State.Status, hasDreams ? _game.State.Cthulhu().FinalProgress : 0, hasDreams ? _game.State.Cthulhu().RiteMonthsRequired : 0, hasDreams, dreamMonths, regMadness, sacMadness);
            if (shown == _detailShown && _detail.childCount > 0) return;
            _detailShown = shown;
            _detail.Clear();
            if (preview == null) return;
            if (Kit.Touch)
            {
                if (_detail.parent != _actions)
                {
                    _detail.RemoveFromHierarchy();
                    _actions.Insert(_actions.IndexOf(_rows[_detailId].button) + 1, _detail);
                }
                else
                {
                    _actions.Remove(_detail);
                    _actions.Insert(_actions.IndexOf(_rows[_detailId].button) + 1, _detail);
                }
            }
            else
            {
                _detail.Add(Kit.Rule());
                _detail.Add(Kit.Label(Prose.ActionName(_game.State.God, _detailId), 21, Palette.Text, Fonts.DisplaySc));
            }
            // The full price stays in view even when something else blocks the action.
            string price = PriceText(preview);
            if (price != "") _detail.Add(Kit.Label("COST  " + price, 13, preview.Dread > 0 ? Palette.Omen : Palette.Text, Fonts.TypeBold));
            // World awareness is a price too; it gets its own line so a long price never widens the file.
            if (preview.Awareness > 0) _detail.Add(Kit.Label(AwarenessText(preview).Replace("AWARENESS", "WORLD AWARENESS"), 13, Palette.Danger, Fonts.TypeBold));
            if (_detailId == "manifest") _detail.Add(Kit.Label($"+{Js.Num(Balance.ManifestMadness)} MADNESS", 13, Palette.Omen, Fonts.TypeBold));
            if (_detailId == "sacrifice")
            {
                var compare = Kit.Button("Compare on chart · Regions (G)", null);
                Tap(compare, () => _screen.OpenDialog("regions"));
                _detail.Add(compare);
                _detail.Add(Kit.Body("Chart shows remaining faithful / altar target. STOP means no support.", 14, Palette.Muted));
            }
            if (_detailId == "bury" && preview.Ok) _detail.Add(Kit.Label($"−{BurialGain(_game.State)} WORLD AWARENESS", 13, Palette.Cult, Fonts.TypeBold));
            if (_detailId == "restore" && recoverableMonths > 0) _detail.Add(Kit.Label($"+{recoverableMonths} PREPARATION MONTHS", 13, Palette.Cult, Fonts.TypeBold));
            if (_detailId == "conceal" && worldConcealCd > 0) _detail.Add(Kit.Label(Notes.ConcealGlobalStamp(_game.State), 13, Palette.Warn, Fonts.TypeBold));
            if (hasDreams && _game.State.Status == "awakening" && _game.State.Cthulhu().FinalProgress < _game.State.Cthulhu().RiteMonthsRequired)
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
                dreamBox.Add(Kit.Label(dreamAdvances ? $"DREAMS OF R'LYEH · ADVANCES RITE +{dreamMonths} MO" : "DREAMS OF R'LYEH · DOES NOT ADVANCE", 12, accent, Fonts.TypeBold));
                dreamBox.Add(Kit.Body(
                    dreamAdvances
                        ? $"Carries the final rite to {_game.State.Cthulhu().FinalProgress + dreamMonths}/{_game.State.Cthulhu().RiteMonthsRequired} months (+{Js.Num(Balance.DreamsAwareness)} world awareness)."
                        : "Three supported sites must stand after this sacrifice for the dream to carry the rite.",
                    14, Palette.Text, dreamAdvances ? Fonts.BodyBold : Fonts.Italic));
                _detail.Add(dreamBox);
            }
            _detail.Add(Kit.Body(effectText, 15, Palette.Text));
            if (!string.IsNullOrEmpty(riskText)) _detail.Add(Kit.Body(riskText, 15, Palette.Danger, Fonts.Italic));
            if (preview.HaltsRite)
            {
                var haltBox = Kit.VBox(2);
                haltBox.name = "detail-rite-halt-warning";
                haltBox.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.13f);
                haltBox.style.borderTopWidth = haltBox.style.borderBottomWidth = haltBox.style.borderRightWidth = 1;
                haltBox.style.borderLeftWidth = 4;
                haltBox.style.borderTopColor = haltBox.style.borderBottomColor = haltBox.style.borderRightColor = haltBox.style.borderLeftColor = Palette.Danger;
                haltBox.style.paddingLeft = haltBox.style.paddingRight = 9;
                haltBox.style.paddingTop = haltBox.style.paddingBottom = 6;
                haltBox.Add(Kit.Label("HALTS THE FINAL RITE", 12, Palette.Danger, Fonts.TypeBold));
                haltBox.Add(Kit.Body(Prose.RiteWarning(preview), 15, Palette.Danger, Fonts.BodyBold));
                _detail.Add(haltBox);
            }
            if (!preview.Ok) _detail.Add(Kit.Body(Notes.Blocker(_game.State, _detailId, Region, preview).longText, 15, Palette.Warn, Fonts.BodyBold));
            if (Kit.Touch)
            {
                string id = _detailId;
                string cost = preview.Ok ? OrderCost(id, preview) : "";
                // The perform button names the price, never the long action name, so it fits the file.
                Button perform = Kit.Primary(id == "sacrifice" ? "Review sacrifice" : cost != "" ? "Perform · " + cost.ToLowerInvariant() : "Perform");
                perform.style.fontSize = 19;
                perform.style.minHeight = 52;
                Tap(perform, () => Perform(id));
                perform.SetEnabled(preview.Ok);
                _detail.Add(perform);
                var spacer = new VisualElement();
                spacer.style.height = 6;
                _detail.Add(spacer);
            }
        }
    }
}
