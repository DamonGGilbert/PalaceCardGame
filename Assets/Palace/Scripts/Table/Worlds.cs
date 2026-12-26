using System.Collections.Generic;

namespace Palace
{
    // Places to play with no table at all (WorldView draws them). Add new ones at the end.
    public enum TableWorld { None, Kraken, Dragon, Hole, Forest, Train, Moon, Gold, Paper, Isles, Circle, Candy, Clock, Drive, Frost, Fire, Carnival, Storm, Lotus, Pirate, Haunt, Eclipse, Twins, Pulsar, Wormhole, Shatter, Fates, Mirrors, Starfall, Heaven, Eyes }

    // The no-table worlds sold with the tables: everything about them is drawn in code.
    public static class Worlds
    {
        // Before Cosmetics.PriceMultiplier (x10): about 20,000 coins in the game (ShopPrices spreads them a little).
        public const int Price = 2000;
        public const string IdPrefix = "table_world_";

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

        // Puts them in the shop's list, straight after the animated tables.
        public static void AddTo(List<TableSkin> tables)
        {
            tables.RemoveAll(t => t.id.StartsWith(IdPrefix));
            int at = tables.FindLastIndex(t => t.id.StartsWith(LiveTables.IdPrefix)) + 1;
            if (at == 0) at = tables.Count;
            foreach (var (key, name, world) in All)
                tables.Insert(at++, new TableSkin { id = IdPrefix + key, displayName = name, price = Price, premium = true, world = world });
        }
    }
}
