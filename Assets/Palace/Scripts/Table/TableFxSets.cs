using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The burns and wins of Grand Illusion, Clockwork, Downpour and Azure Veins, and Crimson Clan's katana.
    public partial class TableFx
    {
        // Katana: the sword waits with light running up its edge, then one fast cut through the whole row. A beat of nothing... and the cards slide apart along the cut.
        private IEnumerator KatanaShow(Show s)
        {
            float u = s.H, tilt = Mathf.Min(13f, Mathf.Atan2(u * 0.3f, s.Half) * Mathf.Rad2Deg);
            Vector2 way = new Vector2(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad));
            float size = u * 2.35f, reach = size * 0.5f, length = s.Half * 2f + u * 0.9f;
            const int ghosts = 9;
            var blur = new List<Image>();
            for (int i = 0; i < ghosts; i++) blur.Add(s.Prop(BurnArt.Katana, Color.clear, Vector2.one * size, s.C));
            var line = s.Prop(FxSprites.Streak, Color.clear, new Vector2(length * 1.15f, u * 0.5f), s.C);
            line.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
            var sword = s.Prop(BurnArt.Katana, Color.clear, Vector2.one * size, s.C);

            // g: 0 = raised on the left, 1 = through to the right. A point near the end of the blade follows the cut; the hands swing round behind it.
            void Pose(Image img, float g, float wind)
            {
                float angle = Mathf.LerpUnclamped(128f, 38f, g) + wind;
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                img.rectTransform.anchoredPosition = s.C + way * (length * (g - 0.5f)) - dir * reach;
                img.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle - 45f); // the drawing points up and right
            }

            yield return Act(s, 0.42f, t =>
            {
                float draw = Tween.EaseOutCubic(Part(t, 0f, 0.55f));
                Pose(sword, -0.04f, 16f * Part(t, 0.45f, 1f) + (1f - draw) * 20f);
                sword.color = new Color(1f, 1f, 1f, draw);
                float k = Part(t, 0.35f, 0.95f);
                if (k <= 0f || k >= 1f) return;
                float a = (sword.rectTransform.localEulerAngles.z + 45f) * Mathf.Deg2Rad;
                Emit(sword.rectTransform.anchoredPosition + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (size * Mathf.Lerp(-0.26f, 0.62f, k)), FxSprites.Sparkle, Vector2.zero, 0.16f, u * 0.3f, Color.white, new Color(0.8f, 0.9f, 1f, 0f), 0f, 0f, 0f);
            });
            if (s.Root == null) yield break;

            AudioManager.Play(Sfx.Slash, 0.9f);
            AudioManager.Play(Sfx.Whoosh, 0.5f);
            yield return Act(s, 0.2f, t =>
            {
                float g = Mathf.Lerp(-0.04f, 1.04f, t * t * (3f - 2f * t));
                Pose(sword, g, 16f * (1f - Part(t, 0f, 0.3f)));
                for (int i = 0; i < ghosts; i++)
                {
                    float back = (i + 1) * 0.035f * Mathf.Sin(t * Mathf.PI);
                    Pose(blur[i], g - back, 0f);
                    blur[i].color = new Color(0.85f, 0.92f, 1f, 0.42f * (1f - i / (float)ghosts) * Mathf.Sin(t * Mathf.PI));
                }
                line.rectTransform.localScale = new Vector3(Mathf.Max(0.01f, g), 1f, 1f);
                line.rectTransform.anchoredPosition = s.C + way * (length * 0.5f * (g - 1f));
                line.color = new Color(1f, 1f, 1f, 0.95f);
            });
            if (s.Root == null) yield break;
            foreach (var b in blur) b.gameObject.SetActive(false);
            line.rectTransform.anchoredPosition = s.C;

            var halves = new List<(RectTransform rt, CanvasGroup fade, Vector2 from, bool top, float delay)>();
            for (int i = 0; i < s.N; i++)
            {
                float delay = s.Half > 0f ? (s.Homes[i].x - s.C.x + s.Half) / (s.Half * 2f) * 0.16f : 0f;
                foreach (bool top in new[] { true, false })
                {
                    var (rt, fade) = HalfCard(s, i, tilt, top);
                    halves.Add((rt, fade, rt.anchoredPosition, top, delay));
                }
                s.Cards[i].gameObject.SetActive(false);
            }
            sword.transform.SetAsLastSibling();
            line.transform.SetAsLastSibling();

            // Nothing moves but the sword, flicked clean and lowered.
            yield return Act(s, 0.3f, t =>
            {
                Pose(sword, 1.04f + 0.03f * t, -14f * Tween.EaseOutCubic(t));
                sword.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.55f, 1f));
                line.color = new Color(1f, 1f, 1f, 0.95f * (1f - t));
                line.rectTransform.localScale = new Vector3(1f, 1f - 0.75f * t, 1f);
            });
            if (s.Root == null) yield break;

            AudioManager.Play(Sfx.CardPlay, 0.6f);
            foreach (Vector2 home in s.Homes)
                for (int k = 0; k < 4; k++)
                    Emit(home + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, Random.Range(-0.1f, 0.3f) * u), FxSprites.Petal, new Vector2(Random.Range(-120f, 160f), Random.Range(30f, 170f)), Random.Range(0.9f, 1.4f),
                        u * Random.Range(0.09f, 0.15f), new Color(1f, 0.32f, 0.4f), new Color(0.5f, 0f, 0.05f, 0f), -110f, 200f, 90f);
            yield return Act(s, 1.0f, t =>
            {
                foreach (var h in halves)
                {
                    float k = Mathf.Clamp01((t - h.delay) / 0.84f), slip = Part(k, 0f, 0.42f), fall = Part(k, 0.3f, 1f);
                    Vector2 slide = h.top ? -way * (u * 0.17f * slip * slip) : Vector2.zero;                        // the top slips down the slope of the cut
                    Vector2 drop = new Vector2(h.top ? -u * 0.25f * fall : u * 0.12f * fall, -u * (h.top ? 1.15f : 1.35f) * fall * fall);
                    h.rt.anchoredPosition = h.from + slide + drop;
                    h.rt.localEulerAngles = new Vector3(0f, 0f, tilt + (h.top ? 34f : -22f) * fall * fall);
                    h.fade.alpha = 1f - Part(k, 0.68f, 1f);
                }
            });
        }

        // One half of a card, cut along the line through the middle of the row. Its pivot is on the cut.
        private (RectTransform, CanvasGroup) HalfCard(Show s, int i, float tilt, bool top)
        {
            Vector2 home = s.Homes[i], cut = new Vector2(home.x, s.C.y + Mathf.Tan(tilt * Mathf.Deg2Rad) * (home.x - s.C.x));
            float big = s.H * 1.6f;
            var img = UIBuild.Image("Half", s.Root, null, Color.white, new Vector2(big, big), cut);
            img.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, top ? 0f : 1f);
            rt.anchoredPosition = cut;
            rt.localEulerAngles = new Vector3(0f, 0f, tilt);
            CardView card = table != null ? CardFactory.Spawn(table.CardPrefab, table.CardTheme, img.transform) : CardFactory.Spawn(null, ownCards, img.transform);
            card.SetInteractable(false);
            card.ShowCard(s.Faces[i], true);
            var ct = (RectTransform)card.transform;
            ct.anchorMin = ct.anchorMax = new Vector2(0.5f, top ? 0f : 1f);
            ct.pivot = new Vector2(0.5f, 0.5f);
            ct.anchoredPosition = Quaternion.Euler(0f, 0f, -tilt) * (home - cut);
            ct.localEulerAngles = new Vector3(0f, 0f, -tilt);
            ct.localScale = Vector3.one * s.Scale;
            return (rt, img.gameObject.AddComponent<CanvasGroup>());
        }

        // Vanishing Act: a top hat slides in, the cards leap up and spiral down into it, a tap of the wand, and out pops a rabbit.
        private IEnumerator HatShow(Show s)
        {
            float u = s.H, size = u * 1.75f;
            Vector2 hatAt = s.C + new Vector2(0f, -u * 0.35f), mouth = hatAt + new Vector2(0f, size * 0.2f);
            var back = s.Prop(BurnArt.HatBack, Color.white, Vector2.one * size, hatAt);
            back.transform.SetAsFirstSibling();
            var rabbit = s.Prop(BurnArt.Rabbit, Color.clear, Vector2.one * (size * 0.82f), hatAt);
            var front = s.Prop(BurnArt.HatFront, Color.white, Vector2.one * size, hatAt);
            var wand = s.Prop(BurnArt.Wand, Color.clear, Vector2.one * (u * 1.0f), hatAt);
            Color violet = new Color(0.78f, 0.45f, 1f), gold = new Color(1f, 0.85f, 0.4f);
            void Hat(Vector2 at, float sx, float sy)
            {
                back.rectTransform.anchoredPosition = front.rectTransform.anchoredPosition = at;
                back.rectTransform.localScale = front.rectTransform.localScale = new Vector3(sx, sy, 1f);
            }
            AudioManager.Play(Sfx.Whoosh, 0.5f);
            int gone = 0;
            yield return Act(s, 1.15f, t =>
            {
                float come = Mathf.Clamp01(UIMotion.BackOut(Part(t, 0f, 0.25f)) * 0.95f + 0.05f * Part(t, 0.2f, 0.25f)), gulp = 0f;
                for (int i = 0; i < s.N; i++)
                {
                    float lift = Tween.EaseOutCubic(Part(t, 0.02f, 0.3f)), start = 0.3f + 0.4f * i / Mathf.Max(1, s.N), k = Part(t, start, start + 0.28f);
                    float side = i - (s.N - 1) * 0.5f;
                    Vector2 high = s.C + new Vector2(side * s.W * 0.75f, u * (0.92f - 0.04f * side * side));
                    Vector2 at = Vector2.Lerp(s.Homes[i], high, lift);
                    float swirl = (1f - k) * u * 0.55f * Mathf.Sin(k * Mathf.PI), turn = k * Mathf.PI * 3f + i;
                    at = Vector2.Lerp(at, mouth, k * k) + new Vector2(Mathf.Cos(turn) * swirl, Mathf.Sin(turn) * swirl * 0.4f);
                    s.Cards[i].anchoredPosition = at;
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, side * -7f * lift + k * 400f);
                    s.Cards[i].localScale = Vector3.one * (1f - 0.82f * k * k);
                    s.Fades[i].alpha = 1f - Part(k, 0.9f, 1f);
                    if (k > 0f && k < 1f) Emit(at, FxSprites.Sparkle, Random.insideUnitCircle * 60f, 0.45f, u * 0.2f, Random.value < 0.5f ? violet : gold, Clear(violet), 0f, 200f, 0f);
                    if (k >= 1f && i >= gone) { gone = i + 1; AudioManager.Play(Sfx.Pop, 0.3f); }
                    gulp = Mathf.Max(gulp, Mathf.Sin(Part(t, start + 0.24f, start + 0.36f) * Mathf.PI));
                }
                Hat(hatAt - new Vector2(0f, (1f - come) * u * 1.3f), 1f + 0.09f * gulp, 1f - 0.08f * gulp);
                front.color = back.color = new Color(1f, 1f, 1f, Part(t, 0f, 0.12f));
            });
            if (s.Root == null) yield break;

            bool tapped = false;
            yield return Act(s, 0.95f, t =>
            {
                float swing = Part(t, 0f, 0.26f), away = Part(t, 0.32f, 0.5f), up = UIMotion.BackOut(Part(t, 0.28f, 0.5f)), end = Part(t, 0.84f, 1f);
                wand.color = new Color(1f, 1f, 1f, Mathf.Clamp01(swing * 5f) * (1f - away));
                wand.rectTransform.anchoredPosition = mouth + new Vector2(u * (0.75f - 0.1f * swing), u * (0.62f - 0.42f * Mathf.Sin(swing * Mathf.PI * 0.5f)) + u * 0.4f * away);
                wand.rectTransform.localEulerAngles = new Vector3(0f, 0f, 60f + 55f * swing - 50f * away);
                if (!tapped && swing >= 1f)
                {
                    tapped = true;
                    AudioManager.Play(Sfx.Boing, 0.5f);
                    for (int i = 0; i < 10; i++) Emit(mouth, FxSprites.Puff, new Vector2(Random.Range(-1f, 1f) * u * 1.3f, Random.Range(0.1f, 1f) * u), 0.7f, u * Random.Range(0.4f, 0.75f), new Color(0.88f, 0.76f, 1f, 0.75f), new Color(0.6f, 0.4f, 0.9f, 0f), 60f, 40f, 0f);
                    Spray(mouth, FxSprites.Star, gold, 14, u * 3.2f, u * 0.2f, 0.8f);
                    Spray(mouth, FxSprites.Sparkle, violet, 12, u * 2.4f, u * 0.3f);
                    Ripple(mouth, s.Look.Ripple);
                }
                float squash = 0.13f * Mathf.Sin(Part(t, 0.26f, 0.42f) * Mathf.PI), shut = 1f - end * end;
                Hat(hatAt, (1f + squash) * shut, (1f - squash) * shut);
                rabbit.rectTransform.anchoredPosition = hatAt + new Vector2(0f, size * Mathf.LerpUnclamped(-0.12f, 0.5f, up) * shut);
                rabbit.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 26f) * 5f * up);
                rabbit.rectTransform.localScale = Vector3.one * shut;
                rabbit.color = up > 0.02f ? Color.white : Color.clear;
            });
            if (s.Root != null) Spray(hatAt, FxSprites.Sparkle, gold, 14, u * 2.4f, u * 0.24f);
        }

        // Cog Crusher: two huge cogs roll together at the end of the row and drag the cards in between their teeth, in a shower of sparks and steam.
        private IEnumerator CogShow(Show s)
        {
            float u = s.H, size = u * 1.9f, turn = 0f;
            Vector2 nip = s.C + new Vector2(s.Half + u * 0.35f, 0f);
            float apart = size * 0.415f; // the drawing's cogs reach 0.83 of the way out: just meshing
            var top = s.Prop(BurnArt.BigCog, Color.white, Vector2.one * size, nip);
            var bottom = s.Prop(BurnArt.BigCog, new Color(0.86f, 0.74f, 0.66f), Vector2.one * size, nip);
            AudioManager.Play(Sfx.Kick, 0.6f);
            var eaten = new bool[s.N];
            float whole = 0.55f + 0.28f * s.N, clank = 0f;
            yield return Act(s, Mathf.Min(1.9f, whole + 0.35f), t =>
            {
                float come = UIMotion.BackOut(Part(t, 0f, 0.16f)), go = Part(t, 0.9f, 1f);
                turn += Time.unscaledDeltaTime * (150f + 90f * Part(t, 0.1f, 0.3f));
                Vector2 off = new Vector2(0f, apart + (1f - come) * u * 2.2f + go * go * u * 2.4f), shake = Random.insideUnitCircle * (u * 0.012f * Part(t, 0.15f, 0.2f) * (1f - go));
                top.rectTransform.anchoredPosition = nip + off + shake;
                bottom.rectTransform.anchoredPosition = nip - off + shake;
                top.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn);
                bottom.rectTransform.localEulerAngles = new Vector3(0f, 0f, -turn + 360f / 14f * 0.5f);
                top.color = new Color(1f, 1f, 1f, 1f - go);
                bottom.color = new Color(0.86f, 0.74f, 0.66f, 1f - go);
                float pull = Part(t, 0.18f, 0.86f) * (s.Half * 2f + u * 0.45f);
                for (int i = 0; i < s.N; i++)
                {
                    if (eaten[i]) continue;
                    Vector2 at = s.Homes[i] + new Vector2(pull, 0f);
                    float near = Part(at.x, nip.x - s.W * 0.95f, nip.x - s.W * 0.1f);
                    s.Cards[i].anchoredPosition = at + new Vector2(0f, near > 0f ? Random.Range(-1f, 1f) * u * 0.02f : 0f);
                    s.Cards[i].localScale = new Vector3(1f - 0.25f * near, Mathf.Max(0.1f, 1f - 0.9f * near), 1f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, near * Mathf.Sin(t * 90f) * 4f);
                    if (near > 0f && Random.value < 0.75f)
                        Emit(nip + new Vector2(-u * 0.12f, 0f), FxSprites.Sparkle, new Vector2(Random.Range(-3.4f, -0.6f), Random.Range(-1.7f, 2.1f)) * u, 0.4f, u * 0.17f, new Color(1f, 0.93f, 0.6f), new Color(1f, 0.4f, 0.05f, 0f), -700f, 0f, 0f);
                    if (near < 1f) continue;
                    eaten[i] = true;
                    AudioManager.Play(Sfx.Crack, 0.55f);
                    s.Cards[i].anchoredPosition = nip + new Vector2(u * 0.18f, 0f);
                    int first = pieces.Count;
                    Break(s, i, 4, 3, u * 0.9f, 420f, 0.8f);
                    for (int k = first; k < pieces.Count; k++) { pieces[k].Velocity += new Vector2(u * Random.Range(0.8f, 2.4f), 0f); pieces[k].Rt.localScale = Vector3.one * 0.6f; } // spat out the far side
                    foreach (int side in new[] { -1, 1 })
                        for (int k = 0; k < 4; k++)
                            Emit(nip + new Vector2(0f, side * u * 0.2f), FxSprites.Puff, new Vector2(Random.Range(-0.7f, 0.7f) * u, side * Random.Range(0.8f, 2f) * u), 0.75f, u * Random.Range(0.35f, 0.6f), new Color(0.95f, 0.95f, 0.97f, 0.6f), new Color(0.8f, 0.8f, 0.85f, 0f), 40f, 40f, 0f);
                }
                if (t > clank && t < 0.86f) { clank = t + 0.13f; AudioManager.Play(Sfx.Kick, 0.22f); }
            });
        }

        // Downpour: black clouds roll in and the rain hammers down; the cards soak through, sag, and run away in wet strips.
        private IEnumerator RainShow(Show s)
        {
            float u = s.H, wide = s.Half + u * 0.55f;
            Vector2 sky = s.C + new Vector2(0f, u * 1.35f);
            var clouds = new List<(Image img, Vector2 home, float phase)>();
            int many = Mathf.Clamp(Mathf.RoundToInt(wide / (u * 0.22f)), 7, 18);
            for (int i = 0; i < many; i++)
            {
                float x = ((i + 0.5f) / many * 2f - 1f) * wide;
                var home = sky + new Vector2(x, Random.Range(-0.12f, 0.2f) * u);
                clouds.Add((s.Prop(FxSprites.Puff, Color.clear, new Vector2(1.5f, 1.05f) * (u * Random.Range(0.75f, 1.05f)), home), home, Random.value * 6f));
            }
            var puddle = s.Prop(FxSprites.Dot, Color.clear, new Vector2(wide * 2.1f, u * 0.55f), s.C - new Vector2(0f, u * 0.62f));
            puddle.transform.SetAsFirstSibling();
            var wet = new List<Image>();
            for (int i = 0; i < s.N; i++) wet.Add(UIBuild.Image("Wet", s.Cards[i], null, Color.clear, new Vector2(s.W, s.H), Vector2.zero));
            AudioManager.Play(Sfx.Whoosh, 0.4f);
            Color drop = new Color(0.8f, 0.93f, 1f, 0.95f), deep = new Color(0.35f, 0.62f, 0.95f, 0f);
            float owed = 0f;
            bool boomed = false, ran = false;
            yield return Act(s, 1.75f, t =>
            {
                float gather = Part(t, 0f, 0.18f), gone = Part(t, 0.86f, 1f), pour = Part(t, 0.12f, 0.24f) * (1f - Part(t, 0.82f, 0.95f));
                float glow = Mathf.Exp(-Mathf.Pow((t - 0.42f) / 0.05f, 2f));
                foreach (var c in clouds)
                {
                    c.img.rectTransform.anchoredPosition = c.home + new Vector2((1f - gather) * (c.home.x - s.C.x) * 0.9f + Mathf.Sin(t * 5f + c.phase) * u * 0.05f, 0f);
                    Color dark = Color.Lerp(new Color(0.16f, 0.2f, 0.3f), new Color(0.72f, 0.86f, 1f), glow * 0.85f);
                    c.img.color = new Color(dark.r, dark.g, dark.b, gather * (1f - gone));
                }
                puddle.color = new Color(0.3f, 0.58f, 0.9f, 0.55f * Part(t, 0.25f, 0.7f) * (1f - gone));
                puddle.rectTransform.localScale = new Vector3(0.4f + 0.6f * Part(t, 0.25f, 0.8f), 1f, 1f);
                owed += pour * Time.unscaledDeltaTime * 230f;
                for (; owed >= 1f; owed -= 1f)
                {
                    float x = Random.Range(-1f, 1f) * wide;
                    Emit(sky + new Vector2(x, Random.Range(-0.25f, 0.05f) * u), FxSprites.RainLine, new Vector2(-u * 0.75f, -u * 6.6f), 0.3f, u * Random.Range(0.35f, 0.6f), drop, new Color(0.7f, 0.88f, 1f, 0.5f), 0f, 0f, 0f, 0.99f);
                    if (Random.value < 0.4f) // splashes, off the cards and then off the wet table
                    {
                        Vector2 hit = s.C + new Vector2(Random.Range(-1f, 1f) * s.Half, (ran ? -0.55f : 0.45f) * u);
                        Emit(hit, FxSprites.Dot, new Vector2(Random.Range(-1f, 1f) * u, Random.Range(0.5f, 1.4f) * u), 0.32f, u * 0.09f, Color.white, deep, -u * 6f, 0f, 0f);
                    }
                    if (Random.value < 0.12f)
                        Emit(s.C + new Vector2(Random.Range(-1f, 1f) * wide * 0.85f, -u * Random.Range(0.52f, 0.74f)), FxSprites.Ring, Vector2.zero, 0.4f, u * 0.32f, new Color(0.8f, 0.94f, 1f, 0.8f), deep, 0f, 0f, 0f, 0.4f);
                }
                if (!boomed && t > 0.4f)
                {
                    boomed = true;
                    AudioManager.Play(Sfx.Thunder, 0.5f);
                }
                if (ran) return;
                float soak = Part(t, 0.2f, 0.58f), sag = soak * soak;
                for (int i = 0; i < s.N; i++)
                {
                    wet[i].color = new Color(0.12f, 0.27f, 0.5f, 0.5f * soak);
                    float lean = (i % 2 == 0 ? 1f : -1f) * 3f * sag;
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, lean + Mathf.Sin(t * 70f + i) * 1.2f * pour);
                    s.Cards[i].localScale = new Vector3(1f + 0.03f * sag, 1f - 0.05f * sag, 1f);
                    s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * 0.04f * sag);
                }
                if (t < 0.6f) return;
                ran = true;
                AudioManager.Play(Sfx.Splash, 0.7f);
                for (int i = 0; i < s.N; i++)
                {
                    int first = pieces.Count;
                    Break(s, i, 7, 1, u * 0.1f, 14f, 0.95f);
                    for (int k = first; k < pieces.Count; k++)
                    {
                        pieces[k].Velocity = new Vector2(Random.Range(-14f, 14f), -u * Random.Range(0.05f, 1.5f)); // each strip lets go in its own time
                        UIBuild.Image("Wet", pieces[k].Rt, null, new Color(0.12f, 0.27f, 0.5f, 0.5f), new Vector2(s.W, s.H), Vector2.zero);
                    }
                    for (int k = 0; k < 10; k++)
                        Emit(s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, Random.Range(-0.5f, 0.4f) * u), FxSprites.Dot, new Vector2(Random.Range(-40f, 40f), -Random.Range(0.4f, 1.6f) * u), 0.7f, u * Random.Range(0.08f, 0.16f), new Color(0.5f, 0.78f, 1f, 0.95f), deep, -u * 2f, 0f, 0f);
                }
            });
        }

        // Vein Surge: a blue heart beats behind the row, glowing veins spread across every card with it, and they burn away into rising light.
        private IEnumerator VeinShow(Show s)
        {
            float u = s.H, web = Mathf.Max(s.Half * 2.5f, u * 2.6f);
            Color blue = new Color(0.16f, 0.5f, 1f), pale = new Color(0.8f, 0.97f, 1f);
            var aura = s.Prop(FxSprites.Dot, Color.clear, new Vector2(s.Half * 3f, u * 2.4f), s.C);
            aura.transform.SetAsFirstSibling();
            var webs = new List<Image>();
            var darks = new List<Image>();
            for (int i = 0; i < s.N; i++)
            {
                darks.Add(UIBuild.Image("Dark", s.Cards[i], null, Color.clear, new Vector2(s.W, s.H) * 1.2f, Vector2.zero));
                webs.Add(UIBuild.Image("Veins", s.Cards[i], BurnArt.VeinWeb, Color.clear, Vector2.one * web, s.C - s.Homes[i])); // one web lying across the whole row
            }
            int beats = 0;
            yield return Act(s, 1.75f, t =>
            {
                // two heartbeats, each a lub and a dub
                float beat = 0f;
                foreach (float at in new[] { 0.10f, 0.19f, 0.36f, 0.45f }) if (t > at) beat = Mathf.Max(beat, Mathf.Exp(-(t - at) * 26f));
                if (beats < 4 && t > new[] { 0.10f, 0.19f, 0.36f, 0.45f }[beats])
                {
                    AudioManager.Play(Sfx.Kick, beats % 2 == 0 ? 0.55f : 0.35f);
                    if (beats++ % 2 == 0) Ripple(s.C, s.Look.Ripple);
                }
                float grow = 0.15f + 0.85f * Tween.EaseOutCubic(Part(t, 0.1f, 0.5f)), burn = Part(t, 0.55f, 0.95f), lit = Part(t, 0.08f, 0.2f);
                aura.color = new Color(blue.r, blue.g, blue.b, (0.25f + 0.55f * beat) * lit * (1f - Part(t, 0.85f, 1f)));
                aura.rectTransform.localScale = Vector3.one * (0.9f + 0.18f * beat);
                for (int i = 0; i < s.N; i++)
                {
                    Crop(s, i, 0f, burn); // eaten from the bottom up
                    Vector2 shift = new Vector2(0f, s.H * burn * 0.5f);
                    s.Cards[i].localScale = Vector3.one * (1f + 0.05f * beat);
                    darks[i].color = new Color(0.01f, 0.03f, 0.1f, 0.72f * Part(t, 0.12f, 0.5f));
                    webs[i].rectTransform.anchoredPosition = s.C - s.Homes[i] - shift;
                    webs[i].rectTransform.localScale = Vector3.one * grow;
                    webs[i].color = Color.Lerp(new Color(0.75f, 0.85f, 1f, lit), new Color(1f, 1f, 1f, lit), Mathf.Max(beat, burn));
                    if (burn > 0f && burn < 1f)
                    {
                        float edge = s.Homes[i].y - s.H * 0.5f + s.H * burn;
                        for (int k = 0; k < 2; k++)
                        {
                            var at = new Vector2(s.Homes[i].x + Random.Range(-0.5f, 0.5f) * s.W, edge);
                            bool spark = Random.value < 0.35f;
                            Emit(at, spark ? FxSprites.Sparkle : FxSprites.Dot, new Vector2(Random.Range(-50f, 50f), Random.Range(0.8f, 2.4f) * u), Random.Range(0.4f, 0.8f), u * (spark ? 0.24f : Random.Range(0.08f, 0.2f)), spark ? Color.white : pale, Clear(blue), 60f, spark ? 200f : 0f, 80f);
                        }
                    }
                }
            });
            if (s.Root != null) { Ripple(s.C, new Color(pale.r, pale.g, pale.b, 0.9f)); AudioManager.Play(Sfx.Whoosh, 0.4f); }
        }

        // The Grand Finale: velvet curtains sweep open on the winner, and trick cards wheel round the banner.
        private IEnumerator MagicSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var cards = new List<Image>();
            for (int i = 0; i < 16; i++) cards.Add(Layered(root, BurnArt.TrickCard, Color.clear, Vector2.one * 150f * k, middle));
            var left = Layered(root, BurnArt.Curtain, Color.white, new Vector2(hw * 1.15f, hh * 3.2f), Vector2.zero);
            var right = Layered(root, BurnArt.Curtain, Color.white, new Vector2(hw * 1.15f, hh * 3.2f), Vector2.zero);
            AudioManager.Play(Sfx.Whoosh, 0.6f);
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float open = Tween.EaseInOut(Mathf.Clamp01((time - 0.1f) / 0.75f)), gone = 1f - Mathf.Clamp01((time - 2.2f) / 0.4f);
                float at = Mathf.Lerp(hw * 0.52f, hw * 1.28f, open), thin = Mathf.Lerp(1f, 0.55f, open);
                left.rectTransform.anchoredPosition = new Vector2(-at, 0f);
                right.rectTransform.anchoredPosition = new Vector2(at, 0f);
                left.rectTransform.localScale = new Vector3(thin, 1f, 1f);
                right.rectTransform.localScale = new Vector3(-thin, 1f, 1f);
                left.color = right.color = new Color(1f, 1f, 1f, gone);
                for (int i = 0; i < cards.Count; i++)
                {
                    float ang = time * 1.5f + i / (float)cards.Count * Mathf.PI * 2f, near = -Mathf.Sin(ang), size = (0.8f + 0.3f * near) * Mathf.Clamp01(open * 2f - 0.6f);
                    cards[i].rectTransform.anchoredPosition = middle + new Vector2(Mathf.Cos(ang) * hw * 0.68f, Mathf.Sin(ang) * hh * 0.42f + Mathf.Sin(time * 4f + i) * 10f * k);
                    cards[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Cos(ang) * -22f);
                    cards[i].rectTransform.localScale = new Vector3(size * Mathf.Cos(time * 5f + i), size, 1f); // spinning as they go
                    float shade = 0.75f + 0.25f * near;
                    cards[i].color = new Color(shade, shade, shade, gone);
                    if (Random.value < 0.12f) Emit(cards[i].rectTransform.anchoredPosition, FxSprites.Sparkle, Random.insideUnitCircle * 60f * k, 0.6f, 46f * k, new Color(1f, 0.88f, 0.5f), new Color(0.7f, 0.35f, 1f, 0f), 0f, 200f, 0f);
                }
                yield return null;
            }
            foreach (var c in cards) if (c != null) Destroy(c.gameObject);
            if (left != null) Destroy(left.gameObject);
            if (right != null) Destroy(right.gameObject);
        }

        // Full Steam: giant cogs grind round the edges of the screen while steam blasts in from both sides.
        private IEnumerator CogSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var cogs = new List<(Image img, Vector2 home, Vector2 from, float speed)>();
            void Add(float x, float y, float size, int way, Color tint)
            {
                var home = new Vector2(x * hw, y * hh);
                cogs.Add((Layered(root, BurnArt.BigCog, tint, Vector2.one * size * hh, home), home, home.normalized * hh * 1.3f, way * 62f / size));
            }
            Color brass = Color.white, copper = new Color(0.95f, 0.66f, 0.52f), steel = new Color(0.72f, 0.8f, 0.92f);
            foreach (int side in new[] { -1, 1 })
            {
                Add(side * 0.98f, -0.92f, 1.35f, side, brass);
                Add(side * 0.52f, -1.12f, 0.8f, -side, copper);
                Add(side * 1.0f, -0.02f, 0.7f, -side, steel);
                Add(side * 0.98f, 0.92f, 1.15f, side, copper);
                Add(side * 0.56f, 1.14f, 0.75f, -side, brass);
            }
            AudioManager.Play(Sfx.Kick, 0.5f);
            float time = 0f, puff = 0.3f, clank = 0.3f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float come = UIMotion.BackOut(Mathf.Clamp01(time / 0.45f)), gone = Mathf.Clamp01((time - 2.2f) / 0.4f);
                foreach (var c in cogs)
                {
                    c.img.rectTransform.anchoredPosition = c.home + c.from * (1f - come + gone * gone);
                    c.img.rectTransform.localEulerAngles = new Vector3(0f, 0f, time * c.speed);
                }
                if (time > clank && time < 2.1f) { clank += 0.27f; AudioManager.Play(Sfx.Kick, 0.2f); }
                if (time > puff && time < 2.1f)
                {
                    puff += 0.42f;
                    AudioManager.Play(Sfx.Whoosh, 0.25f);
                    foreach (int side in new[] { -1, 1 })
                        for (int i = 0; i < 9; i++)
                            Emit(new Vector2(side * hw, Random.Range(-0.45f, -0.25f) * hh), FxSprites.Puff, new Vector2(-side * Random.Range(500f, 1100f), Random.Range(40f, 300f)) * k, Random.Range(0.8f, 1.3f), Random.Range(170f, 330f) * k, new Color(0.96f, 0.96f, 1f, 0.55f), new Color(0.8f, 0.8f, 0.86f, 0f), 120f, 40f, 0f);
                }
                if (time < 2.2f)
                    Emit(new Vector2((Random.value < 0.5f ? -1f : 1f) * hw * 0.77f, Random.Range(-1f, -0.6f) * hh), FxSprites.Sparkle, new Vector2(Random.Range(-500f, 500f), Random.Range(200f, 800f)) * k, 0.6f, Random.Range(24f, 48f) * k, new Color(1f, 0.93f, 0.6f), new Color(1f, 0.4f, 0.05f, 0f), -1100f * k, 0f, 0f);
                yield return null;
            }
            foreach (var c in cogs) if (c.img != null) Destroy(c.img.gameObject);
        }

        // Cloudburst: sheets of rain across the whole screen, splashing along the bottom, with one soft glow of lightning.
        private IEnumerator RainSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var sky = Layered(root, FxSprites.Dot, Color.clear, new Vector2(hw * 3f, hh * 1.6f), new Vector2(0f, hh));
            var rain = new List<(RectTransform rt, Image img, float speed, float depth)>();
            for (int i = 0; i < 120; i++)
            {
                float depth = Random.value;
                var img = Layered(root, FxSprites.RainLine, new Color(0.75f, 0.9f, 1f, 0f), Vector2.one * Mathf.Lerp(90f, 230f, depth) * k, new Vector2(Random.Range(-1.15f, 1.25f) * hw, Random.Range(-1f, 1f) * hh));
                rain.Add((img.rectTransform, img, Mathf.Lerp(1500f, 2900f, depth) * k, depth));
            }
            AudioManager.Play(Sfx.Splash, 0.5f);
            bool boomed = false;
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                float dt = Time.unscaledDeltaTime;
                time += dt;
                float on = Mathf.Clamp01(time / 0.25f) * (1f - Mathf.Clamp01((time - 2.2f) / 0.4f));
                foreach (var r in rain)
                {
                    Vector2 p = r.rt.anchoredPosition + new Vector2(-0.114f, -1f) * (r.speed * dt);
                    if (p.y < -hh * 1.12f)
                    {
                        if (r.depth > 0.35f)
                        {
                            var hit = new Vector2(p.x, -hh * Random.Range(0.72f, 0.98f));
                            Emit(hit, FxSprites.Ring, Vector2.zero, 0.4f, Random.Range(50f, 110f) * k, new Color(0.8f, 0.94f, 1f, 0.75f), new Color(0.4f, 0.7f, 1f, 0f), 0f, 0f, 0f, 0.4f);
                            Emit(hit, FxSprites.Dot, new Vector2(Random.Range(-140f, 140f), Random.Range(180f, 380f)) * k, 0.4f, 14f * k, Color.white, new Color(0.5f, 0.8f, 1f, 0f), -1400f * k, 0f, 0f);
                        }
                        p = new Vector2(Random.Range(-1f, 1.25f) * hw, hh * Random.Range(1.1f, 1.4f));
                    }
                    r.rt.anchoredPosition = p;
                    r.img.color = new Color(0.78f, 0.92f, 1f, on * Mathf.Lerp(0.25f, 0.8f, r.depth));
                }
                float glow = Mathf.Exp(-Mathf.Pow((time - 0.95f) / 0.22f, 2f));
                sky.color = new Color(0.75f, 0.88f, 1f, 0.5f * glow * on);
                if (!boomed && time > 0.9f) { boomed = true; AudioManager.Play(Sfx.Thunder, 0.45f); }
                yield return null;
            }
            foreach (var r in rain) if (r.img != null) Destroy(r.img.gameObject);
            if (sky != null) Destroy(sky.gameObject);
        }

        // Azure Awakening: great blue veins race out from the banner to the edges of the screen and pulse with a heartbeat.
        private IEnumerator VeinSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            float size = hw * 2.7f;
            var haze = Layered(root, FxSprites.Dot, Color.clear, new Vector2(hw * 2.2f, hh * 2f), middle);
            var deep = Layered(root, BurnArt.VeinWeb, Color.clear, Vector2.one * size * 1.15f, middle);
            var web = Layered(root, BurnArt.VeinWeb, Color.clear, Vector2.one * size, middle);
            deep.rectTransform.localEulerAngles = new Vector3(0f, 0f, 25f);
            float time = 0f, last = -9f;
            int beats = 0;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float next = beats / 2 * 0.72f + (beats % 2 == 0 ? 0.05f : 0.24f);
                if (time > next && beats < 6)
                {
                    last = time;
                    AudioManager.Play(Sfx.Kick, beats++ % 2 == 0 ? 0.5f : 0.3f);
                    Ripple(middle, new Color(0.45f, 0.8f, 1f, 0.8f));
                }
                float beat = Mathf.Exp(-(time - last) * 7f), grow = Tween.EaseOutCubic(Mathf.Clamp01(time / 0.8f)), gone = 1f - Mathf.Clamp01((time - 2.2f) / 0.4f);
                web.rectTransform.localScale = Vector3.one * (Mathf.Lerp(0.08f, 1f, grow) * (1f + 0.025f * beat));
                deep.rectTransform.localScale = Vector3.one * (Mathf.Lerp(0.05f, 1f, Tween.EaseOutCubic(Mathf.Clamp01((time - 0.15f) / 0.9f))) * (1f + 0.04f * beat));
                web.color = new Color(1f, 1f, 1f, (0.6f + 0.3f * beat) * gone);
                deep.color = new Color(0.3f, 0.45f, 1f, (0.16f + 0.2f * beat) * gone);
                haze.color = new Color(0.1f, 0.4f, 1f, (0.08f + 0.2f * beat) * gone * Mathf.Clamp01(time * 3f));
                for (int i = 0; i < 2; i++)
                    Emit(new Vector2(Random.Range(-hw, hw), Random.Range(-1f, 0.4f) * hh), Random.value < 0.3f ? FxSprites.Sparkle : FxSprites.Dot, new Vector2(Random.Range(-40f, 40f), Random.Range(160f, 460f)) * k, 1.1f, Random.Range(14f, 38f) * k, new Color(0.75f, 0.95f, 1f), new Color(0.1f, 0.4f, 1f, 0f), 60f, 0f, 60f);
                yield return null;
            }
            foreach (var img in new[] { haze, deep, web }) if (img != null) Destroy(img.gameObject);
        }
    }
}
