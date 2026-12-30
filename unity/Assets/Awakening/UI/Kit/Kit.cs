using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Accent inks for stamps.</summary>
    public enum Accent
    {
        Cult,
        Danger,
        Omen,
    }

    /// <summary>What a sheet is made of: its edge, its rim and the shadow it casts on the desk.</summary>
    public enum Stock
    {
        /// <summary>A large printed page with a deckled, browned edge.</summary>
        Sheet,
        /// <summary>A small card or note, cut clean, close to the page beneath it.</summary>
        Slip,
        /// <summary>A telegram strip torn from its perforated stub.</summary>
        Telegram,
        /// <summary>A page inside a manila folder whose spine shows on the left.</summary>
        Folder,
    }

    /// <summary>
    /// Small builders for code-constructed interface elements. Port of godot/ui/kit.gd. Sizes are
    /// in layout units of the 1600×900 canvas, the same numbers as the Godot build.
    /// </summary>
    public static class Kit
    {
        /// <summary>Touch devices pick an action first and confirm it, because a tap is also a hover.</summary>
        public static bool Touch;
        /// <summary>True when the interface size leaves a short or narrow canvas (a larger interface, a phone).</summary>
        public static bool Compact;
        /// <summary>The player asked for less motion: no pulsing markers, flickering dots or sliding sheets.</summary>
        public static bool ReducedMotion;
        /// <summary>Set by the screenshot and layout harnesses, which measure the resting pose.</summary>
        public static bool Posed;
        /// <summary>Physical pixels per layout unit on the current panel.</summary>
        public static float PixelScale = 1f;
        /// <summary>No transition may play. The root carries the class aw-still while this holds.</summary>
        public static bool Still => ReducedMotion || Posed;

        /// <summary>Layout units required to span at least <paramref name="physicalPx"/> real screen pixels.</summary>
        public static float Physical(float physicalPx) => PixelScale > 0 ? Mathf.Ceil(physicalPx / PixelScale) : physicalPx;

        public static Label Label(string text, int size = 16, Color? color = null, string weight = Fonts.Body)
        {
            if (size < 12) size = 12;
            // The compact layout runs on few, small pixels; small reading type grows by two units.
            if (Compact && size < 17) size += 2;
            // On larger screens nothing that carries information is set below 13 units; the
            // typewriter captions were the hardest type to read on the paper.
            else if (size < 13) size = 13;
            var node = new Label(text) { pickingMode = PickingMode.Ignore };
            Fonts.Apply(node, (weight == Fonts.Display || weight == Fonts.DisplaySc || weight == Fonts.DisplayItalic)
                && text != null && System.Linq.Enumerable.Any(text, char.IsDigit) ? Fonts.BodyBold : weight);
            node.style.fontSize = size;
            node.style.color = color ?? Palette.Text;
            node.style.whiteSpace = WhiteSpace.NoWrap;
            return node;
        }

        /// <summary>Typewritten capitals used for field names and readout captions, as on a filed form.</summary>
        public static Label Caption(string text, Color? color = null) =>
            Label(text.ToUpperInvariant(), 13, color ?? Palette.Muted, Fonts.TypeBold);

        /// <summary>Wrapping text.</summary>
        public static Label Body(string text, int size = 15, Color? color = null, string weight = Fonts.Body)
        {
            Label node = Label(text, size, color, weight);
            node.style.whiteSpace = WhiteSpace.Normal;
            return node;
        }

        public static Button Button(string text, Action onPress = null)
        {
            var node = new Button(onPress) { text = text, focusable = false };
            node.AddToClassList("aw-button");
            return node;
        }

        /// <summary>A printed label in solid ink: the main call to action.</summary>
        public static Button Primary(string text, Action onPress = null)
        {
            var node = new Button(onPress) { text = text, focusable = false };
            node.AddToClassList("aw-primary");
            return node;
        }

        /// <summary>A quiet text link in typed capitals, for secondary destinations such as playtest status.</summary>
        public static Button Link(string text, Action onPress)
        {
            var node = new Button(onPress) { text = text, focusable = false };
            node.AddToClassList("aw-link");
            return node;
        }

        /// <summary>A rubber stamp: a ruled box in one ink, typed capitals.</summary>
        public static Button Stamp(string text, Action onPress, Accent accent)
        {
            var node = new Button(onPress) { text = text, focusable = false };
            node.AddToClassList("aw-stamp");
            node.AddToClassList("aw-stamp--" + accent.ToString().ToLowerInvariant());
            return node;
        }

        public static Stack HBox(int gap = 8) => new Stack(true, gap);

        public static Stack VBox(int gap = 8) => new Stack(false, gap);

        /// <summary>A brass plate screwed to the desk: everything on the wood that opens or commits something.</summary>
        public static Button Plate(string text, Action onPress = null)
        {
            var node = new Button(onPress) { text = text, focusable = false };
            node.AddToClassList("aw-plate");
            return node;
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> Textures = new System.Collections.Generic.Dictionary<string, Texture2D>();

        /// <summary>A material baked by scripts/build-ui-art.py.</summary>
        public static Texture2D Art(string name)
        {
            if (!Textures.TryGetValue(name, out Texture2D texture)) Textures[name] = texture = Resources.Load<Texture2D>("UI/Art/" + name);
            return texture;
        }

        /// <summary>
        /// Gives an element the edge of its paper. The picture is a nine-slice with a hollow middle that
        /// also covers a margin outside the element, so it casts a shadow and frays the outline without
        /// moving any content. Calling it again changes the stock.
        /// </summary>
        public static void Mount(VisualElement node, Stock stock)
        {
            VisualElement edge = null;
            foreach (VisualElement child in node.hierarchy.Children())
                if (child.name == "edge") edge = child;
            if (edge == null)
            {
                edge = new VisualElement { name = "edge", pickingMode = PickingMode.Ignore };
                edge.style.position = Position.Absolute;
                edge.style.unitySliceType = SliceType.Tiled;
                node.hierarchy.Insert(0, edge);
                VisualElement self = edge;
                // Absolute children start inside the border; the paper's outline is outside it.
                node.RegisterCallback<GeometryChangedEvent>(_ => Outset(node, self));
            }
            // left, top, right, bottom: how far the picture reaches past the element.
            Vector4 reach = stock == Stock.Sheet ? new Vector4(40, 40, 40, 40) : stock == Stock.Slip ? new Vector4(12, 12, 12, 12)
                : stock == Stock.Telegram ? new Vector4(14, 14, 14, 14) : new Vector4(24, 0, 0, 0);
            int slice = stock == Stock.Sheet ? 100 : stock == Stock.Slip ? 32 : stock == Stock.Telegram ? 44 : 56;
            edge.userData = reach;
            edge.style.backgroundImage = Art(stock.ToString().ToLowerInvariant());
            edge.style.unitySliceTop = edge.style.unitySliceBottom = edge.style.unitySliceLeft = edge.style.unitySliceRight = slice;
            Outset(node, edge);
        }

        static void Outset(VisualElement node, VisualElement edge)
        {
            var reach = (Vector4)edge.userData;
            IResolvedStyle border = node.resolvedStyle;
            edge.style.left = -reach.x - border.borderLeftWidth;
            edge.style.top = -reach.y - border.borderTopWidth;
            edge.style.right = -reach.z - border.borderRightWidth;
            edge.style.bottom = -reach.w - border.borderBottomWidth;
        }

        /// <summary>A sheet of aged paper. Its grain does not reach the text on it.</summary>
        public static Stack Panel(Color? fill = null, Color? edge = null, Vector4? pad = null, float foxing = 0.1f, int gap = 0)
        {
            var node = new Stack(false, gap);
            Box(node, fill ?? Palette.Paper, edge ?? Palette.PaperEdge, 1, pad ?? new Vector4(16, 14, 16, 14));
            AddGrain(node, foxing);
            Mount(node, Stock.Slip);
            return node;
        }

        /// <summary>Godot's StyleBoxFlat: a fill, an edge and padding (left, top, right, bottom).</summary>
        public static void Box(VisualElement node, Color fill, Color edge, int width, Vector4 pad)
        {
            node.style.backgroundColor = fill;
            node.style.borderTopColor = node.style.borderBottomColor = node.style.borderLeftColor = node.style.borderRightColor = edge;
            node.style.borderTopWidth = node.style.borderBottomWidth = node.style.borderLeftWidth = node.style.borderRightWidth = width;
            node.style.paddingLeft = pad.x;
            node.style.paddingTop = pad.y;
            node.style.paddingRight = pad.z;
            node.style.paddingBottom = pad.w;
        }

        /// <summary>Lays the paper grain under an element's children.</summary>
        public static void AddGrain(VisualElement node, float foxing = 0.1f)
        {
            var grain = new VisualElement { name = "grain", pickingMode = PickingMode.Ignore };
            Fill(grain);
            grain.style.backgroundImage = PaperGrain.Overlay(foxing);
            grain.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            grain.style.backgroundSize = new BackgroundSize(PaperGrain.Size, PaperGrain.Size);
            grain.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Left);
            grain.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top);
            node.hierarchy.Insert(0, grain);
        }

        /// <summary>Absolute, covering the parent.</summary>
        public static void Fill(VisualElement node)
        {
            node.style.position = Position.Absolute;
            node.style.left = node.style.top = node.style.right = node.style.bottom = 0;
        }

        public static VisualElement Spacer(bool horizontal = true)
        {
            var node = new VisualElement { pickingMode = PickingMode.Ignore };
            node.style.flexGrow = 1;
            node.style.flexShrink = 1;
            return node;
        }

        /// <summary>A printer's rule: thick over thin, or a single hairline.</summary>
        public static Rule Rule(Color? color = null, bool twin = true) => new Rule(color ?? Palette.Alpha(Palette.Text, 0.45f), twin);

        /// <summary>
        /// Turns a panel into a printed page lying on the desk: a deckled sheet with a ruled border whose
        /// corners turn inwards. The border draws over the panel's padding, under its content.
        /// </summary>
        public static void Frame(VisualElement panel, Color? color = null, float inset = 7f)
        {
            var frame = new Frame(color ?? Palette.Alpha(Palette.Text, 0.55f), inset);
            Mount(panel, Stock.Sheet);
            // The sheet's own frayed outline replaces the ruled one.
            panel.style.borderTopColor = panel.style.borderBottomColor = panel.style.borderLeftColor = panel.style.borderRightColor = panel.style.backgroundColor.value;
            int at = 0;
            while (at < panel.hierarchy.childCount && (panel.hierarchy[at].name == "edge" || panel.hierarchy[at].name == "grain")) at++;
            panel.hierarchy.Insert(at, frame);
        }

        public static void Clear(VisualElement node) => node.Clear();

        public static void SetVisible(VisualElement node, bool visible) =>
            node.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public static bool IsVisible(VisualElement node) => node.resolvedStyle.display != DisplayStyle.None;
    }

    /// <summary>A row or column whose children are spaced by a fixed gap, like Godot's box containers.</summary>
    public class Stack : VisualElement
    {
        public readonly bool Horizontal;
        public int Gap;

        public Stack(bool horizontal, int gap)
        {
            Horizontal = horizontal;
            Gap = gap;
            style.flexDirection = horizontal ? FlexDirection.Row : FlexDirection.Column;
            style.flexShrink = 0;
            if (horizontal) style.alignItems = Align.Center;
        }

        /// <summary>Adds a child, spaced from the previous one by the gap.</summary>
        public new void Add(VisualElement child)
        {
            if (contentContainer.childCount > 0)
            {
                if (Horizontal) child.style.marginLeft = Gap;
                else child.style.marginTop = Gap;
            }
            base.Add(child);
        }
    }

    /// <summary>A printer's rule: thick over thin, or a single hairline.</summary>
    public sealed class Rule : VisualElement
    {
        public Color Color;
        public bool Twin;

        public Rule(Color color, bool twin)
        {
            Color = color;
            Twin = twin;
            pickingMode = PickingMode.Ignore;
            style.height = 5;
            style.flexShrink = 0;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            Rect r = contentRect;
            float y = r.height * 0.5f;
            if (Twin)
            {
                Draw2D.Rect(context.painter2D, new Rect(0, y - 2, r.width, 1.5f), Color);
                Draw2D.Rect(context.painter2D, new Rect(0, y + 1.5f, r.width, 0.75f), Color);
            }
            else
            {
                Draw2D.Rect(context.painter2D, new Rect(0, y, r.width, 1), Color);
            }
        }
    }

    /// <summary>Two printer's rules with corners turned inwards round a small star.</summary>
    public sealed class Frame : VisualElement
    {
        readonly Color _color;
        readonly float _inset;

        public Frame(Color color, float inset)
        {
            _color = color;
            _inset = inset;
            name = "frame";
            pickingMode = PickingMode.Ignore;
            Kit.Fill(this);
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext context)
        {
            // Absolute children cover the padding box: one edge pixel inside the panel's outer edge.
            Rect outer = new Rect(-1, -1, layout.width + 2, layout.height + 2);
            Painter2D painter = context.painter2D;
            void Turned(Rect r, float turn, Color ink, float width)
            {
                painter.strokeColor = ink;
                painter.lineWidth = width;
                painter.lineJoin = LineJoin.Miter;
                painter.BeginPath();
                painter.MoveTo(new Vector2(r.xMin + turn, r.yMin));
                painter.LineTo(new Vector2(r.xMax - turn, r.yMin));
                painter.Arc(new Vector2(r.xMax, r.yMin), turn, 180, 90, ArcDirection.CounterClockwise);
                painter.LineTo(new Vector2(r.xMax, r.yMax - turn));
                painter.Arc(new Vector2(r.xMax, r.yMax), turn, 270, 180, ArcDirection.CounterClockwise);
                painter.LineTo(new Vector2(r.xMin + turn, r.yMax));
                painter.Arc(new Vector2(r.xMin, r.yMax), turn, 0, -90, ArcDirection.CounterClockwise);
                painter.LineTo(new Vector2(r.xMin, r.yMin + turn));
                painter.Arc(new Vector2(r.xMin, r.yMin), turn, 90, 0, ArcDirection.CounterClockwise);
                painter.ClosePath();
                painter.Stroke();
            }
            Rect a = Draw2D.Grow(outer, -_inset);
            Turned(a, 13, _color, 1.6f);
            Turned(Draw2D.Grow(a, -4), 12, Palette.Alpha(_color, _color.a * 0.6f), 0.8f);
            foreach (Vector2 corner in new[] { a.min + Vector2.one * 3.5f, new Vector2(a.xMax - 3.5f, a.yMin + 3.5f), a.max - Vector2.one * 3.5f, new Vector2(a.xMin + 3.5f, a.yMax - 3.5f) })
            {
                var star = new Vector2[8];
                for (int k = 0; k < 8; k++) star[k] = corner + Draw2D.FromAngle(k * Mathf.PI / 4) * (k % 2 == 0 ? 5f : 1.7f);
                Draw2D.Polygon(painter, star, _color);
            }
        }
    }
}

namespace Awakening.UI
{
    /// <summary>A thin horizontal gauge: Godot's ProgressBar with a flat fill.</summary>
    public sealed class Bar : VisualElement
    {
        readonly VisualElement _fill;
        public float Max;
        float _value;

        public Bar(float max, Color fill, float height = 6f)
        {
            Max = max;
            pickingMode = PickingMode.Ignore;
            style.height = height;
            style.flexShrink = 0;
            style.backgroundColor = Palette.Alpha(Palette.Text, 0.12f);
            _fill = new VisualElement { pickingMode = PickingMode.Ignore };
            _fill.style.height = Length.Percent(100);
            _fill.style.backgroundColor = fill;
            _fill.style.width = Length.Percent(0);
            Add(_fill);
        }

        public float Value
        {
            get => _value;
            set
            {
                _value = value;
                _fill.style.width = Length.Percent(Max <= 0 ? 0 : Mathf.Clamp01(value / Max) * 100f);
            }
        }

        public Color FillColor
        {
            set => _fill.style.backgroundColor = value;
        }
    }

    /// <summary>A row that wraps onto new lines, like Godot's HFlowContainer.</summary>
    public sealed class Flow : VisualElement
    {
        readonly int _h, _v;

        public Flow(int horizontal, int vertical)
        {
            _h = horizontal;
            _v = vertical;
            style.flexDirection = FlexDirection.Row;
            style.flexWrap = Wrap.Wrap;
            style.alignItems = Align.FlexStart;
            style.marginRight = -horizontal;
            style.marginBottom = -vertical;
        }

        public new void Add(VisualElement child)
        {
            child.style.marginRight = _h;
            child.style.marginBottom = _v;
            base.Add(child);
        }
    }
}
