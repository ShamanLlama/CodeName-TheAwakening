using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>
    /// Book plates by Sidney Sime (1905–1912, public domain; see Licenses/SIME_PLATES.md), printed in
    /// one ink on whatever paper lies beneath. scripts/build-plates.py prepares them.
    /// </summary>
    public static class Plates
    {
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>White with the ink's coverage as alpha, so the element's tint is the ink.</summary>
        public static Texture2D Ink(string name)
        {
            if (Cache.TryGetValue(name, out Texture2D cached)) return cached;
            var mask = new Texture2D(2, 2, TextureFormat.RGB24, false);
            mask.LoadImage(Resources.Load<TextAsset>("UI/Plates/" + name).bytes);
            Color32[] pixels = mask.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].r);
            // Plates shrink to a third on small sheets; without mipmaps the hatching shimmers into moiré.
            var ink = new Texture2D(mask.width, mask.height, TextureFormat.RGBA32, true)
                { name = "Plate " + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            ink.SetPixels32(pixels);
            ink.Apply(true, true);
            Object.Destroy(mask);
            Cache[name] = ink;
            return ink;
        }

        /// <summary>A plate at this width, inked, inside a thin platemark. Decorative: it takes no pointer or focus.</summary>
        public static VisualElement Print(string name, float width, Color ink)
        {
            Texture2D texture = Ink(name);
            var plate = new VisualElement { name = "plate-" + name, pickingMode = PickingMode.Ignore };
            plate.style.width = width;
            plate.style.height = Mathf.Round(width * texture.height / texture.width);
            plate.style.flexShrink = 0;
            plate.style.backgroundImage = texture;
            plate.style.unityBackgroundImageTintColor = ink;
            var rule = new VisualElement { pickingMode = PickingMode.Ignore };
            rule.style.position = Position.Absolute;
            rule.style.left = rule.style.right = rule.style.top = rule.style.bottom = -5;
            rule.style.borderLeftWidth = rule.style.borderRightWidth = rule.style.borderTopWidth = rule.style.borderBottomWidth = 1;
            Color line = Palette.Alpha(ink, 0.45f);
            rule.style.borderLeftColor = rule.style.borderRightColor = rule.style.borderTopColor = rule.style.borderBottomColor = line;
            plate.Add(rule);
            return plate;
        }
    }
}
