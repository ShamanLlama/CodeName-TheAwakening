using System.Collections.Generic;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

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
                float step = contentRect.width / 10;
                for (int i = 0; i < 10; i++)
                {
                    Rect cell = new Rect(i * step, 0, step - 2, contentRect.height);
                    Draw2D.Rect(context.painter2D, cell, Palette.OceanLine);
                    cell.width *= Mathf.Clamp01((float)_value / 10 - i);
                    if (cell.width > 0) Draw2D.Rect(context.painter2D, cell, Palette.DangerBright);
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
                    Draw2D.Polygon(p, seal, color);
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

    /// <summary>
    /// The ritual timetable as one ruled strip from January 1908 to the close of the alignment: ink for
    /// the months gone, verdigris for the months left to fund the missing sites, amber while sites
    /// prepare, violet for the alignment itself. A brass stroke marks today.
    /// </summary>
    public sealed class RiteTimeline : VisualElement
    {
        public int Now, FundBy = -1;
        public bool Late;

        public RiteTimeline()
        {
            pickingMode = PickingMode.Position;
            style.height = 12;
            style.flexShrink = 0;
            style.marginTop = 2;
            style.marginBottom = 2;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Rect r = contentRect;
            if (r.width <= 0) return;
            float total = Balance.Deadline;
            float X(int month) => r.x + r.width * Mathf.Clamp01(month / total);
            var track = new Rect(r.x, r.y + 2, r.width, r.height - 4);
            Draw2D.Rect(p, track, Palette.Alpha(Palette.Lamp, 0.10f));
            void Span(int from, int to, Color color)
            {
                if (to <= from) return;
                Draw2D.Rect(p, new Rect(X(from), track.y, X(to) - X(from), track.height), color);
            }
            Span(0, Now, Palette.Alpha(Palette.Lamp, 0.38f));
            int prepFrom = Now;
            if (FundBy >= Now)
            {
                Span(Now, FundBy, Late ? Palette.DangerBright : Palette.CultBright);
                prepFrom = FundBy;
            }
            Span(Mathf.Max(prepFrom, Now), Balance.PreparationMonths, Palette.Alpha(Palette.WarnBright, 0.55f));
            Span(Mathf.Max(Balance.PreparationMonths, Now), Balance.Deadline, Palette.Alpha(Palette.OmenBright, 0.75f));
            if (FundBy >= 0 && FundBy < Now)
                Draw2D.Line(p, new Vector2(X(FundBy), r.y), new Vector2(X(FundBy), r.yMax), Palette.DangerBright, 2f);
            Draw2D.Line(p, new Vector2(X(Now), r.y), new Vector2(X(Now), r.yMax), Palette.Lamp, 2.5f);
        }
    }
}
