using System.Collections.Generic;

namespace Palace
{
    // Places to play with no table at all (WorldView draws them). Add new ones at the end. Home is only for the main menu.
    public enum TableWorld { None, Kraken, Dragon, Hole, Forest, Train, Moon, Gold, Paper, Isles, Circle, Candy, Clock, Drive, Frost, Fire, Carnival, Storm, Lotus, Pirate, Haunt, Eclipse, Twins, Pulsar, Wormhole, Shatter, Fates, Mirrors, Starfall, Heaven, Eyes, Aurora, Ember, Space, Neon, Reef, Home }

    // The no-table worlds sold with the tables.
    public static class Worlds
    {
        // Before the x10 multiplier: about 20,000 coins (ShopPrices spreads them a little).
        public const int Price = 2000;
        public const string IdPrefix = "table_world_";

        // These five began as tables with moving pictures on them, about 15,000 coins, and keep their old ids and price.
        public const int FirstPrice = 1500;
        public const string FirstPrefix = "table_live_";

        private static readonly (string id, string name, TableWorld world)[] First =
        {
            ("table_live_aurora", "Northern Lights", TableWorld.Aurora),
            ("table_live_ember", "Ember Peak", TableWorld.Ember),
            ("table_live_space", "Deep Space Drift", TableWorld.Space),
            ("table_live_neon", "Neon Nights", TableWorld.Neon),
            ("table_live_reef", "Coral Reef", TableWorld.Reef),
        };

        // Bought with coins only, never won.
        public static bool Is(CosmeticItem item) => item is TableSkin t && t.world != TableWorld.None;

        private static readonly (string key, string name, TableWorld world)[] All =
        {
            ("kraken", "Kraken's Deep", TableWorld.Kraken),
            ("dragon", "Dragon's Hollow", TableWorld.Dragon),
            ("hole", "Edge of Nothing", TableWorld.Hole),
            ("starfall", "Starbreaker", TableWorld.Starfall),
            ("fates", "Thousand Fates", TableWorld.Fates),
            ("mirrors", "Hall of Illusions", TableWorld.Mirrors),
            ("all_seeing", "The All-Seeing", TableWorld.Eyes),
            ("eclipse", "Total Eclipse", TableWorld.Eclipse),
            ("twins", "Twin Abyss", TableWorld.Twins),
            ("pulsar", "Heart of a Star", TableWorld.Pulsar),
            ("wormhole", "The Wormhole", TableWorld.Wormhole),
            ("shatter", "Shattered World", TableWorld.Shatter),
            ("forest", "Firefly Forest", TableWorld.Forest),
            ("circle", "Wizard's Circle", TableWorld.Circle),
            ("isles", "Floating Isles", TableWorld.Isles),
            ("moon", "Crimson Moon", TableWorld.Moon),
            ("gold", "Valley of Gold", TableWorld.Gold),
            ("train", "Midnight Line", TableWorld.Train),
            ("paper", "Paper Sky", TableWorld.Paper),
            ("lotus", "Moonlit Lotus", TableWorld.Lotus),
            ("frost", "Frostlight Cavern", TableWorld.Frost),
            ("fire", "Ember Falls", TableWorld.Fire),
            ("clock", "Clockwork Heart", TableWorld.Clock),
            ("pirate", "Ghost Ship Bay", TableWorld.Pirate),
            ("candy", "Sugar Kingdom", TableWorld.Candy),
            ("drive", "Neon Horizon", TableWorld.Drive),
            ("carnival", "Midnight Carnival", TableWorld.Carnival),
            ("storm", "Eye of the Storm", TableWorld.Storm),
            ("haunt", "Hollow Manor", TableWorld.Haunt),
        };

        // Puts them in the shop's list, ahead of the sets.
        public static void AddTo(List<TableSkin> tables)
        {
            tables.RemoveAll(t => t.id.StartsWith(IdPrefix) || t.id.StartsWith(FirstPrefix));
            int at = tables.FindIndex(t => t.id.StartsWith("table_strike_"));
            if (at < 0) at = tables.Count;
            foreach (var (id, name, world) in First)
                tables.Insert(at++, new TableSkin { id = id, displayName = name, price = FirstPrice, premium = true, world = world });
            foreach (var (key, name, world) in All)
                tables.Insert(at++, new TableSkin { id = IdPrefix + key, displayName = name, price = Price, premium = true, world = world });
        }
    }
}
