using UnityEngine;

namespace Palace
{
    // Player preferences, saved on the device with PlayerPrefs. Read anywhere with e.g. GameSettings.SfxVolume.
    public static class GameSettings
    {
        public enum AnimationSpeed { Off = 0, Fast = 1, Normal = 2 }

        public static readonly string[] AnimationNames = { "Off", "Fast", "Normal" };
        public static readonly string[] FrameRateNames = { "Normal", "High" };
        public static readonly string[] TableColourNames = { "Pub", "Green", "Blue", "Red" };
        public static readonly string[] CardBackNames = { "Pub", "Burgundy", "Navy" };
        public static readonly string[] BotSpeedNames = { "Relaxed", "Normal", "Quick" };

        // Single player game speed: 0 = x1, 1 = x2, 2 = x4 (the Speed button at the top left).
        public static int GameSpeed
        {
            get => PlayerPrefs.GetInt("palace.gamespeed", 0);
            set => PlayerPrefs.SetInt("palace.gamespeed", Mathf.Clamp(value, 0, 2));
        }

        // How long computer players "think": 0 Relaxed, 1 Normal, 2 Quick.
        public static int BotSpeed
        {
            get => PlayerPrefs.GetInt("palace.botspeed", 1);
            set => PlayerPrefs.SetInt("palace.botspeed", Mathf.Clamp(value, 0, 2));
        }

        // Average seconds a computer player waits before acting.
        public static float BotThinkSeconds => BotSpeed == 0 ? 1.9f : BotSpeed == 2 ? 0.7f : 1.25f;

        // Extra pause after someone picks up the pile, so everyone can take it in.
        public static float PickUpPauseSeconds => BotSpeed == 0 ? 2.4f : BotSpeed == 2 ? 1.0f : 1.7f;

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat("palace.sfx", 0.8f);
            set => PlayerPrefs.SetFloat("palace.sfx", Mathf.Clamp01(value)); // read on every sound, so nothing else to update
        }

        public static AnimationSpeed Animation
        {
            get => (AnimationSpeed)PlayerPrefs.GetInt("palace.anim", (int)AnimationSpeed.Normal);
            set => PlayerPrefs.SetInt("palace.anim", (int)value);
        }

        // Settings calls this Performance: 0 = Normal (30 frames a second, easier on the battery), 1 = High (60).
        public static int FrameRateIndex
        {
            get => PlayerPrefs.GetInt("palace.fps", 1);
            set { PlayerPrefs.SetInt("palace.fps", value); ApplyFrameRate(); }
        }

        public static int TableColour
        {
            get => PlayerPrefs.GetInt("palace.table", 0);
            set => PlayerPrefs.SetInt("palace.table", value);
        }

        public static int CardBack
        {
            get => PlayerPrefs.GetInt("palace.back", 0);
            set => PlayerPrefs.SetInt("palace.back", value);
        }

        public const string NoName = "You"; // until the player types one

        public static string PlayerName
        {
            get => PlayerNames.Clean(PlayerPrefs.GetString("palace.name", NoName), NoName);
            set
            {
                string old = PlayerName;
                RestoreName(value);
                if (PlayerName != old) CloudProgress.MarkLocalChange();
            }
        }

        // From the cloud: sets the name without counting it as a new change here.
        public static void RestoreName(string name) => PlayerPrefs.SetString("palace.name", PlayerNames.Clean(name, NoName));

        public static int BotCount
        {
            get => PlayerPrefs.GetInt("palace.bots", 3);
            set => PlayerPrefs.SetInt("palace.bots", Mathf.Clamp(value, 1, 9));
        }

        public static readonly string[] BotLevelNames = { "Easy", "Normal", "Hard" };

        // How well the computer players play: 0 Easy, 1 Normal, 2 Hard (same rules at every level).
        public static int BotLevel
        {
            get => PlayerPrefs.GetInt("palace.botlevel", 1);
            set => PlayerPrefs.SetInt("palace.botlevel", Mathf.Clamp(value, 0, 2));
        }

        // Profile picture (AvatarArt index), or -1 for the first letter of your name.
        public static int Avatar
        {
            get => PlayerPrefs.GetInt("palace.avatar", -1);
            set => PlayerPrefs.SetInt("palace.avatar", Mathf.Clamp(value, -1, 255));
        }

        // Your profile picture if it's unlocked, otherwise -1.
        public static int AvatarIfUnlocked => AvatarArt.Unlocked(Avatar) ? Avatar : -1;

        // Optional game mode: swap hand and face-up cards before play starts.
        public static bool SwapMode
        {
            get => PlayerPrefs.GetInt("palace.swapmode", 0) == 1;
            set => PlayerPrefs.SetInt("palace.swapmode", value ? 1 : 0);
        }

        // The card log button on the table (every card played this game). On by default.
        public static bool ShowCardLog
        {
            get => PlayerPrefs.GetInt("palace.cardlog", 1) == 1;
            set => PlayerPrefs.SetInt("palace.cardlog", value ? 1 : 0);
        }

        // Show quick reactions (yours and other players'). Off hides them completely.
        public static bool ShowReactions
        {
            get => PlayerPrefs.GetInt("palace.reactions", 1) == 1;
            set => PlayerPrefs.SetInt("palace.reactions", value ? 1 : 0);
        }

        // A phone notification the day after you play, so you don't lose your streak. Off until chosen.
        public static bool StreakReminders
        {
            get => PlayerPrefs.GetInt("palace.reminders", 0) == 1;
            set { PlayerPrefs.SetInt("palace.reminders", value ? 1 : 0); StreakReminder.Refresh(value); }
        }

        // Has the player been asked about streak reminders yet?
        public static bool ReminderOffered
        {
            get => PlayerPrefs.GetInt("palace.reminderoffered", 0) == 1;
            set => PlayerPrefs.SetInt("palace.reminderoffered", value ? 1 : 0);
        }

        // Has the guided first game been finished (or skipped) on this device?
        public static bool TutorialDone
        {
            get => PlayerPrefs.GetInt("palace.tutorialdone", 0) == 1;
            set => PlayerPrefs.SetInt("palace.tutorialdone", value ? 1 : 0);
        }

        // Has the story intro played (it plays once, after the splash on the first launch)?
        public static bool IntroSeen
        {
            get => PlayerPrefs.GetInt("palace.introseen", 0) == 1;
            set => PlayerPrefs.SetInt("palace.introseen", value ? 1 : 0);
        }

        // Help for new players: tips the first time something comes up, the Hint button and the labels on special cards.
        // On until you've played a few games, unless you choose otherwise.
        public static bool BeginnerHelp
        {
            get
            {
                if (AutoPlayHarness.BeginnerTest) return true;
                if (!PlayerPrefs.HasKey("palace.beginnerhelp")) PlayerPrefs.SetInt("palace.beginnerhelp", Progress.Get(Progress.Stat.GamesPlayed) < 15 ? 1 : 0);
                return PlayerPrefs.GetInt("palace.beginnerhelp") == 1;
            }
            set
            {
                if (value && !BeginnerHelp) // switched back on: show them all again
                {
                    foreach (string id in TutorialCoach.TipIds) PlayerPrefs.DeleteKey("palace.tip." + id);
                    PlayerPrefs.SetInt("palace.tips", 1);
                }
                PlayerPrefs.SetInt("palace.beginnerhelp", value ? 1 : 0);
            }
        }

        // The tips that pop up in single player (the Hint button and card labels have their own switch, Beginner help).
        public static bool Tips
        {
            get => AutoPlayHarness.BeginnerTest || (BeginnerHelp && PlayerPrefs.GetInt("palace.tips", 1) == 1);
            set
            {
                if (AutoPlayHarness.BeginnerTest || value == Tips) return;
                if (value) foreach (string id in TutorialCoach.TipIds) PlayerPrefs.DeleteKey("palace.tip." + id);
                if (value && !BeginnerHelp) BeginnerHelp = true;
                PlayerPrefs.SetInt("palace.tips", value ? 1 : 0);
            }
        }

        public static bool TipSeen(string id) => AutoPlayHarness.BeginnerTest ? testTips.Contains(id) : PlayerPrefs.GetInt("palace.tip." + id, 0) == 1;
        public static void MarkTipSeen(string id)
        {
            if (AutoPlayHarness.BeginnerTest) testTips.Add(id); // a test leaves this computer's own settings alone
            else PlayerPrefs.SetInt("palace.tip." + id, 1);
        }
        private static readonly System.Collections.Generic.HashSet<string> testTips = new System.Collections.Generic.HashSet<string>();

        // Has the player been offered the guided game yet?
        public static bool TutorialOffered
        {
            get => PlayerPrefs.GetInt("palace.tutorialoffered", 0) == 1;
            set => PlayerPrefs.SetInt("palace.tutorialoffered", value ? 1 : 0);
        }

        // polish + accessibility

        public static readonly string[] OnOffNames = { "Off", "On" };
        public static readonly string[] CardColourNames = { "2 colours", "4 colours" };
        public static readonly string[] TextSizeNames = { "Normal", "Large" };
        public static readonly string[] HandOrderNames = { "By rank", "By suit" };

        // Phone buzzes on burns, pick-ups and your turn (phones and tablets only).
        public static bool Vibration
        {
            get => PlayerPrefs.GetInt("palace.vibrate", 1) == 1;
            set => PlayerPrefs.SetInt("palace.vibrate", value ? 1 : 0);
        }

        // Four-colour deck: diamonds blue and clubs green, so every suit is easy to tell apart.
        public static bool FourColourDeck
        {
            get => PlayerPrefs.GetInt("palace.fourcolour", 0) == 1;
            set => PlayerPrefs.SetInt("palace.fourcolour", value ? 1 : 0);
        }

        // Colour of the menu boxes and buttons (0 = wood): see MenuColours.
        public static int MenuColour
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("palace.menucolour", 0), 0, MenuColours.Names.Length - 1);
            set => PlayerPrefs.SetInt("palace.menucolour", value);
        }

        // Colour-blind mode for the menus (0 off, 1 red-green, 2 blue-yellow): see ColourModes.
        public static int ColourMode
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("palace.colourblind", 0), 0, 2);
            set => PlayerPrefs.SetInt("palace.colourblind", value);
        }

        public static readonly string[] CardFaceNames = { "Classic", "Simple" };

        // Card faces: 0 Classic (traditional pip patterns, picture court cards, compact corners, like a real deck) or 1 Simple.
        public static int CardFaceStyle
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("palace.cardfaces", 0), 0, 1);
            set => PlayerPrefs.SetInt("palace.cardfaces", Mathf.Clamp(value, 0, 1));
        }

        public static bool ClassicFaces => CardFaceStyle == 0;

        // Larger text everywhere (where it fits).
        public static bool LargeText
        {
            get => PlayerPrefs.GetInt("palace.largetext", 0) == 1;
            set => PlayerPrefs.SetInt("palace.largetext", value ? 1 : 0);
        }

        public static float TextScale => LargeText ? 1.32f : 1.18f;

        // 0 = sort the hand by rank, 1 = group it by suit.
        public static int HandOrder
        {
            get => PlayerPrefs.GetInt("palace.handorder", 0);
            set => PlayerPrefs.SetInt("palace.handorder", Mathf.Clamp(value, 0, 1));
        }

        // Temporary speed used by automated tests; never saved.
        public static AnimationSpeed? AnimationOverride;

        // Multiplier for animation durations. 0 = instant.
        public static float AnimationScale
        {
            get
            {
                switch (AnimationOverride ?? Animation)
                {
                    case AnimationSpeed.Off: return 0f;
                    case AnimationSpeed.Fast: return 0.55f;
                    default: return 1f;
                }
            }
        }

        public static void ApplyFrameRate()
        {
            Application.targetFrameRate = FrameRateIndex == 0 ? 30 : 60;
            // Nothing here is brighter than white, so skip the extra-bright copy of the screen: less work and battery on phones.
            if (Camera.main != null) Camera.main.allowHDR = false;
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
