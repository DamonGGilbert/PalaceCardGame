using System;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Seasonal events, every year on the same dates (Easter moves with Easter Sunday): Winter Festival, New Year
    /// Sparkle, Sweetheart Week, Lucky Clover, Spring Egg Hunt, Summer Splash, Halloween Haunt and Bonfire Night.
    /// Every game finished during an event counts; rewards unlock at 1, 3, 8, 15 (and 25) games: a coin welcome gift,
    /// then the event's banner, card back, frame and (for the two biggest) a burn effect.
    ///
    /// Event cosmetics are exclusive: never sold for coins, never on the wheel or in mystery cards, and shown in
    /// Customise as locked with the event's name until earned. Earned ones stay for good. See Docs/Seasonal-Events.md.
    /// </summary>
    public static class SeasonalEvents
    {
        public sealed class Reward
        {
            public int Games;                 // games finished during the event
            public int Coins;                 // a coin reward (or 0)
            public string ItemId;             // a cosmetic (or null)
            public CosmeticCategory Category;
        }

        public sealed class SeasonEvent
        {
            public string Id, Name, Tagline;
            public Color Accent;
            public Func<int, (DateTime start, DateTime end)> Dates;   // for a given year, first and last day (inclusive)
            public Reward[] Rewards;
        }

        private static Reward Coins(int games, int coins) => new Reward { Games = games, Coins = coins };
        private static Reward Item(int games, string id, CosmeticCategory c) => new Reward { Games = games, ItemId = id, Category = c };

        private static Func<int, (DateTime, DateTime)> Fixed(int m1, int d1, int m2, int d2) =>
            y => (new DateTime(y, m1, d1), new DateTime(m2 < m1 ? y + 1 : y, m2, d2));

        private static Reward[] Set(string key, bool finale, CosmeticCategory finaleCategory = CosmeticCategory.Effects)
        {
            var list = new List<Reward>
            {
                Coins(1, 150),
                Item(3, "cbn_event_" + key, CosmeticCategory.Banner),
                Item(8, "cb_event_" + key, CosmeticCategory.CardBack),
                Item(15, "frame_event_" + key, CosmeticCategory.Frame)
            };
            if (finale) list.Add(Item(25, "fx_event_" + key, finaleCategory));
            return list.ToArray();
        }

        public static readonly SeasonEvent[] All =
        {
            new SeasonEvent { Id = "winter", Name = "Winter Festival", Tagline = "Snow, candy canes and a snowstorm burn",
                Accent = new Color(0.55f, 0.85f, 1f), Dates = Fixed(12, 1, 12, 28), Rewards = Set("winter", true) },
            new SeasonEvent { Id = "newyear", Name = "New Year Sparkle", Tagline = "Gold, glitter and midnight fireworks",
                Accent = new Color(1f, 0.82f, 0.35f), Dates = Fixed(12, 29, 1, 7), Rewards = Set("newyear", false) },
            new SeasonEvent { Id = "valentine", Name = "Sweetheart Week", Tagline = "Hearts, roses and love letters",
                Accent = new Color(1f, 0.45f, 0.62f), Dates = Fixed(2, 7, 2, 21), Rewards = Set("valentine", false) },
            new SeasonEvent { Id = "clover", Name = "Lucky Clover", Tagline = "Shamrocks and a pot of gold",
                Accent = new Color(0.45f, 0.9f, 0.45f), Dates = Fixed(3, 10, 3, 20), Rewards = Set("clover", false) },
            new SeasonEvent { Id = "easter", Name = "Spring Egg Hunt", Tagline = "Painted eggs and spring blossom",
                Accent = new Color(0.95f, 0.75f, 0.95f), Dates = EasterDates, Rewards = Set("easter", false) },
            new SeasonEvent { Id = "summer", Name = "Summer Splash", Tagline = "Beach days, ice lollies and sunshine",
                Accent = new Color(0.35f, 0.85f, 0.95f), Dates = Fixed(7, 15, 8, 15), Rewards = Set("summer", false) },
            new SeasonEvent { Id = "halloween", Name = "Halloween Haunt", Tagline = "Pumpkins, haunted eyes and a swarm of bats",
                Accent = new Color(1f, 0.55f, 0.15f), Dates = Fixed(10, 18, 10, 31), Rewards = Set("halloween", true) },
            new SeasonEvent { Id = "bonfire", Name = "Bonfire Night", Tagline = "Sparklers, embers and a roaring bonfire",
                Accent = new Color(1f, 0.45f, 0.2f), Dates = Fixed(11, 1, 11, 8), Rewards = Set("bonfire", false) }
        };

        /// <summary>Testing only (-palace-event ID): pretend this event is on.</summary>
        public static string TestEventId;

        // ------------------------------------------------------------------ which event, and when

        /// <summary>The event on now (or null). Dates are local; an event that runs over New Year counts from last year too.</summary>
        public static SeasonEvent Active => ActiveOn(DateTime.Now.Date, out _);

        /// <summary>The year an active event belongs to (its start year), so progress is kept per event per year.</summary>
        public static SeasonEvent ActiveOn(DateTime day, out int year)
        {
            year = day.Year;
            if (!string.IsNullOrEmpty(TestEventId))
                foreach (var e in All) if (e.Id == TestEventId) return e;
            foreach (var e in All)
                for (int y = day.Year - 1; y <= day.Year; y++)
                {
                    var (start, end) = e.Dates(y);
                    if (day >= start && day <= end) { year = y; return e; }
                }
            return null;
        }

        public static int Year { get { ActiveOn(DateTime.Now.Date, out int y); return y; } }

        /// <summary>Time left until the active event ends (the end of its last day).</summary>
        public static TimeSpan TimeLeft(SeasonEvent e)
        {
            if (e == null) return TimeSpan.Zero;
            var (_, end) = e.Dates(Year);
            TimeSpan left = end.AddDays(1) - DateTime.Now;
            if (left < TimeSpan.Zero && !string.IsNullOrEmpty(TestEventId)) left = TimeSpan.FromDays(9.4); // a test event out of season
            return left;
        }

        /// <summary>Spring Egg Hunt: from 10 days before Easter Sunday to a week after, but never while Lucky Clover
        /// (10-20 March) is on: in years with an early Easter it starts on 21 March instead, so no days are lost.</summary>
        private static (DateTime, DateTime) EasterDates(int y)
        {
            DateTime start = EasterSunday(y).AddDays(-10), cloverEnd = new DateTime(y, 3, 20);
            if (start <= cloverEnd) start = cloverEnd.AddDays(1);
            return (start, EasterSunday(y).AddDays(7));
        }

        /// <summary>The next event to start after today (for the "it's started" reminder), and its first day.</summary>
        public static SeasonEvent NextStarting(DateTime today, out DateTime start)
        {
            SeasonEvent best = null;
            start = DateTime.MaxValue;
            foreach (var e in All)
                for (int y = today.Year; y <= today.Year + 1; y++)
                {
                    var (s, _) = e.Dates(y);
                    if (s > today.Date && s < start) { start = s; best = e; }
                }
            return best;
        }

        /// <summary>The last day of the event on now (its end date, local).</summary>
        public static DateTime LastDay(SeasonEvent e) => e == null ? DateTime.MinValue : e.Dates(Year).Item2;

        /// <summary>Easter Sunday (Gregorian calendar).</summary>
        public static DateTime EasterSunday(int y)
        {
            int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31, day = ((h + l - 7 * m + 114) % 31) + 1;
            return new DateTime(y, month, day);
        }

        // ------------------------------------------------------------------ progress

        private static string GamesKey(SeasonEvent e, int year) => "palace.event." + e.Id + "." + year + ".games";

        public static int GamesPlayed(SeasonEvent e) => e == null ? 0 : PlayerPrefs.GetInt(GamesKey(e, Year), 0);

        public static event Action Changed;

        /// <summary>A finished game: counts towards the event on now. Returns the lines for the results screen (rewards earned).</summary>
        public static List<string> GameFinished()
        {
            var lines = new List<string>();
            var e = Active;
            if (e == null) return lines;
            int games = GamesPlayed(e) + 1;
            PlayerPrefs.SetInt(GamesKey(e, Year), games);
            foreach (var r in e.Rewards)
                if (r.Games == games) lines.Add(Loc.T(e.Name) + ": " + Give(r));
            Reward next = NextReward(e);
            if (next != null && lines.Count == 0)
                lines.Add(next.Games - games == 1 ? Loc.F("{0}: 1 more game for the next reward!", Loc.T(e.Name))
                                                  : Loc.F("{0}: {1} more games for the next reward", Loc.T(e.Name), next.Games - games));
            PlayerPrefs.Save();
            Changed?.Invoke();
            return lines;
        }

        public static Reward NextReward(SeasonEvent e)
        {
            int games = GamesPlayed(e);
            foreach (var r in e.Rewards) if (r.Games > games) return r;
            return null;
        }

        public static bool Earned(SeasonEvent e, Reward r) => GamesPlayed(e) >= r.Games || (r.ItemId != null && Cosmetics.OwnsId(r.ItemId));

        private static string Give(Reward r)
        {
            if (r.ItemId == null)
            {
                Cosmetics.AddCoins(r.Coins);
                return Loc.F("+{0} coins", r.Coins.ToString("N0"));
            }
            Cosmetics.Grant(r.ItemId);
            CosmeticItem item = Find(r);
            ItemReveal.Won(item);
            return Loc.F("New {0}: {1}!", Loc.T(RewardBag.CategoryName(r.Category)), Loc.T(item != null ? item.displayName : r.ItemId));
        }

        public static CosmeticItem Find(Reward r)
        {
            var lib = CosmeticLibrary.Instance;
            if (lib == null || r.ItemId == null) return null;
            foreach (var item in lib.Items(r.Category)) if (item != null && item.id == r.ItemId) return item;
            return null;
        }

        // ------------------------------------------------------------------ exclusive items

        private static Dictionary<string, SeasonEvent> itemEvents;

        /// <summary>The event a cosmetic comes from (or null): those can only be earned, never bought.</summary>
        public static SeasonEvent EventOf(string itemId)
        {
            if (itemEvents == null)
            {
                itemEvents = new Dictionary<string, SeasonEvent>();
                foreach (var e in All)
                    foreach (var r in e.Rewards)
                        if (r.ItemId != null) itemEvents[r.ItemId] = e;
            }
            return itemId != null && itemEvents.TryGetValue(itemId, out var ev) ? ev : null;
        }

        public static bool IsEventItem(string itemId) => EventOf(itemId) != null;

        /// <summary>Testing only: set the games played in the event on now (screenshots), or clear them.</summary>
        public static void SetGamesForTesting(int games)
        {
            var e = Active;
            if (e == null) return;
            if (games <= 0) PlayerPrefs.DeleteKey(GamesKey(e, Year)); else PlayerPrefs.SetInt(GamesKey(e, Year), games);
            Changed?.Invoke();
        }
    }
}
