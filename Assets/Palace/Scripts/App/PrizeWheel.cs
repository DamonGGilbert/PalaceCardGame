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
    /// daily challenges.
    ///
    /// Every wheel is different: its 10 segments are drawn at random from a master list (<see cref="Pool"/>),
    /// and a new wheel is drawn after every spin. The wheel is saved, so closing and reopening never changes
    /// it. Rare prizes (the 5,000 coin jackpot, a whole table) only turn up on some wheels, which gives players
    /// a reason to come back. The chances on the info button are exact for the wheel on screen.
    /// </summary>
    public static class PrizeWheel
    {
        public const int FreeSpinHours = 6;
        public const int GamesPerBonusSpin = 5;
        public const int MaxBonusSpins = 10;   // spins can be stored up for later (rewards give several)
        public const int Segments = 10;
        private const int MinCoinSegments = 4;   // every wheel has a good handful of coin prizes

        public enum Kind { Coins, Xp, Cosmetic, SpinAgain, Lottery }

        public sealed class Prize
        {
            public readonly string Id;                   // saved in the wheel layout: keep it the same once released
            public readonly Kind Type;
            public readonly int Amount;                  // coins / XP / spins (Lottery: the most it can pay)
            public readonly int Weight;                  // how likely it is to be won, against the others on the wheel
            public readonly int Appear;                  // how likely it is to be on a wheel at all (relative)
            public readonly CosmeticCategory[] From;     // cosmetic prizes: the categories it can come from
            public readonly string Name;                 // label for prizes that aren't just a number
            public readonly int FallbackCoins;           // paid instead if every item it could give is already owned

            public Prize(string id, Kind type, int amount, int weight, int appear, string name = null, int fallbackCoins = 0, params CosmeticCategory[] from)
            {
                Id = id; Type = type; Amount = amount; Weight = weight; Appear = appear; Name = name; FallbackCoins = fallbackCoins; From = from;
            }

            public bool Jackpot => Type == Kind.Coins && Amount >= 5000;
            public bool PaysCoins => Type == Kind.Coins || Type == Kind.Lottery;

            /// <summary>
            /// What the wheel shows, as two lines: the big part and a small word saying what it is ("10" / "coins",
            /// "100" / "XP", "Frame" / "free item"). Translated.
            /// </summary>
            public (string big, string small) WheelText
            {
                get
                {
                    switch (Type)
                    {
                        case Kind.Coins: return (Amount.ToString("N0"), Loc.T(Amount == 777 ? "lucky coins" : Jackpot ? "JACKPOT" : Amount == 1 ? "coin" : "coins"));
                        case Kind.Xp: return (Amount.ToString("N0"), "XP");
                        case Kind.Lottery: return (Loc.T("Lottery"), Loc.T("1-500 coins"));
                        case Kind.SpinAgain: return ("+" + Amount, Loc.T(Amount == 1 ? "spin" : "spins"));
                        default: return (Label, Loc.T("free item"));
                    }
                }
            }

            /// <summary>What's written on the wheel (translated).</summary>
            public string Label => Name != null ? Loc.T(Name) : Type == Kind.Coins ? Amount.ToString("N0") : Amount + " XP";
        }

        /// <summary>
        /// Every prize a wheel can draw from. Add new ones at the end with a new id. Weight = the chance of winning
        /// it when it's on the wheel (against the others there); Appear = how often it's on a wheel at all.
        /// </summary>
        public static readonly Prize[] Pool =
        {
            new Prize("c1", Kind.Coins, 1, 60, 35, "1 coin"),                                // the booby prize
            new Prize("c10", Kind.Coins, 10, 135, 80),
            new Prize("c25", Kind.Coins, 25, 140, 80),
            new Prize("c50", Kind.Coins, 50, 140, 80),
            new Prize("c100", Kind.Coins, 100, 95, 70),
            new Prize("c250", Kind.Coins, 250, 45, 55),
            new Prize("c500", Kind.Coins, 500, 15, 45),
            new Prize("c777", Kind.Coins, 777, 6, 30, "Lucky 777"),
            new Prize("c1000", Kind.Coins, 1000, 5, 35),
            new Prize("c5000", Kind.Coins, 5000, 1, 25),                                     // the jackpot
            new Prize("lottery", Kind.Lottery, 500, 50, 45, "Coin lottery"),                 // 1 to 500 coins
            new Prize("xp50", Kind.Xp, 50, 65, 55),
            new Prize("xp100", Kind.Xp, 100, 45, 50),
            new Prize("xp250", Kind.Xp, 250, 15, 40),
            new Prize("xp500", Kind.Xp, 500, 5, 25),
            new Prize("banner", Kind.Cosmetic, 0, 45, 45, "Banner", 300, CosmeticCategory.Banner),
            new Prize("font", Kind.Cosmetic, 0, 40, 40, "Font", 300, CosmeticCategory.Font),
            new Prize("frame", Kind.Cosmetic, 0, 50, 45, "Frame", 300, CosmeticCategory.Frame),
            new Prize("back", Kind.Cosmetic, 0, 40, 45, "Card back", 300, CosmeticCategory.CardBack),
            new Prize("mystery", Kind.Cosmetic, 0, 35, 40, "Mystery", 300,
                CosmeticCategory.NameStyle, CosmeticCategory.Effects, CosmeticCategory.Deck),
            new Prize("celebration", Kind.Cosmetic, 0, 25, 30, "Win dance", 400, CosmeticCategory.Celebration),
            new Prize("table", Kind.Cosmetic, 0, 4, 20, "Table", 1500, CosmeticCategory.Table), // a whole new table: very rare
            new Prize("spin1", Kind.SpinAgain, 1, 85, 50, "Spin again"),
            new Prize("spin2", Kind.SpinAgain, 2, 20, 25, "2 spins")
        };

        /// <summary>The segment colours, by position round the wheel (the jackpot is always gold).</summary>
        /// Five bright, modern colours: 10 segments repeat them twice, so neighbours never match.
        private static readonly Color[] Palette =
        {
            new Color(0.93f, 0.30f, 0.36f), new Color(0.22f, 0.47f, 0.95f), new Color(0.97f, 0.60f, 0.12f),
            new Color(0.08f, 0.66f, 0.60f), new Color(0.56f, 0.30f, 0.90f)
        };
        private static readonly Color JackpotGold = new Color(1f, 0.78f, 0.16f);

        public static Color SegmentColour(Prize[] wheel, int i) => wheel[i].Jackpot ? JackpotGold : Palette[i % Palette.Length];

        /// <summary>What a spin gave: the segment of the wheel that was spun, and a line to show.</summary>
        public struct Result
        {
            public int Index;
            public Prize[] Wheel;    // the wheel that was spun (a new one is drawn straight after)
            public string Message;
        }

        public static event Action Changed;

        private const string LastKey = "palace.wheel.last", BonusKey = "palace.wheel.bonus", GamesKey = "palace.wheel.games",
            LayoutKey = "palace.wheel.layout";
        private static readonly System.Random Rng = new System.Random(Guid.NewGuid().GetHashCode());

        private static Prize[] current;

        /// <summary>The wheel on show now: 10 prizes, clockwise from the top. Drawn once and saved.</summary>
        public static Prize[] Prizes => current ?? (current = LoadLayout() ?? NewLayout());

        /// <summary>A key for the wheel on show (changes whenever a new wheel is drawn).</summary>
        public static string LayoutId
        {
            get
            {
                var wheel = Prizes;
                var ids = new string[wheel.Length];
                for (int i = 0; i < wheel.Length; i++) ids[i] = wheel[i].Id;
                return string.Join(",", ids);
            }
        }

        private static Prize[] LoadLayout()
        {
            string saved = PlayerPrefs.GetString(LayoutKey, "");
            if (string.IsNullOrEmpty(saved)) return null;
            string[] ids = saved.Split(',');
            if (ids.Length != Segments) return null;
            var wheel = new Prize[Segments];
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                wheel[i] = Array.Find(Pool, p => p.Id == id);
                if (wheel[i] == null) return null;   // an old or edited layout: draw a new wheel
                if (wheel[i].Type == Kind.Cosmetic && !AnyUnowned(wheel[i].From)) return null; // you've since collected everything it could give
            }
            return wheel;
        }

        /// <summary>Draws a new random wheel from the pool and saves it.</summary>
        private static Prize[] NewLayout()
        {
            // A weighted draw without repeats: each prize gets a random key, scaled by how often it appears.
            var keyed = new List<KeyValuePair<double, Prize>>();
            // Cosmetic prizes only while there is something left to win in them: once you own it all, coins and XP instead.
            foreach (var p in Pool)
                if (p.Type != Kind.Cosmetic || AnyUnowned(p.From))
                    keyed.Add(new KeyValuePair<double, Prize>(Math.Pow(Rng.NextDouble(), 1.0 / Math.Max(1, p.Appear)), p));
            keyed.Sort((a, b) => b.Key.CompareTo(a.Key));
            var picked = new List<Prize>();
            for (int i = 0; i < Segments && i < keyed.Count; i++) picked.Add(keyed[i].Value);

            // Enough coin prizes: swap out other prizes for the next coin ones in the draw.
            int coins = picked.FindAll(p => p.PaysCoins).Count;
            for (int i = Segments; i < keyed.Count && coins < MinCoinSegments; i++)
            {
                if (!keyed[i].Value.PaysCoins) continue;
                int swap = picked.FindLastIndex(p => !p.PaysCoins);
                if (swap < 0) break;
                picked[swap] = keyed[i].Value;
                coins++;
            }

            // A random order round the wheel.
            for (int i = picked.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                var t = picked[i]; picked[i] = picked[j]; picked[j] = t;
            }
            var ids = new string[picked.Count];
            for (int i = 0; i < picked.Count; i++) ids[i] = picked[i].Id;
            PlayerPrefs.SetString(LayoutKey, string.Join(",", ids));
            return picked.ToArray();
        }

        /// <summary>The chance of winning this prize on this wheel, as a percentage ("12.5", "0.17").</summary>
        public static string Chance(Prize[] wheel, Prize prize)
        {
            int total = 0;
            foreach (var p in wheel) total += p.Weight;
            float pct = total > 0 ? prize.Weight * 100f / total : 0f;
            return pct.ToString(pct < 1f ? "0.##" : "0.#", CultureInfo.InvariantCulture);
        }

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

        public static int BonusSpins => Mathf.Clamp(PlayerPrefs.GetInt(BonusKey, 0), 0, MaxBonusSpins + 2);

        public static int SpinsAvailable => (FreeSpinReady ? 1 : 0) + BonusSpins;

        /// <summary>Finished games since the last game-earned bonus spin.</summary>
        public static int GamesTowardBonus => Mathf.Clamp(PlayerPrefs.GetInt(GamesKey, 0), 0, GamesPerBonusSpin - 1);

        /// <summary>A bonus spin (banked, up to the limit). Returns false if the bank was already full.</summary>
        public static bool AddBonusSpin() => AddBonusSpins(1) == 1;

        /// <summary>Several bonus spins at once (rewards). Returns how many fit in the bank; the caller pays the rest as coins.</summary>
        public static int AddBonusSpins(int count)
        {
            int added = Mathf.Clamp(MaxBonusSpins - BonusSpins, 0, Mathf.Max(0, count));
            if (added == 0) return 0;
            PlayerPrefs.SetInt(BonusKey, BonusSpins + added);
            PlayerPrefs.Save();
            Changed?.Invoke();
            return added;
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
        /// Uses a spin (the free one first, then a bonus one), picks a prize from the wheel on show, gives it,
        /// then draws the next wheel. Returns Index -1 with no spin available.
        /// </summary>
        public static Result Spin()
        {
            if (FreeSpinReady) LastFreeSpin = DateTime.UtcNow;
            else if (BonusSpins > 0) PlayerPrefs.SetInt(BonusKey, BonusSpins - 1);
            else return new Result { Index = -1 };

            Prize[] wheel = Prizes;
            int total = 0;
            foreach (var p in wheel) total += p.Weight;
            int roll = Rng.Next(total), index = 0;
            for (; index < wheel.Length - 1; index++)
            {
                roll -= wheel[index].Weight;
                if (roll < 0) break;
            }

            string message = Give(wheel[index]);
            current = NewLayout();   // the next spin gets a fresh wheel
            Progress.WheelSpun();    // the "Spin the prize wheel" daily
            PlayerPrefs.Save();
            Changed?.Invoke();
            return new Result { Index = index, Wheel = wheel, Message = message };
        }

        private static string Give(Prize prize)
        {
            switch (prize.Type)
            {
                case Kind.Coins:
                    Cosmetics.AddCoins(prize.Amount); // saved and fingerprinted (WalletGuard)
                    if (prize.Jackpot) return Loc.F("JACKPOT! +{0} coins!", prize.Amount.ToString("N0"));
                    if (prize.Amount == 1) return Loc.T("1 coin. Better luck next time!");
                    return Loc.F("You won {0} coins!", prize.Amount.ToString("N0"));

                case Kind.Lottery:
                {
                    int won = 1 + Rng.Next(prize.Amount);
                    Cosmetics.AddCoins(won);
                    return Loc.F("Coin lottery: you won {0} coins!", won.ToString("N0"));
                }

                case Kind.Xp:
                    Progress.AwardXp(prize.Amount);
                    return Loc.F("You won {0} XP!", prize.Amount);

                case Kind.SpinAgain:
                    // Always given, even with the bonus bank full (a little over the limit at most).
                    PlayerPrefs.SetInt(BonusKey, Mathf.Min(BonusSpins + prize.Amount, MaxBonusSpins + 2));
                    return prize.Amount > 1 ? Loc.F("{0} more spins!", prize.Amount) : Loc.T("Spin again!");

                default:
                {
                    CosmeticItem item = PickUnowned(prize.From, out CosmeticCategory category);
                    if (item == null)
                    {
                        Cosmetics.AddCoins(prize.FallbackCoins);
                        return Loc.F("You own them all already, so +{0} coins!", prize.FallbackCoins.ToString("N0"));
                    }
                    Cosmetics.Grant(item.id);
                    ItemReveal.Won(item);
                    return Loc.F("New {0}: {1}!", Loc.T(CategoryName(category)), Loc.T(item.displayName));
                }
            }
        }

        /// <summary>True while there is still something to win from these categories.</summary>
        private static bool AnyUnowned(CosmeticCategory[] from)
        {
            var lib = CosmeticLibrary.Instance;
            if (lib == null) return false;
            foreach (var cat in from)
                foreach (var item in lib.Items(cat))
                    if (Winnable(item)) return true;
            return false;
        }

        private static bool Winnable(CosmeticItem item) =>
            item != null && item.price > 0 && !item.storeOnly && !LiveTables.IsLive(item) && !SeasonalEvents.IsEventItem(item.id)
            && !(TestOwnsAll ?? Cosmetics.Owns(item));

        /// <summary>Testing only: pretend you own everything (true) or nothing (false); null = your real collection.</summary>
        private static bool? TestOwnsAll;

        /// <summary>Testing: how many cosmetic slots turn up across this many new wheels, owning everything or nothing.</summary>
        public static int TestCosmeticSlots(bool ownAll, int wheels)
        {
            string saved = PlayerPrefs.GetString(LayoutKey, null);
            TestOwnsAll = ownAll;
            int count = 0;
            try
            {
                for (int w = 0; w < wheels; w++)
                    foreach (var p in NewLayout())
                        if (p.Type == Kind.Cosmetic) count++;
            }
            finally
            {
                TestOwnsAll = null;
                if (saved == null) PlayerPrefs.DeleteKey(LayoutKey); else PlayerPrefs.SetString(LayoutKey, saved);
            }
            return count;
        }

        /// <summary>A random cosmetic the player doesn't own yet from these categories (coin-priced ones only).</summary>
        private static CosmeticItem PickUnowned(CosmeticCategory[] from, out CosmeticCategory category)
        {
            category = from.Length > 0 ? from[0] : CosmeticCategory.Banner;
            var lib = CosmeticLibrary.Instance;
            if (lib == null) return null;
            var choices = new List<KeyValuePair<CosmeticItem, CosmeticCategory>>();
            foreach (var cat in from)
                foreach (var item in lib.Items(cat))
                    if (Winnable(item)) choices.Add(new KeyValuePair<CosmeticItem, CosmeticCategory>(item, cat));
            if (choices.Count == 0) return null;
            var pick = choices[Rng.Next(choices.Count)];
            category = pick.Value;
            return pick.Key;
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

        /// <summary>The chances on this wheel, for the info button.</summary>
        public static string OddsText(Prize[] wheel)
        {
            var sorted = new List<Prize>(wheel);
            sorted.Sort((a, b) => b.Weight.CompareTo(a.Weight));
            var lines = new List<string>();
            foreach (var p in sorted)
            {
                string what = p.Type == Kind.Lottery ? Loc.T("Coin lottery (1-500 coins)")
                    : p.Type == Kind.Cosmetic ? Loc.F("{0} you don't own yet", p.Label)
                    : p.Type == Kind.Coins ? Loc.F("{0} coins", p.Amount.ToString("N0"))
                    : p.Label;
                lines.Add(what + ":  " + Chance(wheel, p) + "%");
            }
            return Loc.F("A free spin every {0} hours, plus a bonus spin for every {1} games you finish and for finishing all 3 daily challenges (keep up to {2}). Spins are always free.",
                       FreeSpinHours, GamesPerBonusSpin, MaxBonusSpins)
                   + "\n\n" + Loc.T("Every spin gets a new wheel, picked at random. Chances on this wheel:")
                   + "\n" + string.Join("\n", lines);
        }
    }
}
