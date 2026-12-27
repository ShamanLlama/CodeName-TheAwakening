using System;
using System.Linq;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Framed modal documents, ported from godot/ui/dialogs.gd.</summary>
    public sealed class Dialogs : VisualElement
    {
        readonly GameController _game;
        readonly GameScreen _screen;
        readonly Stack _box, _content;
        readonly ScrollView _scroll;
        readonly VisualElement _backdrop;
        internal string Origin { get; private set; } = "";
        string _power, _target;
        PlaytestComment _comment = new PlaytestComment();
        public void OpenPower(string action, string region)
        {
            _power = action;
            _target = region;
            Open("power");
        }

        string _talentBranch, _invokeTalentId;
        float _width;
        IVisualElementScheduledItem _entrance;
        public string Kind { get; private set; } = "";
        public bool IsOpen => Kind != "";
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal VisualElement LayoutBox => _box;
        internal void LayoutSelectTalentBranch(string branchId)
        {
            if (Kind != "talents") return;
            _talentBranch = branchId;
            BuildTalents();
            Fit();
        }
#endif

        public Dialogs(GameController game, GameScreen screen)
        {
            _game = game;
            _screen = screen;
            name = "dialogs";
            Kit.Fill(this);
            _backdrop = new VisualElement { pickingMode = PickingMode.Ignore };
            Kit.Fill(_backdrop);
            _backdrop.generateVisualContent += DrawRisenCity;
            Add(_backdrop);
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            int pad = Kit.Compact ? 24 : 40;
            _box = Kit.Panel(Palette.Paper, Palette.DeskEdge, new Vector4(pad, pad * .85f, pad, pad * .85f), .16f);
            Kit.Frame(_box);
            Add(_box);
            _scroll = SheetUI.Scroll();
            _box.Add(_scroll);
            _content = Kit.VBox(Kit.Compact ? 12 : 16);
            _scroll.Add(_content);
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
            SheetUI.LegacyNavigation(this);
            Kit.SetVisible(this, false);
        }

        public void OpenInvoke(string talentId)
        {
            if (!_game.State.God.Tree.IsInvokable(talentId)) return;
            _invokeTalentId = talentId;
            Open("invoke");
        }

        internal void Restore(Dialogs previous, string kind, string origin)
        {
            _comment = previous._comment;
            _power = previous._power;
            _target = previous._target;
            _talentBranch = previous._talentBranch;
            _invokeTalentId = previous._invokeTalentId;
            if (kind == "") Close();
            else Open(kind, origin);
        }

        public void Open(string kind, string origin = "", string focus = "")
        {
            if (kind == "alignment" && !_game.State.God.Victory.UsesRite) return;
            if (kind == "invoke" && !_game.State.God.Tree.IsInvokable(_invokeTalentId))
            {
                _invokeTalentId = _game.State.God.Tree.InvokableTalentIds.FirstOrDefault(id => GameEngine.InvokeReason(_game.State, id) == "");
                if (_invokeTalentId == null) return;
            }
            // Changing sheets is still one pause. Only the last exit releases the clock.
            if (!IsOpen) _game.Hold();
            else ResetEntrance();
            Kind = kind;
            Origin = origin;
            _content.Clear();
            _width = 560;
            _backdrop.style.backgroundColor = Palette.Alpha(Palette.Desk, .8f);
            style.alignItems = Align.Center;
            _box.style.marginRight = 0;
            switch (kind)
            {
                case "story": Story(); break;
                case "census": Census(); break;
                case "power": Power(); break;
                case "menu": Menu(); break;
                case "settings": Settings(); break;
                case "abandon": ConfirmAbandon(); break;
                case "talents":
                case "doctrine":
                    Kind = "talents";
                    Talents();
                    break;
                case "invoke": InvokeConfirm(); break;
                case "deadlines": Deadlines(); break;
                case "regions": Regions(); break;
                case "chronicle": Chronicle(); break;
                case "guide": Guide(); break;
                case "alignment": Alignment(); break;
                case "concede": Concede(); break;
                case "end": End(); break;
                case "playtest": Playtest(); break;
            }
            Kit.SetVisible(this, true);
            _screen.SetModalOpen(true);
            Fit();
            _scroll.scrollOffset = Vector2.zero;
            schedule.Execute(() =>
            {
                if (!IsOpen) return;
                Fit();
                if (focus != "" && _content.Q<Button>(focus) is Button previous) previous.Focus();
                else SheetUI.FocusFirst(_content);
                if (Kind == "end") Enter();
            });
        }

        void Fit()
        {
            float width = resolvedStyle.width;
            float height = resolvedStyle.height;
            if (float.IsNaN(width) || width <= 0) return;
            _box.style.width = Mathf.Min(_width, width - 32);
            _scroll.style.maxHeight = height - (Kit.Compact ? 24 : 40) * 1.7f - 26;
        }

        void ResetEntrance()
        {
            _entrance?.Pause();
            _box.style.opacity = 1;
            _box.style.scale = new Scale(Vector3.one);
        }

        void Back()
        {
            if (Origin == "census") Open("census", "story", "list-" + _target);
            else if (Origin == "story") Open("story", focus: "decision-yield_names");
            else if (Origin == "") Close();
            else Open(Origin, focus: "open-" + Kind);
        }

        public void Close()
        {
            if (!IsOpen) return;
            ResetEntrance();
            Origin = "";
            Kind = "";
            Kit.SetVisible(this, false);
            _screen.SetModalOpen(false);
            _content.Clear();
            _game.Release();
        }

        public bool HandleKey(KeyCode key)
        {
            if (key == KeyCode.Escape)
            {
                if (Kind != "story" && (Kind != "guide" || _game.TutorialComplete)) Back();
                return true;
            }
            if (key == KeyCode.PageUp || key == KeyCode.PageDown)
            {
                var scroll = _content.Q<ScrollView>() ?? _scroll;
                float page = scroll.contentViewport.layout.height * .8f;
                scroll.verticalScroller.value += key == KeyCode.PageDown ? page : -page;
                return true;
            }
            return SheetUI.HandleKey(_content, key);
        }

        void Enter()
        {
            if (Kit.ReducedMotion) return;
            bool won = _game.State.Status == "won";
            float duration = won ? .9f : .35f;
            float start = Time.realtimeSinceStartup;
            _box.style.opacity = 0;
            _box.style.scale = new Scale(new Vector3(.96f, .96f, 1));
            _entrance?.Pause();
            _entrance = schedule.Execute(() =>
            {
                float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / duration);
                _box.style.opacity = t;
                _box.style.scale = new Scale(Vector3.one * Mathf.Lerp(.96f, 1, 1 - Mathf.Pow(1 - t, 4)));
                if (t >= 1 || !IsOpen) _entrance.Pause();
            }).Every(16);
        }

        void Title(string text, Color? color = null, int size = 40)
        {
            var column = Kit.VBox(4);
            column.Add(SheetUI.Label(text, Kit.Compact ? Mathf.RoundToInt(size * .8f) : size, color ?? Palette.Text, Fonts.Display));
            column.Add(Kit.Rule(Palette.Alpha(color ?? Palette.Text, .6f)));
            _content.Add(column);
        }

        void Buttons(params Button[] buttons)
        {
            var row = Kit.HBox(10);
            foreach (var button in buttons) row.Add(button);
            _content.Add(row);
        }

        Button Primary(string text, Action press) => SheetUI.Button(text, press, true);
        Button Secondary(string text, Action press) => SheetUI.Button(text, press);

        void Power()
        {
            var p = GameEngine.PreviewAction(_game.State, _power, _target);
            Title(Prose.ActionName(_game.State.God, _power), Palette.Omen, 32);
            _content.Add(SheetUI.Caption(GameData.Regions[_target].Name));
            bool list = _power == "yield_names";
            _content.Add(SheetUI.Body(list ? p.Effect : Prose.ActionEffect(_game.State, _power, _target, p), 18, Palette.Text));
            string risk = Prose.ActionRisk(_game.State, _power, _target, p);
            if (risk != "") _content.Add(SheetUI.Body(risk, 17, Palette.Danger));
            string verb = list ? "Submit list" : _power == "sacrifice" ? "Sacrifice" : "Invoke";
            var confirm = Primary(verb + Price(p), () =>
            {
                Close();
                _game.Act(_power, _target);
                if (list)
                {
                    _screen.Panel.Group = "RITES";
                    _screen.Select(_target);
                }
            });
            confirm.SetEnabled(p.Ok);
            _content.Add(confirm);
            _content.Add(Secondary(list ? "Back to lists" : "Withdraw", Back));
        }

        /// <summary>Everything an order takes, each part named: a page can ask for Influence and faithful at once.</summary>
        static string Price(ActionPreview p) => (p.Influence > 0 ? $" · {p.Influence} INF" : "") + (p.Dread > 0 ? $" · {p.Dread} DREAD" : "")
            + (p.Followers > 0 ? $" · {p.Followers} faithful" : "");

        void Census()
        {
            var s = _game.State;
            _width = 660;
            Title("Forty names", Palette.Text, 32);
            _content.Add(SheetUI.Body($"Choose a congregation to review its list. Each must keep {Balance.FleshKeep} faithful. No Dread or Madness is gained.", 17));
            _content.Add(Secondary("Back to census", Back));
            foreach (string id in GameData.RegionIds)
            {
                var preview = GameEngine.PreviewAction(s, "yield_names", id);
                if (!preview.Ok) continue;
                var button = Secondary(GameData.Regions[id].Name, () =>
                {
                    _power = "yield_names";
                    _target = id;
                    Open("power", "census");
                });
                button.name = "list-" + id;
                _content.Add(button);
                _content.Add(SheetUI.Body(preview.Effect, 17));
            }
        }

        void Story()
        {
            var s = _game.State;
            var page = s.God.CurrentPage(s);
            _width = 640;
            _content.Add(SheetUI.Caption($"{Format.Date(s.ElapsedMonths)}  ·  {GameData.Regions[page.Region].Name}  ·  TIME HELD", Palette.Omen));
            Title(page.Title, Palette.Text, 34);
            _content.Add(SheetUI.Body(page.Text, 19, Palette.Text, Fonts.Italic));
            _content.Add(SheetUI.Caption($"{Format.Count(s.Influence)} INF    {Format.Count(s.Dread)} DREAD    {Math.Floor(s.Awareness)}% AWARENESS"));
            foreach (string action in page.Choices)
            {
                if (s.God == OldGods.Cthulhu && action == "veil_dream")
                {
                    foreach (string id in s.Cthulhu().RiteSites.Where(id => s.Regions[id].Site.Invested))
                    {
                        var veil = Secondary("Veil " + GameData.Regions[id].Name + " · 5 mo", () =>
                        {
                            Close();
                            _game.Act(action, id);
                        });
                        _content.Add(veil);
                    }
                    _content.Add(SheetUI.Body(s.God.Actions[action].Description, 16, Palette.Text));
                    continue;
                }
                var preview = GameEngine.PreviewAction(s, action, page.Region);
                var option = Kit.Compact ? Kit.VBox(4) : Kit.HBox(12);
                string price = Price(preview);
                bool lists = action == "yield_names" && GameData.RegionIds.Any(id =>
                    id != page.Region && GameEngine.PreviewAction(s, action, id).Ok);
                var button = Secondary(lists ? "Compare lists" : Prose.ActionName(_game.State.God, action) + price, () =>
                {
                    if (lists) { Open("census", "story"); return; }
                    Close();
                    _game.Act(action, page.Region);
                });
                button.name = "decision-" + action;
                button.SetEnabled(preview.Ok);
                option.Add(button);
                string copy = lists ? $"Give {Balance.CensusFollowers} names here or use another cell for up to +{Js.Num(Balance.CensusTransferExposure)} Exposure there." : preview.Effect;
                if (action == "seed_shore") copy += " " + Notes.PactRoute(s);
                if (action == "claim_patron" && s.ElapsedMonths < Balance.ClosedShoreMonths
                    && s.Regions[s.Cthulhu().PactRegion].Population.Followers <= 0)
                    copy += $" Normal price returns in {Format.Date(Balance.ClosedShoreMonths)}.";
                var effect = SheetUI.Body(copy + (preview.Ok ? "" : " " + preview.Reason), 16, preview.Ok ? Palette.Text : Palette.Warn);
                if (!Kit.Compact)
                {
                    button.style.width = 254;
                    button.style.whiteSpace = WhiteSpace.Normal;
                    SheetUI.Equal(effect);
                    option.style.alignItems = Align.Center;
                }
                option.Add(effect);
                _content.Add(option);
            }
        }

        void Guide()
        {
            var s = _game.State;
            var victory = s.God.Victory;
            _width = Kit.Compact ? 940 : 660;
            var heading = Kit.HBox(12);
            var name = SheetUI.Label(victory.UsesRite ? "How the Sleeper Wakes" : $"How to awaken {s.God.Name}", Kit.Compact ? 29 : 36, Palette.Text, Fonts.Display);
            SheetUI.Equal(name);
            heading.Add(name);
            var leave = Primary(!_game.TutorialComplete && s.Status == "placing" ? "Choose a region" : Origin == "menu" ? "Back to menu" : "Back to map", () =>
            {
                if (!_game.TutorialComplete) _game.CompleteTutorial();
                Back();
            });
            if (Kit.Compact) heading.Add(leave);
            _content.Add(heading);
            _content.Add(Kit.Rule());
            var steps = new[]
            {
                ("Establish your cult", "Plant a cell to earn Influence each month. Open Cult in a neighboring region to seed the next cell."),
                victory.UsesRite ? ("Prepare three sites", $"In Rites, sacrifice {Balance.SacrificeFollowers} followers for {GameEngine.SacrificeDread(s)} Dread. Fund each site and keep 25% local support for {Format.Months(GameEngine.SiteMonths(s))}.")
                    : (victory.Title, victory.Goal(s)),
                ("Avoid discovery", "Exposure attracts local threats. Open a dispatch to respond. At 100% world awareness, the cult falls."),
                victory.UsesRite ? ("Wake the Sleeper", $"From {Format.Date(Balance.PreparationMonths)}, spend {Balance.FinalDread} Dread and hold three ready sites for {CthulhuRite.RiteMonthsFor(s)} months. Finish by {Format.Date(Balance.Deadline)}.")
                    : ("Watch the calendar", $"Complete your objective by {Format.Date(Balance.Deadline)}."),
            };
            Stack pair = null;
            for (int i = 0; i < steps.Length; i++)
            {
                var row = Kit.HBox(Kit.Compact ? 8 : 16);
                row.style.alignItems = Align.Stretch;
                var number = SheetUI.Label(new[] { "I", "II", "III", "IV" }[i], Kit.Compact ? 23 : 28, Palette.Cult, Fonts.Display);
                number.style.width = Kit.Compact ? 28 : 44;
                number.style.flexShrink = 0;
                number.style.unityTextAlign = TextAnchor.MiddleRight;
                row.Add(number);
                var text = Kit.VBox(0);
                SheetUI.Equal(text);
                text.Add(SheetUI.Label(steps[i].Item1, 21, Palette.Text, Fonts.DisplaySc));
                text.Add(Kit.Body(steps[i].Item2, 16, Palette.Text));
                row.Add(text);
                if (!Kit.Compact) _content.Add(row);
                else
                {
                    if (i % 2 == 0)
                    {
                        pair = Kit.HBox(20);
                        pair.style.alignItems = Align.FlexStart;
                        _content.Add(pair);
                    }
                    SheetUI.Equal(row);
                    pair.Add(row);
                }
            }
            _content.Add(SheetUI.Body(Kit.Touch
                ? "You can act while paused. Tap an order to review it. Pinch to zoom and drag to move the chart."
                : "Press Space to pause. You can give orders while paused. Hover over an action to see its cost and risk.", 16, Palette.Text));
            var more = Kit.VBox(8);
            more.Add(SheetUI.Body("Dashed lines show neighboring regions. Select a red warning to see responses or a violet diamond to review an omen.", 16));
            if (s.God == OldGods.Cthulhu)
                more.Add(SheetUI.Body($"Solid lines connect funded sites to the eye. Select a site seal to open Rites. Ready sites unlock Deep powers. Keep a site ready for {Deep.WardMonths} months before alignment to ward off the breach. Open Vale’s dispatch to lead him away or buy him off.", 16));
            if (!Kit.Touch) more.Add(Keys());
            if (more.childCount > 0)
            {
                Kit.SetVisible(more, false);
                string label = Kit.Touch ? "+ Map symbols & field notes" : "+ Keyboard shortcuts & map symbols";
                Button expand = null;
                expand = SheetUI.Link(label, () =>
                {
                    bool show = !Kit.IsVisible(more);
                    Kit.SetVisible(more, show);
                    expand.text = show ? "− Hide details" : label;
                    if (show) schedule.Execute(() => { if (more.panel != null) _scroll.ScrollTo(more); });
                });
                expand.name = "guide-keys-toggle";
                expand.style.minHeight = Kit.Touch ? 44 : 34;
                expand.style.fontSize = 16;
                expand.style.color = Palette.Cult;
                _content.Add(expand);
                _content.Add(more);
            }
            if (!Kit.Compact) Buttons(leave);
        }

        bool HasLab => _game.Lab.Configured() || _game.Lab.Corrupt || _game.Lab.PendingEvents() > 0 || !string.IsNullOrEmpty(_game.Lab.Warning);

        void Menu()
        {
            _width = 546;
            bool over = GameEngine.IsOver(_game.State);
            Title("Paused", size: 34);
            var column = Kit.VBox(Kit.Compact ? 7 : 10);
            _content.Add(column);
            Button Section(string text, string kind)
            {
                var button = Secondary(text, () => Open(kind, "menu"));
                button.name = "open-" + kind;
                SheetUI.Equal(button);
                return button;
            }
            var row = Kit.HBox(8);
            var resume = Primary(_game.State.Speed == 0 || over || _game.State.Status == "placing" ? "Back to map" : "Resume", Close);
            SheetUI.Equal(resume);
            row.Add(resume);
            row.Add(Section("Regions", "regions"));
            column.Add(row);
            row = Kit.HBox(8);
            row.Add(Section("Settings", "settings"));
            row.Add(Section("How to Play", "guide"));
            column.Add(row);
            row = Kit.HBox(8);
            row.Add(Section("Chronicle", "chronicle"));
            row.Add(Section(HasLab ? "GTC Playtest Lab" : "Export data", "playtest"));
            column.Add(row);
            column.Add(Kit.Rule());
            var status = SheetUI.Body("", 15);
            status.name = "save-status";
            void UpdateStatus()
            {
                bool failed = _game.Blocked;
                string message = failed ? "Not saving. This run is available only in this window."
                    : _game.Storage.SavedGeneration < _game.Storage.Generation ? "Saving changes…"
                    : "Progress saved on this device.";
                SheetUI.SetBodyText(status, message);
                status.style.color = failed ? Palette.Danger : Palette.Muted;
            }
            if (!over && (!_game.Blocked || _game.StorageNotice != ""))
            {
                column.Add(status);
                UpdateStatus();
                status.schedule.Execute(UpdateStatus).Every(500);
            }
            column.Add(Secondary("Return to title", () => { Close(); _game.ShowStart(); }));
            if (!over)
            {
                Button abandon = SheetUI.Link("ABANDON THIS RUN", () => Open("abandon", "menu"));
                abandon.name = "open-abandon";
                abandon.style.color = Palette.Danger;
                abandon.style.minHeight = Kit.Touch ? 48 : 36;
                abandon.style.fontSize = 17;
                abandon.style.alignSelf = Align.Center;
                column.Add(abandon);
            }
        }

        void ConfirmAbandon()
        {
            Title("Abandon this run?", Palette.Danger, 32);
            _content.Add(SheetUI.RunWarning(_game,
                $"This ends your {GameData.Difficulties[_game.State.Difficulty].Name} run from {Format.Date(_game.State.ElapsedMonths)}.",
                "You cannot continue it afterwards.", 17));
            _content.Add(SheetUI.Body("To take a break, use Return to title instead.", 16));
            _content.Add(Primary("Back to menu", Back));
            Action confirm = () => { Close(); _game.Abandon(); };
            var abandon = Kit.Stamp("CONFIRM ABANDON", confirm, Accent.Danger);
            abandon.userData = confirm;
            abandon.focusable = true;
            abandon.style.height = Kit.Touch ? 52 : 44;
            abandon.style.fontSize = Kit.Touch ? 18 : 16;
            _content.Add(abandon);
        }

        void Settings()
        {
            _width = 530;
            Title("Settings", size: 34);
            var column = Kit.VBox(Kit.Compact ? 4 : 8);
            _content.Add(column);
            var volume = SheetUI.Caption($"Sound · {Mathf.RoundToInt((float)_game.Settings.Volume)}%");
            column.Add(volume);
            var sound = Kit.HBox(14);
            Button toggle = null;
            var slider = new Slider(0, 100) { value = (float)_game.Settings.Volume };
            slider.AddToClassList("aw-slider");
            slider.style.flexGrow = 1;
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.style.position = Position.Absolute;
            fill.style.left = fill.style.top = fill.style.bottom = 0;
            fill.style.backgroundColor = Palette.Cult;
            fill.style.width = Length.Percent(slider.value);
            slider.Q(className: "unity-base-slider__tracker").Add(fill);
            slider.RegisterValueChangedCallback(e =>
            {
                fill.style.width = Length.Percent(e.newValue);
                volume.text = $"SOUND · {Mathf.RoundToInt(e.newValue)}%";
                _game.SetAudio(_game.Settings.Muted, e.newValue);
            });
            slider.RegisterCallback<PointerUpEvent>(_ => _game.Sfx.Play("act"));
            toggle = SheetUI.Button(_game.Settings.Muted ? "Sound Off" : "Sound On", () =>
            {
                _game.SetAudio(!_game.Settings.Muted, slider.value);
                toggle.text = _game.Settings.Muted ? "Sound Off" : "Sound On";
            }, height: 40);
            toggle.style.minWidth = 130;
            sound.Add(toggle);
            sound.Add(slider);
            column.Add(sound);
            column.Add(SheetUI.Caption("Interface size"));
            column.Add(SheetUI.SizePicker(_game, 40));
            column.Add(SheetUI.Caption("Motion"));
            var motion = Kit.HBox(0);
            foreach (bool reduced in new[] { false, true })
            {
                Button option = null;
                option = SheetUI.Button(reduced ? "Reduced" : "Full", () =>
                {
                    _game.SetReducedMotion(reduced);
                    foreach (var child in motion.Children()) child.EnableInClassList("aw-on", child == option);
                }, height: 40);
                option.EnableInClassList("aw-on", Kit.ReducedMotion == reduced);
                SheetUI.Equal(option);
                motion.Add(option);
            }
            column.Add(motion);
            column.Add(SheetUI.Caption("Optional goals"));
            var goals = Kit.HBox(0);
            foreach (bool hidden in new[] { false, true })
            {
                Button option = null;
                option = SheetUI.Button(hidden ? "Hidden" : "Shown", () =>
                {
                    _game.SetHideGoals(hidden);
                    foreach (var child in goals.Children()) child.EnableInClassList("aw-on", child == option);
                }, height: 40);
                option.EnableInClassList("aw-on", _game.Settings.HideGoals == hidden);
                SheetUI.Equal(option);
                goals.Add(option);
            }
            column.Add(goals);
            column.Add(Primary(Origin == "menu" ? "Back to menu" : "Back to map", Back));
        }

        static VisualElement Keys()
        {
            var grid = Kit.VBox(4);
            void Row(string keys, string meaning)
            {
                var row = Kit.HBox(10);
                var key = SheetUI.Label(keys, 14, Palette.Text, Fonts.TypeBold);
                key.style.width = 172;
                row.Add(key);
                row.Add(SheetUI.Label(meaning, 15, Palette.Muted));
                grid.Add(row);
            }
            Row("Space  /  1  /  2", "Pause or resume  /  Normal  /  Fast");
            Row("G", "Compare all regions");
            Row("Tab  /  Shift+Tab", "Next or previous region");
            Row("Left  /  Right", "Change file tab");
            Row("Up  /  Down  /  Enter", "Select an order and carry it out");
            Row("C  /  T  /  H", "Chronicle  /  Talents  /  How to Play");
            Row("A  /  F", "Dispatches  /  Final rite during alignment");
            Row("Wheel or +/−", "Zoom in or out");
            Row("Drag  /  R", "Pan  /  Full chart");
            Row("PgUp  /  PgDn", "Scroll a document");
            Row("N  /  Esc", "Dismiss note  /  Back or open menu");
            return grid;
        }

        void Talents()
        {
            _width = Kit.Compact ? 920 : 1500;
            BuildTalents();
        }

        void BuildTalents()
        {
            var s = _game.State;
            _content.Clear();
            DifficultyDefinition diff = GameData.Difficulties[s.Difficulty];
            var branches = new TalentBranchView(TakeTalent, OpenInvoke);
            int total = diff.TalentSlots;
            int open = GameEngine.TalentSlotsOpen(s);
            int unused = GameEngine.TalentSlotsUnused(s);
            int taken = s.Talents.Count;
            int nextMonth = GameEngine.NextTalentSlotMonth(s);
            int cost = GameEngine.TalentCost(s);

            var headerRow = Kit.HBox(12);
            headerRow.style.alignItems = Align.Center;
            var heading = SheetUI.Label("Seals of the Cult", Kit.Compact ? 28 : 36, Palette.Text, Fonts.Display);
            heading.style.flexGrow = 1;
            heading.style.flexShrink = 1;
            headerRow.Add(heading);
            var close = new IconButton("close", "Close  (Esc)", Close, true) { focusable = true, userData = (Action)Close };
            headerRow.Add(close);
            var titleBlock = Kit.VBox(4);
            titleBlock.Add(headerRow);
            titleBlock.Add(Kit.Rule(Palette.Alpha(Palette.Text, .6f)));
            _content.Add(titleBlock);

            // Seals header: pips for every seal in this difficulty, open/unused counts, next seal date and cost.
            var sealsBar = Kit.Panel(Palette.PaperLight, unused > 0 ? Palette.Cult : Palette.PaperEdge, Kit.Compact ? new Vector4(12, 8, 12, 9) : new Vector4(14, 10, 14, 10), 0.08f, 4);
            sealsBar.name = "talent-seals-bar";
            sealsBar.style.borderLeftWidth = 4;
            sealsBar.style.borderLeftColor = unused > 0 ? Palette.Cult : Palette.PaperEdge;

            var topLine = new Flow(12, 4);
            topLine.style.alignItems = Align.Center;
            var pips = Kit.HBox(5);
            pips.style.alignItems = Align.Center;
            pips.name = "talent-seal-pips";
            for (int i = 0; i < total; i++)
            {
                int sealMonth = diff.TalentSlotMonths[i];
                bool spent = i < taken;
                bool ready = !spent && i < open;
                var pip = SheetUI.Label(spent ? "◆" : ready ? "◈" : "○", 15, spent ? Palette.Cult : ready ? Palette.Warn : Palette.Faint, Fonts.BodyBold);
                pip.pickingMode = PickingMode.Position;
                pip.tooltip = spent
                    ? $"Seal {i + 1} ({Format.Date(sealMonth)}): spent on {s.God.Tree.Talents[s.Talents[i]].Name}."
                    : ready
                        ? $"Seal {i + 1} ({Format.Date(sealMonth)}): unbroken and ready to spend."
                        : $"Seal {i + 1}: opens in {Format.Date(sealMonth)} (in {Format.Months(sealMonth - s.ElapsedMonths)}).";
                pips.Add(pip);
            }
            topLine.Add(pips);

            string unusedText = unused == 1 ? "1 UNBROKEN" : $"{unused} UNBROKEN";
            var summary = Kit.Label($"{open}/{total} SEALS OPEN  ·  {unusedText}", 12, unused > 0 ? Palette.Cult : Palette.Text, Fonts.TypeBold);
            summary.name = "talent-seals-summary";
            topLine.Add(summary);

            string timingText = nextMonth >= 0
                ? $"·  NEXT SEAL {Format.Date(nextMonth).ToUpperInvariant()} (IN {nextMonth - s.ElapsedMonths} MO)"
                : taken >= total ? "·  EVERY SEAL SPENT" : "·  ALL SEALS OPEN";
            var timing = Kit.Label(timingText, 12, Palette.Muted, Fonts.TypeBold);
            timing.name = "talent-next-seal";
            topLine.Add(timing);
            sealsBar.Add(topLine);

            string subLine = taken < total
                ? $"Next seal demands {cost} Influence ({Format.Count(s.Influence)} in hand). {total} seals unbind in this chronicle; no vow is undone."
                : $"All {total} seals of this chronicle are broken.";
            bool shortOnInf = taken < total && unused > 0 && s.Influence < cost;
            sealsBar.Add(SheetUI.Body(subLine, Kit.Compact ? 13 : 15, shortOnInf ? Palette.Warn : Palette.Text, Fonts.Body));
            _content.Add(sealsBar);

            if (Kit.Compact && s.God.Tree.BranchIds.Count > 0)
            {
                if (!s.God.Tree.BranchIds.Contains(_talentBranch)) _talentBranch = s.God.Tree.BranchIds[0];
                var tabs = Kit.HBox(4);
                tabs.name = "talent-branch-tabs";
                tabs.style.alignItems = Align.Stretch;
                foreach (string branchId in s.God.Tree.BranchIds)
                {
                    string id = branchId;
                    int branchTaken = s.Talents.Count(tid => s.God.Tree.Talents[tid].Branch == id);
                    Action pickBranch = () =>
                    {
                        _talentBranch = id;
                        BuildTalents();
                        schedule.Execute(() => { Fit(); SheetUI.FocusFirst(_content); });
                    };
                    var tab = new Button(pickBranch)
                    {
                        text = $"{s.God.Tree.Branches[id].Name} ({branchTaken}/{TalentBranchView.Capacity(s, id)})",
                        focusable = true,
                        name = "talent-tab-" + id,
                        userData = pickBranch,
                    };
                    tab.AddToClassList("aw-tab");
                    tab.EnableInClassList("aw-on", _talentBranch == id);
                    tab.style.fontSize = 16;
                    tabs.Add(tab);
                }
                _content.Add(tabs);
                _content.Add(branches.Build(s, _talentBranch, cost));
            }
            else
            {
                var cols = Kit.HBox(12);
                cols.name = "talent-branches";
                cols.style.alignItems = Align.Stretch;
                foreach (string branchId in s.God.Tree.BranchIds)
                {
                    var col = branches.Build(s, branchId, cost);
                    SheetUI.Equal(col);
                    cols.Add(col);
                }
                _content.Add(cols);
            }

            if (Kit.Compact) Buttons(Secondary("Close", Close));
        }

        void TakeTalent(string talentId)
        {
            _game.TakeTalent(talentId);
            if (GameEngine.IsOver(_game.State)) return;
            BuildTalents();
            schedule.Execute(() => { Fit(); SheetUI.FocusFirst(_content); });
        }

        void InvokeConfirm()
        {
            var s = _game.State;
            string talentId = _invokeTalentId;
            TalentDefinition t = s.God.Tree.Talents[talentId];
            string reason = GameEngine.InvokeReason(s, talentId);
            string risk = Prose.InvokeRisk(s, talentId);
            _width = 580;
            Title(t.Name, Palette.Omen);
            _content.Add(SheetUI.Caption("ONE-TIME CAPSTONE  ·  FREE (0 INFLUENCE)", Palette.Omen));

            var effectBox = Kit.Panel(Palette.PaperLight, Palette.Cult, new Vector4(12, 9, 12, 10), 0.06f, 3);
            effectBox.style.borderLeftWidth = 4;
            effectBox.Add(SheetUI.Caption("IMMEDIATE EFFECT", Palette.Cult));
            effectBox.Add(SheetUI.Body(Prose.InvokeEffect(s, t), 16, Palette.Text, Fonts.BodyBold));
            _content.Add(effectBox);

            var riskBox = Kit.Panel(Palette.PaperLight, Palette.Danger, new Vector4(12, 9, 12, 10), 0.06f, 3);
            riskBox.name = "invoke-risk-box";
            riskBox.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.10f);
            riskBox.style.borderLeftWidth = 4;
            riskBox.Add(SheetUI.Caption(t.Id == "world_forgets" ? "THE PRICE OF OBLIVION" : "THE PRICE", Palette.Danger));
            var riskLabel = SheetUI.Body(risk, 16, Palette.Danger, Fonts.BodyBold);
            riskLabel.name = "invoke-risk-text";
            riskBox.Add(riskLabel);
            _content.Add(riskBox);

            if (!string.IsNullOrEmpty(reason))
                _content.Add(SheetUI.Body(Prose.InvokeReason(reason), 15, Palette.Warn, Fonts.BodyBold));

            Action confirmAction = () =>
            {
                Close();
                _game.InvokeCapstone(talentId);
            };
            Button confirm = Kit.Stamp("INVOKE · " + t.Name.ToUpperInvariant(), confirmAction, Accent.Danger);
            confirm.name = "confirm-invoke";
            confirm.userData = confirmAction;
            confirm.focusable = true;
            confirm.style.height = StyleKeyword.Auto;
            confirm.style.minHeight = 46;
            confirm.style.paddingLeft = confirm.style.paddingRight = 16;
            confirm.SetEnabled(reason == "");
            Buttons(Secondary("Cancel", Close), confirm);
        }

        void IndexHeader(string title, string hint)
        {
            var row = Kit.HBox(16);
            row.Add(SheetUI.Label(title, Kit.Compact ? 28 : 34, Palette.Text, Fonts.Display));
            var paused = SheetUI.Label(hint, 17, Palette.Muted);
            paused.style.flexGrow = 1;
            row.Add(paused);
            row.Add(Secondary(Origin == "menu" ? "Back to menu" : "Close", Back));
            _content.Add(row);
        }

        void Regions()
        {
            _width = 870;
            bool compare = _screen.Map.ComparingSacrifice;
            IndexHeader("Regions", compare ? "After sacrifice · Select to inspect" : "Time paused · Select a region to inspect it");
            var s = _game.State;
            var deadlines = Notes.Deadlines(s);
            var grid = Kit.VBox(8);
            _content.Add(grid);
            Stack row = null;
            foreach (string id in GameData.RegionIds)
            {
                if (row == null || row.childCount == 2)
                {
                    row = Kit.HBox(8);
                    grid.Add(row);
                }
                var r = s.Regions[id];
                var entry = SheetUI.Button("", () => { Close(); _screen.Select(id); }, height: Kit.Compact ? 62 : 78);
                entry.name = "region-entry-" + id;
                SheetUI.Equal(entry);
                entry.style.alignItems = Align.Stretch;
                entry.style.justifyContent = Justify.Center;
                entry.style.paddingTop = entry.style.paddingBottom = 2;
                entry.style.letterSpacing = 0;
                var heading = Kit.HBox(4);
                heading.pickingMode = PickingMode.Ignore;
                var region = SheetUI.Label(GameData.Regions[id].Name, 21, Palette.Text, Fonts.BodyBold);
                region.style.flexGrow = 1;
                heading.Add(region);
                entry.Add(heading);
                string count = Format.Count(r.Population.Followers);
                string detail = r.Population.Followers <= 0 ? "No cell" : count == "1" ? "1 follower" : count + " followers";
                if (s.God.Victory.UsesRite)
                {
                    if (s.Status == "placing") detail = $"Site needs {Format.Count(Derived.SiteRequirement(r))} followers";
                    else if (r.Scattered) detail += " · Dispersed";
                    else detail += r.Site.Invested ? " · Site " + Notes.SiteState(s, r) : " · No site";
                }
                if (compare && r.Population.Followers > 0)
                {
                    var order = GameEngine.PreviewAction(s, "sacrifice", id);
                    detail = order.Ok ? Derived.SupportAfterLoss(r, order.Followers, true)
                        : Notes.Blocker(s, "sacrifice", id, order).shortText;
                }
                var summary = Kit.HBox(4);
                summary.pickingMode = PickingMode.Ignore;
                var info = SheetUI.Label(detail, 17);
                info.style.flexGrow = 1;
                summary.Add(info);
                entry.Add(summary);
                foreach (var warning in deadlines.Where(d => d.id == id))
                {
                    string tag = warning.vale ? "VALE" : Notes.ThreatTag[r.Threat.Kind];
                    var line = heading.childCount == 1 ? heading : summary;
                    line.Add(SheetUI.Label($"{tag} · {warning.months} MO", 15, Palette.Danger, Fonts.TypeBold));
                }
                row.Add(entry);
            }
        }

        void Deadlines()
        {
            var s = _game.State;
            _width = 760;
            IndexHeader("Dispatches", "Time paused · Select a threat to respond");
            var scroll = SheetUI.Scroll();
            scroll.name = "dispatch-list";
            scroll.style.maxHeight = Kit.Compact ? 285 : 480;
            var list = Kit.VBox(8);
            scroll.Add(list);
            _content.Add(scroll);
            foreach (var (id, vale, months) in Notes.Deadlines(s))
            {
                string date = Format.DateShort(s.ElapsedMonths + months);
                var button = Secondary($"{date} · {Format.Months(months)} · {Notes.Dispatch(s, id, vale)}", () =>
                {
                    Close();
                    _screen.OpenDispatch(id, vale);
                });
                button.name = vale ? "dispatch-vale" : "dispatch-" + id;
                list.Add(button);
                list.Add(SheetUI.Body(vale ? Prose.ValeRisk(s) : Prose.ThreatDescribe(s, s.Regions[id]), 16));
            }
            if (Notes.Herald(s) is (string title, int left, string stake))
            {
                var herald = SheetUI.Caption($"{Format.Months(left)} · {title}", Palette.Omen);
                herald.name = "herald";
                list.Add(herald);
                list.Add(SheetUI.Body(stake, 16));
            }
        }

        void Chronicle()
        {
            var s = _game.State;
            _width = 760;
            Title("The Chronicle");
            _content.Add(SheetUI.Body($"Seed {s.Seed} · {GameData.Difficulties[s.Difficulty].Name} · latest first", 14, Palette.Muted, Fonts.TypeBold));
            var scroll = SheetUI.Scroll();
            scroll.name = "chronicle-list";
            scroll.style.height = Kit.Compact ? 210 : 470;
            scroll.style.flexShrink = 0;
            var list = Kit.VBox(0);
            scroll.Add(list);
            _content.Add(scroll);
            foreach (var entry in s.Log.AsEnumerable().Reverse())
            {
                string classification = GameController.Classify(entry.Message);
                Color accent = classification == "threat" || classification == "loss" ? Palette.Danger : classification == "omen" ? Palette.Omen : classification == "site" || classification == "phase" ? Palette.Cult : Palette.Alpha(Palette.Text, .25f);
                var row = Kit.HBox(14);
                row.style.alignItems = Align.Stretch;
                row.style.paddingTop = row.style.paddingBottom = 7;
                var stripe = new VisualElement();
                stripe.style.backgroundColor = accent;
                stripe.style.width = 3;
                stripe.style.flexShrink = 0;
                row.Add(stripe);
                var when = SheetUI.Label(Format.DateShort(entry.Month), 13, Palette.Muted, Fonts.TypeBold);
                when.style.alignSelf = Align.Center;
                when.style.width = 80;
                when.style.flexShrink = 0;
                row.Add(when);
                var text = SheetUI.Body(Prose.Chronicle(s.God, entry.Message), 16);
                SheetUI.Equal(text);
                row.Add(text);
                list.Add(row);
            }
            if (s.Log.Count == 0) list.Add(SheetUI.Body("The world has not yet heard your name.", 17, Palette.Muted, Fonts.Italic));
            Buttons(Secondary(Origin == "menu" ? "Back to menu" : "Close", Back));
        }

        void Alignment()
        {
            var s = _game.State;
            int riteMonths = CthulhuRite.RiteMonthsFor(s);
            bool hasProcession = GameEngine.HasTalent(s, "great_procession");
            bool processionReady = hasProcession && riteMonths < Balance.FinalMonths;
            _width = 620;
            Title("The Stars Are Right", Palette.Cult);
            string intro = $"{Balance.Deadline - s.ElapsedMonths} months remain before the heavens part in {Format.Date(Balance.Deadline)}. "
                + (processionReady ? $"The Great Procession shortens the rite to {riteMonths} months. Time is paused." : "The clock stands still.");
            _content.Add(SheetUI.Body(intro, 17, Palette.Text, Fonts.Italic));
            var checks = Kit.VBox(8);
            _content.Add(checks);
            int sites = 0;
            foreach (string id in GameData.RegionIds)
            {
                var r = s.Regions[id];
                if (!r.Site.Invested) continue;
                sites++;
                checks.Add(Check(r.Site.Progress >= GameEngine.SiteMonths(s) && Derived.Supported(r) && !r.Site.Dormant, GameData.Regions[id].Name, Prose.SiteLabel(s, r)));
            }
            for (int i = sites; i < Balance.RequiredSites; i++) checks.Add(Check(false, "Unconsecrated altar", "Raise a site in a smaller realm"));
            checks.Add(Check(s.Dread >= Balance.FinalDread, "Dread", $"{Format.Count(s.Dread)} / {Balance.FinalDread}"));
            if (hasProcession)
            {
                int pub = CthulhuRite.ProcessionRegions(s);
                var procRow = Check(processionReady, "Great Procession",
                    processionReady
                        ? $"{pub} open realms — rite needs {riteMonths} months (+{Js.Num(Balance.ProcessionAwareness)} awareness/mo each, no hiding)"
                        : $"{pub} of {Balance.ProcessionPublicRegions} open realms — rite needs {riteMonths} months");
                procRow.name = "alignment-procession-check";
                checks.Add(procRow);
            }
            string reason = CthulhuRite.AwakeningReason(s);
            bool canConcede = GameEngine.CanConcede(s);
            if (canConcede)
            {
                RiteMargin margin = Forecast.Margin(s);
                _content.Add(SheetUI.Body(Notes.RiteWarningHeadline(margin) + ". " + Notes.RiteDoomedCause(s, margin), 16, Palette.Danger, Fonts.BodyBold));
            }
            else if (reason != "")
            {
                _content.Add(SheetUI.Body(Prose.AwakeningReason(s), 16, Palette.Warn, Fonts.BodyBold));
            }
            if (s.Progress is CthulhuProgress dreams) _content.Add(SheetUI.Body($"Ward {dreams.Ward}/{Deep.WardMonths} · At the breach, spend the ward to prevent a strike or risk losing altar plans.", 16, Palette.Omen));
            string beginText = processionReady ? $"Begin the Great Procession · {riteMonths} mo · 100 Dread" : "Begin the Final Rite · 100 Dread";
            var begin = Primary(beginText, () =>
            {
                Close();
                _game.Awaken();
                if (_game.State.Status == "awakening") _game.SetSpeed(1);
            });
            begin.name = "alignment-begin-rite";
            begin.SetEnabled(reason == "");
            if (canConcede)
            {
                Action openConcede = () => Open("concede");
                Button pass = Kit.Stamp("LET THE STARS PASS", openConcede, Accent.Danger);
                pass.userData = openConcede;
                pass.focusable = true;
                pass.style.height = StyleKeyword.Auto;
                pass.style.minHeight = 46;
                pass.style.paddingLeft = pass.style.paddingRight = 14;
                _content.Add(begin);
                Buttons(Secondary("Not Yet", Close), pass);
            }
            else
            {
                _content.Add(begin);
                _content.Add(Secondary("Not Yet", Close));
            }
        }

        void Concede()
        {
            var s = _game.State;
            _width = 560;
            bool rite = s.God.Victory.UsesRite;
            Title(rite ? "Let the Stars Pass" : "Concede", Palette.Danger);
            if (rite)
            {
                _content.Add(SheetUI.Caption($"{Format.Date(s.ElapsedMonths)} · Alignment closes {Format.Date(Balance.Deadline)}"));
                RiteMargin margin = Forecast.Margin(s);
                _content.Add(SheetUI.Body(Notes.RiteWarningHeadline(margin) + ".", 18, Palette.Danger, Fonts.BodyBold));
                _content.Add(SheetUI.Body(Notes.RiteDoomedCause(s, margin), 16, Palette.Text, Fonts.Italic));
                _content.Add(SheetUI.Body("Yielding now seals this chronicle in defeat and scatters the faithful before the alignment closes.", 15, Palette.Muted));
            }
            else
            {
                _content.Add(SheetUI.Caption(s.God.Victory.Title));
                _content.Add(SheetUI.Body(s.God.Victory.Goal(s), 16, Palette.Text));
                _content.Add(SheetUI.Body("Conceding now ends this chronicle in defeat.", 16, Palette.Danger));
            }
            Action confirmAction = () =>
            {
                Close();
                _game.Concede();
            };
            Button confirm = Kit.Stamp(rite ? "LET THE STARS PASS" : "CONCEDE", confirmAction, Accent.Danger);
            confirm.userData = confirmAction;
            confirm.focusable = true;
            confirm.style.height = StyleKeyword.Auto;
            confirm.style.minHeight = 46;
            confirm.style.paddingLeft = confirm.style.paddingRight = 16;
            confirm.SetEnabled(GameEngine.CanConcede(s));
            Buttons(Secondary("Keep Watching", Close), confirm);
        }

        static VisualElement Check(bool ok, string name, string detail)
        {
            var row = Kit.HBox(12);
            var mark = SheetUI.Label(ok ? "◆" : "×", ok ? 18 : 20, ok ? Palette.Cult : Palette.Danger, Fonts.BodyBold);
            mark.style.width = 18;
            mark.style.flexShrink = 0;
            row.Add(mark);
            var title = SheetUI.Label(name, 20, Palette.Text, Fonts.DisplaySc);
            title.style.width = 170;
            title.style.flexShrink = 0;
            row.Add(title);
            var text = SheetUI.Body(detail, 16, ok ? Palette.Text : Palette.Danger, Fonts.Italic);
            SheetUI.Equal(text);
            row.Add(text);
            return row;
        }

        // The chart's rose becomes the sun above R'lyeh. The compact ending keeps the whole
        // width for the record and its controls.
        void DrawRisenCity(MeshGenerationContext context)
        {
            if (Kind != "end" || _game.State?.Status != "won" || _game.State.God != OldGods.Cthulhu || Kit.Compact) return;
            Rect bounds = _backdrop.contentRect;
            float half = (bounds.width * .94f - _width) * .5f;
            float unit = Mathf.Min(half / 210, bounds.height / 480);
            if (unit <= 0) return;
            var p = context.painter2D;
            Vector2 origin = new Vector2(half, bounds.height * .69f);
            Vector2 Point(float x, float y) => origin + new Vector2(x, y) * unit;
            Color ink = Palette.CultBright;
            Color dim = Palette.Alpha(ink, .42f);
            Vector2 sun = Point(0, -166);
            for (int i = 0; i < 96; i++)
            {
                Vector2 ray = Draw2D.FromAngle(i * Mathf.PI / 48) * unit;
                Draw2D.Line(p, sun + ray * 80, sun + ray * (i % 4 == 0 ? 145 : 114), Palette.Alpha(Palette.Brass, .32f));
            }
            Map.WorldMap.DrawRose(p, sun, unit * 75, Palette.Brass, 4);
            // Tapered towers flank the gate. Short, offset lines reflect their edges in the sea.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = side * (145 - 27 * i);
                    float h = 36 + 15 * i + 25 * Mathf.Sin(4 * i + side);
                    Vector2[] tower = { Point(x - 17, 0), Point(x - 10, -h), Point(x + 8, -h - 8), Point(x + 16, 0) };
                    Draw2D.Polygon(p, tower, Palette.Desk);
                    Draw2D.Polyline(p, tower, dim, 1.5f);
                    for (int k = 1; k <= 4; k++)
                        Draw2D.Line(p, Point(x + 2 * k, -h + 6), Point(x + 3 * k, 0), dim);
                }
            }
            for (int i = 0; i < 12; i++)
            {
                float x = 91 - 6 * i;
                Draw2D.Line(p, Point(x, -4 * i), Point(-x, -4 * i), dim);
            }
            for (int i = 0; i < 4; i++)
            {
                float w = 30 - i * 4;
                var gate = new Rect(Point(-w, -95 + 4 * i), new Vector2(w * 2, 95 - 4 * i) * unit);
                Draw2D.Rect(p, gate, Palette.Desk);
                Draw2D.StrokeRect(p, gate, i == 0 ? ink : dim, 1.5f);
            }
            Draw2D.Line(p, Point(-178, 0), Point(178, 0), ink, 2);
            for (int i = 1; i < 36; i++)
            {
                float k = Mathf.Sin(i * 12.4f) * 16;
                float w = (155 - 4 * i) * (.8f + .2f * Mathf.Cos(i * 2.1f));
                Color reflection = Palette.Alpha(ink, .46f - i * .012f);
                Draw2D.Line(p, Point(k - w, i * 3), Point(k + w, i * 3), reflection);
                Draw2D.Line(p, Point(k - 12, i * 3), Point(k + 12, i * 3), Palette.Alpha(Palette.Brass, .75f - i * .02f), 2);
            }
        }

        void End()
        {
            var s = _game.State;
            bool won = s.Status == "won";
            bool aware = s.ResultCode == "world_awareness";
            bool cthulhu = s.God == OldGods.Cthulhu;
            bool conceded = s.ResultCode == "conceded";
            var story = Notes.Ending(s);
            _width = Kit.Compact ? 660 : 700;
            if (won)
            {
                _backdrop.style.backgroundColor = Palette.Alpha(Palette.Desk, .92f);
                if (cthulhu && !Kit.Compact)
                {
                    style.alignItems = Align.FlexEnd;
                    _box.style.marginRight = Length.Percent(6);
                }
                _content.Add(SheetUI.Caption(Format.Date(s.ElapsedMonths) + " · " + (cthulhu ? "R'lyeh rises" : s.God.Victory.Title), Palette.Cult));
                Title(s.God.Name + " Awakens", Palette.Cult, 60);
                if (cthulhu) _content.Add(SheetUI.Body("That is not dead which can eternal lie,\nAnd with strange aeons even death may die.", 20, Palette.Muted, Fonts.DisplayItalic));
                _content.Add(SheetUI.Body(story.Cause + " " + s.God.Ending(s), 17, Palette.Text, Fonts.Italic));
                if (!string.IsNullOrEmpty(story.Fact)) _content.Add(SheetUI.Body(story.Fact, 16, Palette.Muted, Fonts.Italic));
            }
            else
            {
                Title(aware ? "The World Knows"
                    : !s.God.Victory.UsesRite ? (conceded ? "Defeat Conceded" : "Time Has Run Out")
                    : conceded ? "The Stars Passed Unanswered" : "The Alignment Has Passed", Palette.Danger);
                _content.Add(SheetUI.Caption(Format.Date(s.ElapsedMonths)));
                _content.Add(SheetUI.Body(story.Cause, 18, Palette.Text, Fonts.BodyBold));
                if (!string.IsNullOrEmpty(story.Fact)) _content.Add(SheetUI.Body(story.Fact, 16, Palette.Muted, Fonts.Italic));
                if (story.Checks.Count > 0)
                {
                    var checks = Kit.VBox(6);
                    foreach (var check in story.Checks) checks.Add(Check(check.ok, check.name, check.detail));
                    _content.Add(checks);
                }
                if (story.Advice.Count > 0)
                {
                    _content.Add(SheetUI.Caption("For the next chronicle", Palette.Cult));
                    foreach (string line in story.Advice)
                    {
                        var row = Kit.HBox(10);
                        row.style.alignItems = Align.FlexStart;
                        row.Add(SheetUI.Label("—", 16, Palette.Cult));
                        var text = SheetUI.Body(line, 16);
                        SheetUI.Equal(text);
                        row.Add(text);
                        _content.Add(row);
                    }
                }
            }
            _content.Add(Kit.Rule(Palette.Alpha(Palette.Text, .3f), false));
            var telemetry = s.Telemetry;
            var items = new[]
            {
                ("Months", s.ElapsedMonths.ToString()), ("Faithful", Format.Count(Derived.TotalFollowers(s))),
                s.God.Victory.UsesRite ? ("Altars held", $"{Derived.ReadySites(s)} / {Balance.RequiredSites}")
                    : ("Awareness", $"{(int)Math.Floor(s.Awareness)}%"),
                ("Offered", Format.Count(telemetry.Sacrificed)), ("Lost to hunters", Format.Count(telemetry.RaidLosses)),
                ("Threats answered", Notes.Responses.Sum(id => s.ActionCounts.TryGetValue(id, out var count) ? count : 0).ToString()),
            };
            var grid = Kit.VBox(10);
            int columns = Kit.Compact ? 3 : 6;
            for (int start = 0; start < items.Length; start += columns)
            {
                var row = Kit.HBox(22);
                int column = 0;
                foreach (var item in items.Skip(start).Take(columns))
                {
                    var cell = Kit.VBox(0);
                    if (Kit.Compact) cell.style.minWidth = new[] { 84f, 126f, 134.4f }[column];
                    column++;
                    cell.Add(SheetUI.Caption(item.Item1));
                    cell.Add(SheetUI.Label(item.Item2, 22, Palette.Text, Fonts.BodyBold));
                    row.Add(cell);
                }
                grid.Add(row);
            }
            _content.Add(grid);
            _content.Add(SheetUI.Body($"Seed {s.Seed} · {GameData.Difficulties[s.Difficulty].Name}", 14, Palette.Muted, Fonts.TypeBold));
            _comment.Show(_game, _content);
            string difficulty = s.Difficulty;
            string seed = s.Seed;
            Action retry = () => { Close(); _game.Begin(difficulty, seed, s.God); };
            Action fresh = () => { Close(); _game.Abandon(); };
            if (won) Buttons(Primary("New Chronicle", fresh), Secondary("Walk this world again", retry), Secondary("Survey the Chart", Close));
            else Buttons(Primary("Walk this world again", retry), Secondary("New Chronicle", fresh), Secondary("Survey the Chart", Close));
            var links = Kit.HBox(18);
            var labLink = SheetUI.Link(HasLab ? "GTC PLAYTEST LAB & EXPORTS" : "EXPORT DATA", () => Open("playtest", "end"));
            labLink.name = "open-playtest";
            links.Add(labLink);
            _content.Add(links);
        }

        void Playtest()
        {
            _width = 650;
            Title(HasLab ? "GTC Playtest Lab" : "Export data");
            Stack column = HasLab ? new PlaytestPanel(_game) : Kit.VBox(8);
            _content.Add(column);
            if (!HasLab)
            {
                column.Add(SheetUI.Body("Keep a local copy of this run or export its statistics. Nothing is sent to GTC.", 16));
                column.Add(SheetUI.Export("Export Local Save & Playtest Record", _game.ExportPlaytestRecord));
            }
            column.Add(SheetUI.Export("Export Playtest Report", _game.ExportReport));
            if (Debug.isDebugBuild || Application.isEditor)
            {
                column.Add(SheetUI.Caption("Playtest controls · no resources granted"));
                var dev = Kit.HBox(6);
                foreach (int months in new[] { 1, 12, 120 })
                {
                    var button = SheetUI.Button($"+{months} Mo", () => { _game.DebugAdvance(months); _screen.Refresh(); }, height: 0);
                    SheetUI.Equal(button);
                    button.SetEnabled(GameEngine.IsActive(_game.State));
                    dev.Add(button);
                }
                column.Add(dev);
            }
            Buttons(Primary(Origin == "menu" ? "Back to menu" : Origin == "end" ? "Back to results" : "Close", Back));
        }
    }
}
