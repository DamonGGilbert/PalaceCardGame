using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The prize wheel: free spins for random rewards, never sold for money or coins (paying for a random
    /// prize would make it a loot box, which a game for children must avoid). A free spin comes back every
    /// few hours, and bonus spins are earned by playing: every few finished games and for finishing all 3
    /// daily challenges. Prizes range from 10 coins to a 1-in-1000 jackpot of 5,000, XP, cosmetics the
    /// player doesn't own yet, and "Spin again". The exact chances are shown on the wheel screen.
    /// </summary>
    public static class PrizeWheel
    {
        public const int FreeSpinHours = 6;
        public const int GamesPerBonusSpin = 5;
        public const int MaxBonusSpins = 3;

        public enum Kind { Coins, Xp, Cosmetic, SpinAgain }

        public sealed class Prize
        {
            public readonly Kind Type;
            public readonly int Amount, Weight;          // weight out of 1000 (so weight / 10 = % chance)
            public readonly CosmeticCategory[] From;     // cosmetic prizes: the categories it can come from
            public readonly string Name;                 // cosmetic / spin-again label
            public readonly int FallbackCoins;           // paid instead if every item it could give is already owned
            public readonly Color Colour;

            public Prize(Kind type, int amount, int weight, Color colour, string name = null, int fallbackCoins = 0, params CosmeticCategory[] from)
            {
                Type = type; Amount = amount; Weight = weight; Colour = colour; Name = name; FallbackCoins = fallbackCoins; From = from;
            }

            public bool Jackpot => Type == Kind.Coins && Amount >= 5000;

            /// <summary>What's written on the wheel (translated).</summary>
            public string Label => Type == Kind.Coins ? Amount.ToString("N0") : Type == Kind.Xp ? Amount + " XP" : Loc.T(Name);

            /// <summary>The chance as a percentage, e.g. "8.5" or "0.1".</summary>
            public string Chance => (Weight / 10f).ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static readonly Color Red = new Color(0.78f, 0.20f, 0.18f), Green = new Color(0.13f, 0.45f, 0.30f),
            Blue = new Color(0.17f, 0.32f, 0.62f), Purple = new Color(0.52f, 0.24f, 0.62f), Teal = new Color(0.10f, 0.52f, 0.55f),
            Orange = new Color(0.85f, 0.42f, 0.12f), Gold = new Color(0.88f, 0.66f, 0.14f), Pink = new Color(0.80f, 0.28f, 0.52f);

        /// <summary>
        /// The wheel, clockwise from the top. Every segment is the same size, but the chances differ (shown on
        /// the info button), and the big prizes are spread round so they never sit together.
        /// </summary>
        public static readonly Prize[] Prizes =
        {
            new Prize(Kind.Coins, 10, 135, Red),
            new Prize(Kind.Cosmetic, 0, 45, Purple, "Banner", 300, CosmeticCategory.Banner),
            new Prize(Kind.Coins, 50, 140, Blue),
            new Prize(Kind.Xp, 50, 65, Green),
            new Prize(Kind.Coins, 25, 140, Orange),
            new Prize(Kind.Cosmetic, 0, 40, Pink, "Font", 300, CosmeticCategory.Font),
            new Prize(Kind.Coins, 100, 95, Red),
            new Prize(Kind.Cosmetic, 0, 50, Teal, "Frame", 300, CosmeticCategory.Frame),
            new Prize(Kind.Coins, 250, 45, Blue),
            new Prize(Kind.Cosmetic, 0, 40, Purple, "Card back", 300, CosmeticCategory.CardBack),
            new Prize(Kind.Coins, 5000, 1, Gold),                                        // the jackpot: 1 in 1000
            new Prize(Kind.Xp, 100, 45, Green),
            new Prize(Kind.Coins, 500, 15, Orange),
            new Prize(Kind.Cosmetic, 0, 35, Pink, "Mystery", 300,
                CosmeticCategory.NameStyle, CosmeticCategory.Effects, CosmeticCategory.Celebration, CosmeticCategory.Deck),
            new Prize(Kind.Coins, 1000, 5, Red),
            new Prize(Kind.Xp, 250, 15, Teal),
            new Prize(Kind.Cosmetic, 0, 4, Gold, "Table", 1500, CosmeticCategory.Table),  // a whole new table: very rare
            new Prize(Kind.SpinAgain, 0, 85, Blue, "Spin again")
        };

        /// <summary>What a spin gave: the segment, and a line to show ("New banner: Royal Blue!").</summary>
        public struct Result
        {
            public int Index;
            public string Message;
        }

        public static event Action Changed;

        private const string LastKey = "palace.wheel.last", BonusKey = "palace.wheel.bonus", GamesKey = "palace.wheel.games";
        private static readonly System.Random Rng = new System.Random(Guid.NewGuid().GetHashCode());

        /// <summary>When the free spin was last used (UTC), or MinValue if never.</summary>
        private static DateTime LastFreeSpin
        {
            get
            {
                if (!long.TryParse(PlayerPrefs.GetString(LastKey, ""), out long ticks)) return DateTime.MinValue;
                var last = new DateTime(Math.Max(0, Math.Min(ticks, DateTime.MaxValue.Ticks)), DateTimeKind.Utc);
                // The clock was moved back: start the wait again from now, so moving the clock about never
                // hands out extra spins.
                if (last > DateTime.UtcNow.AddMinutes(5)) { LastFreeSpin = DateTime.UtcNow; return DateTime.UtcNow; }
                return last;
            }
            set => PlayerPrefs.SetString(LastKey, value.Ticks.ToString());
        }

        public static bool FreeSpinReady => DateTime.UtcNow >= LastFreeSpin.AddHours(FreeSpinHours);

        public static TimeSpan UntilFreeSpin
        {
            get
            {
                var wait = LastFreeSpin.AddHours(FreeSpinHours) - DateTime.UtcNow;
                return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
            }
        }

        public static int BonusSpins => Mathf.Clamp(PlayerPrefs.GetInt(BonusKey, 0), 0, MaxBonusSpins + 1);

        public static int SpinsAvailable => (FreeSpinReady ? 1 : 0) + BonusSpins;

        /// <summary>Finished games since the last game-earned bonus spin.</summary>
        public static int GamesTowardBonus => Mathf.Clamp(PlayerPrefs.GetInt(GamesKey, 0), 0, GamesPerBonusSpin - 1);

        /// <summary>A bonus spin (banked, up to the limit). Returns false if the bank was already full.</summary>
        public static bool AddBonusSpin()
        {
            if (BonusSpins >= MaxBonusSpins) return false;
            PlayerPrefs.SetInt(BonusKey, BonusSpins + 1);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Call when the local player finishes a game: every few games earn a bonus spin.</summary>
        public static bool GameFinished()
        {
            int games = PlayerPrefs.GetInt(GamesKey, 0) + 1;
            bool earned = false;
            if (games >= GamesPerBonusSpin)
            {
                games = 0;
                earned = AddBonusSpin();
            }
            PlayerPrefs.SetInt(GamesKey, games);
            PlayerPrefs.Save();
            return earned;
        }

        /// <summary>
        /// Uses a spin (the free one first, then a bonus one), picks a prize and gives it.
        /// Returns Index -1 with no spin available.
        /// </summary>
        public static Result Spin()
        {
            if (FreeSpinReady) LastFreeSpin = DateTime.UtcNow;
            else if (BonusSpins > 0) PlayerPrefs.SetInt(BonusKey, BonusSpins - 1);
            else return new Result { Index = -1 };

            int total = 0;
            foreach (var p in Prizes) total += p.Weight;
            int roll = Rng.Next(total), index = 0;
            for (; index < Prizes.Length - 1; index++)
            {
                roll -= Prizes[index].Weight;
                if (roll < 0) break;
            }

            string message = Give(Prizes[index]);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return new Result { Index = index, Message = message };
        }

        private static string Give(Prize prize)
        {
            switch (prize.Type)
            {
                case Kind.Coins:
                    Cosmetics.AddCoins(prize.Amount); // saved and fingerprinted (WalletGuard)
                    return prize.Jackpot ? Loc.F("JACKPOT! +{0} coins!", prize.Amount.ToString("N0")) : Loc.F("You won {0} coins!", prize.Amount.ToString("N0"));

                case Kind.Xp:
                    Progress.AwardXp(prize.Amount);
                    return Loc.F("You won {0} XP!", prize.Amount);

                case Kind.SpinAgain:
                    // Always given, even with the bonus bank full (one over the limit at most).
                    PlayerPrefs.SetInt(BonusKey, Mathf.Min(BonusSpins + 1, MaxBonusSpins + 1));
                    return Loc.T("Spin again!");

                default:
                {
                    CosmeticItem item = PickUnowned(prize.From, out CosmeticCategory category);
                    if (item == null)
                    {
                        Cosmetics.AddCoins(prize.FallbackCoins);
                        return Loc.F("You own them all already, so +{0} coins!", prize.FallbackCoins.ToString("N0"));
                    }
                    Cosmetics.Grant(item.id);
                    return Loc.F("New {0}: {1}!", Loc.T(CategoryName(category)), Loc.T(item.displayName));
                }
            }
        }

        /// <summary>A random cosmetic the player doesn't own yet from these categories (coin-priced ones only).</summary>
        private static CosmeticItem PickUnowned(CosmeticCategory[] from, out CosmeticCategory category)
        {
            category = from.Length > 0 ? from[0] : CosmeticCategory.Banner;
            var lib = CosmeticLibrary.Instance;
            if (lib == null) return null;
            var choices = new List<(CosmeticItem item, CosmeticCategory cat)>();
            foreach (var cat in from)
                foreach (var item in lib.Items(cat))
                    if (item != null && item.price > 0 && !item.storeOnly && !Cosmetics.Owns(item)) choices.Add((item, cat));
            if (choices.Count == 0) return null;
            var pick = choices[Rng.Next(choices.Count)];
            category = pick.cat;
            return pick.item;
        }

        private static string CategoryName(CosmeticCategory c)
        {
            switch (c)
            {
                case CosmeticCategory.Banner: return "banner";
                case CosmeticCategory.Font: return "font";
                case CosmeticCategory.CardBack: return "card back";
                case CosmeticCategory.Table: return "table";
                case CosmeticCategory.NameStyle: return "name style";
                case CosmeticCategory.Effects: return "burn effect";
                case CosmeticCategory.Celebration: return "win celebration";
                case CosmeticCategory.Frame: return "frame";
                default: return "deck";
            }
        }

        /// <summary>"4h 12m" / "12 min" / "less than a minute".</summary>
        public static string Describe(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return Loc.T("less than a minute");
            return t.TotalHours >= 1 ? Loc.F("{0}h {1}m", (int)t.TotalHours, t.Minutes) : Loc.F("{0} min", Math.Max(1, t.Minutes));
        }

        /// <summary>The chances, grouped, for the info button.</summary>
        public static string OddsText()
        {
            var coins = new List<string>();
            var xp = new List<string>();
            var items = new List<string>();
            string spinAgain = "";
            var sorted = new List<Prize>(Prizes);
            sorted.Sort((a, b) => a.Amount.CompareTo(b.Amount));
            foreach (var p in sorted)
            {
                if (p.Type == Kind.Coins) coins.Add(p.Amount.ToString("N0") + " = " + p.Chance + "%");
                else if (p.Type == Kind.Xp) xp.Add(p.Amount + " = " + p.Chance + "%");
            }
            foreach (var p in Prizes)
            {
                if (p.Type == Kind.Cosmetic) items.Add(Loc.T(p.Name) + " " + p.Chance + "%");
                else if (p.Type == Kind.SpinAgain) spinAgain = Loc.T(p.Name) + " " + p.Chance + "%";
            }
            return Loc.F("A free spin every {0} hours, plus a bonus spin for every {1} games you finish and for finishing all 3 daily challenges (keep up to {2}). Spins are always free.",
                       FreeSpinHours, GamesPerBonusSpin, MaxBonusSpins)
                   + "\n\n" + Loc.T("Chances:")
                   + "\n" + Loc.T("Coins") + ":  " + string.Join(",  ", coins)
                   + "\n" + Loc.T("XP") + ":  " + string.Join(",  ", xp)
                   + "\n" + Loc.T("Something new you don't own yet") + ":  " + string.Join(",  ", items)
                   + "\n" + spinAgain;
        }
    }
}
