using Palace.Core;
using UnityEngine;

namespace Palace
{
    // House rules, saved on the device.
    public static class GameModes
    {
        public static readonly string[] DeckNames = { "Auto", "1", "2", "3" };
        public static readonly string[] HandNames = { "3", "4", "5" };
        public static readonly string[] FaceDownNames = { "1", "3", "5" };
        public const int MinHand = 3, MaxHand = 5, MaxDecks = 3;

        // A card power in the checklist: button label, short name and where it's saved.
        public sealed class Power
        {
            public string Label, Short, Key;
            public Power(string label, string shortName, string key) { Label = label; Short = shortName; Key = key; }
            public bool On
            {
                get => PlayerPrefs.GetInt(Key, 1) == 1;
                set => PlayerPrefs.SetInt(Key, value ? 1 : 0);
            }
        }

        public static readonly Power Two = new Power("2 resets the pile", "2 reset", "palace.rule.two");
        public static readonly Power Three = new Power("3 copies the card below", "3 copy", "palace.rule.three");
        public static readonly Power Seven = new Power("7: higher or lower", "7 higher/lower", "palace.rule.seven");
        public static readonly Power Eight = new Power("8 skips a player", "8 skip", "palace.rule.eight");
        public static readonly Power EightOneVsOne = new Power("8 skips in a 1v1 too", "8 skip in a 1v1", "palace.rule.eight1v1");
        public static readonly Power EightPassOn = new Power("8s can be passed on", "passing 8s on", "palace.rule.eightpass");
        public static readonly Power Ten = new Power("10 burns the pile", "10 burn", "palace.rule.ten");
        public static readonly Power Queen = new Power("Queen reverses play", "Queen reverse", "palace.rule.queen");
        public static readonly Power Ace = new Power("Ace: pick its value", "Ace choice", "palace.rule.ace");
        public static readonly Power Four = new Power("Four of a kind burns", "four of a kind", "palace.mode.four");
        public static readonly Power Runs = new Power("Runs", "runs", "palace.rule.runs");
        public static readonly Power PickUpAnyTime = new Power("Pick up any time", "pick up any time", "palace.rule.pickup");

        // The checklist, in the order it's shown.
        public static readonly Power[] Powers = { Two, Three, Seven, Eight, EightOneVsOne, EightPassOn, Ten, Queen, Ace, Four, Runs, PickUpAnyTime };

        // 0 = automatic, otherwise 1-3 decks.
        public static int Decks
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("palace.mode.decks", 0), 0, MaxDecks);
            set => PlayerPrefs.SetInt("palace.mode.decks", Mathf.Clamp(value, 0, MaxDecks));
        }

        public static int HandCards
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("palace.mode.hand", HouseRules.HandSize), MinHand, MaxHand);
            set => PlayerPrefs.SetInt("palace.mode.hand", Mathf.Clamp(value, MinHand, MaxHand));
        }

        // Face-down cards each: 1, 3 or 5, in games against the computers.
        public static int FaceDown
        {
            get => PlayerPrefs.GetInt("palace.mode.facedown", HouseRules.TableCards) is int n && (n == 1 || n == 5) ? n : HouseRules.TableCards;
            set => PlayerPrefs.SetInt("palace.mode.facedown", value);
        }

        public static bool Swap
        {
            get => PlayerPrefs.GetInt("palace.swapmode", 0) == 1;
            set => PlayerPrefs.SetInt("palace.swapmode", value ? 1 : 0);
        }

        // The rules for the next game from the saved options. Online tables always have three face-down cards.
        public static HouseRules BuildRules(bool online = false) => new HouseRules
        {
            FaceDownCards = online ? HouseRules.TableCards : FaceDown,
            DeckCount = Decks,
            HandCards = HandCards,
            SwapBeforePlay = Swap,
            TwoResets = Two.On,
            ThreeCopies = Three.On,
            SevenHigherLower = Seven.On,
            EightSkips = Eight.On,
            EightSkipsWithTwoLeft = EightOneVsOne.On,
            EightCounters = EightPassOn.On,
            TenBurns = Ten.On,
            QueenReverses = Queen.On,
            AceChoice = Ace.On,
            FourOfAKindBurns = Four.On,
            FaceDownRuns = Runs.On,
            PickUpByChoice = PickUpAnyTime.On
        };

        // Every card power back on, and the classic deck and hand (the school rules).
        public static void ResetToClassic()
        {
            foreach (var p in Powers) p.On = true;
            Decks = 0;
            HandCards = HouseRules.HandSize;
            FaceDown = HouseRules.TableCards;
            Swap = false;
            PlayerPrefs.Save();
        }

        // The card powers these rules switch off, by their short names (translated).
        public static System.Collections.Generic.List<string> PowersOff(HouseRules r)
        {
            var off = new System.Collections.Generic.List<string>();
            if (!r.TwoResets) off.Add(Loc.T(Two.Short));
            if (!r.ThreeCopies) off.Add(Loc.T(Three.Short));
            if (!r.SevenHigherLower) off.Add(Loc.T(Seven.Short));
            if (!r.EightSkips) off.Add(Loc.T(Eight.Short));
            else
            {
                if (!r.EightSkipsWithTwoLeft) off.Add(Loc.T(EightOneVsOne.Short));
                if (!r.EightCounters) off.Add(Loc.T(EightPassOn.Short));
            }
            if (!r.TenBurns) off.Add(Loc.T(Ten.Short));
            if (!r.QueenReverses) off.Add(Loc.T(Queen.Short));
            if (!r.AceChoice) off.Add(Loc.T(Ace.Short));
            if (!r.FourOfAKindBurns) off.Add(Loc.T(Four.Short));
            if (!r.FaceDownRuns) off.Add(Loc.T(Runs.Short));
            if (!r.PickUpByChoice) off.Add(Loc.T(PickUpAnyTime.Short));
            return off;
        }

        // A short name for the Single Player screen: "Classic", "Classic + swap" or "3 powers off" (translated).
        public static string Name(HouseRules r)
        {
            int off = PowersOff(r).Count;
            bool classicTable = r.DeckCount == 0 && r.HandCards == HouseRules.HandSize && r.FaceDownCards == HouseRules.TableCards && !r.SwapBeforePlay;
            if (off == 0) return Loc.T(classicTable ? "Classic" : "Custom");
            return off == 1 ? Loc.T("1 power off") : Loc.F("{0} powers off", off);
        }

        // A one-line summary for this many players, e.g. "1 deck, 3 cards in hand. Off: 8 skip, Queen reverse".
        public static string Summary(HouseRules r, int players)
        {
            int decks = r.DecksFor(players);
            string text = (decks == 1 ? Loc.T("1 deck") : Loc.F("{0} decks", decks)) + ", " + Loc.F("{0} cards in hand", r.HandCards);
            if (r.SwapBeforePlay) text += ", " + Loc.T("swap first");
            var off = PowersOff(r);
            text += off.Count == 0 ? ". " + Loc.T("All card powers on") : ". " + Loc.T("Off:") + " " + string.Join(", ", off);
            return text;
        }
    }

    // Names for computer players, picked at random so every table feels different.
    public static class BotNames
    {
        private static readonly string[] All =
        {
            "Alex", "Jordan", "Sam", "Charlie", "Riley", "Taylor", "Morgan", "Casey", "Jamie", "Robin",
            "Frankie", "Billie", "Ash", "Max", "Ellis", "Rowan", "Quinn", "Harley", "Drew", "Jesse",
            "Mia", "Leo", "Ava", "Noah", "Ella", "Oscar", "Isla", "Theo", "Ruby", "Finn",
            "Poppy", "Archie", "Freya", "Alfie", "Daisy", "Arlo", "Nora", "Hugo", "Ivy", "Reggie",
            "Maya", "Kai", "Zara", "Milo", "Lola", "Ezra", "Iris", "Rory", "Hazel", "Otis",
            "Priya", "Arjun", "Aisha", "Omar", "Yusuf", "Layla", "Kofi", "Amara", "Tariq", "Nia",
            "Mei", "Kenji", "Hana", "Ravi", "Sofia", "Mateo", "Lucia", "Diego", "Elena", "Pablo",
            "Zofia", "Kuba", "Ola", "Marek", "Ania", "Bruno", "Greta", "Lars", "Ingrid", "Sven",
            "Niamh", "Cian", "Siobhan", "Callum", "Morag", "Dylan", "Bethan", "Gethin", "Fern", "Duncan",
            "Bea", "Stan", "Dot", "Bernie", "Mabel", "Albie", "Peggy", "Wilf", "Edie", "Ted"
        };

        // Some different names, none of them in avoid (e.g. the players' own names).
        public static string[] Pick(int count, System.Random rng, params string[] avoid)
        {
            var pool = new System.Collections.Generic.List<string>(All);
            if (avoid != null)
                foreach (var a in avoid)
                    if (!string.IsNullOrEmpty(a)) pool.RemoveAll(n => string.Equals(n, a.Trim(), System.StringComparison.OrdinalIgnoreCase));
            var result = new string[count];
            for (int i = 0; i < count; i++)
            {
                if (pool.Count == 0) { result[i] = "Bot " + (i + 1); continue; }
                int k = rng.Next(pool.Count);
                result[i] = pool[k];
                pool.RemoveAt(k);
            }
            return result;
        }

        // One name not already used by anyone in taken.
        public static string PickOne(System.Random rng, System.Collections.Generic.IEnumerable<string> taken)
        {
            var avoid = new System.Collections.Generic.List<string>(taken);
            return Pick(1, rng, avoid.ToArray())[0];
        }
    }
}
