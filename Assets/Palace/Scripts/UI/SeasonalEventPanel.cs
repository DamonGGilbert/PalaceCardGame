using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The seasonal event screen: the event's name and how long is left, a progress bar of games finished during the
    /// event, and the reward track (coins, banner, card back, frame, and a burn effect for the biggest events), each
    /// shown with its picture and ticked once earned. See <see cref="SeasonalEvents"/>.
    /// </summary>
    public sealed class SeasonalEventPanel : MonoBehaviour
    {
        public static SeasonalEventPanel Open(Transform parent)
        {
            var e = SeasonalEvents.Active;
            if (e == null) return null;
            var canvas = parent.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform : parent;
            var layer = UIKit.Layer(root, "SeasonalEvent", UIKit.Scrim);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<SeasonalEventPanel>();
            panel.Build(layer, e);
            return panel;
        }

        private void Build(RectTransform layer, SeasonalEvents.SeasonEvent e)
        {
            var box = UIKit.Panel(layer, new Vector2(1300f, 800f), Vector2.zero).transform;
            // A soft glow in the event's colour behind the title.
            var glow = UIBuild.Image("Glow", box, FxSprites.Dot, new Color(e.Accent.r, e.Accent.g, e.Accent.b, 0.35f), new Vector2(900f, 220f), new Vector2(0f, 320f));
            glow.raycastTarget = false;
            UIKit.Label(box, e.Name, 56f, new Vector2(1100f, 76f), new Vector2(0f, 330f), TextAlignmentOptions.Center, e.Accent, true);
            UIKit.Label(box, e.Tagline, 26f, new Vector2(1100f, 40f), new Vector2(0f, 270f), TextAlignmentOptions.Center, UIKit.Text);
            TimeSpan left = SeasonalEvents.TimeLeft(e);
            UIKit.Label(box, Loc.F("Ends in {0}d {1}h", Math.Max(0, left.Days), Math.Max(0, left.Hours)), 24f, new Vector2(600f, 36f), new Vector2(0f, 228f),
                TextAlignmentOptions.Center, UIKit.Muted, true);

            // Progress: games finished during the event, towards the last reward.
            int games = SeasonalEvents.GamesPlayed(e);
            int goal = e.Rewards[e.Rewards.Length - 1].Games;
            var track = UIBuild.Image("Track", box, FxSprites.Bubble, new Color(0f, 0f, 0f, 0.5f), new Vector2(1100f, 26f), new Vector2(0f, 180f));
            track.type = Image.Type.Sliced;
            track.pixelsPerUnitMultiplier = 3f;
            float frac = Mathf.Clamp01(games / (float)goal);
            if (frac > 0f)
            {
                var fill = UIBuild.Image("Fill", track.transform, FxSprites.Bubble, Color.Lerp(e.Accent, Color.white, 0.15f), new Vector2(1096f * frac, 22f), new Vector2(-548f + 548f * frac, 0f));
                fill.type = Image.Type.Sliced;
                fill.pixelsPerUnitMultiplier = 3f;
            }
            UIKit.Label(box, Loc.F("{0} games finished", games), 22f, new Vector2(600f, 32f), new Vector2(0f, 148f), TextAlignmentOptions.Center, UIKit.Text, true);

            // The reward track.
            int n = e.Rewards.Length;
            const float tileW = 220f, gap = 24f;
            float x0 = -((n - 1) * (tileW + gap)) * 0.5f;
            var next = SeasonalEvents.NextReward(e);
            for (int i = 0; i < n; i++)
                Tile(box, e, e.Rewards[i], new Vector2(x0 + i * (tileW + gap), -40f), tileW, e.Rewards[i] == next);

            var note = UIKit.Label(box, "Every game you finish counts, in any mode. Event rewards can't be bought, they're yours for good once earned, and the event comes back every year.",
                22f, new Vector2(1180f, 60f), new Vector2(0f, -258f), TextAlignmentOptions.Center, UIKit.Muted);
            note.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(box, "Close", new Vector2(260f, 76f), new Vector2(0f, -340f), () => Destroy(gameObject), false, 30f);
            StartCoroutine(UIMotion.Appear(box));
        }

        private static void Tile(Transform box, SeasonalEvents.SeasonEvent e, SeasonalEvents.Reward r, Vector2 pos, float w, bool isNext)
        {
            bool earned = SeasonalEvents.Earned(e, r);
            Color bg = earned ? new Color(0.3f, 0.42f, 0.25f, 0.95f) : isNext ? new Color(0.45f, 0.36f, 0.16f, 0.95f) : new Color(0f, 0f, 0f, 0.4f);
            var tile = UIKit.Panel(box, new Vector2(w, 300f), pos, bg);
            if (isNext) tile.gameObject.AddComponent<Pulse>().Amount = 0.04f;
            Transform t = tile.transform;
            UIKit.Label(t, r.Games == 1 ? Loc.T("1 game") : Loc.F("{0} games", r.Games), 24f, new Vector2(w - 20f, 34f), new Vector2(0f, 120f), TextAlignmentOptions.Center, e.Accent, true);

            CosmeticItem item = SeasonalEvents.Find(r);
            Sprite picture = null;
            Color tint = Color.white;
            Vector2 size = new Vector2(150f, 150f);
            switch (item)
            {
                case BackSkin back: picture = back.Back; size = new Vector2(104f, 146f); break;
                case BannerSkin banner: picture = banner.Plate; size = new Vector2(200f, 50f); break;
                case FrameSkin frame: picture = frame.Sprite; size = new Vector2(140f, 140f); break;
                case EffectSkin fx:
                {
                    var look = TableFx.Palette(fx.style);
                    picture = look.sprite;
                    tint = look.hot;
                    size = new Vector2(110f, 110f);
                    break;
                }
            }
            if (r.ItemId == null) { picture = FxSprites.Coin; tint = new Color(1f, 0.82f, 0.3f); size = new Vector2(100f, 100f); }
            if (item is FrameSkin)
            {
                var disc = UIBuild.Image("Picture", t, UIKit.CircleSprite, new Color(0.25f, 0.18f, 0.12f), new Vector2(104f, 104f), new Vector2(0f, 28f));
                disc.raycastTarget = false;
            }
            if (item is EffectSkin)
            {
                // dark effects (the bats) show against a pale moon; bright ones against the night
                var dark = UIBuild.Image("Back", t, UIKit.CircleSprite, (tint.r * 0.3f + tint.g * 0.59f + tint.b * 0.11f) < 0.35f ? new Color(0.92f, 0.9f, 0.78f) : new Color(0.08f, 0.06f, 0.1f), new Vector2(140f, 140f), new Vector2(0f, 28f));
                dark.raycastTarget = false;
            }
            if (picture != null)
            {
                var img = UIBuild.Image("Reward", t, picture, earned || isNext ? tint : new Color(tint.r * 0.55f, tint.g * 0.55f, tint.b * 0.55f, tint.a), size, new Vector2(0f, 28f));
                img.preserveAspect = true;
                img.raycastTarget = false;
                if (item is FrameSkin f) FrameAnimator.Apply(img, f);
                else if (item is BackSkin || item is BannerSkin) CosmeticAnimator.Apply(img, item); // the animated designs move here too
            }

            string name = r.ItemId == null ? Loc.F("{0} coins", r.Coins) : Loc.T(item != null ? item.displayName : r.ItemId);
            string kind = r.ItemId == null ? Loc.T("Welcome gift") : Loc.T(RewardBag.CategoryName(r.Category));
            if (kind.Length > 0) kind = char.ToUpper(kind[0]) + kind.Substring(1);
            UIKit.Label(t, name, 23f, new Vector2(w - 16f, 34f), new Vector2(0f, -76f), TextAlignmentOptions.Center, UIKit.Text, true);
            UIKit.Label(t, kind, 19f, new Vector2(w - 16f, 28f), new Vector2(0f, -104f), TextAlignmentOptions.Center, UIKit.Muted, false);
            if (earned)
            {
                var badge = UIBuild.Image("Earned", t, UIKit.CircleSprite, new Color(0.18f, 0.62f, 0.3f, 0.95f), new Vector2(44f, 44f), new Vector2(w * 0.5f - 28f, 122f));
                badge.raycastTarget = false;
                var shortArm = UIBuild.Image("Tick1", badge.transform, null, Color.white, new Vector2(6f, 14f), new Vector2(-6f, -3f));
                shortArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
                var longArm = UIBuild.Image("Tick2", badge.transform, null, Color.white, new Vector2(6f, 24f), new Vector2(5f, 2f));
                longArm.rectTransform.localEulerAngles = new Vector3(0f, 0f, -40f);
                shortArm.raycastTarget = longArm.raycastTarget = false;
            }
        }
    }
}
