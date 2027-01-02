using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Palace
{
    // Prices go by movement: still items are cheapest, full moving scenes are dearest.
    public static class ShopPrices
    {
        public enum Moves { Still, Little, Scene }

        private const int Step = 25; // prices go up in steps of 250 coins (they're stored before Cosmetics.PriceMultiplier, x10)

        // Plainest to grandest. Anything not listed goes first, in its old price order.
        private static readonly string[] SmallBurns =
        {
            "fx_confetti", "fx_water", "fx_shredder", "fx_neon", "fx_bonk", "fx_gold", "fx_shadow", "fx_strike_matchwhite", "fx_strike_matchblue", "fx_strike_matchred", "fx_frog",
            "fx_strike_biohazard", "fx_strike_blast", "fx_strike_vapor"
        };
        // These keep the price they're listed at (7,000 to 10,000 coins), so the others don't move.
        private static readonly string[] SillyBurns = { "fx_ton", "fx_knockout", "fx_sweep", "fx_toast" };
        private static readonly string[] GrandBurns =
        {
            "fx_galaxy", "fx_lightning", "fx_quickdraw", "fx_strike_carbon", "fx_abduction", "fx_all_seeing", "fx_strike_sanctuary", "fx_strike_frontier", "fx_strike_ronin", "fx_strike_encore",
            "fx_strike_candy", "fx_strike_sunset", "fx_strike_veil", "fx_strike_syrenka", "fx_strike_cog", "fx_strike_rain", "fx_strike_inferno", "fx_strike_magic", "fx_violet_rift",
            "fx_strike_circuit", "fx_strike_pharaoh", "fx_strike_vein", "fx_strike_clan", "fx_strike_paper", "fx_strike_train", "fx_strike_thunder", "fx_strike_frost", "fx_strike_dragon",
            "fx_strike_kraken", "fx_strike_hole"
        };
        private static readonly string[] SmallWins =
        {
            "win_bubbles", "win_starburst", "win_coins", "win_fireworks", "win_strike_carbon", "win_strike_veil", "win_strike_blast", "win_strike_biohazard", "win_strike_sanctuary", "win_strike_frost",
            "win_strike_matchwhite", "win_strike_matchblue", "win_strike_matchred", "win_strike_circuit", "win_strike_frontier", "win_strike_ronin", "win_strike_syrenka"
        };
        private static readonly string[] GrandWins =
        {
            "win_strike_vapor", "win_strike_thunder", "win_strike_inferno", "win_all_seeing", "win_strike_encore", "win_strike_rain", "win_strike_cog", "win_strike_vein", "win_strike_candy",
            "win_strike_sunset", "win_strike_magic", "win_strike_clan", "win_strike_paper", "win_strike_train", "win_strike_pharaoh", "win_strike_dragon", "win_strike_kraken", "win_strike_hole"
        };
        private static readonly string[] WorldOrder =
        {
            "paper", "candy", "gold", "drive", "isles", "lotus", "moon", "train", "clock", "frost", "fire", "carnival", "haunt", "storm", "pirate", "circle", "forest", "kraken", "dragon",
            "shatter", "wormhole", "pulsar", "twins", "hole", "eclipse", "all_seeing", "starfall", "fates", "mirrors"
        };
        private static readonly string[] SetOrder = // card backs, banners and frames, by the end of their id
        {
            "matchwhite", "matchblue", "matchred", "frontier", "vapor", "encore", "sunset", "anim_galaxy", "anim_flames", "candy", "syrenka", "clan", "rain", "cog", "magic", "vein", "anim_chrysalis",
            "anim_all_seeing", "anim_violet_rift", "pharaoh", "paper", "train", "dragon", "hole", "kraken"
        };

        // Card backs and banners where a light, a glow or a few sparks move. The rest of the moving ones are whole scenes.
        private static readonly string[] BarelyMoving =
        {
            "anim_gold", "anim_hearts", "anim_rainbow", "anim_glitter", "anim_neon", "strike_circuit", "strike_inferno", "strike_carbon", "strike_frost", "strike_biohazard",
            "strike_thunder", "strike_blast", "strike_sanctuary", "strike_veil", "strike_ronin", "cbn_strike_frontier", "cbn_strike_encore"
        };

        public static Moves Of(CosmeticItem item)
        {
            switch (item)
            {
                case TableSkin t: return t.world != TableWorld.None && !t.id.StartsWith(Worlds.FirstPrefix) ? Moves.Scene : t.premium ? Moves.Little : Moves.Still;
                case EffectSkin e: return SmallBurns.Contains(e.id) || SillyBurns.Contains(e.id) ? Moves.Little : Moves.Scene;
                case CelebrationSkin w: return SmallWins.Contains(w.id) ? Moves.Little : Moves.Scene;
                case FrameSkin f: return f.animation == FrameAnimation.None ? Moves.Still : f.grand ? Moves.Scene : Moves.Little;
                case PictureSkin card: return LivingLooks.Of(card) == null ? Moves.Still : BarelyMoving.Any(card.id.EndsWith) ? Moves.Little : Moves.Scene;
                default: return Moves.Still;
            }
        }

        // The cheapest and dearest of a kind, in coins.
        private static (int from, int to) Range(CosmeticCategory c, Moves m)
        {
            switch (c)
            {
                case CosmeticCategory.Table: return m == Moves.Still ? (500, 6000) : m == Moves.Little ? (14000, 16000) : (18000, 22000);
                case CosmeticCategory.Effects: return m == Moves.Little ? (5000, 10000) : (12000, 20000);
                case CosmeticCategory.Celebration: return m == Moves.Little ? (4000, 10000) : (11000, 18000);
                case CosmeticCategory.CardBack: return m == Moves.Still ? (1000, 5000) : m == Moves.Little ? (6000, 9000) : (10000, 15000);
                case CosmeticCategory.Banner: return m == Moves.Still ? (1000, 4000) : m == Moves.Little ? (5000, 8000) : (9000, 13500);
                case CosmeticCategory.Frame: return m == Moves.Still ? (1000, 3000) : m == Moves.Little ? (4000, 8500) : (9500, 13000);
                case CosmeticCategory.Deck: return (1500, 5000);
                case CosmeticCategory.NameStyle: return (1000, 4500);
                default: return (1000, 2500);
            }
        }

        private static int Rank(CosmeticItem item)
        {
            string[] order = item is EffectSkin ? (Of(item) == Moves.Little ? SmallBurns : GrandBurns) : item is CelebrationSkin ? (Of(item) == Moves.Little ? SmallWins : GrandWins)
                : item is TableSkin t && t.world != TableWorld.None ? WorldOrder : Of(item) == Moves.Scene ? SetOrder : Array.Empty<string>();
            return Array.FindIndex(order, item.id.EndsWith);
        }

        private static int Scatter(string id)
        {
            int h = 17;
            foreach (char ch in id) h = unchecked(h * 31 + ch);
            return h & 0xFFFF;
        }

        // Sets every price. Free things, flags, event rewards and anything sold for real money keep theirs.
        public static void Apply(CosmeticLibrary library)
        {
            var budget = StrikeCollections.CheapPrices(); // these keep their own low prices, and don't shift anyone else's
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
            {
                var sold = library.Items(c).Where(x => x.price > 0 && !x.storeOnly && !x.id.Contains("_flag_") && !SeasonalEvents.IsEventItem(x.id) && !budget.ContainsKey(x.id)).ToList();
                foreach (var item in library.Items(c))
                    if (budget.TryGetValue(item.id, out int low)) { item.price = low; item.premium = false; }
                foreach (var item in sold) item.premium = Of(item) == Moves.Scene || Of(item) == Moves.Little && !(item is EffectSkin) && !(item is CelebrationSkin); // the PREMIUM tag is for things that move
                foreach (var kind in sold.Where(x => x.id != "table_lagoon" && x.id != "fx_illusion" && !SillyBurns.Contains(x.id)).GroupBy(Of))
                {
                    var (from, to) = Range(c, kind.Key);
                    var row = kind.OrderBy(Rank).ThenBy(x => x.price).ThenBy(x => Scatter(x.id)).ToList();
                    for (int i = 0; i < row.Count; i++)
                    {
                        float coins = Mathf.Lerp(from, to, row.Count > 1 ? i / (row.Count - 1f) : 0.5f);
                        row[i].price = Mathf.RoundToInt(coins / Cosmetics.PriceMultiplier / Step) * Step;
                    }
                }
            }
            var lagoon = library.tables.Find(t => t.id == "table_lagoon"); // only its water shimmers, so it sits between the still tables and the animated ones
            if (lagoon != null) lagoon.price = 1000;
            var illusion = library.effects.Find(e => e.id == "fx_illusion"); // it takes the whole screen with it: the dearest thing in the shop
            if (illusion != null) illusion.price = 2500;
        }
    }
}
