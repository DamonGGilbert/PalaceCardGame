using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // The pictures on the Grand Illusion, Clockwork, Downpour and Azure Veins card backs, banners and tables. Everything loops exactly.
    public static partial class CodeCosmetics
    {
        // Grand Illusion: velvet curtains either side of a spotlit stage, a rabbit popping out of a top hat, and trick cards floating round it.
        private static Color Magician(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            const float floorY = -0.78f;
            bool banner = cell < 60f;                       // a banner has a scene at each end, leaving the middle clear for the name
            float side = l.x;
            if (banner) l.x = Mathf.Abs(l.x) - 2.35f;

            // the stage and its spotlight
            Color col = Color.Lerp(a, a * 0.55f, Mathf.Clamp01(Mathf.Abs(l.y)));
            float beam = Mathf.Abs(l.x - (1.5f - l.y) * 0.05f * Mathf.Sin(w)) / Mathf.Max(0.05f, (1.7f - l.y) * 0.42f);
            col += Color.Lerp(b, c, 0.35f) * (Mathf.Clamp01(1f - beam) * 0.3f);
            col += Sparkles(l * 2.4f + new Vector2(0.4f, 0.2f), c, 0.3f, 0.09f, T) * 0.9f;
            if (l.y < floorY)
            {
                col = Color.Lerp(a * 0.9f, b * 0.45f, Mathf.Clamp01((floorY - l.y) * 1.6f));
                float plank = Mathf.Abs(Frac(l.x / (1.6f - (l.y - floorY) * 1.2f) * 5f) - 0.5f);
                col = Color.Lerp(col, a * 0.6f, Cover((plank - 0.02f) * cell * 0.3f) * 0.6f);
                col += Color.Lerp(b, c, 0.5f) * (Mathf.Clamp01(1f - new Vector2(l.x / 0.75f, (l.y + 0.98f) / 0.2f).magnitude) * 0.45f);
            }

            // trick cards floating round in a ring, behind the hat and then in front of it
            Color hatLayer = Color.clear;
            const float hatSize = 0.62f;
            Vector2 h = (l - new Vector2(0f, -0.28f)) / hatSize;
            float up = Smooth(0.08f, 0.24f, T) * (1f - Smooth(0.72f, 0.9f, T));
            if (loopT < 0f) up = 1f; // still pictures show the rabbit
            up += 0.06f * Mathf.Sin(w * 3f) * up;
            if (Mathf.Abs(h.x) < 1.05f && Mathf.Abs(h.y) < 1.15f) hatLayer = ThemeArt.RabbitInHat(h, 1f / (cell * hatSize), up);
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) col = ThemeArt.Over(col, hatLayer);
                for (int k = 0; k < 6; k++)
                {
                    float ang = (T + k) / 6f * Mathf.PI * 2f, near = -Mathf.Sin(ang); // one sixth of the way round is one loop
                    if ((near > 0f) != (pass == 1)) continue;
                    float size = 0.15f + 0.05f * near;
                    var at = new Vector2(Mathf.Cos(ang) * 0.68f, 0.28f + Mathf.Sin(ang) * 0.2f + 0.05f * Mathf.Sin(w));
                    Vector2 g = EmojiArt.Rotate(l - at, Mathf.Cos(ang) * -24f) / size;
                    if (Mathf.Abs(g.x) > 1f || Mathf.Abs(g.y) > 1.1f) continue;
                    Color card = ThemeArt.TrickCard(g, 1f / (cell * size));
                    card *= new Color(0.72f + 0.28f * (near + 1f) * 0.5f, 0.72f + 0.28f * (near + 1f) * 0.5f, 0.72f + 0.28f * (near + 1f) * 0.5f, 1f);
                    col = ThemeArt.Over(col, card);
                }
            }

            // the curtains, swaying a little, with a gold hem
            float inner = (banner ? 3.75f : cell > 200f ? 2.3f : 0.8f) + 0.05f * Mathf.Sin(l.y * 2.4f) + 0.012f * Mathf.Sin(w + l.y * 3f) - 0.16f * Mathf.Clamp01(l.y - 0.35f);
            float x = Mathf.Abs(side) - inner;
            if (x > -0.03f)
            {
                float fold = 0.5f + 0.5f * Mathf.Sin((Mathf.Abs(side) + 0.02f * Mathf.Sin(w + l.y * 2f)) * 26f + l.y * 0.8f);
                Color velvet = Color.Lerp(b * 0.35f, b * 1.12f, fold * fold);
                col = Color.Lerp(col, velvet, Cover(-x * cell));
                col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.25f * fold), Cover((Mathf.Abs(x - 0.015f) - 0.014f) * cell));
            }
            float swag = l.y - (1.12f + 0.09f * Mathf.Abs(Mathf.Sin(side * 3.2f)));                       // the pelmet along the top
            if (swag > -0.05f)
            {
                Color velvet = Color.Lerp(b * 0.5f, b * 1.2f, 0.5f + 0.5f * Mathf.Sin(side * 21f));
                col = Color.Lerp(col, velvet, Cover(-swag * cell));
                col = Color.Lerp(col, c, Cover((Mathf.Abs(swag) - 0.014f) * cell));
            }
            return col;
        }

        // The Clockwork gear train: each cog sits against its parent, so the teeth really mesh as they turn.
        private struct Gear { public Vector2 At; public float R, Phase, Way; public int Teeth; public int Metal; }
        private static readonly Gear[] Train = BuildTrain();

        private static Gear[] BuildTrain()
        {
            const float perTooth = 0.04f; // radius for each tooth
            var gears = new List<Gear> { new Gear { At = new Vector2(0f, 0f), R = 16 * perTooth, Teeth = 16, Way = 1f, Metal = 0 } };
            foreach (var (parent, degrees, teeth, metal) in new[]
            {
                (0, 62f, 10, 1), (0, 205f, 12, 2), (0, -38f, 9, 1), (1, 120f, 12, 2), (2, -62f, 14, 0), (0, 140f, 8, 1), (3, 20f, 14, 2), (7, 75f, 10, 0), (8, -15f, 16, 1),
                (2, 165f, 14, 1), (10, 70f, 9, 0), (10, 185f, 12, 2), (12, 150f, 10, 0), (9, -30f, 10, 2), (7, -80f, 12, 0), (14, 40f, 12, 1)
            })
            {
                Gear p = gears[parent];
                float turns = degrees / 360f, r = teeth * perTooth;
                float a = turns * p.Teeth + p.Phase; // where the parent's teeth are at the touching point; the child's gaps go there
                gears.Add(new Gear
                {
                    At = p.At + new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * (p.R + r),
                    R = r, Teeth = teeth, Way = -p.Way, Metal = metal, Phase = Mathf.Repeat(0.5f - a - (turns + 0.5f) * teeth + 0.5f, 1f)
                });
            }
            return gears.ToArray();
        }

        // Clockwork: brass, copper and steel cogs turning together over riveted iron plates.
        private static Color Cogs(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now;
            Color col = Color.Lerp(a * 0.8f, a * 1.3f, Fbm(l * 5f));
            col += b * (0.10f * Mathf.Exp(-l.sqrMagnitude * 0.6f));
            const float plate = 0.8f;
            Vector2 q = new Vector2(Frac(l.x / plate + 0.5f) - 0.5f, Frac(l.y / plate + 0.5f) - 0.5f) * plate;
            float seam = plate * 0.5f - Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y));
            col = Color.Lerp(col, a * 0.35f, Cover((seam - 0.008f) * cell));
            float rivet = new Vector2(Mathf.Abs(q.x) - plate * 0.42f, Mathf.Abs(q.y) - plate * 0.42f).magnitude - 0.026f;
            col = Color.Lerp(col, Color.Lerp(a * 2.4f, c, 0.25f), Cover(rivet * cell));

            for (int pass = 0; pass < 2; pass++) // all the shadows first, then the cogs
                for (int i = 0; i < Train.Length; i++)
                {
                    Gear g = Train[i];
                    Vector2 p = l - g.At;
                    if (pass == 0) p -= new Vector2(0.035f, -0.045f);
                    float reach = g.R * 1.12f + 0.04f;
                    if (p.sqrMagnitude > reach * reach) continue;
                    float phase = g.Phase - g.Way * T * 2f; // two teeth go by in each loop
                    if (pass == 0)
                    {
                        col = Color.Lerp(col, a * 0.25f, Mathf.Clamp01(0.5f - ThemeArt.CogDistance(p, g.R, g.Teeth, phase) * 22f) * 0.7f);
                        continue;
                    }
                    Color metal = g.Metal == 0 ? c : g.Metal == 1 ? b : ThemeArt.C(0x9AA4B2);
                    col = ThemeArt.Over(col, ThemeArt.Cog(p, 1f / cell, g.R, g.Teeth, phase, metal));
                }
            float glint = Mathf.Repeat(T * 1f, 1f) * 9f - 4.5f, slope = l.x + l.y * 0.6f - glint;               // a slow gleam across the brass
            col += c * (Mathf.Exp(-slope * slope * 9f) * 0.16f);
            return col;
        }

        // Downpour: heavy slanting rain in the dark, a yellow umbrella with the drops bouncing off it, puddles ringing below, and a glow of lightning.
        private static Color Rain(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            float T = Now, w = T * Mathf.PI * 2f;
            const float ground = -0.72f;
            float ux = cell < 60f ? Mathf.Abs(l.x) - 2.35f : l.x; // a banner has an umbrella at each end, clear of the name
            float bolt = loopT < 0f ? 0.3f : Mathf.Exp(-Mathf.Pow((T - 0.3f) / 0.09f, 2f)); // one soft glow a loop, never a strobe
            float cloud = Fbm(l * 1.5f + LoopCircle(0.12f) + new Vector2(4f, 9f));
            float up = Mathf.Clamp01((l.y - ground) / 1.9f);
            Color col = Color.Lerp(Color.Lerp(a, b, 0.42f), a * 0.8f, up);
            col = Color.Lerp(col, Color.Lerp(a * 1.6f, b, 0.25f), Smooth(0.45f, 0.75f, cloud) * Smooth(0.35f, 0.9f, up));
            col += c * (bolt * 0.4f * Smooth(0.35f, 0.8f, cloud) * Smooth(0.2f, 0.8f, up));

            if (l.y < ground)
            {
                // wet ground: a blurred reflection, and rings where the drops land
                float deep = ground - l.y;
                col = Color.Lerp(Color.Lerp(a, b, 0.5f), a * 0.7f, Mathf.Clamp01(deep * 1.4f));
                col += ThemeArt.C(0xFFC83A) * (Mathf.Exp(-ux * ux * 9f) * Mathf.Exp(-deep * 4f) * 0.22f);
                for (int k = 0; k < 2; k++)
                {
                    Vector2 g = new Vector2(l.x * 2.6f + k * 0.5f, l.y * 6.5f + k * 0.37f);
                    int ix = Mathf.FloorToInt(g.x), iy = Mathf.FloorToInt(g.y);
                    Vector2 d = new Vector2(Frac(g.x) - 0.5f, Frac(g.y) - 0.5f);
                    float age = Frac(T * 2f + Hash(ix + 11 * k, iy + 5)), ring = Mathf.Abs(d.magnitude - age * 0.46f);
                    col = Color.Lerp(col, c, Cover(ring * cell / 3.4f - 0.55f) * (1f - age) * 0.85f);
                }
            }

            // the umbrella
            const float size = 0.7f;
            Vector2 um = new Vector2(ux, l.y) - new Vector2(0f, -0.06f + 0.015f * Mathf.Sin(w));
            um = EmojiArt.Rotate(um, 9f + 2.5f * Mathf.Sin(w)) / size;
            bool sheltered = Mathf.Abs(ux + (l.y - 0.1f) * 0.16f) < size * 0.86f && l.y < 0.2f && l.y > ground - 0.05f;
            // rain in three depths; each streak falls a whole number of rows a loop
            for (int k = 0; k < 3; k++)
            {
                float across = k == 0 ? 15f : k == 1 ? 9f : 5f, tall = k == 0 ? 2.6f : k == 1 ? 1.7f : 1.1f;
                float x = (l.x + l.y * -0.16f) * across + k * 0.31f;
                int column = Mathf.FloorToInt(x);
                float y = l.y * tall + Hash(column, k + 3) + T * (k == 0 ? 2f : k == 1 ? 3f : 3f);
                int row = Mathf.FloorToInt(y);
                if (sheltered && k > 0) continue;
                float f = Frac(y), long_ = 0.42f + 0.25f * Hash(column + 7, k);
                if (f > long_) continue;
                float thick = Mathf.Abs(Frac(x) - 0.5f) / across * cell - (0.35f + 0.38f * k);
                float strong = (1f - f / long_) * (0.3f + 0.24f * k) * (Hash(column * 3 + k, 2) < 0.8f ? 1f : 0f);
                col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.3f), Cover(thick) * strong);
            }
            if (Mathf.Abs(um.x) < 1.05f && Mathf.Abs(um.y) < 1.05f)
            {
                col = ThemeArt.Over(col, ThemeArt.Umbrella(um, 1f / (cell * size), ThemeArt.C(0xFFC22E)));
                // drops bursting off the top
                float rim = new Vector2(um.x / 0.94f, (um.y - 0.02f) / 0.7f).magnitude;
                if (um.y > 0.1f && rim > 0.98f && rim < 1.16f)
                {
                    float seg = Mathf.Atan2(um.y, um.x) * 9f;
                    int n = Mathf.FloorToInt(seg);
                    float age = Frac(T * 3f + Hash(n, 21)), d = new Vector2((Frac(seg) - 0.5f) * 0.11f, rim - 1f - age * 0.13f).magnitude - 0.016f;
                    col = Color.Lerp(col, Color.white, Cover(d * cell * size) * (1f - age));
                }
            }
            return col;
        }

        // Azure Veins: glowing blue veins forking out of a bright core, a pulse of light running down them with every heartbeat.
        private static Color Veins(ArtStyle s, Vector2 l, float cell)
        {
            Color a = s.a, b = s.b, c = s.c;
            if (cell < 60f) l.x = Mathf.Abs(l.x) - 2.5f; // on a banner, a heart at each end of the name
            float T = Now, r = l.magnitude;
            float beat = loopT < 0f ? 0.6f : Mathf.Exp(-Mathf.Pow((T - 0.12f) / 0.06f, 2f)) + 0.65f * Mathf.Exp(-Mathf.Pow((T - 0.3f) / 0.07f, 2f)); // lub-dub
            float skin = Fbm(l * 2.6f + new Vector2(8f, 3f));
            Color col = Color.Lerp(a * 0.7f, Color.Lerp(a, b, 0.16f), skin);

            // fine veins deep under the big ones
            float fine = Mathf.Abs(Fbm(l * 3.1f + new Vector2(21f, 40f)) - 0.5f);
            col += b * (Mathf.Exp(-fine * 46f) * 0.22f);

            float d = ThemeArt.VeinDistance(l, out float half);
            float wave = 0f; // the light travelling outwards, two pulses in the picture at a time
            float along = Frac(r * 0.7f - T);
            wave = Mathf.Exp(-Mathf.Pow((along - 0.5f) / 0.13f, 2f));
            if (loopT < 0f) wave = 0.35f;
            float inside = Cover(d * cell), far = Mathf.Clamp01(1.25f - r * 0.22f);
            col += b * (Mathf.Exp(-Mathf.Max(0f, d) * 15f) * (0.4f + 0.55f * wave) * far);
            Color blood = Color.Lerp(b, c, Mathf.Clamp01(-d / half * 0.7f + 0.15f + 0.8f * wave));
            col = Color.Lerp(col, blood, inside * far);

            // the core
            float core = r - (0.115f + 0.02f * beat);
            col += b * (Mathf.Exp(-Mathf.Max(0f, core) * 5.5f) * (0.35f + 0.4f * beat));
            col = Color.Lerp(col, Color.Lerp(c, Color.white, 0.4f + 0.6f * Mathf.Clamp01(-core * 14f)), Cover(core * cell));
            // sparks of light drifting off it
            col += Sparkles(l * 1.9f + new Vector2(0.3f, 0.6f), c, 0.22f, 0.07f, T) * 0.8f;
            return col;
        }
    }
}
