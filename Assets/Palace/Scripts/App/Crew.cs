using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Palace.Net;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Crews: a group of friends who play online together. No server, like Friends: your Crew lives on this phone
    /// and is shared in the game room (its id, tag, name and colour in the seat "look"), so everyone at the table
    /// sees each other's Crew tag. Crewmates are the friends whose phones show the same Crew id.
    ///
    /// Playing together pays: an online game with at least one Crewmate gives everyone in the Crew bonus coins and
    /// XP (+25% with one Crewmate, +50% with two or more), counts towards the weekly Crew goal (15 games: two free
    /// wheel spins) and the Crew streak (days in a row you've played together). When two Crews meet, the Crew whose
    /// best player finishes higher wins the Crew battle. The Crew's weekly score is everyone's weekly points added up.
    ///
    /// The code you share is the tag and the id, e.g. ACE-7K3M9Q. Someone who joins by code learns the Crew's name
    /// and colour the first time they play with a Crewmate.
    /// </summary>
    public static class Crew
    {
        public const int GoalGames = 15, GoalSpins = 2;
        public const int BonusOne = 25, BonusMore = 50; // percent extra coins and XP with one / two or more Crewmates
        public const int NameMax = 18, TagMin = 2, TagMax = 4;

        private const string IdKey = "palace.crew.id", NameKey = "palace.crew.name", TagKey = "palace.crew.tag", ColourKey = "palace.crew.colour",
            WeekKey = "palace.crew.week", GamesKey = "palace.crew.games", ClaimedKey = "palace.crew.claimed", BattlesKey = "palace.crew.battles",
            StreakKey = "palace.crew.streak", LastDayKey = "palace.crew.lastday";
        private const string IdLetters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no 0/O or 1/I to mix up

        /// <summary>The Crew colours (the tag is shown in it at the table).</summary>
        public static readonly Color[] Colours =
        {
            new Color(1f, 0.8f, 0.3f),  new Color(1f, 0.42f, 0.38f), new Color(1f, 0.6f, 0.25f), new Color(0.5f, 0.9f, 0.45f),
            new Color(0.35f, 0.88f, 0.85f), new Color(0.45f, 0.7f, 1f), new Color(0.75f, 0.55f, 1f), new Color(1f, 0.55f, 0.8f)
        };

        public static event Action Changed;

        // ------------------------------------------------------------------ your Crew

        public static bool InCrew => !string.IsNullOrEmpty(Id);
        public static string Id => TestCrew != null ? TestCrew.Value.id : PlayerPrefs.GetString(IdKey, "");
        public static string Tag => TestCrew != null ? TestCrew.Value.tag : PlayerPrefs.GetString(TagKey, "");
        public static string Name => TestCrew != null ? "Test Crew" : PlayerPrefs.GetString(NameKey, "");

        // Testing only: -palace-crew TAG-ID puts this copy in that Crew for the run (nothing saved).
        private static bool testRead;
        private static (string tag, string id)? testCrew;
        private static (string tag, string id)? TestCrew
        {
            get
            {
                if (testRead) return testCrew;
                testRead = true;
                string[] args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-palace-crew");
                if (at >= 0 && at + 1 < args.Length) testCrew = Parse(args[at + 1]);
                return testCrew;
            }
        }
        public static int ColourIndex => Mathf.Clamp(PlayerPrefs.GetInt(ColourKey, 0), 0, Colours.Length - 1);
        public static Color Colour => Colours[ColourIndex];

        /// <summary>The name to show: the Crew's name, or (joined by code, not met anyone yet) "Crew TAG".</summary>
        public static string DisplayName => string.IsNullOrEmpty(Name) ? Loc.F("Crew {0}", Tag) : Name;

        /// <summary>The code to share, e.g. ACE-7K3M9Q.</summary>
        public static string Code => InCrew ? Tag + "-" + Id : "";

        /// <summary>A tag tidied up: capital letters and numbers only, at most 4.</summary>
        public static string CleanTag(string tag)
        {
            string t = Regex.Replace((tag ?? "").ToUpperInvariant(), "[^A-Z0-9]", "");
            return t.Length > TagMax ? t.Substring(0, TagMax) : t;
        }

        public static string CleanName(string name)
        {
            string n = Regex.Replace((name ?? "").Trim(), @"\s+", " ");
            return n.Length > NameMax ? n.Substring(0, NameMax).Trim() : n;
        }

        /// <summary>Start a new Crew. Returns null if it worked, or why not.</summary>
        public static string Create(string name, string tag, int colour)
        {
            name = CleanName(name);
            tag = CleanTag(tag);
            if (name.Length < 2) return Loc.T("Give your Crew a name.");
            if (tag.Length < TagMin) return Loc.F("The tag needs {0} to {1} letters or numbers.", TagMin, TagMax);
            if (NameFilter.IsBlocked(name) || NameFilter.IsBlocked(tag)) return Loc.T("Please choose a different name.");
            var rng = new System.Random(Guid.NewGuid().GetHashCode());
            var id = new char[6];
            for (int i = 0; i < id.Length; i++) id[i] = IdLetters[rng.Next(IdLetters.Length)];
            Set(new string(id), name, tag, colour);
            return null;
        }

        /// <summary>Join with a code (ACE-7K3M9Q, any case, spaces ignored). Returns null if it worked, or why not.</summary>
        public static string Join(string code)
        {
            var parsed = Parse(code);
            if (parsed == null) return Loc.T("That doesn't look like a Crew code. It looks like ACE-7K3M9Q.");
            if (parsed.Value.id == Id) return Loc.T("You're already in this Crew.");
            // The name and colour come from a Crewmate the first time you play together (or from a friend who's in it).
            var known = Friends.All.FirstOrDefault(f => f.crewId == parsed.Value.id && !string.IsNullOrEmpty(f.crewName));
            Set(parsed.Value.id, known != null ? known.crewName : "", known != null ? known.crewTag : parsed.Value.tag, known != null ? known.crewColour : IdColour(parsed.Value.id));
            return null;
        }

        /// <summary>Join a friend's Crew (from the Friends list, or the Crews you've met).</summary>
        public static void JoinFriendsCrew(Friends.Friend f)
        {
            if (f == null || string.IsNullOrEmpty(f.crewId)) return;
            Set(f.crewId, f.crewName, f.crewTag, f.crewColour);
        }

        public static void Leave()
        {
            foreach (string k in new[] { IdKey, NameKey, TagKey, ColourKey, WeekKey, GamesKey, ClaimedKey, BattlesKey, StreakKey, LastDayKey })
                PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
            Debug.Log("[Crew] left the Crew");
            Changed?.Invoke();
        }

        public static (string tag, string id)? Parse(string code)
        {
            string c = Regex.Replace((code ?? "").ToUpperInvariant(), @"\s+", "");
            var m = Regex.Match(c, "^([A-Z0-9]{" + TagMin + "," + TagMax + "})-([A-Z0-9]{6})$");
            if (!m.Success) return null;
            return (m.Groups[1].Value, m.Groups[2].Value);
        }

        /// <summary>A Crew code from the clipboard: on its own, or picked out of a pasted invite message. Null if there isn't one.</summary>
        public static string PasteCode()
        {
            string text;
            try { text = GUIUtility.systemCopyBuffer; }
            catch (Exception) { return null; }
            if (string.IsNullOrWhiteSpace(text)) return null;
            var found = Regex.Matches(text.ToUpperInvariant(), @"\b[A-Z0-9]{2,4}-[A-Z0-9]{6}\b");
            return found.Count > 0 ? found[found.Count - 1].Value : null;
        }

        private static void Set(string id, string name, string tag, int colour)
        {
            bool fresh = id != Id;
            if (fresh)
                foreach (string k in new[] { WeekKey, GamesKey, ClaimedKey, BattlesKey, StreakKey, LastDayKey }) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.SetString(IdKey, id);
            PlayerPrefs.SetString(NameKey, name ?? "");
            PlayerPrefs.SetString(TagKey, CleanTag(tag));
            PlayerPrefs.SetInt(ColourKey, Mathf.Clamp(colour, 0, Colours.Length - 1));
            PlayerPrefs.Save();
            Debug.Log("[Crew] now in " + Code + " (" + DisplayName + ")");
            Changed?.Invoke();
        }

        private static int IdColour(string id) => Mathf.Abs((id ?? "").GetHashCode()) % Colours.Length;

        /// <summary>A tag in its colour for a name label, e.g. "[ACE] " (empty if no Crew).</summary>
        public static string TagPrefix(string tag, int colour)
        {
            if (string.IsNullOrEmpty(tag)) return "";
            return "<color=#" + ColorUtility.ToHtmlStringRGB(Colours[Mathf.Clamp(colour, 0, Colours.Length - 1)]) + ">[" + tag + "]</color> ";
        }

        public static string MyTagPrefix => InCrew ? TagPrefix(Tag, ColourIndex) : "";

        // ------------------------------------------------------------------ this week

        private static void NewWeekCheck()
        {
            if (PlayerPrefs.GetInt(WeekKey, -1) == Friends.WeekId) return;
            PlayerPrefs.SetInt(WeekKey, Friends.WeekId);
            PlayerPrefs.SetInt(GamesKey, 0);
            PlayerPrefs.SetInt(BattlesKey, 0);
        }

        /// <summary>Online games this week with at least one Crewmate.</summary>
        public static int GamesThisWeek => PlayerPrefs.GetInt(WeekKey, -1) == Friends.WeekId ? PlayerPrefs.GetInt(GamesKey, 0) : 0;
        public static int BattlesWonThisWeek => PlayerPrefs.GetInt(WeekKey, -1) == Friends.WeekId ? PlayerPrefs.GetInt(BattlesKey, 0) : 0;
        public static bool GoalClaimed => PlayerPrefs.GetInt(ClaimedKey, -1) == Friends.WeekId;

        /// <summary>Days in a row you've played with your Crew (0 once a day is missed).</summary>
        public static int Streak
        {
            get
            {
                long last = long.Parse(PlayerPrefs.GetString(LastDayKey, "0"));
                return Friends.Today - last <= 1 ? PlayerPrefs.GetInt(StreakKey, 0) : 0;
            }
        }

        /// <summary>The friends who were in your Crew the last time you saw them.</summary>
        public static List<Friends.Friend> Members => InCrew ? Friends.All.Where(f => f.crewId == Id).ToList() : new List<Friends.Friend>();

        /// <summary>The Crew's points this week: yours plus every Crewmate's.</summary>
        public static int PointsThisWeek => Friends.MyWeekPoints + Members.Sum(Friends.PointsThisWeek);

        /// <summary>Every Crew you know of (yours, and your friends'), with this week's points, best first.</summary>
        public static List<(string id, string tag, string name, int colour, int members, int points, bool mine)> Leaderboard()
        {
            var crews = new Dictionary<string, (string tag, string name, int colour, int members, int points)>();
            foreach (var f in Friends.All)
            {
                if (string.IsNullOrEmpty(f.crewId)) continue;
                crews.TryGetValue(f.crewId, out var c);
                crews[f.crewId] = (string.IsNullOrEmpty(c.tag) ? f.crewTag : c.tag, string.IsNullOrEmpty(c.name) ? f.crewName : c.name,
                    c.members == 0 ? f.crewColour : c.colour, c.members + 1, c.points + Friends.PointsThisWeek(f));
            }
            if (InCrew)
            {
                crews.TryGetValue(Id, out var c);
                crews[Id] = (Tag, DisplayName, ColourIndex, c.members + 1, c.points + Friends.MyWeekPoints);
            }
            return crews.Select(kv => (kv.Key, kv.Value.tag, string.IsNullOrEmpty(kv.Value.name) ? Loc.F("Crew {0}", kv.Value.tag) : kv.Value.name,
                    kv.Value.colour, kv.Value.members, kv.Value.points, kv.Key == Id))
                .OrderByDescending(c => c.Item6).ThenBy(c => c.Item7 ? 0 : 1).ToList();
        }

        // ------------------------------------------------------------------ in a game room

        /// <summary>The look with this phone's Crew filled in.</summary>
        public static LobbySeat WithCrew(this LobbySeat look)
        {
            FillLook(look);
            return look;
        }

        /// <summary>What this phone shows in the game room.</summary>
        public static void FillLook(LobbySeat look)
        {
            look.CrewId = Id;
            look.CrewTag = InCrew ? Tag : "";
            look.CrewName = InCrew ? Name : "";
            look.CrewColour = InCrew ? ColourIndex : 0;
        }

        /// <summary>
        /// Someone in your Crew is in the room: if you joined by code and don't know the Crew's name yet, take it
        /// from them (and its colour and tag).
        /// </summary>
        public static void Met(IReadOnlyList<LobbySeat> seats)
        {
            if (!InCrew || !string.IsNullOrEmpty(Name) || seats == null) return;
            foreach (var s in seats)
                if (s != null && !s.IsBot && s.CrewId == Id && s.PlayerId != Friends.MyId && !string.IsNullOrEmpty(s.CrewName))
                {
                    Set(Id, s.CrewName, s.CrewTag, s.CrewColour);
                    return;
                }
        }

        /// <summary>How many of your Crewmates are in the room (not counting you).</summary>
        public static int CrewmatesIn(IReadOnlyList<LobbySeat> seats)
        {
            if (!InCrew || seats == null) return 0;
            string me = Friends.MyId;
            return seats.Count(s => s != null && !s.IsBot && s.CrewId == Id && s.PlayerId != me);
        }

        /// <summary>The bonus for this many Crewmates at the table, in percent.</summary>
        public static int BonusPercent(int crewmates) => crewmates <= 0 ? 0 : crewmates == 1 ? BonusOne : BonusMore;

        /// <summary>
        /// An online game ended with Crewmates at the table: count it towards the weekly goal and the streak, and
        /// settle any Crew battle. Returns the lines for the results screen.
        /// </summary>
        public static List<string> GameFinished(IReadOnlyList<LobbySeat> seats, IReadOnlyList<int> positions)
        {
            var lines = new List<string>();
            if (!InCrew || seats == null) return lines;
            NewWeekCheck();
            int crewmates = CrewmatesIn(seats);
            if (crewmates > 0)
            {
                int games = PlayerPrefs.GetInt(GamesKey, 0) + 1;
                PlayerPrefs.SetInt(GamesKey, games);
                long today = Friends.Today, last = long.Parse(PlayerPrefs.GetString(LastDayKey, "0"));
                if (today != last)
                {
                    int streak = today - last == 1 ? PlayerPrefs.GetInt(StreakKey, 0) + 1 : 1;
                    PlayerPrefs.SetInt(StreakKey, streak);
                    PlayerPrefs.SetString(LastDayKey, today.ToString());
                    if (streak >= 2) lines.Add(Loc.F("Crew streak: {0} days in a row!", streak));
                }
                if (games >= GoalGames && !GoalClaimed)
                {
                    PlayerPrefs.SetInt(ClaimedKey, Friends.WeekId);
                    int given = PrizeWheel.AddBonusSpins(GoalSpins);
                    lines.Add(Loc.F("Crew goal complete! +{0} free wheel spins", Math.Max(given, 1)));
                }
                else if (!GoalClaimed) lines.Add(Loc.F("Crew goal: {0} / {1} games together this week", games, GoalGames));
            }

            // A Crew battle: two or more Crews at the table, and yours is one of them. The Crew whose best player
            // finished highest wins.
            var best = new Dictionary<string, (string tag, int position)>();
            for (int i = 0; i < seats.Count && i < positions.Count; i++)
            {
                var s = seats[i];
                if (s == null || s.IsBot || string.IsNullOrEmpty(s.CrewId) || positions[i] <= 0) continue;
                if (!best.TryGetValue(s.CrewId, out var b) || positions[i] < b.position) best[s.CrewId] = (s.CrewTag, positions[i]);
            }
            if (best.Count >= 2 && best.ContainsKey(Id))
            {
                var winner = best.OrderBy(kv => kv.Value.position).First();
                var others = best.Where(kv => kv.Key != winner.Key).Select(kv => "[" + kv.Value.tag + "]");
                if (winner.Key == Id)
                {
                    PlayerPrefs.SetInt(BattlesKey, PlayerPrefs.GetInt(BattlesKey, 0) + 1);
                    lines.Add(Loc.F("Crew battle won! [{0}] beat {1}", Tag, string.Join(", ", others)));
                }
                else lines.Add(Loc.F("Crew battle: [{0}] beat [{1}] this time", winner.Value.tag, Tag));
            }
            PlayerPrefs.Save();
            if (lines.Count > 0) Changed?.Invoke();
            return lines;
        }

        /// <summary>Testing only: a Crew with a few sample Crewmates (and another Crew) for screenshots.</summary>
        public static void AddSampleCrewForTesting()
        {
            if (!InCrew) Create("Night Owls", "OWL", 6);
            Friends.SetCrewForTesting(Id, Tag, Name, ColourIndex, "XQ4P7K", "ACE", "Ace High", 1);
            NewWeekCheck();
            PlayerPrefs.SetInt(GamesKey, 9);
            PlayerPrefs.SetInt(StreakKey, 3);
            PlayerPrefs.SetString(LastDayKey, Friends.Today.ToString());
            PlayerPrefs.SetInt(BattlesKey, 2);
            Changed?.Invoke();
        }
    }
}
