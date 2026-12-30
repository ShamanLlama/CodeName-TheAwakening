using System.Collections.Generic;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using MeasureMode = UnityEngine.UIElements.VisualElement.MeasureMode;

namespace Awakening.UI
{
    /// <summary>Ten divisions of world awareness, paired with the exact percentage.</summary>
    public sealed class AwarenessGauge : VisualElement
    {
        double _value;
        public double Value { set { _value = value; MarkDirtyRepaint(); } }

        public AwarenessGauge()
        {
            pickingMode = PickingMode.Ignore;
            style.width = Kit.Compact ? 88 : 102;
            style.height = 12;
            style.flexShrink = 0;
            generateVisualContent += context =>
            {
                // A scale let into the wood: ten divisions, filled from the left.
                Painter2D p = context.painter2D;
                Rect r = contentRect;
                Draw2D.Rect(p, r, Palette.Groove);
                Draw2D.Rect(p, new Rect(r.x, r.yMax - 1, r.width, 1), Palette.GrooveLight);
                var tube = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 5);
                float filled = tube.width * Mathf.Clamp01((float)_value / 100);
                Draw2D.Rect(p, tube, Palette.Alpha(Palette.LampDim, 0.16f));
                if (filled > 0)
                {
                    Draw2D.Rect(p, new Rect(tube.x, tube.y, filled, tube.height), Palette.DangerBright);
                    Draw2D.Rect(p, new Rect(tube.x, tube.y, filled, 1.5f), Palette.Lamp);
                }
                for (int i = 1; i < 10; i++)
                {
                    float x = tube.x + tube.width * i / 10;
                    Draw2D.Rect(p, new Rect(x - 0.75f, i == 5 ? r.y : tube.y, 1.5f, i == 5 ? r.height : tube.height), Palette.Groove);
                }
            };
        }
    }

    /// <summary>
    /// One wax seal per required site: an outline when unfunded, filling as preparation advances,
    /// verdigris when ready, oxblood when its region no longer supports it.
    /// </summary>
    public sealed class SiteSeals : VisualElement
    {
        GameState _state;

        public GameState State
        {
            get => _state;
            set
            {
                _state = value;
                MarkDirtyRepaint();
            }
        }

        public SiteSeals()
        {
            pickingMode = PickingMode.Ignore;
            style.width = 120;
            style.height = 30;
            style.flexShrink = 0;
            generateVisualContent += Draw;
        }

        static Vector2[] Seal(Vector2 c, float radius)
        {
            var points = new Vector2[36];
            for (int k = 0; k < 36; k++)
                points[k] = c + Draw2D.FromAngle(k * Mathf.PI * 2 / 36f) * (radius + (k % 2 == 0 ? 1.2f : -0.6f));
            return points;
        }

        static void Star(Painter2D p, Vector2 c, float radius, Color color)
        {
            var star = new Vector2[6];
            for (int k = 0; k < 6; k++) star[k] = c + Draw2D.FromAngle(-Mathf.PI / 2 + (k * 2 % 5) * Mathf.PI * 2 / 5f) * radius;
            Draw2D.Polyline(p, star, color, 1.2f);
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            var sites = new List<RegionState>();
            if (_state != null)
                foreach (string id in GameData.RegionIds)
                    if (_state.Regions[id].Site.Invested) sites.Add(_state.Regions[id]);
            // Ready seals first, then by preparation; the order matches the "n / 3" caption.
            var rank = new Dictionary<string, int> { ["ready"] = 3, ["preparing"] = 2, ["unsupported"] = 1, ["dormant"] = 0 };
            sites.Sort((a, b) =>
            {
                int ra = rank[Notes.SiteState(_state, a)], rb = rank[Notes.SiteState(_state, b)];
                return ra != rb ? rb.CompareTo(ra) : b.Site.Progress.CompareTo(a.Site.Progress);
            });
            int siteMonths = _state != null ? GameEngine.SiteMonths(_state) : Balance.SiteMonths;
            for (int i = 0; i < Balance.RequiredSites; i++)
            {
                var c = new Vector2(16 + i * 38, contentRect.height * 0.5f);
                Vector2[] seal = Seal(c, 12f);
                if (i >= sites.Count)
                {
                    for (int k = 0; k < seal.Length; k += 3) Draw2D.Line(p, seal[k], seal[(k + 1) % seal.Length], Palette.LampDim, 1.2f);
                    continue;
                }
                RegionState r = sites[i];
                string state = Notes.SiteState(_state, r);
                bool ready = state == "ready";
                Color color = state == "ready" ? Palette.CultBright : state == "preparing" ? Palette.OmenBright : Palette.DangerBright;
                if (ready)
                {
                    // Pressed wax: a dark skirt, the lamp on its upper lip, a sunken disc.
                    Draw2D.Polygon(p, Seal(c + new Vector2(1.2f, 1.8f), 12.6f), Palette.Groove);
                    Draw2D.Polygon(p, seal, color);
                    Draw2D.Arc(p, c, 10.8f, Mathf.PI * 0.95f, Mathf.PI * 1.65f, Palette.Lamp, 1.4f);
                    Draw2D.Circle(p, c, 9f, Palette.Darkened(color, 0.22f));
                    Star(p, c, 7f, Palette.Desk);
                }
                else
                {
                    float fill = (float)r.Site.Progress / siteMonths;
                    float level = c.y + 13 - 26 * fill;
                    List<Vector2> below = Draw2D.ClipBelow(seal, level);
                    if (below.Count >= 3) Draw2D.Polygon(p, below, Palette.Alpha(color, 0.6f));
                    Draw2D.Polyline(p, seal, color, 1.4f, true);
                    Star(p, c, 7f, Palette.Alpha(color, 0.8f));
                }
                if (state == "dormant" || state == "unsupported")
                {
                    // Struck through: stalled, readable without the colour.
                    Draw2D.Line(p, c + new Vector2(-11, 11), c + new Vector2(11, -11), Palette.Desk, 4f);
                    Draw2D.Line(p, c + new Vector2(-11, 11), c + new Vector2(11, -11), Palette.DangerBright, 2.2f);
                }
            }
        }
    }

    /// <summary>The brass that the two rules of the ledger share, in the units of build-ui-art.py (rule, runner).</summary>
    static class RuleBrass
    {
        public const float Shadow = 3, Lip = 4, End = 6;
        /// <summary>The lower edge of the channel. On larger screens it is wide enough to be engraved.</summary>
        public static float Sill => Kit.Compact ? 4 : 18;

        /// <summary>The paper strip, with room around it for the channel.</summary>
        public static void Strip(VisualElement strip)
        {
            strip.style.height = Kit.Compact ? 18 : 20;
            strip.style.flexShrink = 0;
            strip.style.marginLeft = strip.style.marginRight = End;
            strip.style.marginTop = Lip + 2;
            strip.style.marginBottom = Sill + 2;
            strip.style.backgroundColor = Palette.PaperLight;
            Kit.AddGrain(strip, 0.6f);
        }

        /// <summary>A part of the brass, baked at twice its size.</summary>
        static VisualElement Metal(VisualElement strip, string art, int top, int sides, int bottom)
        {
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.style.position = Position.Absolute;
            part.style.backgroundImage = Kit.Art(art);
            part.style.unitySliceTop = top;
            part.style.unitySliceLeft = part.style.unitySliceRight = sides;
            part.style.unitySliceBottom = bottom;
            part.style.unitySliceScale = 0.5f;
            strip.Add(part);
            return part;
        }

        public static void Channel(VisualElement strip)
        {
            VisualElement brass = Metal(strip, Kit.Compact ? "rule_low" : "rule", 26, 30, Kit.Compact ? 18 : 46);
            brass.style.left = brass.style.right = -End - Shadow;
            brass.style.top = -Lip - Shadow;
            brass.style.bottom = -Sill - Shadow;
        }

        /// <summary>The cursor. Its hair line stands on its left, whatever its width.</summary>
        public static VisualElement Runner(VisualElement strip)
        {
            VisualElement runner = Metal(strip, "runner", 20, 0, 16);
            runner.style.width = 22;
            runner.style.marginLeft = -11;
            runner.style.top = -Lip - 7;
            runner.style.bottom = -Sill - 5;
            return runner;
        }

        /// <summary>Lettering cut into the sill, clear of its lower bevel.</summary>
        public static Label Engrave(VisualElement strip, string text)
        {
            Label cut = Kit.Label(text, 13, Palette.BrassInk, Fonts.BodyBold);
            cut.style.position = Position.Absolute;
            cut.style.bottom = 2.5f - Sill;
            cut.style.height = Sill - 1.5f;
            cut.style.unityTextAlign = TextAnchor.MiddleCenter;
            // The cut's lower edge catches the lamp.
            cut.style.textShadow = new TextShadow { offset = new Vector2(0.6f, 1f), color = Palette.Alpha(Palette.Lamp, 0.55f) };
            strip.Add(cut);
            return cut;
        }

        public static Label Lettering(VisualElement strip, Color ink)
        {
            Label name = Kit.Label("", 13, ink, Fonts.TypeBold);
            name.style.position = Position.Absolute;
            name.style.top = name.style.bottom = 0;
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            strip.Add(name);
            return name;
        }

        public static float Width(Label label, string text) =>
            label.MeasureTextSize(text, 0, MeasureMode.Undefined, 0, MeasureMode.Undefined).x;

        /// <summary>Adds the part of a cut that stays outside <paramref name="clear"/>, where the lettering goes.</summary>
        public static void Cut(Painter2D p, Vector2 a, Vector2 b, Rect clear)
        {
            Vector2 d = b - a;
            float enter = 0, leave = 1;
            for (int axis = 0; axis < 2; axis++)
            {
                if (Mathf.Abs(d[axis]) < 0.001f)
                {
                    if (a[axis] <= clear.min[axis] || a[axis] >= clear.max[axis]) leave = -1;
                    continue;
                }
                float t0 = (clear.min[axis] - a[axis]) / d[axis], t1 = (clear.max[axis] - a[axis]) / d[axis];
                enter = Mathf.Max(enter, Mathf.Min(t0, t1));
                leave = Mathf.Min(leave, Mathf.Max(t0, t1));
            }
            if (leave <= enter) enter = leave = 1;
            if (enter > 0.01f) { p.MoveTo(a); p.LineTo(a + d * enter); }
            if (leave < 0.99f) { p.MoveTo(a + d * leave); p.LineTo(b); }
        }

        /// <summary>A hatch on the slant across a stretch of the strip, crossed when it means trouble.</summary>
        public static void Hatch(Painter2D p, Rect part, Rect clear, float step, bool crossed)
        {
            float h = part.height;
            for (float x = part.x - h + 3; x < part.xMax; x += step)
            {
                float left = Mathf.Max(part.x, x), right = Mathf.Min(part.xMax, x + h);
                Cut(p, new Vector2(left, h - (left - x)), new Vector2(right, h - (right - x)), clear);
                if (crossed) Cut(p, new Vector2(left, left - x), new Vector2(right, right - x), clear);
            }
        }
    }

    /// <summary>
    /// The ritual timetable as an almanac rule: a printed paper strip let into a brass channel, from January
    /// 1908 to the close of the alignment, with a runner at today. Each stretch has its own printer's tint
    /// and says what it is for in the longest wording that fits it, so the strip reads without a pointer
    /// and without colour: months gone, months left to fund the missing sites, consecration, alignment.
    /// </summary>
    public sealed class RiteTimeline : VisualElement
    {
        public int Now, FundBy = -1;
        public bool Late;
        /// <summary>Every required site is ready: nothing is left to do but keep them.</summary>
        public bool Ready;
        /// <summary>True when the funding stretch on the strip itself printed the calendar deadline.</summary>
        public bool ShowsFundDate { get; private set; }
        public event System.Action Changed;

        readonly Label[] _names = new Label[4];
        readonly Rect[] _clear = new Rect[4];
        readonly List<Label> _years = new List<Label>();
        readonly VisualElement _runner;

        public RiteTimeline()
        {
            pickingMode = PickingMode.Position;
            RuleBrass.Strip(this);
            var print = new VisualElement { pickingMode = PickingMode.Ignore };
            Kit.Fill(print);
            print.generateVisualContent += Print;
            Add(print);
            for (int i = 0; i < _names.Length; i++) _names[i] = RuleBrass.Lettering(this, Palette.Text);
            RuleBrass.Channel(this);
            if (!Kit.Compact)
                // Every other year is engraved on the sill, under its mark.
                for (int month = 0; month < Balance.Deadline; month += 24)
                    _years.Add(RuleBrass.Engrave(this, (1908 + month / 12).ToString()));
            _runner = RuleBrass.Runner(this);
            RegisterCallback<GeometryChangedEvent>(_ => Refresh());
        }

        // Past, funding, consecration, alignment: the month each one ends.
        int[] Ends()
        {
            int fund = Mathf.Max(Now, FundBy), prepared = Mathf.Max(fund, Balance.PreparationMonths);
            return new[] { Now, fund, prepared, Mathf.Max(prepared, Balance.Deadline) };
        }

        float X(int month) => contentRect.width * Mathf.Clamp01(month / (float)Balance.Deadline);

        public void Refresh()
        {
            if (!(contentRect.width > 0)) return;
            string close = Format.Date(Balance.Deadline), align = Format.Date(Balance.PreparationMonths);
            string[] fundWording = Late
                ? new[] { "TOO LATE TO FUND ALTARS IN TIME", "FUND ALTARS", "FUND" }
                : FundBy >= 0
                    ? new[] { "FUND ALTARS BY " + Format.Date(FundBy), "FUND BY " + Format.DateShort(FundBy), "FUND ALTARS", "FUND" }
                    : new[] { "TIME LEFT TO FUND ALTARS", "FUND ALTARS", "FUND" };
            var wording = new[]
            {
                new[] { "1908 TO " + Format.Date(Now), "SINCE 1908", "1908" },
                fundWording,
                Ready
                    ? new[] { "HOLD UNTIL ALIGNMENT", "HOLD" }
                    : new[] { "ALTARS CONSECRATE UNTIL " + align, "ALTARS CONSECRATE", "CONSECRATE", "WAIT" },
                new[] { "STARS ALIGN UNTIL " + close, "STARS ALIGN", "RITE" },
            };
            int[] ends = Ends();
            int from = 0;
            bool showsFundDate = false;
            for (int i = 0; i < _names.Length; i++)
            {
                float x = X(from), width = X(ends[i]) - x;
                from = ends[i];
                string shown = "";
                Vector2 size = Vector2.zero;
                foreach (string candidate in wording[i])
                {
                    size = _names[i].MeasureTextSize(candidate.ToUpperInvariant(), 0, MeasureMode.Undefined, 0, MeasureMode.Undefined);
                    if (size.x + 8 > width) continue;
                    shown = candidate.ToUpperInvariant();
                    break;
                }
                if (i == 1 && !Late && FundBy >= 0 && shown.Contains("BY ")) showsFundDate = true;
                _names[i].text = shown;
                _names[i].style.left = x;
                _names[i].style.width = Mathf.Max(0, width);
                // The tint stops short of the lettering, as on the chart.
                _clear[i] = shown == "" ? default : new Rect(x + (width - size.x) / 2 - 5, contentRect.height / 2 - 7, size.x + 10, 14);
            }
            for (int i = 0; i < _years.Count; i++)
            {
                float width = RuleBrass.Width(_years[i], _years[i].text) + 2;
                _years[i].style.width = width;
                float left = Mathf.Clamp(X(i * 24) - width / 2, 0, contentRect.width - width);
                _years[i].style.left = left;
                // A year the runner would touch gives way to it whole.
                Kit.SetVisible(_years[i], Mathf.Abs(left + width / 2 - X(Now)) > width / 2 + 12);
            }
            _runner.style.left = X(Now);
            this[1].MarkDirtyRepaint();
            if (showsFundDate != ShowsFundDate)
            {
                ShowsFundDate = showsFundDate;
                Changed?.Invoke();
            }
        }

        void Print(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Rect r = contentRect;
            if (r.width <= 0) return;
            Color[] inks = { Palette.Walnut, Late ? Palette.Danger : Palette.Cult, Palette.Warn, Palette.Omen };
            int[] ends = Ends();
            int from = 0;
            for (int i = 0; i < ends.Length; i++)
            {
                var part = Rect.MinMaxRect(X(from), 0, X(ends[i]), r.height);
                from = ends[i];
                if (part.width <= 0) continue;
                Draw2D.Rect(p, part, Palette.Alpha(inks[i], i == 0 ? 0.30f : 0.27f));
                Tint(p, i == 1 && Late ? 4 : i, part, _clear[i], Palette.Alpha(inks[i], i == 0 ? 0.42f : 0.78f));
                if (i > 0) Draw2D.Rect(p, new Rect(part.x - 0.75f, 0, 1.5f, r.height), Palette.Text);
            }
            // January of every year, taller where the sill names it.
            for (int month = 0; month <= Balance.Deadline; month += 12)
            {
                float tall = month % 24 == 0 ? 4.5f : 3;
                Draw2D.Rect(p, new Rect(X(month) - 0.6f, r.height - tall, 1.2f, tall), Palette.Text);
            }
            if (FundBy >= 0 && FundBy < Now) Draw2D.Rect(p, new Rect(X(FundBy) - 1.25f, 0, 2.5f, r.height), Palette.Danger);
        }

        /// <summary>
        /// The printer's tint of a stretch: 0 ruled lines, 1 a slanted hatch, 2 stipple, 3 asterisks, 4 a crossed
        /// hatch. No cut enters <paramref name="clear"/>, where the lettering goes.
        /// </summary>
        static void Tint(Painter2D p, int kind, Rect part, Rect clear, Color ink)
        {
            p.strokeColor = ink;
            p.lineWidth = kind == 0 ? 0.8f : kind == 2 ? 1.7f : 1.1f;
            p.lineCap = LineCap.Butt;
            p.BeginPath();
            float h = part.height;
            if (kind == 0)
                for (float y = 2.5f; y < h; y += 3) RuleBrass.Cut(p, new Vector2(part.x, y), new Vector2(part.xMax, y), clear);
            else if (kind == 1 || kind == 4) RuleBrass.Hatch(p, part, clear, kind == 1 ? 4.5f : 6, kind == 4);
            else
            {
                float across = kind == 2 ? 4.4f : 9, down = kind == 2 ? 3.2f : 6.6f, half = kind == 2 ? 0.85f : 2.6f;
                int row = 0;
                for (float y = kind == 2 ? 2.4f : 3.6f; y < h - 1; y += down, row++)
                    for (float x = part.x + (row % 2 == 0 ? across : across / 2) + 0.5f; x < part.xMax - half; x += across)
                    {
                        var at = new Vector2(x, y);
                        if (clear.Overlaps(Draw2D.Grow(new Rect(at, Vector2.zero), half))) continue;
                        for (int k = 0; k < (kind == 2 ? 1 : 3); k++)
                        {
                            Vector2 ray = Draw2D.FromAngle(k * Mathf.PI / 3) * half;
                            p.MoveTo(at - ray);
                            p.LineTo(at + ray);
                        }
                    }
            }
            p.Stroke();
        }
    }

    /// <summary>
    /// The final rite on the brass of the almanac rule, a notch to the month. The sea rises over the paper from
    /// the left: long swell in The Dreams, broken water in The Breach, and in The Waking the light of the
    /// eye that the rule runs into. The eye opens as the months are kept. Halted, it shuts and is struck
    /// through, and the rest of the phase is crossed out, so the stop reads without colour.
    /// </summary>
    public sealed class RiteRule : VisualElement
    {
        static readonly string[] Phases = { "The Dreams", "The Breach", "The Waking" };

        // How far the medallion's centre stands beyond the strip, and how much of it the game draws on.
        readonly float _reach = Kit.Compact ? 14 : 21, _size = Kit.Compact ? 36 : 52;
        /// <summary>The strip twice: printed on dry paper, and again under water, uncovered as far as the runner.</summary>
        readonly VisualElement _dry, _flood, _wet, _runner, _eye;
        readonly Label[] _dryNames = new Label[3], _wetNames = new Label[3];
        readonly Rect[] _clear = new Rect[3];
        readonly List<Label> _months = new List<Label>();
        int _done, _needed = 12, _left = 12;
        bool _halted;

        public RiteRule()
        {
            name = "rite-rule";
            pickingMode = PickingMode.Position;
            RuleBrass.Strip(this);
            style.marginRight = _reach + (Kit.Compact ? 15 : 22);
            _dry = Print(this, PrintDry);
            for (int i = 0; i < 3; i++) _dryNames[i] = RuleBrass.Lettering(this, Palette.Text);
            _flood = new VisualElement { pickingMode = PickingMode.Ignore };
            _flood.style.position = Position.Absolute;
            _flood.style.left = _flood.style.top = _flood.style.bottom = 0;
            _flood.style.overflow = Overflow.Hidden;
            _flood.AddToClassList("aw-rite-flood");
            Add(_flood);
            _wet = Print(_flood, PrintWet);
            for (int i = 0; i < 3; i++) _wetNames[i] = RuleBrass.Lettering(_flood, Palette.Lamp);
            RuleBrass.Channel(this);
            _runner = RuleBrass.Runner(this);
            _runner.AddToClassList("aw-rite-runner");
            _eye = new VisualElement { pickingMode = PickingMode.Ignore };
            _eye.style.position = Position.Absolute;
            _eye.style.width = _eye.style.height = _size;
            _eye.style.right = -_reach - _size / 2;
            _eye.style.top = ((Kit.Compact ? 18 : 20) + RuleBrass.Sill - RuleBrass.Lip - _size) / 2;
            _eye.style.backgroundImage = Kit.Art("boss");
            _eye.generateVisualContent += PrintEye;
            Add(_eye);
            RegisterCallback<GeometryChangedEvent>(_ => Refresh());
        }

        static VisualElement Print(VisualElement parent, System.Action<MeshGenerationContext> print)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.top = layer.style.bottom = 0;
            layer.generateVisualContent += print;
            parent.Add(layer);
            return layer;
        }

        /// <summary>
        /// Months kept and months the rite needs, the months left before the alignment closes, and whether the
        /// chant has stopped.
        /// </summary>
        public void Set(int done, int needed, int monthsLeft, bool halted)
        {
            needed = Mathf.Max(1, needed);
            done = Mathf.Clamp(done, 0, needed);
            if (done == _done && needed == _needed && monthsLeft == _left && halted == _halted) return;
            (_done, _needed, _left, _halted) = (done, needed, monthsLeft, halted);
            Refresh();
        }

        // Stories.Phase: a phase lasts while three times the months kept stay under its share.
        int End(int phase) => Mathf.CeilToInt((phase + 1) * _needed / 3f);
        int Phase => _done < End(0) ? 0 : _done < End(1) ? 1 : 2;
        float X(int month) => contentRect.width * Mathf.Clamp01(month / (float)_needed);

        void Refresh()
        {
            if (!(contentRect.width > 0)) return;
            // As a share of the strip, so that only a kept month moves them and never a change of window.
            _flood.style.width = _runner.style.left = Length.Percent(100f * _done / _needed);
            _dry.style.width = _wet.style.width = contentRect.width;
            for (int i = 0; i < 3; i++)
            {
                float x = X(i == 0 ? 0 : End(i - 1)), width = X(End(i)) - x;
                string phase = Phases[i].ToUpperInvariant(), shown = "";
                string[] wording = _halted && i == Phase
                    ? new[] { phase + " · HALTED", "HALTED" }
                    : new[] { phase, phase.Substring(4) };
                float wide = 0;
                foreach (string candidate in wording)
                {
                    wide = RuleBrass.Width(_dryNames[i], candidate);
                    if (wide + 10 > width) continue;
                    shown = candidate;
                    break;
                }
                foreach (Label label in new[] { _dryNames[i], _wetNames[i] })
                {
                    label.text = shown;
                    label.style.left = x;
                    label.style.width = width;
                }
                _clear[i] = shown == "" ? default : new Rect(x + (width - wide) / 2 - 7, 1.5f, wide + 14, contentRect.height - 3);
            }
            if (!Kit.Compact)
                while (_months.Count < _needed)
                {
                    Label month = RuleBrass.Engrave(this, "");
                    // Under the runner and the medallion.
                    month.PlaceBehind(_runner);
                    _months.Add(month);
                }
            for (int i = 0; i < _months.Count; i++)
            {
                Kit.SetVisible(_months[i], i < _needed);
                _months[i].text = i == 0 ? "MONTH 1" : (i + 1).ToString();
                _months[i].style.left = X(i);
                _months[i].style.width = X(i + 1) - X(i);
            }
            _dry.MarkDirtyRepaint();
            _wet.MarkDirtyRepaint();
            _eye.MarkDirtyRepaint();
        }

        void PrintDry(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            float h = contentRect.height;
            Color[] inks = { Palette.Omen, Palette.Warn, Palette.Cult };
            for (int i = 0; i < 3; i++)
            {
                var part = Rect.MinMaxRect(X(i == 0 ? 0 : End(i - 1)), 0, X(End(i)), h);
                Draw2D.Rect(p, part, Palette.Alpha(inks[i], 0.2f));
                bool stopped = _halted && i == Phase;
                if (!stopped) Water(p, i, part, _clear[i], Palette.Alpha(inks[i], 0.62f));
            }
            if (_halted) Strike(p, X(_done), X(End(Phase)), _clear[Phase]);
            // The stars close before the last months could be kept.
            int close = _done + Mathf.Max(0, _left);
            if (close < _needed)
            {
                Strike(p, X(close), X(_needed), _clear[2]);
                Draw2D.Rect(p, new Rect(X(close) - 1.5f, 0, 3, h), Palette.Danger);
            }
            Notches(p, Palette.Text);
        }

        void PrintWet(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            float h = contentRect.height;
            Color deep = Color.Lerp(Palette.Cult, Palette.Desk, 0.35f);
            Draw2D.Rect(p, new Rect(0, 0, contentRect.width, h), deep);
            // Lit from above, like the water it stands for.
            Draw2D.Rect(p, new Rect(0, h * 0.55f, contentRect.width, h * 0.45f), Palette.Alpha(Palette.Desk, 0.28f));
            for (int i = 0; i < 3; i++)
                Water(p, i, Rect.MinMaxRect(X(i == 0 ? 0 : End(i - 1)), 0, X(End(i)), h), _clear[i], Palette.Alpha(Palette.CultBright, 0.6f));
            Notches(p, Palette.Lamp);
        }

        /// <summary>What a phase looks like: 0 a long swell, 1 broken crests, 2 rays drawn in towards the eye.</summary>
        void Water(Painter2D p, int phase, Rect part, Rect clear, Color ink)
        {
            p.strokeColor = ink;
            p.lineWidth = 1f;
            p.lineCap = LineCap.Butt;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            float h = part.height;
            if (phase == 0)
                for (int row = 0; row < 5; row++)
                {
                    Vector2 At(float x) => new Vector2(x, h * (0.1f + row * 0.2f) + 1.15f * Mathf.Sin(x * 0.21f + row * 1.3f));
                    for (float x = part.x; x < part.xMax - 0.5f; x += 4) RuleBrass.Cut(p, At(x), At(Mathf.Min(part.xMax, x + 4)), clear);
                }
            else if (phase == 1)
                for (int row = 0; row < 3; row++)
                    for (float x = part.x + 3 + row * 5; x < part.xMax - 13; x += 15)
                    {
                        float foot = h * (0.32f + row * 0.31f);
                        var crest = new Vector2(x + 8.5f, foot - 4.4f);
                        if (clear.Overlaps(Rect.MinMaxRect(x, foot - 4.4f, x + 12, foot))) continue;
                        p.MoveTo(new Vector2(x, foot));
                        p.LineTo(crest);
                        p.LineTo(new Vector2(x + 6.8f, foot - 1.2f));
                        p.LineTo(new Vector2(x + 12, foot));
                    }
            else
            {
                var eye = new Vector2(contentRect.width + _reach, h / 2);
                for (int ray = -5; ray <= 5; ray++)
                {
                    // Steeper than the strip is tall, so each ray enters over an edge and all meet in the pupil.
                    var far = new Vector2(part.x - 30, h / 2 + ray * h * 0.42f);
                    Vector2 d = eye - far;
                    float from = Mathf.Max((part.x - far.x) / d.x, 0), to = (part.xMax - far.x) / d.x;
                    if (ray != 0) from = Mathf.Max(from, 1 - h / 2 / Mathf.Abs(d.y));
                    if (from < to) RuleBrass.Cut(p, far + d * from, far + d * to, clear);
                }
            }
            p.Stroke();
        }

        void Strike(Painter2D p, float from, float to, Rect clear)
        {
            if (to - from < 1) return;
            var part = Rect.MinMaxRect(from, 0, to, contentRect.height);
            Draw2D.Rect(p, part, Palette.Alpha(Palette.Danger, 0.16f));
            p.strokeColor = Palette.Alpha(Palette.Danger, 0.85f);
            p.lineWidth = 1.2f;
            p.lineCap = LineCap.Butt;
            p.BeginPath();
            RuleBrass.Hatch(p, part, clear, 7, true);
            p.Stroke();
        }

        /// <summary>A notch for every month, cut from both edges; a phase begins on a double line.</summary>
        void Notches(Painter2D p, Color ink)
        {
            float h = contentRect.height;
            for (int month = 1; month < _needed; month++)
            {
                float x = X(month);
                if (month == End(0) || month == End(1))
                {
                    Draw2D.Rect(p, new Rect(x - 2.2f, 0, 1.4f, h), ink);
                    Draw2D.Rect(p, new Rect(x + 0.8f, 0, 1.4f, h), ink);
                    continue;
                }
                // Under a name the notch is only a nick, so that it does not run into the letters.
                bool named = System.Array.Exists(_clear, c => x > c.xMin && x < c.xMax);
                float tall = named ? 1.6f : h * 0.24f;
                foreach (bool upper in new[] { true, false })
                    Draw2D.Polygon(p, new[]
                    {
                        new Vector2(x - 2, upper ? 0 : h), new Vector2(x + 2, upper ? 0 : h),
                        new Vector2(x + 0.5f, upper ? tall : h - tall), new Vector2(x - 0.5f, upper ? tall : h - tall),
                    }, ink);
            }
        }

        /// <summary>The eye of R'lyeh as the chart draws it, in the medallion at the end of the rule.</summary>
        void PrintEye(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Vector2 at = _eye.contentRect.center - new Vector2(0.5f, 1) * _size / 52;
            float r = _size * 0.27f;
            float open = _halted ? 0.05f : 0.16f + 0.5f * _done / _needed;
            Color ink = _halted ? Palette.DangerBright : Palette.Brass;
            Vector2[] Lid(float width, float height)
            {
                var lid = new Vector2[34];
                for (int i = 0; i <= 16; i++)
                {
                    float x = i / 8f - 1, y = (1 - x * x) * height;
                    lid[i] = at + r * new Vector2(x * width, -y);
                    lid[33 - i] = at + r * new Vector2(x * width, y);
                }
                return lid;
            }
            for (int k = 0; k < 24; k++)
            {
                // Lashes of light: the lid sets how long they are.
                Vector2 ray = Draw2D.FromAngle(k * Mathf.PI / 12);
                float inner = Mathf.Lerp(0.9f, open + 0.16f, Mathf.Abs(ray.y));
                if (inner < 0.84f) Draw2D.Line(p, at + ray * r * inner, at + ray * r * 0.94f, Palette.Alpha(ink, k % 3 == 0 ? 0.85f : 0.5f), 0.9f);
            }
            Vector2[] eye = Lid(0.9f, open);
            Draw2D.Polygon(p, eye, ink);
            if (!_halted)
            {
                Draw2D.Circle(p, at, r * open * 0.92f, Palette.Desk);
                float slit = r * open * 0.74f;
                Draw2D.Polygon(p, new[]
                {
                    at + Vector2.down * slit, at + Vector2.right * r * 0.09f, at + Vector2.up * slit, at + Vector2.left * r * 0.09f,
                }, ink);
                return;
            }
            // Struck through, as a stalled altar is.
            float arm = r * 0.8f;
            Draw2D.Line(p, at + new Vector2(-arm, arm), at + new Vector2(arm, -arm), Palette.Desk, 4.5f);
            Draw2D.Line(p, at + new Vector2(-arm, arm), at + new Vector2(arm, -arm), Palette.DangerBright, 2.4f);
        }
    }
}
