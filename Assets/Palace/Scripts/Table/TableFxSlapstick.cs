using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The silly burns: One Ton, Knockout, Clean Sweep and Burnt Toast.
    public partial class TableFx
    {
        private static readonly Color Grit = new Color(0.80f, 0.76f, 0.70f, 0.85f), GritGone = new Color(0.55f, 0.52f, 0.48f, 0f);

        // Everything in the show jolts, less and less. Call it every frame with how hard (0 = still).
        private static void Jolt(Show s, float hard) => s.Root.anchoredPosition = hard > 0.01f ? Random.insideUnitCircle * (s.H * 0.07f * hard) : Vector2.zero;

        // Dust thrown out along the floor to both sides.
        private void Skirt(Vector2 at, float half, float u, int count)
        {
            for (int k = 0; k < count; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f;
                Emit(at + new Vector2(side * half * Random.Range(0.7f, 1f), u * 0.04f), FxSprites.Puff, new Vector2(side * Random.Range(0.6f, 3.2f), Random.Range(0.1f, 1f)) * u,
                    Random.Range(0.5f, 0.9f), u * Random.Range(0.3f, 0.6f), Grit, GritGone, 30f, 60f, 0f);
            }
        }

        // One Ton: a whistle, a growing shadow, and a great iron weight. One card slips out of the way, but not for long.
        private IEnumerator TonShow(Show s)
        {
            float u = s.H, floor = s.C.y - u * 0.5f;
            int last = s.N - 1, under = Mathf.Max(1, last); // how many it catches the first time
            float middle = (s.Homes[0].x + s.Homes[under - 1].x) * 0.5f;
            float wide = Mathf.Clamp((s.Homes[under - 1].x - s.Homes[0].x + s.W + u * 0.3f) / 0.95f, u * 1.9f, u * 3.1f), half = wide * 0.475f;
            Vector2 land = new Vector2(middle, floor), safe = new Vector2(middle + half + s.W * 0.72f, s.C.y), sky = new Vector2(0f, u * 5.4f);

            var shadow = s.Prop(FxSprites.Dot, Color.clear, new Vector2(wide * 1.2f, u * 0.34f), land);
            shadow.transform.SetAsFirstSibling();
            var cracks = new Image[10];
            for (int i = 0; i < cracks.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                cracks[i] = s.Prop(FxSprites.Streak, Color.clear, new Vector2(u * Random.Range(0.7f, 1.3f), u * 0.055f), land + new Vector2(side * half * Random.Range(0.55f, 1.05f), u * 0.01f));
                cracks[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, side * Random.Range(-38f, -6f));
                cracks[i].transform.SetAsFirstSibling();
            }
            var weight = s.Prop(BurnArt.TonWeight, Color.white, new Vector2(wide, Mathf.Min(wide * 0.85f, u * (table != null ? 2.4f : 1.72f))), land + sky);
            weight.rectTransform.pivot = new Vector2(0.5f, 0.016f);

            void Flatten(int i, float x)
            {
                s.Cards[i].localScale = new Vector3(1.35f, 0.05f, 1f);
                s.Cards[i].localEulerAngles = Vector3.zero;
                s.Cards[i].anchoredPosition = new Vector2(x, floor + u * 0.03f);
            }
            void Slam(Vector2 at, float hard)
            {
                Sound(Sfx.Clang, hard);
                Sound(Sfx.Boom, 0.55f * hard);
                Buzz();
                Skirt(at, half, u, 22);
                Ripple(at, s.Look.Ripple);
            }
            void Settle(float t) => weight.rectTransform.localScale = new Vector3(1f + 0.05f * Mathf.Exp(-t * 7f) * Mathf.Cos(t * 34f), 1f - 0.07f * Mathf.Exp(-t * 7f) * Mathf.Cos(t * 34f), 1f);

            Sound(Sfx.Whistle);
            yield return Act(s, 0.95f, t => // it's coming: they shiver, and the last one tiptoes off
            {
                shadow.rectTransform.localScale = Vector3.one * (0.25f + 0.75f * t);
                shadow.color = new Color(0f, 0f, 0f, 0.6f * t);
                for (int i = 0; i < s.N; i++)
                {
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 70f + i * 2f) * 3.5f * t);
                    if (i != last || s.N == 1) continue;
                    float go = Part(t, 0.42f, 0.95f), hop = go * 3f;
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i], safe, (Mathf.Floor(hop) + Mathf.SmoothStep(0f, 1f, hop - Mathf.Floor(hop))) / 3f) + new Vector2(0f, Mathf.Abs(Mathf.Sin(go * Mathf.PI * 3f)) * u * 0.13f);
                    if (go > 0f) s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(go * Mathf.PI * 6f) * 7f);
                }
            });
            if (s.Root == null) yield break;
            yield return Act(s, 0.17f, t => weight.rectTransform.anchoredPosition = land + sky * (1f - t * t));
            if (s.Root == null) yield break;
            for (int i = 0; i < under; i++) Flatten(i, under > 1 ? middle + half * 0.84f * (i / (under - 1f) * 2f - 1f) : middle);
            Slam(land, 1f);
            yield return Act(s, s.N > 1 ? 0.72f : 0.45f, t => // a silence. The one that got away has a look, and lets out a breath
            {
                Jolt(s, 1f - Part(t, 0f, 0.4f));
                Settle(t * 1.4f);
                foreach (var crack in cracks) crack.color = new Color(0.07f, 0.05f, 0.05f, 0.75f * Part(t, 0f, 0.06f));
                if (s.N == 1) return;
                float peer = Mathf.Sin(Part(t, 0.25f, 0.95f) * Mathf.PI), sigh = Part(t, 0.55f, 0.85f);
                s.Cards[last].localEulerAngles = new Vector3(0f, 0f, 13f * peer);
                s.Cards[last].localScale = new Vector3(1f + 0.06f * Mathf.Sin(sigh * Mathf.PI), 1f - 0.09f * Mathf.Sin(sigh * Mathf.PI), 1f);
                if (sigh > 0f && sigh < 0.5f && Random.value < 0.4f)
                    Emit(safe + new Vector2(u * 0.3f, u * 0.44f), FxSprites.Dot, new Vector2(Random.Range(0.2f, 0.9f), Random.Range(0.5f, 1.2f)) * u, 0.5f, u * 0.07f, new Color(0.65f, 0.88f, 1f), new Color(0.65f, 0.88f, 1f, 0f), -u * 4f, 0f, 0f);
            });
            if (s.Root == null) yield break;
            if (s.N > 1)
            {
                Sound(Sfx.Creak, 0.5f);
                Vector2 second = new Vector2(safe.x, floor);
                yield return Act(s, 0.46f, t => // the weight leans, hops across, and gets that one too
                {
                    float hop = Part(t, 0.3f, 1f);
                    weight.rectTransform.anchoredPosition = Vector2.Lerp(land, second, hop * hop) + new Vector2(0f, Mathf.Sin(hop * Mathf.PI) * u * (table != null ? 0.9f : 0.55f));
                    weight.rectTransform.localEulerAngles = new Vector3(0f, 0f, hop > 0f ? -15f * Mathf.Sin(hop * Mathf.PI) : 5f * Mathf.Sin(Part(t, 0f, 0.3f) * Mathf.PI));
                    shadow.rectTransform.anchoredPosition = Vector2.Lerp(land, second, hop);
                    s.Cards[last].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 90f) * 5f * hop);
                });
                if (s.Root == null) yield break;
                Flatten(last, safe.x + half * 0.5f);
                land = second;
                weight.rectTransform.anchoredPosition = land;
                Slam(land, 0.9f);
                yield return Act(s, 0.3f, t => { Jolt(s, 0.8f * (1f - t)); Settle(t * 0.7f); });
                if (s.Root == null) yield break;
            }
            Sound(Sfx.Whoosh, 0.4f);
            yield return Act(s, 0.34f, t => // hoisted away
            {
                Jolt(s, 0f);
                weight.rectTransform.anchoredPosition = land + sky * (t * t);
                weight.rectTransform.localScale = new Vector3(1f - 0.06f * t, 1f + 0.1f * t, 1f);
                shadow.color = new Color(0f, 0f, 0f, 0.6f * (1f - t));
                for (int i = 0; i < s.N; i++) s.Cards[i].localScale = new Vector3(1.35f, 0.05f + 0.05f * Mathf.Sin(t * Mathf.PI), 1f); // paper-thin, and a bit springy
            });
            if (s.Root == null) yield break;
            int gone = 0;
            yield return Act(s, 0.2f + 0.07f * s.N, t => // and with a pop each, there's nothing left
            {
                foreach (var crack in cracks) crack.color = new Color(0.07f, 0.05f, 0.05f, 0.75f * (1f - t));
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, i / (s.N + 1f) * 0.8f, i / (s.N + 1f) * 0.8f + 0.25f);
                    s.Cards[i].localScale = new Vector3(1.35f * (1f - k * k), 0.05f, 1f);
                    if (k < 1f || gone != i) continue;
                    gone = i + 1;
                    s.Fades[i].alpha = 0f;
                    Sound(Sfx.Pop, 0.6f);
                    Spray(s.Cards[i].anchoredPosition, FxSprites.Puff, Grit, 5, u * 0.9f, u * 0.26f, 0.4f, 20f);
                }
            });
        }

        // Burnt Toast: in they go, down goes the lever, and up they come. Somebody had it on the wrong number.
        private IEnumerator ToastShow(Show s)
        {
            float u = s.H, size = u * 1.9f, foot = s.C.y - u * 0.98f;
            Vector2 stand = new Vector2(s.C.x, foot + size * 0.443f), below = new Vector2(0f, -u * 1.9f), slot = stand + new Vector2(-size * 0.01f, size * 0.205f);
            Vector2 leverUp = new Vector2(size * 0.328f, size * 0.10f), leverDown = new Vector2(size * 0.328f, -size * 0.085f);
            var glow = s.Prop(FxSprites.Dot, Color.clear, new Vector2(size * 0.95f, size * 0.42f), slot);
            glow.transform.SetAsFirstSibling();
            var toaster = s.Prop(BurnArt.Toaster, Color.white, Vector2.one * size, stand + below);
            var lever = s.Prop(BurnArt.ToasterLever, Color.white, Vector2.one * (size * 0.17f), stand + below + leverUp);
            void Place(Vector2 at, float pressed) { toaster.rectTransform.anchoredPosition = at; lever.rectTransform.anchoredPosition = at + Vector2.Lerp(leverUp, leverDown, pressed); }

            yield return Act(s, 0.34f, t =>
            {
                Place(stand + below * (1f - UIMotion.BackOut(t)), 0f);
                for (int i = 0; i < s.N; i++) s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(0f, u * 0.5f * Tween.EaseInOut(t));
            });
            if (s.Root == null) yield break;
            int dropped = 0;
            float each = 1f / (s.N + 1.6f);
            yield return Act(s, 0.3f + 0.17f * s.N, t => // hop, and down into the slot
            {
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, i * each, (i + 2.6f) * each), hop = Part(k, 0f, 0.5f), sink = Part(k, 0.5f, 1f);
                    Vector2 over = slot + new Vector2((i % 2 == 0 ? -1f : 1f) * s.W * 0.28f, u * 0.5f);
                    s.Cards[i].sizeDelta = new Vector2(s.W, u * (1f - sink));
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i] + new Vector2(0f, u * 0.5f), over, Tween.EaseInOut(hop)) + new Vector2(0f, Mathf.Sin(hop * Mathf.PI) * u * 0.16f - u * 0.5f * sink);
                    if (sink < 1f || dropped != i) continue;
                    dropped = i + 1;
                    s.Fades[i].alpha = 0f;
                    Sound(Sfx.CardPlay, 0.7f);
                }
                toaster.rectTransform.localScale = new Vector3(1f, 1f - 0.03f * Mathf.Sin(t * s.N * 9f), 1f);
            });
            if (s.Root == null) yield break;
            Sound(Sfx.Kick, 0.45f);
            yield return Act(s, 0.14f, t => Place(stand - new Vector2(0f, u * 0.03f * Mathf.Sin(t * Mathf.PI)), t * t));
            if (s.Root == null) yield break;
            Sound(Sfx.Sizzle, 0.8f);
            yield return Act(s, 0.85f, t => // hotter, and hotter, and... is that smoke?
            {
                Place(stand + Random.insideUnitCircle * (u * 0.03f * t * t), 1f);
                glow.color = new Color(1f, Mathf.Lerp(0.62f, 0.3f, t), 0.12f, t * (0.85f + 0.15f * Mathf.Sin(t * 60f)));
                float black = Mathf.Lerp(0.75f, 0.16f, t);
                if (Random.value < 0.25f + 0.6f * t)
                    Emit(slot + new Vector2(Random.Range(-0.3f, 0.3f) * size, 0f), FxSprites.Puff, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.6f, 1.5f)) * u, Random.Range(0.5f, 0.9f), u * Random.Range(0.2f, 0.2f + 0.35f * t),
                        new Color(black, black, black, 0.7f), new Color(black, black, black, 0f), 60f, 60f, 0f);
            });
            if (s.Root == null) yield break;
            Sound(Sfx.Toaster, 1.1f);
            Sound(Sfx.Boing, 0.35f);
            var toast = new Image[s.N];
            var way = new Vector2[s.N];
            for (int i = 0; i < s.N; i++)
            {
                toast[i] = s.Prop(BurnArt.Toast, Color.white, Vector2.one * (u * 0.78f), slot);
                toast[i].transform.SetSiblingIndex(toaster.transform.GetSiblingIndex()); // up out of the slot, from behind its edge
                way[i] = new Vector2((s.N > 1 ? i / (s.N - 1f) * 2f - 1f : 0f) * u * 1.5f, u * (table != null ? Random.Range(0.72f, 1f) : Random.Range(0.42f, 0.56f)));
            }
            Skirt(slot, size * 0.2f, u, 8);
            int crumbled = 0;
            yield return Act(s, 1.05f, t => // up they go, black as coal, and away in crumbs
            {
                Place(stand + new Vector2(0f, u * 0.16f * Mathf.Sin(Part(t, 0f, 0.28f) * Mathf.PI)), 1f - Part(t, 0f, 0.06f));
                glow.color = new Color(1f, 0.3f, 0.12f, 1f - Part(t, 0f, 0.4f));
                for (int i = 0; i < s.N; i++)
                {
                    float up = Part(t, 0f, 0.5f), end = 0.55f + 0.33f * i / s.N;
                    toast[i].rectTransform.anchoredPosition = slot + new Vector2(way[i].x * up, way[i].y * Mathf.Sin(up * Mathf.PI * 0.5f) - u * 0.25f * Part(t, 0.5f, 1f));
                    toast[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, (i % 2 == 0 ? -1f : 1f) * 400f * (1f - (1f - up) * (1f - up)));
                    if (t < end || crumbled != i) continue;
                    crumbled = i + 1;
                    toast[i].gameObject.SetActive(false);
                    Vector2 at = toast[i].rectTransform.anchoredPosition;
                    Sound(Sfx.Crack, 0.35f);
                    Spray(at, null, new Color(0.16f, 0.09f, 0.06f), 12, u * 1.1f, u * 0.10f, 0.6f, -500f);
                    Spray(at, FxSprites.Puff, new Color(0.14f, 0.12f, 0.12f, 0.75f), 5, u * 0.5f, u * 0.42f, 0.6f, 40f);
                }
            });
            if (s.Root == null) yield break;
            yield return Act(s, 0.22f, t => Place(stand + below * (t * t), 0f));
        }

        // Clean Sweep: a vacuum cleaner trundles in and swallows the lot. Its bag has never been so full.
        private IEnumerator SweepShow(Show s)
        {
            float u = s.H, size = u * 1.85f, foot = s.C.y - u * 0.62f;
            Vector2 neck = new Vector2(-0.032f, -0.071f) * size, mouth = new Vector2(0.47f, -0.37f) * size;
            float start = s.C.x - s.Half - size * 1.15f, end = s.Homes[s.N - 1].x - size * 0.30f, y = foot + size * 0.491f;
            var body = s.Prop(BurnArt.VacBody, Color.white, Vector2.one * size, new Vector2(start, y));
            var bag = s.Prop(BurnArt.VacBag, Color.white, Vector2.one * size, new Vector2(start, y) + neck);
            bag.rectTransform.pivot = new Vector2(0.468f, 0.429f);
            int eaten = 0;
            float full = 0.72f, swell = 0.72f;
            Vector2 at = body.rectTransform.anchoredPosition;
            void Place(Vector2 p, float turn, float wobble)
            {
                at = p;
                swell = Mathf.Lerp(swell, full, 1f - Mathf.Exp(-Dt * 14f));
                body.rectTransform.anchoredPosition = p;
                body.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn);
                bag.rectTransform.anchoredPosition = p + (Vector2)(Quaternion.Euler(0f, 0f, turn) * neck);
                bag.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn + wobble * 4f);
                bag.rectTransform.localScale = new Vector3(swell * (1f + 0.07f * wobble), swell * (1f - 0.05f * wobble), 1f);
            }

            Sound(Sfx.Vacuum, 1.1f);
            yield return Act(s, 0.95f + 0.16f * s.N, t =>
            {
                float shake = Mathf.Sin(t * 130f);
                Place(new Vector2(Mathf.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t)), y + u * 0.008f * shake), 0.5f * shake, shake * 0.5f);
                Vector2 nozzle = at + mouth;
                for (int i = 0; i < s.N; i++)
                {
                    if (i < eaten) continue;
                    float k = Part(nozzle.x - s.Homes[i].x, -u * 1.15f, -u * 0.05f); // pulled long and thin towards the nozzle
                    if (t >= 1f) k = 1f;
                    Vector2 pull = nozzle - s.Homes[i];
                    s.Cards[i].anchoredPosition = s.Homes[i] + pull * (k * k) + Random.insideUnitCircle * (u * 0.02f * Mathf.Sin(k * Mathf.PI));
                    s.Cards[i].localScale = new Vector3(1f - 0.88f * k * k, 1f + 0.45f * Mathf.Sin(k * Mathf.PI) - 0.72f * k * k, 1f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, 62f * k);
                    if (k < 1f || i != eaten) continue;
                    eaten = i + 1;
                    s.Fades[i].alpha = 0f;
                    full += 0.5f / s.N;
                    swell += 0.14f; // a lump goes up into the bag
                    Sound(Sfx.Pop, 0.8f);
                }
                if (t > 0.1f && t < 0.95f) // bits of fluff going the same way
                {
                    Vector2 from = nozzle + new Vector2(Random.Range(0.25f, 0.9f), Random.Range(-0.15f, 0.55f)) * u;
                    Emit(from, FxSprites.Puff, (nozzle - from) / 0.28f, 0.28f, u * Random.Range(0.08f, 0.18f), Grit, GritGone, 0f, 200f, 0f);
                }
            });
            if (s.Root == null) yield break;
            full = table != null ? 1.5f : 1.3f; // the shop's little stage has less room
            Sound(Sfx.Creak, 0.6f);
            yield return Act(s, 0.5f, t => Place(new Vector2(end, y) + Random.insideUnitCircle * (u * 0.02f * t), 0f, Mathf.Sin(t * 42f) * (0.4f + 1.1f * t))); // oh dear
            if (s.Root == null) yield break;
            full = 0.62f;
            Sound(Sfx.Growl, 1.1f); // pardon me
            Vector2 top = at + new Vector2(-0.13f, 0.26f) * size;
            for (int k = 0; k < 16; k++)
                Emit(top, FxSprites.Puff, new Vector2(Random.Range(-1.3f, 0.7f), Random.Range(0.4f, 1.8f)) * u, Random.Range(0.5f, 0.95f), u * Random.Range(0.25f, 0.55f), Grit, GritGone, 30f, 80f, 0f);
            Spray(top, null, s.Edge, 12, u * 1.7f, u * 0.09f, 0.8f, -500f, 1.4f); // and some of it was cards
            yield return Act(s, 0.32f, t => Place(new Vector2(end, y + Mathf.Sin(t * Mathf.PI) * u * 0.14f), 0f, Mathf.Sin(t * 30f) * (1f - t)));
            if (s.Root == null) yield break;
            Sound(Sfx.Whoosh, 0.35f);
            yield return Act(s, 0.42f, t =>
            {
                Place(new Vector2(end + u * 3.2f * t * t, y), 7f * Mathf.Sin(Part(t, 0f, 0.5f) * Mathf.PI), 0f);
                body.color = bag.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.55f, 1f));
            });
        }

        // Knockout: what's in the box? A boxing glove on a spring. The cards meet the inside of your screen.
        private IEnumerator PunchShow(Show s)
        {
            float u = s.H, size = u * 1.3f, floor = s.C.y - u * 0.5f, x = s.C.x - s.Half - u * 0.72f;
            Vector2 stood = new Vector2(x, floor + size * 0.488f), fallen = new Vector2(x + u * 0.06f, floor + size * 0.408f);
            Vector2 hole = fallen + new Vector2(size * 0.16f, 0f);
            var spring = s.Prop(BurnArt.Spring, Color.white, new Vector2(u * 0.95f, 1f), hole);
            spring.rectTransform.pivot = new Vector2(0.5f, 0.076f);
            spring.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            var glove = s.Prop(BurnArt.Glove, Color.white, Vector2.one * (u * 1.15f), hole);
            glove.rectTransform.pivot = new Vector2(0.52f, 0.06f); // held by the cuff
            glove.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            var box = s.Prop(BurnArt.PunchBox, Color.white, Vector2.one * size, stood);
            var lid = s.Prop(BurnArt.PunchLid, Color.white, Vector2.one * size, stood);
            spring.gameObject.SetActive(false);
            glove.gameObject.SetActive(false);
            box.rectTransform.localScale = lid.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // its handle on the far side
            void Place(Vector2 at, float turn, float lift)
            {
                box.rectTransform.anchoredPosition = at;
                lid.rectTransform.anchoredPosition = at + (Vector2)(Quaternion.Euler(0f, 0f, turn) * new Vector3(0f, lift, 0f));
                box.rectTransform.localEulerAngles = lid.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn);
            }

            int hops = 0;
            yield return Act(s, 0.5f, t => // it hops in
            {
                float hop = t * 3f;
                Place(stood + new Vector2(-u * 1.9f * (1f - t), Mathf.Abs(Mathf.Sin(hop * Mathf.PI)) * u * 0.28f), Mathf.Sin(hop * Mathf.PI * 2f) * 6f, 0f);
                box.color = lid.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 4f));
                if (Mathf.FloorToInt(hop) <= hops) return;
                hops++;
                Sound(Sfx.Kick, 0.3f);
            });
            if (s.Root == null) yield break;
            int tune = 0;
            yield return Act(s, 0.62f, t => // it rattles and tinkles, and the cards lean in for a look
            {
                if (tune < 4 && t > tune * 0.24f) Note(new[] { 12, 16, 19, 24 }[tune++], 0.4f);
                float rattle = Mathf.Sin(t * 75f) * Part(t, 0.1f, 1f);
                Place(stood, rattle * 2.5f, u * 0.05f * Mathf.Abs(rattle));
                float lean = Tween.EaseInOut(Part(t, 0.1f, 0.7f));
                for (int i = 0; i < s.N; i++)
                {
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(-u * 0.10f * lean, 0f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, 11f * lean);
                }
            });
            if (s.Root == null) yield break;
            yield return Act(s, 0.14f, t => Place(Vector2.Lerp(stood, fallen, t) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * u * 0.12f), -90f * t * t, 0f));
            if (s.Root == null) yield break;
            Sound(Sfx.Kick, 0.8f);
            Skirt(new Vector2(fallen.x, floor), size * 0.3f, u, 8);
            yield return Act(s, 0.16f, t => { });
            if (s.Root == null) yield break;

            spring.gameObject.SetActive(true);
            glove.gameObject.SetActive(true);
            // The glove goes in front of the cards; each comes forward as it's hit and flies at the screen.
            spring.transform.SetAsLastSibling();
            glove.transform.SetAsLastSibling();
            box.transform.SetAsLastSibling();
            lid.transform.SetAsLastSibling();
            float reach = s.Homes[s.N - 1].x - hole.x - u * 0.45f, big = table != null ? 1.85f : 1.45f;
            void Stretch(float length)
            {
                spring.rectTransform.sizeDelta = new Vector2(u * 0.95f, Mathf.Max(u * 0.1f, length) / 0.847f);
                glove.rectTransform.anchoredPosition = hole + new Vector2(length, 0f);
            }
            var from = new Vector2[s.N];
            var splat = new Vector2[s.N];
            var tilt = new float[s.N];
            var hit = new float[s.N]; // when the glove got to each
            var front = new bool[s.N];
            for (int i = 0; i < s.N; i++)
            {
                from[i] = s.Cards[i].anchoredPosition;
                float across = s.N > 1 ? i / (s.N - 1f) * 2f - 1f : 0.2f;
                splat[i] = s.C + new Vector2(across * Mathf.Min(s.Half * 1.35f, 620f), u * ((i % 2 == 0 ? 0.30f : -0.02f) + Random.Range(-0.06f, 0.06f)));
                tilt[i] = Random.Range(-24f, 24f);
                hit[i] = -1f;
            }
            Sound(Sfx.Boing, 1.1f);
            Sound(Sfx.Whoosh, 0.4f);
            yield return Act(s, 0.72f, t => // POW
            {
                float punch = Part(t, 0f, 0.24f), out_ = 1f - (1f - punch) * (1f - punch) * (1f - punch);
                Stretch(reach * out_ * (1f - 0.12f * Part(t, 0.24f, 1f)) + Mathf.Sin(Part(t, 0.24f, 1f) * 30f) * u * 0.08f * (1f - t) * (punch >= 1f ? 1f : 0f));
                lid.rectTransform.anchoredPosition = fallen + new Vector2(-u * 0.5f * t, u * (4.4f * t - 4.2f * t * t));
                lid.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f + 640f * t);
                lid.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.75f, 1f));
                float fist = glove.rectTransform.anchoredPosition.x + u * 0.8f;
                for (int i = 0; i < s.N; i++)
                {
                    if (hit[i] < 0f)
                    {
                        if (fist < from[i].x && punch < 1f) continue;
                        hit[i] = t;
                        Sound(Sfx.Kick, 0.9f);
                        Flash(from[i], new Color(1f, 0.95f, 0.75f), u * 1.3f);
                        Spray(from[i], FxSprites.Star, new Color(1f, 0.84f, 0.28f), 5, u * 2f, u * 0.22f, 0.5f, -300f);
                    }
                    float fly = Part(t, hit[i], hit[i] + 0.58f);
                    if (fly > 0.35f && !front[i]) { front[i] = true; s.Cards[i].SetAsLastSibling(); }
                    s.Cards[i].anchoredPosition = Vector2.Lerp(from[i], splat[i], fly) + new Vector2(0f, Mathf.Sin(fly * Mathf.PI) * u * 0.5f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-340f, tilt[i], fly));
                    s.Cards[i].localScale = Vector3.one * Mathf.Lerp(0.75f, big, fly * fly);
                }
            });
            if (s.Root == null) yield break;
            Sound(Sfx.Clang, 0.3f);
            Sound(Sfx.Pop, 1f);
            Buzz();
            foreach (Vector2 at in splat) Ripple(at, new Color(1f, 1f, 1f, 0.55f));
            bool squeaked = false;
            yield return Act(s, 1.25f, t => // flat against the glass, then a long slow slide
            {
                Jolt(s, 0.7f * (1f - Part(t, 0f, 0.16f)));
                if (!squeaked && t > 0.22f) { squeaked = true; Sound(Sfx.Squeak); }
                float away = Part(t, 0.1f, 0.45f);
                Stretch(reach * 0.88f * (1f - away));
                if (away >= 1f) { spring.gameObject.SetActive(false); glove.gameObject.SetActive(false); }
                box.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.5f, 0.7f));
                float squash = Mathf.Exp(-t * 16f) * Mathf.Cos(t * 60f);
                for (int i = 0; i < s.N; i++)
                {
                    float slide = Part(t, 0.2f + 0.02f * i, 0.80f), drop = Part(t, 0.76f + 0.02f * i, 1f), stick = slide + 0.035f * Mathf.Sin(slide * 21f + i);
                    s.Cards[i].localScale = new Vector3(big * (1f + 0.14f * squash), big * (1f - 0.12f * squash + 0.05f * Mathf.Sin(slide * Mathf.PI)), 1f);
                    s.Cards[i].anchoredPosition = splat[i] - new Vector2(0f, u * (0.5f * slide * slide + 0.05f * (stick - slide) * 10f * slide + 2.2f * drop * drop));
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, tilt[i] * (1f - 0.35f * slide) + (i % 2 == 0 ? 30f : -30f) * drop);
                    s.Fades[i].alpha = 1f - Part(drop, 0.3f, 1f);
                }
            });
        }
    }
}
