using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Palace.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Looks for friends' open rooms and friend requests, and drops a banner with a button ("Mia invited you to play!"). In a game against computers only invites show.
    public sealed class FriendWatch : MonoBehaviour
    {
        private const float LookEvery = 10f, SlowLook = 60f, ShowFor = 25f;
        private const string StreakShownKey = "palace.friends.streakshown";

        public static List<FriendRoom> Rooms { get; private set; } = new List<FriendRoom>();
        public static event Action RoomsChanged;

        public Func<bool> CanShow;            // the menu is up with nothing over it
        public Action<FriendRoom> OnJoin;
        public Action<string> OnInvite;       // a friend's id
        public Action OnLink;                 // in a game: a notification or link was tapped
        public bool InGame;                   // over a game against computers
        public static FriendRoom JoinNext;    // the invite you accepted there: the main menu joins it
        private static readonly Queue<Friends.Friend> accepted = new Queue<Friends.Friend>();

        private static readonly HashSet<string> seen = new HashSet<string>(); // rooms already shown (again if they then invite you)
        private static string summary = "";
        private RectTransform root;
        private GameObject banner;
        private string bannerRoom, bannerAsk;
        public static float AsksSeen = -1f; // when the Pending box was last looked at (its banner isn't needed then)
        private float bannerUntil, nextCheck;

        public static bool TestHold; // testing only: keep the sample rooms

        public static FriendRoom RoomOf(string friendId) => Rooms.Find(r => r.Friend != null && r.Friend.id == friendId);

        public void Begin(RectTransform menuRoot)
        {
            root = menuRoot;
            Friends.Accepted -= OnAccepted;
            Friends.Accepted += OnAccepted;
            StartCoroutine(Look());
        }

        private static void OnAccepted(Friends.Friend f) => accepted.Enqueue(f);

        private static bool InRoom => NetSession.Instance != null && NetSession.Instance.CurrentMode != NetSession.Mode.None;

        private IEnumerator Look()
        {
            int failed = 0, round = 0;
            yield return new WaitForSecondsRealtime(1.5f);
            while (true)
            {
                if (TestHold) { yield return new WaitForSecondsRealtime(1f); continue; }
                if (InRoom) SetRooms(new List<FriendRoom>());
                else if (Friends.Social)
                {
                    var looking = NetSession.FindFriendRooms();
                    while (!looking.IsCompleted) yield return null;
                    if (looking.Exception == null && !looking.IsCanceled) { failed = 0; if (!InRoom) SetRooms(looking.Result); }
                    else if (++failed == 1) Debug.Log("[Friends] couldn't look for rooms: " + looking.Exception?.GetBaseException().Message);
                    if (failed == 0 && !InRoom)
                    {
                        var cloud = NetSession.SyncCloud();
                        while (!cloud.IsCompleted) yield return null;
                    }
                    if (failed == 0 && !InRoom && (round++ % 2 == 0 || Friends.Outgoing.Length > 0))
                    {
                        yield return new WaitForSecondsRealtime(2f); // two searches in a row get turned away
                        var asking = NetSession.SyncRequests();
                        while (!asking.IsCompleted) yield return null;
                        if (asking.Exception != null) Debug.Log("[Friends] couldn't look for requests: " + asking.Exception.GetBaseException().Message);
                    }
                }
                // Offline: look less often. A request or answer just made goes out at once.
                float next = Time.unscaledTime + (failed > 2 ? SlowLook : LookEvery);
                string sent = Friends.Outgoing;
                yield return new WaitForSecondsRealtime(2f);
                while (Time.unscaledTime < next && Friends.Outgoing == sent) yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        public static void SetRooms(List<FriendRoom> rooms)
        {
            Rooms = rooms;
            string now = string.Join(";", rooms.Select(r => r.Id + r.Players + r.Playing + r.InvitedMe));
            if (now == summary) return;
            summary = now;
            RoomsChanged?.Invoke();
        }

        private void Update()
        {
            if (banner != null)
            {
                if (Time.unscaledTime > bannerUntil || InRoom || bannerAsk != null && (AsksSeen > bannerUntil - ShowFor || !Friends.HasAsked(bannerAsk)) || bannerRoom != null && !Rooms.Any(r => r.Id == bannerRoom && r.CanJoin)) Hide();
                return;
            }
            if (root == null || InRoom || Time.unscaledTime < nextCheck || CanShow == null || !CanShow()) return;
            nextCheck = Time.unscaledTime + 0.25f;
            if (InGame && InviteLinks.Waiting) { enabled = false; OnLink?.Invoke(); return; } // the main menu opens it
            foreach (var r in Rooms)
            {
                if (InGame && !r.InvitedMe) continue;
                if (!r.CanJoin || !seen.Add(r.Id + (r.InvitedMe ? "!" : ""))) continue;
                seen.Add(r.Id);
                ShowRoom(r);
                return;
            }
            if (InGame) return;
            if (accepted.Count > 0)
            {
                var f = accepted.Dequeue();
                string pal = f.id;
                Show(f.avatar, f.frame, f.name, Loc.F("{0} is now your friend!", f.name), Loc.T("Invite them to a game?"), "Invite", () => OnInvite?.Invoke(pal), null);
                return;
            }
            var ask = Friends.Asked.FirstOrDefault(f => !f.told);
            if (ask != null)
            {
                string from = ask.id;
                Friends.MarkTold(from);
                Show(ask.avatar, ask.frame, ask.name, Loc.F("{0} wants to be friends", ask.name), Loc.T("Answer now, or later in Friends."), "Accept", () => Friends.Accept(from), null);
                bannerAsk = from;
                Haptics.Buzz();
                return;
            }
            var risk = Friends.StreakAtRisk(Friends.Today);
            if (risk != null && PlayerPrefs.GetString(StreakShownKey, "") != Friends.Today.ToString())
            {
                PlayerPrefs.SetString(StreakShownKey, Friends.Today.ToString());
                string id = risk.id;
                Show(risk.avatar, risk.frame, risk.name, Loc.F("{0} days in a row with {1}", risk.dayStreak, risk.name), Loc.T("Play together today to keep it going!"),
                    "Invite", () => OnInvite?.Invoke(id), null);
            }
        }

        private void ShowRoom(FriendRoom r)
        {
            string title = Loc.F(r.Friend == null ? "{0} added you as a friend" : r.InvitedMe ? "{0} has invited you to their lobby!" : "{0} has a game open", r.Name);
            string info = InGame ? Loc.T("Tap here to join. It leaves this game.") : r.InvitedMe ? Loc.T("Tap here to join.") : Loc.F(r.Players == 1 ? "{0} player waiting. Jump in!" : "{0} players waiting. Jump in!", r.Players);
            Show(r.Avatar, r.Friend?.frame, r.Name, title, info, "Join", () => OnJoin?.Invoke(r), r.Friend == null ? () => Friends.Block(r.HostKey) : (Action)null, true);
            bannerRoom = r.Id;
            Haptics.Buzz();
        }

        private void Show(int avatar, string frame, string who, string title, string info, string button, Action go, Action no, bool tapAnywhere = false)
        {
            Hide();
            bannerRoom = bannerAsk = null;
            bannerUntil = Time.unscaledTime + ShowFor;
            AudioManager.Play(Sfx.YourTurn, 0.9f);
            float y = FitScreen.Area.y * 0.5f - 66f;
            var box = UIBuild.Rect("FriendBanner", root, new Vector2(940f, 116f), new Vector2(0f, y + 240f));
            banner = box.gameObject;
            box.SetAsLastSibling();
            var edge = UIBuild.Image("Edge", box, UIKit.PanelSprite, UIKit.Gold, new Vector2(950f, 126f), Vector2.zero);
            edge.type = Image.Type.Sliced;
            var back = UIKit.Panel(box, new Vector2(940f, 116f), Vector2.zero);
            back.raycastTarget = true; // taps don't reach the buttons behind
            if (tapAnywhere)
            {
                var whole = back.gameObject.AddComponent<Button>();
                whole.transition = Selectable.Transition.None;
                whole.onClick.AddListener(() => { Hide(); go(); });
            }
            FriendsUI.Avatar(box, avatar, frame, who, new Vector2(-402f, 0f), 74f);
            var head = UIKit.Label(box, title, 32f, new Vector2(500f, 46f), new Vector2(-95f, 21f), TextAlignmentOptions.Left, UIKit.Gold, true);
            head.enableAutoSizing = true;
            head.fontSizeMax = 32f;
            head.fontSizeMin = 20f;
            UIKit.Label(box, info, 24f, new Vector2(500f, 38f), new Vector2(-95f, -22f), TextAlignmentOptions.Left, UIKit.Text);
            var join = UIKit.Button(box, button, new Vector2(180f, 74f), new Vector2(260f, 0f), () => { Hide(); go(); }, true, 30f);
            UIKit.Button(box, "X", new Vector2(72f, 72f), new Vector2(406f, 0f), () => { Hide(); no?.Invoke(); }, false, 28f);
            StartCoroutine(Drop(box, y, join.transform));
        }

        private static IEnumerator Drop(RectTransform box, float y, Transform join)
        {
            float t = 0f;
            while (box != null)
            {
                t += Time.unscaledDeltaTime;
                box.anchoredPosition = new Vector2(0f, y + 240f * (1f - UIMotion.BackOut(Mathf.Clamp01(t / 0.45f))));
                join.localScale = Vector3.one * (1f + 0.05f * Mathf.Max(0f, Mathf.Sin(t * 5f)));
                yield return null;
            }
        }

        private void Hide()
        {
            if (banner != null) Destroy(banner);
            banner = null;
        }
    }
}
