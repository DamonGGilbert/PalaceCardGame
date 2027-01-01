using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Everyday moves: cards landing, combos and the go passing round. Looks only, never the rules.
    public partial class TableFx
    {
        private readonly Stack<Image> moveSpare = new Stack<Image>();

        private Image Spark(Sprite sprite, Color color, float size, Vector2 at)
        {
            Image img = null;
            while (img == null && moveSpare.Count > 0) img = moveSpare.Pop();
            if (img == null) img = UIBuild.Image("Spark", Layer, sprite, color, Vector2.one, at);
            img.gameObject.SetActive(true);
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.SetAsLastSibling();
            rt.sizeDelta = Vector2.one * size;
            rt.anchoredPosition = at;
            rt.localScale = Vector3.one;
            rt.localEulerAngles = Vector3.zero;
            return img;
        }

        private void Return(Image img)
        {
            if (img == null) return;
            img.gameObject.SetActive(false);
            moveSpare.Push(img);
        }

        // Cards hitting the pile: a ring of light and a few sparks, stronger for more cards.
        public void Land(Vector2 at, Color colour, int cards)
        {
            if (Enabled) StartCoroutine(LandRoutine(at, colour, Mathf.Clamp(cards, 1, 4)));
        }

        private IEnumerator LandRoutine(Vector2 at, Color colour, int cards)
        {
            int count = 6 + cards * 3;
            var ring = Spark(FxSprites.Ring, colour, 190f, at);
            var sparks = new Image[count];
            var aim = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value * 0.7f) / count * Mathf.PI * 2f;
                aim[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                sparks[i] = Spark(FxSprites.Dot, Color.Lerp(colour, Color.white, 0.5f), Random.Range(12f, 22f), at);
            }
            float far = 70f + cards * 22f;
            yield return Tween.Run(Mathf.Max(0.22f, Tween.Scaled(0.42f)), t =>
            {
                ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.25f + cards * 0.2f, t);
                ring.color = new Color(colour.r, colour.g, colour.b, 0.8f * (1f - t));
                for (int i = 0; i < count; i++)
                {
                    sparks[i].rectTransform.anchoredPosition = at + aim[i] * (70f + far * t);
                    sparks[i].rectTransform.localScale = Vector3.one * (1f - t);
                }
            });
            Return(ring);
            foreach (var s in sparks) Return(s);
        }

        private TextMeshProUGUI lastTag;

        // "PAIR!", "COMBO x3": slams in beside the pile, hotter the longer the run.
        public void Tag(string words, Vector2 at, int heat)
        {
            if (Enabled) StartCoroutine(TagRoutine(words, at, Mathf.Clamp(heat, 1, 6)));
        }

        private IEnumerator TagRoutine(string words, Vector2 at, int heat)
        {
            float k = (heat - 1) / 5f;
            Color colour = k < 0.5f ? Color.Lerp(new Color(1f, 0.90f, 0.46f), new Color(1f, 0.62f, 0.20f), k * 2f) : Color.Lerp(new Color(1f, 0.62f, 0.20f), new Color(1f, 0.26f, 0.5f), k * 2f - 1f);
            Color shade = new Color(0.10f, 0.03f, 0.02f); // a dark smudge behind, so it stands out on a bright world too
            var glow = Spark(FxSprites.Dot, Color.clear, 1f, at);
            glow.rectTransform.sizeDelta = new Vector2(360f, 230f);
            if (lastTag != null) lastTag.gameObject.SetActive(false); // never two at once
            var text = lastTag = UIBuild.Text("Tag", Layer, words, 42f + heat * 4f, colour, new Vector2(300f, 160f), at, TextAlignmentOptions.Center, UIKit.Font, true);
            text.lineSpacing = -28f;
            UIBuild.Outline(text, 0.24f, new Color32(40, 14, 4, 255));
            var rt = text.rectTransform;
            rt.localEulerAngles = new Vector3(0f, 0f, 7f);
            TextGleam.Add(text, 0f, 0.2f, 0.45f);
            yield return Tween.Run(0.2f, t =>
            {
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(2.3f, 1f, UIMotion.BackOut(t));
                text.alpha = Mathf.Clamp01(t * 3f);
                glow.color = new Color(shade.r, shade.g, shade.b, 0.7f * t);
            }, x => x);
            yield return Tween.Run(Mathf.Max(0.3f, Tween.Scaled(0.55f)), t =>
            {
                rt.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * Mathf.PI * 3f) * (1f - t));
                glow.color = new Color(shade.r, shade.g, shade.b, 0.7f);
            }, x => x);
            yield return Tween.Run(0.2f, t =>
            {
                text.alpha = 1f - t;
                rt.anchoredPosition = at + new Vector2(0f, 46f * t);
                glow.color = new Color(shade.r, shade.g, shade.b, 0.7f * (1f - t));
            });
            Return(glow);
            Destroy(text.gameObject);
        }

        // Whose go it is now: a spark of light flies from the last player to the next.
        public void PassTurn(Vector2 from, Vector2 to, Color colour)
        {
            if (Enabled && Tween.SpeedMultiplier <= 1.5f && (to - from).sqrMagnitude > 10000f) StartCoroutine(PassRoutine(from, to, colour));
        }

        private IEnumerator PassRoutine(Vector2 from, Vector2 to, Color colour)
        {
            const int tail = 9;
            var dots = new Image[tail];
            for (int i = 0; i < tail; i++) dots[i] = Spark(FxSprites.Dot, Color.clear, Mathf.Lerp(62f, 12f, i / (tail - 1f)), from);
            Vector2 middle = (from + to) * 0.5f, side = new Vector2(from.y - to.y, to.x - from.x) * 0.16f;
            Vector2 At(float t) => Vector2.Lerp(Vector2.Lerp(from, middle + side, t), Vector2.Lerp(middle + side, to, t), t);
            yield return Tween.Run(Mathf.Max(0.25f, Tween.Scaled(0.46f)), t =>
            {
                for (int i = 0; i < tail; i++)
                {
                    float k = Mathf.Clamp01(t * 1.25f - i * 0.03f);
                    dots[i].rectTransform.anchoredPosition = At(k);
                    Color c = i == 0 ? Color.Lerp(colour, Color.white, 0.6f) : colour;
                    dots[i].color = new Color(c.r, c.g, c.b, (1f - i / (float)tail) * 0.9f * Mathf.Clamp01(t * 8f) * Mathf.Clamp01((1f - t) * 6f));
                }
            }, Tween.EaseInOut);
            foreach (var d in dots) Return(d);
            Ripple(to, new Color(colour.r, colour.g, colour.b, 0.55f));
        }
    }
}
