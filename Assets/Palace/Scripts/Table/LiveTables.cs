using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>What moves on an animated table (see TableLifeFx).</summary>
    public enum TableLife { None, Aurora, Embers, Space, Neon, Reef }

    /// <summary>
    /// The animated tables: five original designs whose felt is painted by the editor (PalaceLiveTableArt) and brought
    /// to life in the game by TableLifeFx. The most expensive tables in the game. They are bought with coins only:
    /// the prize wheel, daily deals and reward bags never give them. Keep the keys once released (saves use the ids).
    /// </summary>
    public static class LiveTables
    {
        /// <summary>Before Cosmetics.PriceMultiplier (x10): 25,000 coins in the game.</summary>
        public const int Price = 2500;
        public const string IdPrefix = "table_live_";

        public sealed class Set
        {
            public string key, name;
            public ArtStyle felt;
            public TableLife life;
            public string Id => IdPrefix + key;
        }

        private static List<Set> all;
        public static List<Set> All => all ?? (all = new List<Set>
        {
            new Set { key = "aurora", name = "Northern Lights", life = TableLife.Aurora, felt = S(Motif.Starfield, 0x041420, 0x0B2E3C, 0xE0FFF2, 70) },
            new Set { key = "ember", name = "Ember Peak", life = TableLife.Embers, felt = S(Motif.Smoke, 0x160806, 0x3C140A, 0xFF7A2A, 170) },
            new Set { key = "space", name = "Deep Space Drift", life = TableLife.Space, felt = S(Motif.Planets, 0x03030C, 0x16123E, 0xFFD27A, 230) },
            new Set { key = "neon", name = "Neon Nights", life = TableLife.Neon, felt = S(Motif.Grid, 0x0A0414, 0xFF2AD4, 0xFFC8F4, 120) },
            new Set { key = "reef", name = "Coral Reef", life = TableLife.Reef, felt = S(Motif.Waves, 0x0A4A5E, 0x0F6C80, 0x9AF0F0, 170) },
        });

        /// <summary>True for an animated table (bought with coins only, never won).</summary>
        public static bool IsLive(CosmeticItem item) => item is TableSkin t && t.life != TableLife.None;

        private static ArtStyle S(Motif m, int a, int b, int c, float cell) =>
            new ArtStyle { motif = m, a = StrikeCollections.C(a), b = StrikeCollections.C(b), c = StrikeCollections.C(c), cell = cell };
    }
}
