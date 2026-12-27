using System.Linq;
using System;
using System.Collections.Generic;
using Awakening.Core.Rules;
using Awakening.Platform;
using UnityEngine;
using UnityEngine.UIElements;
using MeasureMode = UnityEngine.UIElements.VisualElement.MeasureMode;
using PointerType = UnityEngine.UIElements.PointerType;

namespace Awakening.UI.Map
{
    /// <summary>
    /// The strategy map, drawn as an old survey chart: a dark sea inside a ruled neatline, land in
    /// foxed parchment with inked borders. Port of godot/map/world_map.gd. Land and borders redraw
    /// on change; follower dots, threat markers, omens and ritual sites redraw on a clock. The wheel
    /// or a pinch zooms, a drag pans, and a click or tap without a drag picks a region.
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

        public event Action<string> RegionPressed;
        /// <summary>Region and case file section ("threat", "rites" or "omens").</summary>
        public event Action<string, string> MarkerPressed;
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

        readonly VisualElement _sea, _land, _grain, _borders, _dots, _fx, _labels;
        readonly Rect _world;
        readonly Dictionary<string, List<Vector2>> _dotPoints = new Dictionary<string, List<Vector2>>();
        readonly Dictionary<string, List<Vector2>> _outlines = new Dictionary<string, List<Vector2>>();
        readonly Dictionary<string, Color> _regionColor = new Dictionary<string, Color>();
        readonly List<(Vector2 at, float radius, string region, string section)> _markers = new List<(Vector2, float, string, string)>();
        readonly Dictionary<string, (Label title, Label count, Label madness)> _regionLabels = new Dictionary<string, (Label, Label, Label)>();
        readonly Dictionary<Label, Label> _halos = new Dictionary<Label, Label>();
        readonly Dictionary<string, Label> _threatLabels = new Dictionary<string, Label>();
        readonly Label _north, _rlyehName, _rlyehCoords;
        readonly List<(Vector2 from, Vector2 to, string region, bool threat)> _leaders = new List<(Vector2, Vector2, string, bool)>();
        readonly Dictionary<string, Rect> _groupBounds = new Dictionary<string, Rect>();
        string _hoverSection = "";

        float _zoom = 1f;
        Vector2 _offset;
        float _viewScale = 1f;
        Vector2 _viewCenter;
        float _time;
        float _sinceDots;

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
        static readonly Dictionary<string, List<Vector2>> OutlineCache = new Dictionary<string, List<Vector2>>();

        public WorldMap()
        {
            style.overflow = Overflow.Hidden;
            pickingMode = PickingMode.Position;
            focusable = false;
            Rect bounds = Geo.Bounds();
            _world = new Rect(bounds.x - 8, bounds.y - 4, bounds.width + 16, bounds.height + 8);
            _viewCenter = _world.center;
            foreach (string id in GameData.RegionIds)
            {
                if (!DotCache.ContainsKey(id))
                {
                    DotCache[id] = Geo.Scatter(id, MaxDots);
                    OutlineCache[id] = Outline(id);
                }
                _dotPoints[id] = DotCache[id];
                _outlines[id] = OutlineCache[id];
                _regionColor[id] = Palette.Land;
            }
            _sea = Layer(DrawSea);
            _land = Layer(DrawLand);
            _grain = new VisualElement { pickingMode = PickingMode.Ignore, name = "land-grain" };
            _grain.style.position = Position.Absolute;
            _grain.style.backgroundImage = LandGrain.Texture(_world);
            _grain.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            hierarchy.Add(_grain);
            _borders = Layer(DrawBorders);
            _dots = Layer(DrawDots);
            _fx = Layer(DrawFx);
            _labels = new VisualElement { pickingMode = PickingMode.Ignore, name = "labels" };
            Kit.Fill(_labels);
            hierarchy.Add(_labels);
            foreach (string id in GameData.RegionIds)
            {
                Label title = MapLabel(Fonts.BodyBold, Palette.Text, 18, 0f);
                title.style.backgroundColor = Palette.DeskRaised;
                title.style.paddingLeft = title.style.paddingRight = 3;
                title.style.paddingBottom = 1;
                Label count = MapLabel(Fonts.TypeBold, Palette.CultBright, 18, 0f);
                count.name = "map-count-" + id;
                count.style.backgroundColor = CultInk;
                count.style.paddingLeft = count.style.paddingRight = 4;
                count.style.borderTopWidth = count.style.borderBottomWidth = count.style.borderLeftWidth = count.style.borderRightWidth = 1;
                count.style.borderTopColor = count.style.borderBottomColor = count.style.borderLeftColor = count.style.borderRightColor = Palette.Alpha(Palette.CultBright, 0.8f);
                Label madness = MapLabel(Fonts.TypeBold, Palette.Omen, 13, 0f);
                madness.name = "map-madness-" + id;
                madness.style.backgroundColor = Palette.PaperLight;
                madness.style.paddingLeft = madness.style.paddingRight = 3;
                madness.style.borderTopWidth = madness.style.borderBottomWidth = madness.style.borderLeftWidth = madness.style.borderRightWidth = 1;
                _regionLabels[id] = (title, count, madness);
            }
            _north = MapLabel(Fonts.Display, Palette.Brass, 16, 2f, Palette.Ocean);
            _north.text = "N";
            _rlyehName = MapLabel(Fonts.DisplayItalic, Palette.OmenBright, 16, 2f, Palette.Ocean);
            _rlyehName.text = "R'lyeh";
            _rlyehCoords = MapLabel(Fonts.TypeBold, Palette.OmenBright, 12, 2f, Palette.Ocean);
            _rlyehCoords.text = "47°9′S 126°43′W";

            RegisterCallback<GeometryChangedEvent>(_ => Layout(revealSelection: true));
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCancelEvent>(e => { _touches.Remove(e.pointerId); _pressing = false; });
            RegisterCallback<PointerLeaveEvent>(_ => SetHovered(""));
            RegisterCallback<WheelEvent>(OnWheel);
            schedule.Execute(Tick).Every(16);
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
                // Only the halo copy has an SDF outline; the foreground ink keeps its full glyph.
                Label back = Kit.Label("", size, outline, font);
                back.style.position = Position.Absolute;
                back.style.left = back.style.top = 0;
                back.style.paddingLeft = back.style.paddingRight = back.style.paddingTop = back.style.paddingBottom = 0;
                back.style.marginLeft = back.style.marginRight = back.style.marginTop = back.style.marginBottom = 0;
                back.style.unityTextOutlineWidth = halo;
                back.style.unityTextOutlineColor = outline;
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
            _sea.MarkDirtyRepaint();
            string previous = Selected;
            Selected = selectedId ?? "";
            if (Selected != previous && IsFreeView) Layout(revealSelection: true);
            else UpdateLabels();
            Recolor();
            _borders.MarkDirtyRepaint();
            _dots.MarkDirtyRepaint();
        }

        public void RefreshLabels() => UpdateLabels();

        void Tick(TimerState timer)
        {
            float delta = Mathf.Min(timer.deltaTime / 1000f, 0.1f);
            // With reduced motion the clock stands still: markers keep their resting pose.
            if (!Kit.ReducedMotion) _time += delta;
            if (_tween >= 0)
            {
                _tween = Mathf.Min(1f, _tween + delta / 0.3f);
                float t = 1f - Mathf.Pow(1f - _tween, 4); // quartic ease-out
                _viewScale = Mathf.Lerp(_fromScale, 1f, t);
                _viewCenter = Vector2.Lerp(_fromCenter, _world.center, t);
                Layout();
                if (_tween >= 1f) _tween = -1f;
            }
            else UpdateLabels();
            _sinceDots += delta;
            if (_sinceDots >= 0.08f)
            {
                _sinceDots = 0;
                _dots.MarkDirtyRepaint();
            }
        }

        /// <summary>
        /// Text on the chart is made of labels, positioned here before the frame is drawn: UI Toolkit
        /// does not allow changing elements while a layer draws its mesh.
        /// </summary>
        void UpdateLabels()
        {
            if (!(contentRect.width > 0 && contentRect.height > 0)) return;
            _fx.MarkDirtyRepaint();
            Vector2 compass = ToScreen(Geo.Project(-24, -44));
            float radius = Mathf.Clamp(FitZoom() * 26f, 22f, 40f);
            if (contentRect.height < 260) _north.style.display = DisplayStyle.None;
            else Place(_north, compass + new Vector2(0, -radius - 5), 0.5f, 1f);
            var blocked = OverlayRects();
            _leaders.Clear();
            _groupBounds.Clear();
            if (ShowRlyeh)
            {
                Vector2 rlyeh = EyeCenter;
                float radiusEye = EyeRadius;
                blocked.Add(Draw2D.Grow(new Rect(rlyeh, Vector2.zero), radiusEye + 3));
                _rlyehName.style.color = _rlyehCoords.style.color = TideInk;
                void Inscription(Label label, float offset, float width)
                {
                    var area = new Rect(rlyeh.x - width / 2, rlyeh.y + radiusEye + offset, width, 22);
                    if (area.xMin >= 5 && area.xMax < contentRect.width - 5 && area.yMin >= 5 && area.yMax < contentRect.height - 5)
                    {
                        Place(label, new Vector2(rlyeh.x, area.y), .5f, 0);
                        blocked.Add(area);
                    }
                    else label.style.display = DisplayStyle.None;
                }
                Inscription(_rlyehName, 1, 60);
                Inscription(_rlyehCoords, 21, 136);
            }
            else _rlyehName.style.display = _rlyehCoords.style.display = DisplayStyle.None;
            var placed = PlaceMarkers(blocked);
            // A detached deadline can appear to belong to a neighbouring region.
            bool grouped = ShowLabels && (!IsFreeView || _markers.Count > 3 && (Kit.Compact || contentRect.height < 340));
            foreach (var marker in _markers)
            {
                if (marker.section != "threat") continue;
                string id = marker.region;
                Threat threat = State.Regions[id].Threat;
                if (!_threatLabels.TryGetValue(id, out Label text))
                {
                    text = MapLabel(Fonts.TypeBold, Palette.Danger, 15, 0f);
                    text.style.backgroundColor = Palette.PaperLight;
                    text.style.paddingLeft = text.style.paddingRight = 3;
                    text.style.paddingTop = text.style.paddingBottom = 1;
                    text.style.borderTopWidth = text.style.borderBottomWidth = text.style.borderLeftWidth = text.style.borderRightWidth = 1;
                    text.style.borderTopColor = text.style.borderBottomColor = text.style.borderLeftColor = text.style.borderRightColor = Palette.Danger;
                    _threatLabels.Add(id, text);
                }
                // Pair the warning with its region whenever both are in view.
                string kind = Notes.ThreatTag[threat.Kind];
                string prefix = kind + (grouped ? " " : " · ");
                text.text = prefix + (threat.DueMonth - State.ElapsedMonths) + " MO";
                if (grouped)
                {
                    text.style.display = DisplayStyle.None;
                    continue;
                }
                Vector2 at = marker.at;
                Vector2 size = text.MeasureTextSize(text.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
                float w = size.x + 8, h = size.y + 4;
                if (contentRect.Contains(at) && TryLabelRect(new Rect(at.x - w * .5f, at.y - 30 - h, w, h), blocked, placed, out Rect rect, 72))
                {
                    Place(text, rect.position, 0, 0);
                    _leaders.Add((at, rect.center, id, true));
                    placed.Add(Draw2D.Grow(rect, 4));
                }
                else text.style.display = DisplayStyle.None;
            }
            PlaceLabels(blocked, placed, grouped);
            foreach (var pair in _halos)
            {
                Label ink = pair.Key, paper = pair.Value;
                paper.text = ink.text;
                paper.style.fontSize = ink.style.fontSize;
                paper.style.translate = ink.style.translate;
                paper.style.paddingLeft = ink.style.paddingLeft;
                paper.style.paddingRight = ink.style.paddingRight;
                paper.style.display = ink.style.display;
            }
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
            Rect view = new Rect(4, 4, contentRect.width - 8, contentRect.height - 8);
            result = default;
            if (desired.width > view.width || desired.height > view.height) return false;
            Vector2 start = new Vector2(Mathf.Clamp(desired.x, view.xMin, view.xMax - desired.width), Mathf.Clamp(desired.y, view.yMin, view.yMax - desired.height));
            float best = float.PositiveInfinity;
            Rect resultLocal = default;
            void Try(Vector2 position)
            {
                var candidate = new Rect(position, desired.size);
                if (candidate.xMin < view.xMin || candidate.yMin < view.yMin || candidate.xMax > view.xMax || candidate.yMax > view.yMax) return;
                if (obstacles != null)
                    foreach (Rect rect in obstacles) if (candidate.Overlaps(rect)) return;
                foreach (Rect rect in placed) if (candidate.Overlaps(rect)) return;
                float distance = (position - desired.position).sqrMagnitude;
                if (distance > maxShift * maxShift) return;
                if (distance < best) { best = distance; resultLocal = candidate; }
            }
            Try(start);
            if (best == float.PositiveInfinity)
                for (float y = Mathf.Max(view.yMin, start.y - maxShift); y <= Mathf.Min(view.yMax - desired.height, start.y + maxShift); y += 8)
                    for (float x = Mathf.Max(view.xMin, start.x - maxShift); x <= Mathf.Min(view.xMax - desired.width, start.x + maxShift); x += 8) Try(new Vector2(x, y));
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
            }
        }

        internal Vector2 LayoutMarker(string id, string section) =>
            this.LocalToWorld(_markers.First(m => m.region == id && m.section == section).at);

        internal IEnumerable<string> LayoutMissingNames =>
            _regionLabels.Where(p => !Shown(p.Value.title)).Select(p => p.Key);

        internal bool LayoutNorthSouthValid()
        {
            Label north = _regionLabels["europe"].title, south = _regionLabels["africa"].title;
            return !Shown(north) || !Shown(south) || north.worldBound.center.y < south.worldBound.center.y;
        }

        internal bool LayoutPicksValid()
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
                if (!Matches(labels.title, pair.Key) || !Matches(labels.count, pair.Key) || !Matches(labels.madness, pair.Key)) return false;
            }
            foreach (var pair in _threatLabels)
                if (!Matches(pair.Value, pair.Key, "threat")) return false;
            foreach (var marker in _markers)
            {
                if (contentRect.Contains(marker.at) && Pick(marker.at) != (marker.region, marker.section)) return false;
                if (marker.section != "threat" || IsFreeView || !ShowLabels || Selected != "") continue;
                var tag = _threatLabels[marker.region];
                if (!Shown(tag) || !_groupBounds.TryGetValue(marker.region, out Rect group) ||
                    !group.Contains(this.WorldToLocal(tag.worldBound.center))) return false;
            }
            foreach (var line in _leaders)
                if (line.threat && !_markers.Any(m => m.region == line.region && m.section == "threat" && m.at == line.from)) return false;
            return true;
        }
#endif

        bool ShowRlyeh => State == null ? OldGods.All.Count == 1 : State.God == OldGods.Cthulhu;
        bool Stirring => ShowRlyeh && State != null && (State.Status == "alignment" || State.Status == "awakening" || State.Status == "won");

        // Move the engraved rose a little north of the coordinate label so the rim fits.
        Vector2 EyeCenter => ToScreen(Geo.Project(Rlyeh)) + Vector2.down * EyeRadius * 1.65f;
        float EyeRadius => Mathf.Clamp(contentRect.height * 0.115f, 14f, 78f);
        Color TideInk => Stirring ? Palette.Brass : Palette.CultBright;
        int Tide => !ShowRlyeh || State == null || State.Status == "lost" ? 0 : Stirring ? 3 :
            Mathf.Min(2, GameData.RegionIds.Count(id => State.Regions[id].Site.Invested));

        // --- View -------------------------------------------------------------------------

        float FitZoom()
        {
            Rect r = contentRect;
            return Mathf.Min(r.width / _world.width, r.height / _world.height);
        }

        void Layout(bool revealSelection = false)
        {
            Rect r = contentRect;
            if (r.width <= 0 || r.height <= 0 || float.IsNaN(r.width) || float.IsNaN(r.height)) return;
            _zoom = FitZoom() * _viewScale;
            _viewCenter = ClampCenter(_viewCenter, _zoom);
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
            Vector2 min = ToScreen(_world.min);
            _grain.style.left = min.x;
            _grain.style.top = min.y;
            _grain.style.width = _world.width * _zoom;
            _grain.style.height = _world.height * _zoom;
            _sea.MarkDirtyRepaint();
            _land.MarkDirtyRepaint();
            _borders.MarkDirtyRepaint();
            _dots.MarkDirtyRepaint();
            UpdateLabels();
        }

        /// <summary>Keeps the world covering the view where it is big enough to, and centred where not.</summary>
        Vector2 ClampCenter(Vector2 center, float zoom)
        {
            Vector2 half = contentRect.size * 0.5f / zoom;
            for (int axis = 0; axis < 2; axis++)
            {
                float low = _world.min[axis] + half[axis];
                float high = _world.max[axis] - half[axis];
                center[axis] = low <= high ? Mathf.Clamp(center[axis], low, high) : _world.center[axis];
            }
            return center;
        }

        public bool IsFreeView => _viewScale > 1.01f;

        /// <summary>Zooms by <paramref name="factor"/> keeping the world point under <paramref name="at"/> still.</summary>
        public void ZoomAt(Vector2 at, float factor) => ZoomAt(at, at, factor);

        // Transform both touches together so the old midpoint lands at the new one.
        void ZoomAt(Vector2 from, Vector2 to, float factor)
        {
            Vector2 before = ToWorld(from);
            _viewScale = Mathf.Clamp(_viewScale * factor, 1f, MaxViewScale);
            float zoom = FitZoom() * _viewScale;
            _viewCenter = before + (contentRect.size * 0.5f - to) / zoom;
            _tween = -1f;
            Layout();
            ViewChanged?.Invoke(IsFreeView);
        }

        public void PanBy(Vector2 pixels)
        {
            _viewCenter -= pixels / _zoom;
            Layout();
        }

        public void ResetView()
        {
            if (Kit.ReducedMotion || panel == null)
            {
                _viewScale = 1f;
                _viewCenter = _world.center;
                _tween = -1f;
                Layout();
            }
            else
            {
                _fromScale = _viewScale;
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
                // A pinch never ends in a pick; the flag clears on the next press.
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
            if (hit.section != "" && MarkerPressed != null) MarkerPressed.Invoke(hit.region, hit.section);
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
            RegionHovered?.Invoke(id);
        }

        /// <summary>Pick in paint order, using the actual translated bounds of each visible label.</summary>
        (string region, string section) Pick(Vector2 local)
        {
            if (!contentRect.Contains(local)) return ("", "");
            Vector2 point = this.LocalToWorld(local);
            bool Hit(Label label) => Shown(label) && label.worldBound.Contains(point);
            foreach (var pair in _threatLabels)
                if (Hit(pair.Value)) return (pair.Key, "threat");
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
                Color color = Palette.Land;
                if (State != null)
                {
                    RegionState r = State.Regions[id];
                    if (r.Population.Followers > 0)
                    {
                        float tint = Mathf.Clamp01(0.6f + Share(id) * 1.6f);
                        // The cult soaks into the paper like a verdigris stain.
                        color = Color.Lerp(Palette.Land, Palette.Hex(r.Public ? "4eae97" : "62a796"), tint);
                        if (r.Madness > 0)
                        {
                            // Madness leaves a subtle bruised-violet wash across the region.
                            float madTint = Mathf.Clamp01((float)(r.Madness / 100.0) * 0.42f);
                            color = Color.Lerp(color, Palette.Hex("7c6588"), madTint);
                        }
                    }
                }
                if (id == Hovered) color = Palette.Lightened(color, 0.08f);
                if (id == Selected) color = Palette.Hex("e6cb92");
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

        List<Vector2> Parallel(float lat, float fromLon = -180, float toLon = 180)
        {
            var line = new List<Vector2>(61);
            for (int k = 0; k <= 60; k++) line.Add(ToScreen(Geo.Project(Mathf.Lerp(fromLon, toLon, k / 60f), lat)));
            return line;
        }

        /// <summary>The sea inside the chart's outline, its graticule, a ruled neatline and a compass rose.</summary>
        void DrawSea(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            Draw2D.Rect(p, contentRect, Palette.Ocean);
            int tide = Tide;
            // Engraved currents sit behind the continents. Only the static sea layer redraws them.
            for (int i = 0; i < 5 + tide * 5; i += Kit.Compact ? 3 : 1)
            {
                var wave = new Vector2[81];
                for (int j = 0; j < wave.Length; j++)
                {
                    float t = j / 80f;
                    float lat = -30f + i * 2.4f + 13f * Mathf.Sin(10f * t + 1.7f + i * .05f);
                    wave[j] = ToScreen(Geo.Project(360f * t - 180f, lat));
                }
                Draw2D.Polyline(p, wave, Palette.Alpha(TideInk, Kit.Compact ? .09f : .14f + tide * .035f));
            }
            for (int lon = -150; lon <= 150; lon += 30) Draw2D.Polyline(p, Meridian(lon, LatRange.x, LatRange.y), Palette.OceanLine);
            foreach (int lat in new[] { -40, -20, 0, 20, 40, 60, 80 })
                Draw2D.Polyline(p, Parallel(lat), lat == 0 ? Palette.Lightened(Palette.OceanLine, 0.12f) : Palette.OceanLine);
            Draw2D.StrokeRect(p, Draw2D.Grow(contentRect, -5), Palette.Alpha(Palette.LampDim, .7f), 1);
            for (float x = 7; x < contentRect.width - 18; x += 30)
            {
                Draw2D.Rect(p, new Rect(x, 9, 14, 3), Palette.Alpha(Palette.LampDim, .75f));
                Draw2D.Rect(p, new Rect(x, contentRect.height - 12, 14, 3), Palette.Alpha(Palette.LampDim, .75f));
            }
            if (contentRect.height >= 260) DrawCompass(p, ToScreen(Geo.Project(-24, -44)), Mathf.Clamp(FitZoom() * 26f, 22f, 40f));
        }

        void DrawCompass(Painter2D p, Vector2 at, float radius)
        {
            Color ink = Palette.Alpha(Palette.Brass, 0.55f);
            Draw2D.Ring(p, at, radius * 0.72f, ink);
            Draw2D.Ring(p, at, radius * 0.66f, Palette.Alpha(ink, 0.3f));
            for (int k = 0; k < 8; k++)
            {
                float angle = -Mathf.PI / 2 + k * Mathf.PI * 2 / 8f;
                float length = k % 2 == 0 ? radius : radius * 0.55f;
                Vector2 tip = at + Draw2D.FromAngle(angle) * length;
                Vector2 left = at + Draw2D.FromAngle(angle - Mathf.PI / 2) * radius * 0.09f;
                Vector2 right = at + Draw2D.FromAngle(angle + Mathf.PI / 2) * radius * 0.09f;
                Draw2D.Polygon(p, new[] { tip, left, at }, ink);
                Draw2D.Polygon(p, new[] { tip, at, right }, Palette.Alpha(ink, 0.25f));
            }
        }

        void DrawLand(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            foreach (string id in GameData.RegionIds)
            {
                p.fillColor = _regionColor[id];
                foreach (var country in Geo.Regions()[id])
                    foreach (var ring in country.Rings)
                    {
                        if (ring.Length < 3) continue;
                        p.BeginPath();
                        p.MoveTo(ToScreen(ring[0]));
                        for (int i = 1; i < ring.Length; i++) p.LineTo(ToScreen(ring[i]));
                        p.ClosePath();
                        p.Fill(FillRule.NonZero);
                    }
            }
        }

        /// <summary>Segments that belong to exactly one country ring of the region: its outer edge.</summary>
        static List<Vector2> Outline(string id)
        {
            var count = new Dictionary<(long, long, long, long), int>();
            var segments = new Dictionary<(long, long, long, long), (Vector2, Vector2)>();
            foreach (var country in Geo.Regions()[id])
                foreach (var ring in country.Rings)
                    for (int i = 0; i < ring.Length; i++)
                    {
                        Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                        long ax = Mathf.RoundToInt(a.x * 50), ay = Mathf.RoundToInt(a.y * 50);
                        long bx = Mathf.RoundToInt(b.x * 50), by = Mathf.RoundToInt(b.y * 50);
                        if (ax == bx && ay == by) continue;
                        bool aFirst = ax < bx || ax == bx && ay < by;
                        var key = aFirst ? (ax, ay, bx, by) : (bx, by, ax, ay);
                        count[key] = count.TryGetValue(key, out int n) ? n + 1 : 1;
                        segments[key] = (a, b);
                    }
            var lines = new List<Vector2>();
            foreach (var pair in count)
                if (pair.Value == 1)
                {
                    lines.Add(segments[pair.Key].Item1);
                    lines.Add(segments[pair.Key].Item2);
                }
            return lines;
        }

        void Multiline(Painter2D p, List<Vector2> lines, Color color, float width)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.lineCap = LineCap.Butt;
            p.BeginPath();
            for (int i = 0; i + 1 < lines.Count; i += 2)
            {
                p.MoveTo(ToScreen(lines[i]));
                p.LineTo(ToScreen(lines[i + 1]));
            }
            p.Stroke();
        }

        void DrawBorders(MeshGenerationContext context)
        {
            if (contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            foreach (string id in GameData.RegionIds)
            {
                // Country borders inside a region are faint; the region's own edge is inked.
                p.strokeColor = Palette.Alpha(Palette.LandEdge, id == Selected ? 0.45f : 0.7f);
                p.lineWidth = 1f;
                p.lineJoin = LineJoin.Round;
                p.BeginPath();
                foreach (var country in Geo.Regions()[id])
                    foreach (var ring in country.Rings)
                    {
                        if (ring.Length < 2) continue;
                        p.MoveTo(ToScreen(ring[0]));
                        for (int i = 1; i < ring.Length; i++) p.LineTo(ToScreen(ring[i]));
                        p.ClosePath();
                    }
                p.Stroke();
            }
            foreach (string id in GameData.RegionIds) Multiline(p, _outlines[id], Palette.LandEdge, 1.2f);
            foreach (string id in new[] { Hovered, Selected })
                if (!string.IsNullOrEmpty(id))
                    Multiline(p, _outlines[id], Palette.Alpha(Palette.Text, id == Selected ? 0.9f : 0.5f), id == Selected ? 2.6f : 1.6f);
            DrawRoutes(p);
            if (ShowRlyeh) DrawRose(p, EyeCenter, EyeRadius, TideInk, Tide);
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
                    // Across the Pacific: leave one edge of the map and re-enter at the other.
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

        static void RouteArc(Painter2D p, Vector2 from, Vector2 to, Color color, bool ritual = false)
        {
            Vector2 d = to - from;
            Vector2 control = (from + to) * 0.5f + new Vector2(d.y, -d.x).normalized * d.magnitude * 0.18f;
            var points = new Vector2[33];
            for (int i = 0; i <= 32; i++)
            {
                float t = i / 32f;
                points[i] = Vector2.Lerp(Vector2.Lerp(from, control, t), Vector2.Lerp(control, to, t), t);
            }
            // A continuous, dark-edged thread joins each seal to the eye.
            if (ritual)
            {
                Draw2D.Polyline(p, points, Palette.Desk, 4);
                Draw2D.Polyline(p, points, color, 2);
                return;
            }
            // A pale underline keeps the inked route legible over the dark sea.
            for (int pass = 0; pass < 2; pass++)
            {
                p.strokeColor = pass == 0 ? Palette.Alpha(Palette.PaperLight, 0.55f) : color;
                p.lineWidth = pass == 0 ? 3.4f : 1.4f;
                p.lineCap = LineCap.Butt;
                p.BeginPath();
                for (int i = 0; i + 1 < points.Length; i += 2)
                {
                    p.MoveTo(points[i]);
                    p.LineTo(points[i + 1]);
                }
                p.Stroke();
            }
        }

        /// <summary>Follower dots, as small quads written straight into the mesh: thousands of them.</summary>
        void DrawDots(MeshGenerationContext context)
        {
            if (State == null || contentRect.width <= 0) return;
            float dotSize = Mathf.Clamp(_zoom * 1.1f, 1.2f, 3.4f);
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
                    if (!view.Contains(at)) continue;
                    float flicker = 0.75f + 0.25f * Mathf.Sin(_time * 1.7f + i * 2.39f);
                    if (r.Public)
                    {
                        quads.Add((at, dotSize * 2.4f * 0.8f, Palette.Alpha(Palette.Cult, 0.12f * flicker)));
                        quads.Add((at, dotSize * 0.85f, Palette.Alpha(CultInk, 0.95f * flicker)));
                    }
                    else
                    {
                        quads.Add((at, dotSize * 0.75f, Palette.Alpha(CultInk, 0.6f * flicker)));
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

        void DrawFx(MeshGenerationContext context)
        {
            if (State == null || contentRect.width <= 0) return;
            Painter2D p = context.painter2D;
            if (Tide > 0)
                foreach (var marker in _markers)
                    if (marker.section == "rites")
                    {
                        Vector2 rim = EyeCenter + (marker.at - EyeCenter).normalized * EyeRadius * .81f;
                        RouteArc(p, rim, marker.at, TideInk, ritual: true);
                    }
            foreach (var leader in _leaders)
            {
                bool focus = leader.region == (Hovered != "" ? Hovered : Selected);
                float alpha = focus || !Kit.Compact ? 1f : .65f;
                void Segment(Vector2 start, Vector2 end)
                {
                    Draw2D.Line(p, start, end, Palette.Alpha(Palette.PaperLight, alpha), focus ? 4 : 2.5f);
                    Color ink = leader.threat ? Palette.Danger : Palette.Text;
                    Draw2D.Line(p, start, end, Palette.Alpha(ink, alpha), focus ? 2.5f : 1.25f);
                }
                if (leader.threat && WarningBend(leader.region, leader.from, leader.to, out float row))
                {
                    var bend = new Vector2(leader.from.x, row);
                    Segment(leader.from, bend);
                    Segment(bend, new Vector2(leader.to.x, row));
                }
                else Segment(leader.from, leader.to);
                if (!leader.threat) Draw2D.Circle(p, leader.from, 2.75f, Palette.Text);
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
                    case "rites": DrawSite(p, marker.at, marker.region, region); break;
                    case "omens": DrawOmen(p, marker.at); break;
                }
            }
        }

        // The eye opens with the funded sites. Its pose carries the same signal with motion off.
        internal static void DrawRose(Painter2D p, Vector2 at, float radius, Color ink, int tide)
        {
            Draw2D.Circle(p, at, radius * .8f, Palette.DeskRaised);
            for (int i = 0; i < 3; i++) Draw2D.Ring(p, at, radius * (.65f + i * .078f), ink, i == 2 ? 1.6f : .8f);
            for (int i = 0; i < 64; i++)
            {
                Vector2 axis = Draw2D.FromAngle(i * Mathf.PI / 32f) * radius;
                float length = i % 8 == 0 ? 1f : i % 4 == 0 ? .9f : .78f;
                Draw2D.Line(p, at + axis * .7f, at + axis * length, ink, i % 8 == 0 ? 2 : 1);
            }
            float opening = .025f + tide * .085f;
            var lid = new Vector2[42];
            for (int i = 0; i <= 20; i++)
            {
                float x = i / 10f - 1;
                float h = 1f - x * x;
                lid[i] = at + radius * new Vector2(.59f * x, -h * opening);
                lid[41 - i] = at + radius * new Vector2(.59f * x, h * opening);
                if (i > 0 && i < 20)
                    for (int side = -1; side <= 1; side += 2)
                        Draw2D.Line(p, at + radius * new Vector2(.59f * x, side * h * .35f),
                            at + radius * new Vector2(.62f * x, side * Mathf.Sqrt(h) * .56f), Palette.Alpha(ink, .65f));
            }
            Draw2D.Polygon(p, lid, ink);
            Draw2D.Circle(p, at, radius * opening * .94f, Palette.DeskRaised);
            Draw2D.Line(p, at + Vector2.up * radius * opening * .73f, at + Vector2.down * radius * opening * .73f, ink, radius * .065f);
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
            // A slowly turning pentagram: five points joined by every second vertex; quickened sites turn faster.
            float spinRate = quickened ? 0.35f + (float)GameEngine.MadnessHaste(r) * 0.9f : 0.35f;
            float spin = _time * spinRate - Mathf.PI / 2;
            var star = new Vector2[6];
            for (int k = 0; k < 6; k++) star[k] = at + Draw2D.FromAngle(spin + (k * 2 % 5) * Mathf.PI * 2 / 5f) * 7f;
            Draw2D.Polyline(p, star, Palette.Alpha(color, ready || !supported ? 0.6f + 0.4f * pulse : 0.85f), 1.3f);
            if (quickened)
            {
                // Crisp double-chevron badge on the seal rim: Madness is hastening preparation.
                Vector2 q = at + new Vector2(11f, -10f);
                Draw2D.Circle(p, q, 6.2f, Palette.OmenDeep);
                Draw2D.Ring(p, q, 6.2f, Palette.OmenBright, 1.3f);
                Draw2D.Polyline(p, new[] { q + new Vector2(-3.2f, -2.5f), q + new Vector2(-0.6f, 0f), q + new Vector2(-3.2f, 2.5f) }, Palette.PaperLight, 1.3f);
                Draw2D.Polyline(p, new[] { q + new Vector2(0.4f, -2.5f), q + new Vector2(3.0f, 0f), q + new Vector2(0.4f, 2.5f) }, Palette.PaperLight, 1.3f);
            }
            if (!supported)
            {
                // A struck-through seal: stalled, readable without the colour.
                Draw2D.Line(p, at + new Vector2(-11, 11), at + new Vector2(11, -11), Palette.PaperLight, 4f);
                Draw2D.Line(p, at + new Vector2(-11, 11), at + new Vector2(11, -11), color, 2.2f);
            }
        }

        void DrawOmen(Painter2D p, Vector2 at)
        {
            float glow = 0.5f + 0.5f * Mathf.Sin(_time * 3f);
            Draw2D.Circle(p, at, 15f, Palette.Alpha(Palette.Omen, 0.14f + 0.1f * glow));
            var diamond = new[] { at + new Vector2(0, -10), at + new Vector2(10, 0), at + new Vector2(0, 10), at + new Vector2(-10, 0) };
            Draw2D.Polygon(p, diamond, Palette.OmenDeep);
            Draw2D.Polyline(p, diamond, Palette.OmenBright, 1.6f, true);
            // An eye: the omen is watching back.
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

        /// <summary>
        /// Positions a label so that <paramref name="anchor"/> sits at the given fraction of its width
        /// and height (Godot draws text from its baseline; 0.8 of the height approximates it).
        /// </summary>
        static void Place(Label label, Vector2 anchor, float alignX, float alignY)
        {
            Vector2 size = label.MeasureTextSize(label.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
            label.style.translate = new Translate(anchor.x - (size.x + label.style.paddingLeft.value.value + label.style.paddingRight.value.value) * alignX, anchor.y - size.y * alignY);
            label.style.display = DisplayStyle.Flex;
        }

        /// <summary>
        /// Region names and follower counts on a pale halo, so borders never cross the letters. Type
        /// grows a little as the chart is zoomed. Labels are placed in order of importance; one that
        /// would cover another moves just above or below its anchor.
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
            bool spread = grouped && contentRect.height < 340 && contentRect.width > _world.width * _zoom + 290;
            float grow = Mathf.Clamp(Mathf.Sqrt(_viewScale), 1f, grouped && contentRect.width < 760 ? 1.1f : 1.5f);
            int sizeTitle = Mathf.RoundToInt((FitZoom() < 1f ? 18 : 20) * grow);
            int sizeCount = Mathf.RoundToInt((FitZoom() < 1f ? 15 : 17) * grow);
            int sizeMad = Mathf.RoundToInt((FitZoom() < 1f ? 12 : 13) * grow);
            if (Kit.Compact)
            {
                sizeTitle = Mathf.Max(sizeTitle, 19);
                sizeCount = Mathf.Max(sizeCount, 17);
                sizeMad = Mathf.Max(sizeMad, 16);
            }
            var order = new List<string>(GameData.RegionIds);
            order.Sort((a, b) => LabelRank(b).CompareTo(LabelRank(a)));
            // Reserve the northern row first. Otherwise a large African threat badge can
            // take Europe's only slot and reverse their apparent positions.
            if (spread)
            {
                order.Remove("europe");
                order.Remove("middle_east");
                order.Insert(0, "europe");
                order.Insert(1, "middle_east");
            }
            foreach (string id in order)
            {
                (Label title, Label count, Label madness) = _regionLabels[id];
                RegionState r = State.Regions[id];
                title.text = GameData.Regions[id].Name;
                double followers = r.Population.Followers;
                int mad = followers > 0 ? (int)Math.Round(r.Madness, MidpointRounding.AwayFromZero) : 0;
                count.text = _offers.TryGetValue(id, out string offer) ? offer : followers > 0 ? Format.Count(followers) : "";
                count.style.color = offer == null ? Palette.CultBright : Palette.Lamp;
                // Madness is read in the case file; the chart only flags it once it draws occultists.
                madness.text = mad > 0 && GameEngine.MadnessHigh(r) ? $"MAD {mad}%" : "";
                title.style.fontSize = sizeTitle;
                count.style.fontSize = sizeCount;
                madness.style.fontSize = sizeMad;
                Vector2 titleSize = title.MeasureTextSize(title.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
                Vector2 countSize = count.text.Length > 0 ? count.MeasureTextSize(count.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined) : Vector2.zero;
                Vector2 madSize = madness.text.Length > 0 ? madness.MeasureTextSize(madness.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined) : Vector2.zero;
                float titleW = titleSize.x + 6;
                float countW = count.text.Length > 0 ? countSize.x + 10 : 0;
                float madW = madness.text.Length > 0 ? madSize.x + 8 : 0;
                float subW = countW + (countW > 0 && madW > 0 ? 4 : 0) + madW;
                float subH = Mathf.Max(countW > 0 ? countSize.y + 2 : 0, madW > 0 ? madSize.y + 2 : 0);
                Label deadline = null;
                float deadlineW = 0;
                int warningIndex = grouped && r.Threat != null ? _markers.FindIndex(m => m.region == id && m.section == "threat") : -1;
                if (warningIndex >= 0)
                {
                    deadline = _threatLabels[id];
                    Vector2 size = deadline.MeasureTextSize(deadline.text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
                    deadlineW = size.x + 8;
                    subW += deadlineW + (subW > 0 ? 4 : 0);
                    subH = Mathf.Max(subH, size.y + 4);
                }
                bool countBesideName = deadline != null && countW > 0 && (!spread || madW == 0);
                if (countBesideName)
                {
                    titleW += countW + 4;
                    subW = deadlineW + (madW > 0 ? 4 + madW : 0);
                }
                float height = titleSize.y + subH + 10;
                float width = Mathf.Max(titleW, subW);
                Vector2 at = ToScreen(Geo.Anchor(id));
                // On short, wide screens use the empty ocean on either side of the chart.
                // A leader connects each displaced title to the region it actually selects.
                var desired = new Rect(at.x - width * .5f, at.y - titleSize.y, width, height);
                if (spread)
                {
                    float longitude = Geo.Anchors[id].x;
                    if (longitude < -40) desired.x = ToScreen(_world.min).x - width - 6;
                    else if (longitude > 60) desired.x = ToScreen(_world.max).x + 6;
                    else if (id == "europe") { desired.y = 5; desired.x -= 45; }
                    else if (id == "middle_east") { desired.x = at.x + 12; desired.y = 5; }
                    else if (id == "africa") { desired.y = contentRect.height - height - 5; desired.x -= 30; }
                }
                if (!contentRect.Contains(at) || !TryLabelRect(desired, obstacles, placed, out Rect rect, spread ? 255 : 120))
                {
                    title.style.display = count.style.display = madness.style.display = DisplayStyle.None;
                    continue;
                }
                placed.Add(Draw2D.Grow(rect, 3));
                if (grouped) _groupBounds[id] = rect;
                // Lead a grouped deadline to its red warning, not a second point
                // elsewhere on the same landmass. End at the nearest edge of the label.
                if (deadline != null)
                {
                    Vector2 warning = _markers[warningIndex].at;
                    Vector2 end = new Vector2(Mathf.Clamp(warning.x, rect.xMin + 4, rect.xMax - 4),
                        Mathf.Clamp(warning.y, rect.yMin + 4, rect.yMax - 4));
                    _leaders.Add((warning, end, id, true));
                }
                else if (!Draw2D.Grow(rect, 12).Contains(at))
                {
                    float edge = Mathf.Clamp(at.x, rect.center.x - titleW * .5f + 2, rect.center.x + titleW * .5f - 2);
                    _leaders.Add((at, new Vector2(edge, rect.y + titleSize.y * .5f), id, false));
                }
                bool emphasized = id == Selected || id == Hovered;
                title.style.color = emphasized ? Palette.Text : Palette.Lamp;
                title.style.backgroundColor = emphasized ? Palette.Lamp : Palette.DeskRaised;
                title.style.borderBottomWidth = emphasized ? 2 : 0;
                title.style.borderBottomColor = Palette.Text;
                float center = rect.center.x - (countBesideName ? (countW + 4) * .5f : 0);
                Place(title, new Vector2(center, rect.y + 3), .5f, 0);
                float rowX = rect.center.x - subW * 0.5f;
                float rowY = rect.y + titleSize.y + 6;
                if (deadline != null) Place(deadline, new Vector2(rowX + subW - deadlineW, rowY), 0, 0);
                if (countBesideName) Place(count, new Vector2(rect.center.x + titleW * .5f - countW, rect.y + 4), 0, 0);
                else if (count.text.Length > 0) Place(count, new Vector2(rowX, rowY), 0f, 0f);
                else count.style.display = DisplayStyle.None;
                if (madness.text.Length > 0)
                {
                    bool high = GameEngine.MadnessHigh(r);
                    Color edge = high ? Palette.Omen : Palette.Alpha(Palette.Omen, 0.65f);
                    madness.style.backgroundColor = high ? Color.Lerp(Palette.PaperLight, Palette.Omen, 0.14f) : Palette.PaperLight;
                    madness.style.borderTopColor = madness.style.borderBottomColor = madness.style.borderLeftColor = madness.style.borderRightColor = edge;
                    Place(madness, new Vector2(rowX + (!countBesideName && countW > 0 ? countW + 4 : 0), rowY + Mathf.Max(0f, (countSize.y - madSize.y) * 0.5f)), 0f, 0f);
                }
                else madness.style.display = DisplayStyle.None;
            }
        }

        /// <summary>Reserve the full pulse and badge footprints before fitting any text.</summary>
        List<Rect> PlaceMarkers(List<Rect> obstacles)
        {
            _markers.Clear();
            var rects = new List<Rect>();

            bool Reserve(string id, string section, Vector2 at, float radius)
            {
                float extent = section == "omens" ? radius + 3 : radius;
                Rect desired = Draw2D.Grow(new Rect(at, Vector2.zero), extent);
                if (contentRect.Overlaps(desired) || (section != "threat" && contentRect.Contains(ToScreen(Geo.Anchor(id)))))
                {
                    // A note may cover the whole neighbourhood. Keep symbols separate even then.
                    if (!TryLabelRect(desired, obstacles, rects, out Rect slot, 96)
                        && !TryLabelRect(desired, null, rects, out slot)) return false;
                    rects.Add(slot);
                    at = slot.center;
                }
                // Keep the reserved slot still while the omen floats inside it.
                if (section == "omens") at.y += Mathf.Sin(_time * 2.2f) * 2.5f;
                _markers.Add((at, radius, id, section));
                return true;
            }

            bool over = State == null || GameEngine.IsOver(State);
            foreach (string id in GameData.RegionIds)
            {
                Threat threat = over ? null : State.Regions[id].Threat;
                if (threat != null && Reserve(id, "threat", ToScreen(Geo.ThreatPosition(State.Seed, id, threat)), 22)) continue;
                if (_threatLabels.TryGetValue(id, out Label tag)) tag.style.display = DisplayStyle.None;
            }
            if (State == null) return rects;
            foreach (string id in GameData.RegionIds)
                if (State.Regions[id].Site.Invested)
                    Reserve(id, "rites", ToScreen(Geo.Anchor(id)) + new Vector2(0, 32), GameEngine.MadnessQuickens(State, id) ? 22 : 18);
            if (!over)
                foreach (string id in GameData.RegionIds)
                    if (State.Regions[id].Opportunity != null)
                        Reserve(id, "omens", ToScreen(Geo.Anchor(id)) + new Vector2(38, -26), 15);
            return rects;
        }

        /// <summary>Hover changes the ink only. Reordering would move a label out from under the pointer.</summary>
        double LabelRank(string id)
        {
            if (id == Selected) return 1e9;
            var region = State.Regions[id];
            return (region.Threat != null ? 1e7 : 0) + region.Population.Followers;
        }
    }
}
