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
    // The splash screen and main menu, and the screens they open.
    public partial class MainMenuController : MonoBehaviour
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
        private TextMeshProUGUI badgeLevel, badgeStreak, badgeNew;
        private Image badgeFill;
        private GameObject popup;
        private readonly List<Transform> mainButtons = new List<Transform>();

        private void OpenProgress()
        {
            Show(progressPanel);
            progressMenu.Open();
        }

        private Button playButton, wheelButton;
        private SpinAround wheelSpin;
        private RawImage wheelFace;
        private TextMeshProUGUI wheelCount, wheelWait, gamesInfo;
        private RectTransform wheelHub;
        private GameObject wheelGlow; // a gold light behind the wheel while spins are waiting

        private void RefreshWheel()
        {
            if (this == null || wheelCount == null) return;
            int spins = TestArgs.Has("-palace-nospins") ? 0 : PrizeWheel.SpinsAvailable;
            wheelGlow.SetActive(spins > 0);
            wheelSpin.Speed = spins > 0 ? 32f : 10f;
            wheelFace.texture = PrizeWheelPanel.IconTexture(); // a new wheel after every spin
            // The spins you have sit in the middle of the wheel.
            wheelCount.text = spins > 0 ? spins.ToString() : "";
            wheelHub.sizeDelta = Vector2.one * (spins > 0 ? 66f : 38f);
            wheelWait.text = spins > 0 ? Loc.T("Ready to spin") : Loc.F("Free in {0}", PrizeWheel.Describe(PrizeWheel.UntilFreeSpin));
            wheelWait.color = spins > 0 ? UIKit.Gold : UIKit.Muted;
        }

        private IEnumerator WheelClock()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(20f);
                RefreshWheel();
                RefreshDaily(); // a card may have finished its 8 hours
            }
        }

        private void RefreshBadges()
        {
            if (this == null || badgeLevel == null) return;
            int level = Progress.LevelFor(Progress.TotalXp, out int into, out int needed);
            badgeLevel.text = Loc.F("Level {0}", level);
            badgeStreak.text = Loc.F("Day streak: {0}", Progress.DayStreak) + (Progress.StreakPercent > 0 ? "  " + Loc.F("(+{0}% coins)", Progress.StreakPercent) : "");
            var rt = badgeFill.rectTransform;
            rt.sizeDelta = new Vector2(Mathf.Max(12f, BarWide * into / needed), rt.sizeDelta.y); // (12 = the smallest the rounded bar can draw)
            badgeFill.enabled = into > 0; // 0 XP into a level shows an empty bar, not a stub
            int left = Progress.NewToSee; // new since Progress was last opened (fresh challenges, new achievements)
            badgeNew.text = left > 0 ? Loc.F("{0} new", left) : Loc.T("Progress");
            badgeNew.color = left > 0 ? UIKit.Gold : UIKit.Muted;
            RefreshDaily();
            RefreshCorners();
        }
        // main menu corners and picture

        private TextMeshProUGUI shopInfo, friendsInfo, menuAvatarInitial;
        private Image menuAvatarPic, menuAvatarFrame;

        // A button pinned to a screen corner. With an icon, its label is nudged right to leave room.
        private static Button CornerButton(Transform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick, bool icon = true)
        {
            var b = UIKit.Button(parent, text, size, Vector2.zero, onClick, false, 26f);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            if (icon) b.GetComponentInChildren<TextMeshProUGUI>().rectTransform.anchoredPosition = new Vector2(30f, 0f);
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
            if (label != null) label.rectTransform.anchoredPosition = new Vector2(40f, 13f);
            var sub = UIKit.Label(button, "", 21f, new Vector2(((RectTransform)button).sizeDelta.x - 118f, 28f), new Vector2(40f, -21f),
                TextAlignmentOptions.Center, UIKit.Text, false);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            sub.enableAutoSizing = true;
            sub.fontSizeMin = 15f;
            sub.fontSizeMax = 21f;
            return sub;
        }

        private void RefreshCorners()
        {
            if (this == null || friendsInfo == null) return;
            int off = DailyShop.BiggestOff;
            shopInfo.text = off > 0 ? Loc.F("Up to {0}% off today", off) : Loc.T("Make it yours");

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

        // Android's back button or Esc: closes one screen at a time, and asks before leaving the game.
        private void GoBack()
        {
            if (BackKey.Typing) return;
            if (popup != null)
            {
                if (popupCanClose) ClosePopup(); // a question that needs an answer stays
                return;
            }
            var button = BackKey.InFront(root.parent);
            if (button != null) button.onClick.Invoke();
            else if (CanQuit && MenuInFront) Popup(Loc.T("Leave Shedhead?"), Loc.T("Your coins and progress are saved."), "Exit", Quit, "Stay", null);
        }

        private static bool CanQuit => Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.WebGLPlayer;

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
            MysteryCards.Changed -= RefreshDaily;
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
            TestSetup();
            UIKit.Init(tableTheme);
            FitScreen.SuitSprites = new[] { cardTheme.spades, cardTheme.hearts, cardTheme.diamonds, cardTheme.clubs };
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

            // The first visit each day moves the streak on and opens the daily rewards.
            bool automated = false;
            CheckTestRun(ref automated);
            bool backFromGame = GameLaunch.SplashShown;
            if (!automated)
            {
                // In order: ads question, story (first launch), then the menu with sign-in.
                Progress.CheckIn();
                if (SeasonalEvents.Active != null) StartCoroutine(AnnounceEventWhenReady());
                askContinue = !backFromGame && SavedMatch.Exists;
                StartCoroutine(StartupPopups(backFromGame));
                StartCoroutine(UpdateCheck.Look());
            }
            DailyRewards.Changed += RefreshDaily;
            MonthlyRewards.Changed += RefreshDaily;
            StreakReminder.Refresh(GameSettings.StreakReminders); // moves tomorrow's reminder along, so it never nags after you've played

            if (!GameLaunch.SplashShown && !TestArgs.Has("-palace-net")) StartCoroutine(Splash()); // network tests go straight to the room
            else
            {
                menuReady = true;
                if (!string.IsNullOrEmpty(GameLaunch.MenuMessage)) OpenMultiplayer(GameLaunch.MenuMessage); // e.g. "The host left"
                else if (GameLaunch.ReopenSettingsTab >= 0) Show(settingsPanel); // back after a language / text size change
                else Show(mainPanel);
            }
            GameLaunch.ReopenSettingsTab = -1;
            GameLaunch.MenuMessage = null;

            StartTests();
        }

        // Filled in by MainMenuController.Tests.cs, which isn't in phone releases.
        partial void TestSetup();
        partial void CheckTestRun(ref bool yes);
        partial void StartTests();

        private void Show(GameObject panel)
        {
            foreach (var p in new[] { mainPanel, singlePanel, multiPanel, howPanel, settingsPanel, creditsPanel, customisePanel, progressPanel })
                p.SetActive(p == panel);
            if (panel == singlePanel) RefreshContinue();
            if (panel == progressPanel) Progress.MarkSeen(); // nothing's new once you've looked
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

        private bool menuReady;
        private static bool FirstRunTest => TestArgs.Has("-palace-firstrun");

        // The start-up pop-ups, one after another, once the splash has finished.
        private IEnumerator StartupPopups(bool backFromGame)
        {
            while (!menuReady) yield return null;
            if (AdConsent.NeedsAsking) // the splash asks first; this only covers starts without the splash
            {
                yield return new WaitForSecondsRealtime(0.3f);
                AskAdConsent();
                while (popup != null) yield return null;
            }

            // Only for players the quiet sign-in missed, so give that a moment to finish.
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

        // Nothing is open over the main menu.
        private bool MenuInFront => popup == null && mainPanel.activeSelf && BackKey.CanBeTapped(playButton);

        // ...and the start-up pop-ups have finished.
        private bool MenuIsClear => startupDone && menuReady && !ItemReveal.HasPending && !Net.NetSession.Active && MenuInFront;

        // "Later" asks again tomorrow; a version too old to carry on with has no Later.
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

        // Asked once, for players the quiet sign-in missed (see CloudProgress).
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

        // A new seasonal event: a chime, a buzz and a bouncing star, once per event per year.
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

        // The daily rewards calendar. From day 2 it offers a reminder, once.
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

        // What each daily thing on the menu says. Gold when there's something to do.
        private void RefreshDaily()
        {
            if (this == null || gamesInfo == null) return;
            int games = DailyGames.Waiting;
            Say(gamesInfo, games > 0, games > 0 ? Loc.F("{0} left to play", games) : Loc.T("New ones tomorrow"));

            bool reward = DailyRewards.CanClaim || MonthlyRewards.CanClaim;
            rewardMedal.Say(reward, reward ? Loc.T("Ready to collect") : Loc.T("Collected"));

            Sprite back = Cosmetics.Back != null ? Cosmetics.Back.Back : null;
            foreach (var card in mysteryBacks) card.sprite = back != null ? back : ShopIcons.Get(2);
            int turn = MysteryCards.ReadyCount, picks = MysteryCards.Picks;
            mysteryMedal.Say(turn + picks > 0, turn > 0 ? Loc.F("{0} to turn over", turn) : picks > 0 ? Loc.F("{0} to place", picks) : NextMysteryCard());
            RefreshChallenge();
        }

        private static void Say(TextMeshProUGUI line, bool ready, string text)
        {
            line.text = text;
            line.color = ready ? UIKit.Gold : UIKit.Muted;
        }

        private static string NextMysteryCard()
        {
            TimeSpan? next = null;
            for (int i = 0; i < MysteryCards.MaxSlots; i++)
                if (MysteryCards.IsFilled(i) && (next == null || MysteryCards.TimeLeft(i) < next)) next = MysteryCards.TimeLeft(i);
            return next == null ? Loc.T("Play to earn one") : Loc.F("Ready in {0}", PrizeWheel.Describe(next.Value));
        }

        // Today's challenge: the one you're closest to finishing.
        private void RefreshChallenge()
        {
            var all = Progress.Dailies;
            int done = 0, pick = -1;
            float furthest = -1f;
            for (int i = 0; i < all.Length; i++)
            {
                if (Progress.DailyDone(i)) { done++; continue; }
                float part = Progress.DailyProgress(i) / (float)all[i].Target;
                if (part > furthest) { furthest = part; pick = i; }
            }
            challengeTitle.text = Loc.T("Today's challenges") + "  ·  " + Loc.F("{0} of {1} done", done, all.Length);
            bool left = pick >= 0;
            challengeText.text = left ? Loc.T(all[pick].Text) : Loc.T("All done! New ones tomorrow.");
            challengePrize.text = left ? Loc.F("+{0} coins", all[pick].Coins) : "";
            challengeCount.text = left ? Progress.DailyProgress(pick) + "/" + all[pick].Target : "";
            float share = left ? Mathf.Clamp01(furthest) : 1f;
            challengeFill.enabled = share > 0f;
            challengeFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, ChallengeBar * share), 10f);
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

            // The logo pops in with a little bounce, with the name under it.
            bool hasLogo = Logo != null;
            var mark = UIBuild.Image("Logo", layer, Logo, hasLogo ? Color.white : Color.clear, new Vector2(440f, 440f), new Vector2(0f, 120f));
            mark.preserveAspect = true;
            var nameText = UIBuild.Text("Title", mark.transform, "SHEDHEAD", hasLogo ? 112f : 150f, UIKit.Gold, new Vector2(1200f, 160f),
                new Vector2(0f, hasLogo ? -310f : 0f), TextAlignmentOptions.Center, UIKit.Font, true);
            nameText.characterSpacing = 14f;
            nameText.outlineWidth = 0.18f;
            nameText.outlineColor = new Color32(0, 0, 0, 200);
            var sub = UIBuild.Text("Subtitle", layer, Tagline, 34f, UIKit.Muted, new Vector2(1200f, 60f),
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

            bool automated = TestArgs.Any && !FirstRunTest;

            // First launch on a phone: the personalised-ads question comes before the story.
            if (AdConsent.NeedsAsking && !automated)
            {
                yield return new WaitForSecondsRealtime(0.2f);
                AskAdConsent();
                while (popup != null) yield return null;
                yield return new WaitForSecondsRealtime(0.3f);
            }

            // Then the story behind the game (replayable from Credits > Our story).
            if ((!GameSettings.IntroSeen || FirstRunTest) && !automated)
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

        private const string Tagline = "BURN THE PILE. DON'T BE THE SHEDHEAD.";

        private void BuildMain()
        {
            mainPanel = UIBuild.Rect("Main", root, Vector2.zero, Vector2.zero).gameObject;
            FitScreen.Cover((RectTransform)mainPanel.transform); // the whole screen, so the corner buttons sit in the real corners
            Transform p = mainPanel.transform;
            Transform tl = Corner(p, 0f, 1f), tr = Corner(p, 1f, 1f), bl = Corner(p, 0f, 0f), br = Corner(p, 1f, 0f);
            // Squarer screens have less room, so the corners and the title are smaller.
            bool narrow = FitScreen.Area.x < 2150f, tight = narrow && FitScreen.Area.y < 1250f;
            if (tight) tl.localScale = tr.localScale = Vector3.one * 1.04f;

            var halo = UIBuild.Image("Halo", p, FxSprites.Dot, new Color(1f, 0.78f, 0.35f, 0.13f), new Vector2(1300f, 420f), new Vector2(0f, 410f)); // a soft glow behind the title
            halo.raycastTarget = false;
            var title = UIKit.Label(p, "SHEDHEAD", tight ? 96f : 122f, new Vector2(tight ? 860f : 1100f, 190f), new Vector2(tight ? 40f : 0f, 420f), TextAlignmentOptions.Center, UIKit.Gold, true);
            title.characterSpacing = 16f;
            title.outlineWidth = 0.12f;
            title.outlineColor = new Color32(0, 0, 0, 180);
            title.gameObject.AddComponent<Bob>().Height = 7f;
            var sub = UIKit.Label(p, Tagline, 26f, new Vector2(1100f, 44f), new Vector2(0f, 322f), TextAlignmentOptions.Center, UIKit.Muted, true);
            sub.characterSpacing = 4f;

            float fan = tight ? -205f : -110f; // clear of the round buttons above
            BuildFan(p, new Vector2(-630f, fan), new[] { new Card(0, Rank.Queen, Suit.Hearts), new Card(1, Rank.King, Suit.Clubs) }, -1f);
            BuildFan(p, new Vector2(630f, fan), new[] { new Card(2, Rank.Seven, Suit.Spades), new Card(3, Rank.Eight, Suit.Diamonds) }, 1f);

            // The two ways to play, then the games of the day and the shop.
            playButton = UIKit.Button(p, "Single Player", new Vector2(760f, 132f), new Vector2(0f, 206f), OpenSinglePlayer, true, 54f);
            MenuFx.Shine(playButton);
            UIKit.Button(p, "Multiplayer", new Vector2(760f, 112f), new Vector2(0f, 70f), () => OfferTutorial(() => OpenMultiplayer()), false, 46f);
            var half = new Vector2(373f, 112f);
            IconButton(p, "Daily games", ShopIcons.Get(1), half, new Vector2(-193.5f, -56f), 31f, () => DailyGamesPanel.Open(root, cardTheme), out gamesInfo);
            var shop = IconButton(p, "Shop & Customise", ShopIcons.Get(10), half, new Vector2(193.5f, -56f), 27f, OpenShopFromMenu, out shopInfo);
            ShopGlow.On(shop);
            shopInfo.color = new Color(1f, 0.93f, 0.70f);
            BuildChallenge(p, new Vector2(0f, -192f));

            // Round buttons down the sides: rewards and the event on the left, the wheel and mystery cards on the right.
            rewardMedal = new Medal(tl, Side, Upper, "Daily rewards", OpenDailyRewards);
            rewardMedal.Picture(DailyArt.Gift, Color.white, 96f, new Vector2(0f, 2f));
            if (SeasonalEvents.Active is SeasonalEvents.SeasonEvent ev)
            {
                var medal = new Medal(tl, Side, Lower, ev.Name, () => SeasonalEventPanel.Open(root));
                medal.Picture(DailyArt.Star, Color.Lerp(ev.Accent, Color.white, 0.2f), 98f, Vector2.zero);
                int days = Math.Max(1, (int)Math.Ceiling(SeasonalEvents.TimeLeft(ev).TotalDays));
                medal.Say(false, days == 1 ? Loc.T("Last day!") : Loc.F("{0} days left", days));
                eventButton = medal.Button.transform;
            }
            mysteryMedal = new Medal(tr, -Side, Lower, "Mystery cards", () => MysteryCardsPanel.Open(root, cardTheme));
            for (int i = 0; i < 2; i++) mysteryBacks[i] = mysteryMedal.Picture(null, Color.white, 88f, new Vector2(i * 26f - 13f, 0f), 10f - i * 20f);
            BuildTip(p, narrow);

            DailyGames.Changed += RefreshDaily;
            WaveRun.Changed += RefreshDaily;
            MysteryCards.Changed += RefreshDaily;
            RefreshDaily();

            // Top left: your picture, level and day streak. Tap it for Progress.
            var badge = ShopLook.Box("Profile", tl, ShopLook.PlateColour, new Vector2(452f, 116f), Vector2.zero, 34f);
            badge.raycastTarget = true;
            var brt = badge.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(242f, -76f);
            badge.gameObject.AddComponent<ButtonBounce>();
            badge.gameObject.AddComponent<Button>().onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); OpenProgress(); });
            badgeLevel = UIKit.Label(badge.transform, "", 31f, new Vector2(190f, 42f), new Vector2(-3f, 29f), TextAlignmentOptions.Left, UIKit.Gold, true);
            badgeNew = UIKit.Label(badge.transform, "", 22f, new Vector2(120f, 34f), new Vector2(122f, 28f), TextAlignmentOptions.Right, UIKit.Muted, true);
            var chevron = UIBuild.Image("More", badge.transform, FxSprites.Chevron, UIKit.Muted, new Vector2(22f, 22f), new Vector2(200f, 28f));
            chevron.raycastTarget = false;
            var barBg = ShopLook.Box("XpBar", badge.transform, new Color(0f, 0f, 0f, 0.55f), new Vector2(BarWide + 6f, 18f), new Vector2(BarWide * 0.5f - 95f, -3f), 9f);
            badgeFill = ShopLook.Box("Fill", barBg.transform, UIKit.Gold, new Vector2(BarWide, 12f), Vector2.zero, 6f);
            var frt = badgeFill.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(3f, 0f);
            badgeStreak = UIKit.Label(badge.transform, "", 22f, new Vector2(330f, 32f), new Vector2(67f, -33f), TextAlignmentOptions.Left, UIKit.Muted);

            var picture = UIBuild.Image("MyPicture", badge.transform, UIKit.CircleSprite, new Color(0.3f, 0.22f, 0.14f), new Vector2(82f, 82f), new Vector2(-162f, 0f));
            menuAvatarPic = UIBuild.Image("Picture", picture.transform, null, Color.white, new Vector2(82f, 82f), Vector2.zero);
            menuAvatarInitial = UIKit.Label(picture.transform, "", 40f, new Vector2(82f, 82f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Text, true);
            menuAvatarFrame = UIBuild.Image("Frame", picture.transform, null, Color.white, Vector2.one * (82f / AvatarFrames.Inner * 1.04f), Vector2.zero);

            coinsLabel = UIKit.Label(tr, "", 34f, new Vector2(400f, 50f), new Vector2(0f, 0f), TextAlignmentOptions.Right, UIKit.Gold, true);
            var crt = coinsLabel.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-230f, -50f);
            coinsLabel.text = Loc.F("{0} coins", Cosmetics.Coins);
            CoinBling.Dress(coinsLabel);

            // The prize wheel under the coins. It turns faster when a spin is waiting.
            const float wheelSize = 134f;
            var wheelHit = UIBuild.Image("Prize wheel", tr, UIKit.CircleSprite, new Color(0f, 0f, 0f, 0.35f), new Vector2(wheelSize + 12f, wheelSize + 12f), Vector2.zero);
            wheelHit.raycastTarget = true;
            var wrt = wheelHit.rectTransform;
            wrt.anchorMin = wrt.anchorMax = new Vector2(1f, 1f);
            wrt.anchoredPosition = new Vector2(-Side, Upper);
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
            var hub = UIBuild.Image("Hub", wrt, UIKit.CircleSprite, UIKit.Gold, Vector2.one * 66f, Vector2.zero);
            hub.raycastTarget = false;
            wheelHub = hub.rectTransform;
            wheelCount = UIBuild.Text("Spins", hub.transform, "", 42f, UIKit.Ink, new Vector2(66f, 66f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            var wpointer = UIBuild.Image("Pointer", wrt, FxSprites.Chevron, UIKit.Gold, new Vector2(40f, 40f), new Vector2(0f, wheelSize * 0.5f + 6f));
            wpointer.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            wpointer.raycastTarget = false;
            var glow = UIBuild.Image("SpinGlow", wrt, FxSprites.Dot, new Color(1f, 0.78f, 0.25f, 0.4f), Vector2.one * wheelSize * 1.6f, Vector2.zero);
            glow.raycastTarget = false;
            glow.transform.SetAsFirstSibling();
            wheelGlow = glow.gameObject;
            wheelWait = Medal.Names(wrt, "Prize wheel");
            PrizeWheel.Changed += RefreshWheel;
            RefreshWheel();
            StartCoroutine(WheelClock());

            CornerButton(bl, "Settings", Vector2.zero, new Vector2(120f, 62f), new Vector2(190f, 76f), () => Show(settingsPanel), false);
            CornerButton(bl, "How to Play", Vector2.zero, new Vector2(330f, 62f), new Vector2(210f, 76f), () => Show(howPanel), false);

            var friends = CornerButton(br, "Friends", new Vector2(1f, 0f), new Vector2(-195f, 70f), new Vector2(340f, 92f), OpenFriendsFromMenu);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.55f, 0.75f, 0.95f), new Vector2(-128f, 6f), 26f);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.55f, 0.75f, 0.95f), new Vector2(-128f, -18f), 40f, 0.55f);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.95f, 0.8f, 0.5f), new Vector2(-108f, 2f), 26f);
            CornerIcon(friends.transform, UIKit.CircleSprite, new Color(0.95f, 0.8f, 0.5f), new Vector2(-108f, -22f), 40f, 0.55f);
            friendsInfo = CornerSubtitle(friends.transform);
            RefreshCorners();

            // The menu buttons pop in one after another each time the main menu appears.
            mainButtons.Clear();
            foreach (Transform child in p) if (child.GetComponent<Button>() != null && child.GetComponent<Bob>() == null) mainButtons.Add(child);
            foreach (Transform corner in new[] { tl, tr, bl, br })
                foreach (Transform child in corner) if (child.GetComponent<Button>() != null) mainButtons.Add(child);
            MenuFx.Attach(root, p, title.rectTransform, coinsLabel);
        }

        private const float BarWide = 298f, ChallengeBar = 610f;
        private const float Side = 132f, Upper = -218f, Lower = -434f; // where the round buttons sit in their corners

        private Medal rewardMedal, mysteryMedal;
        private readonly Image[] mysteryBacks = new Image[2]; // your own card back
        private TextMeshProUGUI challengeTitle, challengeText, challengePrize, challengeCount;
        private Image challengeFill;

        // A round button at the side of the menu, with its name and a line of news underneath.
        private sealed class Medal
        {
            public readonly Button Button;
            private readonly Image ring;
            private readonly TextMeshProUGUI news;

            public Medal(Transform corner, float x, float y, string name, Action open)
            {
                ring = UIBuild.Image("Button " + name, corner, UIKit.CircleSprite, UIKit.Muted, Vector2.one * 146f, new Vector2(x, y));
                ring.raycastTarget = true;
                UIBuild.Image("Disc", ring.transform, UIKit.CircleSprite, ShopLook.StageColour, Vector2.one * 136f, Vector2.zero);
                UIBuild.Image("Light", ring.transform, FxSprites.Dot, ShopLook.GlowColour, Vector2.one * 134f, Vector2.zero);
                Button = ring.gameObject.AddComponent<Button>();
                ring.gameObject.AddComponent<ButtonBounce>();
                Button.onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); open(); });
                news = Names(ring.transform, name);
            }

            public Image Picture(Sprite art, Color tint, float size, Vector2 at, float turn = 0f)
            {
                var img = UIBuild.Image("Picture", ring.transform, art, tint, Vector2.one * size, at);
                img.preserveAspect = true;
                img.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn);
                return img;
            }

            public void Say(bool ready, string text)
            {
                MainMenuController.Say(news, ready, text);
                ring.color = ready ? UIKit.Gold : new Color(UIKit.Muted.r, UIKit.Muted.g, UIKit.Muted.b, 0.45f);
            }

            // The name and the line under it, which is handed back.
            public static TextMeshProUGUI Names(Transform round, string name)
            {
                var shade = ShopLook.Box("Shade", round, new Color(0f, 0f, 0f, 0.5f), new Vector2(200f, 58f), new Vector2(0f, -105f), 18f); // readable over pale tables too
                shade.rectTransform.sizeDelta = new Vector2(Mathf.Max(176f, Line(name, 24f, -92f, UIKit.Text, true).preferredWidth) + 26f, 58f);
                return Line("", 21f, -119f, UIKit.Muted, false);

                TextMeshProUGUI Line(string text, float font, float y, Color colour, bool bold)
                {
                    var label = UIKit.Label(round, text, font, new Vector2(236f, 30f), new Vector2(0f, y), TextAlignmentOptions.Center, colour, bold);
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.enableAutoSizing = true; // the longest wording has to fit beside the edge of the screen
                    label.fontSizeMin = 14f;
                    label.fontSizeMax = font;
                    return label;
                }
            }
        }

        // One line of today's challenges, under the buttons. Tap it for all three.
        private void BuildChallenge(Transform p, Vector2 at)
        {
            var card = ShopLook.Box("Challenge", p, ShopLook.PlateColour, new Vector2(760f, 132f), at, 28f);
            card.raycastTarget = true;
            card.gameObject.AddComponent<ButtonBounce>();
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => { AudioManager.Play(Sfx.Button, 0.7f); Show(progressPanel); progressMenu.OpenTab(0); });
            challengeTitle = UIKit.Label(card.transform, "", 21f, new Vector2(520f, 30f), new Vector2(-90f, 42f), TextAlignmentOptions.Left, UIKit.Muted, true);
            challengePrize = UIKit.Label(card.transform, "", 22f, new Vector2(180f, 30f), new Vector2(260f, 42f), TextAlignmentOptions.Right, UIKit.Gold, true);
            challengeText = UIKit.Label(card.transform, "", 27f, new Vector2(700f, 40f), new Vector2(0f, 6f), TextAlignmentOptions.Left, UIKit.Text, true);
            challengeText.textWrappingMode = TextWrappingModes.NoWrap;
            challengeText.enableAutoSizing = true;
            challengeText.fontSizeMin = 18f;
            challengeText.fontSizeMax = 27f;
            var track = ShopLook.Box("Track", card.transform, new Color(0f, 0f, 0f, 0.55f), new Vector2(ChallengeBar + 6f, 16f), new Vector2(-42f, -39f), 8f);
            challengeFill = ShopLook.Box("Fill", track.transform, UIKit.Gold, new Vector2(ChallengeBar, 10f), Vector2.zero, 5f);
            var rt = challengeFill.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(3f, 0f);
            challengeCount = UIKit.Label(card.transform, "", 22f, new Vector2(70f, 30f), new Vector2(315f, -39f), TextAlignmentOptions.Right, UIKit.Text, true);
        }

        // Today's tip in plain words along the bottom. Tap it for another.
        private static void BuildTip(Transform p, bool narrow)
        {
            var hit = UIBuild.Image("Tip", Corner(p, 0.5f, 0f), null, Color.clear, new Vector2(narrow ? 700f : 900f, 76f), new Vector2(30f, 62f));
            hit.raycastTarget = true;
            var tip = UIKit.Label(hit.transform, "", 24f, hit.rectTransform.sizeDelta, Vector2.zero, TextAlignmentOptions.Center, UIKit.Muted);
            tip.textWrappingMode = TextWrappingModes.Normal;
            void Write() => tip.text = "<color=#" + ColorUtility.ToHtmlStringRGB(UIKit.Gold) + "><b>" + Loc.T("Tip") + "</b></color>   " + DailyTip.Text;
            Write();
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Button, 0.7f);
                DailyTip.Next();
                Write();
            });
        }

        // A menu button with a picture, a name and a line underneath.
        private static Button IconButton(Transform parent, string name, Sprite icon, Vector2 size, Vector2 at, float font, Action onClick, out TextMeshProUGUI line)
        {
            var b = UIKit.Button(parent, name, size, at, onClick, false, font);
            const float room = 84f;
            var picture = UIBuild.Image("Icon", b.transform, icon, UIKit.Text, Vector2.one * 58f, new Vector2(-size.x * 0.5f + 54f, 3f));
            picture.raycastTarget = false;
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.sizeDelta = new Vector2(size.x - room - 34f, 52f);
            label.rectTransform.anchoredPosition = new Vector2(room * 0.5f - 7f, 20f);
            line = UIKit.Label(b.transform, "", 24f, new Vector2(size.x - room - 34f, 34f), new Vector2(room * 0.5f - 7f, -23f), TextAlignmentOptions.Left, UIKit.Muted, true);
            return b;
        }

        // A corner of the screen; everything in it is drawn a bit bigger.
        private static Transform Corner(Transform parent, float x, float y)
        {
            var rt = UIBuild.Rect("Corner", parent, Vector2.zero, Vector2.zero, new Vector2(x, y));
            rt.localScale = Vector3.one * 1.18f;
            return rt;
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
                rt.sizeDelta = new Vector2(Mathf.Max(12f, BarWide * Mathf.Lerp(from, to, 1f - (1f - t) * (1f - t))), rt.sizeDelta.y);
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
            if (LevelPlayAds.Supported || TestArgs.Has("-palace-alerts")) // (testing: the phone's layout)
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

        private void DrawPrize(CosmeticItem item, Transform tile) => customise.DrawFor(item, tile, null);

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

    }
}
