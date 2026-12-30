using System;
using System.Collections.Generic;
using Awakening.Core.Rules;
using UnityEngine;

namespace Awakening.UI.Map
{
    /// <summary>
    /// Precomputed world-space vector engraving geometry for the 8 playable regions:
    /// chained coastlines (land-meets-sea), inter-regional frontiers (land-meets-land),
    /// clipped diagonal cult hatching (single / for clandestine, cross \ for open worship),
    /// and trembling Madness flecks. Computed once per session.
    /// </summary>
    internal static class ChartGeometry
    {
        public sealed class RegionData
        {
            public List<Vector2[]> OutlineChains = new List<Vector2[]>();
            public List<Vector2[]> CoastChains = new List<Vector2[]>();
            public List<Vector2[]> FrontierChains = new List<Vector2[]>();
            /// <summary>Pairs (a, b) of clipped +45° hatch segments in world units.</summary>
            public List<Vector2> HatchSlash = new List<Vector2>();
            /// <summary>Pairs (a, b) of clipped -45° hatch segments in world units (added for open worship).</summary>
            public List<Vector2> HatchBackslash = new List<Vector2>();
            /// <summary>Deterministic short tremor strokes scattered over the region for Madness.</summary>
            public List<Vector2> MadnessStrokes = new List<Vector2>();
        }

        const float HatchSpacing = 5.6f;
        const float InvSqrt2 = 0.70710678f;

        static Dictionary<string, RegionData> _cache;

        public static Dictionary<string, RegionData> Regions(Dictionary<string, List<Vector2>> dots = null)
        {
            if (_cache != null) return _cache;
            _cache = new Dictionary<string, RegionData>(GameData.RegionIds.Length);

            // First pass: count every directed/undirected segment globally across all regions
            // to distinguish true coastlines (count == 1 globally) from inter-regional frontiers
            // (count == 2 globally across two distinct regions).
            var globalCount = new Dictionary<(long, long, long, long), int>(8192);
            var perRegion = new Dictionary<string, Dictionary<(long, long, long, long), (Vector2 a, Vector2 b, int count)>>(8);

            foreach (string id in GameData.RegionIds)
            {
                var local = new Dictionary<(long, long, long, long), (Vector2 a, Vector2 b, int count)>(1024);
                foreach (var country in Geo.Regions()[id])
                {
                    foreach (var ring in country.Rings)
                    {
                        for (int i = 0; i < ring.Length; i++)
                        {
                            Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                            var key = EdgeKey(a, b);
                            if (key.Item1 == key.Item3 && key.Item2 == key.Item4) continue;
                            if (local.TryGetValue(key, out var cur))
                                local[key] = (cur.Item1, cur.Item2, cur.Item3 + 1);
                            else
                                local[key] = (a, b, 1);
                        }
                    }
                }
                perRegion[id] = local;
                foreach (var pair in local)
                {
                    if (pair.Value.count == 1)
                        globalCount[pair.Key] = globalCount.TryGetValue(pair.Key, out int g) ? g + 1 : 1;
                }
            }

            var claimed = new HashSet<(long, long, long, long)>();
            foreach (string id in GameData.RegionIds)
            {
                var data = new RegionData();
                var allSegs = new List<(Vector2 a, Vector2 b)>();
                var coastSegs = new List<(Vector2 a, Vector2 b)>();
                var frontierSegs = new List<(Vector2 a, Vector2 b)>();

                foreach (var pair in perRegion[id])
                {
                    if (pair.Value.count != 1) continue;
                    var seg = (pair.Value.a, pair.Value.b);
                    allSegs.Add(seg);
                    if (globalCount.TryGetValue(pair.Key, out int g) && g >= 2)
                    {
                        // The first of the two regions keeps the line: drawn twice, its dashes fill each other in.
                        if (claimed.Add(pair.Key)) frontierSegs.Add(seg);
                    }
                    else
                        coastSegs.Add(seg);
                }

                data.OutlineChains = ChainSegments(allSegs);
                data.CoastChains = ChainSegments(coastSegs);
                data.FrontierChains = ChainSegments(frontierSegs);
                BuildHatch(id, +1f, data.HatchSlash);
                BuildHatch(id, -1f, data.HatchBackslash);
                List<Vector2> sampleDots = dots != null && dots.TryGetValue(id, out var d) ? d : null;
                BuildMadnessStrokes(id, sampleDots, data.MadnessStrokes);
                _cache[id] = data;
            }
            return _cache;
        }

        static (long, long, long, long) EdgeKey(Vector2 a, Vector2 b)
        {
            long ax = Mathf.RoundToInt(a.x * 50f), ay = Mathf.RoundToInt(a.y * 50f);
            long bx = Mathf.RoundToInt(b.x * 50f), by = Mathf.RoundToInt(b.y * 50f);
            return ax < bx || (ax == bx && ay < by) ? (ax, ay, bx, by) : (bx, by, ax, ay);
        }

        static (long, long) PointKey(Vector2 p) => (Mathf.RoundToInt(p.x * 50f), Mathf.RoundToInt(p.y * 50f));

        /// <summary>Stitches unordered boundary segments into continuous polylines for clean Round joins.</summary>
        static List<Vector2[]> ChainSegments(List<(Vector2 a, Vector2 b)> segs)
        {
            var chains = new List<Vector2[]>();
            if (segs.Count == 0) return chains;

            var adj = new Dictionary<(long, long), List<int>>(segs.Count);
            for (int i = 0; i < segs.Count; i++)
            {
                var ka = PointKey(segs[i].a);
                var kb = PointKey(segs[i].b);
                if (!adj.TryGetValue(ka, out var la)) { la = new List<int>(2); adj[ka] = la; }
                la.Add(i);
                if (!adj.TryGetValue(kb, out var lb)) { lb = new List<int>(2); adj[kb] = lb; }
                lb.Add(i);
            }

            var used = new bool[segs.Count];
            var pts = new List<Vector2>(64);

            for (int start = 0; start < segs.Count; start++)
            {
                if (used[start]) continue;
                used[start] = true;
                pts.Clear();
                pts.Add(segs[start].a);
                pts.Add(segs[start].b);

                // Grow forward from tail.
                while (true)
                {
                    var key = PointKey(pts[pts.Count - 1]);
                    if (!TryNext(adj, key, used, segs, out Vector2 next)) break;
                    pts.Add(next);
                }

                // Grow backward from head unless already a closed loop.
                if (PointKey(pts[0]) != PointKey(pts[pts.Count - 1]))
                {
                    var head = new List<Vector2>(16);
                    var cur = pts[0];
                    while (true)
                    {
                        var key = PointKey(cur);
                        if (!TryNext(adj, key, used, segs, out Vector2 prev)) break;
                        head.Add(prev);
                        cur = prev;
                    }
                    if (head.Count > 0)
                    {
                        head.Reverse();
                        head.AddRange(pts);
                        chains.Add(head.ToArray());
                        continue;
                    }
                }
                chains.Add(pts.ToArray());
            }
            return chains;
        }

        static bool TryNext(Dictionary<(long, long), List<int>> adj, (long, long) key, bool[] used,
            List<(Vector2 a, Vector2 b)> segs, out Vector2 other)
        {
            other = default;
            if (!adj.TryGetValue(key, out var list)) return false;
            for (int i = 0; i < list.Count; i++)
            {
                int idx = list[i];
                if (used[idx]) continue;
                used[idx] = true;
                var s = segs[idx];
                other = PointKey(s.a) == key ? s.b : s.a;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Clips parallel engraving lines at +/-45 degrees against every polygon ring of the region.
        /// Using exact polygon scanline intersections produces razor-sharp vector hatching at any zoom.
        /// </summary>
        static void BuildHatch(string regionId, float sign, List<Vector2> output)
        {
            var countries = Geo.Regions()[regionId];
            var crossings = new List<float>(32);

            // Collect all rings in rotated (u, v) coordinates and find global u range.
            var rotatedRings = new List<(Vector2[] pts, float minU, float maxU)>(64);
            float worldMinU = float.MaxValue, worldMaxU = float.MinValue;

            foreach (var country in countries)
            {
                foreach (var ring in country.Rings)
                {
                    if (ring.Length < 3 || Geo.RingArea(ring) < 2.5f) continue;
                    var rot = new Vector2[ring.Length];
                    float minU = float.MaxValue, maxU = float.MinValue;
                    for (int i = 0; i < ring.Length; i++)
                    {
                        Vector2 p = ring[i];
                        // +1 => lines of constant (x + y), visually '/' (up-right on screen where y is down).
                        // -1 => lines of constant (x - y), visually '\' (down-right on screen).
                        float u = (p.x + sign * p.y) * InvSqrt2;
                        float v = (-sign * p.x + p.y) * InvSqrt2;
                        rot[i] = new Vector2(u, v);
                        if (u < minU) minU = u;
                        if (u > maxU) maxU = u;
                    }
                    rotatedRings.Add((rot, minU, maxU));
                    if (minU < worldMinU) worldMinU = minU;
                    if (maxU > worldMaxU) worldMaxU = maxU;
                }
            }

            if (rotatedRings.Count == 0) return;

            // Align phase globally so adjacent rings within a region share seamless hatch lines.
            float startU = Mathf.Ceil(worldMinU / HatchSpacing) * HatchSpacing;
            for (float u = startU; u <= worldMaxU; u += HatchSpacing)
            {
                crossings.Clear();
                for (int r = 0; r < rotatedRings.Count; r++)
                {
                    var entry = rotatedRings[r];
                    if (u < entry.minU || u > entry.maxU) continue;
                    Vector2[] pts = entry.pts;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                    {
                        Vector2 a = pts[i], b = pts[j];
                        if ((a.x > u) != (b.x > u))
                            crossings.Add(a.y + (u - a.x) * (b.y - a.y) / (b.x - a.x));
                    }
                }
                if (crossings.Count < 2) continue;
                crossings.Sort();

                for (int k = 0; k + 1 < crossings.Count; k += 2)
                {
                    float v0 = crossings[k], v1 = crossings[k + 1];
                    if (v1 - v0 < 1.2f) continue;
                    // Inset slightly so hatch lines never poke outside the inked shoreline.
                    float inset = Mathf.Min(0.6f, (v1 - v0) * 0.2f);
                    v0 += inset;
                    v1 -= inset;
                    output.Add(Unrotate(u, v0, sign));
                    output.Add(Unrotate(u, v1, sign));
                }
            }
        }

        static Vector2 Unrotate(float u, float v, float sign) =>
            new Vector2((u - sign * v) * InvSqrt2, (sign * u + v) * InvSqrt2);

        /// <summary>Deterministic short broken strokes for Madness fever overlay (reuses cached scatter points).</summary>
        static void BuildMadnessStrokes(string regionId, List<Vector2> cachedDots, List<Vector2> output)
        {
            var points = cachedDots ?? Geo.Scatter(regionId, 110);
            int limit = Mathf.Min(110, points.Count);
            uint state = Rng.SeedToState("mad:" + regionId);
            for (int i = 0; i < limit; i++)
            {
                RngDraw rLen = Rng.Next(state);
                RngDraw rAng = Rng.Next(rLen.State);
                state = rAng.State;
                float half = 1.6f + (float)rLen.Value * 2.8f;
                // Slightly tilted horizontal-ish tremor marks: visually distinct from 45° cult hatching.
                float ang = ((float)rAng.Value - 0.5f) * 0.34f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * half;
                output.Add(points[i] - dir);
                output.Add(points[i] + dir);
            }
        }
    }
}
