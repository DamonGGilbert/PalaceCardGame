using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Coins that feel good to earn: a gold plate and a turning coin beside your total, and coins that pour into it with a climbing chime.
    // Only ever for coins you really have or have just been given.
    public sealed class CoinBling : MonoBehaviour
    {
        private TextMeshProUGUI label;
        private RectTransform plate, rim, coin, glint;
        private Image coinImage, glintImage;
        private float shownWidth = -1f, start;

        // Dresses a right-aligned "1,234 coins" label.
        public static void Dress(TextMeshProUGUI label)
        {
            var bling = label.gameObject.AddComponent<CoinBling>();
            bling.label = label;
            bling.start = Random.value * 3f;
            var rt = label.rectTransform;
            rt.anchoredPosition += new Vector2(rt.sizeDelta.x * (1f - rt.pivot.x), 0f);
            rt.pivot = new Vector2(1f, 0.5f); // it bumps from the right-hand end, so it stays on its plate
            RectTransform Part(string name, Sprite sprite, Color c, bool sliced)
            {
                var img = UIBuild.Image(name, rt.parent, sprite, c, Vector2.one * 60f, Vector2.zero);
                img.raycastTarget = false;
                if (sliced) img.type = Image.Type.Sliced;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = rt.anchorMin;
                img.transform.SetSiblingIndex(rt.GetSiblingIndex()); // behind the number
                return img.rectTransform;
            }
            bling.rim = Part("CoinRim", UIKit.PanelSprite, new Color(1f, 0.78f, 0.3f, 0.75f), true);
            bling.plate = Part("CoinPlate", UIKit.PanelSprite, new Color(0.16f, 0.10f, 0.03f, 0.96f), true);
            bling.coin = Part("Coin", BurnArt.BigCoin, Color.white, false);
            bling.coinImage = bling.coin.GetComponent<Image>();
            UIBuild.OwnCanvas(bling.coin.gameObject); // it turns every frame
            bling.glintImage = UIBuild.Image("Glint", bling.coin, FxSprites.Sparkle, Color.clear, Vector2.one * 46f, new Vector2(12f, 14f));
            bling.glint = bling.glintImage.rectTransform;
        }

        private void LateUpdate()
        {
            float width = label.preferredWidth;
            if (Mathf.Abs(width - shownWidth) > 1f)
            {
                shownWidth = width;
                var rt = label.rectTransform;
                float right = rt.anchoredPosition.x + rt.sizeDelta.x * (1f - rt.pivot.x), y = rt.anchoredPosition.y, all = width + 100f;
                Vector2 middle = new Vector2(right + 18f - all * 0.5f, y);
                plate.anchoredPosition = rim.anchoredPosition = middle;
                plate.sizeDelta = new Vector2(all, 62f);
                rim.sizeDelta = new Vector2(all + 6f, 68f);
                coin.anchoredPosition = new Vector2(right - width - 42f, y);
                coin.sizeDelta = Vector2.one * 58f;
            }
            if (!UIMotion.Enabled) return;
            // A quick turn every few seconds, with a glint as it comes round.
            float t = Mathf.Repeat(Time.unscaledTime + start, 3.2f), turn = Mathf.Clamp01(t / 0.9f);
            float c = Mathf.Cos(turn * Mathf.PI * 2f);
            coin.localScale = new Vector3(Mathf.Max(0.08f, Mathf.Abs(c)), 1f, 1f);
            coinImage.color = Color.Lerp(new Color(0.78f, 0.6f, 0.35f), Color.white, Mathf.Abs(c));
            float shine = Mathf.Clamp01(1f - Mathf.Abs(t - 1.05f) / 0.28f);
            glintImage.color = new Color(1f, 1f, 0.9f, shine);
            glint.localScale = Vector3.one * (0.4f + 0.8f * shine);
            glint.localEulerAngles = new Vector3(0f, 0f, t * 90f);
        }

        // After a game: the coins you earned burst out and pour in one by one, counting up as they land.
        public static void Award(Transform panel, Vector2 at, int amount, int total)
        {
            var row = UIBuild.Rect("Coins", panel, new Vector2(700f, 56f), at);
            var number = UIKit.Label(row, "+" + amount, 40f, new Vector2(200f, 56f), new Vector2(-95f, 0f), TextAlignmentOptions.Left, UIKit.Gold, true);
            UIKit.Label(row, Loc.F("you have {0}", Cosmetics.Amount(total)), 25f, new Vector2(300f, 44f), new Vector2(170f, -2f), TextAlignmentOptions.Left, UIKit.Muted);
            var glow = UIBuild.Image("Glow", row, FxSprites.Dot, new Color(1f, 0.75f, 0.25f, 0f), Vector2.one * 170f, new Vector2(-240f, 0f));
            var coin = UIBuild.Image("Coin", row, BurnArt.BigCoin, Color.white, Vector2.one * 56f, new Vector2(-240f, 0f));
            glow.raycastTarget = coin.raycastTarget = false;
            if (UIMotion.Enabled && amount > 0) CoroutineHost.Run(Pour(row, number, coin.rectTransform, glow, amount));
        }

        // A good play at the table: a coin, how many and what for, drifting up and fading.
        public static void Pop(Transform parent, Vector2 at, int amount, string what)
        {
            var row = UIBuild.Rect("PlayCoins", parent, new Vector2(460f, 48f), at);
            var group = row.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            var text = UIKit.Label(row, "<color=#FFD152>+" + amount + "</color>  " + what, 28f, new Vector2(400f, 46f), new Vector2(28f, 0f), TextAlignmentOptions.Left, Color.white, true);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            TextBacking.Add(text);
            var coin = UIBuild.Image("Coin", row, BurnArt.BigCoin, Color.white, Vector2.one * 48f, new Vector2(-204f, 0f));
            coin.raycastTarget = false;
            CoroutineHost.Run(Drift(row, group, coin.rectTransform, at));
        }

        private static IEnumerator Drift(RectTransform row, CanvasGroup group, RectTransform coin, Vector2 at)
        {
            const float lasts = 2.2f;
            for (float t = 0f; t < lasts; t += Time.unscaledDeltaTime)
            {
                if (row == null) yield break;
                group.alpha = Mathf.Clamp01(Mathf.Min(t / 0.15f, (lasts - t) / 0.5f));
                if (UIMotion.Enabled)
                {
                    row.anchoredPosition = at + new Vector2(0f, 26f * t / lasts);
                    coin.localScale = new Vector3(Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(Mathf.Min(t, 0.9f) / 0.9f * Mathf.PI * 2f))), 1f, 1f); // one full turn
                }
                yield return null;
            }
            if (row != null) Destroy(row.gameObject);
        }

        private static IEnumerator Pour(RectTransform row, TextMeshProUGUI number, RectTransform target, Image glow, int amount)
        {
            int count = Mathf.Clamp(amount / 4, 8, 22), landed = 0;
            number.text = "+0";
            yield return new WaitForSecondsRealtime(0.9f); // after the win jingle starts to fade
            if (row == null) yield break;
            row.SetAsLastSibling();
            Vector2 home = target.anchoredPosition;
            var coins = new List<(RectTransform rt, Vector2 burst, float go)>();
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0.1f, 0.9f) * Mathf.PI;
                var img = UIBuild.Image("Bit", row, BurnArt.BigCoin, Color.white, Vector2.one * Random.Range(40f, 56f), new Vector2(0f, -120f));
                img.raycastTarget = false;
                coins.Add((img.rectTransform, new Vector2(Mathf.Cos(a) * Random.Range(120f, 330f), Mathf.Sin(a) * Random.Range(40f, 190f) - 120f), 0.42f + i * 0.055f));
            }
            AudioManager.Play(Sfx.Pop, 0.6f);
            float time = 0f, lit = 0f;
            while (row != null && (landed < count || lit > 0.01f))
            {
                time += Time.unscaledDeltaTime;
                lit = Mathf.Max(0f, lit - Time.unscaledDeltaTime * 2.6f);
                for (int i = 0; i < count; i++)
                {
                    var (rt, burst, go) = coins[i];
                    if (rt == null) continue;
                    float outward = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / 0.4f), 3f), back = Mathf.Clamp01((time - go) / 0.34f);
                    rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(new Vector2(0f, -120f), burst, outward), home, back * back);
                    rt.localScale = new Vector3(Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(time * 9f + i))), 1f, 1f);
                    if (back < 1f) continue;
                    Destroy(rt.gameObject);
                    coins[i] = (null, burst, go);
                    landed++;
                    lit = 1f;
                    number.text = "+" + Mathf.RoundToInt(amount * landed / (float)count);
                    AudioManager.PlayCoin(landed * 11 / count, landed == count ? 0.9f : 0.5f);
                    if (landed == count) Haptics.Buzz();
                }
                target.localScale = Vector3.one * (1f + 0.28f * lit);
                number.transform.localScale = Vector3.one * (1f + 0.16f * lit);
                glow.color = new Color(1f, 0.75f, 0.25f, 0.75f * lit);
                yield return null;
            }
        }
    }
}
