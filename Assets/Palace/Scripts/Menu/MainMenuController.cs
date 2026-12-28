using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Palace
{
    // Splash screen and every menu screen: Main menu, Single Player, Multiplayer, How to Play, Settings and Credits.
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private TableTheme tableTheme;
        [SerializeField] private CardTheme cardTheme;
        [SerializeField] private CardView cardPrefab;
        [SerializeField] private RectTransform root;   // 1920x1080 reference area, centred on the canvas

        private Image felt;
        private WorldView menuWorld;
        private readonly List<CardView> decorBacks = new List<CardView>();
        private GameObject mainPanel, singlePanel, multiPanel, howPanel, settingsPanel, creditsPanel, customisePanel, progressPanel;
        private ProgressMenu progressMenu;
        private TextMeshProUGUI badgeLevel, badgeStreak, dailiesBadgeText;
        private Image badgeFill;
        private GameObject dailiesBadge, popup;
        private readonly List<Transform> mainButtons = new List<Transform>();

        private void OpenProgress()
        {
            Show(progressPanel);
            progressMenu.Open();
        }

        // Top-left badge (level, XP bar, day streak) and the "challenges left" dot on the Progress button.
        private Button wheelButton;
        private GameObject wheelBadge;
        private SpinAround wheelSpin;
        private GameObject dailyRewardsDot, dailyGamesDot;
        private RawImage wheelFace;
        private TextMeshProUGUI wheelBadgeText, wheelWait;
        private GameObject wheelGlow;   // a pulsing gold glow behind the wheel while spins are waiting
        private GameObject mysteryBadge;
        private TextMeshProUGUI mysteryBadgeText;

        // The Mystery cards badge: cards ready to turn over plus picks waiting to be placed.
        private void RefreshMystery()
        {
            if (this == null || mysteryBadge == null) return;
            int waiting = MysteryCards.ReadyCount + MysteryCards.Picks;
            mysteryBadge.SetActive(waiting > 0);
            mysteryBadgeText.text = waiting.ToString();
        }

        private void RefreshWheel()
        {
            if (this == null || wheelBadge == null) return;
            int spins = PrizeWheel.SpinsAvailable;
            wheelBadge.SetActive(spins > 0);
            if (wheelGlow != null) wheelGlow.SetActive(spins > 0);
            if (wheelSpin != null) wheelSpin.Speed = spins > 0 ? 90f : 14f;
            if (wheelFace != null) wheelFace.texture = PrizeWheelPanel.IconTexture(); // a new wheel after every spin
            // A big gold pill: how many spins are stored, so it's obvious there's something to use.
            wheelBadgeText.text = spins == 1 ? Loc.T("1 SPIN") : Loc.F("{0} SPINS", spins);
            wheelWait.gameObject.SetActive(spins == 0);
            wheelWait.text = Loc.F("Free spin in {0}", PrizeWheel.Describe(PrizeWheel.UntilFreeSpin));
        }

        private IEnumerator WheelClock()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(20f);
                RefreshWheel();
                RefreshMystery(); // a card may have finished its 8 hours
            }
        }

        private void RefreshBadges()
        {
            if (this == null || badgeLevel == null) return;
            int level = Progress.LevelFor(Progress.TotalXp, out int into, out int needed);
            badgeLevel.text = Loc.F("Level {0}", level);
            badgeStreak.text = Loc.F("Day streak: {0}", Progress.DayStreak) + (Progress.StreakPercent > 0 ? "  " + Loc.F("(+{0}% coins)", Progress.StreakPercent) : "");
            if (dealsDot != null) dealsDot.SetActive(DailyShop.IsNew);
            var rt = badgeFill.rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Max(12f, 254f * into / needed), rt.sizeDelta.y); // (12 = the smallest the rounded bar can draw)
            badgeFill.enabled = into > 0; // 0 XP into a level shows an empty bar, not a stub
            int left = Progress.NewToSee; // new since Progress was last opened (fresh challenges, new achievements)
            dailiesBadge.SetActive(left > 0);
            dailiesBadgeText.text = left.ToString();
            RefreshCorners();
            if (tipText != null) tipText.text = DailyTip.Text;
        }
        // main menu corners and picture

        private GameObject dealsDot;   // on the Shop button until today's deals have been seen
        private TextMeshProUGUI shopInfo, friendsInfo, menuAvatarInitial;
        private Image menuAvatarPic, menuAvatarFrame;

        // A wooden button pinned to a screen corner, its label nudged right to leave room for an icon.
        private static Button CornerButton(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            var b = UIKit.Button(parent, text, size, Vector2.zero, onClick, false, 26f);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.rectTransform.anchoredPosition = new Vector2(30f, 0f);
            return b;
        }

        private static void CornerIcon(Transform button, Sprite sprite, Color colour, Vector2 pos, float size, float squash = 1f)
        {
            var img = UIBuild.Image("Icon", button, sprite, colour, new Vector2(size, size * squash), pos);
            img.raycastTarget = false;
        }

        // A small second line under a corner button's label (the label moves up to make room).
        private static TextMeshProUGUI CornerSubtitle(Transform button)
        {
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.rectTransform.anchoredPosition = new Vector2(30f, 13f);
            var sub = UIKit.Label(button, "", 21f, new Vector2(button is RectTransform brt ? brt.sizeDelta.x - 104f : 220f, 28f), new Vector2(30f, -21f),
                TextAlignmentOptions.Center, UIKit.Text, false);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            return sub;
        }

        private void RefreshCorners()
        {
            if (this == null || friendsInfo == null) return;
            // Shop: today's deals while there are any, otherwise the free bonus coins still waiting today.
            bool adsOn = RewardedAds.Available || Shop.HasAdFree;
            int left = RewardedAds.RemainingToday;
            shopInfo.text = DailyShop.Today().Count > 0 ? Loc.F("Up to {0}% off today", DailyShop.DealOfTheDayOff)
                : adsOn && left > 0 ? Loc.F("+{0} coins", RewardedAds.Reward) + "  ·  " + Loc.F("{0} left today", left)
                : "";

            // Friends: who's top of this week's leaderboard (you included).
            string leader = null;
            int best = Friends.MyWeekPoints;
            foreach (var f in Friends.All)
            {
                int pts = Friends.PointsThisWeek(f);
                if (pts > best) { best = pts; leader = f.name; }
            }
            var open = FriendWatch.Rooms.Find(r => r.CanJoin);
            int asks = Friends.Asked.Count;
            friendsInfo.color = open != null || asks > 0 ? FriendsUI.Online : UIKit.Muted;
            friendsInfo.text = open != null ? Loc.F("{0} is waiting. Join!", open.Name) : asks > 0 ? Loc.F(asks == 1 ? "{0} friend request" : "{0} friend requests", asks) : Friends.All.Count == 0 ? Loc.T("Play online to add friends")
                : leader == null ? (best > 0 ? Loc.T("You're top this week!") : Loc.T("This week's leaderboard"))
                : Loc.F("Top: {0} ({1} pts)", leader, best.ToString("N0"));
            RefreshPicture();
        }

        // Your picture and frame in the corner.
        private void RefreshPicture()
        {
            if (menuAvatarPic == null) return;
            Sprite pic = GameSettings.AvatarIfUnlocked >= 0 ? AvatarArt.Get(GameSettings.AvatarIfUnlocked) : null;
            menuAvatarPic.sprite = pic;
            menuAvatarPic.enabled = pic != null;
            string name = GameSettings.PlayerName;
            menuAvatarInitial.text = pic != null || string.IsNullOrEmpty(name) ? "" : name.Substring(0, 1).ToUpperInvariant();
            FrameSkin frame = null;
            string frameId = Cosmetics.WornId(CosmeticCategory.Frame);
            foreach (var item in AvatarFrames.Items) if (item.id == frameId) frame = item as FrameSkin;
            menuAvatarFrame.sprite = frame != null ? frame.Sprite : null;
            menuAvatarFrame.enabled = menuAvatarFrame.sprite != null;
            if (frame != null) FrameAnimator.Apply(menuAvatarFrame, frame);
        }

        private void OpenShopFromMenu()
        {
            Show(customisePanel);
            customise.OpenShop();
        }

        private FriendWatch friendWatch;

        private void JoinFriend(Net.FriendRoom r)
        {
            OpenMultiplayer();
            multi.JoinFriend(r);
        }

        private void InviteFriend(string id)
        {
            OpenMultiplayer();
            multi.InviteFriend(id);
        }

        // A link opened the game: into the room, or the friend's code ready to add.
        private void Update()
        {
            if (KeyInput.Escape()) GoBack();
            if (FriendWatch.JoinNext != null && menuReady && popup == null && !Net.NetSession.Active)
            {
                var invite = FriendWatch.JoinNext;
                FriendWatch.JoinNext = null;
                Debug.Log("[Friends] joining " + invite.Name + " from a game");
                JoinFriend(invite);
                return;
            }
            if (UpdateCheck.ShouldTell && !InviteLinks.Waiting && MenuIsClear)
            {
                TellAboutUpdate();
                return;
            }
            if (askContinue && !InviteLinks.Waiting && MenuIsClear)
            {
                AskContinue();
                return;
            }
            if (PushNotes.ShouldAsk && !InviteLinks.Waiting && MenuIsClear)
            {
                OfferFriendAlerts();
                return;
            }
            if (!InviteLinks.Waiting || !menuReady || popup != null || Net.NetSession.Active) return;
            string code = InviteLinks.TakeJoin();
            if (code != null) { OpenMultiplayer(); multi.JoinCode(code); return; }
            if (InviteLinks.TakeFriendsPage()) { OpenFriendsFromMenu(); return; }
            code = InviteLinks.TakeFriend();
            if (code == null) return;
            OpenFriendsFromMenu();
            FriendsUI.AddFriend(progressPanel.transform, code);
        }

        // Android's back button, or Esc: closes what's open, one screen at a time. On the main menu it asks before leaving.
        private void GoBack()
        {
            if (BackKey.Typing) return;
            if (popup != null)
            {
                if (popupCanClose) ClosePopup(); // a question that needs an answer stays
                return;
            }
            var button = BackKey.InFront(root.parent);
            if (button == null) return;
            if (button.name == "Button Exit") Popup(Loc.T("Leave Shedhead?"), Loc.T("Your coins and progress are saved."), "Exit", Quit, "Stay", null);
            else button.onClick.Invoke();
        }

        private void OpenFriendsFromMenu()
        {
            Show(progressPanel);
            progressMenu.OpenTab(3); // the Friends tab
        }

        private CustomiseMenu customise;
        private TextMeshProUGUI coinsLabel;

        private void OpenCustomise()
        {
            Show(customisePanel);
            customise.Open();
        }

        // The equipped table behind the menu, or the world you've chosen instead of one.
        private void ShowTable()
        {
            if (felt == null) return;
            TableWorld want = tableTheme.tableSkin != null ? tableTheme.tableSkin.world : TableWorld.None;
            if (menuWorld != null && menuWorld.World != want) { Destroy(menuWorld.gameObject); menuWorld = null; }
            if (menuWorld == null && want != TableWorld.None) menuWorld = WorldView.Create(felt.transform.parent, felt.transform.GetSiblingIndex() + 1, want);
            felt.sprite = tableTheme.CurrentTable;
            felt.enabled = menuWorld == null;
            WorldView.Tidy();
        }

        // Something was bought or equipped: update the menu's felt, card backs and coins.
        private void OnCosmeticsChanged()
        {
            if (this == null) return;
            Cosmetics.ApplyThemes(tableTheme, cardTheme);
            ShowTable();
            RefreshPicture(); // a new picture or frame shows straight away
            foreach (var b in decorBacks) if (b != null) b.Theme = cardTheme;
            if (coinsLabel != null) coinsLabel.text = Loc.F("{0} coins", Cosmetics.Coins);
        }

        private void OnDestroy()
        {
            Cosmetics.Changed -= OnCosmeticsChanged;
            PrizeWheel.Changed -= RefreshWheel;
            DailyRewards.Changed -= RefreshDaily;
            DailyGames.Changed -= RefreshDaily;
            WaveRun.Changed -= RefreshDaily;
            MonthlyRewards.Changed -= RefreshDaily;
            MysteryCards.Changed -= RefreshMystery;
            CloudProgress.Changed -= RefreshCloud;
            Progress.Changed -= RefreshBadges;
            FriendWatch.RoomsChanged -= RefreshCorners;
            Friends.Changed -= RefreshCorners;
        }
        private TextMeshProUGUI opponentsLabel, tableSizeLabel;

        public void Configure(TableTheme tTheme, CardTheme cTheme, CardView card, RectTransform menuRoot)
        {
            tableTheme = tTheme;
            cardTheme = cTheme;
            cardPrefab = card;
            root = menuRoot;
        }

        private void Start()
        {
            GameLaunch.Duel = false;
            GameLaunch.Wave = false;
            Cosmetics.BossTable = null;
            int menuColourArg = Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-menucolour"); // testing only
            if (menuColourArg >= 0 && menuColourArg + 1 < Environment.GetCommandLineArgs().Length
                && int.TryParse(Environment.GetCommandLineArgs()[menuColourArg + 1], out int mc)) MenuColours.TestIndex = mc;
            UIKit.Init(tableTheme);
            FitScreen.SuitSprites = new[] { cardTheme.spades, cardTheme.hearts, cardTheme.diamonds, cardTheme.clubs };
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-showcase") >= 0) Cosmetics.ShowcaseForTesting();
            int eventArg = Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-event"); // testing only: pretend an event is on
            if (eventArg >= 0 && eventArg + 1 < Environment.GetCommandLineArgs().Length) SeasonalEvents.TestEventId = Environment.GetCommandLineArgs()[eventArg + 1];
            int colourArg = Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-colour"); // testing only: a colour-blind mode
            if (colourArg >= 0 && colourArg + 1 < Environment.GetCommandLineArgs().Length && int.TryParse(Environment.GetCommandLineArgs()[colourArg + 1], out int cm)) ColourModes.TestMode = cm;
            Cosmetics.ApplyThemes(tableTheme, cardTheme); // equipped table / deck / card back
            Cosmetics.Changed += OnCosmeticsChanged;
            GameSettings.ApplyFrameRate();

            felt = UIBuild.Image("Felt", root, tableTheme.CurrentTable, new Color(1f, 1f, 1f, 0.55f), new Vector2(1800f, 900f), new Vector2(0f, 20f));
            ShowTable();
            UIKit.Bleed(UIBuild.StretchImage("Shade", root, null, new Color(0f, 0f, 0f, 0.35f)).rectTransform); // right to the edges of a wide phone

            BuildMain();
            BuildSinglePlayer();
            BuildMultiplayer();
            BuildHowToPlay();
            BuildSettings();
            BuildCredits();
            customisePanel = UIBuild.Stretch("CustomiseRoot", root).gameObject;
            customise = gameObject.AddComponent<CustomiseMenu>();
            customise.Build((RectTransform)customisePanel.transform, cardTheme, () => Show(mainPanel));
            customise.RevealParent = root;
            customise.RevealBlocked = () => popup != null;
            customisePanel.SetActive(false);
            progressPanel = UIBuild.Stretch("ProgressRoot", root).gameObject;
            progressMenu = gameObject.AddComponent<ProgressMenu>();
            progressMenu.Build((RectTransform)progressPanel.transform, () => Show(mainPanel));
            progressMenu.DrawItem = customise.DrawFor;
            progressMenu.OnJoinFriend = JoinFriend;
            progressMenu.OnInviteFriend = InviteFriend;
            PushNotes.Start();
            friendWatch = gameObject.AddComponent<FriendWatch>();
            friendWatch.OnJoin = JoinFriend;
            friendWatch.OnInvite = InviteFriend;
            friendWatch.CanShow = () => menuReady && popup == null && !ItemReveal.HasPending;
            friendWatch.Begin(root);
            FriendWatch.RoomsChanged += RefreshCorners;
            Friends.Changed += RefreshCorners;
            progressMenu.OnChooseItems = () => { Show(customisePanel); customise.OpenOwned(); };
            progressPanel.SetActive(false);
            Progress.Changed += RefreshBadges;
            RefreshBadges();

            // The first visit each day moves the day streak on; the daily rewards calendar then opens with today's reward to claim.
            string[] runArgs = Environment.GetCommandLineArgs();
            bool automated = Array.IndexOf(runArgs, "-palace-autoplay") >= 0 || Array.IndexOf(runArgs, "-palace-net") >= 0 || Array.IndexOf(runArgs, "-palace-nametest") >= 0
                             || Array.IndexOf(runArgs, "-palace-wallettest") >= 0 || Array.IndexOf(runArgs, "-palace-menushots") >= 0 || Array.IndexOf(runArgs, "-palace-shoptest") >= 0
                             || Array.IndexOf(runArgs, "-palace-strikeshots") >= 0 || Array.IndexOf(runArgs, "-palace-friendshots") >= 0 || Array.IndexOf(runArgs, "-palace-liveshots") >= 0
                             || Array.IndexOf(runArgs, "-palace-burnshots") >= 0 || Array.IndexOf(runArgs, "-palace-wintiles") >= 0 || Array.IndexOf(runArgs, "-palace-worlds") >= 0 || Array.IndexOf(runArgs, "-palace-wheeltest") >= 0 || Array.IndexOf(runArgs, "-palace-tipstest") >= 0 || Array.IndexOf(runArgs, "-palace-custperf") >= 0 || Array.IndexOf(runArgs, "-palace-field") >= 0 || Array.IndexOf(runArgs, "-palace-equip") >= 0 || Array.IndexOf(runArgs, "-palace-spinall") >= 0 || Array.IndexOf(runArgs, "-palace-buytest") >= 0 || Array.IndexOf(runArgs, "-palace-fixes") >= 0 || Array.IndexOf(runArgs, "-palace-leavetest") >= 0 || Array.IndexOf(runArgs, "-palace-levels") >= 0;
            firstRunTest = Array.IndexOf(runArgs, "-palace-firstrun") >= 0; // testing only: the first-launch order
            if (firstRunTest) AdConsent.TestAsk = true;
            bool backFromGame = GameLaunch.SplashShown;
            if (!automated)
            {
                // One at a time, in this order: (splash) ads question, then the story (first launch), then the menu with sign-in.
                Progress.CheckIn();
                if (SeasonalEvents.Active != null) StartCoroutine(AnnounceEventWhenReady());
                askContinue = !backFromGame && SavedMatch.Exists;
                StartCoroutine(StartupPopups(backFromGame));
                StartCoroutine(UpdateCheck.Look());
            }
            DailyRewards.Changed += RefreshDaily;
            MonthlyRewards.Changed += RefreshDaily;
            StreakReminder.Refresh(GameSettings.StreakReminders); // moves tomorrow's reminder along, so it never nags after you've played

            if (!GameLaunch.SplashShown && Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-net") < 0) StartCoroutine(Splash()); // network tests go straight to the room
            else
            {
                menuReady = true;
                if (!string.IsNullOrEmpty(GameLaunch.MenuMessage)) OpenMultiplayer(GameLaunch.MenuMessage); // e.g. "The host left"
                else if (GameLaunch.ReopenSettingsTab >= 0) Show(settingsPanel); // back after a language / text size change
                else Show(mainPanel);
            }
            GameLaunch.ReopenSettingsTab = -1;
            GameLaunch.MenuMessage = null;

            // Testing only: automated runs skip straight past the menu.
            string[] args = Environment.GetCommandLineArgs();
            int netArg = Array.IndexOf(args, "-palace-net");
            if (netArg >= 0 && netArg + 1 < args.Length && !Net.NetSession.Active)
            {
                int players = Array.IndexOf(args, "-palace-players") is int pi && pi >= 0 && pi + 1 < args.Length && int.TryParse(args[pi + 1], out int pc) ? pc : 4;
                OpenMultiplayer();
                StartCoroutine(multi.RunNetTest(args[netArg + 1], players));
            }
            else if (TestShots.ArtSheet() || TestShots.PriceList()) { }
            else if (Array.IndexOf(args, "-palace-menushots") >= 0) StartCoroutine(MenuShots());
            else if (Array.IndexOf(args, "-palace-strikeshots") >= 0) StartCoroutine(StrikeShots());
            else if (Array.IndexOf(args, "-palace-friendshots") >= 0) StartCoroutine(FriendShots());
            else if (Array.IndexOf(args, "-palace-burnshots") >= 0) StartCoroutine(BurnShots());
            else if (Array.IndexOf(args, "-palace-wintiles") >= 0) StartCoroutine(WinTileShots());
            else if (Array.IndexOf(args, "-palace-previewtimes") >= 0) StartCoroutine(PreviewTimes());
            else if (Array.IndexOf(args, "-palace-field") >= 0) StartCoroutine(FieldShots());
            else if (Array.IndexOf(args, "-palace-worlds") >= 0) StartCoroutine(WorldShots());
            else if (Array.IndexOf(args, "-palace-equip") >= 0) StartCoroutine(EquipCheck());
            else if (Array.IndexOf(args, "-palace-spinall") >= 0) StartCoroutine(SpinAllShots());
            else if (Array.IndexOf(args, "-palace-buytest") >= 0) StartCoroutine(BuyTest());
            else if (Array.IndexOf(args, "-palace-fixes") >= 0) StartCoroutine(FixesCheck());
            else if (Array.IndexOf(args, "-palace-levels") >= 0) StartCoroutine(LevelCheck());
            else if (Array.IndexOf(args, "-palace-custperf") >= 0) StartCoroutine(CustomisePerf());
            else if (Array.IndexOf(args, "-palace-leavetest") >= 0) StartCoroutine(LeaveTest());
            else if (Array.IndexOf(args, "-palace-liveshots") >= 0) StartCoroutine(LiveShots());
            else if (Array.IndexOf(args, "-palace-tipstest") >= 0)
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
            else if (Array.IndexOf(args, "-palace-wheeltest") >= 0)
            {
                // Testing: once everything is collected the wheel shows only coins, XP and spins.
                int full = PrizeWheel.TestCosmeticSlots(true, 200), fresh = PrizeWheel.TestCosmeticSlots(false, 200);
                Debug.Log("[WheelTest] cosmetic slots in 200 wheels: owning everything " + full + ", owning nothing " + fresh + (full == 0 && fresh > 0 ? "  OK" : "  FAILED"));
                Application.Quit();
            }
            else if (firstRunTest) StartCoroutine(FirstRunShots());
            else if (Array.IndexOf(args, "-palace-nametest") >= 0) StartCoroutine(NameTest());
            else if (Array.IndexOf(args, "-palace-wallettest") >= 0) StartCoroutine(WalletTest());
            else if (Array.IndexOf(args, "-palace-shoptest") >= 0) StartCoroutine(ShopTest());
            else if (Array.IndexOf(args, "-palace-autoplay") >= 0 && netArg < 0) GameLaunch.LoadGame();
        }

        private void Show(GameObject panel)
        {
            foreach (var p in new[] { mainPanel, singlePanel, multiPanel, howPanel, settingsPanel, creditsPanel, customisePanel, progressPanel })
                p.SetActive(p == panel);
            if (panel == singlePanel) RefreshContinue();
            if (panel == progressPanel) Progress.MarkSeen(); // clears the red dot on the Progress button
            if (panel == mainPanel)
            {
                MenuFx.Target(null);
                RefreshBadges();
                StartCoroutine(ShowWinnings());
            }
            if (panel != null)
            {
                StartCoroutine(UIMotion.Appear(panel.transform));
                if (panel == mainPanel) StartCoroutine(UIMotion.PopIn(mainButtons));
            }
        }

        // pop-ups

        // A small dialog over the menu with one or two buttons. Each button closes it first.
        private void Popup(string title, string body, string a, Action onA, string b = null, Action onB = null)
        {
            ClosePopup();
            var layer = UIKit.Layer(root.parent, "Popup", UIKit.Scrim);
            popup = layer.gameObject;
            popupCanClose = b == null ? onA == null : onB == null;
            Transform panel = UIKit.PopupPanel(layer, new Vector2(900f, 420f), 1.5f);
            StartCoroutine(UIMotion.Appear(panel));
            UIKit.Label(panel, title, 48f, new Vector2(820f, 70f), new Vector2(0f, 140f), TextAlignmentOptions.Center, UIKit.Gold, true);
            var text = UIKit.Label(panel, body, 30f, new Vector2(820f, 160f), new Vector2(0f, 20f), TextAlignmentOptions.Center, UIKit.Text);
            text.textWrappingMode = TextWrappingModes.Normal;
            if (b == null)
                UIKit.Button(panel, a, new Vector2(320f, 80f), new Vector2(0f, -140f), () => { ClosePopup(); onA?.Invoke(); }, true);
            else
            {
                UIKit.Button(panel, a, new Vector2(360f, 80f), new Vector2(-195f, -140f), () => { ClosePopup(); onA?.Invoke(); }, true);
                UIKit.Button(panel, b, new Vector2(360f, 80f), new Vector2(195f, -140f), () => { ClosePopup(); onB?.Invoke(); });
            }
        }

        private void ClosePopup()
        {
            if (popup != null) Destroy(popup);
            popup = null;
        }

        private bool popupCanClose; // back can close the pop-up: its last button does nothing else

        private bool menuReady, firstRunTest;

        // The start-up pop-ups, one after another once the splash (and, on the first launch, the ads question and the story) has finished: sign-in.
        private IEnumerator StartupPopups(bool backFromGame)
        {
            while (!menuReady) yield return null;
            if (AdConsent.NeedsAsking) // the splash asks first; this only covers starts without the splash
            {
                yield return new WaitForSecondsRealtime(0.3f);
                AskAdConsent();
                while (popup != null) yield return null;
            }

            // Sign in (once): only for players the quiet sign-in didn't sign in. Give the quiet sign-in a moment to finish.
            if (CloudProgress.PlatformName != null && !CloudProgress.AccountSignedIn)
            {
                for (float t = 0f; t < 6f && !CloudProgress.QuietSignInTried; t += Time.unscaledDeltaTime) yield return null;
                while (CloudProgress.Busy && !CloudProgress.QuietSignInTried) yield return null;
                if (CloudProgress.ShouldSuggestSignIn && mainPanel.activeSelf && popup == null)
                {
                    yield return new WaitForSecondsRealtime(0.4f);
                    CloudProgress.SignInSuggested();
                    ShowSignInSuggestion(CloudProgress.PlatformName);
                    while (popup != null) yield return null;
                    for (float t = 0f; t < 60f && CloudProgress.Busy; t += Time.unscaledDeltaTime) yield return null; // the account picker
                }
            }

            if (WelcomeBack.Pending > 0 || Progress.FreezeNoticePending || DailyRewards.CanClaim || MonthlyRewards.CanClaim)
                yield return DailyRewardWhenReady();
            else if (backFromGame && RatePrompt.ShouldAsk) yield return AskRatingWhenReady();
            startupDone = true;
        }

        private bool startupDone;

        // On the main menu with nothing open over it, and the start-up pop-ups finished.
        private bool MenuIsClear => startupDone && menuReady && popup == null && mainPanel.activeSelf && !ItemReveal.HasPending && !Net.NetSession.Active
                                    && BackKey.InFront(root.parent) is Button b && b.name == "Button Exit";

        // A newer version is in the store. "Later" asks again tomorrow; a version too old to carry on with has no Later.
        private void TellAboutUpdate()
        {
            if (UpdateCheck.Must)
                Popup(Loc.T("New version!"), Loc.T("There's a new version of Shedhead.\nPlease update the game to keep playing."), "Update now", UpdateCheck.OpenStore);
            else
                Popup(Loc.T("New version!"), Loc.T("There's a new version of Shedhead.\nPlease update the game."),
                    "Update now", () => { UpdateCheck.Later(); UpdateCheck.OpenStore(); }, "Later", UpdateCheck.Later);
        }

        private bool askContinue; // the app has just been opened with a game part way through

        private void AskContinue()
        {
            askContinue = false;
            Popup(Loc.T("Continue your game?"), Loc.T("You were part way through a game against the computers. It's just as you left it."), "Continue", ContinueGame, "Not now", () => { });
        }

        private void ContinueGame()
        {
            GameLaunch.Resume = true;
            GameLaunch.LoadGame();
        }

        // Single Player: Continue sits beside Start Game while there's a game to go back to.
        private void RefreshContinue()
        {
            bool any = SavedMatch.Exists;
            continueButton.gameObject.SetActive(any);
            ((RectTransform)startButton.transform).anchoredPosition = new Vector2(any ? 205f : 0f, -228f);
            UIKit.SetButtonLabel(startButton, any ? "New game" : "Start Game");
            UIKit.SetButtonStyle(startButton, !any);
        }

        private Button startButton, continueButton;

        private void AskDeleteData()
        {
            Popup(Loc.T("Delete my data?"), Loc.T("This deletes your coins, unlocks, level, friends and online backup, on this phone and on our servers. Remove Ads can be restored, but bought coins can't."),
                "Keep my data", () => { }, "Delete it", () =>
                Popup(Loc.T("Are you sure?"), Loc.T("Everything goes for good, and it can't be undone."), "Keep my data", () => { }, "Delete for good", DeleteData));
        }

        private async void DeleteData()
        {
            friendWatch.enabled = false;
            friendWatch.StopAllCoroutines();
            Popup(Loc.T("Deleting your data"), Loc.T("One moment..."), "OK", () => { });
            foreach (var b in popup.GetComponentsInChildren<Button>()) b.gameObject.SetActive(false);
            bool done = await DeleteMyData.Run();
            if (this == null) return;
            if (done) Popup(Loc.T("Your data has been deleted"), Loc.T("Shedhead will now close. Open it again to start fresh."), "Close", Quit);
            else Popup(Loc.T("Couldn't delete it"), Loc.T("Check you're online and try again. Everything on this phone is still here."), "OK", () => { friendWatch.enabled = true; friendWatch.Begin(root); });
        }

        private IEnumerator DailyRewardWhenReady()
        {
            while (!menuReady) yield return null; // after the splash and story
            while (popup != null) yield return null;
            yield return new WaitForSecondsRealtime(0.3f);

            // Back after a few days: a gift first.
            if (WelcomeBack.Pending > 0)
            {
                ShowWelcomeBack();
                while (popup != null) yield return null;
                yield return new WaitForSecondsRealtime(0.25f);
            }
            // A streak freeze kept the streak going: say so (it's the moment the freeze proves its worth).
            int used = Progress.TakeFreezeNotice(out int saved);
            if (used > 0)
            {
                ShowStreakSaved(used, saved);
                while (popup != null) yield return null;
                yield return new WaitForSecondsRealtime(0.25f);
            }
            if (DailyRewards.CanClaim || MonthlyRewards.CanClaim) OpenDailyRewards();
        }

        private void ShowStreakSaved(int used, int saved)
        {
            AudioManager.Play(Sfx.Select, 0.8f);
            Popup(Loc.T("Streak saved!"),
                (used == 1 ? Loc.F("You missed a day, so a streak freeze kept your {0}-day streak going.", saved)
                           : Loc.F("You missed {0} days, so {0} streak freezes kept your {1}-day streak going.", used, saved))
                + "\n" + Loc.F("Streak freezes left: {0} of {1}.", Progress.StreakFreezes, Progress.MaxStreakFreezes),
                "Great!", null);
        }

        // A gold line in the middle of the screen that floats up and fades (e.g. "+300 coins").
        private void ShowToast(string text)
        {
            var label = UIKit.Label(root.parent, text, 46f, new Vector2(1200f, 80f), new Vector2(0f, 40f), TextAlignmentOptions.Center, UIKit.Gold, true);
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color32(30, 18, 8, 255);
            label.raycastTarget = false;
            StartCoroutine(FloatAway(label));
        }

        private static IEnumerator FloatAway(TextMeshProUGUI label)
        {
            var rt = label.rectTransform;
            for (float t = 0f; t < 1.8f && label != null; t += Time.unscaledDeltaTime)
            {
                rt.anchoredPosition = new Vector2(0f, 40f + t * 60f);
                label.alpha = t < 1.1f ? 1f : 1f - (t - 1.1f) / 0.7f;
                yield return null;
            }
            if (label != null) Destroy(label.gameObject);
        }

        // The welcome-back gift: what's in it, and a button to take it.
        private void ShowWelcomeBack()
        {
            int away = WelcomeBack.Pending;
            Popup(Loc.T("Welcome back!"),
                Loc.F("We missed you! You've been away for {0} days, so here's a gift:", away) + "\n<b><color=#F2C24D>" + WelcomeBack.Describe(away) + "</color></b>",
                "Claim", () =>
                {
                    string line = WelcomeBack.Claim();
                    if (line == null) return;
                    AudioManager.Play(Sfx.Win, 0.8f);
                    if (coinsLabel != null) coinsLabel.text = Loc.F("{0} coins", Cosmetics.Coins);
                    RefreshWheel();
                    ShowToast(line);
                    if (coinsLabel != null) StartCoroutine(ShowWinnings());
                });
        }

        // One time only, on the menu after the splash, for players the quiet sign-in didn't sign in (see CloudProgress).
        private void ShowSignInSuggestion(string platform)
        {
            Popup(Loc.T("Keep your progress safe?"),
                Loc.F("Sign in with {0} so your coins, unlocks and progress come with you if you change phones.", platform),
                "Sign in", CloudProgress.SignInWithAccount, "Not now", null);
        }

        private IEnumerator AskRatingWhenReady()
        {
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            if (popup == null && mainPanel.activeSelf) AskRating();
        }

        // "Enjoying Shedhead?": yes leads to a rating, no to sending feedback instead (see RatePrompt).
        private void AskRating()
        {
            RatePrompt.Asked();
            ShowRatingQuestion();
        }

        private void ShowRatingQuestion()
        {
            Popup(Loc.T("Enjoying Shedhead?"), Loc.T("We'd love to know how you're finding it."), "Yes, I love it!", () =>
                Popup(Loc.T("Brilliant!"), Loc.T("Would you give us a quick rating? It really helps a small game get found."),
                    "Rate now", RatePrompt.OpenStore, "Maybe later", null),
                "Not really", () =>
                Popup(Loc.T("Sorry to hear that"), Loc.T("Tell us what to make better and we'll read every message."),
                    "Send feedback", () => { RatePrompt.Done(); RatePrompt.SendFeedback(); }, "No thanks", null));
        }

        // First launch: personalised ads, yes or no (changeable in Settings). Ads show either way.
        private void AskAdConsent()
        {
            Popup(Loc.T("Ads in Shedhead"),
                Loc.T("Shedhead is free and has a few ads. Would you like to see ads that match your interests? You'll see the same number of ads either way. You can change this any time in Settings, under Personalised ads."),
                "Yes please", () => AdConsent.Set(true), "No thanks", () => AdConsent.Set(false));
        }

        private Transform eventButton;

        // The first time the menu opens during a new seasonal event: a chime, a buzz and a bounce of the event button (once per event per year).
        private IEnumerator AnnounceEventWhenReady()
        {
            var ev = SeasonalEvents.Active;
            if (ev == null) yield break;
            string key = "palace.event.announced." + ev.Id + "." + SeasonalEvents.Year;
            if (PlayerPrefs.GetInt(key, 0) == 1 && string.IsNullOrEmpty(SeasonalEvents.TestEventId)) yield break;
            while (this != null && (!menuReady || mainPanel == null || !mainPanel.activeInHierarchy)) yield return null; // after the splash
            yield return new WaitForSecondsRealtime(0.6f);
            if (this == null || eventButton == null || !mainPanel.activeInHierarchy) yield break;
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            AudioManager.Play(Sfx.EventStart, 0.8f);
            Haptics.Buzz();
            for (int bounce = 0; bounce < 2 && eventButton != null; bounce++)
            {
                for (float t = 0f; t < 0.45f && eventButton != null; t += Time.unscaledDeltaTime)
                {
                    float s = 1f + 0.22f * Mathf.Sin(Mathf.PI * t / 0.45f);
                    eventButton.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                if (eventButton != null) eventButton.localScale = Vector3.one;
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }

        // The daily rewards calendar. After it closes, from day 2, offer (once) a reminder so the streak isn't lost.
        private void OpenDailyRewards()
        {
            DailyRewardsPanel.Open(root, () =>
            {
                if (this == null || Progress.DayStreak < 2 || GameSettings.ReminderOffered || GameSettings.StreakReminders) return;
                GameSettings.ReminderOffered = true;
                GameSettings.Save();
                Popup(Loc.T("Daily reward"), Loc.T("Want a reminder tomorrow so you keep your streak?"), "Remind me", TurnOnReminders, "No thanks", null);
            });
        }

        private void RefreshDaily()
        {
            if (this == null || dailyRewardsDot == null) return;
            dailyRewardsDot.SetActive(DailyRewards.CanClaim || MonthlyRewards.CanClaim);
            if (dailyGamesDot != null) dailyGamesDot.SetActive(DailyGames.Waiting > 0);
        }

        // Daily reminder on: ask the phone for permission first (Android 13+ and iOS).
        private void TurnOnReminders()
        {
            GameSettings.StreakReminders = true;
            GameSettings.Save();
            if (!StreakReminder.Supported) return; // PC / editor, or the Mobile Notifications package isn't installed yet
            StreakReminder.RequestPermission(allowed =>
            {
                if (allowed || this == null) return;
                GameSettings.StreakReminders = false;
                GameSettings.Save();
                Popup(Loc.T("Notifications are off"), Loc.T("Shedhead isn't allowed to send notifications. You can allow them in your phone's settings."), "OK", null);
            });
        }

        // Friend alerts on: the phone asks for permission.
        private void TurnOnFriendAlerts()
        {
            PushNotes.TurnOn(ok =>
            {
                if (ok || this == null) return;
                Popup(Loc.T("Friend alerts are off"), Loc.T("They couldn't be turned on. Check that Shedhead is allowed to send notifications in your phone's settings, and that you're online."), "OK", null);
            });
        }

        private const string FriendAlertsQuestion = "Want your phone to tell you when a friend invites you to play or asks to be friends? You can change this in Settings.";

        // Once, when there's a friend who could send one.
        private void OfferFriendAlerts()
        {
            PushNotes.Asked();
            Popup(Loc.T("Friend alerts"), Loc.T(FriendAlertsQuestion),
                "Yes please", TurnOnFriendAlerts, "Not now", null);
        }

        // Single Player: the first time, offer the guided game.
        private void OpenSinglePlayer() => OfferTutorial(() =>
        {
            RefreshTipsSwitch();
            Show(singlePanel);
        });

        // Single Player or Multiplayer, whichever a new player presses first.
        private void OfferTutorial(Action carryOn)
        {
            if (GameSettings.TutorialDone || GameSettings.TutorialOffered)
            {
                carryOn();
                return;
            }
            GameSettings.TutorialOffered = true;
            GameSettings.Save();
            Popup(Loc.T("New to Shedhead?"), Loc.T("The guided game teaches you as you play, and it's the easiest way to start. Or jump straight in: short tips will pop up (you can skip them all), and you can press Help or Hint any time."),
                "Teach me", StartTutorial, "Just play", () => ShowQuickGuide(carryOn));
        }

        private void StartTutorial()
        {
            GameSettings.Save();
            GameLaunch.PlayerName = GameSettings.PlayerName;
            GameLaunch.SpectateOnly = false;
            GameLaunch.Seed = 0;
            GameLaunch.BotCount = GameSettings.BotCount;   // used by "Play Again" afterwards
            GameLaunch.BotLevel = GameSettings.BotLevel;
            GameLaunch.SwapMode = GameSettings.SwapMode;
            GameLaunch.Rules = GameModes.BuildRules();
            GameLaunch.Tutorial = true;
            GameLaunch.LoadGame();
        }

        // splash

        // The Shedhead logo (Resources/Brand/shedhead_logo.png), or null if it's missing.
        private static Sprite logo;
        public static Sprite Logo
        {
            get
            {
                if (logo != null) return logo;
                logo = Resources.Load<Sprite>("Brand/shedhead_logo");
                if (logo == null)
                {
                    var tex = Resources.Load<Texture2D>("Brand/shedhead_logo");
                    if (tex != null) logo = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
                return logo;
            }
        }

        private IEnumerator Splash()
        {
            GameLaunch.SplashShown = true;
            Show(null);

            var layer = UIKit.Layer(root.parent, "Splash", new Color(0.02f, 0.03f, 0.03f, 1f));
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            bool skip = false;
            var skipButton = layer.gameObject.AddComponent<Button>();
            skipButton.transition = Selectable.Transition.None;
            skipButton.onClick.AddListener(() => skip = true);

            // The Shedhead logo (a picture of the game, the same as the app icon) pops in with a little bounce, with the name under it.
            bool hasLogo = Logo != null;
            var mark = UIBuild.Image("Logo", layer, Logo, hasLogo ? Color.white : Color.clear, new Vector2(440f, 440f), new Vector2(0f, 120f));
            mark.preserveAspect = true;
            var nameText = UIBuild.Text("Title", mark.transform, "SHEDHEAD", hasLogo ? 112f : 150f, UIKit.Gold, new Vector2(1200f, 160f),
                new Vector2(0f, hasLogo ? -310f : 0f), TextAlignmentOptions.Center, UIKit.Font, true);
            nameText.characterSpacing = 14f;
            nameText.outlineWidth = 0.18f;
            nameText.outlineColor = new Color32(0, 0, 0, 200);
            var sub = UIBuild.Text("Subtitle", layer, "THE CLASSIC CARD GAME", 34f, UIKit.Muted, new Vector2(1200f, 60f),
                new Vector2(0f, -300f), TextAlignmentOptions.Center, UIKit.Font, true);
            sub.characterSpacing = 8f;
            sub.alpha = 0f;

            var markRt = mark.rectTransform;
            markRt.localScale = Vector3.zero;
            AudioManager.Play(Sfx.CardPlay, 0.8f);
            yield return Tween.Run(0.55f, t =>
            {
                markRt.localScale = Vector3.one * UIMotion.BackOut(t);
                markRt.localEulerAngles = new Vector3(0f, 0f, (1f - t) * -8f);
            }, x => x);
            AudioManager.Play(Sfx.Win, 0.5f);

            yield return Tween.Run(0.4f, t => sub.alpha = t);
            float wait = 0f;
            while (wait < 1.4f && !skip)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            bool automated = !firstRunTest && Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-palace-", StringComparison.Ordinal));

            // The very first launch on a phone: the personalised-ads question comes first, over the splash, before the story.
            if (AdConsent.NeedsAsking && !automated)
            {
                yield return new WaitForSecondsRealtime(0.2f);
                AskAdConsent();
                while (popup != null) yield return null;
                yield return new WaitForSecondsRealtime(0.3f);
            }

            // Then the story behind the game (replayable from Credits > Our story).
            if ((!GameSettings.IntroSeen || firstRunTest) && !automated)
            {
                GameSettings.IntroSeen = true;
                GameSettings.Save();
                Color c = mark.color;
                yield return Tween.Run(0.6f, t =>
                {
                    mark.color = new Color(c.r, c.g, c.b, c.a * (1f - t));
                    nameText.alpha = 1f - t;
                    sub.alpha = 1f - t;
                });
                mark.gameObject.SetActive(false);
                sub.gameObject.SetActive(false);
                yield return IntroStory.Play(layer, null);
            }

            Show(mainPanel);
            layer.SetAsLastSibling();
            yield return Tween.Fade(group, 1f, 0f, 0.5f);
            Destroy(layer.gameObject);
            menuReady = true; // now the menu's own pop-ups (sign-in, daily rewards) may show
        }

        // main menu

        private void BuildMain()
        {
            mainPanel = UIBuild.Rect("Main", root, Vector2.zero, Vector2.zero).gameObject;
            FitScreen.Cover((RectTransform)mainPanel.transform); // the whole screen, so the corner buttons sit in the real corners
            Transform p = mainPanel.transform;
            Transform tl = Corner(p, 0f, 1f), tr = Corner(p, 1f, 1f), bl = Corner(p, 0f, 0f), br = Corner(p, 1f, 0f);

            var halo = UIBuild.Image("Halo", p, FxSprites.Dot, new Color(1f, 0.78f, 0.35f, 0.13f), new Vector2(1300f, 420f), new Vector2(0f, 410f)); // a soft glow behind the title
            halo.raycastTarget = false;
            // On squarer screens the corners are close, so the title is smaller and sits between your picture and the coins.
            bool tight = FitScreen.Area.x < 2150f && FitScreen.Area.y < 1250f;
            var title = UIKit.Label(p, "SHEDHEAD", tight ? 96f : 122f, new Vector2(tight ? 860f : 1100f, 190f), new Vector2(tight ? 40f : 0f, 420f), TextAlignmentOptions.Center, UIKit.Gold, true);
            title.characterSpacing = 16f;
            title.outlineWidth = 0.12f;
            title.outlineColor = new Color32(0, 0, 0, 180);
            title.gameObject.AddComponent<Bob>().Height = 7f;
            var sub = UIKit.Label(p, "THE CLASSIC CARD GAME", 26f, new Vector2(1100f, 44f), new Vector2(0f, 322f), TextAlignmentOptions.Center, UIKit.Muted, true);
            sub.characterSpacing = 6f;

            BuildFan(p, new Vector2(-630f, -110f), new[] { new Card(0, Rank.Queen, Suit.Hearts), new Card(1, Rank.King, Suit.Clubs) }, -1f);
            BuildFan(p, new Vector2(630f, -110f), new[] { new Card(2, Rank.Seven, Suit.Spades), new Card(3, Rank.Eight, Suit.Diamonds) }, 1f);

            // Big, easy-to-tap buttons (Credits lives in Settings, which leaves room for them).
            var big = new Vector2(700f, 122f);
            var size = new Vector2(344f, 108f);
            const float left = -178f, right = 178f, font = 38f;
            MenuFx.Shine(UIKit.Button(p, "Single Player", big, new Vector2(0f, 226f), OpenSinglePlayer, true, 52f));
            UIKit.Button(p, "Multiplayer", big, new Vector2(0f, 94f), () => OfferTutorial(() => OpenMultiplayer()), false, 48f);
            var progressButton = UIKit.Button(p, "Progress", size, new Vector2(left, -32f), OpenProgress, false, font);
            ShopGlow.On(UIKit.Button(p, "Customise", size, new Vector2(right, -32f), OpenCustomise, true, font)); // the same bright colour as the Shop button
            UIKit.Button(p, "How to Play", size, new Vector2(left, -150f), () => Show(howPanel), false, font);
            UIKit.Button(p, "Settings", size, new Vector2(right, -150f), () => Show(settingsPanel), false, font);
            BuildTip(p);

            // Red dot with the number of daily challenges still to do.
            var dot = ColourModes.AlertDot(progressButton.transform, 52f, new Vector2(size.x * 0.5f - 26f, 40f), "DailiesLeft");
            dailiesBadge = dot.gameObject;
            dot.gameObject.AddComponent<Pulse>();
            dailiesBadgeText = UIBuild.Text("Count", dot.transform, "", 28f, Color.white, new Vector2(52f, 52f), Vector2.zero,
                TextAlignmentOptions.Center, UIKit.Font, true, false);

            // Level badge, top left: tap it to open Progress.
            var badge = UIKit.Panel(tl, new Vector2(340f, 108f), Vector2.zero);
            var brt = badge.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(200f, -66f);
            badge.gameObject.AddComponent<Button>().onClick.AddListener(OpenProgress);
            badgeLevel = UIKit.Label(badge.transform, "", 32f, new Vector2(300f, 44f), new Vector2(0f, 26f), TextAlignmentOptions.Left, UIKit.Gold, true);
            var barBg = UIBuild.Image("XpBar", badge.transform, UIKit.PanelSprite, new Color(0f, 0f, 0f, 0.55f), new Vector2(260f, 18f), new Vector2(-20f, -8f));
            barBg.type = Image.Type.Sliced;
            barBg.pixelsPerUnitMultiplier = 3f;
            badgeFill = UIBuild.Image("Fill", barBg.transform, UIKit.PrimarySprite != null ? UIKit.PrimarySprite : UIKit.PanelSprite,
                UIKit.PrimarySprite != null ? Color.white : UIKit.Gold, new Vector2(254f, 12f), Vector2.zero);
            badgeFill.type = Image.Type.Sliced;
            badgeFill.pixelsPerUnitMultiplier = 3f;
            var frt = badgeFill.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(3f, 0f);
            badgeStreak = UIKit.Label(badge.transform, "", 22f, new Vector2(300f, 32f), new Vector2(0f, -36f), TextAlignmentOptions.Left, UIKit.Muted);

            // The player's own picture and frame beside the badge (tap to choose another in Customise).
            var avHit = UIBuild.Image("MyPicture", tl, UIKit.CircleSprite, new Color(0.3f, 0.22f, 0.14f), new Vector2(92f, 92f), Vector2.zero);
            var art = avHit.rectTransform;
            art.anchorMin = art.anchorMax = new Vector2(0f, 1f);
            art.anchoredPosition = new Vector2(436f, -66f);
            avHit.raycastTarget = true;
            avHit.gameObject.AddComponent<Button>().onClick.AddListener(() => { Show(customisePanel); customise.OpenPictures(); });
            avHit.gameObject.AddComponent<ButtonBounce>();
            menuAvatarPic = UIBuild.Image("Picture", avHit.transform, null, Color.white, new Vector2(92f, 92f), Vector2.zero);
            menuAvatarPic.raycastTarget = false;
            menuAvatarInitial = UIKit.Label(avHit.transform, "", 44f, new Vector2(92f, 92f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Text, true);
            menuAvatarFrame = UIBuild.Image("Frame", avHit.transform, null, Color.white, new Vector2(92f / AvatarFrames.Inner * 1.04f, 92f / AvatarFrames.Inner * 1.04f), Vector2.zero);
            menuAvatarFrame.raycastTarget = false;

            // Daily rewards, under the level badge: a red dot while today's reward is waiting.
            var daily = UIKit.Button(tl, "Daily rewards", new Vector2(300f, 64f), Vector2.zero, OpenDailyRewards, false, 26f);
            var drt = (RectTransform)daily.transform;
            drt.anchorMin = drt.anchorMax = new Vector2(0f, 1f);
            drt.anchoredPosition = new Vector2(180f, -158f);
            var ddot = ColourModes.AlertDot(daily.transform, 30f, new Vector2(138f, 22f), "Ready");
            ddot.raycastTarget = false;
            ddot.gameObject.AddComponent<Pulse>();
            dailyRewardsDot = ddot.gameObject;
            RefreshDaily();

            // The daily mini-games, under the daily rewards: a red dot while either is still to play today.
            var gamesButton = UIKit.Button(tl, "Daily games", new Vector2(300f, 64f), Vector2.zero, () => DailyGamesPanel.Open(root, cardTheme), false, 26f);
            var grt = (RectTransform)gamesButton.transform;
            grt.anchorMin = grt.anchorMax = new Vector2(0f, 1f);
            grt.anchoredPosition = new Vector2(180f, -232f);
            var gdot = ColourModes.AlertDot(gamesButton.transform, 30f, new Vector2(138f, 22f), "Ready");
            gdot.raycastTarget = false;
            gdot.gameObject.AddComponent<Pulse>();
            dailyGamesDot = gdot.gameObject;
            DailyGames.Changed += RefreshDaily;
            WaveRun.Changed += RefreshDaily;
            RefreshDaily();

            // The seasonal event (only while one is on): its name in the event's colour and the days left.
            if (SeasonalEvents.Active is SeasonalEvents.SeasonEvent ev)
            {
                var evButton = UIKit.Button(tl, ev.Name, new Vector2(300f, 76f), Vector2.zero, () => SeasonalEventPanel.Open(root), false, 24f);
                eventButton = evButton.transform;
                var ert = (RectTransform)evButton.transform;
                ert.anchorMin = ert.anchorMax = new Vector2(0f, 1f);
                ert.anchoredPosition = new Vector2(180f, -314f);
                var elabel = evButton.GetComponentInChildren<TextMeshProUGUI>();
                if (elabel != null)
                {
                    elabel.color = Color.Lerp(ev.Accent, Color.white, 0.35f); // bright enough to read on the wood
                    elabel.outlineWidth = 0.18f;
                    elabel.outlineColor = new Color32(30, 18, 8, 255);
                    elabel.rectTransform.anchoredPosition = new Vector2(0f, 10f);
                }
                int daysLeft = Math.Max(1, (int)Math.Ceiling(SeasonalEvents.TimeLeft(ev).TotalDays));
                UIKit.Label(evButton.transform, daysLeft == 1 ? Loc.T("Last day!") : Loc.F("{0} days left", daysLeft), 21f, new Vector2(280f, 28f), new Vector2(0f, -21f),
                    TextAlignmentOptions.Center, UIKit.Text, false);
                var eglow = UIBuild.Image("Glow", evButton.transform, FxSprites.Dot, new Color(ev.Accent.r, ev.Accent.g, ev.Accent.b, 0.5f), new Vector2(380f, 130f), Vector2.zero);
                eglow.raycastTarget = false;
                eglow.transform.SetAsFirstSibling();
                eglow.gameObject.AddComponent<Pulse>().Amount = 0.06f;
                if (SeasonalEvents.NextReward(ev) != null && SeasonalEvents.GamesPlayed(ev) == 0)
                {
                    var edot = ColourModes.AlertDot(evButton.transform, 30f, new Vector2(138f, 28f));
                    edot.raycastTarget = false;
                    edot.gameObject.AddComponent<Pulse>();
                }
            }

            coinsLabel = UIKit.Label(tr, "", 34f, new Vector2(400f, 50f), new Vector2(0f, 0f), TextAlignmentOptions.Right, UIKit.Gold, true);
            var crt = coinsLabel.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-230f, -50f);
            coinsLabel.text = Loc.F("{0} coins", Cosmetics.Coins);
            CoinBling.Dress(coinsLabel);

            // The prize wheel, under the coins: a little wheel that turns (faster when a spin is waiting), with a red dot counting spins waiting.
            const float wheelSize = 140f;
            var wheelHit = UIBuild.Image("Prize wheel", tr, UIKit.CircleSprite, new Color(0f, 0f, 0f, 0.35f), new Vector2(wheelSize + 12f, wheelSize + 12f), Vector2.zero);
            wheelHit.raycastTarget = true;
            var wrt = wheelHit.rectTransform;
            wrt.anchorMin = wrt.anchorMax = new Vector2(1f, 1f);
            wrt.anchoredPosition = new Vector2(-160f, -195f);
            wheelButton = wheelHit.gameObject.AddComponent<Button>();
            wheelButton.targetGraphic = wheelHit;
            wheelHit.gameObject.AddComponent<ButtonBounce>();
            wheelButton.onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); PrizeWheelPanel.Open(root, DrawPrize); });
            var wface = UIBuild.Rect("Face", wrt, new Vector2(wheelSize, wheelSize), Vector2.zero);
            var wfaceImg = wface.gameObject.AddComponent<RawImage>();
            wfaceImg.texture = PrizeWheelPanel.IconTexture();
            wheelFace = wfaceImg;
            wfaceImg.raycastTarget = false;
            wheelSpin = wface.gameObject.AddComponent<SpinAround>();
            var whub = UIBuild.Image("Hub", wrt, UIKit.CircleSprite, new Color(0.16f, 0.09f, 0.04f), new Vector2(40f, 40f), Vector2.zero);
            whub.raycastTarget = false;
            UIBuild.Image("HubGold", whub.transform, UIKit.CircleSprite, UIKit.Gold, new Vector2(28f, 28f), Vector2.zero).raycastTarget = false;
            var wpointer = UIBuild.Image("Pointer", wrt, FxSprites.Chevron, UIKit.Gold, new Vector2(40f, 40f), new Vector2(0f, wheelSize * 0.5f + 6f));
            wpointer.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            wpointer.raycastTarget = false;
            // Glow behind the wheel and a big "3 SPINS" pill under it while spins are stored.
            var glow = UIBuild.Image("SpinGlow", wrt, FxSprites.Dot, new Color(1f, 0.78f, 0.25f, 0.75f), new Vector2(wheelSize * 1.7f, wheelSize * 1.7f), Vector2.zero);
            glow.raycastTarget = false;
            glow.transform.SetAsFirstSibling();
            glow.gameObject.AddComponent<Pulse>().Amount = 0.1f;
            wheelGlow = glow.gameObject;
            var wdot = UIBuild.Image("SpinsLeft", wrt, FxSprites.Bubble, new Color(0.82f, 0.16f, 0.12f, 1f), new Vector2(190f, 52f), new Vector2(0f, -wheelSize * 0.5f - 34f));
            wdot.type = Image.Type.Sliced;
            wdot.raycastTarget = true; // tapping the red pill opens the wheel too (the tap passes up to wheelButton)
            wheelBadge = wdot.gameObject;
            var pulse = wdot.gameObject.AddComponent<Pulse>();
            pulse.Amount = 0.08f;
            UIBuild.Image("Rim", wdot.transform, FxSprites.Bubble, UIKit.Gold, new Vector2(196f, 58f), Vector2.zero).type = Image.Type.Sliced;
            wdot.transform.Find("Rim").SetAsFirstSibling();
            var fill = UIBuild.Image("Fill", wdot.transform, FxSprites.Bubble, new Color(0.82f, 0.16f, 0.12f, 1f), new Vector2(188f, 50f), Vector2.zero);
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = false;
            wheelBadgeText = UIBuild.Text("Count", wdot.transform, "", 28f, Color.white, new Vector2(186f, 50f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            wheelBadgeText.outlineWidth = 0.2f;
            wheelBadgeText.outlineColor = new Color32(80, 10, 5, 255);
            wheelWait = UIKit.Label(tr, "", 22f, new Vector2(320f, 32f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Muted);
            var wwt = wheelWait.rectTransform;
            wwt.anchorMin = wwt.anchorMax = new Vector2(1f, 1f);
            wwt.anchoredPosition = new Vector2(-160f, -292f);
            PrizeWheel.Changed += RefreshWheel;
            RefreshWheel();
            StartCoroutine(WheelClock());

            // Mystery cards, under the wheel: a card-back button with a badge when a pick or a card is waiting.
            var mystery = UIKit.Button(tr, "Mystery cards", new Vector2(240f, 70f), Vector2.zero, () => MysteryCardsPanel.Open(root, cardTheme), false, 23f);
            var mrt = (RectTransform)mystery.transform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(1f, 1f);
            mrt.anchoredPosition = new Vector2(-160f, -378f);
            var mlabel = mystery.GetComponentInChildren<TextMeshProUGUI>();
            if (mlabel != null)
            {
                mlabel.rectTransform.sizeDelta = new Vector2(172f, 70f);
                mlabel.rectTransform.anchoredPosition = new Vector2(24f, 0f);
            }
            Sprite mback = Cosmetics.Back != null ? Cosmetics.Back.Back : null;
            var micon = UIBuild.Image("Card", mystery.transform, mback, mback != null ? Color.white : new Color(0.55f, 0.15f, 0.12f), new Vector2(34f, 48f), new Vector2(-92f, 0f));
            micon.preserveAspect = true;
            micon.raycastTarget = false;
            micon.rectTransform.localEulerAngles = new Vector3(0f, 0f, 8f);
            var mdot = UIBuild.Image("Waiting", mystery.transform, UIKit.CircleSprite, new Color(0.82f, 0.16f, 0.12f), new Vector2(38f, 38f), new Vector2(112f, 28f));
            mdot.raycastTarget = false;
            mdot.gameObject.AddComponent<Pulse>();
            mysteryBadge = mdot.gameObject;
            mysteryBadgeText = UIBuild.Text("Count", mdot.transform, "", 22f, Color.white, new Vector2(38f, 38f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            MysteryCards.Changed += RefreshMystery;
            RefreshMystery();

            // Bottom corners: the shop (left: today's deals, the coin bags and the free bonus coins are all in there, with a "New" dot until today's.
            var shop = CornerButton(bl, "Shop", new Vector2(0f, 0f), new Vector2(190f, 78f), new Vector2(310f, 92f), OpenShopFromMenu);
            CornerIcon(shop.transform, FxSprites.Coin, new Color(1f, 0.82f, 0.3f), new Vector2(-112f, 0f), 46f);
            UIBuild.Image("Coin2", shop.transform, FxSprites.Coin, new Color(0.95f, 0.72f, 0.2f), new Vector2(34f, 34f), new Vector2(-94f, -14f)).raycastTarget = false;
            shopInfo = CornerSubtitle(shop.transform);
            shopInfo.color = new Color(1f, 0.93f, 0.55f);
            ShopGlow.On(shop);
            var sdot = ColourModes.AlertDot(shop.transform, 30f, new Vector2(148f, 32f), "New");
            sdot.raycastTarget = false;
            sdot.gameObject.AddComponent<Pulse>();
            dealsDot = sdot.gameObject;
            dealsDot.SetActive(DailyShop.IsNew);

            var friends = CornerButton(br, "Friends", new Vector2(1f, 0f), new Vector2(-200f, 78f), new Vector2(340f, 92f), OpenFriendsFromMenu);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.55f, 0.75f, 0.95f), new Vector2(-128f, 6f), 26f);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.55f, 0.75f, 0.95f), new Vector2(-128f, -18f), 40f, 0.55f);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.95f, 0.8f, 0.5f), new Vector2(-108f, 2f), 26f);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.95f, 0.8f, 0.5f), new Vector2(-108f, -22f), 40f, 0.55f);
            friendsInfo = CornerSubtitle(friends.transform);
            RefreshCorners();

            bool canQuit = Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.WebGLPlayer;
            if (canQuit) UIKit.Button(p, "Exit", new Vector2(240f, 70f), new Vector2(0f, -478f), Quit, false, 32f);

            // The menu buttons pop in one after another each time the main menu appears.
            mainButtons.Clear();
            foreach (Transform child in p) if (child.GetComponent<Button>() != null && child.GetComponent<Bob>() == null) mainButtons.Add(child);
            foreach (Transform corner in new[] { tl, tr, bl, br })
                foreach (Transform child in corner) if (child.GetComponent<Button>() != null) mainButtons.Add(child);
            MenuFx.Attach(root, p, title.rectTransform, coinsLabel);
        }

        // A corner of the screen; everything in it is drawn a bit bigger.
        private static Transform Corner(Transform parent, float x, float y)
        {
            var rt = UIBuild.Rect("Corner", parent, Vector2.zero, Vector2.zero, new Vector2(x, y));
            rt.localScale = Vector3.one * 1.18f;
            return rt;
        }

        private TextMeshProUGUI tipText;

        // Today's tip, under the menu buttons. Tap it for another.
        private void BuildTip(Transform p)
        {
            var card = UIKit.Panel(p, new Vector2(820f, 124f), new Vector2(0f, -310f));
            var tipCard = card.rectTransform;
            var button = card.gameObject.AddComponent<Button>();
            card.gameObject.AddComponent<ButtonBounce>();
            UIKit.Label(tipCard, "Daily tip", 26f, new Vector2(170f, 60f), new Vector2(-312f, 0f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIBuild.Image("Line", tipCard, null, new Color(1f, 0.85f, 0.5f, 0.35f), new Vector2(3f, 74f), new Vector2(-220f, 0f)).raycastTarget = false;
            tipText = UIKit.Label(tipCard, "", 27f, new Vector2(590f, 96f), new Vector2(92f, 0f), TextAlignmentOptions.Left, UIKit.Text);
            tipText.textWrappingMode = TextWrappingModes.Normal;
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Button, 0.7f);
                DailyTip.Next();
                tipText.text = DailyTip.Text;
            });
            tipText.text = DailyTip.Text;
        }

        // Skipped the lesson: the whole game on one screen, once.
        private void ShowQuickGuide(Action carryOn)
        {
            ClosePopup();
            var layer = UIKit.Layer(root.parent, "QuickGuide", UIKit.Scrim);
            popup = layer.gameObject;
            popupCanClose = false;
            Transform panel = UIKit.FullPanel(layer, new Vector2(1540f, 900f));
            StartCoroutine(UIMotion.Appear(panel));
            UIKit.Label(panel, "The whole game in 20 seconds", 50f, new Vector2(1100f, 76f), new Vector2(0f, 395f), TextAlignmentOptions.Center, UIKit.Gold, true);
            HelpSheet.Build(UIBuild.Rect("Guide", panel, HelpSheet.Size, new Vector2(0f, 18f)), null);
            MenuFx.Shine(UIKit.Button(panel, "Play now", new Vector2(480f, 92f), new Vector2(0f, -390f), () => { ClosePopup(); carryOn(); }, true, 38f));
        }

        private static int xpSeen = -1; // on the menu last time, so XP won since then can be shown arriving (coins: MenuFx.CoinsSeen)

        private IEnumerator ShowWinnings()
        {
            int coins = Cosmetics.Coins, won = MenuFx.CoinsSeen < 0 ? 0 : coins - MenuFx.CoinsSeen;
            int xp = Progress.TotalXp, xpBefore = xpSeen;
            MenuFx.CoinsSeen = coins;
            xpSeen = xp;
            if (!UIMotion.Enabled) yield break;
            if (xpBefore >= 0 && xp > xpBefore) StartCoroutine(FillXp(xpBefore, xp));
            if (won <= 0) yield break;
            yield return new WaitForSecondsRealtime(0.5f);
            if (mainPanel.activeInHierarchy) MenuFx.Coins(mainPanel.transform, won);
        }

        // The level bar fills from where it was, and sparkles when it goes up a level.
        private IEnumerator FillXp(int before, int after)
        {
            int oldLevel = Progress.LevelFor(before, out int was, out int wasNeeded), level = Progress.LevelFor(after, out int into, out int needed);
            float from = oldLevel == level ? was / (float)wasNeeded : 0f, to = into / (float)needed;
            var rt = badgeFill.rectTransform;
            for (float t = 0f; t < 1f && badgeFill != null; t += Time.unscaledDeltaTime / 1.1f)
            {
                rt.sizeDelta = new Vector2(Mathf.Max(12f, 254f * Mathf.Lerp(from, to, 1f - (1f - t) * (1f - t))), rt.sizeDelta.y);
                yield return null;
            }
            if (level > oldLevel && badgeLevel != null) MenuFx.Prize(badgeLevel.transform, 34);
            RefreshBadges();
        }

        // Decorative fan: a card back (shows the Settings choice) plus two face cards.
        private void BuildFan(Transform parent, Vector2 at, Card[] faces, float side)
        {
            CardView back = CardFactory.Spawn(cardPrefab, cardTheme, parent);
            back.SetInteractable(false);
            back.ShowBack();
            Place(back, at + new Vector2(-side * 70f, 10f), -side * 16f);
            decorBacks.Add(back);
            var backBob = back.gameObject.AddComponent<Bob>();
            backBob.Height = 4f; backBob.Degrees = 2f; backBob.Speed = 0.35f; backBob.Phase = side;

            for (int i = 0; i < faces.Length; i++)
            {
                CardView v = CardFactory.Spawn(cardPrefab, cardTheme, parent);
                v.SetInteractable(false);
                v.ShowCard(faces[i], true);
                Place(v, at + new Vector2(side * i * 70f, -i * 8f), side * i * 14f);
                var bob = v.gameObject.AddComponent<Bob>();
                bob.Height = 5f; bob.Degrees = 2.5f; bob.Speed = 0.4f + i * 0.07f; bob.Phase = side * 0.3f + i * 0.25f;
            }
        }

        private static void Place(CardView v, Vector2 pos, float angle)
        {
            var rt = (RectTransform)v.transform;
            rt.anchoredPosition = pos;
            rt.localScale = Vector3.one * 1.1f;
            rt.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        private static void Quit()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // single player

        private void BuildSinglePlayer()
        {
            Transform p = BuildScreen("Single Player", new Vector2(900f, 740f), out singlePanel);

            UIKit.Label(p, "Your name", 28f, new Vector2(300f, 50f), new Vector2(-250f, 222f), TextAlignmentOptions.Left, UIKit.Muted, true);
            UIKit.NameInput(p, new Vector2(420f, 64f), new Vector2(160f, 222f));

            opponentsLabel = UIKit.Label(p, "", 30f, new Vector2(700f, 50f), new Vector2(0f, 146f), TextAlignmentOptions.Center, UIKit.Text, true);
            UIKit.Slider(p, new Vector2(640f, 44f), new Vector2(0f, 104f), 1, 9, GameSettings.BotCount, true, v =>
            {
                GameSettings.BotCount = Mathf.RoundToInt(v);
                RefreshOpponents();
            });
            tableSizeLabel = UIKit.Label(p, "", 24f, new Vector2(700f, 40f), new Vector2(0f, 68f), TextAlignmentOptions.Center, UIKit.Muted);
            RefreshOpponents();

            // How well the computers play (same rules at every level).
            UIKit.Label(p, "Computer skill", 28f, new Vector2(260f, 50f), new Vector2(-280f, 14f), TextAlignmentOptions.Left, UIKit.Muted, true);
            UIKit.Segmented(p, GameSettings.BotLevelNames, GameSettings.BotLevel, new Vector2(540f, 60f), new Vector2(150f, 16f), i =>
            {
                GameSettings.BotLevel = i;
                RefreshSkillNote();
            });
            skillNote = UIKit.Label(p, "", 22f, new Vector2(780f, 36f), new Vector2(0f, -28f), TextAlignmentOptions.Center, UIKit.Muted);
            RefreshSkillNote();

            // House rules: which card powers are on, decks, cards in hand (Classic = everything on).
            UIKit.Label(p, "House rules", 28f, new Vector2(240f, 50f), new Vector2(-290f, -78f), TextAlignmentOptions.Left, UIKit.Muted, true);
            modeLabel = UIKit.Label(p, "", 30f, new Vector2(330f, 50f), new Vector2(0f, -78f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Button(p, "Change", new Vector2(230f, 60f), new Vector2(300f, -78f),
                () => GameModePanel.Open(p, () => GameSettings.BotCount + 1, RefreshOpponents), false, 26f);
            RefreshOpponents();

            // The pop-up tips, all on or all off.
            UIKit.Label(p, "Pop-up tips", 28f, new Vector2(240f, 50f), new Vector2(-290f, -148f), TextAlignmentOptions.Left, UIKit.Muted, true);
            tipsSwitch = UIKit.Segmented(p, GameSettings.OnOffNames, GameSettings.Tips ? 1 : 0, new Vector2(360f, 60f), new Vector2(240f, -148f), i =>
            {
                GameSettings.Tips = i == 1;
                GameSettings.Save();
            });

            // The guided game lives in How to play.
            startButton = UIKit.Button(p, "Start Game", new Vector2(380f, 78f), new Vector2(0f, -228f), StartSinglePlayer, true, 36f);
            continueButton = UIKit.Button(p, "Continue game", new Vector2(380f, 78f), new Vector2(-205f, -228f), ContinueGame, true, 34f);
            RefreshContinue();
        }

        private TextMeshProUGUI skillNote, modeLabel;
        private Button[] tipsSwitch;

        // Beginner help in Settings switches the tips too.
        private void RefreshTipsSwitch()
        {
            for (int i = 0; i < tipsSwitch.Length; i++) UIKit.SetButtonStyle(tipsSwitch[i], i == (GameSettings.Tips ? 1 : 0));
        }

        private void RefreshSkillNote()
        {
            int level = GameSettings.BotLevel;
            skillNote.text = Loc.F(level == 0 ? "Easy: they waste their best cards. A win is about {0} coins, more for good plays."
                : level == 2 ? "Hard: they target the leader. A win is about {0} coins, more for good plays."
                : "Normal: they play sensibly. A win is about {0} coins, more for good plays.", PlayCoins.TypicalWinCoins(level));
        }

        private void RefreshOpponents()
        {
            int bots = GameSettings.BotCount;
            int players = bots + 1;
            HouseRules rules = GameModes.BuildRules();
            int decks = rules.DecksFor(players);
            if (modeLabel != null) modeLabel.text = GameModes.Name(rules);
            opponentsLabel.text = Loc.F("Computer opponents: {0}", bots);
            tableSizeLabel.text = decks == 1 ? Loc.F("{0} players at the table, 1 deck", players) : Loc.F("{0} players at the table, {1} decks", players, decks);
        }

        private void StartSinglePlayer()
        {
            GameSettings.Save();
            GameLaunch.PlayerName = GameSettings.PlayerName;
            GameLaunch.BotCount = GameSettings.BotCount;
            GameLaunch.BotLevel = GameSettings.BotLevel;
            GameLaunch.SwapMode = GameSettings.SwapMode;
            GameLaunch.Rules = GameModes.BuildRules();
            GameLaunch.Tutorial = false;
            GameLaunch.SpectateOnly = false;
            GameLaunch.Seed = 0;
            GameLaunch.LoadGame();
        }

        // multiplayer

        private MultiplayerMenu multi;

        private void BuildMultiplayer()
        {
            multiPanel = UIBuild.Stretch("Multiplayer", root).gameObject;
            multi = gameObject.AddComponent<MultiplayerMenu>();
            multi.Build((RectTransform)multiPanel.transform, () => Show(mainPanel));
            multiPanel.SetActive(false);
        }

        private void OpenMultiplayer(string message = null)
        {
            Show(multiPanel);
            multi.Open(message);
        }

        // how to play

        private void BuildHowToPlay()
        {
            Transform p = BuildScreen("How to Play", new Vector2(1540f, 900f), out howPanel, -390f);
            // The quick guide first; every detail is one tap away.
            var full = UIKit.ScrollText(p, new Vector2(1460f, 640f), new Vector2(0f, 10f), RulesText, 26f).gameObject;
            var quick = UIBuild.Rect("Quick guide", p, HelpSheet.Size, new Vector2(0f, 10f));
            HelpSheet.Build(quick, null);
            full.SetActive(false);
            ((RectTransform)lastBackButton.transform).anchoredPosition = new Vector2(-500f, -394f);
            Button swap = null;
            swap = UIKit.Button(p, "Full rules", new Vector2(360f, 84f), new Vector2(-160f, -394f), () =>
            {
                full.SetActive(!full.activeSelf);
                quick.gameObject.SetActive(!full.activeSelf);
                UIKit.SetButtonLabel(swap, full.activeSelf ? "Quick guide" : "Full rules");
            }, false, 28f);
            MenuFx.Shine(UIKit.Button(p, "Play the guided game", new Vector2(560f, 84f), new Vector2(345f, -394f), StartTutorial, true, 32f));
        }

        public const string RulesText =
            "<b><color=#F2C24D>Goal</color></b>\nGet rid of all your cards. The game continues until everyone has finished, so every place from 1st to last counts.\n\n" +
            "<b><color=#F2C24D>Setup</color></b>\nEveryone gets 3 face-down cards, 3 face-up cards on top of them, and 3 cards in hand. The rest form the deck. With 6 or more players two decks are used.\n\n" +
            "<b><color=#F2C24D>Your turn</color></b>\nPlay a card equal to or higher than the top card of the pile (2 low, Ace high). You may play several cards of the same rank together, but you don't have to. While the deck lasts, draw back up to 3 cards. If you can't play, you pick up the whole pile. You can also choose to pick the pile up instead of playing, while you have cards in your hand: save your 2s and 10s, or collect a pile of high cards.\n\n" +
            "<b><color=#F2C24D>Special cards</color></b>\n" +
            "<b>2</b>  Reset. Can go on anything except a HIGHER 7; the next player can play any card.\n" +
            "<b>3</b>  Copy. Goes on anything except a HIGHER 7 and copies the card under it, power included (a 3 on an 8 skips, on a Queen reverses). Played with other cards it counts as their rank (9 9 3 is three 9s). On an empty pile it's just a 3.\n" +
            "<b>7</b>  Call HIGHER or LOWER. The next player must play higher or lower than 7.\n" +
            "<b>8</b>  Skip. Each 8 skips one player (two 8s skip two players). In a 1v1 an 8 skips the other player, so you go again. If an 8 is about to skip you and you have an 8 (or an Ace, which plays as an 8), play it to pass the skip on: the skips add up and land on the players after you.\n" +
            "<b>10</b>  Burn. Removes the pile from the game and you go again.\n" +
            "<b>Queen</b>  Reverses the direction of play.\n" +
            "<b>Ace</b>  Choose what it counts as: any value that matches or beats the pile (on a Jack it can be J, Q, K or A, never 9). It gets that card's power too: as an 8 it skips, as a Queen it reverses, as a 7 you call HIGHER or LOWER, and as a 2 it resets. On a LOWER 7 it can be a 2-6. Or use it as a 10 to burn the pile. Played with other cards it counts as their rank, like a 3 (J J A is three Jacks).\n" +
            "<b>Four of a kind</b>  Four cards of the same value in a row on the pile (played together, or one after another by different players) burn it, and whoever completes the four goes again.\n\n" +
            "<b><color=#F2C24D>The three stages</color></b>\n1. Play from your hand until the deck runs out and your hand is empty. When your last hand cards empty your hand, you can keep the run going with face-up cards of the same rank (a 3 or an Ace joins too), or face-down cards if your face-up row is empty: J J A and then a face-up J make four Jacks. And if a card you draw from the deck matches what you just played, you can play it too (the game tells you).\n" +
            "2. Then play your face-up cards. If none of them can be played, pick up the pile and take one face-up card of your choice into your hand with it. When you play your last face-up card, you may turn over a face-down card to keep the run going: the same rank (or a 3) is played too; anything else goes into your hand (with an Ace or a 3 you choose: play it or keep it).\n3. Finally your face-down cards, turned over one at a time without looking. If the card can't be played, you pick up the pile with it and must clear your hand again. If it can, you may turn over another: the same rank (or a 3) is played too and you can keep going; anything else goes into your hand. Or press END TURN.\n\n" +
            "<b><color=#F2C24D>Coins and XP</color></b>\nThe higher you finish the more you earn, and good plays add to it wherever you finish: burns (four of a kind and big piles most of all), every 3 reverses, every 3 players skipped, 3 or more cards at once, passing a skip on, never picking up, and winning after a big pick-up. Everything is worth more against Normal computers, and much more against Hard. Playing with friends online pays the same as Hard, and random games slightly less. Playing every day adds 2% more coins a day, up to 20%.\n\n" +
            "<b><color=#F2C24D>House rules</color></b>\nEvery card power can be switched off in House rules (Single Player, or the host's game room). A switched-off card plays as a normal card of its value.\n\n" +
            "<b><color=#F2C24D>Optional: Swap before play</color></b>\nTurn it on in Single Player (or as the host in a game room). After the deal, swap any of your hand cards with your face-up cards: tap a hand card, then a face-up card. Press READY when you're happy; play starts when everyone is ready.\n\n" +
            "<b><color=#F2C24D>Controls</color></b>\nDrag a card onto the pile to play it. Or tap cards to select them (tap again to deselect) and press PLAY. To play several of the same rank, tap them all, then drag one. Cards you can't play are darkened; tap one to see why. The arrows around the table show the direction of play. Tap the pile to see every card in it.\n\n" +
            "<b><color=#F2C24D>Keyboard (PC)</color></b>\n1-9 pick a card, Enter or Space plays, P picks up the pile, H or L calls higher or lower, J Q K A or 2-9 choose an Ace's value (B burns), S sorts your hand, V shows the pile, F changes the game speed (single player), Esc opens the menu.";

        // settings

        private void BuildSettings()
        {
            Transform p = BuildScreen("Settings", new Vector2(1300f, 780f), out settingsPanel, -336f);
            const float step = 76f;
            const float labelX = -430f, controlX = 190f;
            var controlSize = new Vector2(800f, 66f);
            var sliderSize = new Vector2(780f, 50f);

            // Four short tabs, so everything on them can be big.
            var tabs = new RectTransform[4];
            for (int t = 0; t < tabs.Length; t++) tabs[t] = UIBuild.Stretch("Tab" + t, p);
            settingsTabs = tabs;
            int firstTab = Mathf.Max(0, GameLaunch.ReopenSettingsTab);
            UIKit.Segmented(p, new[] { "Sound & speed", "Display", "Playing", "Save & ads" }, firstTab, new Vector2(1220f, 66f), new Vector2(0f, 252f), ShowSettingsTab);

            // Sound & speed
            Transform a = tabs[0], g = tabs[2];
            float y = 164f;
            Row(a, "Sound effects", y);
            UIKit.Slider(a, sliderSize, new Vector2(controlX, y), 0f, 1f, GameSettings.SfxVolume, false, v => GameSettings.SfxVolume = v);
            y -= step;
            Row(a, "Vibration", y);
            UIKit.Segmented(a, GameSettings.OnOffNames, GameSettings.Vibration ? 1 : 0, controlSize, new Vector2(controlX, y), i =>
            {
                GameSettings.Vibration = i == 1;
                Haptics.Buzz();
            });
            y -= step;
            Row(a, "Animations", y);
            UIKit.Segmented(a, GameSettings.AnimationNames, (int)GameSettings.Animation, controlSize, new Vector2(controlX, y),
                i => GameSettings.Animation = (GameSettings.AnimationSpeed)i);
            y -= step;
            Row(a, "Computer speed", y);
            UIKit.Segmented(a, GameSettings.BotSpeedNames, GameSettings.BotSpeed, controlSize, new Vector2(controlX, y), i => GameSettings.BotSpeed = i);
            y -= step;
            Row(a, "Performance", y);
            UIKit.Segmented(a, GameSettings.FrameRateNames, GameSettings.FrameRateIndex, controlSize, new Vector2(controlX, y), i => GameSettings.FrameRateIndex = i);

            // Playing
            const float gstep = 68f;
            y = 174f;
            if (PushNotes.Supported || !Application.isMobilePlatform) // phones without the notification package have nothing to switch
            {
                Row(g, "Friend alerts", y);
                UIKit.Segmented(g, GameSettings.OnOffNames, PushNotes.On ? 1 : 0, controlSize, new Vector2(controlX, y), i =>
                {
                    if (i == 1) TurnOnFriendAlerts(); else PushNotes.TurnOff();
                });
                y -= gstep;
            }
            Row(g, "Daily reminder", y);
            UIKit.Segmented(g, GameSettings.OnOffNames, GameSettings.StreakReminders ? 1 : 0, controlSize, new Vector2(controlX, y), i =>
            {
                if (i == 1) TurnOnReminders();
                else GameSettings.StreakReminders = false;
            });
            y -= gstep;
            Row(g, "Beginner help", y);
            UIKit.Segmented(g, GameSettings.OnOffNames, GameSettings.BeginnerHelp ? 1 : 0, controlSize, new Vector2(controlX, y), i => GameSettings.BeginnerHelp = i == 1);
            y -= gstep;
            Row(g, "Hand order", y);
            UIKit.Segmented(g, GameSettings.HandOrderNames, GameSettings.HandOrder, controlSize, new Vector2(controlX, y), i => GameSettings.HandOrder = i);
            y -= gstep;
            Row(g, "Reactions", y);
            UIKit.Segmented(g, GameSettings.OnOffNames, GameSettings.ShowReactions ? 1 : 0, controlSize, new Vector2(controlX, y), i => GameSettings.ShowReactions = i == 1);
            y -= gstep;
            Row(g, "Card log", y);
            UIKit.Segmented(g, GameSettings.OnOffNames, GameSettings.ShowCardLog ? 1 : 0, controlSize, new Vector2(controlX, y), i => GameSettings.ShowCardLog = i == 1);

            // Display
            Transform d = tabs[1];
            const float dstep = 70f; // more rows than the other tabs, so a little tighter
            y = 174f;
            Row(d, "Text & card size", y);
            UIKit.Segmented(d, GameSettings.TextSizeNames, GameSettings.LargeText ? 1 : 0, controlSize, new Vector2(controlX, y), i =>
            {
                if ((i == 1) == GameSettings.LargeText) return;
                GameSettings.LargeText = i == 1;
                ReloadMenu(1);
            });
            y -= dstep;
            Row(d, "Card faces", y);
            UIKit.Segmented(d, GameSettings.CardFaceNames, GameSettings.CardFaceStyle, controlSize, new Vector2(controlX, y), i =>
            {
                GameSettings.CardFaceStyle = i;
                OnCosmeticsChanged();
            });
            y -= dstep;
            Row(d, "Card colours", y);
            UIKit.Segmented(d, GameSettings.CardColourNames, GameSettings.FourColourDeck ? 1 : 0, controlSize, new Vector2(controlX, y), i =>
            {
                GameSettings.FourColourDeck = i == 1;
                OnCosmeticsChanged();
            });
            y -= dstep;
            Row(d, "Colour-blind", y);
            UIKit.Segmented(d, ColourModes.Names, GameSettings.ColourMode, controlSize, new Vector2(controlX, y), i =>
            {
                if (i == GameSettings.ColourMode) return;
                GameSettings.ColourMode = i;
                ReloadMenu(1); // the menus are drawn with these colours, so redraw them
            });
            y -= dstep;
            Row(d, "Menu colour", y);
            MenuColourSwatches(d, new Vector2(controlX, y), controlSize.x);
            y -= dstep;
            var note = UIKit.Label(d, "4 colours: diamonds are blue and clubs are green, so every suit stands out.",
                21f, new Vector2(1180f, 34f), new Vector2(0f, y + 24f), TextAlignmentOptions.Center, UIKit.Muted);
            note.textWrappingMode = TextWrappingModes.Normal;

            // Cloud save
            Transform c = tabs[3];
            // Only offer the sign-in where this phone has one (the iPhone version has no Game Center plugin yet).
            var intro = UIKit.Label(c, CloudProgress.PlatformName == null && Application.platform == RuntimePlatform.IPhonePlayer
                    ? "Back up your coins, unlocks and purchases."
                    : "Back up your coins, unlocks and purchases. Sign in with Google Play Games (Android) or Game Center (iPhone) to take them to another phone.",
                28f, new Vector2(1180f, 100f), new Vector2(0f, 150f), TextAlignmentOptions.Center, UIKit.Text);
            intro.textWrappingMode = TextWrappingModes.Normal;
            cloudAccount = UIKit.Label(c, "", 28f, new Vector2(1180f, 60f), new Vector2(0f, 74f), TextAlignmentOptions.Center, UIKit.Gold, true);
            cloudAccount.textWrappingMode = TextWrappingModes.Normal;
            cloudStatus = UIKit.Label(c, "", 24f, new Vector2(1180f, 50f), new Vector2(0f, 24f), TextAlignmentOptions.Center, UIKit.Muted);
            cloudStatus.textWrappingMode = TextWrappingModes.Normal;
            cloudSignIn = UIKit.Button(c, "Sync now", new Vector2(600f, 78f), new Vector2(-220f, -48f), CloudProgress.SignInWithAccount, true, 26f);
            UIKit.SetButtonLabel(cloudSignIn, Loc.F("Sign in with {0}", CloudProgress.PlatformName ?? "Google Play Games"));
            cloudSync = UIKit.Button(c, "Sync now", new Vector2(360f, 78f), new Vector2(290f, -48f), CloudProgress.SyncNow, false, 28f);
            CloudProgress.Changed += RefreshCloud;
            RefreshCloud();

            // Personalised ads (phones only): the first-launch choice, changeable here. Ads show either way.
            if (LevelPlayAds.Supported || Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-alerts") >= 0) // (testing: the phone's layout)
            {
                Row(c, "Personalised ads", -134f);
                UIKit.Segmented(c, GameSettings.OnOffNames, AdConsent.Personalised ? 1 : 0, controlSize, new Vector2(controlX, -134f),
                    i => AdConsent.Set(i == 1));
            }

            UIKit.Button(c, "Privacy policy", new Vector2(360f, 66f), new Vector2(-195f, -216f), WebPages.OpenPrivacy, false, 27f);
            UIKit.Button(c, "Delete my data", new Vector2(360f, 66f), new Vector2(195f, -216f), AskDeleteData, false, 27f);

            UIKit.Label(p, Loc.T("Changes are saved automatically.") + "  ·  " + BuildInfo.Label, 20f, new Vector2(900f, 30f), new Vector2(0f, -280f), TextAlignmentOptions.Center, UIKit.Muted);
            // Credits live here rather than on the main menu: Back on the right, Credits on the left.
            ((RectTransform)lastBackButton.transform).anchoredPosition = new Vector2(155f, -336f);
            UIKit.Button(p, "Credits", new Vector2(260f, 74f), new Vector2(-155f, -336f), () => Show(creditsPanel));
            // Rate the game and Send feedback, either side (the rating button waits for the App Store id on iPhone).
            if (RatePrompt.CanOpenStorePage)
                UIKit.Button(p, "Rate Shedhead", new Vector2(310f, 74f), new Vector2(-460f, -336f), RatePrompt.OpenStorePage, false, 27f);
            UIKit.Button(p, "Send feedback", new Vector2(310f, 74f), new Vector2(460f, -336f), RatePrompt.SendFeedback, false, 27f);
            ShowSettingsTab(firstTab);

            void Row(Transform parent, string label, float rowY)
            {
                UIKit.Label(parent, label, 30f, new Vector2(340f, 56f), new Vector2(labelX, rowY), TextAlignmentOptions.Left, UIKit.Text, true);
            }
        }

        private RectTransform[] settingsTabs;
        private TextMeshProUGUI cloudAccount, cloudStatus;
        private Button cloudSignIn, cloudSync;

        private void ShowSettingsTab(int index)
        {
            for (int t = 0; t < settingsTabs.Length; t++) settingsTabs[t].gameObject.SetActive(t == index);
            if (index == 3) RefreshCloud();
        }

        private void RefreshCloud()
        {
            if (this == null || cloudStatus == null) return;
            bool supported = CloudProgress.Supported;
            string platform = CloudProgress.PlatformName;
            cloudAccount.text = !supported ? Loc.T("Cloud save isn't included in this version yet.")
                : CloudProgress.AccountSignedIn ? Loc.F("Signed in with {0}.", platform)
                : platform == null ? Loc.T("On this device, progress is backed up, but only this device can restore it.")
                : Loc.T("Not signed in: progress is backed up, but only this device can restore it.");
            cloudStatus.text = Loc.T(CloudProgress.Status);
            cloudSignIn.gameObject.SetActive(supported && platform != null && !CloudProgress.AccountSignedIn);
            cloudSync.gameObject.SetActive(supported);
            cloudSignIn.interactable = cloudSync.interactable = !CloudProgress.Busy;
        }

        private void MenuColourSwatches(Transform parent, Vector2 centre, float width)
        {
            int count = MenuColours.Names.Length, chosen = MenuColours.Current;
            float gap = width / count, size = Mathf.Min(54f, gap - 12f);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var pos = centre + new Vector2((i - (count - 1) * 0.5f) * gap, 0f);
                if (i == chosen)
                    UIBuild.Image("Chosen", parent, UIKit.CircleSprite, UIKit.Gold, new Vector2(size + 12f, size + 12f), pos).raycastTarget = false;
                // Wood shows the real wood picture; the others are plain colour.
                var swatch = UIBuild.Image("Swatch " + MenuColours.Names[i], parent, UIKit.CircleSprite, MenuColours.Swatches[i], new Vector2(size, size), pos);
                if (i == 0 && tableTheme != null && tableTheme.panel != null)
                {
                    var grain = UIBuild.Image("Wood", swatch.transform, tableTheme.panel, Color.white, new Vector2(size, size), Vector2.zero);
                    grain.raycastTarget = false;
                    swatch.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                }
                swatch.raycastTarget = true;
                var button = swatch.gameObject.AddComponent<Button>();
                button.targetGraphic = swatch;
                button.onClick.AddListener(() =>
                {
                    AudioManager.Play(Sfx.Select, 0.7f);
                    if (index == GameSettings.MenuColour) return;
                    GameSettings.MenuColour = index;
                    ReloadMenu(1); // every box is redrawn in the new colour
                });
            }
        }

        private void ReloadMenu(int settingsTab)
        {
            GameSettings.Save();
            GameLaunch.ReopenSettingsTab = settingsTab;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        // credits

        private void BuildCredits()
        {
            Transform p = BuildScreen("Credits", new Vector2(1000f, 680f), out creditsPanel);
            var text = UIKit.Label(p,
                "<color=#F2C24D><b>SHEDHEAD</b></color>\n\n" +
                Loc.T("Game design, house rules and programming") + "\n<b>Shedhead Games</b>\n\n" +
                Loc.T("Additional programming, art and sound") + "\n<b>" + Loc.T("Built with Claude (Anthropic)") + "</b>\n\n" +
                Loc.T("Made with Unity") + "\n" + Loc.T("Fonts: Alegreya and Liberation Sans (SIL Open Font License)") + "\n" +
                Loc.T("Name fonts: Google Fonts (SIL Open Font License and Apache License 2.0)") + "\n" +
                Loc.T("Card, table and sound art is generated in code for this game.") + "\n" +
                Loc.T("Classic court cards: Byron Knoll (public domain)"),
                28f, new Vector2(900f, 440f), new Vector2(0f, 20f), TextAlignmentOptions.Center, UIKit.Text);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;

            // Opened from Settings, so Back returns there.
            lastBackButton.onClick.RemoveAllListeners();
            lastBackButton.onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); Show(settingsPanel); });

            // Replay the story from the first launch.
            ((RectTransform)lastBackButton.transform).anchoredPosition = new Vector2(140f, -280f);
            UIKit.Button(p, "Our story", new Vector2(240f, 70f), new Vector2(-140f, -280f), ReplayStory, true);
        }

        private void ReplayStory()
        {
            var layer = UIKit.Layer(root.parent, "StoryReplay", new Color(0.02f, 0.03f, 0.03f, 0.97f));
            layer.SetAsLastSibling();
            StartCoroutine(IntroStory.Play(layer, () => { if (layer != null) Destroy(layer.gameObject); }));
        }

        private Button lastBackButton;

        // Creates a titled panel with a Back button and returns the panel's transform.
        private Transform BuildScreen(string title, Vector2 size, out GameObject screen, float backY = 0f)
        {
            screen = UIBuild.Stretch(title, root).gameObject;
            Transform panel = UIKit.FullPanel(screen.transform, size);
            UIKit.Label(panel, title, 54f, new Vector2(size.x - 60f, 80f), new Vector2(0f, size.y * 0.5f - 60f),
                TextAlignmentOptions.Center, UIKit.Gold, true);
            float y = backY != 0f ? backY : -size.y * 0.5f + 60f;
            lastBackButton = UIKit.Button(panel, "Back", new Vector2(240f, 74f), new Vector2(0f, y), () => Show(mainPanel));
            screen.SetActive(false);
            return panel;
        }

        // testing only

        // Testing only (-palace-burnshots <dir> [id]): several moments of every burn (and any win asked for) in its big preview.
        private IEnumerator BurnShots()
        {
            string[] args = Environment.GetCommandLineArgs();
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
                for (int shot = 0; shot < 8; shot++)
                {
                    yield return new WaitForSecondsRealtime(win ? 0.42f : 0.2f);
                    TestShots.Capture(Path.Combine(dir, item.id + "_" + shot + ".png"));
                }
                yield return new WaitForSecondsRealtime(0.4f);
                customise.TestPreview(CosmeticCategory.Table, -1);
            }
            Application.Quit();
        }

        // Testing only (-palace-wintiles <dir> <tab> <pages>): a Customise tab a screen at a time, while its tiles play and once they've settled, and its speed.
        private IEnumerator WinTileShots()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-palace-wintiles");
            string dir = args[at + 1];
            var tab = (CosmeticCategory)Enum.Parse(typeof(CosmeticCategory), args[at + 2]);
            int pages = int.Parse(args[at + 3]);
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Show(customisePanel);
            customise.TestShow(tab, 1f);
            for (int page = 0; page < pages; page++)
            {
                customise.TestScrollShop(1f - page / Mathf.Max(1f, pages - 1f));
                float start = Time.realtimeSinceStartup, last = start, worst = 0f;
                int frames = 0;
                foreach (float until in new[] { 0.9f, 1.9f, 3.2f, 5f })
                {
                    for (; Time.realtimeSinceStartup - start < until; frames++)
                    {
                        yield return null;
                        worst = Mathf.Max(worst, Time.realtimeSinceStartup - last);
                        last = Time.realtimeSinceStartup;
                    }
                    TestShots.Capture(Path.Combine(dir, tab + "_" + page + "_" + until.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ".png"));
                }
                yield return new WaitForSecondsRealtime(0.1f); // the picture is taken at the end of the frame
                Debug.Log("[WinTiles] " + tab + " page " + page + ": " + Mathf.RoundToInt(frames / 5f) + " fps, worst frame " + Mathf.RoundToInt(worst * 1000f) + " ms");
            }
            Application.Quit();
        }

        // Testing only (-palace-previewtimes <category> [part/parts] [look seconds]): how long each big preview holds the game up.
        private IEnumerator PreviewTimes()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-palace-previewtimes");
            var cat = (CosmeticCategory)Enum.Parse(typeof(CosmeticCategory), args[at + 1]);
            string[] part = args[at + 2].Split((char)47);
            float look = float.Parse(args[at + 3], System.Globalization.CultureInfo.InvariantCulture);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if (popup != null) ClosePopup();
            Show(customisePanel);
            var items = CosmeticLibrary.Instance.Items(cat).Where(x => cat != CosmeticCategory.Table || LiveTables.IsLive(x)).ToList();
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
            var keys = new List<string> { "palace.coins", "palace.sig", "palace.ui.k2", "palace.ui.k3" };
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

            var keys = new List<string> { "palace.coins", "palace.sig", "palace.ui.k2", "palace.ui.k3", "palace.ads.spgames", "palace.ads.shownat",
                "palace.ads." + DateTime.UtcNow.ToString("yyyyMMdd") };
            foreach (var p in ShopCatalog.Products) keys.Add("palace.iap.owned." + p.Id);
            var saved = new Dictionary<string, (bool has, int i, string s)>();
            foreach (string k in keys) saved[k] = (PlayerPrefs.HasKey(k), PlayerPrefs.GetInt(k, int.MinValue), PlayerPrefs.GetString(k, null));
            foreach (var p in ShopCatalog.Products) PlayerPrefs.DeleteKey("palace.iap.owned." + p.Id); // start as a new player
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
            Check(Shop.Grant("palace.removeads", Tx()) && Shop.HasAdFree, "Remove Ads is owned once bought");
            InterstitialAds.SinglePlayerGameFinished();
            InterstitialAds.SinglePlayerGameFinished();
            Check(!InterstitialAds.Due, "with Remove Ads, no after-match ads are due");
            int beforeBonus = Cosmetics.Coins;
            bool instant = false;
            RewardedAds.Claim(ok => instant = ok);
            Check(instant && Cosmetics.Coins == beforeBonus + RewardedAds.Reward, $"with Remove Ads, the bonus is instant: +{RewardedAds.Reward} coins with no ad");
            Shop.Buy(ShopCatalog.Find("palace.removeads"));
            Check(Shop.HasAdFree, "buying Remove Ads again is refused politely (already owned), nothing charged twice");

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
            string[] args = Environment.GetCommandLineArgs();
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
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-palace-firstrun");
            string dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "firstrunshots";
            Directory.CreateDirectory(dir);

            for (float t = 0f; t < 10f && popup == null; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[FirstRun] 1 ads question shown=" + (popup != null) + " menuReady=" + menuReady + " mainVisible=" + mainPanel.activeSelf);
            TestShots.Capture(Path.Combine(dir, "1_ads_question.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            PressButton(root.parent, Loc.T("No thanks"));

            yield return new WaitForSecondsRealtime(5f);
            Debug.Log("[FirstRun] 2 story popupOpen=" + (popup != null) + " menuReady=" + menuReady + " mainVisible=" + mainPanel.activeSelf);
            TestShots.Capture(Path.Combine(dir, "2_story.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            PressButton(root.parent, Loc.T("Skip"));

            for (float t = 0f; t < 10f && !menuReady; t += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            Debug.Log("[FirstRun] 3 menu menuReady=" + menuReady + " dailyCanClaim=" + DailyRewards.CanClaim + " monthlyCanClaim=" + MonthlyRewards.CanClaim
                      + " popupOpen=" + (popup != null));
            TestShots.Capture(Path.Combine(dir, "3_menu_after_story.png"));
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
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-palace-liveshots");
            string dir = i + 1 < args.Length ? args[i + 1] : "liveshots";
            Directory.CreateDirectory(dir);
            while (!mainPanel.activeSelf) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);
            if (popup != null) ClosePopup();
            Show(customisePanel);
            customise.TestIdFilter = LiveTables.IdPrefix;
            customise.TestShow(CosmeticCategory.Table, 1f);
            yield return new WaitForSecondsRealtime(1.2f);
            TestShots.Capture(Path.Combine(dir, "live_tables.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            foreach (var set in LiveTables.All)
            {
                customise.TestPreviewId(CosmeticCategory.Table, set.Id);
                for (int shot = 0; shot < 2; shot++)
                {
                    yield return new WaitForSecondsRealtime(shot == 0 ? 1f : 0.8f);
                    TestShots.Capture(Path.Combine(dir, "big_" + set.key + "_" + shot + ".png"));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                customise.TestPreview(CosmeticCategory.Table, -1);
            }
            customise.TestIdFilter = null;
            // Prices: nothing without the PREMIUM tag may cost more than 15,000 coins (tables 11,000).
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
            string[] args = Environment.GetCommandLineArgs();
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
            GameLaunch.Wave = false;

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
                bool covered = front != null && front.name != "Button Exit";
                GoBack();
                yield return wait;
                front = BackKey.InFront(root.parent);
                Check("back closes " + s.name, covered && mainPanel.activeSelf && popup == null && front != null && front.name == "Button Exit");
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
            string[] args = Environment.GetCommandLineArgs();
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
            string[] args = Environment.GetCommandLineArgs();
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

        private void DrawPrize(CosmeticItem item, Transform tile) => customise.DrawFor(item, tile, null);

        // Testing only (-palace-spinall folder): a full bank of spins used at once, and the coins, XP and items checked against the cards.
        // Testing only (-palace-buytest <dir>): the question before buying, going back, and buying. Also friend requests, coming in and going out. Everything is put back.
        private IEnumerator BuyTest()
        {
            string[] args = Environment.GetCommandLineArgs();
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
                if (item == null) // this save owns them all: the picture only
                {
                    customise.TestAskBuy(lib.Items(c).Last(i => i.price > 0));
                    yield return Shot("buy_" + c, 1.4f);
                    customise.TestClosePreview();
                    continue;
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
                PlayerPrefs.DeleteKey("palace.own." + item.id);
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
            string[] args = Environment.GetCommandLineArgs();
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
            string[] args = Environment.GetCommandLineArgs();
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
                if (item is TableSkin) ok &= felt.sprite == tableTheme.CurrentTable;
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
        private IEnumerator WorldShots()
        {
            string[] args = Environment.GetCommandLineArgs();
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
            string[] args = Environment.GetCommandLineArgs();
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
            string[] args = Environment.GetCommandLineArgs();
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
            string[] args = Environment.GetCommandLineArgs();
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
    }
}
