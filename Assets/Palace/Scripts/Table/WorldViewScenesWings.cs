using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Above the Stars, the level 100 world: vast wings beat slowly behind the pile, under a crown of stars, with cloud and feathers drifting by.
    public sealed partial class WorldView
    {
        private void BuildHeaven()
        {
            var centre = new Vector2(0f, -70f);
            Twinkles(34, Hex(0xFFFFFF, 0.95f), 14f, 40f, () => new Vector2(R(-1250f, 1250f), R(40f, 700f)));
            for (int i = 0; i < 4; i++) // shooting stars, now and then
            {
                float phase = i / 4f, x = R(-900f, 900f), high = R(330f, 640f);
                var streak = Glow(Color.clear, 9f, Vector2.zero);
                streak.rectTransform.localEulerAngles = new Vector3(0f, 0f, -24f);
                streak.rectTransform.localScale = new Vector3(24f, 0.8f, 1f);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(t * 0.09f + phase, 1f) * 12f;
                    streak.rectTransform.anchoredPosition = new Vector2(x + 620f * k, high - 276f * k);
                    streak.color = Hex(0xFFF4FF, k < 1f ? Mathf.Sin(k * Mathf.PI) : 0f);
                });
            }
            var halo = Glow(Hex(0xC890FF, 0.4f), 1700f, centre);
            var rays = Soft(FxSprites.Rays, Hex(0xE8C8FF, 0.2f), Vector2.one * 1800f, centre);
            Turning(rays.rectTransform, 4f);
            for (int i = 0; i < 2; i++) // two great rings turning round the star
            {
                int kind = i;
                float size = i == 0 ? 1320f : 900f, lean = i == 0 ? -12f : 16f, flat = i == 0 ? 0.30f : 0.46f;
                var tip = Holder(centre, Vector2.one);
                var disc = UIBuild.Rect("Flat", tip, Vector2.zero, Vector2.zero);
                var ring = Pic("fate_ring" + kind, 768, (p, px) => ThemeArt.FateRing(p, px, kind), size, Vector2.zero, Color.white, disc);
                Turning(ring.rectTransform, i == 0 ? 6f : -9f);
                moves.Add(t =>
                {
                    tip.localEulerAngles = new Vector3(0f, 0f, lean + 4f * Mathf.Sin(t * 0.23f + kind * 2f));
                    disc.localScale = new Vector3(1f, flat + 0.05f * Mathf.Sin(t * 0.3f + kind), 1f) * (1f + 0.12f * stir);
                    ring.color = Color.Lerp(Hex(0xFFE2F4), Hex(0xBFF4FF), 0.5f + 0.5f * Mathf.Sin(t * 0.5f + kind * 3f)) * new Color(1f, 1f, 1f, 0.62f + 0.38f * stir);
                });
            }
            waiting++; // the feathers paint in the background
            AvatarArt.PaintSoon(() => BurnArt.Feather(0), _ => waiting--);
            var wings = new FeatherWings(transform, 690f, centre);
            float gone = 0f, last = 0f;
            moves.Add(t =>
            {
                gone += Mathf.Clamp(t - last, 0f, still ? 9f : 0.05f) * (1f + 5f * stir); // they beat faster when the pile burns
                last = t;
                float beat = Mathf.Sin(gone * 1.1f);
                wings.Root.anchoredPosition = centre + new Vector2(0f, 14f * beat + 70f * stir) + look * 0.015f;
                wings.Root.localScale = Vector3.one * (1f + 0.10f * stir);
                wings.Pose(0.98f + 0.07f * beat, 5f * beat + 9f * stir, gone, 0.94f);
                halo.color = Color.Lerp(Hex(0xB47AFF), Hex(0xFF9AD8), 0.5f + 0.5f * Mathf.Sin(t * 0.5f)) * new Color(1f, 1f, 1f, 0.34f + 0.4f * stir);
                rays.color = Hex(0xE8C8FF, 0.16f + 0.04f * Mathf.Sin(t * 1.1f) + 0.5f * stir);
            });
            var heart = Glow(Hex(0xFFF4E0, 0.7f), 520f, centre);
            var star = Pic("heaven_star", 256, (p, px) => ThemeArt.GlowStar(p, px), 520f, centre).rectTransform;
            var crown = Soft(null, Color.white, Vector2.one * 250f, Vector2.zero);
            crown.enabled = false;
            waiting++;
            AvatarArt.PaintSoon(() => BurnArt.StarCrown, s => Show(crown, s));
            moves.Add(t =>
            {
                star.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(t * 2.1f) + 0.5f * stir);
                star.localEulerAngles = new Vector3(0f, 0f, 5f * Mathf.Sin(t * 0.4f) + 90f * stir * stir);
                heart.color = Hex(0xFFF4E0, 0.45f + 0.1f * Mathf.Sin(t * 1.7f) + 0.45f * stir);
                crown.rectTransform.anchoredPosition = centre + new Vector2(0f, 345f + 12f * Mathf.Sin(t * 0.9f) + 46f * stir) + look * 0.03f;
                crown.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(t * 0.7f));
            });
            Motes(still ? 12 : 16, null, () => Hex(0xFFFFFF, 0.9f), 34f, 84f, new Vector2(12f, -34f), 90f, 0.35f, true, (p, px) => ThemeArt.Feather(new Vector2(p.x, p.y * 2.9f), px, 1), "loose_feather");
            for (int i = 0; i < (still ? 4 : 7); i++) // cloud drifting across the front
            {
                float home = R(-1500f, 1500f), y = R(-640f, -470f) - 20f * (i % 3), size = R(700f, 1250f), pace = R(9f, 24f) * (i % 2 == 0 ? 1f : -1f), phase = R(0f, 6.3f);
                var bank = Pic("cloud_bank", 256, (p, px) => ThemeArt.CloudBank(p), size, Vector2.zero, new Color(1f, 1f, 1f, 0.8f)).rectTransform;
                moves.Add(t => bank.anchoredPosition = new Vector2(Mathf.Repeat(home + pace * t + 2100f, 4200f) - 2100f, y + 14f * Mathf.Sin(t * 0.4f + phase)));
            }
            Motes(34, FxSprites.Dot, () => Color.Lerp(Hex(0xFFE2A8, 0.95f), Hex(0xC8F8FF, 0.95f), R(0f, 1f)), 5f, 13f, new Vector2(4f, 26f), 30f, 0.8f);
        }
    }
}
