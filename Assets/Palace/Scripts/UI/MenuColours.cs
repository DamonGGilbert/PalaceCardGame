using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Settings > Display > Menu colour: the wooden boxes and buttons repainted in another colour. The wood picture is
    /// recoloured once (its grain and shading kept, at the same overall brightness, so the cream text stays just as easy
    /// to read) and UIKit uses the new picture for every box it builds. The gold buttons stay gold.
    /// </summary>
    public static class MenuColours
    {
        public static readonly string[] Names = { "Wood", "Navy", "Forest", "Plum", "Crimson", "Slate", "Teal", "Rose" };

        /// <summary>The colour of each choice (Wood keeps the original picture; this is only its swatch).</summary>
        public static readonly Color[] Swatches =
        {
            new Color(0.55f, 0.36f, 0.20f),
            new Color(0.20f, 0.32f, 0.64f),
            new Color(0.18f, 0.50f, 0.28f),
            new Color(0.46f, 0.22f, 0.56f),
            new Color(0.64f, 0.15f, 0.19f),
            new Color(0.38f, 0.41f, 0.46f),
            new Color(0.10f, 0.49f, 0.51f),
            new Color(0.72f, 0.30f, 0.46f)
        };

        /// <summary>Testing only (-palace-menucolour N): show this colour without saving it.</summary>
        public static int TestIndex = -1;

        public static int Current => TestIndex >= 0 ? Mathf.Clamp(TestIndex, 0, Names.Length - 1) : GameSettings.MenuColour;

        private static readonly Dictionary<(Sprite, int), Sprite> cache = new Dictionary<(Sprite, int), Sprite>();

        /// <summary>The panel picture in the chosen colour (the original for Wood, or if it can't be recoloured here).</summary>
        public static Sprite Apply(Sprite wood)
        {
            int index = Current;
            if (wood == null || index <= 0 || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return wood;
            if (cache.TryGetValue((wood, index), out var done) && done != null) return done;
            Sprite made = Recolour(wood, Swatches[index]);
            cache[(wood, index)] = made;
            return made;
        }

        private static Sprite Recolour(Sprite src, Color target)
        {
            Rect r = src.textureRect;
            int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            Color32[] pixels = ReadPixels(src.texture, r, w, h);
            if (pixels == null) return src;

            // The wood's average brightness, so the new colour can match it.
            double sum = 0; int count = 0;
            foreach (var p in pixels)
                if (p.a > 128) { sum += Luma(p.r, p.g, p.b); count++; }
            if (count == 0) return src;
            float average = (float)(sum / count);
            float targetLuma = Luma(target.r * 255f, target.g * 255f, target.b * 255f);
            if (average <= 0.5f || targetLuma <= 0.5f) return src;
            Color scaled = target * (255f * average / targetLuma); // the new colour at the wood's brightness, 0-255

            var output = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                float k = Luma(p.r, p.g, p.b) / average; // light and dark of the grain
                output[i] = new Color32(
                    (byte)Mathf.Clamp(scaled.r * k, 0f, 255f),
                    (byte)Mathf.Clamp(scaled.g * k, 0f, 255f),
                    (byte)Mathf.Clamp(scaled.b * k, 0f, 255f),
                    p.a);
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = src.texture.name + "_menu_" + target, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            tex.SetPixels32(output);
            tex.Apply(false, false);
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            Vector2 pivot = new Vector2(src.pivot.x / src.rect.width, src.pivot.y / src.rect.height);
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, src.pixelsPerUnit, 0, SpriteMeshType.FullRect, src.border);
        }

        private static float Luma(float r, float g, float b) => 0.299f * r + 0.587f * g + 0.114f * b;

        /// <summary>The sprite's pixels, straight from the texture if it's readable, otherwise copied back from the GPU.</summary>
        private static Color32[] ReadPixels(Texture2D texture, Rect r, int w, int h)
        {
            try
            {
                if (texture.isReadable)
                {
                    Color[] c = texture.GetPixels(Mathf.RoundToInt(r.x), Mathf.RoundToInt(r.y), w, h);
                    var result = new Color32[c.Length];
                    for (int i = 0; i < c.Length; i++) result[i] = c[i];
                    return result;
                }
                var rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var previous = RenderTexture.active;
                Graphics.Blit(texture, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0, false);
                copy.Apply();
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Color32[] pixels = copy.GetPixels32();
                Object.Destroy(copy);
                return pixels;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MenuColours] couldn't recolour the panels: " + e.Message);
                return null;
            }
        }
    }
}
