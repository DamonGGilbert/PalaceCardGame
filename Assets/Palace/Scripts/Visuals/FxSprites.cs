using System;
using UnityEngine;

namespace Palace
{
    // Small white shapes for effects (arrows, rings, sparks), drawn in code the first time they're needed. White so they can be tinted any colour.
    public static class FxSprites
    {
        private static Sprite chevron, ring, noEntry, dot;

        // A chevron pointing right (rotate it to point anywhere).
        public static Sprite Chevron => chevron != null ? chevron : chevron = Make("fx_chevron", 128, (x, y) =>
            Mathf.Min(Segment(x, y, 38, 20, 94, 64), Segment(x, y, 94, 64, 38, 108)) - 13f);

        public static Sprite Ring => ring != null ? ring : ring = Make("fx_ring", 128, (x, y) =>
            Mathf.Abs(Length(x - 64, y - 64) - 56f) - 5f);

        // Circle with a diagonal bar: the "skipped" symbol.
        public static Sprite NoEntry => noEntry != null ? noEntry : noEntry = Make("fx_no_entry", 128, (x, y) =>
            Mathf.Min(Mathf.Abs(Length(x - 64, y - 64) - 50f) - 9f, Segment(x, y, 30, 98, 98, 30) - 9f));

        private static Sprite snowflake, bat;

        // A six-armed snowflake (the Snowstorm burn).
        public static Sprite Snowflake => snowflake != null ? snowflake : snowflake = Make("fx_snowflake", 64, (x, y) =>
        {
            float best = 99f;
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                best = Mathf.Min(best, Segment(x, y, 32f, 32f, 32f + ca * 27f, 32f + sa * 27f));
                float mx = 32f + ca * 16f, my = 32f + sa * 16f;
                best = Mathf.Min(best, Segment(x, y, mx, my, mx + Mathf.Cos(a + 0.8f) * 8f, my + Mathf.Sin(a + 0.8f) * 8f));
                best = Mathf.Min(best, Segment(x, y, mx, my, mx + Mathf.Cos(a - 0.8f) * 8f, my + Mathf.Sin(a - 0.8f) * 8f));
            }
            return best - 2.6f;
        });

        // A bat with spread wings (the Bat Swarm burn).
        public static Sprite Bat => bat != null ? bat : bat = MakeAlpha("fx_bat", 64, (x, y) =>
        {
            float px = (x - 32f) / 30f, py = (y - 32f) / 30f, ax = Mathf.Abs(px);
            float body = Length(px / 0.16f, py / 0.3f);
            float head = Length(px / 0.12f, (py - 0.28f) / 0.12f);
            // wings: a curve that dips at the tips, with scalloped lower edges
            float top = 0.18f + 0.25f * ax - 0.35f * ax * ax;
            float bottom = -0.05f + 0.25f * ax - 0.1f * Mathf.Abs(Mathf.Sin(ax * 9f));
            bool wing = ax < 0.98f && py < top && py > bottom;
            bool ears = Mathf.Abs(px) > 0.04f && Mathf.Abs(px) < 0.11f && py > 0.32f && py < 0.46f - Mathf.Abs(px);
            return (body < 1f || head < 1f || wing || ears) ? 1f : 0f;
        });

        private static Sprite leaf, splat, streak, puff;

        // A pointed leaf with a centre vein (the Sanctuary burn and Healing Bloom).
        public static Sprite Leaf => leaf != null ? leaf : leaf = MakeAlpha("fx_leaf", 64, (x, y) =>
        {
            float px = (x - 32f) / 28f, py = (y - 32f) / 28f;
            float lens = Mathf.Max(Length(px, py - 0.55f), Length(px, py + 0.55f)) - 1.05f;   // two arcs meeting at points
            float shape = Mathf.Clamp01(0.5f - lens * 28f);
            float vein = Mathf.Clamp01(1f - Mathf.Abs(px) * 22f) * Mathf.Clamp01(1f - Mathf.Abs(py) * 1.1f);
            return shape * (1f - vein * 0.45f);
        });

        // A paint splat: a lumpy blob with spatter round it (the Kaboom burn and Paint Bomb).
        public static Sprite Splat => splat != null ? splat : splat = MakeAlpha("fx_splat", 64, (x, y) =>
        {
            float px = x - 32f, py = y - 32f;
            float ang = Mathf.Atan2(py, px);
            float r = 15f + 3.5f * Mathf.Sin(ang * 5f) + 2f * Mathf.Sin(ang * 9f + 1.3f);
            float d = Length(px, py) - r;
            for (int k = 0; k < 7; k++)
            {
                float a = k * 0.9f + 0.4f, dist = 22f + (k % 3) * 3f;
                d = Mathf.Min(d, Length(px - Mathf.Cos(a) * dist, py - Mathf.Sin(a) * dist) - (2.2f + (k % 2) * 1.6f));
            }
            return Mathf.Clamp01(0.5f - d);
        });

        // A long soft streak, bright in the middle and fading at both ends (wind, speed lines).
        public static Sprite Streak => streak != null ? streak : streak = MakeAlpha("fx_streak", 64, (x, y) =>
        {
            float dx = Mathf.Abs(x - 32f) / 31f, dy = Mathf.Abs(y - 32f) / 5f;
            return Mathf.Clamp01(1f - dy) * Mathf.Clamp01(1f - dx * dx);
        });

        // A soft round puff of smoke with a lumpy edge.
        public static Sprite Puff => puff != null ? puff : puff = MakeAlpha("fx_puff", 64, (x, y) =>
        {
            float px = x - 32f, py = y - 32f;
            float ang = Mathf.Atan2(py, px);
            float r = 24f + 3f * Mathf.Sin(ang * 4f + 0.7f) + 2f * Mathf.Sin(ang * 7f);
            float k = Mathf.Clamp01(1f - Length(px, py) / r);
            return k * k * (3f - 2f * k) * 0.9f;
        });

        private static Sprite shard, eye;

        // A long thin crystal splinter, bright along its middle (the Violet Rift burn).
        public static Sprite Shard => shard != null ? shard : shard = MakeAlpha("fx_shard", 64, (x, y) =>
        {
            float dx = Mathf.Abs(x - 32f) / 9f, dy = Mathf.Abs(y - 32f) / 30f;
            float diamond = 1f - (dx + dy);                                            // a tall thin diamond
            return Mathf.Clamp01(diamond * 6f) * (0.55f + 0.45f * Mathf.Clamp01(1f - dx * 1.6f));
        });

        // An open eye: almond outline, a faint white, a solid iris and a slit pupil cut out (the All-Seeing burn).
        public static Sprite Eye => eye != null ? eye : eye = MakeAlpha("fx_eye", 64, (x, y) =>
        {
            float lx = (x - 32f) / 30f, ly = (y - 32f) / 30f;
            float k = Mathf.Clamp01(1f - lx * lx);
            float lid = Mathf.Abs(ly) - 0.5f * k;                                       // < 0 inside the almond
            if (Mathf.Abs(lx) >= 1f) return 0f;
            float outline = Mathf.Clamp01(1f - Mathf.Abs(lid) * 30f);
            float white = lid < 0f ? 0.3f : 0f;
            float iris = Mathf.Clamp01((0.36f - Length(lx, ly)) * 30f);
            float pupil = Mathf.Clamp01((0.12f - Length(lx * 2.8f, ly * 0.9f)) * 30f);
            return Mathf.Max(outline, Mathf.Max(white, iris * (1f - pupil)));
        });

        private static Sprite petal;

        // A sakura petal (Crimson Clan).
        public static Sprite Petal => petal != null ? petal : petal = MakeAlpha("fx_petal", 64, (x, y) => Mathf.Clamp01(0.5f - ThemeArt.PetalDistance(new Vector2((x - 32f) / 36f, (y - 32f) / 36f)) * 36f));

        private static Sprite rainLine, smallCog;

        // A falling raindrop's streak, leaning a little, brightest at the bottom (Downpour).
        public static Sprite RainLine => rainLine != null ? rainLine : rainLine = MakeAlpha("fx_rain", 128, (x, y) =>
        {
            float up = y / 127f, line = Mathf.Abs(x - 64f - (up - 0.5f) * 14f), half = 1.7f + 0.8f * (1f - up);
            return Mathf.Clamp01(half + 0.5f - line) * Mathf.Clamp01(up * 14f) * Mathf.Pow(1f - up, 0.8f);
        });

        // A little cog (Clockwork).
        public static Sprite SmallCog => smallCog != null ? smallCog : smallCog = MakeAlpha("fx_cog", 64, (x, y) =>
        {
            var p = new Vector2(x - 32f, y - 32f);
            return Mathf.Clamp01(0.5f - Mathf.Max(ThemeArt.CogDistance(p, 23f, 9, 0f), 8f - p.magnitude));
        });

        private static Sprite sparkle, coin;

        // A four-pointed twinkle (frost, gold, galaxy, starburst).
        public static Sprite Sparkle => sparkle != null ? sparkle : sparkle = MakeAlpha("fx_sparkle", 64, (x, y) =>
        {
            float dx = Mathf.Abs(x - 32f) / 32f, dy = Mathf.Abs(y - 32f) / 32f;
            float star = 1f - Mathf.Clamp01(Mathf.Sqrt(dx) + Mathf.Sqrt(dy));          // pinched four-point shape
            float core = Mathf.Clamp01(1f - Length(x - 32f, y - 32f) / 9f);
            return Mathf.Clamp01(star * 2.2f + core);
        });

        private static Sprite horseshoe;

        // A horseshoe, open at the top, with nail holes (the Wild West set).
        public static Sprite Horseshoe => horseshoe != null ? horseshoe : horseshoe = MakeAlpha("fx_horseshoe", 64, (x, y) =>
        {
            float px = x - 32f, py = y - 31f, r = Length(px, py), a = Mathf.Atan2(px, py);   // 0 = straight up
            float shoe = Mathf.Max(Mathf.Abs(r - 21f) - 7.5f, (0.62f - Mathf.Abs(a)) * r);
            for (int i = 0; i < 6; i++)
            {
                float h = 1.25f + i * 0.76f;
                shoe = Mathf.Max(shoe, 2.4f - Length(px - Mathf.Sin(h) * 21f, py - Mathf.Cos(h) * 21f));
            }
            return Mathf.Clamp01(0.5f - shoe);
        });

        private static readonly Sprite[] notes = new Sprite[3];
        private static Sprite clef;

        // Music notes (the Encore set): 0 a quarter note, 1 an eighth note, 2 a beamed pair.
        public static Sprite Note(int kind)
        {
            int k = Mathf.Clamp(kind, 0, 2);
            return notes[k] != null ? notes[k] : notes[k] = MakeAlpha("fx_note_" + k, 96, (x, y) =>
                Mathf.Clamp01(0.5f - MusicArt.Note(new Vector2(x / 48f - 1f, y / 48f - 1f), k) * 48f));
        }

        public static bool IsNote(Sprite s) => s != null && (s == notes[0] || s == notes[1] || s == notes[2]);

        // A treble clef, 8 stave spaces tall with the G line 3 spaces up.
        public static Sprite TrebleClef => clef != null ? clef : clef = MakeAlpha("fx_clef", 160, (x, y) =>
            Mathf.Clamp01(0.5f - MusicArt.Clef(new Vector2((x - 80f) / 20f, y / 20f - 3f)) * 20f));

        private static Sprite football, goal;

        // A white football with dark patches (the Matchday sets): keep the tint white.
        public static Sprite Football
        {
            get
            {
                if (football != null) return football;
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "fx_football", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var p = new Vector2(x + 0.5f - 64f, y + 0.5f - 64f);
                        Color c = FootballArt.Ball(p / 62f, 0f, new Color(0.07f, 0.07f, 0.1f), 62f);
                        c.a = Mathf.Clamp01(62.5f - p.magnitude);
                        pixels[y * size + x] = c;
                    }
                tex.SetPixels32(pixels);
                tex.Apply();
                DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
                return football = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        // A goal with its net, as wide as the picture and a little over half as tall, standing on the bottom edge.
        public static Sprite Goal => goal != null ? goal : goal = MakeAlpha("fx_goal", 256, (x, y) =>
        {
            float frame = Mathf.Min(Mathf.Min(Segment(x, y, 8f, 4f, 8f, 142f), Segment(x, y, 248f, 4f, 248f, 142f)), Segment(x, y, 8f, 142f, 248f, 142f)) - 4.5f;
            float net = 0f;
            if (x > 8f && x < 248f && y < 142f)
            {
                float a = Mathf.Abs(Mathf.Repeat((x + y) / 18f, 1f) - 0.5f) * 18f, b = Mathf.Abs(Mathf.Repeat((x - y) / 18f, 1f) - 0.5f) * 18f;
                net = Mathf.Clamp01(1.3f - (9f - Mathf.Max(a, b)) * 0.7f) * 0.5f;
            }
            return Mathf.Max(Mathf.Clamp01(0.5f - frame), net);
        });

        private static Sprite rays;

        // A fan of soft light beams.
        public static Sprite Rays => rays != null ? rays : rays = MakeAlpha("fx_rays", 256, (x, y) =>
        {
            float px = x - 128f, py = y - 128f, r = Length(px, py) / 128f;
            float beam = Mathf.SmoothStep(0f, 1f, Mathf.Cos(Mathf.Atan2(px, py) * 12f) * 1.6f * r + 0.3f);
            return Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) * 1.4f * Mathf.Max(beam, 1f - r * 2.6f);
        });

        private static Sprite star;

        // A solid five-pointed star (favourite friends).
        public static Sprite Star => star != null ? star : star = MakeAlpha("fx_star", 64, (x, y) =>
        {
            float px = x - 32f, py = y - 30f;                                          // a little low so it looks centred
            float r = Length(px, py);
            float a = Mathf.Atan2(px, py);                                             // 0 = straight up
            float seg = Mathf.PI * 2f / 5f;
            float t = Mathf.Abs(Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f) / (seg * 0.5f); // 0 at a point, 1 between
            float edge = Mathf.Lerp(30f, 12.5f, Mathf.Pow(t, 0.8f));                  // outer radius at the points, inner between
            return Mathf.Clamp01(edge - r + 0.5f);
        });

        // A coin: a solid disc with a lighter rim (tint it gold).
        public static Sprite Coin => coin != null ? coin : coin = MakeAlpha("fx_coin", 64, (x, y) =>
        {
            float r = Length(x - 32f, y - 32f);
            float disc = Mathf.Clamp01(29.5f - r);
            float groove = Mathf.Abs(r - 22f) < 1.6f ? 0.55f : 1f;   // the inner ring reads as a coin edge
            return disc * groove;
        });

        // Soft round glow, used for embers and flames.
        public static Sprite Dot
        {
            get
            {
                if (dot != null) return dot;
                dot = MakeAlpha("fx_dot", 64, (x, y) =>
                {
                    float r = Mathf.Clamp01(Length(x - 32, y - 32) / 32f);
                    return (1f - r) * (1f - r);
                });
                return dot;
            }
        }


        private static float Length(float x, float y) => Mathf.Sqrt(x * x + y * y);

        private static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
            return Length(pax - bax * h, pay - bay * h);
        }

        private static Sprite Make(string name, int size, Func<float, float, float> distance)
        {
            return MakeAlpha(name, size, (x, y) => Mathf.Clamp01(0.5f - distance(x, y)));
        }

        private static Sprite bubble;

        // A white rounded rectangle that stretches cleanly (9-sliced): speech bubbles and light panels.
        public static Sprite Bubble
        {
            get
            {
                if (bubble != null) return bubble;
                const int size = 64;
                const float radius = 20f;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "fx_bubble", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float qx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius - 1f), 0f);
                        float qy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius - 1f), 0f);
                        float d = Length(qx, qy) - radius;
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255f));
                    }
                tex.SetPixels32(pixels);
                tex.Apply();
                DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
                bubble = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(radius + 2f, radius + 2f, radius + 2f, radius + 2f));
                return bubble;
            }
        }

        private static Sprite MakeAlpha(string name, int size, Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha(x + 0.5f, y + 0.5f) * 255f));
            tex.SetPixels32(pixels);
            tex.Apply();
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
