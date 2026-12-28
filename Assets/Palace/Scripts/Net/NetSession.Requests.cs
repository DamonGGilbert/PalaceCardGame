using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Palace.Net
{
    // Carries friend requests with no server of our own: while you have some to deliver, a tiny empty room holds them, and the phones they're for look for it.
    // So a request arrives the next time both people have the game open (it's kept for two weeks).
    public partial class NetSession
    {
        private const string AskProp = "ask", RequestsTag = "q1";
        private static ISession bell;
        private static string bellText = "";
        private static bool syncing;

        // Puts up what you have to send, and collects what's for you. Throws if the internet isn't there.
        public static async Task SyncRequests()
        {
            if (syncing || TestCloud != null) return;
            syncing = true;
            try
            {
                await SignIn();
                await Ring();
                string me = Friends.KeyOf(Friends.MyId);
                var query = new QuerySessionsOptions { Count = 50 };
                query.FilterOptions.Add(new FilterOption(FilterField.StringIndex3, RequestsTag, FilterOperation.Equal));
                query.FilterOptions.Add(new FilterOption(FilterField.Name, me, FilterOperation.Contains));
                query.SortOptions.Add(new SortOption(SortOrder.Descending, SortField.CreationTime));
                var found = await MultiplayerService.Instance.QuerySessionsAsync(query);
                if (found.Sessions == null) return;
                foreach (var info in found.Sessions)
                {
                    string Prop(string key) => info.Properties != null && info.Properties.TryGetValue(key, out var p) ? p.Value ?? "" : "";
                    string[] look = Prop(LookProp).Split('|');
                    string name = PlayerNames.Clean(Prop(NameProp));
                    int avatar = int.TryParse(look[0], out int a) && AvatarArt.Exists(a) ? a : -1;
                    int level = look.Length > 1 && int.TryParse(look[1], out int l) ? Mathf.Clamp(l, 0, 9999) : 0;
                    string frame = look.Length > 2 && look[2].Length < 60 ? look[2] : "";
                    Friends.Receive(Prop(HostProp), Prop(AskProp), NameFilter.IsBlocked(name) ? "Player" : name, avatar, level, frame);
                }
            }
            finally { syncing = false; }
        }

        private static async Task Ring()
        {
            string ask = Friends.Outgoing;
            string look = GameSettings.AvatarIfUnlocked + "|" + Progress.Level + "|" + Cosmetics.WornId(CosmeticCategory.Frame);
            string text = ask.Length == 0 ? "" : ask + "#" + GameSettings.PlayerName + "#" + look;
            if (bell != null && bell.State != SessionState.Connected) bell = null;
            if (bell != null && text == bellText) return;
            if (text.Length == 0)
            {
                var old = bell;
                bell = null;
                if (old != null) await LeaveQuietly(old);
                return;
            }
            SessionProperty Public(string value, PropertyIndex index = PropertyIndex.None) => new SessionProperty(value, VisibilityPropertyOptions.Public, index);
            var props = new Dictionary<string, SessionProperty>
            {
                [VersionKey] = Public(RequestsTag, PropertyIndex.String3),
                [AskProp] = Public(ask),
                [HostProp] = Public(Friends.KeyOf(Friends.MyId)),
                [NameProp] = Public(GameSettings.PlayerName),
                [LookProp] = Public(look)
            };
            // Whose keys are inside goes in the room's name: the only part the service can search within.
            string whose = "ask " + string.Join(",", ask.Split(',').Select(e => e.Substring(0, 6)).Distinct().Take(30));
            if (bell == null) bell = await MultiplayerService.Instance.CreateSessionAsync(new SessionOptions { Name = whose, MaxPlayers = 1, SessionProperties = props });
            else
            {
                var host = bell.AsHost();
                host.Name = whose;
                host.SetProperties(props);
                await host.SavePropertiesAsync();
            }
            bellText = text;
            if (Active) { var late = bell; bell = null; await LeaveQuietly(late); } // you went into a room meanwhile
        }
    }
}
