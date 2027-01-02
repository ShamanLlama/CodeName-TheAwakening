using System;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Framed modal documents, ported from godot/ui/dialogs.gd.</summary>
    public sealed class Dialogs : VisualElement
    {
        readonly GameController _game;
        readonly GameScreen _screen;
        readonly Stack _box, _content, _spread, _header, _footer;
        readonly ScrollView _scroll;
        readonly ScrollVeil _scrollCue;
        readonly VisualElement _backdrop;
        readonly Button _resumePage;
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
            _resumePage = SheetUI.Button("", Back, true);
            _resumePage.name = "resume-page";
            _resumePage.style.position = Position.Absolute;
            _resumePage.style.top = 14;
            if (Kit.Touch) _resumePage.style.minHeight = Kit.Physical(44);
            Add(_resumePage);
            _scroll = SheetUI.Scroll();
            _spread = Kit.HBox(0);
            _spread.style.flexShrink = 1;
            _spread.style.minHeight = 0;
            _header = Kit.HBox(12);
            _box.Add(_header);
            _box.Add(_spread);
            _footer = Kit.VBox(Kit.Compact ? 4 : 10);
            _box.Add(_footer);
            var scrollHost = new VisualElement { name = "sheet-scroll-host" };
            SheetUI.Equal(scrollHost);
            scrollHost.style.alignSelf = Align.Stretch;
            scrollHost.style.flexShrink = 1;
            scrollHost.style.minHeight = 0;
            _scroll.style.flexGrow = 1;
            _scroll.style.minHeight = 0;
            scrollHost.Add(_scroll);
            _scrollCue = AttachScrollCue(scrollHost, _scroll);
            _spread.Add(scrollHost);
            _content = Kit.VBox(Kit.Compact ? 12 : 16);
            _content.focusable = true;
            _scroll.Add(_content);
            RegisterCallback<GeometryChangedEvent>(_ => Fit());
            SheetUI.LegacyNavigation(this);
            Kit.SetVisible(this, false);
        }

        /// <summary>Paper wash and ruled cue along the lower edge of a scrolling sheet while more lines remain below.</summary>
        sealed class ScrollVeil : VisualElement
        {
            public Action Sync;
            readonly Label _cue;

            public ScrollVeil()
            {
                name = "scroll-more-cue";
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = 0;
                style.right = Kit.Touch ? 14 : 8;
                style.bottom = 0;
                style.height = Kit.Compact ? 34 : 36;
                style.alignItems = Align.Center;
                style.justifyContent = Justify.FlexEnd;
                style.paddingBottom = 1;
                _cue = Kit.Label("↓ MORE", 12, Palette.Muted, Fonts.TypeBold);
                _cue.pickingMode = PickingMode.Ignore;
                _cue.style.unityTextAlign = TextAnchor.MiddleCenter;
                Add(_cue);
                Kit.SetVisible(this, false);
                generateVisualContent += Draw;
            }

            void Draw(MeshGenerationContext context)
            {
                Rect r = contentRect;
                if (r.width <= 0 || r.height <= 0) return;
                Painter2D p = context.painter2D;
                float cueH = _cue.layout.height > 0 ? _cue.layout.height + 2f : 16f;
                float fadeH = Mathf.Max(10f, r.height - cueH);
                const int bands = 12;
                float bandH = fadeH / bands;
                for (int i = 0; i < bands; i++)
                {
                    float t = (i + 1f) / bands;
                    Draw2D.Rect(p, new Rect(0, i * bandH, r.width, bandH + 0.6f), Palette.Alpha(Palette.Paper, t * t));
                }
                // Solid paper band under the cue so clipped half-lines never bleed through the label.
                // Two pixels past the edge: padding and rounding left a sliver of letters below it.
                Draw2D.Rect(p, new Rect(0, fadeH, r.width, layout.height + 2f - fadeH), Palette.Paper);
                float cueW = _cue.layout.width > 0 ? _cue.layout.width : 58f;
                float gap = cueW * 0.5f + 10f;
                float cx = r.width * 0.5f;
                float ruleY = r.height - cueH * 0.5f;
                Color rule = Palette.Alpha(Palette.PaperEdge, 0.72f);
                if (cx - gap > 2f) Draw2D.Rect(p, new Rect(0, ruleY, cx - gap, 1f), rule);
                if (cx + gap < r.width - 2f) Draw2D.Rect(p, new Rect(cx + gap, ruleY, r.width - (cx + gap), 1f), rule);
            }
        }

        static ScrollVeil AttachScrollCue(VisualElement host, ScrollView scroll)
        {
            var veil = new ScrollVeil();
            host.Add(veil);
            void Sync()
            {
                float contentH = scroll.contentContainer.layout.height;
                float viewH = scroll.contentViewport.layout.height;
                float max = scroll.verticalScroller.highValue;
                bool hasMore = contentH > viewH + 2f && max > 1f && scroll.scrollOffset.y < max - 2f;
                Kit.SetVisible(veil, hasMore);
            }
            scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Sync());
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Sync());
            scroll.verticalScroller.valueChanged += _ => Sync();
            veil.Sync = Sync;
            return veil;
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
            string review = previous._screen.Panel.HeldDispatch;
            if (review != "" && _screen.Panel.Shown) _screen.Panel.HoldDispatch(review);
            if (kind == "") Close();
            else Open(kind, origin);
        }

        public void Open(string kind, string origin = "", string focus = "")
        {
            if (kind == "alignment" && !_game.State.God.Victory.UsesRite) return;
            // A discovery can arrive on the same closing as alignment. Resolve it before offering the rite.
            if (kind == "alignment" && _game.State.God.CurrentPage(_game.State) != null) kind = "story";
            if (kind == "inquiry" && (!Notes.HasInquiry(_game.State) || !GameEngine.IsActive(_game.State))) return;
            if (kind == "invoke" && !_game.State.God.Tree.IsInvokable(_invokeTalentId))
            {
                _invokeTalentId = _game.State.God.Tree.InvokableTalentIds.FirstOrDefault(id => GameEngine.InvokeReason(_game.State, id) == "");
                if (_invokeTalentId == null) return;
            }
            // Changing sheets is still one pause. Only the last exit releases the clock.
            if (!IsOpen) _game.Hold();
            else ResetEntrance();
            if (Kind != kind && kind != "end") _game.Sfx.Play("paper");
            Kind = kind;
            Origin = origin;
            Kit.SetVisible(_resumePage, false);
            Kit.SetVisible(_backdrop, true);
            Kit.SetVisible(_box, true);
            _content.Clear();
            _header.Clear();
            _header.style.borderBottomWidth = 0;
            _header.style.paddingBottom = 0;
            _footer.Clear();
            // Let the slip's shadow end inside the viewport so it cannot create a scrollbar.
            bool gutter = kind == "talents" || kind == "doctrine" || kind == "story" || kind == "end" && Kit.Compact;
            _content.style.paddingBottom = _content.style.paddingLeft = kind == "invoke" ? 14 : 0;
            _content.style.paddingRight = kind == "invoke" ? 14 : gutter ? 10 : 0;
            _content.Gap = Kit.Compact ? (kind == "end" || kind == "talents" ? 5 : 12) : 16;
            if (_spread.childCount > 1) _spread.RemoveAt(0);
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
                case "inquiry": Inquiry(); break;
                case "regions": Regions(); break;
                case "chronicle": Chronicle(); break;
                case "guide": Guide(); break;
                case "alignment": Alignment(); break;
                case "concede": Concede(); break;
                case "end": End(); break;
                case "playtest": Playtest(); break;
            }
            _header.Add(SheetUI.CloseButton(Back));
            _header.style.marginBottom = Kit.Compact ? 7 : 12;
            _footer.style.marginTop = _footer.childCount == 0 ? 0 : Kit.Compact ? 8 : 14;
            if (kind == "story") _header.Q<IconButton>().tooltip = "Consult the chart · Time stays paused  (Esc)";
            if (kind == "story" || kind == "alignment") _entrance = Land(_box);
            Kit.SetVisible(this, true);
            _screen.SetModalOpen(true);
            Fit();
            _scroll.scrollOffset = Vector2.zero;
            _scrollCue.Sync();
            schedule.Execute(() =>
            {
                if (!IsOpen) return;
                Fit();
                _scrollCue.Sync();
                if (Kind == "power" || Kind == "invoke" || Kind == "abandon" || Kind == "concede")
                    _header.Q<IconButton>("close").Focus();
                else if (focus != "" && _box.Q<Button>(focus) is Button previous) previous.Focus();
                else if (Automatic) _content.Focus();
                else if (Kind == "settings" || Kind == "regions") SheetUI.FocusFirst(_content);
                else if (Kind == "talents") FocusBranch();
                else SheetUI.FocusFirst(_box);
                if (Kind == "end") Enter();
            });
        }

        void Illustrate(string name)
        {
            if (Kit.Compact || name == "") return;
            var plate = Plates.Print(name, 286, Palette.Text);
            plate.style.marginLeft = 6;
            plate.style.marginRight = 36;
            plate.style.marginTop = plate.style.marginBottom = 8;
            plate.style.alignSelf = Align.FlexStart;
            _spread.Insert(0, plate);
            _width += 328;
        }

        void Fit()
        {
            float width = resolvedStyle.width;
            float height = resolvedStyle.height;
            if (float.IsNaN(width) || width <= 0) return;
            _box.style.width = Mathf.Min(_width, width - 32);
            _box.style.maxHeight = height - 26;
        }

        void ResetEntrance()
        {
            _entrance?.Pause();
            _box.style.top = StyleKeyword.Null;
            _box.style.opacity = 1;
            _box.style.scale = new Scale(Vector3.one);
        }

        void Back()
        {
            // The player may consult the chart, but a pending story must never advance the clock.
            if (Kind == "story")
            {
                bool fold = _box.style.display != DisplayStyle.None;
                Kit.SetVisible(_box, !fold);
                Kit.SetVisible(_backdrop, !fold);
                Kit.SetVisible(_resumePage, fold);
                _game.Sfx.Play(fold ? "click" : "paper");
                if (fold) _resumePage.Focus();
                else _content.Focus();
                return;
            }
            if (Kind == "guide" && !_game.TutorialComplete) _game.CompleteTutorial();
            if (Origin == "") _game.Sfx.Play("click");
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
            _screen.Panel.ShowHold();
            _content.Clear();
            _header.Clear();
            _footer.Clear();
            _game.Release();
        }

        // A page can arrive between deciding to pause and pressing Space.
        bool Automatic => Kind == "story" || Kind == "alignment" || Kind == "end";

        public bool HandleKey(KeyCode key)
        {
            if (Automatic && key == KeyCode.Space) return true;
            if (key == KeyCode.Escape)
            {
                Back();
                return true;
            }
            if (_box.style.display == DisplayStyle.None)
            {
                if (key == KeyCode.Return || key == KeyCode.KeypadEnter) Back();
                return true;
            }
            if (key == KeyCode.PageUp || key == KeyCode.PageDown)
            {
                var scroll = _content.Q<ScrollView>() ?? _scroll;
                float page = scroll.contentViewport.layout.height * .8f;
                scroll.verticalScroller.value += key == KeyCode.PageDown ? page : -page;
                return true;
            }
            return SheetUI.HandleKey(_box, key);
        }

        internal static IVisualElementScheduledItem Land(VisualElement paper)
        {
            if (Kit.Still) return null;
            float start = Time.unscaledTime;
            // Keep the arrival independent of the clipping’s hover translation.
            paper.style.top = -16;
            paper.style.opacity = .65f;
            IVisualElementScheduledItem arrival = null;
            arrival = paper.schedule.Execute(() =>
            {
                float left = Kit.Still ? 0 : Mathf.Clamp01(1 - (Time.unscaledTime - start) / .22f);
                paper.style.top = -16 * left * left;
                paper.style.opacity = 1 - .35f * left;
                if (left == 0)
                {
                    paper.style.top = StyleKeyword.Null;
                    arrival.Pause();
                }
            }).Every(16);
            return arrival;
        }

        void Enter()
        {
            if (Kit.Still) return;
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
            var title = Kit.Body(text, Kit.Compact ? Mathf.RoundToInt(size * .8f) : size, color ?? Palette.Text, Fonts.Display);
            SheetUI.Equal(title);
            _header.Add(title);
            _header.style.borderBottomWidth = 1;
            _header.style.borderBottomColor = Palette.Alpha(color ?? Palette.Text, .55f);
            _header.style.paddingBottom = 4;
        }

        void Buttons(params Button[] buttons)
        {
            var row = Kit.HBox(10);
            foreach (var button in buttons)
            {
                button.AddToClassList("aw-sheet-action");
                if (Kit.Touch) button.style.minHeight = Kit.Physical(44);
                button.style.flexGrow = 1;
                row.Add(button);
            }
            _footer.Add(row);
        }

        Button Primary(string text, Action press) => SheetUI.Button(text, press, true);
        Button Secondary(string text, Action press) => SheetUI.Button(text, press);

        void Power()
        {
            var p = GameEngine.PreviewAction(_game.State, _power, _target);
            string region = GameData.Regions[_target].Name;
            string order = Prose.ActionName(_game.State.God, _power);
            Title(_power == "sacrifice" ? $"{order} · {region}" : order, Palette.Omen, 32);
            if (_power != "sacrifice") _content.Add(SheetUI.Caption(region));
            bool list = _power == "yield_names";
            if (_power == "sacrifice")
            {
                _content.Add(ChoiceRow.Sacrifice(_game.State, _target, p));
                int months = _game.State.God == OldGods.Cthulhu ? CthulhuRite.DreamMonths(_game.State, _target) : 0;
                if (months > 0)
                    _content.Add(SheetUI.Body($"The dream advances the rite by {Format.Months(months)}.", 16, Palette.Omen));
            }
            else _content.Add(SheetUI.Body(list ? p.Effect : Prose.ActionEffect(_game.State, _power, _target, p), 18, Palette.Text));
            if (_power == "sabotage") _content.Add(SheetUI.Body(RaceForecast(_game.State), 16, Palette.Omen));
            string risk = Prose.ActionRisk(_game.State, _power, _target, p);
            if (risk != "") _content.Add(SheetUI.Body(risk, 17, Palette.Danger));
            string verb = list ? "Submit list" : _power == "sacrifice" ? "Sacrifice" : "Invoke";
            var confirm = Primary(verb + " · " + ChoiceRow.Price(_game.State, _power, p), () =>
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
            Buttons(confirm);
        }

        void Census()
        {
            var s = _game.State;
            _width = 700;
            Illustrate("census");
            Title("Forty names", Palette.Text, 32);
            _content.Add(SheetUI.Body($"Choose a congregation to review its list. Each must keep {Balance.FleshKeep} faithful. No Dread or Madness is gained.", 17));
            var register = Kit.HBox(8);
            register.style.borderTopWidth = register.style.borderBottomWidth = 1;
            register.style.borderTopColor = register.style.borderBottomColor = Palette.Alpha(Palette.Text, .45f);
            register.style.paddingTop = register.style.paddingBottom = 3;
            register.style.paddingLeft = register.style.paddingRight = 12;
            register.Add(Kit.Caption($"Register of the missing · {Format.Date(s.ElapsedMonths)}", Palette.Text));
            register.Add(Kit.Spacer());
            register.Add(Kit.Caption("Names struck out", Palette.Text));
            _content.Add(register);
            foreach (string id in GameData.RegionIds.Where(id => Derived.Present(s.Regions[id])))
            {
                var p = GameEngine.PreviewAction(s, "yield_names", id);
                var row = new ChoiceRow(GameData.Regions[id].Name, ChoiceRow.Price(s, "yield_names", p), p.Ok, () =>
                {
                    _power = "yield_names";
                    _target = id;
                    Open("power", "census");
                }) { name = "list-" + id };
                AddTerms(row, s, "yield_names", id, p);
                _content.Add(row);
            }
        }

        void Story()
        {
            var s = _game.State;
            var page = s.God.CurrentPage(s);
            _resumePage.text = $"Return to {page.Title} · Time held";
            _width = Kit.Compact ? 1160 : 720;
            Illustrate(page.Id switch
            {
                "pact" or "painter" or "census" => page.Id,
                "sleepless_ward" => "ward",
                "relic" => "vale",
                "revelation" => "sleeper",
                "translation" => "pact",
                "thirteenth_visitor" => "visitor",
                _ => ""
            });
            var brief = Kit.VBox(Kit.Compact ? 8 : 12);
            var options = Kit.VBox(Kit.Compact ? 3 : 8);
            var columns = Kit.Compact ? Kit.HBox(18) : Kit.VBox(12);
            if (Kit.Compact)
            {
                columns.style.alignItems = Align.FlexStart;
                brief.style.width = Length.Percent(31);
                SheetUI.Equal(options);
            }
            columns.Add(brief);
            columns.Add(options);
            _content.Add(columns);
            var date = Kit.Body($"{Format.Date(s.ElapsedMonths)} · {GameData.Regions[page.Region].Name} · Time held".ToUpperInvariant(), 14, Palette.Omen, Fonts.TypeBold);
            SheetUI.Equal(date);
            _header.Add(date);
            brief.Add(Kit.Body(page.Title, Kit.Compact ? 28 : 35, Palette.Text, Fonts.Display));
            brief.Add(Kit.Rule());
            brief.Add(Kit.Body(page.Text, Kit.Compact ? 17 : 19, Palette.Text, Fonts.Italic));
            brief.Add(Kit.Body($"{Format.Count(s.Influence)} INF  ·  {Format.Count(s.Dread)} DREAD  ·  {Math.Floor(s.Awareness)}% AWARENESS", 13, Palette.Muted, Fonts.TypeBold));
            // Several answers are paid with this cell's faithful, and an altar here falls below its support.
            RegionState cell = s.Regions[page.Region];
            if (cell.Population.Followers > 0)
                brief.Add(Kit.Body($"{GameData.Regions[page.Region].Name} · {Format.Count(cell.Population.Followers)} faithful · altar needs {Format.Count(Derived.SiteRequirement(cell))}".ToUpperInvariant(), 13, Palette.Muted, Fonts.TypeBold));
            foreach (string action in page.Choices)
            {
                if (s.God == OldGods.Cthulhu && action == "veil_dream")
                {
                    foreach (string id in s.Cthulhu().RiteSites.Where(id => s.Regions[id].Site.Invested))
                        Offer(action, id, "Veil " + GameData.Regions[id].Name);
                }
                else Offer(action, page.Region, Prose.ActionName(s.God, action));
            }

            void Offer(string action, string region, string title)
            {
                var p = GameEngine.PreviewAction(s, action, region);
                bool lists = action == "yield_names" && GameData.RegionIds.Any(id =>
                    id != region && GameEngine.PreviewAction(s, action, id).Ok);
                string price = ChoiceRow.Price(s, action, p);
                var row = new ChoiceRow(lists ? "Compare lists" : title, price, lists || p.Ok, () =>
                {
                    if (lists) { Open("census", "story"); return; }
                    Close();
                    _game.Act(action, region);
                    if (_game.State.Status == "alignment") Open("alignment");
                });
                row.name = "decision-" + action + (action == "veil_dream" ? "-" + region : "");
                if (lists) row.Fact("Terms", $"Choose which cell loses {Balance.CensusFollowers} faithful. A cell outside {GameData.Regions[region].Name} also gains up to +{Js.Num(Balance.CensusTransferExposure)} Exposure.");
                else AddTerms(row, s, action, region, p);
                options.Add(row);
            }
        }

        static void AddTerms(ChoiceRow row, GameState s, string action, string region, ActionPreview p)
        {
            var (effect, risk) = Notes.PageTerms(s, action, p.Effect);
            if (action == "yield_altar") row.Fact("Loss", effect, Palette.Danger);
            else row.Fact("Effect", effect);
            if (action == "veil_dream" || action == "refuse_both") row.Fact("Terms", risk);
            else row.Fact(action == "yield_altar" ? "Risk" : "Loss", risk, Palette.Danger);
            string reason = action == "ward" ? $"{Deep.WardMonths - s.Cthulhu().Ward} months of ward still needed." : p.Reason;
            row.Blocker(s, region, p, reason, Balance.FleshKeep);
        }

        void Guide()
        {
            var s = _game.State;
            var victory = s.God.Victory;
            _width = Kit.Compact ? 940 : 660;
            Title(victory.UsesRite ? "How the Sleeper Wakes" : $"How to awaken {s.God.Name}", size: 36);
            var steps = new[]
            {
                ("Establish your cult", $"Plant a cell to earn Influence each month. Open Cult in a neighboring region to seed the next cell. Past {Balance.QuietCells}, each new cell adds world awareness."),
                victory.UsesRite ? ("Prepare three sites", $"In Rites, sacrifice {Balance.SacrificeFollowers} followers for {GameEngine.SacrificeDread(s)} Dread. Fund each altar and keep 25% local support for {Format.Months(GameEngine.SiteMonths(s))}.")
                    : (victory.Title, victory.Goal(s)),
                ("Avoid discovery", "Exposure attracts local threats. Open a dispatch to respond. At 100% world awareness, the cult falls."),
                victory.UsesRite ? ("Wake the Sleeper", $"From {Format.Date(Balance.PreparationMonths)}, spend {Balance.FinalDread} Dread and hold three ready sites for {CthulhuRite.MonthsToHold(s)} months. Finish by {Format.Date(Balance.Deadline)}.")
                    : ("Watch the calendar", $"Complete your objective by {Format.Date(Balance.Deadline)}."),
            };
            Stack pair = null;
            for (int i = 0; i < steps.Length; i++)
            {
                var row = Kit.HBox(Kit.Compact ? 8 : 16);
                row.style.alignItems = Align.Stretch;
                var number = SheetUI.Label(new[] { "I", "II", "III", "IV" }[i], Kit.Compact ? 23 : 28, Palette.Cult, Fonts.Display);
                number.style.width = Kit.Compact ? 34 : 44;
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
            if (s.Progress is CthulhuProgress campaign && !campaign.Legacy)
                more.Add(SheetUI.Body("Open the lodges’ dossier from the dispatches to track Vale’s clues. Crossed rings mark containment circles. Select one to see its progress and review Deep orders.", 16));
            if (!Kit.Touch)
            {
                more.Add(Keys());
                if (victory.UsesRite)
                    more.Add(SheetUI.Body("Tab to a site and press Enter to pin its report. Tab to Open Rites to inspect the region, or Forecast to read the timetable.", 16));
            }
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
            if (!_game.TutorialComplete) Buttons(Primary(s.Status == "placing" ? "Choose a region" : "Back to map", Back));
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
            var resume = Primary(_game.State.Speed == 0 || over || _game.State.Status == "placing" ? "Back to map" : "Resume", Back);
            resume.style.paddingLeft = resume.style.paddingRight = 12;
            resume.style.paddingTop = resume.style.paddingBottom = 7;
            resume.style.fontSize = 19;
            row.Add(Section("Regions", "regions"));
            row.Add(Section("Chronicle", "chronicle"));
            column.Add(row);
            if (!over && Notes.HasInquiry(_game.State))
            {
                var dossier = Kit.HBox(8);
                dossier.Add(Section("The lodges’ dossier", "inquiry"));
                column.Add(dossier);
            }
            row = Kit.HBox(8);
            row.Add(Section("Settings", "settings"));
            row.Add(Section("How to Play", "guide"));
            column.Add(row);
            row = Kit.HBox(8);
            var title = Secondary("Return to title", () => { Close(); _game.ShowStart(); });
            SheetUI.Equal(title);
            row.Add(title);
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
            Buttons(resume);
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
            Action confirm = () => { Close(); _game.Abandon(); };
            var abandon = Kit.Stamp("CONFIRM ABANDON", confirm, Accent.Danger);
            abandon.userData = confirm;
            abandon.focusable = true;
            abandon.style.height = Kit.Touch ? 52 : 44;
            abandon.style.fontSize = Kit.Touch ? 18 : 16;
            Buttons(abandon);
        }

        void Settings()
        {
            _width = 530;
            Title("Settings", size: 34);
            var column = Kit.VBox(Kit.Compact ? 4 : 8);
            _content.Add(column);
            float target = Kit.Touch ? Kit.Physical(44) : 40;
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
            slider.RegisterCallback<PointerUpEvent>(_ => _game.Sfx.Play("click"));
            toggle = SheetUI.Button(_game.Settings.Muted ? "Sound Off" : "Sound On", () =>
            {
                _game.SetAudio(!_game.Settings.Muted, slider.value);
                _game.Sfx.Play("click");
                toggle.text = _game.Settings.Muted ? "Sound Off" : "Sound On";
            }, height: target);
            toggle.style.minWidth = 130;
            sound.Add(toggle);
            sound.Add(slider);
            column.Add(sound);
            if (_game.AvailableUiScales().Length > 1)
            {
                column.Add(SheetUI.Caption("Interface size"));
                column.Add(SheetUI.SizePicker(_game, 40));
            }
            column.Add(SheetUI.Caption("Motion"));
            var motion = Kit.HBox(0);
            foreach (bool reduced in new[] { false, true })
            {
                Button option = null;
                option = SheetUI.Button(reduced ? "Reduced" : "Full", () =>
                {
                    _game.SetReducedMotion(reduced);
                    _game.Sfx.Play("click");
                    foreach (var child in motion.Children()) child.EnableInClassList("aw-on", child == option);
                }, height: target);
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
                    _game.Sfx.Play("click");
                    foreach (var child in goals.Children()) child.EnableInClassList("aw-on", child == option);
                }, height: target);
                option.EnableInClassList("aw-on", _game.Settings.HideGoals == hidden);
                SheetUI.Equal(option);
                goals.Add(option);
            }
            column.Add(goals);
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
            Row("Tab  /  Shift+Tab", "Cycle regions and desk controls");
            Row("Left  /  Right", "Change file tab");
            Row("Up  /  Down  /  Enter", "Select and use an order or stamp");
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
            Title("Seals of the Cult", size: Kit.Compact ? 31 : 36);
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

            if (Kit.Compact)
            {
                string next = nextMonth < 0 ? "" : $" · NEXT {Format.Date(nextMonth).ToUpperInvariant()}";
                string offer = taken >= total ? "" : $" · {cost} INF ({Format.Count(s.Influence)} HELD) · PERMANENT";
                var line = Kit.Body($"{taken}/{total} SEALS · {unused} AVAILABLE{next}{offer}", 14, unused > 0 ? Palette.Cult : Palette.Text, Fonts.TypeBold);
                line.name = "talent-seals-summary";
                _content.Add(line);
            }
            else
            {
                var sealsBar = Kit.Panel(Palette.PaperLight, unused > 0 ? Palette.Cult : Palette.PaperEdge, new Vector4(14, 10, 14, 10), 0.08f, 4);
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
                            ? $"Seal {i + 1} ({Format.Date(sealMonth)}): available."
                            : $"Seal {i + 1}: available in {Format.Date(sealMonth)} (in {Format.Months(sealMonth - s.ElapsedMonths)}).";
                    pips.Add(pip);
                }
                topLine.Add(pips);

                var summary = Kit.Label($"{taken}/{total} SEALS TAKEN  ·  {unused} AVAILABLE", 14, unused > 0 ? Palette.Cult : Palette.Text, Fonts.TypeBold);
                summary.name = "talent-seals-summary";
                topLine.Add(summary);

                string timingText = nextMonth >= 0
                    ? $"·  NEXT SEAL {Format.Date(nextMonth).ToUpperInvariant()} (IN {nextMonth - s.ElapsedMonths} MO)"
                    : taken >= total ? "·  ALL TAKEN" : "·  NO MORE SEALS DUE";
                var timing = Kit.Label(timingText, 14, Palette.Muted, Fonts.TypeBold);
                timing.name = "talent-next-seal";
                topLine.Add(timing);
                sealsBar.Add(topLine);

                if (taken < total)
                {
                    string price = $"Next talent · {cost} INF ({Format.Count(s.Influence)} in hand). Each choice is permanent.";
                    sealsBar.Add(Kit.Body(price, 15, unused > 0 && s.Influence < cost ? Palette.Warn : Palette.Text));
                }
                _content.Add(sealsBar);
            }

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
                        if (_talentBranch == id) return;
                        _talentBranch = id;
                        _game.Sfx.Play("tab");
                        BuildTalents();
                        FocusBranch();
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
                    Fonts.Apply(tab, Fonts.BodyBold);
                    tab.style.fontSize = 21;
                    tab.style.minHeight = Kit.Touch ? Kit.Physical(44) : 40;
                    tab.style.whiteSpace = WhiteSpace.Normal;
                    SheetUI.Equal(tab);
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
        }

        void FocusBranch()
        {
            var tab = _content.Q<Button>("talent-tab-" + _talentBranch);
            if (tab != null) tab.Focus();
            else (_content.Q(className: "aw-talent-card") ?? _content).Focus();
        }

        void TakeTalent(string talentId)
        {
            _game.TakeTalent(talentId);
            if (GameEngine.IsOver(_game.State)) return;
            BuildTalents();
            FocusBranch();
        }

        void InvokeConfirm()
        {
            var s = _game.State;
            string talentId = _invokeTalentId;
            TalentDefinition t = s.God.Tree.Talents[talentId];
            string reason = GameEngine.InvokeReason(s, talentId);
            string risk = Prose.InvokeRisk(s, talentId);
            _width = 660;
            Title(t.Name, Palette.Omen);
            _content.Add(SheetUI.Caption("ONE-TIME CAPSTONE", Palette.Omen));

            var effectBox = Kit.Panel(Palette.PaperLight, Palette.Cult, new Vector4(12, 9, 12, 10), 0.06f, 3);
            effectBox.style.borderLeftWidth = 4;
            effectBox.Add(SheetUI.Caption("IMMEDIATE EFFECT", Palette.Cult));
            effectBox.Add(Kit.Body(Prose.InvokeEffect(s, t), 17, Palette.Text, Fonts.BodyBold));
            _content.Add(effectBox);

            var riskBox = Kit.Panel(Palette.PaperLight, Palette.Danger, new Vector4(12, 9, 12, 10), 0.06f, 3);
            riskBox.name = "invoke-risk-box";
            riskBox.style.backgroundColor = Palette.Alpha(Palette.Danger, 0.10f);
            riskBox.style.borderLeftWidth = 4;
            riskBox.Add(SheetUI.Caption(t.Id == "world_forgets" ? "THE PRICE OF OBLIVION" : "THE PRICE", Palette.Danger));
            var riskLabel = Kit.Body(risk, 17, Palette.Danger, Fonts.BodyBold);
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
            Buttons(confirm);
        }

        void IndexHeader(string title, string hint)
        {
            Title(title, size: 34);
            _header.Add(Kit.Body(hint, 17, Palette.Muted));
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
                bool active = Derived.Present(r);
                if (active)
                {
                    entry.AddToClassList("aw-active-cell");
                    heading.Add(Kit.Label("◆", 16, Palette.Cult, Fonts.BodyBold));
                }
                var region = SheetUI.Label(GameData.Regions[id].Name, 21, active ? Palette.Cult : Palette.Text, Fonts.BodyBold);
                region.style.flexGrow = 1;
                heading.Add(region);
                entry.Add(heading);
                string count = Format.Count(r.Population.Followers);
                string detail = r.Population.Followers <= 0 ? "No cell" : count == "1" ? "1 follower" : count + " followers";
                if (s.God.Victory.UsesRite)
                {
                    if (s.Status == "placing") detail = $"Site needs {Format.Count(Derived.SiteRequirement(r))} followers";
                    else
                    {
                        // A cell without an altar is judged by how near it is to holding one.
                        if (!r.Site.Invested && r.Population.Followers > 0)
                            detail = $"{count}/{Format.Count(Derived.SiteRequirement(r))} followers for an altar";
                        if (r.Scattered) detail += " · Dispersed";
                        else if (r.Site.Invested) detail += " · Site " + Notes.SiteState(s, r);
                        else if (r.Population.Followers <= 0) detail += " · No site";
                    }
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
                    var line = heading.childCount == (active ? 2 : 1) ? heading : summary;
                    line.Add(SheetUI.Label($"{tag} · {warning.months} MO", 15, Palette.Danger, Fonts.TypeBold));
                }
                row.Add(entry);
            }
        }

        static string RaceForecast(GameState s)
        {
            var rite = Forecast.Rite(s);
            string chant = rite.Started && rite.Blockers.Count > 0 ? "Rite halted · restore three altars."
                : !rite.Started && CthulhuRite.AwakeningReason(s) != "" ? Prose.AwakeningReason(s)
                : $"Awakening in {Math.Max(1, rite.Required - rite.Progress)} mo if {(rite.Started ? "the altars hold" : "you begin now and hold")}.";
            return Containment.Report(s) + "\n" + chant;
        }

        void Inquiry()
        {
            var s = _game.State;
            var progress = s.Cthulhu();
            _width = 700;
            Title("The lodges’ dossier", Palette.Omen, 34);
            _content.Add(SheetUI.Body(Investigation.Report(s), 18, Palette.Text, Fonts.BodyBold));
            if (progress.Knowledge < 4)
            {
                _content.Add(SheetUI.Body("Awareness measures public suspicion. The lodges need verified clues to learn how to seal R’lyeh. Concealment cannot erase what they have learned.", 16));
                if (Notes.HasTrail(s))
                {
                    string clue = progress.ClueRegion;
                    _content.Add(SheetUI.Body(progress.ClueDiverted
                        ? "Vale followed a decoy. The clue went cold, but his deadline stands."
                        : $"A false trail laid in another cell leads Vale there for {Balance.DecoyInfluence} Influence. Whispers where he is bound delay him.", 16, Palette.Muted));
                    if (!progress.ClueDiverted) DeepLink(clue, "Review evidence");
                }
            }
            if (progress.EvidenceRegions.Count > 0)
                _content.Add(SheetUI.Body("Verified in " + string.Join(" · ", progress.EvidenceRegions.Select(id => GameData.Regions[id].Name)), 15, Palette.Muted, Fonts.Italic));
            if (Containment.Report(s) != "")
            {
                _content.Add(Kit.Rule());
                _content.Add(SheetUI.Body(RaceForecast(s), 18, Palette.Danger, Fonts.BodyBold));
                _content.Add(SheetUI.Body($"Each active circle adds one point a month during alignment. At {Containment.Goal} the seal closes. You win a tie. An altar ready before alignment holds back one point every {Containment.VigilMonths} months. The ward guards against the Breach alone.", 16));
                foreach (string id in GameData.RegionIds)
                {
                    string circle = Containment.RegionReport(s, id);
                    if (circle != "") DeepLink(id, circle);
                }
            }

            void DeepLink(string id, string detail)
            {
                var link = Secondary(GameData.Regions[id].Name + " · " + detail, () =>
                {
                    Close();
                    _screen.Panel.Group = "DEEP";
                    _screen.Select(id);
                });
                link.name = "deep-" + id;
                link.style.whiteSpace = WhiteSpace.Normal;
                _content.Add(link);
            }
        }

        void Deadlines()
        {
            var s = _game.State;
            _width = 760;
            IndexHeader("Dispatches", "Time paused · Select a threat to respond");
            var host = new VisualElement();
            host.style.flexShrink = 1;
            host.style.minHeight = 0;
            var scroll = SheetUI.Scroll();
            scroll.name = "dispatch-list";
            scroll.style.maxHeight = Kit.Compact ? 285 : 480;
            var list = Kit.VBox(8);
            scroll.Add(list);
            host.Add(scroll);
            ScrollVeil cue = AttachScrollCue(host, scroll);
            _content.Add(host);
            schedule.Execute(() => cue.Sync());
            foreach (var (id, vale, months) in Notes.Deadlines(s))
            {
                string date = Format.DateShort(s.ElapsedMonths + months);
                var button = Secondary($"{date} · {Format.Months(months)} · {Notes.Dispatch(s, id, vale)}", () =>
                {
                    _screen.OpenDispatch(id, vale);
                    Close();
                });
                button.name = vale ? "dispatch-vale" : "dispatch-" + id;
                list.Add(button);
                list.Add(SheetUI.Body(vale ? Prose.ValeRisk(s) : Prose.ThreatDescribe(s, s.Regions[id]), 16));
            }
            if (Notes.HasInquiry(s) && GameEngine.IsActive(s))
            {
                var inquiry = Secondary(Investigation.Report(s), () => Open("inquiry", "deadlines"));
                inquiry.name = "open-inquiry";
                inquiry.style.whiteSpace = WhiteSpace.Normal;
                list.Add(inquiry);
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
            var list = Kit.VBox(0);
            list.name = "chronicle-list";
            list.style.paddingBottom = 8;
            list.style.paddingRight = 12;
            _content.Add(list);
            foreach (var entry in s.Log.AsEnumerable().Reverse())
            {
                string classification = GameController.Classify(entry.Message);
                Color accent = classification == "threat" || classification == "loss" ? Palette.Danger : classification == "omen" ? Palette.Omen : classification == "site" || classification == "phase" ? Palette.Cult : Palette.Alpha(Palette.Text, .25f);
                var row = Kit.HBox(14);
                row.style.alignItems = Align.Stretch;
                var stripe = new VisualElement();
                stripe.style.backgroundColor = accent;
                stripe.style.width = 3;
                stripe.style.flexShrink = 0;
                row.Add(stripe);
                var when = SheetUI.Label(Format.DateShort(entry.Month), 13, Palette.Muted, Fonts.TypeBold);
                when.style.marginTop = 7;
                // Only the column of dates is ruled, like the margin of a ledger.
                var date = new VisualElement();
                date.style.width = 88;
                date.style.flexShrink = 0;
                date.style.borderBottomWidth = date.style.borderRightWidth = 1;
                date.style.borderBottomColor = date.style.borderRightColor = Palette.Alpha(Palette.Text, .22f);
                date.Add(when);
                row.Add(date);
                var text = SheetUI.Body(Prose.Chronicle(s.God, entry.Message), 16);
                text.style.marginTop = text.style.marginBottom = 7;
                SheetUI.Equal(text);
                row.Add(text);
                list.Add(row);
            }
            if (s.Log.Count == 0) list.Add(SheetUI.Body("The world has not yet heard your name.", 17, Palette.Muted, Fonts.Italic));
        }

        void Alignment()
        {
            var s = _game.State;
            int riteMonths = CthulhuRite.MonthsToHold(s), ahead = CthulhuRite.HeadStart(s);
            bool hasProcession = GameEngine.HasTalent(s, "great_procession");
            bool processionReady = hasProcession && CthulhuRite.RiteMonthsFor(s) < Balance.FinalMonths;
            _width = Kit.Compact ? 1060 : 620;
            Illustrate("alignment");
            Title("The Stars Are Right", Palette.Cult);
            string intro = $"{Format.Months(Balance.Deadline - s.ElapsedMonths)} before the heavens part in {Format.Date(Balance.Deadline)}. "
                + (processionReady && !Kit.Compact ? $"The Great Procession shortens the rite to {riteMonths} months. Time is paused." : "The clock stands still.")
                + (ahead > 0 ? $" Your watch over three altars puts the rite {Format.Months(ahead)} ahead: {riteMonths} remain." : "");
            _content.Add(Kit.Body(intro, 17, Palette.Text, Fonts.Italic));
            var checks = Kit.VBox(Kit.Compact ? 5 : 8);
            var terms = Kit.VBox(Kit.Compact ? 8 : 16);
            if (Kit.Compact)
            {
                var columns = Kit.HBox(18);
                columns.style.alignItems = Align.FlexStart;
                checks.style.width = Length.Percent(53);
                SheetUI.Equal(terms);
                columns.Add(checks);
                columns.Add(terms);
                _content.Add(columns);
            }
            else
            {
                _content.Add(checks);
                _content.Add(terms);
            }
            bool canConcede = GameEngine.CanConcede(s);
            int sites = 0;
            string urgent = "";
            foreach (string id in GameData.RegionIds)
            {
                var r = s.Regions[id];
                if (!r.Site.Invested) continue;
                sites++;
                bool ready = r.Site.Progress >= GameEngine.SiteMonths(s) && Derived.Supported(r) && !r.Site.Dormant;
                string detail = Prose.SiteLabel(s, r);
                bool threatened = ready && r.Threat != null && r.Threat.DueMonth <= s.ElapsedMonths + riteMonths
                    && Threats.Consequences(s, r).InterruptsSite;
                if (threatened)
                {
                    if (urgent == "" || r.Threat.DueMonth < s.Regions[urgent].Threat.DueMonth) urgent = id;
                    string tag = Notes.ThreatTag[r.Threat.Kind];
                    detail += $" · {tag[0]}{tag.Substring(1).ToLowerInvariant()} in {r.Threat.DueMonth - s.ElapsedMonths} mo breaks support";
                }
                checks.Add(Check(ready, GameData.Regions[id].Name, detail, threatened));
            }
            for (int i = sites; i < Balance.RequiredSites; i++) checks.Add(Check(false, "Unfunded altar",
                canConcede ? "Too late to prepare a new site" : "Fund an altar in a smaller realm"));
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
            if (canConcede)
            {
                RiteMargin margin = Forecast.Margin(s);
                terms.Add(Kit.Body(Notes.RiteWarningHeadline(margin) + ". " + Notes.RiteDoomedCause(s, margin), 16, Palette.Danger, Fonts.BodyBold));
            }
            else if (reason != "" && Containment.Report(s) == "")
            {
                terms.Add(Kit.Body(Prose.AwakeningReason(s), 16, Palette.Warn, Fonts.BodyBold));
            }
            if (Notes.HasInquiry(s) && Containment.Report(s) != "")
            {
                terms.Add(Kit.Body(RaceForecast(s), 16, Palette.Danger, Fonts.BodyBold));
                var link = Secondary("Inspect the circles", () => Open("inquiry", "alignment"));
                link.name = "open-inquiry";
                terms.Add(link);
            }
            if (s.Progress is CthulhuProgress dreams) terms.Add(Kit.Body($"Ward {dreams.Ward}/{Deep.WardMonths} · At the breach, spend the ward to prevent a strike or risk losing altar plans.", 16, Palette.Omen));
            string beginText = processionReady ? $"Begin the Great Procession · {riteMonths} mo · 100 Dread" : "Begin the Final Rite · 100 Dread";
            var begin = Primary(beginText, () =>
            {
                Close();
                _game.Awaken();
                if (_game.State.Status == "awakening") _game.SetSpeed(1);
            });
            begin.name = "alignment-begin-rite";
            if (Kit.Compact)
            {
                begin.style.whiteSpace = WhiteSpace.Normal;
                begin.style.fontSize = 18;
                begin.style.paddingLeft = begin.style.paddingRight = 4;
            }
            begin.SetEnabled(reason == "");
            if (canConcede)
            {
                Action openConcede = () => Open("concede");
                var pass = Kit.Stamp("LET THE STARS PASS", openConcede, Accent.Danger);
                pass.userData = openConcede;
                pass.focusable = true;
                pass.style.height = StyleKeyword.Auto;
                pass.style.minHeight = 46;
                Buttons(pass);
            }
            else if (urgent != "")
            {
                // The sheet names the altar about to fall: let it lead straight to the answers.
                string tag = Notes.ThreatTag[s.Regions[urgent].Threat.Kind];
                Action respond = () =>
                {
                    Close();
                    _screen.OpenDispatch(urgent, false);
                };
                string text = $"Answer the {tag[0]}{tag.Substring(1).ToLowerInvariant()} · {GameData.Regions[urgent].Name}";
                Button answer = begin.enabledSelf ? SheetUI.Button(text, respond) : Primary(text, respond);
                answer.name = "alignment-answer-threat";
                Buttons(answer, begin);
            }
            else Buttons(begin);
        }

        void Concede()
        {
            var s = _game.State;
            _width = 560;
            bool rite = s.God.Victory.UsesRite;
            if (rite) Illustrate("lost");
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
            Buttons(confirm);
        }

        static VisualElement Check(bool ok, string name, string detail, bool threatened = false)
        {
            var row = Kit.HBox(12);
            var mark = Kit.Label(ok ? "◆" : "×", 17, ok ? Palette.Cult : Palette.Danger, Fonts.BodyBold);
            mark.style.width = 18;
            mark.style.flexShrink = 0;
            row.Add(mark);
            row.style.alignItems = Align.FlexStart;
            var title = Kit.Body(name, 17, Palette.Text, Fonts.BodyBold);
            title.AddToClassList("aw-check-name");
            title.style.width = Kit.Compact ? 144 : 170;
            title.style.flexShrink = 0;
            row.Add(title);
            var text = Kit.Body(detail, 17, ok && !threatened ? Palette.Text : Palette.Danger, Fonts.Italic);
            SheetUI.Equal(text);
            row.Add(text);
            return row;
        }

        void DrawRisenCity(MeshGenerationContext context)
        {
            if (Kind == "end" && _game.State?.Status == "won" && _game.State.God == OldGods.Cthulhu)
                RisenCity.Print(context, _backdrop.contentRect);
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
                if (cthulhu)
                {
                    style.alignItems = Align.FlexEnd;
                    _box.style.marginRight = Length.Percent(Kit.Compact ? 3 : 6);
                }
                _content.Add(SheetUI.Caption(Format.Date(s.ElapsedMonths) + " · " + (cthulhu ? Notes.EndingTitle(Annals.EndingOf(s)) : s.God.Victory.Title), Palette.Cult));
                Title(s.God.Name + " Awakens", Palette.Cult, Kit.Compact ? 48 : 60);
                Label Narrative(string copy, int size, Color ink, string face) => Kit.Compact
                    ? Kit.Body(copy, size, ink, face) : SheetUI.Body(copy, size, ink, face);
                if (cthulhu) _content.Add(Narrative("That is not dead which can eternal lie,\nAnd with strange aeons even death may die.", 20, Palette.Muted, Fonts.DisplayItalic));
                _content.Add(Narrative(story.Cause + " " + s.God.Ending(s), 17, Palette.Text, Fonts.Italic));
                if (!string.IsNullOrEmpty(story.Fact)) _content.Add(Narrative(story.Fact, 16, Palette.Muted, Fonts.Italic));
            }
            else
            {
                if (cthulhu) Illustrate("lost");
                Title(!s.God.Victory.UsesRite && !aware ? (conceded ? "Defeat Conceded" : "Time Has Run Out")
                    : Notes.EndingTitle(s.ResultCode), Palette.Danger);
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
                ("Defences raised", Notes.Responses.Sum(id => s.ActionCounts.TryGetValue(id, out var count) ? count : 0).ToString()),
            };
            var grid = Kit.VBox(Kit.Compact ? 2 : 10);
            grid.name = "end-statistics";
            int columns = Kit.Compact ? 3 : 6;
            for (int start = 0; start < items.Length; start += columns)
            {
                var row = Kit.HBox(22);
                row.style.alignItems = Align.FlexStart;
                foreach (var item in items.Skip(start).Take(columns))
                {
                    var cell = Kit.Compact ? Kit.HBox(6) : Kit.VBox(0);
                    if (Kit.Compact) SheetUI.Equal(cell);
                    var caption = SheetUI.Caption(item.Item1);
                    if (Kit.Compact) caption.style.fontSize = 13;
                    cell.Add(caption);
                    if (Kit.Compact) cell.Add(Kit.Spacer());
                    cell.Add(SheetUI.Label(item.Item2, Kit.Compact ? 18 : 22, Palette.Text, Fonts.BodyBold));
                    row.Add(cell);
                }
                grid.Add(row);
            }
            _content.Add(grid);
            _content.Add(SheetUI.Body($"Seed {s.Seed} · {GameData.Difficulties[s.Difficulty].Name}"
                + (_game.Annals.HasEnding(Annals.EndingOf(s)) ? $" · {_game.Annals.EndingCount} of {Annals.EndingTotal} endings recorded" : ""), 14, Palette.Muted, Fonts.TypeBold));
            _comment.Show(_game, _content);
            string difficulty = s.Difficulty;
            string seed = s.Seed;
            Action retry = () => { Close(); _game.Begin(difficulty, seed, s.God); };
            Action fresh = () => { Close(); _game.Abandon(); };
            var actions = new[] { SheetUI.Button("New Chronicle", fresh, won),
                SheetUI.Button("Walk this world again", retry, !won), Secondary("Survey the Chart", Back) };
            foreach (var button in actions)
            {
                button.style.fontSize = 19;
                button.style.paddingLeft = button.style.paddingRight = 8;
                button.style.paddingTop = button.style.paddingBottom = 7;
                button.style.letterSpacing = 0;
            }
            Buttons(actions);
            var labLink = SheetUI.Link(HasLab ? "GTC PLAYTEST LAB & EXPORTS" : "EXPORT DATA", () => Open("playtest", "end"));
            labLink.name = "open-playtest";
            labLink.AddToClassList("aw-sheet-action");
            labLink.style.alignSelf = Align.FlexStart;
            if (Kit.Touch)
            {
                labLink.style.paddingTop = 6;
                labLink.style.paddingBottom = 4;
            }
            _footer.Add(labLink);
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
        }
    }
}
