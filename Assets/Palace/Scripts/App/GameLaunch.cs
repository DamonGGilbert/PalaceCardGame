namespace Palace
{
    // How the next game should start. The main menu fills this in, then loads the Game scene.
    public static class GameLaunch
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "Game";

        // Opens the game: a loading screen goes up first and stays until the table is ready and running smoothly.
        public static void LoadGame()
        {
            LoadingCover.Show();
            UnityEngine.SceneManagement.SceneManager.LoadScene(GameScene);
        }

        public static string PlayerName = "You";
        public static int BotCount = 3;
        public static bool SpectateOnly;   // every seat is a bot (used for testing / "watch a game")
        public static int Seed;            // 0 = random
        public static int BotLevel = 1;    // 0 Easy, 1 Normal, 2 Hard
        public static bool Tutorial;       // the guided first game
        public static bool SwapMode;       // optional "swap before play" mode
        public static Core.HouseRules Rules; // the chosen game mode (null = Classic, plus SwapMode)
        public static bool Resume;         // carry on the saved game (SavedMatch) instead of dealing a new one
        public static bool Duel;           // the daily Quick Duel (cleared whenever the menu opens)
        public static bool Wave;           // a game of the daily Five Waves (WaveRun; cleared whenever the menu opens)

        // Shown on the Multiplayer screen after returning from a game (e.g. "The host left").
        public static string MenuMessage;

        // Set by the splash screen so it only shows once per app launch.
        public static bool SplashShown;

        // Settings tab to reopen after the menu reloads (language / text size change), or -1.
        public static int ReopenSettingsTab = -1;
    }
}
