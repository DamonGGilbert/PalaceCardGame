using System;
using System.Collections.Generic;
using System.Linq;
using Palace.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Friends pieces shared by the menus, and the "Add a friend" and "Invite friends" windows.
    public static class FriendsUI
    {
        public static readonly Color Online = new Color(0.35f, 0.85f, 0.45f);
        private static readonly Color Disc = new Color(0.3f, 0.22f, 0.14f);

        // A picture (or initial) with its frame round it.
        public static void Avatar(Transform parent, int avatar, string frameId, string name, Vector2 pos, float size, string character = null)
        {
            var disc = UIBuild.Image("Avatar", parent, UIKit.CircleSprite, Disc, Vector2.one * size, pos);
            disc.raycastTarget = false;
            Sprite pic = avatar >= 0 ? AvatarArt.Get(avatar) : null;
            if (character != null) disc.enabled = false; // their face goes on last, over the frame
            else if (pic != null) UIBuild.Image("Picture", disc.transform, pic, Color.white, Vector2.one * size, Vector2.zero).raycastTarget = false;
            else UIKit.Label(disc.transform, string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant(), size * 0.5f, Vector2.one * size, Vector2.zero, TextAlignmentOptions.Center, UIKit.Text, true);
            var frame = AvatarFrames.Items.FirstOrDefault(f => f.id == frameId) as FrameSkin;
            if (frame != null && frame.Sprite != null)
            {
                var ring = UIBuild.Image("Frame", parent, frame.Sprite, Color.white, Vector2.one * (size / AvatarFrames.Inner * 1.04f), pos);
                ring.raycastTarget = false;
                FrameAnimator.Apply(ring, frame);
            }
            if (character != null) CastFace.Create(parent, character, size, pos);
        }

        // One line that shrinks to fit.
        public static TextMeshProUGUI Fit(Transform parent, string text, float size, Vector2 box, Vector2 pos, Color color, bool bold = true)
        {
            var label = UIKit.Label(parent, text, size, box, pos, TextAlignmentOptions.Center, color, bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = 14f;
            return label;
        }

        // A tappable tile.
        public static Image Tile(Transform parent, Vector2 size, Vector2 pos, Color color, Action onTap)
        {
            var tile = UIBuild.Image("Tile", parent, UIKit.PanelSprite, color, size, pos);
            tile.type = Image.Type.Sliced;
            if (onTap == null) return tile;
            tile.raycastTarget = true;
            tile.gameObject.AddComponent<ButtonBounce>();
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = tile;
            button.onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); onTap(); });
            return tile;
        }

        // A coloured pill with a word in it.
        public static void Pill(Transform parent, string text, Color color, Vector2 size, Vector2 pos, Color ink)
        {
            var pill = UIBuild.Image("Pill", parent, FxSprites.Bubble, color, size, pos); // a plain, solid shape, so the words are easy to read
            pill.type = Image.Type.Sliced;
            pill.pixelsPerUnitMultiplier = 1.6f;
            pill.raycastTarget = false;
            Fit(pill.transform, text, size.y * 0.6f, size - new Vector2(10f, 4f), Vector2.zero, ink);
        }

        // Friends with a room open first, then favourites, then whoever you played last.
        public static List<Friends.Friend> Ordered() =>
            Friends.All.OrderBy(f => FriendWatch.RoomOf(f.id) is FriendRoom r ? (r.CanJoin ? 0 : 1) : 2).ThenByDescending(f => f.favourite).ThenByDescending(f => f.lastSeenDay).ToList();

        private static Transform Window(Transform parent, string title, Vector2 size, out Action close)
        {
            var shade = UIBuild.StretchImage("FriendsWindow", parent, null, new Color(0f, 0f, 0f, 0.8f));
            shade.raycastTarget = true;
            shade.transform.SetAsLastSibling();
            UIKit.Bleed((RectTransform)shade.transform);
            GameObject go = shade.gameObject;
            close = () => { if (go != null) UnityEngine.Object.Destroy(go); };
            Transform panel = UIKit.PopupPanel(shade.transform, size);
            CoroutineHost.Run(UIMotion.Appear(panel));
            UIKit.Label(panel, title, 48f, new Vector2(size.x - 60f, 70f), new Vector2(0f, size.y * 0.5f - 60f), TextAlignmentOptions.Center, UIKit.Gold, true);
            return panel;
        }

        // Your code to send, and a box for a friend's. `code` fills the box in (from a link).
        public static void AddFriend(Transform parent, string code = "")
        {
            Transform p = Window(parent, "Add a friend", new Vector2(1100f, 800f), out Action close);
            UIKit.Label(p, "Your friend code", 28f, new Vector2(1000f, 44f), new Vector2(0f, 262f), TextAlignmentOptions.Center, UIKit.Muted, true);
            UIKit.Label(p, Friends.MyCode, 58f, new Vector2(1000f, 80f), new Vector2(0f, 200f), TextAlignmentOptions.Center, UIKit.Gold, true);
            TextMeshProUGUI note = null;
            UIKit.Button(p, "Send it to a friend", new Vector2(440f, 86f), new Vector2(-130f, 104f), () =>
            {
                Friends.CodeShared();
                string text = InviteLinks.Live
                    ? Loc.T("Add me on Shedhead! Tap this:") + "\n" + InviteLinks.FriendLink()
                    : Loc.T("Add me on Shedhead! Copy this message, then in the game tap Friends, Add a friend, Paste.") + "\n" + Friends.MyNamedCode + "\n" + Loc.T("Get the game:") + " " + NativeShare.StoreLink;
                if (!NativeShare.Share(text, Loc.T("Share your friend code"))) note.text = Loc.T("Copied! Paste it in a message to your friends.");
            }, true, 32f);
            UIKit.Button(p, "Copy", new Vector2(220f, 86f), new Vector2(230f, 104f), () =>
            {
                Friends.CodeShared();
                NativeShare.Copy(Friends.MyNamedCode);
                note.text = Loc.T("Copied! Paste it in a message to your friends.");
            }, false, 30f);
            UIBuild.Image("Line", p, null, new Color(1f, 1f, 1f, 0.14f), new Vector2(900f, 3f), new Vector2(0f, 26f)).raycastTarget = false;
            UIKit.Label(p, "Got a friend's code?", 28f, new Vector2(1000f, 44f), new Vector2(0f, -22f), TextAlignmentOptions.Center, UIKit.Muted, true);
            var box = UIKit.Input(p, new Vector2(520f, 82f), new Vector2(-230f, -94f), code, "Type or paste it here", 120, null);
            UIKit.Button(p, "Paste", new Vector2(180f, 82f), new Vector2(140f, -94f), () =>
            {
                string text = "";
                try { text = GUIUtility.systemCopyBuffer; } catch (Exception) { }
                var found = Friends.ParseCode(text);
                if (found == null) { note.text = Loc.T("There's no friend code to paste. Copy your friend's message first."); return; }
                var m = System.Text.RegularExpressions.Regex.Match(text, @"[^\n:]*#\S+");
                box.text = m.Success ? m.Value.Trim() : text.Trim();
                note.text = "";
            }, false, 28f);
            UIKit.Button(p, "Ask", new Vector2(220f, 82f), new Vector2(360f, -94f), () =>
            {
                if (string.IsNullOrWhiteSpace(box.text)) return;
                var (ok, message) = Friends.AddByCode(box.text);
                note.text = message;
                note.color = ok ? Online : new Color(1f, 0.7f, 0.55f);
                if (ok) { box.text = ""; AudioManager.Play(Sfx.Reset, 0.8f); }
            }, true, 32f);
            note = UIKit.Label(p, "", 26f, new Vector2(1000f, 76f), new Vector2(0f, -186f), TextAlignmentOptions.Center, UIKit.Text);
            note.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(p, "Close", new Vector2(280f, 80f), new Vector2(0f, -320f), close, false, 30f);
        }

        // In your room: tap friends to invite them, or send the code as a message.
        public static void InviteFriends(Transform parent, Action share)
        {
            Transform p = Window(parent, "Invite friends", new Vector2(1180f, 880f), out Action close);
            var net = NetSession.Instance;
            var friends = Ordered().Take(10).ToList();
            var info = UIKit.Label(p, friends.Count > 0 ? "Tap a friend. They see it straight away if Shedhead is open. If not, send them a message."
                    : "Nobody here yet. Send a friend the message below. Once they've joined, they're on your list for next time.",
                25f, new Vector2(1080f, 70f), new Vector2(0f, 308f), TextAlignmentOptions.Center, UIKit.Muted);
            info.textWrappingMode = TextWrappingModes.Normal;
            for (int i = 0; i < friends.Count; i++)
            {
                var f = friends[i];
                bool here = net.Seats.Any(s => s.PlayerId == f.id);
                var spot = UIBuild.Rect("Friend", p, new Vector2(200f, 220f), new Vector2((i % 5 - 2) * 212f, friends.Count > 5 ? 150f - i / 5 * 236f : 40f));
                void Draw()
                {
                    foreach (Transform child in spot) UnityEngine.Object.Destroy(child.gameObject);
                    bool asked = net.WasInvited(f.id);
                    var tile = Tile(spot, new Vector2(200f, 220f), Vector2.zero, new Color(0f, 0f, 0f, 0.4f), here || asked ? null : () => { net.Invite(f.id); Draw(); });
                    Avatar(tile.transform, f.avatar, f.frame, f.name, new Vector2(0f, 42f), 88f);
                    Fit(tile.transform, f.name ?? "?", 25f, new Vector2(184f, 36f), new Vector2(0f, -32f), UIKit.Text);
                    Pill(tile.transform, here ? "Here" : asked ? "Invited" : "Invite", here || asked ? new Color(0.2f, 0.42f, 0.25f) : UIKit.Gold, new Vector2(150f, 46f), new Vector2(0f, -76f), here || asked ? UIKit.Text : UIKit.Ink);
                }
                Draw();
            }
            UIKit.Button(p, "Send a message", new Vector2(400f, 86f), new Vector2(-330f, -350f), () => { close(); share(); }, true, 32f);
            Button open = null;
            string OpenText() => Friends.OpenToFriends ? "Friends can join: On" : "Friends can join: Off";
            open = UIKit.Button(p, OpenText(), new Vector2(360f, 86f), new Vector2(70f, -350f), () =>
            {
                Friends.OpenToFriends = !Friends.OpenToFriends;
                net.FriendRoomChanged();
                UIKit.SetButtonLabel(open, OpenText());
            }, false, 26f);
            UIKit.Button(p, "Done", new Vector2(240f, 86f), new Vector2(390f, -350f), close, false, 30f);
        }
    }
}
