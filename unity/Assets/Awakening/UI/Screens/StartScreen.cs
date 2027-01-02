using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Awakening.Platform;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>The frontispiece and run setup, ported from godot/ui/start_screen.gd.</summary>
    public sealed class StartScreen : VisualElement
    {
        readonly GameController _game;
        readonly Stack _form;
        readonly TextField _seed;
        readonly Button _begin, _resume;
        readonly Stack _ruleBox, _newRun;
        readonly Button _options;
        readonly Label _ruleTitle, _ruleBody, _godTitle, _tagline, _goal;
        readonly Dictionary<string, Button> _difficulties = new Dictionary<string, Button>();
        string _difficulty = "normal";
        OldGod _god = OldGods.Cthulhu;
        VisualElement _ask;

        static float TouchHeight(float desktop) => Kit.Touch ? Mathf.Max(desktop, Kit.Physical(44f)) : desktop;

        public StartScreen(GameController game)
        {
            _game = game;
            name = "start-screen";
            Kit.Fill(this);
            style.backgroundColor = Palette.Desk;
            Add(Cover());
            var row = Kit.HBox(Kit.Compact ? 28 : 64);
            Kit.Fill(row);
            row.style.left = row.style.right = Kit.Compact ? 36 : 96;
            row.style.top = row.style.bottom = Kit.Compact ? 18 : 72;
            Add(row);
            var title = Kit.VBox(0);
            SheetUI.Equal(title);
            title.style.justifyContent = Justify.Center;
            title.Add(Kit.Body("A SECRET CHRONICLE · 1908–1926", 14, Palette.Brass, Fonts.TypeBold));
            var lines = Kit.VBox(Kit.Compact ? -16 : -30);
            var heading = SheetUI.Label("The Awakening", Kit.Compact ? 64 : 112, Palette.Lamp, Fonts.Display);
            lines.Add(heading);
            _godTitle = SheetUI.Label("", Kit.Compact ? 54 : 92, Palette.Brass, Fonts.DisplayItalic);
            lines.Add(_godTitle);
            title.Add(lines);
            // A 16:9 canvas at 200% leaves only 280 units beside the form.
            title.RegisterCallback<GeometryChangedEvent>(e =>
            {
                int size = Mathf.Clamp(Mathf.FloorToInt(e.newRect.width / 6.7f), 36, Kit.Compact ? 64 : 112);
                heading.style.fontSize = size;
                _godTitle.style.fontSize = Mathf.RoundToInt(size * .82f);
            });
            title.Add(Gap(14));
            var rule = Kit.Rule(Palette.Alpha(Palette.Brass, .7f));
            rule.style.width = Kit.Compact ? 300 : 420;
            rule.style.maxWidth = Length.Percent(100);
            title.Add(rule);
            title.Add(Gap(14));
            _tagline = Kit.Body("", Kit.Compact ? 21 : 26, Palette.LampDim, Fonts.DisplayItalic);
            title.Add(_tagline);
            title.Add(Gap(18));
            // A chart cartouche shields the objective line from the bright bathymetry curves beneath.
            var goalCard = new VisualElement { name = "goal-card", pickingMode = PickingMode.Ignore };
            goalCard.style.backgroundColor = Palette.Alpha(Palette.Desk, 0.86f);
            goalCard.style.borderLeftWidth = 2;
            goalCard.style.borderLeftColor = Palette.Alpha(Palette.Brass, 0.78f);
            goalCard.style.borderTopWidth = goalCard.style.borderRightWidth = goalCard.style.borderBottomWidth = 1;
            goalCard.style.borderTopColor = goalCard.style.borderRightColor = goalCard.style.borderBottomColor = Palette.Alpha(Palette.DeskEdge, 0.65f);
            goalCard.style.paddingLeft = 12;
            goalCard.style.paddingRight = 14;
            goalCard.style.paddingTop = 7;
            goalCard.style.paddingBottom = 8;
            goalCard.style.alignSelf = Align.FlexStart;
            goalCard.style.maxWidth = Length.Percent(100);
            _goal = Kit.Body("", 17, Palette.Lamp, Fonts.BodyBold);
            goalCard.Add(_goal);
            title.Add(goalCard);
            UpdateTitle();
            row.Add(title);

            int pad = Kit.Compact ? 18 : 32;
            var setup = Kit.Panel(Palette.Paper, Palette.DeskEdge, new Vector4(pad, pad, pad, pad), .16f);
            Kit.Frame(setup);
            setup.style.width = Kit.Compact ? 420 : 430;
            setup.style.flexShrink = 0;
            var scroll = SheetUI.Scroll();
            setup.Add(scroll);
            _form = Kit.VBox(Kit.Compact ? 8 : 14);
            scroll.Add(_form);
            row.Add(setup);
            RegisterCallback<GeometryChangedEvent>(_ => scroll.style.maxHeight = resolvedStyle.height - pad * 2 - 42);
            string lastNotice = null;
            var notice = SheetUI.Body("", 15, Palette.Warn, Fonts.BodyBold);
            notice.name = "storage-notice";
            void UpdateStorage()
            {
                string message = game.StorageNotice;
                if (string.IsNullOrEmpty(message) && !game.Blocked && game.Storage.Generation > game.Storage.SavedGeneration)
                    message = "Saving changes… Keep this window open.";
                if (message == lastNotice) return;
                lastNotice = message;
                if (string.IsNullOrEmpty(message))
                {
                    if (notice.parent != null) notice.RemoveFromHierarchy();
                }
                else
                {
                    SheetUI.SetBodyText(notice, message);
                    if (notice.parent == null) _form.Insert(0, notice);
                }
            }
            UpdateStorage();
            game.Changed += UpdateStorage;
            RegisterCallback<DetachFromPanelEvent>(_ => game.Changed -= UpdateStorage);
            // The browser can acknowledge a pending write without a session change.
            if (GameStorage.IsWeb) schedule.Execute(UpdateStorage).Every(500);
            var saved = game.State;
            bool resume = saved != null && !GameEngine.IsOver(saved);
            if (resume)
            {
                _form.Add(SheetUI.Caption(OldGods.All.Count == 1 ? "Chronicle in progress" : $"Chronicle in progress · {saved.God.Name}"));
                _form.Add(SheetUI.Label($"{Format.Date(saved.ElapsedMonths)}  ·  {GameData.Difficulties[saved.Difficulty].Name}", 22, Palette.Text, Fonts.Display));
                var runSummary = SheetUI.Body(ContinueSummary(saved), 16, Palette.Muted);
                runSummary.name = "continue-summary";
                _form.Add(runSummary);
                _resume = SheetUI.Button("Continue", () =>
                {
                    _game.Sfx.Play("paper");
                    game.ShowGame();
                }, true, TouchHeight(50));
                _form.Add(_resume);
                _form.Add(Kit.Rule());
            }
            _newRun = Kit.VBox(_form.Gap);
            if (resume && Kit.Compact)
            {
                _options = SheetUI.Button("New game options", () =>
                {
                    _game.Sfx.Play("click");
                    ShowOptions(!Kit.IsVisible(_newRun));
                }, height: TouchHeight(46));
                _form.Add(_options);
                ShowOptions(false);
            }
            _form.Add(_newRun);
            _newRun.Add(SheetUI.Caption("New game · Difficulty"));
            if (OldGods.All.Count > 1)
            {
                foreach (var god in OldGods.All)
                    _newRun.Add(SheetUI.Button(god.Name, () =>
                    {
                        _game.Sfx.Play("tab");
                        _god = god;
                        UpdateTitle();
                        Pick(_difficulty);
                    }, height: TouchHeight(42)));
            }
            var levels = Kit.HBox(0);
            foreach (string id in GameData.DifficultyIds)
            {
                var button = SheetUI.Button(GameData.Difficulties[id].Name, () =>
                {
                    _game.Sfx.Play("tab");
                    Pick(id);
                }, height: TouchHeight(42));
                button.style.fontSize = 20;
                SheetUI.Equal(button);
                _difficulties[id] = button;
                levels.Add(button);
            }
            _newRun.Add(levels);
            _ruleBox = Kit.Panel(Palette.PaperLight, Palette.PaperEdge, new Vector4(12, 8, 12, 9), 0.06f, 4);
            _ruleBox.name = "difficulty-rule";
            _ruleBox.style.borderLeftWidth = 3;
            _ruleTitle = SheetUI.Caption("");
            _ruleTitle.style.whiteSpace = WhiteSpace.Normal;
            _ruleTitle.style.height = StyleKeyword.Auto;
            _ruleBody = SheetUI.Body("", Kit.Compact ? 13 : 14, Palette.Text);
            _ruleBody.name = "difficulty-rule-text";
            Kit.SetVisible(_ruleBody, false);
            string RulesLabel(bool expanded) => Kit.Compact
                ? (expanded ? "− Hide" : "+ Rules")
                : (expanded ? "− Hide full rules" : "+ Show full rules");
            Button rules = null;
            rules = SheetUI.Link(RulesLabel(false), () =>
            {
                _game.Sfx.Play("click");
                bool show = !Kit.IsVisible(_ruleBody);
                Kit.SetVisible(_ruleBody, show);
                rules.text = RulesLabel(show);
            });
            rules.AddToClassList("aw-link--action");
            var summary = Kit.Compact ? Kit.HBox(8) : Kit.VBox(0);
            if (Kit.Compact)
            {
                SheetUI.Equal(_ruleTitle);
                rules.AddToClassList("aw-link--boxed");
                rules.style.minWidth = Kit.Touch ? Mathf.Max(82f, Kit.Physical(44f)) : 74f;
                rules.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
            else
            {
                rules.style.alignSelf = Align.FlexStart;
                rules.style.marginTop = 2;
            }
            rules.style.minHeight = TouchHeight(28);
            rules.style.fontSize = 15;
            summary.Add(_ruleTitle);
            summary.Add(rules);
            _ruleBox.Add(summary);
            _ruleBox.Add(_ruleBody);
            _newRun.Add(_ruleBox);
            _seed = SheetUI.Field("World seed (blank for random)", 40, 17);
            if (Kit.Touch) _seed.style.minHeight = TouchHeight(0);
            _seed.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    e.StopImmediatePropagation();
                    Begin();
                }
            });
            _newRun.Add(_seed);
            _begin = SheetUI.Button(resume ? "Start new game" : "Begin", Begin, !resume, TouchHeight(50));
            _newRun.Add(_begin);
            var sizes = Kit.VBox(6);
            sizes.Add(SheetUI.Caption("Interface size"));
            sizes.Add(SheetUI.SizePicker(game, Mathf.RoundToInt(TouchHeight(44))));
            // A short window can leave a single readable size: a choice of one is no choice.
            if (game.AvailableUiScales().Length > 1) _form.Add(sizes);
            if (game.Lab.Corrupt || !string.IsNullOrEmpty(game.Lab.Warning))
                _form.Add(new PlaytestPanel(game, true));
            else if (game.Lab.Configured() || game.Lab.PendingEvents() > 0)
            {
                var lab = new PlaytestPanel(game, true);
                Kit.SetVisible(lab, false);
                string LabLabel() => "GTC Playtest Lab · " + (game.Lab.Confirmed ? "Sharing on" : "Not sharing");
                Button details = null;
                details = SheetUI.Link(LabLabel(), () =>
                {
                    _game.Sfx.Play("click");
                    bool show = !Kit.IsVisible(lab);
                    Kit.SetVisible(lab, show);
                    details.text = show ? "Hide playtest details" : LabLabel();
                });
                details.AddToClassList("aw-link--action");
                details.style.alignSelf = Align.FlexStart;
                details.style.minHeight = TouchHeight(28);
                _form.Add(details);
                _form.Add(lab);
            }
            if (game.LastResult != null)
            {
                var r = game.LastResult;
                _form.Add(SheetUI.Body($"Prior chronicle: {(r.TryGetValue("won", out var won) && won is bool yes && yes ? "awakened" : "silenced")} in {Format.Date(Convert.ToInt32(r["month"]))} · seed {r["seed"]}", 15, Palette.Muted, Fonts.Italic));
            }
            if (game.Annals.EndingCount > 0)
            {
                var past = PastChronicles(game.Annals);
                Kit.SetVisible(past, false);
                string PastLabel() => $"+ Past chronicles · {game.Annals.EndingCount} of {Annals.EndingTotal} endings";
                Button open = null;
                open = SheetUI.Link(PastLabel(), () =>
                {
                    _game.Sfx.Play("click");
                    bool show = !Kit.IsVisible(past);
                    Kit.SetVisible(past, show);
                    open.text = show ? "− Hide past chronicles" : PastLabel();
                });
                open.name = "open-annals";
                open.AddToClassList("aw-link--action");
                open.style.alignSelf = Align.FlexStart;
                open.style.minHeight = TouchHeight(28);
                _form.Add(open);
                _form.Add(past);
            }
            if (!GameStorage.IsWeb && !Kit.Touch && !Application.isEditor)
                _form.Add(SheetUI.Button("Quit to desktop", () =>
                {
                    _game.Sfx.Play("click");
                    AskQuit();
                }, height: 40));
            Pick(_difficulty);
            SheetUI.LegacyNavigation(this);
            schedule.Execute(FocusForm);
            if (!Kit.Compact)
            {
                var credit = SheetUI.Label("Map: Natural Earth, public domain  ·  v" + Application.version, 13, Palette.LampDim, Fonts.TypeBold);
                credit.style.position = Position.Absolute;
                credit.style.left = 44;
                credit.style.bottom = 6;
                Add(credit);
            }
        }

        /// <summary>Endings reached and talents carried to an ending. An ending not yet reached stays a blank line.</summary>
        static Stack PastChronicles(Annals annals)
        {
            var box = Kit.VBox(Kit.Compact ? 4 : 6);
            box.name = "annals";
            void Group(string title, IReadOnlyList<string> endings)
            {
                box.Add(SheetUI.Caption($"{title} · {endings.Count(annals.HasEnding)} of {endings.Count}"));
                foreach (string id in endings)
                {
                    bool seen = annals.HasEnding(id);
                    box.Add(SheetUI.Body(seen ? Notes.EndingTitle(id) : "— Not yet recorded", 16, seen ? Palette.Text : Palette.Muted, seen ? Fonts.BodyBold : Fonts.Italic));
                }
            }
            Group("Awakenings", Annals.Awakenings);
            Group("Defeats", Annals.Defeats);
            var tree = OldGods.Cthulhu.Tree;
            box.Add(SheetUI.Caption("Talents carried to an ending"));
            foreach (var branch in tree.Branches.Values)
            {
                var talents = tree.Talents.Values.Where(t => t.Branch == branch.Id).ToList();
                var seen = talents.Where(t => annals.HasTalent(t.Id)).Select(t => t.Name).ToList();
                box.Add(SheetUI.Body($"{branch.Name} · {seen.Count} of {talents.Count}{(seen.Count == 0 ? "" : "\n" + string.Join(", ", seen))}", 15, seen.Count == 0 ? Palette.Muted : Palette.Text));
            }
            return box;
        }

        static string ContinueSummary(GameState saved)
        {
            if (saved.Status == "placing") return "Choose a region for your first cell.";
            if (saved.God.CurrentPage(saved) is Page page) return $"Decision pending · {page.Title}";
            var deadlines = Notes.Deadlines(saved);
            if (deadlines.Count > 0)
            {
                var (id, vale, months) = deadlines[0];
                return $"{Notes.Dispatch(saved, id, vale)} · {Format.Months(months)} left";
            }
            return saved.God.Victory.UsesRite
                ? Notes.RiteMarginLine(saved, Forecast.Margin(saved), Kit.Compact)
                : saved.God.Victory.Goal(saved);
        }

        void ShowOptions(bool show)
        {
            Kit.SetVisible(_newRun, show);
            _options.text = show ? "Hide new game options" : "New game options";
        }

        void UpdateTitle()
        {
            _godTitle.text = "of " + _god.Name;
            _tagline.text = _god.Victory.UsesRite ? "Bind the cult. Feed the rite. Wake the sleeper." : _god.Victory.Title;
            string deadline = Format.Date(Balance.Deadline).Replace(' ', '\u00a0');
            _goal.text = _god.Victory.UsesRite
                ? $"Prepare {Balance.RequiredSites} ritual sites.{(Kit.Compact ? "\n" : " ")}Complete the rite by {deadline}."
                : $"Complete your objective by {deadline}.";
        }

        internal void RestoreDraft(StartScreen previous)
        {
            if (_options != null && (previous._options == null || previous._newRun.style.display != DisplayStyle.None))
                ShowOptions(true);
            _god = previous._god;
            UpdateTitle();
            Pick(previous._difficulty);
            _seed.SetValueWithoutNotify(previous._seed.value);
            // A window resize may rebuild the screen while the player is deciding.
            switch (previous._ask?.name)
            {
                case "participation-sheet": AskParticipation(silent: true); break;
                case "replace-sheet" when _resume != null: AskReplace(silent: true); break;
                case "quit-sheet": AskQuit(silent: true); break;
            }
        }

        /// <summary>
        /// The chart of the sleeper, filling the window. Its closed lid holds a thread of light that
        /// swells and fades like breath; Material.uss times it, and it rests when motion is reduced.
        /// </summary>
        static VisualElement Cover()
        {
            var cover = new VisualElement { name = "cover", pickingMode = PickingMode.Ignore };
            Kit.Fill(cover);
            cover.style.overflow = Overflow.Hidden;
            var chart = new VisualElement { pickingMode = PickingMode.Ignore };
            chart.style.position = Position.Absolute;
            chart.style.backgroundImage = Kit.Art("cover");
            chart.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            cover.Add(chart);
            var ember = new VisualElement { name = "ember", pickingMode = PickingMode.Ignore };
            ember.AddToClassList("aw-ember");
            ember.style.position = Position.Absolute;
            ember.style.backgroundImage = Kit.Art("ember");
            ember.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            // The seam's place on the 1600×900 plate.
            ember.style.left = Length.Percent(39.5f);
            ember.style.top = Length.Percent(77.9f);
            ember.style.width = Length.Percent(20.6f);
            ember.style.height = Length.Percent(6.7f);
            chart.Add(ember);
            cover.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                // Small windows come in past the chart's border, so it never runs through the title, and keep the eye whole.
                Vector2 size = cover.layout.size;
                float scale = Mathf.Max(size.x / 1600f, size.y / 900f) * (Kit.Compact ? 1.1f : 1f);
                float width = 1600 * scale, height = 900 * scale;
                chart.style.width = width;
                chart.style.height = height;
                chart.style.left = (size.x - width) / 2;
                chart.style.top = Kit.Compact ? Mathf.Clamp(size.y - height * 0.935f, size.y - height, 0) : (size.y - height) / 2;
            });
            ember.schedule.Execute(() =>
            {
                if (Kit.Still) ember.RemoveFromClassList("aw-ember-low");
                else ember.ToggleInClassList("aw-ember-low");
            }).Every(3600);
            return cover;
        }

        static VisualElement Gap(int height) => new VisualElement { style = { height = height, flexShrink = 0 }, pickingMode = PickingMode.Ignore };

        void Pick(string id)
        {
            _difficulty = id;
            foreach (var entry in _difficulties)
            {
                entry.Value.EnableInClassList("aw-on", entry.Key == id);
                entry.Value.tooltip = Prose.DifficultyRule(entry.Key, _god);
            }
            DifficultyDefinition def = GameData.Difficulties[id];
            Color accent = id == "hard" ? Palette.Danger : id == "easy" ? Palette.Cult : Palette.Warn;
            _ruleBox.style.borderLeftColor = accent;
            string pace = Prose.DifficultyPace(id);
            string siteRule = _god.Victory.UsesRite ? $"{def.SiteMonths} MONTHS PER SITE · " : "";
            _ruleTitle.text = $"{def.Name.ToUpperInvariant()} · {pace}\n{siteRule}{def.TalentSlots} TALENTS";
            _ruleTitle.style.color = accent;
            SheetUI.SetBodyText(_ruleBody, _difficulties[id].tooltip);
        }

        void FocusForm() { if (_ask == null) (_resume ?? _begin).Focus(); }

        public void Begin()
        {
            if (_ask != null) return;
            if (_resume == null) StartNew();
            else AskReplace();
        }

        void AskReplace(bool silent = false)
        {
            var saved = _game.State;
            var content = OpenQuestion("replace-sheet", "Replace current game?", silent);
            content.Add(SheetUI.RunWarning(_game,
                $"Starting a new game replaces your {GameData.Difficulties[saved.Difficulty].Name} game from {Format.Date(saved.ElapsedMonths)}.",
                "You cannot undo this.", 18));
            float h = TouchHeight(52);
            var keep = SheetUI.Button("Keep current game", CancelQuestion, true, h);
            var replace = SheetUI.Button("Replace game", () =>
            {
                CloseQuestion();
                StartNew();
            }, height: h);
            replace.style.color = Palette.Danger;
            AddChoices(content, keep, replace);
        }

        void AskQuit(bool silent = false)
        {
            var content = OpenQuestion("quit-sheet", "Quit to desktop?", silent);
            if (_resume != null)
                content.Add(SheetUI.RunWarning(_game, "This closes the game.", "You can continue this run next time.", 17));
            float h = TouchHeight(46);
            AddChoices(content, SheetUI.Button("Stay", CancelQuestion, true, h),
                SheetUI.Button("Quit", () => Application.Quit(), height: h));
        }

        void StartNew()
        {
            if (_god == OldGods.Cthulhu && _game.NeedsParticipationChoice()) AskParticipation();
            else
            {
                _game.Sfx.Play("seal");
                _game.Begin(_difficulty, _seed.value, _god);
            }
        }

        public void AskParticipation() => AskParticipation(silent: false);

        void AskParticipation(bool silent)
        {
            if (_ask != null) return;
            var content = OpenQuestion("participation-sheet", "Join the playtest?", silent);
            string intro = _resume == null ? "This build is part of a GTC Playtest Lab round."
                : "Both play options replace your current game. Close to keep it.";
            content.Add(SheetUI.Body(intro + " " + PlaytestPanel.Notice, 17));
            content.Add(SheetUI.Body("Your answer is remembered on this device. Change it any time in Menu → GTC Playtest Lab.", 15, Palette.Muted));
            float h = TouchHeight(52);
            // Both ways to start share the same pressed primary material, ink and weight.
            var skip = SheetUI.Button("Play without sharing", () => Answer(false), primary: true, height: h);
            var join = SheetUI.Button("Join the playtest & play", () => Answer(true), primary: true, height: h);
            skip.style.fontSize = join.style.fontSize = 19;
            skip.style.whiteSpace = join.style.whiteSpace = WhiteSpace.Normal;
            skip.style.letterSpacing = join.style.letterSpacing = 0;
            AddChoices(content, skip, join);
        }

        Stack OpenQuestion(string id, string title, bool silent = false)
        {
            if (!silent) _game.Sfx.Play("paper");
            _ask = new VisualElement { name = id };
            Kit.Fill(_ask);
            _ask.style.backgroundColor = Palette.Alpha(Palette.Desk, .82f);
            _ask.style.alignItems = Align.Center;
            _ask.style.justifyContent = Justify.Center;
            var pad = Kit.Compact ? new Vector4(24, 18, 24, 18) : new Vector4(40, 34, 40, 34);
            var sheet = Kit.Panel(Palette.Paper, Palette.DeskEdge, pad, .16f);
            sheet.style.width = 660;
            sheet.style.maxWidth = Length.Percent(96);
            Kit.Frame(sheet);
            _ask.Add(sheet);
            var scroll = SheetUI.Scroll();
            _ask.RegisterCallback<GeometryChangedEvent>(e => scroll.style.maxHeight = e.newRect.height - pad.y * 2 - 24);
            sheet.Add(scroll);
            var content = Kit.VBox(Kit.Compact ? 10 : 16);
            scroll.Add(content);
            var head = Kit.HBox(8);
            var heading = SheetUI.Label(title, Kit.Compact ? 32 : 40, Palette.Text, Fonts.Display);
            heading.style.flexGrow = 1;
            heading.style.flexShrink = 1;
            head.Add(heading);
            head.Add(SheetUI.CloseButton(CancelQuestion));
            content.Add(head);
            content.Add(Kit.Rule(Palette.Alpha(Palette.Text, .6f)));
            Add(_ask);
            _form.SetEnabled(false);
            return content;
        }

        static void AddChoices(Stack content, Button first, Button second)
        {
            var row = Kit.HBox(12);
            row.name = "question-actions";
            SheetUI.Equal(first);
            SheetUI.Equal(second);
            row.Add(first);
            row.Add(second);
            content.Add(row);
            first.schedule.Execute(first.Focus);
        }

        void CloseQuestion()
        {
            _ask.RemoveFromHierarchy();
            _ask = null;
            _form.SetEnabled(true);
        }

        void CancelQuestion()
        {
            _game.Sfx.Play("click");
            CloseQuestion();
            schedule.Execute(FocusForm);
        }

        void Answer(bool join)
        {
            _game.Sfx.Play("seal");
            if (join) _game.SetParticipation(true);
            else _game.DeclineParticipation();
            CloseQuestion();
            _game.Begin(_difficulty, _seed.value, _god);
        }

        public void HandleKey(KeyCode key)
        {
            if (_ask != null && key == KeyCode.Escape) CancelQuestion();
            else if (_ask != null && (key == KeyCode.LeftArrow || key == KeyCode.RightArrow))
                SheetUI.HandleKey(_ask.Q("question-actions"), KeyCode.Tab);
            else SheetUI.HandleKey(_ask ?? _form, key);
        }
    }
}
