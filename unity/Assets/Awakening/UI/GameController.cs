using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Json;
using Awakening.Core.Playtest;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Awakening.Core.Session;
using Awakening.Platform;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>
    /// Root of the game in Unity: storage, screens, sound, interface size, and keys. Port of godot/main.gd; the run, its commands, the save envelope, consent, playtest
    /// emission and the clock partition live in the engine-free <see cref="GameSession"/>, which is
    /// tested without Unity. Screens read <see cref="State"/> and call the command methods; every
    /// change raises <see cref="Changed"/>.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        /// <summary>Interface sizes the player can pick. The canvas is designed at 1600×900.</summary>
        public static readonly float[] UiScales = { 1f, 1.3f, 1.6f, 2f };
        /// <summary>A layout narrower or shorter than this, in canvas units, switches to the compact layout.</summary>
        static readonly Vector2 CompactSize = new Vector2(1240, 700);
        /// <summary>A window physically smaller than this always uses the compact layout.</summary>
        static readonly Vector2 CompactPhysical = new Vector2(1024, 580);
        /// <summary>Floor for physical pixels per layout unit so small phones stay readable even at 100%.</summary>
        const float MinPanelScale = 0.6933334f;
        /// <summary>The smallest canvas the compact layout fits.</summary>
        const float MinCanvasHeight = 430f;
        static readonly Vector2 BaseCanvas = new Vector2(1600, 900);

        public event Action Changed;
        public event Action<List<GameEvent>> Events;

        /// <summary>The run and its playtest capture. Null only before storage has loaded.</summary>
        public GameSession Session { get; private set; }
        public GameState State
        {
            get => Session.State;
            set
            {
                Session.State = value;
                _lastState = value;
                _lastStatus = value?.Status ?? "";
            }
        }
        public SaveSettings Settings => Session.Settings;
        public bool TutorialComplete { get => Session.TutorialComplete; set => Session.TutorialComplete = value; }
        public Dictionary<string, object> LastResult { get => Session.LastResult; set => Session.LastResult = value; }
        public Annals Annals => Session.Annals;
        public bool Blocked { get => Session.Blocked; set => Session.Blocked = value; }
        public string StorageNotice { get => Session.StorageNotice; set => Session.StorageNotice = value; }
        public PlaytestCapture Lab => Session.Lab;
        public Sfx Sfx;
        /// <summary>The adaptive score; absent in screenshot runs, present in --check-ui runs so the checks exercise it.</summary>
        public Music Music;
        public readonly GameStorage Storage = new GameStorage();
        PlaytestOutbox _outbox;
        bool _commanding;
        internal bool IsCommanding => _commanding;
        string _lastStatus = "";
        GameState _lastState;

        VisualElement _screen;
        VisualElement _root;
        VisualElement _rotate;
        PanelSettings _panelSettings;
        Tooltips _tooltips;
        Dictionary<string, string> _shot = new Dictionary<string, string>();
        bool _ready;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal VisualElement CurrentScreen => _screen;
        internal bool ClockHeld => Session.Holds > 0;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var host = new GameObject("The Awakening");
            DontDestroyOnLoad(host);
            host.AddComponent<GameController>();
        }

        void Start()
        {
            Application.targetFrameRate = 60;
            // Development players would otherwise cover the ledger with Unity's error console.
            Debug.developerConsoleEnabled = false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _shot = DevelopmentScenarios.ShotArgs();
#endif
            bool automated = _shot.Count > 0 && !_shot.ContainsKey("interactive");
            if (automated) Application.runInBackground = true;
            if (automated) QualitySettings.vSyncCount = 0;
            Kit.Posed = automated && !_shot.ContainsKey("motion");
            Kit.Touch = GameStorage.TouchScreen() || _shot.ContainsKey("touch");
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Hex("07080b");
            camera.cullingMask = 0;
            camera.gameObject.AddComponent<AudioListener>();
            Sfx = gameObject.AddComponent<Sfx>();
            if (_shot.Count == 0 || _shot.ContainsKey("check-ui")) Music = gameObject.AddComponent<Music>();
            BuildPanel();
            StartCoroutine(Initialize());
        }

        void BuildPanel()
        {
            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _panelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/AwakeningTheme");
            _panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            _panelSettings.clearColor = false;
            _panelSettings.textSettings = Fonts.Fallbacks();
            var holder = new GameObject("Interface");
            holder.transform.SetParent(transform);
            holder.SetActive(false);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = _panelSettings;
            holder.SetActive(true);
            _root = document.rootVisualElement;
            _root.style.flexGrow = 1;
            _root.style.backgroundColor = Palette.Desk;
            _root.EnableInClassList("aw-touch", Kit.Touch);
            _tooltips = new Tooltips(_root);
        }

        System.Collections.IEnumerator Initialize()
        {
            var lab = new PlaytestCapture(debugBuild: Debug.isDebugBuild);
            if (_shot.Count > 0)
            {
                // Screenshots never touch the real save or send anything. Like main.gd, which loads no
                // save then, they start from its in-memory settings: sound on.
                SaveEnvelope blank = NewSave();
                blank.Settings.Muted = false;
                Session = new GameSession(blank, new Dictionary<string, object>(), () => Storage.Now(), _ => -1, lab, blocked: true);
            }
            else
            {
                Storage.Initialize();
                float deadline = Time.realtimeSinceStartup + 5f;
                while (!Storage.Ready && Time.realtimeSinceStartup < deadline)
                {
                    Storage.Poll();
                    yield return null;
                }
                (SaveEnvelope save, bool blocked, string notice) = Storage.LoadSave(NewSave);
                if (!Storage.Writable || !Storage.Ready)
                {
                    blocked = true;
                    notice = "Another window owns this save, or storage is unavailable. This window plays in memory; saving and playtest capture are disabled.";
                }
                var config = Resources.Load<TextAsset>("Data/playtest-config");
                var options = config != null && JsonReader.TryParse(config.text, out object parsed) && parsed is Dictionary<string, object> found
                    ? found : new Dictionary<string, object>();
                Session = new GameSession(save, options, () => Storage.Now(), envelope => Storage.Persist(SaveData.EncodeSave(envelope)), lab, blocked,
                    () => Storage.VisibilityChanges().Select(v => new SessionVisibilityChange(v.At, v.Focused, v.Visible)),
                    () => _outbox?.Cancel(), NewSeed);
                Session.StorageNotice = notice;
                _outbox = new PlaytestOutbox(Session.Lab, new PlaytestStorageAdapter(Storage, () => Session.Commit()), new PlaytestTransportAdapter(), () => Storage.Now());
            }
            Session.Changed += () => Changed?.Invoke();
            Session.Events += OnSessionEvents;
            _lastStatus = State?.Status ?? "";
            _lastState = State;
            ApplyAudio();
            if (_shot.TryGetValue("scale", out string scale)) Settings.UiScale = double.Parse(scale, System.Globalization.CultureInfo.InvariantCulture);
            if (_shot.TryGetValue("motion", out string motion)) Settings.ReducedMotion = motion == "reduced";
            Kit.ReducedMotion = Settings.ReducedMotion;
            _root.EnableInClassList("aw-still", Kit.Still);
            FitWindow();
            _ready = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_shot.Count > 0)
            {
                StartCoroutine(DevelopmentScenarios.Run(this, _shot));
                yield break;
            }
#endif
            ShowStart();
        }

        /// <summary>Godot's "%08x" % randi(): an 8-digit hex seed when the player leaves it empty.</summary>
        static string NewSeed() => ((uint)UnityEngine.Random.Range(int.MinValue, int.MaxValue)).ToString("x8");

        static SaveEnvelope NewSave()
        {
            var save = SaveData.DefaultSave();
            if (Kit.Touch && GameStorage.ViewportShortSide() <= 540) save.Settings.UiScale = 1.6;
            return save;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!_ready || _shot.Count > 0) return;
            Session.OnApplicationFocus(focused, GameStorage.IsWeb);
        }

        void OnApplicationQuit()
        {
            _outbox?.Cancel();
            Storage.Dispose();
        }

        void Update()
        {
            if (!_ready) return;
            HandleKeys();
            if (_lastWidth != Screen.width || _lastHeight != Screen.height)
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                if (FitWindow()) RebuildScreen();
            }
            bool inGame = Session.Screen == SessionScreen.Game;
            if (Music != null) Music.Follow(State, inGame, inGame && Session.Holds == 0 && State != null && GameEngine.IsActive(State) && State.Speed > 0);
            if (_shot.Count == 0) Storage.Poll();
            else if (!_shot.ContainsKey("interactive")) return;
            _outbox?.Process();
            if (_screen is GameScreen screen) screen.ShowPendingPage();
            Session.Process(Time.unscaledDeltaTime, Storage.Failed);
            _lastState = State;
            _lastStatus = State?.Status ?? "";
        }

        int _lastWidth, _lastHeight;

        void HandleKeys()
        {
            if (!Input.anyKeyDown) return;
            // Typing in a field must not trigger shortcuts.
            var focused = _root.panel?.focusController?.focusedElement as VisualElement;
            bool typing = focused is TextField || focused?.GetFirstAncestorOfType<TextField>() != null;
            if (typing && !Input.GetKeyDown(KeyCode.Tab) && !Input.GetKeyDown(KeyCode.Escape)) return;
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            foreach (KeyCode key in WatchedKeys)
            {
                if (!Input.GetKeyDown(key)) continue;
                if (_screen is GameScreen game)
                {
                    if (Session.Holds == 0 && !game.Dialogs.IsOpen && State != null)
                    {
                        if (key == KeyCode.Space)
                        {
                            SetSpeed(State.Speed != 0 ? 0 : 1);
                            continue;
                        }
                        if (key == KeyCode.Alpha1 || key == KeyCode.Keypad1)
                        {
                            SetSpeed(1);
                            continue;
                        }
                        if (key == KeyCode.Alpha2 || key == KeyCode.Keypad2)
                        {
                            SetSpeed(2);
                            continue;
                        }
                    }
                    game.HandleKey(key, shift);
                }
                else if (_screen is StartScreen start)
                {
                    start.HandleKey(key);
                }
            }
        }

        static readonly KeyCode[] WatchedKeys =
        {
            KeyCode.Space, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Escape, KeyCode.Tab, KeyCode.C,
            KeyCode.D, KeyCode.T, KeyCode.H, KeyCode.R, KeyCode.N, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.Return, KeyCode.KeypadEnter, KeyCode.A, KeyCode.G, KeyCode.F, KeyCode.Equals, KeyCode.Plus, KeyCode.Minus,
            KeyCode.KeypadPlus, KeyCode.KeypadMinus, KeyCode.PageUp, KeyCode.PageDown,
        };

        // --- Screens ---------------------------------------------------------------------

        public void ShowStart()
        {
            Detach();
            Session.ShowStart();
            Swap(new StartScreen(this));
        }

        public void ShowGame()
        {
            Detach();
            Session.ShowGame();
            Swap(new GameScreen(this));
        }

        /// <summary>
        /// Takes the current screen down before the session changes screens. main.gd swaps the screen
        /// before it saves; here the save's Changed would otherwise reach the old screen, which could
        /// open a dialog and hold the clock on its way out.
        /// </summary>
        void Detach()
        {
            _tooltips.Hide();
            _screen?.RemoveFromHierarchy();
            _screen = null;
        }

        void Swap(VisualElement screen)
        {
            _tooltips.Hide();
            _screen?.RemoveFromHierarchy();
            _screen = screen;
            _root.Insert(0, screen);
            if (_rotate != null && Kit.IsVisible(_rotate)) _rotate.BringToFront();
        }

        // --- Interface size and orientation ----------------------------------------------

        /// <summary>The canvas size, in layout units, that a scale gives in the current window.</summary>
        Vector2 CanvasAt(float scale)
        {
            var pixels = new Vector2(Screen.width, Screen.height);
            if (pixels.x <= 0 || pixels.y <= 0) return BaseCanvas / scale;
            // Godot's canvas_items with "expand": the base fits the window, then the longer side grows.
            float fit = Mathf.Min(pixels.x / BaseCanvas.x, pixels.y / BaseCanvas.y) * scale;
            return pixels / fit;
        }

        (float floor, float upper) ScaleBounds()
        {
            var pixels = new Vector2(Screen.width, Screen.height);
            float baseFit = pixels.x > 0 && pixels.y > 0
                ? Mathf.Min(pixels.x / BaseCanvas.x, pixels.y / BaseCanvas.y) : 1f;
            // Never shrink the canvas below what the compact layout fits, nor below the readable floor on phones.
            float upper = Mathf.Min(UiScales[UiScales.Length - 1], Mathf.Max(1f, CanvasAt(1f).y / MinCanvasHeight));
            float floor = baseFit > 0 ? Mathf.Min(upper, Mathf.Max(1f, MinPanelScale / baseFit)) : 1f;
            return (floor, upper);
        }

        /// <summary>
        /// Applies the chosen interface size and decides whether the canvas needs the compact layout.
        /// Enforces a readable scale floor on small physical screens while respecting larger choices.
        /// Returns true when the layout changed, so the caller can rebuild the screen.
        /// </summary>
        bool FitWindow()
        {
            var pixels = new Vector2(Screen.width, Screen.height);
            float baseFit = pixels.x > 0 && pixels.y > 0
                ? Mathf.Min(pixels.x / BaseCanvas.x, pixels.y / BaseCanvas.y) : 1f;
            var (floor, upper) = ScaleBounds();
            float[] available = AvailableUiScales();
            float effectiveFloor = available.Length > 0 ? Mathf.Max(floor, available[0]) : floor;
            float scale = Mathf.Clamp((float)Settings.UiScale, effectiveFloor, upper);
            _panelSettings.scale = baseFit * scale;
            // Touch targets are built in physical pixels. The keyboard resizes a phone's window: never rebuild a field in use.
            bool resized = Kit.Touch && Mathf.Abs(Kit.PixelScale - _panelSettings.scale) > .01f
                && (_root?.panel?.focusController?.focusedElement as VisualElement)?.GetFirstOfType<TextField>() == null;
            Kit.PixelScale = _panelSettings.scale;
            Vector2 canvas = CanvasAt(scale);
            bool was = Kit.Compact;
            Kit.Compact = canvas.x < CompactSize.x || canvas.y < CompactSize.y
                || (pixels.x > 0 && pixels.y > 0 && (pixels.x < CompactPhysical.x || pixels.y < CompactPhysical.y));
            ShowRotateHint();
            return resized || was != Kit.Compact;
        }

        /// <summary>The interface sizes that stay readable and still leave room for the compact layout in this window.</summary>
        public float[] AvailableUiScales()
        {
            var (floor, upper) = ScaleBounds();
            float[] matching = UiScales.Where(value => value >= floor - 0.001f && value <= upper + 0.001f).ToArray();
            if (matching.Length > 0) return matching;
            float target = Mathf.Clamp((float)(Settings?.UiScale ?? 1.0), floor, upper);
            return new[] { UiScales.OrderBy(v => Mathf.Abs(v - target)).First() };
        }

        public void SetUiScale(float scale)
        {
            Session.SetUiScale(scale);
            FitWindow();
            RebuildScreen();
        }

        public void SetReducedMotion(bool reduced)
        {
            Session.SetReducedMotion(reduced);
            Kit.ReducedMotion = reduced;
            _root.EnableInClassList("aw-still", Kit.Still);
            if (Kit.Still) _root.Q("ember")?.RemoveFromClassList("aw-ember-low");
        }

        public void SetHideGoals(bool hidden)
        {
            if (Settings.HideGoals == hidden) return;
            Settings.HideGoals = hidden;
            Session.Commit();
        }

        /// <summary>Sizes are fixed when a screen is built, so a new layout rebuilds the current screen.</summary>
        void RebuildScreen()
        {
            if (_screen == null) return;
            if (_screen is GameScreen game)
            {
                string region = game.Selected;
                string dialog = game.Dialogs.Kind;
                string origin = game.Dialogs.Origin;
                string group = game.Panel.Group, section = game.Panel.Section;
                // The open dialog's hold on the clock goes with the old screen; the new one reopens it.
                game.Dialogs.Close();
                var next = new GameScreen(this);
                Swap(next);
                if (region != "")
                {
                    next.Panel.Group = group;
                    next.Map.CompareSacrifice(game.Map.ComparingSacrifice);
                    next.Select(region);
                    if (section != "region") next.Panel.OpenSection(section);
                }
                // A new screen can open its phase sheet automatically. Preserve the actual
                // sheet, including its return path and any pending confirmation target.
                next.Dialogs.Restore(game.Dialogs, dialog, origin);
            }
            else if (_screen is StartScreen previous)
            {
                ShowStart();
                ((StartScreen)_screen).RestoreDraft(previous);
            }
        }

        /// <summary>
        /// A phone held upright cannot show the chart at a readable size; ask for landscape. The
        /// upright canvas is very tall, so the hint is sized to the real screen width.
        /// </summary>
        void ShowRotateHint()
        {
            bool upright = Kit.Touch && Screen.width < Screen.height;
            if (!upright)
            {
                if (_rotate != null) Kit.SetVisible(_rotate, false);
                return;
            }
            if (_rotate == null)
            {
                _rotate = new VisualElement { name = "rotate" };
                Kit.Fill(_rotate);
                _rotate.style.backgroundColor = Palette.Desk;
                _rotate.style.justifyContent = Justify.Center;
                _rotate.style.alignItems = Align.Center;
                _root.Add(_rotate);
            }
            _rotate.Clear();
            float factor = Mathf.Max(1f, CanvasAt(_panelSettings.scale).x / 480f);
            Stack column = Kit.VBox(Mathf.RoundToInt(18 * factor));
            column.style.alignItems = Align.Center;
            var glyph = new RotateGlyph();
            glyph.style.width = glyph.style.height = 120 * factor;
            column.Add(glyph);
            column.Add(Kit.Label("Turn the chart sideways", Mathf.RoundToInt(34 * factor), Palette.Lamp, Fonts.Display));
            column.Add(Kit.Label("The chart needs the long side of the screen.", Mathf.RoundToInt(19 * factor), Palette.LampDim, Fonts.DisplayItalic));
            _rotate.Add(column);
            Kit.SetVisible(_rotate, true);
            _rotate.BringToFront();
            if (State != null && GameEngine.IsActive(State) && State.Speed != 0) SetSpeed(0);
        }

        /// <summary>A phone outline turning a quarter.</summary>
        sealed class RotateGlyph : VisualElement
        {
            public RotateGlyph()
            {
                generateVisualContent += context =>
                {
                    Painter2D p = context.painter2D;
                    float k = contentRect.width / 120f;
                    Vector2 c = contentRect.size * 0.5f;
                    Color ink = Palette.Brass;
                    var upright = new Rect(c.x - 22 * k, c.y - 38 * k, 44 * k, 76 * k);
                    Draw2D.StrokeRect(p, upright, Palette.Alpha(ink, 0.35f), 2f);
                    var turned = new Rect(c.x - 38 * k, c.y - 22 * k, 76 * k, 44 * k);
                    Draw2D.StrokeRect(p, turned, ink, 2.5f);
                    Draw2D.Arc(p, c, 54 * k, -Mathf.PI * 0.85f, -Mathf.PI * 0.6f, ink, 2f);
                    Vector2 tip = c + Draw2D.FromAngle(-Mathf.PI * 0.6f) * 54 * k;
                    Draw2D.Line(p, tip, tip + new Vector2(-9, -2) * k, ink, 2f);
                    Draw2D.Line(p, tip, tip + new Vector2(-2, 9) * k, ink, 2f);
                };
            }
        }

        /// <summary>Dialogs and the guide hold the clock while open.</summary>
        public void Hold() => Session.Hold();

        public void Release() => Session.Release();

        /// <summary>The final rite already stopped the clock once in this run.</summary>
        internal bool HaltPaused;

        // --- Commands --------------------------------------------------------------------

        public void Begin(string difficulty, string seed, OldGod god)
        {
            Detach();
            Session.Begin(difficulty, seed, god);
            HaltPaused = false;
            _lastStatus = State.Status;
            _lastState = State;
            Swap(new GameScreen(this));
        }

        public void Abandon()
        {
            Detach();
            Session.Abandon();
            _lastStatus = "";
            _lastState = null;
            Swap(new StartScreen(this));
        }

        public void Place(string regionId) => Command(() => Session.Place(regionId), actionId: "place", regionId: regionId);

        public void Act(string actionId, string regionId) => Command(() => Session.Act(actionId, regionId), actionId: actionId, regionId: regionId);

        public void TakeTalent(string id) => Command(() => Session.TakeTalent(id), "seal");

        public void InvokeCapstone(string talentId) => Command(() => Session.InvokeCapstone(talentId));

        public void Awaken()
        {
            GameState before = State;
            Command(() => Session.Awaken(), "rite");
            if (!ReferenceEquals(before, State) && State?.Status == "awakening")
            {
                if (Music != null) Music.Duck();
                if (_screen is GameScreen screen) screen.OnRiteBegun();
            }
        }

        internal void ToggleTooltip(VisualElement owner) => _tooltips?.Toggle(owner);

        public void Concede()
        {
            GameState before = State;
            _commanding = true;
            try
            {
                Session.Concede();
            }
            finally
            {
                _commanding = false;
            }
            Sfx.Play(ReferenceEquals(before, State) ? "refuse" : "end");
            _lastStatus = State?.Status ?? "";
            _lastState = State;
        }

        /// <summary>A player command: the act sound when the run changed, the refusal sound when it did not.</summary>
        void Command(Action run, string successSound = "act", string actionId = "", string regionId = "")
        {
            GameState before = State;
            _commanding = true;
            try
            {
                run();
            }
            finally
            {
                _commanding = false;
            }
            bool changed = !ReferenceEquals(before, State);
            Sfx.Play(!changed ? "refuse"
                : GameEngine.IsOver(State) ? (State.Status == "won" ? "won" : "end")
                : successSound);
            if (changed && !string.IsNullOrEmpty(regionId) && _screen is GameScreen screen)
                screen.ConfirmOrder(actionId, regionId);
            _lastStatus = State?.Status ?? "";
            _lastState = State;
        }

        public void SetSpeed(int speed)
        {
            GameState before = State;
            Session.SetSpeed(speed);
            if (!ReferenceEquals(before, State)) Sfx.Play("click");
        }

        /// <summary>Playtest control: advances time without granting anything.</summary>
        public void DebugAdvance(int months) => Session.DebugAdvance(months);

        /// <summary>The month's news decides the sound and marks struck regions on the chart.</summary>
        void OnSessionEvents(List<GameEvent> entries)
        {
            if (!_commanding && State != null)
            {
                bool ended = _lastStatus != State.Status && GameEngine.IsOver(State);
                bool hasLoss = entries.Any(e => !e.Refused && Classify(e.Message) == "loss");
                string cue = ended ? (State.Status == "won" ? "won" : "end")
                    : hasLoss ? "loss"
                    : entries.Any(e => !e.Refused && Classify(e.Message) == "phase") ? "site"
                    : entries.Any(e => !e.Refused && Classify(e.Message) == "threat") ? "threat"
                    : entries.Any(e => !e.Refused && Classify(e.Message) == "site") ? "site"
                    : entries.Any(e => !e.Refused && Classify(e.Message) == "omen") ? "omen" : null;
                if (cue != null)
                {
                    Sfx.Play(cue);
                    if (Music != null) Music.Duck();
                }
                if (hasLoss && _screen is GameScreen screen)
                {
                    foreach (string id in StruckRegions(entries, _lastState, State))
                        screen.Map.Strike(id);
                }
                _lastStatus = State.Status;
                _lastState = State;
            }
            Events?.Invoke(entries);
        }

        /// <summary>Identifies regions hit by a threat or Vale from the loss entries, falling back to state diff.</summary>
        static HashSet<string> StruckRegions(List<GameEvent> entries, GameState before, GameState after)
        {
            var struck = new HashSet<string>();
            bool unmatched = false;
            foreach (GameEvent entry in entries)
            {
                if (entry.Refused || Classify(entry.Message) != "loss") continue;
                string found = null;
                foreach (string id in GameData.RegionIds)
                {
                    string name = GameData.Regions[id].Name;
                    if (entry.Message.StartsWith(name + " loses ", StringComparison.Ordinal)
                        || entry.Message.EndsWith(" in " + name + ".", StringComparison.Ordinal))
                    {
                        found = id;
                        break;
                    }
                }
                if (found != null) struck.Add(found);
                else unmatched = true;
            }
            if ((unmatched || struck.Count == 0) && before != null && after != null && !ReferenceEquals(before, after))
            {
                foreach (string id in GameData.RegionIds)
                {
                    RegionState prev = before.Regions[id];
                    RegionState curr = after.Regions[id];
                    bool threatLanded = prev.Threat != null && curr.Threat == null
                        && (curr.Population.Followers < prev.Population.Followers || curr.Site.Progress < prev.Site.Progress);
                    bool valeSeized = before.InspectorRegion == id && curr.Site.Progress < prev.Site.Progress;
                    if (threatLanded || valeSeized) struck.Add(id);
                }
            }
            return struck;
        }

        public void SetAudio(bool muted, float volume)
        {
            Session.SetAudio(muted, volume);
            ApplyAudio();
        }

        /// <summary>Contextual tips are shown once per device.</summary>
        public bool HintSeen(string id) => Session.HintSeen(id);

        public void MarkHint(string id) => Session.MarkHint(id);

        public void CompleteTutorial() => Session.CompleteTutorial();

        void ApplyAudio()
        {
            Sfx.Muted = Settings.Muted;
            Sfx.Volume = (float)(Settings.Volume / 100.0);
            if (Music == null) return;
            Music.Muted = Sfx.Muted;
            Music.Volume = Sfx.Volume;
        }

        // --- Playtest ---------------------------------------------------------------------

        public static CaptureState Capture(GameState s) => GameSession.Capture(s);

        public void SetParticipation(bool accepted) => Session.SetParticipation(accepted);

        /// <summary>The start screen asks once per round before the first run on this device.</summary>
        public bool NeedsParticipationChoice() => Session.NeedsParticipationChoice();

        public void DeclineParticipation() => Session.DeclineParticipation();

        public string PlaytestStatus() => Session.PlaytestStatus(_outbox?.Notice ?? "", Storage.SavedGeneration);


        public bool ExportPlaytestRecord()
        {
            Session.LabTouch();
            return Storage.Download(SaveData.EncodeSave(Session.Envelope()), "awakening-local-playtest.json") != null;
        }

        public bool ExportReport()
        {
            return State != null && Storage.Download(ExportTelemetry(State), $"{State.God.Id}-playtest-{State.Seed}-m{State.ElapsedMonths}.json") != null;
        }

        /// <summary>The run summary export of godot/core/save_data.gd export_telemetry.</summary>
        static string ExportTelemetry(GameState state)
        {
            Dictionary<string, object> json = GameStateJson.ToJson(state);
            var regions = new Dictionary<string, object>();
            foreach (string id in GameData.RegionIds)
            {
                var r = (Dictionary<string, object>)((Dictionary<string, object>)json["regions"])[id];
                regions[id] = new Dictionary<string, object>
                {
                    ["population"] = r["population"], ["public"] = r["public"], ["exposure"] = r["exposure"], ["threat"] = r["threat"],
                };
                if (state.God.Victory.UsesRite) ((Dictionary<string, object>)regions[id])["site"] = r["site"];
            }
            var report = new Dictionary<string, object>
            {
                ["ruleset"] = state.Ruleset, ["seed"] = state.Seed, ["difficulty"] = state.Difficulty, ["month"] = state.ElapsedMonths,
                ["status"] = state.Status, ["talents"] = string.Join(",", state.Talents), ["resultReason"] = state.ResultReason,
                ["followers"] = Derived.TotalFollowers(state), ["oldGod"] = state.God.Id, ["objective"] = state.God.Victory.Goal(state),
                ["resources"] = new Dictionary<string, object> { ["influence"] = state.Influence, ["dread"] = state.Dread }, ["awareness"] = state.Awareness,
            };
            if (state.God.Victory.UsesRite)
            {
                report["readySites"] = Derived.ReadySites(state);
                report["finalProgress"] = state.Cthulhu().FinalProgress;
            }
            foreach (var pair in (Dictionary<string, object>)json["telemetry"]) report[pair.Key] = pair.Value;
            var log = (List<object>)json["log"];
            report["logCoverage"] = new Dictionary<string, object>
            {
                ["retained"] = log.Count, ["total"] = state.NextLogId - 1,
                ["firstMonth"] = state.Log.Count > 0 ? (object)state.Log[0].Month : null,
                ["lastMonth"] = state.Log.Count > 0 ? (object)state.Log[state.Log.Count - 1].Month : null,
                ["truncated"] = state.NextLogId - 1 > state.Log.Count,
            };
            report["regions"] = regions;
            report["log"] = log;
            return JsonWriter.Write(report);
        }

        /// <summary>Sorts world-event log lines for toasts and sound. Matches the engine's fixed message text.</summary>
        public static string Classify(string message)
        {
            foreach (string name in GameData.ThreatNames.Values)
                if (message.StartsWith(name, StringComparison.Ordinal)) return "threat";
            if (message.Contains(" loses ") && message.Contains(" followers to ")) return "loss";
            if (message.StartsWith("Vale seizes ", StringComparison.Ordinal)) return "loss";
            foreach (string name in GameData.OpportunityNames.Values)
                if (message.StartsWith(name, StringComparison.Ordinal)) return message.Contains(" passes in ") ? "faded" : "omen";
            if (message.StartsWith("Two mortals have heard you", StringComparison.Ordinal)) return "omen";
            if (message.Contains("is prepared")) return "site";
            if (message.Contains("lies dormant") || message.StartsWith("The world senses the coming alignment", StringComparison.Ordinal)) return "threat";
            if (message.StartsWith("The stars align", StringComparison.Ordinal)
                || message.StartsWith("The final rite begins", StringComparison.Ordinal)
                || message.StartsWith("The Great Procession begins", StringComparison.Ordinal)
                || message.StartsWith("The world forgets:", StringComparison.Ordinal)) return "phase";
            if (message.StartsWith("Three surviving", StringComparison.Ordinal) || message.StartsWith("The world knows", StringComparison.Ordinal)
                || message.StartsWith("The alignment has passed", StringComparison.Ordinal) || message.StartsWith("The cult lets the stars pass", StringComparison.Ordinal)) return "end";
            return "info";
        }
    }
}
