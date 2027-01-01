using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The look of the Customise screen: flat rounded tiles, pills and tab strips in the player's menu colour.
    public static class ShopLook
    {
        public const float TileWidth = 350f, TileHeight = 294f;
        public static readonly Vector2 Stage = new Vector2(334f, 167f); // the picture at the top of a tile
        public const float StageY = 55.5f, StageScale = 334f / 300f;    // previews are built 300 x 150
        public const float ActionY = -115f;                             // the button along the foot

        private const float Radius = 48f;

        private static Color Theme(float bright, float alpha = 1f)
        {
            int chosen = MenuColours.Current;
            Color c = (chosen == 0 ? new Color(0.60f, 0.34f, 0.20f) : MenuColours.Swatches[chosen]) * bright; // wood, a little redder to match the grain
            c.a = alpha;
            return c;
        }

        public static Color TileColour => Theme(0.40f);
        public static Color StageColour => Theme(0.15f);
        public static Color StripColour => Theme(0.14f, 0.85f);
        public static Color PillColour => Theme(0.78f);
        public static Color GlowColour => Theme(0.9f, 0.45f);

        public static Color ButtonColour => Theme(0.66f);
        public static Color PlateColour => Theme(0.26f, 0.94f);

        private static Sprite solid, outline, corners, key;

        private const float KeyFace = 0.94f; // the grey of the face, before its colour goes on

        // A button: lit from above, with a fine dark outline and a thick lip along the bottom.
        private static Sprite KeyArt => key != null ? key : key = Rounded("shop_key", d => Mathf.Clamp01(0.5f - d), 11f);

        public static void Key(Image button, Color colour)
        {
            float high = button.rectTransform.sizeDelta.y;
            button.sprite = KeyArt;
            float lift = Mathf.Min(1f / KeyFace, 1f / Mathf.Max(0.01f, colour.maxColorComponent)); // all three together, or gold would turn green
            button.color = new Color(colour.r * lift, colour.g * lift, colour.b * lift, colour.a);
            button.type = Image.Type.Sliced;
            button.pixelsPerUnitMultiplier = Radius / Mathf.Clamp(high * 0.3f, 8f, 30f);
        }

        public static void Round(Image image, float radius)
        {
            image.sprite = Solid;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Radius / radius;
        }

        private static Sprite Solid => solid != null ? solid : solid = Rounded("shop_solid", d => Mathf.Clamp01(0.5f - d));
        private static Sprite Outline => outline != null ? outline : outline = Rounded("shop_outline", d => Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + 6.5f));

        // Everything outside a rounded box: laid over a square picture, it rounds the corners without a mask.
        private static Sprite Corners => corners != null ? corners : corners = Rounded("shop_corners", d => Mathf.Clamp01(0.5f + d));

        private static Sprite Rounded(string name, Func<float, float> alpha, float lip = 0f)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - Radius), 0f);
                    float qy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - Radius), 0f);
                    byte shade = 255;
                    if (lip > 0f) shade = KeyShade(x + 0.5f, y + 0.5f, qx, qy, size, lip);
                    pixels[y * size + x] = new Color32(shade, shade, shade, (byte)(alpha(Mathf.Sqrt(qx * qx + qy * qy) - Radius) * 255f));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            DrawnTextures.Track(tex); // restored if the phone wipes graphics memory
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * (Radius + 2f));
        }

        private static byte KeyShade(float x, float y, float qx, float qy, float size, float lip)
        {
            // The face stops a little above the bottom edge.
            float fy = y < size * 0.5f ? Mathf.Max(Radius - (y - lip), 0f) : qy;
            float face = Mathf.Sqrt(qx * qx + fy * fy) - Radius, edge = Mathf.Sqrt(qx * qx + qy * qy) - Radius;
            float up = Mathf.Clamp01((y - (size - Radius)) / Radius), down = Mathf.Clamp01((Radius + lip - y) / Radius);
            float shade = KeyFace + 0.06f * up * up - 0.12f * down * down;
            float rim = Mathf.Clamp01(face + 8f) * Mathf.Clamp01(-3.5f - face + 1f); // a bright line just inside the top
            shade = Mathf.Lerp(shade, 1f, rim * Mathf.Clamp01((y - size * 0.55f) / 20f) * 0.85f);
            shade = Mathf.Lerp(shade, 0.52f, Mathf.Clamp01(face + 0.5f));
            shade = Mathf.Lerp(shade, 0.30f, Mathf.Clamp01(edge + 3.5f) * 0.9f);
            return (byte)(shade * 255f);
        }

        private static Image Shape(string name, Transform parent, Sprite sprite, Color colour, Vector2 size, Vector2 at, float radius)
        {
            var img = UIBuild.Image(name, parent, sprite, colour, size, at);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Radius / radius;
            return img;
        }

        public static Image Box(string name, Transform parent, Color colour, Vector2 size, Vector2 at, float radius) => Shape(name, parent, Solid, colour, size, at, radius);

        // A tile. Its picture goes in the holder that comes back, laid out as 350 x 300 with the picture in the usual place.
        public static Transform Tile(Transform slot, out Transform holder, Color? edge = null)
        {
            var size = new Vector2(TileWidth, TileHeight);
            var tile = Box("Tile", slot, TileColour, size, Vector2.zero, 24f);
            tile.raycastTarget = true;
            if (edge.HasValue) Shape("Edge", tile.transform, Outline, edge.Value, size + Vector2.one * 4f, Vector2.zero, 26f);

            UIBuild.Image("Stage", tile.transform, null, StageColour, Stage, new Vector2(0f, StageY));
            UIBuild.Image("Light", tile.transform, FxSprites.Dot, GlowColour, new Vector2(320f, 165f), new Vector2(0f, StageY));
            holder = UIBuild.Rect("Picture", tile.transform, new Vector2(350f, 300f), new Vector2(0f, StageY - 50f * StageScale));
            holder.localScale = Vector3.one * StageScale;
            RoundCorners(tile.transform, Stage, new Vector2(0f, StageY), TileColour);
            return tile.transform;
        }

        public static void RoundCorners(Transform parent, Vector2 size, Vector2 at, Color around) => Shape("Corners", parent, Corners, around, size + Vector2.one * 2f, at, 18f);

        // Marks the tile you're trying on.
        public static GameObject PickedEdge(Transform tile) =>
            Shape("Picked", tile, Outline, Color.white, new Vector2(TileWidth + 10f, TileHeight + 10f), Vector2.zero, 29f).gameObject;

        // Makes the whole tile something to tap (its button still works on its own).
        public static void Tap(Transform tile, Action onClick)
        {
            var button = tile.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            tile.gameObject.AddComponent<ButtonBounce>();
            button.onClick.AddListener(() => onClick());
        }

        // The name, with the family it belongs to in smaller letters underneath.
        public static void Name(Transform tile, string name, string collection = null)
        {
            bool both = collection != null && collection != name;
            UIKit.Label(tile, name, 27f, new Vector2(326f, 36f), new Vector2(0f, both ? -47f : -59f), TextAlignmentOptions.Center, UIKit.Text, true);
            if (both) UIKit.Label(tile, collection, 20f, new Vector2(326f, 26f), new Vector2(0f, -74f), TextAlignmentOptions.Center, new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.72f));
        }

        // The dark plate a player's banner and name sit on, as at the table.
        public static void Badge(Transform parent, Vector2 size, Vector2 at)
        {
            Box("Badge edge", parent, new Color(1f, 1f, 1f, 0.16f), size + Vector2.one * 4f, at, 18f);
            Box("Badge", parent, new Color(0.075f, 0.055f, 0.045f), size, at, 17f);
        }

        // A small tag over the picture's top left corner.
        public static void Tag(Transform tile, string text, Color colour, Color ink)
        {
            var tag = Box("Tag", tile, colour, new Vector2(100f, 30f), Vector2.zero, 15f);
            var label = UIBuild.Text("Label", tag.transform, text, 19f, ink, new Vector2(220f, 30f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true);
            float width = label.preferredWidth + 26f;
            tag.rectTransform.sizeDelta = new Vector2(width, 30f);
            tag.rectTransform.anchoredPosition = new Vector2(-Stage.x * 0.5f + 8f + width * 0.5f, StageY + Stage.y * 0.5f - 23f);
        }

        // A small gold star in the same corner, for premium items. It leaves the picture clear.
        public static void Star(Transform tile)
        {
            var badge = UIBuild.Image("Premium", tile, UIKit.CircleSprite, UIKit.Gold, Vector2.one * 38f, new Vector2(-Stage.x * 0.5f + 27f, StageY + Stage.y * 0.5f - 27f));
            badge.raycastTarget = false;
            UIBuild.Image("Star", badge.transform, FxSprites.Star, UIKit.Ink, Vector2.one * 27f, Vector2.zero).raycastTarget = false;
        }

        // A flat, fully rounded button.
        public static Button Pill(Transform parent, string label, Vector2 size, Vector2 at, Action onClick, Color colour, Color ink, float font = 26f)
        {
            var button = UIKit.Button(parent, label, size, at, onClick, false, font);
            Paint(button, colour, ink);
            button.targetGraphic.raycastPadding = new Vector4(0f, -8f, 0f, -6f); // a little bigger to press than it looks
            return button;
        }

        private static void Paint(Button button, Color colour, Color ink)
        {
            var img = (Image)button.targetGraphic;
            img.sprite = Solid;
            img.pixelsPerUnitMultiplier = Radius / (img.rectTransform.sizeDelta.y * 0.5f);
            img.color = colour;
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.color = ink;
        }

        private static readonly Vector2 ActionSize = new Vector2(318f, 48f), ActionAt = new Vector2(0f, ActionY);

        // The line at the foot of a tile: a gold outline to wear something you own...
        public static Button Equip(Transform tile, Action onClick)
        {
            var button = Pill(tile, "Equip", ActionSize, ActionAt, onClick, Theme(0.24f), UIKit.Gold);
            Shape("Edge", button.transform, Outline, new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.6f), ActionSize, Vector2.zero, ActionSize.y * 0.5f);
            return button;
        }

        // ...a coin and the price to buy it, dimmed until you have enough...
        public static Button Price(Transform tile, int price, Action onClick, int was = 0)
        {
            bool enough = Cosmetics.Coins >= price;
            string amount = Cosmetics.Amount(price);
            if (was > 0) amount = "<color=#FFFFFF99><s>" + Cosmetics.Amount(was) + "</s></color>  " + amount;
            var button = Pill(tile, amount, ActionSize, ActionAt, onClick, enough ? PillColour : Theme(0.24f), enough ? Color.white : UIKit.Muted);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            var coin = UIBuild.Image("Coin", button.transform, GameArt.Coin, enough ? Color.white : new Color(1f, 1f, 1f, 0.55f),
                Vector2.one * 34f, new Vector2(-text.preferredWidth * 0.5f - 6f, 0f));
            coin.raycastTarget = false;
            return button;
        }

        // ...real money for the coin bags and Remove Ads...
        public static Button Main(Transform tile, string label, Action onClick) => Pill(tile, label, ActionSize, ActionAt, onClick, UIKit.Gold, UIKit.Ink, 27f);

        // ...or a line saying what's worn, or how to get it.
        public static void Worn(Transform tile, string text = "Equipped")
        {
            var label = Note(tile, text, UIKit.Gold, 26f);
            float left = -label.preferredWidth * 0.5f - 20f;
            Tick(tile, new Vector2(left, ActionAt.y), UIKit.Gold);
            label.rectTransform.anchoredPosition += new Vector2(12f, 0f);
        }

        public static TextMeshProUGUI Note(Transform tile, string text, Color colour, float font = 23f) =>
            UIKit.Label(tile, text, font, ActionSize, ActionAt, TextAlignmentOptions.Center, colour, true);

        private static void Tick(Transform parent, Vector2 at, Color colour)
        {
            var disc = UIBuild.Image("Tick", parent, UIKit.CircleSprite, colour, Vector2.one * 28f, at);
            var small = UIBuild.Image("Short", disc.transform, null, UIKit.Ink, new Vector2(3.6f, 8.5f), new Vector2(-4.5f, -2f));
            small.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            var big = UIBuild.Image("Long", disc.transform, null, UIKit.Ink, new Vector2(3.6f, 15f), new Vector2(2.6f, 0.4f));
            big.rectTransform.localEulerAngles = new Vector3(0f, 0f, -40f);
        }

        // The sections down the left, each with its picture, and a gold marker that glides to the chosen one.
        public static Button[] Rail(Transform parent, string[] names, Vector2 size, Vector2 at, Action<int> onChange)
        {
            var rail = Box("Sections", parent, StripColour, size, at, 30f);
            rail.raycastTarget = true;
            float high = (size.y - 12f) / names.Length;
            Marker(rail.transform, new Vector2(size.x - 12f, high - 4f), 24f);
            var buttons = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var button = Pill(rail.transform, names[i], new Vector2(size.x - 12f, high), new Vector2(0f, (names.Length - 1) * high * 0.5f - i * high), () => onChange(index), Color.clear, UIKit.Text, 25f);
                button.targetGraphic.raycastPadding = Vector4.zero;
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.alignment = TextAlignmentOptions.Left;
                label.rectTransform.sizeDelta = new Vector2(size.x - 94f, high);
                label.rectTransform.anchoredPosition = new Vector2(26f, 0f);
                UIBuild.Image("Icon", button.transform, ShopIcons.Get(i), UIKit.Text, Vector2.one * 34f, new Vector2(-size.x * 0.5f + 39f, 0f));
                buttons[i] = button;
            }
            Choose(buttons, 0);
            return buttons;
        }

        // The Shop section is violet, like the main menu's Shop button, until you're in it.
        public static void LightUp(Button section, bool on)
        {
            Transform violet = section.transform.Find("Violet");
            if (violet == null)
            {
                Vector2 size = ((RectTransform)section.transform).sizeDelta - new Vector2(0f, 4f);
                violet = Box("Violet", section.transform, ShopGlow.Violet, size, Vector2.zero, 24f).transform;
                violet.SetAsFirstSibling(); // behind the word
            }
            violet.gameObject.SetActive(on);
        }

        private static void Marker(Transform strip, Vector2 size, float radius) => Box("Marker", strip, UIKit.Gold, size, Vector2.zero, radius).gameObject.AddComponent<GlideTo>();

        // One dark strip of choices with a gold pill on the chosen one.
        public static Button[] Strip(Transform parent, string[] options, Vector2 size, Vector2 at, Action<int> onChange)
        {
            var strip = Box("Strip", parent, StripColour, size, at, size.y * 0.5f);
            strip.raycastTarget = true;
            var buttons = new Button[options.Length];
            float width = (size.x - 10f) / options.Length;
            Marker(strip.transform, new Vector2(width, size.y - 10f), size.y * 0.5f - 5f);
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                buttons[i] = Pill(strip.transform, options[i], new Vector2(width, size.y - 10f),
                    new Vector2((i - (options.Length - 1) * 0.5f) * width, 0f), () => onChange(index), Color.clear, UIKit.Text);
            }
            Choose(buttons, 0);
            return buttons;
        }

        public static void Choose(Button[] strip, int chosen)
        {
            for (int i = 0; i < strip.Length; i++)
            {
                Color ink = i == chosen ? UIKit.Ink : UIKit.Text;
                Paint(strip[i], Color.clear, ink);
                var icon = strip[i].transform.Find("Icon");
                if (icon != null) icon.GetComponent<Image>().color = ink;
            }
            strip[0].transform.parent.GetComponentInChildren<GlideTo>().Go(((RectTransform)strip[chosen].transform).anchoredPosition);
        }

        // A thin bar beside the list, so it's plain there's more below.
        public static RectTransform ScrollBar(ScrollRect scroll, Transform parent)
        {
            var track = Box("Scroll bar", parent, StripColour, new Vector2(10f, 100f), Vector2.zero, 5f);
            track.raycastTarget = true;
            track.raycastPadding = new Vector4(-14f, 0f, -14f, 0f);
            var handle = UIBuild.StretchImage("Handle", track.transform, Solid, new Color(UIKit.Gold.r, UIKit.Gold.g, UIKit.Gold.b, 0.7f));
            handle.type = Image.Type.Sliced;
            handle.pixelsPerUnitMultiplier = Radius / 5f;
            handle.raycastTarget = true;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return track.rectTransform;
        }
    }
}
