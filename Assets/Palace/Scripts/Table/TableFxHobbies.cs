using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The burns and wins of Country Barn, Power Trio, Cottage Garden, Warsaw Folk and Head Chef.
    public partial class TableFx
    {
        private static readonly Color Dust = new Color(0.86f, 0.68f, 0.45f, 0.8f), DustGone = new Color(0.6f, 0.42f, 0.25f, 0f);

        // Boot Stomp: a cowboy boot stamps along the row, one card a beat, flattening each into dust and music.
        private IEnumerator StompShow(Show s)
        {
            float u = s.H, size = u * 1.3f;
            var shadow = s.Prop(FxSprites.Dot, Color.clear, new Vector2(size, size * 0.26f), s.C);
            var boot = s.Prop(BurnArt.Boot, Color.white, Vector2.one * size, s.C + new Vector2(-s.Half - u, u * 2.4f));
            var over = new Vector2(size * 0.02f, size * 0.47f - u * 0.42f); // the sole at the foot of the card
            int hit = 0;
            yield return Act(s, 0.5f + 0.27f * s.N, t =>
            {
                float at = t * (s.N + 0.6f), f = at - Mathf.Floor(at);
                int i = Mathf.Min(s.N - 1, Mathf.FloorToInt(at));
                bool leaving = at >= s.N;
                Vector2 from = i == 0 ? s.Homes[0] + new Vector2(-u * 0.8f, u * 1.9f) : s.Homes[i - 1] + over, to = s.Homes[i] + over;
                Vector2 p;
                float turn;
                if (leaving) { p = s.Homes[s.N - 1] + over + new Vector2(u * 1.4f * f, u * 5f * f * f); turn = 20f * f; }
                else
                {
                    float move = Part(f, 0f, 0.6f), down = Part(f, 0.6f, 0.78f);
                    float lift = i == 0 ? (1f - down) * u * 0.8f : Mathf.Sin(move * Mathf.PI * 0.5f) * (1f - down * down) * u * 0.62f;
                    p = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, move)) + new Vector2(0f, lift);
                    turn = 16f * Mathf.Sin(move * Mathf.PI * 0.5f) * (1f - down);
                    if (hit <= i && f >= 0.78f) { Stomp(s, i); hit = i + 1; }
                }
                float shake = !leaving && f >= 0.78f ? Mathf.Exp(-(f - 0.78f) * 22f) : 0f;
                boot.rectTransform.anchoredPosition = p;
                boot.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn);
                boot.rectTransform.localScale = new Vector3(1f + 0.08f * shake, 1f - 0.1f * shake, 1f);
                boot.transform.SetAsLastSibling();
                shadow.rectTransform.anchoredPosition = new Vector2(p.x, s.Homes[i].y - u * 0.48f);
                shadow.color = new Color(0f, 0f, 0f, leaving ? 0f : 0.4f);
                for (int k = 0; k < hit; k++) s.Fades[k].alpha = 1f - Part(at - k, 1.1f, 1.7f);
            });
            for (; hit < s.N; hit++) Stomp(s, hit);
        }

        private void Stomp(Show s, int i)
        {
            if (s.Root == null || s.Cards[i] == null) return;
            float u = s.H;
            AudioManager.Play(Sfx.Kick, 0.7f);
            AudioManager.Play(Sfx.Pop, 0.25f);
            s.Cards[i].localScale = new Vector3(1.3f, 0.14f, 1f);
            s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * 0.44f);
            Vector2 at = s.Homes[i] - new Vector2(0f, u * 0.42f);
            for (int k = 0; k < 10; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f;
                Emit(at, FxSprites.Puff, new Vector2(side * Random.Range(0.8f, 3f), Random.Range(0.1f, 0.9f)) * u, Random.Range(0.45f, 0.75f), u * Random.Range(0.3f, 0.5f), Dust, DustGone, 40f, 60f, 0f);
            }
            for (int k = 0; k < 4; k++)
                Emit(at, FxSprites.Note(k % 3), new Vector2(Random.Range(-1.3f, 1.3f), Random.Range(1.8f, 3f)) * u, 0.9f, u * 0.28f, new Color(1f, 0.85f, 0.45f), new Color(1f, 0.6f, 0.2f, 0f), -u * 2.4f, 0f, 60f, 0.99f);
            Ripple(at, s.Look.Ripple);
        }

        // Drum Solo: two sticks hammer the cards, faster and faster, until one last crash blows them all apart.
        private IEnumerator DrumShow(Show s)
        {
            float u = s.H, size = u * 1.7f;
            var sticks = new[] { s.Prop(BurnArt.Drumstick, Color.white, Vector2.one * size, s.C), s.Prop(BurnArt.Drumstick, Color.white, Vector2.one * size, s.C) };
            Color[] lights = { new Color(0.35f, 0.88f, 1f), new Color(1f, 0.31f, 0.66f), new Color(0.6f, 0.4f, 1f), new Color(1f, 0.85f, 0.4f) };
            int hits = Mathf.Max(9, s.N * 2 + 3), done = 0;
            var struck = new float[s.N];
            for (int i = 0; i < s.N; i++) struck[i] = -9f;
            int Target(int hit) => hit * 2 % Mathf.Max(1, s.N) + (s.N % 2 == 0 && hit % s.N >= (s.N + 1) / 2 ? 1 : 0);
            // which side of the drumming each stick holds, and how it swings
            void Pose(int k, Vector2 tip, float raised, float side)
            {
                float angle = side * Mathf.Lerp(118f, 72f, raised);
                var dir = new Vector2(-Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
                sticks[k].rectTransform.anchoredPosition = tip - dir * size * 0.45f + new Vector2(0f, raised * u * 0.35f);
                sticks[k].rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
            }
            yield return Act(s, 1.75f, t =>
            {
                float beat = Mathf.Pow(t, 1.45f) * hits; // it speeds up all the way
                int now = Mathf.Min(hits - 1, Mathf.FloorToInt(beat));
                float f = beat - Mathf.Floor(beat);
                for (int k = 0; k < 2; k++)
                {
                    int mine = now % 2 == k ? now : now + 1; // the hit this stick is on, or getting ready for
                    int card = Mathf.Clamp(Target(mine), 0, s.N - 1);
                    float raised = now % 2 == k ? 1f - Mathf.Clamp01(1f - Mathf.Abs(f - 0.5f) * 3f) : 1f;
                    Pose(k, s.Homes[card] + new Vector2(0f, u * 0.1f), raised, k == 0 ? -1f : 1f);
                }
                while (done <= now && beat - done >= 0.5f)
                {
                    int card = Mathf.Clamp(Target(done), 0, s.N - 1);
                    struck[card] = t;
                    Color c = lights[done % lights.Length];
                    AudioManager.Play(Sfx.Kick, 0.55f);
                    Ripple(s.Homes[card], c);
                    for (int n = 0; n < 5; n++) Emit(s.Homes[card], n == 0 ? FxSprites.Note(done % 3) : FxSprites.Sparkle, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(0.8f, 2.4f)) * u, 0.6f, u * (n == 0 ? 0.3f : 0.2f), c, Clear(c), -u * 3f, n == 0 ? 0f : 200f, 0f);
                    done++;
                }
                for (int i = 0; i < s.N; i++)
                {
                    float since = t - struck[i], dip = Mathf.Exp(-since * 26f) * Mathf.Cos(since * 90f);
                    s.Cards[i].localScale = new Vector3(1f + 0.12f * dip, 1f - 0.2f * dip, 1f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, 7f * dip * (i % 2 == 0 ? 1f : -1f));
                    s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (u * 0.035f * Part(t, 0.55f, 1f));
                }
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Boom, 0.6f);
            AudioManager.Play(Sfx.Crack, 0.4f);
            for (int i = 0; i < s.N; i++)
            {
                Ripple(s.Homes[i], lights[i % lights.Length]);
                Spray(s.Homes[i], FxSprites.Sparkle, lights[(i + 1) % lights.Length], 12, u * 3f, u * 0.28f);
            }
            yield return Act(s, 0.55f, t =>
            {
                float go = 1f - (1f - t) * (1f - t);
                for (int i = 0; i < s.N; i++)
                {
                    float side = s.N > 1 ? i / (s.N - 1f) * 2f - 1f : 0.3f;
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(side * u * 1.1f, u * 1.3f) * go;
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, -side * 260f * go);
                    s.Cards[i].localScale = Vector3.one * (1f + 0.5f * go);
                    s.Fades[i].alpha = 1f - Part(t, 0.35f, 0.95f);
                }
                for (int k = 0; k < 2; k++)
                {
                    Pose(k, s.C + new Vector2((k == 0 ? -1f : 1f) * u * 0.3f, u * 0.1f), 1f + t, k == 0 ? -1f : 1f);
                    sticks[k].color = new Color(1f, 1f, 1f, 1f - Part(t, 0.5f, 1f));
                }
            });
        }

        private static readonly int[] BedOrder = { 0, 1, 4, 3, 2 }; // which flower grows on which card

        // Full Bloom: a watering can sprinkles the row; a flower springs from every card and scatters it as petals.
        private IEnumerator BloomShow(Show s)
        {
            float u = s.H, size = u * 1.25f;
            var blooms = new List<Image>();
            for (int i = 0; i < s.N; i++) blooms.Add(s.Prop(BurnArt.Stem(BedOrder[i % 5]), Color.white, Vector2.one * size, s.Homes[i]));
            foreach (var b in blooms) { b.rectTransform.pivot = new Vector2(0.5f, 0.02f); b.rectTransform.localScale = Vector3.zero; }
            var can = s.Prop(BurnArt.WateringCan, Color.clear, Vector2.one * u * 1.1f, s.C);
            float left = s.C.x - s.Half - u * 1.1f, right = s.C.x + s.Half - u * 0.2f;
            Color drop = new Color(0.72f, 0.92f, 1f, 0.95f), petal = Color.white;
            var popped = new bool[s.N];
            var burst = new bool[s.N];
            AudioManager.Play(Sfx.Glug, 0.45f);
            yield return Act(s, 2.3f, t =>
            {
                float walk = Part(t, 0.06f, 0.5f), tip = Part(t, 0f, 0.1f) * (1f - Part(t, 0.5f, 0.6f));
                var at = new Vector2(Mathf.Lerp(left, right, walk), s.C.y + u * 0.9f + Mathf.Sin(t * 26f) * u * 0.03f);
                can.rectTransform.anchoredPosition = at;
                can.rectTransform.localEulerAngles = new Vector3(0f, 0f, -34f * tip);
                can.color = new Color(1f, 1f, 1f, Part(t, 0f, 0.05f) * (1f - Part(t, 0.54f, 0.64f)));
                Vector2 rose = at + new Vector2(u * 0.48f, -u * 0.1f);
                if (tip > 0.9f)
                    for (int n = 0; n < 2; n++) Emit(rose + Random.insideUnitCircle * u * 0.1f, FxSprites.Dot, new Vector2(Random.Range(0.1f, 1f), Random.Range(-1.2f, -0.4f)) * u, 0.5f, u * Random.Range(0.06f, 0.1f), drop, Clear(drop), -u * 7f, 0f, 0f);
                for (int i = 0; i < s.N; i++)
                {
                    float wet = 0.08f + 0.42f * Mathf.Clamp01((s.Homes[i].x - left - u * 0.75f) / Mathf.Max(1f, right - left)), grow = Part(t, wet, wet + 0.17f), gone = Part(t, 0.72f + 0.025f * i, 0.86f + 0.025f * i);
                    blooms[i].rectTransform.anchoredPosition = s.Homes[i] - new Vector2(0f, u * 0.5f);
                    float up = grow <= 0f ? 0f : UIMotion.BackOut(grow);
                    blooms[i].rectTransform.localScale = new Vector3(up * (1f + 0.35f * gone), up * (1f + 0.35f * gone), 1f);
                    blooms[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 5f * Mathf.Sin(t * 22f + i * 1.4f) * grow);
                    blooms[i].color = new Color(1f, 1f, 1f, 1f - gone);
                    s.Fades[i].alpha = 1f - Part(t, wet + 0.1f, wet + 0.3f);
                    s.Cards[i].localScale = Vector3.one * (1f - 0.12f * grow);
                    if (!popped[i] && grow > 0.05f) { popped[i] = true; AudioManager.Play(Sfx.Pop, 0.4f); }
                    if (burst[i] || gone <= 0f) continue;
                    burst[i] = true;
                    AudioManager.Play(Sfx.Reveal, 0.35f);
                    petal = BloomTints[BedOrder[i % 5]];
                    for (int n = 0; n < 14; n++)
                        Emit(s.Homes[i] + new Vector2(0f, u * 0.25f), FxSprites.Petal, Random.insideUnitCircle * u * 2.4f + new Vector2(0f, u * 0.8f), Random.Range(0.7f, 1.2f), u * Random.Range(0.16f, 0.28f), Color.Lerp(petal, Color.white, Random.value * 0.4f), Clear(petal), -u * 1.6f, Random.Range(-260f, 260f), 90f);
                }
            });
        }

        private static readonly Color[] BloomTints = { new Color(1f, 0.78f, 0.15f), new Color(1f, 0.55f, 0.72f), Color.white, new Color(0.93f, 0.2f, 0.18f), new Color(0.45f, 0.55f, 1f) };

        // Mermaid's Sword: the mermaid leaps from the river, her sword flashes through the row, and it falls apart in poppies.
        private IEnumerator SwordShow(Show s)
        {
            float u = s.H, size = u * 1.85f, tilt = Mathf.Min(11f, Mathf.Atan2(u * 0.26f, s.Half) * Mathf.Rad2Deg), length = s.Half * 2f + u * 0.9f;
            var way = new Vector2(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad));
            var maid = s.Prop(BurnArt.Syrenka, Color.white, Vector2.one * size, s.C);
            maid.transform.SetAsFirstSibling(); // behind the cards
            var line = s.Prop(FxSprites.Streak, Color.clear, new Vector2(length * 1.15f, u * 0.5f), s.C);
            line.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
            Color spray = new Color(0.8f, 0.96f, 1f, 0.95f);
            void Splash(float strength)
            {
                for (int n = 0; n < 26; n++)
                    Emit(s.C + new Vector2(Random.Range(-0.8f, 0.8f) * u, -u * 0.55f), FxSprites.Dot, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1f, 3.4f)) * u * strength, Random.Range(0.5f, 0.9f), u * Random.Range(0.08f, 0.2f), spray, new Color(0.3f, 0.7f, 0.95f, 0f), -u * 6f, 0f, 0f);
            }
            Splash(1f);
            AudioManager.Play(Sfx.Splash, 0.6f);
            yield return Act(s, 0.6f, t =>
            {
                float up = UIMotion.BackOut(Part(t, 0f, 0.75f));
                maid.rectTransform.anchoredPosition = s.C + new Vector2(0f, Mathf.LerpUnclamped(-u * 1.2f, u * 0.6f, up));
                maid.rectTransform.localEulerAngles = new Vector3(0f, 0f, 14f * Part(t, 0.5f, 1f));
                maid.color = new Color(1f, 1f, 1f, Part(t, 0f, 0.2f));
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Slash, 0.8f);
            yield return Act(s, 0.2f, t =>
            {
                maid.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(14f, -34f, t));
                line.rectTransform.localScale = new Vector3(Mathf.Max(0.01f, t), 1f, 1f);
                line.rectTransform.anchoredPosition = s.C + way * (length * 0.5f * (t - 1f));
                line.color = new Color(1f, 0.97f, 0.85f, 0.95f);
            });
            if (s.Root == null) yield break;
            var halves = new List<(RectTransform rt, CanvasGroup fade, Vector2 from, bool top)>();
            for (int i = 0; i < s.N; i++)
            {
                foreach (bool top in new[] { true, false })
                {
                    var (rt, fade) = HalfCard(s, i, tilt, top);
                    halves.Add((rt, fade, rt.anchoredPosition, top));
                }
                s.Cards[i].gameObject.SetActive(false);
                for (int n = 0; n < 9; n++)
                    Emit(s.Homes[i], n % 3 == 0 ? BurnArt.Bloom(n % 2 == 0 ? 3 : 5) : FxSprites.Petal, Random.insideUnitCircle * u * 2f + new Vector2(0f, u * 0.9f), Random.Range(0.8f, 1.2f), u * (n % 3 == 0 ? 0.32f : 0.2f), n % 3 == 0 || n % 2 == 0 ? Color.white : new Color(0.9f, 0.12f, 0.2f), new Color(1f, 1f, 1f, 0f), -u * 2.4f, Random.Range(-240f, 240f), 50f, n % 3 == 0 ? 0.99f : 1f);
            }
            AudioManager.Play(Sfx.Pop, 0.4f);
            line.rectTransform.anchoredPosition = s.C;
            bool dived = false;
            yield return Act(s, 0.95f, t =>
            {
                line.color = new Color(1f, 0.97f, 0.85f, 0.95f * (1f - Part(t, 0f, 0.3f)));
                foreach (var h in halves)
                {
                    float k = Part(t, 0.08f, 0.9f);
                    h.rt.anchoredPosition = h.from + way * ((h.top ? 0.4f : -0.25f) * u * k) + new Vector2(0f, (h.top ? 0.5f * k - 0.9f * k * k : -1.3f * k * k) * u);
                    h.rt.localEulerAngles = new Vector3(0f, 0f, (h.top ? -34f : 24f) * k);
                    h.fade.alpha = 1f - Part(t, 0.5f, 0.92f);
                }
                float dive = Part(t, 0.35f, 0.85f);
                maid.rectTransform.anchoredPosition = s.C + new Vector2(0f, Mathf.Lerp(u * 0.6f, -u * 1.3f, dive * dive));
                maid.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.7f, 0.88f));
                if (!dived && dive > 0.7f) { dived = true; Splash(0.7f); AudioManager.Play(Sfx.Splash, 0.4f); }
            });
        }

        // Flaming Pan: the cards tumble into a frying pan, are tossed like a pancake, and go up in one great flame.
        private IEnumerator PanShow(Show s)
        {
            float u = s.H, size = u * 2.7f;
            var pan = s.Prop(BurnArt.PanSide, Color.white, Vector2.one * size, s.C);
            pan.transform.SetAsFirstSibling();
            Vector2 rest = s.C + new Vector2(size * 0.11f, -u * 0.62f); // the dish sits left of the drawing's middle
            bool lit = false;
            int thrown = 0;
            AudioManager.Play(Sfx.Whoosh, 0.35f);
            yield return Act(s, 2.25f, t =>
            {
                float come = Part(t, 0f, 0.14f), fall = Part(t, 0.12f, 0.3f), toss = Part(t, 0.36f, 0.74f), fire = Part(t, 0.72f, 0.95f), leave = Part(t, 0.9f, 1f);
                float jerk = Mathf.Sin(Part(t, 0.31f, 0.42f) * Mathf.PI) - 0.5f * Mathf.Sin(Part(t, 0.72f, 0.78f) * Mathf.PI);
                Vector2 at = rest + new Vector2(u * 3f * (1f - come) * (1f - come) + u * 3f * leave * leave, u * 0.28f * jerk);
                pan.rectTransform.anchoredPosition = at;
                pan.rectTransform.localEulerAngles = new Vector3(0f, 0f, -9f * jerk);
                pan.color = new Color(1f, 1f, 1f, 1f - Part(leave, 0.5f, 1f));
                Vector2 dish = at + new Vector2(-size * 0.11f, u * 0.1f);
                for (int i = 0; i < s.N; i++)
                {
                    float side = s.N > 1 ? i / (s.N - 1f) * 2f - 1f : 0f, high = 4f * toss * (1f - toss);
                    Vector2 heap = dish + new Vector2(side * size * 0.16f, u * 0.05f * (i % 3));
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i], heap, fall * fall) + new Vector2(side * u * 0.5f * high, u * (1.3f + 0.18f * (i % 2)) * high);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, side * -20f * fall + (i % 2 == 0 ? 360f : -360f) * toss);
                    s.Cards[i].localScale = new Vector3(Mathf.Lerp(1f, 0.62f, fall), Mathf.Lerp(1f, 0.62f, fall) * (1f - 0.55f * fall * (1f - high)), 1f);
                    s.Fades[i].alpha = 1f - Part(fire, 0.1f, 0.6f);
                }
                if (thrown == 0 && t > 0.3f) { thrown = 1; AudioManager.Play(Sfx.CardPlay, 0.5f); }
                if (thrown == 1 && t > 0.37f) { thrown = 2; AudioManager.Play(Sfx.Whoosh, 0.45f); }
                if (come >= 1f && leave <= 0f && Random.value < 0.35f)
                    Emit(dish + new Vector2(Random.Range(-0.8f, 0.8f) * u, 0f), FxSprites.Puff, new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.5f, 1f)) * u, 0.7f, u * 0.3f, new Color(1f, 1f, 1f, 0.35f), new Color(1f, 1f, 1f, 0f), 20f, 40f, 20f);
                if (!lit && fire > 0f)
                {
                    lit = true;
                    AudioManager.Play(Sfx.Burn, 0.8f);
                    Ripple(dish, s.Look.Ripple);
                    for (int n = 0; n < 7; n++) Emit(dish, BurnArt.Food(n), new Vector2(Random.Range(-2f, 2f), Random.Range(2f, 3.6f)) * u, 1.1f, u * 0.36f, Color.white, new Color(1f, 1f, 1f, 0f), -u * 5f, Random.Range(-300f, 300f), 0f, 0.99f);
                }
                if (fire <= 0f || fire >= 0.85f) return;
                for (int n = 0; n < 6; n++)
                    Emit(dish + new Vector2(Random.Range(-1f, 1f) * size * 0.26f, 0f), FxSprites.Dot, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(2f, 4.6f)) * u, Random.Range(0.3f, 0.6f), u * Random.Range(0.35f, 0.75f), new Color(1f, Random.Range(0.6f, 0.95f), 0.25f, 0.95f), new Color(0.95f, 0.15f, 0.02f, 0f), 60f, 0f, 60f);
            });
        }

        // The five wins: pictures spring up along the bottom and dance, while more come raining down.
        private IEnumerator PopUpSignature(CelebrationStyle style, RectTransform root, float k, float hw, float hh)
        {
            Sprite[] stand, rain;
            Color[] tints = { Color.white };
            float tall = 0.9f, beat = 5f;
            switch (style)
            {
                case CelebrationStyle.BarnDance: stand = new[] { BurnArt.Boot, BurnArt.Guitar, BurnArt.Boot }; rain = new[] { BurnArt.CowboyHat, FxSprites.Note(0), FxSprites.Note(1) }; tints = new[] { Color.white, new Color(1f, 0.86f, 0.5f) }; beat = 8f; AudioManager.Play(Sfx.Boing, 0.5f); break;
                case CelebrationStyle.StandingOvation: stand = new[] { BurnArt.Electric(0), BurnArt.Electric(1) }; rain = new[] { FxSprites.Note(0), FxSprites.Note(1), FxSprites.Note(2) }; tints = new[] { new Color(0.4f, 0.9f, 1f), new Color(1f, 0.4f, 0.7f), new Color(1f, 0.85f, 0.4f) }; tall = 1.1f; beat = 9f; AudioManager.Play(Sfx.Kick, 0.7f); break;
                case CelebrationStyle.GardenParty: stand = new[] { BurnArt.Stem(0), BurnArt.Stem(1), BurnArt.Stem(3), BurnArt.Stem(2), BurnArt.Stem(4) }; rain = new[] { BurnArt.Bloom(1), BurnArt.Bloom(2), BurnArt.Bloom(4) }; tall = 1.05f; beat = 3.5f; AudioManager.Play(Sfx.Reveal, 0.6f); break;
                case CelebrationStyle.FolkFestival: stand = new[] { BurnArt.Cockerel, BurnArt.Bloom(5), BurnArt.Cockerel, BurnArt.Bloom(3), BurnArt.Cockerel, BurnArt.Bloom(5) }; rain = new[] { BurnArt.Bloom(5), BurnArt.Bloom(3), BurnArt.Bloom(4) }; tall = 0.8f; beat = 7f; AudioManager.Play(Sfx.Boing, 0.5f); break;
                default: stand = new[] { BurnArt.ChefHat, BurnArt.PanTop, BurnArt.ChefHat }; rain = new[] { BurnArt.Food(0), BurnArt.Food(1), BurnArt.Food(2), BurnArt.Food(3), BurnArt.Food(4), BurnArt.Food(5) }; tall = 0.8f; beat = 6f; AudioManager.Play(Sfx.Pop, 0.6f); break;
            }
            var row = new List<(Image img, float x, float size, float late)>();
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float x = (i / (count - 1f) * 2f - 1f) * 0.92f;
                float size = hh * tall * (i % 2 == 0 ? 1f : 0.86f);
                row.Add((Layered(root, stand[i % stand.Length], Color.white, Vector2.one * size, new Vector2(x * hw, -hh * 3f)), x * hw, size, 0.06f * Mathf.Abs(i - count / 2)));
            }
            float time = 0f, owed = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float gone = Mathf.Clamp01((time - 2.2f) / 0.4f);
                for (int i = 0; i < row.Count; i++)
                {
                    var p = row[i];
                    float up = UIMotion.BackOut(Mathf.Clamp01((time - p.late) / 0.5f)) - gone * gone, swing = Mathf.Sin(time * beat + i * Mathf.PI);
                    p.img.rectTransform.anchoredPosition = new Vector2(p.x, -hh + p.size * 0.44f - (1f - up) * p.size * 1.3f + Mathf.Abs(swing) * p.size * 0.06f);
                    p.img.rectTransform.localEulerAngles = new Vector3(0f, 0f, 8f * swing);
                    p.img.rectTransform.localScale = new Vector3(p.x > 1f ? -1f : 1f, 1f, 1f);
                }
                owed += time < 2.1f ? Time.unscaledDeltaTime * 26f : 0f;
                for (; owed >= 1f; owed -= 1f)
                {
                    Sprite bit = rain[Random.Range(0, rain.Length)];
                    Color c = FxSprites.IsNote(bit) || style == CelebrationStyle.StandingOvation ? tints[Random.Range(0, tints.Length)] : Color.white;
                    Emit(new Vector2(Random.Range(-1f, 1f) * hw, hh * 1.1f), bit, new Vector2(Random.Range(-60f, 60f), -Random.Range(300f, 620f)) * k, 1.8f, Random.Range(70f, 125f) * k, c, Clear(c), -460f * k, FxSprites.IsNote(bit) ? 0f : Random.Range(-220f, 220f), 0f, 0.99f);
                }
                yield return null;
            }
            foreach (var p in row) if (p.img != null) Destroy(p.img.gameObject);
        }
    }
}
