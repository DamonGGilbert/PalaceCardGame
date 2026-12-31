using UnityEngine;

namespace Palace
{
    // Northern Lights, Ember Peak, Deep Space Drift, Neon Nights and Coral Reef.
    public sealed partial class WorldView
    {
        private void BuildWild()
        {
            switch (World)
            {
                case TableWorld.Aurora: BuildAurora(); break;
                case TableWorld.Ember: BuildEmber(); break;
                case TableWorld.Space: BuildSpace(); break;
                case TableWorld.Neon: BuildNeon(); break;
                case TableWorld.Reef: BuildReef(); break;
            }
        }

        // The lights ripple over the lake, smoke climbs from the hut and a little snow falls.
        private void BuildAurora()
        {
            Backdrop(0.07f, new Vector4(0.28f, 0.8f, 7f, 0f));
            ShootingStars(2, Hex(0xE8F4FF), 200f);
            Smoke(new Vector2(-509f, -112f), new Vector2(60f, 170f), 14f, 84f, 7, Hex(0x9AB4C8, 0.34f), 9f, 0.3f);
            Motes(90, FxSprites.Dot, () => Hex(0xE8F2FF, R(0.35f, 0.9f)), 4f, 11f, new Vector2(-16f, -34f), 26f, 0f);
        }

        // The mountain roars: lava creeps down to us, ash boils up and lightning plays inside it.
        private void BuildEmber()
        {
            Backdrop(0.16f, new Vector4(0.20f, 2.1f, 3f, 9f), default, new Vector4(0.0016f, 15f, 2.6f, 0.48f));
            Lightning(2, Hex(0xC8A8FF), new Vector2(-260f, 470f), new Vector2(260f, 620f), 420f, 5.5f);
            Motes(75, FxSprites.Dot, () => Color.Lerp(Hex(0xFF7A20), Hex(0xFFD070), R(0f, 1f)), 4f, 13f, new Vector2(20f, 62f), 34f, 0.7f);
        }

        // Loose ice tumbles past the giant's rings.
        private void BuildSpace()
        {
            Backdrop(0.05f, new Vector4(0.10f, 0.9f, 0f, 0f));
            ShootingStars(3, Hex(0xFFF0E0), -100f);
            Floating(Piece("planet_red", 110f, new Vector2(-640f, 470f)), 0.12f, 14f);
            Floating(Piece("rock_c", 46f, new Vector2(-880f, 250f)), 0.3f, 60f, 0f, 14f);
            Floating(Piece("rock_b", 70f, new Vector2(-560f, -330f)), 0.35f, 60f, 0f, 16f);
            Floating(Piece("rock_c", 120f, new Vector2(-1090f, -20f)), 0.5f, 50f, 0f, 12f);
            Floating(Piece("rock_b", 190f, new Vector2(-300f, 590f)), 0.7f, 40f, 0f, 9f);
            Floating(Piece("rock_a", 520f, new Vector2(-1180f, -560f)), 0.95f, 46f, 0f, 6f);
        }

        // Rain on the wet street, signs that buzz, and traffic flying overhead.
        private void BuildNeon()
        {
            Backdrop(0f, new Vector4(0.17f, 2.7f, 40f, 23f));
            const float eye = -160f, far = 1977f; // the end of the street, and how wide the lens is
            int cars = still ? 5 : 14;
            for (int i = 0; i < cars; i++)
            {
                bool coming = i % 2 == 0;
                float x = (coming ? 1f : -1f) * R(1.6f, 4.4f), y = R(4.2f, 9f), start = R(0f, 80f), pace = R(8f, 14f);
                var car = Holder(Vector2.zero, Vector2.one);
                Color c = coming ? Hex(0xE8F6FF) : Hex(0xFF3A4A);
                Glow(Fade(c, 0.16f), 1000f, Vector2.zero, car);
                foreach (float side in new[] { -1f, 1f }) Glow(c, 210f, new Vector2(side * 190f, 0f), car);
                moves.Add(t =>
                {
                    float k = Mathf.Repeat(start + rush * pace, 84f), z = coming ? 90f - k : 6f + k;
                    car.anchoredPosition = Seen(new Vector2(x / z * far, eye + y / z * far), Mathf.Min(1f, 7f / z));
                    car.localScale = Vector3.one * (4.2f / z);
                });
            }
            Smoke(new Vector2(-250f, -420f), new Vector2(40f, 330f), 50f, 260f, 6, Hex(0xFF9AE0, 0.10f), 7f, 0.6f);
            Smoke(new Vector2(420f, -520f), new Vector2(-30f, 360f), 60f, 300f, 6, Hex(0x9AF0FF, 0.10f), 8f, 0.7f);
            Rain(80, Hex(0xBFD8FF, 0.34f), 0.12f, 1500f);
        }

        // A whale goes by in the blue while the small fish get on with their day.
        private void BuildReef()
        {
            Backdrop(0.06f, new Vector4(0.22f, 0.9f, 11f, 3f), default, new Vector4(0.0016f, 10f, 0.9f, 2f));
            Passer(Tinted(Swimmer("whale", 1150f, Vector2.zero, 0.09f, 0.3f, 0.8f, 1f), 0xB4DCF4), 330f, 38f, 0.36f, 0.12f, 34f, 1500f);
            Passer(Tinted(Swimmer("shoal", 620f, Vector2.zero, 0.05f, 1.1f, 2.4f, 1f), 0xCDEEFF), 90f, -64f, 0.62f, 0.2f, 46f, 700f);
            Floating(Tinted(Swimmer("manta", 330f, new Vector2(640f, 400f), 0.16f, 0.5f, 1.5f, 0.5f), 0xC8ECFF), 0.3f, 90f, 0f, 9f);
            Floating(Swimmer("jelly_pink", 230f, new Vector2(-560f, 300f), 0.06f, -1.0f, 1.7f, 0.85f), 0.35f, 60f);
            Floating(Swimmer("jelly_blue", 150f, new Vector2(420f, 230f), 0.06f, -1.0f, 2.0f, 0.85f), 0.25f, 50f);
            string[] kinds = { "fish_gold", "fish_teal", "fish_violet" };
            for (int i = 0; i < (still ? 4 : 10); i++)
            {
                float near = 0.3f + 0.05f * i, speed = R(70f, 150f) * (i % 3 == 0 ? -1f : 1f);
                Passer(Swimmer(kinds[i % 3], 70f + 13f * i, Vector2.zero, 0.28f, 0f, 7f + Mathf.Abs(speed) * 0.05f, 1f), R(-560f, -90f), speed, R(0f, 1f), near, 30f, 300f);
            }
            Motes(46, Take<Sprite>("Worlds/Bits/bubble"), () => Hex(0xFFFFFF, R(0.45f, 0.9f)), 9f, 34f, new Vector2(6f, 58f), 22f, 0f);
        }
    }
}
