using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Palace.Core;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Palace.Net
{
    /// <summary>
    /// One multiplayer game, from lobby to the last card. Survives scene changes.
    ///
    ///  - Wi-Fi: the host listens on the local network and announces itself (LanDiscovery).
    ///  - Online: Unity Lobby + Relay give the host a short join code; nothing to set up on routers.
    ///
    /// The HOST runs the rules engine. Everyone else only sends moves and receives their own
    /// private view of the table, so the rules can't be broken from a player's device.
    /// </summary>
    public partial class NetSession : MonoBehaviour
    {
        public const ushort LanPort = 7777;
        public const int MaxPlayers = 10;
        private const string Channel = "palace";

        private readonly System.Random nameRng = new System.Random();

        public enum Mode { None, Lan, Online }

        public static NetSession Instance { get; private set; }

        /// <summary>True while connected to (or hosting) a multiplayer game.</summary>
        public static bool Active => Instance != null && Instance.Connected;

        public Mode CurrentMode { get; private set; }
        public bool IsHost { get; private set; }
        public bool Connected { get; private set; }
        public bool InGame { get; private set; }
        public string JoinCode { get; private set; }
        public string HostAddress { get; private set; }
        public int LocalPlayerIndex { get; private set; } = -1;
        public string LastError { get; private set; }
        public readonly List<LobbySeat> Seats = new List<LobbySeat>();

        /// <summary>Client: the host's game mode, from the room (null until the room is heard from).</summary>
        public Palace.Core.HouseRules HostRules { get; private set; }
        public readonly LanDiscovery Discovery = new LanDiscovery();

        public event Action LobbyChanged;
        public event Action<string> Disconnected;
        public event Action<ulong, NetCommand> CommandReceived;   // host
        public event Action<ulong> ClientInGame;                   // host
        public event Action<ulong> ClientLeft;                     // host
        public event Action<string> ErrorReceived;                 // client
        public event Action<int, int> ReactionReceived;            // both: (player, reaction index)
        public event Action<int> RematchRequested;                 // both: player who wants a rematch
        public event Action<int> SpeedRequested;                  // host: a player asked for this speed (0-2) for the computers
        public event Action<int> SpeedChanged;                    // clients: the host set the table's speed (0-2)

        private NetworkManager net;
        private UnityTransport transport;
        private ISession session;
        private string playerName;
        private readonly Queue<(List<GameEvent> events, GameState state)> updates = new Queue<(List<GameEvent>, GameState)>();

        public ulong LocalClientId => net != null ? net.LocalClientId : 0;

        public static NetSession GetOrCreate()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("NetSession");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<NetSession>();
            Instance.Init();
            return Instance;
        }

        private void Init()
        {
            transport = gameObject.AddComponent<UnityTransport>();
            net = gameObject.AddComponent<NetworkManager>();
            net.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                EnableSceneManagement = false,   // each device loads its own scenes
                ConnectionApproval = false
            };
            net.OnServerStarted += RegisterHandler;
            net.OnClientStarted += RegisterHandler;
            net.OnClientConnectedCallback += OnClientConnected;
            net.OnClientDisconnectCallback += OnClientDisconnected;
            net.OnTransportFailure += () =>
            {
                Debug.LogWarning("[Palace] net: transport failure (host=" + IsHost + ", in game=" + InGame + ")");
                OnHostNetworkLost();
            };
            net.OnServerStopped += _ => OnHostNetworkLost();
        }

        private string pendingClose;   // shut down outside network callbacks

        private void Update()
        {
            Discovery.Tick();
            UpdateRandom();
            // A long gap between frames means the app was in the background (phones pause it) or frozen. The online
            // relay drops connections after about 10 seconds of silence, so a host waiting in the room reopens it.
            float now = Time.realtimeSinceStartup;
            if (lastFrameAt > 0f && now - lastFrameAt > 9f) OnAwayFor(now - lastFrameAt);
            lastFrameAt = now;
            if (roomRepairWanted)
            {
                roomRepairWanted = false;
                if (RoomRepairable && !repairingRoom) StartCoroutine(RepairRoom());
            }
            if (hostLost)
            {
                hostLost = false;
                StartCoroutine(RehostLoop());
            }
            if (pendingClose != null && FindingRandom)
            {
                turnedAway = true; // that room was full, started or gone: the search tries the next one
                pendingClose = null;
            }
            if (pendingClose != null)
            {
                string reason = pendingClose;
                pendingClose = null;
                Debug.Log("[Palace] net: closing the game: " + reason);
                Leave(false);
                LastCloseReason = reason; // e.g. a wrong Wi-Fi code, for the join screen
                Disconnected?.Invoke(reason);
            }
        }

        private void OnDestroy() => Discovery.Stop();

        // ==================================================================
        // Hosting and joining
        // ==================================================================

        /// <summary>
        /// Wi-Fi games: a 4-digit code the host reads out. Anyone on the same Wi-Fi can see the game in the list,
        /// but only people with the code get in (on shared Wi-Fi like a school or café, strangers can't wander in).
        /// </summary>
        public string LanCode { get; private set; }

        /// <summary>Why the host last turned this device away (wrong code, game full...), until the next join.</summary>
        public string LastCloseReason { get; private set; }
        private string lanCodeTyped = "";   // client: the code typed to join

        public bool HostLan(string name)
        {
            Reset();
            playerName = name;
            CurrentMode = Mode.Lan;
            IsHost = true;
            // Automated tests (two copies on one computer) use a fixed code so the joiner knows it.
            LanCode = LanDiscovery.LoopbackOnly ? "1234" : new System.Random().Next(1000, 10000).ToString();
            string listen = LanDiscovery.LoopbackOnly ? "127.0.0.1" : "0.0.0.0";
            transport.SetConnectionData(listen, LanPort, listen);
            if (!net.StartHost())
            {
                LastError = "Couldn't start hosting on this network.";
                return false;
            }
            BecomeHost(name);
            HostAddress = LanDiscovery.LocalAddress();
            Discovery.StartAnnouncing(name, LanPort, Seats.Count);
            return true;
        }

        public bool JoinLan(string address, string name, string code)
        {
            Reset();
            playerName = name;
            CurrentMode = Mode.Lan;
            IsHost = false;
            HostAddress = address;
            lanCodeTyped = (code ?? "").Trim();
            LastCloseReason = null;
            transport.SetConnectionData(address.Trim(), LanPort);
            if (!net.StartClient())
            {
                LastError = "Couldn't connect to " + address;
                return false;
            }
            return true; // Connected becomes true when the host accepts us
        }

        public async Task<bool> HostOnline(string name)
        {
            Reset();
            playerName = name;
            CurrentMode = Mode.Online;
            IsHost = true;
            int gen = generation;
            try
            {
                await SignIn();
                await ClearOldGames();
                if (gen != generation) return false; // backed out while connecting
                var options = new SessionOptions { MaxPlayers = MaxPlayers, IsPrivate = true }.WithRelayNetwork();
                var made = await MultiplayerService.Instance.CreateSessionAsync(options);
                if (gen != generation) { _ = LeaveQuietly(made); return false; }
                session = made;
                JoinCode = session.Code;
                resumeKey = session.Id; // lets everyone find the game again if the host has to reopen it
                BecomeHost(name);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] " + e);
                Leave(false);
                LastError = "Couldn't create an online game. " + Friendly(e); // after Leave, which clears it
                return false;
            }
        }

        public async Task<bool> JoinOnline(string code, string name)
        {
            Reset();
            playerName = name;
            CurrentMode = Mode.Online;
            IsHost = false;
            int gen = generation;
            try
            {
                await SignIn();
                await ClearOldGames();
                if (gen != generation) return false;
                var joined = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpperInvariant());
                if (gen != generation) { _ = LeaveQuietly(joined); return false; }
                session = joined;
                JoinCode = session.Code;
                resumeKey = session.Id;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] " + e);
                Leave(false);
                LastError = "Couldn't join that game. Check the code. " + Friendly(e);
                return false;
            }
        }

        /// <summary>
        /// Signs in to Unity's services in the background as soon as the multiplayer screen opens, so Host and
        /// Join with a code don't have to wait for it. Harmless if it fails (hosting tries again).
        /// </summary>
        public static async void WarmUp()
        {
            try { await SignIn(); }
            catch (Exception e) { Debug.Log("[Palace] net: background sign-in failed (it's tried again when hosting): " + e.Message); }
        }

        private static Task signInTask;

        /// <summary>One sign-in at a time: a warm-up already under way is shared rather than started twice.</summary>
        private static Task SignIn()
        {
            if (signInTask == null || signInTask.IsFaulted || signInTask.IsCanceled || (signInTask.IsCompleted && !AuthenticationService.Instance.IsSignedIn))
                signInTask = DoSignIn();
            return signInTask;
        }

        private static async Task DoSignIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // Testing only: two copies on one computer would otherwise sign in as the same player.
                string[] args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-palace-profile");
                var options = new InitializationOptions();
                if (at >= 0 && at + 1 < args.Length) options.SetProfile(args[at + 1]);
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private static string Friendly(Exception e)
        {
            string m = e.Message ?? "";
            if (m.Contains("project") || m.Contains("Project") || m.Contains("cloud"))
                return "(The game isn't linked to Unity Cloud yet - see Docs/Multiplayer-Setup.md.)";
            return "(" + m + ")";
        }

        private void BecomeHost(string name)
        {
            Connected = true;
            Seats.Clear();
            var me = MyLook();
            me.ClientId = net.LocalClientId;
            me.Name = name;
            me.Ready = true;
            Seats.Add(me);
            LocalPlayerIndex = 0;
            BroadcastLobby();
        }

        /// <summary>Leave the game (and tell everyone, if hosting).</summary>
        public void Leave(bool notify = true)
        {
            if (IsHost && Connected && notify && net.IsListening)
                foreach (var seat in Seats)
                    if (!seat.IsBot && seat.ClientId != net.LocalClientId) SendTo(seat.ClientId, NetProtocol.Closing("The host left the game."));

            generation++; // anything still connecting in the background (a rejoin, a reopen) now lets go when it finishes
            leavingOnPurpose = true;
            Reconnecting = false;
            StopAllCoroutines();
            Discovery.Stop();
            if (net != null && net.IsListening) net.Shutdown();
            var s = session;
            session = null;
            if (s != null) leaving = LeaveQuietly(s);
            Reset();
        }

        // Bumped every time we leave, so a join or reopen still running in the background knows it's no longer wanted.
        private int generation;
        private Task leaving = Task.CompletedTask;

        private static async Task LeaveQuietly(ISession s)
        {
            try { await s.LeaveAsync(); }
            catch (Exception e) { Debug.Log("[Palace] net: leaving the old game: " + e.Message); }
        }

        /// <summary>
        /// Before hosting or joining: let the last game finish closing, then leave any game this phone is somehow still
        /// in (e.g. a rejoin that finished after you'd gone back to the menu). Without this, a second game could fail
        /// until the app was restarted.
        /// </summary>
        private async Task ClearOldGames()
        {
            try { await leaving; } catch (Exception) { }
            if (net != null && net.IsListening && !net.ShutdownInProgress) net.Shutdown();
            float until = Time.realtimeSinceStartup + 5f;
            while (net != null && net.ShutdownInProgress && Time.realtimeSinceStartup < until) await Task.Yield();
            var old = new List<ISession>(MultiplayerService.Instance.Sessions.Values);
            foreach (var s in old)
            {
                Debug.Log("[Palace] net: leaving a game still open from before (" + s.Code + ")");
                await LeaveQuietly(s);
            }
        }

        private void Reset()
        {
            leavingOnPurpose = false;
            roomRepairWanted = repairingRoom = false;
            RoomNotice = null;
            hostLost = rehosting = false;
            MatchOver = false;
            Reconnecting = false;
            Connected = false;
            InGame = false;
            IsHost = false;
            JoinCode = null;
            LocalPlayerIndex = -1;
            LastError = null;
            Seats.Clear();
            updates.Clear();
            IsRandom = FindingRandom = false;
            startsAt = -1f;
            CurrentMode = Mode.None;
        }

        // ==================================================================
        // Lobby
        // ==================================================================

        public bool CanStart
        {
            get
            {
                if (!IsHost || Seats.Count < 2) return false;
                foreach (var s in Seats) if (!s.Ready) return false;
                return true;
            }
        }

        public void AddBot()
        {
            if (!IsHost || InGame || Seats.Count >= RoomLimit) return;
            var taken = new List<string>();
            foreach (var s in Seats) taken.Add(s.Name);
            Seats.Add(new LobbySeat { Name = BotNames.PickOne(nameRng, taken), IsBot = true, Ready = true }); // the lobby labels it "computer"
            BroadcastLobby();
        }

        public void RemoveBot()
        {
            if (!IsHost || InGame) return;
            for (int i = Seats.Count - 1; i >= 0; i--)
                if (Seats[i].IsBot)
                {
                    Seats.RemoveAt(i);
                    BroadcastLobby();
                    return;
                }
        }

        public void SetReady(bool ready)
        {
            if (IsHost || !Connected) return;
            SendTo(NetworkManager.ServerClientId, NetProtocol.Ready(ready));
        }

        /// <summary>Host: everyone loads the table. Player numbers follow the lobby order (host = 0).</summary>
        public void StartGame()
        {
            if (!CanStart) return;
            InGame = true;
            HideRandomRoom();
            Discovery.Stop();
            for (int i = 0; i < Seats.Count; i++)
                if (!Seats[i].IsBot && Seats[i].ClientId != net.LocalClientId) SendTo(Seats[i].ClientId, NetProtocol.StartGame(i));
            LocalPlayerIndex = 0;
            GameLaunch.LoadGame();
        }

        /// <summary>Host: the lobby seat (= player index) of a connected device, or -1.</summary>
        public int PlayerIndexOf(ulong clientId)
        {
            for (int i = 0; i < Seats.Count; i++) if (!Seats[i].IsBot && Seats[i].ClientId == clientId) return i;
            return -1;
        }

        /// <summary>Host: the game mode was changed in the room, so tell everyone.</summary>
        public void ModeChanged() => BroadcastLobby();

        private void BroadcastLobby()
        {
            if (!IsHost) return;
            byte[] data = NetProtocol.Lobby(Seats, RoomRules);
            foreach (var s in Seats)
                if (!s.IsBot && s.ClientId != net.LocalClientId) SendTo(s.ClientId, data);
            if (CurrentMode == Mode.Lan) Discovery.UpdateAnnouncement(playerName, LanPort, Seats.Count);
            Friends.MeetAll(Seats, !IsRandom); // remember the people in the room (and their points this week)
            LobbyChanged?.Invoke();
        }

        // ==================================================================
        // In game
        // ==================================================================

        /// <summary>Host: send one player their private view of the table plus what just happened.</summary>
        public void SendUpdate(ulong clientId, GameState state, IReadOnlyList<GameEvent> events, int viewer)
        {
            SendTo(clientId, NetProtocol.Update(state, events, viewer));
        }

        public void SendError(ulong clientId, string error) => SendTo(clientId, NetProtocol.Error(error));

        /// <summary>Client: send a move to the host.</summary>
        public void SendCommand(NetCommand command) => SendTo(NetworkManager.ServerClientId, NetProtocol.Command(command));

        /// <summary>Client: tell the host the table is ready to receive the game.</summary>
        public void ReportInGame() => SendTo(NetworkManager.ServerClientId, NetProtocol.InGame());

        /// <summary>Send a quick reaction. The host passes it on to everyone (and shows it itself).</summary>
        public void SendReaction(int index)
        {
            if (IsHost) RelayReaction(PlayerIndexOf(net.LocalClientId), index);
            else SendTo(NetworkManager.ServerClientId, NetProtocol.Reaction(-1, index));
        }

        /// <summary>What this device's player wears, to show the others at the table.</summary>
        private static LobbySeat MyLook() => new LobbySeat
        {
            Avatar = GameSettings.AvatarIfUnlocked,
            Banner = Cosmetics.WornId(CosmeticCategory.Banner),
            NameStyle = Cosmetics.WornId(CosmeticCategory.NameStyle),
            Font = Cosmetics.WornId(CosmeticCategory.Font),
            Effect = Cosmetics.WornId(CosmeticCategory.Effects),
            Celebration = Cosmetics.WornId(CosmeticCategory.Celebration),
            Frame = Cosmetics.WornId(CosmeticCategory.Frame),
            Back = Cosmetics.WornId(CosmeticCategory.CardBack),
            Level = Progress.Level,
            PlayerId = Friends.MyId,
            WeekPoints = Friends.MyWeekPoints,
            WeekId = Friends.WeekId,
            WeekWins = Friends.MyWeekWins,
            WeekShedheads = Friends.MyWeekShedheads
        }.WithCrew();

        /// <summary>Host: a computer player's reaction, shown on every device.</summary>
        public void SendBotReaction(int player, int index)
        {
            if (IsHost) RelayReaction(player, index);
        }

        /// <summary>Client: ask the host for a rematch.</summary>
        public void RequestRematch() => SendTo(NetworkManager.ServerClientId, NetProtocol.Rematch(-1));

        /// <summary>Ask for the computers to play faster (0 = normal, 1 = x2, 2 = x4). The host decides (only once every person has finished).</summary>
        public void RequestSpeed(int index)
        {
            if (IsHost) SpeedRequested?.Invoke(index);
            else SendTo(NetworkManager.ServerClientId, NetProtocol.Speed(index));
        }

        /// <summary>Host: tell every phone the table's speed.</summary>
        public void BroadcastSpeed(int index)
        {
            byte[] data = NetProtocol.Speed(index);
            foreach (var s in Seats)
                if (!s.IsBot && s.ClientId != net.LocalClientId) SendTo(s.ClientId, data);
        }

        private void RelayReaction(int player, int index)
        {
            if (player < 0) return;
            byte[] data = NetProtocol.Reaction(player, index);
            foreach (var s in Seats)
                if (!s.IsBot && s.ClientId != net.LocalClientId) SendTo(s.ClientId, data);
            ReactionReceived?.Invoke(player, index);
        }

        private void RelayRematch(int player)
        {
            if (player < 0) return;
            byte[] data = NetProtocol.Rematch(player);
            foreach (var s in Seats)
                if (!s.IsBot && s.ClientId != net.LocalClientId) SendTo(s.ClientId, data);
            RematchRequested?.Invoke(player);
        }

        /// <summary>Client: next update from the host, if one has arrived.</summary>
        public bool TryTakeUpdate(out List<GameEvent> events, out GameState state)
        {
            if (updates.Count > 0)
            {
                (events, state) = updates.Dequeue();
                return true;
            }
            events = null;
            state = null;
            return false;
        }

        // ==================================================================
        // Messages
        // ==================================================================

        private void RegisterHandler()
        {
            net.CustomMessagingManager.RegisterNamedMessageHandler(Channel, OnMessage);
        }

        private void SendTo(ulong clientId, byte[] data)
        {
            if (net == null || !net.IsListening || net.CustomMessagingManager == null) return;
            using (var writer = new FastBufferWriter(data.Length + 8, Allocator.Temp))
            {
                writer.WriteValueSafe(data.Length);
                writer.WriteBytesSafe(data);
                try { net.CustomMessagingManager.SendNamedMessage(Channel, clientId, writer, NetworkDelivery.ReliableFragmentedSequenced); }
                catch (Exception e) { Debug.LogWarning("[Palace] net: couldn't send " + data.Length + " bytes to " + clientId + ": " + e.Message); }
            }
        }

        private void OnMessage(ulong sender, FastBufferReader reader)
        {
            try
            {
                reader.ReadValueSafe(out int length);
                if (length <= 0 || length > 1 << 20) return;
                var data = new byte[length];
                reader.ReadBytesSafe(ref data, length);
                using (var ms = new MemoryStream(data))
                using (var r = new BinaryReader(ms))
                {
                    var type = (MsgType)r.ReadByte();
                    if (IsHost) HandleAsHost(sender, type, r);
                    else HandleAsClient(type, r);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] Bad network message: " + e.Message);
            }
        }

        private void HandleAsHost(ulong sender, MsgType type, BinaryReader r)
        {
            switch (type)
            {
                case MsgType.Hello:
                {
                    string name = r.ReadString();
                    int picture = r.BaseStream.Position < r.BaseStream.Length ? r.ReadSByte() : -1;
                    var look = new LobbySeat();
                    int version;
                    string token = "", roomCode = "";
                    try
                    {
                        // A different version may lay this message out differently: if it doesn't read cleanly, the
                        // versions don't match.
                        if (r.BaseStream.Position < r.BaseStream.Length) look.ReadLook(r);
                        version = r.BaseStream.Position + 4 <= r.BaseStream.Length ? r.ReadInt32() : 0;
                        token = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                        roomCode = r.BaseStream.Position < r.BaseStream.Length ? r.ReadString() : "";
                    }
                    catch (Exception) { version = -1; }
                    if (version != NetProtocol.ProtocolVersion)
                    {
                        int pv = NetProtocol.ProtocolVersion;
                        SendTo(sender, NetProtocol.Closing(version > 0 && version < pv
                            ? "Your Shedhead is older than the host's. Update the game to join."
                            : version > pv && version < pv + 50
                                ? "The host's Shedhead is older than yours. Ask them to update the game."
                                : "You and the host have different versions of Shedhead. Update the game on both phones."));
                        return;
                    }
                    if (InGame && TryRejoin(sender, token)) return; // a player coming back after a dropped connection
                    if (CurrentMode == Mode.Lan && roomCode != LanCode && PlayerIndexOf(sender) < 0)
                    {
                        SendTo(sender, NetProtocol.Closing("Wrong Wi-Fi code. Ask the host for the 4-digit code on their screen."));
                        return;
                    }
                    if (InGame || Seats.Count >= RoomLimit)
                    {
                        SendTo(sender, NetProtocol.Closing(InGame ? "That game has already started." : "That game is full."));
                        return;
                    }
                    if (PlayerIndexOf(sender) < 0)
                    {
                        name = PlayerNames.Clean(name); // no formatting tags or invisible characters from other devices
                        look.ClientId = sender;
                        look.Token = token ?? "";
                        look.Name = name;
                        look.Ready = IsRandom; // random games start by themselves
                        look.Avatar = picture >= 0 && picture < AvatarArt.Count ? picture : -1;
                        Seats.Add(look);
                    }
                    BroadcastLobby();
                    break;
                }
                case MsgType.Ready:
                {
                    int i = PlayerIndexOf(sender);
                    if (i >= 0 && !InGame)
                    {
                        Seats[i].Ready = r.ReadBoolean();
                        BroadcastLobby();
                    }
                    break;
                }
                case MsgType.InGame:
                    ClientInGame?.Invoke(sender);
                    break;
                case MsgType.Command:
                    CommandReceived?.Invoke(sender, NetProtocol.ReadCommand(r));
                    break;
                case MsgType.Reaction:
                {
                    r.ReadInt32(); // the sender can't choose who it's from
                    int index = r.ReadByte();
                    // At most one reaction every 1.5 seconds per player, and only known phrases.
                    float now = Time.unscaledTime;
                    if (index >= Reactions.Count) break;
                    if (lastReaction.TryGetValue(sender, out float last) && now - last < 1.5f) break;
                    lastReaction[sender] = now;
                    RelayReaction(PlayerIndexOf(sender), index);
                    break;
                }
                case MsgType.Rematch:
                {
                    float now = Time.unscaledTime; // at most one rematch request every 2 seconds per device
                    if (!InGame || (lastRematch.TryGetValue(sender, out float last) && now - last < 2f)) break;
                    lastRematch[sender] = now;
                    RelayRematch(PlayerIndexOf(sender));
                    break;
                }
                case MsgType.Speed:
                {
                    float now = Time.unscaledTime; // at most one speed change every half second per device
                    if (!InGame || (lastSpeed.TryGetValue(sender, out float last) && now - last < 0.5f)) break;
                    lastSpeed[sender] = now;
                    SpeedRequested?.Invoke(Mathf.Clamp(r.ReadByte(), 0, 2));
                    break;
                }
            }
        }

        private readonly Dictionary<ulong, float> lastReaction = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, float> lastRematch = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, float> lastSpeed = new Dictionary<ulong, float>();

        private void HandleAsClient(MsgType type, BinaryReader r)
        {
            switch (type)
            {
                case MsgType.Lobby:
                    Seats.Clear();
                    Seats.AddRange(NetProtocol.ReadLobby(r));
                    HostRules = NetProtocol.ReadMode(r);
                    LocalPlayerIndex = PlayerIndexOf(net.LocalClientId);
                    Connected = true;
                    Friends.MeetAll(Seats, !IsRandom); // remember the people in the room (and their points this week)
                    LobbyChanged?.Invoke();
                    if (Reconnecting && !InGame)
                    {
                        Reconnecting = false; // back in the room
                        Debug.Log("[Palace] net: back in the room");
                        Reconnected?.Invoke();
                    }
                    break;
                case MsgType.StartGame:
                    LocalPlayerIndex = r.ReadInt32();
                    InGame = true;
                    updates.Clear();
                    GameLaunch.LoadGame();
                    break;
                case MsgType.Update:
                {
                    var (viewer, events, state) = NetProtocol.ReadUpdate(r);
                    LocalPlayerIndex = viewer;
                    updates.Enqueue((events, state));
                    break;
                }
                case MsgType.Error:
                    ErrorReceived?.Invoke(r.ReadString());
                    break;
                case MsgType.Reaction:
                {
                    int player = r.ReadInt32();
                    int index = r.ReadByte();
                    if (index < Reactions.Count) ReactionReceived?.Invoke(player, index);
                    break;
                }
                case MsgType.Rematch:
                    RematchRequested?.Invoke(r.ReadInt32());
                    break;
                case MsgType.Speed:
                    SpeedChanged?.Invoke(Mathf.Clamp(r.ReadByte(), 0, 2));
                    break;
                case MsgType.Closing:
                    pendingClose = r.ReadString();
                    Debug.Log("[Palace] the host closed the connection: " + pendingClose);
                    break;
                case MsgType.Rejoined:
                    LocalPlayerIndex = r.ReadInt32();
                    Debug.Log("[Palace] net: back in the game (seat " + LocalPlayerIndex + ")");
                    Connected = true;
                    if (Reconnecting)
                    {
                        Reconnecting = false;
                        Reconnected?.Invoke();
                    }
                    break;
            }
        }

        // ==================================================================
        // Connections
        // ==================================================================

        private void OnClientConnected(ulong clientId)
        {
            if (!IsHost && clientId == net.LocalClientId)
                SendTo(NetworkManager.ServerClientId, NetProtocol.Hello(playerName, GameSettings.AvatarIfUnlocked, MyLook(), rejoinToken, lanCodeTyped)); // ask for a seat (or our seat back)
        }

        private void OnClientDisconnected(ulong clientId)
        {
            Debug.Log("[Palace] net: " + (clientId == net.LocalClientId ? "this device" : "client " + clientId) + " disconnected (host=" + IsHost + ", in game=" + InGame
                      + (string.IsNullOrEmpty(net.DisconnectReason) ? "" : ", reason: " + net.DisconnectReason) + ")");
            if (IsHost)
            {
                // Our own network stopping (handled by OnHostNetworkLost: the room is reopened, or the game). Never mark
                // our own seat as a computer player, or other phones would leave the host out of the results.
                if (clientId == net.LocalClientId) return;
                int i = PlayerIndexOf(clientId);
                if (i < 0) return;
                if (!InGame)
                {
                    Seats.RemoveAt(i);
                    BroadcastLobby();
                }
                else
                {
                    Seats[i].IsBot = true;   // a computer player takes over their cards
                    Seats[i].Dropped = true; // ...until they come back (TryRejoin)
                    ClientLeft?.Invoke(clientId);
                }
                return;
            }

            if (clientId != net.LocalClientId && clientId != NetworkManager.ServerClientId) return;
            if (Reconnecting) return; // our own attempts to get back in (the reconnect loop keeps going)
            bool inRoom = !InGame && Connected && CurrentMode == Mode.Online; // waiting in an online room (e.g. the host popped out to share the code)
            if (((InGame && !MatchOver) || inRoom) && !leavingOnPurpose && pendingClose == null)
            {
                StartReconnecting(); // try to get back in before giving up
                return;
            }
            if (pendingClose == null)
                pendingClose = MatchOver ? "The host left the game." : Connected || InGame ? "Lost connection to the host." : "Couldn't reach that game.";
        }

        // ==================================================================
        // Dropped connections
        // ==================================================================

        /// <summary>How long a player who dropped out keeps trying to get back into the game.</summary>
        public const float RejoinSeconds = 180f;

        private readonly string rejoinToken = Guid.NewGuid().ToString("N");
        private bool leavingOnPurpose;

        /// <summary>Client: the connection dropped mid-game and we're trying to get back in.</summary>
        public bool Reconnecting { get; private set; }

        /// <summary>The game on the table has finished (results showing): a dropped connection now just means the game is over.</summary>
        public bool MatchOver { get; set; }
        public event Action ReconnectStarted;
        public event Action Reconnected;
        /// <summary>Host: a player who dropped out is back in their seat (player index, device).</summary>
        public event Action<int, ulong> ClientRejoined;

        /// <summary>Host: a device asking for a seat mid-game. If it's someone who dropped out, give their seat back.</summary>
        private bool TryRejoin(ulong sender, string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
            for (int i = 0; i < Seats.Count; i++)
            {
                LobbySeat seat = Seats[i];
                if (seat.Token != token) continue;
                // Their old connection may not have timed out here yet (a phone can reconnect faster than the host notices
                // it went): the token says it is the same player, so the new connection takes the seat and the old one closes.
                ulong old = seat.ClientId;
                if (!seat.Dropped && old == sender) return false;
                seat.ClientId = sender;
                seat.IsBot = false;
                seat.Dropped = false;
                if (old != sender && net != null && net.ConnectedClients.ContainsKey(old)) net.DisconnectClient(old);
                Debug.Log("[Palace] net: " + seat.Name + " is back in seat " + i);
                SendTo(sender, NetProtocol.Rejoined(i));
                BroadcastLobby();
                ClientRejoined?.Invoke(i, sender);
                return true;
            }
            return false;
        }

        /// <summary>Testing: drop the connection as if the signal went, to exercise rejoining.</summary>
        public void SimulateDrop()
        {
            if (IsHost || !InGame || net == null || !net.IsListening) return;
            net.Shutdown();
            StartReconnecting();
        }

        // ==================================================================
        // The online room, before the game (e.g. the host popped out to WhatsApp to send the code)
        // ==================================================================

        /// <summary>How long a player keeps trying to get back into an online room before giving up.</summary>
        public const float RoomRejoinSeconds = 120f;

        /// <summary>Host: a message for the room screen (e.g. the code had to change), or null.</summary>
        public string RoomNotice { get; private set; }

        private float lastFrameAt;
        private bool roomRepairWanted, repairingRoom;

        /// <summary>Host of an online room that hasn't started yet.</summary>
        private bool RoomRepairable => IsHost && !InGame && CurrentMode == Mode.Online && session != null && !leavingOnPurpose;

        /// <summary>The app was away (in the background, or frozen) for this many seconds.</summary>
        private void OnAwayFor(float seconds)
        {
            if (InGame) { BackMidGame(seconds); return; }
            if (RoomRepairable)
            {
                Debug.Log("[Palace] net: back after " + (int)seconds + "s away, checking the room");
                if (!repairingRoom) roomRepairWanted = true;
            }
            else if (!IsHost && Connected && CurrentMode == Mode.Online && !Reconnecting)
            {
                // A player waiting in the room: the connection has almost certainly gone, so go straight back in.
                Debug.Log("[Palace] net: back after " + (int)seconds + "s away, rejoining the room");
                StartReconnecting();
                if (net.IsListening) net.Shutdown();
            }
        }

        /// <summary>
        /// Host: restart the room's online link on the same room, so the code people were sent still works. Anyone
        /// already in the room drops for a moment and comes straight back (their phones rejoin with the code).
        /// </summary>
        private System.Collections.IEnumerator RepairRoom()
        {
            repairingRoom = true;
            Reconnecting = true;
            RoomNotice = null;
            int gen = generation;
            Debug.Log("[Palace] net: reopening the room (code " + JoinCode + ")");
            ReconnectStarted?.Invoke();
            var attempt = RestartRoom(gen);
            while (!attempt.IsCompleted) yield return null;
            if (gen != generation) yield break;
            repairingRoom = false;
            Reconnecting = false;
            if (!attempt.Result)
            {
                pendingClose = "Lost connection to the internet.";
                yield break;
            }
            Reconnected?.Invoke();
        }

        private async Task<bool> RestartRoom(int gen)
        {
            // Everyone else's connection went with ours: they come back with the code and say hello again.
            LobbySeat me = Seats.Count > 0 ? Seats[0] : null;
            Seats.RemoveAll(s => !s.IsBot && s != me);
            try
            {
                IHostSession host = session.AsHost();
                try { await host.Network.StopNetworkAsync(); }
                catch (Exception e) { Debug.Log("[Palace] net: stopping the old link: " + e.Message); }
                if (gen != generation) return false;
                float until = Time.realtimeSinceStartup + 5f;
                while (net.ShutdownInProgress && Time.realtimeSinceStartup < until) await Task.Yield();
                await host.Network.StartRelayNetworkAsync(new RelayNetworkOptions());
                if (gen != generation) return false;
                FinishRoomRepair();
                return true;
            }
            catch (Exception e)
            {
                Debug.Log("[Palace] net: couldn't reopen the room with the same code (" + e.Message + "), making a new one");
            }

            // The room itself has gone (e.g. away for a long time): a new room, with a new code to share.
            try
            {
                if (session != null) { var old = session; session = null; await LeaveQuietly(old); }
                if (net.IsListening && !net.ShutdownInProgress) net.Shutdown();
                float until = Time.realtimeSinceStartup + 5f;
                while (net.ShutdownInProgress && Time.realtimeSinceStartup < until) await Task.Yield();
                if (gen != generation) return false;
                var made = await MultiplayerService.Instance.CreateSessionAsync(RoomOptions());
                if (gen != generation) { _ = LeaveQuietly(made); return false; }
                session = made;
                JoinCode = session.Code;
                resumeKey = session.Id;
                RoomNotice = "The room was reopened with a new code. Share it again.";
                FinishRoomRepair();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] net: couldn't reopen the room: " + e.Message);
                return false;
            }
        }

        private void FinishRoomRepair()
        {
            if (Seats.Count > 0) Seats[0].ClientId = net.LocalClientId;
            Connected = true;
            BroadcastLobby();
            Debug.Log("[Palace] net: room open again (code " + JoinCode + ")");
        }

        private void StartReconnecting()
        {
            if (Reconnecting) return;
            Reconnecting = true;
            gameGoneSince = -1f;
            Connected = false;
            Debug.Log(InGame ? "[Palace] net: connection lost mid-game, trying to get back in" : "[Palace] net: lost the room, trying to get back in");
            ReconnectStarted?.Invoke();
            StartCoroutine(ReconnectLoop());
        }

        private System.Collections.IEnumerator ReconnectLoop()
        {
            float giveUp = Time.unscaledTime + (InGame ? RejoinSeconds : RoomRejoinSeconds);
            while (Reconnecting && Time.unscaledTime < giveUp)
            {
                while (net.ShutdownInProgress) yield return null;
                if (net.IsListening) net.Shutdown();
                while (net.ShutdownInProgress) yield return null;

                if (CurrentMode == Mode.Lan)
                {
                    transport.SetConnectionData(HostAddress.Trim(), LanPort);
                    net.StartClient();
                }
                else
                {
                    var attempt = RejoinOnline();
                    while (!attempt.IsCompleted) yield return null;
                    if (Reconnecting && gameGoneSince >= 0f && Time.realtimeSinceStartup - gameGoneSince > GameGoneSeconds)
                    {
                        // The game has been gone for a minute and no reopened copy has turned up: the host left (or the
                        // game ended) while this phone was away, so it missed the goodbye.
                        Debug.Log("[Palace] net: the game has gone, stopping");
                        Reconnecting = false;
                        pendingClose = "The host left the game.";
                        yield break;
                    }
                }

                // Wait for the host to give the seat back (it answers the Hello sent on connecting).
                float until = Mathf.Min(giveUp, Time.unscaledTime + 8f);
                while (Reconnecting && Time.unscaledTime < until) yield return null;
                if (!Reconnecting) yield break;
                yield return new WaitForSecondsRealtime(1.5f);
            }
            if (!Reconnecting) yield break;
            Debug.Log("[Palace] net: gave up getting back in");
            Reconnecting = false;
            pendingClose = "Lost connection to the host.";
        }

        /// <summary>
        /// Back into the online game: join with the code again, or, if the host had to reopen the game (their
        /// own connection dropped), find the reopened game by its key and join that.
        /// </summary>
        private async Task RejoinOnline()
        {
            // (ReconnectToSessionAsync was tried first, but after a dropped Relay connection Unity has already
            // removed us from the session, so it always failed and logged an error. Joining by code works.)
            try
            {
                int gen = generation;
                await SignIn();
                if (session != null)
                {
                    lastSessionId = session.Id;
                    try { await session.LeaveAsync(); }
                    catch (Exception e) { Debug.Log("[Palace] net: leaving the old connection: " + e.Message); }
                    session = null;
                }
                try
                {
                    var again = await MultiplayerService.Instance.JoinSessionByCodeAsync(JoinCode);
                    if (gen != generation) { _ = LeaveQuietly(again); return; } // gave up and went back to the menu meanwhile
                    session = again;
                    return;
                }
                catch (Exception e)
                {
                    string why = Describe(e);
                    Debug.Log("[Palace] net: rejoining by code failed (" + why + "), looking for a reopened game");
                    if (why.IndexOf("already a member", StringComparison.OrdinalIgnoreCase) >= 0 && !string.IsNullOrEmpty(lastSessionId))
                    {
                        // Back so quickly that the service still has us in the game (leaving failed while the phone woke up):
                        // reconnect to our place instead of joining again.
                        try
                        {
                            var back = await MultiplayerService.Instance.ReconnectToSessionAsync(lastSessionId);
                            if (gen != generation) { _ = LeaveQuietly(back); return; }
                            session = back;
                            Debug.Log("[Palace] net: reconnected to our place in the game");
                            return;
                        }
                        catch (Exception e2) { Debug.Log("[Palace] net: reconnecting to our place failed (" + Describe(e2) + ")"); }

                        // The live link to the service hasn't recovered: clear our old place with a plain request instead, then join again.
                        try
                        {
                            await Unity.Services.Lobbies.LobbyService.Instance.RemovePlayerAsync(lastSessionId, AuthenticationService.Instance.PlayerId);
                            if (gen != generation) return;
                            Debug.Log("[Palace] net: cleared our old place in the game, joining again");
                            var fresh = await MultiplayerService.Instance.JoinSessionByCodeAsync(JoinCode);
                            if (gen != generation) { _ = LeaveQuietly(fresh); return; }
                            session = fresh;
                            return;
                        }
                        catch (Exception e3) { Debug.Log("[Palace] net: clearing our old place failed (" + Describe(e3) + ")"); }
                    }
                    if (why.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0) { if (gameGoneSince < 0f) gameGoneSince = Time.realtimeSinceStartup; }
                    else gameGoneSince = -1f;
                }

                if (string.IsNullOrEmpty(resumeKey)) return;
                var query = new QuerySessionsOptions { Count = 5 };
                query.FilterOptions.Add(new FilterOption(FilterField.StringIndex1, resumeKey, FilterOperation.Equal));
                var found = await MultiplayerService.Instance.QuerySessionsAsync(query);
                if (gen != generation) return;
                // The old game itself may still be listed for a while after its host has gone: only a new one counts.
                var reopenedGames = new List<ISessionInfo>();
                if (found.Sessions != null) foreach (var info in found.Sessions) if (info.Id != lastSessionId) reopenedGames.Add(info);
                if (reopenedGames.Count == 0)
                {
                    // The game has gone and no reopened copy has appeared: the host left (or the game ended) while this
                    // phone was away, so it missed the goodbye. Give it a minute (the host may be reopening), then stop.
                    if (gameGoneSince >= 0f && Time.realtimeSinceStartup - gameGoneSince > GameGoneSeconds && Reconnecting)
                    {
                        Debug.Log("[Palace] net: the game has gone, stopping");
                        Reconnecting = false;
                        pendingClose = "The host left the game.";
                    }
                    return; // not reopened yet: the loop tries again
                }
                var reopened = await MultiplayerService.Instance.JoinSessionByIdAsync(reopenedGames[0].Id);
                if (gen != generation) { _ = LeaveQuietly(reopened); return; }
                session = reopened;
                JoinCode = session.Code;
                Debug.Log("[Palace] net: found the reopened game, new code " + JoinCode);
            }
            catch (Exception e)
            {
                Debug.Log("[Palace] rejoin attempt failed: " + e.Message);
            }
        }

        // ==================================================================
        // The host's own connection dropping (e.g. the phone switched apps)
        // ==================================================================

        private string resumeKey;      // the original online session id: a reopened game is tagged with it
        private float gameGoneSince = -1f; // when rejoining first found the game gone (-1: it hasn't)
        private string lastSessionId; // the online game this phone was in before the connection dropped

        /// <summary>An error's message with the messages of whatever caused it (the useful detail is often inside).</summary>
        private static string Describe(Exception e)
        {
            string text = e.Message;
            for (var inner = e.InnerException; inner != null; inner = inner.InnerException) text += " | " + inner.Message;
            return text;
        }
        private const float GameGoneSeconds = 60f;
        private bool hostLost, rehosting;

        /// <summary>Host: the network stopped mid-game. Reopen the game so everyone can get back in.</summary>
        private void OnHostNetworkLost()
        {
            if (RoomRepairable)
            {
                if (!repairingRoom) roomRepairWanted = true; // in the room, before the game: reopen it with the same code
                return;
            }
            if (!IsHost || !InGame || MatchOver || leavingOnPurpose || rehosting) return;
            hostLost = true; // handled in Update, outside the network callback
        }

        private System.Collections.IEnumerator RehostLoop()
        {
            rehosting = true;
            Reconnecting = true;
            Debug.Log("[Palace] net: the host's connection dropped, reopening the game");
            ReconnectStarted?.Invoke();

            // Everyone else is disconnected now: computers play for them until they come back (TryRejoin).
            foreach (var seat in Seats)
                if (!seat.IsBot && seat.ClientId != net.LocalClientId)
                {
                    seat.IsBot = true;
                    seat.Dropped = true;
                    ClientLeft?.Invoke(seat.ClientId);
                }

            float giveUp = Time.unscaledTime + RejoinSeconds;
            bool reopened = false;
            while (!reopened && Time.unscaledTime < giveUp)
            {
                while (net.ShutdownInProgress) yield return null;
                if (net.IsListening) net.Shutdown();
                while (net.ShutdownInProgress) yield return null;

                if (CurrentMode == Mode.Lan)
                {
                    string listen = LanDiscovery.LoopbackOnly ? "127.0.0.1" : "0.0.0.0";
                    transport.SetConnectionData(listen, LanPort, listen);
                    reopened = net.StartHost();
                }
                else
                {
                    var attempt = RehostOnline();
                    while (!attempt.IsCompleted) yield return null;
                    reopened = attempt.Result;
                }
                if (!reopened) yield return new WaitForSecondsRealtime(3f);
            }

            rehosting = false;
            Reconnecting = false;
            if (!reopened)
            {
                pendingClose = "Lost connection to the internet.";
                yield break;
            }
            if (Seats.Count > 0) { Seats[0].ClientId = net.LocalClientId; Seats[0].IsBot = false; Seats[0].Dropped = false; } // still a person
            Connected = true;
            Debug.Log("[Palace] net: game reopened" + (CurrentMode == Mode.Online ? " (code " + JoinCode + ")" : "") + "; waiting for players to come back");
            Reconnected?.Invoke();
        }

        /// <summary>A new online session for the same game, tagged with the original session id so players can find it.</summary>
        private async Task<bool> RehostOnline()
        {
            try
            {
                int gen = generation;
                await SignIn();
                if (session != null)
                {
                    // Same game, same code: the other phones get straight back in with the code they already have.
                    try
                    {
                        IHostSession host = session.AsHost();
                        try { await host.Network.StopNetworkAsync(); }
                        catch (Exception e) { Debug.Log("[Palace] net: stopping the old link: " + e.Message); }
                        if (gen != generation) return false;
                        float until = Time.realtimeSinceStartup + 5f;
                        while (net.ShutdownInProgress && Time.realtimeSinceStartup < until) await Task.Yield();
                        await host.Network.StartRelayNetworkAsync(new RelayNetworkOptions());
                        if (gen != generation) return false;
                        return true;
                    }
                    catch (Exception e) { Debug.Log("[Palace] net: couldn't reopen with the same code (" + e.Message + "), making a new game"); }
                }
                if (session != null) { try { await session.LeaveAsync(); } catch (Exception) { } session = null; }
                var options = new SessionOptions { MaxPlayers = MaxPlayers, IsPrivate = false }.WithRelayNetwork();
                options.SessionProperties["palace"] = new SessionProperty(resumeKey ?? "", VisibilityPropertyOptions.Public, PropertyIndex.String1);
                var made = await MultiplayerService.Instance.CreateSessionAsync(options);
                if (gen != generation) { _ = LeaveQuietly(made); return false; }
                session = made;
                JoinCode = session.Code;
                return true;
            }
            catch (Exception e)
            {
                Debug.Log("[Palace] net: reopening the game failed: " + e.Message);
                return false;
            }
        }

        // ------------------------------------------------------------------ the app being paused

        private float pausedAt = -1f;

        /// <summary>
        /// Phones pause the game when you switch apps or lock the screen, and the connection usually drops
        /// within seconds. Coming back after more than a few seconds, a player gets straight back in rather
        /// than waiting for the old connection to time out.
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused) { pausedAt = Time.realtimeSinceStartup; return; }
            float away = pausedAt < 0f ? 0f : Time.realtimeSinceStartup - pausedAt;
            pausedAt = -1f;
            if (away >= 8f) BackMidGame(away);
        }

        /// <summary>Back in the app after a while away, mid-game (from the pause event, or a long gap between frames).</summary>
        private void BackMidGame(float away)
        {
            if (!InGame || MatchOver || leavingOnPurpose) return;
            if (IsHost)
            {
                // Relay drops a connection that has been silent for about 10 seconds, but Unity can take another minute
                // to say so, and meanwhile nobody can get back in. Reopen the game straight away.
                if (CurrentMode == Mode.Online && away >= 10f && !rehosting)
                {
                    Debug.Log("[Palace] net: back after " + (int)away + "s away, reopening the game");
                    OnHostNetworkLost();
                }
                return;
            }
            if (Reconnecting) return;
            Debug.Log("[Palace] net: back after " + (int)away + "s away, getting back in");
            if (net.IsListening) net.Shutdown();
            StartReconnecting();
        }
    }
}
