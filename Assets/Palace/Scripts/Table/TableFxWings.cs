using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // Ascension (the level 80 burn) and Take Flight (the level 90 win).
    public partial class TableFx
    {
        private static readonly Color AuroraPink = new Color(1f, 0.58f, 0.86f), AuroraBlue = new Color(0.45f, 0.96f, 1f), AuroraGold = new Color(1f, 0.87f, 0.55f);

        private void DropFeather(Vector2 at, float size, float speed)
        {
            Emit(at, BurnArt.Feather(Random.Range(0, 3)), new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(-0.7f, -0.2f)) * speed, Random.Range(1.1f, 1.8f), size * Random.Range(0.7f, 1.2f), Color.white, new Color(1f, 0.9f, 1f, 0f), -20f, Random.Range(-90f, 90f), speed * 0.35f, 0.40f);
        }

        // Ascension: the sky opens in a ring of light, every card grows a pair of wings, and they fly up into it one after another.
        private IEnumerator AscensionShow(Show s)
        {
            float u = s.H, gateSize = u * 1.5f;
            Vector2 gate = s.C + new Vector2(0f, u * 1.2f);
            var rays = s.Prop(FxSprites.Rays, Color.clear, Vector2.one * u * 4.2f, gate);
            var pillar = s.Prop(BurnArt.LightPillar, Color.clear, new Vector2(s.Half * 2f + u * 2.4f, u * 3.6f), s.C + new Vector2(0f, u * 0.5f));
            var glow = s.Prop(FxSprites.Dot, Color.clear, new Vector2(u * 3.4f, u * 1.6f), gate);
            var flat = s.Prop(null, Color.clear, Vector2.one, gate); // the ring lies nearly flat, seen from below
            var ring = UIBuild.Image("Ring", flat.transform, BurnArt.HaloRing, Color.clear, Vector2.one * gateSize * 1.7f, Vector2.zero);
            ring.raycastTarget = false;
            foreach (var under in new[] { flat, glow, pillar, rays }) under.transform.SetAsFirstSibling();

            var wings = new RectTransform[s.N, 2];
            var feathers = new Image[s.N, 2];
            for (int i = 0; i < s.N; i++)
                for (int k = 0; k < 2; k++)
                {
                    var img = s.Prop(BurnArt.AuroraWing, Color.clear, Vector2.one * (u * 1.05f), s.Homes[i]);
                    img.rectTransform.pivot = ThemeArt.WingPivot;
                    img.transform.SetSiblingIndex(4);
                    wings[i, k] = img.rectTransform;
                    feathers[i, k] = img;
                }
            AudioManager.Play(Sfx.Whoosh, 0.5f);
            var left = new bool[s.N];
            var arrived = new bool[s.N];
            float step = Mathf.Min(0.07f, 0.28f / Mathf.Max(1, s.N));
            yield return Act(s, 2.3f, t =>
            {
                float open = Part(t, 0f, 0.16f), shut = Part(t, 0.93f, 1f), light = open * (1f - shut);
                float size = UIMotion.BackOut(open) * (1f - shut * shut);
                flat.rectTransform.localScale = new Vector3(size, size * 0.3f, 1f);
                ring.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 200f);
                ring.color = new Color(1f, 1f, 1f, light);
                rays.rectTransform.localEulerAngles = new Vector3(0f, 0f, -t * 60f);
                rays.color = new Color(0.86f, 0.74f, 1f, 0.42f * light);
                glow.color = new Color(1f, 0.9f, 0.78f, 0.75f * light);
                pillar.color = new Color(0.86f, 0.76f, 1f, 0.6f * light);
                for (int i = 0; i < s.N; i++)
                {
                    if (arrived[i] || s.Cards[i] == null) continue;
                    float from = 0.10f + i * step, grow = Part(t, from, from + 0.14f), rise = Part(t, from + 0.12f, from + 0.60f);
                    float flap = Mathf.Sin((t - from) * 36f), side = s.Homes[i].x < s.C.x - 1f ? -1f : 1f;
                    float up = rise * rise * (3f - 2f * rise), swing = Mathf.Sin(rise * Mathf.PI) * u * 0.55f * side;
                    Vector2 at = Vector2.Lerp(s.Homes[i], gate, up) + new Vector2(swing, (Mathf.Sin(grow * Mathf.PI) * 0.10f + 0.05f * flap * (1f - rise) * grow) * u);
                    float scale = 1f - 0.78f * rise * rise, tilt = -swing / u * 14f;
                    s.Cards[i].anchoredPosition = at;
                    s.Cards[i].localScale = Vector3.one * scale;
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, tilt);
                    for (int k = 0; k < 2; k++)
                    {
                        float way = k == 0 ? 1f : -1f, spread = UIMotion.BackOut(grow);
                        wings[i, k].anchoredPosition = at + (Vector2)(Quaternion.Euler(0f, 0f, tilt) * new Vector3(way * s.W * 0.30f, u * 0.10f, 0f)) * scale;
                        wings[i, k].localScale = new Vector3(way * scale * spread * (0.86f + 0.14f * flap), scale * spread, 1f);
                        wings[i, k].localEulerAngles = new Vector3(0f, 0f, tilt + way * (24f * flap - 4f + 24f * (1f - grow)));
                        feathers[i, k].color = new Color(1f, 1f, 1f, Mathf.Clamp01(grow * 2f));
                    }
                    if (!left[i] && rise > 0f)
                    {
                        left[i] = true;
                        AudioManager.Play(Sfx.Whoosh, 0.3f);
                        for (int n = 0; n < 4; n++) DropFeather(at + Random.insideUnitCircle * u * 0.4f, u * 0.34f, u * 1.1f);
                        Spray(at, FxSprites.Sparkle, AuroraGold, 6, u * 1.6f, u * 0.16f);
                    }
                    if (rise > 0f && Random.value < 0.35f) Emit(at + Random.insideUnitCircle * u * 0.3f, FxSprites.Sparkle, new Vector2(0f, -u * 0.5f), 0.5f, u * Random.Range(0.08f, 0.18f), Color.white, Clear(Random.value < 0.5f ? AuroraPink : AuroraBlue), 0f, 0f, 0f);
                    if (rise < 1f) continue;
                    arrived[i] = true;
                    s.Cards[i].gameObject.SetActive(false);
                    for (int k = 0; k < 2; k++) feathers[i, k].enabled = false;
                    AudioManager.Play(Sfx.Pop, 0.35f);
                    Flash(gate, Color.white, u * 1.7f);
                    Spray(gate, FxSprites.Star, i % 2 == 0 ? AuroraPink : AuroraBlue, 9, u * 2.6f, u * 0.2f);
                }
                if (light > 0.5f && Random.value < 0.5f)
                    Emit(s.C + new Vector2(Random.Range(-1f, 1f) * (s.Half + u * 0.4f), -u * 0.5f), FxSprites.Dot, new Vector2(0f, u * Random.Range(1.4f, 2.6f)), 0.7f, u * Random.Range(0.04f, 0.09f), Color.white, Clear(AuroraPink), 0f, 0f, 20f);
            });
            if (s.Root == null) yield break;
            // The way closes, and the last feathers drift down.
            AudioManager.Play(Sfx.Boom, 0.4f);
            Flash(gate, new Color(1f, 0.95f, 1f, 1f), u * 3.4f);
            Ripple(gate, new Color(0.8f, 0.7f, 1f, 0.95f));
            Spray(gate, FxSprites.Star, AuroraGold, 16, u * 4.4f, u * 0.24f, 0.8f);
            Spray(gate, FxSprites.Sparkle, AuroraBlue, 18, u * 3.6f, u * 0.22f, 0.9f);
            for (int n = 0; n < 12; n++) DropFeather(gate + new Vector2(Random.Range(-1f, 1f) * (s.Half + u * 0.6f), Random.Range(-0.3f, 0.4f) * u), u * 0.42f, u * 1.0f);
        }

        // Take Flight: vast wings unfold behind the banner and beat, while a crown of stars comes down from above.
        private IEnumerator WingSignature(RectTransform root, Vector2 middle, float k, float hw, float hh)
        {
            float size = Mathf.Min(hw * 0.80f, hh * 1.35f);
            Vector2 heart = middle + new Vector2(0f, -hh * 0.10f);
            var glow = Layered(root, FxSprites.Dot, Color.clear, new Vector2(size * 2.8f, size * 1.6f), heart);
            var wings = new FeatherWings(root, size, heart);
            Vector2 seat = middle + new Vector2(0f, 270f * k);
            var shine = Layered(root, FxSprites.Rays, Color.clear, Vector2.one * 620f * k, seat);
            var crown = Layered(root, BurnArt.StarCrown, Color.clear, Vector2.one * 300f * k, seat);
            AudioManager.Play(Sfx.Whoosh, 0.6f);
            bool landed = false;
            float time = 0f, owed = 0f, beats = 0f;
            const float length = 3.1f;
            while (root != null && time < length)
            {
                time += Time.unscaledDeltaTime;
                float spread = UIMotion.BackOut(Mathf.Clamp01(time / 0.8f)), gone = Mathf.Clamp01((time - length + 0.45f) / 0.45f);
                float beat = Mathf.Sin(Mathf.Max(0f, time - 0.6f) * 4.6f) * Mathf.Clamp01((time - 0.6f) * 2f);
                wings.Root.anchoredPosition = heart + new Vector2(0f, (18f * beat + 160f * gone * gone) * k);
                wings.Pose(spread + 0.10f * beat, 10f * beat - 28f * (1f - Mathf.Clamp01(time / 0.8f)), time * 1.6f, Mathf.Clamp01(time * 5f) * (1f - gone));
                glow.color = new Color(0.72f, 0.5f, 1f, 0.5f * Mathf.Clamp01(time * 2f) * (1f - gone));
                float down = Tween.EaseOutCubic(Mathf.Clamp01((time - 0.55f) / 0.7f));
                crown.rectTransform.anchoredPosition = seat + new Vector2(0f, (1f - down) * hh + 8f * k * Mathf.Sin(time * 3f));
                crown.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f * Mathf.Sin(time * 2.2f));
                crown.color = new Color(1f, 1f, 1f, Mathf.Clamp01(down * 3f) * (1f - gone));
                shine.rectTransform.localEulerAngles = new Vector3(0f, 0f, time * 40f);
                shine.color = new Color(1f, 0.88f, 0.6f, 0.55f * Mathf.Clamp01((down - 0.8f) * 5f) * (1f - gone));
                if (!landed && down >= 0.98f)
                {
                    landed = true;
                    AudioManager.Play(Sfx.Pop, 0.6f);
                    Flash(seat, new Color(1f, 0.96f, 0.85f, 0.9f), 520f * k);
                    Spray(seat, FxSprites.Star, AuroraGold, 20, 760f * k, 54f * k, 0.8f);
                }
                int now = Mathf.FloorToInt(beats += Time.unscaledDeltaTime * 4.6f / (Mathf.PI * 2f));
                if (now != Mathf.FloorToInt(beats - Time.unscaledDeltaTime * 4.6f / (Mathf.PI * 2f)) && time > 0.7f) AudioManager.Play(Sfx.Whoosh, 0.35f); // each beat
                for (owed += Time.unscaledDeltaTime * 22f; owed >= 1f; owed -= 1f)
                    if (gone <= 0f) DropFeather(new Vector2(Random.Range(-1f, 1f) * hw, Random.Range(0.1f, 1f) * hh), 90f * k, 260f * k);
                yield return null;
            }
            foreach (var img in new[] { glow, shine, crown }) if (img != null) Destroy(img.gameObject);
            if (wings.Root != null) Destroy(wings.Root.gameObject);
        }
    }
}
