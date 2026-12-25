using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The burns that were remade bigger: Violet Rift, Neon Circuit and the storms.
    public sealed partial class TableFx
    {
        // Violet Rift: the air itself tears open behind the cards, swallows them and slams shut.
        private IEnumerator RiftShow(Show s)
        {
            float u = s.H, length = s.Half * 2f + u * 1.7f;
            Color violet = new Color(0.58f, 0.22f, 1f), pale = new Color(0.95f, 0.84f, 1f);
            var halo = s.Prop(FxSprites.Dot, Color.clear, new Vector2(length * 1.25f, u * 3.2f), s.C);
            halo.transform.SetAsFirstSibling();
            var tear = s.Prop(BurnArt.Tear, Color.white, new Vector2(length, u * 1.7f), s.C);
            tear.transform.SetSiblingIndex(1);
            tear.rectTransform.localScale = new Vector3(1f, 0f, 1f);
            var bolts = new[] { BoltLine.Create(s.Root, violet), BoltLine.Create(s.Root, violet) };
            Vector2 left = s.C - new Vector2(length * 0.5f, 0f), right = s.C + new Vector2(length * 0.5f, 0f);
            AudioManager.Play(Sfx.Crack, 0.8f);
            float next = 0f;
            yield return Act(s, 0.5f, t => // a crack of light runs both ways along the row
            {
                float run = Tween.EaseOutCubic(Part(t, 0f, 0.55f));
                if (t >= next)
                {
                    next = t + 0.11f;
                    bolts[0].Strike(s.C, Vector2.Lerp(s.C, left, run), u * 0.035f, 0.10f, 2);
                    bolts[1].Strike(s.C, Vector2.Lerp(s.C, right, run), u * 0.035f, 0.10f, 2);
                }
                halo.color = new Color(violet.r, violet.g, violet.b, 0.5f * t);
                for (int i = 0; i < s.N; i++) s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (u * 0.03f * t);
                Emit(s.C + new Vector2(Random.Range(-1f, 1f) * run * length * 0.5f, 0f), FxSprites.Shard, Random.insideUnitCircle * (u * 1.6f), 0.5f, u * 0.16f, pale, Clear(violet), 0f, 300f, 0f);
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Whoosh, 1f);
            Flash(s.C, new Color(pale.r, pale.g, pale.b, 0.8f), s.Half * 2f + u);
            yield return Act(s, 1.05f, t =>
            {
                float open = UIMotion.BackOut(Part(t, 0f, 0.26f)) * (1f + 0.05f * Mathf.Sin(t * 34f));
                tear.rectTransform.localScale = new Vector3(1f, open, 1f);
                halo.color = new Color(violet.r, violet.g, violet.b, 0.55f + 0.15f * Mathf.Sin(t * 28f));
                if (t >= next || t < 0.03f)
                {
                    next = t + 0.07f;
                    float y = u * 0.42f * open;
                    bolts[0].Strike(left, new Vector2(Mathf.Lerp(left.x, right.x, Random.Range(0.4f, 1f)), s.C.y + y * Random.Range(0.4f, 1f)), u * 0.02f, 0.14f, 2);
                    bolts[1].Strike(right, new Vector2(Mathf.Lerp(left.x, right.x, Random.Range(0f, 0.6f)), s.C.y - y * Random.Range(0.4f, 1f)), u * 0.02f, 0.14f, 2);
                }
                bolts[0].color = bolts[1].color = new Color(1f, 1f, 1f, 0.75f);
                for (int i = 0; i < s.N; i++) // pulled in, tumbling and stretched thin
                {
                    float wait = 0.12f + 0.30f * i / Mathf.Max(1, s.N), k = Part(t, wait, wait + 0.48f), fall = k * k;
                    float side = i % 2 == 0 ? 1f : -1f;
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(Mathf.Sin(k * 4f) * u * 0.12f * side, Mathf.Sin(k * Mathf.PI) * u * 0.22f * side) + Random.insideUnitCircle * (u * 0.02f * (1f - k));
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, side * fall * 130f);
                    s.Cards[i].localScale = new Vector3(1f - 0.92f * fall, 1f - 0.88f * fall, 1f);
                    s.Fades[i].alpha = 1f - Part(k, 0.82f, 1f);
                }
                float a = Random.value * Mathf.PI * 2f; // splinters of light drawn in from all round
                Vector2 rim = new Vector2(Mathf.Cos(a) * length * 0.55f, Mathf.Sin(a) * u * 1.25f);
                Emit(s.C + rim, FxSprites.Shard, -rim * 1.9f, 0.5f, u * 0.2f, pale, Clear(violet), 0f, 260f, 0f);
            });
            if (s.Root == null) yield break;
            yield return Act(s, 0.14f, t => tear.rectTransform.localScale = new Vector3(1f, (1f - t) * (1f - t), 1f)); // and shut
            if (s.Root == null) yield break;
            foreach (var bolt in bolts) bolt.enabled = false;
            AudioManager.Play(Sfx.Boom, 0.7f);
            AudioManager.Play(Sfx.Crack, 1f);
            Flash(s.C, new Color(1f, 0.94f, 1f, 1f), s.Half * 2.4f + u * 1.6f);
            Ripple(s.C, new Color(0.75f, 0.4f, 1f, 0.95f));
            Ripple(s.C, new Color(1f, 0.7f, 1f, 0.7f), 0.1f);
            for (int i = 0; i < s.N; i++) Spray(s.Homes[i], FxSprites.Shard, Color.Lerp(violet, pale, Random.value), 9, u * 3f, u * 0.24f, 0.8f, -320f);
            yield return Act(s, 0.55f, t => halo.color = new Color(violet.r, violet.g, violet.b, 0.6f * (1f - t)));
        }

        // Neon Circuit: a chip wires itself to every card and sends far too much power down the line.
        private IEnumerator CircuitShow(Show s)
        {
            float u = s.H, line = Mathf.Max(3f, u * 0.035f);
            Color cyan = s.Edge, pink = new Color(1f, 0.3f, 0.85f);
            Vector2 at = s.C + new Vector2(0f, u * 1.12f);
            float bus = s.C.y + u * 0.68f;
            var halo = s.Prop(FxSprites.Dot, Color.clear, Vector2.one * (u * 2.2f), at);
            var wires = new List<(Image glow, Image core, Vector2 from, Vector2 to, float start, float end)>();
            void Wire(Vector2 a, Vector2 b, float start, float end)
            {
                bool flat = Mathf.Abs(a.x - b.x) > Mathf.Abs(a.y - b.y);
                var glow = s.Prop(FxSprites.Dot, Color.clear, flat ? new Vector2(1f, line * 6f) : new Vector2(line * 6f, 1f), a);
                var core = s.Prop(null, Clear(Color.white), flat ? new Vector2(1f, line) : new Vector2(line, 1f), a);
                wires.Add((glow, core, a, b, start, end));
            }
            Wire(at, new Vector2(at.x, bus), 0.10f, 0.28f);
            for (int i = 0; i < s.N; i++)
            {
                Vector2 bend = new Vector2(s.Homes[i].x, bus);
                Wire(new Vector2(at.x, bus), bend, 0.28f, 0.62f);
                Wire(bend, s.Homes[i] + new Vector2(0f, u * 0.5f), 0.62f, 0.80f);
            }
            var chip = s.Prop(BurnArt.MicroChip, Color.white, Vector2.one * (u * 0.95f), at);
            var lit = new List<Image>();
            for (int i = 0; i < s.N; i++)
            {
                var over = UIBuild.Image("Lit", s.Cards[i], FxSprites.Bubble, Clear(cyan), new Vector2(s.W, u), Vector2.zero);
                over.type = Image.Type.Sliced;
                over.pixelsPerUnitMultiplier = 3f;
                over.raycastTarget = false;
                lit.Add(over);
            }
            AudioManager.Play(Sfx.Laser, 0.4f);
            void Lay(float t, float power)
            {
                foreach (var w in wires)
                {
                    float k = Part(t, w.start, w.end);
                    Vector2 tip = Vector2.Lerp(w.from, w.to, k), size = new Vector2(Mathf.Abs(tip.x - w.from.x), Mathf.Abs(tip.y - w.from.y));
                    bool flat = Mathf.Abs(w.to.x - w.from.x) > Mathf.Abs(w.to.y - w.from.y);
                    w.core.rectTransform.anchoredPosition = w.glow.rectTransform.anchoredPosition = (w.from + tip) * 0.5f;
                    w.core.rectTransform.sizeDelta = flat ? new Vector2(size.x + line, line) : new Vector2(line, size.y + line);
                    w.glow.rectTransform.sizeDelta = flat ? new Vector2(size.x * 1.25f + line * 5f, line * 7f) : new Vector2(line * 7f, size.y * 1.25f + line * 5f);
                    w.core.color = k > 0f ? Color.Lerp(cyan, Color.white, 0.35f + 0.65f * power) : Color.clear;
                    w.glow.color = new Color(cyan.r, cyan.g, cyan.b, k > 0f ? 0.6f + 0.4f * power : 0f);
                    if (k > 0f && k < 1f) Emit(tip, FxSprites.Sparkle, Random.insideUnitCircle * (u * 0.6f), 0.3f, u * 0.2f, Color.white, Clear(cyan), 0f, 200f, 0f);
                }
            }
            yield return Act(s, 0.75f, t =>
            {
                chip.rectTransform.localScale = Vector3.one * UIMotion.BackOut(Part(t, 0f, 0.22f));
                halo.color = new Color(cyan.r, cyan.g, cyan.b, 0.5f * Part(t, 0f, 0.3f));
                Lay(t, 0f);
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Laser, 0.8f);
            yield return Act(s, 0.6f, t => // pulses race down, and the cards glow brighter and brighter
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(t * t * 60f);
                Lay(1f, beat);
                chip.rectTransform.anchoredPosition = at + Random.insideUnitCircle * (u * 0.03f * t);
                chip.color = Color.Lerp(Color.white, pink, 0.5f * t * beat);
                halo.color = Color.Lerp(new Color(cyan.r, cyan.g, cyan.b, 0.55f), new Color(pink.r, pink.g, pink.b, 0.8f), t * beat);
                for (int i = 0; i < s.N; i++)
                {
                    lit[i].color = Color.Lerp(Clear(cyan), new Color(0.8f, 1f, 1f, 0.92f), t * (0.55f + 0.45f * beat));
                    s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (u * 0.045f * t);
                    if (Random.value < 0.35f) Emit(s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, u * 0.5f), FxSprites.Sparkle, new Vector2(Random.Range(-160f, 160f), Random.Range(40f, 260f)), 0.35f, u * 0.2f, Color.white, Clear(cyan), -500f, 200f, 0f);
                }
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Boom, 0.6f);
            AudioManager.Play(Sfx.Laser, 0.7f);
            Ripple(s.C, s.Look.Ripple);
            for (int i = 0; i < s.N; i++)
            {
                Flash(s.Homes[i], new Color(0.85f, 1f, 1f, 0.95f), u * 1.9f);
                Break(s, i, 3, 4, u * 1.7f, 0f, 0.6f);
                for (int k = 0; k < 16; k++) // bursts into square pixels
                {
                    Color c = Random.value < 0.35f ? pink : Random.value < 0.35f ? Color.white : cyan;
                    Emit(s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, Random.Range(-0.5f, 0.5f) * u), null, new Vector2(Random.Range(-1.5f, 1.5f) * u, Random.Range(0.2f, 2.4f) * u), Random.Range(0.5f, 1f), u * Random.Range(0.05f, 0.12f), c, Clear(c), -260f, 0f, 0f);
                }
            }
            yield return Act(s, 0.6f, t => // the chip burns out
            {
                float dead = Part(t, 0f, 0.5f);
                foreach (var w in wires)
                {
                    w.core.color = new Color(cyan.r, cyan.g, cyan.b, (1f - dead) * (Random.value < 0.6f ? 1f : 0.2f));
                    w.glow.color = new Color(cyan.r, cyan.g, cyan.b, 0.5f * (1f - dead));
                }
                chip.color = Color.Lerp(Color.white, new Color(0.25f, 0.25f, 0.3f, 1f - Part(t, 0.55f, 1f)), Part(t, 0f, 0.35f));
                halo.color = new Color(pink.r, pink.g, pink.b, 0.6f * (1f - dead));
                if (Random.value < 0.4f) Emit(at + new Vector2(Random.Range(-0.2f, 0.2f) * u, u * 0.1f), FxSprites.Puff, new Vector2(Random.Range(-20f, 20f), u * 0.8f), 0.7f, u * 0.36f, new Color(0.4f, 0.42f, 0.5f, 0.45f), new Color(0.3f, 0.3f, 0.4f, 0f), 10f, 40f, 20f);
            });
        }

        // Lightning: a grumpy little cloud zaps the cards to embers, one by one. Thunder: one enormous strike, arcs leaping from card to card, and everything shatters.
        private IEnumerator StormShow(Show s)
        {
            float u = s.H;
            bool mighty = s.Style == FxStyle.Thunderstrike;
            Color spark = mighty ? new Color(0.35f, 0.72f, 1f) : new Color(1f, 0.86f, 0.28f), grey = mighty ? new Color(0.6f, 0.66f, 0.85f) : Color.white;
            var ash = new Color(0.14f, 0.12f, 0.15f);
            Vector2 sky = s.C + new Vector2(0f, u * 1.02f);
            var dark = s.Prop(FxSprites.Puff, Color.clear, new Vector2(s.Half * 2f + u * 3f, u * 1.7f), sky + new Vector2(0f, u * 0.25f));
            var cloud = s.Prop(CharacterArt.Loose("Grumpy Cloud"), Clear(grey), Vector2.one * (u * 1.7f), sky);
            var bolts = new List<BoltLine>();
            for (int i = 0; i < s.N + (mighty ? s.N - 1 : 0); i++) bolts.Add(BoltLine.Create(s.Root, spark));
            yield return Act(s, 0.4f, t =>
            {
                cloud.rectTransform.anchoredPosition = sky + new Vector2((1f - Tween.EaseOutCubic(t)) * -u * 2f, 0f);
                cloud.color = new Color(grey.r, grey.g, grey.b, t);
                dark.color = new Color(0.16f, 0.17f, 0.28f, (mighty ? 0.85f : 0.45f) * t);
            });
            for (int i = 0; i < s.N; i += mighty ? s.N : 1)
            {
                if (s.Root == null) yield break;
                AudioManager.Play(Sfx.Thunder, mighty ? 1f : 0.65f);
                int last = mighty ? s.N - 1 : i;
                for (int b = i; b <= last; b++)
                {
                    Flash(s.Homes[b], Color.white, u * (mighty ? 2.4f : 1.9f));
                    Spray(s.Homes[b], FxSprites.Sparkle, Color.Lerp(spark, Color.white, 0.4f), 12, u * 2.6f, u * 0.22f, 0.5f);
                    var burnt = UIBuild.Image("Burnt", s.Cards[b], FxSprites.Bubble, new Color(ash.r, ash.g, ash.b, 0.88f), new Vector2(s.W, s.H), Vector2.zero);
                    burnt.type = Image.Type.Sliced;
                    burnt.pixelsPerUnitMultiplier = 3f;
                    burnt.raycastTarget = false;
                }
                if (mighty) Flash(s.C, new Color(0.8f, 0.92f, 1f, 0.8f), s.Half * 3f + u * 3f);
                cloud.transform.SetAsLastSibling();
                float next = 0f;
                int from = i;
                yield return Act(s, mighty ? 0.75f : s.N > 4 ? 0.16f : 0.22f, t =>
                {
                    if (t >= next) // a new shape every few frames
                    {
                        next = t + (mighty ? 0.11f : 0.3f);
                        for (int b = from; b <= last; b++) bolts[b].Strike(sky + new Vector2((s.Homes[b].x - s.C.x) * 0.45f, -u * 0.2f), s.Homes[b] + new Vector2(Random.Range(-0.2f, 0.2f) * s.W, -u * 0.1f), u * (mighty ? 0.075f : 0.06f), 0.13f, 4);
                        if (mighty) for (int b = 0; b < s.N - 1; b++) bolts[s.N + b].Strike(s.Homes[b] + Random.insideUnitCircle * (u * 0.3f), s.Homes[b + 1] + Random.insideUnitCircle * (u * 0.3f), u * 0.03f, 0.3f, 2);
                    }
                    float bright = t < 0.25f || t > 0.42f && t < 0.75f ? 1f : 0.35f;
                    for (int b = from; b <= last; b++) bolts[b].color = new Color(1f, 1f, 1f, bright * (1f - Part(t, 0.85f, 1f)));
                    cloud.rectTransform.anchoredPosition = sky + Random.insideUnitCircle * 5f;
                    dark.color = Color.Lerp(new Color(0.16f, 0.17f, 0.28f, mighty ? 0.85f : 0.45f), new Color(spark.r, spark.g, spark.b, 0.75f), bright * 0.35f);
                    for (int b = 0; b <= last; b++) s.Cards[b].anchoredPosition = s.Homes[b] + Random.insideUnitCircle * (mighty ? 6f : 3f);
                });
                for (int b = from; b <= last; b++) if (bolts[b] != null) bolts[b].enabled = false;
            }
            if (s.Root == null) yield break;
            if (mighty)
            {
                foreach (var bolt in bolts) bolt.enabled = false;
                AudioManager.Play(Sfx.Boom, 0.8f);
                Ripple(s.C, s.Look.Ripple);
                Flash(s.C, new Color(0.85f, 0.95f, 1f, 0.9f), s.Half * 2.4f + u * 2f);
                for (int i = 0; i < s.N; i++)
                {
                    Break(s, i, 2, 3, u * 1.9f, 420f, 0.75f);
                    Spray(s.Homes[i], FxSprites.Shard, Color.Lerp(spark, Color.white, 0.35f), 9, u * 3f, u * 0.22f, 0.6f, -300f);
                }
            }
            yield return Act(s, 0.65f, t =>
            {
                cloud.rectTransform.anchoredPosition = sky + new Vector2(t * t * u * 1.6f, 0f);
                cloud.color = new Color(grey.r, grey.g, grey.b, 1f - t);
                dark.color = new Color(0.16f, 0.17f, 0.28f, (mighty ? 0.85f : 0.45f) * (1f - t));
                if (mighty) return;
                for (int i = 0; i < s.N; i++) // eaten away from the top, the edge glowing
                {
                    Crop(s, i, 0f, 0f);
                    s.Cards[i].sizeDelta = new Vector2(s.W, u * (1f - t));
                    s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * t * 0.5f);
                    ((RectTransform)s.Cards[i].GetChild(0)).anchoredPosition = new Vector2(0f, u * t * 0.5f);
                    if (t > 0.94f) continue;
                    for (int k = 0; k < 2; k++)
                        Emit(s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, u * (0.5f - t)), FxSprites.Dot, new Vector2(Random.Range(-40f, 40f), Random.Range(20f, 130f)), Random.Range(0.35f, 0.8f), u * Random.Range(0.05f, 0.12f), new Color(1f, 0.82f, 0.4f), new Color(0.9f, 0.2f, 0.05f, 0f), 30f, 0f, 60f);
                }
            });
        }

        // Shadow Veil: darkness rolls in from both sides, something in it opens its eyes, and when it clears the cards are gone.
        private IEnumerator VeilShow(Show s)
        {
            float u = s.H, reach = s.Half + u * 0.9f;
            Color night = new Color(0.05f, 0.04f, 0.10f), violet = new Color(0.62f, 0.50f, 1f);
            var halo = s.Prop(FxSprites.Dot, Color.clear, new Vector2(reach * 2.6f, u * 3f), s.C);
            halo.transform.SetAsFirstSibling();
            var veils = new List<(Image img, Vector2 home, float side, float turn)>();
            int count = 14 + s.N * 2;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(-1f, 1f, i / (count - 1f)), y = Random.Range(-0.45f, 0.45f);
                Color shade = Color.Lerp(night, new Color(0.24f, 0.20f, 0.42f), Random.value * 0.7f);
                var img = s.Prop(FxSprites.Puff, Clear(shade), Vector2.one * (u * Random.Range(1.2f, 1.9f)), s.C);
                veils.Add((img, s.C + new Vector2(x * reach * 0.85f, y * u), x < 0f ? -1f : 1f, Random.Range(-50f, 50f)));
            }
            var eyes = new List<Image>();
            for (int i = 0; i < 2; i++)
            {
                var eye = s.Prop(FxSprites.Eye, Clear(violet), Vector2.one * (u * 0.62f), s.C + new Vector2((i == 0 ? -1f : 1f) * u * 0.42f, u * 0.08f));
                eye.rectTransform.localEulerAngles = new Vector3(0f, 0f, i == 0 ? -14f : 14f);
                eyes.Add(eye);
            }
            AudioManager.Play(Sfx.Whoosh, 0.7f);
            bool woke = false;
            yield return Act(s, 1.35f, t =>
            {
                float close = Tween.EaseOutCubic(Part(t, 0f, 0.38f)), open = Part(t, 0.42f, 0.52f) * (1f - Part(t, 0.90f, 1f));
                if (t > 0.66f && t < 0.71f) open = 0.1f; // one blink
                halo.color = new Color(0.30f, 0.16f, 0.60f, 0.65f * close);
                foreach (var (img, home, side, turn) in veils)
                {
                    img.rectTransform.anchoredPosition = home + new Vector2(side * (1f - close) * u * 2.2f + Mathf.Sin(t * 5f + turn) * u * 0.06f, Mathf.Cos(t * 4f + turn) * u * 0.05f);
                    img.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn * (1f + t * 1.6f));
                    img.color = new Color(img.color.r, img.color.g, img.color.b, 0.93f * close);
                }
                for (int i = 0; i < s.N; i++)
                {
                    s.Fades[i].alpha = 1f - Part(t, 0.30f, 0.46f);
                    s.Cards[i].localScale = Vector3.one * (1f - 0.15f * Part(t, 0.1f, 0.46f));
                }
                foreach (var eye in eyes)
                {
                    eye.color = new Color(0.82f, 0.72f, 1f, Mathf.Clamp01(open * 4f));
                    eye.rectTransform.localScale = new Vector3(1f, Mathf.Max(0.02f, open), 1f);
                }
                if (open > 0f && !woke)
                {
                    woke = true;
                    AudioManager.Play(Sfx.Dread, 0.35f);
                }
                if (Random.value < 0.4f) Emit(s.C + new Vector2(Random.Range(-1f, 1f) * reach, u * Random.Range(-0.5f, 0.4f)), FxSprites.Dot, new Vector2(Random.Range(-15f, 15f), u * 0.5f), 0.9f, u * 0.07f, violet, Clear(violet), 20f, 0f, 50f);
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Pop, 0.7f);
            Ripple(s.C, new Color(0.6f, 0.5f, 1f, 0.9f));
            Flash(s.C, new Color(0.75f, 0.65f, 1f, 0.7f), s.Half * 2f + u);
            Spray(s.C, FxSprites.Star, new Color(0.86f, 0.80f, 1f), 16, u * 3f, u * 0.17f, 0.8f, -60f);
            yield return Act(s, 0.6f, t => // it bursts apart and clears
            {
                float go = Tween.EaseOutCubic(t);
                halo.color = new Color(0.30f, 0.16f, 0.60f, 0.65f * (1f - t));
                foreach (var (img, home, _, turn) in veils)
                {
                    img.rectTransform.anchoredPosition = home + (home - s.C + new Vector2(0f, u * 0.3f)) * (go * 0.8f);
                    img.rectTransform.localScale = Vector3.one * (1f + 0.5f * go);
                    img.color = new Color(img.color.r, img.color.g, img.color.b, 0.93f * (1f - t));
                }
            });
        }
    }
}
