using System;
using System.Collections.Generic;
using UnityEngine;

namespace Awakening.UI.Map
{
    /// <summary>
    /// The chart's engraved lines in map units, read once from UI/Art/chart.bytes: water lines along the
    /// coast, isobaths for each stage of the awakening, mountain hachures and soundings.
    /// scripts/build-ui-art.py (chart) writes the file and documents how each is drawn.
    /// </summary>
    internal static class ChartPlate
    {
        /// <summary>Radius of R'lyeh's rose in map units. The isobaths close into a lid around it.</summary>
        public const float EyeRadius = 56f;

        public sealed class Line
        {
            /// <summary>Water lines: 0 at the shore to 3. Isobaths: 0 or 1 by turns, 2 for the lid.</summary>
            public byte Rank;
            public Vector2[] Points;
            /// <summary>Isobaths only: 255 at the lid, 94 far out to sea, and 0 where the line runs out at a coast.</summary>
            public byte[] Tone;
            public Rect Bounds;
        }

        public struct Hachure
        {
            public Vector2 Crest, Foot;
            public float Weight;
        }

        public static Line[] WaterLines { get; private set; }
        /// <summary>One sea per stage: asleep, one site, two, the stars align, the rite, its last months.</summary>
        public static Line[][] Isobaths { get; private set; }
        public static Hachure[] Relief { get; private set; }
        public static (Vector2 at, string fathoms)[] Soundings { get; private set; }

        static byte[] _data;
        static int _at;

        public static void Load()
        {
            if (WaterLines != null) return;
            _data = Resources.Load<TextAsset>("UI/Art/chart").bytes;
            _at = 0;
            WaterLines = Lines(false);
            Isobaths = new Line[Short()][];
            for (int i = 0; i < Isobaths.Length; i++) Isobaths[i] = Lines(true);
            Relief = new Hachure[Short()];
            for (int i = 0; i < Relief.Length; i++)
            {
                Vector2 crest = Point();
                Relief[i] = new Hachure { Crest = crest, Foot = crest + Step(), Weight = _data[_at++] / 255f };
            }
            Soundings = new (Vector2, string)[Short()];
            for (int i = 0; i < Soundings.Length; i++) Soundings[i] = (Point(), Short().ToString());
            _data = null;
        }

        static Line[] Lines(bool toned)
        {
            var lines = new Line[Short()];
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i] = new Line { Rank = _data[_at++], Points = new Vector2[Short()] };
                Vector2 at = Point(), min = at, max = at;
                line.Points[0] = at;
                for (int k = 1; k < line.Points.Length; k++)
                {
                    line.Points[k] = at += Step();
                    min = Vector2.Min(min, at);
                    max = Vector2.Max(max, at);
                }
                line.Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                if (!toned) continue;
                line.Tone = new byte[line.Points.Length];
                Array.Copy(_data, _at, line.Tone, 0, line.Tone.Length);
                _at += line.Tone.Length;
            }
            return lines;
        }

        static int Short() => (short)(_data[_at++] | _data[_at++] << 8);
        static Vector2 Point() => new Vector2(Short(), Short()) / 20f;
        static Vector2 Step() => new Vector2((sbyte)_data[_at++], (sbyte)_data[_at++]) / 20f;
    }
}
