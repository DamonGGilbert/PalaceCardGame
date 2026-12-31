using System.Collections.Generic;
using System.Linq;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The dressing table beside the list: your own seat, table and cards, wearing whatever you tap.
    // Nothing is bought or equipped by trying it on.
    public partial class CustomiseMenu
    {
        private readonly Dictionary<CosmeticCategory, CosmeticItem> trying = new Dictionary<CosmeticCategory, CosmeticItem>();
        private int? tryingPicture;
        private CosmeticItem picked;    // the last item tapped: the buttons are about this one
        private int? pickedPicture;
        private GameObject dressing;
        private RectTransform lookArea, lookFoot;
        private Vector2 dressingSize;
        private string shownLook;
        private GameObject pickedEdge;
        private bool wholeSet; // a set was put on together: show its table, not its burn

        private const float FootHeight = 226f, HeadHeight = 62f;

        private void BuildDressing(Transform parent, Vector2 size, Vector2 at)
        {
            dressingSize = size;
            var panel = ShopLook.Box("Dressing table", parent, ShopLook.TileColour, size, at, 30f);
            panel.raycastTarget = true;
            dressing = panel.gameObject;
            var window = new Vector2(size.x - 24f, size.y - FootHeight - HeadHeight);
            lookArea = UIBuild.Rect("Look", panel.transform, window, new Vector2(0f, size.y * 0.5f - HeadHeight - window.y * 0.5f));
            lookFoot = UIBuild.Rect("Foot", panel.transform, new Vector2(size.x - 24f, FootHeight), new Vector2(0f, -size.y * 0.5f + FootHeight * 0.5f));
        }

        // Tapping a tile puts the item on.
        private void TryOn(CosmeticItem item, Transform tile)
        {
            trying[ItemReveal.CategoryOf(item)] = item;
            picked = item;
            pickedPicture = null;
            wholeSet = false;
            Tried(tile);
        }

        private void TryOnPicture(int index, Transform tile)
        {
            tryingPicture = index;
            pickedPicture = index;
            picked = null;
            Tried(tile);
        }

        private void Tried(Transform tile)
        {
            AudioManager.Play(Sfx.Select, 0.6f);
            MarkPicked(tile);
            ShowLook();
        }

        private void MarkPicked(Transform tile)
        {
            if (pickedEdge != null) Destroy(pickedEdge);
            pickedEdge = ShopLook.PickedEdge(tile);
        }

        private void TryNothing()
        {
            trying.Clear();
            tryingPicture = null;
            picked = null;
            pickedPicture = null;
            if (pickedEdge != null) Destroy(pickedEdge);
        }

        // The rest of the set an item belongs to, or null if it isn't part of one.
        private static List<CosmeticItem> SetOf(CosmeticItem item)
        {
            if (item == null || CosmeticLibrary.Instance == null) return null;
            foreach (var set in StrikeCollections.All)
            {
                string[] ids = { set.TableId, set.DeckId, set.BackId, set.BannerId, set.NameId, set.FrameId, set.BurnId, set.WinId };
                if (!ids.Contains(item.id)) continue;
                var found = new List<CosmeticItem>();
                foreach (CosmeticCategory c in System.Enum.GetValues(typeof(CosmeticCategory)))
                    found.AddRange(CosmeticLibrary.Instance.Items(c).Where(i => ids.Contains(i.id)));
                return found.Count > 1 ? found : null;
            }
            return null;
        }

        private static CosmeticItem Worn(CosmeticCategory c)
        {
            string id = Cosmetics.WornId(c);
            return CosmeticLibrary.Instance.Items(c).FirstOrDefault(i => i.id == id);
        }

        private T Look<T>(CosmeticCategory c) where T : CosmeticItem => (trying.TryGetValue(c, out var item) ? item : Worn(c)) as T;

        // Draws your look again if anything in it has changed, and the words and buttons under it.
        private void ShowLook()
        {
            if (dressing == null || CosmeticLibrary.Instance == null) return;
            foreach (var c in trying.Keys.ToList()) if (Cosmetics.IsEquipped(c, trying[c])) trying.Remove(c); // you're wearing it now
            if (tryingPicture == GameSettings.AvatarIfUnlocked) tryingPicture = null;

            bool playing = !wholeSet && (picked is EffectSkin || picked is CelebrationSkin);
            string look = string.Join(",", System.Enum.GetValues(typeof(CosmeticCategory)).Cast<CosmeticCategory>()
                .Where(c => c != CosmeticCategory.Effects && c != CosmeticCategory.Celebration).Select(c => Look<CosmeticItem>(c)?.id))
                + "," + (tryingPicture ?? GameSettings.AvatarIfUnlocked) + "," + (playing ? picked.id : "") + "," + GameSettings.PlayerName;
            if (look != shownLook)
            {
                shownLook = look;
                DrawLook(playing);
            }
            DrawFoot();
        }

        private void DrawLook(bool playing)
        {
            foreach (Transform child in lookArea) Destroy(child.gameObject);
            Vector2 size = lookArea.sizeDelta;
            var window = UIBuild.Image("Window", lookArea, null, ShopLook.StageColour, size, Vector2.zero);
            window.gameObject.AddComponent<RectMask2D>();
            UIBuild.Image("Light", window.transform, FxSprites.Dot, ShopLook.GlowColour, new Vector2(size.x * 1.3f, size.y * 1.1f), Vector2.zero);
            var room = UIBuild.Rect("Room", window.transform, new Vector2(440f, 540f), Vector2.zero);
            room.localScale = Vector3.one * Mathf.Min(size.x / 440f, size.y / 540f);
            float spare = Mathf.Max(0f, size.y / room.localScale.x - 540f) * 0.25f; // tall screens spread out a little

            DrawSeat(room, 184f + spare);

            // Your table, or the burn or win you tapped, playing.
            var middle = Placed(room, "Table", new Vector2(0f, 12f), 1.4f);
            BuildPreview(playing ? picked : Look<CosmeticItem>(CosmeticCategory.Table), middle);
            if (playing) ShopLook.RoundCorners(room, new Vector2(422f, 212f), new Vector2(0f, 12f), ShopLook.StageColour);

            // Your card back and your cards.
            float low = -188f - spare;
            BuildPreview(Look<CosmeticItem>(CosmeticCategory.CardBack), Placed(room, "Back", new Vector2(-128f, low), 0.9f));
            BuildPreview(Look<CosmeticItem>(CosmeticCategory.Deck), Placed(room, "Cards", new Vector2(66f, low + 4f), 1.05f));

            ShopLook.RoundCorners(lookArea, size, Vector2.zero, ShopLook.TileColour);
            var hit = UIBuild.StretchImage("See it big", lookArea, null, new Color(0f, 0f, 0f, 0.001f));
            hit.raycastTarget = true;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(SeeBig);
        }

        // A spot for a preview, which draws itself 50 above the middle of a 350 x 300 tile.
        private static Transform Placed(Transform room, string name, Vector2 at, float scale)
        {
            var spot = UIBuild.Rect(name, room, new Vector2(350f, 300f), at - new Vector2(0f, 50f * scale));
            spot.localScale = Vector3.one * scale;
            return spot;
        }

        // The badge you have in a game: picture and frame, banner, and your name underneath.
        private void DrawSeat(Transform room, float y)
        {
            ShopLook.Badge(room, new Vector2(368f, 112f), new Vector2(22f, y));
            Look<BannerSkin>(CosmeticCategory.Banner)?.ShowOn(UIBuild.Image("Banner", room, null, Color.white, new Vector2(256f, 64f), new Vector2(72f, y + 19f)));

            var font = Look<FontSkin>(CosmeticCategory.Font);
            var style = Look<NameStyle>(CosmeticCategory.NameStyle);
            bool styled = style != null && style.outlineWidth > 0f, ownFont = font != null && font.font != null;
            Color ink = styled ? style.face : new Color(1f, 0.95f, 0.84f);
            var name = UIBuild.Text("Name", room, GameSettings.PlayerName, 32f, ink, new Vector2(250f, 44f), new Vector2(72f, y - 35f),
                TextAlignmentOptions.Center, ownFont ? font.font : UIKit.Font, !ownFont, false);
            name.enableAutoSizing = true;
            name.fontSizeMin = 14f;
            name.fontSizeMax = 32f * (ownFont ? font.sizeScale : 1f);
            if (styled)
            {
                UIBuild.Outline(name, style.outlineWidth, style.outline);
            }

            wearingPicture = tryingPicture;
            try { BuildPreview(Look<CosmeticItem>(CosmeticCategory.Frame), Placed(room, "Portrait", new Vector2(-130f, y), 1f)); }
            finally { wearingPicture = null; }
        }

        private void DrawFoot()
        {
            foreach (Transform child in lookFoot) Destroy(child.gameObject);
            float wide = lookFoot.sizeDelta.x, half = (wide - 12f) * 0.5f;
            bool changed = trying.Count > 0 || tryingPicture.HasValue;

            // Over the window: what you're looking at, and a way back to what you're wearing.
            float head = lookFoot.sizeDelta.y * 0.5f + lookArea.sizeDelta.y + HeadHeight * 0.5f;
            UIKit.Label(lookFoot, changed ? "Trying it on" : "Your look", 28f, new Vector2(wide - 150f, 40f), new Vector2(-64f, head), TextAlignmentOptions.Left, UIKit.Gold, true);
            if (changed)
                ShopLook.Pill(lookFoot, "Reset", new Vector2(116f, 42f), new Vector2(wide * 0.5f - 62f, head), () =>
                {
                    TryNothing();
                    ShowLook();
                }, ShopLook.PillColour, Color.white, 23f);

            if (picked == null && !pickedPicture.HasValue)
            {
                UIKit.Label(lookFoot, "Tap anything to try it on", 28f, new Vector2(wide, 40f), new Vector2(0f, 36f), TextAlignmentOptions.Center, UIKit.Text, true);
                var hint = UIKit.Label(lookFoot, "Mix and match as you like. Nothing is bought until you say so.", 22f, new Vector2(wide - 20f, 70f), new Vector2(0f, -26f), TextAlignmentOptions.Center, UIKit.Muted);
                hint.textWrappingMode = TextWrappingModes.Normal;
                return;
            }

            string kind = pickedPicture.HasValue ? "Profile picture" : KindOf(picked);
            string title = pickedPicture.HasValue ? pickedPicture < 0 ? "Your initial" : AvatarArt.NameOf(pickedPicture.Value) : picked.displayName;
            UIKit.Label(lookFoot, title, 32f, new Vector2(wide - 10f, 42f), new Vector2(0f, 87f), TextAlignmentOptions.Center, UIKit.Text, true);
            UIKit.Label(lookFoot, kind, 21f, new Vector2(wide - 10f, 28f), new Vector2(0f, 55f), TextAlignmentOptions.Center, UIKit.Muted);

            // The same button as the tile's, bigger.
            var action = UIBuild.Rect("Action", lookFoot, Vector2.zero, Vector2.zero);
            float scale = Mathf.Min(1.28f, wide / 318f);
            action.localScale = Vector3.one * scale;
            action.anchoredPosition = new Vector2(0f, 2f - ShopLook.ActionY * scale);
            if (pickedPicture.HasValue)
            {
                PictureAction(action, pickedPicture.Value);
                return;
            }
            ItemAction(action, picked);

            var set = SetOf(picked);
            var row = new Vector2(set != null ? half : wide, 50f);
            ShopLook.Pill(lookFoot, "See it big", row, new Vector2(set != null ? -(half + 12f) * 0.5f : 0f, -70f), SeeBig, ShopLook.StageColour, Color.white, 24f);
            if (set == null) return;
            ShopLook.Pill(lookFoot, "Try the set", row, new Vector2((half + 12f) * 0.5f, -70f), () =>
            {
                WearSet(set);
                AudioManager.Play(Sfx.Select, 0.6f);
                ShowLook();
            }, ShopLook.StageColour, Color.white, 24f);
        }

        private void WearSet(List<CosmeticItem> set)
        {
            foreach (var piece in set) trying[ItemReveal.CategoryOf(piece)] = piece;
            wholeSet = true;
        }

        private void SeeBig()
        {
            AudioManager.Play(Sfx.Button, 0.7f);
            if (pickedPicture.HasValue) OpenPicturePrompt(pickedPicture.Value, false);
            else OpenChoice(picked ?? Look<CosmeticItem>(CosmeticCategory.Table));
        }

        // Testing only: as if its tile was tapped (tab 9 = pictures, by number). A price of 1 or more asks to buy it at that price.
        public void TestTap(CosmeticCategory c, string id, int price)
        {
            var item = (int)c == 9 ? null : CosmeticLibrary.Instance.Items(c).First(i => i.id == id);
            if (item == null) OpenPicturePrompt(int.Parse(id), false);
            else if (price > 0) OpenPreview(item, false, false, () => { }, price);
            else OpenChoice(item);
        }

        // Testing only: try this item on, and the rest of its set if asked.
        public string TestTryOn(CosmeticCategory c, string id, bool andSet)
        {
            var item = CosmeticLibrary.Instance.Items(c).FirstOrDefault(i => i.id == id);
            if (item == null) return "no such item";
            int coins = Cosmetics.Coins;
            string worn = Cosmetics.WornId(c);
            trying[c] = picked = item;
            if (andSet) WearSet(SetOf(item) ?? new List<CosmeticItem>());
            ShowLook();
            return coins == Cosmetics.Coins && worn == Cosmetics.WornId(c) ? "ok" : "WRONG: trying on changed something";
        }
    }
}
