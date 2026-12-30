using UnityEngine;

namespace Awakening.UI
{
    /// <summary>
    /// Colours for the whole game: a cult's archive on a lamp-lit desk, 1908–1926. Port of
    /// godot/ui/palette.gd. Documents are paper printed in ink; the desk, the sea and the bars
    /// around them are dark. One accent per meaning: verdigris for the cult, oxblood for danger,
    /// bruised violet for omens and Dread. Each accent has an ink for paper and a brighter tone
    /// for the dark.
    /// </summary>
    public static class Palette
    {
        // The desk, the sea, and text that sits on them.
        public static readonly Color Desk = Hex("081c24");
        public static readonly Color DeskRaised = Hex("10232a");
        public static readonly Color DeskEdge = Hex("365158");
        public static readonly Color Lamp = Hex("fff0ce");
        public static readonly Color LampDim = Hex("d3c9b0");
        public static readonly Color Brass = Hex("e5be84");
        public static readonly Color Ocean = Hex("123440");
        public static readonly Color OceanLine = Hex("345761");
        public static readonly Color Land = Hex("93a7a2");
        public static readonly Color LandEdge = Hex("29484b");

        // Paper and the ink printed on it.
        public static readonly Color Paper = Hex("ede1c2");
        public static readonly Color PaperLight = Hex("f6eccf");
        public static readonly Color PaperShade = Hex("d5c7a5");
        public static readonly Color PaperEdge = Hex("887958");
        public static readonly Color Text = Hex("152d32");
        public static readonly Color Muted = Hex("394846");
        /// <summary>Decorative ink and disabled labels on paper.</summary>
        public static readonly Color Faint = Hex("464d46");

        public static readonly Color Cult = Hex("0f584a");
        public static readonly Color CultBright = Hex("9be0c2");
        public static readonly Color CultWash = Alpha(Cult, 0.14f);
        public static readonly Color Danger = Hex("972f23");
        public static readonly Color DangerBright = Hex("ffb494");
        public static readonly Color Warn = Hex("5c3704");
        public static readonly Color WarnBright = Hex("f3c27b");
        public static readonly Color Omen = Hex("49386c");
        public static readonly Color OmenBright = Hex("d3bef7");
        public static readonly Color OmenDeep = Hex("231832");

        // The desk's furniture. An engraved plate is brass until its colour carries a meaning.
        public static readonly Color Walnut = Hex("20150f");
        public static readonly Color BrassInk = Hex("1b1209");
        public static readonly Color Groove = Hex("0c0705");
        public static readonly Color GrooveLight = Hex("6d4d31");
        public static readonly Color Telegram = Hex("e3d5a6");

        public static Color Hex(string rgb)
        {
            ColorUtility.TryParseHtmlString("#" + rgb, out Color color);
            return color;
        }

        public static Color Alpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        /// <summary>Godot's Color.darkened: towards black by <paramref name="amount"/>.</summary>
        public static Color Darkened(Color color, float amount) =>
            new Color(color.r * (1f - amount), color.g * (1f - amount), color.b * (1f - amount), color.a);

        /// <summary>Godot's Color.lightened: towards white by <paramref name="amount"/>.</summary>
        public static Color Lightened(Color color, float amount) =>
            new Color(color.r + (1f - color.r) * amount, color.g + (1f - color.g) * amount, color.b + (1f - color.b) * amount, color.a);
    }
}
