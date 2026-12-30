using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>
    /// Unaware, deniers, believers and followers as one stacked bar over its own legend: each group's
    /// swatch, name and number, so nothing depends on a pointer. Ruling tells the groups apart too.
    /// </summary>
    public sealed class PopulationBar : VisualElement
    {
        public static readonly string[] Order = { "unaware", "deniers", "believers", "followers" };
        public static readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>
        {
            ["unaware"] = Palette.Hex("b4a07a"), ["deniers"] = Palette.Hex("7a6a52"), ["believers"] = Palette.Omen, ["followers"] = Palette.Cult,
        };

        Population _population;
        readonly VisualElement _bar;
        readonly Dictionary<string, Label> _counts = new Dictionary<string, Label>();

        public Population Population
        {
            set
            {
                _population = value;
                foreach (string key in Order)
                {
                    double count = value == null ? 0 : Value(value, key);
                    _counts[key].text = Format.Count(count);
                    Kit.SetVisible(_counts[key].parent, count > 0);
                }
                _bar.MarkDirtyRepaint();
            }
        }

        public PopulationBar()
        {
            pickingMode = PickingMode.Ignore;
            _bar = new VisualElement { pickingMode = PickingMode.Ignore };
            _bar.style.height = 12;
            _bar.generateVisualContent += Draw;
            Add(_bar);
            var legend = new Flow(12, 0) { pickingMode = PickingMode.Ignore };
            legend.style.marginTop = 4;
            foreach (string key in Order)
            {
                string group = key;
                Stack entry = Kit.HBox(4);
                entry.pickingMode = PickingMode.Ignore;
                var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
                swatch.style.width = 14;
                swatch.style.height = 10;
                swatch.generateVisualContent += context => Ruled(context.painter2D, swatch.contentRect, group);
                entry.Add(swatch);
                entry.Add(Kit.Label(char.ToUpperInvariant(key[0]) + key.Substring(1), 13, Palette.Muted));
                entry.Add(_counts[key] = Kit.Label("", 13, Palette.Text, Fonts.BodyBold));
                legend.Add(entry);
            }
            Add(legend);
        }

        public static double Value(Population p, string key)
        {
            switch (key)
            {
                case "unaware": return p.Unaware;
                case "deniers": return p.Deniers;
                case "believers": return p.Believers;
                default: return p.Followers;
            }
        }

        void Draw(MeshGenerationContext context)
        {
            if (_population == null) return;
            double total = 0;
            foreach (string key in Order) total += Value(_population, key);
            float x = 0;
            Rect r = _bar.contentRect;
            foreach (string key in Order)
            {
                float width = (float)(r.width * Value(_population, key) / Math.Max(1.0, total));
                if (width > 0) Ruled(context.painter2D, new Rect(x, 0, width, r.height), key);
                x += width;
            }
        }

        /// <summary>Deniers are ruled upright and believers slanted; the unaware and the faithful are solid.</summary>
        static void Ruled(Painter2D p, Rect r, string key)
        {
            Draw2D.Rect(p, r, Colors[key]);
            if (key != "deniers" && key != "believers") return;
            float slant = key == "believers" ? r.height * 0.6f : 0;
            for (float x = r.x + 3; x + slant < r.xMax; x += 5)
                Draw2D.Line(p, new Vector2(x + slant, r.y), new Vector2(x, r.yMax), Palette.Alpha(Palette.PaperLight, 0.55f), 1.2f);
        }
    }
}
