using UnityEngine;

namespace Palace
{
    public sealed partial class WorldView
    {
        // Home: the garden shed at dusk, behind the main menu. Smoke curls up, the bulbs glow and fireflies wander.
        private void BuildHome()
        {
            Backdrop(0.05f, new Vector4(0.10f, 1.3f, 7f, 5f));
            Twinkles(16, Hex(0xFFF6E0, 0.9f), 16f, 34f, () => new Vector2(R(-420f, 1250f), R(190f, 690f)));
            Smoke(new Vector2(818f, 284f), new Vector2(150f, 360f), 26f, 190f, 6, Hex(0xE6D6F2, 0.26f), 9f);

            // The string of bulbs, from the tree to the shed: each one warms and dims in its own time.
            var bulbs = new[]
            {
                new Vector2(-773f, 187f), new Vector2(-686f, 148f), new Vector2(-600f, 112f), new Vector2(-516f, 78f), new Vector2(-435f, 49f), new Vector2(-355f, 26f), new Vector2(-279f, 7f), new Vector2(-204f, -9f),
                new Vector2(-133f, -21f), new Vector2(-61f, -29f), new Vector2(7f, -34f), new Vector2(73f, -34f), new Vector2(138f, -31f), new Vector2(202f, -26f), new Vector2(263f, -17f), new Vector2(323f, -5f), new Vector2(382f, 9f)
            };
            for (int i = 0; i < bulbs.Length; i++)
            {
                Vector2 at = bulbs[i];
                float phase = R(0f, 6.3f), pace = R(0.5f, 1.1f);
                var light = Glow(Color.clear, 150f, at);
                moves.Add(t =>
                {
                    light.rectTransform.anchoredPosition = Seen(at, 0.3f);
                    light.color = Hex(0xFFC46A, 0.30f + 0.12f * Mathf.Sin(t * pace + phase));
                });
            }

            var lamp = Glow(Color.clear, 760f, new Vector2(620f, -190f)); // lamplight spilling out of the door
            moves.Add(t => lamp.color = Hex(0xFFA848, 0.13f + 0.025f * Mathf.Sin(t * 2.3f) + 0.015f * Mathf.Sin(t * 5.1f)));

            int flies = still ? 8 : 20;
            for (int i = 0; i < flies; i++)
            {
                var home = new Vector2(R(-1200f, 1200f), R(-520f, -170f));
                float phase = R(0f, 6.3f), pace = R(0.14f, 0.34f), size = R(10f, 18f), wide = R(60f, 170f);
                var fly = Glow(Color.clear, size, home);
                var halo = Glow(Color.clear, size * 5f, Vector2.zero, fly.transform);
                moves.Add(t =>
                {
                    fly.rectTransform.anchoredPosition = home + new Vector2(Mathf.Sin(t * pace + phase) * wide, Mathf.Sin(t * pace * 1.6f + phase * 2f) * wide * 0.45f);
                    float shine = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 1.2f + phase * 3f), 2f);
                    fly.color = Hex(0xF4FF9A, 0.15f + 0.8f * shine);
                    halo.color = Hex(0xE8FF7A, 0.24f * shine);
                });
            }

            // Every so often, a shooting star.
            var star = Soft(FxSprites.Dot, Color.clear, new Vector2(230f, 7f), Vector2.zero);
            star.rectTransform.localEulerAngles = new Vector3(0f, 0f, -24f);
            moves.Add(t =>
            {
                const float every = 17f;
                float k = Mathf.Repeat(t, every) / 0.9f;
                float from = Mathf.Repeat(Mathf.Floor(t / every) * 0.37f, 1f);
                star.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-250f, 620f, from), 610f) + new Vector2(470f, -210f) * k;
                star.color = k < 1f ? Hex(0xFFF8E6, 0.9f * Mathf.Sin(k * Mathf.PI)) : Color.clear;
            });
        }
    }
}
