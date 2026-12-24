using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The burns and wins of Origami Garden and Ghost Train.
    public partial class TableFx
    {
        private static readonly Color[] PaperTints = { new Color(1f, 0.45f, 0.38f), new Color(1f, 0.78f, 0.32f), new Color(0.32f, 0.78f, 0.73f), new Color(1f, 0.63f, 0.77f), new Color(0.98f, 0.97f, 0.94f) };
        private static readonly Color Mist = new Color(0.62f, 1f, 0.9f, 0.75f), MistGone = new Color(0.1f, 0.5f, 0.5f, 0f);

        // Paper Cranes: each card turns to patterned paper, folds itself up step by step into a crane, and flies away.
        private IEnumerator CraneShow(Show s)
        {
            float u = s.H, size = u * 1.12f;
            var birds = new List<Image>();
            for (int i = 0; i < s.N; i++) birds.Add(s.Prop(BurnArt.Folded(0), Color.clear, Vector2.one * size, s.Homes[i]));
            var step = new int[s.N];
            yield return Act(s, 2.25f, t =>
            {
                for (int i = 0; i < s.N; i++)
                {
                    float late = 0.14f * i / Mathf.Max(1, s.N), k = Part(t, 0.02f + late, 0.5f + late) * 4f; // four quick folds
                    int now = Mathf.Min(4, Mathf.FloorToInt(k + 0.5f));
                    float turn = Mathf.Abs(Mathf.Cos(k * Mathf.PI)), fly = Part(t, 0.52f + late, 0.86f + late);
                    Color paper = PaperTints[i % PaperTints.Length];
                    if (now != step[i])
                    {
                        step[i] = now;
                        AudioManager.Play(now == 4 ? Sfx.Pop : Sfx.Reveal, 0.3f);
                        if (now == 1) s.Cards[i].gameObject.SetActive(false);
                        if (now < 4) birds[i].sprite = BurnArt.Folded(now - 1);
                        else for (int n = 0; n < 7; n++) Emit(s.Homes[i], FxSprites.Sparkle, Random.insideUnitCircle * u * 1.6f, 0.5f, u * 0.2f, Color.Lerp(paper, Color.white, 0.5f), Clear(paper), 0f, 0f, 0f);
                    }
                    bool folding = k < 4f;
                    // each fold swings the paper over, side to side then top to bottom
                    var flip = now % 2 == 0 ? new Vector3(Mathf.Max(0.04f, turn), 1f, 1f) : new Vector3(Mathf.Max(0.04f, turn), 1f + 0.08f * (1f - turn), 1f);
                    if (now == 0) { s.Cards[i].localScale = flip; continue; }
                    float side = i - (s.N - 1) * 0.5f, lift = fly * fly;
                    if (now == 4) birds[i].sprite = BurnArt.Crane(Mathf.RoundToInt((0.5f + 0.5f * Mathf.Sin(t * 46f + i * 1.3f)) * (BurnArt.CraneFrames - 1)));
                    birds[i].color = new Color(paper.r, paper.g, paper.b, 1f - Part(fly, 0.8f, 1f));
                    birds[i].rectTransform.localScale = (folding ? flip : Vector3.one) * (1f - 0.35f * fly);
                    birds[i].rectTransform.anchoredPosition = s.Homes[i] + new Vector2(lift * u * (2.6f + 0.5f * side), Mathf.Sin(Part(t, 0.4f + late, 0.6f + late) * Mathf.PI) * u * 0.12f + lift * u * (1.9f - 0.12f * Mathf.Abs(side)) + Mathf.Sin(t * 22f + i) * u * 0.04f);
                    birds[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, folding ? 0f : 4f + 12f * Mathf.Sin(fly * Mathf.PI));
                    if (fly > 0.02f && fly < 0.8f && Random.value < 0.07f)
                        Emit(birds[i].rectTransform.anchoredPosition, FxSprites.Petal, new Vector2(Random.Range(-0.6f, 0.2f), Random.Range(-0.5f, 0.2f)) * u, 0.9f, u * 0.16f, new Color(1f, 0.75f, 0.85f), new Color(1f, 0.6f, 0.75f, 0f), -40f, 160f, 60f);
                }
            });
        }

        // All Aboard: rails light up under the row and a ghost train thunders through; the cards leap up and land in its wagons.
        private IEnumerator TrainShow(Show s)
        {
            float u = s.H, size = u * 2.1f, rail = s.C.y - u * 0.62f, long_ = s.Half + u * 2.4f;
            Color teal = new Color(0.22f, 0.9f, 0.78f);
            var track = new List<Image> { s.Prop(null, Clear(teal), new Vector2(long_ * 2f, u * 0.03f), new Vector2(s.C.x, rail)) };
            for (float x = -long_; x <= long_; x += u * 0.3f) track.Add(s.Prop(null, Clear(teal), new Vector2(u * 0.13f, u * 0.05f), new Vector2(s.C.x + x, rail - u * 0.05f)));
            foreach (var bar in track) bar.transform.SetAsFirstSibling();
            var beam = s.Prop(FxSprites.Dot, Color.clear, new Vector2(u * 3.4f, u * 1.1f), s.C);

            // the train, front to back; every part keeps its place behind the engine's middle
            var parts = new List<(Image img, Vector2 off, bool wheel)>();
            void Add(Sprite art, float w, Vector2 off, bool wheel) => parts.Add((s.Prop(art, Color.white, Vector2.one * w, s.C + new Vector2(-u * 30f, 0f)), off, wheel));
            const int wagons = 2;
            float gap = size * 0.98f, floor = size * 0.3f; // the engine's middle is this far above the rail
            for (int i = wagons; i >= 1; i--)
            {
                Add(BurnArt.Wagon, size, new Vector2(-gap * i, floor), false);
                foreach (float x in new[] { -0.27f, 0.27f }) Add(BurnArt.TrainWheel, size * 0.17f, new Vector2(-gap * i + x * size, size * 0.075f), true);
            }
            Add(BurnArt.TrainSide, size, new Vector2(0f, floor), false);
            foreach (float x in new[] { -0.33f, -0.1f }) Add(BurnArt.TrainWheel, size * 0.23f, new Vector2(x * size, size * 0.105f), true);
            foreach (float x in new[] { 0.14f, 0.3f }) Add(BurnArt.TrainWheel, size * 0.15f, new Vector2(x * size, size * 0.065f), true);

            float start = s.C.x - s.Half - u * 5f, end = s.C.x + s.Half + u * 4f + gap * (wagons + 0.5f), spin = 0f;
            var caught = new float[s.N];
            var inside = new bool[s.N];
            for (int i = 0; i < s.N; i++) caught[i] = -1f;
            bool rush = false;
            AudioManager.Play(Sfx.Horn, 0.5f);
            yield return Act(s, 2.3f, t =>
            {
                float show = Part(t, 0f, 0.12f) * (1f - Part(t, 0.88f, 1f)), go = Part(t, 0.08f, 0.96f), x = Mathf.Lerp(start, end, go), shake = Mathf.Sin(t * 90f) * u * 0.012f;
                spin -= Time.unscaledDeltaTime * 900f;
                foreach (var bar in track) bar.color = new Color(teal.r, teal.g, teal.b, 0.75f * show);
                foreach (var (img, off, wheel) in parts)
                {
                    img.rectTransform.anchoredPosition = new Vector2(x, rail) + off + new Vector2(0f, wheel ? 0f : shake);
                    if (wheel) img.rectTransform.localEulerAngles = new Vector3(0f, 0f, spin);
                }
                beam.rectTransform.anchoredPosition = new Vector2(x + size * 0.42f + u * 1.4f, rail + floor + size * 0.08f);
                beam.color = new Color(1f, 0.93f, 0.7f, 0.4f * Part(t, 0.02f, 0.1f));
                if (!rush && t > 0.12f) { rush = true; AudioManager.Play(Sfx.Whoosh, 0.7f); AudioManager.Play(Sfx.Boom, 0.35f); }

                for (int i = 0; i < s.N; i++)
                {
                    float nose = x + size * 0.46f, wagon = -gap * (1 + i % wagons) + (i % 3 - 1) * size * 0.2f;
                    if (caught[i] < 0f)
                    {
                        if (nose > s.Homes[i].x - s.W * 0.6f) { caught[i] = t; AudioManager.Play(Sfx.CardPlay, 0.4f); }
                        else { s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (u * 0.018f * Part(t, 0.05f, 0.2f)); continue; }
                    }
                    // thrown clear over the engine, then down into the wagon as it comes past
                    float landing = (s.Homes[i].x - wagon - start) / (end - start) * 0.88f + 0.08f, k = Mathf.Clamp01((t - caught[i]) / Mathf.Max(0.08f, landing - caught[i]));
                    Vector2 seat = new Vector2(x + wagon, rail + floor + size * 0.1f + shake);
                    Vector2 at = Vector2.Lerp(s.Homes[i], k < 1f ? new Vector2(s.Homes[i].x, seat.y) : seat, k);
                    if (k >= 1f) at = seat;
                    else at.y += u * 1.75f * 4f * k * (1f - k);
                    s.Cards[i].anchoredPosition = at;
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, k < 1f ? -360f * k + (i % 2 == 0 ? 12f : -14f) * k : (i % 2 == 0 ? 12f : -14f));
                    s.Cards[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, k);
                    if (k >= 1f && !inside[i])
                    {
                        inside[i] = true;
                        AudioManager.Play(Sfx.CardPlay, 0.35f);
                        for (int n = 0; n < 6; n++) Emit(seat, FxSprites.Puff, new Vector2(Random.Range(-1f, 1f), Random.Range(0.3f, 1.1f)) * u, 0.5f, u * 0.3f, Mist, MistGone, 60f, 60f, 0f);
                    }
                }
                if (go <= 0f || go >= 1f) return;
                var funnel = new Vector2(x + size * 0.26f, rail + floor + size * 0.34f);
                for (int n = 0; n < 2; n++) Emit(funnel + Random.insideUnitCircle * u * 0.08f, FxSprites.Puff, new Vector2(Random.Range(-1.4f, -0.2f), Random.Range(0.7f, 1.5f)) * u, Random.Range(0.6f, 1f), u * Random.Range(0.35f, 0.65f), Mist, MistGone, 60f, 70f, 0f);
                if (Random.value < 0.6f) Emit(new Vector2(x + Random.Range(-0.4f, 0.35f) * size, rail), Random.value < 0.5f ? FxSprites.Sparkle : FxSprites.Puff, new Vector2(Random.Range(-2f, -0.4f), Random.Range(0.1f, 0.9f)) * u, 0.45f, u * 0.22f, new Color(0.85f, 1f, 0.95f, 0.9f), MistGone, 0f, 0f, 0f);
            });
        }

        // Thousand Cranes: paper hills unfold along the bottom like a pop-up book and a great flock of cranes wheels past the banner.
        private IEnumerator CraneSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            Color[] land = { new Color(0.98f, 0.66f, 0.55f), new Color(0.86f, 0.42f, 0.5f), new Color(0.5f, 0.27f, 0.5f), new Color(0.26f, 0.18f, 0.4f) };
            var birds = new List<(Image img, float a, float ring, float size)>();
            for (int i = 0; i < 18; i++)
            {
                Color paper = PaperTints[i % PaperTints.Length];
                birds.Add((Layered(root, BurnArt.Crane(0), Clear(paper), Vector2.one * Random.Range(110f, 210f) * k, middle), i / 18f * Mathf.PI * 2f, i % 3, 1f));
            }
            var hills = new List<Image>();
            for (int i = 0; i < 4; i++) hills.Add(Layered(root, BurnArt.PaperHill(i), land[i], new Vector2(hw * 3f, hh * 0.95f), new Vector2(0f, -hh * 2f)));
            AudioManager.Play(Sfx.Reveal, 0.5f);
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float gone = Mathf.Clamp01((time - 2.2f) / 0.4f);
                for (int i = 0; i < hills.Count; i++)
                {
                    float up = UIMotion.BackOut(Mathf.Clamp01((time - i * 0.13f) / 0.45f)) - gone * gone;
                    hills[i].rectTransform.anchoredPosition = new Vector2(0f, -hh * (0.72f + 0.17f * i) - (1f - up) * hh * 0.9f);
                    hills[i].rectTransform.localScale = new Vector3(1f, Mathf.Max(0.05f, up), 1f);
                }
                foreach (var b in birds)
                {
                    // three wide rings, all sweeping the same way, rising into view
                    float a = b.a - time * (1.5f - 0.2f * b.ring), rise = Tween.EaseOutCubic(Mathf.Clamp01((time - 0.25f - b.ring * 0.15f) / 0.7f)), rx = hw * (0.5f + 0.17f * b.ring), ry = hh * (0.5f + 0.13f * b.ring);
                    var at = middle + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry - (1f - rise) * hh * 1.6f + gone * gone * hh * 1.6f);
                    Vector2 way = new Vector2(Mathf.Sin(a) * rx, -Mathf.Cos(a) * ry);
                    float facing = way.x < 0f ? -1f : 1f, beat = 0.5f + 0.5f * Mathf.Sin(time * 17f + b.a * 5f);
                    b.img.sprite = BurnArt.Crane(Mathf.RoundToInt(beat * (BurnArt.CraneFrames - 1)));
                    b.img.rectTransform.anchoredPosition = at;
                    b.img.rectTransform.localScale = new Vector3(facing, 1f, 1f);
                    b.img.rectTransform.localEulerAngles = new Vector3(0f, 0f, facing * Mathf.Clamp(way.y / Mathf.Max(1f, Mathf.Abs(way.x)), -0.6f, 0.6f) * 40f);
                    Color c = b.img.color;
                    c.a = rise * (1f - gone);
                    b.img.color = c;
                }
                if (time < 2.1f && Random.value < 0.6f)
                    Emit(new Vector2(Random.Range(-1f, 1f) * hw, hh * 1.05f), FxSprites.Petal, new Vector2(Random.Range(40f, 200f), -Random.Range(160f, 340f)) * k, 2f, Random.Range(26f, 48f) * k, new Color(1f, 0.78f, 0.86f), new Color(1f, 0.6f, 0.75f, 0f), -60f * k, 160f, 90f);
                yield return null;
            }
            foreach (var b in birds) if (b.img != null) Destroy(b.img.gameObject);
            foreach (var h in hills) if (h != null) Destroy(h.gameObject);
        }

        // Midnight Arrival: a lamp far off in the dark, then the ghost train bears down, bursts through in a wall of steam and stands glaring.
        private IEnumerator TrainSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            float size = hh * 2f;
            var dark = Layered(root, FxSprites.Dot, Color.clear, new Vector2(hw * 3.4f, hh * 3.4f), middle);
            var ties = new List<Image>();
            for (int i = 0; i < 9; i++) ties.Add(Layered(root, null, Color.clear, Vector2.one, middle));
            var train = Layered(root, BurnArt.TrainFront, Color.clear, Vector2.one * size, middle);
            var lamp = Layered(root, FxSprites.Dot, Color.clear, Vector2.one * hh, middle);
            AudioManager.Play(Sfx.Horn, 0.5f);
            bool arrive = false;
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float come = Mathf.Clamp01(time / 0.95f), near = Mathf.Pow(come, 3.2f), gone = Mathf.Clamp01((time - 2.15f) / 0.45f), scale = Mathf.Lerp(0.05f, 1f, near) + 0.35f * gone * gone;
                float rumble = near * (arrive ? 3f : 7f) * k;
                Vector2 at = middle + new Vector2(0f, Mathf.Lerp(hh * 0.12f, hh * 0.02f, near)) + Random.insideUnitCircle * rumble;
                dark.color = new Color(0.01f, 0.05f, 0.08f, 0.9f * Mathf.Clamp01(time / 0.25f) * (1f - gone));
                train.rectTransform.anchoredPosition = at;
                train.rectTransform.localScale = Vector3.one * scale;
                train.color = new Color(1f, 1f, 1f, Mathf.Clamp01(time / 0.2f) * (1f - gone));
                lamp.rectTransform.anchoredPosition = at + new Vector2(0f, size * 0.31f * scale);
                lamp.color = new Color(1f, 0.93f, 0.72f, (0.55f + 0.25f * Mathf.Sin(time * 12f)) * (1f - gone));
                for (int i = 0; i < ties.Count; i++) // sleepers rushing under us
                {
                    float z = Mathf.Repeat(i / 9f + time * (come < 1f ? 1.4f : 0f), 1f), close = z * z;
                    ties[i].rectTransform.sizeDelta = new Vector2(Mathf.Lerp(0.1f, 1.7f, close) * hw, Mathf.Lerp(2f, 34f, close) * k);
                    ties[i].rectTransform.anchoredPosition = new Vector2(middle.x, middle.y - Mathf.Lerp(0.02f, 1.1f, close) * hh);
                    ties[i].color = new Color(0.2f, 0.75f, 0.68f, 0.55f * z * (1f - gone) * Mathf.Clamp01(time / 0.2f));
                }
                if (!arrive && come >= 1f)
                {
                    arrive = true;
                    AudioManager.Play(Sfx.Boom, 0.5f);
                    AudioManager.Play(Sfx.Whoosh, 0.6f);
                    Flash(middle, new Color(0.8f, 1f, 0.95f, 0.6f), hh * 2.2f);
                    Ripple(middle, new Color(0.4f, 1f, 0.88f, 0.9f));
                }
                if (arrive && time < 2.2f)
                    for (int i = 0; i < 2; i++)
                    {
                        int side = i == 0 ? -1 : 1; // steam blasting out low on both sides, and up from the chimney
                        Emit(at + new Vector2(side * size * 0.24f, -size * 0.2f), FxSprites.Puff, new Vector2(side * Random.Range(0.5f, 1.5f) * hw, Random.Range(-0.15f, 0.5f) * hh), Random.Range(0.7f, 1.1f), Random.Range(170f, 330f) * k, Mist, MistGone, 60f, 60f, 0f);
                        if (i == 0) Emit(at + new Vector2(0f, size * 0.47f), FxSprites.Puff, new Vector2(Random.Range(-0.4f, 0.4f) * hw, Random.Range(0.3f, 0.7f) * hh), 0.9f, Random.Range(150f, 280f) * k, Mist, MistGone, 60f, 60f, 0f);
                    }
                yield return null;
            }
            foreach (var tie in ties) if (tie != null) Destroy(tie.gameObject);
            foreach (var img in new[] { dark, train, lamp }) if (img != null) Destroy(img.gameObject);
        }
    }
}
