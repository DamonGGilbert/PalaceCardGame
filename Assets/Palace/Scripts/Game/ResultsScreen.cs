using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // What the end of a game looks like: a podium for the first three, everyone else under it, and cards for the coins, level and challenges.
    public static class ResultsScreen
    {
        public sealed class Seat
        {
            public string Name;
            public Sprite Picture;                       // null: their initial
            public FrameSkin Frame;
            public bool Me, Last;
            public Action<Transform, Vector2> Friend;    // online: puts an "add friend" button (140 x 46) there
        }

        public const float LeftWidth = 780f, RightWidth = 820f, Gap = 20f, HeroHeight = 150f;
        private const float Space = 14f, Base = 500f; // the podium's foot, down from the top

        private static readonly Color Glass = new Color(0.062f, 0.070f, 0.115f, 1f), Sunken = new Color(1f, 1f, 1f, 0.07f);
        private static readonly Color Sun = new Color(1f, 0.80f, 0.32f), Sky = new Color(0.5f, 0.68f, 1f), Mint = new Color(0.36f, 0.88f, 0.74f), Mine = new Color(0.45f, 0.82f, 1f), Quiet = new Color(0.68f, 0.72f, 0.82f);

        public static float HeightFor(int players, bool online)
        {
            int rows = online && players > 3 ? (players - 3) / 2 + 1 : (Mathf.Max(0, players - 3) + 1) / 2; // online, last place has a row to itself
            return Mathf.Max(690f, Base + 18f + rows * 58f + 108f + (online ? 86f : 0f));
        }

        public static void Warm()
        {
            for (int i = 0; i < 3; i++) _ = BurnArt.PodiumBlock(i);
            _ = BurnArt.ChestOpen;
            _ = BurnArt.LevelRing;
        }

        // Dark glass with a thin bright edge.
        private static RectTransform Card(Transform parent, Vector2 size, Vector2 at, Color edge)
        {
            Image Rounded(string name, Transform under, Color c, Vector2 s, Vector2 p)
            {
                var img = UIBuild.Image(name, under, FxSprites.Bubble, c, s, p);
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 0.9f;
                return img;
            }
            edge.a = 0.55f;
            var rim = Rounded("Card", parent, edge, size, at);
            rim.raycastTarget = true;
            return Rounded("Glass", rim.transform, Glass, size - Vector2.one * 5f, Vector2.zero).rectTransform;
        }

        private static Image Pill(Transform parent, Color c, Vector2 size, Vector2 at)
        {
            var img = UIBuild.Image("Pill", parent, FxSprites.Bubble, c, size, at);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Mathf.Max(1f, 40f / size.y);
            return img;
        }

        private static void Heading(Transform card, string text, Vector2 at, float width, Color c)
        {
            var label = UIKit.Label(card, Loc.T(text).ToUpperInvariant(), 21f, new Vector2(width, 32f), at, TextAlignmentOptions.Left, c, true);
            label.characterSpacing = 6f;
        }

        private static void Portrait(Transform parent, Seat seat, float size, Vector2 at)
        {
            var disc = UIBuild.Image("Avatar", parent, UIKit.CircleSprite, new Color(0.24f, 0.26f, 0.36f), Vector2.one * size, at);
            if (seat.Picture != null) UIBuild.Image("Picture", disc.transform, seat.Picture, Color.white, Vector2.one * size, Vector2.zero);
            else UIKit.Label(disc.transform, string.IsNullOrEmpty(seat.Name) ? "?" : seat.Name.Substring(0, 1).ToUpperInvariant(), size * 0.5f, Vector2.one * size, Vector2.zero, TextAlignmentOptions.Center, Color.white, true);
            if (seat.Frame == null || !seat.Frame.HasRing) return;
            var ring = UIBuild.Image("Frame", parent, seat.Frame.Sprite, Color.white, Vector2.one * (size / AvatarFrames.Inner * 1.04f), at);
            FrameAnimator.Apply(ring, seat.Frame);
        }

        private static TextMeshProUGUI NameLabel(Transform parent, Seat seat, float letters, Vector2 size, Vector2 at, TextAlignmentOptions align, Color c)
        {
            var label = UIKit.Label(parent, seat.Name, letters, size, at, align, c, true);
            label.richText = false;
            return label;
        }

        private static void ShedheadTag(Transform parent, Vector2 at)
        {
            var tag = Pill(parent, new Color(0.86f, 0.2f, 0.24f), new Vector2(136f, 34f), at);
            UIKit.Label(tag.transform, "Shedhead!", 19f, new Vector2(124f, 32f), Vector2.zero, TextAlignmentOptions.Center, Color.white, true);
        }

        // The finishing order. Returns the card, for the buttons along its foot.
        public static RectTransform Podium(Transform area, float x, float height, string title, string subtitle, List<Seat> order, bool online)
        {
            var card = Card(area, new Vector2(LeftWidth, height), new Vector2(x, 0f), Sun);
            float top = height * 0.5f, foot = top - Base;
            var stage = UIBuild.Rect("Stage", card, new Vector2(LeftWidth - 10f, Base - 6f), new Vector2(0f, top - 6f - (Base - 6f) * 0.5f)); // everything on it rises from behind its foot
            stage.gameObject.AddComponent<RectMask2D>();
            float floor = -(Base - 6f) * 0.5f;
            UIBuild.Image("Glow", stage, FxSprites.Dot, new Color(1f, 0.62f, 0.2f, 0.34f), new Vector2(1000f, 620f), new Vector2(0f, floor + 230f));
            var rays = UIBuild.Image("Rays", stage, FxSprites.Rays, new Color(1f, 0.8f, 0.4f, 0.2f), Vector2.one * 980f, new Vector2(0f, floor + 250f));
            UIBuild.OwnCanvas(rays.gameObject);
            rays.gameObject.AddComponent<SpinAround>().Speed = 7f;

            var heading = UIKit.Label(card, title, 62f, new Vector2(LeftWidth - 60f, 80f), new Vector2(0f, top - 50f), TextAlignmentOptions.Center, Sun, true);
            heading.richText = false;
            heading.enableVertexGradient = true;
            heading.color = Color.white;
            heading.colorGradient = new VertexGradient(new Color(1f, 0.96f, 0.76f), new Color(1f, 0.96f, 0.76f), new Color(1f, 0.70f, 0.22f), new Color(1f, 0.70f, 0.22f));
            UIKit.Label(card, subtitle, 25f, new Vector2(LeftWidth - 60f, 36f), new Vector2(0f, top - 102f), TextAlignmentOptions.Center, Quiet);

            const float wide = 232f;
            var steps = new List<RectTransform>();
            RectTransform crown = null;
            for (int i = 0; i < Mathf.Min(3, order.Count); i++)
            {
                Seat seat = order[i];
                float tall = new[] { 178f, 134f, 104f }[i], face = new[] { 134f, 112f, 104f }[i], at = order.Count == 2 ? new[] { -0.5f, 0.5f }[i] * wide : new[] { 0f, -1f, 1f }[i] * (wide + 4f);
                var step = UIBuild.Rect("Step" + (i + 1), stage, new Vector2(wide, tall), new Vector2(at, floor + tall * 0.5f));
                steps.Add(step);
                if (seat.Me) UIBuild.Image("MyGlow", step, FxSprites.Dot, new Color(0.3f, 0.75f, 1f, 0.6f), Vector2.one * face * 2.1f, new Vector2(0f, tall * 0.5f + face * 0.55f));
                Portrait(step, seat, face, new Vector2(0f, tall * 0.5f + face * 0.62f));
                UIBuild.Image("Block", step, BurnArt.PodiumBlock(i), Color.white, new Vector2(wide, tall), Vector2.zero);
                NameLabel(step, seat, 27f, new Vector2(wide - 26f, 36f), new Vector2(0f, tall * 0.5f - 30f), TextAlignmentOptions.Center, new Color(0.13f, 0.08f, 0.04f));
                float room = tall - 52f;
                UIKit.Label(step, (i + 1).ToString(), room * 0.74f, new Vector2(wide, room), new Vector2(0f, -tall * 0.5f + room * 0.5f), TextAlignmentOptions.Center, new Color(0.16f, 0.09f, 0.03f, 0.62f), true);
                if (seat.Last) ShedheadTag(step, new Vector2(0f, tall * 0.5f + 8f));
                if (i == 0) crown = UIBuild.Image("Crown", step, BurnArt.GoldCrown, Color.white, Vector2.one * 88f, new Vector2(4f, tall * 0.5f + face * 1.18f + 8f)).rectTransform;
                seat.Friend?.Invoke(card, new Vector2(at, foot - 30f));
            }
            float first = foot - 18f - 29f - (online ? 46f : 0f);
            for (int i = 3; i < order.Count; i++)
            {
                Seat seat = order[i];
                bool alone = seat.Last && (online || (i - 3) % 2 == 0);
                int down = (i - 3) / 2 + (alone && (i - 3) % 2 == 1 ? 1 : 0);
                var row = Pill(card, seat.Me ? new Color(0.25f, 0.55f, 0.85f, 0.42f) : Sunken, new Vector2(alone ? 748f : 368f, 52f), new Vector2(alone ? 0f : (i - 3) % 2 == 0 ? -190f : 190f, first - down * 58f));
                float left = -row.rectTransform.sizeDelta.x * 0.5f, right = -left;
                UIKit.Label(row.transform, Loc.Ordinal(i + 1), 25f, new Vector2(62f, 40f), new Vector2(left + 44f, 0f), TextAlignmentOptions.Center, seat.Me ? Mine : Quiet, true);
                Portrait(row.transform, seat, 38f, new Vector2(left + 104f, 0f));
                bool button = seat.Friend != null;
                float end = right - (button ? 130f : 12f) - (seat.Last ? 142f : 0f), start = left + 138f;
                NameLabel(row.transform, seat, 25f, new Vector2(end - start, 40f), new Vector2((start + end) * 0.5f, 0f), TextAlignmentOptions.Left, seat.Me ? Mine : Color.white);
                if (seat.Last) ShedheadTag(row.transform, new Vector2(right - 80f - (button ? 122f : 0f), 0f));
                if (!button) continue;
                var small = UIBuild.Rect("Friend", row.transform, Vector2.zero, new Vector2(right - 66f, 0f));
                small.localScale = Vector3.one * 0.82f;
                seat.Friend(small, Vector2.zero);
            }
            if (UIMotion.Enabled) CoroutineHost.Run(Rise(steps, crown));
            return card;
        }

        // Third, then second, then first come up; the crown drops on last.
        private static IEnumerator Rise(List<RectTransform> steps, RectTransform crown)
        {
            var home = new List<Vector2>();
            foreach (var s in steps) { home.Add(s.anchoredPosition); s.anchoredPosition += new Vector2(0f, -400f); }
            Vector2 rest = crown.anchoredPosition;
            crown.localScale = Vector3.zero;
            for (int i = steps.Count - 1; i >= 0; i--)
            {
                int at = i;
                AudioManager.Play(Sfx.Pop, 0.35f);
                yield return Tween.Run(0.26f, t =>
                {
                    if (steps[at] != null) steps[at].anchoredPosition = home[at] + new Vector2(0f, -400f * (1f - t) + 26f * Mathf.Sin(t * Mathf.PI) * t);
                });
            }
            yield return Tween.Run(0.45f, t =>
            {
                if (crown == null) return;
                crown.localScale = new Vector3(1f + 0.18f * Mathf.Sin(t * 12f) * (1f - t), 1f - 0.18f * Mathf.Sin(t * 12f) * (1f - t), 1f);
                crown.anchoredPosition = rest + new Vector2(0f, 90f * (1f - Mathf.Min(1f, t * 1.6f)));
                crown.localEulerAngles = new Vector3(0f, 0f, 7f - 24f * (1f - t));
            }, x => x);
            for (float t = 0f; crown != null; t += Time.unscaledDeltaTime)
            {
                crown.localEulerAngles = new Vector3(0f, 0f, 7f * Mathf.Cos(t * 1.4f));
                yield return null;
            }
        }

        // Coins, where they came from, the level ring, today's challenges, and any other news.
        public static void Rewards(Transform area, float x, float height, int reward, List<(string text, int amount)> coins, Progress.Report report)
        {
            float top = height * 0.5f, half = (RightWidth - Space) * 0.5f;
            var hero = Card(area, new Vector2(RightWidth, HeroHeight), new Vector2(x, top - HeroHeight * 0.5f), Sun);
            var inside = UIBuild.Rect("Light", hero, new Vector2(RightWidth - 14f, HeroHeight - 14f), Vector2.zero);
            inside.gameObject.AddComponent<RectMask2D>();
            UIBuild.Image("Glow", inside, FxSprites.Dot, new Color(1f, 0.66f, 0.18f, 0.5f), new Vector2(620f, 420f), new Vector2(-310f, 0f));
            var rays = UIBuild.Image("Rays", inside, FxSprites.Rays, new Color(1f, 0.86f, 0.5f, 0.32f), Vector2.one * 460f, new Vector2(-310f, 0f));
            UIBuild.OwnCanvas(rays.gameObject);
            rays.gameObject.AddComponent<SpinAround>().Speed = 12f;
            var chest = UIBuild.Image("Chest", hero, BurnArt.ChestOpen, Color.white, Vector2.one * 146f, new Vector2(-310f, 2f));
            chest.gameObject.AddComponent<Pulse>().Amount = 0.05f;
            Heading(hero, "Coins earned", new Vector2(35f, 44f), 440f, Sun);
            var pour = UIBuild.Rect("Pour", hero, Vector2.zero, new Vector2(94f, -14f));
            pour.localScale = Vector3.one * 1.08f;
            CoinBling.Award(pour, Vector2.zero, reward, Cosmetics.Coins);

            var news = report.Lines;
            bool some = news.Count > 0;
            float newsHeight = news.Count == 1 ? 84f : news.Count <= 4 || height < 760f ? 124f : 180f;
            float tall = height - HeroHeight - Space - (some ? newsHeight + Space : 0f), y = top - HeroHeight - Space - tall * 0.5f, edge = tall * 0.5f;

            var from = Card(area, new Vector2(half, tall), new Vector2(x - (half + Space) * 0.5f, y), Sun);
            Heading(from, "How you earned it", new Vector2(0f, edge - 34f), half - 48f, Sun);
            float line = Mathf.Min(48f, (tall - 74f) / Mathf.Max(1, coins.Count));
            var rows = new List<CanvasGroup>();
            for (int i = 0; i < coins.Count; i++)
            {
                var row = Pill(from, i % 2 == 0 ? Sunken : Color.clear, new Vector2(half - 28f, line - 4f), new Vector2(0f, edge - 62f - line * (i + 0.5f)));
                float w = half - 28f;
                UIKit.Label(row.transform, coins[i].text, 22f, new Vector2(w - 128f, line - 6f), new Vector2(-48f, 0f), TextAlignmentOptions.Left, Color.white);
                UIKit.Label(row.transform, "+" + coins[i].amount, 25f, new Vector2(72f, line - 6f), new Vector2(w * 0.5f - 74f, 0f), TextAlignmentOptions.Right, Sun, true);
                UIBuild.Image("Coin", row.transform, BurnArt.BigCoin, Color.white, Vector2.one * 26f, new Vector2(w * 0.5f - 20f, 0f));
                rows.Add(row.gameObject.AddComponent<CanvasGroup>());
            }

            var level = Card(area, new Vector2(half, tall), new Vector2(x + (half + Space) * 0.5f, y), Sky);
            LevelPart(level, edge, half, report);
            Challenges(level, edge, half);

            if (some)
            {
                var extra = Card(area, new Vector2(RightWidth, newsHeight), new Vector2(x, -top + newsHeight * 0.5f), Mint);
                int count = Mathf.Min(6, news.Count), across = count == 1 ? 1 : 2, deep = (count + across - 1) / across;
                float w = (RightWidth - 40f) / across, h = (newsHeight - 22f) / deep;
                for (int i = 0; i < count; i++)
                {
                    bool wide = i == count - 1 && count % across != 0;
                    var at = new Vector2(across == 1 || wide ? 0f : (i % 2 - 0.5f) * w, (newsHeight - 22f) * 0.5f - h * (i / across + 0.5f));
                    float all = across == 1 || wide ? RightWidth - 40f : w;
                    var text = UIKit.Label(extra, news[i], 23f, new Vector2(all - 44f, h - 2f), at + new Vector2(14f, 0f), TextAlignmentOptions.Left, Color.white);
                    text.textWrappingMode = TextWrappingModes.Normal;
                    text.rectTransform.sizeDelta = new Vector2(all - 44f, h - 2f);
                    UIBuild.Image("Star", extra, FxSprites.Star, Mint, Vector2.one * 24f, at + new Vector2(-all * 0.5f + 14f, 0f));
                }
            }
            if (UIMotion.Enabled) CoroutineHost.Run(Appear(rows));
        }

        // The coins' reasons turn up one at a time, as the coins pour in.
        private static IEnumerator Appear(List<CanvasGroup> rows)
        {
            foreach (var row in rows) row.alpha = 0f;
            yield return new WaitForSecondsRealtime(0.3f);
            foreach (var row in rows)
                yield return Tween.Run(0.14f, t =>
                {
                    if (row == null) return;
                    row.alpha = t;
                    row.transform.localScale = Vector3.one * (0.92f + 0.08f * t);
                });
        }

        private static void LevelPart(RectTransform card, float edge, float half, Progress.Report report)
        {
            var middle = new Vector2(-half * 0.5f + 86f, edge - 86f);
            UIBuild.Image("Glow", card, FxSprites.Dot, new Color(0.35f, 0.5f, 1f, 0.35f), Vector2.one * 210f, middle);
            UIBuild.Image("RingBack", card, BurnArt.LevelRing, new Color(1f, 1f, 1f, 0.13f), Vector2.one * 128f, middle);
            var ring = UIBuild.Image("Ring", card, BurnArt.LevelRing, Sky, Vector2.one * 128f, middle);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = report.FractionBefore;
            var number = UIKit.Label(card, report.LevelBefore.ToString(), 44f, new Vector2(88f, 60f), middle, TextAlignmentOptions.Center, Color.white, true);

            Progress.LevelFor(Progress.TotalXp, out int into, out int needed);
            float x = 78f, w = half - 190f;
            Heading(card, "Level", new Vector2(x, edge - 34f), w, Sky);
            UIKit.Label(card, Loc.F("+{0} XP", report.Xp), 38f, new Vector2(w, 50f), new Vector2(x, edge - 70f), TextAlignmentOptions.Left, Color.white, true);
            UIKit.Label(card, Loc.F("{0} XP to level {1}", (needed - into).ToString("N0"), report.Level + 1), 21f, new Vector2(w, 30f), new Vector2(x, edge - 108f), TextAlignmentOptions.Left, Quiet);
            UIKit.Label(card, PrizeLine(report.Level + 1), 21f, new Vector2(w, 30f), new Vector2(x, edge - 136f), TextAlignmentOptions.Left, Sun);
            CoroutineHost.Run(Fill());

            IEnumerator Fill()
            {
                yield return new WaitForSecondsRealtime(0.5f);
                for (int level = report.LevelBefore; level <= report.Level; level++)
                {
                    float from = level == report.LevelBefore ? report.FractionBefore : 0f, to = level == report.Level ? report.Fraction : 1f;
                    yield return Tween.Run(0.8f, t => { if (ring != null) ring.fillAmount = Mathf.Lerp(from, to, t); });
                    if (level >= report.Level || number == null) continue;
                    number.text = (level + 1).ToString();
                    AudioManager.Play(Sfx.Win, 0.8f);
                    Haptics.Buzz();
                    CoroutineHost.Run(LevelBurst(card, number.transform));
                }
            }
        }

        // What the next level pays, and anything it unlocks.
        private static string PrizeLine(int next)
        {
            string coins = Cosmetics.Amount(Progress.LevelUpCoins(next) + LevelRewards.BonusCoins(next));
            var unlocks = LevelRewards.At(next);
            return unlocks.Count > 0 ? Loc.F("Prize: {0} + {1}", coins, LevelRewards.NameOf(unlocks[0])) : Loc.F("Level up prize: {0}", coins);
        }

        private static void Challenges(RectTransform card, float edge, float half)
        {
            UIBuild.Image("Rule", card, null, new Color(1f, 1f, 1f, 0.1f), new Vector2(half - 44f, 2f), new Vector2(0f, edge - 166f));
            int left = Progress.DailiesLeft;
            Color good = Color.Lerp(UIKit.Good, Color.white, 0.3f);
            Heading(card, left == 0 ? "All challenges done!" : "Daily challenges", new Vector2(0f, edge - 188f), half - 48f, left == 0 ? good : Sky);
            var dailies = Progress.Dailies;
            float line = Mathf.Min(78f, (edge * 2f - 216f) / Mathf.Max(1, dailies.Length)), wide = half - 48f;
            for (int i = 0; i < dailies.Length; i++)
            {
                bool done = Progress.DailyDone(i);
                int so = done ? dailies[i].Target : Mathf.Min(dailies[i].Target, Progress.DailyProgress(i));
                float y = edge - 208f - line * (i + 0.5f);
                UIKit.TickBox(card, 30f, new Vector2(-wide * 0.5f + 15f, y), done);
                float tall = Mathf.Clamp(line - 14f, 30f, 52f), low = y - Mathf.Min(24f, line * 0.5f - 6f); // room for two lines
                var text = UIKit.Label(card, dailies[i].Text, 20f, new Vector2(wide - 108f, tall), new Vector2(-12f, low + 4f + tall * 0.5f), TextAlignmentOptions.Left, done ? Quiet : Color.white);
                text.textWrappingMode = TextWrappingModes.Normal;
                UIKit.Label(card, "+" + dailies[i].Coins, 22f, new Vector2(64f, 30f), new Vector2(wide * 0.5f - 32f, y + 7f), TextAlignmentOptions.Right, done ? Quiet : Sun, true);
                float bar = wide - 42f, x = 21f;
                Pill(card, new Color(1f, 1f, 1f, 0.13f), new Vector2(bar, 7f), new Vector2(x, low));
                float full = bar * so / Mathf.Max(1, dailies[i].Target);
                if (full > 4f) Pill(card, done ? good : Sky, new Vector2(full, 7f), new Vector2(x - (bar - full) * 0.5f, low));
            }
        }

        // A new level: light fans out behind the number and stars fly.
        private static IEnumerator LevelBurst(Transform panel, Transform number)
        {
            Vector2 at = ((RectTransform)number).anchoredPosition;
            var rays = UIBuild.Image("Rays", panel, FxSprites.Rays, Color.clear, Vector2.one * 460f, at);
            rays.transform.SetSiblingIndex(0);
            var stars = new List<RectTransform>();
            for (int i = 0; i < 18; i++)
                stars.Add(UIBuild.Image("Star", panel, FxSprites.Star, i % 3 == 0 ? Color.white : Sun, Vector2.one * UnityEngine.Random.Range(26f, 48f), at).rectTransform);
            yield return Tween.Run(1.3f, t =>
            {
                if (rays == null || number == null) return;
                rays.color = new Color(1f, 0.82f, 0.35f, 0.6f * Mathf.Sin(Mathf.Min(1f, t * 1.4f) * Mathf.PI));
                rays.rectTransform.localEulerAngles = new Vector3(0f, 0f, t * 60f);
                number.localScale = Vector3.one * (1f + 0.5f * Mathf.Exp(-t * 7f));
                for (int i = 0; i < stars.Count; i++)
                {
                    float a = i / 18f * Mathf.PI * 2f, far = (i % 2 == 0 ? 260f : 160f) * (1f - Mathf.Pow(1f - t, 3f));
                    stars[i].anchoredPosition = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far;
                    stars[i].localScale = Vector3.one * (1f - t);
                    stars[i].localEulerAngles = new Vector3(0f, 0f, t * 260f);
                }
            }, x => x);
            if (rays != null) UnityEngine.Object.Destroy(rays.gameObject);
            foreach (var star in stars) if (star != null) UnityEngine.Object.Destroy(star.gameObject);
        }
    }
}
