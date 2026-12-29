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
    // The Customise screen: a tab per category, previews, and Equip / Buy buttons.
    public partial class CustomiseMenu : MonoBehaviour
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

        // Sections down the left, the list in the middle, the dressing table on the right.
        private const float Edge = 24f, RailWidth = 212f, HeaderHeight = 104f, FilterHeight = 78f, FootLine = 52f;
        private float ViewHeight = 652f;
        private float Columns = 4;
        private float width = 1640f, height = 980f; // the panel: as wide as the screen allows, and taller on a tablet
        private float dressingWidth, gridWidth;
        private float tileScale = 1f;     // tiles are drawn at one size and scaled up to fill the width
        private float CellWidth => 374f * tileScale;
        private float RowHeight => 290f * tileScale;

        // Tiles are only built near the part you can see, and the rest are hidden, so long tabs stay quick.
        private sealed class Slot
        {
            public GameObject go;
            public float y;                  // its middle, down from the top of the list
            public Action<Transform> build;  // null once built
            public Action warm;              // paints its pictures a little before it's scrolled to
        }
        private readonly List<Slot> slots = new List<Slot>();

        private void AddSlot(Vector2 pos, Action<Transform> build, Action warm = null)
        {
            var rt = UIBuild.Rect("Slot", grid, new Vector2(ShopLook.TileWidth, ShopLook.TileHeight), pos);
            rt.localScale = Vector3.one * tileScale;
            rt.gameObject.SetActive(false);
            if (arriving && slots.Count < Columns * 4f) TileArrive.On(rt.gameObject, slots.Count);
            slots.Add(new Slot { go = rt.gameObject, y = contentHeight * 0.5f - pos.y, build = build, warm = warm });
        }

        private void ShowNearbySlots()
        {
            float top = grid.anchoredPosition.y, reach = RowHeight * 0.5f + 60f;
            foreach (var slot in slots)
            {
                if (slot.go == null) continue;
                bool near = slot.y + reach > top && slot.y - reach < top + ViewHeight;
                if (slot.warm != null && slot.y - reach < top + ViewHeight + RowHeight * 2f)
                {
                    slot.warm();
                    slot.warm = null;
                }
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
            FitList();
            int rows = Mathf.CeilToInt(count / Columns);
            contentHeight = Mathf.Max(ViewHeight, rows * RowHeight);
            grid.sizeDelta = new Vector2(gridWidth, contentHeight);
            bool newTab = shownShop != shopTab || shownPicture != pictureTab || shownCategory != category;
            shownPicture = pictureTab;
            shownShop = shopTab;
            shownCategory = category;
            if (newTab) grid.anchoredPosition = Vector2.zero;
            arriving = newTab;
        }

        private bool arriving; // a section has just opened: its tiles come in one after another

        // The list has the room the section leaves it: no dressing table in the Shop, no filters for pictures.
        private void FitList()
        {
            bool filters = !shopTab && !pictureTab;
            dressing.SetActive(!shopTab);
            float left = -width * 0.5f + Edge + RailWidth + 14f, right = width * 0.5f - Edge - (shopTab ? 0f : dressingWidth + 14f) - 20f;
            gridWidth = right - left;
            Columns = shopTab ? 4 : Mathf.Max(3, Mathf.RoundToInt(gridWidth / 340f));
            tileScale = Mathf.Min(gridWidth / (Columns * 374f), 1.3f);

            float top = height * 0.5f - HeaderHeight - (filters ? FilterHeight : 0f), bottom = -height * 0.5f + FootLine;
            ViewHeight = top - bottom;
            var middle = new Vector2((left + right) * 0.5f, (top + bottom) * 0.5f);
            extras.sizeDelta = new Vector2(gridWidth, ViewHeight);
            extras.anchoredPosition = middle;
            scrollBar.sizeDelta = new Vector2(10f, ViewHeight - 24f);
            scrollBar.anchoredPosition = new Vector2(right + 10f, middle.y);
            message.rectTransform.anchoredPosition = new Vector2(middle.x, -height * 0.5f + 28f);
            message.rectTransform.sizeDelta = new Vector2(gridWidth, 40f);
        }

        private RectTransform scrollBar;

        private Vector2 SlotPosition(int i)
        {
            int col = i % (int)Columns, row = i / (int)Columns;
            return new Vector2((col - (Columns - 1) * 0.5f) * CellWidth, contentHeight * 0.5f - RowHeight * (row + 0.5f));
        }
        private TextMeshProUGUI title, coinsLabel, message;
        private TMP_InputField search;
        private GameObject searchBox, clearSearch;
        private string filter = "";
        private int shownCount;
        public int TestShownCount => shownCount; // testing only

        // Show everything, only what you own, or only what you could still buy (over the list).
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
            Vector2 area = FitScreen.Area;
            height = Mathf.Clamp(1640f * area.y / area.x, 980f, 1300f);
            width = FitScreen.WidthFor(height, 1640f);
            dressingWidth = width > 1950f ? 500f : 430f;
            Transform p = UIKit.FullPanel(screen.transform, new Vector2(width, height));
            float headerY = height * 0.5f - 56f;
            ShopLook.Pill(p, "Back", new Vector2(150f, 62f), new Vector2(-width * 0.5f + Edge + 75f, headerY), Leave, ShopLook.PillColour, Color.white, 28f);
            title = UIKit.Label(p, "Customise", 50f, new Vector2(420f, 76f), new Vector2(-width * 0.5f + Edge + RailWidth + 14f + 210f, headerY), TextAlignmentOptions.Left, UIKit.Gold, true);
            coinsLabel = UIKit.Label(p, "", 36f, new Vector2(460f, 60f), new Vector2(width * 0.5f - 276f, headerY), TextAlignmentOptions.Right, UIKit.Gold, true);
            CoinBling.Dress(coinsLabel);

            float sideHeight = height - HeaderHeight - Edge, sideY = (Edge - HeaderHeight) * 0.5f;
            BuildDressing(p, new Vector2(dressingWidth, sideHeight), new Vector2((width - dressingWidth) * 0.5f - Edge, sideY));
            tabButtons = ShopLook.Rail(p, TabNames, new Vector2(RailWidth, sideHeight), new Vector2((RailWidth - width) * 0.5f + Edge, sideY), i =>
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

            // The list scrolls. FitList gives it its size and place.
            extras = UIBuild.Rect("Items", p, new Vector2(800f, ViewHeight), Vector2.zero);
            var view = UIBuild.StretchImage("Viewport", extras, null, new Color(0f, 0f, 0f, 0.001f));
            view.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            grid = UIBuild.Rect("Content", view.transform, new Vector2(800f, ViewHeight), Vector2.zero);
            grid.anchorMin = grid.anchorMax = new Vector2(0.5f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = grid;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;
            scrollBar = ShopLook.ScrollBar(scroll, p);
            message = UIKit.Label(p, "", 24f, new Vector2(1000f, 40f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Muted);

            // Over the list: All / Owned / Not owned, then the search box.
            float listLeft = -width * 0.5f + Edge + RailWidth + 14f, listRight = width * 0.5f - Edge - dressingWidth - 34f;
            float filterY = height * 0.5f - HeaderHeight - 30f, searchWidth = Mathf.Min(420f, listRight - listLeft - 530f);

            // Find an item by name: the list narrows as you type.
            var box = ShopLook.Box("Search", p, ShopLook.StripColour, new Vector2(searchWidth, 60f), new Vector2(listRight - searchWidth * 0.5f, filterY), 30f);
            search = UIKit.Input(box.transform, new Vector2(searchWidth - 40f, 56f), Vector2.zero, "", "Search by name...", 30, null);
            search.targetGraphic.color = Color.clear; // the rounded box behind is its look
            searchBox = box.gameObject;
            search.onValueChanged.AddListener(typed =>
            {
                filter = typed == null ? "" : typed.Trim();
                clearSearch.SetActive(!string.IsNullOrEmpty(typed));
                Refresh();
                message.text = filter.Length == 0 ? TabMessage()
                    : shownCount == 0 ? Loc.F("Nothing called \"{0}\" here.", filter) : Loc.F("Found: {0}", shownCount);
            });
            clearSearch = ShopLook.Pill(box.transform, "X", new Vector2(46f, 46f), new Vector2(searchWidth * 0.5f - 31f, 0f), () => search.text = "", ShopLook.PillColour, Color.white, 22f).gameObject;
            clearSearch.SetActive(false);

            // All / Owned / Not owned, so it's easy to see what you have and what's left to get.
            ownedBar = UIBuild.Rect("Owned filter", p, new Vector2(510f, 60f), new Vector2(listLeft + 255f, filterY)).gameObject;
            ownedButtons = ShopLook.Strip(ownedBar.transform, new[] { "All items", "Owned", "Not owned" }, new Vector2(510f, 60f), Vector2.zero, i =>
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
            TryNothing();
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
            if (search == null) return;
            search.SetTextWithoutNotify("");
            clearSearch.SetActive(false);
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
            message.text = Loc.T("Tap an item, See it big, then Show off, to put it on your player card.");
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
            if (tabButtons != null) ShopLook.Choose(tabButtons, tab);
            ShopLook.LightUp(tabButtons[ShopTab], !shopTab, DailyShop.BiggestOff);
            title.text = Loc.T(shopTab ? "Shop" : "Customise");
            if (!shopTab) ShowLook();
            ClearSlots();
            bool newTab = shownShop != shopTab || shownPicture != pictureTab || shownCategory != category;
            if (newTab) CoroutineHost.Run(TidyUp()); // the last tab's pictures
            searchBox.SetActive(false); // only the item tabs have a search box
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

            searchBox.SetActive(true);
            if (ownedBar != null) ownedBar.SetActive(true);
            if (ownedButtons != null) ShopLook.Choose(ownedButtons, (int)owned);
            var items = lib.Items(category).Where(Matches).Where(ShowForOwnership).Where(x => TestIdFilter == null || x.id.Contains(TestIdFilter))
                .OrderBy(ShelfOf).ThenBy(Cosmetics.PriceOf).ToList(); // the same price keeps the usual order
            LayoutGrid(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                bool moves = item is EffectSkin || item is CelebrationSkin;
                AddSlot(SlotPosition(i), slot => BuildTile(item, slot), moves ? () => AvatarArt.PaintAll(() => Pictures(item), null, false) : (Action)null);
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
            Transform t = ShopLook.Tile(slot, out Transform holder, using_ ? UIKit.Gold : (Color?)null);

            if (i < 0)
            {
                // The default: the first letter of your name on your seat colour.
                var circle = UIBuild.Image("Initial", holder, UIKit.CircleSprite, new Color(0.75f, 0.32f, 0.25f), new Vector2(136f, 136f), new Vector2(0f, 50f));
                string initial = string.IsNullOrEmpty(GameSettings.PlayerName) ? "?" : GameSettings.PlayerName.Substring(0, 1).ToUpperInvariant();
                UIBuild.Text("Letter", circle.transform, initial, 80f, Color.white, new Vector2(150f, 150f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            }
            else
            {
                var img = UIBuild.Image("Picture", holder, AvatarArt.Get(i), unlocked ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.9f), new Vector2(136f, 136f), new Vector2(0f, 50f));
                img.preserveAspect = true;
            }

            string name = i < 0 ? "Your initial" : AvatarArt.NameOf(i);
            ShopLook.Name(t, name);
            ShopLook.Tap(t, () => TryOnPicture(index, t));
            if (pickedPicture == index) MarkPicked(t);
            PictureAction(t, index);
        }

        private void PictureAction(Transform t, int index)
        {
            if (GameSettings.AvatarIfUnlocked == index) ShopLook.Worn(t);
            else if (index < 0 || AvatarArt.Unlocked(index))
                ShopLook.Equip(t, () =>
                {
                    Cosmetics.EquipPicture(index);
                    AudioManager.Play(Sfx.Select, 0.7f);
                    Refresh();
                });
            else ShopLook.Note(t, Loc.F("Unlocks at level {0}", AvatarArt.Pictures[index].level), UIKit.Muted);
        }

        private void BuildTile(CosmeticItem item, Transform slot)
        {
            bool equipped = Cosmetics.IsEquipped(category, item);
            // Animated items and the sets they belong to have a fine gold edge and a tag.
            Color? edge = equipped ? UIKit.Gold : item.premium ? new Color(1f, 0.78f, 0.3f, 0.5f) : (Color?)null;
            Transform t = ShopLook.Tile(slot, out Transform holder, edge);
            BuildPreview(item, holder);
            PlayBadge(item, holder);
            ShopLook.Tap(t, () => TryOn(item, t));
            if (picked == item) MarkPicked(t);
            if (item.premium) ShopLook.Tag(t, item.storeOnly ? Loc.F("LEVEL {0}", LevelRewards.LevelOf(item.id)) : "PREMIUM", UIKit.Gold, UIKit.Ink);
            ShopLook.Name(t, item.displayName);
            ItemAction(t, item);
        }

        // The foot of an item's tile: wear it, buy it, or how to get it.
        private void ItemAction(Transform t, CosmeticItem item)
        {
            if (Cosmetics.IsEquipped(ItemReveal.CategoryOf(item), item)) ShopLook.Worn(t);
            else if (Cosmetics.Owns(item)) ShopLook.Equip(t, () => Equip(item));
            else if (item.storeOnly) ShopLook.Note(t, Loc.F("Reach level {0}", LevelRewards.LevelOf(item.id)), UIKit.Muted);
            else if (SeasonalEvents.EventOf(item.id) is SeasonalEvents.SeasonEvent fromEvent)
                ShopLook.Note(t, Loc.F("{0} reward", Loc.T(fromEvent.Name)), fromEvent.Accent, 21f); // earned by playing during that event, every year
            else ShopLook.Price(t, Cosmetics.PriceOf(item), () => AskThenBuy(item));
        }

        // Whose name and picture the previews use: yours, or a friend's on their player card.
        private PlayerCard.Info previewFor;
        private string PreviewName => previewFor != null && !string.IsNullOrEmpty(previewFor.name) ? previewFor.name : GameSettings.PlayerName;
        private int? wearingPicture; // the picture being tried on
        private int PreviewAvatar => wearingPicture ?? (previewFor != null ? previewFor.avatar : GameSettings.AvatarIfUnlocked);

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
                    // A fan of that deck's cards, drawn by the game's own card code.
                    var fan = UIBuild.Rect("Fan", tile, area, centre);
                    var cards = new RectTransform[3];
                    for (int i = 0; i < cards.Length; i++)
                    {
                        CardView card = CardFactory.Spawn(null, ThemeFor(deck), fan);
                        card.SetInteractable(false);
                        card.ShowCard(new Card(9100 + i, i == 0 ? Rank.Queen : i == 1 ? Rank.King : Rank.Ace, i == 0 ? Suit.Hearts : i == 1 ? Suit.Clubs : Suit.Spades), true);
                        var art = (RectTransform)card.transform;
                        art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
                        art.localScale = Vector3.one * (122f / CardView.Height);
                        foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                        cards[i] = art;
                    }
                    DeckShow.Create(fan, cards);
                    break;
                }
                case BannerSkin banner:
                {
                    var plate = UIBuild.Image("Banner", tile, banner is IAnimatedArt ? null : banner.Plate, banner.tint, new Vector2(280f, 58f), centre);
                    plate.type = Image.Type.Sliced;
                    CosmeticAnimator.Apply(plate, banner, true); // painted in the background (lots show at once); animated banners move here too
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
                case EffectSkin effect:
                    EffectPreview(tile, effect, area, centre);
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
                    // A no-table world: the whole place, stirring now and then.
                    var window = UIBuild.Rect("World", tile, area, centre);
                    window.gameObject.AddComponent<RectMask2D>();
                    var view = UIBuild.Rect("View", window, new Vector2(1920f, 960f), Vector2.zero);
                    view.localScale = Vector3.one * (area.x / 1920f);
                    var world = WorldView.Create(view, 0, place.world, true);
                    TableShow.Create(window.gameObject, on => world.Moving = on);
                    break;
                }
                case TableSkin live when live.life != TableLife.None && CosmeticLibrary.Instance != null && CosmeticLibrary.Instance.feltMask != null:
                {
                    // An animated table, built at full size and shrunk. It moves now and then.
                    UIBuild.Image("Preview", tile, live.preview, Color.white, area, centre).preserveAspect = true;
                    var moving = TableLifeFx.Create(tile, new Vector2(1800f, 900f), centre, CosmeticLibrary.Instance.feltMask, live.life, CosmeticLibrary.Instance.waterCaustics);
                    moving.transform.localScale = Vector3.one * (area.x / 1800f);
                    TableShow.Create(moving.gameObject, on => moving.enabled = on);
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

        // Tap a picture to see it big. Burns and wins play for real.
        private void AddPreviewTap(CosmeticItem item, Transform tile)
        {
            var hit = UIBuild.Image("SeeBigger", tile, null, new Color(0f, 0f, 0f, 0.001f), new Vector2(300f, 150f), new Vector2(0f, 50f));
            hit.raycastTarget = true;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Button, 0.7f);
                OpenPreview(item);
            });
            PlayBadge(item, tile);
        }

        // Burns and wins have a little arrow: there's more to see.
        private static void PlayBadge(CosmeticItem item, Transform tile)
        {
            if (!(item is EffectSkin) && !(item is CelebrationSkin)) return;
            AvatarArt.PaintAll(() => MovingPictures(item), null, false); // ready by the time you tap it
            var badge = UIBuild.Image("Play", tile, UIKit.CircleSprite, new Color(0f, 0f, 0f, 0.55f), new Vector2(38f, 38f), new Vector2(124f, 0f));
            badge.raycastTarget = false;
            UIBuild.Image("Arrow", badge.transform, FxSprites.Chevron, Color.white, new Vector2(20f, 20f), new Vector2(2f, 0f)).raycastTarget = false;
        }

        // ...and its still picture, for the tile itself.
        private static void Pictures(CosmeticItem item)
        {
            if (item is EffectSkin effect) BurnArt.Star(effect.style);
            MovingPictures(item);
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

        // An item just won: show it as soon as the menu is up and nothing else is open.
        private void Update()
        {
            ShopShow.Held = previewOverlay != null;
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
        public int TestEquippedTiles() => grid.GetComponentsInChildren<TextMeshProUGUI>().Count(l => l.text == Loc.T("Equipped"));

        public bool TestPressTile(int n)
        {
            var buttons = grid.GetComponentsInChildren<Button>().Where(b => b.GetComponentInChildren<TextMeshProUGUI>()?.text == Loc.T("Equip")).ToList();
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

        // Over the Customise screen while it's open, otherwise over the whole menu.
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

        // The burn's picture over a glowing edge. Now and then the real burn plays (BurnShow).
        private void EffectPreview(Transform tile, EffectSkin effect, Vector2 area, Vector2 centre)
        {
            FxStyle style = effect.style;
            var (sprite, hot, cool, edge, rainbow) = TableFx.Palette(style);
            var box = ShopLook.Box("Preview", tile, new Color(0.03f, 0.035f, 0.05f), area, centre, 16f);
            box.gameObject.AddComponent<RectMask2D>();
            var picture = UIBuild.Rect("Picture", box.transform, area, Vector2.zero);
            BurnShow.Create(box.rectTransform, picture, style, area, cardTheme);
            UIBuild.Image("Edge", picture, FxSprites.Dot, edge, new Vector2(260f, 46f), new Vector2(0f, -48f));
            var rng = new System.Random((int)style * 101 + 7);
            for (int i = 0; i < 22; i++)
            {
                float k = (float)rng.NextDouble();
                Color c = rainbow ? TableFx.BrightColour(rng.Next(6)) : Color.Lerp(hot, cool, k * 0.8f);
                if (rainbow) c.a = 1f - k * 0.5f;
                float size = Mathf.Lerp(26f, 10f, k);
                var p = UIBuild.Image("P", picture, sprite, c,
                    sprite == null ? new Vector2(size, size * 0.55f) : new Vector2(size, size),
                    new Vector2((float)rng.NextDouble() * 240f - 120f, -40f + k * 100f));
                p.rectTransform.localEulerAngles = new Vector3(0f, 0f, sprite == FxSprites.Dot || sprite == FxSprites.Streak ? 0f : FxSprites.IsNote(sprite) ? rng.Next(-14, 15) : rng.Next(360));
            }
            var star = UIBuild.Image("Star", picture, null, Color.clear, Vector2.one * (area.y * 0.82f), Vector2.zero);
            star.raycastTarget = false;
            if (effect.preview == null) star.gameObject.AddComponent<BurnStar>().Style = style;
            else { star.sprite = effect.preview; star.color = Color.white; star.preserveAspect = true; }
        }

        // The win celebration itself, small (see WinShow).
        private static void CelebrationPreview(Transform tile, CelebrationStyle style, Vector2 area, Vector2 centre)
        {
            var box = ShopLook.Box("Preview", tile, new Color(0.03f, 0.035f, 0.05f), area, centre, 16f);
            box.gameObject.AddComponent<RectMask2D>();
            WinShow.Create(box.rectTransform, style, area);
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

            restoreButton = ShopLook.Pill(title.transform.parent, "Restore purchases", new Vector2(290f, 56f), new Vector2(width * 0.5f - 590f, height * 0.5f - 56f), Shop.Restore, ShopLook.PillColour, Color.white, 24f).gameObject;
        }

        private void Deal(DailyShop.Deal deal, Vector2 pos) => AddSlot(pos, slot => BuildDealTile(deal, slot));
        private void Product(ShopProduct product, Vector2 pos) => AddSlot(pos, slot => BuildProductTile(product, slot));

        // One of today's deals, with the old price and the deal price.
        private void BuildDealTile(DailyShop.Deal deal, Transform slot)
        {
            var item = deal.Item;
            bool owned = Cosmetics.Owns(item);
            bool best = deal.Best, super = deal.PercentOff >= DailyShop.SuperOff;
            Color hot = super ? new Color(0.80f, 0.16f, 0.78f) : new Color(0.86f, 0.18f, 0.14f);
            Transform t = ShopLook.Tile(slot, out Transform holder, super ? new Color(1f, 0.42f, 0.95f) : best ? new Color(1f, 0.45f, 0.25f) : new Color(1f, 0.78f, 0.3f, 0.5f));
            BuildPreview(item, holder);
            AddPreviewTap(item, holder);
            string off = "-" + deal.PercentOff + "%";
            ShopLook.Tag(t, best ? off + "  " + Loc.T(super ? "Super deal" : "Deal of the day") : off, best ? hot : UIKit.Gold, best ? Color.white : UIKit.Ink);
            ShopLook.Name(t, item.displayName);
            if (owned)
            {
                if (Cosmetics.IsEquipped(deal.Category, item)) ShopLook.Worn(t);
                else ShopLook.Equip(t, () =>
                {
                    Cosmetics.Equip(deal.Category, item);
                    AudioManager.Play(Sfx.Select);
                    message.text = Loc.F("{0} equipped.", Loc.T(item.displayName));
                    Refresh();
                });
                return;
            }
            ShopLook.Price(t, deal.Price, () => OpenPreview(item, false, false, () =>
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
            }, deal.Price), deal.WasPrice);
        }

        // x of item i in a centred row of n tiles (same spacing as the grid).
        private float RowX(int i, int n) => (i - (n - 1) * 0.5f) * CellWidth;

        private void BuildBonusTile(Transform slot)
        {
            Transform t = ShopLook.Tile(slot, out Transform holder);
            UIBuild.Image("Coin", holder, BurnArt.BigCoin, Color.white, Vector2.one * 74f, new Vector2(0f, 82f));
            UIKit.Label(holder, "+" + RewardedAds.Reward + " coins\n" + RewardedAds.RemainingToday + " left today", 24f,
                new Vector2(280f, 66f), new Vector2(0f, 12f), TextAlignmentOptions.Center, UIKit.Text, true);
            ShopLook.Name(t, "Bonus Coins");

            var button = ShopLook.Main(t, Shop.HasAdFree ? "Claim" : "Watch an ad", () =>
            {
                RewardedAds.Claim(ok =>
                {
                    if (this == null) return;
                    message.text = ok ? Loc.F("+{0} coins!", RewardedAds.Reward)
                        : RewardedAds.LastClosedEarly ? Loc.T("The ad was closed before the end, so no coins this time.") : Loc.T("No bonus available right now.");
                    Refresh();
                });
            });
            button.interactable = RewardedAds.CanClaim;
        }

        private void BuildProductTile(ShopProduct product, Transform slot)
        {
            bool owned = product.Type == ShopProductType.NonConsumable && Shop.IsOwned(product.Id);
            Transform t = ShopLook.Tile(slot, out Transform holder);
            bool bag = !product.AdFree;
            if (bag) // a glowing sack of coins, fuller for the bigger bags
            {
                int fill = product.Coins < 5000 ? 1 : product.Coins < 20000 ? 2 : 3;
                var glow = UIBuild.Image("Glow", holder, FxSprites.Dot, new Color(1f, 0.8f, 0.35f, 0.22f + 0.08f * fill), new Vector2(270f, 146f), new Vector2(0f, 50f));
                glow.gameObject.AddComponent<Pulse>().Amount = 0.02f;
                var sack = UIBuild.Image("Bag", holder, BurnArt.CoinBag(fill), Color.white, Vector2.one * 106f, new Vector2(0f, 68f));
                sack.gameObject.AddComponent<Pulse>().Amount = 0.04f;
            }
            else // the no-ads badge: AD crossed out
            {
                var disc = UIBuild.Image("NoAds", holder, BurnArt.NoAdsDisc, Color.white, Vector2.one * 78f, new Vector2(0f, 82f));
                var letters = UIKit.Label(disc.transform, "AD", 28f, new Vector2(74f, 46f), new Vector2(0f, -1f), TextAlignmentOptions.Center, new Color(0.13f, 0.10f, 0.15f), true);
                letters.characterSpacing = -4f;
                UIBuild.Image("Slash", disc.transform, BurnArt.NoAdsSlash, Color.white, Vector2.one * 78f, Vector2.zero);
            }
            var desc = UIKit.Label(holder, product.Description, bag ? 24f : 20f, new Vector2(280f, bag ? 32f : 60f), new Vector2(0f, bag ? -7f : 10f), TextAlignmentOptions.Center, bag ? UIKit.Gold : UIKit.Text, true);
            desc.textWrappingMode = TextWrappingModes.Normal;
            ShopLook.Name(t, product.Title);

            if (owned) ShopLook.Worn(t, "Owned");
            else
            {
                var price = ShopLook.Main(t, Shop.PriceLabel(product), () => Shop.Buy(product));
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

        // One card theme per deck so each preview keeps its own look (the shared one follows the equipped deck).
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
            Cosmetics.Equip(ItemReveal.CategoryOf(item), item);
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
