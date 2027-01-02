using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Palace.Core;
using Palace.Net;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Palace
{
    // Runs a game on this device: one human (seat 0) against bots. - The rules engine.
    public class GameController : MonoBehaviour
    {
        [SerializeField] private TableView table;
        [SerializeField] private TableTheme tableTheme;
        [SerializeField] private CardTheme cardTheme;
        [SerializeField] private RectTransform hudRoot;   // full-screen, inside the safe area

        public PalaceGame Game { get; private set; }
        public bool IsBusy => busy;
        public event Action<PalaceGame> GameFinished;

        // Hooks used only by the automated test harness.
        public event Action<GameEvent> EventStarted;
        // A face-down card that couldn't be played is on show (the test harness takes a screenshot).
        public event Action<GameEvent> MissedFlipShown;
        public bool HoldAutoPlay { get; set; }
        public TableView Table => table;
        public bool TipShowing => coach != null && coach.Showing;     // tests only
        public void TestDismissTip() => coach?.Dismiss();
        public void TestSkipTips() => coach?.SkipAll();

        // Tests only: a full table of this many, with every button in the corners showing.
        public void TestSeats(int n)
        {
            var names = new List<string>();
            for (int i = 0; i < n; i++) names.Add(i == 0 ? "You" : "Montgomery");
            var seats = table.BuildSeats(names);
            for (int i = 0; i < n; i++)
            {
                seats[i].SetPicture(AvatarArt.Get(i));
                seats[i].ApplyFrame(CosmeticLibrary.Instance.Items(CosmeticCategory.Frame).OfType<FrameSkin>().ElementAt(20 + i));
                seats[i].ApplyLevel(100);
                seats[i].SetHandCount(12);
                for (int k = 0; k < 3; k++) seats[i].SetFaceUpSlot(k, new Card(900 + i * 3 + k, Rank.Ten, Suit.Hearts));
            }
            statusText.text = "Play a card, or pick up the pile";
            foreach (var b in new[] { speedButton, skipButton, reactButton, playButton }) b.gameObject.SetActive(true);
            speedLabel.text = "x4";
            statusText.rectTransform.anchoredPosition = new Vector2(733f, -346f);
            Debug.Log("[Gaps] " + n + " seat size " + seats[1].transform.localScale.x.ToString("0.00"));
        }

        // Tests only: how many things in different seats or buttons are closer than this.
        public int TestGaps(int n, float least)
        {
            var groups = new List<(string name, List<(string part, Rect at)> parts)>();
            void Add(string name, Transform under)
            {
                var parts = new List<(string, Rect)>();
                foreach (var g in under.GetComponentsInChildren<Graphic>())
                {
                    if (!g.enabled || g.color.a < 0.2f || g.canvasRenderer.cull || g.name.Contains("Glow")) continue;
                    var image = g as Image;
                    if (image != null && (image.sprite == FxSprites.Dot || (image.sprite == null && g.color.a < 0.3f))) continue;
                    var corners = new Vector3[4];
                    g.rectTransform.GetWorldCorners(corners);
                    if (g is TextMeshProUGUI t)
                    {
                        if (string.IsNullOrEmpty(t.text)) continue;
                        Bounds b = t.textBounds;
                        corners = new[] { t.transform.TransformPoint(b.min), t.transform.TransformPoint(b.max) };
                    }
                    var ps = corners.Select(c => (Vector2)hudRoot.InverseTransformPoint(c)).ToList();
                    parts.Add((g.name, Rect.MinMaxRect(ps.Min(p => p.x), ps.Min(p => p.y), ps.Max(p => p.x), ps.Max(p => p.y))));
                }
                if (parts.Count > 0) groups.Add((name, parts));
            }
            foreach (var b in hudRoot.GetComponentsInChildren<Button>()) Add(b.name, b.transform);
            foreach (var b in new Component[] { playButton, statusText, viewPileButton }) Add(b.name, b.transform);
            foreach (var seat in table.GetComponentsInChildren<SeatView>()) Add(seat.name, seat.transform);

            int close = 0;
            for (int i = 0; i < groups.Count; i++)
                for (int j = i + 1; j < groups.Count; j++)
                {
                    float worst = float.MaxValue;
                    string what = "";
                    foreach (var (pa, a) in groups[i].parts)
                        foreach (var (pb, b) in groups[j].parts)
                        {
                            float gap = Mathf.Max(Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
                            if (gap < worst) { worst = gap; what = pa + " / " + pb; }
                        }
                    if (worst >= least) continue;
                    close++;
                    Debug.Log("[Gaps] " + n + ": " + groups[i].name + " - " + groups[j].name + " " + worst.ToString("0") + " (" + what + ")");
                }
            return close;
        }

        // A hand card the local player could drag onto the pile right now, or null.
        public CardView FindPlayableHandCard()
        {
            if (!LocalCanAct || Game.State.Players[localPlayer].ActiveSource != PlaySource.Hand) return null;
            foreach (var c in Game.State.Players[localPlayer].Hand)
                if (Game.CheckRank(c.Rank).Legal) return hand.Find(c.Id);
            return null;
        }

        private System.Random botRng;
        private HandView hand;
        private int localPlayer;          // -1 when only watching bots
        private bool busy;
        private bool paused;
        private float botTimer;
        private float botWait = -1f;      // this bot's thinking time (varies a little each turn)
        private float pauseUntil;         // bots wait until this time (e.g. after a pick-up)
        private string noticeMessage;
        private float noticeUntil;

        private readonly HashSet<int> selected = new HashSet<int>();
        private PlaySource selectedSource;

        // What the table currently SHOWS (lags behind the real state while animations play).
        private readonly List<Card> shownPile = new List<Card>();
        private int shownDeck;

        // HUD
        private RectTransform tableHud;
        private Button playButton;
        private Button pickUpButton, endRunButton;
        private Button pickUpChoiceButton;   // Pick up any time: the corner button, tap twice
        private Button takeSkipButton;       // 8s passed on: don't pass it, take the skip
        private float pickUpConfirmUntil;    // after the first tap, a second tap before this picks up
        private bool aceBurning;             // an Ace was just used as a burn: the next burn plays the big Ace version
        private CardLog cardLog;             // the "Log" button and its list of every card played
        private TextMeshProUGUI statusText;
        private string toastMessage;
        private float toastUntil;
        private GameObject sevenPanel;
        private GameObject acePanel;
        private GameObject aceRunPanel;  // an Ace picked up during a run: play it for the run, or keep it
        private GameObject threeRunPanel; // the same for a 3
        private RectTransform aceButtons;
        private TextMeshProUGUI aceTitle;
        private DirectionRing ring;
        private TableFx fx;
        private GameObject pausePanel;
        private RectTransform resultsLayer;

        public void Configure(TableView tableView, TableTheme tTheme, CardTheme cTheme, RectTransform hud)
        {
            table = tableView;
            tableTheme = tTheme;
            cardTheme = cTheme;
            hudRoot = hud;
        }

        // Start-up

        private void Start()
        {
            UIKit.Init(tableTheme);
            GameSettings.ApplyFrameRate();
            AutoPlayHarness.AttachIfRequested(this);

            hand = new HandView(table);
            hand.CardTapped += OnHandCardTapped;
            hand.Label = c => Game != null && (GameSettings.BeginnerHelp || isTutorial) ? HelpSheet.PowerWord(c.Rank, Game.Rules) : null;
            hand.CanDrag = c => BeginDrag(c, PlaySource.Hand);
            hand.CardDragged += (v, e) => { OnDragging(e); DragFollowers(v); }; // other selected cards travel with it
            hand.CardDropped += (v, e) => OnDropped(v, e, PlaySource.Hand, -1);

            // Equipped cosmetics: table, deck, card back, effects (banner + name style are applied per seat).
            Cosmetics.ApplyThemes(tableTheme, cardTheme);
            table.ApplySkin();
            fx = TableFx.Attach(table);
            fx.Style = Cosmetics.EffectStyle;
            ring = DirectionRing.Create((RectTransform)table.transform, table.TableCenter, table.FeltSiblingIndex + 1);
            ring.SetStyle(fx.Style);
            BuildHud();
            turnPrompt = TurnPrompt.Create(transform);
            turnPrompt.Glow = on => table.TickPileGlow(on);
            turnPrompt.IsWaiting = () => WaitingForMe;
            turnPrompt.CanNudge = () => selected.Count == 0 && !paused && !viewingPile && helpPanel == null && (coach == null || !coach.Holding);
            turnPrompt.Nudge = NudgeMe;
            Progress.Celebrate += OnCelebrate;

            bool resume = GameLaunch.Resume;
            GameLaunch.Resume = false;
            if (NetSession.Active && NetSession.Instance.InGame) StartNetworked();
            else
            {
                if (!resume || !ResumeMatch()) StartNewGame();
                WatchForInvites();
            }
        }

        // Testing only (-palace-ingameinvite <dir>, with -palace-autoplay): a made-up invite during a game, then Join.
        private IEnumerator TestInvite(string dir)
        {
            FriendWatch.TestHold = true;
            var mia = new Friends.Friend { id = "00000000000000a1", name = "Mia", avatar = 3, level = 12 };
            FriendWatch.SetRooms(new List<Net.FriendRoom>
            {
                new Net.FriendRoom { Id = "open", HostKey = "AAAAAA", Name = "Tom", Players = 1, Max = 10, Friend = mia }, // not an invite: shouldn't show
                new Net.FriendRoom { Id = "test", HostKey = "BBBBBB", Name = "Mia", Avatar = 3, Players = 2, Max = 10, InvitedMe = true, Friend = mia }
            });
            yield return new WaitForSecondsRealtime(7f);
            var banner = GameObject.Find("FriendBanner");
            if (banner != null) TestShots.Capture(System.IO.Path.Combine(dir, "ingame_invite.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            Debug.Log("[InviteTest] banner showing: " + (banner != null));
            if (banner != null) banner.GetComponentsInChildren<Button>()[0].onClick.Invoke();
            Debug.Log("[InviteTest] will join: " + (FriendWatch.JoinNext != null ? FriendWatch.JoinNext.Name : "nobody"));
        }

        // Friends' invites show here too, but not in games where leaving would cost you.
        private void WatchForInvites()
        {
            string[] args = TestArgs.All;
            if (Array.IndexOf(args, "-palace-autoplay") >= 0 && Array.IndexOf(args, "-palace-ingameinvite") < 0) return;
            var watch = gameObject.AddComponent<FriendWatch>();
            watch.InGame = true;
            watch.CanShow = () => !IsNetworked && !isWave && !isTutorial && !GameLaunch.Duel && !paused;
            watch.OnJoin = r => { FriendWatch.JoinNext = r; GoToMainMenu(); };
            watch.OnLink = GoToMainMenu;
            watch.Begin((RectTransform)hudRoot);
            int test = Array.IndexOf(args, "-palace-ingameinvite");
            if (test >= 0) StartCoroutine(TestInvite(args[test + 1]));
        }

        // Multiplayer - Host: runs the rules engine, plays the bots.

        private NetSession net;   // null in single player
        private bool IsNetworked => net != null;
        // Testing: the seat played at this device (-1 when only watching).
        public int LocalPlayerIndex => localPlayer;
        private bool IsNetHost => net != null && net.IsHost;
        private bool IsNetClient => net != null && !net.IsHost;
        public bool IsWaitingForHost => awaitingHost;

        private readonly Dictionary<int, ulong> remoteClients = new Dictionary<int, ulong>(); // host: player -> device
        private readonly HashSet<int> takenOver = new HashSet<int>();                         // host: players who left
        private readonly HashSet<ulong> clientsInGame = new HashSet<ulong>();
        private readonly Queue<(ulong client, NetCommand command)> remoteCommands = new Queue<(ulong, NetCommand)>();
        private bool awaitingHost;   // client: a move was sent and the host hasn't answered yet
        private bool clientStarted;

        private void StartNetworked()
        {
            net = NetSession.Instance;
            net.Disconnected += OnNetDisconnected;
            net.ErrorReceived += OnNetError;
            // A phone that locks itself drops out of the game, so keep the screen on while playing with others.
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (net.IsHost)
            {
                net.ClientRejoined += OnClientRejoined;
                net.ReconnectStarted += OnReconnectStarted; // the host's own connection dropping (the game is reopened)
                net.Reconnected += OnReconnected;
                net.CommandReceived += OnRemoteCommand;
                net.ClientInGame += OnClientInGame;
                net.ClientLeft += OnClientLeft;
                net.RematchRequested += OnRematchRequested;
                net.ReactionReceived += OnNetReaction;
                net.SpeedRequested += OnSpeedRequested;
                StartCoroutine(HostWaitThenStart());
            }
            else
            {
                botRng = new System.Random(Environment.TickCount);
                net.ReconnectStarted += OnReconnectStarted;
                net.Reconnected += OnReconnected;
                net.RematchRequested += OnRematchRequested;
                net.ReactionReceived += OnNetReaction;
                net.SpeedChanged += OnSpeedChanged;
                net.ReportInGame();
            }
        }

        private void OnRemoteCommand(ulong client, NetCommand command)
        {
            if (remoteCommands.Count < 32) remoteCommands.Enqueue((client, command)); // a flood of moves from a modified client is dropped
        }
        private void OnClientInGame(ulong client) => clientsInGame.Add(client);

        // Host: wait (up to 10 s) until every player's device has loaded the table.
        private IEnumerator HostWaitThenStart()
        {
            busy = true;
            float until = Time.unscaledTime + 10f;
            while (Time.unscaledTime < until)
            {
                bool everyone = net.Seats.All(s => s.IsBot || s.ClientId == net.LocalClientId || clientsInGame.Contains(s.ClientId));
                if (everyone) break;
                yield return null;
            }
            busy = false;
            StartNewGame();
        }

        private void HandleRemoteCommand((ulong client, NetCommand command) item)
        {
            int player = net.PlayerIndexOf(item.client);
            if (player < 0 || takenOver.Contains(player) || Game == null) return;
            if (Game.State.ActingPlayer != player && Game.State.Phase != GamePhase.Swapping) // everyone swaps at once
            {
                net.SendError(item.client, "It isn't your turn");
                return;
            }
            CommandResult result = item.command.ApplyTo(Game, player);
            if (!result.Ok) net.SendError(item.client, result.Error);
            else Execute(result);
        }

        // Host: send every other device its own view of what just happened.
        private void Broadcast(IReadOnlyList<GameEvent> events)
        {
            foreach (var kv in remoteClients)
                if (!takenOver.Contains(kv.Key)) net.SendUpdate(kv.Value, Game.State, events, kv.Key);
        }

        // Client: an update from the host. A new game rebuilds the table and deals.
        private void ApplyHostUpdate(List<GameEvent> events, GameState state)
        {
            awaitingHost = false;
            localPlayer = net.LocalPlayerIndex;
            Game = new PalaceGame(state, net.HostRules ?? new HouseRules(), 0); // the host's game mode

            if (!clientStarted || events.Any(e => e.Type == GameEventType.GameStarted))
            {
                clientStarted = true;
                net.MatchOver = false; // a new game: dropped connections mean "reconnect" again
                ResetTable();
                BuildTable();
                shownPile.Clear();
                shownDeck = state.TotalCards;
                StartCoroutine(PaintPictures());
                StartCoroutine(DealThenPlay(events));
            }
            else
            {
                selected.Clear();
                HidePrompts();
                busy = true;
                StartCoroutine(PlayEvents(events));
            }

            // Back in after the game ended (it finished while this phone was away): go straight to the results.
            if (state.Phase == GamePhase.GameOver && resultsLayer == null && !events.Any(e => e.Type == GameEventType.GameOver))
                StartCoroutine(ShowMissedResults());
        }

        private void OnClientLeft(ulong client)
        {
            foreach (var kv in remoteClients)
            {
                if (kv.Value != client) continue;
                takenOver.Add(kv.Key);
                if (Game != null) Toast(Loc.F("{0} lost connection. A computer player is playing for them.", Game.State.Players[kv.Key].Name));
            }
        }

        // Host: a player who dropped out is back. They get their seat, and the table as it is now.
        private void OnClientRejoined(int player, ulong client)
        {
            remoteClients[player] = client;
            takenOver.Remove(player);
            clientsInGame.Add(client);
            if (Game == null) return;
            net.SendUpdate(client, Game.State, new List<GameEvent>(), player);
            Toast(Loc.F("{0} is back", Game.State.Players[player].Name));
        }

        // client: dropped connection

        private GameObject reconnectPanel;

        private void OnReconnectStarted()
        {
            if (reconnectPanel != null) return;
            var layer = UIKit.Layer(hudRoot, "Reconnecting", UIKit.Scrim);
            Transform panel = UIKit.PopupPanel(layer, new Vector2(720f, 260f));
            UIKit.Label(panel, "Connection lost", 40f, new Vector2(660f, 60f), new Vector2(0f, 60f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(panel, net.IsHost ? "Reconnecting... Everyone can get back in once you're connected again."
                : "Reconnecting... A computer player is playing for you until you're back.", 26f,
                new Vector2(640f, 90f), new Vector2(0f, -30f), TextAlignmentOptions.Center, UIKit.Text).textWrappingMode = TextWrappingModes.Normal;
            reconnectPanel = layer.gameObject;
        }

        private void OnReconnected()
        {
            if (reconnectPanel != null) Destroy(reconnectPanel);
            reconnectPanel = null;
            awaitingHost = false;
            Toast(net.IsHost ? "Back online: other players can rejoin" : "You're back in the game");
        }

        private void OnNetDisconnected(string reason)
        {
            GameLaunch.MenuMessage = reason;
            SceneManager.LoadScene(GameLaunch.MainMenuScene);
        }

        private void OnNetError(string error)
        {
            awaitingHost = false;
            Toast(error);
            if (Game != null) RefreshAll();
        }

        // Time played, not counting pauses. Saved every half minute and on leaving.
        private float unsavedPlaySeconds;

        private void CountPlayTime()
        {
            if (Game == null || AutoPlayHarness.Active || Game.State.Phase == GamePhase.GameOver) return;
            if (!IsNetworked && paused) return;
            unsavedPlaySeconds += Time.unscaledDeltaTime;
            if (unsavedPlaySeconds >= 30f) SavePlayTime();
        }

        private void SavePlayTime()
        {
            int whole = (int)unsavedPlaySeconds;
            unsavedPlaySeconds -= whole;
            Progress.AddPlayTime(whole);
        }

        private void OnApplicationPause(bool pausing)
        {
            if (!pausing) return;
            SavePlayTime();
            if (CanSaveMatch) PlayerPrefs.Save(); // the phone may close the game while it's in the background
        }

        private void OnDestroy()
        {
            SavePlayTime();
            Progress.Celebrate -= OnCelebrate;
            Tween.SpeedMultiplier = 1f; // never carry fast-forward into the menu
            LoadingCover.Painting = false;
            if (net == null) return;
            net.Disconnected -= OnNetDisconnected;
            net.ErrorReceived -= OnNetError;
            net.CommandReceived -= OnRemoteCommand;
            net.ClientInGame -= OnClientInGame;
            net.ClientLeft -= OnClientLeft;
            net.RematchRequested -= OnRematchRequested;
            net.SpeedRequested -= OnSpeedRequested;
            net.SpeedChanged -= OnSpeedChanged;
            net.ReactionReceived -= OnNetReaction;
            net.ClientRejoined -= OnClientRejoined;
            net.ReconnectStarted -= OnReconnectStarted;
            net.Reconnected -= OnReconnected;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        // Where a player sits on THIS screen: you are always seat 0 at the bottom.
        private int SeatOf(int player)
        {
            int n = Game.State.Players.Count;
            return localPlayer < 0 ? player : (player - localPlayer + n) % n;
        }

        private int PlayerAtSeat(int seat)
        {
            int n = Game.State.Players.Count;
            return localPlayer < 0 ? seat : (seat + localPlayer) % n;
        }

        private SeatView SeatFor(int player) => table.Seats[SeatOf(player)];

        // what each player wears

        private sealed class PlayerLook
        {
            public BannerSkin Banner;
            public NameStyle NameStyle;
            public FontSkin Font;
            public FxStyle Effect = FxStyle.Classic;
            public CelebrationStyle Celebration = CelebrationStyle.Confetti;
            public FrameSkin Frame;
            public BackSkin Back;     // shown on their face-down table cards (null = the default back)
            public int Level;         // the badge on their picture (0 = none)
        }

        private readonly List<PlayerLook> looks = new List<PlayerLook>();

        private FxStyle FxOf(int player) => player >= 0 && player < looks.Count ? looks[player].Effect : Cosmetics.EffectStyle;
        private CelebrationStyle CelebrationOf(int player) =>
            player >= 0 && player < looks.Count ? looks[player].Celebration : CelebrationStyle.Confetti;

        // You and online friends wear your own choices; computer players wear a random but steady mix.
        private PlayerLook LookFor(int player)
        {
            var lib = CosmeticLibrary.Instance;
            if (player == localPlayer || lib == null)
            {
                return player == localPlayer ? new PlayerLook
                {
                    Banner = Cosmetics.Banner, NameStyle = Cosmetics.NameStyle, Font = Cosmetics.Font, Effect = Cosmetics.EffectStyle,
                    Celebration = Cosmetics.Celebration != null ? Cosmetics.Celebration.style : CelebrationStyle.Confetti
                    , Frame = Cosmetics.Frame, Back = Cosmetics.Back, Level = Progress.Level
                } : new PlayerLook();
            }

            if (IsNetworked && player < net.Seats.Count && !net.Seats[player].IsBot)
            {
                LobbySeat seat = net.Seats[player];
                var fx = lib.Find(CosmeticCategory.Effects, seat.Effect) as EffectSkin;
                var win = lib.Find(CosmeticCategory.Celebration, seat.Celebration) as CelebrationSkin;
                return new PlayerLook
                {
                    Banner = lib.Find(CosmeticCategory.Banner, seat.Banner) as BannerSkin,
                    NameStyle = lib.Find(CosmeticCategory.NameStyle, seat.NameStyle) as NameStyle,
                    Font = lib.Find(CosmeticCategory.Font, seat.Font) as FontSkin,
                    Effect = fx != null ? fx.style : FxStyle.Classic,
                    Celebration = win != null ? win.style : CelebrationStyle.Confetti
                    , Frame = lib.Find(CosmeticCategory.Frame, seat.Frame) as FrameSkin
                    , Back = lib.Find(CosmeticCategory.CardBack, seat.Back) as BackSkin
                    , Level = seat.Level
                };
            }

            if (!Game.State.Players[player].IsBot) return new PlayerLook();

            // A character always wears their own things.
            if (Characters.Find(Game.State.Players[player].Name) is Character who)
                return new PlayerLook
                {
                    Banner = lib.Find(CosmeticCategory.Banner, who.Banner) as BannerSkin,
                    NameStyle = lib.Find(CosmeticCategory.NameStyle, who.NameStyle) as NameStyle,
                    Effect = who.Burn, Celebration = who.Win, Level = who.Level,
                    Frame = lib.Find(CosmeticCategory.Frame, who.Frame) as FrameSkin,
                    Back = lib.Find(CosmeticCategory.CardBack, who.Back) as BackSkin
                };

            // A computer player: the same look every game (seeded by its name), about half of it premium.
            int seed = 17;
            foreach (char ch in Game.State.Players[player].Name) seed = seed * 31 + ch;
            var rng = new System.Random(seed);
            T Pick<T>(List<T> items) where T : CosmeticItem
            {
                var choices = items.Where(i => !i.storeOnly && !SeasonalEvents.IsEventItem(i.id)).ToList();
                if (choices.Count == 0) return null;
                return rng.NextDouble() < 0.5 ? choices[0] : choices[rng.Next(choices.Count)];
            }
            var botFx = Pick(lib.effects);
            var botWin = Pick(lib.celebrations);
            return new PlayerLook
            {
                Banner = Pick(lib.banners), NameStyle = Pick(lib.nameStyles), Font = Pick(lib.fonts),
                Effect = botFx != null ? botFx.style : FxStyle.Classic,
                Celebration = botWin != null ? botWin.style : CelebrationStyle.Confetti
                , Frame = BotFrame(rng), Back = Pick(lib.backs)
                , Level = 2 + rng.Next(4) + rng.Next(4) * rng.Next(9) // a believable level, the same every game
            };
        }

        // A computer player's frame: often none, usually a plain one, now and then an animated one.
        private static FrameSkin BotFrame(System.Random rng)
        {
            var frames = AvatarFrames.Items;
            double roll = rng.NextDouble();
            if (roll < 0.45) return (FrameSkin)frames[0];
            var plain = frames.Where(f => f.price > 0 && !f.premium && !f.storeOnly && !SeasonalEvents.IsEventItem(f.id)).ToList();
            var fancy = frames.Where(f => f.premium && !f.storeOnly && !SeasonalEvents.IsEventItem(f.id)).ToList();
            return (FrameSkin)(roll > 0.9 && fancy.Count > 0 ? fancy[rng.Next(fancy.Count)] : plain[rng.Next(plain.Count)]);
        }

        // Computer players each have their own profile picture: cat, ghost, flame, moon, sun, clover...
        private static readonly int[] BotPictures = { 10, 11, 6, 8, 9, 12, 7, 13, 2, 17, 18, 19, 21, 27, 16, 20 };

        // The computer characters have faces of their own; everyone else has one of the profile pictures.
        private Sprite PortraitOf(int player) => AvatarArt.Get(PictureOf(player));

        // The faces at the table pull a face now and then.
        private void React(int player, Mood mood, float seconds)
        {
            if (player >= 0 && player < Game.State.Players.Count && SeatOf(player) < table.Seats.Count) SeatFor(player).React(mood, seconds);
        }

        private void EveryoneElse(int player, Mood mood, float seconds)
        {
            for (int i = 0; i < Game.State.Players.Count; i++) if (i != player && !Game.State.Players[i].IsFinished) React(i, mood, seconds);
        }

        // Pleased to be out, tense on their last card or with a fistful, and sooty if they're the Shedhead.
        private Mood RestingMood(PlayerState p)
        {
            if (p.IsFinished) return p.FinishPosition == Game.State.Players.Count ? Mood.Lose : Mood.Happy;
            return p.TotalCards == 1 || p.Hand.Count >= 12 ? Mood.Worry : Mood.Idle;
        }

        private void FacesReact(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.PileBurned:
                    React(e.Player, Mood.Happy, 3f);
                    EveryoneElse(e.Player, Mood.Wow, 1.8f);
                    break;
                case GameEventType.FaceDownRevealed: React(e.Player, Mood.Worry, 1.4f); break;
                case GameEventType.PileCollected:
                    React(e.Player, Mood.Cross, 3.5f);
                    if (e.Cards.Count >= 4) EveryoneElse(e.Player, Mood.Happy, 2.2f);
                    break;
                case GameEventType.PlayersSkipped:
                    foreach (int p in e.Players) React(p, Mood.Cross, 2.6f);
                    break;
                case GameEventType.SkipPassedOn: case GameEventType.AceChosen: React(e.Player, Mood.Happy, 1.8f); break;
                case GameEventType.DirectionReversed: EveryoneElse(-1, Mood.Wow, 1.3f); break;
                case GameEventType.PlayerFinished: EveryoneElse(e.Player, Mood.Worry, 2.4f); break;
            }
        }
        private Character CharacterAt(int player) => IsComputer(player) ? Characters.Find(Game.State.Players[player].Name) : null;
        private bool IsComputer(int player) => IsNetworked && player < net.Seats.Count ? net.Seats[player].IsBot : Game.State.Players[player].IsBot;

        // A player's profile picture (AvatarArt index), or -1 for their initial.
        private int PictureOf(int player)
        {
            if (player == localPlayer) return GameSettings.AvatarIfUnlocked;
            if (IsNetworked && player < net.Seats.Count)
            {
                LobbySeat seat = net.Seats[player];
                if (!seat.IsBot) return seat.Avatar;
            }
            if (!Game.State.Players[player].IsBot) return -1;
            int botNumber = Game.State.Players.Take(player).Count(p => p.IsBot);
            return BotPictures[botNumber % BotPictures.Length];
        }
        private Vector2 SeatPointFor(int player) => table.SeatPoint(SeatOf(player));

        // Starting a game

        private void ResetTable()
        {
            StopAllCoroutines();
            ClearBanners();
            SetSpeed(0);
            busy = false;
            paused = false;
            botTimer = 0f;
            botWait = -1f;
            pauseUntil = 0f;
            selected.Clear();
            passedFrom = comboPlayer = -1;
            combo = 0;
            flyingSpare.Clear();
            landedNow.Clear();
            landed = false;
            if (resultsLayer != null) Destroy(resultsLayer.gameObject);
            if (pausePanel != null) pausePanel.SetActive(false);
            ClosePileViewer();
            CloseHelp();
            coach?.Dismiss();
            coach = null;
            swapSlot = -1;
            rematchNames.Clear();
            rematchAsked = false;
            rematchLabel = null;
            foreach (var b in bubbles.Values) if (b != null) Destroy(b);
            bubbles.Clear();
            if (reactPanel != null) ToggleReactPanel();
            foreach (Transform flying in table.FxRoot) Destroy(flying.gameObject); // cards left mid-flight by a restart
        }

        public void StartNewGame()
        {
            if (IsNetClient) return; // only the host deals
            ResetTable();
            if (net != null) net.MatchOver = false;

            var names = new List<string>();
            var isBot = new List<bool>();
            remoteClients.Clear();
            takenOver.Clear();
            skipFailed = skipAsked = finishSeen = false;

            if (IsNetHost)
            {
                for (int i = 0; i < net.Seats.Count; i++)
                {
                    LobbySeat seat = net.Seats[i];
                    names.Add(seat.Name);
                    isBot.Add(seat.IsBot && !seat.Dropped); // someone still trying to get back in keeps their seat
                    if (seat.Dropped) takenOver.Add(i);     // ...with a computer playing for them meanwhile
                    else if (!seat.IsBot && seat.ClientId != net.LocalClientId) remoteClients[i] = seat.ClientId;
                }
                localPlayer = 0;
            }
            else
            {
                int bots = Mathf.Clamp(GameLaunch.BotCount, 1, 9);
                // Different computer names every game (never the same as yours); what they wear goes with the name.
                var nameRng = new System.Random(GameLaunch.Seed != 0 ? GameLaunch.Seed : GameLaunch.Wave ? WaveRun.PeopleSeed : Environment.TickCount);
                string[] botNames = BotNames.Pick(bots, nameRng, GameLaunch.PlayerName);
                Characters.Mix(botNames, nameRng, new[] { GameLaunch.PlayerName }, 0.9);
                string[] asked = (TestArgs.Value("-palace-cast") ?? "").Split(','); // testing: these characters, in this order
                for (int i = 0; i < bots && i < asked.Length; i++) if (asked[i].Length > 0) botNames[i] = asked[i];
                names.Add(GameLaunch.PlayerName);
                isBot.Add(false);
                for (int i = 0; i < bots; i++)
                {
                    names.Add(botNames[i]);
                    isBot.Add(true);
                }
                localPlayer = 0;
            }

            int seed = GameLaunch.Seed != 0 ? GameLaunch.Seed : Environment.TickCount;
            bool tutorial = GameLaunch.Tutorial && !IsNetworked;
            if (tutorial)
            {
                // The guided first game: you and two easy computer players, with a coach.
                Game = TutorialSetup.Create(GameLaunch.PlayerName, new HouseRules { PickUpByChoice = false, EightCounters = false }, seed); // kept simple
                localPlayer = 0;
                coach = new TutorialCoach(this, hudRoot, localPlayer);
                botLevel = BotLevel.Easy;
            }
            else
            {
                // The game mode: your Single Player choice, or the host's setting online.
                HouseRules rules = IsNetHost ? net.RoomRules : GameLaunch.Rules ?? new HouseRules();
                isDuel = GameLaunch.Duel && !IsNetworked && rules.Duel;
                Game = PalaceGame.Create(names, isBot, rules, seed, null, isDuel ? 0 : -1); // you start a duel
                botLevel = IsNetworked ? BotLevel.Normal : (BotLevel)Mathf.Clamp(GameLaunch.BotLevel, 0, 2);
            }
            isTutorial = tutorial;
            if (tutorial) isDuel = false;
            isWave = GameLaunch.Wave && !IsNetworked && !tutorial && localPlayer >= 0;
            TableSkin bossTable = isWave ? WaveRun.BossTable : null;
            if (bossTable != Cosmetics.BossTable) { Cosmetics.BossTable = bossTable; table.ApplySkin(); }
            cardLog?.SetAvailable(!isTutorial); // kept out of the guided game
            SetSpeed(IsNetworked || isTutorial ? 0 : GameSettings.GameSpeed); // your last choice, single player only
            botRng = new System.Random(seed * 31 + 7);

            BuildTable();
            shownPile.Clear();
            shownDeck = Game.State.TotalCards;
            if (isDuel) { shownPile.AddRange(Game.State.Discard); shownDeck -= shownPile.Count; } // the starter card
            if (IsNetHost) Broadcast(Game.StartEvents);
            if (CanSaveMatch) SaveMatch(Game.StartEvents);
            if (isWave) Debug.Log("[Waves] facing " + string.Join(", ", names.Skip(1)) + (bossTable != null ? " (boss) in " + bossTable.displayName : ""));
            StartCoroutine(PaintPictures());
            StartCoroutine(isWave ? MeetTheWave(Game.StartEvents) : DealThenPlay(Game.StartEvents));
        }

        // carry on later (SavedMatch)

        private bool CanSaveMatch => Game != null && !IsNetworked && !isTutorial && !isDuel && !isWave && localPlayer >= 0 && (!AutoPlayHarness.Active || AutoPlayHarness.ContinueTest);

        // Coins count before the move is shown, so closing the game never takes one back.
        private void SaveMatch(IReadOnlyList<GameEvent> events)
        {
            PlayCoins coins = playCoins.Copy();
            int xp = Progress.GameXp;
            foreach (var e in events)
            {
                if (e.Type == GameEventType.GameStarted) { coins = new PlayCoins(); xp = 0; }
                coins.OnEvent(e, localPlayer);
            }
            new SavedMatch { Game = Game, BotLevel = (int)botLevel, Coins = coins, Xp = xp }.Save();
        }

        // Puts the saved game back on the table. False if there isn't one.
        private bool ResumeMatch()
        {
            SavedMatch saved = SavedMatch.Load();
            if (saved == null) return false;
            ResetTable();
            Game = saved.Game;
            GameState s = Game.State;
            localPlayer = 0;
            botLevel = (BotLevel)saved.BotLevel;
            // A rematch afterwards is the same kind of game.
            GameLaunch.PlayerName = s.Players[0].Name;
            GameLaunch.BotCount = s.Players.Count - 1;
            GameLaunch.BotLevel = saved.BotLevel;
            GameLaunch.Rules = Game.Rules;
            GameLaunch.Tutorial = GameLaunch.Duel = GameLaunch.Wave = false;
            GameLaunch.Seed = 0;
            skipFailed = skipAsked = false;
            finishSeen = s.Players[0].IsFinished;
            cardLog?.SetAvailable(true);
            SetSpeed(GameSettings.GameSpeed);
            botRng = new System.Random(Environment.TickCount);
            playCoins = saved.Coins;
            Progress.ResumeGame(saved.Coins, saved.Xp);

            BuildTable();
            shownPile.Clear();
            shownPile.AddRange(s.Discard);
            shownDeck = s.DrawPile.Count;
            Debug.Log("[Palace] carrying on a saved game: " + s.Players.Count + " players, turn " + s.TurnNumber + ", " + s.Phase);
            StartCoroutine(PaintPictures());
            StartCoroutine(CarryOn());
            return true;
        }

        private IEnumerator CarryOn()
        {
            busy = true;
            hand.Show(new List<Card>(), null, null, false);
            HidePrompts();
            while (!picturesReady) yield return null;
            var turn = new List<GameEvent>();
            if (Game.State.Phase == GamePhase.Playing) turn.Add(new GameEvent { Type = GameEventType.TurnChanged, Player = Game.State.Current });
            yield return PlayEvents(turn);
            if (Game.State.Phase != GamePhase.GameOver) yield break;
            ShowResults(); // it was closed just as the last card went down
            GameFinished?.Invoke(Game);
        }

        private bool picturesReady = true;

        // Everyone's burn and win art, painted behind the loading screen so the big moments don't stutter.
        private IEnumerator PaintPictures()
        {
            picturesReady = false;
            var burns = Enumerable.Range(0, Game.State.Players.Count).Select(FxOf).Distinct().ToList();
            var wins = Enumerable.Range(0, Game.State.Players.Count).Select(CelebrationOf).Distinct().ToList();
            var painting = AvatarArt.PaintAhead(() => { burns.ForEach(BurnArt.Warm); wins.ForEach(TableFx.WarmWin); });
            if (!painting.IsCompleted)
            {
                LoadingCover.Painting = true;
                while (!painting.IsCompleted) yield return null;
                if (painting.IsFaulted) { Debug.LogWarning("[Palace] painting ahead: " + painting.Exception?.GetBaseException().Message); AvatarArt.PaintedAheadDone(); }
                // Made into pictures a few at a time, so the loading screen keeps moving.
                foreach (var b in burns) { BurnArt.Warm(b); yield return null; }
                foreach (var w in wins) { TableFx.WarmWin(w); yield return null; }
            }
            AvatarArt.PaintedAheadDone();
            // The world you play in is painted before the loading screen lifts.
            for (float waited = 0f; table != null && table.World != null && !table.World.Ready && waited < 8f; waited += Time.unscaledDeltaTime)
            {
                LoadingCover.Painting = true;
                yield return null;
            }
            LoadingCover.Painting = false;
            picturesReady = true;
        }

        private bool isWave; // one game of the daily Five Waves (WaveRun)
        private bool IsBoss(int player) => isWave && player != localPlayer && Game.State.Players.Count == 2 && Cosmetics.BossTable != null;

        private IEnumerator MeetTheWave(IReadOnlyList<GameEvent> startEvents)
        {
            busy = true;
            while (!picturesReady || LoadingCover.Showing) yield return null;
            yield return WaveIntro.Show((RectTransform)hudRoot, cardTheme, WaveRun.Current, WaveRun.ChanceUsed, IsBoss(1) ? Game.State.Players[1].Name : null, IsBoss(1) ? CharacterAt(1)?.Picture : null, PortraitOf(1));
            yield return DealThenPlay(startEvents);
        }

        // The next wave, or the same one again after a loss.
        public void NextWave()
        {
            WaveRun.Launch();
            if (WaveRun.BossTable != Cosmetics.BossTable) LoadingCover.Show(); // while the boss's world is painted
            StartNewGame();
        }

        // Seats in this screen's order (you at the bottom) plus your card taps and drags.
        private readonly Dictionary<int, int> lastTotals = new Dictionary<int, int>(); // cards each player had last refresh

        private void BuildTable()
        {
            BuildTableNow();
            LoadingCover.TableReady(); // the table is up: the loading screen fades once the game runs smoothly
        }

        private void BuildTableNow()
        {
            lastTotals.Clear();
            int n = Game.State.Players.Count;
            var seatNames = new List<string>();
            for (int k = 0; k < n; k++) seatNames.Add(Game.State.Players[PlayerAtSeat(k)].Name);

            IReadOnlyList<SeatView> seats = table.BuildSeats(seatNames);
            foreach (var seat in seats) seat.SetFaceDownCount(Game.State.Players[0].FaceDown.Length);
            for (int k = 0; k < n; k++)
            {
                seats[k].SetPlayer(seatNames[k], PlayerAtSeat(k)); // same colours on every device
                int at = PlayerAtSeat(k);
                if (CharacterAt(at) is Character who) seats[k].SetCharacter(who.Picture);
                else seats[k].SetPicture(PortraitOf(at));
            }
            // Everyone's look: your Customise choices, your friends' choices online, and a random mix for computers.
            looks.Clear();
            for (int p = 0; p < n; p++) looks.Add(LookFor(p));
            for (int k = 0; k < n; k++)
            {
                PlayerLook look = looks[PlayerAtSeat(k)];
                seats[k].ApplyFont(look.Font); // font first: outlines are built on the font that is showing
                if (look.Banner != null) seats[k].ApplyBanner(look.Banner);
                if (look.NameStyle != null) seats[k].ApplyNameStyle(look.NameStyle);
                seats[k].ApplyFrame(look.Frame);
                seats[k].ApplyBack(look.Back);
                seats[k].ApplyLevel(look.Level);
                seats[k].SetBoss(IsBoss(PlayerAtSeat(k)));
            }
            for (int k = 0; k < HouseRules.TableCards; k++)
            {
                int slot = k;
                CardView up = seats[0].FaceUpCards[k];
                up.Clicked += _ => OnFaceUpTapped(slot);
                up.CanDrag = v => v.CurrentCard.HasValue && BeginDrag(v.CurrentCard.Value, PlaySource.FaceUp);
                up.DragMoved += (v, e) => OnDragging(e);
                up.DragEnded += (v, e) => OnDropped(v, e, PlaySource.FaceUp, slot);
            }
            for (int k = 0; k < Game.State.Players[0].FaceDown.Length; k++)
            {
                int slot = k;
                CardView down = seats[0].FaceDownCards[k];
                down.Clicked += _ => OnFaceDownTapped(slot);
                down.CanDrag = _ => (LocalCanAct && Game.State.Players[localPlayer].ActiveSource == PlaySource.FaceDown) || LocalRunDown;
                down.DragMoved += (v, e) => OnDragging(e);
                down.DragEnded += (v, e) => OnDropped(v, e, PlaySource.FaceDown, slot);
            }
            table.FxRoot.SetAsLastSibling();
            ring.SetDirection(Game.State.Direction, false);
        }

        // Main loop: bots act when it's their turn

        private void Update()
        {
            if (IsNetClient && !busy && net.TryTakeUpdate(out var events, out var state)) ApplyHostUpdate(events, state);
            if (IsNetHost && !busy && remoteCommands.Count > 0) HandleRemoteCommand(remoteCommands.Dequeue());
            if (pickUpConfirmUntil > 0f && Time.unscaledTime > pickUpConfirmUntil) ResetPickUpConfirm(); // "Tap again" timed out

            if (Game == null)
            {
                if (statusText != null) statusText.text = IsNetClient ? Loc.T("Waiting for the host to deal...") : "";
                return;
            }
            // The status line is rebuilt ten times a second (and straight after any change), not every frame.
            if (skipButton != null && !skipButton.gameObject.activeSelf && CanSkip) { skipButton.interactable = true; skipButton.gameObject.SetActive(true); }
            if (statusText != null && Time.unscaledTime >= nextStatusAt) { nextStatusAt = Time.unscaledTime + 0.1f; UpdateStatus(); }
            CountPlayTime();
            TickTurnTimer();
            HandleKeyboard();
            if (coach == null && WantsTips) coach = new TutorialCoach(this, hudRoot, localPlayer, false, IsNetworked);
            coach?.Tick();
            bool hintTime = HintAvailable;
            if (hintButton.gameObject.activeSelf != hintTime) hintButton.gameObject.SetActive(hintTime);
            bool singlePlayerPause = !IsNetworked && (paused || viewingPile || helpPanel != null || (coach != null && coach.Holding));
            if (busy || singlePlayerPause || Game.State.Phase == GamePhase.GameOver) return;
            if (Game.State.Phase == GamePhase.Swapping)
            {
                SwapPhaseComputers();
                return;
            }

            if (skipAsked && CanSkip)
            {
                StartCoroutine(SkipToResults());
                return;
            }

            int actor = Game.State.ActingPlayer;
            bool autoPlayLocal = AutoPlayHarness.Active && actor == localPlayer && !HoldAutoPlay; // test builds only

            if (IsNetClient)
            {
                // The host plays the bots. A client only acts for itself (and only in automated tests).
                if (autoPlayLocal && !awaitingHost && BotReady()) Submit(ToCommand(BotBrain.Decide(Game, actor, botRng)));
                return;
            }

            bool computerPlays = Game.State.Players[actor].IsBot || takenOver.Contains(actor) || autoPlayLocal;
            if (!computerPlays || !BotReady()) return; // otherwise waiting for a person (here or on another device)

            BotLevel level = LevelFor(actor);
            BotMove move = BotBrain.Decide(Game, actor, botRng, level);
            Execute(BotBrain.Execute(Game, actor, move));
        }

        // skip to the results

        private bool skipFailed, skipAsked, finishSeen; // finishSeen: your own finish has been shown
        private Button skipButton;

        // Finished, with only computers still playing: Skip appears once the win animation is over.
        public bool CanSkip =>
            !IsNetworked && !isTutorial && !isDuel && !skipFailed && finishSeen && !fx.Celebrating && localPlayer >= 0 && Game != null
            && Game.State.Phase != GamePhase.GameOver && Game.State.Players[localPlayer].IsFinished;

        // The move on the table finishes first, then the rest is skipped.
        public void OnSkipPressed()
        {
            if (!CanSkip || skipAsked) return;
            skipAsked = true;
            RefreshAll();
        }

        // Plays the computers' remaining goes straight away, unseen, then shows the results.
        private IEnumerator SkipToResults()
        {
            busy = true;
            PalaceGame game = Game;
            GameEvent over = null;
            int moves = 0;
            while (over == null && moves < 20000)
            {
                int actor = game.State.ActingPlayer;
                CommandResult result = BotBrain.Execute(game, actor, BotBrain.Decide(game, actor, botRng, LevelFor(actor)));
                if (!result.Ok) break;
                foreach (var e in result.Events)
                {
                    if (e.Type == GameEventType.GameOver) { over = e; break; } // AnimateEvent handles this one
                    Progress.OnLocalEvent(e, localPlayer);
                    playCoins.OnEvent(e, localPlayer);
                    cardLog?.Add(e, game.State, localPlayer);
                }
                if (++moves % 100 == 0) yield return null;
            }
            Debug.Log("[Palace] you've finished: skipped " + moves + " computer moves" + (over == null ? " (stopped, carrying on normally)" : ""));
            shownPile.Clear();
            shownPile.AddRange(game.State.Discard);
            shownDeck = game.State.DrawPile.Count;
            if (over != null) yield return AnimateEvent(over, null, null);
            else skipFailed = true;
            skipAsked = false;
            busy = false;
            RefreshAll();
        }

        // Cards in the air only show in a hand, or its count, once they land.

        private readonly HashSet<int> arriving = new HashSet<int>();                 // your cards still flying in
        private readonly Dictionary<int, int> pendingCards = new Dictionary<int, int>(); // player -> cards still flying in

        private void NoteArrivals(IReadOnlyList<GameEvent> events)
        {
            arriving.Clear();
            pendingCards.Clear();
            foreach (var e in events)
            {
                if (e.Type != GameEventType.CardsDrawn && e.Type != GameEventType.PileCollected && e.Type != GameEventType.FaceUpTaken && e.Type != GameEventType.FaceDownTaken) continue;
                pendingCards[e.Player] = (pendingCards.TryGetValue(e.Player, out int n) ? n : 0) + e.Cards.Count;
                if (e.Player == localPlayer) foreach (var c in e.Cards) arriving.Add(c.Id);
            }
        }

        // One card has reached a hand: show it there (with a little pop if it's yours).
        private void Landed(int player, Card card)
        {
            if (pendingCards.TryGetValue(player, out int n)) pendingCards[player] = Mathf.Max(0, n - 1);
            if (player == localPlayer && arriving.Remove(card.Id)) landedNow.Add(card.Id);
            landed = true;
        }

        private readonly List<int> landedNow = new List<int>(); // your cards that landed this frame
        private bool landed;

        // However many cards land in a frame, the table is redrawn once.
        private void LateUpdate()
        {
            if (!landed || Game == null) return;
            landed = false;
            RefreshAll();
            if (GameSettings.AnimationScale > 0f)
                foreach (int id in landedNow)
                {
                    CardView view = hand.Find(id);
                    if (view != null) StartCoroutine(PopIn(view.transform));
                }
            landedNow.Clear();
        }

        // Everything in this event has landed (also covers cards that didn't get their own flight).
        private void AllLanded(GameEvent e)
        {
            pendingCards.Remove(e.Player);
            if (e.Player == localPlayer) foreach (var c in e.Cards) arriving.Remove(c.Id);
            RefreshAll();
        }

        private static IEnumerator PopIn(Transform t)
        {
            yield return Tween.Run(0.22f, k => { if (t != null) t.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, UIMotion.BackOut(k)); }, x => x);
            if (t != null) t.localScale = Vector3.one;
        }

        // The word that pops up when a Strike-range burn goes off (KABOOM! for Blast Crew, and so on).
        private static bool StrikeBurnWord(FxStyle style, out string word, out Color colour)
        {
            switch (style)
            {
                case FxStyle.Overload: word = "OVERLOAD!"; colour = new Color(0.4f, 0.95f, 1f); return true;
                case FxStyle.Inferno: word = "INFERNO!"; colour = new Color(1f, 0.55f, 0.15f); return true;
                case FxStyle.CarbonStrike: word = "STRIKE!"; colour = new Color(1f, 0.3f, 0.32f); return true;
                case FxStyle.Frostbite: word = "FROZEN!"; colour = new Color(0.8f, 0.95f, 1f); return true;
                case FxStyle.Biohazard: word = "HAZARD!"; colour = new Color(0.6f, 1f, 0.25f); return true;
                case FxStyle.Thunderstrike: word = "THUNDER!"; colour = new Color(0.55f, 0.85f, 1f); return true;
                case FxStyle.Kaboom: word = "KABOOM!"; colour = new Color(1f, 0.78f, 0.15f); return true;
                case FxStyle.Sanctuary: word = "PURIFIED!"; colour = new Color(0.6f, 1f, 0.78f); return true;
                case FxStyle.ShadowVeil: word = "VANISHED!"; colour = new Color(0.75f, 0.72f, 1f); return true;
                case FxStyle.Gale: word = "WHOOSH!"; colour = new Color(0.6f, 1f, 0.95f); return true;
                case FxStyle.TidalWave: word = "SPLASH!"; colour = new Color(0.55f, 0.95f, 1f); return true;
                case FxStyle.Stampede: word = "YEEHAW!"; colour = new Color(1f, 0.82f, 0.42f); return true;
                case FxStyle.Crescendo: word = "CRESCENDO!"; colour = new Color(1f, 0.62f, 0.88f); return true;
                case FxStyle.RedStrike: word = "TOP CORNER!"; colour = new Color(1f, 0.42f, 0.42f); return true;
                case FxStyle.BlueStrike: word = "SCREAMER!"; colour = new Color(0.5f, 0.75f, 1f); return true;
                case FxStyle.Quickdraw: word = "BULLSEYE!"; colour = new Color(1f, 0.8f, 0.3f); return true;
                case FxStyle.Shredder: word = "SHREDDED!"; colour = new Color(0.55f, 0.82f, 1f); return true;
                case FxStyle.Bonk: word = "BONK!"; colour = new Color(1f, 0.82f, 0.4f); return true;
                case FxStyle.Frog: word = "GULP!"; colour = new Color(0.6f, 1f, 0.45f); return true;
                case FxStyle.Abduction: word = "BEAMED UP!"; colour = new Color(0.6f, 1f, 0.78f); return true;
                case FxStyle.NightDrive: word = "NIGHT DRIVE!"; colour = new Color(1f, 0.45f, 0.8f); return true;
                case FxStyle.Glitch: word = "GLITCHED!"; colour = new Color(0.45f, 0.95f, 1f); return true;
                case FxStyle.Katana: word = "SLICED!"; colour = new Color(1f, 0.4f, 0.45f); return true;
                case FxStyle.VanishingAct: word = "TA-DA!"; colour = new Color(0.85f, 0.6f, 1f); return true;
                case FxStyle.CogCrusher: word = "CRUNCHED!"; colour = new Color(1f, 0.78f, 0.4f); return true;
                case FxStyle.Downpour: word = "WASHED OUT!"; colour = new Color(0.65f, 0.88f, 1f); return true;
                case FxStyle.VeinSurge: word = "SURGE!"; colour = new Color(0.45f, 0.78f, 1f); return true;
                case FxStyle.KrakenGrip: word = "DRAGGED UNDER!"; colour = new Color(1f, 0.6f, 0.48f); return true;
                case FxStyle.Ascension: word = "ASCENDED!"; colour = new Color(0.9f, 0.78f, 1f); return true;
                case FxStyle.Illusion: word = "ILLUSION!"; colour = new Color(0.84f, 0.62f, 1f); return true;
                case FxStyle.TonWeight: word = "SQUASHED!"; colour = new Color(0.85f, 0.9f, 1f); return true;
                case FxStyle.Knockout: word = "KNOCKOUT!"; colour = new Color(1f, 0.42f, 0.36f); return true;
                case FxStyle.CleanSweep: word = "CLEAN SWEEP!"; colour = new Color(0.78f, 0.74f, 1f); return true;
                case FxStyle.BurntToast: word = "TOASTED!"; colour = new Color(1f, 0.7f, 0.34f); return true;
                case FxStyle.BootStomp: word = "STOMPED!"; colour = new Color(1f, 0.8f, 0.42f); return true;
                case FxStyle.DrumSolo: word = "DRUM SOLO!"; colour = new Color(0.55f, 0.9f, 1f); return true;
                case FxStyle.FullBloom: word = "IN BLOOM!"; colour = new Color(1f, 0.7f, 0.84f); return true;
                case FxStyle.MermaidSword: word = "HURRA!"; colour = new Color(1f, 0.95f, 0.9f); return true;
                case FxStyle.FlamingPan: word = "ORDER UP!"; colour = new Color(1f, 0.76f, 0.35f); return true;
                case FxStyle.PaperCranes: word = "FOLDED!"; colour = new Color(1f, 0.72f, 0.6f); return true;
                case FxStyle.AllAboard: word = "ALL ABOARD!"; colour = new Color(0.55f, 1f, 0.89f); return true;
                case FxStyle.Gobstopper: word = "SQUISHED!"; colour = new Color(1f, 0.55f, 0.78f); return true;
                case FxStyle.SealedTomb: word = "ENTOMBED!"; colour = new Color(1f, 0.82f, 0.4f); return true;
                case FxStyle.DragonBite: word = "DEVOURED!"; colour = new Color(0.5f, 1f, 0.65f); return true;
                case FxStyle.Spaghettified: word = "SPAGHETTIFIED!"; colour = new Color(1f, 0.72f, 0.45f); return true;
                case FxStyle.WhiteStrike: word = "WORLDIE!"; colour = new Color(0.95f, 0.96f, 1f); return true;
                case FxStyle.Neon: word = "ZAPPED!"; colour = new Color(0.4f, 1f, 0.95f); return true;
                case FxStyle.GoldRush: word = "JACKPOT!"; colour = new Color(1f, 0.85f, 0.35f); return true;
                case FxStyle.Galaxy: word = "BLACK HOLE!"; colour = new Color(0.8f, 0.65f, 1f); return true;
                case FxStyle.Confetti: word = "POP!"; colour = new Color(1f, 0.6f, 0.85f); return true;
                case FxStyle.Lightning: word = "THUNDER!"; colour = new Color(1f, 0.95f, 0.5f); return true;
                case FxStyle.Shadow: word = "GOTCHA!"; colour = new Color(0.75f, 0.6f, 1f); return true;
                default: word = null; colour = Color.white; return false;
            }
        }

        // Was this burn four of a kind (rather than a 10 or an Ace)?
        private bool IsFourOfAKind(List<Card> burned)
        {
            int n = burned.Count;
            if (n < 4 || !Game.Rules.FourOfAKindBurns) return false;
            Rank r = burned[n - 1].Rank;
            if (r == Rank.Ten && Game.Rules.TenBurns) return false; // a 10 burns anyway
            for (int i = n - 4; i < n; i++) if (burned[i].Rank != r) return false;
            return true;
        }

        private BotLevel botLevel = BotLevel.Normal;

        // Real computer players use the chosen level; someone who lost connection gets an Easy stand-in.
        private BotLevel LevelFor(int player)
        {
            if (Game.State.Players[player].IsBot) return botLevel;
            return takenOver.Contains(player) ? BotLevel.Easy : BotLevel.Normal;
        }
        private bool isTutorial;
        private bool isDuel;                // the daily Quick Duel: no stats or XP, just its own prize
        private TutorialCoach coach;

        // Swap before play (optional mode)

        private Button readyButton;
        private int swapSlot = -1; // a face-up card picked first, waiting for a hand card

        // The local player may still swap cards.
        private bool LocalCanSwap =>
            localPlayer >= 0 && !busy && !awaitingHost && Game != null && Game.State.Phase == GamePhase.Swapping
            && !Game.State.Players[localPlayer].SwapReady;

        // Computer players (and players who left) make their swaps one at a time, then press Ready.
        private void SwapPhaseComputers()
        {
            if (IsNetClient)
            {
                // Automated tests only: a client's own seat just presses Ready.
                if (AutoPlayHarness.Active && !HoldAutoPlay && LocalCanSwap && BotReady()) Submit(new NetCommand { Type = NetCommandType.SwapDone });
                return;
            }

            foreach (PlayerState p in Game.State.Players)
            {
                bool computer = p.IsBot || takenOver.Contains(p.Index) || (AutoPlayHarness.Active && p.Index == localPlayer && !HoldAutoPlay);
                if (!computer || p.SwapReady) continue;
                if (!BotReady()) return;

                var all = new CommandResult { Ok = true };
                BotLevel level = LevelFor(p.Index);
                foreach (var (handId, slot) in BotBrain.DecideSwaps(p, Game.Rules, level))
                {
                    CommandResult r = Game.SwapCards(p.Index, handId, slot);
                    if (r.Ok) all.Events.AddRange(r.Events);
                }
                all.Events.AddRange(Game.FinishSwap(p.Index).Events);
                Execute(all);
                return; // one player per think, so it looks like people taking their time
            }
        }

        private void SwapTapHand(Card card)
        {
            if (!LocalCanSwap) return;
            if (swapSlot >= 0)
            {
                int slot = swapSlot;
                swapSlot = -1;
                SubmitSwap(card.Id, slot);
                return;
            }
            bool was = selected.Contains(card.Id);
            selected.Clear();
            if (!was) selected.Add(card.Id);
            selectedSource = PlaySource.Hand;
            AudioManager.Play(Sfx.Select, 0.6f);
            RefreshAll();
        }

        private void SwapTapFaceUp(int slot)
        {
            if (!LocalCanSwap || !Game.State.Players[localPlayer].FaceUp[slot].HasValue) return;
            if (selected.Count == 1)
            {
                int id = selected.First();
                SubmitSwap(id, slot);
                return;
            }
            swapSlot = swapSlot == slot ? -1 : slot;
            AudioManager.Play(Sfx.Select, 0.6f);
            RefreshAll();
        }

        private void SubmitSwap(int handCardId, int slot)
        {
            var c = new NetCommand { Type = NetCommandType.Swap, Slot = slot };
            c.CardIds.Add(handCardId);
            selected.Clear();
            Submit(c);
        }

        private void OnReadyPressed()
        {
            if (!LocalCanSwap) return;
            selected.Clear();
            swapSlot = -1;
            Submit(new NetCommand { Type = NetCommandType.SwapDone });
        }

        // Quick reactions

        private Button reactButton;
        private RectTransform reactPanel;
        private float reactReadyAt;
        private float botReactAt;
        private readonly Dictionary<int, GameObject> bubbles = new Dictionary<int, GameObject>();

        private void ToggleReactPanel()
        {
            if (reactPanel != null)
            {
                Destroy(reactPanel.gameObject);
                reactPanel = null;
                return;
            }
            // A tap anywhere outside the phrases closes it.
            reactPanel = UIKit.Layer(hudRoot, "Reactions", new Color(0f, 0f, 0f, 0.2f));
            reactPanel.gameObject.AddComponent<Button>().onClick.AddListener(ToggleReactPanel);
            var box = UIKit.Panel(reactPanel, new Vector2(860f, 440f), Vector2.zero);
            var brt = box.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(1f, 1f);
            brt.localScale = Vector3.one * 1.2f;
            brt.anchoredPosition = new Vector2(-740f, -300f);

            // Scrolling list: emojis first, then the phrases.
            var view = UIBuild.Image("Viewport", box.transform, null, new Color(0f, 0f, 0f, 0.001f), new Vector2(830f, 410f), Vector2.zero);
            view.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            var content = UIBuild.Rect("Content", view.transform, new Vector2(830f, 10f), Vector2.zero);
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            float y = -16f;
            int emojis = EmojiArt.Count;
            const int perRow = 6;
            for (int i = 0; i < emojis; i++)
            {
                int index = Reactions.Phrases.Length + i;
                int col = i % perRow, row = i / perRow;
                var b = UIKit.Button(content, "", new Vector2(118f, 104f), new Vector2((col - (perRow - 1) * 0.5f) * 130f, y - 52f - row * 114f),
                    () => SendReaction(index), false, 20f);
                Pin(b.transform);
                UIBuild.Image("Emoji", b.transform, EmojiArt.Get(i), Color.white, new Vector2(80f, 80f), Vector2.zero).raycastTarget = false;
            }
            y -= ((emojis + perRow - 1) / perRow) * 114f + 12f;
            for (int i = 0; i < Reactions.Phrases.Length; i++)
            {
                int index = Reactions.PanelOrder[i];
                int col = i % 3, row = i / 3;
                var b = UIKit.Button(content, Reactions.Phrases[index], new Vector2(260f, 72f), new Vector2((col - 1) * 272f, y - 36f - row * 84f),
                    () => SendReaction(index), false, 24f);
                Pin(b.transform);
            }
            y -= ((Reactions.Phrases.Length + 2) / 3) * 84f + 12f;
            content.sizeDelta = new Vector2(830f, -y);

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 50f;

            // Children of the scrolling content are measured down from its top edge.
            void Pin(Transform t)
            {
                var rt = (RectTransform)t;
                Vector2 p = rt.anchoredPosition;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.anchoredPosition = p;
            }
        }

        private void SendReaction(int index)
        {
            if (reactPanel != null) ToggleReactPanel();
            if (localPlayer < 0 || Time.unscaledTime < reactReadyAt) return;
            reactReadyAt = Time.unscaledTime + 2f; // no spamming
            Progress.ReactionSent();
            if (IsNetworked)
            {
                net.SendReaction(index); // the host shows it to everyone, including us
                return;
            }
            ShowReaction(localPlayer, index);
            if (AnswerWithQuirk(localPlayer, index)) return;
            // A computer player might answer, kindly.
            int reply = Reactions.BotReply(index, botRng);
            if (reply >= 0) StartCoroutine(BotReplyLater(reply));
        }

        private IEnumerator BotReplyLater(int index)
        {
            yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.8f, 1.6f));
            if (Game == null) yield break;
            var bots = Game.State.Players.Where(p => p.IsBot).ToList();
            if (bots.Count == 0) yield break;
            var bot = bots[botRng.Next(bots.Count)];
            ShowReaction(bot.Index, InCharacter(bot.Index, index));
        }

        private void OnNetReaction(int player, int index)
        {
            if (this == null || Game == null || player < 0 || player >= Game.State.Players.Count) return;
            ShowReaction(player, index);
            if (IsNetHost && !IsComputer(player)) AnswerWithQuirk(player, index);
        }

        // Computer players react now and then to what happens (host / single player only).
        private void MaybeBotReaction(GameEvent e)
        {
            if (e.Type == GameEventType.GameStarted) { helloAt = Time.unscaledTime + 2.5f; botReactAt = 0f; }
            if (IsNetClient || isTutorial || (AutoPlayHarness.Active && !AutoPlayHarness.Chatty)) return;
            bool bigMoment = e.Type == GameEventType.PlayerFinished; // winning or losing is often worth a word
            if (Time.unscaledTime < botReactAt && !(bigMoment && botRng.NextDouble() < 0.4)) return;
            var (who, index) = SayHello(e);
            if (index < 0) (who, index) = Reactions.CharacterLine(e, Game.State, botRng);
            if (index < 0)
            {
                var (player, character) = Reactions.QuirkFor(e, Game.State, botRng);
                if (character != null) { StartQuirk(player, character, -1); return; }
                (who, index) = Reactions.BotReaction(e, Game.State, botRng);
                if (index >= 0) index = InCharacter(who, index);
            }
            if (index < 0) return;
            botReactAt = Time.unscaledTime + QuietTime();
            BotSays(who, index);
        }

        // How long the table stays quiet after someone speaks, so it doesn't become a commentary.
        private float QuietTime() => UnityEngine.Random.Range(40f, 65f);

        private void BotSays(int player, int index)
        {
            if (AutoPlayHarness.Active) Debug.Log("[Chat] player " + player + " speaks at " + Time.unscaledTime.ToString("0") + "s");
            if (IsNetHost) net.SendBotReaction(player, index);
            else ShowReaction(player, index);
        }

        // Characters stick to their own way of talking; everyone else says it as it is.
        private int InCharacter(int player, int index)
        {
            var c = CharacterAt(player);
            return c == null ? index : Characters.Say(c, quirkTurn++, index);
        }

        private int quirkTurn;

        private void StartQuirk(int player, Character c, int heard)
        {
            botReactAt = Time.unscaledTime + QuietTime();
            StartCoroutine(Quirk(player, c, heard));
        }

        // The quirk itself, said once.
        private IEnumerator Quirk(int player, Character c, int heard)
        {
            yield return new WaitForSecondsRealtime(c.Delay);
            if (Game == null || player >= Game.State.Players.Count) yield break;
            BotSays(player, Characters.Say(c, quirkTurn++, heard));
        }

        // A character who can't resist answering does (host or single player). True if one did.
        private bool AnswerWithQuirk(int speaker, int index)
        {
            if (isTutorial || Time.unscaledTime < botReactAt) return false;
            foreach (var p in Game.State.Players.OrderBy(_ => botRng.Next()))
            {
                var c = p.Index == speaker ? null : CharacterAt(p.Index);
                if (c == null || (c.Triggers & When.SomeoneTalks) == 0 || botRng.NextDouble() > c.Chance * 0.4) continue;
                StartQuirk(p.Index, c, index);
                return true;
            }
            return false;
        }

        // Testing: stuck on the face-up row, there's no way to pick up until a card is chosen.
        public bool MustChooseFaceUp => MustTakeFaceUp;
        public IEnumerator TestTakeChoice(Action<string> shot)
        {
            HoldAutoPlay = true;
            PlayerState me = Game.State.Players[localPlayer];
            int pile = Game.State.Discard.Count, slot = Array.FindLastIndex(me.FaceUp, c => c.HasValue);
            yield return new WaitForSecondsRealtime(0.9f);
            bool hidden = !pickUpButton.gameObject.activeSelf && !playButton.gameObject.activeSelf;
            shot("take_choice");
            yield return new WaitForSecondsRealtime(0.3f); // the picture is taken at the end of the frame
            OnPickUpPressed();
            bool refused = Game.State.Discard.Count == pile && me.Hand.Count == 0;
            Card card = me.FaceUp[slot].Value;
            OnFaceUpTapped(slot);
            yield return new WaitForSecondsRealtime(0.5f);
            bool ready = pickUpButton.gameObject.activeSelf && !playButton.gameObject.activeSelf;
            shot("take_chosen");
            yield return new WaitForSecondsRealtime(0.3f);
            OnPickUpPressed();
            bool took = me.Hand.Count == pile + 1 && me.Hand.Exists(c => c.Id == card.Id) && !me.FaceUp[slot].HasValue;
            Debug.Log("[TakeTest] " + (hidden && refused && ready && took ? "OK" : "FAILED") + ": no button at first " + hidden + ", refused with no card " + refused + ", button after choosing " + ready + ", card and pile taken " + took);
            HoldAutoPlay = false;
        }

        // Testing: holding an Ace, play a 2 and draw another. PLAY must play the 2 and never mention the Ace.
        public bool AceTesting { get; private set; }
        public IEnumerator TestHeldAce(Action<string> shot)
        {
            HoldAutoPlay = AceTesting = true;
            PlayerState me = Game.State.Players[localPlayer];
            if (TestArgs.Has("-palace-aceoffer"))
            {
                // The other case: the card just drawn is an Ace. One question, and keeping it ends the turn.
                me.Hand[0] = new Card(me.Hand[0].Id, Rank.Two, Suit.Clubs);
                me.Hand[1] = new Card(me.Hand[1].Id, Rank.Jack, Suit.Spades);
                me.Hand[2] = new Card(me.Hand[2].Id, Rank.King, Suit.Hearts);
                for (int i = 0; i < Game.State.DrawPile.Count; i++) Game.State.DrawPile[i] = new Card(Game.State.DrawPile[i].Id, Rank.Ace, Suit.Diamonds);
                RefreshAll();
                OnHandCardTapped(me.Hand[0]);
                OnPlayPressed();
                yield return null;
                while (busy) yield return null;
                yield return new WaitForSecondsRealtime(1.2f);
                bool asked = aceRunPanel.activeSelf, one = !endRunButton.gameObject.activeSelf;
                shot("ace_offer_calm");
                yield return new WaitForSecondsRealtime(0.4f);
                OnKeepRunAce();
                yield return null;
                while (busy) yield return null;
                bool held = me.Hand.Exists(c => c.Rank == Rank.Ace), over = Game.State.ActingPlayer != localPlayer;
                Debug.Log("[AceTest] " + (asked && one && held && over ? "OK" : "FAILED") + ": asked " + asked + ", no END TURN beside it " + one + ", Ace kept " + held + ", turn over " + over);
                HoldAutoPlay = AceTesting = false;
                yield break;
            }
            int aceId = me.Hand[1].Id;
            me.Hand[0] = new Card(me.Hand[0].Id, Rank.Two, Suit.Clubs);
            me.Hand[1] = new Card(aceId, Rank.Ace, Suit.Spades);
            me.Hand[2] = new Card(me.Hand[2].Id, Rank.King, Suit.Hearts);
            for (int i = 0; i < Game.State.DrawPile.Count; i++) Game.State.DrawPile[i] = new Card(Game.State.DrawPile[i].Id, Rank.Two, Suit.Diamonds);
            RefreshAll();
            OnHandCardTapped(me.Hand[0]);
            OnPlayPressed();
            yield return null;
            while (busy) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            bool run = Game.State.Phase == GamePhase.FaceDownRun, quiet = !RunAceOfferShowing;
            shot("held_ace_drew_2");
            yield return new WaitForSecondsRealtime(0.3f);
            OnHandCardTapped(me.Hand.Find(c => c.Rank == Rank.Two));
            bool clear = playButton.gameObject.activeSelf && !endRunButton.gameObject.activeSelf;
            yield return new WaitForSecondsRealtime(0.3f);
            shot("held_ace_picked_2");
            yield return new WaitForSecondsRealtime(0.3f);
            OnPlayPressed();
            yield return null;
            while (busy) yield return null;
            bool kept = me.Hand.Exists(c => c.Id == aceId), twos = Game.State.Discard.Count >= 2 && Game.State.Discard[Game.State.Discard.Count - 1].Rank == Rank.Two;
            Debug.Log("[AceTest] " + (run && quiet && clear && kept && twos ? "OK" : "FAILED") + ": run " + run + ", no Ace question " + quiet + ", PLAY not covered " + clear + ", Ace kept " + kept + ", 2 played " + twos);
            HoldAutoPlay = AceTesting = false;
        }

        private float helloAt;

        // One of the characters says hello soon after the game starts.
        private (int, int) SayHello(GameEvent e)
        {
            if (helloAt <= 0f || Time.unscaledTime < helloAt || e.Type != GameEventType.TurnChanged) return (-1, -1);
            helloAt = 0f;
            var cast = Game.State.Players.Where(p => p.IsBot && Characters.Find(p.Name) != null).ToList();
            if (cast.Count == 0) return (-1, -1);
            var one = cast[botRng.Next(cast.Count)];
            return (one.Index, Characters.LineIndex(Characters.Find(one.Name), Moment.Hello));
        }

        // A speech bubble over the player's seat for a few seconds.
        private void ShowReaction(int player, int index)
        {
            if (!GameSettings.ShowReactions || index < 0 || index >= Reactions.Total) return;
            if (bubbles.TryGetValue(player, out var old) && old != null) Destroy(old);

            Vector2 seat = SeatPointFor(player);
            bool line = index >= Reactions.Count; // a character's own line: a wider bubble
            SeatView view = SeatFor(player);
            // Beside the portrait, clear of the name plate. Seats at the very top: below their cards.
            Vector2 plate = tableHud.InverseTransformPoint(view.PortraitPosition);
            Vector2 at = seat.y > 330f ? seat + new Vector2(0f, -150f) : new Vector2(seat.x, plate.y + (view.PlateIsBelow && player != localPlayer ? -92f : 92f));
            if (player == localPlayer) at.x = plate.x + 100f;
            at.x = Mathf.Clamp(at.x, line ? -720f : -760f, line ? 720f : 760f);
            at.y = Mathf.Clamp(at.y, -420f, 440f);

            bool emoji = !line && Reactions.IsEmoji(index);
            // A light cream speech bubble with a dark outline: readable on every table, dark or light.
            Vector2 size = emoji ? new Vector2(130f, 120f) : line ? new Vector2(430f, 96f) : new Vector2(330f, 82f);
            var outline = UIBuild.Image("Bubble", tableHud, FxSprites.Bubble, new Color(0.16f, 0.10f, 0.04f, 0.9f), size + new Vector2(6f, 6f), at);
            outline.type = Image.Type.Sliced;
            outline.raycastTarget = false;
            var bubble = UIBuild.Image("Fill", outline.transform, FxSprites.Bubble, new Color(0.99f, 0.96f, 0.88f, 1f), size, Vector2.zero);
            bubble.type = Image.Type.Sliced;
            bubble.raycastTarget = false;
            if (emoji)
            {
                var img = UIBuild.Image("Emoji", bubble.transform, EmojiArt.Get(index - Reactions.Phrases.Length), Color.white, new Vector2(96f, 96f), Vector2.zero);
                img.raycastTarget = false;
            }
            else
            {
                var text = UIKit.Label(bubble.transform, line ? Characters.Line(index) : Reactions.Phrases[index], line ? 27f : 28f, size - new Vector2(24f, 12f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Ink, true);
                if (line) text.textWrappingMode = TextWrappingModes.Normal;
                text.raycastTarget = false;
            }
            bubbles[player] = outline.gameObject;
            var talker = CharacterAt(player);
            if (talker != null) view.MovePortrait(talker.Moves);
            if (line && (Moment)((index - Reactions.Count) % Characters.Moments) is Moment.Hello or Moment.Quip or Moment.Quirk or Moment.Quirk2) view.React(Mood.Happy, 2f);
            if (talker?.Voice != null) AudioManager.Play(talker.Voice.Value, 0.35f);
            else AudioManager.Play(Sfx.Select, 0.5f);
            StartCoroutine(BubbleLife(outline.rectTransform, line ? 3.4f : 2.6f));
        }

        private IEnumerator BubbleLife(RectTransform rt, float seconds)
        {
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            yield return Tween.Run(0.18f, t => rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, t));
            yield return new WaitForSecondsRealtime(seconds);
            if (rt == null) yield break;
            yield return Tween.Fade(group, 1f, 0f, 0.3f);
            if (rt != null) Destroy(rt.gameObject);
        }

        // Rematch

        private readonly List<string> rematchNames = new List<string>();
        private TextMeshProUGUI rematchLabel;
        private bool rematchAsked;

        private void OnRematchRequested(int player)
        {
            if (this == null || Game == null || player < 0 || player >= Game.State.Players.Count) return;
            string name = Game.State.Players[player].Name;
            if (!rematchNames.Contains(name)) rematchNames.Add(name);
            if (player != localPlayer) Toast(Loc.F("{0} wants a rematch!", name));
            if (rematchLabel != null) rematchLabel.text = Loc.T("Rematch:") + " " + string.Join(", ", rematchNames);
        }

        private void AskForRematch(Button button)
        {
            if (rematchAsked || !IsNetClient) return;
            rematchAsked = true;
            net.RequestRematch();
            UIKit.SetButtonLabel(button, "Asked!");
            button.interactable = false;
        }

        // True once a computer player has "thought" for long enough.
        private bool BotReady()
        {
            if (Time.unscaledTime < pauseUntil) return false; // giving everyone a moment to think
            if (botWait < 0f) botWait = BotDelay * UnityEngine.Random.Range(0.8f, 1.25f);
            botTimer += Time.unscaledDeltaTime;
            if (botTimer < botWait) return false;
            botTimer = 0f;
            botWait = -1f;
            return true;
        }

        private NetCommand PlayCommand()
        {
            var c = new NetCommand { Type = NetCommandType.PlayCards, Source = selectedSource };
            c.CardIds.AddRange(selected);
            return c;
        }

        private static NetCommand ToCommand(BotMove m)
        {
            var c = new NetCommand { Source = m.Source, Slot = m.Slot, Call = m.Call, Burn = m.Burn, AceValue = m.AceValue };
            if (m.CardIds != null) c.CardIds.AddRange(m.CardIds);
            switch (m.Type)
            {
                case BotMoveType.PlayCards: c.Type = NetCommandType.PlayCards; break;
                case BotMoveType.PlayFaceDown: c.Type = NetCommandType.PlayFaceDown; break;
                case BotMoveType.PickUp: c.Type = NetCommandType.PickUp; break;
                case BotMoveType.DeclareSeven: c.Type = NetCommandType.DeclareSeven; break;
                case BotMoveType.EndRun: c.Type = NetCommandType.EndRun; break;
                case BotMoveType.DeclineSkip: c.Type = NetCommandType.DeclineSkip; break;
                default: c.Type = NetCommandType.ChooseAce; break;
            }
            return c;
        }

        // A move by the person at this device.
        private bool Submit(NetCommand command)
        {
            toastUntil = 0f; // the last message was about the move before this one
            if (IsNetClient)
            {
                if (awaitingHost) return false;
                awaitingHost = true;
                net.SendCommand(command);
                selected.Clear();
                HidePrompts();
                RefreshAll();
                return true;
            }
            return Execute(command.ApplyTo(Game, localPlayer));
        }

        private float BotDelay => AutoPlayHarness.Active ? 0.02f : GameSettings.BotThinkSeconds / Tween.SpeedMultiplier;

        // fast-forward

        // x1 is a touch quicker than it used to be: computers wait about 1s and cards move 25% faster.
        private static readonly float[] Speeds = { 1.25f, 2f, 4f };
        private static readonly string[] SpeedNames = { "x1", "x2", "x4" };
        private Button speedButton;
        private TextMeshProUGUI speedLabel;
        private SpinAround speedHand;
        private int speedIndex;

        // Top left: x1, x2 or x4 for everything (animations, computer turns, pauses).
        private bool CanFastForward => (!IsNetworked && !isTutorial && Game != null && Game.State.Phase != GamePhase.GameOver) || OnlyBotsLeft;

        // Online: only computers are still playing, so anyone can speed them up (x2, x4).
        private bool OnlyBotsLeft
        {
            get
            {
                if (!IsNetworked || isTutorial || Game == null || Game.State.Phase == GamePhase.GameOver) return false;
                bool botsPlaying = false;
                foreach (var p in Game.State.Players)
                {
                    if (p.IsFinished) continue;
                    if (!p.IsBot) return false;
                    botsPlaying = true;
                }
                return botsPlaying;
            }
        }

        // Host: someone asked for a new speed. Only once just computers are left.
        private void OnSpeedRequested(int index)
        {
            if (!OnlyBotsLeft) return;
            SetSpeed(index);
            net.BroadcastSpeed(index);
            Debug.Log("[Palace] net: computers now at " + SpeedNames[speedIndex]);
        }

        // Client: the host set the table's speed.
        private void OnSpeedChanged(int index)
        {
            SetSpeed(index);
            Debug.Log("[Palace] net: the host set the speed to " + SpeedNames[speedIndex]);
        }

        private bool testSpeedAsked;

        // Network tests: a joiner whose people have all finished asks for x4 once.
        private void TestAskForSpeed()
        {
            if (testSpeedAsked || !AutoPlayHarness.Active || !IsNetworked || net.IsHost || !OnlyBotsLeft) return;
            testSpeedAsked = true;
            Debug.Log("[AutoPlay] only computers left: asking for x4");
            net.RequestSpeed(2);
        }

        private void CycleSpeed()
        {
            if (IsNetworked)
            {
                net.RequestSpeed((speedIndex + 1) % Speeds.Length); // the host decides, then every phone changes together
                return;
            }
            SetSpeed((speedIndex + 1) % Speeds.Length);
            GameSettings.GameSpeed = speedIndex; // remembered for the next game
        }

        private void SetSpeed(int index)
        {
            speedIndex = index;
            Tween.SpeedMultiplier = index == 0 && (IsNetworked || isTutorial) ? 1f : Speeds[index];
            if (speedLabel != null) speedLabel.text = SpeedNames[index];
            if (speedHand != null) speedHand.Speed = index == 0 ? 60f : 60f * Speeds[index] * Speeds[index]; // 60, 240, 960 degrees a second
        }

        // keyboard (PC)

        private readonly List<Card> shownHand = new List<Card>();   // the hand in on-screen order

        // PC keys: 1-9/0 pick a card, Enter/Space play, P picks up, H/L call a 7, 2-9 J Q K A B answer an Ace.
        private void HandleKeyboard()
        {
            if (coach != null && coach.Showing)
            {
                if (KeyInput.Confirm() || KeyInput.Escape()) coach.Dismiss(); // Enter / Space / Esc closes a tip
                return;
            }
            if (helpPanel != null)
            {
                if (KeyInput.Confirm() || KeyInput.Escape()) CloseHelp();
                return;
            }
            if (KeyInput.Escape())
            {
                if (pileViewer != null) ClosePileViewer();
                else if (resultsLayer == null) TogglePause();
                return;
            }
            if (paused || resultsLayer != null) return;
            if (Game != null && Game.State.Phase == GamePhase.Swapping)
            {
                if (KeyInput.Confirm()) OnReadyPressed(); // swapping is done by tapping cards
                return;
            }
            if (KeyInput.Pressed('v'))
            {
                if (pileViewer != null) ClosePileViewer();
                else OpenPileViewer();
                return;
            }
            if (pileViewer != null) return;
            if (KeyInput.Pressed('s'))
            {
                GameSettings.HandOrder = 1 - GameSettings.HandOrder;
                Toast(GameSettings.HandOrder == 0 ? Loc.T("Hand sorted by rank") : Loc.T("Hand sorted by suit"));
                RefreshAll();
            }
            if (KeyInput.Pressed('f') && CanFastForward) CycleSpeed();
            TestAskForSpeed();

            GameState s = Game.State;
            bool myChoice = !busy && localPlayer >= 0 && s.PendingPlayer == localPlayer;
            if (myChoice && s.Phase == GamePhase.AwaitingSevenCall)
            {
                if (KeyInput.Pressed('h')) OnSevenCall(SevenCall.Higher);
                else if (KeyInput.Pressed('l')) OnSevenCall(SevenCall.Lower);
                return;
            }
            if (myChoice && s.Phase == GamePhase.AwaitingAceChoice)
            {
                if (KeyInput.Pressed('b') && s.PendingAceBurnAllowed) { OnAceChoice(true, Rank.Ace); return; }
                foreach (Rank value in s.PendingAceValues)
                {
                    char key = value == Rank.Jack ? 'j' : value == Rank.Queen ? 'q' : value == Rank.King ? 'k' : value == Rank.Ace ? 'a' : (char)('0' + (int)value);
                    if ((int)value <= 9 || value >= Rank.Jack)
                        if (KeyInput.Pressed(key)) { OnAceChoice(false, value); return; }
                }
                return;
            }
            if (!LocalCanAct) return;

            PlayerState me = s.Players[localPlayer];
            int digit = KeyInput.Digit();
            if (digit > 0)
            {
                if (me.ActiveSource == PlaySource.Hand && digit <= shownHand.Count) ToggleSelection(shownHand[digit - 1], PlaySource.Hand);
                else if (me.ActiveSource == PlaySource.FaceUp && digit <= HouseRules.TableCards) OnFaceUpTapped(digit - 1);
                else if (me.ActiveSource == PlaySource.FaceDown && digit <= me.FaceDown.Length && me.FaceDown[digit - 1].HasValue) OnFaceDownTapped(digit - 1);
            }
            if (KeyInput.Pressed('p')) OnPickUpPressed();
            else if (KeyInput.Confirm())
            {
                if (Game.MustPickUp(localPlayer)) OnPickUpPressed(); // a card selected now is the one to take
                else if (selected.Count > 0) OnPlayPressed();
            }
        }

        private bool Execute(CommandResult result)
        {
            if (!result.Ok)
            {
                Toast(result.Error);
                return false;
            }
            selected.Clear();
            HidePrompts();
            busy = true;
            botTimer = 0f;
            botWait = -1f;
            if (IsNetHost) Broadcast(result.Events);
            if (CanSaveMatch) SaveMatch(result.Events);
            StartCoroutine(PlayEvents(result.Events));
            return true;
        }

        // Drag and drop onto the pile

        // A drag is starting on one of the player's cards. Allowed only for a playable card.
        private bool BeginDrag(Card card, PlaySource source)
        {
            if (!LocalCanPlay || Game.State.Players[localPlayer].ActiveSource != source) return false;
            if (MustTakeFaceUp)
            {
                ChooseToTake(card); // a tap that slid a little still counts
                return false;
            }
            PlayCheck check = CardCheck(card);
            if (!check.Legal)
            {
                Toast(check.Reason);
                return false;
            }

            // The dragged card joins the selection (cards of the same rank already selected go with it).
            if (!selected.Contains(card.Id))
            {
                if (selected.Count > 0 && !CanJoinSelection(card, source)) selected.Clear();
                selected.Add(card.Id);
                selectedSource = source;
                AudioManager.Play(Sfx.Select, 0.6f);
                RefreshAll();
            }
            return true;
        }

        private void OnDragging(UnityEngine.EventSystems.PointerEventData e) => table.SetDropHighlight(IsOverPile(e));

        // Dragging several selected cards: the others fan out behind so it's clear they'll all be played.
        private void DragFollowers(CardView dragged)
        {
            if (localPlayer < 0 || selectedSource != PlaySource.Hand || selected.Count < 2 || !dragged.CurrentCard.HasValue) return;
            if (!selected.Contains(dragged.CurrentCard.Value.Id)) return;
            var lead = (RectTransform)dragged.transform;
            int k = 0;
            foreach (int id in selected)
            {
                if (id == dragged.CurrentCard.Value.Id) continue;
                CardView follower = hand.Find(id);
                if (follower == null) continue;
                k++;
                CardSpring.Of(follower).Pause();
                var rt = (RectTransform)follower.transform;
                rt.SetSiblingIndex(Mathf.Max(0, lead.GetSiblingIndex() - 1)); // just behind the card being dragged
                rt.anchoredPosition = lead.anchoredPosition + new Vector2(-22f * k, -6f * k);
                rt.localEulerAngles = new Vector3(0f, 0f, 5f * k);
            }
        }

        private void OnDropped(CardView view, UnityEngine.EventSystems.PointerEventData e, PlaySource source, int slot)
        {
            table.SetDropHighlight(false);
            bool played = false;
            if (IsOverPile(e) && (LocalCanPlay || (source == PlaySource.FaceDown && LocalRunDown)))
            {
                played = source == PlaySource.FaceDown
                    ? Submit(new NetCommand { Type = NetCommandType.PlayFaceDown, Slot = slot })
                    : selected.Count > 0 && Submit(PlayCommand());
            }

            if (played)
            {
                // Hand cards are re-laid out by HandView (and the view may already show another card).
                if (source != PlaySource.Hand) view.SnapHome();
            }
            else
            {
                view.ReturnHome();
                if (source == PlaySource.Hand) RefreshAll();
            }
        }

        // Generous drop zone around the discard pile, so it's easy to hit with a thumb.
        private bool IsOverPile(UnityEngine.EventSystems.PointerEventData e)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)table.transform, e.position,
                       e.pressEventCamera, out Vector2 p)
                   && (p - table.DiscardPoint).magnitude < 280f;
        }

        // Local player input

        private bool LocalCanAct =>
            localPlayer >= 0 && !busy && !awaitingHost && (!paused || IsNetworked) &&
            Game.State.Phase == GamePhase.Playing && Game.State.Current == localPlayer;

        // multiplayer turn timer

        // Seconds each person has for their go in Wi-Fi and online games.
        public const float TurnSeconds = 20f;
        // The host waits a moment longer than the clock shows, as other devices may start it a little later.
        private const float TimeoutGrace = 1f;

        private int timerPlayer = -1;
        // Testing: whose turn timer is showing (-1: none).
        public int TimerPlayer => timerPlayer;
        private float timerStart;
        private int timerShownSeconds = -1;
        private bool timerFired;

        // A countdown on the seat whose go it is, starting once the table has settled.
        private void TickTurnTimer()
        {
            int actor = -1;
            if (IsNetworked && Game != null && !busy && !net.Reconnecting)
            {
                GameState s = Game.State;
                bool turnPhase = s.Phase == GamePhase.Playing || s.Phase == GamePhase.AwaitingSevenCall || s.Phase == GamePhase.AwaitingAceChoice || s.Phase == GamePhase.FaceDownRun
                                 || s.Phase == GamePhase.AwaitingSkipResponse;
                int who = turnPhase ? s.ActingPlayer : -1;
                if (who >= 0 && !s.Players[who].IsBot && !takenOver.Contains(who) && !s.Players[who].IsFinished) actor = who;
            }

            if (actor != timerPlayer)
            {
                if (timerPlayer >= 0 && timerPlayer < table.Seats.Count) SeatFor(timerPlayer).SetTimer(-1f, 0);
                timerPlayer = actor;
                timerStart = Time.unscaledTime;
                timerShownSeconds = -1;
                timerFired = false;
            }
            if (actor < 0) return;

            float left = TurnSeconds - (Time.unscaledTime - timerStart);
            int seconds = Mathf.CeilToInt(Mathf.Max(0f, left));
            SeatFor(actor).SetTimer(left / TurnSeconds, seconds);
            if (seconds != timerShownSeconds)
            {
                // Your own last five seconds tick, so you notice without looking.
                if (actor == localPlayer && seconds <= 5 && seconds > 0) AudioManager.Play(Sfx.Select, 0.35f);
                if (actor == localPlayer && seconds == 5) Haptics.Buzz();
                timerShownSeconds = seconds;
            }

            if (IsNetHost && !timerFired && left <= -TimeoutGrace)
            {
                timerFired = true;
                TimeOutTurn(actor);
            }
        }

        // Host: time ran out. They pick up the pile, or a move is made for them if there's nothing to pick up.
        private void TimeOutTurn(int player)
        {
            // In a face-down run, running out of time just ends the run (the cards already played stay played).
            CommandResult result;
            if (Game.State.Phase == GamePhase.AwaitingSkipResponse) result = Game.DeclineSkip(player); // no answer in time: take the skip
            else if (Game.State.Phase == GamePhase.FaceDownRun)
            {
                result = Game.EndFaceDownRun(player);
                if (result.Ok) result.Events.Insert(0, new GameEvent { Type = GameEventType.TurnTimedOut, Player = player });
            }
            else if (Game.State.Phase == GamePhase.Playing && Game.State.Players[player].ActiveSource == PlaySource.FaceDown)
                result = CommandResult.Fail("on face-down cards"); // no free pick-up by waiting: a face-down card is turned over for them below
            else result = Game.PickUpOnTimeout(player);
            if (!result.Ok)
            {
                result = BotBrain.Execute(Game, player, BotBrain.Decide(Game, player, botRng, BotLevel.Normal));
                if (result.Ok) result.Events.Insert(0, new GameEvent { Type = GameEventType.TurnTimedOut, Player = player });
            }
            if (result.Ok) Execute(result);
        }

        // making your turn obvious

        private TurnPrompt turnPrompt;

        // The game is waiting for you: your go, or your call after a 7 or an Ace.
        private bool WaitingForMe
        {
            get
            {
                if (Game == null || localPlayer < 0 || busy || awaitingHost) return false;
                GameState s = Game.State;
                if (s.Phase == GamePhase.Playing) return s.Current == localPlayer;
                return (s.Phase == GamePhase.AwaitingSevenCall || s.Phase == GamePhase.AwaitingAceChoice || s.Phase == GamePhase.FaceDownRun
                        || s.Phase == GamePhase.AwaitingSkipResponse) && s.PendingPlayer == localPlayer;
            }
        }

        private int passedFrom = -1; // whose go it was last, for the light that flies to the next player
        private int comboPlayer = -1, combo; // cards played one go after another by the same player

        // You've been sitting on your go for a while: chime again and bounce the cards you can play.
        private void NudgeMe()
        {
            AudioManager.Play(Sfx.YourTurn, 0.45f);
            Haptics.Buzz();
            turnCall.Pop();
            if (MustTakeFaceUp) HopFaceUps();
            if (GameSettings.AnimationScale <= 0f || Game.State.Phase != GamePhase.Playing || Game.MustPickUp(localPlayer)) return;

            PlayerState me = Game.State.Players[localPlayer];
            SeatView seat = SeatFor(localPlayer);
            // Aces are for saving: one only hops when nothing else can be played.
            bool others = shownHand.Exists(c => c.Rank != Rank.Ace && Game.CheckRank(c.Rank).Legal);
            for (int i = 0; i < shownHand.Count && me.ActiveSource == PlaySource.Hand; i++)
            {
                if (!Game.CheckRank(shownHand[i].Rank).Legal || (others && shownHand[i].Rank == Rank.Ace)) continue;
                CardView view = hand.Find(shownHand[i].Id);
                if (view != null) StartCoroutine(Hop(view.transform, i * 0.05f));
            }
            for (int k = 0; k < HouseRules.TableCards; k++)
            {
                if (me.ActiveSource == PlaySource.FaceUp && me.FaceUp[k].HasValue && Game.CheckRank(me.FaceUp[k].Value.Rank).Legal)
                    StartCoroutine(Hop(seat.FaceUpCards[k].transform, k * 0.05f));
            }
            for (int k = 0; k < me.FaceDown.Length; k++)
            {
                if (me.ActiveSource == PlaySource.FaceDown && me.FaceDown[k].HasValue)
                    StartCoroutine(Hop(seat.FaceDownCards[k].transform, k * 0.05f));
            }
        }

        // Every face-up card hops: one of them has to be chosen.
        private void HopFaceUps()
        {
            if (GameSettings.AnimationScale <= 0f) return;
            PlayerState me = Game.State.Players[localPlayer];
            for (int k = 0; k < HouseRules.TableCards; k++)
                if (me.FaceUp[k].HasValue) StartCoroutine(Hop(SeatFor(localPlayer).FaceUpCards[k].transform, k * 0.08f));
        }

        private static IEnumerator Hop(Transform t, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            if (t == null) yield break;
            Vector3 start = t.localScale;
            yield return Tween.Run(0.34f, k => { if (t != null) t.localScale = start * (1f + 0.14f * Mathf.Sin(k * Mathf.PI)); }, x => x);
            if (t != null) t.localScale = start;
        }

        private void OnHandCardTapped(Card card)
        {
            if (Game != null && Game.State.Phase == GamePhase.Swapping)
            {
                SwapTapHand(card);
                return;
            }
            if (!LocalCanPlay || Game.State.Players[localPlayer].ActiveSource != PlaySource.Hand) return;
            ToggleSelection(card, PlaySource.Hand);
        }

        private void OnFaceUpTapped(int slot)
        {
            if (Game != null && Game.State.Phase == GamePhase.Swapping)
            {
                SwapTapFaceUp(slot);
                return;
            }
            if (!LocalCanPlay) return;
            if (MustTakeFaceUp)
            {
                if (Game.State.Players[localPlayer].FaceUp[slot].HasValue) ChooseToTake(Game.State.Players[localPlayer].FaceUp[slot].Value);
                return;
            }
            PlayerState me = Game.State.Players[localPlayer];
            if (me.ActiveSource != PlaySource.FaceUp)
            {
                Toast(me.ActiveSource == PlaySource.Hand ? Loc.T("Play the cards in your hand first") : "");
                return;
            }
            if (me.FaceUp[slot].HasValue) ToggleSelection(me.FaceUp[slot].Value, PlaySource.FaceUp);
        }

        // A run is going and it's yours: carry it on (face-up cards or face-down ones), or End turn.
        private bool LocalCanFlip =>
            localPlayer >= 0 && !busy && !awaitingHost && Game != null && (!paused || IsNetworked) &&
            Game.State.Phase == GamePhase.FaceDownRun && Game.State.PendingPlayer == localPlayer;

        // Your run carries on with cards you can see: one just drawn into your hand, or the face-up row.
        private bool LocalRunUp => LocalCanFlip && Game.State.Players[localPlayer].ActiveSource != PlaySource.FaceDown;

        private int runAlertTurn = -1; // the turn a "you drew a match" pop-up was last shown

        // Your run carries on by turning over face-down cards.
        private bool LocalRunDown => LocalCanFlip && Game.State.Players[localPlayer].ActiveSource == PlaySource.FaceDown;

        // You can play cards now: your normal go, or carrying a run on with face-up cards.
        private bool LocalCanPlay => LocalCanAct || LocalRunUp || LocalCanPassSkip;

        // An 8 is about to skip you and you hold an 8: you may play it to pass the skip on (or take the skip).
        private bool LocalCanPassSkip =>
            localPlayer >= 0 && !busy && !awaitingHost && Game != null && (!paused || IsNetworked) &&
            Game.State.Phase == GamePhase.AwaitingSkipResponse && Game.State.PendingPlayer == localPlayer;

        // Can this card be played now? In a run, only cards that carry it on (same rank, a 3 or an Ace).
        private PlayCheck CardCheck(Card card)
        {
            if (Game.State.Phase == GamePhase.AwaitingSkipResponse)
                return Game.PassesSkip(card) ? PlayCheck.Ok
                    : PlayCheck.No(Loc.T(Game.Rules.AceChoice ? "Only an 8 or an Ace can pass the skip on" : "Only an 8 can pass the skip on"));
            if (Game.State.Phase == GamePhase.FaceDownRun)
                return Game.CarriesRun(card, Game.State.RunRank) ? PlayCheck.Ok
                    : PlayCheck.No(Loc.F("Only {0} carries the run on", RunCards(Game.State.RunRank)));
            return Game.CheckRank(card.Rank);
        }

        // What carries a run on, in words: "a 9, a 3 or an Ace". Switched-off powers are left out.
        private string RunCards(Rank run, bool aces = true)
        {
            string text = OneOf(run);
            bool three = Game.Rules.ThreeCopies && run != Rank.Three, ace = aces && Game.Rules.AceChoice && run != Rank.Ace;
            if (three) text += ace ? ", a 3" : " or a 3";
            return ace ? text + " or an Ace" : text;
        }

        private static string OneOf(Rank r) => r == Rank.Ace ? "an Ace" : (r == Rank.Eight ? "an " : "a ") + Card.RankToLabel(r);

        private void OnTakeSkipPressed()
        {
            if (LocalCanPassSkip) Submit(new NetCommand { Type = NetCommandType.DeclineSkip });
        }

        // An Ace or 3 just picked up that keeps this player's run open. One already held is never mentioned.
        private Card? RunAceOffer()
        {
            var s = Game?.State;
            if (s == null || localPlayer < 0 || s.Phase != GamePhase.FaceDownRun || s.PendingPlayer != localPlayer) return null;
            PlayerState me = s.Players[localPlayer];
            if (me.ActiveSource != PlaySource.Hand) return null;
            bool aces = Game.Rules.AceChoice && s.RunRank != Rank.Ace;     // an Ace carries the run as a copy
            bool threes = Game.Rules.ThreeCopies && s.RunRank != Rank.Three; // so does a 3
            if (me.Hand.Exists(c => c.Rank == s.RunRank)) return null; // a match was drawn: the run is about that card
            int ace = aces ? me.Hand.FindLastIndex(c => c.Rank == Rank.Ace) : -1; // new cards go on the end of the hand
            if (ace >= 0) return me.Hand[ace];
            int three = threes ? me.Hand.FindLastIndex(c => c.Rank == Rank.Three) : -1;
            return three >= 0 ? me.Hand[three] : (Card?)null;
        }

        // Testing: the play-it-or-keep-it question for a picked-up Ace is on screen.
        public bool RunAceOfferShowing => (aceRunPanel != null && aceRunPanel.activeSelf) || (threeRunPanel != null && threeRunPanel.activeSelf);

        private void OnPlayRunAce()
        {
            Card? ace = RunAceOffer();
            if (!ace.HasValue) return;
            var c = new NetCommand { Type = NetCommandType.PlayCards, Source = PlaySource.Hand };
            c.CardIds.Add(ace.Value.Id);
            Submit(c);
        }

        private void OnKeepRunAce()
        {
            if (RunAceOffer().HasValue) Submit(new NetCommand { Type = NetCommandType.EndRun });
        }

        private void OnEndRunPressed()
        {
            if (LocalCanFlip && !Game.MustTurnOver(localPlayer)) Submit(new NetCommand { Type = NetCommandType.EndRun });
        }

        private void OnFaceDownTapped(int slot)
        {
            if (LocalRunDown)
            {
                Submit(new NetCommand { Type = NetCommandType.PlayFaceDown, Slot = slot });
                return;
            }
            if (!LocalCanAct) return;
            PlayerState me = Game.State.Players[localPlayer];
            if (me.ActiveSource != PlaySource.FaceDown)
            {
                Toast(Loc.T("Face-down cards come last"));
                return;
            }
            Submit(new NetCommand { Type = NetCommandType.PlayFaceDown, Slot = slot });
        }

        private void ToggleSelection(Card card, PlaySource source)
        {
            PlayCheck check = CardCheck(card);
            if (!check.Legal)
            {
                Toast(check.Reason);
                return;
            }

            // Only cards of one rank can be selected together (3s, which copy, can join any rank).
            if (selected.Count > 0 && !CanJoinSelection(card, source)) selected.Clear();
            selectedSource = source;
            if (!selected.Remove(card.Id)) selected.Add(card.Id);
            AudioManager.Play(Sfx.Select, 0.6f);
            RefreshAll();
        }

        // Can this card be played together with the cards already selected?
        private bool CanJoinSelection(Card card, PlaySource source)
        {
            if (selectedSource != source) return false;
            if (IsWildInSet(card)) return true;                     // 3s and Aces join anything
            Rank? main = FindSelectedRank(true);
            return main == null || main == card.Rank;               // only 3s / Aces chosen so far, or the same rank
        }

        // A card that joins any set and copies it: a 3 (3 copies on), or an Ace (Ace power on).
        private bool IsWildInSet(Card c) =>
            (Game.Rules.ThreeCopies && c.Rank == Rank.Three) || (Game.Rules.AceChoice && c.Rank == Rank.Ace);

        // The selected cards' rank, ignoring 3s and Aces (they join any set). Null if that's all there is.
        private Rank? FindSelectedRank(bool ignoreWild = false)
        {
            PlayerState me = Game.State.Players[localPlayer];
            foreach (var c in me.Hand) if (selected.Contains(c.Id) && !(ignoreWild && IsWildInSet(c))) return c.Rank;
            foreach (var c in me.FaceUp) if (c.HasValue && selected.Contains(c.Value.Id) && !(ignoreWild && IsWildInSet(c.Value))) return c.Value.Rank;
            return null;
        }

        private void OnPlayPressed()
        {
            if (!LocalCanPlay || selected.Count == 0) return;
            Submit(PlayCommand());
        }

        private void OnPickUpPressed()
        {
            if (!LocalCanAct) return;
            if (MustTakeFaceUp)
            {
                // No card chosen, no pick-up.
                int slot = Array.FindIndex(Game.State.Players[localPlayer].FaceUp, c => c.HasValue && selected.Contains(c.Value.Id));
                if (slot < 0) Toast(Loc.T("Choose a face-up card to take with the pile"));
                else Submit(new NetCommand { Type = NetCommandType.PickUp, Slot = slot });
                return;
            }
            Submit(new NetCommand { Type = NetCommandType.PickUp });
        }

        // Stuck on the face-up row: this card goes with the pile. Another tap can change it until PICK UP PILE is pressed.
        private void ChooseToTake(Card card)
        {
            selected.Clear();
            selected.Add(card.Id);
            selectedSource = PlaySource.FaceUp;
            toastUntil = 0f;
            AudioManager.Play(Sfx.Select, 0.6f);
            RefreshAll();
        }

        private int takeShownTurn = -1; // the turn the face-up row last hopped to ask for a card

        // Pick up any time. It asks for a second tap, so a stray one never costs you a pile.
        private void OnPickUpByChoicePressed()
        {
            if (!LocalCanAct || !Game.CanPickUpByChoice(localPlayer)) return;
            if (Time.unscaledTime > pickUpConfirmUntil)
            {
                pickUpConfirmUntil = Time.unscaledTime + 3f;
                UIKit.SetButtonLabel(pickUpChoiceButton, "Tap again");
                Toast(Loc.T("Pick up the pile instead of playing? Tap again."));
                return;
            }
            ResetPickUpConfirm();
            Submit(new NetCommand { Type = NetCommandType.PickUp });
        }

        private void ResetPickUpConfirm()
        {
            pickUpConfirmUntil = 0f;
            if (pickUpChoiceButton != null) UIKit.SetButtonLabel(pickUpChoiceButton, "Pick up pile");
        }

        // Nothing can be played and you're on face-up cards: choose one to take with the pile (Q11).
        private bool MustTakeFaceUp => LocalCanAct && Game.MustPickUp(localPlayer) && Game.PickUpNeedsFaceUpChoice(localPlayer);

        private void OnSevenCall(SevenCall call)
        {
            if (busy || Game.State.Phase != GamePhase.AwaitingSevenCall || Game.State.PendingPlayer != localPlayer) return;
            Submit(new NetCommand { Type = NetCommandType.DeclareSeven, Call = call });
        }

        private void OnAceChoice(bool burn, Rank value)
        {
            if (busy || Game.State.Phase != GamePhase.AwaitingAceChoice || Game.State.PendingPlayer != localPlayer) return;
            Submit(new NetCommand { Type = NetCommandType.ChooseAce, Burn = burn, AceValue = value });
        }

        // Showing the state

        private void RefreshAll()
        {
            nextStatusAt = 0f; // show the new state in the status line on the next frame
            GameState s = Game.State;
            IReadOnlyList<SeatView> seats = table.Seats;
            bool myTurn = LocalCanAct;
            PlaySource mySource = localPlayer >= 0 ? s.Players[localPlayer].ActiveSource : PlaySource.Hand;
            bool swapping = s.Phase == GamePhase.Swapping;
            bool canSwap = LocalCanSwap;
            bool takeChoice = MustTakeFaceUp; // face-up cards stay bright: you choose one to take with the pile
            if (takeChoice && takeShownTurn != s.TurnNumber)
            {
                takeShownTurn = s.TurnNumber;
                selected.Clear();
                HopFaceUps();
            }

            for (int i = 0; i < seats.Count; i++)
            {
                PlayerState p = s.Players[i];
                SeatView seat = SeatFor(i);
                bool mine = i == localPlayer;

                bool playing = !p.IsFinished && s.Phase != GamePhase.GameOver;
                for (int k = 0; k < p.FaceDown.Length; k++)
                {
                    seat.SetFaceDownSlot(k, p.FaceDown[k].HasValue);
                    CardView down = seat.FaceDownCards[k];
                    down.SetResting(!swapping && playing && p.ActiveSource != PlaySource.FaceDown);
                    down.SetInteractable(!swapping && mine && ((myTurn && mySource == PlaySource.FaceDown) || LocalRunDown));
                }
                for (int k = 0; k < HouseRules.TableCards; k++)
                {
                    seat.SetFaceUpSlot(k, p.FaceUp[k]);

                    CardView up = seat.FaceUpCards[k];
                    if (swapping)
                    {
                        bool canTap = mine && canSwap && p.FaceUp[k].HasValue;
                        up.SetInteractable(canTap);
                        up.SetSelected(canTap && swapSlot == k);
                        up.SetDimmed(false);
                        up.SetResting(false);
                        continue;
                    }
                    bool upActive = mine && (myTurn || LocalRunUp || LocalCanPassSkip) && mySource == PlaySource.FaceUp && p.FaceUp[k].HasValue;
                    up.SetInteractable(upActive);
                    up.SetSelected(upActive && selected.Contains(p.FaceUp[k].Value.Id));
                    up.SetDimmed(upActive && !takeChoice && !CardCheck(p.FaceUp[k].Value).Legal);

                    // Every player's rows they can't play from yet are slightly darker.
                    up.SetResting(playing && p.ActiveSource == PlaySource.Hand);
                }

                seat.SetHandCount(Mathf.Max(0, p.Hand.Count - (pendingCards.TryGetValue(i, out int flying) ? flying : 0)));
                seat.SetFinished(p.FinishPosition);
                seat.RestMood(RestingMood(p));

                // Down to the very last card (hand and table together): the big LAST CARD announcement.
                int total = p.TotalCards;
                if (lastTotals.TryGetValue(i, out int before) && before > 1 && total == 1 && !p.IsFinished && s.Phase != GamePhase.GameOver && s.Phase != GamePhase.Swapping)
                    StartCoroutine(LastCardBanner.Play(hudRoot, p.Name, mine, CharacterAt(i)?.Picture));
                lastTotals[i] = total;
                seat.SetLastCard(total == 1 && !p.IsFinished);
                // While swapping, everyone who isn't ready yet is highlighted.
                seat.SetTurn(swapping ? !p.SwapReady : s.Phase != GamePhase.GameOver && i == s.ActingPlayer);
            }

            table.SetDeckCount(shownDeck);
            table.SetDiscardPile(shownPile);
            SevenCall seven = Game.ActiveSeven;
            string effect = seven == SevenCall.Higher ? Loc.T("Next: HIGHER than 7") : seven == SevenCall.Lower ? Loc.T("Next: LOWER than 7") : null;
            if (effect == null && s.TopRank == Rank.Ace && s.AceValue.HasValue && !busy)
                effect = Loc.F("Ace counts as {0}", Card.RankToLabel(s.AceValue.Value));
            // A 3 on top copies the card under it: say what it counts as.
            if (effect == null && !busy && s.ThreesCopy && s.TopRank == Rank.Three && s.EffectiveTopRank.HasValue && s.CopiedTopRank != Rank.Three)
                effect = Loc.F("3 counts as {0}", Card.RankToLabel(s.EffectiveTopRank.Value));
            table.SetEffect(effect);

            if (localPlayer >= 0)
            {
                var hold = s.Players[localPlayer].Hand.Where(c => !arriving.Contains(c.Id)); // cards still flying in aren't shown yet
                var cards = GameSettings.HandOrder == 1
                    ? hold.OrderBy(c => c.Suit).ThenBy(c => c.Rank).ToList()     // grouped by suit
                    : hold.OrderBy(c => c.Rank).ThenBy(c => c.Suit).ToList();    // low to high
                shownHand.Clear();
                shownHand.AddRange(cards);
                bool handActive = (myTurn || LocalRunUp || LocalCanPassSkip) && mySource == PlaySource.Hand;
                if (swapping) hand.Show(cards, selected, canSwap ? (Func<Card, bool>)(c => true) : null, canSwap);
                else hand.Show(cards, selected, handActive ? (Func<Card, bool>)(c => CardCheck(c).Legal) : null, handActive);
            }
            readyButton.gameObject.SetActive(canSwap);
            if (reactButton != null) reactButton.gameObject.SetActive(localPlayer >= 0 && GameSettings.ShowReactions && s.Phase != GamePhase.GameOver);

            playButton.gameObject.SetActive(LocalCanPlay && selected.Count > 0 && !takeChoice);
            if (selected.Count > 0) UIKit.SetButtonLabel(playButton, selected.Count == 1 ? "PLAY CARD" : Loc.F("PLAY {0} CARDS", selected.Count));
            bool mustPickUp = myTurn && Game.MustPickUp(localPlayer);
            pickUpButton.gameObject.SetActive(mustPickUp && (!takeChoice || selected.Count > 0)); // from the face-up row, only once a card is chosen
            bool choosePickUp = myTurn && !mustPickUp && Game.CanPickUpByChoice(localPlayer) && !isTutorial;
            if (!choosePickUp && pickUpConfirmUntil > 0f) ResetPickUpConfirm();
            pickUpChoiceButton.gameObject.SetActive(choosePickUp && selected.Count == 0); // PLAY is there instead once a card is selected
            endRunButton.gameObject.SetActive(LocalCanFlip && !Game.MustTurnOver(localPlayer) && selected.Count == 0 && !RunAceOffer().HasValue); // not beside the Ace question, where KEEP IT ends the turn; a run from the hand or face-up row can be stopped (face-down ones can't)
            takeSkipButton.gameObject.SetActive(LocalCanPassSkip && selected.Count == 0); // an 8 is about to skip you: or pass it on

            bool myChoice = !busy && localPlayer >= 0 && s.PendingPlayer == localPlayer;
            sevenPanel.SetActive(myChoice && s.Phase == GamePhase.AwaitingSevenCall);
            speedButton.gameObject.SetActive(CanFastForward);
            skipButton.gameObject.SetActive(CanSkip);
            skipButton.interactable = !skipAsked;

            Card? runOffer = myChoice ? RunAceOffer() : null;
            aceRunPanel.SetActive(runOffer.HasValue && runOffer.Value.Rank == Rank.Ace);
            threeRunPanel.SetActive(runOffer.HasValue && runOffer.Value.Rank != Rank.Ace);
            if (runOffer.HasValue)
            {
                bool isAce = runOffer.Value.Rank == Rank.Ace;
                string question = s.Players[localPlayer].TotalCards == 1
                    ? (isAce ? "It's an Ace, and it's your last card. Keep hold of it, or play it now to finish?" : "It's a 3, and it's your last card. Keep hold of it, or play it now to finish?")
                    : (isAce ? RunAceQuestion : RunThreeQuestion);
                (isAce ? aceRunPanel : threeRunPanel).GetComponentInChildren<TextMeshProUGUI>().text = Loc.T(question);
            }
            bool showAce = myChoice && s.Phase == GamePhase.AwaitingAceChoice;
            if (showAce && !acePanel.activeSelf) BuildAceButtons();
            acePanel.SetActive(showAce);
        }

        private void HidePrompts()
        {
            sevenPanel.SetActive(false);
            aceRunPanel.SetActive(false);
            threeRunPanel.SetActive(false);
            acePanel.SetActive(false);
            playButton.gameObject.SetActive(false);
            pickUpButton.gameObject.SetActive(false);
            pickUpChoiceButton.gameObject.SetActive(false);
            takeSkipButton.gameObject.SetActive(false);
            endRunButton.gameObject.SetActive(false);
            readyButton.gameObject.SetActive(false);
        }

        private float nextStatusAt;
        private TurnCall turnCall;
        private string turnNeed; // what YOUR TURN says underneath; null when it isn't showing

        private void UpdateStatus()
        {
            turnNeed = null;
            FillStatus();
            if (turnNeed != null) statusText.text = "";
            turnCall.Set(turnNeed);
            // Below the table, unless one of the big buttons is there.
            bool bigButton = playButton.gameObject.activeSelf || endRunButton.gameObject.activeSelf || takeSkipButton.gameObject.activeSelf || readyButton.gameObject.activeSelf;
            // View pile steps aside when a question covers it, so you can still look before answering.
            bool asking = sevenPanel.activeSelf || aceRunPanel.activeSelf || threeRunPanel.activeSelf;
            viewPileButton.anchoredPosition = asking ? new Vector2(Mathf.Max(viewPileHome.x, 466f), viewPileHome.y) : viewPileHome;
            statusText.rectTransform.anchoredPosition = new Vector2(733f, bigButton ? -346f : -408f);
            // Squarer screens have room under the table, so the corner moves down level with the Log button.
            float floor = tableHud.InverseTransformPoint(hudRoot.TransformPoint(new Vector3(0f, hudRoot.rect.yMin))).y;
            actionCorner.anchoredPosition = new Vector2(0f, Mathf.Min(0f, floor + 540f));
        }

        private RectTransform viewPileButton;
        private Vector2 viewPileHome; // right beside the pile

        private RectTransform actionCorner; // bottom right: YOUR TURN, the status line and the action buttons

        private void FillStatus()
        {
            if (Time.unscaledTime < toastUntil && !string.IsNullOrEmpty(toastMessage))
            {
                statusText.text = toastMessage;
                statusText.color = new Color(1f, 0.6f, 0.5f);
                return;
            }

            if (Time.unscaledTime < noticeUntil && !string.IsNullOrEmpty(noticeMessage) && Game.State.ActingPlayer != localPlayer)
            {
                statusText.text = noticeMessage;
                statusText.color = UIKit.Gold;
                return;
            }

            statusText.color = UIKit.Text;
            GameState s = Game.State;
            if (s.Phase == GamePhase.GameOver) { statusText.text = ""; return; } // the results say it
            if (s.Phase == GamePhase.Swapping)
            {
                int waiting = s.Players.Count(p => !p.SwapReady);
                if (LocalCanSwap)
                    statusText.text = Loc.T(selected.Count > 0 ? "Now tap a face-up card to swap with it"
                        : swapSlot >= 0 ? "Now tap a card in your hand to swap with it"
                        : "Swap cards: tap a hand card, then a face-up card. Press READY when you're happy.");
                else statusText.text = waiting == 1 ? Loc.T("Waiting for 1 player to be ready...") : Loc.F("Waiting for {0} players to be ready...", waiting);
                return;
            }

            int actor = s.ActingPlayer;
            string name = s.Players[actor].Name;

            if (actor != localPlayer)
            {
                if (s.Phase == GamePhase.AwaitingSevenCall) statusText.text = Loc.F("{0} is calling higher or lower...", name);
                else if (s.Phase == GamePhase.AwaitingAceChoice) statusText.text = Loc.F("{0} is choosing how to use the Ace...", name);
                else if (s.Phase == GamePhase.FaceDownRun) statusText.text = Loc.F("{0} is keeping the run going...", name);
                else if (s.Phase == GamePhase.AwaitingSkipResponse) statusText.text = Loc.F("{0} can pass the skip on...", name);
                else statusText.text = Loc.F("{0}'s turn", name);
                return;
            }

            if (s.Phase == GamePhase.AwaitingSevenCall) { statusText.text = Loc.T("Call HIGHER or LOWER for the next player"); return; }
            if (s.Phase == GamePhase.AwaitingAceChoice) { statusText.text = Loc.T("Choose what your Ace counts as"); return; }
            if (s.Phase == GamePhase.AwaitingSkipResponse)
            {
                string skipper = s.SkipFrom >= 0 && s.SkipFrom < s.Players.Count ? s.Players[s.SkipFrom].Name : "";
                statusText.text = Game.Rules.AceChoice
                    ? Loc.F("{0} is skipping you! Play an 8 or an Ace to pass it on, or take the skip.", skipper)
                    : Loc.F("{0} is skipping you! Play an 8 to pass it on, or take the skip.", skipper);
                return;
            }
            if (busy) { statusText.text = ""; return; }
            if (s.Phase == GamePhase.FaceDownRun)
            {
                if (RunAceOffer().HasValue) { statusText.text = ""; return; } // the pop-up asks, once
                PlaySource runFrom = s.Players[localPlayer].ActiveSource;
                statusText.text = runFrom == PlaySource.Hand ? Loc.F("You drew {0}! Play it to keep the run going, or END TURN", OneOf(s.RunRank))
                    : runFrom == PlaySource.FaceUp ? Loc.F("Keep going? Play {0} from your face-up cards, or END TURN", RunCards(s.RunRank))
                    : Loc.F("Keep going: turn over another face-down card ({0} plays)", RunCards(s.RunRank, false));
                // A pop-up the first moment it happens, so a matching card straight off the deck is never missed.
                if (runFrom != PlaySource.FaceDown && runAlertTurn != s.TurnNumber)
                {
                    runAlertTurn = s.TurnNumber;
                    Toast(runFrom == PlaySource.Hand ? Loc.F("You drew {0}! Play it too to keep the run going.", OneOf(s.RunRank))
                        : Loc.T("Your face-up cards can keep the run going! Tap them to play them too."));
                    AudioManager.Play(Sfx.Select, 0.8f);
                }
                return;
            }

            PlayerState me = s.Players[localPlayer];
            string need = Loc.T(Game.Requirement());
            if (MustTakeFaceUp)
            {
                Rank? taking = FindSelectedRank();
                turnNeed = taking.HasValue ? Loc.F("Taking the {0} with the pile", Card.RankToLabel(taking.Value)) : Loc.T("Nothing fits: choose a card to take");
            }
            else if (Game.MustPickUp(localPlayer)) turnNeed = Loc.T("Nothing you can play");
            else if (selected.Count > 0) statusText.text = ""; // PLAY is there instead
            else if (me.ActiveSource == PlaySource.FaceDown) turnNeed = Loc.T("Tap a face-down card");
            else if (me.ActiveSource == PlaySource.FaceUp) turnNeed = Loc.F("Play a face-up card ({0})", need);
            else turnNeed = Loc.F("Play {0}", need);
        }

        private void Toast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            message = Loc.T(message); // rule messages come from the engine in English
            toastMessage = message;
            toastUntil = Time.unscaledTime + 2.5f;
            nextStatusAt = 0f;
        }

        // Animations

        private IEnumerator DealThenPlay(IReadOnlyList<GameEvent> startEvents)
        {
            busy = true;
            GameState s = Game.State;
            IReadOnlyList<SeatView> seats = table.Seats;

            // Empty table, full deck.
            foreach (var seat in seats)
            {
                for (int k = 0; k < seat.FaceDownCards.Length; k++) seat.SetFaceDownSlot(k, false);
                for (int k = 0; k < HouseRules.TableCards; k++) seat.SetFaceUpSlot(k, null);
                seat.SetHandCount(0);
                seat.SetTurn(false);
                seat.SetFinished(0);
            }
            table.SetDeckCount(shownDeck);
            table.SetDiscardPile(shownPile);
            table.SetEffect(null);
            table.SetDirection(s.Direction);
            hand.Show(new List<Card>(), null, null, false);
            HidePrompts();
            while (!picturesReady) yield return null;

            // Quick rounds (nine, usually): face-down, face-up, then hand cards.
            int ups = Game.Rules.FaceDownCards, hands = ups + 3; // the rounds where the face-up and the hand cards start
            for (int r = 0; r < hands + (isDuel ? Game.Rules.DuelHand : Game.Rules.HandCards); r++)
            {
                int round = r;   // copy: the lambdas below run later, after the loop has moved on
                int k = round < ups ? round : (round - ups) % 3;
                if (isDuel && round >= ups && round < hands) continue; // no face-up cards
                for (int i = 0; i < seats.Count; i++)
                {
                    PlayerState p = s.Players[i];
                    SeatView seat = SeatFor(i);
                    Transform target = round < ups ? seat.FaceDownCards[k].transform
                        : round < hands ? seat.FaceUpCards[k].transform
                        : (i == localPlayer ? table.HandRoot : seat.transform);
                    shownDeck--;
                    StartCoroutine(FlyCard(null, table.DeckPoint, table.ToLocal(target), table.PileCardScale, ScaleOf(target), 0.22f, () =>
                    {
                        if (round < ups) seat.SetFaceDownSlot(k, true);
                        else if (round < hands) seat.SetFaceUpSlot(k, p.FaceUp[k]);
                        else seat.SetHandCount(round - hands + 1);
                    }));
                }
                table.SetDeckCount(shownDeck);
                if (GameSettings.AnimationScale > 0f) AudioManager.Play(Sfx.CardDraw, 0.5f);
                yield return Tween.Wait(Tween.Scaled(0.09f));
            }
            yield return Tween.Wait(Tween.Scaled(0.3f));

            shownDeck = s.DrawPile.Count;
            yield return PlayEvents(startEvents);
        }

        private IEnumerator PlayEvents(IReadOnlyList<GameEvent> events)
        {
            busy = true;

            // Capture where played cards start BEFORE the views refresh.
            var origins = new Dictionary<int, (Vector2 pos, float scale)>();
            foreach (var e in events)
            {
                if (e.Type != GameEventType.CardsPlayed && e.Type != GameEventType.FaceDownRevealed) continue;
                for (int i = 0; i < e.Cards.Count; i++)
                    origins[e.Cards[i].Id] = SourcePoint(e, i);
            }

            var onPile = new HashSet<int>();
            NoteArrivals(events);
            RefreshAll();

            for (int i = 0; i < events.Count; i++)
            {
                GameEvent e = events[i];
                yield return AnimateEvent(e, origins, onPile);
                // A face-down card that couldn't be played: show it big so everyone knows who picked it up.
                if (e.Type == GameEventType.FaceDownRevealed && i + 1 < events.Count && events[i + 1].Player == e.Player
                    && (events[i + 1].Type == GameEventType.PileCollected || events[i + 1].Type == GameEventType.FaceDownTaken))
                    yield return ShowMissedFlip(e);
            }

            arriving.Clear(); // anything still in the air has landed now
            pendingCards.Clear();
            // Make sure the table shows exactly the real state now the animations are done.
            shownPile.Clear();
            shownPile.AddRange(Game.State.Discard);
            shownDeck = Game.State.DrawPile.Count;

            busy = false;
            RefreshAll();

            if (Game.State.Phase != GamePhase.GameOver && Game.State.ActingPlayer == localPlayer && Game.State.Phase == GamePhase.Playing)
            {
                // Tell the player when they have no choice but to pick up.
                if (Game.MustPickUp(localPlayer)) AudioManager.Play(Sfx.YourTurn, 0.5f);
            }
        }

        private (Vector2 pos, float scale) SourcePoint(GameEvent e, int index)
        {
            SeatView seat = SeatFor(e.Player);
            if (e.Source == PlaySource.Hand)
            {
                if (e.Player == localPlayer)
                {
                    CardView v = hand.Find(e.Cards[index].Id);
                    if (v != null) return (table.ToLocal(v.transform), 1f);
                    return (table.HandCenter, 1f);
                }
                return (SeatPointFor(e.Player), ScaleOf(seat.transform) * SeatView.TableCardScale);
            }

            int slot = e.Slots.Count > index ? e.Slots[index] : 0;
            Transform t = e.Source == PlaySource.FaceUp ? seat.FaceUpCards[slot].transform : seat.FaceDownCards[slot].transform;
            return (table.ToLocal(t), ScaleOf(t));
        }

        private IEnumerator AnimateEvent(GameEvent e, Dictionary<int, (Vector2 pos, float scale)> origins, HashSet<int> onPile)
        {
            GameState s = Game.State;
            EventStarted?.Invoke(e);
            if (localPlayer >= 0 && !isDuel)
            {
                if (e.Type == GameEventType.GameStarted) { Progress.StartGame(); playCoins = new PlayCoins(); onlineCoins = IsNetworked ? OnlineCoinLevel() : (int?)null; }
                Progress.OnLocalEvent(e, localPlayer); // stats, achievements and daily challenges
                var paid = playCoins.OnEvent(e, localPlayer);
                if (paid != null && !isTutorial)
                    for (int i = 0; i < paid.Count; i++)
                        CoinBling.Pop(table.FxRoot, new Vector2(-330f, -128f + i * 50f), PlayCoins.CoinsFor(paid[i], CoinLevel), Loc.T(PlayCoins.NameOf(paid[i])));
            }
            cardLog?.Add(e, s, localPlayer); // the card log (single player and online alike)
            coach?.OnEvent(e);
            if (table.World != null)
            {
                if (e.Type == GameEventType.TurnChanged) table.World.LookAt(SeatPointFor(e.Player));
                if (e.Type == GameEventType.PileBurned || e.Type == GameEventType.PlayerFinished) table.World.Stir();
            }
            MaybeBotReaction(e);
            FacesReact(e);
            string who = e.Player >= 0 && e.Player < s.Players.Count ? s.Players[e.Player].Name : "";
            Vector2 centre = table.DiscardPoint + new Vector2(-120f, 226f); // above the line saying which way play goes, below the top seats

            switch (e.Type)
            {
                case GameEventType.FaceDownRevealed:
                {
                    Card card = e.Cards[0];
                    var from = origins[card.Id];
                    AudioManager.Play(Sfx.Reveal);
                    yield return FlipCard(card, from.pos, from.scale);
                    yield return FlyCard(card, from.pos, table.DiscardPoint, from.scale, table.PileCardScale, 0.3f, null);
                    shownPile.Add(card);
                    onPile.Add(card.Id);
                    table.SetDiscardPile(shownPile);
                    break;
                }

                case GameEventType.CardsPlayed:
                {
                    var flights = new List<Coroutine>();
                    Color light = TableFx.Palette(FxOf(e.Player)).edge; // the light behind the cards matches the player's burn style
                    for (int i = 0; i < e.Cards.Count; i++)
                    {
                        Card card = e.Cards[i];
                        if (onPile.Contains(card.Id)) continue;
                        (Vector2 pos, float scale) from = origins.TryGetValue(card.Id, out var o) ? o : (SeatPointFor(e.Player), 0.5f);
                        flights.Add(StartCoroutine(FlyCard(card, from.pos, table.DiscardPoint, from.scale, table.PileCardScale, 0.3f, () =>
                        {
                            shownPile.Add(card);
                            table.SetDiscardPile(shownPile);
                            table.BumpPile();
                        }, light)));
                        AudioManager.Play(Sfx.CardPlay);
                        yield return Tween.Wait(Tween.Scaled(0.08f));
                    }
                    foreach (var f in flights) yield return f;
                    foreach (var c in e.Cards) if (!shownPile.Contains(c)) shownPile.Add(c);
                    table.SetDiscardPile(shownPile);
                    ShowCombo(e, light);
                    break;
                }

                case GameEventType.CardsDrawn:
                {
                    Vector2 to = e.Player == localPlayer ? table.HandCenter : SeatPointFor(e.Player);
                    float toScale = e.Player == localPlayer ? table.HandScale : 0.5f;
                    for (int i = 0; i < e.Cards.Count; i++)
                    {
                        shownDeck = Mathf.Max(0, shownDeck - 1);
                        table.SetDeckCount(shownDeck);
                        AudioManager.Play(Sfx.CardDraw, 0.6f);
                        Card drawn = e.Cards[i];
                        int drawer = e.Player;
                        StartCoroutine(FlyCard(null, table.DeckPoint, to, table.PileCardScale, toScale, 0.25f, () => Landed(drawer, drawn)));
                        yield return Tween.Wait(Tween.Scaled(0.07f));
                    }
                    yield return Tween.Wait(Tween.Scaled(0.2f));
                    AllLanded(e);
                    break;
                }

                case GameEventType.PileCollected:
                {
                    comboPlayer = -1;
                    Vector2 to = e.Player == localPlayer ? table.HandCenter : SeatPointFor(e.Player);
                    int n = e.Cards.Count;
                    bool byChoice = e.Count == 1; // Pick up any time: they could have played
                    string what = byChoice
                        ? (e.Player == localPlayer
                            ? (n == 1 ? Loc.T("You choose to pick up 1 card") : Loc.F("You choose to pick up {0} cards", n))
                            : (n == 1 ? Loc.F("{0} chooses to pick up 1 card", who) : Loc.F("{0} chooses to pick up {1} cards", who, n)))
                        : (e.Player == localPlayer
                            ? (n == 1 ? Loc.T("You pick up 1 card") : Loc.F("You pick up {0} cards", n))
                            : (n == 1 ? Loc.F("{0} picks up 1 card", who) : Loc.F("{0} picks up {1} cards", who, n)));
                    if (e.Player == localPlayer) Haptics.Buzz();
                    AudioManager.Play(Sfx.PickUp);
                    table.Announce(what, byChoice ? UIKit.Gold : new Color(1f, 0.75f, 0.6f), centre, 52f); // a tactical pick-up shows in gold

                    // Cards peel off the pile one after another so the size of the pick-up is obvious.
                    int shown = Mathf.Min(10, shownPile.Count);
                    for (int i = 0; i < shown; i++)
                    {
                        Card c = shownPile[shownPile.Count - 1];
                        shownPile.RemoveAt(shownPile.Count - 1);
                        table.SetDiscardPile(shownPile);
                        int picker = e.Player;
                        StartCoroutine(FlyCard(c, table.DiscardPoint, to, table.PileCardScale, 0.5f, 0.4f, () => Landed(picker, c)));
                        yield return Tween.Wait(Tween.Scaled(0.06f));
                    }
                    shownPile.Clear();
                    table.SetDiscardPile(shownPile);
                    yield return Tween.Wait(Tween.Scaled(0.45f));
                    AllLanded(e); // the rest of a big pile arrives together

                    // Give everyone a moment to take it in before the computer plays on.
                    if (!AutoPlayHarness.Active)
                    {
                        pauseUntil = Time.unscaledTime + GameSettings.PickUpPauseSeconds / Tween.SpeedMultiplier;
                        noticeMessage = Loc.F("{0}. Take a moment...", what);
                        noticeUntil = pauseUntil;
                    }
                    break;
                }

                case GameEventType.PileBurned:
                {
                    // The top cards of the pile spread out and burn away; the rest just vanish.
                    var burning = shownPile.Skip(Mathf.Max(0, shownPile.Count - 6)).ToList();
                    shownPile.Clear();
                    table.SetDiscardPile(shownPile);
                    Haptics.Buzz();
                    FxStyle burnStyle = FxOf(e.Player); // everyone burns in their own style
                    AudioManager.Play(Sfx.Burn, TableFx.BurnVolume(burnStyle));
                    fx.BurnFlare(table.DiscardPoint); // every burn, in any style: a fiery flash so it's unmistakable
                    if (aceBurning)
                    {
                        // An Ace used as a burn gets a bigger burst and a heavier buzz (no words over the burn).
                        aceBurning = false;
                        fx.AceBurnBurst(table.DiscardPoint, burnStyle);
                        AudioManager.Play(Sfx.Burn, 0.6f);
                        Haptics.Buzz();
                    }
                    else if (IsFourOfAKind(e.Cards)) table.Announce("FOUR OF A KIND!", UIKit.Gold, centre, 72f);
                    else if (burnStyle == FxStyle.Water) table.Announce("CHOMP!", new Color(0.6f, 0.9f, 1f), centre, 84f);
                    else if (burnStyle == FxStyle.Rift) table.Announce("TORN APART!", new Color(0.78f, 0.55f, 1f), centre, 84f);
                    else if (burnStyle == FxStyle.Eyes) table.Announce("SEEN!", new Color(1f, 0.3f, 0.3f), centre, 84f);
                    else if (burnStyle == FxStyle.Snow) table.Announce("SNOWSTORM!", new Color(0.85f, 0.95f, 1f), centre, 84f);
                    else if (burnStyle == FxStyle.Bats) table.Announce("BATS!", new Color(1f, 0.6f, 0.2f), centre, 84f);
                    else if (StrikeBurnWord(burnStyle, out string word, out Color wordColour)) table.Announce(word, wordColour, centre, 84f);
                    else table.Announce("BURN!", new Color(1f, 0.5f, 0.12f), centre, 116f);
                    yield return fx.Burn(burning, table.DiscardPoint, table.PileCardScale, burnStyle);
                    break;
                }

                case GameEventType.SkipResponseNeeded:
                    // An 8 is heading for someone who could pass it on.
                    if (e.Player == localPlayer)
                    {
                        table.Announce("PASS IT ON?", new Color(0.6f, 0.85f, 1f), centre, 72f);
                        AudioManager.Play(Sfx.YourTurn, 0.6f);
                        Haptics.Buzz();
                    }
                    yield return Tween.Wait(Tween.Scaled(0.3f));
                    break;

                case GameEventType.SkipPassedOn:
                    AudioManager.Play(Sfx.Skip);
                    table.Announce(Loc.F("PASSED ON! SKIP x{0}", e.Count), new Color(0.45f, 0.95f, 1f), centre, 70f);
                    fx.Ripple(table.DiscardPoint, new Color(0.5f, 0.9f, 1f, 0.9f));
                    fx.Ripple(table.DiscardPoint, new Color(0.5f, 0.9f, 1f, 0.6f), 0.12f);
                    yield return Tween.Wait(Tween.Scaled(0.6f));
                    break;

                case GameEventType.PlayersSkipped:
                {
                    AudioManager.Play(Sfx.Skip);
                    if (e.Players.Contains(localPlayer)) Haptics.Buzz();
                    table.Announce(e.Count > 1 ? Loc.F("SKIP x{0}", e.Count) : "SKIP", new Color(0.6f, 0.85f, 1f), centre, 72f);
                    float delay = 0f;
                    foreach (int p in e.Players)
                    {
                        fx.SkipIcon(SeatPointFor(p), delay);
                        delay += 0.18f;
                    }
                    yield return Tween.Wait(Tween.Scaled(0.6f) + delay * GameSettings.AnimationScale);
                    break;
                }

                case GameEventType.DirectionReversed:
                    AudioManager.Play(Sfx.Reverse);
                    table.Announce(e.Count % 2 == 1 ? "REVERSE" : "DOUBLE REVERSE", new Color(0.85f, 0.7f, 1f), centre, 72f);
                    table.SetDirection(e.Direction);
                    ring.SetDirection(e.Direction, true);
                    fx.Ripple(table.DiscardPoint, new Color(0.8f, 0.65f, 1f, 0.9f));
                    yield return Tween.Wait(Tween.Scaled(0.8f));
                    break;

                case GameEventType.Reset:
                    AudioManager.Play(Sfx.Reset);
                    table.Announce("RESET", new Color(0.65f, 1f, 0.7f), centre, 72f);
                    fx.Ripple(table.DiscardPoint, new Color(0.6f, 1f, 0.7f, 0.9f));
                    fx.Ripple(table.DiscardPoint, new Color(0.6f, 1f, 0.7f, 0.6f), 0.15f);
                    yield return Tween.Wait(Tween.Scaled(0.5f));
                    break;

                case GameEventType.SevenDeclared:
                    table.Announce(e.Call == SevenCall.Higher ? "HIGHER than 7" : "LOWER than 7", UIKit.Gold, centre, 64f);
                    fx.SevenArrow(table.DiscardPoint, e.Call == SevenCall.Higher);
                    AudioManager.Play(Sfx.Skip, 0.5f);
                    yield return Tween.Wait(Tween.Scaled(0.8f));
                    break;

                case GameEventType.AceChosen:
                    aceBurning = e.Burn; // the burn that follows gets the big Ace version
                    if (!e.Burn)
                    {
                        table.Announce(Loc.F("ACE = {0}", Loc.T(RankName(e.AceValue))), UIKit.Gold, centre, 64f);
                        fx.Ripple(table.DiscardPoint, new Color(1f, 0.85f, 0.4f, 0.8f));
                        yield return Tween.Wait(Tween.Scaled(0.5f));
                    }
                    break;

                case GameEventType.PlayerFinished:
                {
                    if (e.Position == 1)
                    {
                        // The winner gets the big sweep-across banner (it plays its own sound) and their celebration.
                        fx.Celebrate(SeatPointFor(e.Player) + new Vector2(0f, 40f), CelebrationOf(e.Player));
                        RefreshAll();
                        yield return LastCardBanner.PlayWin(hudRoot, s.Players[e.Player].Name, e.Player == localPlayer,
                            CelebrationOf(e.Player) == CelebrationStyle.Melody && GameSettings.AnimationScale > 0f, // the melody is the win sound
                            CelebrationOf(e.Player) == CelebrationStyle.TakeFlight && GameSettings.AnimationScale > 0f, CharacterAt(e.Player)?.Picture);
                        if (e.Player == localPlayer) finishSeen = true;
                        break;
                    }
                    bool last = e.Position == s.Players.Count;
                    if (last)
                    {
                        // The Shedhead gets the big banner too (it plays its own sound).
                        RefreshAll();
                        yield return LastCardBanner.PlayShedhead(hudRoot, s.Players[e.Player].Name, e.Player == localPlayer, CharacterAt(e.Player)?.Picture);
                        break;
                    }
                    string text = e.Player == localPlayer
                        ? (last ? Loc.T("You're the Shedhead!") : Loc.F("You finish {0}!", Loc.Ordinal(e.Position)))
                        : (last ? Loc.F("{0} is the Shedhead!", who) : Loc.F("{0} finishes {1}!", who, Loc.Ordinal(e.Position)));
                    table.Announce(text, UIKit.Gold, table.DiscardPoint + new Vector2(-120f, -10f), 56f);
                    if (e.Player == localPlayer) AudioManager.Play(Sfx.Win, 0.8f);
                    RefreshAll();
                    yield return Tween.Wait(Mathf.Max(0.4f, Tween.Scaled(0.9f)));
                    if (e.Player == localPlayer) finishSeen = true;
                    break;
                }

                case GameEventType.FaceUpTaken:
                {
                    // The chosen face-up card flies into the hand, just before the pile follows it.
                    Card card = e.Cards[0];
                    int slot = e.Slots.Count > 0 ? e.Slots[0] : 0;
                    SeatView seat = SeatFor(e.Player);
                    Transform from = seat.FaceUpCards[slot].transform;
                    Vector2 to = e.Player == localPlayer ? table.HandCenter : SeatPointFor(e.Player);
                    float toScale = e.Player == localPlayer ? table.HandScale : ScaleOf(seat.transform) * SeatView.TableCardScale;
                    AudioManager.Play(Sfx.CardDraw, 0.7f);
                    yield return FlyCard(card, table.ToLocal(from), to, ScaleOf(from), toScale, 0.3f, () => Landed(e.Player, card));
                    AllLanded(e);
                    break;
                }

                case GameEventType.FaceDownTaken:
                {
                    // Face-down run: the card just turned over doesn't match, so it goes from the pile into the hand.
                    Card card = e.Cards[0];
                    shownPile.Remove(card);
                    onPile.Remove(card.Id);
                    table.SetDiscardPile(shownPile);
                    Vector2 to = e.Player == localPlayer ? table.HandCenter : SeatPointFor(e.Player);
                    float toScale = e.Player == localPlayer ? table.HandScale : 0.5f;
                    AudioManager.Play(Sfx.CardDraw, 0.7f);
                    yield return FlyCard(card, table.DiscardPoint, to, table.PileCardScale, toScale, 0.3f, () => Landed(e.Player, card));
                    AllLanded(e);
                    break;
                }

                case GameEventType.CardsSwapped:
                    // The table already shows the swapped cards; a little sound and pause sells it.
                    AudioManager.Play(Sfx.CardDraw, 0.6f);
                    yield return Tween.Wait(Mathf.Max(0.05f, Tween.Scaled(0.15f)));
                    break;

                case GameEventType.PlayerReady:
                    if (e.Player != localPlayer && Game.State.Phase == GamePhase.Swapping)
                    {
                        noticeMessage = Loc.F("{0} is ready", who);
                        noticeUntil = Time.unscaledTime + 1.5f;
                    }
                    break;

                case GameEventType.TurnTimedOut:
                    // Multiplayer turn timer: the pick-up (or the move made for them) follows.
                    AudioManager.Play(Sfx.Skip, 0.7f);
                    table.Announce("TIME'S UP!", new Color(1f, 0.45f, 0.4f), new Vector2(0f, table.DiscardPoint.y), 80f);
                    if (e.Player == localPlayer) Toast("You ran out of time");
                    else { noticeMessage = Loc.F("{0} ran out of time", who); noticeUntil = Time.unscaledTime + 2.5f; }
                    yield return Tween.Wait(Mathf.Max(0.4f, Tween.Scaled(0.7f)));
                    break;

                case GameEventType.TurnChanged:
                    if (passedFrom >= 0 && passedFrom != e.Player && s.Phase == GamePhase.Playing)
                        fx.PassTurn(TurnPoint(passedFrom), TurnPoint(e.Player), new Color(1f, 0.82f, 0.36f));
                    passedFrom = e.Player;
                    if (e.Player == localPlayer) hand.Wave = true;
                    if (e.Player == localPlayer && s.Phase == GamePhase.Playing && Game.State.Current == localPlayer)
                    {
                        AudioManager.Play(Sfx.YourTurn, 0.6f);
                        Haptics.Buzz();
                    }
                    break;

                case GameEventType.GameOver:
                    if (net != null) net.MatchOver = true; // a dropped connection now just ends things
                    RefreshAll();
                    yield return Tween.Wait(Mathf.Max(0.5f, Tween.Scaled(1.2f)));
                    ShowResults();
                    GameFinished?.Invoke(Game);
                    break;
            }
        }

        private readonly Stack<CardView> flyingSpare = new Stack<CardView>(); // cards that have landed, ready to fly again

        private CardView TakeFlyingCard()
        {
            CardView view = null;
            while (view == null && flyingSpare.Count > 0) view = flyingSpare.Pop(); // ones cleared by a restart are gone
            if (view == null) view = CardFactory.Spawn(table.CardPrefab, table.CardTheme, table.FxRoot);
            view.SetInteractable(false);
            view.gameObject.SetActive(true);
            view.transform.SetAsLastSibling();
            return view;
        }

        // Your go starts and ends at your hand; everyone else's at their seat.
        private Vector2 TurnPoint(int player) => player == localPlayer ? table.HandCenter : SeatPointFor(player);

        // Sparks and call-outs for pairs, threes and goes in a row. Just for show.
        private void ShowCombo(GameEvent e, Color light)
        {
            fx.Land(table.DiscardPoint, light, e.Cards.Count);
            combo = e.Player == comboPlayer ? combo + 1 : 1;
            comboPlayer = e.Player;
            string words = combo >= 2 ? Loc.F("COMBO x{0}", combo) : e.Cards.Count == 2 ? "PAIR!" : e.Cards.Count == 3 ? "TRIPLE!" : null;
            if (words == null || Tween.SpeedMultiplier > 1.5f) return; // not at x2 or x4 (normal speed is 1.25)
            fx.Tag(combo >= 2 ? words.Replace(" x", "\nx") : Loc.T(words), table.DiscardPoint + new Vector2(236f, combo >= 2 ? 128f : 104f), combo >= 2 ? combo : e.Cards.Count - 1);
            if (e.Player == localPlayer) AudioManager.PlayCoin(combo * 2 + e.Cards.Count, 0.6f);
        }

        private IEnumerator FlyCard(Card? card, Vector2 from, Vector2 to, float fromScale, float toScale, float seconds, Action onArrive, Color? light = null)
        {
            float duration = Tween.Scaled(seconds);
            if (duration <= 0f)
            {
                onArrive?.Invoke();
                yield break;
            }

            CardView view = TakeFlyingCard();
            if (card.HasValue) view.ShowCard(card.Value, true);
            else view.ShowBack();

            var rt = (RectTransform)view.transform;
            // A thrown card curves, lifts and tilts, with a trail of light behind it when it's played.
            Vector2 way = to - from, side = new Vector2(-way.y, way.x).normalized * Mathf.Min(90f, way.magnitude * 0.14f) * (way.x > 0f ? 1f : -1f);
            float tilt = Mathf.Clamp(-way.x * 0.03f, -22f, 22f), end = light.HasValue ? 0f : UnityEngine.Random.Range(-12f, 12f), rise = light.HasValue ? 0.22f : 0.1f;
            Transform tail = view.transform.Find("Comet");
            if (tail == null)
            {
                var made = UIBuild.Image("Comet", view.transform, FxSprites.Dot, Color.clear, Vector2.one, Vector2.zero);
                made.raycastTarget = false;
                tail = made.transform;
                tail.SetAsFirstSibling();
            }
            var comet = tail.GetComponent<Image>();
            comet.enabled = light.HasValue;
            Vector2 last = from;
            yield return Tween.Run(duration, t =>
            {
                if (view == null) return;
                float up = Mathf.Sin(t * Mathf.PI);
                Vector2 at = Vector2.LerpUnclamped(from, to, t) + side * up;
                rt.anchoredPosition = at;
                rt.localScale = Vector3.one * (Mathf.LerpUnclamped(fromScale, toScale, t) * (1f + rise * up));
                rt.localEulerAngles = new Vector3(0f, 0f, tilt * up + end * t);
                if (!light.HasValue) return;
                Vector2 moved = at - last;
                last = at;
                if (moved.sqrMagnitude < 0.01f) return;
                float length = Mathf.Min(520f, 220f + moved.magnitude * 9f);
                comet.rectTransform.sizeDelta = new Vector2(length, 230f);
                comet.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(moved.y, moved.x) * Mathf.Rad2Deg - rt.localEulerAngles.z);
                comet.rectTransform.anchoredPosition = Quaternion.Euler(0f, 0f, -rt.localEulerAngles.z) * (-moved.normalized * length * 0.3f);
                Color c = light.Value;
                comet.color = new Color(c.r, c.g, c.b, 0.8f * Mathf.Clamp01((1f - t) * 4f));
            });
            if (view != null) { view.gameObject.SetActive(false); flyingSpare.Push(view); }
            onArrive?.Invoke();
        }

        private IEnumerator FlipCard(Card card, Vector2 at, float scale)
        {
            float half = Tween.Scaled(0.12f);
            if (half <= 0f) yield break;

            CardView view = CardFactory.Spawn(table.CardPrefab, table.CardTheme, table.FxRoot);
            view.SetInteractable(false);
            view.ShowBack();
            var rt = (RectTransform)view.transform;
            rt.anchoredPosition = at;
            float big = Mathf.Max(scale * 1.3f, 0.7f);

            yield return Tween.Run(half, t => rt.localScale = new Vector3(Mathf.Lerp(scale, big, t) * (1f - t), Mathf.Lerp(scale, big, t), 1f));
            view.ShowCard(card, true);
            yield return Tween.Run(half, t => rt.localScale = new Vector3(big * t, big, 1f));
            yield return Tween.Wait(Tween.Scaled(0.25f));
            Destroy(view.gameObject);
        }

        // A face-down card turned over that can't be played: it rises off the pile, big, with a label.
        private IEnumerator ShowMissedFlip(GameEvent e)
        {
            Card card = e.Cards[0];
            float hold = AutoPlayHarness.Active ? 0.6f : GameSettings.PickUpPauseSeconds * 0.75f / Tween.SpeedMultiplier;
            float move = Tween.Scaled(0.18f);
            if (move <= 0f) yield break;

            Vector2 from = table.DiscardPoint;
            Vector2 at = table.DiscardPoint + new Vector2(0f, 10f);
            float big = table.PileCardScale * 1.35f;

            CardView view = CardFactory.Spawn(table.CardPrefab, table.CardTheme, table.FxRoot);
            view.SetInteractable(false);
            view.ShowCard(card, true);
            var rt = (RectTransform)view.transform;

            string label = e.Player == localPlayer
                ? Loc.F("You turned over a {0}!", Card.RankToLabel(card.Rank))
                : Loc.F("{0} turned over a {1}!", Game.State.Players[e.Player].Name, Card.RankToLabel(card.Rank));
            table.Announce(label, new Color(1f, 0.75f, 0.6f), table.DiscardPoint + new Vector2(0f, 165f), 42f);
            AudioManager.Play(Sfx.Select, 0.6f);

            yield return Tween.Move(rt, from, at, move, table.PileCardScale, big, 0f, 0f);
            MissedFlipShown?.Invoke(e);
            float end = Time.unscaledTime + hold;
            while (Time.unscaledTime < end)
            {
                // A gentle pulse so the eye goes to it.
                float pulse = 1f + 0.03f * Mathf.Sin((end - Time.unscaledTime) * 9f);
                rt.localScale = new Vector3(big * pulse, big * pulse, 1f);
                yield return null;
            }
            yield return Tween.Move(rt, at, from, move, big, table.PileCardScale, 0f, 0f);
            Destroy(view.gameObject);
        }

        private static string RankName(Rank rank)
        {
            switch (rank)
            {
                case Rank.Jack: return "JACK";
                case Rank.Queen: return "QUEEN";
                case Rank.King: return "KING";
                case Rank.Ace: return "ACE";
                default: return ((int)rank).ToString();
            }
        }

        private float ScaleOf(Transform t) => t.lossyScale.x / Mathf.Max(0.0001f, table.transform.lossyScale.x);

        // HUD

        private const string RunAceQuestion = "You picked up an Ace. Keep it for later, or play it now to carry on?";
        private const string RunThreeQuestion = "You picked up a 3. Keep it for later, or play it now to carry on?";

        private void BuildHud()
        {
            // Buttons and prompts that belong to the table area (fixed 1920x1080 space).
            tableHud = UIBuild.Stretch("GameHud", table.transform);

            actionCorner = UIBuild.Stretch("ActionCorner", tableHud);
            statusText = UIKit.Label(actionCorner, "", 31f, new Vector2(430f, 96f), new Vector2(733f, -346f), TextAlignmentOptions.Center, null, true);
            statusText.textWrappingMode = TextWrappingModes.Normal;
            TextBacking.Add(statusText);
            turnCall = TurnCall.Create(actionCorner, new Vector2(737f, -400f));

            playButton = UIKit.Button(actionCorner, "PLAY", new Vector2(344f, 108f), new Vector2(737f, -464f), OnPlayPressed, true, 42f);
            pickUpButton = UIKit.Button(actionCorner, "PICK UP PILE", new Vector2(250f, 66f), new Vector2(737f, -494f), OnPickUpPressed, false, 28f);
            pickUpButton.targetGraphic.raycastPadding = new Vector4(-24f, -14f, -24f, -10f); // small to look at, still easy to hit
            UIKit.SetButtonStyle(pickUpButton, false);
            ((Image)pickUpButton.targetGraphic).color = new Color(0.55f, 0.16f, 0.14f, 0.97f);
            endRunButton = UIKit.Button(actionCorner, "END TURN", new Vector2(344f, 108f), new Vector2(737f, -464f), OnEndRunPressed, true, 36f);
            endRunButton.gameObject.SetActive(false);
            // About to be skipped and holding an 8: play it, or take the skip.
            takeSkipButton = UIKit.Button(actionCorner, "TAKE THE SKIP", new Vector2(344f, 108f), new Vector2(737f, -464f), OnTakeSkipPressed, false, 36f);
            takeSkipButton.gameObject.SetActive(false);
            readyButton = UIKit.Button(actionCorner, "READY", new Vector2(344f, 108f), new Vector2(737f, -464f), OnReadyPressed, true, 36f);
            // The corner action button pops in and glows while it waits, so it's never missed.
            ActionButtonGlow.Add(playButton, new Color(1f, 0.82f, 0.35f));
            ActionButtonGlow.Add(endRunButton, new Color(1f, 0.82f, 0.35f));
            ActionButtonGlow.Add(pickUpButton, new Color(1f, 0.42f, 0.3f));
            ActionButtonGlow.Add(takeSkipButton, new Color(0.55f, 0.85f, 1f));

            sevenPanel = BuildChoice("You played a 7. The next player must play...", "HIGHER", () => OnSevenCall(SevenCall.Higher),
                "LOWER", () => OnSevenCall(SevenCall.Lower));
            aceRunPanel = BuildChoice(RunAceQuestion,
                "KEEP IT", OnKeepRunAce, "PLAY IT", OnPlayRunAce, true);
            threeRunPanel = BuildChoice(RunThreeQuestion,
                "KEEP IT", OnKeepRunAce, "PLAY IT", OnPlayRunAce, true);
            var ace = UIKit.Panel(tableHud, new Vector2(1000f, 320f), new Vector2(0f, 20f));
            ace.rectTransform.localScale = Vector3.one * 1.12f;
            aceTitle = UIKit.Label(ace.transform, "", 28f, new Vector2(940f, 50f),
                new Vector2(0f, 115f), TextAlignmentOptions.Center, UIKit.Text, true);
            aceButtons = UIBuild.Stretch("AceButtons", ace.transform);
            acePanel = ace.gameObject;
            acePanel.SetActive(false);

            // Tap the pile (or the button beside it) to look through it.
            var pileTap = UIBuild.Image("PileTap", tableHud, null, new Color(0f, 0f, 0f, 0f),
                new Vector2(CardView.Width, CardView.Height) * table.PileCardScale + new Vector2(20f, 20f), table.DiscardPoint);
            pileTap.raycastTarget = true;
            pileTap.gameObject.AddComponent<Button>().onClick.AddListener(OpenPileViewer);
            viewPileHome = table.DiscardPoint + new Vector2(CardView.Width * 0.5f * table.PileCardScale + 104f, 0f);
            viewPileButton = (RectTransform)UIKit.Button(tableHud, "View pile", new Vector2(154f, 68f), viewPileHome, OpenPileViewer, false, 26f).transform;
            // In the corner with the other action buttons; people missed the small one by the pile.
            pickUpChoiceButton = UIKit.Button(actionCorner, "Pick up pile", new Vector2(250f, 66f), new Vector2(737f, -494f), OnPickUpByChoicePressed, false, 28f);
            pickUpChoiceButton.targetGraphic.raycastPadding = new Vector4(-24f, -14f, -24f, -10f);
            ((Image)pickUpChoiceButton.targetGraphic).color = new Color(0.5f, 0.17f, 0.13f, 0.95f);
            pickUpChoiceButton.gameObject.SetActive(false);
            // These sit over the pile, so keep them on top or their buttons don't get the tap.
            sevenPanel.transform.SetAsLastSibling();
            acePanel.transform.SetAsLastSibling();
            aceRunPanel.transform.SetAsLastSibling();
            threeRunPanel.transform.SetAsLastSibling();

            // The card log: a "Log" button at the bottom left (Settings > Display can switch it off).
            cardLog = CardLog.Attach(hudRoot);

            // Menu button + pause menu live in the safe-area HUD.
            UIKit.CornerButton(hudRoot, "Menu", Vector2.one, new Vector2(-80f, -44f), TogglePause);

            // Speed-up stopwatch, top left (single player only): a plain black stopwatch.
            Color ink = new Color(0.07f, 0.07f, 0.08f), paper = new Color(0.96f, 0.96f, 0.94f);
            var watch = UIBuild.Image("Speed", hudRoot, UIKit.CircleSprite, ink, new Vector2(84f, 84f), Vector2.zero);
            watch.raycastTarget = true;
            var srt = watch.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0f, 1f);
            srt.anchoredPosition = new Vector2(76f, -86f);
            speedButton = watch.gameObject.AddComponent<Button>();
            speedButton.targetGraphic = watch;
            watch.gameObject.AddComponent<ButtonBounce>();
            speedButton.onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); CycleSpeed(); });
            // The winder on top (stem and cap) and the little button at the side, behind the case.
            var stem = UIBuild.Image("Stem", srt, null, ink, new Vector2(10f, 14f), new Vector2(0f, 46f));
            var cap = UIBuild.Image("Cap", srt, null, ink, new Vector2(26f, 9f), new Vector2(0f, 55f));
            var side = UIBuild.Image("Side", srt, null, ink, new Vector2(12f, 10f), new Vector2(32f, 32f));
            side.rectTransform.localEulerAngles = new Vector3(0f, 0f, -45f);
            foreach (var part in new[] { side, cap, stem }) { part.raycastTarget = false; part.transform.SetAsFirstSibling(); }
            UIBuild.Image("Face", srt, UIKit.CircleSprite, paper, new Vector2(68f, 68f), Vector2.zero).raycastTarget = false;
            for (int t = 0; t < 4; t++)
            {
                var tick = UIBuild.Image("Tick", srt, null, ink, new Vector2(3f, 9f), Vector2.zero);
                tick.raycastTarget = false;
                tick.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f * t);
                float ang = t * 90f * Mathf.Deg2Rad;
                tick.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * 27f;
            }
            var handPivot = UIBuild.Rect("Hand", srt, new Vector2(68f, 68f), Vector2.zero);
            UIBuild.Image("Needle", handPivot, null, ink, new Vector2(4f, 26f), new Vector2(0f, 11f)).raycastTarget = false;
            speedHand = handPivot.gameObject.AddComponent<SpinAround>();
            UIBuild.Image("Pin", srt, UIKit.CircleSprite, ink, new Vector2(10f, 10f), Vector2.zero).raycastTarget = false;
            speedLabel = UIBuild.Text("SpeedText", srt, "x1", 32f, Color.white, new Vector2(90f, 44f), new Vector2(0f, -61f),
                TextAlignmentOptions.Center, UIKit.Font, true, false);
            UIBuild.Outline(speedLabel, 0.3f, new Color32(0, 0, 0, 220));
            speedButton.gameObject.SetActive(false);

            // Once you've finished: straight to the results. It has Hint's place, as there are no more hints by then.
            skipButton = UIKit.CornerButton(hudRoot, "Skip", Vector2.zero, new Vector2(GameSettings.ShowCardLog ? 392f : 236f, 44f), OnSkipPressed, true);
            skipButton.gameObject.SetActive(false);

            // Quick reactions, just under the Menu button.
            reactButton = UIKit.CornerButton(hudRoot, "React", Vector2.one, new Vector2(-80f, -116f), ToggleReactPanel);
            reactButton.gameObject.SetActive(false);

            // Always there: what every card does, on one screen.
            UIKit.CornerButton(hudRoot, "Help", Vector2.zero, new Vector2(GameSettings.ShowCardLog ? 236f : 80f, 44f), OpenHelp);

            // Which card powers and rules are on in this game.
            UIKit.CornerButton(hudRoot, "Rules", Vector2.zero, new Vector2(80f, 116f), OpenRules);

            // New players on their own: shows a good card to play.
            hintButton = UIKit.CornerButton(hudRoot, "Hint", Vector2.zero, new Vector2(GameSettings.ShowCardLog ? 392f : 236f, 44f), ShowHint, true); // after Help, as it comes and goes
            hintButton.gameObject.SetActive(false);

            pausePanel = UIKit.Layer(hudRoot, "PauseMenu", UIKit.Scrim).gameObject;
            Transform panel = UIKit.PopupPanel(pausePanel.transform, new Vector2(520f, 470f), 1.6f);
            UIKit.Label(panel, "Paused", 48f, new Vector2(480f, 70f), new Vector2(0f, 165f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Button(panel, "Resume", new Vector2(380f, 76f), new Vector2(0f, 65f), TogglePause, true);
            restartButton = UIKit.Button(panel, "Restart", new Vector2(380f, 76f), new Vector2(0f, -25f), StartNewGame);
            leaveButton = UIKit.Button(panel, "Main Menu", new Vector2(380f, 76f), new Vector2(0f, -115f), GoToMainMenu);
            pauseNote = UIKit.Label(panel, "", 24f, new Vector2(480f, 36f), new Vector2(0f, -180f), TextAlignmentOptions.Center, UIKit.Muted);
            pausePanel.SetActive(false);

            HidePrompts();
        }

        private TextMeshProUGUI pauseNote;

        // help for new players

        private Button hintButton;
        private RectTransform helpPanel;

        private bool WantsTips => (IsNetworked ? GameSettings.BeginnerHelp : GameSettings.Tips) && !isTutorial && localPlayer >= 0 && Game.State.Phase != GamePhase.GameOver
                                  && (!AutoPlayHarness.Active || AutoPlayHarness.BeginnerTest);

        private bool HintAvailable => GameSettings.BeginnerHelp && !IsNetworked && !busy && !paused && localPlayer >= 0 && selected.Count == 0 && resultsLayer == null
                                      && Game.State.Phase != GamePhase.GameOver && Game.State.Phase != GamePhase.Swapping && Game.State.ActingPlayer == localPlayer;

        // The quick guide over the table. Online the game carries on behind it.
        private void OpenHelp()
        {
            if (helpPanel != null) return;
            helpPanel = UIKit.Layer(hudRoot, "Help", UIKit.Scrim);
            helpPanel.SetAsLastSibling();
            Transform panel = UIKit.FullPanel(helpPanel, new Vector2(1540f, 900f));
            UIKit.Label(panel, "Quick guide", 50f, new Vector2(1100f, 70f), new Vector2(0f, 392f), TextAlignmentOptions.Center, UIKit.Gold, true);
            HelpSheet.Build(UIBuild.Rect("Guide", panel, HelpSheet.Size, new Vector2(0f, 20f)), Game?.Rules);
            UIKit.Button(panel, "Close", new Vector2(300f, 84f), new Vector2(-220f, -390f), CloseHelp, true);
            Button tips = null;
            tips = UIKit.Button(panel, TipsLabel, new Vector2(430f, 84f), new Vector2(180f, -390f), () =>
            {
                GameSettings.BeginnerHelp = !GameSettings.BeginnerHelp;
                GameSettings.Save();
                if (!GameSettings.BeginnerHelp && !isTutorial) { coach?.Dismiss(); coach = null; }
                UIKit.SetButtonLabel(tips, TipsLabel);
                if (Game != null) RefreshAll(); // the labels on your cards
            }, false, 29f);
        }

        // What's switched on and off in this game.
        private void OpenRules()
        {
            if (helpPanel != null || Game == null) return;
            WaveRules wave = isWave && Game.State.Phase != GamePhase.GameOver ? WaveRun.Current : null;
            helpPanel = RulesPanel.Open((RectTransform)hudRoot, cardTheme, Game.Rules, Game.State.Players.Count, wave, isDuel, CloseHelp);
        }

        private static string TipsLabel => GameSettings.BeginnerHelp ? "Beginner help: On" : "Beginner help: Off";

        private void CloseHelp()
        {
            if (helpPanel != null) Destroy(helpPanel.gameObject);
            helpPanel = null;
        }

        // Testing only: press the buttons.
        public bool WinPlaying => fx != null && fx.Celebrating;
        public void TestRules(bool open) { if (open) OpenRules(); else CloseHelp(); }
        public void TestHelp(bool open) { if (open) OpenHelp(); else CloseHelp(); }
        public bool TestHint() { if (!HintAvailable) return false; ShowHint(); return true; }

        // Picks out a good card (or says what to press) and why. You still make the move yourself.
        private void ShowHint()
        {
            if (!HintAvailable) return;
            BotMove move = BotBrain.Decide(Game, localPlayer, new System.Random(), BotLevel.Hard);
            string text;
            switch (move.Type)
            {
                case BotMoveType.PlayCards:
                    PlayerState me = Game.State.Players[localPlayer];
                    var mine = move.Source == PlaySource.Hand ? me.Hand : me.FaceUp.Where(c => c.HasValue).Select(c => c.Value).ToList();
                    var chosen = mine.Where(c => move.CardIds.Contains(c.Id)).ToList();
                    if (chosen.Count == 0) return;
                    selected.Clear();
                    selectedSource = move.Source;
                    foreach (var c in chosen) selected.Add(c.Id);
                    RefreshAll();
                    Rank main = chosen.Any(c => !IsWildInSet(c)) ? chosen.First(c => !IsWildInSet(c)).Rank : chosen[0].Rank;
                    text = Loc.F("Try the {0}: {1}", Card.RankToLabel(main), Loc.T(HintReason(main, chosen.Count, mine)));
                    break;
                case BotMoveType.PickUp:
                    text = Loc.T(Game.PickUpNeedsFaceUpChoice(localPlayer) ? "Nothing fits. Tap the face-up card you want to take, then press PICK UP PILE." : "Nothing fits. Press PICK UP PILE.");
                    break;
                case BotMoveType.PlayFaceDown: text = Loc.T("Tap any face-down card. It's pure luck!"); break;
                case BotMoveType.EndRun: text = Loc.T("Press END TURN."); break;
                case BotMoveType.DeclineSkip: text = Loc.T("Press TAKE THE SKIP."); break;
                case BotMoveType.DeclareSeven: text = Loc.T(move.Call == SevenCall.Higher ? "Press HIGHER." : "Press LOWER."); break;
                default: text = move.Burn ? Loc.T("Press BURN THE PILE.") : Loc.F("Choose {0}.", Card.RankToLabel(move.AceValue)); break;
            }
            AudioManager.Play(Sfx.Select, 0.7f);
            toastMessage = text;
            toastUntil = Time.unscaledTime + 7f;
            nextStatusAt = 0f;
            Debug.Log("[Hint] " + move.Type + ": " + text);
        }

        private string HintReason(Rank main, int count, List<Card> mine)
        {
            if (HelpSheet.PowerWord(main, Game.Rules) != null)
                switch (main)
                {
                    case Rank.Two: return "it resets the pile";
                    case Rank.Three: return "it copies the card under it";
                    case Rank.Seven: return "you pick higher or lower";
                    case Rank.Eight: return "the next player misses a turn";
                    case Rank.Ten: return "it burns the pile and you go again";
                    case Rank.Queen: return "it turns play around";
                    case Rank.Ace: return "it can be what you need";
                }
            if (count > 1) return "more cards gone in one go";
            bool lowest = !mine.Any(c => c.Rank < main && HelpSheet.PowerWord(c.Rank, Game.Rules) == null && CardCheck(c).Legal);
            return lowest ? "your lowest card that fits" : "a good one to lose now";
        }

        // pile viewer

        private RectTransform pileViewer;
        private bool viewingPile;

        // Shows every card in the discard pile (newest first) plus a count of each rank.
        private void OpenPileViewer()
        {
            if (pileViewer != null || Game == null) return;
            viewingPile = true;
            AudioManager.Play(Sfx.CardDraw, 0.6f);

            pileViewer = UIKit.Layer(hudRoot, "PileViewer", UIKit.Scrim);
            Transform panel = UIKit.FullPanel(pileViewer, new Vector2(1560f, 920f));
            int n = shownPile.Count;

            UIKit.Label(panel.transform, n == 0 ? Loc.T("The pile is empty") : n == 1 ? Loc.T("The pile: 1 card") : Loc.F("The pile: {0} cards", n),
                48f, new Vector2(1400f, 70f), new Vector2(0f, 392f), TextAlignmentOptions.Center, UIKit.Gold, true);

            string info = Loc.F("Burnt so far: {0}     Left in deck: {1}", Game.State.BurnedCount, shownDeck);
            if (n > 0)
            {
                Card top = shownPile[n - 1];
                string topText = Loc.F("Top card: {0}", Loc.T(RankName(top.Rank)).ToLowerInvariant());
                if (top.Rank == Rank.Ace && Game.State.AceValue.HasValue) topText += " " + Loc.F("(counts as {0})", Card.RankToLabel(Game.State.AceValue.Value));
                info = topText + "     " + Loc.F("Next card must be {0}", Loc.T(Game.Requirement())) + "     " + info;
            }
            UIKit.Label(panel.transform, info, 24f, new Vector2(1480f, 40f), new Vector2(0f, 340f), TextAlignmentOptions.Center, UIKit.Muted);

            if (n > 0)
            {
                // Scrollable grid of the pile, newest (top) card first.
                var view = UIBuild.Image("Cards", panel.transform, null, new Color(0f, 0f, 0f, 0.25f), new Vector2(1480f, 580f), new Vector2(0f, 20f));
                view.raycastTarget = true;
                view.gameObject.AddComponent<RectMask2D>();

                var content = UIBuild.Rect("Content", view.transform, Vector2.zero, Vector2.zero);
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.offsetMin = Vector2.zero;
                content.offsetMax = Vector2.zero;
                float big = n <= 20 ? 1.6f : n <= 36 ? 1.25f : 1f; // the fewer cards, the bigger they're shown
                var cellSize = new Vector2(84f, 118f) * big;
                var grid = content.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = cellSize;
                grid.spacing = new Vector2(8f, 12f);
                grid.padding = new RectOffset(20, 20, 18, 18);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = n <= 20 ? 10 : n <= 36 ? 12 : 15;
                grid.childAlignment = TextAnchor.UpperCenter;
                content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                for (int i = n - 1; i >= 0; i--)
                {
                    var cell = UIBuild.Rect("Cell", content, cellSize, Vector2.zero);
                    if (i == n - 1)
                        UIBuild.Image("TopGlow", cell, FxSprites.Dot, new Color(1f, 0.8f, 0.3f, 0.8f), new Vector2(150f, 190f) * big, Vector2.zero);
                    CardView card = CardFactory.Spawn(table.CardPrefab, table.CardTheme, cell);
                    card.SetInteractable(false);
                    card.ShowCard(shownPile[i], true);
                    ((RectTransform)card.transform).localScale = Vector3.one * 0.6f * big;
                }

                var scroll = view.gameObject.AddComponent<ScrollRect>();
                scroll.content = content;
                scroll.viewport = view.rectTransform;
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 40f;

                // How many of each rank are in the pile (useful for planning).
                var counts = shownPile.GroupBy(c => c.Rank).OrderByDescending(g => g.Key)
                    .Select(g => "<b>" + Card.RankToLabel(g.Key) + "</b> x" + g.Count());
                UIKit.Label(panel.transform, Loc.T("In the pile:") + "   " + string.Join("     ", counts), 28f, new Vector2(1480f, 50f),
                    new Vector2(0f, -310f), TextAlignmentOptions.Center, UIKit.Text);
            }

            UIKit.Button(panel.transform, "Close", new Vector2(320f, 84f), new Vector2(0f, -392f), ClosePileViewer, true);
        }

        public void TestOpenPileViewer() => OpenPileViewer();   // used by the automated test harness
        public void TestToggleCardLog() => cardLog?.TestToggle();

        // Testing only: leave for the main menu, as the Leave / Main menu buttons do.
        public void TestLeaveToMenu() => GoToMainMenu();
        public void TestPause() => TogglePause();
        public void TestClosePileViewer() => ClosePileViewer();

        private void ClosePileViewer()
        {
            if (pileViewer != null) Destroy(pileViewer.gameObject);
            pileViewer = null;
            viewingPile = false;
        }

        // One button per value the Ace may stand for, plus "Burn" when allowed.
        private void BuildAceButtons()
        {
            foreach (Transform child in aceButtons) Destroy(child.gameObject);

            List<Rank> values = Game.State.PendingAceValues;
            int n = values.Count;
            bool lowOnly = n > 0 && values.All(v => (int)v < 7);
            bool burnAllowed = Game.State.PendingAceBurnAllowed;
            var panelRt = (RectTransform)acePanel.transform;

            if (!burnAllowed)
            {
                // No burn (e.g. on a LOWER 7 with the house rule off): just the values.
                panelRt.sizeDelta = new Vector2(1000f, 320f);
                aceTitle.rectTransform.anchoredPosition = new Vector2(0f, 115f);
                aceTitle.text = Loc.T(lowOnly ? "Your Ace counts as... (LOWER than 7 was called)" : "Your Ace counts as... (it must match or beat the pile)");
                AceValueButtons(values, 20f, 86f, 36f);
                return;
            }

            // Most Aces are used to burn, so that's the big button; the values sit underneath.
            panelRt.sizeDelta = new Vector2(1000f, 420f);
            var glow = UIBuild.Image("BurnGlow", aceButtons, FxSprites.Dot, new Color(1f, 0.45f, 0.08f, 0.55f), new Vector2(820f, 230f), new Vector2(0f, 112f));
            glow.gameObject.AddComponent<Pulse>().Amount = 0.08f;
            var burn = UIKit.Button(aceButtons, "BURN THE PILE", new Vector2(640f, 116f), new Vector2(0f, 112f),
                () => OnAceChoice(true, Rank.Ace), false, 44f);
            ((Image)burn.targetGraphic).color = new Color(0.86f, 0.3f, 0.05f, 1f);
            var burnLabel = burn.GetComponentInChildren<TextMeshProUGUI>();
            if (burnLabel != null) { burnLabel.color = new Color(1f, 0.95f, 0.75f); burnLabel.fontStyle |= FontStyles.Bold; }
            foreach (float x in new[] { -262f, 262f })
            {
                // The flames flicker; the button itself keeps its normal press squish (ButtonBounce owns its scale).
                var flame = UIBuild.Image("Flame", burn.transform, EmojiArt.Get(8), Color.white, new Vector2(78f, 78f), new Vector2(x, 4f));
                flame.raycastTarget = false;
                var flicker = flame.gameObject.AddComponent<Pulse>();
                flicker.Amount = 0.18f;
                flicker.Speed = 1.6f;
            }
            UIKit.Label(aceButtons, "Ace counts as a 10", 22f, new Vector2(600f, 32f), new Vector2(0f, 36f), TextAlignmentOptions.Center, new Color(1f, 0.8f, 0.55f), false);

            aceTitle.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            aceTitle.text = Loc.T(lowOnly ? "Or count your Ace as... (LOWER than 7 was called)" : "Or count your Ace as...");
            AceValueButtons(values, -102f, 70f, 30f);
        }

        private void AceValueButtons(List<Rank> values, float y, float height, float fontSize)
        {
            int n = values.Count;
            float step = n > 0 ? Mathf.Min(110f, 920f / n) : 0f;
            for (int i = 0; i < n; i++)
            {
                Rank value = values[i];
                UIKit.Button(aceButtons, Card.RankToLabel(value), new Vector2(step - 10f, height),
                    new Vector2((i - (n - 1) * 0.5f) * step, y), () => OnAceChoice(false, value), true, fontSize);
                // The Ace gets that card's power too, so say what it does.
                string power = AcePower(value);
                if (power == null) continue;
                var caption = UIKit.Label(aceButtons, power, 17f, new Vector2(step - 4f, 24f),
                    new Vector2((i - (n - 1) * 0.5f) * step, y - height * 0.5f - 14f), TextAlignmentOptions.Center, UIKit.Gold, false);
                caption.enableAutoSizing = true;
                caption.fontSizeMin = 9f;
                caption.fontSizeMax = 17f;
            }
        }

        // What an Ace does when it stands for this value (null: nothing special, or that power is switched off).
        private string AcePower(Rank value)
        {
            HouseRules rules = Game.Rules;
            switch (value)
            {
                case Rank.Two: return rules.TwoResets ? "RESET" : null;
                case Rank.Seven: return rules.SevenHigherLower ? "HIGH / LOW" : null;
                case Rank.Eight: return rules.EightSkips ? "SKIP" : null;
                case Rank.Queen: return rules.QueenReverses ? "REVERSE" : null;
                default: return null;
            }
        }

        private GameObject BuildChoice(string title, string a, Action onA, string b, Action onB, bool calm = false)
        {
            // calm: two plain, equal answers, so neither feels like the one to press.
            float letters = calm ? 40f : 30f;
            var panel = UIKit.Panel(tableHud, new Vector2(760f, 284f), new Vector2(0f, 20f));
            var question = UIKit.Label(panel.transform, title, letters, new Vector2(700f, calm ? 136f : 96f), new Vector2(0f, calm ? 56f : 74f), TextAlignmentOptions.Center, UIKit.Text, true);
            question.textWrappingMode = TextWrappingModes.Normal;
            question.enableAutoSizing = true;
            question.fontSizeMin = 20f;
            question.fontSizeMax = letters * GameSettings.TextScale;
            var size = new Vector2(calm ? 270f : 344f, calm ? 82f : 118f);
            float x = calm ? 150f : 180f, y = calm ? -76f : -54f;
            UIKit.Button(panel.transform, a, size, new Vector2(-x, y), onA, !calm, calm ? 27f : 38f);
            UIKit.Button(panel.transform, b, size, new Vector2(x, y), onB, !calm, calm ? 27f : 38f);
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }

        private Button restartButton, leaveButton;

        // In multiplayer the game keeps going for everyone else while this menu is open.
        private void TogglePause()
        {
            paused = !paused;
            pausePanel.SetActive(paused);
            pausePanel.transform.SetAsLastSibling();
            bool wavePlaying = isWave && Game.State.Phase != GamePhase.GameOver;
            restartButton.gameObject.SetActive(!IsNetClient && !isDuel && !isWave);
            UIKit.SetButtonLabel(leaveButton, IsNetworked ? "Leave game" : wavePlaying ? "Give up wave" : "Main Menu");
            pauseNote.text = wavePlaying ? Loc.T("Giving up counts as losing the wave.") : CanSaveMatch && Game.State.Phase != GamePhase.GameOver ? Loc.T("Your game is kept for later.") : "";
        }

        private void GoToMainMenu()
        {
            if (IsNetworked) net.Leave();
            if (isWave && Game != null && Game.State.Phase != GamePhase.GameOver) WaveRun.Finish(true);
            SceneManager.LoadScene(GameLaunch.MainMenuScene);
        }

        // Leaving the results screen of a single-player match: the after-match ad first, if one is due.
        private Action AfterMatchAd(Action next)
        {
            if (IsNetworked || isTutorial) return next;
            return () => InterstitialAds.ShowIfDue(next);
        }

        private IEnumerator ShowMissedResults()
        {
            while (busy) yield return null;
            if (resultsLayer != null || Game == null || Game.State.Phase != GamePhase.GameOver) yield break;
            Debug.Log("[Palace] the game ended while this phone was away: showing the results");
            net.MatchOver = true;
            RefreshAll();
            ShowResults();
            GameFinished?.Invoke(Game);
        }

        private PlayCoins playCoins = new PlayCoins(); // the good plays made this game
        private int CoinLevel => IsNetworked ? (onlineCoins ?? (onlineCoins = OnlineCoinLevel())).Value : (int)botLevel;
        private int? onlineCoins; // settled once as the game starts, so somebody dropping out never lowers it

        // Any game with a join code, a friend or a Crewmate counts as friends. The rest are strangers.
        private int OnlineCoinLevel()
        {
            var people = net.Seats.Where(seat => seat != null && !seat.IsBot && seat.PlayerId != Friends.MyId).ToList();
            int level = people.Count == 0 ? -1
                : !net.IsRandom || Crew.CrewmatesIn(net.Seats) > 0 || people.Any(seat => Friends.Find(seat.PlayerId) != null) ? PlayCoins.WithFriends : PlayCoins.WithStrangers;
            Debug.Log("[Coins] online with " + people.Count + " other people: " + (level < 0 ? "only computers" : level == PlayCoins.WithFriends ? "friends" : "strangers"));
            return level;
        }

        private int crewBonus; // percent extra coins and XP this game for playing with Crewmates

        private RectTransform resultsArea;

        private void ShowResults()
        {
            if (CanSaveMatch) SavedMatch.Clear(); // it's finished, and pays out once
            crewBonus = 0;
            GameState s = Game.State;
            int n = s.Players.Count;
            if (isDuel && localPlayer >= 0) { ShowDuelResults(s.Players[localPlayer].FinishPosition == 1); return; }
            resultsLayer = UIKit.Layer(hudRoot, "Results", UIKit.Scrim);
            bool showProgress = localPlayer >= 0;
            bool likeOnline = AutoPlayHarness.Active && TestArgs.Has("-palace-onlineresults"); // testing only: laid out with the friend buttons
            float height = ResultsScreen.HeightFor(n, IsNetworked || likeOnline), width = ResultsScreen.LeftWidth + (showProgress ? ResultsScreen.Gap + ResultsScreen.RightWidth : 0f);
            int reward = 0;
            // Everything sits on one area that's scaled up to fill the screen.
            Vector2 room = FitScreen.Area;
            resultsArea = UIBuild.Rect("ResultsArea", resultsLayer, Vector2.zero, Vector2.zero);
            resultsArea.localScale = Vector3.one * Mathf.Min(1.45f, 0.97f * Mathf.Min(room.x / width, room.y / height));
            Progress.Report report = null;
            List<(string text, int amount)> coins = null;
            int waveNumber = isWave ? WaveRun.Wave : 0;
            WaveRun.Result? wave = isWave ? WaveRun.Finish(s.Players[localPlayer].FinishPosition == n) : (WaveRun.Result?)null;

            if (showProgress)
            {
                int position = s.Players[localPlayer].FinishPosition;
                crewBonus = IsNetworked && !isTutorial ? Crew.BonusPercent(Crew.CrewmatesIn(net.Seats)) : 0; // extra coins and XP with Crewmates
                // Coins: the place, the good plays, then the day streak and Crew on top.
                playCoins.Finish(position, n);
                int playXp = playCoins.Xp(CoinLevel);
                coins = new List<(string text, int amount)> { (Loc.F("{0} place", Loc.Ordinal(position)), PlayCoins.PlaceCoins(position, n, CoinLevel)) };
                foreach (var line in playCoins.Lines(CoinLevel)) coins.Add((Loc.T(line.Name) + (line.Times > 1 ? "  x" + line.Times : ""), line.Coins));
                int earned = coins.Sum(c => c.amount), streakBonus = Mathf.RoundToInt(earned * Progress.StreakPercent / 100f), mateBonus = Mathf.RoundToInt(earned * crewBonus / 100f);
                if (coins.Count > 5) // the smallest ones share a line
                {
                    int rest = coins.Skip(4).Sum(c => c.amount), others = coins.Count - 4;
                    coins.RemoveRange(4, others);
                    coins.Add((Loc.F("{0} more good plays", others), rest));
                }
                if (streakBonus > 0) coins.Add((Loc.F("{0} days in a row, +{1}%", Progress.DayStreak, Progress.StreakPercent), streakBonus));
                if (mateBonus > 0) coins.Add((Loc.F("Crew bonus, +{0}%", crewBonus), mateBonus));
                if (wave == WaveRun.Result.Won) coins.Add((Loc.T("Five Waves prize"), WaveRun.Prize));
                reward = coins.Sum(c => c.amount);
                Debug.Log("[Coins] " + reward + " = " + string.Join(", ", coins.Select(c => c.text + " " + c.amount)) + "; play XP " + playXp);
                playCoins = new PlayCoins();
                onlineCoins = null;
                report = Progress.FinishGame(position, n, IsNetworked ? -1 : (int)botLevel, IsNetworked, isTutorial, crewBonus, playXp);
                if (!IsNetworked && !isTutorial) InterstitialAds.SinglePlayerGameFinished(); // counts towards the after-match ad
                if (!isTutorial)
                {
                    // The weekly friends leaderboard: your points, and (online) what each friend at the table just earned.
                    int weekly = Friends.PointsFor(position, n);
                    Friends.RecordMyGame(position, n);
                    report.Lines.Add(Loc.F("+{0} weekly points ({1} this week)", weekly, Friends.MyWeekPoints));
                    if (MysteryCards.GameFinished()) report.Lines.Add(Loc.T("Mystery card pick earned! Place it from the main menu."));
                    report.Lines.AddRange(SeasonalEvents.GameFinished()); // the seasonal event on now (rewards at 1, 3, 8, 15, 25 games)
                    if (AutoPlayHarness.Active && TestArgs.Has("-palace-busyreport")) // testing only: a crowded panel
                        report.Lines.InsertRange(0, new[] { "Daily challenge complete!  Play 5 special cards (2, 7, 8, 10, Q or A)  +90 coins", "Achievement unlocked!  Daily Grind  +150 coins",
                            "Daily challenge complete!  Skip 3 players with 8s  +90 coins", "Achievement unlocked!  Skip Day  +100 coins" });
                    if (IsNetworked && AutoPlayHarness.Active) // network tests: who this phone counts as a person at the end
                        Debug.Log("[AutoPlay] seats at the end: " + string.Join(", ", Enumerable.Range(0, Mathf.Min(n, net.Seats.Count)).Select(i => s.Players[i].Name + "=" + (net.Seats[i].IsBot ? "computer" : "person"))));
                    if (IsNetworked)
                        report.Lines.AddRange(Friends.GameFinished(Enumerable.Range(0, Mathf.Min(n, net.Seats.Count))
                            .Where(i => !net.Seats[i].IsBot)
                            .Select(i => (net.Seats[i].PlayerId, s.Players[i].FinishPosition)), n, position));
                    if (IsNetworked)
                    {
                        int mates = Crew.CrewmatesIn(net.Seats);
                        if (crewBonus > 0)
                            report.Lines.Insert(0, Loc.F(mates == 1 ? "Crew bonus: +{0}% coins and XP (1 Crewmate)" : "Crew bonus: +{0}% coins and XP ({1} Crewmates)", crewBonus, mates));
                        var crewLines = Crew.GameFinished(net.Seats, Enumerable.Range(0, Mathf.Min(n, net.Seats.Count)).Select(i => s.Players[i].FinishPosition).ToList());
                        report.Lines.AddRange(crewLines);
                        Debug.Log("[Crew] " + mates + " Crewmates at the table, bonus " + crewBonus + "%" + (crewLines.Count > 0 ? ": " + string.Join(" | ", crewLines) : ""));
                    }
                }
                if (isTutorial)
                {
                    GameSettings.TutorialDone = true;
                    GameLaunch.Tutorial = false; // "Play Again" starts a normal game
                    coach?.Dismiss();
                    coach = null;
                }
            }

            int winner = s.FinishOrder[0];
            string title = isTutorial ? Loc.T("Guided game complete!")
                : wave == WaveRun.Result.Won ? Loc.T("All five waves beaten!")
                : wave == WaveRun.Result.Next ? Loc.F("Wave {0} beaten!", waveNumber)
                : wave == WaveRun.Result.Again ? Loc.F("Wave {0} got you!", waveNumber)
                : wave == WaveRun.Result.Lost ? Loc.F("Out at wave {0}", waveNumber)
                : winner == localPlayer ? Loc.T("You win!") : Loc.F("{0} wins!", s.Players[winner].Name);
            string subtitle = Loc.F("{0} players", n);
            if (localPlayer >= 0)
            {
                int place = s.Players[localPlayer].FinishPosition;
                subtitle = place == 1 ? Loc.F("First out of {0}. Brilliant!", n) : place == n ? Loc.T("Last one holding cards. Get them back next time!") : Loc.F("You came {0} out of {1}", Loc.Ordinal(place), n);
                if (wave == WaveRun.Result.Won) subtitle = Loc.F("Brilliant! The next run opens in {0}", WaveRun.TimeText(WaveRun.Left));
                else if (wave == WaveRun.Result.Next) subtitle = Loc.F("{0} place. Next up: wave {1} of {2}", Loc.Ordinal(place), WaveRun.Wave, WaveRules.Count);
                else if (wave == WaveRun.Result.Again) subtitle = Loc.T("That was your one loss. You can try this wave again.");
                else if (wave == WaveRun.Result.Lost) subtitle = Loc.F("Two losses ends the run. The next one opens in {0}", WaveRun.TimeText(WaveRun.Left));
                Cosmetics.AddCoins(reward); // spent on the Customise screen
                ResultsScreen.Rewards(resultsArea, (ResultsScreen.LeftWidth + ResultsScreen.Gap) * 0.5f, height, reward, coins, report);
            }
            var order = s.FinishOrder.Select((p, i) => new ResultsScreen.Seat
            {
                Name = s.Players[p].Name, Picture = PortraitOf(p), Character = CharacterAt(p)?.Picture, Frame = LookFor(p).Frame, Me = p == localPlayer, Last = i == n - 1,
                Friend = CanBefriend(p) ? (parent, at) => FriendButton(parent, p, at) : likeOnline && p != localPlayer ? (parent, at) => UIKit.Button(parent, "+ Friend", new Vector2(140f, 46f), at, null, true, 22f) : (Action<Transform, Vector2>)null
            }).ToList();
            var panel = ResultsScreen.Podium(resultsArea, showProgress ? -(ResultsScreen.RightWidth + ResultsScreen.Gap) * 0.5f : 0f, height, title, subtitle, order, IsNetworked || likeOnline);
            float top = height * 0.5f;

            // Rematch: the same players again. Online, the host starts it and the others can ask for one.
            if (IsNetClient)
            {
                Button ask = null;
                ask = UIKit.Button(panel.transform, rematchAsked ? "Asked!" : "Ask for a rematch", new Vector2(340f, 78f), new Vector2(-184f, -top + 58f),
                    () => AskForRematch(ask), true, 26f);
                ask.interactable = !rematchAsked;
            }
            else if (wave == WaveRun.Result.Next || wave == WaveRun.Result.Again)
                UIKit.Button(panel.transform, wave == WaveRun.Result.Next ? "Next wave" : "Try again", new Vector2(340f, 78f), new Vector2(-184f, -top + 58f), AfterMatchAd(NextWave), true);
            else if (!isWave)
                UIKit.Button(panel.transform, isTutorial ? "Play a game" : "Rematch", new Vector2(340f, 78f), new Vector2(-184f, -top + 58f), AfterMatchAd(StartNewGame), true);
            if (IsNetworked)
            {
                rematchLabel = UIKit.Label(panel.transform, rematchNames.Count > 0 ? Loc.T("Rematch:") + " " + string.Join(", ", rematchNames) : "",
                    22f, new Vector2(700f, 36f), new Vector2(0f, -top + 122f), TextAlignmentOptions.Center, UIKit.Gold);
            }
            UIKit.Button(panel.transform, IsNetworked ? "Leave game" : "Main Menu", new Vector2(340f, 78f), new Vector2(wave == WaveRun.Result.Won || wave == WaveRun.Result.Lost ? 0f : 184f, -top + 58f), AfterMatchAd(GoToMainMenu));
            AudioManager.Play(Sfx.Win);
        }

        private bool CanBefriend(int player) => IsNetworked && player != localPlayer && player < net.Seats.Count && !string.IsNullOrEmpty(net.Seats[player].PlayerId) && net.Seats[player].PlayerId != Friends.MyId;

        // Beside a real player on the results: a button to add them, or "Friend" if they already are one.
        private void FriendButton(Transform parent, int player, Vector2 at)
        {
            string id = net.Seats[player].PlayerId;
            if (Friends.HasSent(id)) { UIKit.Label(parent, "Asked", 22f, new Vector2(140f, 40f), at, TextAlignmentOptions.Center, UIKit.Muted); return; }
            if (Friends.Find(id) != null) { UIKit.Label(parent, "Friend", 22f, new Vector2(140f, 40f), at, TextAlignmentOptions.Center, UIKit.Muted); return; }
            Button add = null;
            add = UIKit.Button(parent, "+ Friend", new Vector2(140f, 46f), at, () =>
            {
                Friends.Add(id);
                UIKit.SetButtonLabel(add, Friends.Find(id) != null ? "Friends!" : "Asked");
                add.interactable = false;
            }, true, 22f);
        }

        // The end of a Quick Duel: today's prize and win streak, then back to the menu or another one for fun.
        private void ShowDuelResults(bool won)
        {
            bool paid = DailyGames.DuelForCoins;
            var (coins, bonus, streak) = DailyGames.FinishDuel(won);
            resultsLayer = UIKit.Layer(hudRoot, "Results", UIKit.Scrim);
            Transform p = UIKit.PopupPanel(resultsLayer, new Vector2(860f, 520f), 1.5f);
            UIKit.Label(p, won ? "You win the duel!" : "Beaten this time!", 60f, new Vector2(800f, 80f), new Vector2(0f, 186f), TextAlignmentOptions.Center, UIKit.Gold, true);
            if (paid) CoinBling.Award(p, new Vector2(0f, 92f), coins, Cosmetics.Coins);
            else UIKit.Label(p, Loc.T("Just for fun: no coins for this one."), 36f, new Vector2(800f, 56f), new Vector2(0f, 92f), TextAlignmentOptions.Center, UIKit.Text, true);
            string line = !paid ? "" : won && bonus > 0 ? Loc.F("Win streak: {0} (+{1} coins included)", streak, bonus) : won ? Loc.T("Win again tomorrow to start a streak bonus.") : Loc.T("Come back tomorrow for another go.");
            UIKit.Label(p, line, 26f, new Vector2(800f, 44f), new Vector2(0f, 24f), TextAlignmentOptions.Center, UIKit.Muted);
            TimeSpan left = Progress.UntilTomorrow;
            UIKit.Label(p, Loc.F("Next duel for coins in {0}h {1}m", (int)left.TotalHours, left.Minutes), 24f, new Vector2(800f, 40f), new Vector2(0f, -28f), TextAlignmentOptions.Center, UIKit.Muted);
            UIKit.Button(p, "Play for fun", new Vector2(330f, 84f), new Vector2(-185f, -165f), StartNewGame, false, 30f);
            UIKit.Button(p, "Main Menu", new Vector2(330f, 84f), new Vector2(185f, -165f), GoToMainMenu, true, 30f);
            AudioManager.Play(Sfx.Win);
        }

        // celebration banners

        private readonly Queue<(string head, string detail)> celebrations = new Queue<(string, string)>();
        private bool celebrating;
        private GameObject celebrationBanner; // the one showing now

        // A new game stops every animation, even the one that slides a banner away, so take it down here.
        private void ClearBanners()
        {
            LastCardBanner.Clear();
            if (celebrationBanner != null) Destroy(celebrationBanner);
            celebrationBanner = null;
            celebrating = false;
            if (celebrations.Count > 0) StartCoroutine(ShowCelebrations());
        }

        private void OnCelebrate(string head, string detail)
        {
            if (this == null || hudRoot == null) return;
            celebrations.Enqueue((head, detail));
            if (!celebrating) StartCoroutine(ShowCelebrations());
        }

        // A gold banner drops in at the top of the screen for each unlock, one at a time.
        private IEnumerator ShowCelebrations()
        {
            celebrating = true;
            while (celebrations.Count > 0)
            {
                var (head, detail) = celebrations.Dequeue();
                var banner = UIKit.Panel(hudRoot, new Vector2(820f, 112f), Vector2.zero, new Color(0.10f, 0.07f, 0.03f, 0.96f));
                celebrationBanner = banner.gameObject;
                var rt = banner.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                banner.raycastTarget = false;
                UIKit.Label(banner.transform, head, 30f, new Vector2(780f, 44f), new Vector2(0f, 20f), TextAlignmentOptions.Center, UIKit.Gold, true);
                UIKit.Label(banner.transform, detail, 24f, new Vector2(780f, 38f), new Vector2(0f, -22f), TextAlignmentOptions.Center, UIKit.Text);
                var group = banner.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                AudioManager.Play(Sfx.Win, 0.45f);
                Haptics.Buzz();

                yield return Tween.Run(0.3f, t => rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(60f, -70f, 1f - (1f - t) * (1f - t))));
                yield return new WaitForSecondsRealtime(2.4f);
                yield return Tween.Fade(group, 1f, 0f, 0.35f);
                Destroy(banner.gameObject);
            }
            celebrating = false;
        }
    }
}
