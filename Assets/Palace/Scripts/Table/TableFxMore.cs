using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The burns and wins of Sugar Rush, Pharaoh's Gold, Emerald Dragon and Event Horizon.
    public partial class TableFx
    {
        private static readonly Color[] SweetTints = { new Color(1f, 0.35f, 0.63f), new Color(0.24f, 0.85f, 0.72f), new Color(1f, 0.75f, 0.25f), new Color(0.62f, 0.5f, 1f), new Color(1f, 1f, 1f) };
        private static Color AnySweet => SweetTints[Random.Range(0, SweetTints.Length)];

        // Gobstopper: a giant ball of sugar bounces along the row, squashing each card flat into a burst of sprinkles.
        private IEnumerator CandyShow(Show s)
        {
            float u = s.H, size = u * 1.15f;
            var shadow = s.Prop(FxSprites.Dot, Color.clear, new Vector2(size, size * 0.3f), s.C);
            var ball = s.Prop(BurnArt.Gobstopper, Color.white, Vector2.one * size, s.C + new Vector2(-s.Half - u * 2f, u * 1.5f));
            // where it lands: each card, then off the far side
            var stops = new List<Vector2> { s.C + new Vector2(-s.Half - u * 1.6f, u * 0.5f) };
            foreach (Vector2 home in s.Homes) stops.Add(home + new Vector2(0f, -u * 0.12f + size * 0.42f));
            stops.Add(s.C + new Vector2(s.Half + u * 2.2f, -u * 1.6f));
            int hit = 0, hops = stops.Count - 1;
            float spin = 0f;
            AudioManager.Play(Sfx.Whoosh, 0.4f);
            yield return Act(s, 0.55f + 0.26f * s.N, t =>
            {
                float at = t * hops, f = at - Mathf.Floor(at);
                int leg = Mathf.Min(hops - 1, Mathf.FloorToInt(at));
                if (t >= 1f) { leg = hops - 1; f = 1f; }
                Vector2 p = Vector2.Lerp(stops[leg], stops[leg + 1], f);
                p.y += u * (leg == 0 ? 1.1f : 0.75f) * 4f * f * (1f - f);
                float squash = leg > 0 ? Mathf.Clamp01(1f - f * 6f) : 0f;
                if (leg < hops - 1) squash = Mathf.Max(squash, Mathf.Clamp01((f - 0.9f) * 10f) * 0.6f);
                spin -= Time.unscaledDeltaTime * 420f;
                ball.rectTransform.anchoredPosition = p - new Vector2(0f, size * 0.12f * squash);
                ball.rectTransform.localScale = new Vector3(1f + 0.2f * squash, 1f - 0.24f * squash, 1f);
                ball.rectTransform.localEulerAngles = new Vector3(0f, 0f, squash > 0.02f ? 0f : spin);
                shadow.rectTransform.anchoredPosition = new Vector2(p.x, s.C.y - u * 0.5f);
                shadow.color = new Color(0f, 0f, 0f, leg == 0 || leg == hops - 1 ? 0f : 0.35f);
                while (hit < s.N && leg > hit) Squish(s, hit++);
                for (int i = 0; i < hit; i++) // flat as a pancake, then gone
                {
                    float gone = Part(t * hops - (i + 1), 0.35f, 1.3f);
                    s.Fades[i].alpha = 1f - gone;
                }
            });
            for (; hit < s.N; hit++) Squish(s, hit);
        }

        private void Squish(Show s, int i)
        {
            if (s.Root == null || s.Cards[i] == null) return;
            float u = s.H;
            AudioManager.Play(Sfx.Boing, 0.4f);
            AudioManager.Play(Sfx.Pop, 0.35f);
            s.Cards[i].localScale = new Vector3(1.35f, 0.16f, 1f);
            s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * 0.42f);
            Vector2 at = s.Homes[i] - new Vector2(0f, u * 0.3f);
            for (int k = 0; k < 16; k++)
                Emit(at, k % 4 == 0 ? BurnArt.Sweet(k / 4) : k % 4 == 1 ? FxSprites.Dot : null, new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(0.8f, 3.4f)) * u, Random.Range(0.6f, 0.95f),
                    u * (k % 4 == 0 ? 0.3f : Random.Range(0.06f, 0.1f)), k % 4 == 0 ? Color.white : AnySweet, new Color(1f, 0.8f, 0.9f, 0f), -u * 7f, Random.Range(-400f, 400f), 0f, k % 4 == 0 ? 0.99f : k % 4 == 1 ? 1f : 0.4f);
            Ripple(at, s.Look.Ripple);
        }

        // Sealed Tomb: two carved slabs slam shut over the row, the carvings blaze with light, and it all pours away as golden sand.
        private IEnumerator TombShow(Show s)
        {
            float u = s.H, wide = s.Half + u * 0.14f, tall = u * 1.36f;
            var slabs = new Image[2];
            var glows = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                slabs[i] = s.Prop(BurnArt.Slab, Color.white, new Vector2(wide, tall), s.C);
                glows[i] = s.Prop(BurnArt.SlabGlow, Color.clear, new Vector2(wide, tall), s.C);
                foreach (var img in new[] { slabs[i], glows[i] })
                {
                    img.type = Image.Type.Filled;
                    img.fillMethod = Image.FillMethod.Vertical;
                    img.fillOrigin = (int)Image.OriginVertical.Bottom;
                }
            }
            bool shut = false, lit = false, sand = false;
            AudioManager.Play(Sfx.Whoosh, 0.4f);
            yield return Act(s, 1.8f, t =>
            {
                float slide = Part(t, 0f, 0.24f), gap = (1f - slide * slide) * u * 2.4f, shake = shut ? Mathf.Exp(-(t - 0.24f) * 26f) * u * 0.05f : 0f;
                float light = Part(t, 0.3f, 0.48f), pour = Part(t, 0.56f, 0.94f);
                Vector2 rock = Random.insideUnitCircle * shake;
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? -1 : 1;
                    Vector2 at = s.C + new Vector2(side * (wide * 0.488f + gap), 0f) + rock;
                    slabs[i].rectTransform.anchoredPosition = glows[i].rectTransform.anchoredPosition = at;
                    float a = Part(t, 0f, 0.06f);
                    slabs[i].color = new Color(1f - 0.5f * light, 1f - 0.58f * light, 1f - 0.64f * light, a); // the stone darkens so the carvings blaze
                    slabs[i].fillAmount = glows[i].fillAmount = 1f - pour;
                    glows[i].color = new Color(1f, 1f, 1f, light * (0.88f + 0.12f * Mathf.Sin(t * 60f)));
                }
                if (!shut && slide >= 1f)
                {
                    shut = true;
                    AudioManager.Play(Sfx.Boom, 0.6f);
                    foreach (var c in s.Cards) c.gameObject.SetActive(false);
                    for (int i = 0; i < 16; i++)
                        Emit(s.C + new Vector2(Random.Range(-0.1f, 0.1f) * u, Random.Range(-0.7f, 0.7f) * u), FxSprites.Puff, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(-0.3f, 1.1f)) * u, 0.7f, u * Random.Range(0.3f, 0.6f), new Color(0.93f, 0.78f, 0.5f, 0.7f), new Color(0.8f, 0.6f, 0.35f, 0f), 30f, 40f, 0f);
                }
                if (!lit && t > 0.32f) { lit = true; AudioManager.Play(Sfx.Dread, 0.35f); Ripple(s.C, s.Look.Ripple); }
                if (pour <= 0f || pour >= 1f) return;
                if (!sand) { sand = true; AudioManager.Play(Sfx.Whoosh, 0.5f); }
                float edge = s.C.y - tall * 0.5f + tall * (1f - pour);
                for (int k = 0; k < 9; k++)
                {
                    bool glint = Random.value < 0.18f;
                    Emit(new Vector2(s.C.x + Random.Range(-wide, wide), edge + Random.Range(-0.05f, 0.03f) * u), glint ? FxSprites.Sparkle : FxSprites.Dot, new Vector2(Random.Range(0.1f, 1.7f), Random.Range(-0.3f, 0.7f)) * u, Random.Range(0.5f, 0.85f),
                        u * (glint ? 0.2f : Random.Range(0.05f, 0.11f)), glint ? new Color(1f, 0.95f, 0.7f) : Color.Lerp(new Color(0.88f, 0.65f, 0.28f), new Color(1f, 0.87f, 0.55f), Random.value), new Color(0.8f, 0.55f, 0.2f, 0f), -u * 2.6f, 0f, 60f);
                }
            });
        }

        // Dragon's Bite: the row freezes into solid emerald, then a huge dragon lunges through it, crunching every card into gems.
        private IEnumerator DragonBiteShow(Show s)
        {
            float u = s.H, size = u * 2.3f;
            var glass = new List<(Image tint, Image shine)>();
            for (int i = 0; i < s.N; i++)
                glass.Add((UIBuild.Image("Emerald", s.Cards[i], BurnArt.Crystal, Color.clear, new Vector2(s.W, s.H), Vector2.zero), UIBuild.Image("Shine", s.Cards[i], FxSprites.Streak, Color.clear, new Vector2(s.H * 1.6f, s.H * 0.5f), Vector2.zero)));
            foreach (var g in glass) g.shine.rectTransform.localEulerAngles = new Vector3(0f, 0f, 60f);
            Vector2 start = s.C + new Vector2(-s.Half - u * 2.6f, -u * 0.35f), wait = s.C + new Vector2(-s.Half - u * 0.95f, u * 0.05f), end = s.C + new Vector2(s.Half + u * 1.5f, u * 0.15f);
            var glow = s.Prop(FxSprites.Dot, Color.clear, new Vector2(s.Half * 3f, u * 2f), s.C);
            glow.transform.SetAsFirstSibling();
            var head = s.Prop(BurnArt.EmeraldDragon(0), Color.clear, Vector2.one * size, start);
            AudioManager.Play(Sfx.Crack, 0.35f);
            var bitten = new bool[s.N];
            bool roar = false;
            float lunge = Mathf.Min(0.34f, 0.2f + 0.03f * s.N);
            yield return Act(s, 1.75f, t =>
            {
                float freeze = Part(t, 0.02f, 0.3f), come = Tween.EaseOutCubic(Part(t, 0.14f, 0.34f)), rear = Part(t, 0.36f, 0.46f), go = Part(t, 0.5f, 0.5f + lunge), away = Part(t, 0.5f + lunge, 0.56f + lunge);
                go = go * go * (3f - 2f * go);
                glow.color = new Color(0.1f, 0.9f, 0.5f, 0.35f * freeze * (1f - Part(t, 0.75f, 0.95f)));
                Vector2 at = go > 0f ? Vector2.Lerp(wait - new Vector2(u * 0.32f, -u * 0.12f), end, go) : Vector2.Lerp(start, wait, come) + new Vector2(-u * 0.32f, u * 0.12f) * rear;
                float bites = go > 0f && go < 1f ? 0.5f + 0.5f * Mathf.Cos(go * Mathf.PI * 2f * Mathf.Max(2, s.N)) : 0f;
                head.sprite = BurnArt.EmeraldDragon(Mathf.RoundToInt(Mathf.Max(rear * (go > 0f ? 0f : 1f), bites) * (BurnArt.DragonFrames - 1)));
                head.rectTransform.anchoredPosition = at;
                head.rectTransform.localEulerAngles = new Vector3(0f, 0f, go > 0f ? -4f + 5f * bites : 12f * rear);
                head.color = new Color(1f, 1f, 1f, Part(t, 0.14f, 0.2f) * (1f - away));
                if (!roar && t > 0.38f) { roar = true; AudioManager.Play(Sfx.Roar, 0.6f); }
                float mouth = at.x + size * 0.22f;
                for (int i = 0; i < s.N; i++)
                {
                    if (bitten[i]) continue;
                    float place = s.N > 1 ? i / (s.N - 1f) : 0f, k = Mathf.Clamp01(freeze * 1.8f - place * 0.8f);
                    glass[i].tint.color = new Color(1f, 1f, 1f, 0.86f * k);
                    glass[i].shine.color = new Color(0.9f, 1f, 0.92f, 0.75f * Mathf.Sin(Mathf.Clamp01(k * 1.2f - 0.1f) * Mathf.PI));
                    glass[i].shine.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-s.W, s.W, k), 0f);
                    if (k > 0f && k < 1f && Random.value < 0.5f) Emit(s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, Random.Range(-0.5f, 0.5f) * s.H), FxSprites.Sparkle, Vector2.zero, 0.35f, u * 0.2f, new Color(0.85f, 1f, 0.9f), new Color(0.1f, 0.9f, 0.5f, 0f), 0f, 0f, 0f);
                    s.Cards[i].anchoredPosition = s.Homes[i] + (rear > 0f ? Random.insideUnitCircle * (u * 0.014f) : Vector2.zero); // the ground shakes at the roar
                    if (go <= 0f || mouth < s.Homes[i].x) continue;
                    bitten[i] = true;
                    AudioManager.Play(Sfx.Chomp, 0.5f);
                    AudioManager.Play(Sfx.Crack, 0.4f);
                    s.Cards[i].gameObject.SetActive(false);
                    for (int n = 0; n < 15; n++)
                    {
                        Color gem = Color.Lerp(new Color(0.05f, 0.75f, 0.4f), new Color(0.75f, 1f, 0.85f), Random.value);
                        Emit(s.Homes[i] + new Vector2(Random.Range(-0.45f, 0.45f) * s.W, Random.Range(-0.45f, 0.45f) * u), n % 4 == 0 ? FxSprites.Sparkle : BurnArt.Gem, new Vector2(Random.Range(-1.2f, 3f), Random.Range(-0.4f, 2.9f)) * u, Random.Range(0.6f, 1f), u * Random.Range(0.14f, 0.3f), gem, new Color(gem.r, gem.g, gem.b, 0f), -u * 6f, Random.Range(-420f, 420f), 0f, n % 4 == 0 ? 1f : 0.99f);
                    }
                }
            });
        }

        // Spaghettified: a black hole tears open; each card comes apart into strips, and every strip is drawn out long and thin and slurped in.
        private IEnumerator HoleShow(Show s)
        {
            float u = s.H, size = u * 2.1f, spin = 0f;
            var flat = s.Prop(null, Color.clear, Vector2.one, s.C);
            flat.transform.SetAsFirstSibling();
            var gas = UIBuild.Image("Gas", flat.transform, BurnArt.GasDisc, Color.white, Vector2.one * size, Vector2.zero);
            gas.raycastTarget = false;
            var hole = s.Prop(BurnArt.BlackHole, Color.white, Vector2.one * size, s.C);
            const float tilt = 14f;
            const int rows = 6;
            flat.rectTransform.localEulerAngles = hole.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
            AudioManager.Play(Sfx.Dread, 0.5f);
            var apart = new bool[s.N];
            var strands = new List<(Piece piece, Vector2 from, float start)>();
            yield return Act(s, 1.8f, t =>
            {
                float open = UIMotion.BackOut(Part(t, 0.02f, 0.18f)), shut = Part(t, 0.92f, 1f), big = Mathf.Max(0.001f, open * (1f - shut * shut));
                spin += Time.unscaledDeltaTime * (240f + 520f * Part(t, 0.3f, 0.95f));
                gas.rectTransform.localEulerAngles = new Vector3(0f, 0f, spin);
                flat.rectTransform.localScale = new Vector3(big, big * 0.27f, 1f);
                hole.rectTransform.localScale = Vector3.one * big;
                for (int i = 0; i < s.N; i++)
                {
                    if (apart[i]) continue;
                    float reach = Mathf.Abs(s.Homes[i].x - s.C.x) / Mathf.Max(1f, s.Half), wait = 0.18f + 0.22f * reach; // the nearest go first
                    float tug = Part(t, 0.08f, wait);
                    s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (u * 0.02f * tug);
                    s.Cards[i].localScale = new Vector3(1f + 0.12f * tug * reach, 1f - 0.08f * tug, 1f);
                    if (t < wait) continue;
                    apart[i] = true;
                    AudioManager.Play(Sfx.Glug, 0.35f);
                    int before = pieces.Count;
                    Break(s, i, 1, rows, 0f);
                    for (int n = pieces.Count - 1; n >= before; n--) // these strips are moved here, not left to fall
                    {
                        Piece p = pieces[n];
                        pieces.RemoveAt(n);
                        p.Rt.SetParent(s.Root, false);
                        p.Rt.SetSiblingIndex(hole.transform.GetSiblingIndex());
                        strands.Add((p, p.Rt.anchoredPosition - s.C, wait + 0.028f * Mathf.Abs(n - before - (rows - 1) * 0.5f)));
                    }
                }
                foreach (var (piece, from, start) in strands)
                {
                    float k = Part(t, start, start + 0.46f), pull = k * k, side = from.x < 0f ? -1f : 1f;
                    float a0 = Mathf.Atan2(from.y, from.x), a = a0 - pull * (2.4f + 0.6f * side * Mathf.Sin(a0)), r0 = Mathf.Max(from.magnitude, u * 0.3f), r = r0 * (1f - pull) + u * 0.75f * Mathf.Sin(pull * Mathf.PI);
                    Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.82f) * r;
                    if (k < 0.12f) at = Vector2.Lerp(from, at, k / 0.12f);
                    float along = Angle(new Vector2(-at.y, at.x) * -0.8f - at * (0.5f + pull)); // trailing behind as it winds in
                    piece.Rt.anchoredPosition = s.C + at;
                    piece.Rt.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(0f, along - (side < 0f ? 0f : 180f), Mathf.Clamp01(k * 4f)));
                    piece.Rt.localScale = new Vector3(1f + 1.5f * Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI) - 0.7f * k, Mathf.Lerp(1f, 0.3f, Mathf.Clamp01(k * 1.5f)), 1f);
                    piece.Fade.alpha = 1f - Part(k, 0.86f, 1f);
                }
                if (t < 0.88f && open > 0.3f)
                {
                    float a = Random.value * Mathf.PI * 2f;
                    Vector2 way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Emit(s.C + way * u * Random.Range(1.2f, 1.7f), FxSprites.Sparkle, -way * u * 2.6f + new Vector2(way.y, -way.x) * u * 1.6f, 0.45f, u * Random.Range(0.1f, 0.2f), new Color(1f, 0.9f, 0.75f), new Color(1f, 0.3f, 0.5f, 0f), 0f, 0f, 0f);
                }
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Boom, 0.5f);
            Flash(s.C, new Color(1f, 0.95f, 0.85f, 1f), u * 2.6f);
            Ripple(s.C, new Color(1f, 0.6f, 0.4f, 0.95f));
            Spray(s.C, FxSprites.Sparkle, new Color(1f, 0.8f, 0.5f), 18, u * 4.5f, u * 0.26f, 0.7f);
            Spray(s.C, FxSprites.Dot, new Color(0.85f, 0.35f, 1f), 16, u * 3.4f, u * 0.14f, 0.8f);
        }

        // Sweet Victory: giant lollipops shoot up along the bottom like flowers, spinning, while sweets rain down.
        private IEnumerator CandySignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var pops = new List<(Image img, float x, float top, float size, float late, float way)>();
            Color[] tints = { Color.white, new Color(0.72f, 1f, 0.95f), new Color(1f, 0.93f, 0.7f) };
            for (int i = 0; i < 9; i++)
            {
                float x = (i / 8f * 2f - 1f) * 0.93f, size = (i % 2 == 0 ? 1.25f : 1f) * hh;
                pops.Add((Layered(root, BurnArt.Lollipop, tints[i % 3], Vector2.one * size, new Vector2(x * hw, -hh * 2f)), x * hw, -hh * 1.38f + size * 0.47f, size, 0.06f * Mathf.Abs(i - 4), i % 2 == 0 ? 1f : -1f));
            }
            AudioManager.Play(Sfx.Boing, 0.5f);
            float time = 0f, owed = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float gone = Mathf.Clamp01((time - 2.2f) / 0.4f);
                foreach (var p in pops)
                {
                    float up = UIMotion.BackOut(Mathf.Clamp01((time - p.late) / 0.5f)) - gone * gone;
                    p.img.rectTransform.anchoredPosition = new Vector2(p.x, p.top - (1f - up) * p.size * 1.2f);
                    p.img.rectTransform.localEulerAngles = new Vector3(0f, 0f, 9f * p.way * Mathf.Sin(time * 5f + p.x));
                }
                owed += time < 2.1f ? Time.unscaledDeltaTime * 34f : 0f;
                for (; owed >= 1f; owed -= 1f)
                    Emit(new Vector2(Random.Range(-1f, 1f) * hw, hh * 1.1f), BurnArt.Sweet(Random.Range(0, 5)), new Vector2(Random.Range(-60f, 60f), -Random.Range(350f, 700f)) * k, 1.7f, Random.Range(70f, 130f) * k, Color.white, new Color(1f, 1f, 1f, 0f), -500f * k, Random.Range(-260f, 260f), 0f, 0.99f);
                yield return null;
            }
            foreach (var p in pops) if (p.img != null) Destroy(p.img.gameObject);
        }

        // Rise of the Pharaoh: carved pillars grind up at both sides, golden scarabs circle the banner and sand streams down.
        private IEnumerator PharaohSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            var slabs = new List<(Image stone, Image glow, float x, float late)>();
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 2; i++)
                {
                    var size = new Vector2(hw * (0.3f - 0.06f * i), hh * (2.4f - 0.55f * i));
                    float x = side * hw * (0.87f - 0.29f * i);
                    slabs.Add((Layered(root, BurnArt.Slab, Color.white, size, new Vector2(x, -hh * 3f)), Layered(root, BurnArt.SlabGlow, Color.clear, size, new Vector2(x, -hh * 3f)), x, 0.12f * (1 - i)));
                }
            var bugs = new List<Image>();
            for (int i = 0; i < 6; i++) bugs.Add(Layered(root, BurnArt.Scarab, Color.clear, Vector2.one * 190f * k, middle));
            AudioManager.Play(Sfx.Boom, 0.45f);
            float time = 0f;
            bool lit = false;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float gone = Mathf.Clamp01((time - 2.15f) / 0.45f), light = Mathf.Clamp01((time - 0.75f) / 0.35f) * (1f - gone);
                if (!lit && time > 0.75f) { lit = true; AudioManager.Play(Sfx.Dread, 0.3f); }
                foreach (var p in slabs)
                {
                    float up = Tween.EaseOutCubic(Mathf.Clamp01((time - p.late) / 0.7f)), tall = p.stone.rectTransform.sizeDelta.y;
                    var at = new Vector2(p.x + (up < 1f ? Random.Range(-3f, 3f) * k : 0f), -hh * 1.4f + tall * (up - 0.5f - gone * gone));
                    p.stone.rectTransform.anchoredPosition = p.glow.rectTransform.anchoredPosition = at;
                    p.stone.color = new Color(1f - 0.45f * light, 1f - 0.53f * light, 1f - 0.6f * light);
                    p.glow.color = new Color(1f, 1f, 1f, light * (0.8f + 0.2f * Mathf.Sin(time * 9f + p.x)));
                    if (up < 1f && up > 0f) Emit(new Vector2(p.x + Random.Range(-0.13f, 0.13f) * hw, -hh * 0.98f), FxSprites.Puff, new Vector2(Random.Range(-160f, 160f), Random.Range(60f, 260f)) * k, 0.8f, Random.Range(80f, 170f) * k, new Color(0.93f, 0.78f, 0.5f, 0.6f), new Color(0.8f, 0.6f, 0.35f, 0f), 40f, 40f, 0f);
                }
                for (int i = 0; i < bugs.Count; i++)
                {
                    float a = time * 1.7f + i / 6f * Mathf.PI * 2f, near = -Mathf.Sin(a), size = (0.85f + 0.25f * near) * Mathf.Clamp01(time * 2f - 0.6f);
                    bugs[i].rectTransform.anchoredPosition = middle + new Vector2(Mathf.Cos(a) * hw * 0.5f, Mathf.Sin(a) * hh * 0.62f);
                    bugs[i].rectTransform.localScale = new Vector3(size * (0.72f + 0.28f * Mathf.Sin(time * 22f + i)), size, 1f); // beating wings
                    bugs[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 10f * Mathf.Cos(a));
                    bugs[i].color = new Color(1f, 1f, 1f, 1f - gone);
                }
                if (time < 2.1f)
                    for (int i = 0; i < 2; i++)
                        Emit(new Vector2(Random.Range(-1f, 1f) * hw, hh * 1.05f), Random.value < 0.25f ? FxSprites.Sparkle : FxSprites.Dot, new Vector2(Random.Range(-40f, 40f), -Random.Range(200f, 500f)) * k, 1.4f, Random.Range(10f, 30f) * k, new Color(1f, 0.87f, 0.5f), new Color(0.85f, 0.55f, 0.15f, 0f), -500f * k, 0f, 30f);
                yield return null;
            }
            foreach (var p in slabs) { if (p.stone != null) Destroy(p.stone.gameObject); if (p.glow != null) Destroy(p.glow.gameObject); }
            foreach (var b in bugs) if (b != null) Destroy(b.gameObject);
        }

        // Dragon's Roar: two huge dragons rise from the bottom corners and breathe crossing jets of green fire over the banner.
        private IEnumerator DragonSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            float size = hh * 1.25f;
            var heads = new Image[2];
            var glow = Layered(root, FxSprites.Dot, Color.clear, new Vector2(hw * 2.4f, hh * 1.6f), new Vector2(0f, hh * 0.7f));
            for (int i = 0; i < 2; i++) heads[i] = Layered(root, BurnArt.EmeraldDragon(0), Color.white, Vector2.one * size, new Vector2(0f, -hh * 3f));
            bool roar = false;
            float time = 0f, owed = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float come = Tween.EaseOutCubic(Mathf.Clamp01(time / 0.45f)), gone = Mathf.Clamp01((time - 2.2f) / 0.4f);
                float fire = Mathf.Clamp01((time - 0.6f) / 0.12f) * (1f - Mathf.Clamp01((time - 1.95f) / 0.2f)), rear = Mathf.Clamp01((time - 0.35f) / 0.2f) * (1f - Mathf.Clamp01((time - 0.55f) / 0.1f));
                if (!roar && time > 0.4f) { roar = true; AudioManager.Play(Sfx.Roar, 0.6f); AudioManager.Play(Sfx.Whoosh, 0.5f); }
                owed += fire * Time.unscaledDeltaTime * 130f;
                int puffs = Mathf.FloorToInt(owed);
                owed -= puffs;
                for (int i = 0; i < 2; i++)
                {
                    int side = i == 0 ? -1 : 1;
                    float lean = 30f + 9f * rear + 3f * Mathf.Sin(time * 3f + i);
                    var at = new Vector2(side * (hw * 0.8f + hw * 0.6f * (1f - come + gone * gone)), -hh * 0.5f - hh * 0.7f * (1f - come + gone * gone)) + Random.insideUnitCircle * (5f * k * fire);
                    heads[i].sprite = BurnArt.EmeraldDragon(Mathf.RoundToInt(Mathf.Max(fire, rear * 0.4f) * (BurnArt.DragonFrames - 1)));
                    heads[i].rectTransform.anchoredPosition = at;
                    heads[i].rectTransform.localScale = new Vector3(-side, 1f, 1f);
                    heads[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, -side * lean);
                    float a = lean * Mathf.Deg2Rad;
                    Vector2 way = new Vector2(-side * Mathf.Cos(a), Mathf.Sin(a)), mouth = at + way * (size * 0.27f);
                    for (int j = 0; j < puffs; j++)
                    {
                        Vector2 spread = new Vector2(-way.y, way.x) * Random.Range(-0.16f, 0.16f);
                        Color start = Color.Lerp(new Color(0.93f, 1f, 0.7f), new Color(0.2f, 1f, 0.55f), Random.value * 0.8f);
                        start.a = 0.85f;
                        Emit(mouth, FxSprites.Puff, (way + spread) * (hw * Random.Range(1.7f, 2.4f)), Random.Range(0.6f, 0.8f), Random.Range(150f, 290f) * k, start, new Color(0f, 0.35f, 0.25f, 0f), 260f * k, 120f, 0f);
                    }
                }
                glow.color = new Color(0.1f, 0.9f, 0.5f, 0.3f * fire);
                if (time < 2.2f) Emit(new Vector2(Random.Range(-1f, 1f) * hw, -hh), Random.value < 0.4f ? FxSprites.Sparkle : FxSprites.Dot, new Vector2(Random.Range(-60f, 60f), Random.Range(300f, 800f)) * k, 1.2f, Random.Range(12f, 34f) * k, new Color(0.9f, 1f, 0.65f), new Color(0.1f, 0.8f, 0.4f, 0f), 60f, 0f, 90f);
                yield return null;
            }
            foreach (var h in heads) if (h != null) Destroy(h.gameObject);
            if (glow != null) Destroy(glow.gameObject);
        }

        // Supernova: a vast black hole opens behind the banner and drags the stars in, then bursts outwards in rings of light.
        private IEnumerator HoleSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            float size = hw * 2.5f, spin = 0f;
            var flat = Layered(root, null, Color.clear, Vector2.one, middle);
            var gas = UIBuild.Image("Gas", flat.transform, BurnArt.GasDisc, Color.white, Vector2.one * size, Vector2.zero);
            gas.raycastTarget = false;
            var hole = Layered(root, BurnArt.BlackHole, Color.white, Vector2.one * size, middle);
            flat.rectTransform.localEulerAngles = hole.rectTransform.localEulerAngles = new Vector3(0f, 0f, 14f);
            AudioManager.Play(Sfx.Dread, 0.5f);
            bool burst = false;
            float time = 0f;
            while (root != null && time < 2.6f)
            {
                time += Time.unscaledDeltaTime;
                float open = Tween.EaseOutCubic(Mathf.Clamp01(time / 0.7f)), shut = Mathf.Clamp01((time - 1.85f) / 0.22f), big = Mathf.Max(0.001f, open * (1f - shut * shut));
                spin += Time.unscaledDeltaTime * (120f + 260f * shut);
                gas.rectTransform.localEulerAngles = new Vector3(0f, 0f, spin);
                flat.rectTransform.localScale = new Vector3(big, big * 0.27f, 1f);
                hole.rectTransform.localScale = Vector3.one * big;
                if (time < 1.8f)
                    for (int i = 0; i < 3; i++)
                    {
                        float a = Random.value * Mathf.PI * 2f, away = Random.Range(0.8f, 1.15f);
                        Vector2 way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), at = middle + new Vector2(way.x * hw, way.y * hh) * away;
                        Emit(at, Random.value < 0.5f ? FxSprites.Sparkle : FxSprites.Dot, (middle - at) * 1.15f + new Vector2(way.y, -way.x) * hh * 0.7f, 0.85f, Random.Range(16f, 44f) * k, new Color(1f, 0.92f, 0.8f), new Color(0.95f, 0.3f, 0.6f, 0f), 0f, 0f, 0f);
                    }
                if (!burst && shut >= 1f)
                {
                    burst = true;
                    AudioManager.Play(Sfx.Boom, 0.55f);
                    Flash(middle, new Color(1f, 0.9f, 0.75f, 0.75f), hh * 2.6f);
                    Ripple(middle, new Color(1f, 0.6f, 0.4f, 0.9f));
                    Ripple(middle, new Color(0.75f, 0.4f, 1f, 0.9f));
                    Spray(middle, FxSprites.Star, new Color(1f, 0.82f, 0.5f), 34, hw * 2f, 60f * k, 0.8f);
                    Spray(middle, FxSprites.Sparkle, new Color(0.85f, 0.5f, 1f), 40, hw * 1.7f, 54f * k, 0.9f);
                }
                yield return null;
            }
            if (flat != null) Destroy(flat.gameObject);
            if (hole != null) Destroy(hole.gameObject);
        }
    }
}
