using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // The big rewards for reaching level 60 and beyond: the Aurora Wings set. It's only ever earned, never sold.
    public static class LevelRewards
    {
        public const int Top = 100, TopCoins = 10000; // coins for reaching level 100, on top of the usual level-up coins

        public const string Back = "cb_level_aurora", Frame = "frame_level_aurora", Banner = "cbn_level_aurora", Name = "name_level_aurora",
                            Burn = "fx_level_aurora", Win = "win_level_aurora", Crowned = "frame_level_crown", World = "table_level_stars";

        private static readonly (int level, CosmeticCategory kind, string id)[] Items =
        {
            (60, CosmeticCategory.CardBack, Back),
            (70, CosmeticCategory.Frame, Frame),
            (75, CosmeticCategory.Banner, Banner),
            (75, CosmeticCategory.NameStyle, Name),
            (80, CosmeticCategory.Effects, Burn),
            (90, CosmeticCategory.Celebration, Win),
            (95, CosmeticCategory.Frame, Crowned),
            (Top, CosmeticCategory.Table, World)
        };

        public struct Reward
        {
            public int Level;
            public CosmeticItem Item; // or, with Item null, a profile picture:
            public int Picture;
        }

        // The level that earns an item, or 0 if it isn't a level reward.
        public static int LevelOf(string id)
        {
            if (id == null || !id.Contains("_level_")) return 0;
            foreach (var r in Items) if (r.id == id) return r.level;
            return 0;
        }

        public static bool Earned(string id)
        {
            int level = LevelOf(id);
            return level > 0 && Progress.Level >= level;
        }

        public static int BonusCoins(int level) => level == Top ? TopCoins : 0;

        // Everything a level unlocks.
        public static List<Reward> At(int level)
        {
            var list = new List<Reward>();
            var lib = CosmeticLibrary.Instance;
            foreach (var r in Items)
                if (r.level == level && lib != null && lib.Find(r.kind, r.id) is CosmeticItem item) list.Add(new Reward { Level = level, Item = item, Picture = -1 });
            for (int i = 0; i < AvatarArt.Count; i++)
                if (AvatarArt.Pictures[i].level == level) list.Add(new Reward { Level = level, Picture = i });
            return list;
        }

        // The next level after this one that unlocks something, or 0 if there are none left.
        public static int NextAfter(int level)
        {
            for (int l = level + 1; l <= Top; l++) if (At(l).Count > 0) return l;
            return 0;
        }

        public static string NameOf(Reward r) => r.Item != null ? Loc.T(r.Item.displayName) : Loc.T(AvatarArt.Pictures[r.Picture].name);
        public static string KindOf(Reward r) => Loc.T(r.Item != null ? RewardBag.CategoryName(ItemReveal.CategoryOf(r.Item)) : "profile picture");

        // Colour of a level's badge: brown and gold, then midnight blue from 60, and violet at 100.
        public static Color BadgeColour(int level) => level >= Top ? new Color(0.42f, 0.10f, 0.52f) : level >= 60 ? new Color(0.08f, 0.12f, 0.42f) : new Color(0.16f, 0.1f, 0.05f);

        // Adds the set to the library. storeOnly keeps it out of the shop, the daily deals, the prize wheel and mystery cards.
        public static void AddTo(CosmeticLibrary lib)
        {
            if (!lib.nameStyles.Exists(n => n.id == Name))
                lib.nameStyles.Add(Earn(new NameStyle { id = Name, displayName = "Aurora Wings", face = ThemeArt.C(0xE9C8FF), outline = ThemeArt.C(0x3A1078), outlineWidth = 0.32f }));
            if (!lib.effects.Exists(e => e.id == Burn)) lib.effects.Add(Earn(new EffectSkin { id = Burn, displayName = "Ascension", style = FxStyle.Ascension }));
            if (!lib.celebrations.Exists(c => c.id == Win)) lib.celebrations.Add(Earn(new CelebrationSkin { id = Win, displayName = "Take Flight", style = CelebrationStyle.TakeFlight }));
            lib.tables.RemoveAll(t => t.id == World);
            lib.tables.Add(Earn(new TableSkin { id = World, displayName = "Above the Stars", world = TableWorld.Heaven }));
        }

        public static T Earn<T>(T item) where T : CosmeticItem
        {
            item.price = 1; // only so it doesn't count as free
            item.storeOnly = true;
            item.premium = true;
            return item;
        }
    }
}
