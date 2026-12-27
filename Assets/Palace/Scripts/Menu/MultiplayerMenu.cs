using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Palace.Core;
using Palace.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Multiplayer screens: choose Wi-Fi or online, host or join, then the game room (players, ready status, computer players, Start).
    public class MultiplayerMenu : MonoBehaviour
    {
        private RectTransform root;
        private Action backToMain;
        private GameObject home, joinWifi, joinOnline, room;
        private TextMeshProUGUI homeMessage, joinWifiStatus, joinOnlineStatus, roomInfo, roomStatus;
        private RectTransform foundList, seatList;
        private TMP_InputField addressInput, codeInput, wifiCodeInput;
        private Button readyButton, startButton, addBotButton, removeBotButton;
        private GameObject modeButton, shareButton, copyButton;
        private TextMeshProUGUI modeText;
        private Button[] homeButtons;
        private bool connecting;
        private int shownCountdown = -2;
        private bool localReady;
        private bool lookingForGames;
        private float nextListRefresh;
        private RectTransform friendStrip;
        private readonly HashSet<ulong> seated = new HashSet<ulong>(); // who was in the room at the last refresh, so newcomers pop in
        private string roomNote;                                       // a message shown in the room for a few seconds
        private float roomNoteUntil;

        private NetSession Net => NetSession.GetOrCreate();

        public void Build(RectTransform menuRoot, Action onBack)
        {
            root = menuRoot;
            backToMain = onBack;
            BuildHome();
            BuildJoinWifi();
            BuildJoinOnline();
            BuildRoom();
            HideAll();
            Friends.Changed += RefreshStrip;
            FriendWatch.RoomsChanged += RefreshStrip;
        }

        public void Open(string message = null)
        {
            ShowOnly(home);
            homeMessage.text = Loc.T(message ?? "");
            RefreshStrip();
            NetSession.WarmUp(); // sign in to Unity in the background so online games start faster
        }

        public void HideAll() => ShowOnly(null);

        private void ShowOnly(GameObject screen)
        {
            foreach (var s in new[] { home, joinWifi, joinOnline, room }) s.SetActive(s == screen);
            var session = NetSession.Instance; // don't create the network object just for browsing menus
            if (screen != joinWifi && session != null && !session.IsHost) session.Discovery.Stop();
        }

        // screens

        private void BuildHome()
        {
            Transform p = Panel("Multiplayer", new Vector2(1280f, 880f), out home);

            UIKit.Label(p, "Your name", 28f, new Vector2(260f, 50f), new Vector2(-230f, 292f), TextAlignmentOptions.Right, UIKit.Muted, true);
            UIKit.NameInput(p, new Vector2(420f, 64f), new Vector2(130f, 292f));

            // Left, the main way to play: friends, with a join code. Right: anyone, with a random game.
            const float left = -305f, right = 305f;
            UIBuild.Image("Divider", p, null, new Color(1f, 1f, 1f, 0.14f), new Vector2(3f, 330f), new Vector2(0f, 82f)).raycastTarget = false;
            void Side(string title, string info, float x, Color colour)
            {
                UIKit.Label(p, title, 36f, new Vector2(560f, 50f), new Vector2(x, 234f), TextAlignmentOptions.Center, colour, true);
                var label = UIKit.Label(p, info, 21f, new Vector2(540f, 60f), new Vector2(x, 175f), TextAlignmentOptions.Center, UIKit.Muted);
                label.textWrappingMode = TextWrappingModes.Normal;
            }
            Side("Play with friends", "Join with one tap, or share a code.\nPays the same coins as Hard.", left, UIKit.Gold);
            Side("Play a random game", "Starts 30 seconds after someone joins.\nPays slightly less than Hard.", right, UIKit.Text);
            homeButtons = new[]
            {
                UIKit.Button(p, "Host a game", new Vector2(480f, 96f), new Vector2(left, 92f), HostOnline, true, 34f),
                UIKit.Button(p, "Join with a code", new Vector2(480f, 96f), new Vector2(left, -18f), () =>
                {
                    ShowOnly(joinOnline);
                    joinOnlineStatus.text = "";
                }, true, 34f),
                UIKit.Button(p, "Host a random game", new Vector2(440f, 78f), new Vector2(right, 92f), HostRandom),
                UIKit.Button(p, "Join a random game", new Vector2(440f, 78f), new Vector2(right, -10f), JoinRandom)
            };

            // Your friends: tap one who has a room open to join it, or anyone else to open a room and invite them.
            UIKit.Panel(p, new Vector2(1200f, 206f), new Vector2(0f, -192f), new Color(0f, 0f, 0f, 0.35f));
            friendStrip = UIBuild.Rect("Friends", p, new Vector2(1200f, 206f), new Vector2(0f, -192f));

            homeMessage = UIKit.Label(p, "", 24f, new Vector2(900f, 70f), new Vector2(110f, -362f), TextAlignmentOptions.Center, new Color(1f, 0.65f, 0.55f));
            homeMessage.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(p, "Back", new Vector2(220f, 74f), new Vector2(-480f, -362f), () =>
            {
                if (connecting && NetSession.Instance != null) NetSession.Instance.Leave(false); // changed your mind while it was connecting
                HideAll();
                backToMain();
            });
        }

        private void BuildJoinWifi()
        {
            Transform p = Panel("Join on Wi-Fi", new Vector2(1000f, 860f), out joinWifi);
            // 1. The code from the host's screen, 2. tap their game.
            UIKit.Label(p, "1. The host's 4-digit code:", 26f, new Vector2(420f, 50f), new Vector2(-210f, 280f), TextAlignmentOptions.Right, UIKit.Text, true);
            wifiCodeInput = UIKit.Input(p, new Vector2(220f, 70f), new Vector2(150f, 280f), "", "0000", 4, null);
            wifiCodeInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            UIKit.Label(p, "2. Tap their game:", 26f, new Vector2(900f, 40f), new Vector2(0f, 205f), TextAlignmentOptions.Center, UIKit.Text, true);
            foundList = UIBuild.Rect("Found", p, new Vector2(900f, 300f), new Vector2(0f, 30f));
            joinWifiStatus = UIKit.Label(p, "", 24f, new Vector2(900f, 60f), new Vector2(0f, -150f), TextAlignmentOptions.Center, UIKit.Muted);
            joinWifiStatus.textWrappingMode = TextWrappingModes.Normal;

            UIKit.Label(p, "Game not in the list? Type the address on the host's screen:", 22f, new Vector2(900f, 40f), new Vector2(0f, -205f), TextAlignmentOptions.Center, UIKit.Muted);
            addressInput = UIKit.Input(p, new Vector2(420f, 64f), new Vector2(-110f, -262f), "", "e.g. 192.168.1.20", 40, null);
            UIKit.Button(p, "Join", new Vector2(200f, 64f), new Vector2(230f, -262f), () => JoinWifi(addressInput.text), true);
            UIKit.Button(p, "Back", new Vector2(220f, 70f), new Vector2(0f, -360f), () => Open());
        }

        private void BuildJoinOnline()
        {
            Transform p = Panel("Join with a code", new Vector2(900f, 560f), out joinOnline);
            UIKit.Label(p, "Ask the host for their join code", 26f, new Vector2(800f, 40f), new Vector2(0f, 130f), TextAlignmentOptions.Center, UIKit.Muted);
            codeInput = UIKit.Input(p, new Vector2(420f, 76f), new Vector2(-60f, 50f), "", "Code", 12, null);
            // Paste: the code from the clipboard (on its own, or picked out of a pasted invite message).
            UIKit.Button(p, "Paste", new Vector2(150f, 76f), new Vector2(240f, 50f), PasteCode, false, 26f);
            UIKit.Button(p, "Join", new Vector2(260f, 76f), new Vector2(0f, -50f), JoinOnline, true);
            joinOnlineStatus = UIKit.Label(p, "", 24f, new Vector2(820f, 60f), new Vector2(0f, -120f), TextAlignmentOptions.Center, UIKit.Muted);
            joinOnlineStatus.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(p, "Back", new Vector2(220f, 70f), new Vector2(0f, -210f), () => Open());
        }

        private void BuildRoom()
        {
            Transform p = Panel("Game room", new Vector2(1200f, 960f), out room);
            roomInfo = UIKit.Label(p, "", 40f, new Vector2(1100f, 60f), new Vector2(-90f, 330f), TextAlignmentOptions.Center, UIKit.Text, true);
            // Send the code to friends with the phone's share sheet (WhatsApp, Messages...); on PC it's copied instead.
            shareButton = UIKit.Button(p, "Share code", new Vector2(200f, 64f), new Vector2(460f, 330f), ShareCode, true, 24f).gameObject;
            // ...or just copy the code, to paste into any chat. The game keeps the room open while you're in another app.
            copyButton = UIKit.Button(p, "Copy", new Vector2(140f, 64f), new Vector2(280f, 330f), CopyCode, false, 24f).gameObject;
            seatList = UIBuild.Rect("Seats", p, new Vector2(1120f, 520f), new Vector2(0f, 20f));
            roomStatus = UIKit.Label(p, "", 24f, new Vector2(1100f, 40f), new Vector2(0f, -275f), TextAlignmentOptions.Center, UIKit.Muted);

            addBotButton = UIKit.Button(p, "+ Computer player", new Vector2(300f, 70f), new Vector2(-330f, -350f), () => Net.AddBot());
            removeBotButton = UIKit.Button(p, "- Computer player", new Vector2(300f, 70f), new Vector2(-10f, -350f), () => Net.RemoveBot());
            startButton = UIKit.Button(p, "Start game", new Vector2(280f, 70f), new Vector2(320f, -350f), () => Net.StartGame(), true);
            // The room's house rules: everyone sees them, only the host can change them.
            modeText = UIKit.Label(p, "", 26f, new Vector2(620f, 56f), new Vector2(15f, -420f), TextAlignmentOptions.Center, UIKit.Gold, true);
            modeButton = UIKit.Button(p, "House rules", new Vector2(220f, 66f), new Vector2(480f, -420f),
                () => GameModePanel.Open(p, () => Mathf.Max(2, Net.Seats.Count), () => { Net.ModeChanged(); RefreshRoom(); }), false, 24f).gameObject;

            readyButton = UIKit.Button(p, "I'm ready", new Vector2(300f, 70f), new Vector2(160f, -350f), () =>
            {
                localReady = !localReady;
                Net.SetReady(localReady);
                RefreshRoom();
            }, true);
            UIKit.Button(p, "Leave", new Vector2(200f, 70f), new Vector2(-480f, -420f), () =>
            {
                Net.Leave();
                Open();
            });
        }

        // actions

        private void HostWifi()
        {
            if (Net.HostLan(GameSettings.PlayerName)) EnterRoom();
            else Open(Net.LastError);
        }

        private void OpenJoinWifi()
        {
            ShowOnly(joinWifi);
            joinWifiStatus.text = Loc.T("Looking for games...");
            lookingForGames = true;
            Net.Discovery.StartListening();
            RefreshFound();
        }

        private void JoinWifi(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return;
            string code = wifiCodeInput.text.Trim();
            if (code.Length != 4)
            {
                joinWifiStatus.text = Loc.T("First type the 4-digit code from the host's screen.");
                return;
            }
            lookingForGames = false;
            joinWifiStatus.text = Loc.F("Connecting to {0}...", address);
            if (!Net.JoinLan(address.Trim(), GameSettings.PlayerName, code))
            {
                joinWifiStatus.text = Loc.T(Net.LastError);
                return;
            }
            StartCoroutine(WaitForRoom(joinWifiStatus));
        }

        private void HostOnline()
        {
            Net.InviteNext(null);
            Connect("Creating an online game...", () => Net.HostOnline(GameSettings.PlayerName));
        }

        // Tapped a friend: open a room with an invite for them.
        public void InviteFriend(string id)
        {
            var f = Friends.Find(id);
            if (f == null || connecting) return;
            Net.InviteNext(id);
            Note(Loc.F("{0} sees your invite if Shedhead is open. If not, press Share code.", f.name), 14f);
            Connect("Creating an online game...", () => Net.HostOnline(GameSettings.PlayerName));
        }

        // Straight into a friend's room, no code needed.
        public void JoinFriend(FriendRoom r) => Enter(Loc.F("Joining {0}'s game...", r.Name), () => Net.JoinFriend(r, GameSettings.PlayerName));

        // Straight into a room from a link.
        public void JoinCode(string code) => Enter(Loc.T("Joining..."), () => Net.JoinOnline(code, GameSettings.PlayerName));

        private async void Enter(string message, Func<System.Threading.Tasks.Task<bool>> join)
        {
            if (connecting) return;
            connecting = true;
            foreach (var b in homeButtons) b.interactable = false;
            homeMessage.text = message;
            bool ok = await join();
            if (this == null) return;
            connecting = false;
            foreach (var b in homeButtons) b.interactable = true;
            if (ok) StartCoroutine(WaitForRoom(homeMessage));
            else homeMessage.text = Loc.T(Net.LastError ?? "");
        }

        private void Note(string text, float seconds)
        {
            roomNote = text;
            roomNoteUntil = Time.unscaledTime + seconds;
            CancelInvoke(nameof(RefreshRoom));
            Invoke(nameof(RefreshRoom), seconds + 0.1f); // then back to the usual status line
        }

        // The row of friends on the multiplayer screen.
        private void RefreshStrip()
        {
            if (this == null || friendStrip == null || !home.activeInHierarchy) return;
            foreach (Transform child in friendStrip) Destroy(child.gameObject);
            var friends = FriendsUI.Ordered().Take(6).ToList();
            const float wide = 160f, step = 170f;
            float x = friends.Count == 0 ? -500f : -(friends.Count * step) * 0.5f;
            var add = FriendsUI.Tile(friendStrip, new Vector2(wide, 186f), new Vector2(x, 0f), new Color(0.2f, 0.16f, 0.08f, 0.9f), () => FriendsUI.AddFriend(home.transform));
            UIKit.Label(add.transform, "+", 84f, new Vector2(wide, 100f), new Vector2(0f, 28f), TextAlignmentOptions.Center, UIKit.Gold, true);
            FriendsUI.Fit(add.transform, "Add a friend", 24f, new Vector2(wide - 12f, 40f), new Vector2(0f, -58f), UIKit.Gold);
            if (friends.Count == 0)
            {
                var tip = UIKit.Label(friendStrip, "Your friends live here. Swap friend codes, or play together once, and after that it's one tap to play.", 28f, new Vector2(940f, 120f), new Vector2(90f, 0f),
                    TextAlignmentOptions.Left, UIKit.Text);
                tip.textWrappingMode = TextWrappingModes.Normal;
                return;
            }
            foreach (var f in friends)
            {
                x += step;
                var r = FriendWatch.RoomOf(f.id);
                bool join = r != null && r.CanJoin, busy = r != null && !join;
                string id = f.id, name = f.name;
                var tile = FriendsUI.Tile(friendStrip, new Vector2(wide, 186f), new Vector2(x, 0f), join ? new Color(0.12f, 0.34f, 0.18f, 0.95f) : new Color(0f, 0f, 0f, 0.45f), () =>
                {
                    if (join) JoinFriend(r);
                    else if (busy) homeMessage.text = Loc.F("{0} is in a game. Try again in a few minutes!", name);
                    else InviteFriend(id);
                });
                FriendsUI.Avatar(tile.transform, f.avatar, f.frame, f.name, new Vector2(0f, 34f), 84f);
                FriendsUI.Fit(tile.transform, f.name ?? "?", 24f, new Vector2(wide - 12f, 34f), new Vector2(0f, -32f), UIKit.Text);
                FriendsUI.Pill(tile.transform, join ? "Join" : busy ? "Playing" : "Invite", join ? FriendsUI.Online : busy ? new Color(0.35f, 0.3f, 0.2f) : UIKit.Gold, new Vector2(130f, 40f), new Vector2(0f, -68f), busy ? UIKit.Text : UIKit.Ink);
                if (join) tile.gameObject.AddComponent<Pulse>();
            }
        }

        // One seat in the room: the player's picture, name, level and whether they're ready. Empty seats invite someone.
        private void SeatTile(int i, int count, NetSession net)
        {
            bool oneRow = count <= 5;
            float scale = oneRow ? 1.14f : 1f;
            int inRow = oneRow ? count : i < 5 ? 5 : count - 5;
            var spot = UIBuild.Rect("Seat", seatList, new Vector2(190f, 240f), new Vector2((i % 5 - (inRow - 1) * 0.5f) * 206f * scale, oneRow ? 0f : i < 5 ? 130f : -126f));
            spot.localScale = Vector3.one * scale;
            if (i >= net.Seats.Count)
            {
                bool canInvite = shareButton.activeSelf;
                var empty = FriendsUI.Tile(spot, new Vector2(190f, 240f), Vector2.zero, new Color(0f, 0f, 0f, 0.22f), canInvite ? Invite : (Action)null);
                UIKit.Label(empty.transform, canInvite ? "+" : "...", 90f, new Vector2(180f, 110f), new Vector2(0f, 30f), TextAlignmentOptions.Center, canInvite ? UIKit.Gold : UIKit.Muted, true);
                FriendsUI.Fit(empty.transform, canInvite ? "Invite" : "Empty seat", 26f, new Vector2(176f, 40f), new Vector2(0f, -62f), canInvite ? UIKit.Gold : UIKit.Muted);
                return;
            }
            LobbySeat s = net.Seats[i];
            bool me = i == net.LocalPlayerIndex;
            var tile = FriendsUI.Tile(spot, new Vector2(190f, 240f), Vector2.zero, me ? new Color(0.36f, 0.28f, 0.1f, 0.95f) : new Color(0f, 0f, 0f, 0.45f), null);
            var who = s.IsBot ? Characters.Find(s.Name) : null;
            FriendsUI.Avatar(tile.transform, s.Avatar, s.Frame, s.Name, new Vector2(0f, 46f), 100f, who != null ? CharacterArt.Get(who.Picture) : null);
            if (i == 0) UIBuild.Image("Host", tile.transform, BurnArt.GoldCrown, Color.white, Vector2.one * 54f, new Vector2(0f, 112f)).raycastTarget = false;
            FriendsUI.Fit(tile.transform, (s.IsBot ? "" : Crew.TagPrefix(s.CrewTag, s.CrewColour)) + s.Name, 27f, new Vector2(176f, 38f), new Vector2(0f, -32f), me ? UIKit.Gold : UIKit.Text);
            FriendsUI.Fit(tile.transform, s.IsBot ? Loc.T("computer") : (s.Level > 0 ? Loc.F("Lv {0}", s.Level) : "") + (i == 0 ? "  " + Loc.T("(host)") : me ? "  " + Loc.T("you") : ""), 20f, new Vector2(176f, 28f), new Vector2(0f, -60f), UIKit.Muted);
            FriendsUI.Pill(tile.transform, s.Ready ? "Ready" : "Not ready", s.Ready ? FriendsUI.Online : new Color(0.45f, 0.26f, 0.16f), new Vector2(150f, 40f), new Vector2(0f, -93f), s.Ready ? UIKit.Ink : UIKit.Text);
            if (!s.IsBot && seated.Count > 0 && !seated.Contains(s.ClientId)) // someone just walked in
            {
                AudioManager.Play(Sfx.Pop, 0.9f);
                CoroutineHost.Run(Tween.Run(0.45f, t => { if (tile != null) tile.transform.localScale = Vector3.one * UIMotion.BackOut(t); }, t => t));
            }
        }

        private void Invite()
        {
            if (Net.IsHost) FriendsUI.InviteFriends(room.transform, ShareCode);
            else ShareCode();
        }
        private void HostRandom() => Connect("Opening a random game...", () => Net.HostRandom(GameSettings.PlayerName));
        private void JoinRandom() => Connect("Looking for a random game to join...", () => Net.JoinRandom(GameSettings.PlayerName));

        private async void Connect(string message, Func<System.Threading.Tasks.Task<bool>> start)
        {
            if (connecting) return;
            connecting = true;
            foreach (var b in homeButtons) b.interactable = false;
            homeMessage.text = Loc.T(message);
            bool ok = await start();
            if (this == null) return;
            connecting = false;
            foreach (var b in homeButtons) b.interactable = true;
            if (ok) EnterRoom();
            else homeMessage.text = Loc.T(Net.LastError ?? "");
        }

        private async void JoinOnline()
        {
            if (string.IsNullOrWhiteSpace(codeInput.text)) return;
            joinOnlineStatus.text = Loc.T("Joining...");
            bool ok = await Net.JoinOnline(codeInput.text, GameSettings.PlayerName);
            if (this == null) return;
            if (!ok)
            {
                joinOnlineStatus.text = Loc.T(Net.LastError);
                return;
            }
            StartCoroutine(WaitForRoom(joinOnlineStatus));
        }

        private IEnumerator WaitForRoom(TextMeshProUGUI status)
        {
            bool wifi = Net.CurrentMode == NetSession.Mode.Lan;
            float until = Time.unscaledTime + 12f;
            while (!Net.Connected && Time.unscaledTime < until && Net.CurrentMode != NetSession.Mode.None) yield return null;
            if (Net.Connected) EnterRoom();
            else
            {
                string why = Net.LastCloseReason; // the host's reason, if it turned us away (wrong code, game full...)
                Net.Leave(false);
                status.text = Loc.T(why ?? (wifi ? "Couldn't reach that game. Are you on the same Wi-Fi?" : "Couldn't reach that game. Check your internet and try again."));
            }
        }

        private void EnterRoom()
        {
            localReady = false;
            seated.Clear();
            ShowOnly(room);
            Net.LobbyChanged -= RefreshRoom;
            Net.LobbyChanged += RefreshRoom;
            Net.Disconnected -= OnDisconnected;
            Net.Disconnected += OnDisconnected;
            Net.ReconnectStarted -= RefreshRoom;
            Net.ReconnectStarted += RefreshRoom;
            Net.Reconnected -= OnBackInRoom;
            Net.Reconnected += OnBackInRoom;
            RefreshRoom();
        }

        // Back in the room after the connection dropped (e.g. the host was in another app): ready again if you were.
        private void OnBackInRoom()
        {
            if (this == null) return;
            if (localReady && !Net.IsHost) Net.SetReady(true);
            RefreshRoom();
        }

        private void OnDisconnected(string reason)
        {
            if (this == null) return;
            Open(reason);
        }

        private void OnDestroy()
        {
            Friends.Changed -= RefreshStrip;
            FriendWatch.RoomsChanged -= RefreshStrip;
            if (NetSession.Instance == null) return;
            NetSession.Instance.LobbyChanged -= RefreshRoom;
            NetSession.Instance.Disconnected -= OnDisconnected;
            NetSession.Instance.ReconnectStarted -= RefreshRoom;
            NetSession.Instance.Reconnected -= OnBackInRoom;
        }

        // refresh

        private void Update()
        {
            if (joinWifi.activeSelf && Time.unscaledTime >= nextListRefresh)
            {
                nextListRefresh = Time.unscaledTime + 0.5f;
                RefreshFound();
            }
            var net = NetSession.Instance;
            if (net != null && net.IsRandom && room.activeSelf && net.StartsIn != shownCountdown)
            {
                shownCountdown = net.StartsIn;
                roomStatus.text = RandomStatus(net);
            }
        }

        private void RefreshFound()
        {
            foreach (Transform child in foundList) Destroy(child.gameObject);
            var games = Net.Discovery.Games.ToList();
            for (int i = 0; i < games.Count && i < 4; i++)
            {
                var g = games[i];
                string label = g.Players == 1 ? Loc.F("{0}'s game   (1 player)", g.HostName) : Loc.F("{0}'s game   ({1} players)", g.HostName, g.Players);
                UIKit.Button(foundList, label, new Vector2(760f, 64f), new Vector2(0f, 110f - i * 74f), () => JoinWifi(g.Address), true, 26f);
            }
            if (games.Count == 0 && lookingForGames)
                joinWifiStatus.text = Loc.T("Looking for games... (the host must be on the same Wi-Fi)");
        }

        // Shares the join code (and where to get the game) with the phone's share sheet.
        private void ShareCode()
        {
            string code = Net.JoinCode;
            if (string.IsNullOrEmpty(code)) return;
            string text = InviteLinks.Live
                ? Loc.T("Play Shedhead with me! Tap to join my game:") + "\n" + InviteLinks.JoinLink(code) + "\n" + Loc.F("Or open the game, tap Multiplayer, then Join with a code and type {0}", code)
                : Loc.F("Play Shedhead with me! Open the game, tap Multiplayer, then Join with a code and type {0}", code)
                          + "\n" + Loc.T("Get the game:") + " " + NativeShare.StoreLink;
            bool sheet = NativeShare.Share(text, Loc.T("Share the join code"));
            if (!sheet) { Note(Loc.T("Copied! Paste it in a message to your friends."), 4f); RefreshRoom(); }
        }

        // Copies the join code on its own.
        private void CopyCode()
        {
            string code = Net.JoinCode;
            if (string.IsNullOrEmpty(code)) return;
            NativeShare.Copy(code);
            Note(Loc.F("Copied {0}! Paste it to your friends. The room stays open while you do.", code), 4f);
            RefreshRoom();
        }

        // Join screen: fill in a code from the clipboard.
        private void PasteCode()
        {
            string code = NativeShare.PasteCode();
            if (code == null) { joinOnlineStatus.text = Loc.T("No code to paste. Copy the code from your friend's message first."); return; }
            codeInput.text = code;
            joinOnlineStatus.text = "";
        }

        private void RefreshRoom()
        {
            if (this == null || room == null || !room.activeSelf) return;
            var net = Net;
            roomInfo.text = net.IsRandom ? Loc.T("Random game") : net.CurrentMode == NetSession.Mode.Online
                ? Loc.T("Join code:") + "  <color=#F2C24D>" + net.JoinCode + "</color>"
                : (net.IsHost
                    ? Loc.T("Wi-Fi code:") + "  <color=#F2C24D>" + net.LanCode + "</color>   <size=60%>(" + net.HostAddress + ")</size>"
                    : Loc.T("Connected on Wi-Fi"));

            shareButton.SetActive(!net.IsRandom && net.CurrentMode == NetSession.Mode.Online && !string.IsNullOrEmpty(net.JoinCode));
            copyButton.SetActive(shareButton.activeSelf);
            foreach (Transform child in seatList) Destroy(child.gameObject);
            int seats = Mathf.Min(net.RoomLimit, Mathf.Max(net.IsRandom ? net.RoomLimit : 5, net.Seats.Count + 1));
            for (int i = 0; i < seats; i++) SeatTile(i, seats, net);
            seated.Clear();
            foreach (var s in net.Seats) if (!s.IsBot) seated.Add(s.ClientId);
            bool host = net.IsHost;
            addBotButton.gameObject.SetActive(host);
            modeButton.SetActive(host && !net.IsRandom); // random games always use the standard rules
            HouseRules mode = host ? net.RoomRules : net.HostRules ?? new HouseRules();
            modeText.text = GameModes.Summary(mode, Mathf.Max(2, net.Seats.Count));
            removeBotButton.gameObject.SetActive(host);
            startButton.gameObject.SetActive(host);
            readyButton.gameObject.SetActive(!host && !net.IsRandom);
            startButton.interactable = net.CanStart;
            UIKit.SetButtonLabel(readyButton, localReady ? "Not ready" : "I'm ready");
            UIKit.SetButtonStyle(readyButton, !localReady);

            int humans = net.Seats.Count(s => !s.IsBot);
            roomStatus.text = net.Reconnecting
                ? (host ? Loc.T("Reopening the room (same code)...") : Loc.T("Getting back into the room..."))
                : net.IsRandom ? RandomStatus(net)
                : Time.unscaledTime < roomNoteUntil ? roomNote
                : !string.IsNullOrEmpty(net.RoomNotice) ? Loc.T(net.RoomNotice)
                : host
                ? (net.Seats.Count < 2 ? Loc.T("Waiting for players to join (or add computer players)")
                    : net.CanStart ? Loc.F("{0} players. Everyone is ready!", net.Seats.Count) : Loc.T("Waiting for everyone to be ready"))
                : humans == 1 ? Loc.T("Waiting for the host to start (1 person here)") : Loc.F("Waiting for the host to start ({0} people here)", humans);
        }

        private static string RandomStatus(NetSession net) =>
            net.FindingRandom ? Loc.T("Found a game! Joining...")
            : net.StartsIn >= 0 ? Loc.F("Starting in {0}...", net.StartsIn)
            : !net.IsHost ? Loc.T("The game starts in a few seconds...")
            : Loc.T("Waiting for someone to join... You can add computer players and start any time.");

        private Transform Panel(string title, Vector2 size, out GameObject screen)
        {
            screen = UIBuild.Stretch(title, root).gameObject;
            Transform panel = UIKit.FullPanel(screen.transform, size);
            UIKit.Label(panel, title, 54f, new Vector2(size.x - 60f, 80f), new Vector2(0f, size.y * 0.5f - 60f),
                TextAlignmentOptions.Center, UIKit.Gold, true);
            return panel;
        }

        // testing only

        // Automated network test: "-palace-net host" hosts on this computer and starts once someone joins.
        public IEnumerator RunNetTest(string role, int players)
        {
            LanDiscovery.LoopbackOnly = true;
            string[] args = System.Environment.GetCommandLineArgs();
            int fake = System.Array.IndexOf(args, "-palace-fake-version"); // pretend to be an older/newer copy
            if (fake >= 0 && fake + 1 < args.Length && int.TryParse(args[fake + 1], out int v)) NetProtocol.VersionOverride = v;
            yield return new WaitForSecondsRealtime(0.5f);
            if (role == "online-host" || role == "online-join")
            {
                // Online test through Unity Lobby + Relay.
                int at = System.Array.IndexOf(args, "-palace-codefile");
                string codeFile = at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
                if (codeFile != null && AutoPlayHarness.AgainRound > 0) codeFile += ".again"; // -palace-netagain: the second game has a new code
                Debug.Log("[NetTest] " + role + (AutoPlayHarness.AgainRound > 0 ? " (second game, after going back to the menu)" : ""));
                if (role == "online-host")
                {
                    var hosting = Net.HostOnline("Host");
                    while (!hosting.IsCompleted) yield return null;
                    if (!hosting.Result) { Debug.Log("[NetTest] online host failed: " + Net.LastError); yield break; }
                    Debug.Log("[NetTest] online code " + Net.JoinCode);
                    if (codeFile != null) { System.IO.File.WriteAllText(codeFile + ".tmp", Net.JoinCode); System.IO.File.Move(codeFile + ".tmp", codeFile); } // appears whole
                    EnterRoom();
                    int shotAt = System.Array.IndexOf(args, "-palace-roomshot"); // testing: a picture of the room with its join code
                    if (shotAt >= 0 && shotAt + 1 < args.Length) { yield return new WaitForSecondsRealtime(1.2f); TestShots.Capture(args[shotAt + 1]); Debug.Log("[NetTest] room shot"); }
                    while (Net.Seats.Count(s => !s.IsBot) < 2) yield return null;
                    int waitAt = System.Array.IndexOf(args, "-palace-hostwait"); // testing: stay in the room a while (e.g. to be frozen, like a phone in the background)
                    if (waitAt >= 0 && waitAt + 1 < args.Length && float.TryParse(args[waitAt + 1], out float hostWait))
                    {
                        Debug.Log("[NetTest] waiting in the room for " + hostWait + "s");
                        yield return new WaitForSecondsRealtime(hostWait);
                        while (Net.Seats.Count(s => !s.IsBot) < 2) yield return null;
                    }
                    while (Net.Seats.Count < players) Net.AddBot();
                    while (!Net.CanStart) yield return null;
                    yield return new WaitForSecondsRealtime(0.5f);
                    Debug.Log("[NetTest] host starting with " + Net.Seats.Count + " players");
                    Net.StartGame();
                }
                else
                {
                    string code = null;
                    while (code == null) // the host writes the file once its game exists
                    {
                        try { if (codeFile != null && System.IO.File.Exists(codeFile)) code = System.IO.File.ReadAllText(codeFile).Trim(); }
                        catch (System.IO.IOException) { }
                        if (code == null) yield return null;
                    }
                    Debug.Log("[NetTest] joining online with code " + code);
                    var joining = Net.JoinOnline(code, "Guest");
                    while (!joining.IsCompleted) yield return null;
                    if (!joining.Result) { Debug.Log("[NetTest] online join failed: " + Net.LastError); yield break; }
                    float until = Time.unscaledTime + 20f;
                    while (!Net.Connected && Time.unscaledTime < until) yield return null;
                    if (!Net.Connected) { Debug.Log("[NetTest] online join never connected"); yield break; }
                    EnterRoom();
                    yield return new WaitForSecondsRealtime(0.3f);
                    localReady = true;
                    Net.SetReady(true);
                    Debug.Log("[NetTest] joined online and ready");
                }
                yield break;
            }
            if (role == "friend-host" || role == "friend-join") // one opens a room, the other sees it on the friends list and joins with no code
            {
                bool hosts = role == "friend-host";
                string mine = Friends.MyId, theirs = mine.Substring(0, mine.Length - 1) + (hosts ? "B" : "A"); // run with -palace-profile A and B
                bool byCode = System.Array.IndexOf(args, "-palace-bycode") >= 0; // the host only knows the guest's friend code, and the guest doesn't know the host at all
                if (byCode)
                {
                    theirs = mine.Substring(0, 15) + (hosts ? "b" : "a");
                    Friends.Forget(theirs); // start as strangers
                    if (hosts)
                    {
                        var added = Friends.AddByCode("Add me on Shedhead!\nGuest#" + Friends.CodeOf(theirs) + "\nGet the game: https://example.test");
                        Debug.Log("[FriendTest] added by code: " + added.ok + " (" + added.message + "), right person: " + (Friends.HasSent(theirs) || Friends.Find(theirs) != null) + ", a wrong letter is turned down: " + !Friends.AddByCode("K3M9Q-7TXWA-2BCD").ok);
                    }
                    else { Friends.CodeShared(); Debug.Log("[FriendTest] my code is " + (Friends.CodeOf(mine).Length == 16 ? "the right length" : "WRONG") + ", friends before: " + (Friends.Find(theirs) != null)); }
                    float asking = Time.unscaledTime, until = asking + 45f;
                    while (Friends.Find(theirs) == null && Time.unscaledTime < until)
                    {
                        if (!hosts && Friends.HasAsked(theirs))
                        {
                            Debug.Log("[FriendTest] request arrived from " + Friends.FindAnyone(theirs).name + " after " + (Time.unscaledTime - asking).ToString("0") + "s");
                            yield return new WaitForSecondsRealtime(1.5f);
                            Friends.Accept(theirs);
                        }
                        yield return null;
                    }
                    Debug.Log("[FriendTest] friends now: " + (Friends.Find(theirs) != null) + " after " + (Time.unscaledTime - asking).ToString("0") + "s");
                    if (!hosts) yield return new WaitForSecondsRealtime(24f); // long enough for the answer to be collected
                }
                else Friends.AddForTesting(theirs, hosts ? "Guest" : "Host");
                int picture = System.Array.IndexOf(args, "-palace-roomshot");
                if (hosts)
                {
                    Net.InviteNext(theirs);
                    var opening = Net.HostOnline("Host");
                    while (!opening.IsCompleted) yield return null;
                    if (!opening.Result) { Debug.Log("[FriendTest] FAILED to host: " + Net.LastError); yield break; }
                    EnterRoom();
                    Debug.Log("[FriendTest] room open, invited my friend");
                    while (Net.Seats.Count(s => !s.IsBot) < 2) yield return null;
                    while (Net.Seats.Count < players) Net.AddBot();
                    while (!Net.CanStart) yield return null;
                    yield return new WaitForSecondsRealtime(1f);
                    if (picture >= 0 && picture + 1 < args.Length) TestShots.Capture(args[picture + 1]);
                    yield return new WaitForSecondsRealtime(2f);
                    Debug.Log("[FriendTest] host starting with " + Net.Seats.Count + " players");
                    Net.StartGame();
                    yield break;
                }
                float giveUp = Time.unscaledTime + 60f;
                FriendRoom found = null;
                while (found == null && Time.unscaledTime < giveUp)
                {
                    var looking = NetSession.FindFriendRooms();
                    while (!looking.IsCompleted) yield return null;
                    if (looking.Exception != null) Debug.Log("[FriendTest] looking: " + looking.Exception.GetBaseException().Message);
                    else found = looking.Result.Find(r => r.HostKey == Friends.KeyOf(theirs) && r.CanJoin && (byCode || r.Friend != null));
                    if (found == null) yield return new WaitForSecondsRealtime(3f);
                }
                if (found == null) { Debug.Log("[FriendTest] FAILED: never saw the room"); yield break; }
                Debug.Log("[FriendTest] saw " + found.Name + "'s room, " + found.Players + " of " + found.Max + ", invited me=" + found.InvitedMe);
                JoinFriend(found);
                while (!room.activeSelf && Time.unscaledTime < giveUp) yield return null;
                if (!room.activeSelf) { Debug.Log("[FriendTest] FAILED to join: " + homeMessage.text); yield break; }
                yield return new WaitForSecondsRealtime(0.5f);
                localReady = true;
                Net.SetReady(true);
                Debug.Log("[FriendTest] joined with no code and ready");
                yield break;
            }
            if (role == "random-leave") // nobody to join, then host and leave again: the screen shouldn't show a connection error
            {
                var alone = Net.JoinRandom("Guest");
                while (!alone.IsCompleted) yield return null;
                Debug.Log("[NetTest] joined with nothing open: " + alone.Result + " (" + Net.LastError + ")");
                var hosting = Net.HostRandom("Host");
                while (!hosting.IsCompleted) yield return null;
                EnterRoom();
                yield return new WaitForSecondsRealtime(2f);
                Net.Leave();
                Open();
                yield return new WaitForSecondsRealtime(4f);
                Debug.Log("[NetTest] after leaving the room, the screen says: '" + homeMessage.text + "'");
                Application.Quit();
                yield break;
            }
            if (role == "random-host" || role == "random-join") // one hosts and the other finds it, and the game starts by itself
            {
                if (role == "random-join") yield return new WaitForSecondsRealtime(8f); // let the other one open its room
                var finding = role == "random-host" ? Net.HostRandom("Host") : Net.JoinRandom("Guest");
                while (!finding.IsCompleted) yield return null;
                if (!finding.Result) { Debug.Log("[NetTest] random game failed: " + Net.LastError); yield break; }
                EnterRoom();
                Debug.Log("[NetTest] in a random room as " + (Net.IsHost ? "host" : "guest"));
                if (role == "random-join" && System.Array.IndexOf(args, "-palace-joinagain") >= 0) // leave after a few seconds, then come back
                {
                    yield return new WaitForSecondsRealtime(6f);
                    Net.Leave();
                    Open();
                    Debug.Log("[NetTest] left the random room");
                    yield return new WaitForSecondsRealtime(6f);
                    var again = Net.JoinRandom("Guest");
                    while (!again.IsCompleted) yield return null;
                    if (!again.Result) { Debug.Log("[NetTest] joining again failed: " + Net.LastError); yield break; }
                    EnterRoom();
                    Debug.Log("[NetTest] joined the random room again");
                }
                int shot = System.Array.IndexOf(args, "-palace-roomshot");
                while (Net.StartsIn < 0) yield return null;
                Debug.Log("[NetTest] countdown showing " + Net.StartsIn);
                yield return new WaitForSecondsRealtime(3f);
                if (shot >= 0 && shot + 1 < args.Length) TestShots.Capture(args[shot + 1]);
                Debug.Log("[NetTest] countdown now " + Net.StartsIn);
                yield break;
            }
            if (role == "host")
            {
                if (!Net.HostLan("Host")) yield break;
                EnterRoom();
                while (Net.Seats.Count(s => !s.IsBot) < 2) yield return null;
                while (Net.Seats.Count < players) Net.AddBot();
                while (!Net.CanStart) yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
                Debug.Log("[NetTest] host starting with " + Net.Seats.Count + " players");
                Net.StartGame();
            }
            else
            {
                OpenJoinWifi();
                while (!Net.Discovery.Games.Any()) yield return null;
                var g = Net.Discovery.Games.First();
                Debug.Log("[NetTest] found " + g.HostName + "'s game at " + g.Address);
                // "-palace-wrongcode": try a wrong code first and check the host turns us away.
                if (System.Array.IndexOf(args, "-palace-wrongcode") >= 0)
                {
                    wifiCodeInput.text = "9999";
                    JoinWifi(g.Address);
                    float until = Time.unscaledTime + 6f;
                    while (Net.LastCloseReason == null && Time.unscaledTime < until) yield return null;
                    yield return new WaitForSecondsRealtime(0.5f);
                    Debug.Log("[NetTest] wrong code turned away: " + (!Net.Connected) + " (screen says: " + joinWifiStatus.text + ")");
                    yield return new WaitForSecondsRealtime(1f);
                    OpenJoinWifi();
                    while (!Net.Discovery.Games.Any()) yield return null;
                }
                wifiCodeInput.text = "1234"; // test hosts use a fixed code
                JoinWifi(g.Address);
                while (!room.activeSelf) yield return null;
                yield return new WaitForSecondsRealtime(0.3f);
                localReady = true;
                Net.SetReady(true);
                Debug.Log("[NetTest] joined and ready");
            }
        }
    }
}
