using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // Kraken: the burn and the win.
    public partial class TableFx
    {
        // Kraken's Grip: a whirlpool opens under the row, tentacles rise out of it, curl over the cards and drag them under.
        private IEnumerator KrakenShow(Show s)
        {
            float u = s.H, wide = s.Half + u * 0.75f, size = u * 2.05f;
            Vector2 pool = s.C - new Vector2(0f, u * 0.74f);
            // the pool lies flat: a squashed holder, with the whirl turning inside it
            var flat = s.Prop(null, Color.clear, Vector2.one, pool);
            flat.transform.SetAsFirstSibling();
            var whirl = UIBuild.Image("Whirl", flat.transform, BurnArt.Whirlpool, Color.clear, Vector2.one * (wide * 2f), Vector2.zero);
            whirl.raycastTarget = false;
            int many = Mathf.Clamp(s.N, 2, 6);
            var arms = new List<(Image img, float x, float late, float flip)>();
            for (int i = 0; i < many; i++)
            {
                float across = many == 1 ? 0f : i / (many - 1f) * 2f - 1f, flip = across > 0f ? 1f : -1f;
                var img = s.Prop(BurnArt.Tentacle(0), Color.white, Vector2.one * size, pool);
                img.type = Image.Type.Filled;                    // only the part above the water shows
                img.fillMethod = Image.FillMethod.Vertical;
                img.fillOrigin = (int)Image.OriginVertical.Top;
                img.fillAmount = 0f;
                arms.Add((img, across * Mathf.Max(s.Half - s.W * 0.2f, s.W * 0.35f), Random.Range(0f, 0.05f), flip));
            }
            Color foam = new Color(0.8f, 1f, 0.96f, 0.95f), deep = new Color(0.1f, 0.5f, 0.6f, 0f);
            bool up = false, grip = false, pull = false;
            yield return Act(s, 1.95f, t =>
            {
                float open = UIMotion.BackOut(Part(t, 0f, 0.16f)) * (1f - Part(t, 0.88f, 1f)), drag = Part(t, 0.56f, 0.86f), sink = drag * drag * u * 1.3f;
                whirl.color = new Color(1f, 1f, 1f, Mathf.Clamp01(open));
                whirl.rectTransform.localEulerAngles = new Vector3(0f, 0f, -t * (520f + 260f * drag));
                flat.rectTransform.localScale = new Vector3(Mathf.Max(0.01f, open), Mathf.Max(0.01f, open) * 0.3f, 1f);
                if (!up && t > 0.1f) { up = true; AudioManager.Play(Sfx.Splash, 0.6f); }
                if (!grip && t > 0.4f) { grip = true; AudioManager.Play(Sfx.Roar, 0.4f); }
                if (!pull && t > 0.6f) { pull = true; AudioManager.Play(Sfx.Glug, 0.6f); }

                foreach (var a in arms)
                {
                    float rise = Tween.EaseOutCubic(Part(t, 0.12f + a.late, 0.36f + a.late)) * 0.94f - drag * drag * 1.05f, curl = Part(t, 0.32f + a.late, 0.5f + a.late);
                    rise = Mathf.Clamp01(rise);
                    a.img.sprite = BurnArt.Tentacle(Mathf.RoundToInt((0.12f + 0.12f * Mathf.Sin(t * 16f + a.x) * (1f - curl) + 0.88f * curl) * (ThemeArt.ArmFrames - 1)));
                    a.img.fillAmount = rise;
                    a.img.rectTransform.localScale = new Vector3(a.flip, 1f, 1f); // they curl in towards the middle
                    a.img.rectTransform.anchoredPosition = pool + new Vector2(a.x + Mathf.Sin(t * 11f + a.x) * u * 0.03f * (1f - curl), size * (rise - 0.5f));
                    if (rise > 0.05f && Random.value < 0.3f)
                        Emit(pool + new Vector2(a.x + Random.Range(-0.2f, 0.2f) * u, 0f), FxSprites.Dot, new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(0.6f, 1.6f)) * u, 0.4f, u * Random.Range(0.05f, 0.1f), foam, deep, -u * 5f, 0f, 0f);
                }
                float shake = Part(t, 0.44f, 0.5f) * (1f - Part(t, 0.56f, 0.62f));
                for (int i = 0; i < s.N; i++)
                {
                    float under = Mathf.Clamp01((sink - u * 0.24f) / s.H); // how much of the card is below the water
                    Crop(s, i, 0f, under);
                    s.Cards[i].anchoredPosition += new Vector2(Random.Range(-1f, 1f) * shake * u * 0.03f, -sink + Random.Range(-1f, 1f) * shake * u * 0.02f);
                    if (under > 0f && under < 1f && Random.value < 0.6f)
                        Emit(new Vector2(s.Homes[i].x + Random.Range(-0.5f, 0.5f) * s.W, pool.y), FxSprites.Dot, new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(0.7f, 2f)) * u, 0.5f, u * Random.Range(0.06f, 0.14f), foam, deep, -u * 5f, 0f, 0f);
                }
                if (t > 0.86f && Random.value < 0.5f) // the last bubbles
                    Emit(pool + new Vector2(Random.Range(-0.7f, 0.7f) * s.Half, 0f), FxSprites.Ring, new Vector2(Random.Range(-20f, 20f), u * Random.Range(0.4f, 1f)), 0.7f, u * Random.Range(0.1f, 0.2f), foam, deep, 0f, 0f, 60f);
            });
        }

        // From the Deep: giant tentacles heave in over every edge of the screen, writhing, while bubbles stream up.
        private IEnumerator KrakenSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var sea = Layered(root, FxSprites.Dot, Color.clear, new Vector2(hw * 3.2f, hh * 2.4f), new Vector2(0f, -hh));
            var arms = new List<(Image img, Vector2 home, Vector2 inward, float turn, float phase, float flip, float size)>();
            void Add(float x, float y, float angle, float size, float flip)
            {
                float a = (angle + 90f) * Mathf.Deg2Rad;
                Vector2 inward = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var img = Layered(root, BurnArt.Tentacle(0), Color.white, Vector2.one * size * hh, Vector2.zero);
                arms.Add((img, new Vector2(x * hw, y * hh) + inward * size * hh * 0.42f, inward, angle, Random.value * 6f, flip, size * hh));
            }
            foreach (int side in new[] { -1, 1 })
            {
                Add(side * 0.93f, -1.04f, side * 12f, 1.75f, -side);
                Add(side * 0.56f, -1.06f, side * -4f, 1.25f, side);
                Add(side * 1.03f, 0.1f, side * 82f, 1.15f, side);
                Add(side * 0.8f, 1.06f, side * 160f, 1.2f, side);
                Add(side * 0.36f, 1.08f, side * 184f, 0.8f, -side);
            }
            AudioManager.Play(Sfx.Splash, 0.6f);
            AudioManager.Play(Sfx.Roar, 0.35f);
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float gone = Mathf.Clamp01((time - 2.15f) / 0.45f);
                for (int i = 0; i < arms.Count; i++)
                {
                    var a = arms[i];
                    float come = Tween.EaseOutCubic(Mathf.Clamp01((time - (i % 5) * 0.07f) / 0.55f)) - gone * gone;
                    float curl = 0.5f + 0.42f * Mathf.Sin(time * 3.6f + a.phase);
                    a.img.sprite = BurnArt.Tentacle(Mathf.RoundToInt(curl * (ThemeArt.ArmFrames - 1)));
                    a.img.rectTransform.anchoredPosition = a.home - a.inward * (a.size * (1f - come));
                    a.img.rectTransform.localEulerAngles = new Vector3(0f, 0f, a.turn + 7f * Mathf.Sin(time * 2.4f + a.phase));
                    a.img.rectTransform.localScale = new Vector3(a.flip, 1f, 1f);
                }
                sea.color = new Color(0.08f, 0.6f, 0.62f, 0.45f * Mathf.Clamp01(time * 3f) * (1f - gone));
                if (time < 2.2f)
                    Emit(new Vector2(Random.Range(-1f, 1f) * hw, -hh), Random.value < 0.6f ? FxSprites.Ring : FxSprites.Dot, new Vector2(Random.Range(-40f, 40f), Random.Range(350f, 900f)) * k, 1.3f, Random.Range(18f, 60f) * k, new Color(0.8f, 1f, 0.96f, 0.85f), new Color(0.2f, 0.8f, 0.8f, 0f), 60f, 0f, 90f);
                yield return null;
            }
            foreach (var a in arms) if (a.img != null) Destroy(a.img.gameObject);
            if (sea != null) Destroy(sea.gameObject);
        }
    }
}
