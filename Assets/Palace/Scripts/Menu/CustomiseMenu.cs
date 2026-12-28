using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Customise screen: tabs for each category, a grid of items with previews, and Equip / Buy buttons. Coins are earned by finishing games.
    public class CustomiseMenu : MonoBehaviour
    {
        private static readonly string[] TabNames = { "Table", "Cards", "Card back", "Banner", "Name style", "Effects", "Font", "Win", "Frame", "Picture", "Shop" };
        private const int PictureTab = 9, ShopTab = 10; // tabs 0-8 match CosmeticCategory
        private bool pictureTab, shownPicture;
        private bool shopTab;

        private RectTransform root;
        private Action backToMain;
        private GameObject screen;
        private RectTransform grid, extras;
        private ScrollRect scroll;
        private GameObject restoreButton;
        private float contentHeight = 640f;
        private CosmeticCategory? shownCategory;
        private bool shownShop;

        private const float Columns = 4, ViewHeight = 630f;
        private float width = 1640f;      // the panel's width: as wide as the screen allows
        private float tileScale = 1f;     // tiles are drawn at 350 x 300 and scaled up to fill the width
        private float Scale => shopTab ? Mathf.Min(tileScale, 0.98f) : tileScale; // the shop: the deals and the coin bags both fit without scrolling
        private float CellWidth => 380f * (shopTab ? Mathf.Min(tileScale, 1.16f) : tileScale);
        private float RowHeight => 320f * Scale;

        // Tiles are only built near the part you can see, and the rest are hidden, so long tabs stay quick.
        private sealed class Slot
        {
            public GameObject go;
            public float y;                  // its middle, down from the top of the list
            public Action<Transform> build;  // null once built
        }
        private readonly List<Slot> slots = new List<Slot>();

        private void AddSlot(Vector2 pos, Action<Transform> build)
        {
            var rt = UIBuild.Rect("Slot", grid, new Vector2(350f, 300f), pos);
            rt.localScale = Vector3.one * Scale;
            rt.gameObject.SetActive(false);
            slots.Add(new Slot { go = rt.gameObject, y = contentHeight * 0.5f - pos.y, build = build });
        }

        private void ShowNearbySlots()
        {
            float top = grid.anchoredPosition.y, reach = RowHeight * 0.5f + 60f;
            foreach (var slot in slots)
            {
                if (slot.go == null) continue;
                bool near = slot.y + reach > top && slot.y - reach < top + ViewHeight;
                if (slot.go.activeSelf != near) slot.go.SetActive(near); // before building: text outlines need it switched on
                if (near && slot.build != null)
                {
                    var build = slot.build;
                    slot.build = null;
                    build(slot.go.transform);
                }
            }
        }

        private void LateUpdate()
        {
            if (screen != null && screen.activeInHierarchy) ShowNearbySlots();
        }

        private void ClearSlots()
        {
            slots.Clear();
            foreach (Transform child in grid) Destroy(child.gameObject);
            if (restoreButton != null) Destroy(restoreButton);
        }

        // Sizes the scrolling area for this many tiles (and jumps to the top on a new tab).
        private void LayoutGrid(int count)
        {
            int rows = Mathf.CeilToInt(count / Columns);
            contentHeight = Mathf.Max(ViewHeight, rows * RowHeight);
            grid.sizeDelta = new Vector2(width - 60f, contentHeight);
            bool newTab = shownShop != shopTab || shownPicture != pictureTab || shownCategory != category;
            shownPicture = pictureTab;
            shownShop = shopTab;
            shownCategory = category;
            if (newTab) grid.anchoredPosition = Vector2.zero;
        }

        private Vector2 SlotPosition(int i)
        {
            int col = i % (int)Columns, row = i / (int)Columns;
            return new Vector2((col - (Columns - 1) * 0.5f) * CellWidth, contentHeight * 0.5f - RowHeight * (row + 0.5f));
        }
        private TextMeshProUGUI coinsLabel, message;
        private TMP_InputField search;
        private string filter = "";
        private int shownCount;
        public int TestShownCount => shownCount; // testing only

        // Show everything, only what you own, or only what you could still buy (bottom left of the item tabs).
        private enum OwnedFilter { All, Owned, NotOwned }
        private OwnedFilter owned = OwnedFilter.All;
        private Button[] ownedButtons;
        private GameObject ownedBar;
        private CosmeticCategory category = CosmeticCategory.Table;

        public void Build(RectTransform menuRoot, CardTheme cards, Action onBack)
        {
            root = menuRoot;
            cardTheme = cards;
            backToMain = onBack;

            screen = UIBuild.Stretch("Customise", root).gameObject;
            width = FitScreen.WidthFor(980f, 1640f);
            tileScale = Mathf.Clamp((width - 60f) / 1530f, 1f, 1.32f);
            Transform p = UIKit.FullPanel(screen.transform, new Vector2(width, 980f));
            UIKit.Label(p, "Customise", 54f, new Vector2(800f, 80f), new Vector2(0f, 430f), TextAlignmentOptions.Center, UIKit.Gold, true);
            coinsLabel = UIKit.Label(p, "", 36f, new Vector2(460f, 60f), new Vector2(width * 0.5f - 280f, 430f), TextAlignmentOptions.Right, UIKit.Gold, true);
            CoinBling.Dress(coinsLabel);

            tabButtons = UIKit.Segmented(p, TabNames, 0, new Vector2(width - 60f, 74f), new Vector2(0f, 342f), i =>
            {
                shopTab = i == ShopTab;
                pictureTab = i == PictureTab;
                shopNote = null;
                if (!shopTab && !pictureTab) category = (CosmeticCategory)i;
                ClearSearch();
                // A fresh line for the new tab (the Picture and Shop tabs write their own), not the last tab's.
                message.text = owned == OwnedFilter.All ? TabMessage() : OwnedMessage();
                Refresh();
            });
            Shop.Changed += OnShopChanged;
            Shop.Message += OnShopMessage;

            // The item grid scrolls (there are lots of tables now); extras like "Restore purchases" sit outside it.
            extras = UIBuild.Rect("Items", p, new Vector2(width - 60f, ViewHeight), new Vector2(0f, -22f));
            var view = UIBuild.StretchImage("Viewport", extras, null, new Color(0f, 0f, 0f, 0.001f));
            view.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            grid = UIBuild.Rect("Content", view.transform, new Vector2(width - 60f, ViewHeight), Vector2.zero);
            grid.anchorMin = grid.anchorMax = new Vector2(0.5f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = grid;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;
            message = UIKit.Label(p, "", 26f, new Vector2(1500f, 40f), new Vector2(0f, -364f), TextAlignmentOptions.Center, UIKit.Muted);
            UIKit.Button(p, "Back", new Vector2(260f, 82f), new Vector2(0f, -433f), Leave);

            // Find an item by name (bottom right): the list narrows as you type.
            search = UIKit.Input(p, new Vector2(440f, 76f), new Vector2(width * 0.5f - 255f, -433f), "", "Search by name...", 30, null);
            search.onValueChanged.AddListener(typed =>
            {
                filter = typed == null ? "" : typed.Trim();
                Refresh();
                message.text = filter.Length == 0 ? TabMessage()
                    : shownCount == 0 ? Loc.F("Nothing called \"{0}\" here.", filter) : Loc.F("Found: {0}", shownCount);
            });
            UIKit.Button(search.transform, "X", new Vector2(62f, 62f), new Vector2(182f, 0f), () => search.text = "", false, 24f);

            // All / Owned / Not owned (bottom left), so it's easy to see what you have and what's left to get.
            ownedBar = UIBuild.Rect("Owned filter", p, new Vector2(570f, 76f), new Vector2(-width * 0.5f + 320f, -433f)).gameObject;
            ownedButtons = UIKit.Segmented(ownedBar.transform, new[] { "All items", "Owned", "Not owned" }, 0, new Vector2(570f, 76f), Vector2.zero, i =>
            {
                owned = (OwnedFilter)i;
                Refresh();
                message.text = OwnedMessage();
            });
            screen.SetActive(false);
        }

        private void Leave()
        {
            ClosePreview();
            screen.SetActive(false);
            ClearSlots();
            CoroutineHost.Run(TidyUp());
            backToMain();
        }

        // The tiles go at the end of this frame; then everything painted for them can go too.
        private static IEnumerator TidyUp()
        {
            yield return null;
            yield return null;
            DrawnArt.ReleaseUnused();
        }

        public void TestLeave() => Leave();

        private string TabMessage() => category == CosmeticCategory.Table && !shopTab && !pictureTab
            ? Loc.T("Your table also shows behind the main menu.")
            : Loc.T("Win games to earn coins: 1st place pays 50, and every finish earns something.");

        // Where an item sits in its tab: things you can buy first, then event rewards, then the country flags.
        private static int ShelfOf(CosmeticItem item) =>
            item.id.Contains("_flag_") ? 2 : item.storeOnly || SeasonalEvents.IsEventItem(item.id) ? 1 : 0;

        private bool ShowForOwnership(CosmeticItem item) =>
            owned == OwnedFilter.All || Cosmetics.Owns(item) == (owned == OwnedFilter.Owned);

        // The line under the grid after picking All / Owned / Not owned: how many of this tab's items you have.
        private string OwnedMessage()
        {
            var lib = CosmeticLibrary.Instance;
            if (lib == null || shopTab || pictureTab) return TabMessage();
            var all = lib.Items(category).ToList();
            int have = all.Count(Cosmetics.Owns);
            if (owned == OwnedFilter.Owned && have == 0) return Loc.T("You don't own any of these yet.");
            if (owned == OwnedFilter.NotOwned && have == all.Count) return Loc.T("You own everything here!");
            return Loc.F("You own {0} of {1} here.", have, all.Count);
        }

        private void ClearSearch()
        {
            filter = "";
            if (search != null) search.SetTextWithoutNotify("");
        }

        // True if the item's name (as shown, or in English) contains the search text.
        private bool Matches(CosmeticItem item)
        {
            if (filter.Length == 0) return true;
            const StringComparison any = StringComparison.OrdinalIgnoreCase;
            string name = item.displayName ?? "";
            return name.IndexOf(filter, any) >= 0 || Loc.T(name).IndexOf(filter, any) >= 0;
        }

        // Open straight on the Shop tab (e.g. from a "get coins" prompt).
        public void OpenShop()
        {
            screen.SetActive(true);
            shopTab = true;
            pictureTab = false;
            shopNote = null;
            Refresh();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f; // always from the top: today's deals
        }

        // Open on what you own, to choose items for your player card.
        public void OpenOwned()
        {
            Open();
            shopTab = pictureTab = false;
            owned = OwnedFilter.Owned;
            ClearSearch();
            Refresh();
            message.text = Loc.T("Tap an item's picture, then Show off, to put it on your player card.");
        }

        // Open on the Picture tab (from the profile picture on the main menu).
        public void OpenPictures()
        {
            screen.SetActive(true);
            shopTab = false;
            pictureTab = true;
            Refresh();
        }

        // TESTING ONLY (menu screenshots): show a category scrolled to a point (1 = top, 0 = bottom).
        public void TestShowPictures(float scrollTo)
        {
            screen.SetActive(true);
            shopTab = false;
            pictureTab = true;
            Refresh();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = scrollTo;
        }

        // Testing only: scroll the Shop tab (1 = top, 0 = bottom).
        public void TestScrollShop(float to)
        {
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = to;
        }

        // Testing only: type into the search box (empty clears it).
        public void TestSearch(CosmeticCategory c, string text)
        {
            TestShow(c, 1f);
            search.text = text;
        }

        // Testing only: open the big preview of the n-th item in a category (null to close it).
        public string TestIdFilter;

        // Testing only: the All / Owned / Not owned filter (0, 1, 2).
        public void TestOwnedFilter(int f) { owned = (OwnedFilter)f; Refresh(); message.text = OwnedMessage(); }

        // Testing only: open the big preview of the item with this id.
        public void TestPreviewId(CosmeticCategory c, string id)
        {
            var item = CosmeticLibrary.Instance?.Items(c).FirstOrDefault(x => x.id == id);
            if (item != null) OpenPreview(item);
        }

        public void TestPreview(CosmeticCategory c, int n)
        {
            if (n < 0) { ClosePreview(); return; }
            var lib = CosmeticLibrary.Instance;
            var items = lib != null ? lib.Items(c).ToList() : null;
            if (items == null || items.Count == 0) return;
            OpenPreview(items[Mathf.Min(n, items.Count - 1)]);
        }

        public void TestShow(CosmeticCategory c, float scrollTo)
        {
            screen.SetActive(true);
            shopTab = false;
            pictureTab = false;
            category = c;
            Refresh();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = scrollTo;
        }

        public void Open()
        {
            screen.SetActive(true);
            message.text = Loc.T("Win games to earn coins: 1st place pays 50, and every finish earns something.");
            shownCoins = -1; // what you won elsewhere has been shown already
            Refresh();
        }

        private Button[] tabButtons;
        private int shownCoins = -1;

        private void Refresh()
        {
            coinsLabel.text = Loc.F("{0} coins", Cosmetics.Coins);
            MenuFx.Target(coinsLabel);
            int gained = shownCoins < 0 ? 0 : Cosmetics.Coins - shownCoins;
            shownCoins = Cosmetics.Coins;
            if (gained > 0 && screen.activeInHierarchy) MenuFx.Coins(screen.transform, gained); // a coin bag or the daily bonus: watch them arrive
            // Light the tab that's showing (opening straight on the Shop or Picture tab doesn't press a tab button).
            int tab = shopTab ? ShopTab : pictureTab ? PictureTab : (int)category;
            if (tabButtons != null)
                for (int b = 0; b < tabButtons.Length; b++) UIKit.SetButtonStyle(tabButtons[b], b == tab);
            ClearSlots();
            bool newTab = shownShop != shopTab || shownPicture != pictureTab || shownCategory != category;
            if (newTab) CoroutineHost.Run(TidyUp()); // the last tab's pictures
            search.gameObject.SetActive(false); // only the item tabs have a search box
            if (ownedBar != null) ownedBar.SetActive(false);
            if (shopTab)
            {
                BuildShop();
                ShowNearbySlots();
                return;
            }
            if (pictureTab)
            {
                BuildPictures();
                ShowNearbySlots();
                return;
            }

            var lib = CosmeticLibrary.Instance;
            if (lib == null)
            {
                message.text = Loc.T("Run Palace > Setup > Run Full Setup to create the cosmetics.");
                return;
            }

            search.gameObject.SetActive(true);
            if (ownedBar != null) ownedBar.SetActive(true);
            if (ownedButtons != null)
                for (int b = 0; b < ownedButtons.Length; b++) UIKit.SetButtonStyle(ownedButtons[b], b == (int)owned);
            var items = lib.Items(category).Where(Matches).Where(ShowForOwnership).Where(x => TestIdFilter == null || x.id.Contains(TestIdFilter))
                .OrderBy(ShelfOf).ThenBy(Cosmetics.PriceOf).ToList(); // the same price keeps the usual order
            LayoutGrid(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                AddSlot(SlotPosition(i), slot => BuildTile(item, slot));
            }
            shownCount = items.Count;
            ShowNearbySlots();
        }

        // profile pictures

        // Your initial, then every picture. Locked ones show the level that unlocks them.
        private void BuildPictures()
        {
            int chosen = GameSettings.AvatarIfUnlocked;
            int level = Progress.Level;
            // In the order they unlock (pictures added later fill in between the earlier levels).
            var order = new List<int> { -1 };
            order.AddRange(Enumerable.Range(0, AvatarArt.Count).OrderBy(n => AvatarArt.Pictures[n].level).ThenBy(n => n));
            order.AddRange(Enumerable.Range(Secrets.FirstPicture, Secrets.Count).Where(AvatarArt.Unlocked)); // characters' pictures you already have
            LayoutGrid(order.Count);
            foreach (int i in order)
            {
                int index = i;
                AddSlot(SlotPosition(order.IndexOf(i)), slot => BuildPicture(slot, index, chosen));
            }
            message.text = Loc.F("You're level {0}. Play games to level up and unlock more pictures.", level);
        }

        private void BuildPicture(Transform slot, int i, int chosen)
        {
            int index = i;
            bool unlocked = i < 0 || AvatarArt.Unlocked(i);
            bool using_ = chosen == i;
            var tile = UIKit.Panel(slot, new Vector2(350f, 300f), Vector2.zero,
                using_ ? new Color(1f, 0.92f, 0.7f, 1f) : new Color(0.75f, 0.72f, 0.68f, 1f));
            Transform t = tile.transform;

            if (i < 0)
            {
                // The default: the first letter of your name on your seat colour.
                var circle = UIBuild.Image("Initial", t, UIKit.CircleSprite, new Color(0.75f, 0.32f, 0.25f), new Vector2(150f, 150f), new Vector2(0f, 40f));
                string initial = string.IsNullOrEmpty(GameSettings.PlayerName) ? "?" : GameSettings.PlayerName.Substring(0, 1).ToUpperInvariant();
                UIBuild.Text("Letter", circle.transform, initial, 80f, Color.white, new Vector2(150f, 150f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            }
            else
            {
                var img = UIBuild.Image("Picture", t, AvatarArt.Get(i), unlocked ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.9f), new Vector2(150f, 150f), new Vector2(0f, 40f));
                img.preserveAspect = true;
            }

            string name = i < 0 ? "Your initial" : AvatarArt.NameOf(i);
            UIKit.Label(t, name, 26f, new Vector2(330f, 40f), new Vector2(0f, -60f), TextAlignmentOptions.Center, UIKit.Text, true);
            if (using_)
                UIKit.Label(t, "Equipped", 26f, new Vector2(300f, 56f), new Vector2(0f, -112f), TextAlignmentOptions.Center, UIKit.Gold, true);
            else if (unlocked)
                UIKit.Button(t, "Equip", new Vector2(220f, 60f), new Vector2(0f, -112f), () =>
                {
                    Cosmetics.EquipPicture(index);
                    AudioManager.Play(Sfx.Select, 0.7f);
                    Refresh();
                }, true, 26f);
            else
                UIKit.Label(t, Loc.F("Unlocks at level {0}", AvatarArt.Pictures[i].level), 24f, new Vector2(320f, 56f), new Vector2(0f, -112f),
                    TextAlignmentOptions.Center, UIKit.Muted, true);
        }

        private void BuildTile(CosmeticItem item, Transform slot)
        {
            bool owned = Cosmetics.Owns(item);
            bool equipped = Cosmetics.IsEquipped(category, item);

            if (item.premium)
            {
                // Animated items and the sets they belong to: a gold glow behind the tile.
                var glow = UIBuild.Image("PremiumGlow", slot, UIKit.PanelSprite, new Color(1f, 0.78f, 0.3f, 0.9f), new Vector2(366f, 316f), Vector2.zero);
                glow.type = Image.Type.Sliced;
            }
            var tile = UIKit.Panel(slot, new Vector2(350f, 300f), Vector2.zero, equipped ? new Color(1f, 0.92f, 0.7f, 1f) : new Color(0.75f, 0.72f, 0.68f, 1f));
            Transform t = tile.transform;
            BuildPreview(item, t);
            AddPreviewTap(item, t);
            if (item.premium)
            {
                // ...and a PREMIUM ribbon across the top corner.
                var ribbon = UIBuild.Image("Premium", t, UIKit.PrimarySprite != null ? UIKit.PrimarySprite : UIKit.PanelSprite,
                    UIKit.PrimarySprite != null ? Color.white : UIKit.Gold, new Vector2(150f, 36f), new Vector2(-92f, 128f));
                ribbon.type = Image.Type.Sliced;
                UIBuild.Text("Label", ribbon.transform, item.storeOnly ? Loc.F("LEVEL {0}", LevelRewards.LevelOf(item.id)) : "PREMIUM", 20f, UIKit.Ink, new Vector2(140f, 32f), Vector2.zero,
                    TextAlignmentOptions.Center, UIKit.Font, true);
            }

            UIKit.Label(t, item.displayName, 26f, new Vector2(330f, 40f), new Vector2(0f, -60f), TextAlignmentOptions.Center, UIKit.Text, true);

            if (equipped)
            {
                UIKit.Label(t, "Equipped", 26f, new Vector2(300f, 56f), new Vector2(0f, -112f), TextAlignmentOptions.Center, UIKit.Gold, true);
            }
            else if (owned)
            {
                UIKit.Button(t, "Equip", new Vector2(220f, 60f), new Vector2(0f, -112f), () => Equip(item), true, 26f);
            }
            else if (item.storeOnly)
            {
                UIKit.Label(t, Loc.F("Reach level {0}", LevelRewards.LevelOf(item.id)), 24f, new Vector2(320f, 56f), new Vector2(0f, -112f), TextAlignmentOptions.Center, UIKit.Muted, true);
            }
            else if (SeasonalEvents.EventOf(item.id) is SeasonalEvents.SeasonEvent fromEvent)
            {
                // Event rewards can't be bought: earned by playing during that event (it comes back every year).
                var lockLabel = UIKit.Label(t, Loc.F("{0} reward", Loc.T(fromEvent.Name)), 21f, new Vector2(330f, 56f), new Vector2(0f, -112f),
                    TextAlignmentOptions.Center, fromEvent.Accent, true);
                lockLabel.textWrappingMode = TextWrappingModes.Normal;
            }
            else
            {
                int price = Cosmetics.PriceOf(item);
                bool affordable = Cosmetics.Coins >= price;
                var buy = UIKit.Button(t, Loc.F("Buy  {0}", Cosmetics.Amount(price)), new Vector2(220f, 60f), new Vector2(0f, -112f), () => AskThenBuy(item), affordable, 26f);
                if (!affordable) UIKit.SetButtonLabel(buy, Loc.F("{0} coins", Cosmetics.Amount(price)));
            }
        }

        // Whose name and picture the previews use: yours, or a friend's on their player card.
        private PlayerCard.Info previewFor;
        private string PreviewName => previewFor != null && !string.IsNullOrEmpty(previewFor.name) ? previewFor.name : GameSettings.PlayerName;
        private int PreviewAvatar => previewFor != null ? previewFor.avatar : GameSettings.AvatarIfUnlocked;

        // An item's picture for a player card; tapping it opens the big preview (burns and wins play).
        public void DrawFor(CosmeticItem item, Transform tile, PlayerCard.Info player)
        {
            previewFor = player;
            try { BuildPreview(item, tile); }
            finally { previewFor = null; }
            AddPreviewTap(item, tile);
        }

        private void BuildPreview(CosmeticItem item, Transform tile)
        {
            var area = new Vector2(300f, 150f);
            var centre = new Vector2(0f, 50f);

            switch (item)
            {
                case DeckSkin deck:
                {
                    // The Ace of Spades exactly as it looks in a game with that deck (the real card, drawn by the game's own card code).
                    CardView ace = CardFactory.Spawn(null, ThemeFor(deck), tile);
                    ace.SetInteractable(false);
                    ace.ShowCard(new Card(9100, Rank.Ace, Suit.Spades), true);
                    var art = (RectTransform)ace.transform;
                    art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
                    art.anchoredPosition = centre;
                    art.localScale = Vector3.one * (150f / CardView.Height);
                    foreach (var g in ace.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                    break;
                }
                case BannerSkin banner:
                {
                    var plate = UIBuild.Image("Banner", tile, banner is IAnimatedArt ? null : banner.Plate, banner.tint, new Vector2(300f, 60f), centre);
                    plate.type = Image.Type.Sliced;
                    CosmeticAnimator.Apply(plate, banner, true); // painted in the background (lots show at once); animated banners move here too
                    var name = UIBuild.Text("Name", plate.transform, PreviewName, 28f, banner.text, new Vector2(280f, 56f), Vector2.zero,
                        TextAlignmentOptions.Center, UIKit.Font, true, false);
                    if (banner.textOutline > 0f)
                    {
                        name.outlineWidth = banner.textOutline;
                        name.outlineColor = new Color32(20, 12, 6, 255);
                    }
                    break;
                }
                case NameStyle style:
                {
                    var text = UIBuild.Text("Name", tile, PreviewName, 46f, style.face, area, centre,
                        TextAlignmentOptions.Center, UIKit.Font, true, false);
                    text.outlineWidth = style.outlineWidth;
                    text.outlineColor = style.outline;
                    break;
                }
                case FontSkin font:
                {
                    // Your name in that font (Aa underneath shows the letter shapes).
                    var text = UIBuild.Text("Name", tile, PreviewName, 46f * font.sizeScale, UIKit.Text, new Vector2(300f, 90f), centre + new Vector2(0f, 20f),
                        TextAlignmentOptions.Center, font.font != null ? font.font : UIKit.Font, false, false);
                    text.enableAutoSizing = true;
                    text.fontSizeMax = 46f * font.sizeScale;
                    text.fontSizeMin = 18f;
                    UIBuild.Text("Sample", tile, "Aa Bb 123", 28f * font.sizeScale, UIKit.Muted, new Vector2(300f, 44f), centre + new Vector2(0f, -42f),
                        TextAlignmentOptions.Center, font.font != null ? font.font : UIKit.Font, false, false);
                    break;
                }
                case EffectSkin effect when effect.preview == null:
                    EffectPreview(tile, effect.style, area, centre);
                    break;
                case FrameSkin frame:
                {
                    // Your picture (or initial) with the frame round it; animated frames move here too.
                    float size = Mathf.Min(area.x, area.y) * 0.9f;
                    var face = UIBuild.Image("Face", tile, UIKit.CircleSprite, new Color(0.30f, 0.24f, 0.20f), Vector2.one * size * 0.74f, centre);
                    Sprite pic = AvatarArt.Get(PreviewAvatar);
                    if (pic != null) UIBuild.Image("Picture", face.transform, pic, Color.white, Vector2.one * size * 0.67f, Vector2.zero).preserveAspect = true;
                    else UIBuild.Text("Initial", face.transform, PreviewName.Substring(0, 1).ToUpperInvariant(), size * 0.36f, Color.white,
                        Vector2.one * size * 0.74f, Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
                    if (frame.HasRing)
                    {
                        var ring = UIBuild.Image("Frame", tile, null, Color.white, Vector2.one * size * 0.74f / AvatarFrames.Inner * 1.02f, centre);
                        PaintedImage.Show(ring, frame.TrySprite); // painted in the background (66 frames at once would freeze the screen)
                        FrameAnimator.Apply(ring, frame);
                    }
                    break;
                }
                case CelebrationSkin win:
                    CelebrationPreview(tile, win.style, area, centre);
                    break;
                case BackSkin backSkin when backSkin.preview == null:
                {
                    // Card backs drawn in code: the back itself (animated ones move here too).
                    var img = UIBuild.Image("Back", tile, backSkin is IAnimatedArt ? null : backSkin.Back, Color.white, new Vector2(107f, 150f), centre);
                    img.preserveAspect = true;
                    CosmeticAnimator.Apply(img, backSkin, true); // painted in the background (131 backs would freeze the screen)
                    break;
                }
                case TableSkin place when place.world != TableWorld.None:
                {
                    // A no-table world: the whole place, standing still.
                    var window = UIBuild.Rect("World", tile, area, centre);
                    window.gameObject.AddComponent<RectMask2D>();
                    var view = UIBuild.Rect("View", window, new Vector2(1920f, 960f), Vector2.zero);
                    view.localScale = Vector3.one * (area.x / 1920f);
                    WorldView.Create(view, 0, place.world, true);
                    break;
                }
                default:
                {
                    var img = UIBuild.Image("Preview", tile, item.preview, Color.white, area, centre);
                    img.preserveAspect = true;
                    break;
                }
            }
        }

        // big preview

        private CardTheme cardTheme;
        private GameObject previewOverlay;

        // Tapping an item's picture opens it big; burn effects and win celebrations (with a play badge) play for real.
        private void AddPreviewTap(CosmeticItem item, Transform tile)
        {
            var hit = UIBuild.Image("SeeBigger", tile, null, new Color(0f, 0f, 0f, 0.001f), new Vector2(300f, 150f), new Vector2(0f, 50f));
            hit.raycastTarget = true;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Button, 0.7f);
                OpenPreview(item);
            });
            if (!(item is EffectSkin) && !(item is CelebrationSkin)) return;
            AvatarArt.PaintAll(() => MovingPictures(item), null, false); // ready by the time you tap it
            var badge = UIBuild.Image("Play", hit.transform, UIKit.CircleSprite, new Color(0f, 0f, 0f, 0.65f), new Vector2(54f, 54f), new Vector2(120f, -48f));
            badge.raycastTarget = false;
            UIBuild.Image("Ring", badge.transform, FxSprites.Ring, UIKit.Gold, new Vector2(54f, 54f), Vector2.zero).raycastTarget = false;
            UIBuild.Image("Arrow", badge.transform, FxSprites.Chevron, UIKit.Gold, new Vector2(28f, 28f), new Vector2(3f, 0f)).raycastTarget = false;
        }

        // Everything drawn that a burn or win needs to play.
        private static void MovingPictures(CosmeticItem item)
        {
            if (item is EffectSkin effect) BurnArt.Warm(effect.style);
            else if (item is CelebrationSkin win) TableFx.WinPictures(win.style);
        }

        public void TestClosePreview() => ClosePreview();

        private void ClosePreview()
        {
            if (previewOverlay != null) Destroy(previewOverlay);
            previewOverlay = null;
        }

        // Set by the main menu: true while one of its own pop-ups is open.
        public Func<bool> RevealBlocked;

        // Set by the main menu: the whole menu area, which the "You won!" pop-up covers.
        public RectTransform RevealParent;

        // An item just won (prize wheel, mystery cards, rewards): show it as soon as the menu is up and nothing else is open.
        private void Update()
        {
            if (previewOverlay != null && !previewOverlay.activeInHierarchy) ClosePreview(); // left open on a screen that's now hidden
            if (!ItemReveal.HasPending || previewOverlay != null || RevealParent == null || !RevealParent.gameObject.activeInHierarchy) return;
            if (RevealBlocked != null && RevealBlocked()) return;        // another pop-up is open: wait for it
            if (Time.unscaledTime - ItemReveal.WonAt < 1.2f) return; // let the result line show first
            var entry = ItemReveal.Take();
            if (entry == null) return;
            if (entry.Value.Item != null) OpenPreview(entry.Value.Item, true, entry.Value.Bought);
            else OpenPicturePrompt(entry.Value.Picture);
        }

        // Testing only: how many tiles on screen say Equipped, and pressing the nth Equip button there. False if there isn't one.
        public int TestEquippedTiles() => screen.GetComponentsInChildren<TextMeshProUGUI>().Count(l => l.text == Loc.T("Equipped"));

        public bool TestPressTile(int n)
        {
            var buttons = screen.GetComponentsInChildren<Button>().Where(b => b.GetComponentInChildren<TextMeshProUGUI>()?.text == Loc.T("Equip")).ToList();
            if (n >= buttons.Count) return false;
            buttons[n].onClick.Invoke();
            return true;
        }

        // Testing only: presses the open prompt's Equip Item button. False if there isn't one.
        public bool TestPressEquip()
        {
            if (previewOverlay == null) return false;
            foreach (var b in previewOverlay.GetComponentsInChildren<Button>())
            {
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                if (b.transform != previewOverlay.transform && label != null && label.text == Loc.T("Equip Item")) { b.onClick.Invoke(); return true; }
            }
            return false;
        }

        private void OpenPreview(CosmeticItem item) => OpenPreview(item, false);

        // Over the Customise screen while it's open (the menu area would sit behind it), otherwise over the whole menu.
        private Transform PromptParent => ItemReveal.Over != null ? ItemReveal.Over : (screen != null && screen.activeInHierarchy) || RevealParent == null ? screen.transform : (Transform)RevealParent;

        // The big preview. won = an item just gained (won, or bought when bought is true).
        // buy = asking before coins are spent, at this price.
        private void OpenPreview(CosmeticItem item, bool won, bool bought = false, Action buy = null, int price = 0)
        {
            ClosePreview();
            var shade = UIBuild.StretchImage("Preview", PromptParent, null, new Color(0f, 0f, 0f, 0.78f));
            shade.raycastTarget = true;
            shade.transform.SetAsLastSibling();
            UIKit.Bleed(shade.rectTransform);
            previewOverlay = shade.gameObject;
            Transform b = UIKit.PopupPanel(shade.transform, new Vector2(1160f, won || buy != null ? 830f : 760f)); // taps on its wood don't count as "outside"
            CosmeticCategory itemCategory = ItemReveal.CategoryOf(item);
            if (won)
            {
                AudioManager.Play(Sfx.Win, 0.6f);
                UIKit.Label(b, Loc.F(bought ? "You bought a new {0}!" : item.storeOnly ? "Level reward: a new {0}!" : "You won a new {0}!", Loc.T(RewardBag.CategoryName(itemCategory))), 46f, new Vector2(1000f, 64f), new Vector2(0f, 342f),
                    TextAlignmentOptions.Center, UIKit.Gold, true);
                UIKit.Label(b, item.displayName, 36f, new Vector2(1000f, 50f), new Vector2(0f, 286f), TextAlignmentOptions.Center, UIKit.Text, true);
            }
            else if (buy != null)
            {
                UIKit.Label(b, item.displayName, 46f, new Vector2(1000f, 64f), new Vector2(0f, 342f), TextAlignmentOptions.Center, UIKit.Gold, true);
                string kind = Loc.T(RewardBag.CategoryName(itemCategory));
                UIKit.Label(b, char.ToUpperInvariant(kind[0]) + kind.Substring(1), 30f, new Vector2(1000f, 44f), new Vector2(0f, 290f), TextAlignmentOptions.Center, UIKit.Muted, true);
            }
            else UIKit.Label(b, item.displayName, 46f, new Vector2(1000f, 64f), new Vector2(0f, 322f), TextAlignmentOptions.Center, UIKit.Gold, true);

            var stage = UIBuild.Rect("Stage", b, won || buy != null ? new Vector2(1100f, 470f) : new Vector2(1100f, 540f), won || buy != null ? new Vector2(0f, -20f) : new Vector2(0f, 8f));
            stage.gameObject.AddComponent<RectMask2D>();
            bool animated = item is EffectSkin || item is CelebrationSkin;
            Action replay = null;

            if (animated)
            {
                var felt = UIBuild.Image("Felt", stage, UIKit.PanelSprite, new Color(0.04f, 0.12f, 0.11f, 0.95f), new Vector2(1100f, 540f), Vector2.zero);
                felt.type = Image.Type.Sliced;
                var fx = TableFx.AttachTo(stage, cardTheme);
                IEnumerator Play()
                {
                    bool painted = false;
                    AvatarArt.PaintAll(() => MovingPictures(item), () => painted = true, true);
                    for (float waited = 0f; !painted && waited < 3f; waited += Time.unscaledDeltaTime) yield return null;
                    if (item is EffectSkin effect)
                    {
                        var cards = new List<Card>
                        {
                            new Card(9001, Rank.Seven, Suit.Spades), new Card(9002, Rank.Queen, Suit.Hearts),
                            new Card(9003, Rank.Ten, Suit.Hearts), new Card(9004, Rank.Ten, Suit.Spades)
                        };
                        AudioManager.Play(Sfx.Burn, TableFx.BurnVolume(effect.style));
                        yield return fx.Burn(cards, new Vector2(0f, -60f), 1.02f, effect.style); // small enough to leave room for the characters
                    }
                    else if (item is CelebrationSkin win)
                    {
                        if (win.style != CelebrationStyle.Melody) AudioManager.Play(Sfx.Win, 0.6f); // the melody is its own sound
                        fx.Celebrate(new Vector2(0f, -170f), win.style);
                    }
                }
                replay = () => fx.StartCoroutine(Play());
                if (GameSettings.AnimationScale > 0f) replay();
                else
                    UIKit.Label(b, "Animations are off in Settings, so this can't play.", 28f, new Vector2(1000f, 44f), Vector2.zero,
                        TextAlignmentOptions.Center, UIKit.Muted);
            }
            else if (item is TableSkin place && place.world != TableWorld.None)
            {
                // A no-table world, alive.
                var view = UIBuild.Rect("View", stage, new Vector2(1920f, 943f), Vector2.zero);
                view.localScale = Vector3.one * (1100f / 1920f);
                var world = WorldView.Create(view, 0, place.world);
                stage.gameObject.AddComponent<WorldTour>().World = world;
            }
            else if (item is TableSkin live && live.life != TableLife.None && CosmeticLibrary.Instance != null && CosmeticLibrary.Instance.feltMask != null)
            {
                // An animated table: the full table, moving.
                Vector2 size = new Vector2(1060f, 530f);
                UIBuild.Image("Table", stage, live.Load(), Color.white, size, Vector2.zero).preserveAspect = true;
                var moving = TableLifeFx.Create(stage, new Vector2(1800f, 900f), Vector2.zero, CosmeticLibrary.Instance.feltMask, live.life, CosmeticLibrary.Instance.waterCaustics);
                moving.transform.localScale = Vector3.one * (size.x / 1800f); // built at full table size, shown smaller
            }
            else
            {
                // The tile's own picture, two and a half times the size.
                var holder = UIBuild.Rect("Big", stage, new Vector2(350f, 300f), new Vector2(0f, -125f));
                BuildPreview(item, holder);
                holder.localScale = Vector3.one * 2.5f;
            }

            bool canReplay = replay != null && GameSettings.AnimationScale > 0f;
            if (won)
            {
                // Ask: equip it straight away, or keep what you have.
                UIKit.Label(b, "Do you want to equip it?", 34f, new Vector2(1000f, 46f), new Vector2(0f, -290f), TextAlignmentOptions.Center, UIKit.Gold, true);
                if (!animated)
                {
                    // A soft gold glow behind the prize.
                    var glow = UIBuild.Image("Glow", stage, FxSprites.Dot, new Color(1f, 0.85f, 0.4f, 0.16f), new Vector2(900f, 460f), Vector2.zero);
                    glow.raycastTarget = false;
                    glow.transform.SetAsFirstSibling();
                }
                float x = canReplay ? -300f : -150f;
                if (canReplay) { UIKit.Button(b, "Play again", new Vector2(260f, 70f), new Vector2(x, -362f), () => replay(), false, 28f); x += 300f; }
                UIKit.Button(b, "Equip Item", new Vector2(260f, 70f), new Vector2(x, -362f), () =>
                {
                    Cosmetics.Equip(itemCategory, item);
                    AudioManager.Play(Sfx.Select);
                    ClosePreview();
                    if (screen != null && screen.activeSelf)
                    {
                        Refresh();
                        message.text = Loc.F("{0} equipped.", Loc.T(item.displayName));
                    }
                }, true, 28f);
                UIKit.Button(b, "Not now", new Vector2(260f, 70f), new Vector2(x + 300f, -362f), ClosePreview, false, 28f);
            }
            else if (buy != null)
            {
                UIKit.Label(b, Loc.F("Buy it for {0} coins? You'll have {1} left.", Cosmetics.Amount(price), Cosmetics.Amount(Cosmetics.Coins - price)), 32f,
                    new Vector2(1060f, 46f), new Vector2(0f, -290f), TextAlignmentOptions.Center, UIKit.Text, true);
                float x = canReplay ? -320f : -170f;
                if (canReplay) { UIKit.Button(b, "Play again", new Vector2(260f, 70f), new Vector2(x, -362f), () => replay(), false, 28f); x += 300f; }
                UIKit.Button(b, "Go back", new Vector2(260f, 70f), new Vector2(x, -362f), ClosePreview, false, 28f);
                var yes = UIKit.Button(b, Loc.F("Buy  {0}", Cosmetics.Amount(price)), new Vector2(300f, 70f), new Vector2(x + 320f, -362f), () => { ClosePreview(); buy(); }, true, 28f);
                yes.name = "Button Confirm buy";
                yes.interactable = false; // for a moment, so a double tap can't buy it
                shade.StartCoroutine(Ready(yes));
            }
            else
            {
                // Things you own can go on your player card (not offered when looking at a player card).
                bool canShow = Showcase.CanShow(item) && screen != null && screen.activeInHierarchy;
                int count = 1 + (canReplay ? 1 : 0) + (canShow ? 1 : 0);
                float x = -(count - 1) * 160f;
                if (canReplay) { UIKit.Button(b, "Play again", new Vector2(260f, 70f), new Vector2(x, -322f), () => replay(), false, 28f); x += 320f; }
                if (canShow)
                {
                    Button show = null;
                    show = UIKit.Button(b, Showcase.Has(item) ? "Stop showing" : "Show off", new Vector2(300f, 70f), new Vector2(x, -322f), () =>
                    {
                        Showcase.Toggle(item);
                        AudioManager.Play(Sfx.Select, 0.7f);
                        UIKit.SetButtonLabel(show, Showcase.Has(item) ? "Stop showing" : "Show off");
                        message.text = Loc.F("Your player card shows {0} of {1} items.", Showcase.Mine.Count, Showcase.Max);
                    }, false, 28f);
                    x += 320f;
                }
                UIKit.Button(b, "Close", new Vector2(260f, 70f), new Vector2(x, -322f), ClosePreview, true, 28f);
            }
            // Tapping the dark area outside the box closes it too.
            shade.gameObject.AddComponent<Button>().onClick.AddListener(ClosePreview);
        }

        private static IEnumerator Ready(Button button)
        {
            yield return new WaitForSecondsRealtime(0.6f);
            if (button != null) button.interactable = true;
        }

        // Testing only: what the buy question's buttons do.
        public bool TestAnswer(string button)
        {
            var b = previewOverlay == null ? null : previewOverlay.GetComponentsInChildren<Button>().FirstOrDefault(x => x.name == button);
            if (b == null || !b.interactable) return false;
            b.onClick.Invoke();
            return true;
        }
        public void TestAskBuy(CosmeticItem item) => AskThenBuy(item);

        // A profile picture unlocked by levelling up: show it and ask whether to use it now.
        private void OpenPicturePrompt(int index)
        {
            if (!AvatarArt.Exists(index)) return;
            ClosePreview();
            var shade = UIBuild.StretchImage("Preview", PromptParent, null, new Color(0f, 0f, 0f, 0.78f));
            shade.raycastTarget = true;
            shade.transform.SetAsLastSibling();
            UIKit.Bleed(shade.rectTransform);
            previewOverlay = shade.gameObject;
            Transform b = UIKit.PopupPanel(shade.transform, new Vector2(900f, 640f));
            AudioManager.Play(Sfx.Win, 0.6f);
            UIKit.Label(b, "New picture unlocked!", 46f, new Vector2(820f, 64f), new Vector2(0f, 252f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(b, AvatarArt.NameOf(index), 36f, new Vector2(820f, 50f), new Vector2(0f, 196f), TextAlignmentOptions.Center, UIKit.Text, true);
            var glow = UIBuild.Image("Glow", b, FxSprites.Dot, new Color(1f, 0.85f, 0.4f, 0.2f), new Vector2(520f, 360f), new Vector2(0f, 10f));
            glow.raycastTarget = false;
            UIBuild.Image("Picture", b, AvatarArt.Get(index), Color.white, new Vector2(260f, 260f), new Vector2(0f, 10f)).raycastTarget = false;
            UIKit.Label(b, "Do you want to equip it?", 34f, new Vector2(820f, 46f), new Vector2(0f, -190f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Button(b, "Equip Item", new Vector2(260f, 70f), new Vector2(-150f, -262f), () =>
            {
                Cosmetics.EquipPicture(index);
                AudioManager.Play(Sfx.Select);
                ClosePreview();
                if (screen != null && screen.activeSelf)
                {
                    Refresh();
                    message.text = Loc.F("{0} equipped.", Loc.T(AvatarArt.NameOf(index)));
                }
            }, true, 28f);
            UIKit.Button(b, "Not now", new Vector2(260f, 70f), new Vector2(150f, -262f), ClosePreview, false, 28f);
            shade.gameObject.AddComponent<Button>().onClick.AddListener(ClosePreview);
        }

        // A still of the burn effect: a glowing edge with that style's particles rising off it.
        private static void EffectPreview(Transform tile, FxStyle style, Vector2 area, Vector2 centre)
        {
            var (sprite, hot, cool, edge, rainbow) = TableFx.Palette(style);
            var box = UIBuild.Image("Preview", tile, UIKit.PanelSprite, new Color(0.04f, 0.05f, 0.05f, 0.95f), area, centre);
            box.type = Image.Type.Sliced;
            box.gameObject.AddComponent<RectMask2D>();
            UIBuild.Image("Edge", box.transform, FxSprites.Dot, edge, new Vector2(260f, 46f), new Vector2(0f, -48f));
            var rng = new System.Random((int)style * 101 + 7);
            for (int i = 0; i < 22; i++)
            {
                float k = (float)rng.NextDouble();
                Color c = rainbow ? TableFx.BrightColour(rng.Next(6)) : Color.Lerp(hot, cool, k * 0.8f);
                if (rainbow) c.a = 1f - k * 0.5f;
                float size = Mathf.Lerp(26f, 10f, k);
                var p = UIBuild.Image("P", box.transform, sprite, c,
                    sprite == null ? new Vector2(size, size * 0.55f) : new Vector2(size, size),
                    new Vector2((float)rng.NextDouble() * 240f - 120f, -40f + k * 100f));
                p.rectTransform.localEulerAngles = new Vector3(0f, 0f, sprite == FxSprites.Dot || sprite == FxSprites.Streak ? 0f : FxSprites.IsNote(sprite) ? rng.Next(-14, 15) : rng.Next(360));
            }
            var star = UIBuild.Image("Star", box.transform, null, Color.clear, Vector2.one * (area.y * 0.82f), Vector2.zero);
            star.raycastTarget = false;
            star.gameObject.AddComponent<BurnStar>().Style = style;
        }

        // A still of the win celebration.
        private static void CelebrationPreview(Transform tile, CelebrationStyle style, Vector2 area, Vector2 centre)
        {
            var box = UIBuild.Image("Preview", tile, UIKit.PanelSprite, new Color(0.04f, 0.05f, 0.05f, 0.95f), area, centre);
            box.type = Image.Type.Sliced;
            box.gameObject.AddComponent<RectMask2D>();
            var rng = new System.Random((int)style * 53 + 3);
            Image Dot(Sprite s, Color c, float size, Vector2 at, float aspect = 1f)
            {
                var img = UIBuild.Image("P", box.transform, s, c, new Vector2(size, size * aspect), at);
                img.rectTransform.localEulerAngles = new Vector3(0f, 0f, s == FxSprites.Dot ? 0f : FxSprites.IsNote(s) ? rng.Next(-14, 15) : rng.Next(360));
                return img;
            }
            switch (style)
            {
                case CelebrationStyle.Fireworks:
                    for (int b = 0; b < 3; b++)
                    {
                        Vector2 at = new Vector2(-90f + b * 90f, b == 1 ? 25f : -5f);
                        Color c = TableFx.BrightColour(b * 2 + 1);
                        for (int i = 0; i < 14; i++)
                        {
                            float a = i / 14f * Mathf.PI * 2f;
                            Dot(FxSprites.Dot, c, 12f, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 38f);
                        }
                        Dot(FxSprites.Dot, Color.white, 14f, at);
                    }
                    break;
                case CelebrationStyle.CoinShower:
                    for (int i = 0; i < 16; i++)
                        Dot(FxSprites.Coin, new Color(1f, 0.84f, 0.3f), 34f, new Vector2(rng.Next(-130, 130), rng.Next(-60, 60)), 0.55f + (float)rng.NextDouble() * 0.45f);
                    break;
                case CelebrationStyle.Starburst:
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i / 16f * Mathf.PI * 2f;
                        Dot(FxSprites.Sparkle, new Color(1f, 0.92f, 0.55f), i % 2 == 0 ? 30f : 20f, new Vector2(Mathf.Cos(a) * 110f, Mathf.Sin(a) * 52f));
                    }
                    Dot(FxSprites.Sparkle, Color.white, 54f, Vector2.zero);
                    break;
                case CelebrationStyle.Bubbles:
                    for (int i = 0; i < 16; i++)
                        Dot(FxSprites.Ring, new Color(0.8f, 0.95f, 1f, 0.9f), rng.Next(16, 46), new Vector2(rng.Next(-130, 130), rng.Next(-60, 60)));
                    break;
                case CelebrationStyle.Confetti:
                    for (int i = 0; i < 34; i++)
                        Dot(null, TableFx.BrightColour(rng.Next(6)), 14f, new Vector2(rng.Next(-135, 135), rng.Next(-65, 65)), 0.55f);
                    break;
                default:
                {
                    // The Strike range: a scatter of the celebration's own pieces in its two colours, round a glow.
                    var (s, a, b, size, ring) = StrikeWinLook(style);
                    if (style == CelebrationStyle.TakeFlight)
                        for (int i = 0; i < 3; i++) // the wings, and the crown above them
                        {
                            bool crown = i == 2;
                            var part = UIBuild.Image("Part", box.transform, null, Color.white, Vector2.one * (crown ? 62f : 112f), new Vector2(0f, crown ? 34f : -26f));
                            part.enabled = false;
                            if (!crown) part.rectTransform.pivot = ThemeArt.WingPivot;
                            part.rectTransform.localScale = new Vector3(i == 1 ? -1f : 1f, 1f, 1f);
                            AvatarArt.PaintSoon(() => crown ? BurnArt.StarCrown : BurnArt.AuroraWing, p => { if (part != null) { part.sprite = p; part.enabled = p != null; } });
                        }
                    Dot(FxSprites.Dot, new Color(a.r, a.g, a.b, 0.25f), 150f, Vector2.zero);
                    for (int i = 0; i < 18; i++)
                    {
                        Vector2 at = ring
                            ? new Vector2(Mathf.Cos(i / 18f * Mathf.PI * 2f) * 112f, Mathf.Sin(i / 18f * Mathf.PI * 2f) * 50f)
                            : new Vector2(rng.Next(-130, 130), rng.Next(-60, 60));
                        var img = Dot(s, i % 2 == 0 ? a : b, size * (0.7f + (float)rng.NextDouble() * 0.5f), at, s == null ? 0.55f : 1f);
                        if (s == FxSprites.Streak) img.rectTransform.localEulerAngles = Vector3.zero;
                    }
                    break;
                }
            }
        }

        // The pieces and colours of each Strike-range win celebration, for its still picture.
        private static (Sprite sprite, Color a, Color b, float size, bool ring) StrikeWinLook(CelebrationStyle style)
        {
            switch (style)
            {
                case CelebrationStyle.NeonSurge: return (null, new Color(0.3f, 0.95f, 1f), Color.white, 14f, true);
                case CelebrationStyle.Firestorm: return (FxSprites.Dot, new Color(1f, 0.85f, 0.4f), new Color(1f, 0.35f, 0.05f), 26f, false);
                case CelebrationStyle.CheckeredFlag: return (null, Color.white, new Color(0.08f, 0.08f, 0.1f), 22f, false);
                case CelebrationStyle.Blizzard: return (FxSprites.Snowflake, Color.white, new Color(0.65f, 0.88f, 1f), 30f, false);
                case CelebrationStyle.ToxicBloom: return (FxSprites.Puff, new Color(0.65f, 1f, 0.3f), new Color(0.9f, 0.95f, 0.3f), 44f, false);
                case CelebrationStyle.Thunderclap: return (FxSprites.Shard, Color.white, new Color(0.4f, 0.75f, 1f), 40f, true);
                case CelebrationStyle.PaintBomb: return (FxSprites.Splat, new Color(1f, 0.78f, 0.15f), new Color(1f, 0.45f, 0.1f), 40f, false);
                case CelebrationStyle.HealingBloom: return (FxSprites.Leaf, new Color(0.6f, 1f, 0.75f), new Color(0.25f, 0.85f, 0.5f), 30f, true);
                case CelebrationStyle.SmokeBomb: return (FxSprites.Puff, new Color(0.4f, 0.38f, 0.5f), new Color(0.82f, 0.8f, 0.9f), 70f, false);
                case CelebrationStyle.PearlTide: return (FxSprites.Dot, new Color(0.97f, 0.96f, 0.92f), new Color(0.95f, 0.78f, 0.3f), 20f, true);
                case CelebrationStyle.Hoedown: return (FxSprites.Horseshoe, new Color(0.86f, 0.88f, 0.94f), new Color(1f, 0.82f, 0.38f), 34f, false);
                case CelebrationStyle.Melody: return (FxSprites.Note(1), new Color(0.35f, 0.92f, 1f), new Color(1f, 0.5f, 0.8f), 40f, false);
                case CelebrationStyle.RedGoal: return (FxSprites.Football, Color.white, new Color(1f, 0.72f, 0.72f), 34f, false);
                case CelebrationStyle.BlueGoal: return (FxSprites.Football, Color.white, new Color(0.7f, 0.82f, 1f), 34f, false);
                case CelebrationStyle.AllSeeing: return (FxSprites.Eye, new Color(1f, 0.25f, 0.2f), new Color(0.6f, 0f, 0.05f), 46f, false);
                case CelebrationStyle.SunsetRush: return (FxSprites.Streak, new Color(0.25f, 0.95f, 1f), new Color(1f, 0.25f, 0.65f), 60f, false);
                case CelebrationStyle.VaporDream: return (null, new Color(1f, 0.45f, 0.8f), new Color(0.4f, 0.95f, 1f), 18f, true);
                case CelebrationStyle.FromTheDeep: return (FxSprites.Ring, new Color(0.8f, 1f, 0.96f), new Color(1f, 0.5f, 0.38f), 34f, true);
                case CelebrationStyle.ThousandCranes: return (BurnArt.Crane(3), new Color(1f, 0.55f, 0.45f), new Color(1f, 0.85f, 0.5f), 56f, true);
                case CelebrationStyle.MidnightArrival: return (FxSprites.Puff, new Color(0.62f, 1f, 0.9f), new Color(0.25f, 0.75f, 0.7f), 54f, true);
                case CelebrationStyle.TakeFlight: return (FxSprites.Star, new Color(1f, 0.85f, 0.97f), new Color(0.6f, 0.9f, 1f), 30f, true);
                case CelebrationStyle.SweetVictory: return (BurnArt.Sweet(0), Color.white, new Color(0.8f, 1f, 0.95f), 50f, false);
                case CelebrationStyle.BarnDance: return (BurnArt.CowboyHat, Color.white, new Color(1f, 0.92f, 0.75f), 50f, false);
                case CelebrationStyle.StandingOvation: return (FxSprites.Note(1), new Color(0.4f, 0.9f, 1f), new Color(1f, 0.4f, 0.7f), 40f, true);
                case CelebrationStyle.GardenParty: return (BurnArt.Bloom(1), Color.white, new Color(1f, 0.95f, 0.8f), 46f, false);
                case CelebrationStyle.FolkFestival: return (BurnArt.Bloom(5), Color.white, Color.white, 48f, false);
                case CelebrationStyle.ChefsSpecial: return (BurnArt.Food(0), Color.white, Color.white, 46f, false);
                case CelebrationStyle.PharaohRise: return (FxSprites.Sparkle, new Color(1f, 0.87f, 0.5f), new Color(0.3f, 0.55f, 1f), 36f, false);
                case CelebrationStyle.DragonRoar: return (FxSprites.Dot, new Color(0.9f, 1f, 0.65f), new Color(0.15f, 0.9f, 0.5f), 30f, true);
                case CelebrationStyle.Supernova: return (FxSprites.Star, new Color(1f, 0.82f, 0.5f), new Color(0.8f, 0.45f, 1f), 32f, true);
                case CelebrationStyle.WhiteGoal: return (FxSprites.Football, Color.white, new Color(0.8f, 0.83f, 0.9f), 34f, false);
                case CelebrationStyle.GrandFinale: return (FxSprites.Star, new Color(1f, 0.85f, 0.4f), new Color(0.75f, 0.4f, 1f), 34f, true);
                case CelebrationStyle.FullSteam: return (FxSprites.SmallCog, new Color(1f, 0.8f, 0.4f), new Color(0.9f, 0.55f, 0.35f), 36f, false);
                case CelebrationStyle.Cloudburst: return (FxSprites.RainLine, new Color(0.8f, 0.94f, 1f), new Color(0.4f, 0.7f, 1f), 54f, false);
                case CelebrationStyle.AzureAwakening: return (FxSprites.Dot, new Color(0.75f, 0.95f, 1f), new Color(0.15f, 0.5f, 1f), 26f, true);
                case CelebrationStyle.OniRising: return (FxSprites.Petal, new Color(0.85f, 0.12f, 0.2f), new Color(1f, 0.78f, 0.3f), 30f, false);
                default: return (FxSprites.Streak, Color.white, new Color(0.35f, 0.9f, 0.85f), 70f, false);
            }
        }

        // shop

        private string shopNote;

        private void BuildShop()
        {
            Shop.Initialize();
            var products = ShopCatalog.Offered();

            // Top row: the ad things (free bonus coins, and Remove Ads). Second row: the coin bags.
            bool ads = RewardedAds.Available || Shop.HasAdFree;
            var adRow = new List<ShopProduct>();
            var coinRow = new List<ShopProduct>();
            foreach (var product in products) (product.AdFree ? adRow : coinRow).Add(product);

            // Today's deals first, then the coin bags, then the ad row (scroll down).
            var deals = DailyShop.Today();
            DailyShop.MarkSeen();
            int dealRows = deals.Count > 0 ? 1 : 0;
            int productRows = ads ? 2 : 1;
            LayoutGrid((dealRows + productRows) * (int)Columns);
            float RowY(int row) => SlotPosition(row * (int)Columns).y;

            for (int i = 0; i < deals.Count; i++) Deal(deals[i], new Vector2(RowX(i, deals.Count), RowY(0)));
            for (int i = 0; i < coinRow.Count; i++) Product(coinRow[i], new Vector2(RowX(i, coinRow.Count), RowY(dealRows)));
            if (ads)
            {
                int adCount = adRow.Count + 1;
                AddSlot(new Vector2(RowX(0, adCount), RowY(dealRows + 1)), BuildBonusTile);
                for (int i = 0; i < adRow.Count; i++) Product(adRow[i], new Vector2(RowX(i + 1, adCount), RowY(dealRows + 1)));
            }

            string status = Shop.Backend != null && !string.IsNullOrEmpty(Shop.Backend.StatusMessage) ? Shop.Backend.StatusMessage : "";
            TimeSpan left = DailyShop.UntilNew;
            string dealsLine = deals.Count > 0 ? Loc.F("Today's deals change in {0}h {1}m.", left.Hours, left.Minutes) : "";
            message.text = !string.IsNullOrEmpty(shopNote) ? Loc.T(shopNote) : !string.IsNullOrEmpty(status) ? Loc.T(status) : dealsLine;

            restoreButton = UIKit.Button(extras, "Restore purchases", new Vector2(330f, 66f), new Vector2(-width * 0.5f + 210f, 452f), Shop.Restore, false, 24f).gameObject;
        }

        private void Deal(DailyShop.Deal deal, Vector2 pos) => AddSlot(pos, slot => BuildDealTile(deal, slot));
        private void Product(ShopProduct product, Vector2 pos) => AddSlot(pos, slot => BuildProductTile(product, slot));

        // One of today's deals: the item, a "-50%" ribbon, what kind of thing it is, the old price and the deal price.
        private void BuildDealTile(DailyShop.Deal deal, Transform slot)
        {
            var item = deal.Item;
            bool owned = Cosmetics.Owns(item);
            bool best = deal.PercentOff == DailyShop.DealOfTheDayOff;
            var glow = UIBuild.Image("DealGlow", slot, UIKit.PanelSprite, best ? new Color(1f, 0.45f, 0.25f, 0.95f) : new Color(1f, 0.78f, 0.3f, 0.8f),
                new Vector2(366f, 316f), Vector2.zero);
            glow.type = Image.Type.Sliced;
            var tile = UIKit.Panel(slot, new Vector2(350f, 300f), Vector2.zero, new Color(0.75f, 0.72f, 0.68f, 1f));
            Transform t = tile.transform;
            BuildPreview(item, t);
            AddPreviewTap(item, t);

            var ribbon = UIBuild.Image("Off", t, UIKit.CircleSprite, best ? new Color(0.86f, 0.18f, 0.14f) : new Color(0.92f, 0.5f, 0.1f), new Vector2(84f, 84f), new Vector2(-132f, 112f));
            ribbon.raycastTarget = false;
            UIBuild.Text("Label", ribbon.transform, "-" + deal.PercentOff + "%", 28f, Color.white, new Vector2(84f, 84f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            string kind = (int)deal.Category < TabNames.Length ? TabNames[(int)deal.Category] : "";
            UIKit.Label(t, best ? Loc.T("Deal of the day") : kind, 20f, new Vector2(200f, 28f), new Vector2(64f, 128f), TextAlignmentOptions.Right,
                best ? UIKit.Gold : UIKit.Muted, true);

            UIKit.Label(t, item.displayName, 26f, new Vector2(330f, 36f), new Vector2(0f, owned ? -50f : -38f), TextAlignmentOptions.Center, UIKit.Text, true);
            if (owned)
            {
                bool equipped = Cosmetics.IsEquipped(deal.Category, item);
                if (equipped) UIKit.Label(t, "Equipped", 26f, new Vector2(300f, 56f), new Vector2(0f, -112f), TextAlignmentOptions.Center, UIKit.Gold, true);
                else UIKit.Button(t, "Equip", new Vector2(220f, 60f), new Vector2(0f, -112f), () =>
                {
                    Cosmetics.Equip(deal.Category, item);
                    AudioManager.Play(Sfx.Select);
                    message.text = Loc.F("{0} equipped.", Loc.T(item.displayName));
                    Refresh();
                }, true, 26f);
                return;
            }
            UIKit.Label(t, "<s>" + Loc.F("{0} coins", Cosmetics.Amount(deal.WasPrice)) + "</s>", 20f, new Vector2(300f, 26f), new Vector2(0f, -70f),
                TextAlignmentOptions.Center, UIKit.Muted);
            bool affordable = Cosmetics.Coins >= deal.Price;
            var buy = UIKit.Button(t, Loc.F("Buy  {0}", Cosmetics.Amount(deal.Price)), new Vector2(220f, 54f), new Vector2(0f, -114f), () => OpenPreview(item, false, false, () =>
            {
                if (!DailyShop.Buy(deal))
                {
                    message.text = Loc.F("You need {0} more coins for {1}.", Cosmetics.Amount(deal.Price - Cosmetics.Coins), Loc.T(item.displayName));
                    return;
                }
                message.text = Loc.F("Unlocked {0}!", Loc.T(item.displayName));
                Refresh();
                OpenPreview(item, true, true); // "Do you want to equip it?"
                Unlocked();
            }, deal.Price), affordable, 26f);
            if (!affordable) UIKit.SetButtonLabel(buy, Loc.F("{0} coins", Cosmetics.Amount(deal.Price)));
        }

        // x of item i in a centred row of n tiles (same spacing as the grid).
        private float RowX(int i, int n) => (i - (n - 1) * 0.5f) * CellWidth;

        private void BuildBonusTile(Transform slot)
        {
            var tile = UIKit.Panel(slot, new Vector2(350f, 300f), Vector2.zero, new Color(1f, 0.95f, 0.8f, 1f));
            Transform t = tile.transform;
            bool adFree = Shop.HasAdFree;
            UIKit.Label(t, "Bonus Coins", 30f, new Vector2(330f, 44f), new Vector2(0f, 95f), TextAlignmentOptions.Center, UIKit.Gold, true);
            var info = UIKit.Label(t, "+" + RewardedAds.Reward + " coins\n" + RewardedAds.RemainingToday + " left today", 26f,
                new Vector2(320f, 90f), new Vector2(0f, 20f), TextAlignmentOptions.Center, UIKit.Text);
            info.textWrappingMode = TextWrappingModes.Normal;

            string label = adFree ? "Claim" : "Watch an ad";
            var button = UIKit.Button(t, label, new Vector2(240f, 60f), new Vector2(0f, -100f), () =>
            {
                RewardedAds.Claim(ok =>
                {
                    if (this == null) return;
                    message.text = ok ? Loc.F("+{0} coins!", RewardedAds.Reward)
                        : RewardedAds.LastClosedEarly ? Loc.T("The ad was closed before the end, so no coins this time.") : Loc.T("No bonus available right now.");
                    Refresh();
                });
            }, true, 26f);
            button.interactable = RewardedAds.CanClaim;
        }

        private void BuildProductTile(ShopProduct product, Transform slot)
        {
            bool owned = product.Type == ShopProductType.NonConsumable && Shop.IsOwned(product.Id);
            var tile = UIKit.Panel(slot, new Vector2(350f, 300f), Vector2.zero, new Color(0.75f, 0.72f, 0.68f, 1f));
            Transform t = tile.transform;
            bool bag = !product.AdFree;
            if (bag) // a glowing sack of coins, fuller for the bigger bags
            {
                int fill = product.Coins < 5000 ? 1 : product.Coins < 20000 ? 2 : 3;
                var window = UIBuild.Rect("Light", t, new Vector2(336f, 286f), Vector2.zero);
                window.gameObject.AddComponent<RectMask2D>();
                var glow = UIBuild.Image("Glow", window, FxSprites.Dot, new Color(1f, 0.8f, 0.35f, 0.22f + 0.08f * fill), new Vector2(300f, 250f), new Vector2(0f, 22f)); // a soft warm light, no spinning rays
                glow.raycastTarget = false;
                glow.gameObject.AddComponent<Pulse>().Amount = 0.04f;
                var sack = UIBuild.Image("Bag", t, BurnArt.CoinBag(fill), Color.white, Vector2.one * 170f, new Vector2(0f, 22f));
                sack.raycastTarget = false;
                sack.gameObject.AddComponent<Pulse>().Amount = 0.05f;
            }
            else // the no-ads badge: AD crossed out
            {
                var disc = UIBuild.Image("NoAds", t, BurnArt.NoAdsDisc, Color.white, Vector2.one * 84f, new Vector2(0f, 52f));
                disc.raycastTarget = false;
                var letters = UIKit.Label(disc.transform, "AD", 30f, new Vector2(80f, 50f), new Vector2(0f, -1f), TextAlignmentOptions.Center, new Color(0.13f, 0.10f, 0.15f), true);
                letters.characterSpacing = -4f;
                UIBuild.Image("Slash", disc.transform, BurnArt.NoAdsSlash, Color.white, Vector2.one * 84f, Vector2.zero).raycastTarget = false;
            }
            UIKit.Label(t, product.Title, 28f, new Vector2(330f, 40f), new Vector2(0f, bag ? 124f : 120f), TextAlignmentOptions.Center, UIKit.Gold, true);
            var desc = UIKit.Label(t, product.Description, bag ? 22f : 22f, new Vector2(320f, bag ? 34f : 66f), new Vector2(0f, bag ? -64f : -24f), TextAlignmentOptions.Center, UIKit.Text, bag);
            desc.textWrappingMode = TextWrappingModes.Normal;

            if (owned)
                UIKit.Label(t, "Owned", 28f, new Vector2(300f, 56f), new Vector2(0f, -100f), TextAlignmentOptions.Center, UIKit.Gold, true);
            else
            {
                var price = UIKit.Button(t, Shop.PriceLabel(product), new Vector2(240f, 60f), new Vector2(0f, bag ? -112f : -100f), () => Shop.Buy(product), true, 28f);
                if (bag) MenuFx.Shine(price);
            }
        }

        private void OnShopChanged()
        {
            if (this != null && screen != null && screen.activeSelf) Refresh();
        }

        private void OnShopMessage(string text)
        {
            shopNote = text;
            if (this != null && message != null) message.text = Loc.T(text);
        }

        // One copy of the card theme per deck, so each deck's preview card keeps its own look (the shared theme always carries the equipped deck).
        private readonly Dictionary<string, CardTheme> deckThemes = new Dictionary<string, CardTheme>();

        private CardTheme ThemeFor(DeckSkin deck)
        {
            if (cardTheme == null) return null;
            if (!deckThemes.TryGetValue(deck.id, out var theme) || theme == null)
            {
                theme = Instantiate(cardTheme);
                theme.backSkin = cardTheme.backSkin;
                deckThemes[deck.id] = theme;
            }
            theme.deckSkin = deck;
            return theme;
        }

        private void OnDestroy()
        {
            Shop.Changed -= OnShopChanged;
            Shop.Message -= OnShopMessage;
            foreach (var theme in deckThemes.Values) if (theme != null) Destroy(theme);
            deckThemes.Clear();
        }

        private void Equip(CosmeticItem item)
        {
            Cosmetics.Equip(category, item);
            AudioManager.Play(Sfx.Select);
            message.text = Loc.F("{0} equipped.", Loc.T(item.displayName));
            Refresh();
        }

        // Shows the item, moving if it moves, and asks before any coins are spent.
        private void AskThenBuy(CosmeticItem item) => OpenPreview(item, false, false, () => Buy(item), Cosmetics.PriceOf(item));

        private void Buy(CosmeticItem item)
        {
            if (!Cosmetics.TryBuy(item))
            {
                message.text = Loc.F("You need {0} more coins for {1}.", Cosmetics.Amount(Cosmetics.PriceOf(item) - Cosmetics.Coins), Loc.T(item.displayName));
                return;
            }
            message.text = Loc.F("Unlocked {0}!", Loc.T(item.displayName));
            Refresh();
            OpenPreview(item, true, true); // "Do you want to equip it?"
            Unlocked();
        }

        // Something new is yours: sparkles and a run of chimes.
        private void Unlocked()
        {
            Haptics.Buzz();
            MenuFx.Prize(screen.transform, 46, 1100f, 54f);
            CoroutineHost.Run(Chimes());
        }

        private static System.Collections.IEnumerator Chimes()
        {
            for (int i = 0; i < 5; i++)
            {
                AudioManager.PlayCoin(2 + i * 2, 0.6f);
                yield return new WaitForSecondsRealtime(0.075f);
            }
        }
    }
}
