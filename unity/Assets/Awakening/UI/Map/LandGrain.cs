using System.Collections.Generic;
using System.Diagnostics;
using Awakening.Core.Rules;
using UnityEngine;

namespace Awakening.UI.Map
{
    /// <summary>
    /// The paper under the engraving, baked once per session: the tooth and foxing of the land, the shade
    /// inside its shore, and the hand-laid tint over the shallows. Every line is drawn by the map itself.
    /// </summary>
    public static class LandGrain
    {
        const int Width = 1024;
        const int TileSize = 128;
        const float MinWaterlineRingArea = 8.5f;
        static Texture2D _texture;
        static byte[] _regions;
        static Rect _world;

        /// <summary>The region at a map point as its place in GameData.RegionIds, or -1 at sea. Valid once the texture is baked.</summary>
        public static int RegionAt(Vector2 world)
        {
            int x = (int)((world.x - _world.x) * Width / _world.width), y = (int)((world.y - _world.y) * Width / _world.width);
            return world.x >= _world.x && world.y >= _world.y && x < Width && y * Width + x < _regions.Length ? _regions[y * Width + x] - 1 : -1;
        }

        /// <summary>
        /// Points of a rectangle that fall on a region and at sea, sampled along two lines at <paramref name="upper"/>
        /// and <paramref name="lower"/> of its height. The map asks thousands of times to seat its names.
        /// </summary>
        public static (int own, int sea) Census(Rect world, int home, int columns, float upper, float lower)
        {
            float scale = Width / _world.width, left = (world.x - _world.x) * scale, step = world.width * scale / (columns - 1);
            int own = 0, sea = 0;
            for (int line = 0; line < 2; line++)
            {
                float y = (world.y + world.height * (line == 0 ? upper : lower) - _world.y) * scale;
                int row = y < 0f ? -1 : (int)y * Width;
                for (int i = 0; i < columns; i++)
                {
                    float x = left + step * i;
                    int region = row >= 0 && x >= 0f && x < Width && row + (int)x < _regions.Length ? _regions[row + (int)x] - 1 : -1;
                    if (region < 0) sea++;
                    else if (region == home) own++;
                }
            }
            return (own, sea);
        }

        public static double LastBakeMs { get; private set; }

        public static Texture2D Texture(Rect world)
        {
            if (_texture != null) return _texture;
            var sw = Stopwatch.StartNew();

            int height = Mathf.CeilToInt(Width * world.height / world.width);
            int total = Width * height;
            var regionMask = new byte[total];
            var majorLand = new byte[total];
            float sx = Width / world.width, sy = height / world.height;
            var crossings = new List<float>(32);

            byte oceaniaIndex = 0;
            for (int r = 0; r < GameData.RegionIds.Length; r++)
            {
                string id = GameData.RegionIds[r];
                byte code = (byte)(r + 1);
                if (id == "oceania") oceaniaIndex = code;
                foreach (var country in Geo.Regions()[id])
                {
                    foreach (Vector2[] ring in country.Rings)
                    {
                        bool major = Geo.RingArea(ring) >= MinWaterlineRingArea;
                        Fill(ring, world, sx, sy, height, regionMask, major ? majorLand : null, code, crossings);
                    }
                }
            }

            // Two-pass 3-4 Chamfer distance transform (1 px = 3 units).
            // seaDist uses majorLand so tiny 1px specks do not cast giant bullseye rings into open ocean.
            _regions = regionMask;
            _world = world;

            const ushort MaxDist = 120;
            var seaDist = new ushort[total];
            var landDist = new ushort[total];
            for (int i = 0; i < total; i++)
            {
                seaDist[i] = majorLand[i] == 0 ? MaxDist : (ushort)0;
                landDist[i] = regionMask[i] != 0 ? MaxDist : (ushort)0;
            }
            ChamferPass(seaDist, Width, height);
            ChamferPass(landDist, Width, height);

            // Compact 128x128 tileable parchment grain + organic copperplate wobble (~2 ms total).
            BuildTiles(out float[] noiseTile, out float[] grainR, out float[] grainG, out float[] grainB, out float[] grainA);

            // Only a breath of tint inside the first water line: the shelf is told by the engraved lines, not by a glow.
            var shallowLut = new float[MaxDist + 1];
            for (int d3 = 1; d3 <= MaxDist; d3++)
                shallowLut[d3] = (1f - SmoothStep(0f, 9f, d3 / 3f)) * 0.07f;

            // Precompute inland coastal bevel LUT.
            var bevelLut = new float[64];
            var coastEdgeLut = new float[64];
            for (int d3 = 0; d3 < 64; d3++)
            {
                float ld = d3 / 3f;
                bevelLut[d3] = (1f - SmoothStep(0.4f, 7.5f, ld)) * 0.16f;
                coastEdgeLut[d3] = ld <= 1.8f ? (1f - SmoothStep(0.35f, 1.75f, ld)) * 0.30f : 0f;
            }

            var pixels = new Color32[total];
            const float wlR = 0.56f, wlG = 0.76f, wlB = 0.72f;
            const float inkR = 0.06f, inkG = 0.13f, inkB = 0.14f;
            const float litR = 0.97f, litG = 0.92f, litB = 0.79f;
            const int Mask = TileSize - 1;

            for (int y = 0; y < height; y++)
            {
                int rowOff = y * Width;
                int texRow = (height - 1 - y) * Width;
                int ty = (y & Mask) * TileSize;

                for (int x = 0; x < Width; x++)
                {
                    int idx = rowOff + x;
                    byte reg = regionMask[idx];
                    int tIdx = ty + (x & Mask);
                    float nVal = noiseTile[tIdx];

                    if (reg == 0)
                    {
                        // The tint ends before the picture does.
                        float margin = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, Width - x), Mathf.Min(y, height - y)) / 26f);
                        float alpha = shallowLut[seaDist[idx]] * (0.86f + 0.28f * nVal) * margin;
                        if (alpha > 0.003f)
                            pixels[texRow + x] = new Color32((byte)(wlR * 255f), (byte)(wlG * 255f), (byte)(wlB * 255f), (byte)(alpha * 255f));
                        continue;
                    }

                    // --- LAND PIXEL: warm parchment grain, coastal bevel ---
                    float outR = grainR[tIdx];
                    float outG = grainG[tIdx];
                    float outB = grainB[tIdx];
                    float outA = grainA[tIdx];

                    int ld3 = landDist[idx];
                    float darkInk = 0f;
                    if (ld3 < 64)
                    {
                        darkInk = bevelLut[ld3] * (0.75f + 0.50f * nVal) + coastEdgeLut[ld3] * (0.75f + 0.50f * nVal);
                    }

                    // Gentle warm lamp compensation on Oceania so GameScreen's corner vignette never dims it.
                    if (reg == oceaniaIndex)
                        CompositeOver(litR, litG, litB, 0.105f, ref outR, ref outG, ref outB, ref outA);

                    if (darkInk > 0.003f)
                        CompositeOver(inkR, inkG, inkB, Mathf.Min(1f, darkInk), ref outR, ref outG, ref outB, ref outA);

                    pixels[texRow + x] = new Color32(
                        (byte)(Mathf.Clamp01(outR) * 255f),
                        (byte)(Mathf.Clamp01(outG) * 255f),
                        (byte)(Mathf.Clamp01(outB) * 255f),
                        (byte)(Mathf.Clamp01(outA) * 255f));
                }
            }

            _texture = new Texture2D(Width, height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                name = "Admiralty chart plate"
            };
            _texture.SetPixels32(pixels);
            _texture.Apply(true, true);
            sw.Stop();
            LastBakeMs = sw.Elapsed.TotalMilliseconds;
            return _texture;
        }

        static void CompositeOver(float srcR, float srcG, float srcB, float srcA,
            ref float dstR, ref float dstG, ref float dstB, ref float dstA)
        {
            float inv = 1f - srcA;
            float newA = srcA + dstA * inv;
            if (newA <= 0.0001f) return;
            float invA = 1f / newA;
            dstR = (srcR * srcA + dstR * dstA * inv) * invA;
            dstG = (srcG * srcA + dstG * dstA * inv) * invA;
            dstB = (srcB * srcA + dstB * dstA * inv) * invA;
            dstA = newA;
        }

        static void ChamferPass(ushort[] dist, int w, int h)
        {
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                int prev = row - w;
                for (int x = 0; x < w; x++)
                {
                    int d = dist[row + x];
                    if (d == 0) continue;
                    if (x > 0) { int c = dist[row + x - 1] + 3; if (c < d) d = c; }
                    if (y > 0)
                    {
                        int c = dist[prev + x] + 3; if (c < d) d = c;
                        if (x > 0) { c = dist[prev + x - 1] + 4; if (c < d) d = c; }
                        if (x + 1 < w) { c = dist[prev + x + 1] + 4; if (c < d) d = c; }
                    }
                    dist[row + x] = (ushort)d;
                }
            }
            for (int y = h - 1; y >= 0; y--)
            {
                int row = y * w;
                int next = row + w;
                for (int x = w - 1; x >= 0; x--)
                {
                    int d = dist[row + x];
                    if (d == 0) continue;
                    if (x + 1 < w) { int c = dist[row + x + 1] + 3; if (c < d) d = c; }
                    if (y + 1 < h)
                    {
                        int c = dist[next + x] + 3; if (c < d) d = c;
                        if (x + 1 < w) { c = dist[next + x + 1] + 4; if (c < d) d = c; }
                        if (x > 0) { c = dist[next + x - 1] + 4; if (c < d) d = c; }
                    }
                    dist[row + x] = (ushort)d;
                }
            }
        }

        static void BuildTiles(out float[] noiseTile, out float[] gr, out float[] gg, out float[] gb, out float[] ga)
        {
            int n = TileSize * TileSize;
            noiseTile = new float[n];
            gr = new float[n];
            gg = new float[n];
            gb = new float[n];
            ga = new float[n];
            const float brownR = 0.30f, brownG = 0.19f, brownB = 0.07f;

            for (int y = 0; y < TileSize; y++)
            {
                int row = y * TileSize;
                for (int x = 0; x < TileSize; x++)
                {
                    int i = row + x;
                    float nLow = TileNoise(x * 8f / TileSize, y * 8f / TileSize, 8);
                    float nMid = TileNoise(x * 24f / TileSize, y * 24f / TileSize, 24);
                    noiseTile[i] = nLow * 0.65f + nMid * 0.35f;

                    // Aged chart parchment tooth + subtle paper fibre + warm foxing stain.
                    float speck = Hash2(x, y) - 0.5f;
                    float fibre = TileNoise(x * 10f / TileSize, y * 48f / TileSize, 10, 48) - 0.5f;
                    float cloud = TileNoise(x * 3f / TileSize, y * 3f / TileSize, 3) * 0.6f + nLow * 0.4f;
                    float stain = SmoothStep(0.52f, 0.86f, cloud);
                    float shift = speck * 0.048f + fibre * 0.036f;

                    float lRGB = shift >= 0f ? 1f : 0f;
                    float lA = shift >= 0f ? shift * 1.15f : -shift * 1.45f;
                    float fox = stain * 0.034f;
                    float alpha = fox + lA * (1f - fox);
                    if (alpha > 0.0001f)
                    {
                        float inv = 1f / alpha;
                        gr[i] = (brownR * fox + lRGB * lA * (1f - fox)) * inv;
                        gg[i] = (brownG * fox + lRGB * lA * (1f - fox)) * inv;
                        gb[i] = (brownB * fox + lRGB * lA * (1f - fox)) * inv;
                        ga[i] = alpha;
                    }
                }
            }
        }

        static float TileNoise(float px, float py, int period) => TileNoise(px, py, period, period);

        static float TileNoise(float px, float py, int periodX, int periodY)
        {
            int ix = Mathf.FloorToInt(px), iy = Mathf.FloorToInt(py);
            float fx = px - ix, fy = py - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int x0 = ((ix % periodX) + periodX) % periodX, x1 = (x0 + 1) % periodX;
            int y0 = ((iy % periodY) + periodY) % periodY, y1 = (y0 + 1) % periodY;
            float a = Hash2(x0, y0), b = Hash2(x1, y0), c = Hash2(x0, y1), d = Hash2(x1, y1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Hash2(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0x00FFFFFFu) / 16777215f;
            }
        }

        static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static void Fill(Vector2[] ring, Rect world, float sx, float sy, int height, byte[] mask, byte[] majorMask, byte code, List<float> crossings)
        {
            if (ring.Length < 3) return;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (Vector2 p in ring)
            {
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
            int rowFrom = Mathf.Max(0, Mathf.FloorToInt((minY - world.y) * sy));
            int rowTo = Mathf.Min(height - 1, Mathf.CeilToInt((maxY - world.y) * sy));
            for (int row = rowFrom; row <= rowTo; row++)
            {
                float y = world.y + (row + 0.5f) / sy;
                crossings.Clear();
                for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                {
                    Vector2 a = ring[i], b = ring[j];
                    if ((a.y > y) != (b.y > y)) crossings.Add(a.x + (y - a.y) * (b.x - a.x) / (b.y - a.y));
                }
                crossings.Sort();
                int rowOff = row * Width;
                for (int k = 0; k + 1 < crossings.Count; k += 2)
                {
                    int from = Mathf.Max(0, Mathf.CeilToInt((crossings[k] - world.x) * sx - 0.5f));
                    int to = Mathf.Min(Width - 1, Mathf.FloorToInt((crossings[k + 1] - world.x) * sx - 0.5f));
                    for (int x = from; x <= to; x++)
                    {
                        mask[rowOff + x] = code;
                        if (majorMask != null) majorMask[rowOff + x] = 1;
                    }
                }
            }
        }
    }
}
