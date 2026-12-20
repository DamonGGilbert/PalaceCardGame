using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The menu's sparkle: drifting suits behind the buttons, twinkles on the title, bursts on presses and prizes, and coins that fly to your total.
    // Everything that moves sits on canvases of its own, so the menu itself isn't redrawn each frame.
    public sealed class MenuFx : MonoBehaviour
    {
        private sealed class Bit
        {
            public Image image;
            public Vector2 at, speed, from;
            public float age, life, size, spin, drag, fall, delay;
            public Color colour;
            public bool home;      // a coin on its way to the total
        }

        private const int MaxBits = 110;
        public static int CoinsSeen = -1; // the total last shown to the player, so coins won since then can be shown arriving
        private static MenuFx live;

        private readonly List<Bit> bits = new List<Bit>();
        private readonly Stack<Image> spare = new Stack<Image>();
        private RectTransform layer;
        private RectTransform title;       // twinkles appear over it
        private TextMeshProUGUI coins, menuCoins; // where coins fly to (the shop has its own total)
        private float nextTwinkle, coinSoundAt;
        private int countFrom, countTo, coinsDue, coinsIn;

        public static void Attach(RectTransform root, Transform menu, RectTransform title, TextMeshProUGUI coins)
        {
            var top = UIBuild.Stretch("MenuFx", root.parent);
            var canvas = top.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true; // over every pop-up
            canvas.sortingOrder = 40;
            live = top.gameObject.AddComponent<MenuFx>();
            live.layer = top;
            live.title = title;
            live.coins = live.menuCoins = coins;

            var back = UIBuild.Stretch("Drifting", menu);
            back.SetAsFirstSibling();
            UIBuild.OwnCanvas(back.gameObject);
            back.gameObject.AddComponent<MenuDrift>();
        }

        // Coins fly to this total from now on (null = the main menu's).
        public static void Target(TextMeshProUGUI total)
        {
            if (live != null) live.coins = total != null ? total : live.menuCoins;
        }

        // A slowly turning fan of light (behind the title, or the prize wheel when there's a spin waiting).
        public static GameObject Rays(Transform parent, Vector2 at, float size, Color colour)
        {
            var rays = UIBuild.Image("Rays", parent, FxSprites.Rays, colour, Vector2.one * size, at);
            UIBuild.OwnCanvas(rays.gameObject);
            rays.gameObject.AddComponent<SpinAround>().Speed = 12f;
            return rays.gameObject;
        }

        // A band of light that sweeps across a button now and then.
        public static void Shine(Button button) => button.gameObject.AddComponent<MenuShine>();

        // A little puff of gold where a button was pressed.
        public static void Tap(Transform at) => Prize(at, 7, 260f, 22f);

        // Sparkles flying out of something won.
        public static void Prize(Transform at, int count, float speed = 720f, float size = 40f)
        {
            if (live == null || at == null || !UIMotion.Enabled) return;
            Vector2 centre = live.layer.InverseTransformPoint(at.position);
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f, v = speed * Random.Range(0.35f, 1f);
                live.Add(i % 3 == 0 ? FxSprites.Star : FxSprites.Sparkle, centre, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v,
                    size * Random.Range(0.6f, 1.2f), Random.Range(0.45f, 0.9f), i % 4 == 0 ? Color.white : new Color(1f, Random.Range(0.72f, 0.92f), 0.35f), 3.2f, 260f);
            }
        }

        // Coins burst out, then fly to your total, which counts up as they land.
        public static void Coins(Transform from, int amount)
        {
            if (live == null || from == null || amount <= 0) return;
            if (!UIMotion.Enabled || live.coins == null) return;
            Vector2 centre = live.layer.InverseTransformPoint(from.position);
            int count = Mathf.Clamp(10 + amount / 50, 10, 36);
            AudioManager.Play(Sfx.Pop, 0.7f);
            CoroutineHost.Run(Amount(live.layer, centre, amount));
            CoinsSeen = live.countTo = Cosmetics.Coins;
            live.countFrom = Mathf.Max(0, live.countTo - amount);
            live.coinsDue = count;
            live.coinsIn = 0;
            live.ShowCount();
            foreach (Bit old in live.bits)
                if (!old.home && live.bits.Count + count > MaxBits) old.age = old.life; // coins come before sparkles
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                var bit = live.Add(BurnArt.BigCoin, centre, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(320f, 1500f), Random.Range(52f, 78f), 1.15f, Color.white, 4f, 0f);
                if (bit == null) { live.coinsDue--; continue; }
                bit.home = true;
                bit.delay = 0.5f + i * 0.045f;
                bit.life = bit.delay + 0.55f;
            }
        }

        // "+250", big and gold, where the coins came from.
        private static IEnumerator Amount(Transform layer, Vector2 at, int amount)
        {
            var shade = UIBuild.Image("Shade", layer, FxSprites.Dot, new Color(0f, 0f, 0f, 0.85f), new Vector2(900f, 360f), at); // dark behind it, so it stands out over the buttons
            shade.raycastTarget = false;
            var text = UIKit.Label(layer, "+" + Cosmetics.Amount(amount), 110f, new Vector2(900f, 150f), at, TextAlignmentOptions.Center, new Color(1f, 0.86f, 0.36f), true);
            text.outlineWidth = 0.22f;
            text.outlineColor = new Color32(70, 34, 4, 255);
            TextGleam.Add(text, 0f, 0.3f);
            yield return Tween.Run(1.5f, t =>
            {
                if (text == null) return;
                text.rectTransform.anchoredPosition = at + new Vector2(0f, 60f + 130f * t);
                text.transform.localScale = Vector3.one * UIMotion.BackOut(Mathf.Clamp01(t * 4.5f));
                text.alpha = Mathf.Clamp01((1f - t) * 3f);
                shade.rectTransform.anchoredPosition = text.rectTransform.anchoredPosition;
                shade.color = new Color(0f, 0f, 0f, 0.85f * text.alpha * Mathf.Clamp01(t * 8f));
            }, x => x);
            if (shade != null) Destroy(shade.gameObject);
            if (text != null) Destroy(text.gameObject);
        }

        private void ShowCount()
        {
            if (coins == null) return;
            float k = coinsDue <= 0 ? 1f : coinsIn / (float)coinsDue;
            coins.text = Loc.F("{0} coins", k >= 1f ? Cosmetics.Coins : Mathf.RoundToInt(Mathf.Lerp(countFrom, countTo, k)));
        }

        private Bit Add(Sprite sprite, Vector2 at, Vector2 speed, float size, float life, Color colour, float drag, float fall)
        {
            if (bits.Count >= MaxBits + (sprite == BurnArt.BigCoin ? 40 : 0)) return null;
            Image image = spare.Count > 0 ? spare.Pop() : UIBuild.Image("Bit", layer, null, Color.clear, Vector2.one, Vector2.zero);
            image.sprite = sprite;
            image.color = colour;
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.rectTransform.anchoredPosition = at;
            image.gameObject.SetActive(true);
            var bit = new Bit { image = image, at = at, speed = speed, size = size, life = life, colour = colour, drag = drag, fall = fall, spin = Random.Range(-200f, 200f) };
            bits.Add(bit);
            return bit;
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (UIMotion.Enabled && title != null && title.gameObject.activeInHierarchy && Time.unscaledTime > nextTwinkle)
            {
                nextTwinkle = Time.unscaledTime + Random.Range(0.18f, 0.5f);
                Vector3 spot = title.TransformPoint(new Vector3(Random.Range(-0.4f, 0.4f) * title.rect.width, Random.Range(-0.28f, 0.28f) * title.rect.height));
                var t = Add(FxSprites.Sparkle, layer.InverseTransformPoint(spot), Vector2.zero, Random.Range(26f, 56f), 0.7f, new Color(1f, 0.97f, 0.82f), 0f, 0f);
                if (t != null) t.spin = 60f;
            }

            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit b = bits[i];
                b.age += dt;
                if (b.age >= b.life)
                {
                    if (b.home) Landed();
                    b.image.gameObject.SetActive(false);
                    spare.Push(b.image);
                    bits.RemoveAt(i);
                    continue;
                }
                var rt = b.image.rectTransform;
                if (b.home && b.age > b.delay)
                {
                    float k = (b.age - b.delay) / (b.life - b.delay);
                    if (b.from == Vector2.zero) b.from = b.at;
                    Vector2 target = coins != null ? (Vector2)layer.InverseTransformPoint(coins.transform.TransformPoint(new Vector3(coins.rectTransform.rect.xMax - 60f, 0f))) : Vector2.zero;
                    rt.anchoredPosition = Vector2.Lerp(b.from, target, k * k);
                    rt.localScale = new Vector3(Mathf.Cos(b.age * 14f), 1f, 1f) * Mathf.Lerp(1f, 0.7f, k);
                    continue;
                }
                b.speed *= Mathf.Exp(-b.drag * dt);
                b.speed.y -= b.fall * dt;
                b.at += b.speed * dt;
                rt.anchoredPosition = b.at;
                if (b.home) { rt.localScale = new Vector3(Mathf.Cos(b.age * 14f), 1f, 1f); continue; }
                float life = b.age / b.life;
                rt.localScale = Vector3.one * Mathf.Sin(Mathf.Min(1f, life * 1.15f) * Mathf.PI);
                rt.localEulerAngles = new Vector3(0f, 0f, b.spin * b.age);
            }
        }

        private void Landed()
        {
            coinsIn++;
            ShowCount();
            if (coins != null) CoroutineHost.Run(Bump(coins.transform));
            bool last = coinsIn >= coinsDue;
            if (last && coins != null) { Prize(coins.transform, 24, 620f, 40f); Haptics.Buzz(); }
            if (!last && Time.unscaledTime < coinSoundAt) return;
            coinSoundAt = Time.unscaledTime + 0.05f;
            AudioManager.PlayCoin(coinsIn * 11 / Mathf.Max(1, coinsDue), last ? 0.95f : 0.5f); // climbs as they land
        }

        private static IEnumerator Bump(Transform t)
        {
            for (float s = 0f; s < 0.12f && t != null; s += Time.unscaledDeltaTime)
            {
                t.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(s / 0.12f * Mathf.PI));
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            if (live == this) live = null;
        }
    }
}
