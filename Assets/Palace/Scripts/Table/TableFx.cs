using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Visual effects for the special cards: ripples, the skip symbol, the 7 arrow, the burn.
    public partial class TableFx : MonoBehaviour
    {
        private class Particle
        {
            public Image Image;
            public Vector2 Velocity;
            public float Life, MaxLife, Size, Gravity, Spin, Wobble, Aspect = 1f;
            public Color Hot, Cool;
        }

        // How one burn style looks.
        private struct Look
        {
            public Color Edge, Ripple, Hot, Cool;
            public Sprite Sprite;
            public Vector2 SpeedX, SpeedY, Life, Size;
            public float Gravity, Wobble, Spin;
            public bool Rainbow;   // each particle gets its own bright colour (confetti)
        }

        // Colours and particle shape of a burn style, for the Customise screen preview.
        public static (Sprite sprite, Color hot, Color cool, Color edge, bool rainbow) Palette(FxStyle style)
        {
            Look l = LookOf(style);
            return (l.Sprite, l.Hot, l.Cool, l.Edge, l.Rainbow);
        }

        public static Color BrightColour(int i) => Bright[((i % Bright.Length) + Bright.Length) % Bright.Length];

        private static Look LookOf(FxStyle style)
        {
            switch (style)
            {
                case FxStyle.Water: return new Look
                {
                    Edge = new Color(0.6f, 0.9f, 1f, 0.9f), Ripple = new Color(0.5f, 0.85f, 1f, 0.9f),
                    Hot = new Color(0.9f, 0.98f, 1f, 0.95f), Cool = new Color(0.35f, 0.75f, 1f, 0f), Sprite = FxSprites.Ring,
                    SpeedX = new Vector2(-25f, 25f), SpeedY = new Vector2(40f, 110f), Life = new Vector2(0.6f, 1.1f), Size = new Vector2(14f, 32f), Gravity = 40f, Wobble = 60f
                };
                case FxStyle.Neon: return new Look
                {
                    Edge = new Color(0.3f, 1f, 1f, 0.95f), Ripple = new Color(1f, 0.3f, 0.9f, 0.95f),
                    Hot = new Color(1f, 0.35f, 0.95f, 1f), Cool = new Color(0.2f, 0.95f, 1f, 0f), Sprite = FxSprites.Dot,
                    SpeedX = new Vector2(-70f, 70f), SpeedY = new Vector2(60f, 170f), Life = new Vector2(0.4f, 0.9f), Size = new Vector2(10f, 22f), Gravity = 30f, Wobble = 90f
                };
                case FxStyle.GoldRush: return new Look
                {
                    Edge = new Color(1f, 0.85f, 0.35f, 0.95f), Ripple = new Color(1f, 0.82f, 0.3f, 0.95f),
                    Hot = new Color(1f, 0.96f, 0.65f, 1f), Cool = new Color(0.95f, 0.6f, 0.1f, 0f), Sprite = FxSprites.Sparkle,
                    SpeedX = new Vector2(-55f, 55f), SpeedY = new Vector2(80f, 210f), Life = new Vector2(0.5f, 1f), Size = new Vector2(12f, 28f), Gravity = -60f, Wobble = 50f, Spin = 140f
                };
                case FxStyle.Galaxy: return new Look
                {
                    Edge = new Color(0.65f, 0.45f, 1f, 0.95f), Ripple = new Color(0.55f, 0.4f, 1f, 0.9f),
                    Hot = new Color(0.9f, 0.85f, 1f, 1f), Cool = new Color(0.25f, 0.2f, 0.85f, 0f), Sprite = FxSprites.Sparkle,
                    SpeedX = new Vector2(-55f, 55f), SpeedY = new Vector2(30f, 140f), Life = new Vector2(0.7f, 1.3f), Size = new Vector2(8f, 26f), Gravity = 20f, Wobble = 70f, Spin = 60f
                };
                case FxStyle.Confetti: return new Look
                {
                    Edge = new Color(1f, 0.9f, 0.5f, 0.9f), Ripple = new Color(1f, 0.6f, 0.9f, 0.9f), Hot = Color.white, Cool = Color.white,
                    Sprite = null, Rainbow = true,
                    SpeedX = new Vector2(-130f, 130f), SpeedY = new Vector2(150f, 300f), Life = new Vector2(0.9f, 1.5f), Size = new Vector2(9f, 15f), Gravity = -420f, Wobble = 40f, Spin = 420f
                };
                case FxStyle.Lightning: return new Look
                {
                    Edge = new Color(1f, 1f, 0.75f, 1f), Ripple = new Color(0.85f, 0.9f, 1f, 1f),
                    Hot = new Color(1f, 1f, 0.85f, 1f), Cool = new Color(0.55f, 0.65f, 1f, 0f), Sprite = FxSprites.Dot,
                    SpeedX = new Vector2(-170f, 170f), SpeedY = new Vector2(100f, 320f), Life = new Vector2(0.15f, 0.35f), Size = new Vector2(6f, 14f), Gravity = 0f, Wobble = 400f
                };
                case FxStyle.Rift: return new Look // violet splinters drifting up out of a dark crack
                {
                    Edge = new Color(0.62f, 0.3f, 1f, 0.95f), Ripple = new Color(0.55f, 0.22f, 0.95f, 0.95f),
                    Hot = new Color(0.94f, 0.84f, 1f, 1f), Cool = new Color(0.22f, 0.04f, 0.42f, 0f), Sprite = FxSprites.Shard,
                    SpeedX = new Vector2(-45f, 45f), SpeedY = new Vector2(50f, 160f), Life = new Vector2(0.6f, 1.2f), Size = new Vector2(14f, 34f), Gravity = 25f, Wobble = 30f, Spin = 160f
                };
                case FxStyle.Eyes: return new Look // eyes open in the smoke, stare, and fade
                {
                    Edge = new Color(0.75f, 0.06f, 0.12f, 0.9f), Ripple = new Color(0.55f, 0.02f, 0.06f, 0.95f),
                    Hot = new Color(1f, 0.3f, 0.25f, 1f), Cool = new Color(0.12f, 0f, 0.02f, 0f), Sprite = FxSprites.Eye,
                    SpeedX = new Vector2(-30f, 30f), SpeedY = new Vector2(20f, 80f), Life = new Vector2(0.8f, 1.4f), Size = new Vector2(20f, 38f), Gravity = 10f, Wobble = 20f
                };
                case FxStyle.Snow: return new Look // Winter Festival: a flurry of snowflakes swirling up
                {
                    Edge = new Color(0.9f, 0.97f, 1f, 0.95f), Ripple = new Color(0.75f, 0.9f, 1f, 0.9f),
                    Hot = Color.white, Cool = new Color(0.7f, 0.85f, 1f, 0f), Sprite = FxSprites.Snowflake,
                    SpeedX = new Vector2(-70f, 70f), SpeedY = new Vector2(30f, 120f), Life = new Vector2(0.9f, 1.6f), Size = new Vector2(16f, 34f), Gravity = 10f, Wobble = 70f, Spin = 120f
                };
                case FxStyle.Bats: return new Look // Halloween Haunt: a swarm of bats bursts out
                {
                    Edge = new Color(1f, 0.55f, 0.12f, 0.9f), Ripple = new Color(0.6f, 0.25f, 0.85f, 0.9f),
                    Hot = new Color(0.25f, 0.12f, 0.35f, 1f), Cool = new Color(0.05f, 0.02f, 0.08f, 0f), Sprite = FxSprites.Bat,
                    SpeedX = new Vector2(-140f, 140f), SpeedY = new Vector2(80f, 220f), Life = new Vector2(0.7f, 1.2f), Size = new Vector2(26f, 44f), Gravity = 20f, Wobble = 160f
                };
                // The Strike range (StrikeCollections)
                case FxStyle.Overload: return new Look // Neon Circuit: a spray of glowing pixels
                {
                    Edge = new Color(0.3f, 0.95f, 1f, 0.95f), Ripple = new Color(0.2f, 0.9f, 1f, 0.95f),
                    Hot = new Color(0.85f, 1f, 1f, 1f), Cool = new Color(0.1f, 0.85f, 1f, 0f), Sprite = null,
                    SpeedX = new Vector2(-90f, 90f), SpeedY = new Vector2(80f, 220f), Life = new Vector2(0.35f, 0.8f), Size = new Vector2(6f, 14f), Gravity = 0f, Wobble = 20f
                };
                case FxStyle.Inferno: return new Look // big roaring embers
                {
                    Edge = new Color(1f, 0.45f, 0.1f, 0.95f), Ripple = new Color(1f, 0.35f, 0.05f, 0.95f),
                    Hot = new Color(1f, 0.9f, 0.5f, 1f), Cool = new Color(0.7f, 0.1f, 0.02f, 0f), Sprite = FxSprites.Dot,
                    SpeedX = new Vector2(-60f, 60f), SpeedY = new Vector2(120f, 280f), Life = new Vector2(0.5f, 1.1f), Size = new Vector2(14f, 32f), Gravity = 60f, Wobble = 80f
                };
                case FxStyle.CarbonStrike: return new Look // red and white speed streaks
                {
                    Edge = new Color(1f, 0.2f, 0.25f, 0.95f), Ripple = new Color(0.9f, 0.1f, 0.15f, 0.95f),
                    Hot = Color.white, Cool = new Color(0.9f, 0.1f, 0.15f, 0f), Sprite = FxSprites.Streak,
                    SpeedX = new Vector2(-320f, 320f), SpeedY = new Vector2(40f, 160f), Life = new Vector2(0.3f, 0.6f), Size = new Vector2(34f, 64f), Gravity = 0f, Wobble = 0f
                };
                case FxStyle.Frostbite: return new Look // ice splinters
                {
                    Edge = new Color(0.8f, 0.95f, 1f, 0.95f), Ripple = new Color(0.6f, 0.85f, 1f, 0.95f),
                    Hot = Color.white, Cool = new Color(0.4f, 0.75f, 1f, 0f), Sprite = FxSprites.Shard,
                    SpeedX = new Vector2(-50f, 50f), SpeedY = new Vector2(30f, 120f), Life = new Vector2(0.7f, 1.3f), Size = new Vector2(16f, 34f), Gravity = 10f, Wobble = 30f, Spin = 90f
                };
                case FxStyle.Biohazard: return new Look // clouds of toxic gas
                {
                    Edge = new Color(0.5f, 1f, 0.2f, 0.95f), Ripple = new Color(0.9f, 0.95f, 0.2f, 0.95f),
                    Hot = new Color(0.75f, 1f, 0.3f, 0.9f), Cool = new Color(0.3f, 0.6f, 0.05f, 0f), Sprite = FxSprites.Puff,
                    SpeedX = new Vector2(-40f, 40f), SpeedY = new Vector2(40f, 130f), Life = new Vector2(0.8f, 1.4f), Size = new Vector2(24f, 48f), Gravity = 20f, Wobble = 60f
                };
                case FxStyle.Thunderstrike: return new Look // crackling electric splinters
                {
                    Edge = new Color(0.5f, 0.85f, 1f, 0.95f), Ripple = new Color(0.3f, 0.7f, 1f, 0.95f),
                    Hot = Color.white, Cool = new Color(0.2f, 0.6f, 1f, 0f), Sprite = FxSprites.Shard,
                    SpeedX = new Vector2(-260f, 260f), SpeedY = new Vector2(60f, 260f), Life = new Vector2(0.2f, 0.5f), Size = new Vector2(20f, 44f), Gravity = 0f, Wobble = 300f
                };
                case FxStyle.Kaboom: return new Look // Blast Crew: paint splats blown everywhere
                {
                    Edge = new Color(1f, 0.7f, 0.15f, 0.95f), Ripple = new Color(1f, 0.5f, 0.1f, 0.95f),
                    Hot = new Color(1f, 0.78f, 0.15f, 1f), Cool = new Color(1f, 0.4f, 0.05f, 0f), Sprite = FxSprites.Splat,
                    SpeedX = new Vector2(-260f, 260f), SpeedY = new Vector2(100f, 340f), Life = new Vector2(0.6f, 1.1f), Size = new Vector2(22f, 44f), Gravity = -420f, Wobble = 0f, Spin = 120f
                };
                case FxStyle.Sanctuary: return new Look // healing leaves floating up
                {
                    Edge = new Color(0.6f, 1f, 0.8f, 0.95f), Ripple = new Color(0.4f, 1f, 0.65f, 0.95f),
                    Hot = new Color(0.85f, 1f, 0.9f, 1f), Cool = new Color(0.2f, 0.8f, 0.45f, 0f), Sprite = FxSprites.Leaf,
                    SpeedX = new Vector2(-50f, 50f), SpeedY = new Vector2(50f, 140f), Life = new Vector2(0.9f, 1.6f), Size = new Vector2(16f, 30f), Gravity = 15f, Wobble = 70f, Spin = 120f
                };
                case FxStyle.ShadowVeil: return new Look // the pile vanishes in dark smoke
                {
                    Edge = new Color(0.55f, 0.5f, 0.95f, 0.9f), Ripple = new Color(0.3f, 0.25f, 0.6f, 0.95f),
                    Hot = new Color(0.35f, 0.32f, 0.6f, 0.85f), Cool = new Color(0.05f, 0.04f, 0.1f, 0f), Sprite = FxSprites.Puff,
                    SpeedX = new Vector2(-30f, 30f), SpeedY = new Vector2(20f, 80f), Life = new Vector2(1f, 1.6f), Size = new Vector2(36f, 70f), Gravity = 10f, Wobble = 30f
                };
                case FxStyle.Gale: return new Look // Sky Ronin: gusts of wind sweep it away
                {
                    Edge = new Color(0.6f, 1f, 0.95f, 0.95f), Ripple = new Color(0.4f, 0.9f, 0.85f, 0.95f),
                    Hot = Color.white, Cool = new Color(0.3f, 0.88f, 0.82f, 0f), Sprite = FxSprites.Streak,
                    SpeedX = new Vector2(220f, 420f), SpeedY = new Vector2(10f, 80f), Life = new Vector2(0.4f, 0.8f), Size = new Vector2(34f, 64f), Gravity = 0f, Wobble = 10f
                };
                case FxStyle.TidalWave: return new Look // Syrenka: a wave crashes over the pile in a spray of sea water
                {
                    Edge = new Color(0.5f, 0.95f, 1f, 0.95f), Ripple = new Color(0.95f, 0.8f, 0.3f, 0.95f),
                    Hot = new Color(0.88f, 1f, 1f, 1f), Cool = new Color(0.1f, 0.55f, 0.8f, 0f), Sprite = FxSprites.Dot,
                    SpeedX = new Vector2(-230f, 230f), SpeedY = new Vector2(180f, 420f), Life = new Vector2(0.6f, 1.1f), Size = new Vector2(10f, 24f), Gravity = -650f, Wobble = 20f
                };
                case FxStyle.Stampede: return new Look // Wild West: horseshoes kicked up out of the dust
                {
                    Edge = new Color(1f, 0.72f, 0.32f, 0.95f), Ripple = new Color(0.9f, 0.6f, 0.3f, 0.95f),
                    Hot = new Color(1f, 0.86f, 0.5f, 1f), Cool = new Color(0.6f, 0.34f, 0.14f, 0f), Sprite = FxSprites.Horseshoe,
                    SpeedX = new Vector2(-230f, 230f), SpeedY = new Vector2(160f, 380f), Life = new Vector2(0.7f, 1.2f), Size = new Vector2(22f, 40f), Gravity = -480f, Wobble = 0f, Spin = 300f
                };
                case FxStyle.Crescendo: return new Look // Encore: the cards turn into music notes
                {
                    Edge = new Color(1f, 0.5f, 0.85f, 0.95f), Ripple = new Color(0.4f, 0.92f, 1f, 0.95f), Hot = Color.white, Cool = Color.white,
                    Sprite = FxSprites.Note(1), Rainbow = true,
                    SpeedX = new Vector2(-90f, 90f), SpeedY = new Vector2(90f, 230f), Life = new Vector2(0.8f, 1.4f), Size = new Vector2(30f, 54f), Gravity = 30f, Wobble = 110f, Spin = 40f
                };
                case FxStyle.RedStrike: return Strike(new Color(1f, 0.3f, 0.32f)); // Matchday Red: a ball smashed through the pile
                case FxStyle.BlueStrike: return Strike(new Color(0.35f, 0.6f, 1f)); // Matchday Blue
                case FxStyle.Quickdraw: return new Look // a raccoon shoots the cards to bits
                {
                    Edge = new Color(1f, 0.62f, 0.2f, 0.95f), Ripple = new Color(1f, 0.8f, 0.35f, 0.95f),
                    Hot = new Color(1f, 0.86f, 0.3f, 1f), Cool = new Color(1f, 0.4f, 0.15f, 0f), Sprite = FxSprites.Star,
                    SpeedX = new Vector2(-160f, 160f), SpeedY = new Vector2(60f, 260f), Life = new Vector2(0.5f, 0.9f), Size = new Vector2(16f, 34f), Gravity = -240f, Wobble = 0f, Spin = 300f
                };
                case FxStyle.Shredder: return new Look // ribbons of paper
                {
                    Edge = new Color(0.55f, 0.82f, 1f, 0.9f), Ripple = new Color(0.55f, 0.82f, 1f, 0.9f),
                    Hot = Color.white, Cool = new Color(0.8f, 0.88f, 1f, 0f), Sprite = null,
                    SpeedX = new Vector2(-120f, 120f), SpeedY = new Vector2(80f, 220f), Life = new Vector2(0.6f, 1.1f), Size = new Vector2(8f, 16f), Gravity = -420f, Wobble = 30f, Spin = 420f
                };
                case FxStyle.Bonk: return new Look // stars round the head
                {
                    Edge = new Color(1f, 0.78f, 0.3f, 0.95f), Ripple = new Color(1f, 0.85f, 0.45f, 0.95f),
                    Hot = new Color(1f, 0.9f, 0.4f, 1f), Cool = new Color(1f, 0.6f, 0.2f, 0f), Sprite = FxSprites.Star,
                    SpeedX = new Vector2(-180f, 180f), SpeedY = new Vector2(120f, 300f), Life = new Vector2(0.5f, 0.9f), Size = new Vector2(16f, 34f), Gravity = -420f, Wobble = 0f, Spin = 260f
                };
                case FxStyle.Frog: return new Look // pond bubbles
                {
                    Edge = new Color(0.5f, 0.9f, 0.35f, 0.9f), Ripple = new Color(0.55f, 0.95f, 0.4f, 0.9f),
                    Hot = new Color(0.8f, 1f, 0.9f, 0.95f), Cool = new Color(0.3f, 0.8f, 0.5f, 0f), Sprite = FxSprites.Bubble,
                    SpeedX = new Vector2(-40f, 40f), SpeedY = new Vector2(40f, 120f), Life = new Vector2(0.7f, 1.2f), Size = new Vector2(14f, 32f), Gravity = 20f, Wobble = 70f
                };
                case FxStyle.Abduction: return new Look // lights from the saucer
                {
                    Edge = new Color(0.45f, 1f, 0.65f, 0.95f), Ripple = new Color(0.5f, 1f, 0.7f, 0.95f),
                    Hot = new Color(0.85f, 1f, 0.92f, 1f), Cool = new Color(0.5f, 0.4f, 1f, 0f), Sprite = FxSprites.Sparkle,
                    SpeedX = new Vector2(-40f, 40f), SpeedY = new Vector2(120f, 260f), Life = new Vector2(0.5f, 1f), Size = new Vector2(12f, 28f), Gravity = 80f, Wobble = 40f, Spin = 120f
                };
                case FxStyle.Shadow: return new Look
                {
                    Edge = new Color(0.5f, 0.25f, 0.7f, 0.9f), Ripple = new Color(0.35f, 0.15f, 0.5f, 0.9f),
                    Hot = new Color(0.45f, 0.28f, 0.65f, 0.9f), Cool = new Color(0.05f, 0.02f, 0.1f, 0f), Sprite = FxSprites.Dot,
                    SpeedX = new Vector2(-30f, 30f), SpeedY = new Vector2(25f, 90f), Life = new Vector2(0.8f, 1.4f), Size = new Vector2(22f, 46f), Gravity = 15f, Wobble = 50f
                };
                default: return new Look // Classic: fire and embers
                {
                    Edge = new Color(1f, 0.6f, 0.15f, 0.9f), Ripple = new Color(1f, 0.55f, 0.15f, 0.9f),
                    Hot = new Color(1f, 0.92f, 0.55f, 1f), Cool = new Color(0.85f, 0.22f, 0.05f, 0f), Sprite = FxSprites.Dot,
                    SpeedX = new Vector2(-40f, 40f), SpeedY = new Vector2(70f, 190f), Life = new Vector2(0.35f, 0.8f), Size = new Vector2(10f, 24f), Gravity = 40f, Wobble = 60f
                };
            }
        }

        private static Look Strike(Color team) => new Look
        {
            Edge = new Color(team.r, team.g, team.b, 0.95f), Ripple = new Color(team.r, team.g, team.b, 0.95f),
            Hot = Color.white, Cool = new Color(1f, 1f, 1f, 0f), Sprite = FxSprites.Football,
            SpeedX = new Vector2(-260f, 260f), SpeedY = new Vector2(160f, 420f), Life = new Vector2(0.7f, 1.1f), Size = new Vector2(24f, 42f), Gravity = -620f, Wobble = 0f, Spin = 400f
        };

        // How loud the burning sound is: quieter for the styles that bring their own sounds.
        public static float BurnVolume(FxStyle style) =>
            style == FxStyle.Crescendo ? 0.35f : style == FxStyle.Classic ? 1f : style == FxStyle.Inferno ? 0.6f : 0.25f;

        private static readonly Color[] Bright =
        {
            new Color(1f, 0.3f, 0.35f), new Color(1f, 0.75f, 0.2f), new Color(0.35f, 0.85f, 0.4f),
            new Color(0.3f, 0.6f, 1f), new Color(0.85f, 0.4f, 1f), new Color(1f, 0.55f, 0.85f)
        };

        // Your own effect theme (used for the direction ring); each burn passes the burner's style.
        public FxStyle Style = FxStyle.Classic;
        private const int MaxParticles = 380;

        private TableView table;
        private readonly List<Particle> live = new List<Particle>();
        private readonly Stack<Particle> spare = new Stack<Particle>();

        private static bool Enabled => GameSettings.AnimationScale > 0f;

        public static TableFx Attach(TableView table)
        {
            var fx = table.gameObject.AddComponent<TableFx>();
            fx.table = table;
            return fx;
        }

        // Effects on any UI layer away from the table (the Customise screen's previews).
        public static TableFx AttachTo(RectTransform layer, CardTheme cards)
        {
            var fx = layer.gameObject.AddComponent<TableFx>();
            fx.ownLayer = layer;
            fx.ownCards = cards;
            return fx;
        }

        private RectTransform ownLayer;
        private CardTheme ownCards;
        private RectTransform Layer => table != null ? table.FxRoot : ownLayer;

        // simple effects

        // An expanding, fading ring.
        public void Ripple(Vector2 at, Color color, float delay = 0f)
        {
            if (Enabled) StartCoroutine(RippleRoutine(at, color, delay));
        }

        private IEnumerator RippleRoutine(Vector2 at, Color color, float delay)
        {
            yield return Tween.Wait(delay);
            var img = UIBuild.Image("Ripple", Layer, FxSprites.Ring, color, new Vector2(200f, 200f), at);
            var rt = img.rectTransform;
            yield return Tween.Run(Mathf.Max(0.35f, Tween.Scaled(0.6f)), t =>
            {
                rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 2.4f, t);
                img.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
            });
            Destroy(img.gameObject);
        }

        // The "skipped" symbol popping up over a seat.
        public void SkipIcon(Vector2 at, float delay)
        {
            if (Enabled) StartCoroutine(SkipRoutine(at, delay));
        }

        private IEnumerator SkipRoutine(Vector2 at, float delay)
        {
            yield return Tween.Wait(delay);
            var color = new Color(0.55f, 0.82f, 1f, 1f);
            var img = UIBuild.Image("Skip", Layer, FxSprites.NoEntry, color, new Vector2(120f, 120f), at);
            var rt = img.rectTransform;
            AudioManager.Play(Sfx.Skip, 0.6f);
            yield return Tween.Run(0.25f, t => rt.localScale = Vector3.one * (t < 0.7f ? Mathf.Lerp(0f, 1.25f, t / 0.7f) : Mathf.Lerp(1.25f, 1f, (t - 0.7f) / 0.3f)), x => x);
            yield return Tween.Wait(0.45f);
            yield return Tween.Run(0.3f, t =>
            {
                img.color = new Color(color.r, color.g, color.b, 1f - t);
                rt.localScale = Vector3.one * (1f + 0.3f * t);
            });
            Destroy(img.gameObject);
        }

        // A big arrow over the pile bouncing up (HIGHER) or down (LOWER).
        public void SevenArrow(Vector2 at, bool higher)
        {
            if (Enabled) StartCoroutine(SevenRoutine(at, higher));
        }

        private IEnumerator SevenRoutine(Vector2 at, bool higher)
        {
            var color = new Color(0.98f, 0.8f, 0.3f, 1f);
            var arrows = new List<Image>();
            for (int i = 0; i < 2; i++)
            {
                var img = UIBuild.Image("SevenArrow", Layer, FxSprites.Chevron, color, new Vector2(150f, 150f), at);
                img.rectTransform.localEulerAngles = new Vector3(0f, 0f, higher ? 90f : -90f);
                arrows.Add(img);
            }
            float dir = higher ? 1f : -1f;
            yield return Tween.Run(Mathf.Max(0.6f, Tween.Scaled(1.0f)), t =>
            {
                for (int i = 0; i < arrows.Count; i++)
                {
                    float phase = Mathf.Repeat(t * 2f + i * 0.5f, 1f);
                    arrows[i].rectTransform.anchoredPosition = at + new Vector2(0f, dir * Mathf.Lerp(-60f, 90f, phase));
                    arrows[i].color = new Color(color.r, color.g, color.b, Mathf.Sin(phase * Mathf.PI) * (1f - t * 0.6f));
                }
            }, x => x);
            foreach (var a in arrows) Destroy(a.gameObject);
        }

        // burn

        // The pile spreads into a row and burns away from the bottom up, in the burner's style.
        public IEnumerator Burn(IReadOnlyList<Card> cards, Vector2 pile, float scale, FxStyle style)
        {
            if (!Enabled || cards.Count == 0) yield break;
            Look look = LookOf(style);

            int n = cards.Count;
            float w = CardView.Width * scale, h = CardView.Height * scale;
            float spacing = n > 1 ? Mathf.Min(w * 0.8f, 520f / (n - 1)) : 0f;

            var holders = new List<RectTransform>();
            var targets = new List<Vector2>();
            Vector2 start = pile + new Vector2(0f, h * 0.5f); // holders are pinned at their top edge
            for (int i = 0; i < n; i++)
            {
                RectTransform holder = UIBuild.Rect("Burning", Layer, new Vector2(w, h), start);
                holder.pivot = new Vector2(0.5f, 1f);
                holder.anchoredPosition = start;
                holder.gameObject.AddComponent<RectMask2D>();

                CardView card = table != null ? CardFactory.Spawn(table.CardPrefab, table.CardTheme, holder) : CardFactory.Spawn(null, ownCards, holder);
                card.SetInteractable(false);
                card.ShowCard(cards[i], true);
                var crt = (RectTransform)card.transform;
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1f);
                crt.pivot = new Vector2(0.5f, 1f);
                crt.anchoredPosition = Vector2.zero;
                crt.localScale = Vector3.one * scale;

                holders.Add(holder);
                targets.Add(start + new Vector2((i - (n - 1) * 0.5f) * spacing, 50f));
            }

            // 1. Lift and fan out
            yield return Tween.Run(Mathf.Max(0.15f, Tween.Scaled(0.28f)), t =>
            {
                for (int i = 0; i < n; i++) holders[i].anchoredPosition = Vector2.LerpUnclamped(start, targets[i], t);
            });
            Ripple(pile + new Vector2(0f, 50f), look.Ripple);
            if (style == FxStyle.Lightning) Ripple(pile + new Vector2(0f, 50f), new Color(1f, 1f, 1f, 0.8f), 0.08f);

            if (style == FxStyle.Crescendo)
            {
                yield return TurnIntoNotes(look, holders, w, h);
                yield break;
            }

            if (style == FxStyle.RedStrike || style == FxStyle.BlueStrike)
            {
                yield return KickAway(look, holders, pile + new Vector2(0f, 50f), h);
                yield break;
            }

            yield return RunShow(style, look, holders, cards, w, h, scale);
        }

        // The Encore burn: one after another the cards flip over into big bright notes, playing a rising chord, then dance off the table.
        private IEnumerator TurnIntoNotes(Look look, List<RectTransform> holders, float w, float h)
        {
            int n = holders.Count;
            var notes = new List<Image>();
            for (int i = 0; i < n; i++)
            {
                Color c = MusicArt.Colours[i % MusicArt.Colours.Length];
                var note = UIBuild.Image("CardNote", Layer, FxSprites.Note(i % 3 == 2 ? 2 : 1), c, Vector2.one * (h * 0.78f), holders[i].anchoredPosition - new Vector2(0f, h * 0.5f));
                note.raycastTarget = false;
                var shadow = note.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.08f, 0.03f, 0.2f, 0.8f);
                shadow.effectDistance = new Vector2(3f, -4f);
                note.gameObject.SetActive(false);
                notes.Add(note);
            }

            float duration = Mathf.Max(0.95f, Tween.Scaled(1.45f));
            const float spread = 0.42f, flip = 0.2f, leave = 0.76f; // parts of the whole: the cards turning one by one, each flip, then all leaving
            var turned = new bool[n];
            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                for (int i = 0; i < n; i++)
                {
                    if (notes[i] == null || holders[i] == null) yield break; // a new game cleared the table
                    float k = (t - (n > 1 ? spread * i / (n - 1) : 0f)) / flip;                    // this card's own flip, 0 to 1
                    holders[i].localScale = new Vector3(Mathf.Clamp01(1f - k * 2f), 1f + 0.12f * Mathf.Clamp01(k * 2f), 1f);
                    if (k < 0.5f) continue;

                    Vector2 home = holders[i].anchoredPosition - new Vector2(0f, h * 0.5f);
                    if (!turned[i])
                    {
                        turned[i] = true;
                        notes[i].gameObject.SetActive(true);
                        AudioManager.PlayNote(Chord[i % Chord.Length], Mathf.Lerp(0.4f, 0.85f, i / 5f)); // louder and higher each time
                        for (int s = 0; s < 5; s++) Spawn(look, home + new Vector2(Random.Range(-w * 0.4f, w * 0.4f), Random.Range(-h * 0.3f, h * 0.2f)));
                        Emit(home, FxSprites.Ring, Vector2.zero, 0.45f, h * 1.1f, new Color(1f, 1f, 1f, 0.6f), new Color(notes[i].color.r, notes[i].color.g, notes[i].color.b, 0f), 0f, 0f, 0f);
                    }
                    float pop = UIMotion.BackOut(Mathf.Clamp01((k - 0.5f) * 2f));
                    float go = Mathf.Clamp01((t - leave) / (1f - leave));
                    float beat = Mathf.Sin(time * 13f + i * 0.9f);                                       // dancing on the spot
                    var rt = notes[i].rectTransform;
                    rt.localScale = new Vector3(pop * (1f - go * 0.5f), Mathf.Max(0.01f, 1f + 0.06f * beat) * (1f - go * 0.5f), 1f);
                    rt.localEulerAngles = new Vector3(0f, 0f, 8f * beat);
                    rt.anchoredPosition = home + new Vector2(Mathf.Sin(go * 5f + i) * 40f * go, 9f * Mathf.Abs(beat) + 260f * go * go);
                    Color c = notes[i].color;
                    c.a = 1f - go * go;
                    notes[i].color = c;
                    if (go > 0f && Random.value < 0.12f) Spawn(look, rt.anchoredPosition + Random.insideUnitCircle * (h * 0.4f));
                }
                yield return null;
            }
            foreach (var holder in holders) if (holder != null) Destroy(holder.gameObject);
            foreach (var note in notes) if (note != null) Destroy(note.gameObject);
        }

        private static readonly int[] Chord = { -12, -5, 0, 4, 7, 12 };

        // The Matchday burn: a football is smashed into the cards, sending them spinning off the table.
        private IEnumerator KickAway(Look look, List<RectTransform> holders, Vector2 hit, float h)
        {
            Color team = look.Edge;
            var ball = UIBuild.Image("Football", Layer, FxSprites.Football, Color.white, Vector2.one * (h * 0.62f), hit);
            ball.raycastTarget = false;
            var rt = ball.rectTransform;
            Vector2 from = hit + new Vector2(-260f, -430f);
            AudioManager.Play(Sfx.Kick, 0.8f);
            yield return Tween.Run(Mathf.Max(0.2f, Tween.Scaled(0.3f)), t =>
            {
                if (rt == null) return;
                rt.anchoredPosition = Vector2.Lerp(from, hit, t) + new Vector2(-70f * Mathf.Sin(t * Mathf.PI), 0f); // it bends in
                rt.localScale = Vector3.one * Mathf.Lerp(2.1f, 1f, t);
                rt.localEulerAngles = new Vector3(0f, 0f, -520f * t);
                rt.SetAsLastSibling(); // in front of its own trail
                Emit(rt.anchoredPosition, FxSprites.Dot, Random.insideUnitCircle * 20f, 0.35f, h * 0.45f * rt.localScale.x, new Color(team.r, team.g, team.b, 0.45f), new Color(team.r, team.g, team.b, 0f), 0f, 0f, 0f);
            }, x => x);
            if (rt == null) yield break; // a new game cleared the table

            AudioManager.Play(Sfx.Kick, 1f);
            AudioManager.Play(Sfx.Crowd, 0.5f);
            Ripple(hit, look.Ripple);
            Ripple(hit, new Color(1f, 1f, 1f, 0.8f), 0.07f);
            for (int i = 0; i < 16; i++) Spawn(look, hit + Random.insideUnitCircle * (h * 0.3f));
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f;
                Color c = i % 2 == 0 ? Color.white : new Color(team.r, team.g, team.b, 1f);
                Emit(hit, FxSprites.Sparkle, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(240f, 420f), Random.Range(0.45f, 0.8f), Random.Range(18f, 34f), c, new Color(c.r, c.g, c.b, 0f), 0f, 200f, 0f);
            }

            int n = holders.Count;
            var homes = new List<Vector2>();
            var away = new List<Vector2>();
            var fades = new List<CanvasGroup>();
            var turns = new List<float>();
            for (int i = 0; i < n; i++)
            {
                if (holders[i] == null) yield break;
                holders[i].GetComponent<RectMask2D>().enabled = false;            // a mask can't follow a spinning card
                fades.Add(holders[i].gameObject.AddComponent<CanvasGroup>());
                homes.Add(holders[i].anchoredPosition);
                float side = n > 1 ? i / (n - 1f) * 2f - 1f : 0.3f;
                away.Add(new Vector2(side * 430f + Random.Range(-60f, 60f), Random.Range(330f, 520f)));
                turns.Add(Random.Range(260f, 560f) * (side < 0f ? 1f : -1f));
            }
            yield return Tween.Run(Mathf.Max(0.6f, Tween.Scaled(0.95f)), t =>
            {
                for (int i = 0; i < n; i++)
                {
                    if (holders[i] == null) continue;
                    holders[i].anchoredPosition = homes[i] + new Vector2(away[i].x * t, away[i].y * t - 520f * t * t); // up, over and down
                    holders[i].localEulerAngles = new Vector3(0f, 0f, turns[i] * t);
                    fades[i].alpha = Mathf.Clamp01(2.2f - t * 2.2f);
                }
                if (rt == null) return;
                rt.anchoredPosition = hit + new Vector2(330f * t, 620f * t);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, t);
                rt.localEulerAngles = new Vector3(0f, 0f, -520f - 700f * t);
                ball.color = new Color(1f, 1f, 1f, Mathf.Clamp01(3f - t * 3f));
            }, x => x);
            foreach (var holder in holders) if (holder != null) Destroy(holder.gameObject);
            if (ball != null) Destroy(ball.gameObject);
        }

        // An Ace used as a burn: a big flash on the pile, shockwave rings and a burst of the burner's particles flying outwards.
        public void BurnFlare(Vector2 at)
        {
            if (Enabled) StartCoroutine(BurnFlareRoutine(at));
        }

        private IEnumerator BurnFlareRoutine(Vector2 at)
        {
            Ripple(at, new Color(1f, 0.5f, 0.1f, 0.95f));
            Ripple(at, new Color(1f, 0.85f, 0.45f, 0.75f), 0.1f);
            for (int i = 0; i < 48; i++)
            {
                Vector2 from = at + new Vector2(Random.Range(-115f, 115f), Random.Range(-130f, 30f));
                Vector2 up = new Vector2(Random.Range(-45f, 45f), Random.Range(240f, 520f));
                Color hot = new Color(1f, Random.Range(0.55f, 0.9f), Random.Range(0.1f, 0.3f), 1f);
                Emit(from, FxSprites.Dot, up, Random.Range(0.45f, 0.95f), Random.Range(26f, 62f), hot, new Color(0.85f, 0.12f, 0.04f, 0f), 60f, 0f, 50f);
            }
            var flash = UIBuild.Image("BurnFlash", Layer, FxSprites.Dot, new Color(1f, 0.6f, 0.15f, 0.85f), new Vector2(320f, 400f), at);
            yield return Tween.Run(Mathf.Max(0.35f, Tween.Scaled(0.6f)), t =>
            {
                flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 2.3f, t);
                flash.color = new Color(1f, 0.6f, 0.15f, 0.85f * (1f - t));
            });
            Destroy(flash.gameObject);
        }

        public void AceBurnBurst(Vector2 at, FxStyle style)
        {
            if (Enabled) StartCoroutine(AceBurnRoutine(at, style));
        }

        private IEnumerator AceBurnRoutine(Vector2 at, FxStyle style)
        {
            Look look = LookOf(style);
            Ripple(at, look.Ripple);
            Ripple(at, new Color(1f, 1f, 1f, 0.7f), 0.08f);
            Ripple(at, look.Ripple, 0.18f);

            // The burst: particles race outwards in a ring, then drift up.
            for (int i = 0; i < 70; i++)
            {
                float a = i / 70f * Mathf.PI * 2f + Random.Range(-0.05f, 0.05f);
                float speed = Random.Range(260f, 480f);
                Color hot = look.Rainbow ? Bright[i % Bright.Length] : look.Hot;
                Color cool = look.Rainbow ? new Color(hot.r, hot.g, hot.b, 0f) : look.Cool;
                Emit(at, look.Sprite ?? FxSprites.Dot, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, Random.Range(0.55f, 1.0f),
                    Random.Range(look.Size.x * 1.2f, look.Size.y * 1.6f), hot, cool, 120f, look.Spin, 30f);
            }

            // A flash (and, for fire, a fireball) that swells and fades.
            Sprite core = style == FxStyle.Classic ? EmojiArt.Get(8) : FxSprites.Dot;
            Color tint = style == FxStyle.Classic ? Color.white : look.Edge;
            var flash = UIBuild.Image("AceBurnFlash", Layer, FxSprites.Dot, new Color(1f, 0.95f, 0.8f, 0.9f), new Vector2(260f, 260f), at);
            var ball = UIBuild.Image("AceBurnCore", Layer, core, tint, new Vector2(180f, 180f), at);
            yield return Tween.Run(Mathf.Max(0.4f, Tween.Scaled(0.7f)), t =>
            {
                flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 2.6f, t);
                flash.color = new Color(1f, 0.95f, 0.8f, 0.9f * (1f - t));
                float s = t < 0.35f ? Mathf.Lerp(0.3f, 1.5f, t / 0.35f) : Mathf.Lerp(1.5f, 1.9f, (t - 0.35f) / 0.65f);
                ball.rectTransform.localScale = Vector3.one * s;
                ball.color = new Color(tint.r, tint.g, tint.b, tint.a * (t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f));
            });
            Destroy(flash.gameObject);
            Destroy(ball.gameObject);
        }

        // win celebrations

        // Plays a win celebration around a point (usually the winner's seat).
        public void Celebrate(Vector2 at, CelebrationStyle style)
        {
            if (Enabled) StartCoroutine(CelebrateRoutine(at, style));
        }

        private IEnumerator CelebrateRoutine(Vector2 at, CelebrationStyle style)
        {
            switch (style)
            {
                case CelebrationStyle.Fireworks:
                    for (int burst = 0; burst < 5; burst++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-320f, 320f), Random.Range(60f, 300f));
                        Color c = Bright[Random.Range(0, Bright.Length)];
                        Ripple(p, new Color(c.r, c.g, c.b, 0.7f));
                        AudioManager.Play(Sfx.Burn, 0.25f);
                        for (int i = 0; i < 36; i++)
                        {
                            float a = i / 36f * Mathf.PI * 2f;
                            float speed = Random.Range(180f, 300f);
                            Emit(p, FxSprites.Dot, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, Random.Range(0.8f, 1.2f), Random.Range(10f, 18f),
                                Color.Lerp(Color.white, c, 0.4f), new Color(c.r, c.g, c.b, 0f), -160f, 0f, 20f);
                        }
                        yield return new WaitForSecondsRealtime(0.28f);
                    }
                    break;

                case CelebrationStyle.CoinShower:
                    for (int i = 0; i < 70; i++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-420f, 420f), Random.Range(260f, 420f));
                        Emit(p, FxSprites.Coin, new Vector2(Random.Range(-40f, 40f), Random.Range(-60f, 0f)), Random.Range(1.4f, 2f), Random.Range(26f, 40f),
                            new Color(1f, 0.85f, 0.3f, 1f), new Color(1f, 0.7f, 0.15f, 0f), -520f, Random.Range(-200f, 200f), 10f, 0.55f);
                        if (i % 6 == 0) AudioManager.Play(Sfx.CardDraw, 0.2f);
                        yield return new WaitForSecondsRealtime(0.02f);
                    }
                    break;

                case CelebrationStyle.Starburst:
                    Ripple(at, new Color(1f, 0.85f, 0.4f, 0.9f));
                    Ripple(at, new Color(1f, 1f, 1f, 0.7f), 0.12f);
                    for (int ring = 0; ring < 2; ring++)
                    {
                        for (int i = 0; i < 28; i++)
                        {
                            float a = (i + ring * 0.5f) / 28f * Mathf.PI * 2f;
                            float speed = ring == 0 ? 340f : 220f;
                            Emit(at, FxSprites.Sparkle, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed, 1f, ring == 0 ? 30f : 22f,
                                new Color(1f, 0.97f, 0.7f, 1f), new Color(1f, 0.7f, 0.2f, 0f), 0f, 180f, 0f);
                        }
                        yield return new WaitForSecondsRealtime(0.15f);
                    }
                    break;

                case CelebrationStyle.Bubbles:
                    for (int i = 0; i < 60; i++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-380f, 380f), Random.Range(-140f, 40f));
                        Emit(p, FxSprites.Ring, new Vector2(Random.Range(-20f, 20f), Random.Range(60f, 140f)), Random.Range(1.3f, 2.2f), Random.Range(16f, 44f),
                            new Color(0.9f, 0.98f, 1f, 0.9f), new Color(0.5f, 0.85f, 1f, 0f), 30f, 0f, 70f);
                        yield return new WaitForSecondsRealtime(0.025f);
                    }
                    break;

                // The Strike range (StrikeCollections)
                case CelebrationStyle.NeonSurge:
                    // Rings of glowing pixels pulse out from the winner.
                    for (int ring = 0; ring < 3; ring++)
                    {
                        Ripple(at, new Color(0.2f, 0.95f, 1f, 0.9f));
                        AudioManager.Play(Sfx.Burn, 0.2f);
                        for (int i = 0; i < 32; i++)
                        {
                            float a = (i + ring * 0.33f) / 32f * Mathf.PI * 2f;
                            Emit(at, null, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (380f - ring * 90f), 1f, 10f,
                                new Color(0.85f, 1f, 1f, 1f), new Color(0.1f, 0.85f, 1f, 0f), 0f, 0f, 0f);
                        }
                        yield return new WaitForSecondsRealtime(0.22f);
                    }
                    break;

                case CelebrationStyle.Firestorm:
                    // A wall of embers roars up from the bottom.
                    for (int i = 0; i < 100; i++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-440f, 440f), Random.Range(-80f, 0f));
                        Emit(p, FxSprites.Dot, new Vector2(Random.Range(-30f, 30f), Random.Range(180f, 380f)), Random.Range(1f, 1.8f), Random.Range(14f, 34f),
                            new Color(1f, 0.9f, 0.5f, 1f), new Color(0.8f, 0.15f, 0.02f, 0f), 60f, 0f, 90f);
                        if (i % 20 == 0) AudioManager.Play(Sfx.Burn, 0.2f);
                        yield return new WaitForSecondsRealtime(0.015f);
                    }
                    break;

                case CelebrationStyle.CheckeredFlag:
                    // Red and white speed streaks race across, then black and white squares flutter down.
                    for (int i = 0; i < 50; i++)
                    {
                        Vector2 p = at + new Vector2(-480f, Random.Range(-120f, 280f));
                        Emit(p, FxSprites.Streak, new Vector2(Random.Range(650f, 950f), Random.Range(-20f, 20f)), Random.Range(0.8f, 1.2f), Random.Range(70f, 120f),
                            i % 2 == 0 ? new Color(1f, 0.25f, 0.28f, 1f) : Color.white, new Color(1f, 1f, 1f, 0f), 0f, 0f, 0f);
                        if (i % 10 == 0) yield return new WaitForSecondsRealtime(0.05f);
                    }
                    for (int i = 0; i < 60; i++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-420f, 420f), Random.Range(220f, 380f));
                        Color c = i % 2 == 0 ? Color.white : new Color(0.08f, 0.08f, 0.1f, 1f);
                        Emit(p, null, new Vector2(Random.Range(-60f, 60f), Random.Range(-80f, 0f)), Random.Range(1.4f, 2f), Random.Range(12f, 18f),
                            c, new Color(c.r, c.g, c.b, 0f), -300f, Random.Range(-300f, 300f), 40f);
                    }
                    break;

                case CelebrationStyle.Blizzard:
                    // Snowflakes swirl down across the table.
                    for (int i = 0; i < 110; i++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-460f, 460f), Random.Range(260f, 420f));
                        Emit(p, FxSprites.Snowflake, new Vector2(Random.Range(-140f, -40f), Random.Range(-60f, -10f)), Random.Range(1.6f, 2.4f), Random.Range(14f, 30f),
                            Color.white, new Color(0.6f, 0.85f, 1f, 0f), -60f, Random.Range(-120f, 120f), 120f);
                        yield return new WaitForSecondsRealtime(0.012f);
                    }
                    break;

                case CelebrationStyle.ToxicBloom:
                    // Three bursts of green gas with bubbles rising out of them.
                    for (int b = 0; b < 3; b++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-300f, 300f), Random.Range(40f, 240f));
                        Ripple(p, new Color(0.6f, 1f, 0.25f, 0.8f));
                        AudioManager.Play(Sfx.Burn, 0.2f);
                        for (int i = 0; i < 20; i++)
                        {
                            float a = i / 20f * Mathf.PI * 2f;
                            Emit(p, FxSprites.Puff, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(110f, 220f), Random.Range(1f, 1.4f), Random.Range(30f, 56f),
                                new Color(0.6f, 1f, 0.3f, 0.9f), new Color(0.2f, 0.5f, 0.05f, 0f), 30f, 0f, 40f);
                        }
                        for (int i = 0; i < 10; i++)
                            Emit(p, FxSprites.Ring, new Vector2(Random.Range(-40f, 40f), Random.Range(80f, 160f)), Random.Range(1.2f, 1.8f), Random.Range(12f, 26f),
                                new Color(0.85f, 1f, 0.4f, 0.9f), new Color(0.4f, 0.8f, 0.1f, 0f), 30f, 0f, 60f);
                        yield return new WaitForSecondsRealtime(0.3f);
                    }
                    break;

                case CelebrationStyle.Thunderclap:
                    // Lightning strikes round the table: a white flash and crackling splinters each time.
                    for (int s = 0; s < 4; s++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-340f, 340f), Random.Range(40f, 280f));
                        Ripple(p, new Color(0.6f, 0.85f, 1f, 0.9f));
                        Emit(p, FxSprites.Dot, Vector2.zero, 0.25f, 240f, new Color(1f, 1f, 1f, 0.9f), new Color(0.4f, 0.7f, 1f, 0f), 0f, 0f, 0f);
                        AudioManager.Play(Sfx.Burn, 0.3f);
                        for (int i = 0; i < 18; i++)
                        {
                            float a = Random.Range(0f, Mathf.PI * 2f);
                            Emit(p, FxSprites.Shard, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(300f, 520f), Random.Range(0.3f, 0.5f), Random.Range(24f, 44f),
                                Color.white, new Color(0.2f, 0.6f, 1f, 0f), 0f, 0f, 200f);
                        }
                        yield return new WaitForSecondsRealtime(0.3f);
                    }
                    break;

                case CelebrationStyle.PaintBomb:
                    // Paint bombs go off: splats of yellow, orange, brown and white fly out and fall.
                    Color[] paint = { new Color(1f, 0.78f, 0.15f), new Color(1f, 0.45f, 0.1f), new Color(0.45f, 0.28f, 0.14f), Color.white };
                    for (int b = 0; b < 4; b++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-320f, 320f), Random.Range(60f, 260f));
                        Color c = paint[b % paint.Length];
                        Ripple(p, new Color(c.r, c.g, c.b, 0.8f));
                        AudioManager.Play(Sfx.Burn, 0.3f);
                        for (int i = 0; i < 26; i++)
                        {
                            float a = Random.Range(0f, Mathf.PI * 2f);
                            Color pc = paint[Random.Range(0, paint.Length)];
                            Emit(p, FxSprites.Splat, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(200f, 420f), Random.Range(1f, 1.5f), Random.Range(24f, 48f),
                                pc, new Color(pc.r, pc.g, pc.b, 0f), -500f, Random.Range(-200f, 200f), 0f);
                        }
                        yield return new WaitForSecondsRealtime(0.25f);
                    }
                    break;

                case CelebrationStyle.HealingBloom:
                    // A ring of leaves spirals up round the winner, with soft green light.
                    Ripple(at, new Color(0.5f, 1f, 0.7f, 0.8f));
                    for (int i = 0; i < 36; i++)
                    {
                        float a = i / 36f * Mathf.PI * 2f;
                        Emit(at, FxSprites.Leaf, new Vector2(Mathf.Cos(a) * Random.Range(160f, 260f), Mathf.Sin(a) * 120f + 120f), Random.Range(1.4f, 2f), Random.Range(18f, 30f),
                            new Color(0.75f, 1f, 0.85f, 1f), new Color(0.2f, 0.8f, 0.45f, 0f), 40f, Random.Range(-160f, 160f), 60f);
                    }
                    for (int i = 0; i < 30; i++)
                    {
                        Emit(at + new Vector2(Random.Range(-300f, 300f), Random.Range(-60f, 60f)), FxSprites.Sparkle,
                            new Vector2(0f, Random.Range(60f, 160f)), Random.Range(1.2f, 1.8f), Random.Range(14f, 26f),
                            new Color(0.85f, 1f, 0.9f, 1f), new Color(0.3f, 0.9f, 0.55f, 0f), 20f, 0f, 40f);
                        yield return new WaitForSecondsRealtime(0.02f);
                    }
                    break;

                case CelebrationStyle.SmokeBomb:
                    // A smoke bomb: dark smoke billows out, then silver sparkles glint through it.
                    AudioManager.Play(Sfx.Burn, 0.3f);
                    for (int i = 0; i < 40; i++)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        Emit(at + new Vector2(0f, 80f), FxSprites.Puff, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * Random.Range(80f, 220f), Random.Range(1.4f, 2f),
                            Random.Range(60f, 120f), new Color(0.48f, 0.45f, 0.78f, 0.9f), new Color(0.12f, 0.1f, 0.24f, 0f), 20f, 0f, 20f);
                    }
                    yield return new WaitForSecondsRealtime(0.5f);
                    for (int i = 0; i < 24; i++)
                        Emit(at + new Vector2(Random.Range(-260f, 260f), Random.Range(0f, 220f)), FxSprites.Sparkle, Vector2.zero, Random.Range(0.6f, 1f),
                            Random.Range(18f, 30f), new Color(0.9f, 0.9f, 1f, 1f), new Color(0.6f, 0.6f, 0.9f, 0f), 0f, 120f, 0f);
                    break;

                case CelebrationStyle.GaleForce:
                    // Gusts of wind sweep across, carrying leaves with them.
                    for (int i = 0; i < 70; i++)
                    {
                        Vector2 p = at + new Vector2(-480f, Random.Range(-150f, 300f));
                        Emit(p, FxSprites.Streak, new Vector2(Random.Range(700f, 1000f), Random.Range(-40f, 40f)), Random.Range(0.8f, 1.1f), Random.Range(60f, 120f),
                            Color.white, new Color(0.3f, 0.88f, 0.82f, 0f), 0f, 0f, 30f);
                        if (i % 3 == 0)
                            Emit(p, FxSprites.Leaf, new Vector2(Random.Range(500f, 800f), Random.Range(-60f, 60f)), Random.Range(1f, 1.4f), Random.Range(16f, 26f),
                                new Color(0.75f, 1f, 0.95f, 1f), new Color(0.3f, 0.88f, 0.82f, 0f), 0f, Random.Range(-400f, 400f), 120f);
                        if (i % 7 == 0) yield return new WaitForSecondsRealtime(0.04f);
                    }
                    break;

                case CelebrationStyle.PearlTide:
                    // A wave of sea spray bursts up round the winner, then pearls and gold glints rain down through rising bubbles.
                    Ripple(at, new Color(0.5f, 0.95f, 1f, 0.85f));
                    AudioManager.Play(Sfx.Burn, 0.25f);
                    for (int i = 0; i < 46; i++)
                    {
                        float a = Random.Range(0.12f, 0.88f) * Mathf.PI;
                        Emit(at + new Vector2(Random.Range(-60f, 60f), 0f), FxSprites.Dot, new Vector2(Mathf.Cos(a) * Random.Range(160f, 380f), Mathf.Sin(a) * Random.Range(300f, 560f)),
                            Random.Range(0.9f, 1.3f), Random.Range(10f, 22f), new Color(0.85f, 1f, 1f, 1f), new Color(0.1f, 0.55f, 0.8f, 0f), -700f, 0f, 20f);
                    }
                    yield return new WaitForSecondsRealtime(0.35f);
                    for (int i = 0; i < 60; i++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-420f, 420f), Random.Range(260f, 340f));
                        if (i % 3 == 2)
                            Emit(p, FxSprites.Sparkle, new Vector2(Random.Range(-20f, 20f), Random.Range(-160f, -90f)), Random.Range(1.4f, 2f), Random.Range(16f, 28f),
                                new Color(1f, 0.88f, 0.45f, 1f), new Color(0.95f, 0.7f, 0.2f, 0f), 0f, 120f, 30f);
                        else
                            Emit(p, FxSprites.Dot, new Vector2(Random.Range(-20f, 20f), Random.Range(-60f, -20f)), Random.Range(1.6f, 2.2f), Random.Range(16f, 28f),
                                new Color(0.98f, 0.97f, 0.93f, 1f), new Color(0.95f, 0.9f, 0.8f, 0f), -260f, 0f, 20f);
                        if (i % 4 == 0)
                            Emit(at + new Vector2(Random.Range(-380f, 380f), Random.Range(-120f, -40f)), FxSprites.Ring, new Vector2(0f, Random.Range(90f, 180f)),
                                Random.Range(1.2f, 1.8f), Random.Range(14f, 30f), new Color(0.75f, 0.97f, 1f, 0.95f), new Color(0.3f, 0.75f, 0.95f, 0f), 30f, 0f, 60f);
                        if (i % 6 == 5) yield return new WaitForSecondsRealtime(0.05f);
                    }
                    break;

                case CelebrationStyle.Hoedown:
                    // Dust kicks up along the ground, then horseshoes, sheriff stars and gold coins rain down.
                    for (int i = 0; i < 24; i++)
                        Emit(at + new Vector2(Random.Range(-360f, 360f), Random.Range(-90f, -30f)), FxSprites.Puff, new Vector2(Random.Range(-60f, 60f), Random.Range(30f, 90f)),
                            Random.Range(1.1f, 1.7f), Random.Range(60f, 110f), new Color(0.85f, 0.62f, 0.38f, 0.7f), new Color(0.6f, 0.4f, 0.22f, 0f), 10f, 0f, 20f);
                    for (int i = 0; i < 84; i++)
                    {
                        Vector2 p = at + new Vector2(Random.Range(-420f, 420f), Random.Range(260f, 360f));
                        Sprite piece = i % 3 == 0 ? FxSprites.Horseshoe : i % 3 == 1 ? FxSprites.Star : FxSprites.Coin;
                        Emit(p, piece, new Vector2(Random.Range(-40f, 40f), Random.Range(-120f, -40f)), Random.Range(1.5f, 2.1f), Random.Range(22f, 40f),
                            i % 3 == 0 ? new Color(0.86f, 0.88f, 0.94f, 1f) : new Color(1f, 0.84f, 0.4f, 1f), new Color(0.8f, 0.5f, 0.2f, 0f), -280f, Random.Range(-260f, 260f), 30f);
                        if (i % 7 == 6) yield return new WaitForSecondsRealtime(0.05f);
                    }
                    break;

                case CelebrationStyle.Melody:
                    yield return PlayMelody(at);
                    break;

                case CelebrationStyle.RedGoal:
                    yield return ScoreGoal(at, new Color(0.9f, 0.15f, 0.2f));
                    break;

                case CelebrationStyle.BlueGoal:
                    yield return ScoreGoal(at, new Color(0.16f, 0.42f, 0.95f));
                    break;

                default: // confetti
                    for (int i = 0; i < 130; i++)
                    {
                        Color c = Bright[Random.Range(0, Bright.Length)];
                        float a = Random.Range(0.15f, 0.85f) * Mathf.PI;
                        Emit(at, null, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(250f, 560f), Random.Range(1.3f, 2.1f), Random.Range(10f, 16f),
                            c, new Color(c.r, c.g, c.b, 0f), -600f, Random.Range(-500f, 500f), 50f, 0.55f);
                    }
                    break;
            }
        }

        // The Encore win: a stave unrolls by the winner, the tune plays with each note landing on it, then they all leap off in a shower of music.
        private IEnumerator PlayMelody(Vector2 at)
        {
            const float width = 800f, space = 20f, eighth = 0.145f, noteSize = 92f;
            // In a game: above or below the big WINS banner, so neither covers the other. In the small preview: just above the middle.
            Rect area = Layer.rect;
            bool fullTable = area.height > 800f;
            Vector2 centre = fullTable ? new Vector2(Mathf.Clamp(at.x, -200f, 200f), at.y > -150f ? 285f : -205f)
                : new Vector2(at.x, Mathf.Min(at.y + 170f, area.yMax - 170f));

            RectTransform root = UIBuild.Rect("Melody", Layer, new Vector2(width, 240f), centre);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var back = UIBuild.Image("Back", root, UIKit.PanelSprite, new Color(0.07f, 0.035f, 0.17f, 0.8f), new Vector2(width + 40f, 250f), new Vector2(0f, 22f));
            back.type = Image.Type.Sliced;
            float bottom = -2f * space, left = -width * 0.5f;
            var lines = new List<RectTransform>();
            for (int i = 0; i < 5; i++)
            {
                var line = UIBuild.Image("Line", root, null, new Color(1f, 0.9f, 0.66f, 0.85f), new Vector2(width, 2.5f), new Vector2(left, bottom + i * space)).rectTransform;
                line.pivot = new Vector2(0f, 0.5f);
                line.anchoredPosition = new Vector2(left, bottom + i * space);
                lines.Add(line);
            }
            var clef = UIBuild.Image("Clef", root, FxSprites.TrebleClef, new Color(1f, 0.83f, 0.36f), Vector2.one * (space * 8f), new Vector2(left + 46f, bottom + space * 2f)).rectTransform;
            Ripple(at, new Color(0.4f, 0.92f, 1f, 0.9f));
            yield return Tween.Run(0.28f, t =>
            {
                if (root == null) return;
                group.alpha = t;
                foreach (var line in lines) line.localScale = new Vector3(t, 1f, 1f);
                clef.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, UIMotion.BackOut(t));
            }, x => x);

            var tune = MusicArt.Tune;
            var notes = new List<RectTransform>();
            var homes = new List<Vector2>();
            float played = 0f, next = 0f, born = Time.unscaledTime;
            var landed = new List<float>();
            float total = 0f;
            foreach (var (_, length, _) in tune) total += length * eighth;
            while (root != null && played < total)
            {
                played = Time.unscaledTime - born;
                while (notes.Count < tune.Length && played >= next)
                {
                    int i = notes.Count;
                    var (semitone, length, step) = tune[i];
                    AudioManager.PlayNote(semitone, 0.85f);
                    if (length > 1 || i == 1) AudioManager.PlayNote(i == tune.Length - 1 ? -12 : semitone - 12, 0.4f); // a soft low note under the long ones
                    if (i == tune.Length - 1) { AudioManager.PlayNote(4, 0.45f); AudioManager.PlayNote(7, 0.45f); }        // and a full chord to finish
                    Color c = MusicArt.Colours[i % MusicArt.Colours.Length];
                    Vector2 head = new Vector2(left + 128f + i * (width - 178f) / (tune.Length - 1), bottom + step * space * 0.5f);
                    for (int ledger = 10; ledger <= step; ledger += 2)
                        UIBuild.Image("Ledger", root, null, new Color(1f, 0.9f, 0.66f, 0.85f), new Vector2(40f, 2.5f), new Vector2(head.x, bottom + ledger * space * 0.5f));
                    Vector2 home = head + new Vector2(0.16f, 0.62f) * (noteSize * 0.5f);
                    var note = UIBuild.Image("Note", root, FxSprites.Note(length > 1 ? 0 : 1), c, Vector2.one * noteSize, home);
                    note.rectTransform.localScale = Vector3.zero;
                    notes.Add(note.rectTransform);
                    homes.Add(home);
                    landed.Add(next);
                    next += length * eighth;
                    for (int s = 0; s < 4; s++)
                        Emit(centre + head, s == 0 ? FxSprites.Sparkle : FxSprites.Note(Random.Range(0, 3)), new Vector2(Random.Range(-110f, 110f), Random.Range(120f, 280f)), Random.Range(0.7f, 1.2f),
                            s == 0 ? 60f : Random.Range(26f, 42f), Color.Lerp(c, Color.white, 0.3f), new Color(c.r, c.g, c.b, 0f), -60f, Random.Range(-60f, 60f), 60f);
                }
                for (int i = 0; i < notes.Count; i++)
                {
                    float age = played - landed[i];
                    notes[i].localScale = Vector3.one * UIMotion.BackOut(Mathf.Clamp01(age / 0.16f));
                    notes[i].anchoredPosition = homes[i] + new Vector2(0f, 7f * Mathf.Exp(-age * 2f) * Mathf.Abs(Mathf.Sin(age * 12f)));
                }
                yield return null;
            }
            if (root == null) yield break; // a new game cleared the table

            // The finale: every note leaps off the stave and a shower of them rises round the winner.
            for (int i = 0; i < 60; i++)
            {
                Color c = MusicArt.Colours[i % MusicArt.Colours.Length];
                Emit(centre + new Vector2(Random.Range(-width * 0.5f, width * 0.5f), Random.Range(-60f, 60f)), i % 5 == 0 ? FxSprites.Sparkle : FxSprites.Note(i % 3),
                    new Vector2(Random.Range(-140f, 140f), Random.Range(120f, 420f)), Random.Range(1.1f, 1.9f), Random.Range(34f, 64f), c, new Color(c.r, c.g, c.b, 0f), -190f, Random.Range(-90f, 90f), 60f);
            }
            yield return Tween.Run(0.6f, t =>
            {
                if (root == null) return;
                group.alpha = 1f - t * t;
                for (int i = 0; i < notes.Count; i++)
                    notes[i].anchoredPosition = homes[i] + new Vector2(0f, 190f * Mathf.Clamp01(t * 1.4f - 0.4f * i / notes.Count));
            }, x => x);
            if (root != null) Destroy(root.gameObject);
        }

        // The Matchday win: a goal drops in, the winner's shot curls into the top corner, the net bulges and team confetti rains down.
        private IEnumerator ScoreGoal(Vector2 at, Color team)
        {
            // In a game: above or below the big WINS banner, so neither covers the other. In the small preview: just above the middle.
            Rect area = Layer.rect;
            bool fullTable = area.height > 800f;
            Vector2 centre = fullTable ? new Vector2(Mathf.Clamp(at.x, -200f, 200f), at.y > -150f ? 285f : -205f)
                : new Vector2(at.x, Mathf.Min(at.y + 170f, area.yMax - 170f));
            const float size = 460f;                                              // the goal fills the bottom 57% of its square picture

            RectTransform root = UIBuild.Rect("Goal", Layer, new Vector2(size, size), centre + new Vector2(0f, size * 0.21f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var net = UIBuild.Image("Net", root, FxSprites.Goal, Color.white, new Vector2(size, size), Vector2.zero).rectTransform;
            var ball = UIBuild.Image("Football", root, FxSprites.Football, Color.white, Vector2.one * 74f, Vector2.zero).rectTransform;
            ball.gameObject.SetActive(false);
            yield return Tween.Run(0.28f, t =>
            {
                if (root == null) return;
                group.alpha = t;
                root.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, UIMotion.BackOut(t));
            }, x => x);
            if (root == null) yield break;

            // The shot: from the winner, bending away and then into the top corner.
            AudioManager.Play(Sfx.Kick, 0.9f);
            ball.gameObject.SetActive(true);
            Vector2 start = at - root.anchoredPosition, corner = new Vector2(size * 0.33f, -size * 0.03f), bend = (start + corner) * 0.5f + new Vector2(280f, 90f);
            yield return Tween.Run(0.5f, t =>
            {
                if (root == null) return;
                ball.anchoredPosition = Vector2.Lerp(Vector2.Lerp(start, bend, t), Vector2.Lerp(bend, corner, t), t);
                ball.localScale = Vector3.one * Mathf.Lerp(1.7f, 0.85f, t);
                ball.localEulerAngles = new Vector3(0f, 0f, 620f * t);
                root.SetAsLastSibling(); // in front of its own trail
                Emit(root.anchoredPosition + ball.anchoredPosition, FxSprites.Dot, Vector2.zero, 0.35f, 54f * ball.localScale.x, new Color(team.r, team.g, team.b, 0.5f), new Color(team.r, team.g, team.b, 0f), 0f, 0f, 0f);
            }, x => x);
            if (root == null) yield break;

            AudioManager.Play(Sfx.Crowd, 0.9f);
            Ripple(root.anchoredPosition + corner, new Color(team.r, team.g, team.b, 0.95f));
            // Inside the net, so the big WINS banner never covers it.
            var shout = UIKit.Label(root, "GOAL!", 92f, new Vector2(700f, 120f), new Vector2(0f, size * -0.2f), TMPro.TextAlignmentOptions.Center, Color.white, true);
            shout.outlineWidth = 0.22f;
            shout.outlineColor = new Color32(255, 255, 255, 255);
            StartCoroutine(GoalConfetti(root.anchoredPosition, team));
            yield return Tween.Run(1.7f, t =>
            {
                if (root == null) return;
                float shake = Mathf.Exp(-t * 7f) * Mathf.Sin(t * 60f);
                net.localScale = new Vector3(1f + 0.05f * shake, 1f - 0.04f * shake, 1f);                // the net bulges and settles
                float drop = Mathf.Clamp01(t * 3.2f), bounce = Mathf.Abs(Mathf.Cos(drop * Mathf.PI * 1.5f)) * (1f - drop);
                ball.anchoredPosition = new Vector2(corner.x - 50f * drop, Mathf.Lerp(-size * 0.5f + 34f, corner.y, bounce)); // it falls and bounces
                ball.localEulerAngles = new Vector3(0f, 0f, 620f + 160f * drop);
                shout.rectTransform.localScale = Vector3.one * (UIMotion.BackOut(Mathf.Clamp01(t * 7f)) * (1f + 0.04f * Mathf.Sin(t * 22f)));
                group.alpha = Mathf.Clamp01((1f - t) * 4f);
            }, x => x);
            if (root != null) Destroy(root.gameObject);
        }

        private IEnumerator GoalConfetti(Vector2 at, Color team)
        {
            for (int i = 0; i < 110; i++)
            {
                Color c = i % 2 == 0 ? Color.white : Color.Lerp(team, Color.white, i % 4 == 1 ? 0.2f : 0f);
                Vector2 p = at + new Vector2(Random.Range(-470f, 470f), Random.Range(170f, 330f));
                if (i % 12 == 0) Emit(p, FxSprites.Football, new Vector2(Random.Range(-70f, 70f), Random.Range(-40f, 60f)), 1.9f, Random.Range(34f, 52f), Color.white, new Color(1f, 1f, 1f, 0f), -420f, Random.Range(-300f, 300f), 0f);
                else Emit(p, null, new Vector2(Random.Range(-70f, 70f), Random.Range(-60f, 20f)), Random.Range(1.5f, 2.2f), Random.Range(11f, 18f), c, new Color(c.r, c.g, c.b, 0f), -260f, Random.Range(-420f, 420f), 60f, 0.55f);
                if (i % 8 == 7) yield return new WaitForSecondsRealtime(0.05f);
            }
        }

        // particles

        private void Spawn(Look look, Vector2 at)
        {
            Color hot = look.Hot, cool = look.Cool;
            Sprite sprite = FxSprites.IsNote(look.Sprite) ? FxSprites.Note(Random.Range(0, 3)) : look.Sprite; // a mix of notes
            if (look.Rainbow)
            {
                hot = Bright[Random.Range(0, Bright.Length)];
                cool = new Color(hot.r, hot.g, hot.b, 0f);
            }
            Emit(at, sprite, new Vector2(Random.Range(look.SpeedX.x, look.SpeedX.y), Random.Range(look.SpeedY.x, look.SpeedY.y)),
                Random.Range(look.Life.x, look.Life.y), Random.Range(look.Size.x, look.Size.y), hot, cool, look.Gravity,
                look.Spin > 0f ? Random.Range(-look.Spin, look.Spin) : 0f, look.Wobble, look.Rainbow && sprite == null ? 0.55f : 1f);
        }

        private void Emit(Vector2 at, Sprite sprite, Vector2 velocity, float life, float size, Color hot, Color cool,
            float gravity, float spin, float wobble, float aspect = 1f)
        {
            if (live.Count >= MaxParticles) return;
            Particle p = null;
            while (p == null && spare.Count > 0)
            {
                p = spare.Pop();
                if (p.Image == null) p = null; // destroyed when a new game cleared the effects layer
            }
            if (p == null) p = new Particle { Image = UIBuild.Image("Particle", Layer, null, Color.white, Vector2.one * 16f, Vector2.zero) };
            p.Image.gameObject.SetActive(true);
            p.Image.sprite = sprite; // null = a plain square (confetti)
            p.Image.color = hot;
            var rt = p.Image.rectTransform;
            rt.SetAsLastSibling();
            rt.anchoredPosition = at;
            rt.localEulerAngles = new Vector3(0f, 0f, sprite == FxSprites.Dot || sprite == FxSprites.Eye || sprite == FxSprites.Bat || sprite == FxSprites.Streak ? 0f
                : FxSprites.IsNote(sprite) ? Random.Range(-14f, 14f) : Random.Range(0f, 360f)); // eyes, bats and notes stay upright, streaks stay level
            p.Velocity = velocity;
            p.MaxLife = p.Life = life;
            p.Size = size;
            p.Hot = hot;
            p.Cool = cool;
            p.Gravity = gravity;
            p.Spin = spin;
            p.Wobble = wobble;
            p.Aspect = aspect;
            live.Add(p);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TickPieces(dt);
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Particle p = live[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.Image == null)
                {
                    if (p.Image != null) p.Image.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    if (p.Image != null) spare.Push(p);
                    continue;
                }

                float age = 1f - p.Life / p.MaxLife;
                p.Velocity += new Vector2(Random.Range(-p.Wobble, p.Wobble), p.Gravity) * dt; // drift, and rise or fall
                var rt = p.Image.rectTransform;
                rt.anchoredPosition += p.Velocity * dt;
                if (p.Spin != 0f) rt.localEulerAngles += new Vector3(0f, 0f, p.Spin * dt);
                bool keepsSize = p.Aspect < 1f; // confetti and coins don't shrink, they fade at the end
                float s = p.Size * (keepsSize ? 1f : 1f - age * 0.6f);
                rt.sizeDelta = new Vector2(s, s * p.Aspect);
                p.Image.color = Color.Lerp(p.Hot, p.Cool, keepsSize ? Mathf.Max(0f, age * 2f - 1f) : age);
            }
        }
    }
}
