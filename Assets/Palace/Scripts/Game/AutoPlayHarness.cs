using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Palace.Core;
using TMPro;
using UnityEngine;

namespace Palace
{
    // TESTING ONLY.
    public class AutoPlayHarness : MonoBehaviour
    {
        public static bool Active { get; private set; }
        // "-palace-chatty": computer players talk during a test game too, for pictures.
        public static readonly bool Chatty = TestArgs.Has("-palace-chatty");

        // "-palace-netagain" (network tests): after the game, both copies go back to the main menu and play a second online game.
        public static int AgainRound;

        private GameController controller;
        private int gamesWanted;
        private int gamesPlayed;
        private int errors;
        private string shotsDir;
        private bool midShotTaken, lateShotTaken;
        private static readonly bool AceTest = TestArgs.Has("-palace-acetest");
        // "-palace-continue N": saves the game as a real one is, and stops dead at turn N. Run it again (N = 0 to play to the end) and it carries on.
        public static readonly bool ContinueTest = TestArgs.Has("-palace-continue");
        private int stopAt = -1;
        private bool resumeShot;
        private static string Fingerprint(GameState s) => "turn " + s.TurnNumber + " " + s.Phase + " p" + s.ActingPlayer + " deck " + s.DrawPile.Count + " pile " + string.Join("", s.Discard)
            + " hands " + string.Join("/", s.Players.Select(p => string.Join("", p.Hand) + "+" + p.FaceUpCount + "+" + p.FaceDownCount));

        private IEnumerator StopDead()
        {
            string dir = shotsDir;
            controller.HoldAutoPlay = true;
            while (controller.IsBusy) yield return null;
            if (!string.IsNullOrEmpty(dir)) Shot("continue_before");
            yield return new WaitForSecondsRealtime(0.4f);
            Debug.Log("[ContinueTest] stopped at " + Fingerprint(SavedMatch.Load().Game.State));
            PlayerPrefs.Save();
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        public static readonly bool BeginnerTest = TestArgs.Has("-palace-beginner"); // new-player tips in ordinary games
        private float tipTimer;
        private int tipShots;

        public static void AttachIfRequested(GameController controller)
        {
            string[] args = TestArgs.All;
            int games = IntArg(args, "-palace-autoplay", 0);
            if (games <= 0) return;

            Active = true;
            GameLaunch.BotCount = Mathf.Clamp(IntArg(args, "-palace-players", 4), 2, 10) - 1;
            GameLaunch.BotLevel = Mathf.Clamp(IntArg(args, "-palace-botlevel", 1), 0, 2);
            GameLaunch.Tutorial = Array.IndexOf(args, "-palace-tutorial") >= 0; // the guided game, tips auto-dismissed
            if (Array.IndexOf(args, "-palace-swap") >= 0) GameLaunch.Rules = new HouseRules { SwapBeforePlay = true };
            int down = IntArg(args, "-palace-down", 0); // this many face-down cards each
            if (down > 0) GameLaunch.Rules = new HouseRules { FaceDownCards = down };
            if (Array.IndexOf(args, "-palace-duel") >= 0) { DailyGames.ResetForTesting(); DailyGames.StartDuel(); } // the daily Quick Duel
            if (Array.IndexOf(args, "-palace-waves") >= 0) // the daily Five Waves to the end of the run ("-palace-waves 5" starts at wave 5, on the last try)
            {
                WaveRun.ResetForTesting();
                WaveRun.Launch();
                int from = IntArg(args, "-palace-waves", 0);
                if (from > 0) { WaveRun.TestAt(from, Array.IndexOf(args, "-palace-freshtry") < 0); WaveRun.Launch(); }
                int twist = IntArg(args, "-palace-twist", -1); // the wave with this twist (WaveRules.Twist)
                if (twist >= 0) { WaveRun.TestTwist((WaveRules.Twist)twist); WaveRun.Launch(); }
            }
            if (ContinueTest) { GameLaunch.Resume = SavedMatch.Exists; Debug.Log("[ContinueTest] " + (GameLaunch.Resume ? "carrying on" : "a new game")); }
            GameSettings.AnimationOverride = GameSettings.AnimationSpeed.Fast; // not saved to the player's settings

            var harness = controller.gameObject.AddComponent<AutoPlayHarness>();
            harness.controller = controller;
            harness.gamesWanted = games;
            harness.shotsDir = StringArg(args, "-palace-shots");
            if (IntArg(args, "-palace-seed", 0) > 0) GameLaunch.Seed = IntArg(args, "-palace-seed", 0);
            harness.clean = Array.IndexOf(args, "-palace-clean") >= 0; // table-only shots for the app icon
            GameSettings.GameSpeed = 0; // tests start at x1 whatever an earlier run left saved
            harness.idleAll = Array.IndexOf(args, "-palace-idle-all") >= 0;          // network games: this seat never plays by itself (the turn clock does)
            harness.freezeSeconds = IntArg(args, "-palace-freeze", 0);             // freeze this copy once, like a phone switching apps
            harness.freezeAtTurn = IntArg(args, "-palace-freeze-at", 20);
            harness.dropTest = Array.IndexOf(args, "-palace-drop") >= 0;          // network games: lose the connection once and rejoin
            harness.idleTurnTest = Array.IndexOf(args, "-palace-idle-turn") >= 0; // network games: let the turn clock run out once
            if (!string.IsNullOrEmpty(harness.shotsDir)) Directory.CreateDirectory(harness.shotsDir);
            controller.GameFinished += harness.OnGameFinished;
            controller.EventStarted += harness.OnEventStarted;
            controller.MissedFlipShown += e =>
            {
                if (string.IsNullOrEmpty(harness.shotsDir) || harness.clean || harness.missedFlipShots >= 2) return;
                harness.Shot("missed_flip_" + harness.missedFlipShots++);
            };
            Application.logMessageReceived += harness.OnLog;
            if (FrameStats.Wanted) { GameLaunch.Seed = 4242; harness.stats = FrameStats.Begin("table"); } // the same game every time, to compare
            if (GameLaunch.Wave && !string.IsNullOrEmpty(harness.shotsDir)) WaveIntro.Shown = () => harness.EffectShot("wave_intro_" + WaveRun.Wave + (WaveRun.ChanceUsed ? "b" : ""), 0.9f);
            if (Array.IndexOf(args, "-palace-wavequit") >= 0) harness.StartCoroutine(harness.GiveUpWave());
            if (TestArgs.Has("-palace-gaps")) harness.StartCoroutine(harness.Gaps());
            Debug.Log($"[AutoPlay] starting {games} games with {GameLaunch.BotCount + 1} players");
        }

        // "-palace-gaps" (with -palace-shots): 2 to 10 players with every button up, and a line for anything closer than 14.
        private IEnumerator Gaps()
        {
            while (controller == null || controller.Game == null) yield return null;
            yield return new WaitForSecondsRealtime(2.5f);
            controller.enabled = enabled = false;
            for (int n = 2; n <= 10; n++)
            {
                controller.TestSeats(n);
                yield return new WaitForSecondsRealtime(0.35f);
                int close = controller.TestGaps(n, 14f);
                Debug.Log("[Gaps] " + n + " players: " + close + " too close");
                Shot("gaps_" + n);
                yield return new WaitForSecondsRealtime(0.25f);
            }
            Application.Quit();
        }

        // "-palace-wavequit": gives up part way through a wave from the pause menu.
        private IEnumerator GiveUpWave()
        {
            while (controller.Game == null || controller.Game.State.TurnNumber < 3) yield return null;
            controller.TestPause();
            yield return new WaitForSecondsRealtime(0.6f);
            Shot("wave_pause");
            yield return new WaitForSecondsRealtime(0.5f);
            controller.TestLeaveToMenu();
            Debug.Log("[Waves] gave up: " + WaveRun.Now + ", wave " + WaveRun.Wave + ", extra try used " + WaveRun.ChanceUsed);
            Quit();
        }

        private void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errors++;
                Console.WriteLine("[AutoPlay] ERROR: " + message + "\n" + stackTrace);
            }
        }

        private void Update()
        {
            PalaceGame game = controller.Game;
            if (game == null) return;
            if (ContinueTest && stopAt < 0)
            {
                stopAt = IntArg(TestArgs.All, "-palace-continue", 0);
                Debug.Log("[ContinueTest] started at " + Fingerprint(game.State));
            }
            if (ContinueTest && !resumeShot && !controller.IsBusy) { resumeShot = true; if (!string.IsNullOrEmpty(shotsDir)) Shot("continue_after"); }
            if (stopAt > 0 && game.State.TurnNumber >= stopAt && game.State.ActingPlayer == 0 && game.State.Phase != GamePhase.GameOver && !controller.IsBusy) { stopAt = 0; StartCoroutine(StopDead()); }

            if (game.State.TurnNumber > 4000)
            {
                Debug.LogError("[AutoPlay] game exceeded 4000 turns");
                Quit();
            }

            if (controller.TipShowing)
            {
                // Screenshot the first few tips, then press "Got it" (a moment later, so the shot includes the tip).
                float before = tipTimer;
                tipTimer += Time.unscaledDeltaTime;
                if (before < 0.5f && tipTimer >= 0.5f && tipShots < 16 && !string.IsNullOrEmpty(shotsDir)) Shot("tutorial_tip_" + tipShots++);
                if (tipTimer > 0.9f)
                {
                    if (TestArgs.Has("-palace-skiptips")) controller.TestSkipTips();
                    else controller.TestDismissTip();
                    tipTimer = 0f;
                }
                return;
            }

            if (controller.AceTesting) return;
            // You've finished: photograph the Skip button a moment later, let the computers play on a little, then press it.
            if (!skipPressed && controller.CanSkip)
            {
                if (skipTimer == 0f) { Debug.Log("[AutoPlay] Skip appears, win still playing: " + controller.WinPlaying); if (!string.IsNullOrEmpty(shotsDir)) Shot("skip_appears"); }
                skipTimer += Time.unscaledDeltaTime;
                if (!skipShot && skipTimer > 4f) { skipShot = true; if (!string.IsNullOrEmpty(shotsDir)) Shot("skip_button"); }
                if (skipTimer > 5f) { skipPressed = true; Debug.Log("[AutoPlay] pressing Skip at turn " + game.State.TurnNumber); controller.OnSkipPressed(); }
            }
            if (!aceTestDone && game.State.Phase == GamePhase.Playing && game.State.Current == controller.LocalPlayerIndex && !controller.IsBusy
                && game.State.DrawPile.Count > 3 && game.CheckRank(Rank.Two).Legal && AceTest)
            {
                aceTestDone = true;
                controller.StartCoroutine(controller.TestHeldAce(Shot));
                return;
            }

            // Long-running network tests.
            if (idleAll && Palace.Net.NetSession.Instance != null && Palace.Net.NetSession.Instance.InGame) controller.HoldAutoPlay = true;
            if (freezeSeconds > 0 && !frozen && game.State.TurnNumber >= freezeAtTurn)
            {
                frozen = true;
                Debug.Log("[AutoPlay] freezing for " + freezeSeconds + "s at turn " + game.State.TurnNumber + " (like switching apps)");
                System.Threading.Thread.Sleep(freezeSeconds * 1000);
                Debug.Log("[AutoPlay] unfrozen");
            }
            if (Time.unscaledTime >= nextHeartbeatLog)
            {
                nextHeartbeatLog = Time.unscaledTime + 60f;
                var ns = Palace.Net.NetSession.Instance;
                if (ns != null) Debug.Log("[AutoPlay] minute check: turn " + game.State.TurnNumber + ", connected=" + ns.Connected + ", reconnecting=" + ns.Reconnecting + ", t=" + (int)Time.unscaledTime + "s");
            }

            if (dropTest && !dropTested && Palace.Net.NetSession.Active && !Palace.Net.NetSession.Instance.IsHost
                && game.State.TurnNumber >= 10 && !controller.IsBusy)
                StartCoroutine(DropTest());

            if (idleTurnTest && !idleTested && Palace.Net.NetSession.Active && game.State.TurnNumber >= 6 && !controller.IsBusy
                && game.State.Phase == GamePhase.Playing && game.State.Current == controller.LocalPlayerIndex)
                StartCoroutine(IdleTurnTest());

            if (!dragTested && game.State.TurnNumber >= 3 && !controller.IsBusy)
            {
                CardView card = controller.FindPlayableHandCard();
                if (card != null) StartCoroutine(DragTest(card));
            }

            if (string.IsNullOrEmpty(shotsDir) || gamesPlayed > 0) return;
            if (clean)
            {
                // Clean shots only: the table with no names, buttons or labels (for the app icon).
                if (!cleanBusy && cleanIndex < CleanTurns.Length && game.State.TurnNumber >= CleanTurns[cleanIndex] && !controller.IsBusy)
                    StartCoroutine(CleanShot());
                return;
            }
            if (!pileShotTaken && game.State.Discard.Count >= 6 && !controller.IsBusy)
            {
                pileShotTaken = true;
                StartCoroutine(PileViewerShot());
            }
            if (BeginnerTest && !helpShotTaken && game.State.TurnNumber >= 8 && game.State.Phase == GamePhase.Playing
                && game.State.Current == controller.LocalPlayerIndex && !controller.IsBusy)
            {
                helpShotTaken = true;
                StartCoroutine(HelpShots());
            }
            if (!turnShotTaken && !idleTurnTest && game.State.TurnNumber >= 6 && game.State.Phase == GamePhase.Playing
                && game.State.Current == controller.LocalPlayerIndex && !controller.IsBusy)
            {
                turnShotTaken = true;
                StartCoroutine(YourTurnShots());
            }
            // New rules: a face-down run waiting on this seat (END TURN showing), and a 3 copying the card below.
            if (!runShotTaken && game.State.Phase == GamePhase.FaceDownRun && game.State.PendingPlayer == controller.LocalPlayerIndex && !controller.IsBusy)
            {
                runShotTaken = true;
                StartCoroutine(HoldAndShot("facedown_run", 0.6f));
            }
            if (!loadingShotTaken && LoadingCover.Showing && !string.IsNullOrEmpty(shotsDir))
            {
                loadingShotTaken = true;
                Shot("loading");
            }
            // Network games: the turn timer round a player's picture, early (green) and in the last seconds (red).
            if (!timerShotTaken && !string.IsNullOrEmpty(shotsDir) && controller.TimerPlayer == controller.LocalPlayerIndex && controller.TimerPlayer >= 0 && !controller.IsBusy)
            {
                timerShotTaken = true;
                StartCoroutine(TimerShots());
            }
            if (!otherTimerTaken && !string.IsNullOrEmpty(shotsDir) && controller.TimerPlayer >= 0 && controller.TimerPlayer != controller.LocalPlayerIndex)
            {
                otherTimerTaken = true;
                StartCoroutine(OtherTimerShots());
            }
            // Your go with the choice to pick up: the corner button.
            if (!pickUpShotTaken && !controller.IsBusy && !string.IsNullOrEmpty(shotsDir) && controller.LocalPlayerIndex >= 0 && game.State.Discard.Count > 1
                && game.CanPickUpByChoice(controller.LocalPlayerIndex) && !game.MustPickUp(controller.LocalPlayerIndex))
            {
                pickUpShotTaken = true;
                StartCoroutine(HoldAndShot("pick_up_choice", 1.6f));
            }
            if (!takeShotTaken && !string.IsNullOrEmpty(shotsDir) && controller.MustChooseFaceUp)
            {
                takeShotTaken = true;
                StartCoroutine(controller.TestTakeChoice(Shot));
            }
            if (!aceRunShotTaken && controller.RunAceOfferShowing)
            {
                aceRunShotTaken = true;
                Debug.Log("[AutoPlay] an Ace picked up in a run: play it or keep it");
                StartCoroutine(HoldAndShot("ace_run_offer", 0.6f));
            }
            if (!threeShotTaken && game.State.TopRank == Rank.Three && game.State.CopiedTopRank.HasValue && game.State.CopiedTopRank != Rank.Three
                && game.State.Phase == GamePhase.Playing && !controller.IsBusy)
            {
                threeShotTaken = true;
                Shot("three_copy"); // this very frame: the next player is about to move
                Debug.Log("[AutoPlay] new rules screenshot: three_copy (top 3 counts as " + game.State.EffectiveTopRank + ")");
            }
            if (!speedShotsTaken && game.State.TurnNumber >= 8 && !controller.IsBusy)
            {
                speedShotsTaken = true;
                StartCoroutine(SpeedShots());
            }
            if (!midShotTaken && game.State.TurnNumber >= 12 && !controller.IsBusy)
            {
                midShotTaken = true;
                Shot("game_early");
            }
            if (!lateShotTaken && game.State.DrawPile.Count == 0 && game.State.TurnNumber >= 60 && !controller.IsBusy)
            {
                lateShotTaken = true;
                Shot("game_late");
                StartCoroutine(CardLogShot());
            }
        }

        // new rules

        private float skipTimer;
        private bool skipShot, skipPressed, aceTestDone, runShotTaken, threeShotTaken, aceRunShotTaken, timerShotTaken, loadingShotTaken, takeShotTaken;

        private bool otherTimerTaken;

        // An opponent's clock, as everyone else sees it.
        private IEnumerator OtherTimerShots()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            Shot("turn_timer_other");
            int who = controller.TimerPlayer;
            yield return new WaitForSecondsRealtime(11f);
            if (who >= 0 && controller.TimerPlayer == who) Shot("turn_timer_other_hurry");
        }

        private IEnumerator TimerShots()
        {
            controller.HoldAutoPlay = true;
            yield return new WaitForSecondsRealtime(2f);
            Shot("turn_timer");
            yield return new WaitForSecondsRealtime(GameController.TurnSeconds - 8f);
            Shot("turn_timer_hurry");
            Debug.Log("[AutoPlay] turn timer screenshots taken");
            controller.HoldAutoPlay = false;
        }
        private int missedFlipShots;

        private bool pickUpShotTaken;

        private IEnumerator HoldAndShot(string name, float wait)
        {
            controller.HoldAutoPlay = true;
            yield return new WaitForSecondsRealtime(wait);
            Shot(name);
            Debug.Log("[AutoPlay] new rules screenshot: " + name);
            yield return new WaitForSecondsRealtime(0.2f);
            controller.HoldAutoPlay = false;
        }

        // speed button

        private bool speedShotsTaken;

        // Presses the top-left Speed button through x1, x2, x4 and back to x1, screenshotting each.
        private IEnumerator SpeedShots()
        {
            var cycle = typeof(GameController).GetMethod("CycleSpeed", BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (string label in new[] { "x1", "x2", "x4" })
            {
                yield return new WaitForSecondsRealtime(0.3f);
                Shot("speed_" + label);
                yield return null; // the screenshot is taken at the end of this frame: press the button after it
                Debug.Log("[AutoPlay] speed button at " + label + ": animations x" + Tween.SpeedMultiplier);
                cycle.Invoke(controller, null);
            }
            Debug.Log("[AutoPlay] speed button back to x" + Tween.SpeedMultiplier + " (saved choice " + GameSettings.GameSpeed + ")");
        }

        // dropped connection

        private bool dropTest, dropTested;
        private bool idleAll, frozen;
        private int freezeSeconds, freezeAtTurn;
        private float nextHeartbeatLog = 60f;

        // Cuts this device's connection mid-game (like losing signal) and checks it gets its seat back.
        private IEnumerator DropTest()
        {
            dropTested = true;
            var net = Palace.Net.NetSession.Instance;
            int turnBefore = controller.Game.State.TurnNumber;
            float start = Time.unscaledTime;
            Debug.Log("[AutoPlay] rejoin test: dropping the connection at turn " + turnBefore);
            net.SimulateDrop();
            yield return new WaitForSecondsRealtime(1f);
            if (!string.IsNullOrEmpty(shotsDir)) Shot("reconnecting");
            while (net.Reconnecting && Time.unscaledTime - start < Palace.Net.NetSession.RejoinSeconds + 5f) yield return null;
            float took = Time.unscaledTime - start;
            bool back = Palace.Net.NetSession.Active && !net.Reconnecting;
            // The game should carry on with this device playing again: wait for a few more turns.
            float until = Time.unscaledTime + 30f;
            while (back && controller.Game.State.TurnNumber < turnBefore + 4 && Time.unscaledTime < until) yield return null;
            bool ok = back && controller.Game.State.TurnNumber >= turnBefore + 4 && controller.LocalPlayerIndex >= 0;
            Debug.Log($"[AutoPlay] rejoin test: back={back} after {took:0.0}s, turn now {controller.Game.State.TurnNumber} " + (ok ? "OK" : "FAILED"));
            if (!ok) errors++;
        }

        // multiplayer turn timer

        private bool idleTurnTest, idleTested;

        // Sits on one of your goes in a network game until the clock runs out, then checks you picked up the pile.
        private IEnumerator IdleTurnTest()
        {
            idleTested = true;
            controller.HoldAutoPlay = true;
            PalaceGame game = controller.Game;
            int me = controller.LocalPlayerIndex;
            int handBefore = game.State.Players[me].Hand.Count, pile = game.State.Discard.Count;
            float start = Time.unscaledTime;
            yield return new WaitForSecondsRealtime(4f);
            if (!string.IsNullOrEmpty(shotsDir)) Shot("turn_timer");
            yield return new WaitForSecondsRealtime(12.5f);
            if (!string.IsNullOrEmpty(shotsDir)) Shot("turn_timer_low");
            while (controller.Game.State.Current == me && Time.unscaledTime - start < 40f) yield return null;
            float took = Time.unscaledTime - start;
            while (controller.IsBusy) yield return null;
            int handAfter = controller.Game.State.Players[me].Hand.Count;
            bool ok = took >= GameController.TurnSeconds - 0.5f && took < GameController.TurnSeconds + 6f && (pile == 0 || handAfter == handBefore + pile);
            Debug.Log($"[AutoPlay] turn timer: the go ended after {took:0.0}s, hand {handBefore} -> {handAfter} (pile had {pile}) " + (ok ? "OK" : "FAILED"));
            if (!ok) errors++;
            controller.HoldAutoPlay = false;
        }

        // your turn prompt

        private bool turnShotTaken;

        // Waits on your own go like a distracted player: the edge glow, then the reminder after 8 seconds.
        private IEnumerator YourTurnShots()
        {
            controller.HoldAutoPlay = true;
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("your_turn_glow");
            yield return new WaitForSecondsRealtime(7.7f); // the reminder fires at 8s: catch the bounce and the banner
            Shot("your_turn_nudge");
            yield return new WaitForSecondsRealtime(0.5f);
            controller.HoldAutoPlay = false;
        }

        // clean screenshots (app icon)

        private static readonly int[] CleanTurns = { 8, 14, 20, 28, 36, 46, 58 };
        private bool clean, cleanBusy;
        private int cleanIndex;

        private IEnumerator CleanShot()
        {
            cleanBusy = true;
            controller.HoldAutoPlay = true;
            yield return new WaitForSecondsRealtime(0.8f); // let the cards settle
            while (controller.IsBusy) yield return null;
            HideForCleanShot();
            yield return null;
            yield return null;
            string path = Path.Combine(shotsDir, "clean_" + cleanIndex + ".png");
            TestShots.Capture(path); // (supersizing zooms the overlay UI instead of enlarging it)
            Debug.Log("[AutoPlay] clean screenshot " + path);
            yield return new WaitForSecondsRealtime(0.4f);
            cleanIndex++;
            if (cleanIndex >= CleanTurns.Length) Quit();
            controller.HoldAutoPlay = false;
            cleanBusy = false;
        }

        // Hides everything that isn't cards or the table: names, avatars, count bubbles, labels, buttons.
        private void HideForCleanShot()
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            TableView table = controller.Table;
            if (typeof(GameController).GetField("hudRoot", flags)?.GetValue(controller) is RectTransform hud)
                foreach (Transform child in hud)
                    if (!table.transform.IsChildOf(child)) child.gameObject.SetActive(false);

            foreach (var text in table.GetComponentsInChildren<TMP_Text>(true))
                if (text.GetComponentInParent<CardView>(true) == null) text.enabled = false;

            string[] seatParts = { "plate", "avatar", "avatarRing", "handBadge", "countBubble", "turnGlow", "placeBadge" };
            foreach (var seat in table.GetComponentsInChildren<SeatView>(true))
                foreach (string part in seatParts)
                    if (typeof(SeatView).GetField(part, flags)?.GetValue(seat) is Component c && c != null) c.gameObject.SetActive(false);

            if (typeof(TableView).GetField("effectBadge", flags)?.GetValue(table) is Component badge && badge != null) badge.gameObject.SetActive(false);
            foreach (var ring in table.GetComponentsInChildren<DirectionRing>(true)) ring.gameObject.SetActive(false);
        }

        // effect screenshots

        private readonly System.Collections.Generic.HashSet<string> effectShots = new System.Collections.Generic.HashSet<string>();

        private int lastToPlay = -1;

        private void Burst(string name, float from, int count)
        {
            for (int i = 0; i < count; i++) EffectShot(name + "_" + i, from + i * 0.07f);
        }

        private int burns;

        private void OnEventStarted(GameEvent e)
        {
            if (stats != null) stats.Doing(e.Type + (e.Cards != null ? " x" + e.Cards.Count : "") + " by " + e.Player);
            if (string.IsNullOrEmpty(shotsDir) || clean) return;
            if (e.Type == GameEventType.CardsPlayed)
            {
                if (e.Cards.Count >= 2) Burst("mv_pair", 0.06f, 10);
                if (e.Player == lastToPlay) Burst("mv_combo", 0.3f, 8);
                lastToPlay = e.Player;
            }
            if (e.Type == GameEventType.TurnChanged && e.Player == 0 && lastToPlay >= 0) Burst("mv_turn", 0.05f, 9);
            switch (e.Type)
            {
                case GameEventType.GameStarted: if (Chatty) StartCoroutine(ChattyShots()); break;
                case GameEventType.PileBurned when TestArgs.Has("-palace-store"): burns++; for (int i = 0; i < 14; i++) EffectShot("burn" + burns + "_" + i, 0.2f + i * 0.28f); break;
                case GameEventType.PileBurned: if (e.Player == 0) { EffectShot("play_coins", 0.7f); for (int i = 0; i < 12; i++) EffectShot("mv_burn_" + i, 0.2f + i * 0.25f); } EffectShot("fx_burn", 0.55f); EffectShot("fx_burn_later", 1.1f); break;
                case GameEventType.PlayerFinished:
                    if (e.Position == 1) for (int i = 0; i < 4; i++) EffectShot("fx_win_" + i, 0.6f + i * 0.8f);
                    break;
                case GameEventType.PlayersSkipped: EffectShot("fx_skip", 0.3f); break;
                case GameEventType.SevenDeclared: EffectShot("fx_seven", 0.3f); break;
                case GameEventType.DirectionReversed: EffectShot("fx_reverse", 0.2f); break;
                case GameEventType.AceChoiceNeeded:
                    if (e.Player == 0 && controller.Game.State.PendingAceValues.Count >= 6 && effectShots.Add("fx_ace_picker")) StartCoroutine(AcePickerShot());
                    break;
            }
        }

        // With -palace-chatty: a picture every 4 seconds, to see the speech bubbles.
        private IEnumerator ChattyShots()
        {
            yield return new WaitForSecondsRealtime(9f);
            for (int i = 0; i < 24; i++)
            {
                yield return new WaitForSecondsRealtime(4f);
                Shot("chat_" + i.ToString("00"));
            }
        }

        private void EffectShot(string name, float delay)
        {
            if (effectShots.Add(name)) StartCoroutine(DelayedShot(name, delay));
        }

        private IEnumerator DelayedShot(string name, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            Shot(name);
        }

        private IEnumerator AcePickerShot()
        {
            controller.HoldAutoPlay = true;
            while (controller.IsBusy) yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
            Shot("fx_ace_picker");
            yield return new WaitForSecondsRealtime(0.2f);
            controller.HoldAutoPlay = false;
        }

        // drag-and-drop test

        private bool dragTested;

        // Simulates a finger dragging a playable hand card onto the pile, like a real player.
        private IEnumerator DragTest(CardView view)
        {
            dragTested = true;
            controller.HoldAutoPlay = true;
            int turnBefore = controller.Game.State.TurnNumber;
            int me = controller.LocalPlayerIndex;
            int handBefore = controller.Game.State.Players[me].Hand.Count, pileBefore = controller.Game.State.Discard.Count, burnedBefore = controller.Game.State.BurnedCount;

            var canvas = controller.Table.GetComponentInParent<Canvas>();
            Camera cam = canvas.worldCamera;
            var raycaster = canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>();
            Vector2 from = RectTransformUtility.WorldToScreenPoint(cam, view.transform.position);
            Vector2 to = RectTransformUtility.WorldToScreenPoint(cam, controller.Table.transform.TransformPoint(controller.Table.DiscardPoint));

            var hit = new UnityEngine.EventSystems.RaycastResult { module = raycaster, gameObject = view.gameObject };
            var ped = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = from, pressPosition = from, pointerPressRaycast = hit, pointerCurrentRaycast = hit, dragging = true
            };

            UnityEngine.EventSystems.ExecuteEvents.Execute(view.gameObject, ped, UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);
            for (int i = 1; i <= 12; i++)
            {
                ped.position = Vector2.Lerp(from, to, i / 12f);
                UnityEngine.EventSystems.ExecuteEvents.Execute(view.gameObject, ped, UnityEngine.EventSystems.ExecuteEvents.dragHandler);
                if (i == 11 && !string.IsNullOrEmpty(shotsDir)) Shot("drag_over_pile");
                yield return null;
                yield return null;
            }
            UnityEngine.EventSystems.ExecuteEvents.Execute(view.gameObject, ped, UnityEngine.EventSystems.ExecuteEvents.endDragHandler);

            yield return new WaitForSecondsRealtime(0.2f);
            while (controller.IsBusy || controller.IsWaitingForHost) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);
            while (controller.IsBusy) yield return null;
            // A 10 or a 2 lets you play again, so the turn number alone may not move: look at your hand and the pile too.
            GameState after = controller.Game.State;
            bool played = after.TurnNumber != turnBefore || after.Players[me].Hand.Count != handBefore || after.Discard.Count != pileBefore || after.BurnedCount != burnedBefore;
            Debug.Log("[AutoPlay] drag-and-drop test: " + (played ? "card was played by dragging it onto the pile" : "FAILED - nothing was played"));
            if (!played) errors++;
            controller.HoldAutoPlay = false;
        }

        private bool pileShotTaken;

        // The card log open late in a game.
        private IEnumerator CardLogShot()
        {
            yield return new WaitForSecondsRealtime(0.4f);
            controller.TestToggleCardLog();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("card_log");
            yield return new WaitForSecondsRealtime(0.2f);
            controller.TestToggleCardLog();
        }

        private bool helpShotTaken;

        // The quick guide over the table, then the Hint button pressed.
        private IEnumerator HelpShots()
        {
            controller.HoldAutoPlay = true;
            controller.TestHelp(true);
            yield return new WaitForSecondsRealtime(0.6f);
            Shot("help_panel");
            yield return new WaitForSecondsRealtime(0.2f);
            controller.TestHelp(false);
            controller.TestRules(true);
            yield return new WaitForSecondsRealtime(1f);
            Shot("rules_panel");
            yield return new WaitForSecondsRealtime(0.2f);
            controller.TestRules(false);
            yield return new WaitForSecondsRealtime(0.6f);
            Shot("hint_before");
            yield return new WaitForSecondsRealtime(0.2f);
            Debug.Log("[AutoPlay] hint pressed: " + controller.TestHint());
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("hint_after");
            yield return new WaitForSecondsRealtime(0.2f);
            controller.HoldAutoPlay = false;
        }

        private IEnumerator PileViewerShot()
        {
            controller.TestOpenPileViewer();
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("pile_viewer");
            yield return new WaitForSecondsRealtime(0.2f);
            controller.TestClosePileViewer();
        }

        private void OnGameFinished(PalaceGame game)
        {
            gamesPlayed++;
            if (ContinueTest) Debug.Log("[ContinueTest] finished, saved game left behind: " + SavedMatch.Exists);
            var order = string.Join(", ", game.State.FinishOrder.Select(p => game.State.Players[p].Name));
            string role = Net.NetSession.Active ? (Net.NetSession.Instance.IsHost ? " [host]" : " [client]") : "";
            Debug.Log($"[AutoPlay]{role} game {gamesPlayed}/{gamesWanted} finished after {game.State.TurnNumber} turns. Order: {order}");
            StartCoroutine(Next());
        }

        private IEnumerator Next()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            if (gamesPlayed == 1 && !string.IsNullOrEmpty(shotsDir)) { Shot("results"); yield return new WaitForSecondsRealtime(3.4f); Shot("results_done"); }
            yield return new WaitForSecondsRealtime(0.4f);

            if (GameLaunch.Wave)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                if (!string.IsNullOrEmpty(shotsDir)) { Shot("wave_results_" + gamesPlayed); yield return new WaitForSecondsRealtime(0.4f); }
                Debug.Log("[Waves] now " + WaveRun.Now + ", wave " + WaveRun.Wave + ", coins " + Cosmetics.Coins);
                if (WaveRun.Now != WaveRun.State.Playing) { Quit(); yield break; }
                skipPressed = false;
                controller.NextWave();
                yield break;
            }

            bool networkClient = Net.NetSession.Active && !Net.NetSession.Instance.IsHost;
            if (gamesPlayed >= gamesWanted && AgainRound == 0 && Net.NetSession.Instance != null
                && TestArgs.Has("-palace-netagain"))
            {
                // Back to the main menu like players do (the client first, then the host), then a second game.
                AgainRound = 1;
                bool host = Net.NetSession.Instance.IsHost;
                bool hostFirst = TestArgs.Has("-palace-hostfirst"); // the host leaves first instead
                yield return new WaitForSecondsRealtime(host == hostFirst ? 1f : 3f);
                Debug.Log("[AutoPlay] netagain: back to the main menu (" + (host ? "host" : "client") + ")");
                controller.TestLeaveToMenu();
                yield break;
            }
            if (gamesPlayed >= gamesWanted)
            {
                if (Net.NetSession.Active && Net.NetSession.Instance.IsHost) yield return new WaitForSecondsRealtime(2f); // let clients log their result
                Quit();
            }
            else if (!networkClient) controller.StartNewGame(); // in multiplayer only the host deals
        }

        private void Shot(string name)
        {
            string path = Path.Combine(shotsDir, name + ".png");
            TestShots.Capture(path);
            Debug.Log("[AutoPlay] screenshot " + path);
        }

        private bool quitting;
        private FrameStats stats;

        private void Quit()
        {
            if (quitting) return;
            quitting = true;
            if (stats != null) stats.Finish();
            Debug.Log($"[AutoPlay] DONE games={gamesPlayed} errors={errors}");
            int linger = IntArg(TestArgs.All, "-palace-linger", 0); // network tests: stay open a while, like a host on the results screen
            if (linger > 0) StartCoroutine(QuitAfter(linger));
            else Application.Quit(errors == 0 ? 0 : 1);
        }

        private System.Collections.IEnumerator QuitAfter(int seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Application.Quit(errors == 0 ? 0 : 1);
        }

        private static int IntArg(string[] args, string name, int fallback)
        {
            string s = StringArg(args, name);
            return int.TryParse(s, out int v) ? v : fallback;
        }

        private static string StringArg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
