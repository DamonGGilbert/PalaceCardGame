using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Shop's "Purchase history": what was bought with real money, and what coins were spent on.
    public static class PurchaseHistoryPanel
    {
        private const float ListWidth = 1020f, ListHeight = 436f, RowHeight = 94f, Gap = 10f;
        private const int Page = 30; // rows made at a time, so a long list opens straight away

        public static GameObject Open(Transform parent, Action close)
        {
            var shade = UIBuild.StretchImage("Purchase history", parent, null, new Color(0f, 0f, 0f, 0.78f));
            shade.raycastTarget = true;
            shade.transform.SetAsLastSibling();
            UIKit.Bleed(shade.rectTransform);
            var outside = shade.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(() => close());
            Transform panel = UIKit.PopupPanel(shade.transform, new Vector2(1160f, 830f));
            UIKit.Label(panel, "Purchase history", 46f, new Vector2(1000f, 64f), new Vector2(0f, 352f), TextAlignmentOptions.Center, UIKit.Gold, true);

            var view = UIBuild.Image("List", panel, null, Color.clear, new Vector2(ListWidth, ListHeight), new Vector2(0f, -6f));
            view.raycastTarget = true; // so it can be dragged from the gaps too
            view.gameObject.AddComponent<RectMask2D>();
            var list = UIBuild.Rect("Content", view.transform, new Vector2(ListWidth, ListHeight), Vector2.zero);
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(0.5f, 1f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 60f;
            var bar = (RectTransform)ShopLook.ScrollBar(scroll, panel).transform;
            bar.sizeDelta = new Vector2(10f, ListHeight);
            bar.anchoredPosition = new Vector2(ListWidth * 0.5f + 24f, -6f);

            var note = UIKit.Label(panel, "", 22f, new Vector2(1040f, 62f), new Vector2(0f, -268f), TextAlignmentOptions.Center, UIKit.Muted);
            bool orders = WebPages.StoreOrders != null;
            UIKit.Button(panel, "Close", new Vector2(260f, 72f), new Vector2(orders ? 190f : 0f, -350f), () => close(), true);
            GameObject receipts = orders
                ? UIKit.Button(panel, WebPages.StoreOrdersLabel, new Vector2(360f, 72f), new Vector2(-140f, -350f), WebPages.OpenStoreOrders, false, 27f).gameObject
                : null;

            Button[] tabs = null;
            void Show(int tab)
            {
                if (tabs != null) ShopLook.Choose(tabs, tab);
                bool money = tab == 0;
                note.text = Loc.T(money
                    ? "This list is saved on your phone, and we never see it. " + StoreName + " has your receipts, and looks after payments and refunds."
                    : "This list is saved on your phone, and we never see it. It shows what you've bought with coins, newest first.");
                if (receipts != null) receipts.SetActive(money);
                Fill(list, scroll, money ? MoneyRows() : CoinRows(), money ? "Nothing bought with real money yet." : "No coins spent yet.", Page);
            }
            tabs = ShopLook.Strip(panel, new[] { "Real money", "Coins spent" }, new Vector2(620f, 62f), new Vector2(0f, 268f), Show);
            Show(0);
            return shade.gameObject;
        }

        private static string StoreName => Application.platform == RuntimePlatform.IPhonePlayer ? "Apple" : Application.platform == RuntimePlatform.Android ? "Google Play" : "The app store";

        private struct Row
        {
            public string Name, Detail, Amount, Under;
            public Sprite Icon;
        }

        private static List<Row> MoneyRows()
        {
            var rows = PurchaseHistory.Money.Select(e => new Row
            {
                Name = e.name,
                Detail = e.Date + (e.order.Length > 0 ? "  ·  Order " + e.order : ""),
                Amount = e.restored ? "Restored" : e.price.Length > 0 ? e.price : "See receipt",
                Under = e.kind,
                Icon = IconOf(e.name)
            }).ToList();
            // Bought on another phone, or before this list began.
            foreach (var p in ShopCatalog.Products)
                if (p.Type == ShopProductType.NonConsumable && Shop.IsOwned(p.Id) && !rows.Exists(r => r.Name == p.Title))
                    rows.Add(new Row { Name = p.Title, Detail = "Bought earlier, or on another phone", Amount = "Owned", Under = "Yours to keep", Icon = IconOf(p.Title) });
            return rows;
        }

        private static List<Row> CoinRows() => PurchaseHistory.CoinsSpent.Select(e => new Row
        {
            Name = e.name, Detail = e.Date, Amount = Cosmetics.Amount(e.coins), Under = e.kind, Icon = GameArt.Coin
        }).ToList();

        private static Sprite IconOf(string title)
        {
            int bag = 0;
            foreach (var p in ShopCatalog.Products)
            {
                if (p.Coins > 0) bag++;
                if (p.Title == title) return p.AdFree ? GameArt.NoAds : GameArt.CoinBag(bag);
            }
            return GameArt.Coin;
        }

        private static void Fill(RectTransform list, ScrollRect scroll, List<Row> rows, string empty, int most)
        {
            foreach (Transform old in list) UnityEngine.Object.Destroy(old.gameObject);
            int shown = Mathf.Min(rows.Count, most);
            bool more = rows.Count > shown;
            list.sizeDelta = new Vector2(ListWidth, Mathf.Max(ListHeight, (shown + (more ? 1 : 0)) * (RowHeight + Gap) - Gap));
            if (most == Page)
            {
                scroll.StopMovement();
                list.anchoredPosition = Vector2.zero;
            }
            if (rows.Count == 0)
            {
                Top(UIKit.Label(list, empty, 30f, new Vector2(ListWidth, 60f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Muted).rectTransform, ListHeight * 0.5f);
                return;
            }
            for (int i = 0; i < shown; i++) Line(list, rows[i], i);
            if (more)
            {
                var button = ShopLook.Pill(list, "Show older", new Vector2(260f, 62f), Vector2.zero, () => Fill(list, scroll, rows, empty, most + Page), ShopLook.PillColour, Color.white, 25f);
                Top((RectTransform)button.transform, shown * (RowHeight + Gap) + RowHeight * 0.5f);
            }
        }

        private static void Line(RectTransform list, Row row, int index)
        {
            var box = ShopLook.Box("Row", list, ShopLook.StripColour, new Vector2(ListWidth, RowHeight), Vector2.zero, 20f);
            Top(box.rectTransform, index * (RowHeight + Gap) + RowHeight * 0.5f);
            float left = -ListWidth * 0.5f, right = ListWidth * 0.5f;
            var icon = UIBuild.Image("Icon", box.transform, row.Icon, Color.white, Vector2.one * 60f, new Vector2(left + 52f, 0f));
            icon.preserveAspect = true;
            UIKit.Label(box.transform, row.Name, 29f, new Vector2(620f, 42f), new Vector2(left + 410f, 17f), TextAlignmentOptions.Left, UIKit.Text, true);
            UIKit.Label(box.transform, row.Detail, 21f, new Vector2(620f, 32f), new Vector2(left + 410f, -20f), TextAlignmentOptions.Left, UIKit.Muted);
            UIKit.Label(box.transform, row.Amount, 29f, new Vector2(270f, 42f), new Vector2(right - 161f, 17f), TextAlignmentOptions.Right, UIKit.Gold, true);
            UIKit.Label(box.transform, row.Under, 21f, new Vector2(270f, 32f), new Vector2(right - 161f, -20f), TextAlignmentOptions.Right, UIKit.Muted);
        }

        // Places something by how far its middle is below the top of the list.
        private static void Top(RectTransform rt, float down)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -down);
        }
    }
}
