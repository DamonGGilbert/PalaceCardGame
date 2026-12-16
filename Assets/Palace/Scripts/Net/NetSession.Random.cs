using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Palace.Core;
using Unity.Services.Multiplayer;
using Unity.Services.Qos;
using UnityEngine;

namespace Palace.Net
{
    /// <summary>Random online games: joins an open room near you (by ping to Unity's relay regions), or opens one and waits for people.</summary>
    public partial class NetSession
    {
        public const int RandomPlayers = 4;
        private const float StartAfter = 15f, FullStartAfter = 3f, WidenAfter = 20f, JoinWait = 10f;
        private const string RegionKey = "region", VersionKey = "version", AnyRegion = "any";

        /// <summary>This room came from "Play a random game": standard rules, everyone ready, starts by itself.</summary>
        public bool IsRandom { get; private set; }
        /// <summary>Looking for a room to join (or moving to a better one).</summary>
        public bool FindingRandom { get; private set; }
        /// <summary>Host: seconds until the game starts by itself (-1 while waiting for a second person).</summary>
        public int StartsIn => startsAt < 0f ? -1 : Mathf.Max(0, Mathf.CeilToInt(startsAt - Time.realtimeSinceStartup));
        public int RoomLimit => IsRandom ? RandomPlayers : MaxPlayers;
        public HouseRules RoomRules => IsRandom ? new HouseRules() : GameModes.BuildRules();

        private static string VersionTag => "v" + NetProtocol.ProtocolVersion;
        private readonly HashSet<string> badRooms = new HashSet<string>(); // rooms that couldn't be joined, and our own old ones
        private List<string> nearby;             // region names, nearest first
        private float startsAt = -1f, aloneSince, nextLook;
        private bool looking, turnedAway;

        private bool Widened => Time.realtimeSinceStartup - aloneSince > WidenAfter; // nobody near after a while: anywhere will do

        public Task<bool> PlayRandom(string name)
        {
            aloneSince = Time.realtimeSinceStartup;
            return FindOrOpen(name);
        }

        private async Task<bool> FindOrOpen(string name)
        {
            Reset();
            playerName = name;
            CurrentMode = Mode.Online;
            IsRandom = FindingRandom = true;
            int gen = generation;
            try
            {
                await SignIn();
                await ClearOldGames();
                if (gen != generation) return false;
                nearby ??= await NearbyRegions();
                if (gen != generation) return false;
                for (int tries = 0; tries < 4; tries++)
                {
                    var room = await FindRoom(null);
                    if (gen != generation) return false;
                    if (room == null) break;
                    if (await TryJoin(room.Id, gen)) return true;
                    if (gen != generation) return false;
                }
                IsHost = true;
                var made = await MultiplayerService.Instance.CreateSessionAsync(RoomOptions());
                if (gen != generation) { _ = LeaveQuietly(made); return false; }
                session = made;
                JoinCode = session.Code;
                resumeKey = session.Id;
                startsAt = -1f;
                nextLook = Time.realtimeSinceStartup + UnityEngine.Random.Range(5f, 9f);
                BecomeHost(name);
                Debug.Log("[Palace] net: opened a random room in " + (nearby.Count > 0 ? nearby[0] : AnyRegion));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] " + e);
                if (gen != generation) return false;
                Leave(false);
                LastError = "Couldn't find a random game. " + Friendly(e);
                return false;
            }
            finally { if (gen == generation) FindingRandom = false; }
        }

        private SessionOptions RoomOptions()
        {
            if (!IsRandom) return new SessionOptions { MaxPlayers = MaxPlayers, IsPrivate = true }.WithRelayNetwork();
            string region = nearby != null && nearby.Count > 0 ? nearby[0] : null;
            var options = new SessionOptions { MaxPlayers = RandomPlayers, IsPrivate = false }.WithRelayNetwork(region);
            options.SessionProperties[RegionKey] = new SessionProperty(region ?? AnyRegion, VisibilityPropertyOptions.Public, PropertyIndex.String2);
            options.SessionProperties[VersionKey] = new SessionProperty(VersionTag, VisibilityPropertyOptions.Public, PropertyIndex.String3);
            return options;
        }

        /// <summary>The closest relay regions by ping: the best one, plus any others nearly as quick. Empty if it couldn't be measured.</summary>
        private static async Task<List<string>> NearbyRegions()
        {
            var near = new List<string>();
            try
            {
                var measuring = QosService.Instance.GetSortedRelayQosResultsAsync(null);
                if (await Task.WhenAny(measuring, Task.Delay(6000)) != measuring) return near;
                var results = measuring.Result;
                foreach (var r in results)
                    if (near.Count == 0 || (near.Count < 4 && r.AverageLatencyMs <= Mathf.Max(80, results[0].AverageLatencyMs + 40))) near.Add(r.Region);
                Debug.Log("[Palace] net: nearest regions: " + string.Join(", ", results.Take(4).Select(r => r.Region + " " + r.AverageLatencyMs + "ms")));
            }
            catch (Exception e) { Debug.Log("[Palace] net: couldn't measure the regions: " + e.Message); }
            return near;
        }

        /// <summary>The best open random room: nearest region first, then the one waiting longest. With ourRoom set, only rooms older than ours.</summary>
        private async Task<ISessionInfo> FindRoom(string ourRoom)
        {
            var query = new QuerySessionsOptions { Count = 50 };
            query.FilterOptions.Add(new FilterOption(FilterField.StringIndex3, VersionTag, FilterOperation.Equal));
            query.FilterOptions.Add(new FilterOption(FilterField.AvailableSlots, "0", FilterOperation.Greater));
            query.SortOptions.Add(new SortOption(SortOrder.Ascending, SortField.CreationTime));
            var found = await MultiplayerService.Instance.QuerySessionsAsync(query);
            if (found.Sessions == null) return null;
            var ours = ourRoom == null ? null : found.Sessions.FirstOrDefault(i => i.Id == ourRoom);
            if (ourRoom != null && ours == null) return null;
            bool anywhere = Widened || nearby == null || nearby.Count == 0;
            return found.Sessions
                .Where(i => i.Id != ourRoom && !badRooms.Contains(i.Id) && (ours == null || OlderThan(i, ours)) && (anywhere || Rank(i) < 99))
                .OrderBy(Rank).ThenBy(i => i.Created).FirstOrDefault();
        }

        private static bool OlderThan(ISessionInfo a, ISessionInfo b) => a.Created != b.Created ? a.Created < b.Created : string.CompareOrdinal(a.Id, b.Id) < 0;

        private int Rank(ISessionInfo room)
        {
            if (room.Properties == null || !room.Properties.TryGetValue(RegionKey, out var region)) return 99;
            if (region.Value == AnyRegion) return 50;
            int at = nearby != null ? nearby.IndexOf(region.Value) : -1;
            return at < 0 ? 99 : at;
        }

        private async Task<bool> TryJoin(string id, int gen)
        {
            turnedAway = false;
            pendingClose = null;
            try
            {
                var joined = await MultiplayerService.Instance.JoinSessionByIdAsync(id);
                if (gen != generation) { _ = LeaveQuietly(joined); return false; }
                session = joined;
                JoinCode = session.Code;
                resumeKey = session.Id;
                float until = Time.realtimeSinceStartup + JoinWait;
                while (gen == generation && !Connected && !turnedAway && Time.realtimeSinceStartup < until) await Task.Yield();
                if (gen != generation) return false;
                if (Connected) { Debug.Log("[Palace] net: joined a random room"); return true; }
            }
            catch (Exception e) { Debug.Log("[Palace] net: couldn't join that random room: " + e.Message); }
            if (gen != generation) return false;
            badRooms.Add(id);
            var old = session;
            session = null;
            if (old != null) await LeaveQuietly(old);
            await ClearOldGames();
            pendingClose = null;
            return false;
        }

        /// <summary>Host of a random room, every frame: the countdown once someone's here, or looking for an older room while alone.</summary>
        private void UpdateRandom()
        {
            if (!IsRandom || !IsHost || !Connected || InGame || Reconnecting) return;
            float now = Time.realtimeSinceStartup;
            int people = 0;
            foreach (var s in Seats) if (!s.IsBot) people++;
            if (people >= 2)
            {
                if (startsAt < 0f) startsAt = now + StartAfter;
                if (Seats.Count >= RoomLimit) startsAt = Mathf.Min(startsAt, now + FullStartAfter);
                if (now >= startsAt) StartGame();
                return;
            }
            startsAt = -1f;
            if (Seats.Count == 1 && !looking && now >= nextLook) MoveToOlderRoom();
        }

        /// <summary>Two people can open rooms at the same moment: whoever is alone in the newer one moves to the older one.</summary>
        private async void MoveToOlderRoom()
        {
            looking = true;
            int gen = generation;
            try
            {
                var better = await FindRoom(session.Id);
                if (better == null || gen != generation || InGame || Seats.Count != 1) return;
                Debug.Log("[Palace] net: moving to a random room that was opened first");
                badRooms.Add(session.Id);
                string name = playerName;
                Leave(false);
                var moving = FindOrOpen(name);
                LobbyChanged?.Invoke();
                if (!await moving && LastError != null) Disconnected?.Invoke(LastError);
                else LobbyChanged?.Invoke();
            }
            catch (Exception e) { Debug.Log("[Palace] net: looking for other random rooms: " + e.Message); }
            finally
            {
                looking = false;
                nextLook = Time.realtimeSinceStartup + UnityEngine.Random.Range(9f, 14f);
            }
        }

        /// <summary>The game is starting: take the room out of the searches (people who drop out can still get back in with its code).</summary>
        private async void HideRandomRoom()
        {
            if (!IsRandom || session == null) return;
            try
            {
                var host = session.AsHost();
                host.IsPrivate = true;
                await host.SavePropertiesAsync();
            }
            catch (Exception e) { Debug.Log("[Palace] net: couldn't hide the room: " + e.Message); }
        }
    }
}
