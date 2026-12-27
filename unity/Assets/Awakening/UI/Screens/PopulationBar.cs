using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Unaware, deniers, believers and followers as one stacked bar.</summary>
    public sealed class PopulationBar : VisualElement
    {
        public static readonly string[] Order = { "unaware", "deniers", "believers", "followers" };
        public static readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>
        {
            ["unaware"] = Palette.Hex("b4a07a"), ["deniers"] = Palette.Hex("7a6a52"), ["believers"] = Palette.Omen, ["followers"] = Palette.Cult,
        };

        Population _population;

        public Population Population
        {
            set
            {
                _population = value;
                MarkDirtyRepaint();
            }
        }

        public PopulationBar()
        {
            style.height = 10;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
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
            Rect r = contentRect;
            foreach (string key in Order)
            {
                float width = (float)(r.width * Value(_population, key) / Math.Max(1.0, total));
                if (width > 0) Draw2D.Rect(context.painter2D, new Rect(x, 0, width, r.height), Colors[key]);
                x += width;
            }
        }
    }
}
