using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The burns and wins of Sunset Drive, Vapor Dream, Momo Pop and Crimson Clan.
    public partial class TableFx
    {
        private static readonly Color NeonPink = new Color(1f, 0.25f, 0.65f), NeonCyan = new Color(0.25f, 0.95f, 1f), NeonMint = new Color(0.4f, 1f, 0.7f);

        // Night Drive: a striped sun rises behind the pile and the cards race off down the road into it, neon lines streaking past.
        private IEnumerator DriveShow(Show s)
        {
            float u = s.H;
            Vector2 vp = s.C + new Vector2(0f, u * 0.95f);
            var sun = s.Prop(BurnArt.RetroSun, Color.clear, Vector2.one * (u * 2.2f), vp);
            var road = s.Prop(FxSprites.Dot, Color.clear, new Vector2(s.Half * 3f, u * 0.5f), s.C - new Vector2(0f, u * 0.55f));
            sun.transform.SetAsFirstSibling();
            road.transform.SetAsFirstSibling();
            AudioManager.Play(Sfx.Whoosh, 0.7f);
            bool arrived = false;
            yield return Act(s, 1.5f, t =>
            {
                float rise = Mathf.Clamp01(UIMotion.BackOut(Part(t, 0f, 0.25f))), gone = 1f - Part(t, 0.85f, 1f);
                sun.color = new Color(1f, 1f, 1f, rise * gone);
                sun.rectTransform.anchoredPosition = vp - new Vector2(0f, (1f - rise) * u * 0.6f);
                road.color = new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, 0.35f * Part(t, 0f, 0.2f) * gone);
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, 0.2f + 0.06f * i, 0.8f + 0.04f * i), go = k * k, small = 1f - 0.92f * go;
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i], vp, go);
                    s.Cards[i].localScale = new Vector3(small, small * (1f - 0.25f * Mathf.Sin(k * Mathf.PI)), 1f);
                    s.Fades[i].alpha = 1f - Part(k, 0.75f, 1f);
                }
                if (t > 0.18f && t < 0.85f)
                    for (int n = 0; n < 2; n++)
                    {
                        float side = Random.value < 0.5f ? -1f : 1f;
                        Vector2 from = vp + new Vector2(side * Random.Range(0.1f, 0.6f) * u, -Random.Range(0.1f, 0.9f) * u);
                        Color c = Random.value < 0.5f ? NeonPink : NeonCyan;
                        Emit(from, FxSprites.Streak, new Vector2(side * u * Random.Range(5f, 9f), 0f), 0.35f, u * Random.Range(0.4f, 0.8f), c, Clear(c), 0f, 0f, 0f);
                    }
                if (!arrived && t > 0.8f)
                {
                    arrived = true;
                    Ripple(vp, NeonPink);
                    AudioManager.Play(Sfx.Laser, 0.4f);
                    Spray(vp, FxSprites.Sparkle, NeonCyan, 14, u * 3f, u * 0.2f);
                }
            });
        }

        // Glitch Out: the cards stutter and tear, glitch bars roll over them, then they switch off like an old TV.
        private IEnumerator GlitchShow(Show s)
        {
            float u = s.H;
            var bars = new List<Image>();
            for (int i = 0; i < 4; i++) bars.Add(s.Prop(null, Color.clear, new Vector2(s.Half * 2.6f, u * Random.Range(0.06f, 0.16f)), s.C));
            AudioManager.Play(Sfx.Laser, 0.45f);
            var jitter = new float[s.N];
            float next = 0f;
            bool popped = false;
            yield return Act(s, 1.3f, t =>
            {
                if (t >= next)
                {
                    next = t + 0.06f;
                    for (int i = 0; i < s.N; i++) jitter[i] = Random.value < 0.6f ? Random.Range(-0.18f, 0.18f) * s.W : 0f;
                    if (t < 0.6f && Random.value < 0.3f) AudioManager.Play(Sfx.Pew, 0.15f);
                }
                for (int b = 0; b < bars.Count; b++)
                {
                    float y = Mathf.Repeat(t * (1.5f + b * 0.7f) + b * 0.31f, 1f);
                    bars[b].rectTransform.anchoredPosition = s.C + new Vector2(Mathf.Sin(t * 40f + b) * u * 0.1f, (y - 0.5f) * u * 1.6f);
                    Color c = b % 2 == 0 ? NeonPink : NeonCyan;
                    bars[b].color = new Color(c.r, c.g, c.b, 0.45f * Part(t, 0f, 0.1f) * (1f - Part(t, 0.75f, 0.9f)));
                }
                float off = Part(t, 0.55f, 0.85f); // flat, then a dot, then gone
                for (int i = 0; i < s.N; i++)
                {
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(jitter[i] * (1f - off), 0f);
                    float squash = off < 0.5f ? 1f - off * 1.9f : 0.05f, thin = off < 0.5f ? 1f : 1f - (off - 0.5f) * 2f;
                    s.Cards[i].localScale = new Vector3(Mathf.Max(0.02f, thin) * (1f + 0.15f * off), Mathf.Max(0.03f, squash), 1f);
                    s.Fades[i].alpha = (t < 0.55f && Random.value < 0.12f ? 0.4f : 1f) * (1f - Part(t, 0.85f, 0.95f));
                    if (t < 0.85f && Random.value < 0.35f)
                    {
                        Color c = Random.value < 0.33f ? NeonPink : Random.value < 0.5f ? NeonCyan : NeonMint;
                        Emit(s.Cards[i].anchoredPosition + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, Random.Range(-0.5f, 0.5f) * u * (1f - off)), null,
                            new Vector2(Random.Range(-1f, 1f) * u * 1.2f, Random.Range(-0.3f, 0.6f) * u), 0.5f, u * Random.Range(0.06f, 0.12f), c, Clear(c), 0f, 0f, 0f);
                    }
                }
                if (!popped && t > 0.85f)
                {
                    popped = true;
                    AudioManager.Play(Sfx.Pop, 0.4f);
                    foreach (var h in s.Homes) Spray(h, FxSprites.Sparkle, NeonCyan, 6, u * 2f, u * 0.18f);
                }
            });
        }

        // Heart Pop: Momo pops up, winks, and blows hearts at the cards, which burst into hearts and petals.
        private IEnumerator HeartShow(Show s)
        {
            float u = s.H;
            Vector2 home = s.C + new Vector2(0f, u * 1.1f);
            var girl = s.Prop(BurnArt.Chibi, Color.white, Vector2.one * (u * 1.3f), home);
            girl.rectTransform.localScale = Vector3.zero;
            Color pink = new Color(1f, 0.5f, 0.78f), deep = new Color(1f, 0.25f, 0.5f);
            AudioManager.Play(Sfx.Pop, 0.5f);
            AudioManager.PlayNote(12, 0.3f);
            bool winked = false, opened = false, sent = false;
            var popped = new bool[s.N];
            yield return Act(s, 1.6f, t =>
            {
                float pop = UIMotion.BackOut(Part(t, 0f, 0.18f)), leave = Part(t, 0.85f, 1f);
                girl.rectTransform.localScale = Vector3.one * (pop * (1f - leave));
                girl.rectTransform.anchoredPosition = home + new Vector2(0f, Mathf.Sin(t * 18f) * u * 0.03f);
                girl.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 9f) * 6f);
                if (!winked && t > 0.28f) { winked = true; girl.sprite = BurnArt.ChibiWink; AudioManager.PlayNote(16, 0.3f); }
                if (!opened && t > 0.5f) { opened = true; girl.sprite = BurnArt.Chibi; }
                if (!sent && t > 0.3f)
                {
                    sent = true;
                    for (int i = 0; i < s.N; i++)
                        for (int k = 0; k < 4; k++)
                            Emit(home + new Vector2(u * 0.1f, -u * 0.2f), FxSprites.Heart, (s.Homes[i] - home) / 0.3f + Random.insideUnitCircle * u * 0.6f, 0.32f,
                                u * Random.Range(0.18f, 0.28f), deep, Clear(pink), 0f, 0f, 0f);
                }
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, 0.55f + 0.05f * i, 0.75f + 0.05f * i);
                    float swell = k < 0.4f ? 1f + 0.3f * (k / 0.4f) : 1.3f * (1f - (k - 0.4f) / 0.6f);
                    s.Cards[i].localScale = Vector3.one * Mathf.Max(0f, swell);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 30f + i) * 6f * k);
                    if (!popped[i] && k >= 0.6f)
                    {
                        popped[i] = true;
                        AudioManager.Play(Sfx.Pop, 0.35f);
                        AudioManager.PlayNote(12 + i * 4, 0.2f);
                        Spray(s.Homes[i], FxSprites.Heart, pink, 8, u * 2.4f, u * 0.2f, 0.9f, 120f);
                        Spray(s.Homes[i], FxSprites.Petal, Color.white, 8, u * 2f, u * 0.16f, 1f, -150f);
                        Ripple(s.Homes[i], pink);
                    }
                }
            });
        }

        // Katana: a blade flashes across the row in a swirl of red petals, and the cards fall apart along the cut.
        private IEnumerator KatanaShow(Show s)
        {
            float u = s.H, length = s.Half * 2f + u * 1.6f;
            var sword = s.Prop(BurnArt.Katana, Color.white, Vector2.one * (u * 2.6f), s.C);
            Vector2 way = new Vector2(Mathf.Cos(7f * Mathf.Deg2Rad), Mathf.Sin(7f * Mathf.Deg2Rad));
            AudioManager.Play(Sfx.Whoosh, 0.6f);
            yield return Act(s, 0.35f, t =>
            {
                float go = Tween.EaseOutCubic(t);
                sword.rectTransform.anchoredPosition = s.C + way * (length * (go - 0.5f)) + new Vector2(0f, u * 0.15f);
                sword.rectTransform.localEulerAngles = new Vector3(0f, 0f, -38f - go * 20f); // the drawing points up and right: turn it along the cut
                sword.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.7f, 1f));
                Emit(sword.rectTransform.anchoredPosition, FxSprites.Petal, Random.insideUnitCircle * u * 1.5f, 0.6f, u * 0.14f, new Color(1f, 0.3f, 0.36f), new Color(0.5f, 0f, 0.05f, 0f), -80f, 200f, 60f);
            });
            if (s.Root == null) yield break;
            Destroy(sword.gameObject);
            yield return SliceShow(s);
        }

        // Horizon Rush: a huge striped sun climbs behind the banner while grid lines race towards you.
        private IEnumerator SunsetSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var sun = Layered(root, BurnArt.RetroSun, Color.clear, Vector2.one * hw * 1.1f, middle);
            var lines = new List<Image>();
            for (int i = 0; i < 9; i++) lines.Add(Layered(root, null, Color.clear, new Vector2(hw * 2f, 5f * k), middle));
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float rise = Mathf.Clamp01(UIMotion.BackOut(Mathf.Clamp01(time / 0.7f))), gone = 1f - Mathf.Clamp01((time - 2.2f) / 0.4f);
                sun.rectTransform.anchoredPosition = middle + new Vector2(0f, Mathf.Lerp(-hh * 0.9f, hh * 0.05f, rise));
                sun.color = new Color(1f, 1f, 1f, rise * gone);
                for (int i = 0; i < lines.Count; i++)
                {
                    float f = Mathf.Repeat(time * 0.9f + i / (float)lines.Count, 1f), y = middle.y - hh * 0.15f - f * f * hh * 0.95f;
                    lines[i].rectTransform.anchoredPosition = new Vector2(0f, y);
                    lines[i].rectTransform.sizeDelta = new Vector2(hw * 2f, (2f + f * 9f) * k);
                    lines[i].color = new Color(NeonCyan.r, NeonCyan.g, NeonCyan.b, 0.8f * f * rise * gone);
                }
                if (Random.value < 0.5f)
                {
                    float side = Random.value < 0.5f ? -1f : 1f;
                    Color c = Random.value < 0.5f ? NeonPink : NeonCyan;
                    Emit(middle + new Vector2(side * Random.Range(0.05f, 0.3f) * hw, -Random.Range(0.1f, 0.7f) * hh), FxSprites.Streak, new Vector2(side * Random.Range(1400f, 2200f) * k, 0f), 0.5f, Random.Range(140f, 260f) * k, c, Clear(c), 0f, 0f, 0f);
                }
                yield return null;
            }
            if (sun != null) Destroy(sun.gameObject);
            foreach (var l in lines) if (l != null) Destroy(l.gameObject);
        }

        // Dreamwave: pastel glitch bars sweep the screen and pixels pour out of them.
        private IEnumerator VaporSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var bars = new List<Image>();
            for (int i = 0; i < 6; i++) bars.Add(Layered(root, null, Color.clear, new Vector2(hw * 2.2f, Random.Range(18f, 60f) * k), middle));
            Color[] tints = { NeonPink, NeonCyan, NeonMint, new Color(0.75f, 0.5f, 1f) };
            AudioManager.Play(Sfx.Laser, 0.35f);
            float time = 0f;
            while (root != null && time < 2.4f)
            {
                time += Time.unscaledDeltaTime;
                float gone = 1f - Mathf.Clamp01((time - 2f) / 0.4f);
                for (int i = 0; i < bars.Count; i++)
                {
                    float y = Mathf.Repeat(time * (0.35f + i * 0.13f) + i * 0.29f, 1f);
                    bars[i].rectTransform.anchoredPosition = new Vector2(Mathf.Sin(time * 30f + i) * 18f * k, Mathf.Lerp(hh, -hh, y));
                    Color c = tints[i % tints.Length];
                    bars[i].color = new Color(c.r, c.g, c.b, 0.32f * gone * Mathf.Clamp01(time * 4f));
                    if (Random.value < 0.25f)
                        Emit(bars[i].rectTransform.anchoredPosition + new Vector2(Random.Range(-hw, hw), 0f), null, new Vector2(Random.Range(-200f, 200f), Random.Range(-300f, 100f)) * k, 0.9f,
                            Random.Range(14f, 30f) * k, c, Clear(c), -200f, 0f, 0f);
                }
                yield return null;
            }
            foreach (var b in bars) if (b != null) Destroy(b.gameObject);
        }

        // Oni Rising: red lanterns float up into the dark while petals and embers drift down.
        private IEnumerator OniSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var lanterns = new List<(Image img, float x, float start, float speed, float size)>();
            for (int i = 0; i < 10; i++)
            {
                float size = Random.Range(90f, 170f) * k;
                lanterns.Add((Layered(root, BurnArt.Lantern, Color.clear, Vector2.one * size, middle), Random.Range(-0.95f, 0.95f) * hw, i * 0.16f, Random.Range(0.55f, 0.85f), size));
            }
            AudioManager.Play(Sfx.Dread, 0.3f);
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float gone = 1f - Mathf.Clamp01((time - 2.2f) / 0.4f);
                foreach (var l in lanterns)
                {
                    float t = Mathf.Max(0f, time - l.start);
                    l.img.rectTransform.anchoredPosition = new Vector2(l.x + Mathf.Sin(t * 2f + l.x) * 20f * k, -hh - l.size + t * l.speed * hh * 1.1f);
                    l.img.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 2.4f + l.x) * 6f);
                    l.img.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f) * gone);
                }
                if (Random.value < 0.6f)
                    Emit(new Vector2(Random.Range(-hw, hw), hh + 30f), FxSprites.Petal, new Vector2(Random.Range(-80f, 40f), Random.Range(-240f, -120f)) * k, 2.2f, Random.Range(26f, 46f) * k,
                        new Color(0.85f, 0.12f, 0.2f), new Color(0.4f, 0f, 0.05f, 0f), 0f, 160f, 70f);
                if (Random.value < 0.4f)
                    Emit(new Vector2(Random.Range(-hw, hw), -hh), FxSprites.Dot, new Vector2(Random.Range(-40f, 40f), Random.Range(120f, 320f)) * k, 1.4f, Random.Range(10f, 20f) * k,
                        new Color(1f, 0.75f, 0.3f), new Color(1f, 0.2f, 0.05f, 0f), 30f, 0f, 60f);
                yield return null;
            }
            foreach (var l in lanterns) if (l.img != null) Destroy(l.img.gameObject);
        }
    }
}
