using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Palace
{
    // Links that open the game: a join code (straight into the room) or a friend code. The web page (Docs/join.html) passes them on,
    // because chat apps only make ordinary web addresses tappable.
    public static class InviteLinks
    {
        public const string Scheme = "shedhead";
        private const string Page = "https://damonggilbert.github.io/PalaceCardGame/join.html";
        // join.html is on the website (since 20 December 2026). False = messages carry the code only.
        public static readonly bool Live = true;

        public static string JoinLink(string code) => Page + "#join=" + code;
        public static string FriendLink() => Page + "#friend=" + Uri.EscapeDataString(Friends.MyNamedCode);

        private static string joinCode, friendCode;
        private static bool friendsPage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Listen()
        {
            Application.deepLinkActivated -= Read;
            Application.deepLinkActivated += Read;
            if (!string.IsNullOrEmpty(Application.absoluteURL)) Read(Application.absoluteURL); // the link started the game
        }

        // shedhead://friends, shedhead://join/ABC123 or shedhead://friend/Mia%23K3M9Q-7TXWA-2BCD
        public static void Read(string url)
        {
            if ((url ?? "").TrimEnd('/').ToLowerInvariant() == Scheme + "://friends") { friendsPage = true; return; }
            var m = Regex.Match(url ?? "", "^" + Scheme + "://(join|friend)/([^/?#]{4,120})/?$", RegexOptions.IgnoreCase);
            if (!m.Success) return;
            string what = Uri.UnescapeDataString(m.Groups[2].Value);
            if (m.Groups[1].Value.ToLowerInvariant() == "friend") { if (Friends.ParseCode(what) != null) friendCode = what; }
            else if (Regex.IsMatch(what, "^[A-Za-z0-9]{4,8}$")) joinCode = what.ToUpperInvariant();
        }

        public static bool Waiting => joinCode != null || friendCode != null || friendsPage;

        // A friend request's notification was tapped (once).
        public static bool TakeFriendsPage() { bool f = friendsPage; friendsPage = false; return f; }

        // The room to join from a link (once).
        public static string TakeJoin() { string c = joinCode; joinCode = null; return c; }

        // The friend code from a link (once).
        public static string TakeFriend() { string c = friendCode; friendCode = null; return c; }
    }
}
