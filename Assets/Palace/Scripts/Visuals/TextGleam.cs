using TMPro;
using UnityEngine;

namespace Palace
{
    // A band of white light that runs through the letters of a word.
    public sealed class TextGleam : MonoBehaviour
    {
        private TextMeshProUGUI text;
        private float every, nextAt, takes, width;

        // every = 0: just once.
        public static void Add(TextMeshProUGUI text, float every = 0f, float delay = 0f, float takes = 0.7f)
        {
            var gleam = text.gameObject.AddComponent<TextGleam>();
            gleam.text = text;
            gleam.every = every;
            gleam.takes = takes;
            gleam.nextAt = Time.unscaledTime + delay;
        }

        private void LateUpdate()
        {
            float t = (Time.unscaledTime - nextAt) / takes;
            if (t < 0f || !UIMotion.Enabled) return;
            bool done = t >= 1f;
            Paint(done ? 2f : t);
            if (!done) return;
            if (every <= 0f) { Destroy(this); return; }
            nextAt = Time.unscaledTime + every;
        }

        private void Paint(float t)
        {
            TMP_TextInfo info = text.textInfo;
            if (info == null || info.characterCount == 0) return;
            Bounds box = text.textBounds;
            width = box.size.x;
            float middle = Mathf.Lerp(box.min.x - width * 0.2f, box.max.x + width * 0.2f, t), half = Mathf.Max(60f, width * 0.16f);
            for (int i = 0; i < info.characterCount; i++)
            {
                var letter = info.characterInfo[i];
                if (!letter.isVisible) continue;
                var mesh = info.meshInfo[letter.materialReferenceIndex];
                if (mesh.colors32 == null || letter.vertexIndex + 3 >= mesh.colors32.Length) continue;
                for (int v = 0; v < 4; v++)
                {
                    Vector3 p = mesh.vertices[letter.vertexIndex + v];
                    float light = t > 1f ? 0f : Mathf.Clamp01(1f - Mathf.Abs(p.x + p.y * 0.35f - middle) / half);
                    Color c = Color.Lerp(text.color, Color.white, 0.6f * light * light * (3f - 2f * light));
                    c.a = text.color.a;
                    mesh.colors32[letter.vertexIndex + v] = c;
                }
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}
