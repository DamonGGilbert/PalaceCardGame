using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Shop section dressed as a little shopfront: striped awning, lit window and a price sign that swings in the breeze.
    public sealed class ShopFront : MonoBehaviour
    {
        private const float AwningHigh = 26f, Gust = 4.5f; // seconds between gusts
        private const int Stripes = 9;
        private static Sprite awningArt;

        private RectTransform awning, sign;
        private Image lamp;
        private TextMeshProUGUI price;
        private float began;

        public static ShopFront Build(Transform section, Vector2 size)
        {
            var frame = ShopLook.Box("Shopfront", section, new Color(0.96f, 0.76f, 0.34f), size, Vector2.zero, 16f);
            var wall = ShopLook.Box("Wall", frame.transform, new Color(0.42f, 0.11f, 0.08f), size - Vector2.one * 5f, Vector2.zero, 14f);
            wall.gameObject.AddComponent<Mask>();
            var front = frame.gameObject.AddComponent<ShopFront>();
            front.lamp = UIBuild.Image("Lamp", wall.transform, FxSprites.Dot, Color.clear, new Vector2(size.x * 1.25f, size.y * 2.1f), new Vector2(-10f, 4f));
            front.lamp.raycastTarget = false;

            float under = size.y * 0.5f + 7f - AwningHigh;
            front.sign = UIBuild.Rect("Sign", frame.transform, new Vector2(54f, 34f), new Vector2(size.x * 0.5f - 27f, under + 4f));
            front.sign.pivot = new Vector2(0.5f, 1f);
            foreach (float x in new[] { -15f, 15f })
                UIBuild.Image("Cord", front.sign, null, new Color(0.98f, 0.86f, 0.55f), new Vector2(2.5f, 12f), new Vector2(x, 11f)).raycastTarget = false;
            var board = ShopLook.Box("Board", front.sign, new Color(1f, 0.95f, 0.80f), new Vector2(54f, 25f), new Vector2(0f, -5f), 6f);
            front.price = UIBuild.Text("Label", board.transform, "", 18.5f, new Color(0.70f, 0.08f, 0.06f), new Vector2(54f, 25f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);

            float wide = size.x + 10f;
            front.awning = UIBuild.Image("Awning", frame.transform, Awning(wide), Color.white, new Vector2(wide, AwningHigh), new Vector2(0f, size.y * 0.5f + 7f)).rectTransform;
            front.awning.GetComponent<Image>().raycastTarget = false;
            front.awning.pivot = new Vector2(0.5f, 1f);
            frame.transform.SetAsFirstSibling(); // behind the word
            return front;
        }

        // Today's biggest discount goes on the sign. No deals left: no sign.
        public void Price(int percentOff)
        {
            sign.gameObject.SetActive(percentOff > 0);
            price.text = "-" + percentOff + "%";
        }

        private void OnEnable() => began = Time.unscaledTime - Gust + 0.6f; // the first gust comes soon after it appears

        private void LateUpdate()
        {
            float time = Time.unscaledTime - began, since = Mathf.Repeat(time, Gust);
            bool moves = UIMotion.Enabled;
            float push = moves && time > Gust ? Mathf.Exp(-1.15f * since) * Mathf.Sin(since * 6f) : 0f;
            sign.localEulerAngles = new Vector3(0f, 0f, push * 15f);
            awning.localScale = new Vector3(1f, 1f + push * 0.12f, 1f);
            lamp.color = new Color(1f, 0.66f, 0.22f, moves ? 0.5f + 0.12f * Mathf.Sin(time * 2.1f) : 0.5f);
        }

        // Red and cream stripes with a scalloped edge.
        private static Sprite Awning(float wide)
        {
            if (awningArt != null) return awningArt;
            const int size = 384;
            const float edge = 9f; // how deep the scallops hang
            return awningArt = AvatarArt.Make("shop_awning", (u, v) =>
            {
                float x = (u + 1f) * 0.5f * wide, down = (1f - v) * 0.5f * AwningHigh, each = wide / Stripes;
                int stripe = Mathf.Clamp((int)(x / each), 0, Stripes - 1);
                float across = (x - (stripe + 0.5f) * each) / (each * 0.5f); // -1 to 1 over one stripe
                float hem = AwningHigh - edge - 1f + edge * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across));
                var c = stripe % 2 == 0 ? new Color(0.88f, 0.17f, 0.14f) : new Color(1f, 0.95f, 0.84f);
                float light = 1.08f - 0.30f * down / AwningHigh - 0.10f * across * across;
                if (down < 3f) light *= 1.12f; // the rail along the top catches the light
                if (down > hem - 2.2f) light *= 0.74f;
                c = new Color(Mathf.Min(1f, c.r * light), Mathf.Min(1f, c.g * light), Mathf.Min(1f, c.b * light));
                c.a = Mathf.Clamp01((hem - down) * 2f + 0.5f) * Mathf.Clamp01(Mathf.Min(x, wide - x) * 2f);
                return c;
            }, size);
        }
    }
}
