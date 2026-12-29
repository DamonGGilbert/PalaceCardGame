#if UNITY_EDITOR || UNITY_STANDALONE || DEVELOPMENT_BUILD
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
    public partial class MultiplayerMenu
    {
        // Automated network test: "-palace-net host" hosts on this computer and starts once someone joins.
        public IEnumerator RunNetTest(string role, int players)
        {
            LanDiscovery.LoopbackOnly = true;
            string[] args = TestArgs.All;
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
#endif
