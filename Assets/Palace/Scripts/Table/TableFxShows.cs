using System;
using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // The burns that are a little show of their own: a raccoon shooting the cards, goo melting them, a shark eating them...
    public partial class TableFx
    {
        // Everything one show needs. Its cards and props live under Root, so clearing the table ends it cleanly.
        private sealed class Show
        {
            public RectTransform Root;
            public List<RectTransform> Cards;
            public readonly List<CanvasGroup> Fades = new List<CanvasGroup>();
            public readonly List<Vector2> Homes = new List<Vector2>();
            public IReadOnlyList<Card> Faces;
            public Vector2 C;                 // the middle of the row of cards
            public float W, H, Half, Scale;   // one card's size, and half the row's width
            public Look Look;
            public FxStyle Style;
            public int N => Cards.Count;
            public Color Edge => new Color(Look.Edge.r, Look.Edge.g, Look.Edge.b, 1f);

            public Image Prop(Sprite sprite, Color color, Vector2 size, Vector2 at)
            {
                var img = UIBuild.Image("Prop", Root, sprite, color, size, at);
                img.raycastTarget = false;
                return img;
            }
        }

        private static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);
        private static float Part(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from)); // 0 to 1 over a part of the whole

        private IEnumerator RunShow(FxStyle style, Look look, List<RectTransform> holders, IReadOnlyList<Card> faces, float w, float h, float scale)
        {
            var s = new Show
            {
                Root = UIBuild.Rect("BurnShow", Layer, Vector2.zero, Vector2.zero), Cards = holders, Faces = faces, W = w, H = h, Scale = scale, Look = look, Style = style
            };
            for (int i = 0; i < holders.Count; i++)
            {
                if (holders[i] == null) yield break;
                Vector2 middle = holders[i].anchoredPosition - new Vector2(0f, h * 0.5f);
                holders[i].SetParent(s.Root, false);
                holders[i].pivot = new Vector2(0.5f, 0.5f);
                holders[i].anchoredPosition = middle;
                s.Homes.Add(middle);
                s.Fades.Add(holders[i].gameObject.AddComponent<CanvasGroup>());
            }
            s.C = (s.Homes[0] + s.Homes[s.N - 1]) * 0.5f;
            s.Half = s.Homes[s.N - 1].x - s.C.x + w * 0.5f;
            bool cropped = style == FxStyle.Neon || style == FxStyle.Overload || style == FxStyle.Inferno || style == FxStyle.Eyes || style == FxStyle.Classic || style == FxStyle.Shredder || style == FxStyle.VeinSurge || style == FxStyle.KrakenGrip;
            if (!cropped) foreach (var card in s.Cards) card.GetComponent<RectMask2D>().enabled = false; // a mask can't follow a turning card

            switch (style)
            {
                case FxStyle.Quickdraw: yield return ShootShow(s); break;
                case FxStyle.Biohazard: yield return MeltShow(s); break;
                case FxStyle.Frostbite: yield return FreezeShow(s); break;
                case FxStyle.Snow: yield return SnowballShow(s); break;
                case FxStyle.Shredder: yield return ShredShow(s); break;
                case FxStyle.Bonk: yield return BonkShow(s); break;
                case FxStyle.Frog: yield return FrogShow(s); break;
                case FxStyle.Abduction: yield return BeamShow(s); break;
                case FxStyle.NightDrive: yield return DriveShow(s); break;
                case FxStyle.Glitch: yield return GlitchShow(s); break;
                case FxStyle.Katana: yield return KatanaShow(s); break;
                case FxStyle.VanishingAct: yield return HatShow(s); break;
                case FxStyle.CogCrusher: yield return CogShow(s); break;
                case FxStyle.Downpour: yield return RainShow(s); break;
                case FxStyle.VeinSurge: yield return VeinShow(s); break;
                case FxStyle.KrakenGrip: yield return KrakenShow(s); break;
                case FxStyle.PaperCranes: yield return CraneShow(s); break;
                case FxStyle.AllAboard: yield return TrainShow(s); break;
                case FxStyle.Gobstopper: yield return CandyShow(s); break;
                case FxStyle.SealedTomb: yield return TombShow(s); break;
                case FxStyle.DragonBite: yield return DragonBiteShow(s); break;
                case FxStyle.Spaghettified: yield return HoleShow(s); break;
                case FxStyle.Galaxy: yield return VortexShow(s); break;
                case FxStyle.Gale: yield return TornadoShow(s); break;
                case FxStyle.Shadow: yield return GrabShow(s); break;
                case FxStyle.Lightning: case FxStyle.Thunderstrike: yield return StormShow(s); break;
                case FxStyle.GoldRush: yield return TreasureShow(s); break;
                case FxStyle.Confetti: yield return BalloonShow(s); break;
                case FxStyle.Neon: case FxStyle.Overload: yield return LaserShow(s); break;
                case FxStyle.Water: yield return SharkShow(s); break;
                case FxStyle.TidalWave: yield return WaveShow(s); break;
                case FxStyle.Inferno: yield return DragonShow(s); break;
                case FxStyle.Rift: case FxStyle.CarbonStrike: yield return SliceShow(s); break;
                case FxStyle.Kaboom: yield return BombShow(s); break;
                case FxStyle.Bats: yield return BatShow(s); break;
                case FxStyle.ShadowVeil: yield return PoofShow(s); break;
                case FxStyle.Stampede: yield return LassoShow(s); break;
                case FxStyle.Eyes: yield return StareShow(s); break;
                case FxStyle.Illusion: yield return GlassShow(s); break;
                case FxStyle.Sanctuary: yield return LeafShow(s); break;
                default: yield return MatchShow(s); break;
            }
            if (s.Root != null) Destroy(s.Root.gameObject);
        }

        // Runs step(0 to 1) for this long; stops at once if the table is cleared.
        private IEnumerator Act(Show s, float seconds, Action<float> step)
        {
            float length = Mathf.Max(seconds * 0.55f, Tween.Scaled(seconds)), time = 0f;
            while (time < length && s.Root != null)
            {
                time += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(time / length));
                yield return null;
            }
        }

        // helpers

        private sealed class Piece
        {
            public RectTransform Rt;
            public CanvasGroup Fade;
            public Vector2 Velocity;
            public float Spin, Life, Max;
        }

        private readonly List<Piece> pieces = new List<Piece>();

        // Breaks a card into real pieces that fly apart.
        private void Break(Show s, int i, int cols, int rows, float push, float turn = 260f, float life = 0.75f)
        {
            if (s.Cards[i] == null) return;
            Vector2 centre = s.Cards[i].anchoredPosition, size = new Vector2(s.W / cols, s.H / rows);
            for (int cx = 0; cx < cols; cx++)
                for (int cy = 0; cy < rows; cy++)
                {
                    var off = new Vector2((cx - (cols - 1) * 0.5f) * size.x, (cy - (rows - 1) * 0.5f) * size.y);
                    var img = UIBuild.Image("Piece", Layer, null, Color.white, size, centre + off);
                    img.raycastTarget = false;
                    img.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                    CardView card = table != null ? CardFactory.Spawn(table.CardPrefab, table.CardTheme, img.transform) : CardFactory.Spawn(null, ownCards, img.transform);
                    card.SetInteractable(false);
                    card.ShowCard(s.Faces[i], true);
                    var rt = (RectTransform)card.transform;
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = -off;
                    rt.localScale = Vector3.one * s.Scale;
                    Vector2 way = off.sqrMagnitude < 1f ? Random.insideUnitCircle : off.normalized;
                    pieces.Add(new Piece
                    {
                        Rt = img.rectTransform, Fade = img.gameObject.AddComponent<CanvasGroup>(), Velocity = way * push + new Vector2(Random.Range(-40f, 40f), Random.Range(20f, 110f)),
                        Spin = turn * Random.Range(0.5f, 1.2f) * (Random.value < 0.5f ? -1f : 1f), Life = life, Max = life
                    });
                }
            s.Cards[i].gameObject.SetActive(false);
        }

        private void TickPieces(float dt)
        {
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                Piece p = pieces[i];
                p.Life -= dt;
                if (p.Rt == null || p.Life <= 0f)
                {
                    if (p.Rt != null) Destroy(p.Rt.gameObject);
                    pieces.RemoveAt(i);
                    continue;
                }
                p.Velocity.y -= 720f * dt;
                p.Rt.anchoredPosition += p.Velocity * dt;
                p.Rt.localEulerAngles += new Vector3(0f, 0f, p.Spin * dt);
                p.Fade.alpha = Mathf.Clamp01(p.Life / p.Max * 2f);
            }
        }

        // A spray of one shape in every direction.
        private void Spray(Vector2 at, Sprite sprite, Color color, int count, float speed, float size, float life = 0.6f, float gravity = -300f, float aspect = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value) / count * Mathf.PI * 2f;
                Emit(at, sprite, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.45f, 1f), life * Random.Range(0.7f, 1.2f), size * Random.Range(0.6f, 1.2f),
                    color, Clear(color), gravity, Random.Range(-300f, 300f), 0f, aspect);
            }
        }

        private void Flash(Vector2 at, Color color, float size) => Emit(at, FxSprites.Dot, Vector2.zero, 0.22f, size, color, Clear(color), 0f, 0f, 0f);

        // Shows only the part of card i right of `left` and above `bottom` (both 0 to 1), with the card itself staying put.
        private static void Crop(Show s, int i, float left, float bottom)
        {
            var rt = s.Cards[i];
            if (rt == null) return;
            rt.sizeDelta = new Vector2(s.W * (1f - left), s.H * (1f - bottom));
            rt.anchoredPosition = s.Homes[i] + new Vector2(s.W * left * 0.5f, s.H * bottom * 0.5f);
            ((RectTransform)rt.GetChild(0)).anchoredPosition = new Vector2(-s.W * left * 0.5f, 0f);
        }

        // The angle of a direction, in degrees.
        private static float Angle(Vector2 way) => Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;

        // the shows

        // Quickdraw: a bandit raccoon pops up, takes aim and blasts the cards one by one.
        private IEnumerator ShootShow(Show s)
        {
            float u = s.H;
            Vector2 stand = s.C + new Vector2(-s.Half - u * 0.80f, -u * 0.12f);
            var body = s.Prop(BurnArt.Shooter, Color.white, Vector2.one * (u * 1.5f), stand);
            var gun = s.Prop(BurnArt.Blaster, Color.white, Vector2.one * (u * 0.95f), stand);
            gun.rectTransform.pivot = new Vector2(0.32f, 0.44f);
            var cross = s.Prop(BurnArt.Cross, Color.white, Vector2.one * (u * 0.62f), s.C + new Vector2(s.Half, u * 0.9f));
            Vector2 hand = new Vector2(u * 0.20f, -u * 0.36f), crossAt = cross.rectTransform.anchoredPosition;

            void Pose(float up, float kick, Vector2 target)
            {
                Vector2 at = stand + new Vector2(-kick * u * 0.06f, (up - 1f) * u * 1.5f);
                body.rectTransform.anchoredPosition = at;
                body.rectTransform.localEulerAngles = new Vector3(0f, 0f, kick * 7f);
                gun.rectTransform.anchoredPosition = at + hand + new Vector2(-kick * u * 0.14f, 0f);
                gun.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Clamp(Angle(target - at - hand), -40f, 60f) + kick * 24f);
            }

            yield return Act(s, 0.34f, t =>
            {
                body.color = gun.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f));
                cross.color = new Color(1f, 1f, 1f, t);
                Pose(UIMotion.BackOut(t), 0f, crossAt);
            });
            for (int i = 0; i < s.N; i++)
            {
                if (s.Root == null) yield break;
                Vector2 from = crossAt, to = s.Homes[i];
                bool first = i == 0;
                yield return Act(s, s.N > 4 ? 0.15f : 0.21f, t =>
                {
                    crossAt = Vector2.Lerp(from, to, Tween.EaseInOut(Mathf.Clamp01(t * 1.25f)));
                    cross.rectTransform.anchoredPosition = crossAt;
                    cross.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 0.9f, t);
                    Pose(1f, first ? 0f : Mathf.Clamp01(1f - t * 2.4f), crossAt);
                });
                if (s.Root == null) yield break;
                float turn = gun.rectTransform.localEulerAngles.z * Mathf.Deg2Rad;
                Vector2 muzzle = gun.rectTransform.anchoredPosition + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (u * 0.64f);
                AudioManager.Play(Sfx.Pew, 0.8f);
                Flash(muzzle, new Color(1f, 0.85f, 0.35f), u * 0.9f);
                for (int k = 1; k <= 7; k++) // the shot: a trail of stars
                    Emit(Vector2.Lerp(muzzle, to, k / 7f), FxSprites.Star, (to - muzzle).normalized * 120f, 0.12f + 0.03f * k, u * (0.10f + 0.02f * k),
                        new Color(1f, 0.86f, 0.3f), new Color(1f, 0.45f, 0.15f, 0f), 0f, 500f, 0f);
                Flash(to, Color.white, u * 1.5f);
                Spray(to, FxSprites.Star, new Color(1f, 0.82f, 0.25f), 8, u * 2.6f, u * 0.2f);
                Break(s, i, 2, 2, u * 1.9f, 420f);
            }
            if (s.Root == null) yield break;
            // A puff of smoke from the barrel, and off they go.
            yield return Act(s, 0.5f, t =>
            {
                cross.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(t * 4f));
                Vector2 grip = gun.rectTransform.anchoredPosition;
                Pose(1f - Part(t, 0.55f, 1f) * 0.9f, Mathf.Clamp01(1f - t * 5f), grip + new Vector2(u * 0.5f, u * Mathf.Min(1f, t * 4f)));
                if (t < 0.5f && Random.value < 0.5f) Emit(grip + new Vector2(u * 0.3f, u * 0.5f), FxSprites.Puff, new Vector2(Random.Range(-15f, 15f), 90f), 0.5f, u * 0.2f, new Color(1f, 1f, 1f, 0.6f), new Color(1f, 1f, 1f, 0f), 20f, 40f, 0f);
                body.color = gun.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.75f, 1f));
            });
        }

        // Biohazard: a flask tips green goo over the cards, which sag and melt into a bubbling puddle.
        private IEnumerator MeltShow(Show s)
        {
            float u = s.H;
            Color goo = new Color(0.72f, 0.92f, 0.10f);
            Vector2 floor = s.C + new Vector2(0f, -u * 0.5f);
            var puddle = s.Prop(UIKit.CircleSprite, new Color(goo.r * 0.75f, goo.g * 0.75f, goo.b * 0.75f), new Vector2(s.Half * 2.5f, u * 0.42f), floor);
            var shine = s.Prop(UIKit.CircleSprite, Color.Lerp(goo, Color.white, 0.25f), new Vector2(s.Half * 2.2f, u * 0.28f), floor + new Vector2(0f, u * 0.03f));
            puddle.transform.SetAsFirstSibling();
            shine.transform.SetSiblingIndex(1);
            var coats = new List<Image>();
            for (int i = 0; i < s.N; i++)
            {
                var coat = UIBuild.Image("Goo", s.Cards[i], BurnArt.Goo, goo, new Vector2(s.W * 1.14f, u * 1.35f), Vector2.zero);
                coat.raycastTarget = false;
                coat.rectTransform.pivot = new Vector2(0.5f, 1f);
                coat.rectTransform.anchoredPosition = new Vector2(0f, u * 0.54f);
                coat.rectTransform.localScale = new Vector3(1f, 0f, 1f);
                coats.Add(coat);
            }
            var stream = s.Prop(null, goo, new Vector2(u * 0.12f, u), s.C);
            stream.rectTransform.pivot = new Vector2(0.5f, 1f);
            var flask = s.Prop(BurnArt.Flask, Color.white, Vector2.one * (u * 1.05f), s.C);
            Color glass = new Color(1f, 1f, 0.75f);
            AudioManager.Play(Sfx.Glug, 0.8f);
            float nextBubble = 0f;
            yield return Act(s, 1.7f, t =>
            {
                // The flask crosses from left to right, pouring.
                float pour = Part(t, 0.08f, 0.52f), x = Mathf.Lerp(-s.Half - u * 0.1f, s.Half - s.W * 0.2f, pour);
                float away = Part(t, 0.52f, 0.66f), tilt = Mathf.Clamp01(t / 0.1f) * (1f - away);
                flask.rectTransform.anchoredPosition = s.C + new Vector2(x - u * 0.42f, u * (1.02f + 0.5f * away) + Mathf.Sin(t * 40f) * u * 0.015f);
                flask.rectTransform.localEulerAngles = new Vector3(0f, 0f, -118f * tilt);
                flask.color = new Color(glass.r, glass.g, glass.b, Mathf.Clamp01(t / 0.06f) * (1f - away));
                bool pouring = pour > 0f && pour < 1f;
                stream.gameObject.SetActive(pouring);
                stream.rectTransform.anchoredPosition = s.C + new Vector2(x + u * 0.02f, u * 0.82f);
                stream.rectTransform.localScale = new Vector3(0.8f + 0.3f * Mathf.Sin(t * 70f), 0.62f, 1f);

                float pool = Part(t, 0.25f, 0.8f) * (1f - Part(t, 0.86f, 1f));
                puddle.rectTransform.localScale = shine.rectTransform.localScale = new Vector3(pool, pool * (1f + 0.06f * Mathf.Sin(t * 50f)), 1f);
                for (int i = 0; i < s.N; i++)
                {
                    float hit = 0.10f + 0.40f * (s.N > 1 ? i / (s.N - 1f) : 0.4f);
                    coats[i].rectTransform.localScale = new Vector3(1f, Tween.EaseInOut(Part(t, hit, hit + 0.16f)), 1f);
                    float melt = Part(t, hit + 0.12f, hit + 0.40f);
                    melt *= melt;
                    float wobble = 1f + 0.05f * Mathf.Sin(t * 60f + i) * Mathf.Clamp01(melt * 4f) * (1f - melt);
                    s.Cards[i].localScale = new Vector3((1f + 0.45f * melt) * wobble, Mathf.Max(0.01f, 1f - melt), 1f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, (i % 2 == 0 ? 7f : -7f) * melt);
                    s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * 0.5f * melt);
                    s.Fades[i].alpha = 1f - Part(melt, 0.85f, 1f);
                    if (pouring && Mathf.Abs(x - (s.Homes[i].x - s.C.x)) < s.W * 0.5f && Random.value < 0.5f)
                        Emit(s.C + new Vector2(x, u * 0.45f), FxSprites.Dot, new Vector2(Random.Range(-140f, 140f), Random.Range(60f, 200f)), 0.45f, u * 0.16f, goo, Clear(goo), -700f, 0f, 0f);
                }
                if (pool <= 0.2f || t <= nextBubble) return;
                nextBubble = t + 0.03f;
                Vector2 at = floor + new Vector2(Random.Range(-s.Half, s.Half) * pool, Random.Range(-0.05f, 0.1f) * u);
                Emit(at, FxSprites.Ring, new Vector2(0f, Random.Range(50f, 150f)), Random.Range(0.4f, 0.7f), u * Random.Range(0.1f, 0.24f), Color.Lerp(goo, Color.white, 0.4f), Clear(goo), 30f, 0f, 60f);
                Emit(at, FxSprites.Puff, new Vector2(Random.Range(-30f, 30f), 110f), 0.9f, u * 0.5f, new Color(goo.r, goo.g, goo.b, 0.4f), Clear(goo), 20f, 30f, 60f);
            });
        }

        // Frostbite: ice closes over each card, then the whole row cracks and shatters.
        private IEnumerator FreezeShow(Show s)
        {
            float u = s.H;
            Color cold = new Color(0.75f, 0.93f, 1f);
            var blocks = new List<Image>();
            for (int i = 0; i < s.N; i++)
            {
                var b = UIBuild.Image("Ice", s.Cards[i], BurnArt.Ice, new Color(1f, 1f, 1f, 0f), new Vector2(s.W * 1.16f, u * 1.12f), Vector2.zero);
                b.raycastTarget = false;
                blocks.Add(b);
            }
            AudioManager.Play(Sfx.Crack, 0.45f);
            yield return Act(s, 0.85f, t =>
            {
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, 0.45f * i / s.N, 0.45f * i / s.N + 0.3f);
                    blocks[i].color = new Color(1f, 1f, 1f, k);
                    blocks[i].rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, UIMotion.BackOut(k));
                    s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (Part(t, 0.78f, 1f) * 5f); // straining
                    if (k > 0f && k < 1f) Emit(s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, Random.Range(-0.5f, 0.5f) * u), FxSprites.Snowflake, new Vector2(Random.Range(-30f, 30f), Random.Range(-20f, 60f)),
                        0.7f, u * 0.14f, Color.white, Clear(cold), -40f, 90f, 40f);
                }
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Crack, 1f);
            Flash(s.C, new Color(0.9f, 0.98f, 1f, 0.9f), s.Half * 3f);
            Ripple(s.C, new Color(0.85f, 0.97f, 1f, 0.9f));
            for (int i = 0; i < s.N; i++)
            {
                Break(s, i, 1, 2, u * 1.1f);
                Spray(s.Homes[i], FxSprites.Shard, cold, 13, u * 2.6f, u * 0.28f, 0.75f, -650f);
            }
            yield return Act(s, 0.55f, _ => { });
        }

        // Snowstorm: a snowball rolls in through the blizzard, scoops up every card and bursts.
        private IEnumerator SnowballShow(Show s)
        {
            float u = s.H, from = -s.Half - u * 1.1f, to = s.Half + u * 0.55f;
            Color cold = new Color(0.75f, 0.93f, 1f);
            var ball = s.Prop(BurnArt.Snowball, Color.white, Vector2.one * u, s.C + new Vector2(from, 0f));
            ball.transform.SetAsFirstSibling();
            var caught = new float[s.N]; // how far the ball had turned when it reached each card
            for (int i = 0; i < s.N; i++) caught[i] = -1f;
            float turned = 0f, lastX = from, nextFlake = 0f;
            AudioManager.Play(Sfx.Whoosh, 0.7f);
            yield return Act(s, 1.35f, t =>
            {
                float x = Mathf.Lerp(from, to, t * t * 0.45f + t * 0.55f), size = u * Mathf.Lerp(0.6f, 1.75f, t), r = size * 0.5f;
                turned += (x - lastX) / Mathf.Max(1f, r) * Mathf.Rad2Deg;
                lastX = x;
                Vector2 at = s.C + new Vector2(x, r - u * 0.62f + Mathf.Abs(Mathf.Sin(t * 22f)) * u * 0.07f);
                ball.rectTransform.anchoredPosition = at;
                ball.rectTransform.sizeDelta = Vector2.one * size;
                ball.rectTransform.localEulerAngles = new Vector3(0f, 0f, -turned);
                for (int i = 0; i < s.N; i++)
                {
                    if (caught[i] < 0f && s.C.x + x + r * 0.5f > s.Homes[i].x)
                    {
                        caught[i] = turned;
                        AudioManager.Play(Sfx.CardPlay, 0.7f);
                        Spray(s.Homes[i], FxSprites.Puff, Color.white, 6, u * 1.1f, u * 0.4f, 0.5f, -200f);
                    }
                    if (caught[i] < 0f) // shivering in the wind
                    {
                        s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 85f + i * 2f) * 4f);
                        continue;
                    }
                    // Stuck on: it goes round with the ball, sinking into the snow.
                    float since = turned - caught[i], sink = Mathf.Clamp01(since / 330f);
                    Vector2 off = Quaternion.Euler(0f, 0f, -since) * new Vector2(r * 0.55f, 0f);
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i], at + off, Mathf.Clamp01(since / 35f));
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, -since);
                    s.Cards[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.62f, Mathf.Clamp01(since / 60f));
                    s.Fades[i].alpha = 1f - Part(sink, 0.55f, 1f);
                }
                // The blizzard blows across, and powder flies up behind the ball.
                if (t < nextFlake) return;
                nextFlake = t + 0.012f;
                for (int k = 0; k < 2; k++)
                    Emit(s.C + new Vector2(Random.Range(-1.5f, 1.1f) * (s.Half + u * 0.5f), Random.Range(-0.6f, 1.4f) * u), FxSprites.Snowflake, new Vector2(Random.Range(420f, 800f), Random.Range(-130f, -20f)), 0.75f, u * Random.Range(0.1f, 0.26f),
                        Color.white, Clear(cold), -30f, 220f, 50f);
                Emit(at + new Vector2(-r * 0.4f, -r * 0.8f), FxSprites.Puff, new Vector2(Random.Range(-180f, -40f), Random.Range(30f, 130f)), 0.5f, u * 0.32f, new Color(1f, 1f, 1f, 0.85f), Clear(cold), -160f, 60f, 0f);
            });
            if (s.Root == null) yield break;
            Vector2 end = ball.rectTransform.anchoredPosition;
            ball.gameObject.SetActive(false);
            foreach (var card in s.Cards) card.gameObject.SetActive(false);
            AudioManager.Play(Sfx.Boom, 0.55f);
            Flash(end, new Color(0.92f, 0.98f, 1f, 0.9f), u * 2.6f);
            Ripple(end, new Color(0.85f, 0.97f, 1f, 0.9f));
            Spray(end, FxSprites.Puff, Color.white, 16, u * 2.2f, u * 0.6f, 0.8f, -260f);
            Spray(end, FxSprites.Dot, Color.white, 16, u * 3f, u * 0.24f, 0.7f, -650f);
            Spray(end, FxSprites.Snowflake, Color.white, 16, u * 2.2f, u * 0.3f, 1.1f, -90f);
            yield return Act(s, 0.55f, _ => { });
        }

        // Shredder: a hungry office shredder eats the cards one by one and spits out strips.
        private IEnumerator ShredShow(Show s)
        {
            float u = s.H, size = u * 1.75f;
            Vector2 stand = s.C + new Vector2(0f, -u * 0.52f), slot = stand + new Vector2(0f, size * 0.205f), mouth = stand - new Vector2(0f, size * 0.17f);
            var machine = s.Prop(BurnArt.Shredder, Color.white, Vector2.one * size, stand);
            yield return Act(s, 0.32f, t =>
            {
                machine.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f));
                machine.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, UIMotion.BackOut(t));
                for (int i = 0; i < s.N; i++) s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(0f, u * 0.62f * Tween.EaseInOut(t)); // up out of its way
            });
            for (int i = 0; i < s.N; i++)
            {
                if (s.Root == null) yield break;
                Vector2 from = s.Cards[i].anchoredPosition;
                int card = i;
                bool biting = false;
                yield return Act(s, s.N > 4 ? 0.27f : 0.38f, t =>
                {
                    float go = Tween.EaseInOut(Part(t, 0f, 0.35f)), fed = Part(t, 0.35f, 1f);
                    if (fed > 0f && !biting)
                    {
                        biting = true;
                        AudioManager.Play(Sfx.Slash, 0.6f);
                    }
                    // The part still above the slot; the card slides down behind the edge of it.
                    s.Cards[card].sizeDelta = new Vector2(s.W, u * (1f - fed));
                    s.Cards[card].anchoredPosition = Vector2.Lerp(from, slot + new Vector2(0f, u * 0.5f), go) - new Vector2(0f, u * 0.5f * fed);
                    machine.rectTransform.anchoredPosition = stand + (biting ? Random.insideUnitCircle * 4f : Vector2.zero);
                    machine.rectTransform.localScale = new Vector3(1f + 0.03f * Mathf.Sin(t * 60f), 1f - 0.03f * Mathf.Sin(t * 60f), 1f);
                    if (biting) // scraps of paper
                        Emit(mouth + new Vector2(Random.Range(-0.4f, 0.4f) * u, 0f), null, new Vector2(Random.Range(-170f, 170f), Random.Range(-40f, 160f)), 0.5f, u * 0.07f, Color.white, new Color(1f, 1f, 1f, 0f), -700f, 500f, 0f);
                });
                if (s.Root == null) yield break;
                s.Cards[i].sizeDelta = new Vector2(s.W, u);
                s.Cards[i].anchoredPosition = mouth - new Vector2(0f, u * 0.34f);
                Break(s, i, 6, 1, u * 0.75f, 110f, 0.8f);
            }
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Pop, 0.7f); // a happy hop, and it's off
            yield return Act(s, 0.5f, t =>
            {
                machine.rectTransform.anchoredPosition = stand + new Vector2(0f, Mathf.Sin(Part(t, 0f, 0.45f) * Mathf.PI) * u * 0.22f);
                machine.rectTransform.localScale = Vector3.one * (1f - 0.5f * Part(t, 0.6f, 1f));
                machine.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.6f, 1f));
            });
        }

        // Big Bonk: a giant mallet flattens the cards one by one, then they ping away.
        private IEnumerator BonkShow(Show s)
        {
            float u = s.H, size = u * 1.75f, reach = size * 0.70f;
            var mallet = s.Prop(BurnArt.Mallet, Color.clear, Vector2.one * size, s.C);
            mallet.rectTransform.pivot = new Vector2(0.5f, 0.10f);
            Vector2 Grip(int i) => s.Homes[i] + new Vector2(reach, -u * 0.08f);
            Vector2 grip = Grip(0) + new Vector2(u * 0.5f, 0f);
            var flat = new float[s.N]; // seconds since each was hit
            for (int i = 0; i < s.N; i++) flat[i] = -1f;

            void Squash()
            {
                for (int i = 0; i < s.N; i++)
                {
                    if (flat[i] < 0f) continue;
                    flat[i] += Time.unscaledDeltaTime;
                    float wobble = Mathf.Exp(-flat[i] * 9f) * Mathf.Sin(flat[i] * 55f);
                    s.Cards[i].localScale = new Vector3(1.3f - 0.3f * wobble, 0.16f + 0.10f * wobble, 1f);
                    s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * 0.40f);
                }
            }

            for (int i = 0; i < s.N; i++)
            {
                if (s.Root == null) yield break;
                Vector2 last = grip, next = Grip(i);
                bool first = i == 0;
                yield return Act(s, first ? 0.42f : s.N > 4 ? 0.22f : 0.3f, t =>
                {
                    grip = Vector2.Lerp(last, next, Tween.EaseInOut(Part(t, 0f, 0.6f)));
                    float back = Part(t, 0f, 0.65f), swing = Part(t, 0.72f, 1f);
                    mallet.rectTransform.anchoredPosition = grip;
                    mallet.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(Mathf.Lerp(first ? 20f : 96f, -24f, Tween.EaseInOut(back)), 96f, swing * swing));
                    mallet.color = new Color(1f, 1f, 1f, first ? Mathf.Clamp01(t * 4f) : 1f);
                    Squash();
                });
                if (s.Root == null) yield break;
                flat[i] = 0f;
                AudioManager.Play(Sfx.Kick, 0.9f);
                AudioManager.Play(Sfx.Boing, 0.45f);
                Vector2 hit = s.Homes[i] - new Vector2(0f, u * 0.35f);
                Flash(hit, new Color(1f, 0.95f, 0.75f), u * 1.5f);
                Ripple(hit, new Color(1f, 0.9f, 0.5f, 0.8f));
                Spray(hit, FxSprites.Star, new Color(1f, 0.84f, 0.28f), 9, u * 2.3f, u * 0.24f, 0.6f, -420f);
                Spray(hit, FxSprites.Puff, new Color(0.95f, 0.9f, 0.8f, 0.7f), 6, u * 1.3f, u * 0.42f, 0.5f, 20f);
            }
            if (s.Root == null) yield break;
            yield return Act(s, 0.22f, t => Squash());
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Boing, 0.9f);
            yield return Act(s, 0.6f, t =>
            {
                mallet.color = new Color(1f, 1f, 1f, 1f - Part(t, 0.1f, 0.6f));
                for (int i = 0; i < s.N; i++) // flat as pancakes, flipped away like coins
                {
                    float way = s.N > 1 ? (i / (s.N - 1f) - 0.5f) * 2f : 0.3f;
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(way * u * 1.3f * t, u * (-0.40f + 4.2f * t - 3.4f * t * t));
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, way * -500f * t);
                    s.Cards[i].localScale = new Vector3(1.3f, 0.16f, 1f) * (1f - 0.5f * t);
                    s.Fades[i].alpha = 1f - Part(t, 0.65f, 1f);
                }
            });
        }

        // Hungry Frog: a fat frog flicks out its tongue and gulps the cards down.
        private IEnumerator FrogShow(Show s)
        {
            float u = s.H, size = u * 1.5f, full = 1f;
            Vector2 stand = s.C + new Vector2(-s.Half - u * 0.72f, -u * 0.12f);
            Color pink = new Color(1f, 0.45f, 0.55f);
            var frog = s.Prop(BurnArt.Frog, Color.clear, Vector2.one * size, stand);
            frog.rectTransform.pivot = new Vector2(0.5f, 0f);
            var tongue = s.Prop(null, pink, new Vector2(1f, u * 0.11f), stand);
            tongue.rectTransform.pivot = new Vector2(0f, 0.5f);
            var tip = s.Prop(UIKit.CircleSprite, pink, Vector2.one * (u * 0.26f), stand);
            tongue.gameObject.SetActive(false);
            tip.gameObject.SetActive(false);
            Vector2 feet = stand - new Vector2(0f, size * 0.5f);

            // squash: below 0 is stretched tall, above 0 is squat
            void Pose(float hop, float squash)
            {
                frog.rectTransform.anchoredPosition = feet + new Vector2(0f, hop * u);
                frog.rectTransform.localScale = new Vector3(full * (1f + squash), (0.5f + 0.5f * full) * (1f - squash), 1f);
            }

            Vector2 Mouth() => feet + new Vector2(size * 0.20f * full, size * 0.5f * (0.5f + 0.5f * full));

            AudioManager.Play(Sfx.Boing, 0.6f);
            yield return Act(s, 0.4f, t =>
            {
                frog.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 4f));
                float land = Part(t, 0.7f, 1f);
                Pose(Mathf.Sin(Part(t, 0f, 0.7f) * Mathf.PI) * 0.6f, Mathf.Sin(land * Mathf.PI) * 0.16f);
                frog.rectTransform.anchoredPosition -= new Vector2(u * 0.9f * (1f - Part(t, 0f, 0.7f)), 0f);
            });
            for (int i = 0; i < s.N; i++)
            {
                if (s.Root == null) yield break;
                int card = i;
                bool stuck = false;
                tongue.gameObject.SetActive(true);
                tip.gameObject.SetActive(true);
                AudioManager.Play(Sfx.Pop, 0.7f);
                yield return Act(s, s.N > 4 ? 0.24f : 0.34f, t =>
                {
                    Vector2 mouth = Mouth();
                    float outward = t < 0.35f ? Part(t, 0f, 0.35f) : 1f - Tween.EaseInOut(Part(t, 0.45f, 1f));
                    Vector2 end = Vector2.Lerp(mouth, s.Homes[card], outward), way = end - mouth;
                    tongue.rectTransform.anchoredPosition = mouth;
                    tongue.rectTransform.sizeDelta = new Vector2(way.magnitude, u * Mathf.Lerp(0.15f, 0.09f, outward));
                    tongue.rectTransform.localEulerAngles = new Vector3(0f, 0f, Angle(way));
                    tip.rectTransform.anchoredPosition = end;
                    Pose(0f, t < 0.35f ? 0.07f : -0.05f);
                    if (t < 0.35f) return;
                    if (!stuck)
                    {
                        stuck = true;
                        Spray(end, FxSprites.Dot, new Color(1f, 0.7f, 0.78f), 6, u * 1.1f, u * 0.12f, 0.35f);
                    }
                    s.Cards[card].anchoredPosition = end;
                    s.Cards[card].localScale = Vector3.one * Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(outward * 1.3f));
                    s.Cards[card].localEulerAngles = new Vector3(0f, 0f, (1f - outward) * 200f);
                });
                if (s.Root == null) yield break;
                s.Cards[i].gameObject.SetActive(false);
                full += 0.30f / s.N; // rounder with every card
                AudioManager.Play(Sfx.Chomp, 0.65f);
                tongue.gameObject.SetActive(false);
                tip.gameObject.SetActive(false);
                yield return Act(s, 0.09f, t => Pose(0f, Mathf.Sin(t * Mathf.PI) * 0.14f));
            }
            if (s.Root == null) yield break;
            // A pause, a burp, and away it hops.
            bool burped = false;
            yield return Act(s, 0.95f, t =>
            {
                float swell = Part(t, 0f, 0.28f);
                if (t < 0.5f) Pose(0f, t < 0.28f ? -0.10f * swell : 0.18f * Mathf.Exp(-(t - 0.28f) * 14f) * Mathf.Cos((t - 0.28f) * 40f));
                if (swell >= 1f && !burped)
                {
                    burped = true;
                    AudioManager.Play(Sfx.Glug, 1f);
                    Vector2 mouth = Mouth();
                    for (int k = 0; k < 9; k++)
                        Emit(mouth, FxSprites.Puff, new Vector2(Random.Range(180f, 420f), Random.Range(-40f, 130f)), 0.7f, u * Random.Range(0.25f, 0.5f), new Color(0.75f, 0.95f, 0.45f, 0.7f), new Color(0.6f, 0.9f, 0.3f, 0f), 40f, 60f, 0f);
                    Spray(mouth, FxSprites.Star, new Color(1f, 0.86f, 0.35f), 5, u * 1.3f, u * 0.16f, 0.6f);
                }
                float leave = Part(t, 0.55f, 1f);
                if (leave <= 0f) return;
                Pose(Mathf.Sin(leave * Mathf.PI * 0.6f) * 0.8f, -0.08f);
                frog.rectTransform.anchoredPosition -= new Vector2(u * 1.2f * leave, 0f);
                frog.color = new Color(1f, 1f, 1f, 1f - Part(leave, 0.5f, 1f));
            });
        }

        // Alien Abduction: a flying saucer hovers over the table and beams the cards aboard.
        private IEnumerator BeamShow(Show s)
        {
            float u = s.H, size = u * 1.65f, tall = u * 1.5f;
            Vector2 hover = s.C + new Vector2(0f, u * 0.86f);
            Color light = new Color(0.55f, 1f, 0.72f);
            var beam = s.Prop(BurnArt.Beam, Clear(light), new Vector2(s.Half * 2f + u * 1.1f, tall), hover - new Vector2(0f, size * 0.10f));
            beam.rectTransform.pivot = new Vector2(0.5f, 1f);
            beam.transform.SetAsFirstSibling();
            var ship = s.Prop(BurnArt.Saucer, Color.clear, Vector2.one * size, hover);
            AudioManager.Play(Sfx.Whoosh, 0.7f);
            yield return Act(s, 0.42f, t =>
            {
                float k = UIMotion.BackOut(t);
                ship.rectTransform.anchoredPosition = hover + new Vector2(-u * 3f * (1f - k), u * 1.2f * (1f - t));
                ship.rectTransform.localEulerAngles = new Vector3(0f, 0f, -22f * (1f - t));
                ship.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f));
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Laser, 0.55f);
            var aboard = new bool[s.N];
            yield return Act(s, 1.25f, t =>
            {
                float on = Part(t, 0f, 0.12f) * (1f - Part(t, 0.9f, 1f));
                beam.color = new Color(light.r, light.g, light.b, on * (0.80f + 0.12f * Mathf.Sin(t * 70f)));
                beam.rectTransform.localScale = new Vector3(on, 1f, 1f);
                ship.rectTransform.anchoredPosition = hover + new Vector2(0f, Mathf.Sin(t * 16f) * u * 0.05f);
                ship.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 11f) * 4f);
                for (int i = 0; i < s.N; i++)
                {
                    float begin = 0.12f + 0.36f * (s.N > 1 ? i / (s.N - 1f) : 0f), k = Part(t, begin, begin + 0.42f), lift = k * k;
                    Vector2 door = hover - new Vector2(0f, size * 0.10f);
                    float drift = Mathf.Sin(k * 9f + i * 2f) * u * 0.16f * k * (1f - k) * 4f;
                    s.Cards[i].anchoredPosition = new Vector2(Mathf.Lerp(s.Homes[i].x, door.x, lift) + drift, Mathf.Lerp(s.Homes[i].y, door.y, lift));
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, k * (i % 2 == 0 ? 260f : -260f));
                    s.Cards[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.12f, lift);
                    if (k < 1f || aboard[i]) continue;
                    aboard[i] = true;
                    s.Cards[i].gameObject.SetActive(false);
                    AudioManager.Play(Sfx.Pop, 0.55f);
                    Flash(door, light, u * 0.8f);
                }
                if (on > 0.5f && Random.value < 0.6f) // motes rising up the beam
                    Emit(s.C + new Vector2(Random.Range(-1f, 1f) * (s.Half + u * 0.3f), -u * 0.5f), FxSprites.Sparkle, new Vector2(0f, Random.Range(160f, 320f)), 0.6f, u * 0.14f, Color.white, Clear(light), 120f, 160f, 30f);
            });
            if (s.Root == null) yield break;
            AudioManager.Play(Sfx.Whoosh, 0.9f);
            yield return Act(s, 0.42f, t =>
            {
                // A dip, then off into the distance with a twinkle.
                float dip = Mathf.Sin(Part(t, 0f, 0.35f) * Mathf.PI) * 0.12f, go = Part(t, 0.3f, 1f);
                ship.rectTransform.anchoredPosition = hover + new Vector2(u * 3.2f * go * go, u * (1.1f * go * go - dip));
                ship.rectTransform.localEulerAngles = new Vector3(0f, 0f, 18f * go);
                ship.rectTransform.localScale = Vector3.one * (1f - 0.85f * go);
                ship.color = new Color(1f, 1f, 1f, 1f - Part(go, 0.85f, 1f));
            });
            if (s.Root == null) yield break;
            Emit(hover + new Vector2(u * 3.2f, u * 1.1f), FxSprites.Sparkle, Vector2.zero, 0.4f, u * 0.8f, Color.white, new Color(1f, 1f, 1f, 0f), 0f, 120f, 0f);
            yield return Act(s, 0.2f, _ => { });
        }

        // Galaxy: a black hole opens and the cards spiral in.
        private IEnumerator VortexShow(Show s)
        {
            float u = s.H, size = Mathf.Max(u * 2f, s.Half * 1.6f);
            var hole = s.Prop(BurnArt.Vortex, new Color(0.72f, 0.52f, 1f), Vector2.one * size, s.C);
            var core = s.Prop(UIKit.CircleSprite, new Color(0.02f, 0f, 0.06f), Vector2.one * (u * 0.5f), s.C);
            hole.transform.SetAsFirstSibling();
            core.transform.SetSiblingIndex(1);
            AudioManager.Play(Sfx.Whoosh, 0.8f);
            yield return Act(s, 1.35f, t =>
            {
                float open = UIMotion.BackOut(Part(t, 0f, 0.22f)) * (1f - Part(t, 0.86f, 1f));
                hole.rectTransform.localScale = new Vector3(open, open * 0.8f, 1f);
                hole.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 620f);
                core.rectTransform.localScale = Vector3.one * open;
                for (int i = 0; i < s.N; i++)
                {
                    float lag = 0.16f * Mathf.Abs(s.Homes[i].x - s.C.x) / Mathf.Max(1f, s.Half); // the nearest go first
                    float k = Tween.EaseInOut(Part(t, 0.14f + lag, 0.72f + lag));
                    Vector2 from = s.Homes[i] - s.C;
                    if (from.sqrMagnitude < 400f) from = new Vector2(0f, 30f);
                    float a = Mathf.Atan2(from.y, from.x) + k * 7.5f, r = from.magnitude * (1f - k) + Mathf.Sin(k * Mathf.PI) * u * 0.45f;
                    s.Cards[i].anchoredPosition = k <= 0f ? s.Homes[i] : s.C + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * r;
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, k * 500f);
                    s.Cards[i].localScale = new Vector3(1f - k, 1f - k * 0.96f, 1f);
                    s.Fades[i].alpha = 1f - Part(k, 0.9f, 1f);
                }
                if (t >= 0.8f) return;
                float turn = Random.value * Mathf.PI * 2f; // stardust falling in
                Vector2 rim = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn) * 0.8f);
                Emit(s.C + rim * (size * 0.55f), FxSprites.Sparkle, -rim * (size * 0.9f) + new Vector2(-rim.y, rim.x) * (size * 0.6f), 0.5f, u * 0.2f, new Color(1f, 0.9f, 1f), new Color(0.5f, 0.3f, 1f, 0f), 0f, 200f, 0f);
            });
            if (s.Root == null) yield break;
            Flash(s.C, new Color(0.85f, 0.75f, 1f), u * 1.8f);
            Ripple(s.C, new Color(0.8f, 0.65f, 1f, 0.9f));
            Spray(s.C, FxSprites.Star, new Color(0.9f, 0.8f, 1f), 18, u * 2.6f, u * 0.18f, 0.7f, 0f);
            yield return Act(s, 0.25f, _ => { });
        }

        // Gale: a tornado picks the cards up and whirls them away.
        private IEnumerator TornadoShow(Show s)
        {
            float u = s.H;
            const int rings = 7;
            Color wind = new Color(0.78f, 1f, 0.97f);
            var funnel = new List<Image>();
            for (int i = 0; i < rings; i++) funnel.Add(s.Prop(BurnArt.Vortex, Clear(wind), Vector2.one * u, s.C));
            AudioManager.Play(Sfx.Whoosh, 0.9f);
            yield return Act(s, 1.35f, t =>
            {
                float strength = Part(t, 0f, 0.2f) * (1f - Part(t, 0.82f, 1f));
                for (int i = 0; i < rings; i++)
                {
                    float up = i / (rings - 1f), width = Mathf.Lerp(0.5f, 2.1f, up) * strength;
                    funnel[i].rectTransform.anchoredPosition = s.C + new Vector2(Mathf.Sin(t * 16f + up * 4f) * u * 0.14f, Mathf.Lerp(-0.6f, 1.15f, up) * u);
                    funnel[i].rectTransform.localScale = new Vector3(width * (1f + 0.08f * Mathf.Sin(t * 90f + i)), width * 0.34f, 1f);
                    funnel[i].color = new Color(wind.r, wind.g, wind.b, 0.75f * strength);
                }
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, 0.10f + 0.12f * i / s.N, 0.95f), turn = i * 2.1f + k * 17f;
                    float wide = Mathf.Lerp(Mathf.Abs(s.Homes[i].x - s.C.x), u * 0.9f, k);
                    Vector2 swirl = s.C + new Vector2(Mathf.Cos(turn) * wide, (k * 1.7f - 0.1f) * u + Mathf.Sin(turn) * u * 0.16f);
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i], swirl, Mathf.Clamp01(k * 4f));
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, k * 720f * (i % 2 == 0 ? 1f : -1f));
                    s.Cards[i].localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, k);
                    s.Fades[i].alpha = 1f - Part(k, 0.75f, 1f);
                }
                if (Random.value < 0.8f) Emit(s.C + new Vector2(-s.Half * 1.3f, Random.Range(-0.6f, 1f) * u), FxSprites.Streak, new Vector2(Random.Range(700f, 1100f), 40f), 0.5f, u * 0.5f, new Color(0.9f, 1f, 1f, 0.7f), new Color(0.7f, 1f, 0.95f, 0f), 0f, 0f, 0f);
            });
        }

        // Shadow: a great dark hand reaches up out of the table, grabs the lot and drags it under.
        private IEnumerator GrabShow(Show s)
        {
            float u = s.H;
            Vector2 pit = s.C + new Vector2(0f, -u * 0.62f);
            var glow = s.Prop(FxSprites.Dot, new Color(0.55f, 0.3f, 1f, 0.9f), new Vector2(u * 3.4f, u * 1.3f), pit);
            var hole = s.Prop(UIKit.CircleSprite, new Color(0.03f, 0.01f, 0.06f), new Vector2(u * 1.9f, u * 0.55f), pit);
            glow.transform.SetAsFirstSibling();
            hole.transform.SetSiblingIndex(1);
            var hand = s.Prop(BurnArt.Hand, Color.white, Vector2.one * (u * 1.75f), pit);
            hand.rectTransform.pivot = new Vector2(0.5f, 0.02f);
            AudioManager.Play(Sfx.Dread, 0.45f);
            bool grabbed = false;
            yield return Act(s, 1.35f, t =>
            {
                float open = UIMotion.BackOut(Part(t, 0f, 0.18f)) * (1f - Part(t, 0.9f, 1f));
                hole.rectTransform.localScale = new Vector3(open, open, 1f);
                glow.color = new Color(0.55f, 0.3f, 1f, 0.9f * open);
                float rise = UIMotion.BackOut(Part(t, 0.12f, 0.36f)), grip = Part(t, 0.42f, 0.52f), pull = Part(t, 0.60f, 0.88f);
                pull *= pull;
                float tall = Mathf.Max(0.001f, rise * (1f - pull));
                hand.rectTransform.localScale = new Vector3(Mathf.Lerp(1.15f, 0.72f, grip) * Mathf.Clamp01(tall * 4f), tall, 1f);
                hand.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 22f) * 5f * (1f - grip));
                if (grip > 0.5f && !grabbed)
                {
                    grabbed = true;
                    AudioManager.Play(Sfx.Kick, 0.8f);
                    Ripple(s.C, new Color(0.65f, 0.4f, 1f, 0.9f));
                }
                for (int i = 0; i < s.N; i++)
                {
                    float off = i - (s.N - 1) * 0.5f;
                    Vector2 at = Vector2.Lerp(s.Homes[i], s.C + new Vector2(off * u * 0.07f, u * 0.02f), Tween.EaseInOut(grip));
                    s.Cards[i].anchoredPosition = Vector2.Lerp(at, pit, pull) + (grip <= 0f ? Random.insideUnitCircle * (2.5f * Part(t, 0.15f, 0.4f)) : Vector2.zero); // trembling
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, off * -9f * grip);
                    s.Cards[i].localScale = new Vector3(1f - 0.75f * pull, Mathf.Max(0.01f, 1f - pull), 1f);
                }
                if (Random.value < 0.6f) Emit(pit + new Vector2(Random.Range(-0.9f, 0.9f) * u, 0f), FxSprites.Puff, new Vector2(Random.Range(-25f, 25f), Random.Range(60f, 160f)), 0.7f, u * 0.45f, new Color(0.2f, 0.08f, 0.35f, 0.7f), new Color(0.3f, 0.1f, 0.5f, 0f), 20f, 40f, 50f);
            });
        }

        // Lightning: a grumpy storm cloud rolls in and zaps the cards to ash.
        private IEnumerator StormShow(Show s)
        {
            float u = s.H;
            bool mighty = s.Style == FxStyle.Thunderstrike; // every card at once
            Color spark = mighty ? new Color(0.55f, 0.88f, 1f) : new Color(1f, 0.95f, 0.45f), grey = mighty ? new Color(0.6f, 0.66f, 0.85f) : Color.white;
            var ash = new Color(0.16f, 0.14f, 0.16f);
            Vector2 sky = s.C + new Vector2(0f, u * 1.02f);
            var cloud = s.Prop(CharacterArt.Loose("Grumpy Cloud"), Clear(grey), Vector2.one * (u * 1.7f), sky);
            yield return Act(s, 0.4f, t =>
            {
                cloud.rectTransform.anchoredPosition = sky + new Vector2((1f - Tween.EaseOutCubic(t)) * -u * 2f, 0f);
                cloud.color = new Color(grey.r, grey.g, grey.b, t);
            });
            for (int i = 0; i < s.N; i += mighty ? s.N : 1)
            {
                if (s.Root == null) yield break;
                AudioManager.Play(Sfx.Thunder, mighty ? 1f : 0.65f);
                int last = mighty ? s.N - 1 : i;
                var bolts = new List<Image>();
                for (int b = i; b <= last; b++)
                {
                    Vector2 from = sky + new Vector2((s.Homes[b].x - s.C.x) * 0.45f, -u * 0.15f), way = s.Homes[b] - from;
                    var bolt = s.Prop(BurnArt.Bolt, spark, new Vector2(u * 0.62f, way.magnitude * 1.08f), (from + s.Homes[b]) * 0.5f);
                    bolt.rectTransform.localEulerAngles = new Vector3(0f, 0f, Angle(way) + 90f);
                    bolts.Add(bolt);
                    Flash(s.Homes[b], Color.white, u * 1.9f);
                    Spray(s.Homes[b], FxSprites.Sparkle, spark, 11, u * 2.4f, u * 0.24f, 0.5f);
                    var burnt = UIBuild.Image("Burnt", s.Cards[b], FxSprites.Bubble, new Color(ash.r, ash.g, ash.b, 0.88f), new Vector2(s.W, s.H), Vector2.zero);
                    burnt.type = Image.Type.Sliced;
                    burnt.pixelsPerUnitMultiplier = 3f;
                    burnt.raycastTarget = false;
                }
                cloud.transform.SetAsLastSibling();
                yield return Act(s, mighty ? 0.4f : s.N > 4 ? 0.13f : 0.17f, t =>
                {
                    foreach (var bolt in bolts) bolt.color = new Color(spark.r, spark.g, spark.b, t < 0.3f || (t > 0.45f && t < 0.7f) ? 1f : 0.25f); // flickers
                    cloud.rectTransform.anchoredPosition = sky + Random.insideUnitCircle * 5f;
                    for (int b = 0; b <= last; b++) s.Cards[b].anchoredPosition = s.Homes[b] + Random.insideUnitCircle * 3f;
                });
                foreach (var bolt in bolts) if (bolt != null) Destroy(bolt.gameObject);
            }
            if (s.Root == null) yield break;
            // Burnt to a crisp: they crumble.
            yield return Act(s, 0.6f, t =>
            {
                cloud.rectTransform.anchoredPosition = sky + new Vector2(t * t * u * 1.6f, 0f);
                cloud.color = new Color(grey.r, grey.g, grey.b, 1f - t);
                for (int i = 0; i < s.N; i++)
                {
                    s.Cards[i].localScale = new Vector3(1f, Mathf.Max(0.01f, 1f - t), 1f);
                    s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * 0.5f * t);
                    Emit(s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, u * (0.5f - t)), null, new Vector2(Random.Range(-60f, 60f), Random.Range(-40f, 60f)), 0.6f, u * 0.07f, ash, Clear(ash), -260f, 120f, 0f, 0.9f);
                }
            });
        }

        // Gold Rush: the cards flip into gold coins, which leap into a treasure chest.
        private IEnumerator TreasureShow(Show s)
        {
            float u = s.H;
            Vector2 floor = s.C + new Vector2(0f, -u * 0.52f), goal = floor + new Vector2(0f, u * 0.12f);
            var chest = s.Prop(BurnArt.ChestOpen, Color.white, Vector2.one * (u * 1.35f), floor);
            chest.rectTransform.localScale = Vector3.zero;
            var coins = new List<Image>();
            for (int i = 0; i < s.N; i++)
            {
                var coin = s.Prop(UIKit.CircleSprite, new Color(0.62f, 0.38f, 0.04f), Vector2.one * (u * 0.72f), s.Homes[i]);
                UIBuild.Image("Face", coin.transform, FxSprites.Coin, new Color(1f, 0.83f, 0.25f), Vector2.one * (u * 0.70f), Vector2.zero).raycastTarget = false;
                UIBuild.Image("Star", coin.transform, FxSprites.Star, new Color(1f, 0.95f, 0.65f), Vector2.one * (u * 0.34f), Vector2.zero).raycastTarget = false;
                coin.gameObject.SetActive(false);
                coins.Add(coin);
            }
            var turned = new bool[s.N];
            var banked = new bool[s.N];
            yield return Act(s, 1.35f, t =>
            {
                float bump = 0f;
                for (int i = 0; i < s.N; i++)
                {
                    float leapAt = 0.42f + 0.36f * i / s.N, leap = Part(t, leapAt, leapAt + 0.2f);
                    if (leap >= 1f) bump = Mathf.Max(bump, Mathf.Clamp01(1f - (t - leapAt - 0.2f) * 14f));
                    if (banked[i]) continue;
                    float flip = Part(t, 0.05f + 0.16f * i / s.N, 0.25f + 0.16f * i / s.N);
                    s.Cards[i].localScale = new Vector3(Mathf.Clamp01(1f - flip * 2f), 1f, 1f);
                    if (flip >= 0.5f && !turned[i])
                    {
                        turned[i] = true;
                        s.Cards[i].gameObject.SetActive(false);
                        coins[i].gameObject.SetActive(true);
                        Spray(s.Homes[i], FxSprites.Sparkle, new Color(1f, 0.9f, 0.5f), 6, u * 1.5f, u * 0.22f);
                    }
                    var rt = coins[i].rectTransform;
                    rt.anchoredPosition = Vector2.Lerp(s.Homes[i], goal, leap) + new Vector2(0f, Mathf.Sin(leap * Mathf.PI) * u * 0.75f);
                    float spin = leap > 0f ? Mathf.Cos(leap * Mathf.PI * 4f) : Mathf.Clamp01(flip * 2f - 1f), small = Mathf.Lerp(1f, 0.55f, leap);
                    rt.localScale = new Vector3(Mathf.Max(0.08f, Mathf.Abs(spin)) * small, small, 1f);
                    if (leap < 1f) continue;
                    banked[i] = true;
                    coins[i].gameObject.SetActive(false);
                    AudioManager.PlayNote(7 + i * 2, 0.45f);
                    Spray(goal + new Vector2(0f, u * 0.15f), FxSprites.Sparkle, new Color(1f, 0.88f, 0.4f), 7, u * 1.5f, u * 0.2f, 0.5f);
                }
                float up = UIMotion.BackOut(Part(t, 0.1f, 0.35f));
                chest.rectTransform.localScale = new Vector3(up * (1f + 0.10f * bump), up * (1f - 0.12f * bump), 1f);
            });
            if (s.Root == null) yield break;
            chest.sprite = BurnArt.ChestShut; // clunk
            AudioManager.Play(Sfx.Kick, 0.7f);
            Spray(floor + new Vector2(0f, u * 0.2f), FxSprites.Star, new Color(1f, 0.85f, 0.3f), 14, u * 2.4f, u * 0.2f, 0.7f);
            yield return Act(s, 0.45f, t =>
            {
                float hop = Mathf.Sin(Mathf.Clamp01(t * 2f) * Mathf.PI);
                chest.rectTransform.anchoredPosition = floor + new Vector2(0f, hop * u * 0.22f);
                chest.rectTransform.localScale = new Vector3(1f, 1f + 0.08f * hop, 1f) * (1f - Part(t, 0.6f, 1f));
            });
        }

        // Party: the cards puff up into balloons, float off and pop.
        private IEnumerator BalloonShow(Show s)
        {
            float u = s.H;
            var balloons = new List<Image>();
            for (int i = 0; i < s.N; i++)
            {
                balloons.Add(s.Prop(BurnArt.Balloon, BrightColour(i), Vector2.one * (u * 1.15f), s.Homes[i]));
                balloons[i].rectTransform.localScale = Vector3.zero;
            }
            AudioManager.Play(Sfx.Boing, 0.5f);
            var popped = new bool[s.N];
            yield return Act(s, 1.5f, t =>
            {
                for (int i = 0; i < s.N; i++)
                {
                    if (popped[i]) continue;
                    float puff = Part(t, 0.02f + 0.10f * i / s.N, 0.30f + 0.10f * i / s.N), popAt = 0.52f + 0.44f * i / s.N;
                    s.Cards[i].localScale = Vector3.one * Mathf.Clamp01(1f - puff * 1.3f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 60f) * 8f * puff);
                    float drift = Part(t, 0.25f, 1f), tight = 1f + 0.16f * Part(t, popAt - 0.08f, popAt); // swells just before it goes
                    var rt = balloons[i].rectTransform;
                    rt.anchoredPosition = s.Homes[i] + new Vector2(Mathf.Sin(t * 12f + i * 1.4f) * u * 0.07f, drift * u * (0.4f + 0.2f * (i % 2)));
                    rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 14f + i) * 7f);
                    rt.localScale = Vector3.one * (UIMotion.BackOut(puff) * tight);
                    if (t < popAt) continue;
                    popped[i] = true;
                    balloons[i].gameObject.SetActive(false);
                    s.Cards[i].gameObject.SetActive(false);
                    AudioManager.Play(Sfx.Pop, 0.8f);
                    Vector2 at = rt.anchoredPosition;
                    Flash(at, Color.white, u * 1.3f);
                    for (int k = 0; k < 5; k++) Spray(at, null, BrightColour(i + k), 5, u * 2.6f, u * 0.14f, 1f, -420f, 0.55f);
                    Spray(at, FxSprites.Shard, BrightColour(i), 6, u * 2f, u * 0.26f, 0.5f);
                }
            });
            yield return Act(s, 0.3f, _ => { });
        }

        // Neon: a laser sweeps across and the cards fall apart into glowing pixels.
        private IEnumerator LaserShow(Show s)
        {
            float u = s.H;
            Color a = s.Edge, b = new Color(1f, 0.28f, 0.82f);
            var halo = s.Prop(FxSprites.Dot, new Color(a.r, a.g, a.b, 0.8f), new Vector2(u * 0.9f, u * 2.4f), s.C);
            var beam = s.Prop(null, Color.Lerp(a, Color.white, 0.6f), new Vector2(u * 0.045f, u * 1.7f), s.C);
            var top = s.Prop(UIKit.CircleSprite, Color.white, Vector2.one * (u * 0.16f), s.C);
            var foot = s.Prop(UIKit.CircleSprite, Color.white, Vector2.one * (u * 0.16f), s.C);
            AudioManager.Play(Sfx.Laser, 0.6f);
            yield return Act(s, 1.15f, t =>
            {
                float sweep = Part(t, 0.12f, 0.9f), x = s.C.x + Mathf.Lerp(-s.Half - u * 0.15f, s.Half + u * 0.15f, sweep);
                float on = Part(t, 0f, 0.1f) * (1f - Part(t, 0.92f, 1f));
                halo.rectTransform.anchoredPosition = beam.rectTransform.anchoredPosition = new Vector2(x, s.C.y);
                top.rectTransform.anchoredPosition = new Vector2(x, s.C.y + u * 0.85f);
                foot.rectTransform.anchoredPosition = new Vector2(x, s.C.y - u * 0.85f);
                beam.rectTransform.localScale = new Vector3(1f + 0.5f * Random.value, on, 1f);
                halo.rectTransform.localScale = new Vector3(0.8f + 0.3f * Random.value, on, 1f);
                top.rectTransform.localScale = foot.rectTransform.localScale = Vector3.one * on;
                for (int i = 0; i < s.N; i++)
                {
                    float cut = Mathf.Clamp01((x - (s.Homes[i].x - s.W * 0.5f)) / s.W);
                    Crop(s, i, cut, 0f);
                    if (cut <= 0f && Random.value < 0.06f) s.Cards[i].anchoredPosition += new Vector2(Random.Range(-9f, 9f), 0f); // a glitch as it waits
                    if (cut <= 0f || cut >= 1f) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        Color c = Random.value < 0.4f ? b : Random.value < 0.3f ? Color.white : a;
                        Emit(new Vector2(x, s.C.y + Random.Range(-0.5f, 0.5f) * u), null, new Vector2(Random.Range(-420f, -60f), Random.Range(-130f, 190f)), Random.Range(0.4f, 0.9f), u * Random.Range(0.06f, 0.13f), c, Clear(c), -40f, 0f, 0f, 0.99f);
                    }
                }
            });
        }

        // Water: a shark leaps over the table and eats the lot.
        private IEnumerator SharkShow(Show s)
        {
            float u = s.H, reach = s.Half + u * 0.95f;
            Color sea = new Color(0.45f, 0.82f, 1f);
            var shark = s.Prop(BurnArt.Shark, Color.white, Vector2.one * (u * 2.1f), s.C);
            shark.rectTransform.localScale = Vector3.zero;
            Vector2 At(float k) => s.C + new Vector2(Mathf.Lerp(-reach, reach, k), u * (Mathf.Sin(k * Mathf.PI) * 0.75f - 0.62f));
            void Splash(Vector2 at)
            {
                AudioManager.Play(Sfx.Splash, 0.8f);
                Ripple(at, new Color(0.7f, 0.93f, 1f, 0.9f));
                for (int i = 0; i < 26; i++)
                    Emit(at + new Vector2(Random.Range(-0.4f, 0.4f) * u, 0f), FxSprites.Dot, new Vector2(Random.Range(-190f, 190f), Random.Range(160f, 520f)), 0.75f, u * Random.Range(0.14f, 0.34f), Color.Lerp(sea, Color.white, Random.value), Clear(sea), -950f, 0f, 0f);
            }
            Splash(At(0f));
            var eaten = new bool[s.N];
            yield return Act(s, 1.05f, t =>
            {
                Vector2 at = At(t), way = At(Mathf.Min(1f, t + 0.02f)) - At(Mathf.Max(0f, t - 0.02f));
                shark.rectTransform.anchoredPosition = at;
                shark.rectTransform.localEulerAngles = new Vector3(0f, 0f, Angle(way) * 0.75f);
                float chew = 1f + 0.10f * Mathf.Sin(t * 75f) * (t > 0.2f && t < 0.8f ? 1f : 0f), size = Mathf.Clamp01(t * 7f) * (1f - Part(t, 0.9f, 1f));
                shark.rectTransform.localScale = new Vector3(size, size * chew, 1f);
                float mouth = at.x + u * 0.62f;
                for (int i = 0; i < s.N; i++)
                {
                    if (eaten[i]) continue;
                    float k = Mathf.Clamp01((mouth - s.Homes[i].x + s.W * 0.5f) / (s.W * 0.8f)); // dragged into its mouth
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i], at + new Vector2(u * 0.45f, -u * 0.06f), k * k);
                    s.Cards[i].localScale = Vector3.one * (1f - 0.75f * k);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, -50f * k);
                    if (k < 1f) continue;
                    eaten[i] = true;
                    s.Cards[i].gameObject.SetActive(false);
                    AudioManager.Play(Sfx.Chomp, 0.8f);
                    Spray(at + new Vector2(u * 0.6f, 0f), FxSprites.Shard, new Color(0.98f, 0.95f, 0.88f), 7, u * 1.9f, u * 0.17f, 0.6f, -700f);
                }
                if (Random.value < 0.8f) Emit(at + Random.insideUnitCircle * (u * 0.4f), FxSprites.Dot, new Vector2(Random.Range(-60f, 60f), -40f), 0.6f, u * 0.14f, Color.Lerp(sea, Color.white, 0.4f), Clear(sea), -600f, 0f, 0f);
            });
            if (s.Root == null) yield break;
            Splash(At(1f));
            yield return Act(s, 0.3f, _ => { });
        }

        // Tidal Wave: a great wave rolls through and carries the cards off.
        private IEnumerator WaveShow(Show s)
        {
            float u = s.H, reach = s.Half + u * 1.3f;
            var behind = s.Prop(BurnArt.Wave, Color.clear, new Vector2(u * 2.5f, u * 2.1f), s.C);
            behind.transform.SetAsFirstSibling();
            var wave = s.Prop(BurnArt.Wave, Color.clear, new Vector2(u * 2.7f, u * 2.2f), s.C);
            AudioManager.Play(Sfx.Splash, 1f);
            yield return Act(s, 1.45f, t =>
            {
                float k = Mathf.Lerp(t, Tween.EaseInOut(t), 0.5f), x = Mathf.Lerp(-reach, reach, k), swell = Part(t, 0f, 0.16f) * (1f - Part(t, 0.84f, 1f));
                wave.rectTransform.anchoredPosition = s.C + new Vector2(x, u * (0.16f + 0.06f * Mathf.Sin(t * 20f)));
                behind.rectTransform.anchoredPosition = s.C + new Vector2(x - u * 0.55f, u * (0.28f + 0.06f * Mathf.Cos(t * 18f)));
                wave.color = new Color(1f, 1f, 1f, swell);
                behind.color = new Color(0.6f, 0.75f, 0.9f, swell * 0.8f);
                float crest = s.C.x + x + u * 0.35f;
                for (int i = 0; i < s.N; i++)
                {
                    float over = crest - s.Homes[i].x;
                    if (over <= 0f) continue;
                    float ride = Mathf.Clamp01(over / (u * 1.5f)); // picked up, tumbled and pulled under
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(over * 0.8f, Mathf.Sin(ride * Mathf.PI) * u * 0.55f - ride * u * 0.25f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, -260f * ride);
                    s.Cards[i].localScale = Vector3.one * (1f - 0.45f * ride);
                    s.Fades[i].alpha = 1f - Part(ride, 0.75f, 1f);
                }
                for (int j = 0; j < 2; j++)
                    Emit(new Vector2(crest + Random.Range(-0.3f, 0.2f) * u, s.C.y + u * Random.Range(0.3f, 1f)), FxSprites.Dot, new Vector2(Random.Range(60f, 320f), Random.Range(40f, 260f)), 0.7f, u * 0.2f, Color.white, new Color(0.4f, 0.8f, 1f, 0f), -700f, 0f, 0f);
            });
        }

        // Inferno: a dragon leans in and breathes fire along the row.
        private IEnumerator DragonShow(Show s)
        {
            float u = s.H;
            Vector2 lair = s.C + new Vector2(-s.Half - u * 0.78f, u * 0.10f);
            var head = s.Prop(BurnArt.Dragon, Color.clear, Vector2.one * (u * 1.9f), lair);
            bool roared = false;
            yield return Act(s, 1.75f, t =>
            {
                float arrive = UIMotion.BackOut(Part(t, 0f, 0.2f)), leave = Part(t, 0.88f, 1f), breath = Part(t, 0.22f, 0.32f);
                bool fire = t > 0.32f && t < 0.84f;
                Vector2 at = lair + new Vector2(-(1f - arrive) * u * 1.4f - leave * u * 1.4f - breath * (fire ? 0f : 0.12f) * u, fire ? Random.Range(-2f, 2f) : 0f);
                head.rectTransform.anchoredPosition = at;
                head.rectTransform.localEulerAngles = new Vector3(0f, 0f, fire ? -6f : 12f * breath * (1f - leave)); // rears back, then lets go
                head.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 10f) * (1f - leave));
                if (fire && !roared)
                {
                    roared = true;
                    AudioManager.Play(Sfx.Roar, 0.9f);
                }
                Vector2 mouth = at + new Vector2(u * 0.55f, -u * 0.12f);
                for (int k = 0; k < (fire ? 5 : 0); k++)
                {
                    float far = s.C.x + s.Half + u * 0.3f - mouth.x, life = Random.Range(0.4f, 0.62f);
                    Color hot = new Color(1f, Random.Range(0.6f, 0.95f), Random.Range(0.15f, 0.45f), 0.95f);
                    Emit(mouth, FxSprites.Dot, new Vector2(far / life * Random.Range(0.7f, 1.05f), Random.Range(-0.45f, 0.5f) * u / life * 1.3f), life, u * Random.Range(0.35f, 0.75f), hot, new Color(0.9f, 0.12f, 0.02f, 0f), 60f, 0f, 60f);
                }
                float burn = s.C.x + Mathf.Lerp(-s.Half - u * 0.1f, s.Half + u * 0.1f, Part(t, 0.40f, 0.86f));
                for (int i = 0; i < s.N; i++)
                {
                    float cut = Mathf.Clamp01((burn - (s.Homes[i].x - s.W * 0.5f)) / s.W);
                    Crop(s, i, cut, 0f);
                    if (cut <= 0f || cut >= 1f) continue;
                    Emit(new Vector2(burn, s.C.y + Random.Range(-0.5f, 0.5f) * u), FxSprites.Dot, new Vector2(Random.Range(0f, 80f), 130f), 0.45f, u * 0.4f, new Color(1f, 0.8f, 0.3f), new Color(1f, 0.2f, 0f, 0f), 80f, 0f, 60f);
                    Emit(new Vector2(burn, s.C.y + Random.Range(-0.5f, 0.5f) * u), null, new Vector2(Random.Range(0f, 140f), Random.Range(20f, 150f)), 0.8f, u * 0.07f, new Color(0.15f, 0.12f, 0.12f), new Color(0.2f, 0.15f, 0.15f, 0f), -120f, 200f, 40f, 0.9f);
                }
            });
        }

        // Violet Rift and Carbon Strike: a blade of light cuts clean through the row and the halves slide apart.
        private IEnumerator SliceShow(Show s)
        {
            float u = s.H, length = s.Half * 2f + u * 1.6f;
            bool twice = s.Style == FxStyle.CarbonStrike;
            for (int cut = 0; cut < (twice ? 2 : 1); cut++)
            {
                if (s.Root == null) yield break;
                float tilt = twice ? (cut == 0 ? 9f : -9f) : 7f;
                Vector2 way = new Vector2(Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad)) * (cut == 0 ? 1f : -1f);
                var glow = s.Prop(FxSprites.Dot, Color.clear, new Vector2(length, u * 0.5f), s.C);
                var blade = s.Prop(FxSprites.Dot, Color.clear, new Vector2(length, u * 0.12f), s.C);
                glow.rectTransform.localEulerAngles = blade.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
                AudioManager.Play(Sfx.Slash, 0.8f);
                yield return Act(s, 0.24f, t =>
                {
                    float go = Tween.EaseOutCubic(t), fade = 1f - Part(t, 0.6f, 1f);
                    glow.rectTransform.anchoredPosition = blade.rectTransform.anchoredPosition = s.C + way * (length * 0.5f * (go - 1f)); // grows from where the cut starts
                    glow.rectTransform.localScale = blade.rectTransform.localScale = new Vector3(go, 0.5f + fade, 1f);
                    blade.color = new Color(1f, 1f, 1f, fade);
                    glow.color = new Color(s.Edge.r, s.Edge.g, s.Edge.b, fade);
                    Emit(s.C + way * (length * (go - 0.5f)), FxSprites.Sparkle, Random.insideUnitCircle * 260f, 0.45f, u * 0.26f, Color.white, Clear(s.Edge), 0f, 200f, 0f);
                });
            }
            if (s.Root == null) yield break;
            Ripple(s.C, s.Look.Ripple);
            for (int i = 0; i < s.N; i++)
            {
                Break(s, i, twice ? 2 : 1, 2, u * 1.05f, 90f, 0.85f);
                for (int k = 0; k < 6; k++) Spawn(s.Look, s.Homes[i] + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, 0f));
                Spray(s.Homes[i], FxSprites.Shard, s.Edge, 6, u * 1.8f, u * 0.2f);
            }
            yield return Act(s, 0.6f, t => { if (Random.value < 0.6f) Spawn(s.Look, s.C + new Vector2(Random.Range(-1f, 1f) * s.Half, 0f)); });
        }

        // Kaboom: a cheerful bomb drops in, fizzes, and takes the cards with it.
        private IEnumerator BombShow(Show s)
        {
            float u = s.H;
            var bomb = s.Prop(BurnArt.Bomb, Color.white, Vector2.one * (u * 1.25f), s.C + new Vector2(0f, u * 2.2f));
            bool landed = false;
            yield return Act(s, 0.95f, t =>
            {
                float fall = Part(t, 0f, 0.3f), bounce = Mathf.Sin(Part(t, 0.3f, 0.5f) * Mathf.PI) * 0.25f, swell = Part(t, 0.5f, 1f);
                float turn = (1f - fall) * 80f + Mathf.Sin(t * 60f) * 5f * swell, pulse = Mathf.Sin(swell * swell * 40f), throb = 1f + 0.10f * pulse * swell + 0.22f * swell;
                Vector2 at = s.C + new Vector2(0f, u * ((1f - fall * fall) * 2.2f + bounce)) + Random.insideUnitCircle * (swell * 5f);
                bomb.rectTransform.anchoredPosition = at;
                bomb.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn);
                bomb.rectTransform.localScale = new Vector3(throb, throb, 1f);
                bomb.color = Color.Lerp(Color.white, new Color(1f, 0.5f, 0.4f), Mathf.Clamp01(pulse) * swell);
                if (fall >= 1f && !landed)
                {
                    landed = true;
                    AudioManager.Play(Sfx.Kick, 0.8f);
                    Ripple(s.C, new Color(1f, 1f, 1f, 0.5f));
                }
                if (landed) for (int i = 0; i < s.N; i++) s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(0f, Mathf.Sin(Part(t, 0.3f, 0.45f) * Mathf.PI) * u * 0.12f);
                Vector2 tip = Quaternion.Euler(0f, 0f, turn) * (new Vector2(0.54f, 0.80f) * (u * 0.62f * throb)); // the fuse fizzing
                Emit(at + tip, FxSprites.Sparkle, Random.insideUnitCircle * 190f, 0.3f, u * 0.28f, new Color(1f, 0.95f, 0.6f), new Color(1f, 0.4f, 0.1f, 0f), -100f, 300f, 0f);
            });
            if (s.Root == null) yield break;
            bomb.gameObject.SetActive(false);
            AudioManager.Play(Sfx.Boom, 1f);
            Flash(s.C, new Color(1f, 0.97f, 0.85f), s.Half * 3.4f + u);
            Ripple(s.C, new Color(1f, 0.7f, 0.2f, 0.95f));
            Ripple(s.C, new Color(1f, 1f, 1f, 0.8f), 0.08f);
            for (int i = 0; i < 5; i++) Spray(s.C, FxSprites.Splat, BrightColour(i), 7, u * 3.6f, u * 0.42f, 0.9f, -420f);
            Spray(s.C, FxSprites.Puff, new Color(0.35f, 0.32f, 0.32f, 0.8f), 14, u * 1.8f, u * 0.9f, 0.9f, 40f);
            for (int i = 0; i < s.N; i++) Break(s, i, 1, 2, u * 2.1f, 520f, 0.85f);
            yield return Act(s, 0.65f, _ => { });
        }

        // Bat Swarm: two bats to a card, and away they flap.
        private IEnumerator BatShow(Show s)
        {
            float u = s.H;
            Color night = new Color(0.46f, 0.28f, 0.68f);
            var bats = new List<Image>();
            for (int i = 0; i < s.N * 2; i++) bats.Add(s.Prop(FxSprites.Bat, Clear(night), Vector2.one * (u * 0.62f), s.C));
            AudioManager.Play(Sfx.Whoosh, 0.5f);
            yield return Act(s, 1.5f, t =>
            {
                for (int i = 0; i < s.N; i++)
                {
                    float wait = 0.10f * i / s.N, come = Part(t, wait, 0.30f + wait), lift = Part(t, 0.36f + wait, 1f), side = i % 2 == 0 ? -1f : 1f;
                    Vector2 card = s.Homes[i] + new Vector2(side * lift * lift * u * 0.9f + Mathf.Sin(t * 18f + i) * u * 0.06f * lift, lift * lift * u * 2f + Mathf.Abs(Mathf.Sin(t * 38f + i)) * u * 0.07f * Mathf.Clamp01(lift * 6f));
                    float small = 1f - 0.5f * lift, fade = 1f - Part(lift, 0.8f, 1f);
                    s.Cards[i].anchoredPosition = card;
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 22f + i) * 9f * Mathf.Clamp01(lift * 5f));
                    s.Cards[i].localScale = Vector3.one * small;
                    s.Fades[i].alpha = fade;
                    for (int b = 0; b < 2; b++)
                    {
                        var bat = bats[i * 2 + b];
                        float hand = b == 0 ? -1f : 1f;
                        Vector2 hold = card + new Vector2(hand * s.W * 0.42f, u * 0.55f) * small, from = s.C + new Vector2(hand * (s.Half + u * 1.4f), u * (1.3f + 0.25f * (i % 3)));
                        bat.rectTransform.anchoredPosition = Vector2.Lerp(from, hold, Tween.EaseInOut(come)) + new Vector2(0f, Mathf.Sin(t * 50f + i * 2f + b) * u * 0.05f);
                        bat.rectTransform.localScale = new Vector3((0.65f + 0.35f * Mathf.Sin(t * 85f + i + b)) * small, small, 1f); // flapping
                        bat.color = new Color(night.r, night.g, night.b, Mathf.Clamp01(t * 8f) * fade);
                    }
                }
                if (Random.value < 0.5f) Spawn(s.Look, s.C + new Vector2(Random.Range(-1f, 1f) * s.Half, -u * 0.3f));
            });
        }

        // Shadow Veil: poof, poof, poof. Gone.
        private IEnumerator PoofShow(Show s)
        {
            float u = s.H;
            for (int i = 0; i < s.N; i++)
            {
                if (s.Root == null) yield break;
                RectTransform card = s.Cards[i];
                yield return Act(s, 0.14f, t => card.localScale = new Vector3(1f - 0.2f * t, 1f + 0.12f * t, 1f));
                if (s.Root == null) yield break;
                card.gameObject.SetActive(false);
                AudioManager.Play(Sfx.Pop, 0.6f);
                Flash(s.Homes[i], new Color(0.8f, 0.75f, 1f, 0.8f), u * 1.2f);
                for (int k = 0; k < 10; k++)
                    Emit(s.Homes[i] + new Vector2(Random.Range(-0.4f, 0.4f) * s.W, Random.Range(-0.4f, 0.4f) * u), FxSprites.Puff, Random.insideUnitCircle * 120f, Random.Range(0.5f, 0.9f), u * Random.Range(0.4f, 0.75f),
                        Color.Lerp(new Color(0.22f, 0.2f, 0.34f, 0.95f), new Color(0.6f, 0.58f, 0.8f, 0.9f), Random.value), new Color(0.3f, 0.28f, 0.45f, 0f), 40f, 60f, 30f);
                Spray(s.Homes[i], FxSprites.Star, new Color(0.85f, 0.8f, 1f), 5, u * 1.5f, u * 0.15f);
            }
            yield return Act(s, 0.45f, _ => { });
        }

        // Stampede: a lasso spins overhead, drops round the cards and yanks them clean off the table.
        private IEnumerator LassoShow(Show s)
        {
            float u = s.H;
            Color rope = new Color(0.86f, 0.66f, 0.36f);
            var loop = s.Prop(FxSprites.Ring, rope, new Vector2(u * 2f, u * 0.8f), s.C);
            var line = s.Prop(null, rope, new Vector2(10f, u * 0.05f), s.C);
            line.rectTransform.pivot = new Vector2(0f, 0.5f);
            Vector2 cowboy = s.C + new Vector2(-s.Half - u * 1.9f, u * 1.2f);
            AudioManager.Play(Sfx.Whoosh, 0.7f);
            bool tight = false;
            yield return Act(s, 1.5f, t =>
            {
                float drop = Tween.EaseInOut(Part(t, 0.30f, 0.45f)), pull = Part(t, 0.45f, 0.56f), yank = Part(t, 0.62f, 1f);
                yank *= yank;
                Vector2 over = s.C + new Vector2(Mathf.Sin(t * 45f) * u * 0.16f * (1f - drop), u * 1.15f);
                Vector2 at = Vector2.Lerp(over, s.C, drop) + new Vector2(-yank * (s.Half * 2f + u * 2.4f), yank * u * 0.9f);
                float wide = Mathf.Lerp(Mathf.Lerp(1f, s.Half * 1.25f / u, drop), 0.62f, pull);
                loop.rectTransform.anchoredPosition = at;
                loop.rectTransform.localScale = new Vector3(wide, Mathf.Lerp(0.7f + 0.25f * Mathf.Sin(t * 60f), 1f, drop), 1f);
                loop.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * 45f) * 14f * (1f - drop));
                Vector2 way = at + new Vector2(-u * wide * 0.95f, 0f) - cowboy;
                line.rectTransform.anchoredPosition = cowboy;
                line.rectTransform.sizeDelta = new Vector2(way.magnitude, u * 0.05f);
                line.rectTransform.localEulerAngles = new Vector3(0f, 0f, Angle(way));
                loop.color = line.color = new Color(rope.r, rope.g, rope.b, Mathf.Clamp01(t * 8f) * (1f - Part(yank, 0.8f, 1f)));
                if (pull > 0.5f && !tight)
                {
                    tight = true;
                    AudioManager.Play(Sfx.Kick, 0.8f);
                    for (int k = 0; k < 12; k++) Spawn(s.Look, s.C + new Vector2(Random.Range(-1f, 1f) * s.Half * 0.6f, -u * 0.4f));
                }
                for (int i = 0; i < s.N; i++)
                {
                    float off = i - (s.N - 1) * 0.5f;
                    s.Cards[i].anchoredPosition = pull <= 0f ? s.Homes[i] : Vector2.Lerp(s.Homes[i], at + new Vector2(off * u * 0.10f, 0f), pull);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, off * -10f * pull + yank * 160f);
                    s.Fades[i].alpha = 1f - Part(yank, 0.8f, 1f);
                }
                if (yank > 0f) Emit(at + new Vector2(0f, -u * 0.4f), FxSprites.Puff, new Vector2(Random.Range(20f, 120f), 40f), 0.7f, u * 0.6f, new Color(0.82f, 0.66f, 0.44f, 0.7f), new Color(0.8f, 0.65f, 0.45f, 0f), 20f, 40f, 20f);
            });
        }

        // All-Seeing: one enormous eye opens, finds the cards, and stares them into dust.
        private IEnumerator StareShow(Show s)
        {
            float u = s.H;
            Color red = new Color(1f, 0.18f, 0.16f);
            Vector2 sky = s.C + new Vector2(0f, u * 1.0f);
            var haze = s.Prop(FxSprites.Dot, Color.clear, new Vector2(u * 3.4f, u * 1.9f), sky);
            var dark = s.Prop(FxSprites.Eye, new Color(0.08f, 0f, 0.01f), Vector2.one * (u * 2.15f), sky);
            var eye = s.Prop(FxSprites.Eye, red, Vector2.one * (u * 2f), sky);
            var rays = new List<Image>();
            for (int i = 0; i < s.N; i++) rays.Add(s.Prop(FxSprites.Dot, Color.clear, new Vector2(10f, u * 0.28f), sky));
            AudioManager.Play(Sfx.Dread, 0.45f);
            bool fired = false;
            yield return Act(s, 1.5f, t =>
            {
                float open = t < 0.5f ? UIMotion.BackOut(Part(t, 0.02f, 0.24f)) : 1f - Part(t, 0.88f, 1f);
                if (t > 0.27f && t < 0.32f) open = 0.12f; // one slow blink
                eye.rectTransform.localScale = dark.rectTransform.localScale = new Vector3(Mathf.Clamp01(open * 3f), Mathf.Max(0.01f, open), 1f);
                eye.rectTransform.anchoredPosition = dark.rectTransform.anchoredPosition = sky + new Vector2(Mathf.Sin(Part(t, 0.05f, 0.4f) * Mathf.PI * 2f) * u * 0.08f, 0f);
                haze.color = new Color(0.5f, 0f, 0.02f, 0.8f * Mathf.Clamp01(open));
                float stare = Part(t, 0.40f, 0.46f) * (1f - Part(t, 0.84f, 0.9f)), gone = Part(t, 0.46f, 0.86f);
                if (stare > 0f && !fired)
                {
                    fired = true;
                    AudioManager.Play(Sfx.Laser, 0.6f);
                }
                for (int i = 0; i < s.N; i++)
                {
                    Vector2 hit = new Vector2(s.Homes[i].x, s.Homes[i].y + u * (0.5f - gone)), way = hit - sky;
                    rays[i].rectTransform.anchoredPosition = (sky + hit) * 0.5f;
                    rays[i].rectTransform.sizeDelta = new Vector2(way.magnitude * 1.5f, u * 0.26f * (0.8f + 0.4f * Random.value));
                    rays[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Angle(way));
                    rays[i].color = new Color(1f, 0.35f, 0.3f, stare * 0.9f);
                    // burns away from the top down
                    s.Cards[i].sizeDelta = new Vector2(s.W, u * (1f - gone));
                    s.Cards[i].anchoredPosition = s.Homes[i] - new Vector2(0f, u * gone * 0.5f);
                    ((RectTransform)s.Cards[i].GetChild(0)).anchoredPosition = new Vector2(0f, u * gone);
                    if (gone > 0f && gone < 1f)
                        Emit(hit + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, 0f), FxSprites.Dot, new Vector2(Random.Range(-60f, 60f), Random.Range(60f, 200f)), 0.5f, u * 0.2f, new Color(1f, 0.6f, 0.4f), new Color(0.8f, 0f, 0f, 0f), 40f, 0f, 40f);
                }
            });
        }

        // Shattered Illusion: the whole scene was only a reflection. Violet glass shimmers over the cards, cracks in jumps, and bursts, taking them with it.
        private IEnumerator GlassShow(Show s)
        {
            float u = s.H;
            Color violet = new Color(0.62f, 0.32f, 1f), lilac = new Color(0.92f, 0.82f, 1f);
            var halo = s.Prop(FxSprites.Dot, Color.clear, new Vector2(s.Half * 2f + u * 3f, u * 3.4f), s.C);
            halo.transform.SetAsFirstSibling();
            var holder = UIBuild.Rect("Pane", s.Root, Vector2.zero, s.C);
            var blow = new Vector2(Random.Range(-0.3f, 0.3f) * s.Half, Random.Range(-0.12f, 0.2f) * u);
            int seed = Random.Range(0, 9999);
            float Reach(float a) // a rough-edged slab, long enough for the whole row
            {
                float x = Mathf.Cos(a) / (s.Half + u * 0.75f), y = Mathf.Sin(a) / (u * 1.05f);
                return Mathf.Pow(x * x * x * x + y * y * y * y, -0.25f) * (0.86f + 0.3f * CodeCosmetics.Hash(Mathf.RoundToInt(a * 40f), seed));
            }
            var pane = GlassPane.Create(holder, blow, Reach, null, 24, seed, Mathf.Max(2f, u * 0.028f));
            var sheen = s.Prop(FxSprites.Dot, Color.clear, new Vector2(u * 0.35f, u * 2.6f), s.C);
            sheen.rectTransform.localEulerAngles = new Vector3(0f, 0f, -24f);
            AudioManager.PlayNote(12, 0.25f);
            yield return Act(s, 0.42f, t =>
            {
                pane.Pose(0f, -1f, Tween.EaseInOut(t));
                holder.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, t);
                halo.color = new Color(violet.r, violet.g, violet.b, 0.45f * t);
                sheen.rectTransform.anchoredPosition = s.C + new Vector2(Mathf.Lerp(-s.Half - u, s.Half + u, t), 0f);
                sheen.color = new Color(1f, 0.92f, 1f, 0.55f * Mathf.Sin(t * Mathf.PI));
                for (int i = 0; i < s.N; i++) // the cards waver, like a reflection in water
                {
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(Mathf.Sin(t * 14f + i * 1.3f) * u * 0.03f, 0f);
                    s.Cards[i].localScale = new Vector3(1f + 0.05f * Mathf.Sin(t * 17f + i), 1f, 1f);
                }
            });
            float from = 0f;
            foreach (float to in new[] { 0.34f, 0.62f, 1f }) // three cracks, each further than the last
            {
                if (s.Root == null) yield break;
                AudioManager.Play(Sfx.Crack, 0.35f + 0.35f * to);
                Flash(s.C + blow, new Color(lilac.r, lilac.g, lilac.b, 0.8f), u * (0.6f + to));
                Spray(s.C + blow, FxSprites.Shard, lilac, 5, u * 1.3f, u * 0.13f, 0.4f, -500f);
                float start = from;
                yield return Act(s, 0.2f, t =>
                {
                    pane.Pose(Mathf.Lerp(start, to, Mathf.Clamp01(t * 3.5f)), -1f, 1f);
                    holder.anchoredPosition = s.C + Random.insideUnitCircle * (u * 0.035f * (1f - t));
                });
                from = to;
            }
            yield return Act(s, 0.12f, _ => { }); // a breath of silence
            if (s.Root == null) yield break;
            holder.anchoredPosition = s.C;
            holder.SetAsLastSibling();
            AudioManager.Play(Sfx.Crack, 1f);
            AudioManager.Play(Sfx.Boom, 0.35f);
            Flash(s.C + blow, new Color(0.95f, 0.86f, 1f, 0.95f), s.Half * 2f + u * 2f);
            Ripple(s.C, new Color(0.78f, 0.5f, 1f, 0.95f));
            Ripple(s.C, new Color(1f, 0.62f, 0.95f, 0.7f), 0.1f);
            for (int i = 0; i < s.N; i++)
            {
                Break(s, i, 2, 3, u * 1.5f, 420f, 0.85f);
                Spray(s.Homes[i], FxSprites.Shard, Color.Lerp(violet, lilac, Random.value), 7, u * 2.8f, u * 0.24f, 0.85f, -520f);
            }
            yield return Act(s, 0.95f, t =>
            {
                pane.Pose(1f, t * GlassPane.Over, 1f);
                halo.color = new Color(violet.r, violet.g, violet.b, 0.6f * (1f - t));
            });
        }

        // Sanctuary: the cards drift up and turn into leaves.
        private IEnumerator LeafShow(Show s)
        {
            float u = s.H;
            AudioManager.PlayNote(0, 0.35f);
            AudioManager.PlayNote(7, 0.3f);
            yield return Act(s, 1.4f, t =>
            {
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, 0.22f * i / s.N, 0.75f + 0.22f * i / s.N), rise = Tween.EaseInOut(k);
                    s.Cards[i].anchoredPosition = s.Homes[i] + new Vector2(Mathf.Sin(k * 5f + i) * u * 0.12f * k, rise * u * 0.9f);
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(k * 6f + i) * 16f * Mathf.Clamp01(k * 4f));
                    s.Cards[i].localScale = new Vector3(Mathf.Cos(k * 7f) * 0.3f + 0.7f, 1f, 1f) * (1f - 0.4f * rise); // turning like a leaf, upwards
                    s.Fades[i].alpha = 1f - Part(k, 0.45f, 0.95f);
                    for (int n = 0; n < (k > 0.1f && k < 1f ? 2 : 0); n++) Spawn(s.Look, s.Cards[i].anchoredPosition + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, Random.Range(-0.5f, 0.5f) * u));
                }
            });
        }

        // Fire & Embers: a match is run along the row, and up it all goes.
        private IEnumerator MatchShow(Show s)
        {
            float u = s.H;
            Color edgeOf = s.Look.Edge;
            var flames = new List<Image>();
            for (int i = 0; i < s.N; i++) flames.Add(s.Prop(FxSprites.Dot, Clear(edgeOf), new Vector2(s.W * 1.5f, u * 0.42f), s.Homes[i]));
            var match = s.Prop(BurnArt.Match, Color.clear, Vector2.one * (u * 0.95f), s.C);
            match.rectTransform.pivot = new Vector2(0.5f, 0.75f);
            match.rectTransform.localEulerAngles = new Vector3(0f, 0f, 28f);
            yield return Act(s, 1.5f, t =>
            {
                float along = Part(t, 0.08f, 0.45f), away = Part(t, 0.45f, 0.6f);
                Vector2 tip = s.C + new Vector2(Mathf.Lerp(-s.Half - u * 0.3f, s.Half, along) + away * u * 0.6f, -u * (0.52f + 0.8f * away));
                match.rectTransform.anchoredPosition = tip;
                match.rectTransform.localScale = new Vector3(1f, 1f + 0.05f * Mathf.Sin(t * 90f), 1f);
                match.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 14f) * (1f - away));
                if (away < 1f) Spawn(s.Look, tip + new Vector2(0f, u * 0.15f));
                for (int i = 0; i < s.N; i++)
                {
                    float lit = 0.08f + 0.36f * (s.N > 1 ? i / (s.N - 1f) : 0.5f), k = Tween.EaseInOut(Part(t, lit, lit + 0.52f));
                    Crop(s, i, 0f, k);
                    float flicker = 0.8f + 0.25f * Mathf.Sin(t * 70f + i * 1.7f);
                    Vector2 edge = s.Homes[i] + new Vector2(0f, u * (k - 0.5f));
                    bool burning = k > 0f && k < 1f;
                    flames[i].rectTransform.anchoredPosition = edge;
                    flames[i].rectTransform.localScale = new Vector3(flicker, 0.8f + 0.4f * flicker, 1f);
                    flames[i].color = burning ? edgeOf : Clear(edgeOf);
                    if (!burning) continue;
                    Spawn(s.Look, edge + new Vector2(Random.Range(-0.5f, 0.5f) * s.W, 0f));
                    Emit(edge + new Vector2(Random.Range(-0.45f, 0.45f) * s.W, 0f), FxSprites.Dot, new Vector2(Random.Range(-20f, 20f), Random.Range(110f, 240f)), 0.4f, u * 0.3f, new Color(1f, 0.75f, 0.25f), new Color(0.95f, 0.2f, 0.03f, 0f), 60f, 0f, 50f);
                    if (Random.value < 0.3f) Emit(edge + new Vector2(Random.Range(-0.4f, 0.4f) * s.W, u * 0.2f), FxSprites.Puff, new Vector2(Random.Range(-20f, 20f), 130f), 0.8f, u * 0.4f, new Color(0.25f, 0.22f, 0.22f, 0.4f), new Color(0.3f, 0.3f, 0.3f, 0f), 20f, 30f, 30f);
                }
            });
        }
    }
}
