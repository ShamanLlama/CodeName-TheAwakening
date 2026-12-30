using UnityEngine;
using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>
    /// The plate behind Cthulhu's victory: R'lyeh above the water under the open eye. It covers the whole
    /// window, chart and bars included. scripts/build-ui-art.py (risen) engraves it.
    /// </summary>
    public static class RisenCity
    {
        static Texture2D _plate;

        /// <summary>Decoded from its JPEG the first time it is needed: shipped as a texture it weighs twelve times more.</summary>
        static Texture2D Plate()
        {
            if (_plate != null) return _plate;
            _plate = new Texture2D(2, 2, TextureFormat.RGB24, true) { name = "Risen city", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            _plate.LoadImage(Resources.Load<TextAsset>("UI/Art/risen").bytes, true);
            return _plate;
        }

        /// <summary>Fills the window without distortion. The city stands left of the sheet with the record.</summary>
        public static void Print(MeshGenerationContext context, Rect window)
        {
            if (!(window.width > 0 && window.height > 0)) return;
            Texture2D plate = Plate();
            float scale = Mathf.Max(window.width / plate.width, window.height / plate.height);
            // What does not fit is lost on the right, under the sheet, and evenly above and below.
            Vector2 shown = new Vector2(window.width / (plate.width * scale), window.height / (plate.height * scale));
            float low = (1f - shown.y) * 0.5f;
            MeshWriteData mesh = context.Allocate(4, 6, plate);
            Rect region = mesh.uvRegion;
            void Corner(float x, float y) => mesh.SetNextVertex(new Vertex
            {
                position = new Vector3(window.x + window.width * x, window.y + window.height * y, Vertex.nearZ),
                uv = region.min + Vector2.Scale(new Vector2(shown.x * x, low + shown.y * (1f - y)), region.size),
                tint = Color.white,
            });
            Corner(0, 0);
            Corner(1, 0);
            Corner(1, 1);
            Corner(0, 1);
            foreach (ushort index in new ushort[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex(index);
        }
    }
}
