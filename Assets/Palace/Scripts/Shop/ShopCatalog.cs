namespace Palace
{
    public enum ShopProductType { Consumable, NonConsumable }

    public sealed class ShopProduct
    {
        public string Id;             // must match the product ID in Google Play Console and App Store Connect
        public string Title;
        public string Description;
        public ShopProductType Type;
        public string FallbackPrice;  // shown only until the store reports the real local price
        public int Coins;             // coins granted
        public string[] Unlocks = new string[0]; // cosmetic ids granted
    }

    // Everything for sale for real money. This is the ONE place product IDs live.
    public static class ShopCatalog
    {
        // Kept deliberately simple: three coin bags, and the bigger ones are better value per pound.
        public static readonly ShopProduct[] Products =
        {
            new ShopProduct { Id = "palace.coins.small", Title = "Small Bag of Coins", Description = "2,500 coins",
                Type = ShopProductType.Consumable, FallbackPrice = "£0.99", Coins = 2500 },
            new ShopProduct { Id = "palace.coins.medium", Title = "Medium Bag of Coins", Description = "10,000 coins",
                Type = ShopProductType.Consumable, FallbackPrice = "£2.99", Coins = 10000 },
            new ShopProduct { Id = "palace.coins.big", Title = "Big Bag of Coins", Description = "30,000 coins: best value",
                Type = ShopProductType.Consumable, FallbackPrice = "£5.99", Coins = 30000 }
        };

        public static ShopProduct Find(string id)
        {
            foreach (var p in Products) if (p.Id == id) return p;
            return null;
        }
    }
}
