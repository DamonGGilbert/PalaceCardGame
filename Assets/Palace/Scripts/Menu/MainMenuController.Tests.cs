#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Test runs started with a "-palace-..." switch (see TestArgs). Left out of phone releases.
    public partial class MainMenuController
    {
        private static readonly Dictionary<string, Func<MainMenuController, IEnumerator>> Tests = new()
        {
            ["-palace-menushots"] = m => m.MenuShots(),
            ["-palace-popshots"] = m => m.PopShots(),
            ["-palace-dumpart"] = m => m.DumpArt(),
            ["-palace-strikeshots"] = m => m.StrikeShots(),
            ["-palace-friendshots"] = m => m.FriendShots(),
            ["-palace-burnshots"] = m => m.BurnShots(),
            ["-palace-historyshots"] = m => m.HistoryShots(),
            ["-palace-wintiles"] = m => m.WinTileShots(),
            ["-palace-previewtimes"] = m => m.PreviewTimes(),
            ["-palace-field"] = m => m.FieldShots(),
            ["-palace-worlds"] = m => m.WorldShots(),
            ["-palace-equip"] = m => m.EquipCheck(),
            ["-palace-spinall"] = m => m.SpinAllShots(),
            ["-palace-buytest"] = m => m.BuyTest(),
            ["-palace-fixes"] = m => m.FixesCheck(),
            ["-palace-levels"] = m => m.LevelCheck(),
            ["-palace-custperf"] = m => m.CustomisePerf(),
            ["-palace-leavetest"] = m => m.LeaveTest(),
            ["-palace-liveshots"] = m => m.LiveShots(),
            ["-palace-nametest"] = m => m.NameTest(),
            ["-palace-wallettest"] = m => m.WalletTest(),
            ["-palace-shoptest"] = m => m.ShopTest(),
        };

        partial void TestSetup()
        {
            if (TestArgs.Value("-palace-menucolour") != null) MenuColours.TestIndex = TestArgs.Int("-palace-menucolour", 0);
            if (TestArgs.Has("-palace-showcase")) Cosmetics.ShowcaseForTesting();
            if (TestArgs.Has("-palace-store")) // store pictures: an ordinary player, and nothing that dates
            {
                SeasonalEvents.TestEventId = "none";
                GameSettings.RestoreName("Alex");
                GameSettings.Avatar = Array.FindIndex(AvatarArt.Pictures, x => x.name == "Panda");
                PlayerPrefs.SetInt("palace.xp", Enumerable.Range(0, 2000).First(x => Progress.LevelFor(x * 50, out _, out _) >= 27) * 50 + 200);
                WalletGuard.SetCoins(12450);
            }
            if (TestArgs.Value("-palace-event") != null) SeasonalEvents.TestEventId = TestArgs.Value("-palace-event");
            if (TestArgs.Value("-palace-colour") != null) ColourModes.TestMode = TestArgs.Int("-palace-colour", 0);
        }

        partial void CheckTestRun(ref bool yes) =>
            yes = TestArgs.Has("-palace-autoplay") || TestArgs.Has("-palace-net") || TestArgs.Has("-palace-wheeltest") || TestArgs.Has("-palace-tipstest") || Tests.Keys.Any(TestArgs.Has);

        partial void StartTests()
        {
            string net = TestArgs.Value("-palace-net");
            if (net != null && !Net.NetSession.Active)
            {
                OpenMultiplayer();
                StartCoroutine(multi.RunNetTest(net, TestArgs.Int("-palace-players", 4)));
                return;
            }
            if (TestShots.PriceList()) return;
            foreach (var test in Tests)
                if (TestArgs.Has(test.Key))
                {
                    StartCoroutine(test.Value(this));
                    return;
                }
            if (TestArgs.Has("-palace-tipstest")) TipsTest();
            else if (TestArgs.Has("-palace-wheeltest")) WheelTest();
            else if (FirstRunTest) StartCoroutine(FirstRunShots());
            else if (TestArgs.Has("-palace-autoplay") && net == null) GameLaunch.LoadGame();
        }

        private static void TipsTest()
        {
            // Testing: the pop-up tips switch and Skip all tips, then puts this computer's own settings back.
            int help = PlayerPrefs.GetInt("palace.beginnerhelp", -1), tips = PlayerPrefs.GetInt("palace.tips", -1);
            var seen = TutorialCoach.TipIds.Where(GameSettings.TipSeen).ToList();
            GameSettings.BeginnerHelp = false;
            GameSettings.BeginnerHelp = true;
            bool ok = GameSettings.Tips && !GameSettings.TipSeen("play");
            new TutorialCoach(null, null, 0, false).SkipAll();
            ok &= !GameSettings.Tips && GameSettings.BeginnerHelp && TutorialCoach.TipIds.All(GameSettings.TipSeen);
            GameSettings.Tips = true;
            ok &= GameSettings.Tips && !GameSettings.TipSeen("play");
            GameSettings.BeginnerHelp = false;
            ok &= !GameSettings.Tips;
            GameSettings.Tips = true;
            ok &= GameSettings.Tips && GameSettings.BeginnerHelp;
            Debug.Log("[TipsTest] " + (ok ? "OK" : "FAILED"));
            foreach (string id in TutorialCoach.TipIds) PlayerPrefs.SetInt("palace.tip." + id, seen.Contains(id) ? 1 : 0);
            if (help < 0) PlayerPrefs.DeleteKey("palace.beginnerhelp"); else PlayerPrefs.SetInt("palace.beginnerhelp", help);
            if (tips < 0) PlayerPrefs.DeleteKey("palace.tips"); else PlayerPrefs.SetInt("palace.tips", tips);
            PlayerPrefs.Save();
            Application.Quit();
        }

        private static void WheelTest()
        {
            // Testing: once everything is collected the wheel shows only coins, XP and spins.
            int full = PrizeWheel.TestCosmeticSlots(true, 200), fresh = PrizeWheel.TestCosmeticSlots(false, 200);
            Debug.Log("[WheelTest] cosmetic slots in 200 wheels: owning everything " + full + ", owning nothing " + fresh + (full == 0 && fresh > 0 ? "  OK" : "  FAILED"));
            Application.Quit();
        }

        // Testing only (-palace-historyshots <dir>): the Shop, then its purchase history, empty and filled in with pretend purchases.
        private IEnumerator HistoryShots()
        {
            string dir = TestArgs.Value("-palace-historyshots"), before = PlayerPrefs.GetString("palace.history", null);
            bool had = PlayerPrefs.HasKey("palace.history");
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            PlayerPrefs.DeleteKey("palace.history");
            Show(customisePanel);
            customise.OpenShop();
            yield return new WaitForSecondsRealtime(1.2f);
            TestShots.Capture(Path.Combine(dir, "shop.png"));
            yield return new WaitForSecondsRealtime(0.2f);
            customise.TestHistory(0);
            yield return new WaitForSecondsRealtime(0.5f);
            TestShots.Capture(Path.Combine(dir, "empty.png"));
            yield return new WaitForSecondsRealtime(0.2f);
            PurchaseHistory.AddMoney(ShopCatalog.Find("palace.removeads"), null, null, true);
            PurchaseHistory.AddMoney(ShopCatalog.Find("palace.coins.small"), "£0.99", "GPA.3312-4501-7789-10234", false);
            PurchaseHistory.AddMoney(ShopCatalog.Find("palace.coins.medium"), "£2.99", "GPA.3390-1124-5567-88021", false);
            foreach (var item in CosmeticLibrary.Instance.Items(CosmeticCategory.Effects).Concat(CosmeticLibrary.Instance.Items(CosmeticCategory.CardBack)).Take(45)) PurchaseHistory.AddCoins(item, Cosmetics.PriceOf(item));
            for (int tab = 0; tab < 2; tab++)
            {
                customise.TestHistory(tab);
                yield return new WaitForSecondsRealtime(0.6f);
                TestShots.Capture(Path.Combine(dir, "tab" + tab + ".png"));
                yield return new WaitForSecondsRealtime(0.2f);
            }
            if (had) PlayerPrefs.SetString("palace.history", before); else PlayerPrefs.DeleteKey("palace.history");
            PlayerPrefs.Save();
            Application.Quit();
        }

        // Testing only (-palace-burnshots <dir> [id]): several moments of every burn (and any win asked for) in its big preview.
        private IEnumerator BurnShots()
        {
            string[] args = TestArgs.All;
            int at = Array.IndexOf(args, "-palace-burnshots");
            string dir = at + 1 < args.Length ? args[at + 1] : "burnshots", only = at + 2 < args.Length && !args[at + 2].StartsWith("-") ? args[at + 2] : null;
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            Show(customisePanel);
            customise.TestShow(CosmeticCategory.Effects, 1f);
            foreach (var item in CosmeticLibrary.Instance.Items(CosmeticCategory.Effects).Concat(CosmeticLibrary.Instance.Items(CosmeticCategory.Celebration)).ToList())
            {
                bool win = item is CelebrationSkin;
                if (only == null ? win : only != "wins" ? !only.Split(',').Contains(item.id) : !win) continue;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                if (win) TableFx.WarmWin(((CelebrationSkin)item).style); else BurnArt.Warm(((EffectSkin)item).style);
                Debug.Log("[BurnShots] " + item.id + " pictures drawn in " + watch.ElapsedMilliseconds + " ms");
                customise.TestPreviewId(win ? CosmeticCategory.Celebration : CosmeticCategory.Effects, item.id);
                yield return new WaitForSecondsRealtime(0.3f);
                int shots = TestArgs.Int("-palace-burnframes", 8); // the longer burns need more
                for (int shot = 0; shot < shots; shot++)
                {
                    yield return new WaitForSecondsRealtime(win ? 0.42f : 0.2f);
                    TestShots.Capture(Path.Combine(dir, item.id + "_" + shot + ".png"));
                }
                yield return new WaitForSecondsRealtime(0.4f);
                customise.TestPreview(CosmeticCategory.Table, -1);
            }
            Application.Quit();
        }

        // Testing only (-palace-popshots <dir>): the main menu as it pops in, then the daily games.
        private IEnumerator PopShots()
        {
            string dir = TestArgs.Value("-palace-popshots");
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            ClosePopup();
            while (ItemReveal.Take() != null) { }
            Show(customisePanel);
            yield return new WaitForSecondsRealtime(0.5f);
            Show(mainPanel);
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSecondsRealtime(i == 5 ? 1.5f : 0.12f);
                TestShots.Capture(Path.Combine(dir, "menu" + i + ".png"));
            }
            yield return new WaitForSecondsRealtime(0.2f);
            Show(singlePanel);
            yield return new WaitForSecondsRealtime(1f);
            TestShots.Capture(Path.Combine(dir, "single.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            foreach (bool online in new[] { false, true })
            {
                GameModePanel.Open(singlePanel.transform, () => 4, RefreshOpponents, online);
                yield return new WaitForSecondsRealtime(0.6f);
                TestShots.Capture(Path.Combine(dir, online ? "rules_online.png" : "rules.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                Destroy(GameObject.Find("HouseRulesPanel"));
                yield return null;
            }
            Show(settingsPanel);
            yield return new WaitForSecondsRealtime(1f);
            TestShots.Capture(Path.Combine(dir, "settings.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            ShowSettingsTab(3);
            yield return new WaitForSecondsRealtime(0.3f);
            TestShots.Capture(Path.Combine(dir, "settings_save.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            DailyGamesPanel.Open(root, cardTheme);
            yield return new WaitForSecondsRealtime(1.2f);
            TestShots.Capture(Path.Combine(dir, "daily.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }

        // Testing only (-palace-wintiles <dir> <tab, 9 = pictures, 10 = shop> <pages>, -palace-owned 0-2, -palace-try <item id>, -palace-tryset or -palace-ask <price>, -palace-ads): a Customise tab a screen at a time, while its tiles play and once they've settled, and its speed.
        private IEnumerator WinTileShots()
        {
            string[] args = TestArgs.All;
            int at = Array.IndexOf(args, "-palace-wintiles");
            string dir = args[at + 1];
            var tab = (CosmeticCategory)Enum.Parse(typeof(CosmeticCategory), args[at + 2]);
            int pages = int.Parse(args[at + 3]);
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TestArgs.Int("-palace-fps", -1);
            Show(customisePanel);
            if (TestArgs.Has("-palace-ads")) RewardedAds.Backend = new TestAdBackend(); // the shop as a phone with ads has it
            if ((int)tab == 10) customise.OpenShop();
            else if ((int)tab == 9) customise.OpenPictures();
            else customise.TestShow(tab, 1f);
            if ((int)tab < 9 && TestArgs.Has("-palace-owned")) customise.TestOwnedFilter(TestArgs.Int("-palace-owned", 0));
            if (TestArgs.Has("-palace-ask")) customise.TestTap(tab, TestArgs.Value("-palace-try"), TestArgs.Int("-palace-ask", 0));
            else if (TestArgs.Has("-palace-try")) Debug.Log("[WinTiles] trying on: " + customise.TestTryOn(tab, TestArgs.Value("-palace-try"), TestArgs.Has("-palace-tryset")));
            for (int page = 0; page < pages; page++)
            {
                customise.TestScrollShop(1f - page / Mathf.Max(1f, pages - 1f));
                float start = Time.realtimeSinceStartup, last = start, worst = 0f;
                int frames = 0;
                float filled = -1f;
                foreach (float until in new[] { 0.9f, 1.9f, 3.2f, 5f })
                {
                    for (; Time.realtimeSinceStartup - start < until; frames++)
                    {
                        yield return null;
                        worst = Mathf.Max(worst, Time.realtimeSinceStartup - last);
                        last = Time.realtimeSinceStartup;
                        if (filled < 0f && last - start > 0.2f && ShopShow.TestWaiting == 0) filled = last - start;
                    }
                    TestShots.Capture(Path.Combine(dir, tab + "_" + page + "_" + until.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ".png"));
                }
                yield return new WaitForSecondsRealtime(0.1f); // the picture is taken at the end of the frame
                Debug.Log("[WinTiles] " + tab + " page " + page + ": " + Mathf.RoundToInt(frames / 5f) + " fps, worst frame " + Mathf.RoundToInt(worst * 1000f) + " ms, every tile filled after " + filled.ToString("0.0") + " s");
            }
            Application.Quit();
        }

        // Testing only (-palace-previewtimes <category> [part/parts] [look seconds]): how long each big preview holds the game up.
        private IEnumerator PreviewTimes()
        {
            string[] args = TestArgs.All;
            int at = Array.IndexOf(args, "-palace-previewtimes");
            var cat = (CosmeticCategory)Enum.Parse(typeof(CosmeticCategory), args[at + 1]);
            string[] part = args[at + 2].Split((char)47);
            float look = float.Parse(args[at + 3], System.Globalization.CultureInfo.InvariantCulture);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (popup != null) ClosePopup();
            Show(customisePanel);
            var items = CosmeticLibrary.Instance.Items(cat).Where(x => cat != CosmeticCategory.Table || Worlds.Is(x)).ToList();
            for (int i = int.Parse(part[0]); i < items.Count; i += int.Parse(part[1]))
            {
                customise.TestIdFilter = items[i].id;
                customise.TestShow(cat, 1f);
                yield return new WaitForSecondsRealtime(look);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                customise.TestPreviewId(cat, items[i].id);
                double open = watch.Elapsed.TotalMilliseconds, last = open, worst = 0, worstAt = 0, ready = -1, seen = -1;
                int slow = 0;
                var world = UnityEngine.Object.FindObjectsByType<WorldView>().FirstOrDefault(w => w.transform.parent.name == "View" && w.transform.parent.parent.name == "Stage");
                while (watch.Elapsed.TotalSeconds < (cat == CosmeticCategory.Celebration ? 3.2 : 2.2))
                {
                    yield return null;
                    double now = watch.Elapsed.TotalMilliseconds;
                    if (now - last > worst) { worst = now - last; worstAt = now; }
                    if (now - last > 40) slow++;
                    if (seen < 0 && world != null && world.GetComponentsInChildren<Image>().Any(m => m.enabled && m.name.EndsWith("Scene"))) seen = now;
                    if (ready < 0 && world != null && world.Ready) ready = now;
                    last = now;
                }
                Debug.Log("[PreviewTimes] " + items[i].id + " open=" + open.ToString("0") + " worst=" + worst.ToString("0") + " at=" + worstAt.ToString("0") + " slow=" + slow + (world != null ? " sharp=" + ready.ToString("0") + " world=" + seen.ToString("0") : ""));
                customise.TestPreview(CosmeticCategory.Table, -1);
            }
            Debug.Log("[PreviewTimes] done");
            Application.Quit();
        }

        // Testing only (-palace-wallettest): checks WalletGuard in the real game.
        private IEnumerator WalletTest()
        {
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (popup != null) ClosePopup();

            // Remember everything this test changes.
            var lib = CosmeticLibrary.Instance;
            var keys = new List<string> { "palace.coins", "palace.sig", "palace.ui.k2", "palace.ui.k3", "palace.history" };
            var items = new List<CosmeticItem>();
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory))) items.AddRange(lib.Items(c));
            foreach (var item in items) keys.Add("palace.own." + item.id);
            foreach (var p in ShopCatalog.Products) keys.Add("palace.iap.owned." + p.Id);
            var saved = new Dictionary<string, (bool has, int i, string s)>();
            foreach (string k in keys) saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k, int.MinValue), PlayerPrefs.GetString(k, null));

            int passed = 0, failed = 0;
            void Check(bool ok, string what) { if (ok) passed++; else failed++; Debug.Log("[WalletTest] " + (ok ? "OK    " : "FAILED ") + what); }
            var buyable = items.Find(it => it.price > 0 && !it.storeOnly && !SeasonalEvents.IsEventItem(it.id) && !Cosmetics.Owns(it));
            var grantable = items.FindLast(it => it.price > 0 && !Cosmetics.Owns(it) && it != buyable);

            // 1. Honest play: earning, buying, a reward unlock and a purchase all keep the fingerprint valid.
            WalletGuard.ForgetCheck();
            int start = Cosmetics.Coins;
            Cosmetics.AddCoins(Cosmetics.PriceOf(buyable) + 500);
            bool bought = Cosmetics.TryBuy(buyable);
            Cosmetics.Grant(grantable.id);
            Shop.Grant("palace.coins.small", null);
            int honest = Cosmetics.Coins;
            WalletGuard.ForgetCheck();
            Check(Cosmetics.Coins == honest && !WalletGuard.LastCheckFoundTampering && bought && Cosmetics.Owns(buyable) && Cosmetics.Owns(grantable),
                $"honest play passes the check (coins {start} -> {honest}, bought {buyable.id}, unlocked {grantable.id})");

            // 2. A save editor sets a huge coin total and unlocks an item: both are put back on the next start.
            var stolen = items.Find(it => it.price > 0 && !Cosmetics.Owns(it));
            PlayerPrefs.SetInt("palace.coins", 999999);
            PlayerPrefs.SetInt("palace.own." + stolen.id, 1);
            WalletGuard.ForgetCheck();
            Check(Cosmetics.Coins == honest && !Cosmetics.Owns(stolen) && WalletGuard.LastCheckFoundTampering,
                $"an edited save is caught: 999,999 coins back to {Cosmetics.Coins}, {stolen.id} locked again");

            // 3. A memory editor changes the coins while the game runs: the saved value comes back.
            WalletGuard.SimulateMemoryEdit(999999);
            Check(Cosmetics.Coins == honest, $"a memory edit is caught: coins read {Cosmetics.Coins}");

            // 4. Someone deletes the fingerprints but keeps the backup: still caught.
            PlayerPrefs.SetInt("palace.coins", 50000);
            PlayerPrefs.DeleteKey("palace.sig");
            WalletGuard.ForgetCheck();
            Check(Cosmetics.Coins == honest && WalletGuard.LastCheckFoundTampering, "deleting the fingerprint is caught");

            // 5. A save from before this update (no fingerprint or backup at all) is trusted once, not wiped.
            foreach (string k in new[] { "palace.sig", "palace.ui.k2", "palace.ui.k3" }) PlayerPrefs.DeleteKey(k);
            WalletGuard.ForgetCheck();
            Check(Cosmetics.Coins == honest && !WalletGuard.LastCheckFoundTampering && Cosmetics.Owns(buyable),
                "an older save without fingerprints keeps its coins and unlocks");
            WalletGuard.ForgetCheck();
            Check(!WalletGuard.LastCheckFoundTampering && Cosmetics.Coins == honest, "...and is fingerprinted from then on");

            // Put everything back as it was.
            foreach (var kv in saved)
            {
                if (!kv.Value.has) PlayerPrefs.DeleteKey(kv.Key);
                else if (kv.Value.i != int.MinValue) PlayerPrefs.SetInt(kv.Key, kv.Value.i);
                else PlayerPrefs.SetString(kv.Key, kv.Value.s);
            }
            PlayerPrefs.Save();
            WalletGuard.ForgetCheck();
            Debug.Log($"[WalletTest] done: {passed} passed, {failed} failed (saved values restored, coins {Cosmetics.Coins})");
            Application.Quit();
        }

        // Testing only (-palace-shoptest): delivers every shop product the way the store does when a purchase goes through.
        private IEnumerator ShopTest()
        {
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            if (popup != null) ClosePopup();

            var keys = new List<string> { "palace.coins", "palace.sig", "palace.ui.k2", "palace.ui.k3", "palace.history", "palace.gift.day", "palace.ads.spgames", "palace.ads.shownat",
                "palace.ads." + DateTime.UtcNow.ToString("yyyyMMdd") };
            foreach (var p in ShopCatalog.Products) keys.Add("palace.iap.owned." + p.Id);
            var saved = new Dictionary<string, (bool has, int i, string s)>();
            foreach (string k in keys) saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k, int.MinValue), PlayerPrefs.GetString(k, null));
            foreach (var p in ShopCatalog.Products) PlayerPrefs.DeleteKey("palace.iap.owned." + p.Id); // start as a new player
            PlayerPrefs.DeleteKey("palace.history");
            WalletGuard.Resign();

            int passed = 0, failed = 0;
            void Check(bool ok, string what) { if (ok) passed++; else failed++; Debug.Log("[ShopTest] " + (ok ? "OK    " : "FAILED ") + what); }
            string Tx() => "shoptest-" + Guid.NewGuid().ToString("N");
            // Stand in for the ad network (release builds have no ads until LevelPlay is connected).
            var realInterstitial = InterstitialAds.Backend;
            var realRewarded = RewardedAds.Backend;
            InterstitialAds.Backend = new TestInterstitialBackend();
            RewardedAds.Backend = new TestAdBackend();

            // 1. Each coin bag adds exactly its coins.
            foreach (var bag in ShopCatalog.Products)
            {
                if (bag.Coins <= 0) continue;
                int before = Cosmetics.Coins;
                bool confirmed = Shop.Grant(bag.Id, Tx());
                Check(confirmed && Cosmetics.Coins == before + bag.Coins, $"{bag.Title} ({bag.FallbackPrice}): {before:N0} -> {Cosmetics.Coins:N0} coins (+{bag.Coins:N0})");
            }

            // 2. The store delivering the same order twice (a restart, a restore) never pays out twice.
            string order = Tx();
            int once = Cosmetics.Coins;
            Shop.Grant("palace.coins.small", order);
            int afterFirst = Cosmetics.Coins;
            Shop.Grant("palace.coins.small", order);
            Check(afterFirst == once + ShopCatalog.Find("palace.coins.small").Coins && Cosmetics.Coins == afterFirst, "the same order delivered twice only adds its coins once");
            Check(PurchaseHistory.Money.Count == 4, "the purchase history shows each purchase once: " + PurchaseHistory.Money.Count + " (expected 4)");

            // 3. After-match ads: due after every 2nd single-player game, never in the first 3.
            PlayerPrefs.DeleteKey("palace.ads.spgames");
            PlayerPrefs.DeleteKey("palace.ads.shownat");
            var dueAfter = new List<int>();
            for (int g = 1; g <= 8; g++)
            {
                InterstitialAds.SinglePlayerGameFinished();
                if (InterstitialAds.Due) dueAfter.Add(g);
            }
            Check(string.Join(",", dueAfter) == "4,6,8", "an ad is due after single-player games " + string.Join(", ", dueAfter) + " (expected 4, 6, 8)");
            bool carriedOn = false;
            InterstitialAds.ShowIfDue(() => carriedOn = true);
            yield return new WaitForSecondsRealtime(3.6f); // the 3-second test ad plays
            Check(carriedOn && !InterstitialAds.Due, "the ad plays, the game carries on afterwards, and it doesn't play twice for the same match");

            // 4. Remove Ads: owned, offered no more, after-match ads stop, the ad bonus is instant.
            Check(ShopCatalog.Offered().Exists(p => p.AdFree), "Remove Ads is in the shop (this build has ads)");
            while (CloudProgress.Busy) yield return null;
            PlayerPrefs.DeleteKey("palace.gift.day");
            int beforeAdFree = Cosmetics.Coins;
            Check(Shop.Grant("palace.removeads", Tx()) && Shop.HasAdFree, "Remove Ads is owned once bought");
            InterstitialAds.SinglePlayerGameFinished();
            InterstitialAds.SinglePlayerGameFinished();
            Check(!InterstitialAds.Due, "with Remove Ads, no after-match ads are due");
            Check(Cosmetics.Coins == beforeAdFree + DailyGift.Coins, $"buying it adds today's +{DailyGift.Coins} coins by itself");
            DailyGift.PayAdFree();
            Show(mainPanel);
            Check(Cosmetics.Coins == beforeAdFree + DailyGift.Coins, "and only once that day, however often the menu opens");
            PlayerPrefs.SetInt("palace.gift.day", Progress.Today - 1);
            Show(mainPanel);
            Check(Cosmetics.Coins == beforeAdFree + 2 * DailyGift.Coins && MenuFx.CoinsSeen == Cosmetics.Coins && popup == null, $"the next day adds +{DailyGift.Coins} more, with no message and no flying coins");
            Shop.Buy(ShopCatalog.Find("palace.removeads"));
            Check(Shop.HasAdFree, "buying Remove Ads again is refused politely (already owned), nothing charged twice");

            PlayerPrefs.DeleteKey("palace.iap.owned.palace.removeads");
            // 5. Where there are no ads, free coins come once a day instead.
            PlayerPrefs.DeleteKey("palace.gift.day");
            int beforeGift = Cosmetics.Coins;
            Check(DailyGift.Claim() && !DailyGift.Claim() && !DailyGift.Ready && Cosmetics.Coins == beforeGift + DailyGift.Coins, $"the free coins can be claimed once: +{DailyGift.Coins}");
            PlayerPrefs.SetInt("palace.gift.day", Progress.Today - 1);
            Check(DailyGift.Ready, "and they're back the next day");

            foreach (var kv in saved)
            {
                if (!kv.Value.has) PlayerPrefs.DeleteKey(kv.Key);
                else if (kv.Value.i != int.MinValue) PlayerPrefs.SetInt(kv.Key, kv.Value.i);
                else PlayerPrefs.SetString(kv.Key, kv.Value.s);
            }
            PlayerPrefs.Save();
            WalletGuard.ForgetCheck();
            InterstitialAds.Backend = realInterstitial;
            RewardedAds.Backend = realRewarded;
            Debug.Log($"[ShopTest] done: {passed} passed, {failed} failed (saved values restored, coins {Cosmetics.Coins})");
            Application.Quit();
        }

        // Testing only (-palace-nametest folder): types names into the real "Your name" boxes, as a player would.
        private IEnumerator NameTest()
        {
            string[] args = TestArgs.All;
            int i = Array.IndexOf(args, "-palace-nametest");
            string dir = i + 1 < args.Length ? args[i + 1] : "nametest";
            Directory.CreateDirectory(dir);
            string original = GameSettings.PlayerName;

            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();

            var cases = new (string typed, bool multiplayer)[]
            {
                ("Alex", false), ("fuck", false), ("f.u.c.k", false), ("Sh1t Head", false), ("Big Dick", false),
                ("Dickens", false), ("kurwa", false), ("Łukasz", false), ("mierda", false), ("José", false),
                ("Scheiße", false), ("putain", false), ("сука", false), ("Наташа", false), ("Monique", false),
                ("cazzo", true), ("Sushi Tom", true), ("blyat", true), ("Alex", true)
            };
            int shot = 0;
            foreach (var (typed, multiplayer) in cases)
            {
                Show(multiplayer ? multiPanel : singlePanel);
                if (multiplayer) multi.Open();
                yield return new WaitForSecondsRealtime(0.3f);
                var input = (multiplayer ? multiPanel : singlePanel).GetComponentInChildren<TMP_InputField>(true);
                string before = GameSettings.PlayerName;
                input.text = typed;              // as if typed...
                input.onEndEdit.Invoke(typed);   // ...and the box left
                yield return new WaitForSecondsRealtime(0.3f);
                bool kept = GameSettings.PlayerName != before || GameSettings.PlayerName == typed;
                Debug.Log($"[NameTest] {(multiplayer ? "multiplayer" : "single player")}: typed \"{typed}\" -> " +
                          (kept ? $"saved as \"{GameSettings.PlayerName}\"" : $"refused, box shows \"{input.text}\""));
                TestShots.Capture(Path.Combine(dir, $"name_{shot++:00}.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            GameSettings.PlayerName = original;
            Debug.Log("[NameTest] done");
            Application.Quit();
        }

        // Testing only: every category filtered to the Strike collections, then each burn and win playing.
        private IEnumerator FirstRunShots()
        {
            string[] args = TestArgs.All;
            int i = Array.IndexOf(args, "-palace-firstrun");
            string dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "firstrunshots";
            Directory.CreateDirectory(dir);

            yield return new WaitForSecondsRealtime(5f);
            Debug.Log("[FirstRun] 1 story popupOpen=" + (popup != null) + " menuReady=" + menuReady + " mainVisible=" + mainPanel.activeSelf);
            TestShots.Capture(Path.Combine(dir, "1_story.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            PressButton(root.parent, Loc.T("Skip"));

            for (float t = 0f; t < 10f && !menuReady; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Debug.Log("[FirstRun] 2 menu menuReady=" + menuReady + " dailyCanClaim=" + DailyRewards.CanClaim + " monthlyCanClaim=" + MonthlyRewards.CanClaim
                      + " popupOpen=" + (popup != null));
            TestShots.Capture(Path.Combine(dir, "2_menu_after_story.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }

        private static void PressButton(Transform under, string label)
        {
            foreach (var b in under.GetComponentsInChildren<Button>())
            {
                var text = b.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null && text.text == label) { Debug.Log("[FirstRun] pressed " + label); b.onClick.Invoke(); return; }
            }
            Debug.Log("[FirstRun] no button " + label);
        }

        // Testing: the animated tables in Customise, each big preview twice (to see it move), and the friends leaderboard.
        private IEnumerator LiveShots()
        {
            string[] args = TestArgs.All;
            int i = Array.IndexOf(args, "-palace-liveshots");
            string dir = i + 1 < args.Length ? args[i + 1] : "liveshots";
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            Show(customisePanel);
            customise.TestIdFilter = Worlds.FirstPrefix;
            customise.TestShow(CosmeticCategory.Table, 1f);
            yield return new WaitForSecondsRealtime(1.2f);
            TestShots.Capture(Path.Combine(dir, "live_tables.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            foreach (string key in new[] { "aurora", "ember", "space", "neon", "reef" })
            {
                customise.TestPreviewId(CosmeticCategory.Table, Worlds.FirstPrefix + key);
                for (int shot = 0; shot < 2; shot++)
                {
                    yield return new WaitForSecondsRealtime(shot == 0 ? 1f : 0.8f);
                    TestShots.Capture(Path.Combine(dir, "big_" + key + "_" + shot + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                customise.TestPreview(CosmeticCategory.Table, -1);
            }
            customise.TestIdFilter = null;
            // Prices: nothing without the gold star may cost more than 15,000 coins (tables 11,000).
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
            {
                var all = CosmeticLibrary.Instance.Items(c);
                var plain = all.Where(x => !x.premium).ToList();
                var premium = all.Where(x => x.premium).ToList();
                Debug.Log("[Prices] " + c + ": plain " + plain.Count + " up to " + plain.Max(Cosmetics.PriceOf) + ", premium " + premium.Count
                    + (premium.Count > 0 ? " from " + premium.Min(Cosmetics.PriceOf) + " to " + premium.Max(Cosmetics.PriceOf) : ""));
            }
            foreach (var (cat, at) in new[] { (CosmeticCategory.Table, 0.93f), (CosmeticCategory.Deck, 0.6f), (CosmeticCategory.CardBack, 0.75f), (CosmeticCategory.NameStyle, 0f) })
            {
                customise.TestShow(cat, at);
                yield return new WaitForSecondsRealtime(1f);
                TestShots.Capture(Path.Combine(dir, "prices_" + cat + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            customise.TestPreviewId(CosmeticCategory.CardBack, Cosmetics.WornId(CosmeticCategory.CardBack));
            yield return new WaitForSecondsRealtime(0.6f);
            TestShots.Capture(Path.Combine(dir, "show_off.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            customise.TestClosePreview();
            Friends.AddSampleFriendsForTesting();
            Show(progressPanel);
            progressMenu.TestShow(3);
            yield return new WaitForSecondsRealtime(0.6f);
            TestShots.Capture(Path.Combine(dir, "friends.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            // Player cards: someone with picks, someone without, then yours.
            foreach (string id in new[] { "sample0", "sample1", "recent0", "" })
            {
                if (id == "")
                {
                    // Five picks: the first one drops off.
                    foreach (string pick in new[] { "cb_strike_matchred", "table_live_reef", "fx_strike_matchblue", "win_strike_matchred", "deck_premium_neon" })
                        foreach (var item in Showcase.Parse(pick))
                            if (!Showcase.Has(item)) Showcase.Toggle(item);
                    Debug.Log("[Showcase] picks " + Showcase.MineText);
                }
                progressMenu.OpenCard(id);
                yield return new WaitForSecondsRealtime(1.2f);
                TestShots.Capture(Path.Combine(dir, "card_" + (id == "" ? "you" : id) + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            customise.TestPreviewId(CosmeticCategory.Table, "table_live_reef"); // an item tapped on a card: opens over it
            yield return new WaitForSecondsRealtime(0.8f);
            TestShots.Capture(Path.Combine(dir, "card_item_big.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            for (int f = 0; f < 5; f++) Friends.Forget("sample" + f);
            for (int f = 0; f < 2; f++) Friends.Forget("recent" + f);
            Application.Quit();
        }

        // Testing only (-palace-friendshots <dir>): the friends screens with sample friends, then the coins. Also checks friend codes and links.
        private IEnumerator FriendShots()
        {
            string[] args = TestArgs.All;
            string dir = args[Array.IndexOf(args, "-palace-friendshots") + 1];
            while (!mainPanel.activeSelf) yield return null;
            Friends.ForgetTestPlayers();
            IEnumerator Shot(string name, float wait)
            {
                yield return new WaitForSecondsRealtime(wait);
                TestShots.Capture(Path.Combine(dir, name + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            var own = Friends.ParseCode("Add me:\n" + Friends.MyNamedCode + "\nGet the game: " + NativeShare.StoreLink);
            string typo = Friends.MyCode.Substring(0, 3) + (Friends.MyCode[3] == 'A' ? "B" : "A") + Friends.MyCode.Substring(4);
            bool codes = own != null && Friends.MyId.StartsWith(own.Value.id) && own.Value.name == GameSettings.PlayerName && Friends.ParseCode(typo) == null && Friends.ParseCode("hello there friends") == null;
            InviteLinks.Read("shedhead://join/ab12cd");
            InviteLinks.Read("shedhead://friend/" + Uri.EscapeDataString(Friends.MyNamedCode));
            InviteLinks.Read("shedhead://join/../../x");
            string join = InviteLinks.TakeJoin(), friend = InviteLinks.TakeFriend();
            Debug.Log("[FriendShots] codes " + (codes ? "OK" : "FAILED (" + own + ")") + ", links " + (join == "AB12CD" && friend == Friends.MyNamedCode ? "OK" : "FAILED (" + join + ", " + friend + ")"));

            FriendWatch.TestHold = true;
            Show(multiPanel);
            multi.Open();
            yield return Shot("f1_multi_empty", 0.6f);
            Friends.AddSampleFriendsForTesting();
            var mia = Friends.Find("sample0");
            var oscar = Friends.Find("sample3");
            FriendWatch.SetRooms(new List<Net.FriendRoom>
            {
                new Net.FriendRoom { Id = "t1", HostKey = "X", Name = mia.name, Avatar = mia.avatar, Level = mia.level, Players = 4, Max = 10, Playing = true, Friend = mia }
            });
            yield return Shot("f2_multi_friends", 1.2f);
            FriendWatch.SetRooms(new List<Net.FriendRoom>
            {
                new Net.FriendRoom { Id = "t1", HostKey = "X", Name = mia.name, Avatar = mia.avatar, Level = mia.level, Players = 2, Max = 10, InvitedMe = true, Friend = mia },
                new Net.FriendRoom { Id = "t2", HostKey = "Y", Name = oscar.name, Avatar = oscar.avatar, Level = oscar.level, Players = 4, Max = 10, Playing = true, Friend = oscar }
            });
            yield return Shot("f2_multi_banner", 1.2f);
            Show(mainPanel);
            yield return Shot("f3_main", 1.4f);
            FriendsUI.AddFriend(multiPanel.transform);
            Show(multiPanel);
            multi.Open();
            yield return Shot("f4_add", 0.6f);
            foreach (Transform child in multiPanel.transform) if (child.name == "FriendsWindow") Destroy(child.gameObject);
            Net.NetSession.GetOrCreate().InviteNext("sample1");
            FriendsUI.InviteFriends(multiPanel.transform, () => { });
            yield return Shot("f5_invite", 0.6f);
            foreach (Transform child in multiPanel.transform) if (child.name == "FriendsWindow") Destroy(child.gameObject);
            Show(progressPanel);
            progressMenu.TestShow(3);
            yield return Shot("f6_tab", 0.8f);
            progressMenu.OpenCard("sample0");
            yield return Shot("f7_card", 1f);
            for (int f = 0; f < 5; f++) Friends.Forget("sample" + f);
            for (int f = 0; f < 2; f++) Friends.Forget("recent" + f);
            FriendWatch.SetRooms(new List<Net.FriendRoom>());

            // The coins: the shop's bags, then some arriving there and on the main menu (pictures only, nothing is added).
            Show(customisePanel);
            customise.OpenShop();
            yield return Shot("c1_shop", 1.2f);
            MenuFx.Coins(customisePanel.transform, 2500);
            for (int i = 0; i < 4; i++) yield return Shot("c2_shop_coins" + i, 0.1f);
            yield return new WaitForSecondsRealtime(1.5f);
            Show(mainPanel);
            yield return new WaitForSecondsRealtime(1f);
            MenuFx.Coins(mainPanel.transform, 250);
            for (int i = 0; i < 3; i++) yield return Shot("c3_main_coins" + i, 0.2f);
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        // Testing only (-palace-fixes): coins after signing in, name and picture backup, the back button and sudoku at midnight. Puts everything back after.
        private IEnumerator FixesCheck()
        {
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            ClosePopup();
            while (ItemReveal.Take() != null) { }
            int bad = 0;
            void Check(string what, bool ok) { if (!ok) bad++; Debug.Log("[Fixes] " + (ok ? "ok: " : "WRONG: ") + what); }

            // From the Shop, where your look is hidden, to another tab with an outlined name on: it used to crash.
            NameStyle outlined = CosmeticLibrary.Instance.nameStyles.Find(n => n.outlineWidth > 0f);
            Show(customisePanel);
            customise.OpenShop();
            yield return null;
            bool drawn = false;
            try
            {
                customise.TestTryOn(CosmeticCategory.NameStyle, outlined.id, false);
                customise.TestShow(CosmeticCategory.Table, 1f);
                drawn = true;
            }
            catch (NullReferenceException) { }
            yield return null;
            Check("shop: an outlined name is drawn while hidden, and keeps its outline",
                drawn && customisePanel.GetComponentsInChildren<TextMeshProUGUI>().Any(t => t.name == "Name" && Mathf.Approximately(t.outlineWidth, outlined.outlineWidth)));
            customise.TestLeave();
            Show(mainPanel);

            int realCoins = Cosmetics.Coins, realPicture = GameSettings.Avatar;
            string realName = GameSettings.PlayerName, realSaved = PlayerPrefs.GetString("palace.cloud.savedAt", "0");
            bool hadOld = PlayerPrefs.HasKey("palace.cloud.oldsave");
            int realOld = PlayerPrefs.GetInt("palace.cloud.oldsave", 0);
            string[] ids = { "tA", "tB", "tG" };
            void NewPhone(int coins, bool old = false)
            {
                foreach (string id in ids) PlayerPrefs.DeleteKey("palace.cloud.synced." + id);
                PlayerPrefs.DeleteKey("palace.cloud.sending");
                PlayerPrefs.SetInt("palace.cloud.oldsave", old ? 1 : 0);
                Cosmetics.SetCoinsFromCloud(coins);
                GameSettings.RestoreName(GameSettings.NoName);
                GameSettings.Avatar = -1;
            }
            var cloud = new Dictionary<string, string>();
            NewPhone(5000);
            GameSettings.PlayerName = "Tester";
            Cosmetics.EquipPicture(0);
            CloudProgress.TestSync("tG", cloud);
            CloudProgress.TestSync("tG", cloud);
            Check("syncing twice changes nothing: " + Cosmetics.Coins, Cosmetics.Coins == 5000);
            NewPhone(0);
            CloudProgress.TestSync("tA", cloud);
            Cosmetics.AddCoins(120);
            CloudProgress.TestSync("tA", cloud);
            CloudProgress.TestSync("tG", cloud);
            Check("new phone, won 120, then signed in: " + Cosmetics.Coins, Cosmetics.Coins == 5120);
            Check("name and picture came back: " + GameSettings.PlayerName, GameSettings.PlayerName == "Tester" && GameSettings.Avatar == 0);
            Cosmetics.AddCoins(-1000);
            CloudProgress.TestSync("tG", cloud, true, false); // the answer never arrives
            CloudProgress.TestSync("tG", cloud);
            Check("spent 1,000, the answer got lost: " + Cosmetics.Coins, Cosmetics.Coins == 4120);
            Cosmetics.AddCoins(50);
            CloudProgress.TestSync("tG", cloud, false); // the upload fails
            Cosmetics.AddCoins(50);
            CloudProgress.TestSync("tG", cloud);
            Check("won 100 with a failed upload between: " + Cosmetics.Coins, Cosmetics.Coins == 4220);
            CloudProgress.TestSync("tB", cloud);
            Cosmetics.AddCoins(30);
            CloudProgress.TestSync("tG", cloud);
            Check("a spell without the account, then back: " + Cosmetics.Coins, Cosmetics.Coins == 4250);
            NewPhone(4200, true);
            CloudProgress.TestSync("tG", cloud);
            Check("updating from an older version doesn't double coins: " + Cosmetics.Coins, Cosmetics.Coins == 4250);
            GameSettings.PlayerName = "Newer";
            CloudProgress.TestSync("tG", cloud);
            Check("a new name is kept: " + GameSettings.PlayerName, GameSettings.PlayerName == "Newer");
            foreach (string id in ids) PlayerPrefs.DeleteKey("palace.cloud.synced." + id);
            PlayerPrefs.DeleteKey("palace.cloud.sending");
            if (hadOld) PlayerPrefs.SetInt("palace.cloud.oldsave", realOld); else PlayerPrefs.DeleteKey("palace.cloud.oldsave");
            PlayerPrefs.SetString("palace.cloud.savedAt", realSaved);
            GameSettings.RestoreName(realName);
            GameSettings.Avatar = realPicture;
            Cosmetics.SetCoinsFromCloud(realCoins);

            // Sudoku: yesterday's puzzle finished today, then today's.
            // Five Waves: one loss is forgiven, two end the run, and the next one opens a day after it was started. GameLaunch is put back after.
            WaveRun.ResetForTesting();
            bool ready = WaveRun.Now == WaveRun.State.Ready;
            WaveRun.Launch();
            bool again = WaveRun.Finish(true) == WaveRun.Result.Again && WaveRun.Wave == 1, on = WaveRun.Finish(false) == WaveRun.Result.Next && WaveRun.Wave == 2;
            bool lost = WaveRun.Finish(true) == WaveRun.Result.Lost && !WaveRun.CanPlay;
            WaveRun.TestHoursPassed(23.9);
            bool shut = !WaveRun.CanPlay;
            WaveRun.TestHoursPassed(0.2);
            bool open24 = WaveRun.Now == WaveRun.State.Ready;
            WaveRun.Launch();
            bool fresh = WaveRun.Wave == 1 && !WaveRun.ChanceUsed;
            for (int i = 0; i < 4; i++) WaveRun.Finish(false);
            bool won = WaveRun.Finish(false) == WaveRun.Result.Won && !WaveRun.CanPlay;
            Check("five waves: ready " + ready + ", again " + again + ", next " + on + ", lost " + lost + ", shut " + shut + ", open after a day " + open24 + ", fresh " + fresh + ", won " + won, ready && again && on && lost && shut && open24 && fresh && won);
            WaveRun.ResetForTesting();

            // Every wave's own rules reach the game, and a normal game afterwards has yours, not the wave's.
            WaveRun.Launch();
            bool reach = true;
            for (int i = 1; i <= WaveRules.Count; i++)
            {
                WaveRun.TestAt(i);
                WaveRun.Launch();
                reach &= GameLaunch.Wave && EveryRule(GameLaunch.Rules) == EveryRule(WaveRun.Current.Rules) && EveryRule(GameLaunch.Rules) != EveryRule(new HouseRules());
            }
            SetUpSinglePlayer(false);
            bool own = !GameLaunch.Wave && GameLaunch.Rules.FaceDownCards == GameModes.FaceDown && EveryRule(GameLaunch.Rules) == EveryRule(GameModes.BuildRules());

            // Face-down cards: your choice reaches Single Player and never an online room.
            int realDown = GameModes.FaceDown;
            bool downs = true;
            foreach (int n in new[] { 1, 3, 5 })
            {
                GameModes.FaceDown = n;
                SetUpSinglePlayer(false);
                downs &= GameLaunch.Rules.FaceDownCards == n && GameModes.BuildRules(true).FaceDownCards == HouseRules.TableCards;
            }
            GameModes.FaceDown = realDown;
            Check("face-down cards: 1, 3 or 5 against computers, always 3 online", downs);
            Check("wave rules: reach the game " + reach + ", stay out of a normal one " + own, reach && own);
            WaveRun.ResetForTesting();

            DailyGames.ResetForTesting();
            int yesterday = DailyGames.FinishSudoku(Progress.Today - 1), twice = DailyGames.FinishSudoku(Progress.Today - 1);
            bool open = DailyGames.CanSudokuPay;
            int today = DailyGames.FinishSudoku(Progress.Today);
            Check("sudoku over midnight paid " + yesterday + ", again " + twice + ", today " + today, yesterday == 100 && twice == 0 && open && today == 100 && !DailyGames.CanSudokuPay);
            DailyGames.ResetForTesting();
            Cosmetics.SetCoinsFromCloud(realCoins);
            Cosmetics.NotifyChanged();

            // Back: every screen closes and leaves the main menu.
            var wait = new WaitForSecondsRealtime(0.7f);

            var screens = new (string name, Action open)[]
            {
                ("Single Player", () => Show(singlePanel)), ("Multiplayer", () => OpenMultiplayer()), ("How to Play", () => Show(howPanel)), ("Settings", () => Show(settingsPanel)),
                ("Customise", OpenCustomise), ("Shop", OpenShopFromMenu), ("Friends", OpenFriendsFromMenu),
                ("Daily games", () => DailyGamesPanel.Open(root, cardTheme)), ("Daily rewards", () => DailyRewardsPanel.Open(root)),
                ("Prize wheel", () => PrizeWheelPanel.Open(root)), ("Mystery cards", () => MysteryCardsPanel.Open(root, cardTheme)),
                ("Item won", () => ItemReveal.Won(CosmeticLibrary.Instance.banners[1])), ("New picture", () => ItemReveal.NewPicture(0))
            };
            foreach (var s in screens)
            {
                s.open();
                yield return wait;
                if (s.name == "Item won" || s.name == "New picture") yield return new WaitForSecondsRealtime(1f);
                var front = BackKey.InFront(root.parent);
                bool covered = front != null;
                GoBack();
                yield return wait;
                front = BackKey.InFront(root.parent);
                Check("back closes " + s.name, covered && mainPanel.activeSelf && popup == null && front == null && MenuInFront);
                if (popup != null) ClosePopup();
                Show(mainPanel);
                yield return wait;
            }
            foreach (bool sudoku in new[] { true, false })
            {
                if (sudoku) CardSudokuPanel.Open(root, cardTheme); else BurnFieldPanel.Open(root, cardTheme);
                yield return wait;
                GoBack();
                yield return wait;
                bool list = root.parent.GetComponentInChildren<DailyGamesPanel>() != null;
                GoBack();
                yield return wait;
                Check("back twice from " + (sudoku ? "Card Sudoku" : "Don't Get Burnt"), list && root.parent.GetComponentInChildren<DailyGamesPanel>() == null && popup == null);
            }
            GoBack();
            yield return wait;
            bool asked = popup != null;
            string[] args = TestArgs.All;
            TestShots.Capture(args[Array.IndexOf(args, "-palace-fixes") + 1]);
            yield return wait;
            GoBack();
            Check("back on the main menu asks first, and back again stays", asked && popup == null);
            Popup("Test", "A question", "Yes", () => { }, "No", () => { });
            GoBack();
            Check("back can't answer a real question", popup != null);
            ClosePopup();
            Debug.Log("[Fixes] TEST DONE, wrong: " + bad);
            yield return null;
            Application.Quit();
        }

        // Testing only (-palace-levels folder): climbs from level 59 to 100, checks every level reward arrives and none can be bought or won, and pictures the Levels tab. Puts everything back after.
        private IEnumerator LevelCheck()
        {
            string[] args = TestArgs.All;
            string dir = args[Array.IndexOf(args, "-palace-levels") + 1];
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (popup != null) ClosePopup();
            while (ItemReveal.Take() != null) { }
            int xp = PlayerPrefs.GetInt("palace.xp", 0), coins = Cosmetics.Coins, top = PlayerPrefs.GetInt("palace.stat.Level", 0), bad = 0;
            void Check(string what, bool ok) { if (!ok) bad++; Debug.Log("[Levels] " + what + ": " + (ok ? "right" : "WRONG")); }
            int XpFor(int level) { int sum = 0; for (int l = 1; l < level; l++) sum += Progress.XpToNextLevel(l); return sum; }
            var items = new List<CosmeticItem>();
            for (int l = 1; l <= LevelRewards.Top; l++) items.AddRange(LevelRewards.At(l).Where(r => r.Item != null).Select(r => r.Item));
            foreach (var item in items) PlayerPrefs.DeleteKey("palace.own." + item.id);
            PlayerPrefs.SetInt("palace.xp", XpFor(60) - 10);
            Check("eight rewards exist", items.Count == 8);
            Check("none owned at level 59", Progress.Level == 59 && !items.Any(Cosmetics.Owns));
            Cosmetics.AddCoins(1000000);
            Check("none can be bought", !items.Any(i => Cosmetics.TryBuy(i) || Cosmetics.TryBuyFor(i, 1)));
            Check("none in today's deals", !DailyShop.Today().Any(d => LevelRewards.LevelOf(d.Item.id) > 0));
            Cosmetics.AddCoins(-1000000);
            Show(progressPanel);
            progressMenu.TestShow(5);
            yield return new WaitForSecondsRealtime(2.5f);
            TestShots.Capture(Path.Combine(dir, "levels59.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            progressMenu.TestScroll(0f);
            yield return new WaitForSecondsRealtime(0.6f);
            TestShots.Capture(Path.Combine(dir, "levels59b.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            int paid = Cosmetics.Coins, due = 0, shown = 0, pictures = 0;
            for (int level = 60; level <= LevelRewards.Top; level++)
            {
                Progress.AwardXp(XpFor(level) - Progress.TotalXp);
                due += Progress.LevelUpCoins(level) + (level == 100 ? 10000 : 0);
                foreach (var item in items) if (Cosmetics.Owns(item) != (LevelRewards.LevelOf(item.id) <= level)) { bad++; Debug.Log("[Levels] WRONG owner of " + item.id + " at level " + level); }
                for (var e = ItemReveal.Take(); e != null; e = ItemReveal.Take()) { if (e.Value.Item != null) shown++; else pictures++; }
            }
            Check("coins paid " + (Cosmetics.Coins - paid) + ", due " + due, Cosmetics.Coins - paid == due);
            Check("pop-ups: " + shown + " items, " + pictures + " pictures", shown == 8 && pictures == 3);
            Check("nothing left after 100", LevelRewards.NextAfter(100) == 0);
            progressMenu.TestShow(5);
            yield return new WaitForSecondsRealtime(1.2f);
            TestShots.Capture(Path.Combine(dir, "levels100.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            foreach (string id in new[] { LevelRewards.Frame, LevelRewards.Crowned, LevelRewards.World })
            {
                ItemReveal.Won(items.Find(i => i.id == id));
                yield return new WaitForSecondsRealtime(2.6f);
                TestShots.Capture(Path.Combine(dir, "won_" + id + ".png"));
                yield return new WaitForSecondsRealtime(0.4f);
                customise.TestClosePreview();
            }
            // Every reward at once: each pop-up's Equip button must change its own section and nothing else.
            var kinds = (CosmeticCategory[])Enum.GetValues(typeof(CosmeticCategory));
            var worn = kinds.Select(Cosmetics.EquippedId).ToArray();
            int wornPicture = GameSettings.Avatar, presses = 0;
            foreach (var item in items)
            {
                int sections = kinds.Count(k => CosmeticLibrary.Instance.Items(k)?.Any(i => i.id == item.id) == true);
                if (sections != 1) { bad++; Debug.Log("[Levels] WRONG: " + item.id + " is in " + sections + " sections"); }
            }
            foreach (var k in kinds) PlayerPrefs.SetString("palace.equip." + k, "");
            Cosmetics.EquipPicture(-1);
            PlayerPrefs.SetInt("palace.xp", XpFor(60) - 10);
            Progress.AwardXp(XpFor(100) - Progress.TotalXp);
            for (float until = Time.realtimeSinceStartup + 30f; presses < 11 && Time.realtimeSinceStartup < until;)
            {
                var before = kinds.Select(Cosmetics.EquippedId).Append(GameSettings.Avatar.ToString()).ToArray();
                if (!customise.TestPressEquip()) { yield return new WaitForSecondsRealtime(0.2f); continue; }
                presses++;
                var after = kinds.Select(Cosmetics.EquippedId).Append(GameSettings.Avatar.ToString()).ToArray();
                var changed = Enumerable.Range(0, after.Length).Where(n => after[n] != before[n]).ToList();
                Check("equip " + presses + " changed only " + string.Join(", ", changed.Select(n => (n < kinds.Length ? kinds[n].ToString() : "Picture") + " to " + after[n])), changed.Count == 1);
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Check(presses + " pop-ups equipped", presses == 11);
            Check("the whole set is worn together", items.All(i => i.id == LevelRewards.Frame || Cosmetics.IsEquipped(ItemReveal.CategoryOf(i), i)) && AvatarArt.Pictures[GameSettings.AvatarIfUnlocked].level == 100);
            Cosmetics.Equip(CosmeticCategory.Frame, items.Find(i => i.id == LevelRewards.Frame));
            Check("one frame at a time", Cosmetics.IsEquipped(CosmeticCategory.Frame, items.Find(i => i.id == LevelRewards.Frame)) && !Cosmetics.IsEquipped(CosmeticCategory.Frame, items.Find(i => i.id == LevelRewards.Crowned)));
            // The Picture section itself: its own Equip buttons, with everything unlocked.
            Show(customisePanel);
            customise.Open();
            customise.TestShowPictures(0.225f);
            yield return new WaitForSecondsRealtime(1.5f);
            TestShots.Capture(Path.Combine(dir, "pictures.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            var others = kinds.Select(Cosmetics.EquippedId).ToArray();
            int tiles = 0;
            for (; tiles < 6; tiles++)
            {
                int was = GameSettings.Avatar;
                if (!customise.TestPressTile(tiles)) break;
                yield return new WaitForSecondsRealtime(0.4f);
                if (GameSettings.Avatar == was || customise.TestEquippedTiles() > 1 || !kinds.Select(Cosmetics.EquippedId).SequenceEqual(others)) { bad++; Debug.Log("[Levels] WRONG: Picture section, button " + tiles + ", equipped tiles " + customise.TestEquippedTiles()); }
            }
            Check(tiles + " Picture buttons pressed: one picture at a time, nothing else touched", tiles == 6);
            Cosmetics.EquipPicture(Array.FindIndex(AvatarArt.Pictures, p => p.level == 100));
            PlayerPrefs.SetInt("palace.xp", XpFor(60));
            foreach (var item in items) PlayerPrefs.DeleteKey("palace.own." + item.id); // left over from test games wearing them
            Debug.Log("[Levels] at level " + Progress.Level + " worn: " + string.Join(", ", items.Where(i => Cosmetics.IsEquipped(ItemReveal.CategoryOf(i), i)).Select(i => i.id + (Cosmetics.OwnsId(i.id) ? " (saved as owned)" : ""))) + ", picture " + GameSettings.AvatarIfUnlocked);
            Check("nothing above your level stays worn", !items.Any(i => LevelRewards.LevelOf(i.id) > 60 && Cosmetics.IsEquipped(ItemReveal.CategoryOf(i), i)) && GameSettings.AvatarIfUnlocked == -1);
            for (int n = 0; n < kinds.Length; n++) PlayerPrefs.SetString("palace.equip." + kinds[n], worn[n]);
            Cosmetics.EquipPicture(wornPicture);
            PlayerPrefs.SetInt("palace.xp", xp);
            PlayerPrefs.SetInt("palace.stat.Level", top);
            Cosmetics.AddCoins(coins - Cosmetics.Coins);
            Debug.Log("[Levels] TEST DONE, wrong: " + bad);
            yield return null;
            Application.Quit();
        }

        // Testing only (-palace-spinall folder): a full bank of spins used at once, and the coins, XP and items checked against the cards.
        // Testing only (-palace-buytest <dir>): the question before buying, going back, and buying. Also friend requests, coming in and going out. Everything is put back.
        private IEnumerator BuyTest()
        {
            string[] args = TestArgs.All;
            string dir = args[Array.IndexOf(args, "-palace-buytest") + 1];
            FriendWatch.TestHold = true;
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (Array.IndexOf(args, "-palace-alerts") >= 0)
            {
                Popup(Loc.T("Friend alerts"), Loc.T(FriendAlertsQuestion), "Yes please", null, "Not now", null);
                yield return new WaitForSecondsRealtime(0.8f);
                TestShots.Capture(Path.Combine(dir, "alerts_question.png"));
                yield return new WaitForSecondsRealtime(0.4f);
                ClosePopup();
                InviteLinks.Read("shedhead://friends"); // as if a friend request's notification was tapped
                yield return new WaitForSecondsRealtime(1f);
                Debug.Log("[BuyTest] tapping a request opens Friends: " + progressPanel.activeSelf);
                Show(settingsPanel);
                for (int t = 0; t < settingsTabs.Length; t++) settingsTabs[t].gameObject.SetActive(t == 3);
                IEnumerator Snap(string name)
                {
                    yield return new WaitForSecondsRealtime(0.8f);
                    TestShots.Capture(Path.Combine(dir, name + ".png"));
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                yield return Snap("save_tab");
                AskDeleteData();
                yield return Snap("delete_question");
                ClosePopup();
                void Say(bool ok, string what) => Debug.Log("[BuyTest] " + (ok ? "OK      " : "FAILED  ") + what);

                // Report or block someone from a random game.
                Friends.TestForget("recent0");
                Friends.MeetAll(new[] { new Net.LobbySeat { PlayerId = "recent0", Name = "Tom", Avatar = 46, Level = 9, Showcase = "" } }, false);
                OpenFriendsFromMenu();
                yield return null;
                progressMenu.OpenCard("recent0");
                yield return Snap("player_card");
                Button Named(string label) => root.parent.GetComponentsInChildren<Button>().LastOrDefault(x => x.GetComponentInChildren<TextMeshProUGUI>()?.text == label);
                Named("Report or block").onClick.Invoke();
                yield return Snap("report_block");
                Named("Block").onClick.Invoke();
                yield return null;
                Say(Friends.IsBlocked(Friends.KeyOf("recent0")) && Friends.FindAnyone("recent0") == null, "blocking takes them off the list");
                Friends.MeetAll(new[] { new Net.LobbySeat { PlayerId = "recent0", Name = "Tom" } }, false);
                Say(Friends.FindAnyone("recent0") == null, "and they don't come back");
                Friends.TestForget("recent0");

                // The new version pop-up.
                Show(mainPanel);
                startupDone = true;
                UpdateCheck.Test("{\"android\":7,\"androidOldest\":0}", 7);
                yield return new WaitForSecondsRealtime(0.5f);
                Say(popup == null, "up to date: nothing shown");
                UpdateCheck.Test("not a number file", 7);
                yield return new WaitForSecondsRealtime(0.3f);
                Say(popup == null, "no version file: nothing shown");
                UpdateCheck.Test("{\"android\":8,\"androidOldest\":0}", 7);
                yield return Snap("update");
                Say(popup != null && Named("Later") != null, "a newer version is offered");
                Named("Later").onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.5f);
                Say(popup == null, "Later: not again today");
                UpdateCheck.Test("{\"android\":8,\"androidOldest\":8}", 7);
                yield return Snap("update_must");
                Say(popup != null && Named("Later") == null && !popupCanClose, "too old: only Update now");
                UpdateCheck.Test("", 7);
                ClosePopup();
                AskContinue();
                yield return Snap("continue_question");
                ClosePopup();
                Show(singlePanel);
                yield return Snap("single_player");
                Show(mainPanel);
                if (Array.IndexOf(args, "-palace-deletetest") >= 0)
                {
                    DeleteData();
                    yield return Snap("deleting");
                    for (float t = 0f; t < 25f && Named("Close") == null && Named("OK") == null; t += 0.5f) yield return new WaitForSecondsRealtime(0.5f);
                    yield return Snap("deleted");
                    Say(Named("Close") != null, "everything was deleted online");
                    PlayerPrefs.SetInt("palace.leftover", 1);
                    PlayerPrefs.Save();
                }

                Quit();
                yield break;
            }
            void Check(bool ok, string what) => Debug.Log("[BuyTest] " + (ok ? "OK      " : "FAILED  ") + what);
            IEnumerator Shot(string name, float wait)
            {
                yield return new WaitForSecondsRealtime(wait);
                TestShots.Capture(Path.Combine(dir, name + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            int start = Cosmetics.Coins;
            Cosmetics.AddCoins(60000);
            Show(customisePanel);
            customise.OpenShop();
            var lib = CosmeticLibrary.Instance;
            foreach (var c in new[] { CosmeticCategory.Table, CosmeticCategory.Effects, CosmeticCategory.CardBack })
            {
                var item = lib.Items(c).LastOrDefault(i => i.price > 0 && !i.storeOnly && !SeasonalEvents.IsEventItem(i.id) && PlayerPrefs.GetInt("palace.own." + i.id, 0) == 0 && !Cosmetics.Owns(i));
                bool had = item == null; // this save owns them all: take one away for the test
                if (had)
                {
                    item = lib.Items(c).Last(i => i.price > 0 && !i.storeOnly && !SeasonalEvents.IsEventItem(i.id) && !Cosmetics.IsEquipped(c, i));
                    PlayerPrefs.DeleteKey("palace.own." + item.id);
                }
                int before = Cosmetics.Coins, price = Cosmetics.PriceOf(item);
                customise.TestAskBuy(item);
                Check(!customise.TestAnswer("Button Confirm buy") && Cosmetics.Coins == before, "a double tap can't buy " + item.displayName);
                yield return Shot("buy_" + c, 1.4f);
                Check(customise.TestAnswer("Button Go back") && Cosmetics.Coins == before && !Cosmetics.Owns(item), "going back keeps the coins");
                yield return null;
                customise.TestAskBuy(item);
                yield return new WaitForSecondsRealtime(0.8f);
                Check(customise.TestAnswer("Button Confirm buy") && Cosmetics.Coins == before - price && Cosmetics.Owns(item), "buying takes " + price + " and unlocks it");
                yield return Shot("bought_" + c, 1f);
                customise.TestClosePreview();
                string worn = Cosmetics.WornId(c);
                customise.TestAskBuy(item); // yours now, so it offers to equip it
                yield return Shot("owned_" + c, 0.8f);
                Check(customise.TestPressEquip() && Cosmetics.IsEquipped(c, item), "tapping it again offers to equip it");
                Cosmetics.Equip(c, lib.Items(c).FirstOrDefault(i => i.id == worn));
                if (had) PlayerPrefs.SetInt("palace.own." + item.id, 1);
                else PlayerPrefs.DeleteKey("palace.own." + item.id);
                Cosmetics.AddCoins(price);
            }
            Cosmetics.AddCoins(start - Cosmetics.Coins);
            Check(Cosmetics.Coins == start, "coins put back");

            // Friend requests from three made-up players.
            string[] ids = { "00000000000000a1", "00000000000000a2", "00000000000000a3" };
            string From(string id, char kind) => Friends.KeyOf(Friends.MyId) + kind + Friends.TestScramble(id, Friends.MyId);
            foreach (string id in ids) Friends.TestForget(id);
            int pals = Friends.All.Count, asked = Friends.Asked.Count, sent = Friends.Sent.Count;
            Debug.Log("[BuyTest] before: friends " + pals + ", asked " + asked + ", sent " + sent);
            Friends.Receive(Friends.KeyOf(ids[0]), From(ids[0], '?'), "Mia", 3, 12, "frame_violet_rift");
            Friends.Receive(Friends.KeyOf(ids[1]), From(ids[1], '?'), "Alexander the 3rd", 7, 48, "");
            Friends.Receive(Friends.KeyOf(ids[1]), From(ids[1], '?'), "Alexander the 3rd", 7, 48, "");
            Friends.Receive("ABCDEF", From(ids[2], '?'), "Faker", 1, 1, "");
            Friends.Receive(Friends.KeyOf(ids[2]), From(ids[2], 'y'), "Faker", 1, 1, "");
            Check(Friends.Asked.Count == asked + 2 && Friends.All.Count == pals, "two requests, once each; a fake one and an answer nobody asked for are ignored");
            Friends.AddByCode("Tom#" + Friends.CodeOf(ids[2]));
            Check(Friends.HasSent(ids[2]) && Friends.Find(ids[2]) == null && Friends.Outgoing.Contains(Friends.KeyOf(ids[2]) + "?"), "asking by code waits for an answer");
            Show(mainPanel);
            yield return Shot("ask_banner", 1.4f);
            Show(progressPanel);
            progressMenu.TestShow(3);
            yield return Shot("ask_pending", 0.8f);
            Friends.Accept(ids[0]);
            Friends.Decline(ids[1]);
            Friends.Receive(Friends.KeyOf(ids[1]), From(ids[1], '?'), "Alexander the 3rd", 7, 48, "");
            Check(Friends.Find(ids[0]) != null && Friends.Outgoing.Contains(Friends.KeyOf(ids[0]) + "y") && Friends.Asked.Count == asked, "accepting makes a friend and tells them; a declined one can't ask again");
            Friends.Receive(Friends.KeyOf(ids[2]), From(ids[2], 'y'), "Tom", 5, 9, "");
            Check(Friends.Find(ids[2]) != null && Friends.Sent.Count == sent, "their yes makes a friend");
            Show(mainPanel);
            yield return Shot("ask_accepted", 1.4f);
            foreach (string id in ids) Friends.TestForget(id);
            Check(Friends.All.Count == pals, "made-up players removed");
            Show(settingsPanel);
            yield return Shot("settings", 0.6f);
            Debug.Log("[BuyTest] TEST DONE");
            Application.Quit();
        }

        private IEnumerator SpinAllShots()
        {
            string[] args = TestArgs.All;
            string dir = args[Array.IndexOf(args, "-palace-spinall") + 1];
            Directory.CreateDirectory(dir);
            void Shot(string name) => TestShots.Capture(Path.Combine(dir, name + ".png"));
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (popup != null) ClosePopup();
            while (ItemReveal.Take() != null) { }
            for (int go = 0; go < 2; go++)
            {
                PrizeWheel.TestCollection(go == 0 ? false : (bool?)null);
                PrizeWheel.AddBonusSpins(go == 0 ? 10 : 3 - PrizeWheel.SpinsAvailable);
                var panel = PrizeWheelPanel.Open(root, DrawPrize);
                yield return new WaitForSecondsRealtime(0.8f);
                Shot("spin" + go + "_ready");
                yield return new WaitForSecondsRealtime(0.4f);
                int coins = Cosmetics.Coins, xp = Progress.TotalXp, spins = PrizeWheel.SpinsAvailable;
                panel.TestSpinAll();
                var won = panel.TestLast;
                Debug.Log("[SpinAll] " + spins + " spins gave " + won.Count + " cards, spins won " + won.Sum(r => r.Spins) + ", left " + PrizeWheel.SpinsAvailable);
                Debug.Log("[SpinAll] coins on cards " + won.Sum(r => r.Coins) + ", added " + (Cosmetics.Coins - coins) + "; XP on cards " + won.Sum(r => r.Xp) + ", added " + (Progress.TotalXp - xp)
                          + "; items " + won.Count(r => r.Item != null) + ", all owned " + won.All(r => r.Item == null || Cosmetics.Owns(r.Item)));
                yield return new WaitForSecondsRealtime(2f);
                Shot("spin" + go + "_dealing");
                yield return new WaitForSecondsRealtime(1.4f);
                Shot("spin" + go + "_turning");
                yield return new WaitForSecondsRealtime(5f);
                Shot("spin" + go + "_all");
                yield return new WaitForSecondsRealtime(0.5f);
                bool item = panel.TestTapItem();
                yield return new WaitForSecondsRealtime(0.8f);
                if (item) { Shot("spin" + go + "_item"); yield return new WaitForSecondsRealtime(0.5f); GoBack(); yield return new WaitForSecondsRealtime(0.5f); }
                GoBack(); // Done
                yield return new WaitForSecondsRealtime(1.2f);
                Shot("spin" + go + "_after");
                yield return new WaitForSecondsRealtime(0.4f);
                GoBack();
                yield return new WaitForSecondsRealtime(0.4f);
                Debug.Log("[SpinAll] back closed everything: " + (panel == null && mainPanel.activeSelf && popup == null));
            }
            Debug.Log("[SpinAll] TEST DONE");
            Application.Quit();
        }

        // Testing only (-palace-equip folder): wins one item of every kind and two pictures, presses Equip Item on each, and checks it's worn. Puts everything back after.
        private IEnumerator EquipCheck()
        {
            string[] args = TestArgs.All;
            string dir = args[Array.IndexOf(args, "-palace-equip") + 1];
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (popup != null) ClosePopup();
            while (ItemReveal.Take() != null) { }
            int wasPicture = GameSettings.Avatar, xp = PlayerPrefs.GetInt("palace.xp", 0), bad = 0;
            PlayerPrefs.SetInt("palace.xp", 10000000); // every picture unlocked
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
            {
                var items = CosmeticLibrary.Instance.Items(c);
                if (items == null || items.Count < 3) continue;
                string worn = PlayerPrefs.GetString("palace.equip." + c, "");
                var item = items[items.Count - 2];
                if (Cosmetics.IsEquipped(c, item)) item = items[items.Count - 3];
                bool owned = Cosmetics.Owns(item);
                if (!owned) PlayerPrefs.SetInt("palace.own." + item.id, 1);
                ItemReveal.Won(item);
                yield return new WaitForSecondsRealtime(1.8f);
                bool pressed = customise.TestPressEquip(), ok = pressed && Cosmetics.IsEquipped(c, item);
                if (item is FrameSkin f) ok &= menuAvatarFrame.sprite == f.Sprite;
                if (item is TableSkin) ok &= tableTheme.tableSkin == item;
                if (!ok) bad++;
                Debug.Log("[Equip] " + c + ": " + item.displayName + (ok ? " worn" : " NOT WORN, pressed " + pressed));
                PlayerPrefs.SetString("palace.equip." + c, worn);
                if (!owned) PlayerPrefs.DeleteKey("palace.own." + item.id);
            }
            foreach (string name in new[] { "Vinyl Record", "Horseshoe" })
            {
                int i = Array.FindIndex(AvatarArt.Pictures, p => p.name == name);
                ItemReveal.NewPicture(i);
                yield return new WaitForSecondsRealtime(1.8f);
                TestShots.Capture(Path.Combine(dir, name + " prompt.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                bool ok = customise.TestPressEquip() && GameSettings.AvatarIfUnlocked == i && menuAvatarPic.sprite == AvatarArt.Get(i);
                if (!ok) bad++;
                Debug.Log("[Equip] Picture: " + name + (ok ? " worn and showing on the menu" : " NOT WORN"));
                yield return new WaitForSecondsRealtime(0.3f);
                TestShots.Capture(Path.Combine(dir, name + " worn.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            PlayerPrefs.SetInt("palace.xp", xp);
            Cosmetics.EquipPicture(wasPicture);
            OpenFriendsFromMenu();
            progressMenu.OpenTab(0);
            yield return new WaitForSecondsRealtime(0.8f);
            TestShots.Capture(Path.Combine(dir, "daily.png"));
            yield return new WaitForSecondsRealtime(0.4f);
            var rewards = DailyRewardsPanel.Open(root);
            int days = PlayerPrefs.GetInt("palace.month.days", 0);
            foreach (int n in new[] { 13, 31 }) // part way through, then every day collected
            {
                PlayerPrefs.SetInt("palace.month.days", n);
                rewards.TestShowMonth(true);
                yield return new WaitForSecondsRealtime(0.8f);
                TestShots.Capture(Path.Combine(dir, "month" + n + ".png"));
                yield return new WaitForSecondsRealtime(0.4f);
            }
            PlayerPrefs.SetInt("palace.month.days", days);
            Debug.Log("[Equip] TEST DONE, wrong: " + bad);
            Application.Quit();
        }

        // Testing only (-palace-worlds folder [part of a name]): every no-table world, calm and stirring, with how long it takes to paint and to draw.
        private IEnumerator DumpArt()
        {
            string dir = TestArgs.Value("-palace-dumpart");
            Directory.CreateDirectory(dir);
            yield return null;
            foreach (var m in typeof(BurnArt).GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                var s = m is System.Reflection.PropertyInfo p && p.PropertyType == typeof(Sprite) ? (Sprite)p.GetValue(null) : null;
                if (s == null) continue;
                var rt = RenderTexture.GetTemporary(s.texture.width, s.texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(s.texture, rt);
                RenderTexture.active = rt;
                var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                File.WriteAllBytes(Path.Combine(dir, m.Name + ".png"), t.EncodeToPNG());
                Debug.Log("[Art] " + m.Name + " " + s.rect.width + "x" + s.rect.height + " pivot " + s.pivot / s.rect.size);
                RenderTexture.ReleaseTemporary(rt);
                yield return null;
            }
            Application.Quit();
        }

        private IEnumerator WorldShots()
        {
            string[] args = TestArgs.All;
            int at = Array.IndexOf(args, "-palace-worlds");
            string dir = args[at + 1], only = at + 2 < args.Length && !args[at + 2].StartsWith("-") ? args[at + 2] : "";
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1.5f);
            if (popup != null) ClosePopup();
            Transform root = mainPanel.transform.parent;
            foreach (var skin in CosmeticLibrary.Instance.tables.Where(t => t.world != TableWorld.None && only.Split(',').Any(t.id.Contains)))
            {
                float start = Time.realtimeSinceStartup, worst = 0f;
                var world = WorldView.Create(root, root.childCount, skin.world);
                while (!world.Ready) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
                float painted = Time.realtimeSinceStartup - start;
                yield return new WaitForSecondsRealtime(0.9f);
                float from = Time.realtimeSinceStartup;
                int frames = Time.frameCount;
                yield return new WaitForSecondsRealtime(1f);
                Debug.Log("[World] " + skin.id + ": painted in " + painted.ToString("0.00") + " s, worst frame " + (worst * 1000f).ToString("0") + " ms, then " + ((Time.realtimeSinceStartup - from) * 1000f / (Time.frameCount - frames)).ToString("0.00") + " ms a frame, " + world.GetComponentsInChildren<Image>().Length + " pieces");
                TestShots.Capture(Path.Combine(dir, skin.world + "_calm.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                world.LookAt(new Vector2(700f, 300f));
                world.Stir();
                yield return new WaitForSecondsRealtime(0.45f);
                TestShots.Capture(Path.Combine(dir, skin.world + "_stir.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                for (int shot = 0; shot < 9 && only.Length > 0; shot++) // one asked for by name: watched for a while longer
                {
                    TestShots.Capture(Path.Combine(dir, skin.world + "_" + shot + ".png"));
                    yield return new WaitForSecondsRealtime(0.75f);
                }
                Destroy(world.gameObject);
            }
            if (only == "")
            {
                Show(customisePanel);
                customise.TestIdFilter = Worlds.IdPrefix;
                foreach (float scroll in new[] { 1f, 0f })
                {
                    customise.TestShow(CosmeticCategory.Table, scroll);
                    yield return new WaitForSecondsRealtime(2f);
                    TestShots.Capture(Path.Combine(dir, "tiles_" + scroll + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                customise.TestPreviewId(CosmeticCategory.Table, "table_world_circle");
                yield return new WaitForSecondsRealtime(2f);
                TestShots.Capture(Path.Combine(dir, "big.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                customise.TestClosePreview();
                customise.TestIdFilter = null;
                Show(mainPanel);
                var before = Cosmetics.Table;
                tableTheme.tableSkin = CosmeticLibrary.Instance.tables.First(t => t.world == TableWorld.Forest);
                ShowTable();
                yield return new WaitForSecondsRealtime(2f);
                TestShots.Capture(Path.Combine(dir, "menu.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                tableTheme.tableSkin = before;
                ShowTable();
            }
            Debug.Log("[World] TEST DONE");
            Application.Quit();
        }

        // Testing only (-palace-field folder): Don't Get Burnt played by itself: burned, cleared for coins, then cleared for fun. Then Card Sudoku twice.
        private IEnumerator FieldShots()
        {
            string[] args = TestArgs.All;
            string dir = args[Array.IndexOf(args, "-palace-field") + 1];
            Directory.CreateDirectory(dir);
            void Shot(string name) => TestShots.Capture(Path.Combine(dir, name + ".png"));
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (popup != null) ClosePopup();
            DailyGames.ResetForTesting();
            var games = DailyGamesPanel.Open(root, cardTheme);
            yield return new WaitForSecondsRealtime(0.8f);
            Shot("menu");
            yield return new WaitForSecondsRealtime(0.4f);
            Destroy(games.gameObject);
            int coins = Cosmetics.Coins;
            for (int go = 0; go < 3; go++)
            {
                int n = go;
                var field = BurnFieldPanel.Open(root, cardTheme);
                yield return new WaitForSecondsRealtime(0.9f);
                yield return field.TestPlay(name => Shot(n + "_" + name), go == 0);
                Destroy(field.gameObject);
                Debug.Log("[BurnField] coins won by go " + (go + 1) + ": " + (Cosmetics.Coins - coins));
                coins = Cosmetics.Coins;
            }
            for (int go = 0; go < 2; go++)
            {
                int n = go;
                var sudoku = CardSudokuPanel.Open(root, cardTheme);
                yield return new WaitForSecondsRealtime(0.9f);
                yield return sudoku.TestPlay(name => Shot("s" + n + "_" + name));
                Destroy(sudoku.gameObject);
                Debug.Log("[Sudoku] coins won by go " + (go + 1) + ": " + (Cosmetics.Coins - coins));
                coins = Cosmetics.Coins;
            }
            games = DailyGamesPanel.Open(root, cardTheme);
            yield return new WaitForSecondsRealtime(0.8f);
            games.TestCall();
            yield return new WaitForSecondsRealtime(2f);
            string won = "";
            for (int tries = 0; tries < 500 && DailyGames.RightToday < 3; tries++)
            {
                DailyGames.ResetForTesting();
                won = "";
                while (DailyGames.CanCall) won += DailyGames.Call(true).coins + " ";
            }
            Debug.Log("[BurnField] three calls right won " + won);
            Shot("after");
            yield return new WaitForSecondsRealtime(0.4f);
            DailyGames.ResetForTesting();
            Debug.Log("[BurnField] TEST DONE");
            Application.Quit();
        }

        // Testing only (-palace-custperf): how long each Customise tab takes to open.
        private IEnumerator CustomisePerf()
        {
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            var watch = new System.Diagnostics.Stopwatch();
            watch.Start();
            Show(customisePanel);
            customise.Open();
            Debug.Log("[Perf] open Customise " + watch.ElapsedMilliseconds + " ms");
            for (int round = 0; round < 2; round++) // the second round is a tab you've already seen
                foreach (CosmeticCategory cat in Enum.GetValues(typeof(CosmeticCategory)))
                {
                    yield return null;
                    watch.Restart();
                    customise.TestShow(cat, 1f);
                    long build = watch.ElapsedMilliseconds;
                    int frames = 0;
                    float worst = 0f, start = Time.realtimeSinceStartup, last = start;
                    while (Time.realtimeSinceStartup - start < 3f)
                    {
                        customise.TestScrollShop(1f - Mathf.Clamp01((Time.realtimeSinceStartup - start) / 2.5f));
                        yield return null;
                        float now = Time.realtimeSinceStartup;
                        worst = Mathf.Max(worst, now - last);
                        last = now;
                        frames++;
                    }
                    Debug.Log("[Perf] round " + (round + 1) + " " + cat + ": build " + build + " ms, " + customise.TestShownCount + " items, "
                              + Mathf.RoundToInt(frames / 3f) + " fps, worst frame " + Mathf.RoundToInt(worst * 1000f) + " ms");
                }
            Debug.Log("[Perf] done");
            Application.Quit();
        }

        // Testing only (-palace-leavetest): the main menu's speed and memory before and after browsing every Customise tab.
        private IEnumerator LeaveTest()
        {
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (popup != null) ClosePopup();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return MenuSpeed("before browsing");
            Show(customisePanel);
            customise.Open();
            foreach (CosmeticCategory cat in Enum.GetValues(typeof(CosmeticCategory)))
            {
                customise.TestShow(cat, 1f);
                float worst = 0f, total = 0f;
                int frames = 0;
                while (total < 4f)
                {
                    customise.TestScrollShop(1f - Mathf.Clamp01(total / 3.8f));
                    yield return null;
                    worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                    total += Time.unscaledDeltaTime;
                    frames++;
                }
                Debug.Log("[Leave] " + cat + ": " + (total / frames * 1000f).ToString("0.00") + " ms a frame, worst " + (worst * 1000f).ToString("0") + " ms");
            }
            customise.OpenShop();
            yield return new WaitForSecondsRealtime(1f);
            yield return MenuSpeed("in the shop");
            customise.TestLeave();
            yield return MenuSpeed("straight after leaving");
            yield return MenuSpeed("a moment later");
            var watch = System.Diagnostics.Stopwatch.StartNew();
            int n = DrawnTextures.Restore();
            Debug.Log("[Leave] coming back from a payment window: " + n + " pictures sent again in " + watch.ElapsedMilliseconds + " ms");
            Application.Quit();
        }

        private static IEnumerator MenuSpeed(string when)
        {
            float worst = 0f, total = 0f;
            int frames = 0;
            while (total < 2.5f)
            {
                yield return null;
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                total += Time.unscaledDeltaTime;
                frames++;
            }
            long bytes = 0;
            int drawn = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                if (t.format != TextureFormat.RGBA32 || !t.isReadable) continue;
                drawn++;
                bytes += t.width * t.height * 8L; // one copy for the game, one for the graphics chip
            }
            Debug.Log("[Leave] " + when + ": " + (total / frames * 1000f).ToString("0.00") + " ms a frame, worst " + (worst * 1000f).ToString("0") + " ms, "
                      + drawn + " drawn pictures using " + (bytes >> 20) + " MB, " + Resources.FindObjectsOfTypeAll<Graphic>().Length + " pieces on screen or hidden, game memory "
                      + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20) + " MB");
        }

        private IEnumerator StrikeShots()
        {
            string[] args = TestArgs.All;
            int i = Array.IndexOf(args, "-palace-strikeshots");
            string dir = i + 1 < args.Length ? args[i + 1] : "strikeshots";
            Directory.CreateDirectory(dir);
            string only = i + 2 < args.Length && !args[i + 2].StartsWith("-") ? args[i + 2] : null; // one collection, e.g. "syrenka"
            var sets = only == null ? StrikeCollections.All : StrikeCollections.All.FindAll(x => only.Split(',').Contains(x.key));
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            Show(customisePanel);
            customise.TestIdFilter = only == null ? "strike_" : "strike_" + only;
            foreach (CosmeticCategory cat in Enum.GetValues(typeof(CosmeticCategory)))
            {
                customise.TestShow(cat, 1f);
                yield return new WaitForSecondsRealtime(1.2f);
                TestShots.Capture(Path.Combine(dir, "strike_" + cat + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            foreach (var set in sets)
            {
                // The big previews of the animated back and banner, twice, to see them move.
                foreach (var (cat, id) in new[] { (CosmeticCategory.CardBack, set.BackId), (CosmeticCategory.Banner, set.BannerId), (CosmeticCategory.Frame, set.FrameId), (CosmeticCategory.Table, set.TableId) })
                {
                    customise.TestShow(cat, 1f);
                    customise.TestPreviewId(cat, id);
                    for (int shot = 0; shot < (cat == CosmeticCategory.Table ? 1 : 2); shot++)
                    {
                        yield return new WaitForSecondsRealtime(shot == 0 ? 1f : 0.7f);
                        TestShots.Capture(Path.Combine(dir, "big_" + cat + "_" + set.key + "_" + shot + ".png"));
                        yield return new WaitForSecondsRealtime(0.3f);
                    }
                    customise.TestPreview(CosmeticCategory.Table, -1);
                }
                customise.TestShow(CosmeticCategory.Effects, 1f);
                customise.TestPreviewId(CosmeticCategory.Effects, set.BurnId);
                for (int shot = 0; shot < 5; shot++) // several moments of the burn
                {
                    yield return new WaitForSecondsRealtime(0.3f);
                    TestShots.Capture(Path.Combine(dir, "burn_" + set.key + "_" + shot + ".png"));
                }
                yield return new WaitForSecondsRealtime(0.3f);
                customise.TestPreview(CosmeticCategory.Table, -1);
                customise.TestShow(CosmeticCategory.Celebration, 1f);
                customise.TestPreviewId(CosmeticCategory.Celebration, set.WinId);
                for (int shot = 0; shot < 6; shot++) // and of the win
                {
                    yield return new WaitForSecondsRealtime(0.6f);
                    TestShots.Capture(Path.Combine(dir, "win_" + set.key + "_" + shot + ".png"));
                }
                yield return new WaitForSecondsRealtime(0.3f);
                customise.TestPreview(CosmeticCategory.Table, -1);
            }
            customise.TestIdFilter = null;
            customise.TestShow(CosmeticCategory.CardBack, 1f);
            customise.TestOwnedFilter(1);
            yield return new WaitForSecondsRealtime(0.8f);
            TestShots.Capture(Path.Combine(dir, "owned_filter.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            customise.TestOwnedFilter(0);

            // The "You won!" pop-up, over the main menu: a card back, then a burn effect playing.
            Show(mainPanel);
            var lib = CosmeticLibrary.Instance;
            var blast = only != null && sets.Count > 0 ? sets[0] : StrikeCollections.All[6];
            foreach (var (item, name) in new (CosmeticItem, string)[] { (lib.backs.Find(b => b.id == blast.BackId), "won_back"), (lib.effects.Find(e => e.id == blast.BurnId), "won_burn") })
            {
                ItemReveal.Won(item);
                yield return new WaitForSecondsRealtime(2.4f);
                TestShots.Capture(Path.Combine(dir, name + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
                customise.TestPreview(CosmeticCategory.Table, -1);
            }
            Application.Quit();
        }

        private IEnumerator MenuShots()
        {
            string[] args = TestArgs.All;
            int i = Array.IndexOf(args, "-palace-menushots");
            string dir = i + 1 < args.Length ? args[i + 1] : "menushots";
            Directory.CreateDirectory(dir);

            yield return new WaitForSecondsRealtime(1.2f);
            TestShots.Capture(Path.Combine(dir, "splash.png"));
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) // the daily streak reward
            {
                TestShots.Capture(Path.Combine(dir, "menu_daily_reward.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                ClosePopup();
            }

            var shots = new (GameObject panel, string name)[]
            {
                (mainPanel, "menu_main"), (customisePanel, "menu_customise"), (singlePanel, "menu_single"), (multiPanel, "menu_multiplayer"),
                (howPanel, "menu_howto"), (settingsPanel, "menu_settings"), (creditsPanel, "menu_credits")
            };
            foreach (var shot in shots)
            {
                Show(shot.panel);
                if (shot.panel == multiPanel) multi.Open();
                if (shot.panel == customisePanel) customise.Open();
                yield return new WaitForSecondsRealtime(shot.panel == mainPanel ? 1.4f : 0.4f); // the main buttons pop in one by one
                TestShots.Capture(Path.Combine(dir, shot.name + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }

            // Every item tab, top, middle and bottom (cheapest first, flags last).
            Show(customisePanel);
            customise.Open();
            foreach (CosmeticCategory cat in Enum.GetValues(typeof(CosmeticCategory)))
                foreach (float at in new[] { 1f, 0.5f, 0f })
                {
                    customise.TestShow(cat, at);
                    yield return new WaitForSecondsRealtime(0.8f);
                    TestShots.Capture(Path.Combine(dir, "menu_customise_" + cat + "_" + at + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
            foreach (var (cat, scrollTo) in new[] { (CosmeticCategory.Frame, 0.55f), (CosmeticCategory.Frame, 0.35f) })
            {
                customise.TestShow(cat, scrollTo);
                yield return new WaitForSecondsRealtime(0.8f);
                TestShots.Capture(Path.Combine(dir, "menu_customise_newframes_" + scrollTo + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            customise.TestShowPictures(0f);
            yield return new WaitForSecondsRealtime(0.8f);
            TestShots.Capture(Path.Combine(dir, "menu_customise_pictures_end.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Show(customisePanel);
            customise.OpenShop();
            yield return new WaitForSecondsRealtime(0.5f);
            TestShots.Capture(Path.Combine(dir, "menu_shop.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            customise.TestScrollShop(0f);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_shop_end.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            // The "Do you want to equip it?" pop-ups: a bought banner, then a picture from levelling up.
            var lib = CosmeticLibrary.Instance;
            if (lib != null && lib.banners.Count > 3)
            {
                ItemReveal.Bought(lib.banners[3]);
                ItemReveal.NewPicture(AvatarArt.Count - 1);
                yield return new WaitForSecondsRealtime(2.2f);
                TestShots.Capture(Path.Combine(dir, "menu_equip_prompt.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                customise.TestClosePreview();
                yield return new WaitForSecondsRealtime(0.5f);
                TestShots.Capture(Path.Combine(dir, "menu_equip_picture.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                customise.TestClosePreview();
                yield return new WaitForSecondsRealtime(0.3f);
            }

            // Streak freezes and the welcome-back gift: check-in scenarios on a copy of the saved values (put back after).
            string[] dayKeys = { "palace.streak.last", "palace.stat.DayStreak", "palace.stat.StreakFreezes", "palace.stat.FreezeProgress",
                "palace.comeback.pending", "palace.comeback.last", "palace.freeze.used", "palace.freeze.saved", "palace.freeze.init", "palace.stat.BestDayStreak" };
            var savedDays = dayKeys.Select(k => (k, PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k, 0))).ToArray();
            void DayTest(string name, int away, int streak, int freezes)
            {
                Progress.TestDaysAway(away, streak, freezes);
                PlayerPrefs.SetInt("palace.comeback.pending", 0);
                PlayerPrefs.SetInt("palace.freeze.used", 0);
                Progress.CheckIn();
                Debug.Log("[DayTest] " + name + ": away " + away + " days, streak " + streak + " with " + freezes + " freezes -> streak " + Progress.DayStreak
                          + ", freezes " + Progress.StreakFreezes + ", freeze notice " + Progress.FreezeNoticePending + ", welcome-back gift for " + WelcomeBack.Pending + " days");
            }
            DayTest("next day", 1, 4, 1);           // expect 5, freezes 1, no notice, no gift
            DayTest("missed one", 2, 4, 1);         // expect 5, freezes 0, notice
            DayTest("missed two, one freeze", 3, 4, 1); // expect 1 (not enough), gift for 3 days
            DayTest("missed two, two freezes", 3, 4, 2); // expect 5, freezes 0, notice, gift for 3 days
            DayTest("week away", 8, 4, 2);         // expect 1, freezes 2, gift for 8 days
            DayTest("streak of 1", 2, 1, 2);        // expect 1, freezes kept (not worth one)
            Show(mainPanel);
            yield return new WaitForSecondsRealtime(0.6f);
            PlayerPrefs.SetInt("palace.comeback.pending", 8);
            ShowWelcomeBack();
            yield return new WaitForSecondsRealtime(0.5f);
            TestShots.Capture(Path.Combine(dir, "menu_welcome_back.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            ClosePopup();
            ShowStreakSaved(1, 12);
            yield return new WaitForSecondsRealtime(0.5f);
            TestShots.Capture(Path.Combine(dir, "menu_streak_saved.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            ClosePopup();
            foreach (var (k, had, v) in savedDays) { if (had) PlayerPrefs.SetInt(k, v); else PlayerPrefs.DeleteKey(k); }
            PlayerPrefs.Save();

            // House rules: everything on, then with a few powers off (put back afterwards).
            Show(singlePanel);
            GameModePanel.Open(singlePanel.transform, () => 4, RefreshOpponents);
            yield return new WaitForSecondsRealtime(0.5f);
            TestShots.Capture(Path.Combine(dir, "menu_house_rules.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            { var open = GameObject.Find("HouseRulesPanel"); if (open != null) Destroy(open); }
            bool eight = GameModes.Eight.On, queen = GameModes.Queen.On;
            GameModes.Eight.On = false; GameModes.Queen.On = false;
            GameModePanel.Open(singlePanel.transform, () => 4, RefreshOpponents);
            yield return new WaitForSecondsRealtime(0.5f);
            TestShots.Capture(Path.Combine(dir, "menu_house_rules_off.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            { var open = GameObject.Find("HouseRulesPanel"); if (open != null) Destroy(open); }
            RefreshOpponents();
            yield return new WaitForSecondsRealtime(0.3f);
            TestShots.Capture(Path.Combine(dir, "menu_single_rules_off.png"));
            GameModes.Eight.On = eight; GameModes.Queen.On = queen;
            RefreshOpponents();
            yield return new WaitForSecondsRealtime(0.3f);

            // Avatar frames on the Customise screen.
            Show(customisePanel);
            customise.TestShow(CosmeticCategory.Frame, 1f);
            yield return new WaitForSecondsRealtime(0.6f);
            TestShots.Capture(Path.Combine(dir, "menu_customise_frames.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            customise.TestShow(CosmeticCategory.Frame, 0f);
            yield return new WaitForSecondsRealtime(0.6f);
            TestShots.Capture(Path.Combine(dir, "menu_customise_frames_end.png"));
            yield return new WaitForSecondsRealtime(0.3f);

            // The card backs, banners and pictures drawn in code (at the end of their lists).
            foreach (var (cat, label) in new[] { (CosmeticCategory.CardBack, "backs"), (CosmeticCategory.Banner, "banners") })
                foreach (float at in new[] { 0f, 0.12f, 0.24f, 0.36f, 0.48f, 0.6f, 0.72f })
                {
                    customise.TestShow(cat, at);
                    yield return new WaitForSecondsRealtime(1.2f);
                    TestShots.Capture(Path.Combine(dir, "menu_new_" + label + "_" + Mathf.RoundToInt(at * 100f) + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
            foreach (float at in new[] { 0f, 0.35f })
            {
                customise.TestShowPictures(at);
                yield return new WaitForSecondsRealtime(0.8f);
                TestShots.Capture(Path.Combine(dir, "menu_new_pictures_" + Mathf.RoundToInt(at * 100f) + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }

            // The prize wheel: before, during and after a spin.
            Show(mainPanel);
            var wheelPanel = PrizeWheelPanel.Open(root);
            yield return new WaitForSecondsRealtime(0.7f);
            TestShots.Capture(Path.Combine(dir, "menu_wheel.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            wheelPanel.TestSpin();
            yield return new WaitForSecondsRealtime(1.2f);
            TestShots.Capture(Path.Combine(dir, "menu_wheel_spinning.png"));
            yield return new WaitForSecondsRealtime(4.5f);
            TestShots.Capture(Path.Combine(dir, "menu_wheel_won.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Destroy(wheelPanel.gameObject);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_main_after_spin.png"));
            yield return new WaitForSecondsRealtime(0.3f);

            // Daily rewards: the calendar with today's reward waiting, then claimed.
            Progress.CheckIn();
            PlayerPrefs.DeleteKey("palace.daily.claimed"); // both calendars waiting
            PlayerPrefs.DeleteKey("palace.month.last");
            RefreshDaily();
            var daily = DailyRewardsPanel.Open(root);
            yield return new WaitForSecondsRealtime(0.7f);
            TestShots.Capture(Path.Combine(dir, "menu_daily.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            bool startedOnWeek = !daily.TestOnMonth;
            daily.TestClaim();
            Debug.Log("[DailyTest] " + (startedOnWeek && daily.TestOnMonth && MonthlyRewards.CanClaim ? "OK" : "FAILED") + ": week first " + startedOnWeek + ", straight to the month " + daily.TestOnMonth + ", month still to collect " + MonthlyRewards.CanClaim);
            yield return new WaitForSecondsRealtime(0.8f);
            TestShots.Capture(Path.Combine(dir, "menu_daily_claimed.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            daily.TestClaim();
            yield return new WaitForSecondsRealtime(0.8f);
            daily.TestShowMonth(true);
            yield return new WaitForSecondsRealtime(0.6f);
            TestShots.Capture(Path.Combine(dir, "menu_monthly.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Destroy(daily.gameObject);
            yield return new WaitForSecondsRealtime(0.3f);

            // The daily mini-games: before and after one call.
            DailyGames.ResetForTesting();
            var dailyGames = DailyGamesPanel.Open(root, cardTheme);
            yield return new WaitForSecondsRealtime(0.8f);
            TestShots.Capture(Path.Combine(dir, "menu_dailygames.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            dailyGames.TestCall();
            yield return new WaitForSecondsRealtime(0.9f);
            TestShots.Capture(Path.Combine(dir, "menu_dailygames_call.png"));
            yield return new WaitForSecondsRealtime(1.5f);
            Destroy(dailyGames.gameObject);
            DailyGames.ResetForTesting();
            yield return new WaitForSecondsRealtime(0.3f);

            // Mystery cards: one ready, one waiting, a pick to place; then the card chooser. Cleared afterwards.
            Show(mainPanel);
            MysteryCards.SampleForTesting();
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_main_badges.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            var mystery = MysteryCardsPanel.Open(root, cardTheme);
            yield return new WaitForSecondsRealtime(0.7f);
            TestShots.Capture(Path.Combine(dir, "menu_mystery.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            // Turned over with a different deck chosen: the card must look like that deck.
            var chosenDeck = cardTheme.deckSkin;
            cardTheme.deckSkin = CosmeticLibrary.Instance.Items(CosmeticCategory.Deck).OfType<DeckSkin>().LastOrDefault();
            mystery.TestShowFace(new Card(-1, Rank.King, Suit.Clubs));
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_mystery_face.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            cardTheme.deckSkin = chosenDeck;
            MysteryCards.FreeSlotForTesting(1);
            yield return new WaitForSecondsRealtime(0.3f);
            mystery.TestOpenChooser();
            yield return new WaitForSecondsRealtime(0.5f);
            TestShots.Capture(Path.Combine(dir, "menu_mystery_choose.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Destroy(mystery.gameObject);
            MysteryCards.ClearForTesting();
            yield return new WaitForSecondsRealtime(0.3f);

            // The seasonal event screen (with -palace-event ID, or whatever event is really on): part way along the track.
            if (SeasonalEvents.Active != null)
            {
                SeasonalEvents.SetGamesForTesting(9);
                var ev = SeasonalEventPanel.Open(root);
                yield return new WaitForSecondsRealtime(0.8f);
                TestShots.Capture(Path.Combine(dir, "menu_event.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                Destroy(ev.gameObject);
                SeasonalEvents.SetGamesForTesting(0);
            }
            {
                ShowSignInSuggestion("Google Play Games"); // the one-time "Keep your progress safe?" (not counted as asked)
                yield return new WaitForSecondsRealtime(0.6f);
                TestShots.Capture(Path.Combine(dir, "menu_signin.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                ClosePopup();
            }
            {
                ShowQuickGuide(() => { }); // what you see after "Just play"
                yield return new WaitForSecondsRealtime(0.6f);
                TestShots.Capture(Path.Combine(dir, "menu_quick_guide.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                ClosePopup();
            }
            {
                ShowRatingQuestion(); // the "Enjoying Shedhead?" question (not counted as asked)
                yield return new WaitForSecondsRealtime(0.6f);
                TestShots.Capture(Path.Combine(dir, "menu_rate.png"));
                yield return new WaitForSecondsRealtime(0.3f);
                ClosePopup();
            }
            yield return new WaitForSecondsRealtime(0.3f);

            // The new screens: the other Settings tabs, and the scrolling flag items.
            Show(settingsPanel);
            for (int tab = 1; tab < 4; tab++)
            {
                ShowSettingsTab(tab);
                yield return new WaitForSecondsRealtime(0.4f);
                TestShots.Capture(Path.Combine(dir, "menu_settings_" + tab + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            Show(customisePanel);
            foreach (var (cat, scrollTo, name) in new[] { (CosmeticCategory.Table, 0.5f, "tables"), (CosmeticCategory.Table, 0f, "tables_end"),
                         (CosmeticCategory.CardBack, 0f, "backs"), (CosmeticCategory.Banner, 0f, "banners"),
                         (CosmeticCategory.Deck, 1f, "decks"), (CosmeticCategory.Deck, 0.5f, "decks_mid"), (CosmeticCategory.Deck, 0f, "decks_end") })
            {
                customise.TestShow(cat, scrollTo);
                yield return new WaitForSecondsRealtime(0.5f);
                TestShots.Capture(Path.Combine(dir, "menu_customise_" + name + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            // The search box: a few matches, then none.
            foreach (var (cat, text, name) in new[] { (CosmeticCategory.CardBack, "royal", "search_royal"), (CosmeticCategory.Table, "pol", "search_pol"),
                         (CosmeticCategory.Deck, "zzz", "search_none") })
            {
                customise.TestSearch(cat, text);
                yield return new WaitForSecondsRealtime(0.6f);
                TestShots.Capture(Path.Combine(dir, "menu_customise_" + name + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            customise.TestSearch(CosmeticCategory.Table, "");

            // The big previews: a table, then a burn effect and a win celebration caught mid-play.
            foreach (var (cat, n, wait, name) in new[] { (CosmeticCategory.Table, 3, 0.5f, "table"), (CosmeticCategory.Effects, 1, 0.9f, "burn"),
                         (CosmeticCategory.Celebration, 1, 0.7f, "win") })
            {
                customise.TestShow(cat, 1f);
                customise.TestPreview(cat, n);
                yield return new WaitForSecondsRealtime(wait);
                TestShots.Capture(Path.Combine(dir, "menu_preview_" + name + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            customise.TestPreview(CosmeticCategory.Table, -1);

            // Progress: daily challenges, achievements, stats; and the first-time guided game offer.
            Show(progressPanel);
            for (int tab = 0; tab < 3; tab++)
            {
                progressMenu.TestShow(tab);
                yield return new WaitForSecondsRealtime(0.4f);
                TestShots.Capture(Path.Combine(dir, "menu_progress_" + tab + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            // The daily tab with two challenges ticked, then all three (put back afterwards).
            var dailyKeys = new[] { "palace.daily.p0", "palace.daily.done0", "palace.daily.p1", "palace.daily.done1", "palace.daily.p2", "palace.daily.done2" };
            var savedDaily = Array.ConvertAll(dailyKeys, k => PlayerPrefs.GetInt(k, 0));
            for (int pass = 0; pass < 2; pass++)
            {
                for (int slot = 0; slot < 3; slot++)
                    if (slot != 1 || pass == 1)
                    {
                        PlayerPrefs.SetInt("palace.daily.p" + slot, Progress.Dailies[slot].Target);
                        PlayerPrefs.SetInt("palace.daily.done" + slot, 1);
                    }
                progressMenu.TestShow(0);
                yield return new WaitForSecondsRealtime(0.4f);
                TestShots.Capture(Path.Combine(dir, pass == 0 ? "menu_progress_ticks.png" : "menu_progress_ticks_all.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
            for (int k = 0; k < dailyKeys.Length; k++) PlayerPrefs.SetInt(dailyKeys[k], savedDaily[k]);

            // Every deck: Ace to King in hearts and spades, so each number, suit and picture can be checked for contrast.
            if (CosmeticLibrary.Instance != null)
            {
                DeckSkin wornDeck = cardTheme.deckSkin;
                foreach (var deck in CosmeticLibrary.Instance.decks)
                {
                    cardTheme.deckSkin = deck;
                    var sheet = UIKit.Layer(root.parent, "DeckSheet", new Color(0.16f, 0.2f, 0.18f, 1f));
                    UIKit.Label(sheet, deck.displayName, 40f, new Vector2(1200f, 60f), new Vector2(0f, 300f), TextAlignmentOptions.Center, UIKit.Gold, true);
                    var suits = new[] { Suit.Hearts, Suit.Spades };
                    for (int row = 0; row < suits.Length; row++)
                        for (int r = 0; r < 13; r++)
                        {
                            Rank rank = r == 0 ? Rank.Ace : (Rank)(r + 1);
                            CardView v = CardFactory.Spawn(cardPrefab, cardTheme, sheet);
                            v.SetInteractable(false);
                            v.ShowCard(new Card(100 + row * 13 + r, rank, suits[row]), true);
                            var vrt = (RectTransform)v.transform;
                            vrt.anchoredPosition = new Vector2(-816f + r * 136f, 120f - row * 230f);
                            vrt.localScale = Vector3.one * 0.92f;
                        }
                    yield return new WaitForSecondsRealtime(0.4f);
                    TestShots.Capture(Path.Combine(dir, "deck_" + deck.id + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                    Destroy(sheet.gameObject);
                }
                cardTheme.deckSkin = wornDeck;
            }
            // The Friends tab, empty and then with a few sample friends (removed again afterwards).
            progressMenu.TestShow(3);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_3_empty.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Friends.AddSampleFriendsForTesting();
            progressMenu.TestShow(3);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_3.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            progressMenu.TestScroll(0f);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_3_recent.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Friends.Add("recent0");
            yield return new WaitForSecondsRealtime(0.2f);
            progressMenu.TestScroll(0f);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_3_added.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            progressMenu.TestShow(3, true);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_3_favourites.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            // The Crew tab: no Crew, in a Crew (with sample Crewmates and another Crew), then the friends' Crews to join.
            progressMenu.TestShow(4);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_4_none.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Crew.AddSampleCrewForTesting();
            progressMenu.TestShow(4);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_4.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            progressMenu.TestScroll(0f);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_4_end.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            Crew.Leave();
            progressMenu.TestShow(4);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_progress_4_join.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            progressMenu.TestShow(3, false);
            for (int f = 0; f < 5; f++) Friends.Forget("sample" + f);
            for (int f = 0; f < 2; f++) Friends.Forget("recent" + f);
            Show(mainPanel);
            Popup(Loc.T("New to Shedhead?"), Loc.T("Play a short guided game first. It explains every special card the moment it comes up."),
                "Teach me", null, "I know how to play", null);
            yield return new WaitForSecondsRealtime(0.4f);
            TestShots.Capture(Path.Combine(dir, "menu_tutorial_offer.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            ClosePopup();

            if (Array.IndexOf(args, "-palace-autoplay") >= 0) GameLaunch.LoadGame();
            else Application.Quit();
        }

        // Every rule and its value, to compare two sets.
        private static string EveryRule(HouseRules r) =>
            string.Join(" ", typeof(HouseRules).GetFields().Where(f => !f.IsLiteral).Select(f => f.Name + "=" + f.GetValue(r)));
    }
}
#endif
