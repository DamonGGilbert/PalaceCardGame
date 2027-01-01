using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The main menu itself: the two ways to play in the middle, a character to one side and everything else in a quiet strip along the bottom.
    public partial class MainMenuController
    {
        private const string Tagline = "BURN THE PILE. DON'T BE THE SHEDHEAD.";
        private const float BarWide = 298f;

        private TextMeshProUGUI gamesInfo, shopInfo;
        private MenuDock.Item rewards, mystery, challenges, wheel, friendsItem;
        private Transform eventButton;
        private readonly Image[] mysteryBacks = new Image[2]; // your own card back
        private SpinAround wheelSpin;
        private RawImage wheelFace;
        private MenuHost host;

        private void BuildMain()
        {
            mainPanel = UIBuild.Rect("Main", root, Vector2.zero, Vector2.zero).gameObject;
            FitScreen.Cover((RectTransform)mainPanel.transform); // the whole screen, so the corners are the real corners
            Transform p = mainPanel.transform;
            Vector2 area = FitScreen.Area;

            // A character out on the grass, clear of the buttons whatever the screen's shape.
            host = MenuHost.Create(p, new Vector2(-628f - Mathf.Max(0f, area.x * 0.5f - 946f) * 0.45f, -378f), 606f);
            Transform tl = Corner(p, 0f, 1f), tr = Corner(p, 1f, 1f); // over Nettie's thread

            var halo = UIBuild.Image("Halo", p, FxSprites.Dot, new Color(0.10f, 0.02f, 0.20f, 0.45f), new Vector2(1250f, 420f), new Vector2(0f, 385f)); // settles the sky behind the title
            halo.raycastTarget = false;
            var title = UIKit.Label(p, "SHEDHEAD", area.x < 2150f && area.y < 1250f ? 98f : 126f, new Vector2(1100f, 190f), new Vector2(0f, 414f), TextAlignmentOptions.Center, UIKit.Gold, true);
            title.characterSpacing = 16f;
            UIBuild.Outline(title, 0.14f, new Color32(44, 12, 30, 230));
            title.gameObject.AddComponent<Bob>().Height = 5f;
            var sub = UIKit.Label(p, Tagline, 26f, new Vector2(1100f, 44f), new Vector2(0f, 318f), TextAlignmentOptions.Center, new Color(1f, 0.93f, 0.82f), true);
            sub.characterSpacing = 4f;

            const float wide = 676f;
            playButton = UIKit.Button(p, "Single Player", new Vector2(wide, 140f), new Vector2(0f, 192f), OpenSinglePlayer, true, 58f);
            MenuFx.Shine(playButton);
            UIKit.Button(p, "Multiplayer", new Vector2(wide, 118f), new Vector2(0f, 48f), () => OfferTutorial(() => OpenMultiplayer()), false, 48f);
            var half = new Vector2(wide * 0.5f - 7f, 112f);
            IconButton(p, "Daily games", EmojiArt.Get(Array.IndexOf(EmojiArt.Names, "Cards")), half, new Vector2(-wide * 0.25f - 3.5f, -82f), () => DailyGamesPanel.Open(root, cardTheme), out gamesInfo);
            var shop = IconButton(p, "Shop & Customise", GameArt.ShopBag, half, new Vector2(wide * 0.25f + 3.5f, -82f), OpenShopFromMenu, out shopInfo);
            ShopGlow.On(shop);
            shopInfo.color = new Color(1f, 0.93f, 0.70f);

            BuildDock(UIBuild.Rect("Foot", p, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f)), area.x);
            BuildProfile(tl);

            coinsLabel = UIKit.Label(tr, "", 34f, new Vector2(400f, 50f), new Vector2(0f, 0f), TextAlignmentOptions.Right, UIKit.Gold, true);
            var crt = coinsLabel.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
            crt.anchoredPosition = new Vector2(-230f, -50f);
            coinsLabel.text = Loc.F("{0} coins", Cosmetics.Coins);
            CoinBling.Dress(coinsLabel);

            DailyGames.Changed += RefreshDaily;
            WaveRun.Changed += RefreshDaily;
            MysteryCards.Changed += RefreshDaily;
            PrizeWheel.Changed += RefreshWheel;
            RefreshDaily();
            RefreshWheel();
            RefreshCorners();
            StartCoroutine(MenuClock());

            // The buttons pop in one after another each time the menu appears.
            mainButtons.Clear();
            foreach (Transform child in p) if (child.GetComponent<Button>() != null) mainButtons.Add(child);
            foreach (Transform child in tl) if (child.GetComponent<Button>() != null) mainButtons.Add(child);
            MenuFx.Attach(root, title.rectTransform, coinsLabel);
        }

        private void BuildDock(Transform foot, float room)
        {
            var ev = SeasonalEvents.Active;
            var dock = new MenuDock(foot, ev != null ? 8 : 7, room);
            rewards = dock.Add("Daily rewards", GameArt.Gift, OpenDailyRewards);
            if (ev != null)
            {
                var star = dock.Add(ev.Name, EmojiArt.Get(Array.IndexOf(EmojiArt.Names, "Star")), () => SeasonalEventPanel.Open(root));
                eventButton = star.Button.transform;
            }

            wheel = dock.Add("Prize wheel", null, () => PrizeWheelPanel.Open(root, DrawPrize));
            var face = UIBuild.Rect("Face", wheel.Picture, Vector2.one * 78f, Vector2.zero);
            wheelFace = face.gameObject.AddComponent<RawImage>();
            wheelFace.raycastTarget = false;
            wheelSpin = face.gameObject.AddComponent<SpinAround>();
            UIBuild.Image("Hub", wheel.Picture, UIKit.CircleSprite, UIKit.Gold, Vector2.one * 20f, Vector2.zero);

            mystery = dock.Add("Mystery cards", null, () => MysteryCardsPanel.Open(root, cardTheme));
            for (int i = 0; i < 2; i++)
            {
                mysteryBacks[i] = UIBuild.Image("Back", mystery.Picture, null, Color.white, new Vector2(50f, 70f), new Vector2(i * 24f - 12f, 0f));
                mysteryBacks[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 10f - i * 20f);
            }

            challenges = dock.Add("Challenges", GameArt.Tasks, () => { Show(progressPanel); progressMenu.OpenTab(0); });
            friendsItem = dock.Add("Friends", null, OpenFriendsFromMenu);
            string[] pals = { "Toastie", "Pip" };
            for (int i = 0; i < 2; i++) UIBuild.Image("Pal", friendsItem.Picture, CharacterArt.Face(pals[i], Mood.Happy), Color.white, Vector2.one * 72f, new Vector2(i * 42f - 21f, 2f - i * 4f));
            dock.Add("How to Play", GameArt.Book, () => Show(howPanel));
            dock.Add("Settings", GameArt.Cog, () => Show(settingsPanel));
        }

        // Top left: your picture, level and day streak. Tap it for Progress.
        private void BuildProfile(Transform corner)
        {
            var badge = ShopLook.Box("Profile", corner, ShopLook.PlateColour, new Vector2(452f, 116f), Vector2.zero, 34f);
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
        }

        // A button with a picture, a name and a line of news underneath.
        private static Button IconButton(Transform parent, string name, Sprite icon, Vector2 size, Vector2 at, Action onClick, out TextMeshProUGUI line)
        {
            var b = UIKit.Button(parent, name, size, at, onClick, false, 30f);
            const float room = 86f;
            UIBuild.Image("Icon", b.transform, icon, Color.white, Vector2.one * 76f, new Vector2(-size.x * 0.5f + 48f, 4f)).raycastTarget = false;
            var label = b.GetComponentInChildren<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.Left;
            label.rectTransform.sizeDelta = new Vector2(size.x - room - 30f, 44f);
            label.rectTransform.anchoredPosition = new Vector2(room * 0.5f - 8f, 21f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 30f;
            line = UIKit.Label(b.transform, "", 23f, new Vector2(size.x - room - 30f, 34f), new Vector2(room * 0.5f - 8f, -19f), TextAlignmentOptions.Left, UIKit.Muted, true);
            return b;
        }

        // A corner of the screen; everything in it is drawn a bit bigger.
        private static Transform Corner(Transform parent, float x, float y)
        {
            var rt = UIBuild.Rect("Corner", parent, Vector2.zero, Vector2.zero, new Vector2(x, y));
            rt.localScale = Vector3.one * 1.1f;
            return rt;
        }

        // What's waiting today. Gold when there's something to do.
        private void RefreshDaily()
        {
            if (this == null || gamesInfo == null) return;
            int games = DailyGames.Waiting;
            gamesInfo.text = games > 0 ? Loc.F("{0} left to play", games) : Loc.T("New ones tomorrow");
            gamesInfo.color = games > 0 ? UIKit.Gold : UIKit.Muted;

            rewards.Say(DailyRewards.CanClaim || MonthlyRewards.CanClaim);
            foreach (var card in mysteryBacks) Cosmetics.Back?.ShowOn(card);
            int cards = MysteryCards.ReadyCount > 0 ? MysteryCards.ReadyCount : MysteryCards.Picks;
            mystery.Say(cards > 0, cards);

            int done = 0, all = Progress.Dailies.Length;
            for (int i = 0; i < all; i++) if (Progress.DailyDone(i)) done++;
            challenges.Say(false, 0, Loc.T("Challenges") + "  " + done + "/" + all);
        }

        private void RefreshWheel()
        {
            if (this == null || wheelFace == null) return;
            int spins = TestArgs.Has("-palace-nospins") ? 0 : PrizeWheel.SpinsAvailable;
            wheel.Say(spins > 0, spins);
            wheelSpin.Speed = spins > 0 ? 24f : 0f;
            wheelFace.texture = PrizeWheelPanel.IconTexture(); // a new wheel after every spin
        }

        // A free spin or a mystery card may come ready while the menu is open.
        private IEnumerator MenuClock()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(20f);
                RefreshWheel();
                RefreshDaily();
            }
        }

        private void RefreshCorners()
        {
            if (this == null || friendsItem == null) return;
            int off = DailyShop.BiggestOff;
            shopInfo.text = off > 0 ? Loc.F("Up to {0}% off today", off) : Loc.T("Make it yours");

            var open = FriendWatch.Rooms.Find(r => r.CanJoin);
            int asks = Friends.Asked.Count;
            friendsItem.Say(open != null || asks > 0, open != null ? 0 : asks, open != null ? Loc.F("Join {0}!", open.Name) : null);
            RefreshPicture();
        }
    }
}
