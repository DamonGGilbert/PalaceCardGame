using System;
using Palace.Core;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Mystery cards: finishing a game earns a pick. Spend it by choosing one of five face-down cards; it goes into a
    /// slot, still face down, and turns over 8 hours later for a prize based on its value (higher cards pay more; a
    /// King is a free standard cosmetic, an Ace the jackpot). The card is dealt at random from a normal 52-card deck,
    /// so the chances are the same for everyone and shown on the info button.
    ///
    /// Slots grow with your level: 1 to start, 2 from level 10, 3 from level 20. Picks only build up while there's an
    /// empty slot to put them in.
    /// </summary>
    public static class MysteryCards
    {
        public const int RevealHours = 8;
        public const int MaxSlots = 3;
        public const int Choices = 5;
        public const int SecondSlotLevel = 10, ThirdSlotLevel = 20;
        private const int ItemMaxPrice = 300, ItemFallbackCoins = 400;
        private const string Key = "palace.mystery";

        [Serializable]
        private sealed class Slot
        {
            public bool filled;
            public int rank, suit;
            public long placedTicks;   // UTC
        }

        [Serializable]
        private sealed class Store
        {
            public Slot[] slots = { new Slot(), new Slot(), new Slot() };
            public int picks;
        }

        public static event Action Changed;
        private static Store store;
        private static readonly System.Random Rng = new System.Random();

        private static Store Data
        {
            get
            {
                if (store != null) return store;
                try { store = JsonUtility.FromJson<Store>(PlayerPrefs.GetString(Key, "")); } catch (Exception) { store = null; }
                store ??= new Store();
                if (store.slots == null || store.slots.Length != MaxSlots) store.slots = new[] { new Slot(), new Slot(), new Slot() };
                for (int i = 0; i < MaxSlots; i++) store.slots[i] ??= new Slot();
                return store;
            }
        }

        private static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ slots and picks

        /// <summary>How many slots your level gives you (1, 2 from level 10, 3 from level 20).</summary>
        public static int SlotsUnlocked
        {
            get
            {
                int level = Progress.Level;
                return level >= ThirdSlotLevel ? 3 : level >= SecondSlotLevel ? 2 : 1;
            }
        }

        public static int UnlockLevel(int slot) => slot == 0 ? 1 : slot == 1 ? SecondSlotLevel : ThirdSlotLevel;

        public static bool IsUnlocked(int slot) => slot < SlotsUnlocked;
        public static bool IsFilled(int slot) => Data.slots[slot].filled;

        private static int EmptySlots
        {
            get
            {
                int n = 0;
                for (int i = 0; i < SlotsUnlocked; i++) if (!Data.slots[i].filled) n++;
                return n;
            }
        }

        /// <summary>Picks waiting to be placed (never more than the empty slots).</summary>
        public static int Picks => Mathf.Clamp(Data.picks, 0, EmptySlots);

        public static bool CanPlace => Picks > 0;

        /// <summary>A finished game (not the guided one): earn a pick if there's room. Returns true if one was earned.</summary>
        public static bool GameFinished()
        {
            if (Data.picks >= EmptySlots) return false;
            Data.picks = Mathf.Min(Data.picks + 1, EmptySlots);
            Save();
            return true;
        }

        /// <summary>Spend a pick: deal a random card face down into the first empty slot. Returns the slot, or -1.</summary>
        public static int Place()
        {
            if (!CanPlace) return -1;
            for (int i = 0; i < SlotsUnlocked; i++)
            {
                if (Data.slots[i].filled) continue;
                Data.slots[i] = new Slot
                {
                    filled = true, rank = 2 + Rng.Next(13), suit = Rng.Next(4), placedTicks = DateTime.UtcNow.Ticks
                };
                Data.picks = Mathf.Max(0, Data.picks - 1);
                Save();
                return i;
            }
            return -1;
        }

        public static TimeSpan TimeLeft(int slot)
        {
            Slot s = Data.slots[slot];
            if (!s.filled) return TimeSpan.Zero;
            DateTime placed = new DateTime(s.placedTicks, DateTimeKind.Utc);
            DateTime now = DateTime.UtcNow;
            if (now < placed) return TimeSpan.FromHours(RevealHours); // the clock went backwards: keep waiting
            TimeSpan left = placed.AddHours(RevealHours) - now;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }

        public static bool IsReady(int slot) => IsFilled(slot) && TimeLeft(slot) <= TimeSpan.Zero;

        public static int ReadyCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaxSlots; i++) if (IsReady(i)) n++;
                return n;
            }
        }

        /// <summary>Turn over a ready card: pays its prize and empties the slot. Returns the card and what it gave.</summary>
        public static (Card card, string line) Reveal(int slot)
        {
            if (!IsReady(slot)) return (default, null);
            Slot s = Data.slots[slot];
            var card = new Card(-1, (Rank)s.rank, (Suit)s.suit);
            Data.slots[slot] = new Slot();
            Save();
            return (card, Pay((Rank)s.rank));
        }

        // ------------------------------------------------------------------ prizes

        /// <summary>What each card value is worth (also the info text).</summary>
        public static string PrizeFor(Rank r)
        {
            switch (r)
            {
                case Rank.Two: return Loc.F("{0} coins", 25);
                case Rank.Three: return Loc.F("{0} coins", 40);
                case Rank.Four: return Loc.F("{0} coins", 50);
                case Rank.Five: return Loc.F("{0} coins", 60);
                case Rank.Six: return Loc.F("{0} coins", 75);
                case Rank.Seven: return Loc.F("{0} XP", 100);
                case Rank.Eight: return Loc.F("{0} coins", 100);
                case Rank.Nine: return Loc.F("{0} XP", 150);
                case Rank.Ten: return Loc.T("a free spin");
                case Rank.Jack: return Loc.F("{0} coins", 250);
                case Rank.Queen: return Loc.F("{0} coins", 100) + " + " + Loc.F("{0} XP", 200);
                case Rank.King: return Loc.T("a free item from the shop");
                default: return Loc.F("{0} coins", 500) + " + " + Loc.F("{0} free spins", 2);
            }
        }

        private static string Pay(Rank r)
        {
            switch (r)
            {
                case Rank.Two: return RewardBag.Coins(25);
                case Rank.Three: return RewardBag.Coins(40);
                case Rank.Four: return RewardBag.Coins(50);
                case Rank.Five: return RewardBag.Coins(60);
                case Rank.Six: return RewardBag.Coins(75);
                case Rank.Seven: return RewardBag.Xp(100);
                case Rank.Eight: return RewardBag.Coins(100);
                case Rank.Nine: return RewardBag.Xp(150);
                case Rank.Ten: return RewardBag.Spins(1);
                case Rank.Jack: return RewardBag.Coins(250);
                case Rank.Queen: return RewardBag.Coins(100) + "  " + RewardBag.Xp(200);
                case Rank.King: return RewardBag.Item(ItemMaxPrice, ItemFallbackCoins);
                default: return RewardBag.Coins(500) + "  " + RewardBag.Spins(2);
            }
        }

        public static string InfoText()
        {
            var lines = new System.Collections.Generic.List<string>();
            for (int r = 2; r <= 14; r++) lines.Add(Card.RankToLabel((Rank)r) + ":  " + PrizeFor((Rank)r));
            return Loc.F("Finish a game to earn a pick (when you have an empty slot). Choose one of {0} face-down cards: it turns over after {1} hours. Every card is dealt at random from a normal 52-card deck, so each value has the same 1 in 13 chance.",
                       Choices, RevealHours)
                   + "\n\n" + Loc.F("Slots: 1 to start, 2 from level {0}, 3 from level {1}.", SecondSlotLevel, ThirdSlotLevel)
                   + "\n\n" + string.Join("\n", lines);
        }

        /// <summary>Testing only: fill the slots for screenshots (one ready, one waiting).</summary>
        public static void SampleForTesting()
        {
            Data.slots[0] = new Slot { filled = true, rank = 13, suit = 2, placedTicks = DateTime.UtcNow.AddHours(-9).Ticks };
            Data.slots[1] = new Slot { filled = true, rank = 9, suit = 1, placedTicks = DateTime.UtcNow.AddHours(-3).Ticks };
            Data.picks = 1;
            Save();
        }

        public static void FreeSlotForTesting(int slot)
        {
            Data.slots[slot] = new Slot();
            Data.picks = 1;
            Save();
        }

        public static void ClearForTesting()
        {
            store = new Store();
            Save();
        }
    }
}
