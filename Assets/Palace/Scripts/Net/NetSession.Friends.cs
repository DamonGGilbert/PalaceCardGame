using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Palace.Net
{
    // A friend's open room, as seen from the menu.
    public sealed class FriendRoom
    {
        public string Id, HostKey, Name;
        public int Avatar = -1, Level, Players, Max;
        public bool Playing;         // their game has started
        public bool InvitedMe;       // they tapped your name
        public Friends.Friend Friend; // null when they've added you but you haven't added them yet
        public bool CanJoin => !Playing && Players < Max;
    }

    // Friends see each other's rooms with no code. The room carries a list of the host's friends (as short keys, not their ids),
    // and only a phone on that list shows it. It uses the same free Unity rooms as the rest of the online play.
    public partial class NetSession
    {
        private const string HostProp = "host", NameProp = "name", LookProp = "look", GuestsProp = "guests", InvitedProp = "invited", StateProp = "state";
        private static string FriendsTag => "f" + NetProtocol.ProtocolVersion;
        private readonly HashSet<string> invited = new HashSet<string>();
        private bool friendSavePending;

        private bool FriendRoomActive => IsHost && Connected && !IsRandom && CurrentMode == Mode.Online && session != null;

        public bool WasInvited(string friendId) => invited.Contains(Friends.KeyOf(friendId));

        // Host: put your invite on this friend's screen (if they have the game open).
        public void Invite(string friendId)
        {
            invited.Add(Friends.KeyOf(friendId));
            FriendRoomChanged();
            InviteByCloud(friendId);
        }

        // Invites made before the room is open (tapping a friend on the menu opens one for them).
        public void InviteNext(string friendId)
        {
            invited.Clear();
            if (!string.IsNullOrEmpty(friendId)) invited.Add(Friends.KeyOf(friendId));
        }

        private SessionOptions FriendRoomOptions()
        {
            var options = new SessionOptions { MaxPlayers = MaxPlayers, IsPrivate = !Friends.OpenToFriends }.WithRelayNetwork();
            foreach (var p in FriendProperties()) options.SessionProperties[p.Key] = p.Value;
            return options;
        }

        private Dictionary<string, SessionProperty> FriendProperties()
        {
            SessionProperty Public(string value) => new SessionProperty(value, VisibilityPropertyOptions.Public);
            return new Dictionary<string, SessionProperty>
            {
                [VersionKey] = new SessionProperty(FriendsTag, VisibilityPropertyOptions.Public, PropertyIndex.String3),
                [HostProp] = Public(Friends.KeyOf(Friends.MyId)),
                [NameProp] = Public(playerName ?? ""),
                [LookProp] = Public(GameSettings.AvatarIfUnlocked + "|" + Progress.Level),
                [GuestsProp] = Public(string.Join(",", Friends.All.Select(f => Friends.KeyOf(f.id)))),
                [InvitedProp] = Public(string.Join(",", invited)),
                [StateProp] = Public(InGame ? "playing" : "open")
            };
        }

        // Host: the room's details changed (an invite, a new friend, the game starting). Saved at most once a second or so.
        public async void FriendRoomChanged()
        {
            if (!FriendRoomActive || friendSavePending) return;
            friendSavePending = true;
            int gen = generation;
            try
            {
                await Task.Delay(1100);
                if (gen != generation || !FriendRoomActive) return;
                friendSavePending = false; // anything that changes while this is saving is saved next time
                var host = session.AsHost();
                host.IsPrivate = !Friends.OpenToFriends;
                host.SetProperties(FriendProperties());
                await host.SavePropertiesAsync();
            }
            catch (Exception e) { Debug.Log("[Palace] net: couldn't update the room for friends: " + e.Message); }
            finally { friendSavePending = false; }
        }

        // The rooms your friends have open now (invites first). Throws if the internet isn't there.
        public static async Task<List<FriendRoom>> FindFriendRooms()
        {
            await SignIn();
            var query = new QuerySessionsOptions { Count = 100 };
            query.FilterOptions.Add(new FilterOption(FilterField.StringIndex3, FriendsTag, FilterOperation.Equal));
            query.SortOptions.Add(new SortOption(SortOrder.Descending, SortField.CreationTime));
            var found = await MultiplayerService.Instance.QuerySessionsAsync(query);
            var rooms = new List<FriendRoom>();
            if (found.Sessions == null) return rooms;
            string me = Friends.KeyOf(Friends.MyId);
            foreach (var info in found.Sessions)
            {
                string Prop(string key) => info.Properties != null && info.Properties.TryGetValue(key, out var p) ? p.Value ?? "" : "";
                string host = Prop(HostProp);
                if (host.Length == 0 || host == me || rooms.Any(r => r.HostKey == host) || Friends.IsBlocked(host)) continue;
                if (!Prop(GuestsProp).Split(',').Contains(me)) continue;
                string[] look = Prop(LookProp).Split('|');
                string name = PlayerNames.Clean(Prop(NameProp));
                var room = new FriendRoom
                {
                    Id = info.Id, HostKey = host, Name = NameFilter.IsBlocked(name) ? "Player" : name,
                    Players = info.MaxPlayers - info.AvailableSlots, Max = info.MaxPlayers,
                    Playing = Prop(StateProp) == "playing", InvitedMe = Prop(InvitedProp).Split(',').Contains(me), Friend = Friends.FindByKey(host)
                };
                if (int.TryParse(look[0], out int avatar) && AvatarArt.Exists(avatar)) room.Avatar = avatar;
                if (look.Length > 1 && int.TryParse(look[1], out int level)) room.Level = Mathf.Clamp(level, 0, 9999);
                rooms.Add(room);
            }
            return rooms.OrderByDescending(r => r.InvitedMe && r.CanJoin).ThenByDescending(r => r.CanJoin).ToList();
        }

        public Task<bool> JoinFriend(FriendRoom room, string name) =>
            Join(name, () => MultiplayerService.Instance.JoinSessionByIdAsync(room.Id), "Couldn't join that game. It may have just closed. ");
    }
}
