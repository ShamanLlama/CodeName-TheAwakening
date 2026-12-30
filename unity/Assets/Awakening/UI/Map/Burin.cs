using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI.Map
{
    /// <summary>
    /// Thousands of engraved strokes in one mesh. Unlike Painter2D, the width and the ink change along
    /// each stroke, so lines swell and taper as a burin cuts them. A small texture holds the profile of
    /// every width, which keeps the edges smooth at any zoom.
    /// </summary>
    internal static class Burin
    {
        const float MaxWidth = 8f;
        const int Rows = 64, Columns = 32;
        // UI Toolkit draws at most 65535 vertices per element.
        const int Capacity = 65000;

        static Texture2D _profiles;
        static readonly Vector2[] Position = new Vector2[Capacity];
        static readonly Vector2[] Uv = new Vector2[Capacity];
        static readonly Color32[] Ink = new Color32[Capacity];
        static readonly ushort[] Index = new ushort[Capacity * 3];
        static int _vertices, _indices;

        static Vector2[] _run = new Vector2[256];
        static float[] _width = new float[256];
        static Color[] _color = new Color[256];
        static int _count;
        static float _unit;

        /// <summary>Starts a plate. <paramref name="pixelsPerPoint"/> sets how wide one screen pixel of soft edge is.</summary>
        public static void Begin(float pixelsPerPoint)
        {
            _vertices = _indices = _count = 0;
            _unit = 1f / Mathf.Max(.25f, pixelsPerPoint);
        }

        /// <summary>Carries the stroke on to a point, with the width and the ink it has there.</summary>
        public static void To(Vector2 at, float width, Color ink)
        {
            if (_count == _run.Length)
            {
                System.Array.Resize(ref _run, _count * 2);
                System.Array.Resize(ref _width, _count * 2);
                System.Array.Resize(ref _color, _count * 2);
            }
            _run[_count] = at;
            _width[_count] = width;
            _color[_count++] = ink;
        }

        /// <summary>Lifts the burin. A stroke that stops in open water ends in a point.</summary>
        public static void Lift(bool taper = true)
        {
            int n = _count;
            _count = 0;
            if (n < 2 || _vertices + n * 2 > Capacity) return;
            bool closed = (_run[0] - _run[n - 1]).sqrMagnitude < .01f;
            for (int i = 0; i < n; i++)
            {
                Vector2 before = i > 0 ? _run[i - 1] : closed ? _run[n - 2] : _run[0];
                Vector2 after = i < n - 1 ? _run[i + 1] : closed ? _run[1] : _run[n - 1];
                bool end = taper && !closed && (i == 0 || i == n - 1);
                Section(_run[i], after - before, end ? 0f : _width[i], _color[i]);
                if (i > 0) Join();
            }
        }

        /// <summary>One wedge: full width at <paramref name="from"/>, nothing at <paramref name="to"/>.</summary>
        public static void Wedge(Vector2 from, Vector2 to, float width, Color ink)
        {
            if (_vertices + 4 > Capacity) return;
            Section(from, to - from, width, ink);
            Section(to, to - from, width * .12f, ink);
            Join();
        }

        /// <summary>A soft pool of ink: full strength in the middle, clear at the rim.</summary>
        public static void Pool(Vector2 center, Vector2 radius, Color ink)
        {
            const int Spokes = 40, Rings = 6;
            if (_vertices + (Spokes + 1) * (Rings + 1) > Capacity) return;
            int first = _vertices;
            for (int ring = 0; ring <= Rings; ring++)
            {
                float t = ring / (float)Rings, fall = 1f - t * t * (3f - 2f * t);
                for (int k = 0; k <= Spokes; k++)
                    Vertex(center + Vector2.Scale(Draw2D.FromAngle(k * Mathf.PI * 2f / Spokes), radius) * t, new Vector2(.5f, 1f), Palette.Alpha(ink, ink.a * fall));
            }
            for (int ring = 0; ring < Rings; ring++)
                for (int k = 0; k < Spokes; k++)
                {
                    int a = first + ring * (Spokes + 1) + k, b = a + Spokes + 1;
                    Triangle(a, a + 1, b + 1);
                    Triangle(a, b + 1, b);
                }
        }

        /// <summary>Ground wiped even: the whole rectangle at full strength, and nothing beyond a soft margin.</summary>
        public static void Wipe(Rect rect, float margin, Color ink)
        {
            if (_vertices + 36 > Capacity) return;
            int first = _vertices;
            float[] fall = { 0f, .5f, 1f, 1f, .5f, 0f }, step = { -1f, -.5f, 0f, 0f, .5f, 1f };
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 6; x++)
                    Vertex(new Vector2((x < 3 ? rect.xMin : rect.xMax) + step[x] * margin, (y < 3 ? rect.yMin : rect.yMax) + step[y] * margin),
                        new Vector2(.5f, 1f), Palette.Alpha(ink, ink.a * fall[x] * fall[y]));
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 5; x++)
                {
                    int a = first + y * 6 + x;
                    Triangle(a, a + 1, a + 7);
                    Triangle(a, a + 7, a + 6);
                }
        }

        /// <summary>Prints the plate into the element being drawn.</summary>
        public static void Print(MeshGenerationContext context)
        {
            if (_indices == 0) return;
            MeshWriteData mesh = context.Allocate(_vertices, _indices, Profiles());
            Rect region = mesh.uvRegion;
            for (int i = 0; i < _vertices; i++)
                mesh.SetNextVertex(new Vertex
                {
                    position = new Vector3(Position[i].x, Position[i].y, UnityEngine.UIElements.Vertex.nearZ),
                    uv = region.min + Vector2.Scale(Uv[i], region.size), tint = Ink[i],
                });
            for (int i = 0; i < _indices; i++) mesh.SetNextIndex(Index[i]);
        }

        static void Section(Vector2 at, Vector2 along, float width, Color ink)
        {
            float pixels = Mathf.Min(width / _unit, MaxWidth);
            float length = along.magnitude;
            Vector2 side = length > .0001f ? new Vector2(-along.y, along.x) * ((pixels * .5f + 1f) * _unit / length) : Vector2.zero;
            float row = (.5f + pixels / MaxWidth * (Rows - 1)) / Rows;
            Vertex(at - side, new Vector2(.5f / Columns, row), ink);
            Vertex(at + side, new Vector2(1f - .5f / Columns, row), ink);
        }

        static void Join()
        {
            int d = _vertices - 1;
            Triangle(d - 3, d - 2, d);
            Triangle(d - 3, d, d - 1);
        }

        static void Vertex(Vector2 at, Vector2 uv, Color ink)
        {
            Position[_vertices] = at;
            Uv[_vertices] = uv;
            Ink[_vertices++] = ink;
        }

        // UI Toolkit discards triangles that wind the other way.
        static void Triangle(int a, int b, int c)
        {
            Vector2 ab = Position[b] - Position[a], ac = Position[c] - Position[a];
            bool clockwise = ab.x * ac.y - ab.y * ac.x > 0;
            Index[_indices++] = (ushort)a;
            Index[_indices++] = (ushort)(clockwise ? b : c);
            Index[_indices++] = (ushort)(clockwise ? c : b);
        }

        /// <summary>Row by row, the coverage across a line of each width with one pixel of soft edge on both sides.</summary>
        static Texture2D Profiles()
        {
            if (_profiles != null) return _profiles;
            _profiles = new Texture2D(Columns, Rows, TextureFormat.RGBA32, false)
                { name = "Burin profiles", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[Columns * Rows];
            for (int y = 0; y < Rows; y++)
            {
                float width = MaxWidth * y / (Rows - 1);
                for (int x = 0; x < Columns; x++)
                {
                    float off = Mathf.Abs(x / (Columns - 1f) - .5f) * (width + 2f);
                    float cover = Mathf.Min(Mathf.Clamp01(width * .5f + .5f - off), width);
                    pixels[y * Columns + x] = new Color32(255, 255, 255, (byte)(cover * 255f));
                }
            }
            _profiles.SetPixels32(pixels);
            _profiles.Apply(false, true);
            return _profiles;
        }
    }
}
