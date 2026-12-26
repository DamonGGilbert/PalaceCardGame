using System;
using System.Globalization;
using Palace.Core;
using UnityEngine;

namespace Palace
{
    // The daily Five Waves run: five games with changing rules. Come last once and you may try that wave again; come last twice and the run is over.
    // The next run opens 24 hours after this one was started.
    public static class WaveRun
    {
        public const int Prize = 1000;
        public static readonly TimeSpan Length = TimeSpan.FromHours(24);

        public enum State { Ready, Playing, Lost, Won }
        public enum Result { Next, Again, Lost, Won }

        private const string StartKey = "palace.waves.start", SeedKey = "palace.waves.seed", WaveKey = "palace.waves.wave", UsedKey = "palace.waves.used", StateKey = "palace.waves.state";

        public static event Action Changed;

        private static DateTime Started => long.TryParse(PlayerPrefs.GetString(StartKey, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks) ? new DateTime(ticks, DateTimeKind.Utc) : default;

        // Until the next run opens. A clock moved backwards never makes it longer than a day, and never opens one early.
        public static TimeSpan Left
        {
            get
            {
                TimeSpan left = Started + Length - DateTime.UtcNow;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left > Length ? Length : left;
            }
        }

        public static State Now => Left <= TimeSpan.Zero ? State.Ready : (State)PlayerPrefs.GetInt(StateKey, 0);
        public static bool CanPlay => Now == State.Ready || Now == State.Playing;
        public static int Wave => Mathf.Clamp(PlayerPrefs.GetInt(WaveKey, 1), 1, WaveRules.Count);
        public static bool ChanceUsed => PlayerPrefs.GetInt(UsedKey, 0) == 1;
        // Who you face: the same people, dressed the same, if you try a wave again.
        public static int PeopleSeed => unchecked(PlayerPrefs.GetInt(SeedKey, 1) * 131 + Wave * 7919);
        // The boss plays you in one of the moving worlds, picked with the run so it stays the same if you try again.
        public static TableSkin BossTable
        {
            get
            {
                if (!Current.Boss || CosmeticLibrary.Instance == null) return null;
                var worlds = CosmeticLibrary.Instance.tables.FindAll(t => t.world != TableWorld.None && !t.storeOnly);
                return worlds.Count > 0 ? worlds[new System.Random(PeopleSeed).Next(worlds.Count)] : null;
            }
        }

        public static WaveRules Current => WaveRules.Build(PlayerPrefs.GetInt(SeedKey, 1), Wave);

        // Sets up the wave you're on as the next game, starting a new run if one is ready.
        public static void Launch()
        {
            if (Now == State.Ready)
            {
                PlayerPrefs.SetString(StartKey, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
                PlayerPrefs.SetInt(SeedKey, UnityEngine.Random.Range(1, 1000000));
                PlayerPrefs.SetInt(WaveKey, 1);
                PlayerPrefs.SetInt(UsedKey, 0);
                PlayerPrefs.SetInt(StateKey, (int)State.Playing);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
            WaveRules wave = Current;
            GameLaunch.PlayerName = GameSettings.PlayerName;
            GameLaunch.BotCount = wave.Players - 1;
            GameLaunch.BotLevel = wave.Level;
            GameLaunch.SwapMode = wave.Rules.SwapBeforePlay;
            GameLaunch.Tutorial = GameLaunch.SpectateOnly = GameLaunch.Duel = false;
            GameLaunch.Seed = 0;
            GameLaunch.Rules = wave.Rules;
            GameLaunch.Wave = true;
        }

        // The wave ended. The prize is paid by the results screen, once, when this returns Won.
        public static Result Finish(bool last)
        {
            Result result;
            if (!last)
            {
                result = Wave >= WaveRules.Count ? Result.Won : Result.Next;
                if (result == Result.Won) PlayerPrefs.SetInt(StateKey, (int)State.Won);
                else PlayerPrefs.SetInt(WaveKey, Wave + 1);
            }
            else
            {
                result = ChanceUsed ? Result.Lost : Result.Again;
                if (result == Result.Lost) PlayerPrefs.SetInt(StateKey, (int)State.Lost);
                else PlayerPrefs.SetInt(UsedKey, 1);
            }
            PlayerPrefs.Save();
            Changed?.Invoke();
            Debug.Log("[Waves] " + (last ? "came last" : "through") + ": " + result + ", wave " + Wave + (ChanceUsed ? ", second chance used" : ""));
            return result;
        }

        public static string TimeText(TimeSpan t) => Loc.F("{0}h {1}m", (int)t.TotalHours, t.Minutes);

        // Testing only.
        public static void ResetForTesting()
        {
            foreach (string k in new[] { StartKey, SeedKey, WaveKey, UsedKey, StateKey }) PlayerPrefs.DeleteKey(k);
            Changed?.Invoke();
        }

        // Testing only: a run whose current wave has this twist.
        public static void TestTwist(WaveRules.Twist twist)
        {
            for (int seed = 1; Current.Extra != twist && seed < 500; seed++) PlayerPrefs.SetInt(SeedKey, seed);
        }

        public static void TestAt(int wave, bool used = true) { PlayerPrefs.SetInt(WaveKey, wave); PlayerPrefs.SetInt(UsedKey, used ? 1 : 0); }

        public static void TestHoursPassed(double hours) => PlayerPrefs.SetString(StartKey, (Started - TimeSpan.FromHours(hours)).Ticks.ToString(CultureInfo.InvariantCulture));
    }
}
