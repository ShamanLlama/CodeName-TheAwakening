using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Awakening.Core.Rules;
using Awakening.Platform;
using UnityEngine;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;
using MeasureMode = UnityEngine.UIElements.VisualElement.MeasureMode;
using PointerType = UnityEngine.UIElements.PointerType;

namespace Awakening.UI.Map
{
    /// <summary>
    /// The strategy map, engraved as a 1908 Admiralty nautical chart: water lines and
    /// isobaths, hachured relief, regional boundaries without modern national borders, cult ink hatching
    /// (single / for clandestine, cross X for open worship), discreet sea lettering, period
    /// cartouche, 16-point compass rose, and the awakening eye of R'lyeh.
    /// </summary>
    public sealed class WorldMap : VisualElement
    {
        public const int MaxDots = 260;
        /// <summary>Where Johansen found R'lyeh, in The Call of Cthulhu.</summary>
        static readonly Vector2 Rlyeh = new Vector2(-126.72f, -47.15f);
        static readonly Vector2 LatRange = new Vector2(-58, 84);
        public const float MaxViewScale = 4f;
        /// <summary>A press that moves further than this, in pixels, pans instead of picking.</summary>
        const float DragThreshold = 8f;
        static readonly Color CultInk = Palette.Hex("0b3836");
        static readonly Color BaseLand = Color.Lerp(Palette.Land, Palette.PaperShade, 0.24f);
        static readonly Color ClandestineWash = Palette.Hex("6ca598");
        static readonly Color PublicWash = Palette.Hex("2a7364");
        static readonly Color MadnessWash = Palette.Hex("745b86");
        static readonly Color DepthInk = Palette.Hex("6da79a");
        static readonly Color ShoreInk = Palette.Hex("a9c4b8");
        static readonly Color SelectedVellum = Palette.Hex("e7cd95");
        /// <summary>The sea next to the land, under its water lines.</summary>
        static readonly Color Shallows = Color.Lerp(Palette.Ocean, ShoreInk, 0.1f);

        public event Action<string> RegionPressed;
        /// <summary>Region and case file section ("threat", "rites" or "omens").</summary>
        public event Action<string, string> MarkerPressed;
        /// <summary>The region where Inspector Vale is expected.</summary>
        public event Action<string> ValePressed;
        public event Action<string> RegionHovered;
        /// <summary>True while the view is zoomed or panned away from the whole world.</summary>
        public event Action<bool> ViewChanged;

        public GameState State;
        public string Selected = "";
        internal bool ComparingSacrifice { get; private set; }
        readonly Dictionary<string, string> _offers = new Dictionary<string, string>();

        internal void CompareSacrifice(bool enabled)
        {
            if (ComparingSacrifice == enabled) return;
            ComparingSacrifice = enabled;
            UpdateOffers();
            UpdateLabels();
        }

        // Panning and zooming only lay out labels. Recompute prices on state changes.
        void UpdateOffers()
        {
            _offers.Clear();
            if (!ComparingSacrifice || State == null) return;
            foreach (string id in GameData.RegionIds)
            {
                var r = State.Regions[id];
                if (r.Population.Followers <= 0) continue;
                var p = GameEngine.PreviewAction(State, "sacrifice", id);
                _offers[id] = p.Ok ? "→ " + Derived.SupportAfterLoss(r, p.Followers, true) : "LOCKED";
            }
        }

        public string Hovered = "";
        public bool ShowLabels = true;
        // Overlay geometry is supplied by the screen in panel coordinates, after layout.
        public Func<IEnumerable<VisualElement>> LabelObstacles;

        readonly VisualElement _sea, _depths, _land, _grain, _relief, _borders, _dots, _fx, _wake, _flash, _blot, _labels;
        readonly Rect _world, _peopled;
        readonly Dictionary<string, List<Vector2>> _dotPoints = new Dictionary<string, List<Vector2>>();
        readonly Dictionary<string, ChartGeometry.RegionData> _geom;
        readonly Dictionary<string, Color> _regionColor = new Dictionary<string, Color>();
        readonly List<(Vector2 at, float radius, string region, string section)> _markers = new List<(Vector2, float, string, string)>();
        readonly Dictionary<string, (Label title, Label count, Label madness)> _regionLabels = new Dictionary<string, (Label, Label, Label)>();
        readonly Dictionary<Label, Label> _halos = new Dictionary<Label, Label>();
        /// <summary>What lies under each printed name, every ground it touches (see Touched) and where its letters are.</summary>
        readonly Dictionary<string, (int sea, int touched, Rect letters)> _grounds = new Dictionary<string, (int, int, Rect)>();
        /// <summary>Names that lie over more than one ground: a coast or a frontier runs beneath them.</summary>
        readonly List<string> _astride = new List<string>();
        readonly Dictionary<string, float> _area = new Dictionary<string, float>();
        readonly Dictionary<string, Label> _threatLabels = new Dictionary<string, Label>();
        readonly List<(Label label, Vector2 lonLat)> _seaLabels = new List<(Label, Vector2)>();
        readonly List<(Label label, Vector2 world)> _soundings = new List<(Label, Vector2)>();
        Vector2 _soundingSize;

        // The engraver stops short of the lettering: cells of the view under names (1) and soundings (2).
        const float ClearCell = 3f;
        const byte Names = 1, Figures = 2;
        byte[] _clear = Array.Empty<byte>();
        int _clearWidth, _clearHash;
        readonly Label _north, _rlyehName, _rlyehCoords, _cartoucheTitle, _cartoucheSub, _valeTag;
        /// <summary>The threads from R'lyeh to each altar, laid clear of the lettering.</summary>
        readonly List<(string region, Vector2[] line)> _threads = new List<(string, Vector2[])>();
        bool _halted;
        readonly List<(Vector2 from, Vector2 to, string region, bool threat)> _leaders = new List<(Vector2, Vector2, string, bool)>();
        readonly Dictionary<string, Rect> _groupBounds = new Dictionary<string, Rect>();
        string _hoverSection = "";

        Rect _cartoucheRect;
        bool _showCartouche;

        float _zoom = 1f;
        Vector2 _offset;
        float _viewScale = 1f;
        Vector2 _viewCenter;
        float _time;
        float _sinceDots;
        float _sinceObstacleCheck;
        int _lastObstacleHash, _lettering, _seaStage = -1;

        // Regions a threat has just struck, and where each threat last stood.
        readonly List<string> _struck = new List<string>();
        readonly Dictionary<string, Vector2> _threatSpot = new Dictionary<string, Vector2>();
        IVisualElementScheduledItem _strikeClock;
        float _strikeTime;

        IVisualElementScheduledItem _wakeClock;
        float _wakeTime;

        // How far the view leans, in pixels, to keep R'lyeh whole. A drag or a pinch sets it aside.
        Vector2 _lean;
        bool _held;

        // Pointer state.
        Vector2 _pressAt;
        bool _pressing, _dragging, _moved, _gesture;
        readonly Dictionary<int, Vector2> _touches = new Dictionary<int, Vector2>();
        float _pinchDistance;

        // reset_view animation.
        float _tween = -1f;
        float _fromScale;
        Vector2 _fromCenter;

        static readonly Dictionary<string, List<Vector2>> DotCache = new Dictionary<string, List<Vector2>>();
        static bool _loadLogged;

        public WorldMap()
        {
            var sw = Stopwatch.StartNew();
            style.overflow = Overflow.Hidden;
            pickingMode = PickingMode.Position;
            focusable = false;
            Rect bounds = Geo.Bounds();
            _world = new Rect(bounds.x - 8, bounds.y - 4, bounds.width + 16, bounds.height + 8);
            // Lands with people in them, and the whole of the sleeper with its name.
            Vector2 sleeper = Geo.Project(Rlyeh) + Vector2.down * ChartPlate.EyeRadius * 1.65f;
            _peopled = Rect.MinMaxRect(sleeper.x - ChartPlate.EyeRadius * 1.6f, Geo.Project(0, 65).y, Geo.Project(178, -40).x + 14f, sleeper.y + ChartPlate.EyeRadius + 43f);
            _viewCenter = Frame.center;

            double tGeo = sw.Elapsed.TotalMilliseconds;
            foreach (string id in GameData.RegionIds)
            {
                if (!DotCache.ContainsKey(id))
                    DotCache[id] = Geo.Scatter(id, MaxDots);
                _dotPoints[id] = DotCache[id];
                _regionColor[id] = BaseLand;
                _area[id] = Geo.Regions()[id].Sum(country => country.Rings.Sum(ring => Geo.RingArea(ring)));
            }
            _geom = ChartGeometry.Regions(DotCache);
            double tGeom = sw.Elapsed.TotalMilliseconds;

            ChartPlate.Load();
            _sea = Layer(DrawSea);
            _depths = Layer(DrawDepths);
            _land = Layer(DrawLand);
            _grain = new VisualElement { pickingMode = PickingMode.Ignore, name = "land-grain" };
            _grain.style.position = Position.Absolute;
            _grain.style.backgroundImage = LandGrain.Texture(_world);
            _grain.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            hierarchy.Add(_grain);
            double tPlate = sw.Elapsed.TotalMilliseconds;

            _relief = Layer(DrawRelief);
            _borders = Layer(DrawBorders);
            _dots = Layer(DrawDots);
            _fx = Layer(DrawFx);
            _wake = Layer(DrawWake);
            _flash = Layer(DrawFlash);
            _blot = Layer(DrawBlot);
            Kit.SetVisible(_wake, false);
            Kit.SetVisible(_flash, false);
            Kit.SetVisible(_blot, false);
            _labels = new VisualElement { pickingMode = PickingMode.Ignore, name = "labels" };
            Kit.Fill(_labels);
            hierarchy.Add(_labels);

            foreach (var (at, fathoms) in ChartPlate.Soundings)
            {
                Label figure = MapLabel(Fonts.Body, Palette.Alpha(Palette.LampDim, 0.5f), 12, 0f);
                figure.AddToClassList("aw-map-sounding");
                figure.text = fathoms;
                _soundings.Add((figure, at));
            }

            // Discreet sea lettering placed behind region labels.
            foreach (var (seaName, lonLat) in ChartEngraving.SeaNames)
            {
                Label sea = MapLabel(Fonts.DisplayItalic, Palette.Alpha(Palette.LampDim, 0.74f), 16, 0f);
                sea.AddToClassList("aw-map-sea");
                sea.style.unityTextAlign = TextAnchor.MiddleCenter;
                sea.text = seaName;
                _seaLabels.Add((sea, lonLat));
            }

            // Period cartouche labels (drawn only when unobstructed on desktop sizes).
            _cartoucheTitle = MapLabel(Fonts.DisplaySc, Palette.Alpha(Palette.Brass, 0.92f), 13, 0f);
            _cartoucheTitle.AddToClassList("aw-map-cartouche-title");
            _cartoucheTitle.text = "ADMIRALTY CHART · 1908";
            _cartoucheSub = MapLabel(Fonts.DisplayItalic, Palette.Alpha(Palette.LampDim, 0.80f), 11, 0f);
            _cartoucheSub.AddToClassList("aw-map-cartouche-sub");
            _cartoucheSub.text = "Soundings in Fathoms";

            // Region titles: printed dark ink with refined parchment halo — no black box.
            foreach (string id in GameData.RegionIds)
            {
                Label title = MapLabel(Fonts.BodyBold, Palette.Text, 18, 2.3f, Palette.Paper);
                title.AddToClassList("aw-map-title");
                title.style.paddingLeft = title.style.paddingRight = 3;
                title.style.paddingBottom = 1;

                Label count = MapLabel(Fonts.TypeBold, Palette.CultBright, 16, 0f);
                count.name = "map-count-" + id;
                count.AddToClassList("aw-map-count");
                count.style.paddingLeft = count.style.paddingRight = 5;

                Label madness = MapLabel(Fonts.TypeBold, Palette.Omen, 13, 0f);
                madness.name = "map-madness-" + id;
                madness.AddToClassList("aw-map-madness");
                madness.style.paddingLeft = madness.style.paddingRight = 5;

                _regionLabels[id] = (title, count, madness);
            }

            _valeTag = MapLabel(Fonts.TypeBold, Palette.Text, 14, 0f);
            _valeTag.name = "map-vale";
            _valeTag.AddToClassList("aw-map-vale");
            _valeTag.style.paddingLeft = _valeTag.style.paddingRight = 6;
            _valeTag.style.paddingTop = 2;
            _valeTag.style.paddingBottom = 3;

            _north = MapLabel(Fonts.Display, Palette.Brass, 15, 2f, Palette.Desk);
            _north.text = "N";
            _rlyehName = MapLabel(Fonts.DisplayItalic, Palette.OmenBright, 16, 2.5f, Palette.Desk);
            _rlyehName.text = "R'lyeh";
            _rlyehCoords = MapLabel(Fonts.TypeBold, Palette.OmenBright, 12, 2.2f, Palette.Desk);
            _rlyehCoords.text = "47°9′S 126°43′W";

            RegisterCallback<GeometryChangedEvent>(_ => Layout(revealSelection: true));
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCancelEvent>(e => { _touches.Remove(e.pointerId); _pressing = false; });
            RegisterCallback<PointerLeaveEvent>(_ => SetHovered(""));
            RegisterCallback<WheelEvent>(OnWheel);
            schedule.Execute(Tick).Every(33);

            sw.Stop();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_loadLogged)
            {
                _loadLogged = true;
                Debug.Log($"MAP_LOAD_MS: total={sw.Elapsed.TotalMilliseconds:F1} geo={tGeo:F1} geom={(tGeom - tGeo):F1} plate={LandGrain.LastBakeMs:F1} ui={(sw.Elapsed.TotalMilliseconds - tPlate):F1}");
            }
#endif
        }

        VisualElement Layer(Action<MeshGenerationContext> painter)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            Kit.Fill(layer);
            layer.generateVisualContent += painter;
            hierarchy.Add(layer);
            return layer;
        }

        Label MapLabel(string font, Color color, int size = 18, float halo = 3f, Color? haloColor = null)
        {
            Label label = Kit.Label("", size, color, font);
            label.style.position = Position.Absolute;
            label.style.left = 0;
            label.style.top = 0;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
            if (halo > 0)
            {
                Color outline = haloColor ?? Palette.PaperLight;
                // Only the halo copy carries an SDF outline; the foreground ink keeps crisp glyphs.
                Label back = Kit.Label("", size, outline, font);
                back.style.position = Position.Absolute;
                back.style.left = back.style.top = 0;
                back.style.paddingLeft = back.style.paddingRight = back.style.paddingTop = back.style.paddingBottom = 0;
                back.style.marginLeft = back.style.marginRight = back.style.marginTop = back.style.marginBottom = 0;
                back.style.unityTextOutlineWidth = halo;
                back.style.unityTextOutlineColor = outline;
                back.style.display = DisplayStyle.None;
                _labels.Add(back);
                _halos.Add(label, back);
            }
            label.style.display = DisplayStyle.None;
            _labels.Add(label);
            return label;
        }

        public void SetState(GameState next, string selectedId)
        {
            State = next;
            UpdateOffers();
            if (SeaStage != _seaStage) _depths.MarkDirtyRepaint();
            _seaStage = SeaStage;
            string previous = Selected;
            Selected = selectedId ?? "";
            Recolor();
            if (Selected != previous && IsFreeView) Layout(revealSelection: true);
            else UpdateLabels();
            _borders.MarkDirtyRepaint();
            _dots.MarkDirtyRepaint();
        }

        public void RefreshLabels() => UpdateLabels();

        /// <summary>While the rite stands still, the thread to every fallen altar hangs severed.</summary>
        public void SetHalted(bool halted)
        {
            if (_halted == halted) return;
            _halted = halted;
            _fx.MarkDirtyRepaint();
        }

        const float FlashSeconds = 0.6f, BlotSeconds = 2.2f, BlotFade = 0.4f;

        /// <summary>
        /// A threat has landed: the region's outline flares in oxblood and the blow leaves a blot of ink for a
        /// moment. Without motion both simply stand, then go. The clock stops with them.
        /// </summary>
        public void Strike(string regionId)
        {
            if (!_geom.ContainsKey(regionId)) return;
            if (!_struck.Contains(regionId)) _struck.Add(regionId);
            _strikeTime = 0f;
            _flash.style.opacity = _blot.style.opacity = 1f;
            Kit.SetVisible(_flash, true);
            Kit.SetVisible(_blot, true);
            _flash.MarkDirtyRepaint();
            _blot.MarkDirtyRepaint();
            _strikeClock?.Pause();
            _strikeClock = Kit.Still
                ? schedule.Execute(EndStrike).StartingIn((long)(BlotSeconds * 1000))
                : schedule.Execute(FadeStrike).Every(16).Until(() => _struck.Count == 0);
        }

        void FadeStrike(TimerState timer)
        {
            _strikeTime += Mathf.Min(timer.deltaTime / 1000f, 0.1f);
            float left = Mathf.Clamp01(1f - _strikeTime / FlashSeconds);
            _flash.style.opacity = left * left * (3f - 2f * left);
            if (left <= 0f) Kit.SetVisible(_flash, false);
            _blot.style.opacity = Mathf.Clamp01(1f - (_strikeTime - BlotSeconds) / BlotFade);
            if (_strikeTime >= BlotSeconds + BlotFade) EndStrike();
        }

        void EndStrike()
        {
            _struck.Clear();
            Kit.SetVisible(_flash, false);
            Kit.SetVisible(_blot, false);
        }

        const float WakeSeconds = 1.2f;

        /// <summary>
        /// The rite begins. The lamp sinks while the lid closes; then the eye opens wider than it has yet and its
        /// light runs out over the sea and along the threads to the altars. Without motion the open eye and
        /// its light stand for as long, then go. Nothing is left running afterwards.
        /// </summary>
        public void Open()
        {
            if (!ShowRlyeh) return;
            _wakeTime = Kit.Still ? WakeSeconds * 0.62f : 0f;
            Kit.SetVisible(_wake, true);
            _wake.MarkDirtyRepaint();
            _wakeClock?.Pause();
            _wakeClock = Kit.Still
                ? schedule.Execute(() => Kit.SetVisible(_wake, false)).StartingIn((long)(WakeSeconds * 1000))
                : schedule.Execute(Wake).Every(16).Until(() => _wakeTime >= WakeSeconds);
        }

        void Wake(TimerState timer)
        {
            _wakeTime += Mathf.Min(timer.deltaTime / 1000f, 0.1f);
            _wake.MarkDirtyRepaint();
            if (_wakeTime >= WakeSeconds) Kit.SetVisible(_wake, false);
        }

        void DrawWake(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            float t = Mathf.Clamp01(_wakeTime / WakeSeconds);
            float Ease(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
            float shut = Ease(0f, 0.2f), opening = Ease(0.3f, 0.62f), rest = Ease(0.62f, 1f), dark = shut * (1f - Ease(0.3f, 0.75f));
            float light = opening * (1f - rest);
            Vector2 eye = EyeCenter;
            float radius = EyeRadius;
            if (dark > 0) Draw2D.Rect(p, contentRect, Palette.Alpha(Palette.Desk, 0.5f * dark));

            // Fronts shaped like the lid, one behind another.
            for (int k = 0; k < 4; k++)
            {
                float run = Mathf.InverseLerp(0.3f + k * 0.07f, 0.79f + k * 0.07f, t);
                if (run <= 0 || run >= 1) continue;
                float far = radius * (1.1f + 9f * (1f - (1f - run) * (1f - run)));
                var front = new Vector2[65];
                for (int i = 0; i < front.Length; i++)
                {
                    float a = i * Mathf.PI * 2f / 64f, across = Mathf.Cos(a);
                    front[i] = eye + far * new Vector2(across * 1.25f, Mathf.Sin(a) * Mathf.Lerp(1f, 0.72f, across * across));
                }
                Draw2D.Polyline(p, front, Palette.Alpha(k == 0 ? Palette.Lamp : Palette.Brass, (0.85f - k * 0.15f) * (1f - run)), Mathf.Lerp(3.2f, 0.8f, run));
            }
            if (light > 0)
                for (int k = 0; k < 64; k++)
                {
                    Vector2 wind = Draw2D.FromAngle(k * Mathf.PI / 32f);
                    float reach = radius * (k % 4 == 0 ? 3.4f : k % 2 == 0 ? 2.4f : 1.8f) * Mathf.Lerp(0.5f, 1f, opening);
                    Vector2 side = new Vector2(-wind.y, wind.x) * radius * (k % 4 == 0 ? 0.035f : 0.02f);
                    Vector2 foot = eye + wind * radius * 0.9f;
                    Draw2D.Polygon(p, new[] { foot - side, eye + wind * reach, foot + side }, Palette.Alpha(Palette.Lamp, 0.75f * light));
                }
            foreach (var (_, thread) in _threads)
            {
                float head = Mathf.InverseLerp(0.4f, 0.95f, t) * 1.3f;
                int from = Mathf.Max(0, Mathf.FloorToInt((head - 0.3f) * thread.Length)), to = Mathf.Min(thread.Length - 1, Mathf.FloorToInt(head * thread.Length));
                for (int i = from; i < to; i++)
                    if (!Hidden(thread, i)) Draw2D.Line(p, thread[i], thread[i + 1], Palette.Alpha(Palette.Lamp, (i - from + 1f) / (to - from)), 4f);
            }
            float lid = t < 0.3f ? Mathf.Lerp(Tide, 0f, shut) : Mathf.Lerp(0f, 5.2f, opening) + (Tide - 5.2f) * rest;
            ChartEngraving.DrawRose(p, eye, radius, Color.Lerp(TideInk, Palette.Lamp, light), lid);
        }

        void DrawFlash(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            foreach (string id in _struck)
            {
                p.fillColor = Palette.Alpha(Palette.Danger, 0.42f);
                foreach (Vector2[] outline in _geom[id].OutlineChains)
                {
                    if (outline.Length < 4) continue;
                    p.BeginPath();
                    p.MoveTo(ToScreen(outline[0]));
                    for (int i = 1; i < outline.Length; i++) p.LineTo(ToScreen(outline[i]));
                    p.ClosePath();
                    p.Fill(FillRule.NonZero);
                }
                StrokeChains(p, _geom[id].OutlineChains, Palette.Alpha(Palette.Danger, 0.55f), 11f);
                StrokeChains(p, _geom[id].OutlineChains, Palette.Danger, 5.5f);
                StrokeChains(p, _geom[id].OutlineChains, Palette.DangerBright, 1.8f);
            }
        }

        /// <summary>Ink thrown where the threat stood. The same region always blots the same way.</summary>
        void DrawBlot(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Color ink = Palette.Darkened(Palette.Danger, 0.30f);
            foreach (string id in _struck)
            {
                // Without a marker to stand on, it falls beside the name.
                Vector2 at = _threatSpot.TryGetValue(id, out Vector2 spot) ? ToScreen(spot) : ToScreen(Geo.Anchor(id)) + new Vector2(18f, 48f);
                float turn = Array.IndexOf(GameData.RegionIds, id) * 1.7f;
                var edge = new Vector2[120];
                for (int i = 0; i < edge.Length; i++)
                {
                    float a = i * 360f / edge.Length, reach = 12.5f + 1.6f * Mathf.Sin(a * Mathf.Deg2Rad * 3f + turn) + 0.9f * Mathf.Sin(a * Mathf.Deg2Rad * 7f - turn);
                    // Thin spurts of uneven length, thrown at uneven angles.
                    for (int k = 0; k < 11; k++)
                    {
                        float off = Mathf.DeltaAngle(a, k * 33f + 26f * Mathf.Repeat(k * 0.618f + turn, 1f)) / 6f;
                        reach += (2f + 11f * Mathf.Pow(Mathf.Repeat(k * 0.382f + turn * 1.3f, 1f), 2f)) * Mathf.Exp(-off * off);
                    }
                    edge[i] = at + Draw2D.FromAngle(a * Mathf.Deg2Rad) * reach;
                }
                Draw2D.Polyline(p, edge, Palette.Alpha(Palette.PaperLight, 0.55f), 2.6f, true);
                Draw2D.Polygon(p, edge, ink);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f + turn, far = 25f + 17f * Mathf.Repeat(i * 0.618f + turn, 1f);
                    Draw2D.Circle(p, at + Draw2D.FromAngle(a) * far, 1.1f + 2.4f * Mathf.Repeat(i * 0.382f + turn, 1f), ink);
                }
            }
        }

        void Tick(TimerState timer)
        {
            float delta = Mathf.Min(timer.deltaTime / 1000f, 0.1f);
            bool animating = !Kit.Still;
            if (animating) _time += delta;

            if (_tween >= 0)
            {
                _tween = Mathf.Min(1f, _tween + delta / 0.3f);
                float t = 1f - Mathf.Pow(1f - _tween, 4);
                _viewScale = Mathf.Lerp(_fromScale, 1f, t);
                _viewCenter = Vector2.Lerp(_fromCenter, Frame.center, t);
                Layout();
                if (_tween >= 1f) _tween = -1f;
                return;
            }

            // Re-run label layout only when overlays actually move, instead of 60Hz MeasureTextSize polling.
            _sinceObstacleCheck += delta;
            if (_sinceObstacleCheck >= 0.20f)
            {
                _sinceObstacleCheck = 0f;
                int hash = ObstacleHash();
                if (hash != _lastObstacleHash)
                {
                    _lastObstacleHash = hash;
                    UpdateLabels();
                }
            }

            if (!animating) return;

            // Animate pulsing markers and floating omens without touching label layout.
            if (_markers.Count > 0) _fx.MarkDirtyRepaint();

            _sinceDots += delta;
            if (_sinceDots >= 0.12f)
            {
                _sinceDots = 0f;
                if (State != null) _dots.MarkDirtyRepaint();
            }
        }

        int ObstacleHash()
        {
            if (LabelObstacles == null) return 0;
            unchecked
            {
                int h = 17;
                foreach (var node in LabelObstacles())
                {
                    if (!Shown(node)) continue;
                    Rect b = node.worldBound;
                    if (b.width <= 0 || b.height <= 0) continue;
                    h = h * 31 + Mathf.RoundToInt(b.x);
                    h = h * 31 + Mathf.RoundToInt(b.y);
                    h = h * 31 + Mathf.RoundToInt(b.width);
                    h = h * 31 + Mathf.RoundToInt(b.height);
                }
                return h;
            }
        }

        /// <summary>
        /// Text on the chart is made of labels, positioned here before the frame is drawn: UI Toolkit
        /// does not allow changing elements while a layer draws its mesh.
        /// </summary>
        void UpdateLabels()
        {
            if (!(contentRect.width > 0 && contentRect.height > 0)) return;
            _lastObstacleHash = ObstacleHash();
            _fx.MarkDirtyRepaint();
            var blocked = OverlayRects();
            bool grouped = WriteFigures();
            int lettering = Lettering(blocked, grouped);
            if (lettering == _lettering)
            {
                InkNames();
                return;
            }
            _lettering = lettering;
            Array.Clear(_clear, 0, _clear.Length);

            int across = Mathf.CeilToInt(contentRect.width / ClearCell), down = Mathf.CeilToInt(contentRect.height / ClearCell);
            if (_clear.Length != across * down) _clear = new byte[across * down];
            _clearWidth = across;

            Vector2 compass = CompassAt;
            float radius = CompassRadius;
            bool showCompass = ShowCompass;
            if (!showCompass) _north.style.display = DisplayStyle.None;
            else Place(_north, compass + new Vector2(0, -radius * 1.24f - 2f), 0.5f, 1f);

            if (showCompass)
            {
                blocked.Add(Draw2D.Grow(new Rect(compass, Vector2.zero), radius * 0.92f));
                blocked.Add(new Rect(compass.x - 9f, compass.y - radius * 1.24f - 22f, 18f, 22f));
            }
            _leaders.Clear();
            _groupBounds.Clear();

            if (ShowRlyeh)
            {
                Vector2 rlyeh = EyeCenter;
                float radiusEye = EyeRadius;
                blocked.Add(Draw2D.Grow(new Rect(rlyeh, Vector2.zero), radiusEye + 4));
                Color rlyehInk = Stirring ? Palette.Lamp : Palette.CultBright;
                _rlyehName.style.color = _rlyehCoords.style.color = rlyehInk;
                void Inscription(Label label, float offset, float width)
                {
                    var area = new Rect(rlyeh.x - width / 2, rlyeh.y + radiusEye + offset, width, 20);
                    if (area.xMin >= 10 && area.xMax < contentRect.width - 10 && area.yMin >= 10 && area.yMax < contentRect.height - 7)
                    {
                        Place(label, new Vector2(rlyeh.x, area.y), .5f, 0);
                        blocked.Add(area);
                    }
                    else label.style.display = DisplayStyle.None;
                }
                Inscription(_rlyehName, 2, 66);
                Inscription(_rlyehCoords, 22, 140);
            }
            else _rlyehName.style.display = _rlyehCoords.style.display = DisplayStyle.None;

            var placed = PlaceMarkers(blocked);

            foreach (var marker in _markers)
            {
                if (marker.section != "threat") continue;
                string id = marker.region;
                Label text = _threatLabels[id];
                if (grouped)
                {
                    text.style.display = DisplayStyle.None;
                    continue;
                }
                Vector2 at = marker.at;
                Vector2 size = Measure(text, text.text);
                float w = size.x + 10, h = size.y + 4;
                if (contentRect.Contains(at) && TryLabelRect(new Rect(at.x - w * .5f, at.y - 30 - h, w, h), blocked, placed, out Rect rect, 72))
                {
                    Place(text, rect.position, 0, 0);
                    _leaders.Add((at, rect.center, id, true));
                    placed.Add(Draw2D.Grow(rect, 4));
                }
                else text.style.display = DisplayStyle.None;
            }

            PlaceLabels(blocked, placed, grouped);
            PlaceCartoucheAndSeas(blocked, placed);
            LayThreads();
            PlaceSoundings(blocked, placed);
            Engrave();

            foreach (var pair in _halos)
            {
                Label ink = pair.Key, paper = pair.Value;
                paper.text = ink.text;
                paper.style.fontSize = ink.style.fontSize;
                paper.style.letterSpacing = ink.style.letterSpacing;
                paper.style.translate = ink.style.translate;
                paper.style.paddingLeft = ink.style.paddingLeft;
                paper.style.paddingRight = ink.style.paddingRight;
                paper.style.paddingTop = ink.style.paddingTop;
                paper.style.paddingBottom = ink.style.paddingBottom;
                paper.style.display = ink.style.display;
            }
        }

        /// <summary>
        /// Writes this month's figures on their labels, wherever those stand. Returns whether a deadline is
        /// printed with its region's name: a detached one can appear to belong to a neighbouring region.
        /// </summary>
        bool WriteFigures()
        {
            if (State == null) return false;
            bool over = GameEngine.IsOver(State);
            int marks = GameData.RegionIds.Sum(id => (over ? 0 : (State.Regions[id].Threat != null ? 1 : 0) + (State.Regions[id].Opportunity != null ? 1 : 0) + (HasCircle(id) ? 1 : 0)) + (State.Regions[id].Site.Invested ? 1 : 0));
            bool grouped = ShowLabels && (!IsFreeView || marks > 3 && (Kit.Compact || contentRect.height < 340));
            foreach (string id in GameData.RegionIds)
            {
                (Label title, Label count, Label madness) = _regionLabels[id];
                RegionState r = State.Regions[id];
                double followers = r.Population.Followers;
                int mad = followers > 0 ? (int)Math.Round(r.Madness, MidpointRounding.AwayFromZero) : 0;
                bool hasOffer = _offers.TryGetValue(id, out string offer);
                count.text = hasOffer ? offer : followers > 0 ? Format.Count(followers) : "";

                // Apply semantic chip classes without breaking USS transitions.
                bool isLockedOffer = hasOffer && offer == "LOCKED";
                bool isValidOffer = hasOffer && !isLockedOffer;
                count.EnableInClassList("aw-map-count--offer", isValidOffer);
                count.EnableInClassList("aw-map-count--locked", isLockedOffer);
                count.EnableInClassList("aw-map-count--public", !hasOffer && r.Public);
                count.style.color = isLockedOffer ? Palette.Text : (isValidOffer || r.Public ? Palette.Lamp : Palette.CultBright);
                madness.text = mad > 0 && GameEngine.MadnessHigh(r) ? $"MAD {mad}%" : "";

                if (over || r.Threat == null) continue;
                if (!_threatLabels.TryGetValue(id, out Label text))
                {
                    text = MapLabel(Fonts.TypeBold, Palette.Danger, 15, 0f);
                    text.AddToClassList("aw-map-threat");
                    text.style.paddingLeft = text.style.paddingRight = 5;
                    text.style.paddingTop = 1;
                    text.style.paddingBottom = 2;
                    _threatLabels.Add(id, text);
                }
                text.text = Notes.ThreatTag[r.Threat.Kind] + (grouped ? " " : " · ") + (r.Threat.DueMonth - State.ElapsedMonths) + " MO";
            }
            if (ValeExpected)
            {
                int months = State.InspectorDue - State.ElapsedMonths;
                _valeTag.text = $"VALE · {months} MO";
                _valeTag.style.color = months <= 3 ? Palette.Danger : Palette.Text;
            }
            return grouped;
        }

        bool ValeExpected => State != null && State.InspectorRegion != "" && !GameEngine.IsOver(State);

        /// <summary>
        /// Everything that decides where lettering, seals and threads go. Figures are set in a typewriter face, so
        /// one that keeps its number of digits keeps its place and nothing has to be laid out again.
        /// </summary>
        int Lettering(List<Rect> overlays, bool grouped)
        {
            var key = new HashCode();
            key.Add((contentRect.size, _offset, _zoom, _viewScale));
            key.Add((Kit.Compact, ShowLabels, ShowRlyeh, Stirring, grouped, Selected));
            key.Add((ComparingSacrifice, Tide, ValeExpected));
            foreach (Rect rect in overlays) key.Add(Rounded(rect));
            // The style sheet reaches a new label a frame late: its first measure is not the last.
            var type = (_regionLabels["europe"].title.MeasureTextSize("Europe", 0, MeasureMode.Undefined, 0, MeasureMode.Undefined), Kit.PixelScale);
            if (type != _type) _sizes.Clear();
            _type = type;
            key.Add(type);
            if (State == null) return key.ToHashCode();
            bool over = GameEngine.IsOver(State);
            foreach (string id in GameData.RegionIds)
            {
                RegionState r = State.Regions[id];
                key.Add((_regionLabels[id].count.text.Length, _regionLabels[id].madness.text.Length));
                if (!over && r.Threat != null) key.Add((Geo.ThreatPosition(State.Seed, id, r.Threat), _threatLabels[id].text.Length));
                key.Add((!over && r.Opportunity != null, !over && HasCircle(id), r.Site.Invested, r.Site.Invested && GameEngine.MadnessQuickens(State, id)));
            }
            if (ValeExpected) key.Add((State.InspectorRegion, _valeTag.text.Length));
            return key.ToHashCode();
        }

        static (int, int, int, int) Rounded(Rect r) => (Mathf.RoundToInt(r.x), Mathf.RoundToInt(r.y), Mathf.RoundToInt(r.width), Mathf.RoundToInt(r.height));

        /// <summary>Places the period title cartouche and discreet ocean names only where they overlap nothing.</summary>
        void PlaceCartoucheAndSeas(List<Rect> obstacles, List<Rect> placed)
        {
            bool prevCartouche = _showCartouche;
            Rect prevRect = _cartoucheRect;
            _showCartouche = false;

            // The period Admiralty cartouche takes open water: the North Pacific, or a southern corner of the sheet.
            // The sleeper's waves come first, and without room for both it is left out.
            if (!Kit.Compact && contentRect.width >= 760 && contentRect.height >= 360)
            {
                const float cw = 186f, ch = 56f;
                Rect inner = Draw2D.Grow(contentRect, -20f);
                foreach (Vector2 anchor in new[] { ToScreen(Geo.Project(-156f, 10f)), inner.max, new Vector2(ToScreen(Geo.Project(75f, -50f)).x, inner.yMax) })
                {
                    Rect candidate = new Rect(anchor.x - cw * 0.5f, anchor.y - ch * 0.5f, cw, ch);
                    candidate.x = Mathf.Clamp(candidate.x, inner.xMin, inner.xMax - cw);
                    candidate.y = Mathf.Clamp(candidate.y, inner.yMin, inner.yMax - ch);
                    if (Ashore(Draw2D.Grow(candidate, 6f)) || InWaves(candidate) || obstacles.Any(o => o.Overlaps(candidate)) || placed.Any(o => o.Overlaps(candidate))) continue;
                    _showCartouche = true;
                    _cartoucheRect = candidate;
                    placed.Add(Draw2D.Grow(candidate, 4f));
                    Place(_cartoucheTitle, new Vector2(candidate.center.x, candidate.yMin + 9f), 0.5f, 0f);
                    Place(_cartoucheSub, new Vector2(candidate.center.x, candidate.yMin + 26f), 0.5f, 0f);
                    break;
                }
            }

            if (!_showCartouche)
            {
                _cartoucheTitle.style.display = DisplayStyle.None;
                _cartoucheSub.style.display = DisplayStyle.None;
            }
            if (prevCartouche != _showCartouche || prevRect != _cartoucheRect)
                _borders.MarkDirtyRepaint();

            // Discreet sea names: hidden on compact viewports or whenever any label/marker is nearby.
            bool allowSeas = !Kit.Compact && contentRect.height >= 340 && contentRect.width >= 680;
            Rect view = Draw2D.Grow(contentRect, -16f);
            foreach (var (sea, lonLat) in _seaLabels)
            {
                if (!allowSeas)
                {
                    sea.style.display = DisplayStyle.None;
                    continue;
                }
                Vector2 at = ToScreen(Geo.Project(lonLat));
                Vector2 size = Measure(sea, sea.text);
                Rect rect = new Rect(at.x - size.x * 0.5f, at.y - size.y * 0.5f, size.x + 8f, size.y + 4f);
                bool ok = rect.xMin >= view.xMin && rect.xMax <= view.xMax && rect.yMin >= view.yMin && rect.yMax <= view.yMax;
                if (ok) ok = !Ashore(Draw2D.Grow(rect, 6f));
                if (ok)
                    foreach (Rect o in obstacles) if (rect.Overlaps(o)) { ok = false; break; }
                if (ok)
                    foreach (Rect p in placed) if (rect.Overlaps(p)) { ok = false; break; }
                if (ok)
                {
                    Place(sea, at, 0.5f, 0.5f);
                    placed.Add(Draw2D.Grow(rect, 3f));
                }
                else sea.style.display = DisplayStyle.None;
            }
        }

        /// <summary>Whether a shore lies under a rectangle of the view. An islet does not count.</summary>
        bool Ashore(Rect rect)
        {
            int land = 0;
            for (float y = rect.yMin; y <= rect.yMax; y += rect.height / 6f)
                for (float x = rect.xMin; x <= rect.xMax; x += rect.width / 24f)
                    if (LandGrain.RegionAt(ToWorld(new Vector2(x, y))) >= 0 && ++land > 2) return true;
            return false;
        }

        /// <summary>Whether a rectangle reaches the lid that the isobaths close around R'lyeh.</summary>
        bool InWaves(Rect rect)
        {
            if (!ShowRlyeh) return false;
            Vector2 off = new Vector2(Mathf.Clamp(EyeCenter.x, rect.xMin, rect.xMax), Mathf.Clamp(EyeCenter.y, rect.yMin, rect.yMax)) - EyeCenter;
            return Vector2.Scale(off, new Vector2(1f / 3f, 1f / 2.3f)).sqrMagnitude < EyeRadius * EyeRadius;
        }

        /// <summary>Figures fill the open water that nothing else needs.</summary>
        void PlaceSoundings(List<Rect> obstacles, List<Rect> placed)
        {
            bool room = !Kit.Compact && contentRect.height >= 260 && _zoom >= 0.7f;
            Rect view = Draw2D.Grow(contentRect, -22f);
            if (_soundingSize.x <= 0) _soundingSize = _soundings[0].label.MeasureTextSize("0000", 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
            foreach (var (figure, world) in _soundings)
            {
                Rect rect = new Rect(ToScreen(world) - _soundingSize * 0.5f, _soundingSize);
                bool clear = room && view.Contains(rect.min) && view.Contains(rect.max);
                for (int i = 0; clear && i < obstacles.Count; i++) clear = !rect.Overlaps(obstacles[i]);
                for (int i = 0; clear && i < placed.Count; i++) clear = !rect.Overlaps(placed[i]);
                Rect berth = Draw2D.Grow(rect, 5f);
                foreach (var (_, thread) in _threads)
                    for (int i = 0; clear && i < thread.Length; i++) clear = !berth.Contains(thread[i]);
                figure.style.display = clear ? DisplayStyle.Flex : DisplayStyle.None;
                if (!clear) continue;
                figure.style.translate = new Translate(rect.x, rect.y);
                Clear(Draw2D.Grow(rect, 2f), Figures);
            }
        }

        void Clear(Rect rect, byte kind)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(rect.xMin / ClearCell)), x1 = Mathf.Min(_clearWidth, Mathf.CeilToInt(rect.xMax / ClearCell));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(rect.yMin / ClearCell)), y1 = Mathf.Min(_clear.Length / _clearWidth, Mathf.CeilToInt(rect.yMax / ClearCell));
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++) _clear[y * _clearWidth + x] |= kind;
        }

        bool Lettered(Vector2 at, byte kinds = Names)
        {
            int x = (int)(at.x / ClearCell), y = (int)(at.y / ClearCell);
            return at.x >= 0 && at.y >= 0 && x < _clearWidth && y * _clearWidth + x < _clear.Length && (_clear[y * _clearWidth + x] & kinds) != 0;
        }

        /// <summary>Cuts the plates again when the lettering they leave room for has moved.</summary>
        void Engrave()
        {
            int hash = 17;
            unchecked
            {
                foreach (byte cell in _clear) hash = hash * 31 + cell;
            }
            if (hash == _clearHash) return;
            _clearHash = hash;
            _depths.MarkDirtyRepaint();
            _land.MarkDirtyRepaint();
            _relief.MarkDirtyRepaint();
            _borders.MarkDirtyRepaint();
        }

        static bool Shown(VisualElement node)
        {
            for (var p = node; p != null; p = p.parent)
                if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden) return false;
            return node != null && node.panel != null;
        }

        List<Rect> OverlayRects()
        {
            var rects = new List<Rect>();
            if (LabelObstacles != null)
                foreach (var node in LabelObstacles())
                    if (Shown(node) && node.worldBound.width > 0 && node.worldBound.height > 0)
                        rects.Add(Draw2D.Grow(this.WorldToLocal(node.worldBound), 5));
            return rects;
        }

        // Search nearby free space. An occluded name waits rather than naming a different landmass.
        bool TryLabelRect(Rect desired, List<Rect> obstacles, List<Rect> placed, out Rect result, float maxShift = 120)
        {
            Rect view = Draw2D.Grow(contentRect, -10f);
            result = default;
            if (desired.width > view.width || desired.height > view.height) return false;
            float yLow = view.yMin, yHigh = view.yMax - desired.height;

            Vector2 start = new Vector2(
                Mathf.Clamp(desired.x, view.xMin, view.xMax - desired.width),
                Mathf.Clamp(desired.y, yLow, yHigh));
            float best = float.PositiveInfinity;
            Rect resultLocal = default;

            void Try(Vector2 position)
            {
                var candidate = new Rect(position, desired.size);
                if (candidate.xMin < view.xMin || candidate.yMin < yLow || candidate.xMax > view.xMax || candidate.yMax > view.yMax + 0.01f) return;
                if (obstacles != null)
                    foreach (Rect rect in obstacles) if (candidate.Overlaps(rect)) return;
                foreach (Rect rect in placed) if (candidate.Overlaps(rect)) return;
                float distance = (position - desired.position).sqrMagnitude;
                if (distance > maxShift * maxShift) return;
                if (distance < best) { best = distance; resultLocal = candidate; }
            }

            Try(start);
            if (best == float.PositiveInfinity)
            {
                float step = maxShift > 160 ? 6f : 8f;
                for (float y = Mathf.Max(yLow, start.y - maxShift); y <= Mathf.Min(yHigh, start.y + maxShift); y += step)
                    for (float x = Mathf.Max(view.xMin, start.x - maxShift); x <= Mathf.Min(view.xMax - desired.width, start.x + maxShift); x += step)
                        Try(new Vector2(x, y));
            }
            result = resultLocal;
            return best < float.PositiveInfinity;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal bool LayoutGeometryValid => _zoom > 0 && !float.IsNaN(_zoom) && !float.IsNaN(_viewCenter.x)
            && !float.IsNaN(_viewCenter.y) && contentRect.width > 0 && contentRect.height > 0;
        internal IEnumerable<Label> LayoutLabels
        {
            get
            {
                foreach (var pair in _regionLabels.Values) { yield return pair.title; yield return pair.count; yield return pair.madness; }
                foreach (var label in _threatLabels.Values) yield return label;
                yield return _valeTag;
            }
        }

        internal Vector2 LayoutMarker(string id, string section) =>
            this.LocalToWorld(_markers.First(m => m.region == id && m.section == section).at);

        /// <summary>Marks in view that stand off their region's land without a line to it.</summary>
        internal List<string> MarkerStrays() => _markers.Where(m => contentRect.Contains(m.at) && !OnLand(m.region, m.at) &&
            !_leaders.Any(l => !l.threat && l.region == m.region && l.to == m.at && OnLand(l.region, l.from)))
            .Select(m => $"{m.region} {m.section}").ToList();

        internal IEnumerable<string> LayoutMissingNames =>
            _regionLabels.Where(p => !Shown(p.Value.title)).Select(p => p.Key);

        internal bool LayoutNorthSouthValid()
        {
            Label north = _regionLabels["europe"].title, south = _regionLabels["africa"].title;
            return !Shown(north) || !Shown(south) || north.worldBound.center.y < south.worldBound.center.y;
        }

        /// <summary>What the first visible label or marker that answers a tap for something else is, or null.</summary>
        internal string LayoutWrongPick()
        {
            bool Matches(Label label, string id, string section = "")
            {
                if (!Shown(label)) return true;
                Rect rect = this.WorldToLocal(label.worldBound);
                if (!(rect.width > 0 && rect.height > 0)) return false;
                return Pick(rect.center) == (id, section)
                    && Pick(new Vector2(rect.xMin + 1, rect.center.y)) == (id, section)
                    && Pick(new Vector2(rect.xMax - 1, rect.center.y)) == (id, section);
            }
            foreach (var pair in _regionLabels)
            {
                var labels = pair.Value;
                if (!Matches(labels.title, pair.Key) || !Matches(labels.count, pair.Key) || !Matches(labels.madness, pair.Key)) return pair.Key + " label";
            }
            foreach (var pair in _threatLabels)
                if (!Matches(pair.Value, pair.Key, "threat")) return pair.Key + " threat tag";
            if (ValeExpected && !Matches(_valeTag, State.InspectorRegion, "vale")) return "Vale tag";
            foreach (var marker in _markers)
            {
                if (contentRect.Contains(marker.at) && Pick(marker.at) != (marker.region, marker.section)) return $"{marker.region} {marker.section} marker picks {Pick(marker.at)}";
                if (marker.section != "threat" || IsFreeView || !ShowLabels || Selected != "") continue;
                var tag = _threatLabels[marker.region];
                if (!Shown(tag) || !_groupBounds.TryGetValue(marker.region, out Rect group) ||
                    !group.Contains(this.WorldToLocal(tag.worldBound.center))) return marker.region + " threat tag away from its group";
            }
            foreach (var line in _leaders)
                if (line.threat && !_markers.Any(m => m.region == line.region && m.section == "threat" && m.at == line.from)) return line.region + " guide line";
            return null;
        }
#endif

        // On a phone the open water goes to names and threads.
        bool ShowCompass => contentRect.height >= 340;
        Vector2 CompassAt => ToScreen(Geo.Project(-24, -44));
        float CompassRadius => Mathf.Clamp(FitZoom() * 26f, 22f, 40f);

        bool ShowRlyeh => State == null ? OldGods.All.Count == 1 : State.God == OldGods.Cthulhu;
        bool Stirring => ShowRlyeh && State != null && (State.Status == "alignment" || State.Status == "awakening" || State.Status == "won");

        // The rose is part of the chart: it keeps its place among the isobaths at any zoom, a little north
        // of the coordinates so that they fit beneath it.
        Vector2 EyeCenter => ToScreen(Geo.Project(Rlyeh) + Vector2.down * ChartPlate.EyeRadius * 1.65f);
        float EyeRadius => Mathf.Max(14f, ChartPlate.EyeRadius * _zoom);
        Color TideInk => Stirring ? Palette.Brass : Palette.CultBright;
        int Tide => !ShowRlyeh || State == null || State.Status == "lost" ? 0 : Stirring ? 3 :
            Mathf.Min(2, GameData.RegionIds.Count(id => State.Regions[id].Site.Invested));

        /// <summary>Which of the engraved seas is showing, from asleep to the last months of the rite.</summary>
        int SeaStage => Tide < 3 ? Tide : RiteProgress > 0.5f ? 5 : State.Status == "alignment" ? 3 : 4;

        float RiteProgress
        {
            get
            {
                if (!ShowRlyeh || State == null) return 0f;
                if (State.Status == "won") return 1f;
                if (State.Status != "awakening" || !(State.Progress is CthulhuProgress cp)) return 0f;
                return Mathf.Clamp01(cp.FinalProgress / (float)Mathf.Max(1, cp.RiteMonthsRequired));
            }
        }

        // --- View -------------------------------------------------------------------------

        /// <summary>What the full chart shows. On a phone the ice and the empty ocean would cost the lands their size.</summary>
        Rect Frame => Kit.Compact ? _peopled : _world;

        float FitZoom()
        {
            Rect r = contentRect;
            return Mathf.Min(r.width / Frame.width, r.height / Frame.height);
        }

        void Layout(bool revealSelection = false)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0 || float.IsNaN(r.width) || float.IsNaN(r.height)) return;
            _zoom = FitZoom() * _viewScale;
            _viewCenter = ClampCenter(_viewCenter, _zoom);
            _lean = Vector2.zero;
            _offset = r.size * 0.5f - _viewCenter * _zoom;
            // Opening the case file may also shrink the viewport after SetState.
            if (revealSelection && IsFreeView && !string.IsNullOrEmpty(Selected))
            {
                Vector2 anchor = Geo.Anchor(Selected);
                if (!Draw2D.Grow(r, -24).Contains(ToScreen(anchor)))
                {
                    _viewCenter = ClampCenter(anchor, _zoom);
                    _offset = r.size * 0.5f - _viewCenter * _zoom;
                }
            }
            if (ShowRlyeh && IsFreeView && !_held) Lean();
            _wake.MarkDirtyRepaint();
            if (_struck.Count > 0)
            {
                _flash.MarkDirtyRepaint();
                _blot.MarkDirtyRepaint();
            }
            Vector2 min = ToScreen(_world.min);
            _grain.style.left = min.x;
            _grain.style.top = min.y;
            _grain.style.width = _world.width * _zoom;
            _grain.style.height = _world.height * _zoom;
            _sea.MarkDirtyRepaint();
            _depths.MarkDirtyRepaint();
            _relief.MarkDirtyRepaint();
            _land.MarkDirtyRepaint();
            _borders.MarkDirtyRepaint();
            _dots.MarkDirtyRepaint();
            UpdateLabels();
        }

        /// <summary>
        /// Zooming from the wheel or the keys keeps the sleeper whole: while the frame would only clip the rose the
        /// view gives way, and lets it go little by little once it is far out. The result depends on the view
        /// alone, so it does not build up from one step to the next.
        /// </summary>
        void Lean()
        {
            float reach = EyeRadius * 1.08f + 14f, limit = EyeRadius * 1.6f;
            Vector2 eye = EyeCenter, size = contentRect.size;
            // Below the rose go its name and its position.
            var need = new Vector2(Mathf.Max(0f, reach - eye.x) - Mathf.Max(0f, eye.x + reach - size.x),
                Mathf.Max(0f, reach - eye.y) - Mathf.Max(0f, eye.y + reach + 40f - size.y));
            float amount = need.magnitude;
            if (amount > limit) need *= Mathf.Max(0f, 2f * limit - amount) / amount;
            Vector2 center = ClampCenter(_viewCenter - need / _zoom, _zoom);
            _lean = (_viewCenter - center) * _zoom;
            _offset += _lean;
        }

        /// <summary>From here on the player holds the chart: it stays where the hand puts it.</summary>
        void Hold()
        {
            _viewCenter -= _lean / _zoom;
            _lean = Vector2.zero;
            _held = true;
        }

        /// <summary>Keeps the world covering the view where it is big enough to, and as near the full chart as it can where not.</summary>
        Vector2 ClampCenter(Vector2 center, float zoom)
        {
            if (!IsFreeView && _tween < 0) center = Frame.center;
            Vector2 half = contentRect.size * 0.5f / zoom;
            for (int axis = 0; axis < 2; axis++)
            {
                float low = _world.min[axis] + half[axis];
                float high = _world.max[axis] - half[axis];
                center[axis] = Mathf.Clamp(low <= high ? center[axis] : Frame.center[axis], Mathf.Min(low, high), Mathf.Max(low, high));
            }
            return center;
        }

        public bool IsFreeView => _viewScale > 1.01f;

        /// <summary>Zooms by <paramref name="factor"/> keeping the world point under <paramref name="at"/> still.</summary>
        public void ZoomAt(Vector2 at, float factor)
        {
            if (!IsFreeView) _held = false;
            ZoomAt(at, at, factor);
        }

        // Transform both touches together so the old midpoint lands at the new one.
        void ZoomAt(Vector2 from, Vector2 to, float factor)
        {
            Vector2 before = ToWorld(from - _lean);
            _viewScale = Mathf.Clamp(_viewScale * factor, 1f, MaxViewScale);
            float zoom = FitZoom() * _viewScale;
            _viewCenter = before + (contentRect.size * 0.5f - to) / zoom;
            _tween = -1f;
            Layout();
            ViewChanged?.Invoke(IsFreeView);
        }

        public void PanBy(Vector2 pixels)
        {
            Hold();
            _viewCenter -= pixels / _zoom;
            Layout();
        }

        public void ResetView()
        {
            if (Kit.Still || panel == null)
            {
                _viewScale = 1f;
                _viewCenter = Frame.center;
                _tween = -1f;
                Layout();
            }
            else
            {
                _fromScale = _viewScale;
                Hold();
                _fromCenter = _viewCenter;
                _tween = 0f;
            }
            ViewChanged?.Invoke(false);
        }

        public Vector2 ToScreen(Vector2 world) => world * _zoom + _offset;

        Vector2 ToWorld(Vector2 local) => (local - _offset) / _zoom;

        // --- Input ------------------------------------------------------------------------

        void OnPointerDown(PointerDownEvent e)
        {
            if (e.pointerType == PointerType.touch)
            {
                _touches[e.pointerId] = e.localPosition;
                if (_touches.Count >= 2)
                {
                    this.CapturePointer(e.pointerId);
                    _gesture = true;
                    _pinchDistance = PairDistance();
                    return;
                }
            }
            if (e.button != 0) return;
            _pressing = true;
            _dragging = false;
            _moved = false;
            _gesture = _touches.Count >= 2;
            _pressAt = e.localPosition;
            this.CapturePointer(e.pointerId);
        }

        void OnPointerMove(PointerMoveEvent e)
        {
            Vector2 position = e.localPosition;
            if (e.pointerType == PointerType.touch && _touches.ContainsKey(e.pointerId) && _touches.Count >= 2)
            {
                Vector2 before = PairMiddle();
                _touches[e.pointerId] = position;
                float distance = PairDistance();
                float factor = _pinchDistance > 0 && distance > 0 ? distance / _pinchDistance : 1f;
                Hold();
                ZoomAt(before, PairMiddle(), factor);
                _pinchDistance = distance;
                return;
            }
            if (e.pointerType == PointerType.touch) _touches[e.pointerId] = position;
            if (_pressing && !_gesture)
            {
                if (!_moved && Vector2.Distance(position, _pressAt) > DragThreshold)
                {
                    _moved = true;
                    _dragging = IsFreeView;
                }
                if (_dragging)
                {
                    PanBy(position - _pressAt);
                    _pressAt = position;
                    return;
                }
            }
            if (e.pointerType != PointerType.touch)
            {
                var hit = Pick(position);
                SetHovered(hit.region, hit.section);
            }
        }

        void OnPointerUp(PointerUpEvent e)
        {
            bool touch = e.pointerType == PointerType.touch;
            if (touch) _touches.Remove(e.pointerId);
            if (this.HasPointerCapture(e.pointerId)) this.ReleasePointer(e.pointerId);
            if (e.button != 0 && !touch) return;
            bool picked = _pressing && !_moved && !_gesture;
            _pressing = false;
            _dragging = false;
            if (touch && _touches.Count == 0) _gesture = false;
            if (!picked) return;
            var hit = Pick(e.localPosition);
            if (string.IsNullOrEmpty(hit.region)) return;
            if (hit.section == "vale") ValePressed?.Invoke(hit.region);
            else if (hit.section != "" && MarkerPressed != null) MarkerPressed.Invoke(hit.region, hit.section);
            else RegionPressed?.Invoke(hit.region);
        }

        void OnWheel(WheelEvent e)
        {
            if (Mathf.Abs(e.delta.y) <= Mathf.Abs(e.delta.x)) return;
            ZoomAt(e.localMousePosition, e.delta.y < 0 ? 1.15f : 1f / 1.15f);
            e.StopPropagation();
        }

        float PairDistance()
        {
            if (_touches.Count < 2) return 0;
            var points = new List<Vector2>(_touches.Values);
            return Vector2.Distance(points[0], points[1]);
        }

        Vector2 PairMiddle()
        {
            if (_touches.Count < 2) return Vector2.zero;
            var points = new List<Vector2>(_touches.Values);
            return (points[0] + points[1]) * 0.5f;
        }

        void SetHovered(string id, string section = "")
        {
            if (id == Hovered && section == _hoverSection) return;
            _hoverSection = section;
            Hovered = id;
            Recolor();
            _borders.MarkDirtyRepaint();
            InkNames();
            RegionHovered?.Invoke(id);
        }

        void InkNames()
        {
            _astride.Clear();
            foreach (var pair in _regionLabels)
            {
                string id = pair.Key;
                Label title = pair.Value.title;
                title.EnableInClassList("aw-map-title--selected", id == Selected);
                title.EnableInClassList("aw-map-title--hover", id == Hovered && id != Selected);
                InkTitle(id);
                if (!_grounds.TryGetValue(id, out var under)) continue;
                bool even = under.touched == 1 || under.touched == 2 << Array.IndexOf(GameData.RegionIds, id) && Contrast(TitleInk(id).ink, _regionColor[id]) >= 5.5f;
                if (!even) _astride.Add(id);
            }
        }

        /// <summary>
        /// Dark ink on pale land; light ink on the sea, over open worship and wherever Madness has darkened the
        /// wash. The ground is the land's own colour carried further from the ink, so it only clears the ground.
        /// </summary>
        (Color ink, Color ground) TitleInk(string id)
        {
            bool selected = id == Selected, hovered = id == Hovered, sea = _grounds.TryGetValue(id, out var under) && under.sea * 2 > GroundSamples;
            RegionState region = State?.Regions[id];
            bool held = region != null && region.Population.Followers > 0;
            Color land = _regionColor[id];
            bool light = sea || !selected && held && (region.Public || Contrast(Palette.Text, land) < 4.5f);
            return (!light ? Palette.Text : selected || hovered ? Palette.Brass : Palette.Lamp,
                light ? (sea ? Palette.Desk : Color.Lerp(land, Palette.Desk, 0.88f))
                    : selected || hovered ? Palette.Lamp : Color.Lerp(land, Palette.PaperLight, held ? 0.72f : 0.38f));
        }

        void InkTitle(string id)
        {
            Label title = _regionLabels[id].title, halo = _halos[title];
            (Color ink, Color ground) = TitleInk(id);
            title.style.color = ink;
            halo.style.color = halo.style.unityTextOutlineColor = ground;
            halo.style.unityTextOutlineWidth = 2.6f;
        }

        /// <summary>
        /// Where a shore or a frontier runs under a name the plate is wiped even, just enough for its letters to
        /// read at 4.5:1 on both sides.
        /// </summary>
        void WipeGrounds(MeshGenerationContext context)
        {
            Burin.Begin(scaledPixelsPerPoint);
            foreach (string id in _astride)
            {
                (Color ink, Color ground) = TitleInk(id);
                (_, int touched, Rect name) = _grounds[id];
                float strength = 0.5f;
                for (int i = 0; i <= GameData.RegionIds.Length; i++)
                {
                    if ((touched & 1 << i) == 0) continue;
                    Color under = i == 0 ? Shallows : _regionColor[GameData.RegionIds[i - 1]];
                    while (strength < 0.95f && Contrast(ink, Color.Lerp(under, ground, strength)) < 5.5f) strength += 0.05f;
                }
                Burin.Wipe(Rect.MinMaxRect(name.xMin - 1f, name.yMin + name.height * 0.18f, name.xMax + 1f, name.yMax - name.height * 0.14f), 5f, Palette.Alpha(ground, strength));
            }
            Burin.Print(context);
        }

        /// <summary>
        /// Every ground a letter of a name stands on: 1 for the sea, then a bit for each region. Finer than the census
        /// that seats it, because the tip of India is narrower than one letter; a mere touch does not count.
        /// </summary>
        int Touched(Rect name)
        {
            const int Columns = 32, Rows = 4;
            var met = new int[GameData.RegionIds.Length + 1];
            int touched = 0;
            for (int i = 0; i < Columns * Rows; i++)
            {
                int ground = LandGrain.RegionAt(ToWorld(name.position + Vector2.Scale(name.size, new Vector2(i % Columns / (Columns - 1f), 0.2f + 0.2f * (i / Columns))))) + 1;
                if (++met[ground] == 4) touched |= 1 << ground;
            }
            return touched;
        }

        /// <summary>WCAG contrast ratio of two opaque colours.</summary>
        static float Contrast(Color a, Color b)
        {
            float Luminance(Color c) => 0.2126f * c.linear.r + 0.7152f * c.linear.g + 0.0722f * c.linear.b;
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        /// <summary>Pick in paint order, using the actual translated bounds of each visible label.</summary>
        (string region, string section) Pick(Vector2 local)
        {
            if (!contentRect.Contains(local)) return ("", "");
            Vector2 point = this.LocalToWorld(local);
            bool Hit(Label label) => Shown(label) && label.worldBound.Contains(point);
            foreach (var pair in _threatLabels)
                if (Hit(pair.Value)) return (pair.Key, "threat");
            if (ValeExpected && Hit(_valeTag)) return (State.InspectorRegion, "vale");
            foreach (var pair in _regionLabels)
                if (Hit(pair.Value.title) || Hit(pair.Value.count) || Hit(pair.Value.madness)) return (pair.Key, "");
            // Convert the touch target from screen pixels, independently of text scale.
            float tapRadius = Kit.Touch ? 22f * Mathf.Min(panel.visualTree.worldBound.width, panel.visualTree.worldBound.height)
                / Mathf.Max(1, GameStorage.ViewportShortSide()) : 0;
            float nearest = float.PositiveInfinity;
            (string region, string section) best = ("", "");
            foreach (var marker in _markers)
            {
                if (!contentRect.Contains(marker.at)) continue;
                float radius = Mathf.Max(tapRadius, marker.radius);
                float distance = (local - marker.at).sqrMagnitude;
                if (distance > radius * radius || distance >= nearest) continue;
                nearest = distance;
                best = (marker.region, marker.section);
            }
            if (best.region != "") return best;
            return (Geo.RegionAt(ToWorld(local)), "");
        }

        // --- Colour -----------------------------------------------------------------------

        float Share(string id)
        {
            if (State == null) return 0;
            RegionState r = State.Regions[id];
            return (float)(r.Population.Followers / Math.Max(1.0, Derived.Capacity(r)));
        }

        void Recolor()
        {
            foreach (string id in GameData.RegionIds)
            {
                Color color = BaseLand;
                bool hasCell = false;
                if (State != null)
                {
                    RegionState r = State.Regions[id];
                    if (r.Population.Followers > 0)
                    {
                        hasCell = true;
                        float share = Share(id);
                        float tint = Mathf.Clamp01((r.Public ? 0.80f : 0.55f) + share * 1.55f);
                        // Clandestine stains gently; open worship saturates deeper (paired with cross-hatching).
                        color = Color.Lerp(BaseLand, r.Public ? PublicWash : ClandestineWash, tint);
                        if (r.Madness > 0)
                        {
                            float madTint = Mathf.Clamp01((float)(r.Madness / 100.0) * 0.50f);
                            color = Color.Lerp(color, MadnessWash, madTint);
                        }
                    }
                }
                if (id == Hovered && id != Selected) color = Palette.Lightened(color, 0.11f);
                if (id == Selected) color = hasCell ? Color.Lerp(SelectedVellum, color, 0.16f) : SelectedVellum;
                // Gentle lift for Oceania so GameScreen's corner lamp vignette never dims it.
                if (id == "oceania" && id != Selected && !(State?.Regions[id].Public ?? false)) color = Palette.Lightened(color, 0.08f);
                _regionColor[id] = color;
            }
            _land.MarkDirtyRepaint();
        }

        // --- Drawing ----------------------------------------------------------------------

        List<Vector2> Meridian(float lon, float fromLat, float toLat)
        {
            var line = new List<Vector2>(37);
            for (int k = 0; k <= 36; k++) line.Add(ToScreen(Geo.Project(lon, Mathf.Lerp(fromLat, toLat, k / 36f))));
            return line;
        }

        List<Vector2> Parallel(float lat, float fromLon = -260, float toLon = 260)
        {
            var line = new List<Vector2>(61);
            for (int k = 0; k <= 60; k++) line.Add(ToScreen(Geo.Project(Mathf.Lerp(fromLon, toLon, k / 60f), lat)));
            return line;
        }

        /// <summary>The sea's ground and its ruled lines: graticule, Equator and tropics.</summary>
        void DrawSea(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            Draw2D.Rect(p, contentRect, Palette.Ocean);

            Color grid = Palette.Alpha(Palette.OceanLine, 0.62f);
            Color equator = Palette.Alpha(Palette.Lightened(Palette.OceanLine, 0.18f), 0.90f);
            for (int lon = -240; lon <= 240; lon += 30)
                Draw2D.Polyline(p, Meridian(lon, LatRange.x, LatRange.y), grid, 0.8f);
            foreach (int lat in new[] { -40, -20, 0, 20, 40, 60, 80 })
                Draw2D.Polyline(p, Parallel(lat), lat == 0 ? equator : grid, lat == 0 ? 1.05f : 0.8f);

            if (Kit.Compact) return;
            Color tropic = Palette.Alpha(Palette.OceanLine, 0.52f);
            foreach (float lat in new[] { -23.5f, 23.5f })
                DrawDashedPolyline(p, Parallel(lat), tropic, 0.7f, 6f, 6f);
        }

        /// <summary>
        /// Water lines and isobaths. With every site the trench at R'lyeh deepens and the contours of all the
        /// oceans bend further towards it, until they close into the lid that opens on the cover.
        /// </summary>
        void DrawDepths(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            float density = _zoom * scaledPixelsPerPoint;
            float swell = Mathf.Clamp(Mathf.Sqrt(_zoom), 0.7f, 1.6f);
            Rect view = Draw2D.Grow(contentRect, 4f);
            Burin.Begin(scaledPixelsPerPoint);

            if (ShowRlyeh)
            {
                int stage = SeaStage;
                Vector2 eye = EyeCenter;
                float reach = EyeRadius;
                Burin.Pool(eye, new Vector2(3.4f + stage * 0.5f, 2.5f + stage * 0.25f) * reach, Palette.Alpha(Palette.Desk, 0.62f + stage * 0.06f));
                // Every wind on the sheet blows from the sleeper once the stars are right.
                if (stage >= 3)
                    for (int k = 0; k < 32; k++)
                    {
                        Vector2 wind = Draw2D.FromAngle(k * Mathf.PI / 16f);
                        float weight = k % 4 == 0 ? 0.30f : 0.16f;
                        for (int step = 0; step <= 8; step++)
                            Burin.To(eye + wind * reach * (1.3f + step * 1.1f), 0.9f, Palette.Alpha(TideInk, weight * (1f - step / 8f)));
                        Burin.Lift();
                    }
                foreach (var line in ChartPlate.Isobaths[stage])
                {
                    // Where the lines would run together, every other one is left out.
                    if (line.Rank == 1 && density < 0.95f || !InView(line.Bounds, view)) continue;
                    for (int i = 0; i < line.Points.Length; i++)
                    {
                        // Down to 0.37 the tone is distance from the lid; below that the burin is leaving the plate at a coast.
                        float weight = line.Tone[i] / 255f, tone = Mathf.Clamp01((weight - 0.37f) / 0.63f);
                        Color ink = Color.Lerp(DepthInk, TideInk, Mathf.Sqrt(tone));
                        Cut(line.Points, i, view, (0.75f + 1.15f * tone) * swell, Palette.Alpha(ink, 0.92f * weight));
                    }
                    Burin.Lift();
                }
            }

            foreach (var line in ChartPlate.WaterLines)
            {
                if (line.Rank > 1 && density < 0.95f || !InView(line.Bounds, view)) continue;
                Color ink = Palette.Alpha(ShoreInk, 0.62f - line.Rank * 0.13f);
                float width = (1.05f - line.Rank * 0.1f) * swell;
                for (int i = 0; i < line.Points.Length; i++) Cut(line.Points, i, view, width, ink);
                Burin.Lift();
            }
            Burin.Print(context);
        }

        /// <summary>Carries a sea line to its next point, lifting the burin over lettering and outside the view.</summary>
        void Cut(Vector2[] points, int i, Rect view, float width, Color ink)
        {
            Vector2 at = ToScreen(points[i]);
            bool shown = view.Contains(at), open = shown && !Lettered(at, Names | Figures);
            if (i > 0)
            {
                Vector2 last = ToScreen(points[i - 1]);
                if (shown || view.Contains(last))
                {
                    int steps = Mathf.CeilToInt(Vector2.Distance(last, at) / ClearCell);
                    Vector2 before = last;
                    bool was = Lettered(last, Names | Figures);
                    for (int k = 1; k < steps; k++)
                    {
                        Vector2 between = Vector2.Lerp(last, at, k / (float)steps);
                        bool blocked = Lettered(between, Names | Figures);
                        // Only the points either side of a gap are needed.
                        if (blocked && !was)
                        {
                            if (k > 1) Burin.To(before, width, ink);
                            Burin.Lift();
                        }
                        else if (!blocked && was) Burin.To(between, width, ink);
                        before = between;
                        was = blocked;
                    }
                    if (!open && !was && steps > 1) Burin.To(before, width, ink);
                }
            }
            if (open) Burin.To(at, width, ink);
            else Burin.Lift();
        }

        bool InView(Rect world, Rect view) => Rect.MinMaxRect(
            world.xMin * _zoom + _offset.x, world.yMin * _zoom + _offset.y, world.xMax * _zoom + _offset.x, world.yMax * _zoom + _offset.y).Overlaps(view);

        /// <summary>Mountains in hachures: short cuts down the slope, crowded at the crest and heavier in its shadow.</summary>
        void DrawRelief(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            float density = _zoom * scaledPixelsPerPoint;
            int stride = density < 1f ? 2 : 1;
            float width = Mathf.Clamp(1.05f * Mathf.Sqrt(_zoom), 0.9f, 2.4f);
            Rect view = Draw2D.Grow(contentRect, 8f);
            Burin.Begin(scaledPixelsPerPoint);
            var cuts = ChartPlate.Relief;
            for (int i = 0; i < cuts.Length; i += stride)
            {
                Vector2 crest = ToScreen(cuts[i].Crest);
                if (!view.Contains(crest)) continue;
                Vector2 foot = ToScreen(cuts[i].Foot);
                if (Lettered(crest) || Lettered(foot)) continue;
                float weight = cuts[i].Weight;
                Burin.Wedge(crest, foot, width * (0.7f + 1.1f * weight), Palette.Alpha(Palette.Text, 0.42f + 0.48f * weight));
            }
            Burin.Print(context);
        }

        /// <summary>Region parchment fills + engraved cult ink hatching (/ clandestine, X public) + Madness tremors.</summary>
        void DrawLand(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            foreach (string id in GameData.RegionIds)
            {
                // One fill per landmass. Filling country by country left the national borders showing as seams.
                p.fillColor = _regionColor[id];
                foreach (Vector2[] outline in _geom[id].OutlineChains)
                {
                    if (outline.Length < 4) continue;
                    p.BeginPath();
                    p.MoveTo(ToScreen(outline[0]));
                    for (int i = 1; i < outline.Length; i++) p.LineTo(ToScreen(outline[i]));
                    p.ClosePath();
                    p.Fill(FillRule.NonZero);
                }
            }

            if (State == null) return;

            // Adaptive hatch stride keeps screen spacing >= 4px when zoomed far out to prevent moire.
            int stride = _zoom < 0.72f ? 2 : 1;
            float strokeW = Mathf.Clamp(_zoom * 0.85f, 0.85f, 1.35f);

            foreach (string id in GameData.RegionIds)
            {
                RegionState r = State.Regions[id];
                if (r.Population.Followers <= 0) continue;
                var data = _geom[id];
                float share = Mathf.Clamp01(Share(id) * 1.4f);
                bool selected = id == Selected;

                // Single diagonal '/' hatch marks clandestine cells; adding '\' cross-hatch marks open worship.
                float slashAlpha = r.Public
                    ? (selected ? 0.34f : 0.38f + share * 0.14f)
                    : (selected ? 0.24f : 0.26f + share * 0.16f);
                DrawHatchSegments(p, data.HatchSlash, Palette.Alpha(CultInk, slashAlpha), strokeW, stride);

                if (r.Public)
                {
                    float crossAlpha = selected ? 0.32f : 0.36f + share * 0.14f;
                    DrawHatchSegments(p, data.HatchBackslash, Palette.Alpha(CultInk, crossAlpha), strokeW, stride);
                }

                // Trembling horizontal bruised-violet ink strokes mark regional Madness without relying on colour alone.
                if (r.Madness > 0)
                {
                    float madFrac = Mathf.Clamp01((float)(r.Madness / 100.0));
                    int pairCount = Mathf.Clamp(Mathf.RoundToInt((data.MadnessStrokes.Count / 2) * (0.25f + madFrac * 0.75f)), 8, data.MadnessStrokes.Count / 2);
                    Color madInk = Palette.Alpha(Palette.OmenDeep, GameEngine.MadnessHigh(r) ? 0.56f : 0.34f + madFrac * 0.18f);
                    p.strokeColor = madInk;
                    p.lineWidth = Mathf.Clamp(_zoom * 1.05f, 1.0f, 1.6f);
                    p.lineCap = LineCap.Round;
                    p.BeginPath();
                    for (int i = 0; i < pairCount * 2; i += 2)
                    {
                        Vector2 a = ToScreen(data.MadnessStrokes[i]);
                        Vector2 b = ToScreen(data.MadnessStrokes[i + 1]);
                        p.MoveTo(a);
                        p.LineTo(b);
                    }
                    p.Stroke();
                }
            }
        }

        void DrawHatchSegments(Painter2D p, List<Vector2> segs, Color color, float width, int stride)
        {
            if (segs.Count < 2) return;
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Butt;
            p.BeginPath();
            int step = stride * 2;
            for (int i = 0; i + 1 < segs.Count; i += step)
            {
                Vector2 a = ToScreen(segs[i]), b = ToScreen(segs[i + 1]);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 4f));
                int from = 0;
                for (int k = 0; k <= steps; k++)
                {
                    if (k < steps && !Lettered(Vector2.Lerp(a, b, (k + 0.5f) / steps))) continue;
                    if (k > from)
                    {
                        p.MoveTo(Vector2.Lerp(a, b, from / (float)steps));
                        p.LineTo(Vector2.Lerp(a, b, k / (float)steps));
                    }
                    from = k + 1;
                }
            }
            p.Stroke();
        }

        void StrokeChains(Painter2D p, List<Vector2[]> chains, Color color, float width)
        {
            if (chains.Count == 0) return;
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            for (int c = 0; c < chains.Count; c++)
            {
                Vector2[] pts = chains[c];
                if (pts.Length < 2) continue;
                p.MoveTo(ToScreen(pts[0]));
                for (int i = 1; i < pts.Length; i++) p.LineTo(ToScreen(pts[i]));
            }
            p.Stroke();
        }

        /// <summary>Draws coastlines with subtle copperplate pressure irregularity (two weighted passes).</summary>
        void StrokeEngravedCoast(Painter2D p, List<Vector2[]> chains)
        {
            // Base engraved shoreline ink.
            StrokeChains(p, chains, Palette.Alpha(Palette.LandEdge, 0.92f), 1.35f);
            // Subtle hand-cut thickening on alternating coastal runs for irregular copperplate weight.
            p.strokeColor = Palette.Alpha(Palette.Text, 0.45f);
            p.lineWidth = 2.0f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            for (int c = 0; c < chains.Count; c++)
            {
                Vector2[] pts = chains[c];
                if (pts.Length < 3) continue;
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    // Emphasize SE-facing shore edges (dx - dy > 0) like NW-lit copperplate engraving.
                    Vector2 d = pts[i + 1] - pts[i];
                    if (d.x + d.y <= 0.1f) continue;
                    p.MoveTo(ToScreen(pts[i]));
                    p.LineTo(ToScreen(pts[i + 1]));
                }
            }
            p.Stroke();
        }

        /// <summary>1908 atlas dash-dot engraving for inter-regional frontiers (zero modern country borders).</summary>
        void StrokeFrontierChains(Painter2D p, List<Vector2[]> chains, Color color, float width)
        {
            if (chains.Count == 0) return;
            for (int c = 0; c < chains.Count; c++)
            {
                Vector2[] worldPts = chains[c];
                if (worldPts.Length < 2) continue;
                var screenPts = new Vector2[worldPts.Length];
                for (int i = 0; i < worldPts.Length; i++) screenPts[i] = ToScreen(worldPts[i]);
                DrawDashDotPolyline(p, screenPts, color, width, 6f, 3.5f, 1.5f, 3.5f);
            }
        }

        // Far along a line, close to the end of a dash, what is left rounds to nothing: always move on.
        const float LeastDash = 0.05f;

        static void DrawDashedPolyline(Painter2D p, IReadOnlyList<Vector2> pts, Color color, float width, float dash, float gap)
        {
            if (pts.Count < 2) return;
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Butt;
            p.BeginPath();
            float cycle = dash + gap;
            float dist = 0f;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.01f) continue;
                Vector2 dir = (b - a) / len;
                float pos = 0f;
                while (pos < len)
                {
                    float phase = (dist + pos) % cycle;
                    bool drawing = phase < dash;
                    float remain = drawing ? dash - phase : cycle - phase;
                    float step = Mathf.Max(LeastDash, Mathf.Min(remain, len - pos));
                    if (drawing && step > 0.25f)
                    {
                        p.MoveTo(a + dir * pos);
                        p.LineTo(a + dir * (pos + step));
                    }
                    pos += step;
                }
                dist += len;
            }
            p.Stroke();
        }

        void DrawDashDotPolyline(Painter2D p, IReadOnlyList<Vector2> pts, Color color, float width,
            float dash, float gap1, float dot, float gap2)
        {
            if (pts.Count < 2) return;
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            float t1 = dash;
            float t2 = t1 + gap1;
            float t3 = t2 + dot;
            float cycle = t3 + gap2;
            float dist = 0f;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float len = Vector2.Distance(a, b);
                if (len < 0.01f) continue;
                if (Mathf.Max(a.x, b.x) < 0 || Mathf.Max(a.y, b.y) < 0 || Mathf.Min(a.x, b.x) > contentRect.width || Mathf.Min(a.y, b.y) > contentRect.height)
                {
                    dist += len;
                    continue;
                }
                Vector2 dir = (b - a) / len;
                float pos = 0f;
                while (pos < len)
                {
                    float phase = (dist + pos) % cycle;
                    bool drawing = phase < t1 || (phase >= t2 && phase < t3);
                    float nextStop = phase < t1 ? t1 : phase < t2 ? t2 : phase < t3 ? t3 : cycle;
                    float step = Mathf.Max(LeastDash, Mathf.Min(nextStop - phase, len - pos));
                    if (drawing && step > 0.15f && !Lettered(a + dir * (pos + step * 0.5f)))
                    {
                        p.MoveTo(a + dir * pos);
                        p.LineTo(a + dir * (pos + step));
                    }
                    pos += step;
                }
                dist += len;
            }
            p.Stroke();
        }

        void DrawBorders(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            Painter2D p = context.painter2D;

            // Only the 8 regional coastlines and inter-regional frontiers — no modern national borders.
            foreach (string id in GameData.RegionIds)
            {
                var data = _geom[id];
                StrokeEngravedCoast(p, data.CoastChains);
            }

            // Inter-regional frontiers in crisp 1908 dash-dot ink.
            foreach (string id in GameData.RegionIds)
                StrokeFrontierChains(p, _geom[id].FrontierChains, Palette.Alpha(Palette.Text, 0.72f), 1.35f);

            // Region state perimeters: Open worship rim, Threatened oxblood edge, Hovered brass, Selected double ink.
            if (State != null)
            {
                bool over = GameEngine.IsOver(State);
                foreach (string id in GameData.RegionIds)
                {
                    RegionState r = State.Regions[id];
                    if (r.Public && id != Selected && id != Hovered)
                        StrokeChains(p, _geom[id].OutlineChains, Palette.Alpha(Palette.Cult, 0.78f), 1.75f);
                    if (!over && r.Threat != null)
                    {
                        // Threatened regions carry an unmistakable oxblood perimeter warning.
                        StrokeChains(p, _geom[id].OutlineChains, Palette.Alpha(Palette.Danger, 0.85f), 2.2f);
                    }
                }
            }

            if (!string.IsNullOrEmpty(Hovered) && Hovered != Selected)
            {
                StrokeChains(p, _geom[Hovered].OutlineChains, Palette.Alpha(Palette.Desk, 0.65f), 3.4f);
                StrokeChains(p, _geom[Hovered].OutlineChains, Palette.Alpha(Palette.Brass, 0.95f), 1.8f);
            }

            if (!string.IsNullOrEmpty(Selected))
            {
                StrokeChains(p, _geom[Selected].OutlineChains, Palette.Alpha(Palette.Text, 0.95f), 3.4f);
                StrokeChains(p, _geom[Selected].OutlineChains, Palette.Alpha(Palette.Lamp, 0.88f), 1.3f);
            }

            if (_astride.Count > 0) WipeGrounds(context);

            DrawRoutes(p);

            if (ShowCompass) ChartEngraving.DrawCompass(p, CompassAt, CompassRadius);

            if (_showCartouche)
                ChartEngraving.DrawCartouche(p, _cartoucheRect);

            if (ShowRlyeh)
                // The eye opens with the funded sites. Its pose carries the same signal with motion off.
                ChartEngraving.DrawRose(p, EyeCenter, EyeRadius, TideInk, Tide);

            // The graduated neatline goes over whatever the edge of the view cuts.
            ChartEngraving.DrawNeatline(p, contentRect);
        }

        /// <summary>Dashed routes from the selected cell to the regions it can spread to.</summary>
        void DrawRoutes(Painter2D p)
        {
            if (State == null || string.IsNullOrEmpty(Selected) || State.Regions[Selected].Population.Followers <= 0) return;
            foreach (string other in GameData.Regions[Selected].Adjacent)
            {
                Vector2 a = Geo.Anchors[Selected], b = Geo.Anchors[other];
                bool occupied = State.Regions[other].Population.Followers > 0;
                Color color = occupied ? Palette.Cult : Palette.Text;
                if (Mathf.Abs(a.x - b.x) > 180f)
                {
                    var edgeA = new Vector2(a.x < 0 ? -180f : 180f, Mathf.Lerp(a.y, b.y, 0.5f));
                    var edgeB = new Vector2(-edgeA.x, edgeA.y);
                    RouteArc(p, ToScreen(Geo.Project(a)), ToScreen(Geo.Project(edgeA)), color);
                    RouteArc(p, ToScreen(Geo.Project(edgeB)), ToScreen(Geo.Project(b)), color);
                }
                else
                {
                    RouteArc(p, ToScreen(Geo.Project(a)), ToScreen(Geo.Project(b)), color);
                }
            }
        }

        /// <summary>A line bowed by a part of its length. With a rim it leaves that circle around its start squarely.</summary>
        static Vector2[] Sweep(Vector2 from, Vector2 to, float bow, int steps, float rim)
        {
            Vector2 control = (from + to) * 0.5f + new Vector2(to.y - from.y, from.x - to.x) * bow, start = from + (control - from).normalized * rim;
            var points = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                points[i] = Vector2.Lerp(Vector2.Lerp(start, control, t), Vector2.Lerp(control, to, t), t);
            }
            return points;
        }

        /// <summary>
        /// A bowed line that takes the sweep nearest the usual one that clears names, seals, the compass and the
        /// other threads, or else the one that meets least. With a <paramref name="rim"/> it leaves that
        /// circle around <paramref name="from"/> squarely.
        /// </summary>
        Vector2[] Route(Vector2 from, Vector2 to, float rim = 0f)
        {
            const int Steps = 96;
            Vector2[] best = null;
            float least = float.PositiveInfinity;
            Rect view = Draw2D.Grow(contentRect, -10f);
            bool inside = view.Contains(from) && view.Contains(to), compass = ShowCompass;
            Vector2 rose = CompassAt + Vector2.down * CompassRadius * 0.4f;
            float berth = CompassRadius * CompassRadius * 2.4f;
            for (int k = 0; k < 32; k++)
            {
                // The bow, as a part of the length: 0.18, then by turns a little flatter and a little rounder.
                float bow = 0.18f + (k + 1) / 2 * (k % 2 == 0 ? 0.02f : -0.025f);
                Vector2[] points = Sweep(from, to, bow, Steps, rim);
                float met = 0;
                for (int i = 0; i <= Steps && met < least; i++)
                {
                    float t = i / (float)Steps;
                    Vector2 at = points[i];
                    // A name over the last stretch parts the line from the altar it belongs to.
                    if (Lettered(at) || inside && !view.Contains(at)) met += t > 0.75f ? 3f : 1f;
                    if (compass && (at - rose).sqrMagnitude < berth) met += 0.5f;
                    foreach (var marker in _markers)
                        if ((marker.at - to).sqrMagnitude > 4f && (marker.at - from).sqrMagnitude > 4f && (marker.at - at).sqrMagnitude < 256f) met++;
                    if (i > 0 && i % 8 == 0)
                        foreach (var leader in _leaders)
                            if (Crosses(points[i - 8], at, leader.from, leader.to)) met += 3;
                    // Threads may cross, or part at the rim, but not run side by side.
                    if (i % 4 == 0 && t > 0.2f)
                        foreach (var (_, other) in _threads)
                            for (int j = Steps / 5; j < other.Length; j += 4)
                                if ((other[j] - at).sqrMagnitude < 484f) { met += 0.5f; break; }
                }
                if (met >= least) continue;
                least = met;
                best = points;
                if (met <= 0) break;
            }
            return best;
        }

        void LayThreads()
        {
            _threads.Clear();
            if (Tide == 0) return;
            foreach (var marker in _markers)
                if (marker.section == "rites") _threads.Add((marker.region, Route(EyeCenter, marker.at, EyeRadius * 0.81f)));
        }

        // Where a line cannot go round a name it passes behind it: a route breaks off, a thread only dims.
        bool Hidden(Vector2[] points, int i) => Lettered((points[i] + points[i + 1]) * 0.5f);

        static bool Crosses(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }

        /// <summary>
        /// Heavy engraved thread joining R'lyeh's rim to an altar seal, dimmed where it runs behind lettering. Severed, it has lost its light and a stretch
        /// near its altar, and both ends fray.
        /// </summary>
        void DrawThread(Painter2D p, Vector2[] points, Color color, bool severed)
        {
            int parted = points.Length, joined = points.Length;
            if (severed)
            {
                color = Color.Lerp(color, Palette.Ocean, 0.42f);
                float length = 0f;
                for (int i = 1; i < points.Length; i++) length += Vector2.Distance(points[i - 1], points[i]);
                int gap = Mathf.Clamp(Mathf.CeilToInt(26f / Mathf.Max(1f, length) * points.Length), 6, points.Length / 3);
                // The nearest open stretch to two thirds of the way: a break behind a name would not be seen.
                for (int k = 0; k < points.Length / 3; k++)
                {
                    parted = points.Length * 2 / 3 - gap / 2 + (k % 2 == 0 ? k / 2 : -(k + 1) / 2);
                    if (Enumerable.Range(parted - 4, gap + 8).All(i => i >= 0 && i + 1 < points.Length && !Hidden(points, i))) break;
                }
                joined = parted + gap;
                foreach (var (end, back) in new[] { (parted, parted - 3), (joined, joined + 3) })
                {
                    if (back < 0 || back >= points.Length || end >= points.Length) continue;
                    Vector2 along = (points[end] - points[back]).normalized, side = new Vector2(-along.y, along.x);
                    foreach (float spread in new[] { -0.75f, -0.1f, 0.6f })
                    {
                        Vector2 tip = points[end] + (along + side * spread) * (spread == -0.1f ? 7f : 6f);
                        Draw2D.Line(p, points[end], tip, Palette.Desk, 3.2f);
                        Draw2D.Line(p, points[end], tip, color, 1.2f);
                    }
                }
            }
            foreach (var (ink, width, behind) in new[]
            {
                (Palette.Alpha(Palette.Desk, 0.5f), 3.2f, true), (Palette.Alpha(color, 0.5f), 1.4f, true),
                (Palette.Desk, 4.4f, false), (color, 2.0f, false), (Palette.Alpha(Palette.Lamp, severed ? 0f : 0.36f), 0.75f, false),
            })
            {
                p.strokeColor = ink;
                p.lineWidth = width;
                p.lineJoin = LineJoin.Round;
                p.lineCap = LineCap.Butt;
                p.BeginPath();
                bool down = false;
                for (int i = 0; i + 1 < points.Length; i++)
                {
                    if (i >= parted && i < joined || Hidden(points, i) != behind) { down = false; continue; }
                    if (!down) p.MoveTo(points[i]);
                    p.LineTo(points[i + 1]);
                    down = true;
                }
                p.Stroke();
            }
            // Small engraved anchor diamond at the rim origin.
            Vector2 from = points[0];
            Draw2D.Polygon(p, new[]
            {
                from + new Vector2(0, -3.2f), from + new Vector2(3.2f, 0),
                from + new Vector2(0, 3.2f), from + new Vector2(-3.2f, 0),
            }, color);
        }

        void RouteArc(Painter2D p, Vector2 from, Vector2 to, Color color)
        {
            Vector2[] points = Route(from, to);
            for (int pass = 0; pass < 2; pass++)
            {
                p.strokeColor = pass == 0 ? Palette.Alpha(Palette.PaperLight, 0.58f) : color;
                p.lineWidth = pass == 0 ? 3.4f : 1.4f;
                p.lineCap = LineCap.Butt;
                p.BeginPath();
                for (int i = 0; i + 3 < points.Length; i += 6)
                {
                    if (Hidden(points, i) || Hidden(points, i + 1) || Hidden(points, i + 2)) continue;
                    p.MoveTo(points[i]);
                    p.LineTo(points[i + 1]);
                    p.LineTo(points[i + 2]);
                    p.LineTo(points[i + 3]);
                }
                p.Stroke();
            }
        }

        /// <summary>Follower dots, as small quads written straight into the mesh.</summary>
        void DrawDots(MeshGenerationContext context)
        {
            if (State == null || contentRect.width <= 0) return;
            float dotSize = Mathf.Clamp(_zoom * 1.05f, 1.15f, 3.2f);
            var quads = new List<(Vector2 at, float half, Color32 color)>();
            Rect view = contentRect;
            foreach (string id in GameData.RegionIds)
            {
                RegionState r = State.Regions[id];
                if (r.Population.Followers <= 0) continue;
                int count = Mathf.Clamp(Mathf.RoundToInt(MaxDots * Mathf.Clamp01(Share(id) * 1.6f)), 4, MaxDots);
                List<Vector2> points = _dotPoints[id];
                for (int i = 0; i < Mathf.Min(count, points.Count); i++)
                {
                    Vector2 at = ToScreen(points[i]);
                    if (!view.Contains(at) || Lettered(at)) continue;
                    float flicker = 0.78f + 0.22f * Mathf.Sin(_time * 1.7f + i * 2.39f);
                    if (r.Public)
                    {
                        quads.Add((at, dotSize * 2.1f, Palette.Alpha(Palette.CultBright, 0.14f * flicker)));
                        quads.Add((at, dotSize * 0.85f, Palette.Alpha(CultInk, 0.92f * flicker)));
                    }
                    else
                    {
                        quads.Add((at, dotSize * 0.72f, Palette.Alpha(CultInk, 0.56f * flicker)));
                    }
                }
            }
            if (quads.Count == 0) return;
            MeshWriteData mesh = context.Allocate(quads.Count * 4, quads.Count * 6);
            ushort index = 0;
            foreach (var quad in quads)
            {
                float h = quad.half;
                mesh.SetNextVertex(new Vertex { position = new Vector3(quad.at.x - h, quad.at.y - h, Vertex.nearZ), tint = quad.color });
                mesh.SetNextVertex(new Vertex { position = new Vector3(quad.at.x + h, quad.at.y - h, Vertex.nearZ), tint = quad.color });
                mesh.SetNextVertex(new Vertex { position = new Vector3(quad.at.x + h, quad.at.y + h, Vertex.nearZ), tint = quad.color });
                mesh.SetNextVertex(new Vertex { position = new Vector3(quad.at.x - h, quad.at.y + h, Vertex.nearZ), tint = quad.color });
                mesh.SetNextIndex(index);
                mesh.SetNextIndex((ushort)(index + 1));
                mesh.SetNextIndex((ushort)(index + 2));
                mesh.SetNextIndex(index);
                mesh.SetNextIndex((ushort)(index + 2));
                mesh.SetNextIndex((ushort)(index + 3));
                index += 4;
            }
        }

        // If another region's badge cuts a warning line in two, run the line along
        // the nearest clear horizontal gap. Keep both endpoints on their own targets.
        bool WarningBend(string id, Vector2 from, Vector2 to, out float y)
        {
            y = 0;
            if (!_groupBounds.TryGetValue(id, out Rect target)) return false;
            bool Clear(Vector2 a, Vector2 b)
            {
                var ray = new Ray(a, b - a);
                foreach (var pair in _groupBounds)
                {
                    if (pair.Key == id) continue;
                    var rect = pair.Value;
                    var bounds = new Bounds(rect.center, new Vector3(rect.width, rect.height, 1));
                    if (bounds.IntersectRay(ray, out float distance) && distance < (b - a).magnitude) return false;
                }
                return true;
            }
            if (Clear(from, to)) return false;
            for (float row = target.yMin + 4; row <= target.yMax - 4; row += 2)
            {
                var corner = new Vector2(from.x, row);
                if (!Clear(from, corner) || !Clear(corner, new Vector2(to.x, row))) continue;
                y = row;
                return true;
            }
            return false;
        }

        bool InEye(Vector2 at) => ShowRlyeh && (at - EyeCenter).sqrMagnitude < EyeRadius * EyeRadius * 1.25f;

        /// <summary>When R'lyeh lies in the way, a leader runs level from its name and turns once past the rose.</summary>
        bool EyeBend(Vector2 from, Vector2 to, out Vector2 turn)
        {
            bool Meets(Vector2 a, Vector2 b)
            {
                Vector2 d = b - a;
                return InEye(a + d * Mathf.Clamp01(Vector2.Dot(EyeCenter - a, d) / Mathf.Max(0.01f, d.sqrMagnitude)));
            }
            turn = to;
            if (!ShowRlyeh || !Meets(from, to)) return false;
            for (int k = 11; k >= 0; k--)
            {
                turn = new Vector2(Mathf.Lerp(from.x, to.x, k / 12f), to.y);
                if (!Meets(from, turn) && !Meets(turn, to)) return true;
            }
            return false;
        }

        void DrawFx(MeshGenerationContext context)
        {
            if (State == null || contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            foreach (var (region, thread) in _threads)
                DrawThread(p, thread, TideInk, _halted && Notes.SiteState(State, State.Regions[region]) != "ready");
            foreach (var leader in _leaders)
            {
                bool focus = leader.region == (Hovered != "" ? Hovered : Selected);
                float alpha = focus || !Kit.Compact ? 1f : .72f;
                // A leader stops at any name on its way and goes on past it.
                void Segment(Vector2 start, Vector2 end)
                {
                    int steps = Mathf.Max(1, Mathf.CeilToInt((end - start).magnitude / ClearCell));
                    int open = -1;
                    for (int k = 0; k <= steps; k++)
                    {
                        Vector2 here = Vector2.Lerp(start, end, (k + .5f) / steps);
                        bool inked = k < steps && !Lettered(here) && !InEye(here);
                        if (inked && open < 0) open = k;
                        else if (!inked && open >= 0)
                        {
                            Stroke(Vector2.Lerp(start, end, open / (float)steps), Vector2.Lerp(start, end, k / (float)steps));
                            open = -1;
                        }
                    }
                }
                void Stroke(Vector2 start, Vector2 end)
                {
                    // A warning is red ink on paper. A name's line is lamplight in a dark groove, clear over sea and land alike.
                    Draw2D.Line(p, start, end, Palette.Alpha(leader.threat ? Palette.PaperLight : Palette.Desk, leader.threat ? alpha : 0.9f), focus ? 4.6f : 3.6f);
                    Draw2D.Line(p, start, end, leader.threat ? Palette.Alpha(Palette.Danger, alpha) : Palette.Lamp, focus ? 2.4f : 1.4f);
                }
                if (leader.threat && WarningBend(leader.region, leader.from, leader.to, out float row))
                {
                    var bend = new Vector2(leader.from.x, row);
                    Segment(leader.from, bend);
                    Segment(bend, new Vector2(leader.to.x, row));
                }
                else if (EyeBend(leader.from, leader.to, out Vector2 turn))
                {
                    Segment(leader.from, turn);
                    Segment(turn, leader.to);
                }
                else Segment(leader.from, leader.to);
                if (leader.threat) continue;
                Draw2D.Circle(p, leader.from, 4.2f, Palette.Desk);
                Draw2D.Circle(p, leader.from, 2.6f, Palette.Lamp);
            }
            // Threats are placed first and painted last, matching pick priority.
            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                var marker = _markers[i];
                RegionState region = State.Regions[marker.region];
                if (Hovered == marker.region && _hoverSection == marker.section)
                    Draw2D.Ring(p, marker.at, marker.radius + 2, Palette.Lamp, 2.5f);
                switch (marker.section)
                {
                    case "threat": DrawThreat(p, marker.at, region.Threat); break;
                    case "deep": DrawCircle(p, marker.at, marker.region); break;
                    case "rites": DrawSite(p, marker.at, marker.region, region); break;
                    case "vale": DrawWatch(p, marker.at, State.InspectorDue - State.ElapsedMonths); break;
                    case "omens": DrawOmen(p, marker.at + new Vector2(0, Kit.Still ? 0f : Mathf.Sin(_time * 2.2f) * 2.5f)); break;
                }
            }
        }

        bool HasCircle(string id) => Notes.HasInquiry(State) && Containment.Progress(State, id) >= 0;

        void DrawCircle(Painter2D p, Vector2 at, string id)
        {
            float progress = Containment.Progress(State, id) / (float)Containment.Months;
            bool paused = State.Cthulhu().SuspendedUntil[Array.IndexOf(GameData.RegionIds, id)] > State.ElapsedMonths;
            Color color = paused ? Palette.LampDim : Palette.DangerBright;
            Draw2D.Circle(p, at, 13, Palette.Text);
            Draw2D.Ring(p, at, 11, Palette.Alpha(color, 0.4f), 1.5f);
            if (progress > 0) Draw2D.Arc(p, at, 11, -Mathf.PI / 2, -Mathf.PI / 2 + Mathf.PI * 2 * progress, color, 2.5f);
            // A pair of upright bars replaces the cross during a suspension.
            float x = paused ? 3 : 5;
            float bottom = paused ? x : -x;
            Draw2D.Line(p, at + new Vector2(x, -5), at + new Vector2(bottom, 5), color, 2.2f);
            Draw2D.Line(p, at + new Vector2(-x, -5), at + new Vector2(-bottom, 5), color, 2.2f);
        }

        void DrawSite(Painter2D p, Vector2 at, string id, RegionState r)
        {
            int siteMonths = GameEngine.SiteMonths(State);
            float progress = r.Site.Progress / (float)siteMonths;
            string state = Notes.SiteState(State, r);
            bool ready = state == "ready";
            bool supported = state == "ready" || state == "preparing";
            bool quickened = GameEngine.MadnessQuickens(State, id);
            Color color = !supported ? Palette.DangerBright : ready ? Palette.CultBright : Palette.OmenBright;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_time * (!supported ? 5f : quickened ? 3.2f : 2f));
            if (quickened)
                Draw2D.Ring(p, at, 15.5f, Palette.Alpha(Palette.OmenBright, 0.45f + 0.3f * pulse), 1.4f);
            Draw2D.Circle(p, at, 13f, Palette.Alpha(Palette.Text, 0.88f));
            Draw2D.Ring(p, at, 11f, Palette.Alpha(color, 0.25f), 1.5f);
            if (progress > 0) Draw2D.Arc(p, at, 11f, -Mathf.PI / 2, -Mathf.PI / 2 + Mathf.PI * 2 * progress, color, 2.5f);
            float spinRate = quickened ? 0.35f + (float)GameEngine.MadnessHaste(r) * 0.9f : 0.35f;
            float spin = _time * spinRate - Mathf.PI / 2;
            var star = new Vector2[6];
            for (int k = 0; k < 6; k++) star[k] = at + Draw2D.FromAngle(spin + (k * 2 % 5) * Mathf.PI * 2 / 5f) * 7f;
            Draw2D.Polyline(p, star, Palette.Alpha(color, ready || !supported ? 0.6f + 0.4f * pulse : 0.85f), 1.3f);
            if (quickened)
            {
                Vector2 q = at + new Vector2(11f, -10f);
                Draw2D.Circle(p, q, 6.2f, Palette.OmenDeep);
                Draw2D.Ring(p, q, 6.2f, Palette.OmenBright, 1.3f);
                Draw2D.Polyline(p, new[] { q + new Vector2(-3.2f, -2.5f), q + new Vector2(-0.6f, 0f), q + new Vector2(-3.2f, 2.5f) }, Palette.PaperLight, 1.3f);
                Draw2D.Polyline(p, new[] { q + new Vector2(0.4f, -2.5f), q + new Vector2(3.0f, 0f), q + new Vector2(0.4f, 2.5f) }, Palette.PaperLight, 1.3f);
            }
            if (!supported)
            {
                Draw2D.Line(p, at + new Vector2(-11, 11), at + new Vector2(11, -11), Palette.PaperLight, 4f);
                Draw2D.Line(p, at + new Vector2(-11, 11), at + new Vector2(11, -11), color, 2.2f);
            }
        }

        /// <summary>Inspector Vale's pocket watch: an engraved dial whose hand counts down the months, its glass cracked.</summary>
        void DrawWatch(Painter2D p, Vector2 at, int months)
        {
            Color rim = months <= 3 ? Palette.Danger : Palette.Text;
            // Crown and bow, then the case.
            Draw2D.Ring(p, at + new Vector2(0, -15.5f), 3.6f, Palette.Desk, 3.6f);
            Draw2D.Ring(p, at + new Vector2(0, -15.5f), 3.6f, Palette.Brass, 1.6f);
            Draw2D.Rect(p, new Rect(at.x - 2.6f, at.y - 13.5f, 5.2f, 3.5f), Palette.Brass);
            Draw2D.Circle(p, at, 12.5f, Palette.Desk);
            Draw2D.Circle(p, at, 11.4f, Palette.Brass);
            Draw2D.Circle(p, at, 9.2f, Palette.PaperLight);
            Draw2D.Ring(p, at, 9.2f, rim, 1.3f);
            for (int hour = 0; hour < 12; hour++)
            {
                Vector2 mark = Draw2D.FromAngle(hour * Mathf.PI / 6f);
                Draw2D.Line(p, at + mark * (hour % 3 == 0 ? 5.8f : 7f), at + mark * 8.3f, Palette.Text, hour % 3 == 0 ? 1.3f : 0.7f);
            }
            float due = Mathf.Min(months, 12) * Mathf.PI / 6f - Mathf.PI / 2f;
            Draw2D.Line(p, at, at + Vector2.down * 5.2f, Palette.Text, 1.3f);
            Draw2D.Line(p, at, at + Draw2D.FromAngle(due) * 6.6f, rim, 1.9f);
            Draw2D.Circle(p, at, 1.5f, rim);
            Draw2D.Polyline(p, new[] { at + new Vector2(-8.4f, 3f), at + new Vector2(-4.4f, 2.4f), at + new Vector2(-2.6f, 5f), at + new Vector2(1.6f, 4.4f), at + new Vector2(3.4f, 8.2f) }, Palette.Alpha(Palette.Text, 0.75f), 0.8f);
        }

        void DrawOmen(Painter2D p, Vector2 at)
        {
            float glow = 0.5f + 0.5f * Mathf.Sin(_time * 3f);
            Draw2D.Circle(p, at, 15f, Palette.Alpha(Palette.Omen, 0.14f + 0.1f * glow));
            var diamond = new[] { at + new Vector2(0, -10), at + new Vector2(10, 0), at + new Vector2(0, 10), at + new Vector2(-10, 0) };
            Draw2D.Polygon(p, diamond, Palette.OmenDeep);
            Draw2D.Polyline(p, diamond, Palette.OmenBright, 1.6f, true);
            var lid = new List<Vector2>(18);
            for (int k = 0; k <= 8; k++)
            {
                float t = k / 8f;
                lid.Add(at + new Vector2(Mathf.Lerp(-5.5f, 5.5f, t), -Mathf.Sin(t * Mathf.PI) * 3.2f));
            }
            for (int k = 0; k <= 8; k++)
            {
                float t = 1f - k / 8f;
                lid.Add(at + new Vector2(Mathf.Lerp(-5.5f, 5.5f, t), Mathf.Sin(t * Mathf.PI) * 3.2f));
            }
            Draw2D.Polyline(p, lid, Palette.OmenBright, 1.2f);
            Draw2D.Circle(p, at, 1.6f, Palette.OmenBright);
        }

        void DrawThreat(Painter2D p, Vector2 at, Threat threat)
        {
            int months = threat.DueMonth - State.ElapsedMonths;
            bool urgent = months <= 3;
            Color color = Palette.Danger;
            float phase = Mathf.Repeat(_time * (urgent ? 1.8f : 0.8f), 1f);
            Draw2D.Ring(p, at, 6f + phase * 14f, Palette.Alpha(color, 0.8f * (1f - phase)), urgent ? 2f : 1.5f);
            Draw2D.Circle(p, at, 7.5f, Palette.PaperLight);
            Draw2D.Ring(p, at, 7.5f, color, 2f);
            Draw2D.Circle(p, at, 3.4f, color);
        }

        /// <summary>The size of a text on its label. Setting type is slow and the same words come back every time.</summary>
        Vector2 Measure(Label label, string text)
        {
            var key = (label, text, label.style.fontSize.value.value);
            if (_sizes.TryGetValue(key, out Vector2 size)) return size;
            if (_sizes.Count > 400) _sizes.Clear();
            return _sizes[key] = label.MeasureTextSize(text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
        }

        readonly Dictionary<(Label, string, float), Vector2> _sizes = new Dictionary<(Label, string, float), Vector2>();
        (Vector2, float) _type;

        void Place(Label label, Vector2 anchor, float alignX, float alignY)
        {
            Vector2 size = Measure(label, label.text);
            float padX = label.style.paddingLeft.value.value + label.style.paddingRight.value.value;
            var at = new Vector2(anchor.x - (size.x + padX) * alignX, anchor.y - size.y * alignY);
            label.style.translate = new Translate(at.x, at.y);
            Clear(Draw2D.Grow(new Rect(at.x, at.y + size.y * 0.12f, size.x + padX, size.y * 0.76f), 3f), Names);
            label.style.display = DisplayStyle.Flex;
        }

        /// <summary>
        /// Printed region names (dark ink with warm parchment halo) paired with high-contrast
        /// count, offer, madness and deadline chips. Adapts smoothly down to 200% scale with
        /// dossier open so all eight regions stay identifiable, prioritising threats and offers.
        /// </summary>
        void PlaceLabels(List<Rect> obstacles, List<Rect> placed, bool grouped)
        {
            if (State == null || !ShowLabels)
            {
                foreach (var pair in _regionLabels.Values)
                {
                    pair.title.style.display = DisplayStyle.None;
                    pair.count.style.display = DisplayStyle.None;
                    pair.madness.style.display = DisplayStyle.None;
                }
                return;
            }

            bool cramped = contentRect.width < 600 || contentRect.height < 280;
            float grow = Mathf.Clamp(Mathf.Sqrt(_viewScale), 1f, grouped && contentRect.width < 760 ? 1.08f : 1.45f);

            int sizeTitle, sizeCount, sizeMad;
            if (cramped)
            {
                // At 200% scale (e.g. 800x450 canvas, ~440x250 map), 13-15 layout units = 26-30 physical px.
                sizeTitle = Mathf.RoundToInt(Mathf.Clamp(contentRect.height * 0.056f, 13f, 16f) * grow);
                sizeCount = Mathf.RoundToInt(Mathf.Clamp(contentRect.height * 0.048f, 12f, 14f) * grow);
                sizeMad = Mathf.RoundToInt(Mathf.Clamp(contentRect.height * 0.042f, 11f, 13f) * grow);
            }
            else if (Kit.Compact)
            {
                sizeTitle = Mathf.Max(Mathf.RoundToInt((FitZoom() < 1f ? 17 : 19) * grow), 17);
                sizeCount = Mathf.Max(Mathf.RoundToInt((FitZoom() < 1f ? 15 : 16) * grow), 15);
                sizeMad = Mathf.Max(Mathf.RoundToInt((FitZoom() < 1f ? 13 : 14) * grow), 13);
            }
            else
            {
                sizeTitle = Mathf.RoundToInt((FitZoom() < 1f ? 18 : 20) * grow);
                sizeCount = Mathf.RoundToInt((FitZoom() < 1f ? 15 : 17) * grow);
                sizeMad = Mathf.RoundToInt((FitZoom() < 1f ? 12 : 13) * grow);
            }

            // On a phone a canvas unit is less than a pixel: names keep a readable body in real pixels.
            int least = (int)Kit.Physical(12f);
            sizeTitle = Mathf.Max(sizeTitle, (int)Kit.Physical(13.5f));
            sizeCount = Mathf.Max(sizeCount, least);
            sizeMad = Mathf.Max(sizeMad, least);

            _grounds.Clear();
            var order = new List<string>(GameData.RegionIds);
            order.Sort((a, b) => LabelRank(b).CompareTo(LabelRank(a)));

            // Reserve the northern row first when cramped on full chart so Europe stays north of Africa.
            if (cramped && Selected == "")
            {
                // Keep threats and sacrifice offers ahead even of the northern reservation.
                int insertAt = 0;
                while (insertAt < order.Count && IsHighPriority(order[insertAt])) insertAt++;
                foreach (string northId in new[] { "europe", "middle_east" })
                {
                    if (IsHighPriority(northId)) continue;
                    order.Remove(northId);
                    order.Insert(Mathf.Min(insertAt, order.Count), northId);
                    insertAt++;
                }
            }

            float padBetween = cramped ? 2f : 3f;
            var names = new List<Name>(8);

            foreach (string id in order)
            {
                (Label title, Label count, Label madness) = _regionLabels[id];
                RegionState r = State.Regions[id];
                float home = Geo.Anchors[id].x;
                var plan = new Name
                {
                    Region = id, Home = Array.IndexOf(GameData.RegionIds, id), East = home > 40f, West = home < -40f,
                    Middle = _world.center.x * _zoom + _offset.x, Land = _area[id] * _zoom * _zoom,
                };
                names.Add(plan);
                title.style.fontSize = sizeTitle;
                count.style.fontSize = sizeCount;
                madness.style.fontSize = sizeMad;

                Vector2 countSize = count.text.Length > 0 ? Measure(count, count.text) : Vector2.zero;
                Vector2 madSize = madness.text.Length > 0 ? Measure(madness, madness.text) : Vector2.zero;

                float countW = plan.CountW = count.text.Length > 0 ? countSize.x + 10f : 0f;
                float madW = madness.text.Length > 0 ? madSize.x + 10f : 0f;
                plan.MadnessDrop = Mathf.Max(0f, (countSize.y - madSize.y) * 0.5f);
                float subW = countW + (countW > 0 && madW > 0 ? 4f : 0f) + madW;
                float subH = Mathf.Max(countW > 0 ? countSize.y + 2f : 0f, madW > 0 ? madSize.y + 2f : 0f);

                Label deadline = null;
                float deadlineW = 0f;
                plan.At = plan.From = ToScreen(Geo.Anchor(id));
                int warningIndex = grouped && r.Threat != null ? _markers.FindIndex(m => m.region == id && m.section == "threat") : -1;
                if (warningIndex >= 0)
                {
                    deadline = plan.Deadline = _threatLabels[id];
                    plan.From = _markers[warningIndex].at;
                    deadline.style.fontSize = Mathf.Max(cramped ? Mathf.Max(12, sizeCount) : 15, least);
                    Vector2 size = Measure(deadline, deadline.text);
                    deadlineW = plan.DeadlineW = size.x + 10f;
                    subW += deadlineW + (subW > 0 ? 4f : 0f);
                    subH = Mathf.Max(subH, size.y + 4f);
                }

                // The count stands under the name or beside it: always beside when a deadline needs the row.
                bool mustBeside = countW > 0 && deadline != null;
                float vPad = cramped ? 4f : 8f;
                string whole = GameData.Regions[id].Name;
                int space = whole.IndexOf(' ');
                foreach (string text in space > 0 ? new[] { whole, whole[0] + "." + whole.Substring(space) } : new[] { whole })
                    for (int beside = mustBeside ? 1 : 0; beside <= (countW > 0 ? 1 : 0); beside++)
                    {
                        float row = beside == 0 ? subW : deadlineW + (deadline != null && madW > 0 ? 4f : 0f) + madW;
                        bool second = beside == 0 ? subH > 0 : deadline != null || madW > 0;
                        Vector2 size = Measure(title, text);
                        float line = size.x + 6f + (beside * (countW + 4f));
                        float height = size.y + (second ? subH + vPad : 4f), width = Mathf.Max(line, row);
                        var desired = new Rect(plan.At.x - width * 0.5f, plan.At.y - size.y * 0.85f, width, height);
                        // India is as wide as its name only in the north, and Europe only east of the Baltic.
                        if (id == "south_asia") desired.position += new Vector2(5f, -11f) * _zoom;
                        else if (id == "europe") desired.position += new Vector2(17f, 2f) * _zoom;
                        // "W. Asia" only where the whole name would have to stand well away; on a phone, sooner.
                        float extra = (text != whole ? cramped || Kit.Compact ? 12f : 25f : 0f) + (beside == 1 && !mustBeside && !cramped ? 8f : 0f);
                        plan.Wordings.Add(new Wording { Text = text, Desired = desired, Letters = new Rect((width - line) * 0.5f + 3f, 2f, size.x, size.y), Beside = beside == 1, Row = row, Extra = extra });
                    }
            }

            SeatNames(names, obstacles, placed, padBetween);

            foreach (Name plan in names)
            {
                string id = plan.Region;
                (Label title, Label count, Label madness) = _regionLabels[id];
                if (!plan.Seated)
                {
                    title.style.display = count.style.display = madness.style.display = DisplayStyle.None;
                    if (plan.Deadline != null) plan.Deadline.style.display = DisplayStyle.None;
                    continue;
                }
                Rect rect = plan.Box, letters = plan.Letters;
                Wording wording = plan.Wordings[plan.Wording];
                float row = wording.Row;
                title.text = wording.Text;
                placed.Add(Draw2D.Grow(rect, padBetween));
                if (grouped) _groupBounds[id] = rect;

                (int own, int sea) = Grounds(plan.Home, letters);
                _grounds[id] = (sea, Touched(letters), letters);
                if (plan.Deadline != null)
                    _leaders.Add((plan.From, new Vector2(Mathf.Clamp(plan.From.x, rect.xMin + 4, rect.xMax - 4),
                        Mathf.Clamp(plan.From.y, rect.yMin + 4, rect.yMax - 4)), id, true));
                else if (own * 3 < GroundSamples && !Draw2D.Grow(rect, 12).Contains(plan.At))
                {
                    Vector2 land = Landfall(id, letters.center, plan.At);
                    // Touching its own shore it needs no line.
                    if (!Draw2D.Grow(rect, 10).Contains(land)) _leaders.Add((land, new Vector2(Mathf.Clamp(land.x, letters.xMin - 1, letters.xMax + 1), letters.center.y), id, false));
                }

                Place(title, new Vector2(letters.center.x, letters.y), 0.5f, 0f);

                float rowX = rect.center.x - row * 0.5f;
                float rowY = rect.y + letters.height + (cramped ? 3f : 5f);
                if (plan.Deadline != null) Place(plan.Deadline, new Vector2(rowX + row - plan.DeadlineW, rowY), 0f, 0f);

                if (wording.Beside) Place(count, new Vector2(letters.xMax + 7f, rect.y + 2f), 0f, 0f);
                else if (count.text.Length > 0) Place(count, new Vector2(rowX, rowY), 0f, 0f);
                else count.style.display = DisplayStyle.None;

                if (madness.text.Length > 0)
                    Place(madness, new Vector2(rowX + (!wording.Beside && plan.CountW > 0 ? plan.CountW + 4f : 0f), rowY + plan.MadnessDrop), 0f, 0f);
                else madness.style.display = DisplayStyle.None;
            }
            InkNames();
        }

        /// <summary>
        /// Where the line from <paramref name="off"/> comes ashore: the nearest land of the region, a little inland,
        /// and never on somebody else's mark.
        /// </summary>
        Vector2 Landfall(string id, Vector2 off, Vector2 anchor)
        {
            Vector2 best = anchor;
            float least = float.PositiveInfinity;
            for (int i = -1; i < _dotPoints[id].Count; i++)
            {
                Vector2 point = i < 0 ? anchor : ToScreen(_dotPoints[id][i]);
                float price = Vector2.Distance(point, off) + 0.4f * Vector2.Distance(point, anchor);
                if (price >= least) continue;
                foreach (var marker in _markers)
                    if (marker.at != off && ToLine(marker.at, point, off) < 17f) price += 80f;
                foreach (Name other in _seated)
                    if (other.Region != id && Meets(point, off, other.Box)) price += 60f;
                if (price >= least || !Inset(point, id, 4f)) continue;
                least = price;
                best = point;
            }
            return best;
        }

        bool Inset(Vector2 at, string id, float by)
        {
            for (int k = 0; k < 4; k++) if (!OnLand(id, at + Draw2D.FromAngle(k * Mathf.PI / 2f) * by)) return false;
            return true;
        }

        bool OnLand(string id, Vector2 at)
        {
            int region = LandGrain.RegionAt(ToWorld(at));
            return region >= 0 && GameData.RegionIds[region] == id;
        }

        static float ToLine(Vector2 at, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            return Vector2.Distance(at, a + along * Mathf.Clamp01(Vector2.Dot(at - a, along) / Mathf.Max(0.01f, along.sqrMagnitude)));
        }

        /// <summary>A region's name with its figures: the sizes it needs, and where it ends up.</summary>
        sealed class Name
        {
            public string Region;
            public int Home, Wording;
            /// <summary>Its half of the world, where that begins on screen, and how much screen its land covers.</summary>
            public bool East, West;
            public float Middle, Land;
            public Vector2 At, From;
            public float CountW, DeadlineW, MadnessDrop;
            public bool Seated;
            public Label Deadline;
            /// <summary>The ways to print it: whole or short, the count below or beside.</summary>
            public readonly List<Wording> Wordings = new List<Wording>(4);
            public Rect Box, Letters;
            public float Cost;
        }

        /// <summary>
        /// One way to print a name: the box it would like, its letters inside that box, the width of the row below and
        /// what it costs to resort to it.
        /// </summary>
        sealed class Wording
        {
            public string Text;
            public Rect Desired, Letters;
            public bool Beside;
            public float Row, Extra;
            /// <summary>
            /// The places nothing fixed covers, nearest first, found as far out as anyone has asked. The price leaves
            /// out the other names, so it holds for every round. NaN until needed; see Ground for what is below zero.
            /// </summary>
            public readonly List<(Vector2 at, float far, float price)> Berths = new List<(Vector2, float, float)>();
            public int Sought;
        }

        const int GroundColumns = 11, GroundSamples = GroundColumns * 2;
        /// <summary>Places to try a name, nearest first and four times sparser once well away from home.</summary>
        static readonly Vector2[] Shifts = Enumerable.Range(0, 105 * 105)
            .Select(i => new Vector2(i % 105 - 52, i / 105 - 52) * 5f).Where(v => v.magnitude <= 70f || v.magnitude <= 260f && v.x % 10f == 0f && v.y % 10f == 0f).OrderBy(v => v.sqrMagnitude).ToArray();
        static readonly Vector2[] Winds = Enumerable.Range(0, 8).Select(i => Draw2D.FromAngle(i * Mathf.PI / 4f)).ToArray();
        static readonly float[] Distances = Shifts.Select(v => v.magnitude).ToArray();

        /// <summary>What lies under a name: points on its own region and at sea, of GroundSamples. The rest is other regions.</summary>
        (int own, int sea) Grounds(int home, Rect name) =>
            LandGrain.Census(new Rect((name.position - _offset) / _zoom, name.size / _zoom), home, GroundColumns, 0.32f, 0.74f);

        /// <summary>
        /// Seats every name, the most important first. Whoever fares worst goes first in the next round, and the
        /// cheapest round stays, by squares: two names a little off read better than one far away, above all one under
        /// threat. While the player moves the chart one round has to do.
        /// </summary>
        void SeatNames(List<Name> names, List<Rect> obstacles, List<Rect> placed, float margin)
        {
            var order = new List<Name>(names);
            float least = float.PositiveInfinity;
            int since = 0;
            var result = new (bool seated, int wording, Rect box, Rect letters)[names.Count];
            for (int round = 0; round < (IsFreeView ? 1 : 7) && since < 3; round++)
            {
                var taken = new List<Rect>(names.Count);
                _seated.Clear();
                float total = 0f;
                foreach (Name name in order)
                {
                    Seat(name, obstacles, placed, taken);
                    total += name.Cost * name.Cost * (name.Deadline != null ? 3f : 1f);
                    if (!name.Seated) continue;
                    taken.Add(Draw2D.Grow(name.Box, margin));
                    _seated.Add(name);
                }
                since++;
                if (total < least)
                {
                    since = 0;
                    least = total;
                    for (int i = 0; i < names.Count; i++) result[i] = (names[i].Seated, names[i].Wording, names[i].Box, names[i].Letters);
                }
                Name worst = order.OrderByDescending(name => name.Cost).First();
                if (worst.Cost < 45f) break;
                // Already first: whoever came next worst has its turn.
                if (order[0] == worst) worst = order.Skip(1).OrderByDescending(name => name.Cost).First();
                order.Remove(worst);
                order.Insert(0, worst);
            }
            for (int i = 0; i < names.Count; i++) (names[i].Seated, names[i].Wording, names[i].Box, names[i].Letters) = result[i];
            _seated.Clear();
            _seated.AddRange(names.Where(name => name.Seated));
        }

        readonly List<Name> _seated = new List<Name>(8);
        /// <summary>The threads run after the names and go round them, but their usual sweep is best left open.</summary>
        readonly List<Vector2[]> _sweeps = new List<Vector2[]>();

        /// <summary>
        /// Finds the seat that costs the reader least. The price is every unit away from its land, other people's
        /// land beneath it, a shore through its letters, a small region hidden by it, a line that runs into
        /// another name, or an order the map does not have.
        /// </summary>
        void Seat(Name name, List<Rect> obstacles, List<Rect> placed, List<Rect> taken)
        {
            const float Lost = 1000f;
            name.Seated = false;
            name.Cost = Lost;
            if (!contentRect.Contains(name.At)) return;
            string id = name.Region;
            Rect view = Draw2D.Grow(contentRect, -10f);
            float reach = IsFreeView ? 120f : 260f, step = Kit.Compact ? 2f : 1f;
            Name Other(string other) => _seated.Find(n => n.Region == other);
            Name europe = Other("europe"), africa = Other("africa"), south = Other("south_asia");
            for (int k = 0; k < name.Wordings.Count; k++)
            {
                Wording wording = name.Wordings[k];
                for (int n = 0; ; n++)
                {
                    if (n == wording.Berths.Count && !Seek(wording, view, Mathf.Min(reach, name.Cost - wording.Extra), step, obstacles, placed)) break;
                    (Vector2 at, float far, float berth) = wording.Berths[n];
                    float price = far + wording.Extra;
                    if (price >= name.Cost) break;
                    // What is known so far is the least it can cost.
                    if (price + (berth < 0f ? -1f - berth : berth) >= name.Cost) continue;
                    var box = new Rect(at, wording.Desired.size);
                    // Europe above Africa whatever happens, and East Asia not below South Asia.
                    if (id == "africa" && europe != null && box.center.y <= europe.Box.center.y + 6f || id == "europe" && africa != null && box.center.y >= africa.Box.center.y - 6f) price += 600f;
                    if (id == "east_asia" && south != null && box.yMin > south.Box.yMin) price += 60f;
                    if (price >= name.Cost) continue;

                    bool clear = true;
                    for (int i = 0; clear && i < taken.Count; i++) clear = !box.Overlaps(taken[i]);
                    if (!clear) continue;
                    var letters = new Rect(box.position + wording.Letters.position, wording.Letters.size);
                    if (float.IsNaN(berth)) wording.Berths[n] = (at, far, berth = Ground(name, box, letters));
                    if (berth < 0f)
                    {
                        if (price - 1f - berth >= name.Cost) continue;
                        wording.Berths[n] = (at, far, berth = -1f - berth + Passage(name, box));
                    }
                    price += berth;
                    if (price >= name.Cost) continue;

                    bool afloat = !box.Contains(name.From);
                    foreach (Name other in _seated)
                    {
                        if (afloat && Meets(name.From, box.center, other.Box)) price += 70f;
                        if (!other.Box.Contains(other.From) && Meets(other.From, other.Box.center, box)) price += 70f;
                    }
                    if (price >= name.Cost) continue;
                    (name.Seated, name.Cost, name.Wording, name.Box, name.Letters) = (true, price, k, box, letters);
                }
            }
        }

        /// <summary>Goes on outwards to the next place clear of marks and overlays, up to a distance.</summary>
        static bool Seek(Wording wording, Rect view, float reach, float step, List<Rect> obstacles, List<Rect> placed)
        {
            for (; wording.Sought < Shifts.Length; wording.Sought++)
            {
                float far = Distances[wording.Sought] * step;
                if (far > reach) return false;
                var box = new Rect(wording.Desired.position + Shifts[wording.Sought] * step, wording.Desired.size);
                bool clear = box.xMin >= view.xMin && box.yMin >= view.yMin && box.xMax <= view.xMax && box.yMax <= view.yMax;
                for (int i = 0; clear && i < placed.Count; i++) clear = !box.Overlaps(placed[i]);
                for (int i = 0; clear && i < obstacles.Count; i++) clear = !box.Overlaps(obstacles[i]);
                if (!clear) continue;
                wording.Berths.Add((box.position, far, float.NaN));
                wording.Sought++;
                return true;
            }
            return false;
        }

        /// <summary>What a seat costs for the ground under it. A name afloat has its passage still to pay: -1 less the price.</summary>
        float Ground(Name name, Rect box, Rect letters)
        {
            float price = name.East && box.center.x < name.Middle || name.West && box.center.x > name.Middle ? 200f : 0f;
            (int own, int sea) = Grounds(name.Home, letters);
            float hides = 40f * Mathf.Clamp01(box.width * box.height / name.Land - 0.5f);
            price += (260f * (GroundSamples - own - sea) + 130f * Mathf.Min(sea, GroundSamples - sea) + hides * own) / GroundSamples;
            foreach (Vector2[] sweep in _sweeps)
                foreach (Vector2 point in sweep)
                    if (box.Contains(point)) { price += 12f; break; }
            return own * 3 >= GroundSamples ? price : -1f - price;
        }

        /// <summary>Afloat, a name belongs to whatever shore is nearest, and its line should reach home past nobody.</summary>
        float Passage(Name name, Rect box)
        {
            float price = 0f;
            Vector2 half = box.size * 0.5f + new Vector2(12f, 12f);
            int home = 0;
            for (int i = 0; i < Winds.Length; i++)
            {
                int near = LandGrain.RegionAt(ToWorld(box.center + Vector2.Scale(Winds[i], half)));
                if (near == name.Home) home++;
                else if (near >= 0)
                {
                    home--;
                    price += 9f;
                }
                int crossed = LandGrain.RegionAt(ToWorld(Vector2.Lerp(name.From, box.center, i / 8f)));
                if (crossed >= 0 && crossed != name.Home) price += 9f;
            }
            if (home < 0) price += 40f;
            // Beyond R'lyeh a name reads as somebody else's, and its line would have to cross the eye.
            if (ShowRlyeh && ToLine(EyeCenter, name.From, box.center) < EyeRadius * 1.3f) price += 400f;
            foreach (var marker in _markers)
                if (marker.at != name.From && marker.region != name.Region && ToLine(marker.at, name.From, box.center) < 14f) price += 60f;
            foreach (Vector2[] sweep in _sweeps)
                for (int i = 1; i < sweep.Length; i++)
                    if (Crosses(sweep[i - 1], sweep[i], name.From, box.center)) { price += 35f; break; }
            return price;
        }

        /// <summary>Whether a straight line enters a box: the stretches it spends between each pair of sides must overlap.</summary>
        static bool Meets(Vector2 from, Vector2 to, Rect box)
        {
            float enter = 0f, leave = 1f, dx = to.x - from.x, dy = to.y - from.y;
            float left = box.xMin - from.x, right = box.xMax - from.x, top = box.yMin - from.y, bottom = box.yMax - from.y;
            if (dx != 0f)
            {
                enter = Mathf.Max(enter, Mathf.Min(left / dx, right / dx));
                leave = Mathf.Min(leave, Mathf.Max(left / dx, right / dx));
            }
            else if (left > 0f || right < 0f) return false;
            if (dy != 0f)
            {
                enter = Mathf.Max(enter, Mathf.Min(top / dy, bottom / dy));
                leave = Mathf.Min(leave, Mathf.Max(top / dy, bottom / dy));
            }
            else if (top > 0f || bottom < 0f) return false;
            return enter <= leave;
        }

        bool IsHighPriority(string id)
        {
            if (State == null) return false;
            return State.Regions[id].Threat != null || (ComparingSacrifice && _offers.ContainsKey(id));
        }

        /// <summary>
        /// Moors every mark on its own region's land, the most urgent first, and returns the room they take from the
        /// lettering. One that finds no land free stands off the nearest shore with a line to it.
        /// </summary>
        List<Rect> PlaceMarkers(List<Rect> obstacles)
        {
            _markers.Clear();
            var rects = new List<Rect>();
            Rect view = Draw2D.Grow(contentRect, -22f);

            // How wide each is drawn, without its pulse.
            float Body(string section) => section == "threat" ? 9f : section == "omens" ? 11f : 14f;

            // Offsets of the slip with Vale's deadline from his watch: beside it, or under or over it.
            Vector2 slip = Vector2.zero;
            Vector2[] slips = Array.Empty<Vector2>();
            if (ValeExpected)
            {
                _valeTag.style.fontSize = Mathf.Max(Kit.Compact ? 13 : 14, (int)Kit.Physical(12f));
                slip = Measure(_valeTag, _valeTag.text) + new Vector2(12f, 5f);
                slips = new[] { new Vector2(15f, -slip.y / 2f), new Vector2(-15f - slip.x, -slip.y / 2f), new Vector2(-slip.x / 2f, 15f), new Vector2(-slip.x / 2f, -21f - slip.y) };
            }

            bool Moor(string id, string section, Vector2 at, float radius)
            {
                Vector2 seat = at, tag = Vector2.zero;
                Vector2 anchor = ToScreen(Geo.Anchor(id));
                bool vale = section == "vale", found = !contentRect.Contains(at) && (section == "threat" || !contentRect.Contains(anchor));
                bool offChart = found;
                float least = float.PositiveInfinity;
                for (int k = 0; k < Shifts.Length && !offChart && Distances[k] < Mathf.Min(least, 160f); k++)
                {
                    Vector2 spot = at + Shifts[k];
                    if (!view.Contains(spot)) continue;
                    float price = Distances[k];
                    bool ashore = OnLand(id, spot);
                    // Vale would rather wait just off the coast, on a line, than on the far side of his region.
                    if (!ashore) price += vale && LandGrain.RegionAt(ToWorld(spot)) < 0 ? 30f : 1000f;
                    if (price >= least) continue;
                    bool clear = true;
                    for (int i = 0; clear && i < _markers.Count; i++)
                    {
                        float apart = Body(_markers[i].section) + Body(section) + 3f;
                        clear = (_markers[i].at - spot).sqrMagnitude >= apart * apart;
                    }
                    var body = Draw2D.Grow(new Rect(spot, Vector2.zero), Body(section));
                    for (int i = _markers.Count; clear && i < rects.Count; i++) clear = !rects[i].Overlaps(body);
                    if (!clear) continue;
                    if (ashore)
                        for (int i = 0; i < 8; i++) if (!OnLand(id, spot + Winds[i] * Body(section))) price += 2f;
                    if (price >= least) continue;
                    // The rite's threads reach their altars; another mark on top of one reads as its end.
                    foreach (Vector2[] sweep in _sweeps)
                        for (int i = 1; i < sweep.Length; i++)
                            if (ToLine(spot, sweep[i - 1], sweep[i]) < Body(section) + 4f) { price += 40f; break; }
                    // A warning's line runs from its pin to the name, which stands about the anchor.
                    foreach (var pin in _markers)
                        if (section != "threat" && pin.section == "threat" && pin.region == id && ToLine(spot, pin.at, anchor) < Body(section) + 3f) price += 40f;
                    // Under an overlay only when there is nowhere else.
                    foreach (Rect rect in obstacles) if (rect.Overlaps(body)) price += 4000f;
                    if (price >= least) continue;
                    Vector2 slot = Vector2.zero;
                    if (vale)
                    {
                        int side = 0;
                        while (side < slips.Length && !Free(new Rect(spot + slips[side], slip))) side++;
                        price += side < slips.Length ? side * 4f : 6000f;
                        // With no room left, the slip may crowd lettering but never cover another mark's tap.
                        if (side == slips.Length)
                        {
                            side = 0;
                            while (side < slips.Length && !Uncovers(new Rect(spot + slips[side], slip))) side++;
                            if (side == slips.Length) price += 2000f;
                        }
                        slot = slips[side % slips.Length];
                        // The slip would name whatever region it lies on.
                        (int own, int sea) = LandGrain.Census(new Rect(ToWorld(spot + slot), slip / _zoom), Array.IndexOf(GameData.RegionIds, id), GroundColumns, 0.2f, 0.8f);
                        price += 4f * (GroundSamples - own - sea);
                        if (price >= least) continue;
                    }
                    (least, seat, tag, found) = (price, spot, slot, true);
                }
                if (!found) return false;
                _markers.Add((seat, radius, id, section));
                rects.Insert(_markers.Count - 1, Draw2D.Grow(new Rect(seat, Vector2.zero), Kit.Compact ? Mathf.Min(radius, 17f) : radius));
                if (offChart) return true;
                if (!OnLand(id, seat)) _leaders.Add((Landfall(id, seat, anchor), seat, id, false));
                if (vale)
                {
                    Place(_valeTag, seat + tag, 0f, 0f);
                    rects.Add(Draw2D.Grow(new Rect(seat + tag, slip), 2f));
                }
                return true;
            }
            bool Uncovers(Rect rect) => contentRect.Contains(rect.min) && contentRect.Contains(rect.max)
                && !_markers.Any(m => Draw2D.Grow(rect, 2f).Contains(m.at));
            bool Free(Rect rect)
            {
                bool clear = view.Contains(rect.min) && view.Contains(rect.max);
                for (int i = 0; clear && i < rects.Count; i++) clear = !rects[i].Overlaps(rect);
                for (int i = 0; clear && i < obstacles.Count; i++) clear = !obstacles[i].Overlaps(rect);
                return clear;
            }

            _seated.Clear();
            _sweeps.Clear();
            _valeTag.style.display = DisplayStyle.None;
            bool over = State == null || GameEngine.IsOver(State);
            foreach (string id in GameData.RegionIds)
            {
                Threat threat = over ? null : State.Regions[id].Threat;
                if (threat != null && Moor(id, "threat", ToScreen(Geo.ThreatPosition(State.Seed, id, threat)), 22))
                {
                    _threatSpot[id] = ToWorld(_markers[_markers.Count - 1].at);
                    continue;
                }
                if (_threatLabels.TryGetValue(id, out Label tag)) tag.style.display = DisplayStyle.None;
            }
            if (State == null) return rects;
            // A small chart brings the marks closer to where the region is anchored.
            float spread = Mathf.Min(1f, _zoom);
            foreach (string id in GameData.RegionIds)
                if (State.Regions[id].Site.Invested)
                    Moor(id, "rites", ToScreen(Geo.Anchor(id)) + new Vector2(0, 32) * spread, GameEngine.MadnessQuickens(State, id) ? 22 : 18);
            if (Tide > 0)
                foreach (var marker in _markers)
                    if (marker.section == "rites") _sweeps.Add(Sweep(EyeCenter, marker.at, 0.18f, 10, EyeRadius * 0.81f));
            if (ValeExpected) Moor(State.InspectorRegion, "vale", ToScreen(Geo.Anchor(State.InspectorRegion)) + new Vector2(6, 66) * _zoom, 18);
            if (!over)
                foreach (string id in GameData.RegionIds)
                    if (HasCircle(id)) Moor(id, "deep", ToScreen(Geo.Anchor(id)) + new Vector2(-34, -21) * spread, 18);
            if (!over)
                foreach (string id in GameData.RegionIds)
                    if (State.Regions[id].Opportunity != null)
                        Moor(id, "omens", ToScreen(Geo.Anchor(id)) + new Vector2(38, -26) * spread, 18);
            return rects;
        }

        /// <summary>Priority: Threats > Sacrifice comparison offers > Selected > Invested sites > Followers.</summary>
        double LabelRank(string id)
        {
            var region = State.Regions[id];
            double rank = region.Population.Followers;
            if (region.Site.Invested) rank += 1e7;
            if (id == Selected) rank += 2e9;
            if (ComparingSacrifice && _offers.TryGetValue(id, out string offer))
                rank += offer == "LOCKED" ? 4e9 : 6e9;
            if (region.Threat != null) rank += 1e10;
            return rank;
        }
    }
}
