using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI.Map
{
    /// <summary>
    /// Copperplate engraving ornaments for the 1908 Admiralty chart: graduated four-sided neatline,
    /// 16-point compass rose, period title cartouche with scale bar, and the signature eye rose.
    /// </summary>
    internal static class ChartEngraving
    {
        /// <summary>Discrete sea labels placed in open ocean when unobstructed.</summary>
        public static readonly (string name, Vector2 lonLat)[] SeaNames =
        {
            ("NORTH ATLANTIC", new Vector2(-40f, 31f)),
            ("SOUTH\nATLANTIC", new Vector2(-14f, -23f)),
            ("INDIAN OCEAN", new Vector2(76f, -22f)),
            ("NORTH PACIFIC", new Vector2(-156f, 28f)),
            ("SOUTH PACIFIC", new Vector2(-118f, -12f)),
        };

        /// <summary>Graduated double neatline on all four edges with mitered corner blocks.</summary>
        public static void DrawNeatline(Painter2D p, Rect r)
        {
            if (r.width < 80 || r.height < 80) return;
            const float margin = 4f;
            const float band = 5f;
            Rect outer = Draw2D.Grow(r, -margin);
            Rect inner = Draw2D.Grow(r, -(margin + band));
            Color edge = Palette.Alpha(Palette.LampDim, 0.72f);
            Color fine = Palette.Alpha(Palette.LampDim, 0.45f);
            Color fill = Palette.Alpha(Palette.LampDim, 0.52f);
            Color backing = Palette.Alpha(Palette.Desk, 0.75f);

            // Dark backing strip along the border band so waterlines and land edges terminate cleanly.
            Draw2D.Rect(p, new Rect(r.x, r.y, r.width, margin + band), backing);
            Draw2D.Rect(p, new Rect(r.x, r.yMax - (margin + band), r.width, margin + band), backing);
            Draw2D.Rect(p, new Rect(r.x, r.y, margin + band, r.height), backing);
            Draw2D.Rect(p, new Rect(r.xMax - (margin + band), r.y, margin + band, r.height), backing);

            // Alternating degree bars along top, bottom, left and right neatlines.
            float step = 36f;
            for (float x = inner.xMin; x < inner.xMax; x += step * 2f)
            {
                float w = Mathf.Min(step, inner.xMax - x);
                if (w < 2f) break;
                Draw2D.Rect(p, new Rect(x, outer.yMin + 1f, w, band - 2f), fill);
                Draw2D.Rect(p, new Rect(x, inner.yMax + 1f, w, band - 2f), fill);
            }
            for (float y = inner.yMin; y < inner.yMax; y += step * 2f)
            {
                float h = Mathf.Min(step, inner.yMax - y);
                if (h < 2f) break;
                Draw2D.Rect(p, new Rect(outer.xMin + 1f, y, band - 2f, h), fill);
                Draw2D.Rect(p, new Rect(inner.xMax + 1f, y, band - 2f, h), fill);
            }

            // Outer heavy rule + inner crisp hairline.
            Draw2D.StrokeRect(p, outer, edge, 1.4f);
            Draw2D.StrokeRect(p, inner, fine, 0.85f);

            // Mitered corner blocks with small brass diamond.
            Color brass = Palette.Alpha(Palette.Brass, 0.82f);
            Vector2[] corners =
            {
                new Vector2(outer.xMin, outer.yMin),
                new Vector2(inner.xMax, outer.yMin),
                new Vector2(outer.xMin, inner.yMax),
                new Vector2(inner.xMax, inner.yMax),
            };
            foreach (Vector2 c in corners)
            {
                var box = new Rect(c.x, c.y, band, band);
                Draw2D.Rect(p, box, Palette.Desk);
                Draw2D.StrokeRect(p, box, edge, 1f);
                Vector2 m = box.center;
                Draw2D.Polygon(p, new[]
                {
                    m + new Vector2(0, -2.1f), m + new Vector2(2.1f, 0),
                    m + new Vector2(0, 2.1f), m + new Vector2(-2.1f, 0),
                }, brass);
            }
        }

        /// <summary>16-point 1908 Admiralty compass rose with graduated degree ring and fleur-de-lis north pointer.</summary>
        public static void DrawCompass(Painter2D p, Vector2 at, float radius)
        {
            Color ink = Palette.Alpha(Palette.Brass, 0.68f);
            Color faint = Palette.Alpha(Palette.Brass, 0.28f);
            Color dark = Palette.Alpha(Palette.Desk, 0.55f);

            // Subtle dark backing inside the inner ring so graticule lines do not clutter the star.
            Draw2D.Circle(p, at, radius * 0.72f, dark);

            // Concentric graduated degree rings.
            Draw2D.Ring(p, at, radius * 0.80f, ink, 1.1f);
            Draw2D.Ring(p, at, radius * 0.72f, faint, 0.75f);
            Draw2D.Ring(p, at, radius * 0.30f, faint, 0.65f);

            // 36 degree ticks around the outer collar.
            for (int i = 0; i < 36; i++)
            {
                float a = i * Mathf.PI * 2f / 36f;
                Vector2 dir = Draw2D.FromAngle(a);
                bool major = i % 3 == 0;
                Draw2D.Line(p, at + dir * (radius * 0.72f), at + dir * (radius * (major ? 0.82f : 0.77f)), major ? ink : faint, major ? 0.9f : 0.55f);
            }

            // Secondary 8 intermediate-minor points (half-winds).
            for (int k = 0; k < 8; k++)
            {
                float angle = -Mathf.PI / 2f + (k + 0.5f) * Mathf.PI / 4f;
                Vector2 tip = at + Draw2D.FromAngle(angle) * (radius * 0.44f);
                Vector2 left = at + Draw2D.FromAngle(angle - Mathf.PI / 2f) * (radius * 0.055f);
                Vector2 right = at + Draw2D.FromAngle(angle + Mathf.PI / 2f) * (radius * 0.055f);
                Draw2D.Polygon(p, new[] { tip, left, at }, Palette.Alpha(ink, 0.55f));
                Draw2D.Polygon(p, new[] { tip, at, right }, Palette.Alpha(ink, 0.18f));
            }

            // Principal 8 cardinal and intercardinal points, split dark/lit like an engraved rose.
            for (int k = 0; k < 8; k++)
            {
                float angle = -Mathf.PI / 2f + k * Mathf.PI / 4f;
                bool cardinal = k % 2 == 0;
                float length = cardinal ? radius : radius * 0.62f;
                float halfW = radius * (cardinal ? 0.11f : 0.075f);
                Vector2 tip = at + Draw2D.FromAngle(angle) * length;
                Vector2 left = at + Draw2D.FromAngle(angle - Mathf.PI / 2f) * halfW;
                Vector2 right = at + Draw2D.FromAngle(angle + Mathf.PI / 2f) * halfW;
                Draw2D.Polygon(p, new[] { tip, left, at }, ink);
                Draw2D.Polygon(p, new[] { tip, at, right }, Palette.Alpha(ink, 0.22f));
                Draw2D.Polyline(p, new[] { tip, left, at, right }, Palette.Alpha(Palette.Lamp, 0.32f), 0.65f, true);
            }

            // Engraved fleur-de-lis spearhead at North.
            Vector2 nBase = at + Vector2.down * (radius * 0.94f);
            Draw2D.Polygon(p, new[]
            {
                nBase + new Vector2(0, -radius * 0.26f),
                nBase + new Vector2(radius * 0.08f, -radius * 0.05f),
                nBase + new Vector2(0, 0),
                nBase + new Vector2(-radius * 0.08f, -radius * 0.05f),
            }, Palette.Alpha(Palette.Brass, 0.85f));
            Draw2D.Line(p, nBase + new Vector2(-radius * 0.14f, -radius * 0.07f),
                nBase + new Vector2(radius * 0.14f, -radius * 0.07f), Palette.Alpha(Palette.Brass, 0.75f), 1.1f);

            // Centre boss.
            Draw2D.Circle(p, at, radius * 0.09f, Palette.Desk);
            Draw2D.Ring(p, at, radius * 0.09f, ink, 1f);
        }

        /// <summary>Period Admiralty cartouche frame with corner volutes and engraved nautical scale bar.</summary>
        public static void DrawCartouche(Painter2D p, Rect box)
        {
            Color bg = Palette.Alpha(Palette.Desk, 0.66f);
            Color outer = Palette.Alpha(Palette.Brass, 0.62f);
            Color inner = Palette.Alpha(Palette.LampDim, 0.36f);
            Color accent = Palette.Alpha(Palette.Brass, 0.80f);

            // Chamfered/octagonal period cartouche plate.
            const float c = 7f;
            var poly = new[]
            {
                new Vector2(box.xMin + c, box.yMin),
                new Vector2(box.xMax - c, box.yMin),
                new Vector2(box.xMax, box.yMin + c),
                new Vector2(box.xMax, box.yMax - c),
                new Vector2(box.xMax - c, box.yMax),
                new Vector2(box.xMin + c, box.yMax),
                new Vector2(box.xMin, box.yMax - c),
                new Vector2(box.xMin, box.yMin + c),
            };
            Draw2D.Polygon(p, poly, bg);
            Draw2D.Polyline(p, poly, outer, 1.25f, true);

            // Inner ornamental fillet.
            Rect inset = Draw2D.Grow(box, -3.5f);
            const float ci = 5f;
            var innerPoly = new[]
            {
                new Vector2(inset.xMin + ci, inset.yMin),
                new Vector2(inset.xMax - ci, inset.yMin),
                new Vector2(inset.xMax, inset.yMin + ci),
                new Vector2(inset.xMax, inset.yMax - ci),
                new Vector2(inset.xMax - ci, inset.yMax),
                new Vector2(inset.xMin + ci, inset.yMax),
                new Vector2(inset.xMin, inset.yMax - ci),
                new Vector2(inset.xMin, inset.yMin + ci),
            };
            Draw2D.Polyline(p, innerPoly, inner, 0.75f, true);

            // Top & bottom midpoint diamond flourishes.
            foreach (Vector2 m in new[] { new Vector2(box.center.x, box.yMin), new Vector2(box.center.x, box.yMax) })
            {
                Draw2D.Polygon(p, new[]
                {
                    m + new Vector2(0, -3f), m + new Vector2(4.5f, 0),
                    m + new Vector2(0, 3f), m + new Vector2(-4.5f, 0),
                }, accent);
            }

            // Engraved alternating nautical scale bar along the lower interior edge.
            float barW = Mathf.Min(box.width - 28f, 108f);
            float barX = box.center.x - barW * 0.5f;
            float barY = box.yMax - 12f;
            const int segs = 6;
            float segW = barW / segs;
            Draw2D.Line(p, new Vector2(barX, barY), new Vector2(barX + barW, barY), outer, 0.8f);
            Draw2D.Line(p, new Vector2(barX, barY + 3f), new Vector2(barX + barW, barY + 3f), outer, 0.8f);
            for (int i = 0; i < segs; i++)
            {
                float sx = barX + i * segW;
                if (i % 2 == 0) Draw2D.Rect(p, new Rect(sx, barY, segW, 3f), outer);
                Draw2D.Line(p, new Vector2(sx, barY - 2f), new Vector2(sx, barY + 3.5f), outer, 0.75f);
            }
            Draw2D.Line(p, new Vector2(barX + barW, barY - 2f), new Vector2(barX + barW, barY + 3.5f), outer, 0.75f);
        }

        /// <summary>
        /// The signature R'lyeh eye rose. <paramref name="tide"/>, 0 to 3, opens the lid.
        /// </summary>
        public static void DrawRose(Painter2D p, Vector2 at, float radius, Color ink, float tide)
        {
            // Deep abyssal shadow collar behind the engraving so ticks cut cleanly over currents.
            Draw2D.Circle(p, at, radius * 0.84f, Palette.DeskRaised);
            Draw2D.Ring(p, at, radius * 0.84f, Palette.Alpha(Palette.Desk, 0.85f), 2.2f);

            // Concentric graduated compass collars.
            Draw2D.Ring(p, at, radius * 0.64f, Palette.Alpha(ink, 0.85f), 0.9f);
            Draw2D.Ring(p, at, radius * 0.725f, Palette.Alpha(ink, 0.65f), 0.75f);
            Draw2D.Ring(p, at, radius * 0.808f, ink, 1.85f);

            // 64 copperplate radiating graduation ticks; cardinal rays receive engraved lance wedges.
            for (int i = 0; i < 64; i++)
            {
                // No two cuts weigh the same: the hand bears down a little more or less on each.
                float hand = Mathf.Repeat(i * 0.618f + 0.31f * (i % 5), 1f) - 0.5f;
                float ang = i * Mathf.PI / 32f;
                Vector2 axis = Draw2D.FromAngle(ang);
                if (i % 8 == 0)
                {
                    // Engraved lance tip on each of the 8 main compass bearings.
                    Vector2 perp = new Vector2(-axis.y, axis.x) * (radius * 0.036f * (1f + 0.5f * hand));
                    Vector2 inner = at + axis * (radius * 0.68f);
                    Vector2 mid = at + axis * (radius * 0.84f);
                    Vector2 tip = at + axis * (radius * (1.04f + 0.03f * hand));
                    Draw2D.Polygon(p, new[] { inner, mid + perp, tip, mid - perp }, ink);
                }
                else
                {
                    float length = (i % 4 == 0 ? 0.92f : 0.785f) + 0.018f * hand;
                    Draw2D.Line(p, at + axis * (radius * 0.70f), at + axis * (radius * length),
                        Palette.Alpha(ink, i % 4 == 0 ? 0.92f : 0.68f), (i % 4 == 0 ? 1.25f : 0.85f) * (1f + 0.8f * hand));
                }
            }

            // Engraved inner socket cross-hatching framing the eyelids.
            float opening = 0.025f + tide * 0.085f;
            var lid = new Vector2[42];
            for (int i = 0; i <= 20; i++)
            {
                float x = i / 10f - 1f;
                float h = 1f - x * x;
                lid[i] = at + radius * new Vector2(0.59f * x, -h * opening);
                lid[41 - i] = at + radius * new Vector2(0.59f * x, h * opening);
                if (i > 0 && i < 20)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float innerY = Mathf.Max(h * opening + 0.06f, h * 0.34f);
                        float outerY = Mathf.Sqrt(h) * 0.57f;
                        if (outerY > innerY)
                            Draw2D.Line(p, at + radius * new Vector2(0.58f * x, side * innerY),
                                at + radius * new Vector2(0.61f * x, side * outerY), Palette.Alpha(ink, 0.58f), 0.85f);
                    }
                }
            }

            // Outer eyelid crease lines for engraved depth.
            if (tide >= 1)
            {
                var upperCrease = new Vector2[15];
                var lowerCrease = new Vector2[15];
                for (int i = 0; i < 15; i++)
                {
                    float x = i / 7f - 1f;
                    float h = 1f - x * x;
                    float cOff = opening + 0.08f;
                    upperCrease[i] = at + radius * new Vector2(0.54f * x, -h * cOff);
                    lowerCrease[i] = at + radius * new Vector2(0.54f * x, h * cOff);
                }
                Color crease = Palette.Alpha(ink, 0.45f);
                Draw2D.Polyline(p, upperCrease, crease, 0.85f);
                Draw2D.Polyline(p, lowerCrease, crease, 0.85f);
            }

            // Glowing sclera fill + crisp engraved rim.
            Draw2D.Polygon(p, lid, ink);
            Draw2D.Polyline(p, lid, Palette.Alpha(Palette.Desk, 0.85f), 1.1f, true);

            // Layered dark iris + fine engraved iris sheen ring.
            float irisR = radius * opening * 0.94f;
            Draw2D.Circle(p, at, irisR, Palette.DeskRaised);
            if (irisR > 4f)
                Draw2D.Ring(p, at, irisR * 0.78f, Palette.Alpha(ink, 0.45f), 0.8f);

            // Tapered vertical slit pupil (cat-like diamond slit instead of a blunt rectangle).
            float slitH = radius * opening * 0.76f;
            float slitW = Mathf.Max(0.8f, radius * 0.042f);
            Draw2D.Polygon(p, new[]
            {
                at + new Vector2(0, -slitH),
                at + new Vector2(slitW, 0),
                at + new Vector2(0, slitH),
                at + new Vector2(-slitW, 0),
            }, ink);
        }
    }
}
