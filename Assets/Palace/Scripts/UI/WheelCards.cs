using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Every prize from Spin all, dealt face down like a pack of cards and turned over one after another. Tap to turn the rest over at once.
    // The prizes are already the player's, so closing the game here loses nothing.
    public sealed class WheelCards : MonoBehaviour
    {
        private const float CardW = 200f, CardH = 280f, Gap = 22f, AreaW = 1440f, AreaH = 540f, AreaY = 32f;

        private List<PrizeWheel.Result> won;
        private Action<CosmeticItem, Transform> draw;
        private RectTransform[] cards;
        private bool[] up;
        private TextMeshProUGUI hint, total;
        private Button done;
        private bool hurry;

        public static WheelCards Open(Transform parent, List<PrizeWheel.Result> won, Action<CosmeticItem, Transform> drawItem)
        {
            var layer = UIKit.Layer(parent, "WheelCards", UIKit.Scrim);
            UIKit.Bleed(layer);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<WheelCards>();
            panel.won = won;
            panel.draw = drawItem;
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            Transform box = UIKit.FullPanel(layer, new Vector2(1500f, 820f));
            UIKit.Label(box, "Your prizes", 54f, new Vector2(900f, 70f), new Vector2(0f, 368f), TextAlignmentOptions.Center, UIKit.Gold, true);
            hint = UIKit.Label(box, "Tap to turn them all over", 24f, new Vector2(1200f, 36f), new Vector2(0f, 322f), TextAlignmentOptions.Center, UIKit.Muted);
            total = UIKit.Label(box, "", 34f, new Vector2(1400f, 48f), new Vector2(0f, -274f), TextAlignmentOptions.Center, UIKit.Gold, true);
            done = UIKit.Button(box, "Done", new Vector2(320f, 84f), new Vector2(0f, -348f), () => Destroy(gameObject), true, 34f);
            done.gameObject.SetActive(false);

            // A tap anywhere turns the rest over.
            var touch = UIBuild.Image("Touch", box, null, Color.clear, new Vector2(3000f, 2000f), Vector2.zero);
            touch.raycastTarget = true;
            var tap = touch.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => hurry = true);
            touch.transform.SetAsFirstSibling();

            // As many in a row as makes the cards biggest.
            int n = won.Count, across = 1;
            float scale = 0f;
            for (int c = 1; c <= n; c++)
            {
                int r = (n + c - 1) / c;
                float s = Mathf.Min(1.15f, (AreaW + Gap) / c / (CardW + Gap), (AreaH + Gap) / r / (CardH + Gap));
                if (s > scale + 0.001f) { scale = s; across = c; }
            }
            int rows = (n + across - 1) / across;
            cards = new RectTransform[n];
            up = new bool[n];
            var places = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                int row = i / across, inRow = row == rows - 1 ? n - row * across : across;
                places[i] = new Vector2((i % across - (inRow - 1) * 0.5f) * (CardW + Gap) * scale, AreaY + ((rows - 1) * 0.5f - row) * (CardH + Gap) * scale);
                cards[i] = UIBuild.Rect("Prize card", box, new Vector2(CardW, CardH), places[i]);
                cards[i].localScale = Vector3.one * scale;
                DailyGamesPanel.Back(cards[i], Vector2.zero, CardW, CardH);
            }
            StartCoroutine(Play(places, scale));
        }

        private IEnumerator Play(Vector2[] places, float scale)
        {
            bool motion = UIMotion.Enabled;
            if (motion)
            {
                // Dealt from one pile in the middle.
                const float gap = 0.05f, fly = 0.3f;
                foreach (var c in cards) c.anchoredPosition = new Vector2(0f, AreaY);
                for (int i = 0; i < cards.Length; i++) cards[i].SetSiblingIndex(cards[0].parent.childCount - 1 - i); // the first card is on top of the pile
                int heard = 0;
                for (float t = 0f; t < gap * cards.Length + fly; t += Time.unscaledDeltaTime)
                {
                    for (int i = 0; i < cards.Length; i++)
                        cards[i].anchoredPosition = Vector2.Lerp(new Vector2(0f, AreaY), places[i], Tween.EaseOutCubic(Mathf.Clamp01((t - i * gap) / fly)));
                    int dealt = Mathf.Min(cards.Length, Mathf.FloorToInt(t / gap) + 1);
                    if (dealt > heard) { heard = dealt; AudioManager.Play(Sfx.CardDraw, 0.4f); }
                    yield return null;
                }
                for (int i = 0; i < cards.Length; i++) cards[i].anchoredPosition = places[i];
                yield return new WaitForSecondsRealtime(0.2f);
            }

            float wait = Mathf.Min(0.35f, 4f / cards.Length); // about four seconds however many there are
            for (int i = 0; i < cards.Length; i++)
            {
                StartCoroutine(Turn(i, scale, motion));
                for (float t = 0f; motion && !hurry && t < wait; t += Time.unscaledDeltaTime) yield return null;
            }
            yield return new WaitForSecondsRealtime(motion ? 0.45f : 0f);
            Totals();
        }

        private IEnumerator Turn(int i, float scale, bool motion)
        {
            if (!hurry || i == 0 || won[i].Item != null) AudioManager.Play(Sfx.CardDraw, 0.8f);
            const float half = 0.11f;
            for (float t = 0f; motion && t < half; t += Time.unscaledDeltaTime)
            {
                cards[i].localScale = new Vector3(Mathf.Cos(t / half * Mathf.PI * 0.5f), 1f, 1f) * scale;
                yield return null;
            }
            foreach (Transform c in cards[i]) Destroy(c.gameObject);
            Face(cards[i], won[i]);
            up[i] = true;
            bool special = won[i].Item != null || won[i].Won.Jackpot || won[i].Coins >= 500;
            if (special)
            {
                AudioManager.Play(Sfx.Win, 0.5f);
                Haptics.Buzz();
                MenuFx.Prize(cards[i], won[i].Won.Jackpot ? 50 : 18);
            }
            for (float t = 0f; motion && t < half * 1.6f; t += Time.unscaledDeltaTime)
            {
                float k = t / (half * 1.6f);
                cards[i].localScale = new Vector3(Mathf.Sin(k * Mathf.PI * 0.5f), 1f, 1f) * (scale * (1f + 0.08f * Mathf.Sin(k * Mathf.PI)));
                yield return null;
            }
            cards[i].localScale = Vector3.one * scale;
        }

        // One prize: a bright edge in the colour it had on the wheel, its picture, and what it is.
        private void Face(RectTransform card, PrizeWheel.Result r)
        {
            Color colour = PrizeWheel.SegmentColour(r.Wheel, r.Index);
            if (r.Item != null || r.Won.Jackpot)
            {
                var glow = UIBuild.Image("Glow", card, FxSprites.Dot, new Color(1f, 0.82f, 0.35f, 0.75f), new Vector2(CardW * 1.65f, CardH * 1.5f), Vector2.zero);
                glow.raycastTarget = false;
                glow.gameObject.AddComponent<Pulse>().Amount = 0.06f;
            }
            Sliced("Edge", card, r.Item != null ? UIKit.Gold : colour, new Vector2(CardW, CardH), Vector2.zero);
            Sliced("Inside", card, Color.Lerp(colour, new Color(0.05f, 0.04f, 0.08f), 0.72f), new Vector2(CardW - 14f, CardH - 14f), Vector2.zero);
            var light = UIBuild.Image("Light", card, FxSprites.Dot, new Color(colour.r, colour.g, colour.b, 0.55f), new Vector2(CardW - 20f, 180f), new Vector2(0f, 34f));
            light.raycastTarget = false;

            string big, small;
            var middle = new Vector2(0f, 34f);
            if (r.Item != null)
            {
                big = r.Item.displayName;
                string kind = RewardBag.CategoryName(ItemReveal.CategoryOf(r.Item));
                small = Loc.F("New {0}", Loc.T(kind));
                if (draw != null)
                {
                    // The shop picture is 300 x 150, drawn 50 above its middle; the narrow ones can be bigger.
                    var kindOf = ItemReveal.CategoryOf(r.Item);
                    float k = kindOf == CosmeticCategory.CardBack || kindOf == CosmeticCategory.Deck || kindOf == CosmeticCategory.Frame ? 1f : 0.56f;
                    var stage = UIBuild.Rect("Item", card, new Vector2(350f, 300f), middle + new Vector2(0f, -50f * k));
                    stage.localScale = Vector3.one * k;
                    draw(r.Item, stage);
                    foreach (var g in stage.GetComponentsInChildren<Graphic>()) g.raycastTarget = false; // the whole card is the button
                }
                var hit = UIBuild.Image("Tap", card, null, Color.clear, new Vector2(CardW, CardH), Vector2.zero);
                hit.raycastTarget = true;
                var button = hit.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => { if (done.gameObject.activeSelf) ItemReveal.Show(r.Item, transform); else hurry = true; });
            }
            else if (r.Xp > 0)
            {
                Picture(card, FxSprites.Sparkle, new Color(0.55f, 0.88f, 1f), middle, 116f);
                (big, small) = (r.Xp.ToString("N0"), "XP");
            }
            else if (r.Spins > 0)
            {
                var spin = UIBuild.Rect("Wheel", card, new Vector2(118f, 118f), middle).gameObject.AddComponent<RawImage>();
                spin.texture = PrizeWheelPanel.IconTexture();
                spin.raycastTarget = false;
                (big, small) = ("+" + r.Spins, Loc.T(r.Spins == 1 ? "spin" : "spins"));
            }
            else
            {
                int pile = r.Coins >= 500 ? 4 : r.Coins >= 100 ? 3 : r.Coins >= 25 ? 2 : 1;
                for (int i = 0; i < pile; i++)
                    Picture(card, BurnArt.BigCoin, Color.white, middle + new Vector2((i - (pile - 1) * 0.5f) * 26f, (i - (pile - 1) * 0.5f) * 16f), 92f);
                (big, small) = (r.Coins.ToString("N0"), r.Won.Jackpot ? Loc.T("JACKPOT") : Loc.T(r.Coins == 1 ? "coin" : "coins"));
            }

            var name = UIKit.Label(card, big, r.Item != null ? 27f : 44f, new Vector2(CardW - 26f, 56f), new Vector2(0f, -72f), TextAlignmentOptions.Center, Color.white, true);
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = name.fontSize;
            name.raycastTarget = false;
            var under = UIKit.Label(card, small, 21f, new Vector2(CardW - 34f, 30f), new Vector2(0f, -111f), TextAlignmentOptions.Center, UIKit.Gold, true);
            under.enableAutoSizing = true;
            under.fontSizeMin = 14f;
            under.fontSizeMax = 21f;
            under.raycastTarget = false;
        }

        private static void Sliced(string name, Transform parent, Color colour, Vector2 size, Vector2 at)
        {
            var img = UIBuild.Image(name, parent, FxSprites.Bubble, colour, size, at);
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
        }

        private static void Picture(Transform parent, Sprite sprite, Color colour, Vector2 at, float size) =>
            UIBuild.Image("Picture", parent, sprite, colour, new Vector2(size, size), at).raycastTarget = false;

        // Everything added up, once the last card is over.
        private void Totals()
        {
            int coins = won.Sum(r => r.Coins), xp = won.Sum(r => r.Xp), items = won.Count(r => r.Item != null);
            var parts = new List<string>();
            if (coins > 0) parts.Add(coins == 1 ? Loc.T("1 coin") : Loc.F("{0} coins", coins.ToString("N0")));
            if (xp > 0) parts.Add(Loc.F("{0} XP", xp.ToString("N0")));
            if (items > 0) parts.Add(items == 1 ? Loc.T("1 new item") : Loc.F("{0} new items", items));
            total.text = string.Join("     ", parts);
            string line = items > 0 ? Loc.T(items == 1 ? "Tap the new item to see it or equip it." : "Tap a new item to see it or equip it.") : "";
            if (won.Any(r => r.Spins > 0)) line = Loc.T("Extra spins you won have been used too.") + (line.Length > 0 ? "  " + line : "");
            if (PrizeWheel.SpinsAvailable > 0) line = Loc.F("Spins left: {0}", PrizeWheel.SpinsAvailable) + (items > 0 ? ".  " + Loc.T("Tap a new item to see it or equip it.") : "");
            hint.text = line;
            hint.color = UIKit.Text;
            done.gameObject.SetActive(true);
            StartCoroutine(UIMotion.PopIn(new[] { total.transform, done.transform }));
            if (coins > 0) MenuFx.Coins(total.transform, coins);
            AudioManager.Play(Sfx.Win, 0.7f);
        }

        // Testing only: tap the first new item. False if there isn't one.
        public bool TestTapItem()
        {
            var hit = GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == "Tap");
            if (hit != null) hit.onClick.Invoke();
            return hit != null;
        }
    }
}
