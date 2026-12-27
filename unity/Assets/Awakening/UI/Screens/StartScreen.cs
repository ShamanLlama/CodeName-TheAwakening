using System;
using System.Collections.Generic;
using Awakening.Core.Rules;
using Awakening.Platform;
using Awakening.UI.Map;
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
        static Texture2D _shadeTexture;

        public StartScreen(GameController game)
        {
            _game = game;
            name = "start-screen";
            Kit.Fill(this);
            style.backgroundColor = Palette.Desk;
            var map = new WorldMap { ShowLabels = false, pickingMode = PickingMode.Ignore };
            Kit.Fill(map);
            map.style.left = 380;
            map.style.top = map.style.bottom = 60;
            Add(map);
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            Kit.Fill(shade);
            shade.style.backgroundImage = ShadeTexture();
            shade.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            Add(shade);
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
            title.Add(Gap(22));
            _goal = Kit.Body("", 17, Palette.Lamp, Fonts.BodyBold);
            title.Add(_goal);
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
                _resume = SheetUI.Button("Continue", game.ShowGame, true, 50);
                _form.Add(_resume);
                _form.Add(Kit.Rule());
            }
            _newRun = Kit.VBox(_form.Gap);
            if (resume && Kit.Compact)
            {
                _options = SheetUI.Button("New game options", () => ShowOptions(!Kit.IsVisible(_newRun)));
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
                        _god = god;
                        UpdateTitle();
                        Pick(_difficulty);
                    }, height: 42));
            }
            var levels = Kit.HBox(0);
            foreach (string id in GameData.DifficultyIds)
            {
                var button = SheetUI.Button(GameData.Difficulties[id].Name, () => Pick(id), height: 42);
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
                ? (expanded ? "Hide" : "Rules")
                : (expanded ? "Hide full rules" : "Show full rules");
            Button rules = null;
            rules = SheetUI.Link(RulesLabel(false), () =>
            {
                bool show = !Kit.IsVisible(_ruleBody);
                Kit.SetVisible(_ruleBody, show);
                rules.text = RulesLabel(show);
            });
            var summary = Kit.Compact ? Kit.HBox(8) : Kit.VBox(0);
            if (Kit.Compact)
            {
                SheetUI.Equal(_ruleTitle);
                rules.style.minWidth = 58;
                rules.style.fontSize = 15;
                rules.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
            rules.style.minHeight = Kit.Touch ? 44 : 28;
            rules.style.fontSize = 15;
            summary.Add(_ruleTitle);
            summary.Add(rules);
            _ruleBox.Add(summary);
            _ruleBox.Add(_ruleBody);
            _newRun.Add(_ruleBox);
            _seed = SheetUI.Field("World seed (blank for random)", 40, 17);
            _seed.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    e.StopImmediatePropagation();
                    Begin();
                }
            });
            _newRun.Add(_seed);
            _begin = SheetUI.Button(resume ? "Start new game" : "Begin", Begin, !resume, 50);
            _newRun.Add(_begin);
            var sizes = Kit.VBox(6);
            sizes.Add(SheetUI.Caption("Interface size"));
            sizes.Add(SheetUI.SizePicker(game, 44));
            _form.Add(sizes);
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
                    bool show = !Kit.IsVisible(lab);
                    Kit.SetVisible(lab, show);
                    details.text = show ? "Hide playtest details" : LabLabel();
                });
                if (Kit.Touch) details.style.minHeight = 38;
                _form.Add(details);
                _form.Add(lab);
            }
            if (game.LastResult != null)
            {
                var r = game.LastResult;
                _form.Add(SheetUI.Body($"Prior chronicle: {(r.TryGetValue("won", out var won) && won is bool yes && yes ? "awakened" : "silenced")} in {Format.Date(Convert.ToInt32(r["month"]))} · seed {r["seed"]}", 15, Palette.Muted, Fonts.Italic));
            }
            if (!GameStorage.IsWeb && !Kit.Touch && !Application.isEditor)
                _form.Add(SheetUI.Button("Quit to desktop", AskQuit, height: 40));
            Pick(_difficulty);
            SheetUI.LegacyNavigation(this);
            schedule.Execute(FocusForm);
            if (!Kit.Compact)
            {
                var credit = SheetUI.Label("Map: Natural Earth, public domain  ·  v" + Application.version, 12, Palette.Alpha(Palette.LampDim, .78f), Fonts.TypeBold);
                credit.style.position = Position.Absolute;
                credit.style.left = 96;
                credit.style.bottom = 20;
                Add(credit);
            }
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
                case "participation-sheet": AskParticipation(); break;
                case "replace-sheet" when _resume != null: AskReplace(); break;
                case "quit-sheet": AskQuit(); break;
            }
        }

        static Texture2D ShadeTexture()
        {
            if (_shadeTexture != null) return _shadeTexture;
            _shadeTexture = new Texture2D(256, 1, TextureFormat.RGBA32, false)
            {
                name = "Frontispiece shade", hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
            };
            var colors = new Color[256];
            for (int i = 0; i < colors.Length; i++)
            {
                float t = i / 255f;
                float alpha = t <= .45f ? Mathf.Lerp(.98f, .85f, t / .45f) : Mathf.Lerp(.85f, .35f, (t - .45f) / .55f);
                colors[i] = Palette.Alpha(Palette.Desk, alpha);
            }
            _shadeTexture.SetPixels(colors);
            _shadeTexture.Apply(false, true);
            return _shadeTexture;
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

        void AskReplace()
        {
            var saved = _game.State;
            var content = OpenQuestion("replace-sheet", "Replace current game?");
            content.Add(SheetUI.RunWarning(_game,
                $"Starting a new game replaces your {GameData.Difficulties[saved.Difficulty].Name} game from {Format.Date(saved.ElapsedMonths)}.",
                "You cannot undo this.", 18));
            var keep = SheetUI.Button("Keep current game", CancelQuestion, true, 52);
            var replace = SheetUI.Button("Replace game", () =>
            {
                CloseQuestion();
                StartNew();
            }, height: 52);
            replace.style.color = Palette.Danger;
            AddChoices(content, keep, replace);
        }

        void AskQuit()
        {
            var content = OpenQuestion("quit-sheet", "Quit to desktop?");
            if (_resume != null)
                content.Add(SheetUI.RunWarning(_game, "This closes the game.", "You can continue this run next time.", 17));
            AddChoices(content, SheetUI.Button("Stay", CancelQuestion, true),
                SheetUI.Button("Quit", () => Application.Quit()));
        }

        void StartNew()
        {
            if (_god == OldGods.Cthulhu && _game.NeedsParticipationChoice()) AskParticipation();
            else _game.Begin(_difficulty, _seed.value, _god);
        }

        public void AskParticipation()
        {
            if (_ask != null) return;
            var content = OpenQuestion("participation-sheet", "Join the playtest?");
            string intro = _resume == null ? "This build is part of a GTC Playtest Lab round."
                : "Both play options replace your current game. Back keeps it.";
            content.Add(SheetUI.Body(intro + " " + PlaytestPanel.Notice, 17));
            content.Add(SheetUI.Body("Your answer is remembered on this device. Change it any time in Menu → GTC Playtest Lab.", 15, Palette.Muted));
            var skip = SheetUI.Button("Play without sharing", () => Answer(false), height: 52);
            var join = SheetUI.Button("Join the playtest & play", () => Answer(true), height: 52);
            AddChoices(content, skip, join);
            var back = SheetUI.Link("Back", CancelQuestion);
            back.style.minHeight = Kit.Touch ? 44 : 32;
            back.style.fontSize = 17;
            content.Add(back);
        }

        Stack OpenQuestion(string id, string title)
        {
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
            content.Add(SheetUI.Label(title, Kit.Compact ? 32 : 40, Palette.Text, Fonts.Display));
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
            CloseQuestion();
            schedule.Execute(FocusForm);
        }

        void Answer(bool join)
        {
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
