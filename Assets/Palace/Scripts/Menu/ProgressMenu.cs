using System;
using System.Collections.Generic;
using System.Linq;
using Palace.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The Progress screen: today's daily challenges and streak, every achievement with its progress, and lifetime stats.
    public class ProgressMenu : MonoBehaviour
    {
        private static readonly string[] TabNames = { "Daily", "Achievements", "Stats", "Friends", "Crew", "Levels" };

        private const float ViewHeight = 670f;
        private float listScale = 1f;
        private RectTransform content;
        private TextMeshProUGUI levelLabel, xpLabel;
        private Image xpFill;
        private GameObject screen;
        private int tab;
        private bool favouritesOnly; // the Friends tab shows just your starred friends

        public void Build(RectTransform menuRoot, Action onBack)
        {
            screen = menuRoot.gameObject;
            float width = FitScreen.WidthFor(980f, 1500f);
            listScale = Mathf.Clamp((width - 60f) / 1440f, 1f, 1.36f);
            Transform p = UIKit.FullPanel(menuRoot, new Vector2(width, 980f));
            UIKit.Label(p, "Progress", 54f, new Vector2(600f, 80f), new Vector2(-width * 0.5f + 350f, 430f), TextAlignmentOptions.Left, UIKit.Gold, true);

            levelLabel = UIKit.Label(p, "", 34f, new Vector2(300f, 50f), new Vector2(width * 0.5f - 480f, 450f), TextAlignmentOptions.Right, UIKit.Gold, true);
            xpLabel = UIKit.Label(p, "", 22f, new Vector2(300f, 34f), new Vector2(width * 0.5f - 480f, 408f), TextAlignmentOptions.Right, UIKit.Muted);
            xpFill = Bar(p, new Vector2(240f, 22f), new Vector2(width * 0.5f - 180f, 430f));

            tabButtons = UIKit.Segmented(p, TabNames, 0, new Vector2(width - 120f, 76f), new Vector2(0f, 340f), i =>
            {
                tab = i;
                Refresh();
            });

            var view = UIBuild.Image("Viewport", p, null, new Color(0f, 0f, 0f, 0.001f), new Vector2(width - 50f, ViewHeight), new Vector2(0f, -42f));
            view.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            content = UIBuild.Rect("Content", view.transform, new Vector2(1420f, ViewHeight / listScale), Vector2.zero);
            content.localScale = Vector3.one * listScale; // the rows are laid out 1420 wide and scaled up to fill the screen
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;

            UIKit.Button(p, "Back", new Vector2(260f, 82f), new Vector2(0f, -433f), () => onBack());
            Progress.Changed += OnChanged;
            Friends.Changed += OnChanged;
            FriendWatch.RoomsChanged += OnRooms;
            Crew.Changed += OnChanged;
        }

        // Player cards: set by the main menu (the Customise screen draws the items and opens for choosing them).
        public Action<CosmeticItem, Transform, PlayerCard.Info> DrawItem;
        public Action OnChooseItems;
        public Action<FriendRoom> OnJoinFriend; // and the multiplayer screen joins or invites
        public Action<string> OnInviteFriend;
        private GameObject playerCard;

        // A player's card: yours with an empty id, otherwise a friend's or a recent player's.
        public void OpenCard(string id)
        {
            bool me = string.IsNullOrEmpty(id);
            Friends.Friend f = me ? null : Friends.FindAnyone(id);
            if ((!me && f == null) || DrawItem == null) return;
            PlayerCard.Info info = me
                ? new PlayerCard.Info
                {
                    me = true, name = GameSettings.PlayerName, avatar = GameSettings.AvatarIfUnlocked, level = Progress.Level, collected = Showcase.Collected,
                    crewTag = Crew.InCrew ? Crew.Tag : "", crewColour = Crew.ColourIndex,
                    frame = Cosmetics.WornId(CosmeticCategory.Frame), banner = Cosmetics.WornId(CosmeticCategory.Banner),
                    nameStyle = Cosmetics.WornId(CosmeticCategory.NameStyle), font = Cosmetics.WornId(CosmeticCategory.Font), showcase = Showcase.MineText,
                    wearing = Worn(Cosmetics.WornId(CosmeticCategory.CardBack), Cosmetics.WornId(CosmeticCategory.Effects), Cosmetics.WornId(CosmeticCategory.Celebration), Cosmetics.WornId(CosmeticCategory.Frame))
                }
                : new PlayerCard.Info
                {
                    name = f.name, avatar = f.avatar, level = f.level, collected = f.collected, crewTag = f.crewTag, crewColour = f.crewColour,
                    frame = f.frame, banner = f.banner, nameStyle = f.nameStyle, font = f.font, showcase = f.showcase, wearing = Worn(f.back, f.effect, f.celebration, f.frame)
                };
            info.stats = RowStats(id, me);
            if (!me)
            {
                info.onReport = () => Friends.ReportName(id, f.name);
                info.onBlock = () => Friends.BlockPerson(id);
            }
            if (!me && Friends.Find(id) != null)
            {
                info.bond = Friends.BondLine(f);
                info.playLabel = FriendWatch.RoomOf(id)?.CanJoin == true ? "Join their game" : "Invite to play";
                info.onPlay = () => PlayWith(id);
                info.onForget = () => Friends.Forget(id);
            }
            if (playerCard != null) Destroy(playerCard);
            AudioManager.Play(Sfx.Button, 0.7f);
            playerCard = PlayerCard.Open(screen.transform, info, DrawItem, () => OnChooseItems?.Invoke(), () => OpenCard(""));
        }

        private void PlayWith(string id)
        {
            var r = FriendWatch.RoomOf(id);
            if (r != null && r.CanJoin) OnJoinFriend?.Invoke(r); else OnInviteFriend?.Invoke(id);
        }

        // Redraws the Friends tab when a friend opens or closes a room.
        private void OnRooms()
        {
            if (this != null && tab == 3 && screen.gameObject.activeInHierarchy) Refresh();
        }

        private static string Worn(params string[] ids) => string.Join(",", ids.Where(i => !string.IsNullOrEmpty(i)));

        // Makes a whole row open that player's card (the star and Remove button on it still work).
        private void TapForCard(Image row, string id)
        {
            row.raycastTarget = true;
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = row;
            button.onClick.AddListener(() => OpenCard(id));
        }

        private void OnDestroy()
        {
            Progress.Changed -= OnChanged;
            Friends.Changed -= OnChanged;
            FriendWatch.RoomsChanged -= OnRooms;
            Crew.Changed -= OnChanged;
        }

        private void OnChanged()
        {
            if (this != null && screen != null && screen.activeInHierarchy) Refresh();
        }

        public void Open() => Refresh();

        private Button[] tabButtons;

        // Open on one tab (0 Daily, 1 Achievements, 2 Stats, 3 Friends, 4 Crew, 5 Levels), e.g. from the main menu's Friends button.
        public void OpenTab(int index)
        {
            tab = index;
            if (tabButtons != null)
                for (int b = 0; b < tabButtons.Length; b++) UIKit.SetButtonStyle(tabButtons[b], b == index);
            Refresh();
        }

        // Testing only: scroll the list (1 = top, 0 = bottom).
        public void TestScroll(float to)
        {
            var scroll = content.GetComponentInParent<ScrollRect>();
            Canvas.ForceUpdateCanvases();
            if (scroll != null) scroll.verticalNormalizedPosition = to;
        }

        // Testing only: show one tab for a screenshot.
        public void TestShow(int index, bool favourites = false)
        {
            tab = index;
            favouritesOnly = favourites;
            if (tabButtons != null) for (int b = 0; b < tabButtons.Length; b++) UIKit.SetButtonStyle(tabButtons[b], b == index);
            Refresh();
        }

        // building

        private void Refresh()
        {
            foreach (Transform child in content) Destroy(child.gameObject);
            content.anchoredPosition = Vector2.zero;

            int level = Progress.LevelFor(Progress.TotalXp, out int into, out int needed);
            levelLabel.text = Loc.F("Level {0}", level);
            xpLabel.text = Loc.F("{0} / {1} XP", into, needed);
            SetBar(xpFill, 240f, into / (float)needed);

            float h = tab == 0 ? BuildDaily() : tab == 1 ? BuildAchievements() : tab == 2 ? BuildStats() : tab == 3 ? BuildFriends() : tab == 4 ? BuildCrew() : BuildLevels();
            content.sizeDelta = new Vector2(1420f, Mathf.Max(ViewHeight / listScale, h));
        }

        private float BuildDaily()
        {
            float y = -20f;
            int streak = Progress.DayStreak;
            Text(Loc.F("Day streak: {0}", streak) + (Progress.StreakPercent > 0 ? "   " + Loc.F("Games pay +{0}% coins", Progress.StreakPercent) : ""), 34f, UIKit.Gold, new Vector2(0f, y - 25f), true);
            Text(Loc.F("Play every day for more coins from every game and bigger daily rewards. Tomorrow: {0}.", DailyRewards.Describe(DailyRewards.Tomorrow)), 24f, UIKit.Muted, new Vector2(0f, y - 70f));
            y -= 120f;

            var dailies = Progress.Dailies;
            for (int i = 0; i < dailies.Length; i++)
            {
                var d = dailies[i];
                bool done = Progress.DailyDone(i);
                var card = UIKit.Panel(content, new Vector2(1240f, 120f), new Vector2(0f, y - 60f),
                    new Color(0f, 0f, 0f, 0.35f));
                Pin(card.rectTransform);
                if (done) UIKit.DoneWash(card.transform, new Vector2(1240f, 120f));
                UIKit.TickBox(card.transform, 68f, new Vector2(-560f, 0f), done); // ticked once it's done
                UIKit.Label(card.transform, d.Text, 30f, new Vector2(760f, 50f), new Vector2(-120f, 22f), TextAlignmentOptions.Left, UIKit.Text, true);
                int p = Progress.DailyProgress(i);
                var fill = Bar(card.transform, new Vector2(540f, 20f), new Vector2(-230f, -28f));
                SetBar(fill, 540f, p / (float)d.Target);
                UIKit.Label(card.transform, done ? Loc.T("Done!") : Loc.F("{0} / {1}", p, d.Target), 24f, new Vector2(200f, 34f),
                    new Vector2(160f, -28f), TextAlignmentOptions.Left, done ? UIKit.Gold : UIKit.Muted, true);
                UIKit.Label(card.transform, Loc.F("+{0} coins", d.Coins), 30f, new Vector2(240f, 50f), new Vector2(480f, 0f),
                    TextAlignmentOptions.Right, UIKit.Gold, true);
                y -= 136f;
            }

            // The daily bonus: three ticks (one per challenge) leading to the prize, which lights up once all are done.
            int doneCount = 0;
            for (int i = 0; i < dailies.Length; i++) if (Progress.DailyDone(i)) doneCount++;
            bool allDone = doneCount >= dailies.Length;
            var strip = UIKit.Panel(content, new Vector2(1240f, 110f), new Vector2(0f, y - 55f),
                new Color(0f, 0f, 0f, 0.25f));
            Pin(strip.rectTransform);
            if (allDone) UIKit.DoneWash(strip.transform, new Vector2(1240f, 110f));
            UIKit.Label(strip.transform, "Daily bonus", 30f, new Vector2(300f, 44f), new Vector2(-440f, 16f), TextAlignmentOptions.Left, UIKit.Gold, true);
            UIKit.Label(strip.transform, Loc.F("{0} of {1} done", doneCount, dailies.Length), 24f, new Vector2(300f, 36f), new Vector2(-440f, -24f),
                TextAlignmentOptions.Left, UIKit.Muted);
            for (int i = 0; i < dailies.Length; i++)
            {
                float x = -150f + i * 110f;
                UIKit.TickBox(strip.transform, 62f, new Vector2(x, 0f), i < doneCount);
                if (i < dailies.Length - 1)
                    UIBuild.Image("Link", strip.transform, null, i + 1 < doneCount ? UIKit.Good : new Color(1f, 1f, 1f, 0.18f), new Vector2(48f, 6f),
                        new Vector2(x + 55f, 0f)).raycastTarget = false;
            }
            var prize = UIKit.Label(strip.transform,
                Progress.DailyBonusClaimed ? Loc.T("Collected!") : Loc.F("+{0} coins  +{1} XP", Progress.DailyBonusCoins, Progress.DailyBonusXp),
                30f, new Vector2(380f, 50f), new Vector2(400f, 0f), TextAlignmentOptions.Right, allDone ? UIKit.Gold : UIKit.Muted, true);
            if (allDone)
            {
                var glow = UIBuild.Image("Glow", strip.transform, FxSprites.Dot, new Color(1f, 0.85f, 0.35f, 0.35f), new Vector2(460f, 120f), new Vector2(420f, 0f));
                glow.raycastTarget = false;
                glow.transform.SetSiblingIndex(prize.transform.GetSiblingIndex());
                glow.gameObject.AddComponent<Pulse>().Amount = 0.06f;
            }
            y -= 126f;

            string bonus = Progress.DailyBonusClaimed
                ? Loc.T("Daily bonus collected. Come back tomorrow for new challenges!")
                : Loc.T("Finish all 3 to win the bonus.");
            Text(bonus, 24f, UIKit.Text, new Vector2(0f, y - 22f));
            TimeSpan left = Progress.UntilTomorrow;
            Text(Loc.F("New challenges in {0}h {1}m", (int)left.TotalHours, left.Minutes), 22f, UIKit.Muted, new Vector2(0f, y - 58f));
            return -(y - 90f);
        }

        // The level road: what's next, then every big reward from level 55 to 100. Tapping one shows it (burns and wins play), earned or not.
        private float BuildLevels()
        {
            int level = Progress.LevelFor(Progress.TotalXp, out int into, out int needed), next = LevelRewards.NextAfter(level);
            float y = -14f;
            if (next > 0)
            {
                var unlocks = LevelRewards.At(next);
                var card = UIKit.Panel(content, new Vector2(1400f, 150f), new Vector2(0f, y - 75f), new Color(0f, 0f, 0f, 0.35f));
                Pin(card.rectTransform);
                LevelDisc(card.transform, level, 104f, new Vector2(-620f, 0f), true);
                UIKit.Label(card.transform, Loc.F("Next reward at level {0}", next), 32f, new Vector2(760f, 46f), new Vector2(-150f, 40f), TextAlignmentOptions.Left, UIKit.Gold, true);
                UIKit.Label(card.transform, string.Join("  +  ", unlocks.Select(r => LevelRewards.NameOf(r) + " (" + LevelRewards.KindOf(r) + ")")), 25f, new Vector2(760f, 36f), new Vector2(-150f, 2f), TextAlignmentOptions.Left, UIKit.Text, true);
                int from = 0;
                for (int l = level - 1; l > 0 && from == 0; l--) if (LevelRewards.At(l).Count > 0) from = l; // the last level that unlocked something
                if (LevelRewards.At(level).Count > 0) from = level;
                float along = (level - from + into / (float)needed) / Mathf.Max(1, next - from);
                SetBar(Bar(card.transform, new Vector2(760f, 22f), new Vector2(-150f, -42f)), 760f, along);
                UIKit.Label(card.transform, Loc.F(next - level == 1 ? "{0} level to go" : "{0} levels to go", next - level), 28f, new Vector2(330f, 44f), new Vector2(500f, 20f), TextAlignmentOptions.Right, UIKit.Gold, true);
                UIKit.Label(card.transform, Loc.F("{0} XP to level {1}", (needed - into).ToString("N0"), level + 1), 23f, new Vector2(330f, 34f), new Vector2(500f, -24f), TextAlignmentOptions.Right, UIKit.Muted);
                y -= 166f;
            }
            Text("The Aurora Wings set can't be bought. Every piece is earned.", 28f, UIKit.Gold, new Vector2(0f, y - 24f), true);
            Text("Tap a reward to see it move. Levels 2 to 50 unlock profile pictures too.", 23f, UIKit.Muted, new Vector2(0f, y - 62f));
            y -= 92f;

            var all = new List<LevelRewards.Reward>();
            for (int l = 51; l <= LevelRewards.Top; l++) all.AddRange(LevelRewards.At(l));
            for (int i = 0; i < all.Count; i++)
            {
                var r = all[i];
                bool got = level >= r.Level, top = r.Level == LevelRewards.Top;
                var tile = UIKit.Panel(content, new Vector2(340f, 330f), new Vector2(-531f + i % 4 * 354f, y - 165f - i / 4 * 346f),
                    top ? new Color(0.72f, 0.5f, 0.95f, 1f) : got ? new Color(1f, 0.92f, 0.7f, 1f) : new Color(0.75f, 0.72f, 0.68f, 1f));
                Pin(tile.rectTransform);
                Transform t = tile.transform;
                if (r.Item != null) DrawItem?.Invoke(r.Item, t, null);
                else
                {
                    if (top) UIBuild.Image("Glow", t, FxSprites.Dot, new Color(1f, 0.7f, 1f, 0.35f), new Vector2(300f, 230f), new Vector2(0f, 50f)).raycastTarget = false;
                    var pic = UIBuild.Image("Picture", t, null, Color.white, Vector2.one * 146f, new Vector2(0f, 48f));
                    int index = r.Picture;
                    PaintedImage.Show(pic, () => AvatarArt.Get(index));
                }
                LevelDisc(t, r.Level, 66f, new Vector2(-132f, 128f), got);
                UIKit.Label(t, LevelRewards.NameOf(r), 27f, new Vector2(320f, 40f), new Vector2(0f, -58f), TextAlignmentOptions.Center, UIKit.Text, true);
                UIKit.Label(t, r.Item == null && top ? Loc.F("{0} and {1} coins", Capital(LevelRewards.KindOf(r)), Cosmetics.Amount(LevelRewards.TopCoins)) : Capital(LevelRewards.KindOf(r)), 21f, new Vector2(320f, 32f), new Vector2(0f, -90f), TextAlignmentOptions.Center, UIKit.Muted);
                UIKit.Label(t, got ? Loc.T("Earned!") : Loc.F("Reach level {0}", r.Level), 25f, new Vector2(320f, 40f), new Vector2(0f, -124f), TextAlignmentOptions.Center, got ? UIKit.Good : UIKit.Gold, true);
            }
            return -y + (all.Count + 3) / 4 * 346f + 20f;
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        // A round badge with a level on it.
        private static Image LevelDisc(Transform parent, int level, float size, Vector2 at, bool lit)
        {
            var ring = UIBuild.Image("Level", parent, UIKit.CircleSprite, lit ? UIKit.Gold : new Color(0.55f, 0.5f, 0.45f), Vector2.one * size, at);
            ring.raycastTarget = false;
            UIBuild.Image("Inner", ring.transform, UIKit.CircleSprite, LevelRewards.BadgeColour(level), Vector2.one * (size * 0.86f), Vector2.zero).raycastTarget = false;
            UIBuild.Text("Number", ring.transform, level.ToString(), size * 0.44f, lit ? UIKit.Gold : UIKit.Text, new Vector2(size, size * 0.7f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            return ring;
        }

        private float BuildAchievements()
        {
            var list = Progress.Achievements;
            Text(Loc.F("{0} of {1} unlocked", Progress.UnlockedCount, list.Length), 28f, UIKit.Gold, new Vector2(0f, -36f), true);
            float top = -80f;
            for (int i = 0; i < list.Length; i++)
            {
                var a = list[i];
                bool unlocked = Progress.IsUnlocked(a);
                int col = i % 2, row = i / 2;
                var pos = new Vector2(col == 0 ? -355f : 355f, top - 60f - row * 132f);
                var card = UIKit.Panel(content, new Vector2(690f, 120f), pos,
                    unlocked ? new Color(0.30f, 0.24f, 0.10f, 0.95f) : new Color(0f, 0f, 0f, 0.35f));
                Pin(card.rectTransform);
                UIKit.Label(card.transform, a.Title, 28f, new Vector2(460f, 40f),
                    new Vector2(-100f, 30f), TextAlignmentOptions.Left, unlocked ? UIKit.Gold : UIKit.Text, true);
                var desc = UIKit.Label(card.transform, a.Description, 21f, new Vector2(460f, 30f), new Vector2(-100f, -4f), TextAlignmentOptions.Left, UIKit.Muted);
                desc.textWrappingMode = TextWrappingModes.Normal;
                int value = Mathf.Min(Progress.Get(a.Stat), a.Target);
                var fill = Bar(card.transform, new Vector2(380f, 14f), new Vector2(-140f, -38f));
                SetBar(fill, 380f, unlocked ? 1f : value / (float)a.Target);
                UIKit.Label(card.transform, unlocked ? Loc.T("Unlocked") : Loc.F("{0} / {1}", value, a.Target), 20f, new Vector2(150f, 28f),
                    new Vector2(135f, -38f), TextAlignmentOptions.Left, UIKit.Muted);
                UIKit.Label(card.transform, Loc.F("+{0} coins", a.Coins), 24f, new Vector2(170f, 40f), new Vector2(245f, 26f),
                    TextAlignmentOptions.Right, unlocked ? UIKit.Muted : UIKit.Gold, true);
            }
            int rows = (list.Length + 1) / 2;
            return -(top - rows * 132f - 20f);
        }

        // Stats made for Shedhead: in this game not being last matters more than winning, so the headline is how often you escaped.
        private float BuildStats()
        {
            Progress.BackfillFunStats();
            int S(Progress.Stat s) => Progress.Get(s);
            int games = S(Progress.Stat.GamesPlayed);

            // Big tiles across the top.
            float y = -20f;
            var tiles = new (string label, int value, Color tint)[]
            {
                ("Escaped", S(Progress.Stat.Escapes), new Color(0.16f, 0.36f, 0.22f, 0.9f)),
                ("Crowned Shedhead", S(Progress.Stat.Shedheads), new Color(0.42f, 0.16f, 0.14f, 0.9f)),
                ("Piles torched", S(Progress.Stat.Burns), new Color(0.48f, 0.26f, 0.08f, 0.9f)),
                ("1st places", S(Progress.Stat.Wins), new Color(0.40f, 0.32f, 0.10f, 0.9f))
            };
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = UIKit.Panel(content, new Vector2(320f, 150f), new Vector2(-525f + i * 350f, y - 75f), tiles[i].tint);
                Pin(tile.rectTransform);
                UIKit.Label(tile.transform, tiles[i].value.ToString("N0"), 56f, new Vector2(300f, 76f), new Vector2(0f, 18f), TextAlignmentOptions.Center, UIKit.Gold, true);
                UIKit.Label(tile.transform, tiles[i].label, 24f, new Vector2(300f, 36f), new Vector2(0f, -42f), TextAlignmentOptions.Center, UIKit.Text, true);
            }
            y -= 170f;

            Text(FunFact(), 24f, new Color(1f, 0.86f, 0.62f), new Vector2(0f, y - 22f));
            y -= 60f;

            string Pct(int part) => games > 0 ? Mathf.RoundToInt(100f * part / games) + "%" : "-";
            var sections = new (string title, (string label, string value)[] rows)[]
            {
                ("The results", new[]
                {
                    ("Games dealt in", games.ToString("N0")),
                    ("Time played", Progress.PlayTimeText()),
                    ("Escape rate (not last)", Pct(S(Progress.Stat.Escapes))),
                    ("Longest run without the crown", S(Progress.Stat.BestEscapeStreak).ToString()),
                    ("Current run without the crown", S(Progress.Stat.EscapeStreak).ToString()),
                    ("Top-half finishes", S(Progress.Stat.TopHalfFinishes).ToString("N0")),
                    ("Best win streak", S(Progress.Stat.BestWinStreak).ToString()),
                    ("Wins against Hard computers", S(Progress.Stat.HardWins).ToString()),
                    ("Games with friends online", S(Progress.Stat.MultiplayerGames).ToString("N0"))
                }),
                ("Fire!", new[]
                {
                    ("Burnt with a 10", S(Progress.Stat.TenBurns).ToString("N0")),
                    ("Burnt with an Ace", S(Progress.Stat.AceBurns).ToString("N0")),
                    ("Four-of-a-kind bonfires", S(Progress.Stat.FourKindBurns).ToString("N0")),
                    ("Biggest bonfire (cards)", S(Progress.Stat.BiggestBurn).ToString())
                }),
                ("Chaos", new[]
                {
                    ("Players you skipped", S(Progress.Stat.PlayersSkipped).ToString("N0")),
                    ("Times you got skipped", S(Progress.Stat.TimesSkipped).ToString("N0")),
                    ("Queens that flipped the table", S(Progress.Stat.Reverses).ToString("N0")),
                    ("Fresh starts with a 2", S(Progress.Stat.TwoResets).ToString("N0")),
                    ("Copycat 3s played", S(Progress.Stat.ThreesPlayed).ToString("N0")),
                    ("HIGHER or LOWER calls", S(Progress.Stat.SevensCalled).ToString("N0"))
                }),
                ("The pile", new[]
                {
                    ("Times you picked up", S(Progress.Stat.PickUps).ToString("N0")),
                    ("Cards hoovered up", S(Progress.Stat.CardsPickedUp).ToString("N0")),
                    ("Biggest haul (cards)", S(Progress.Stat.BiggestPickUp).ToString()),
                    ("Tactical pick-ups", S(Progress.Stat.TacticalPickUps).ToString("N0")),
                    ("Face-down gambles", S(Progress.Stat.FaceDownFlips).ToString("N0")),
                    ("Cards slapped down", S(Progress.Stat.CardsPlayed).ToString("N0"))
                }),
                ("Social", new[]
                {
                    ("Reactions sent", S(Progress.Stat.ReactionsSent).ToString("N0")),
                    ("Daily challenges done", S(Progress.Stat.DailiesDone).ToString("N0")),
                    ("Best day streak", S(Progress.Stat.BestDayStreak).ToString()),
                    ("Achievements", Progress.UnlockedCount + " / " + Progress.Achievements.Length)
                })
            };

            foreach (var section in sections)
            {
                var title = UIKit.Label(content, section.title, 30f, new Vector2(1380f, 44f), new Vector2(0f, y - 24f), TextAlignmentOptions.Left, UIKit.Gold, true);
                Pin(title.rectTransform);
                y -= 54f;
                var rows = section.rows;
                for (int i = 0; i < rows.Length; i++)
                {
                    int col = i % 2, row = i / 2;
                    var bg = UIKit.Panel(content, new Vector2(690f, 60f), new Vector2(col == 0 ? -355f : 355f, y - 30f - row * 68f), new Color(0f, 0f, 0f, 0.3f));
                    Pin(bg.rectTransform);
                    UIKit.Label(bg.transform, rows[i].label, 25f, new Vector2(510f, 50f), new Vector2(-80f, 0f), TextAlignmentOptions.Left, UIKit.Text);
                    UIKit.Label(bg.transform, rows[i].value, 30f, new Vector2(150f, 50f), new Vector2(255f, 0f), TextAlignmentOptions.Right, UIKit.Gold, true);
                }
                y -= (rows.Length + 1) / 2 * 68f + 22f;
            }
            return -(y - 20f);
        }

        // The Pending box: people asking to be your friend (accept or decline), then the people you've asked.
        private float BuildRequests(float y)
        {
            void Row(Friends.Friend f, Color color, Action<Transform> buttons)
            {
                var card = UIKit.Panel(content, new Vector2(1240f, 100f), new Vector2(0f, y - 50f), color);
                Pin(card.rectTransform);
                TapForCard(card, f.id);
                Avatar(card.transform, f.avatar, f.frame, f.name, new Vector2(-540f, 0f));
                var name = UIKit.Label(card.transform, f.name ?? "?", 30f, new Vector2(460f, 48f), new Vector2(-230f, f.level > 0 ? 14f : 0f), TextAlignmentOptions.Left, UIKit.Text, true);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                name.overflowMode = TextOverflowModes.Ellipsis;
                if (f.level > 0) UIKit.Label(card.transform, Loc.F("Lv {0}", f.level), 22f, new Vector2(460f, 32f), new Vector2(-230f, -24f), TextAlignmentOptions.Left, UIKit.Muted);
                buttons(card.transform);
                y -= 110f;
            }

            if (Friends.Asked.Count > 0)
            {
                FriendWatch.AsksSeen = Time.unscaledTime;
                Text(Loc.F("Pending friend requests ({0})", Friends.Asked.Count), 32f, UIKit.Gold, new Vector2(0f, y - 22f), true);
                y -= 56f;
                foreach (var f in Friends.Asked)
                {
                    string id = f.id;
                    Row(f, new Color(0.36f, 0.28f, 0.1f, 0.95f), t =>
                    {
                        UIKit.Button(t, "Accept", new Vector2(210f, 72f), new Vector2(260f, 0f), () => { AudioManager.Play(Sfx.Reset, 0.8f); Friends.Accept(id); }, true, 28f);
                        UIKit.Button(t, "Decline", new Vector2(210f, 72f), new Vector2(490f, 0f), () => Friends.Decline(id), false, 28f);
                    });
                }
                y -= 14f;
            }
            if (Friends.Sent.Count > 0)
            {
                Text(Loc.T("Waiting for an answer"), 30f, UIKit.Gold, new Vector2(0f, y - 22f), true);
                Text(Loc.T("A request arrives when you both have Shedhead open. It's kept for two weeks."), 22f, UIKit.Muted, new Vector2(0f, y - 60f));
                y -= 88f;
                foreach (var f in Friends.Sent)
                {
                    string id = f.id;
                    Row(f, new Color(0f, 0f, 0f, 0.28f), t => UIKit.Button(t, "Cancel", new Vector2(210f, 72f), new Vector2(490f, 0f), () => Friends.CancelAsk(id), false, 28f));
                }
                y -= 14f;
            }
            return y;
        }

        // The weekly leaderboard: you and everyone you've played with online, ranked by points this week (see Friends).
        private float BuildFriends()
        {
            float y = -20f;
            var add = UIKit.Button(content, "+ Add a friend", new Vector2(420f, 80f), new Vector2(0f, y - 40f), () => FriendsUI.AddFriend(screen.transform), true, 32f);
            Pin((RectTransform)add.transform);
            y -= 104f;
            y = BuildRequests(y);
            Text(Loc.T("This week's leaderboard"), 32f, UIKit.Gold, new Vector2(0f, y - 22f), true);
            TimeSpan left = Friends.UntilNewWeek;
            Text(Loc.F("1st place 10 points, escaping (not last) 5, playing 1. New week in {0}d {1}h.", left.Days, left.Hours),
                22f, UIKit.Muted, new Vector2(0f, y - 62f));
            Text(Loc.T("Tap anyone to see their player card and the items they're showing off."), 22f, UIKit.Muted, new Vector2(0f, y - 94f));
            y -= 132f;

            // Rivalry: last week's champion, and how far you are from the person just above (or below) you.
            var champ = Friends.Champion;
            if (champ.HasValue)
            {
                var c = champ.Value;
                string who = c.you ? Loc.T("you!") : c.name;
                Text(Loc.F(c.lastWeek ? "Last week's champion: {0} ({1} pts)" : "Previous champion: {0} ({1} pts)", who, c.points.ToString("N0")),
                    24f, UIKit.Gold, new Vector2(0f, y - 16f));
                y -= 38f;
            }
            string rival = RivalLine();
            if (rival != null)
            {
                Text(rival, 24f, UIKit.Text, new Vector2(0f, y - 16f));
                y -= 44f;
            }

            // Everyone, or just you and the friends you've starred (still ranked by points).
            if (favouritesOnly && Friends.FavouriteCount == 0) favouritesOnly = false;
            if (Friends.All.Count > 0)
            {
                var toggle = UIKit.Button(content, favouritesOnly ? Loc.T("Show everyone") : Loc.F("Show favourites ({0})", Friends.FavouriteCount),
                    new Vector2(360f, 56f), new Vector2(0f, y - 30f), () =>
                    {
                        favouritesOnly = !favouritesOnly;
                        Refresh();
                    }, false, 22f);
                Pin((RectTransform)toggle.transform);
                toggle.interactable = favouritesOnly || Friends.FavouriteCount > 0;
                y -= 72f;
            }

            var rows = new List<(string id, string name, int avatar, string frame, int level, int points, bool me, bool fav)>
            {
                ("", GameSettings.PlayerName, GameSettings.AvatarIfUnlocked, Cosmetics.WornId(CosmeticCategory.Frame), Progress.Level, Friends.MyWeekPoints, true, false)
            };
            foreach (var f in Friends.All)
                if (!favouritesOnly || f.favourite)
                    rows.Add((f.id, f.name, f.avatar, f.frame, f.level, Friends.PointsThisWeek(f), false, f.favourite));
            rows = rows.OrderByDescending(r => r.points).ThenBy(r => r.me ? 0 : 1).ThenBy(r => r.name).ToList();

            Color[] medal = { new Color(1f, 0.82f, 0.3f), new Color(0.85f, 0.87f, 0.9f), new Color(0.86f, 0.55f, 0.3f) };
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var pal = r.me ? null : Friends.Find(r.id);
                float tall = r.me ? 100f : 128f, up = r.me ? 0f : 16f;
                var card = UIKit.Panel(content, new Vector2(1240f, tall), new Vector2(0f, y - tall * 0.5f),
                    r.me ? new Color(0.36f, 0.28f, 0.1f, 0.95f) : new Color(0f, 0f, 0f, 0.35f));
                Pin(card.rectTransform);
                TapForCard(card, r.id);
                Transform t = card.transform;
                UIKit.Label(t, "#" + (i + 1), 32f, new Vector2(90f, 60f), new Vector2(-560f, 0f), TextAlignmentOptions.Center,
                    i < 3 ? medal[i] : UIKit.Muted, true);
                Avatar(t, r.avatar, r.frame, r.name, new Vector2(-460f, 0f));
                if (!r.me) FavouriteStar(t, r.id, r.fav, new Vector2(-378f, 0f));
                UIKit.Label(t, (r.name ?? "?") + (r.me ? "  " + Loc.T("(you)") : ""), 28f, new Vector2(400f, 44f), new Vector2(-130f, 16f + up),
                    TextAlignmentOptions.Left, r.me ? UIKit.Gold : UIKit.Text, true).textWrappingMode = TextWrappingModes.NoWrap;
                // The rivalry line: wins and Shedheads this week, and (friends) your head-to-head record.
                var stats = UIKit.Label(t, RowStats(r.id, r.me), 20f, new Vector2(620f, 32f), new Vector2(-20f, -22f + up),
                    TextAlignmentOptions.Left, UIKit.Muted, false);
                if (pal != null) // the friendship: level, streak and what's next
                {
                    var bond = UIKit.Label(t, Friends.BondLine(pal), 20f, new Vector2(760f, 32f), new Vector2(50f, -38f), TextAlignmentOptions.Left, UIKit.Gold, true);
                    bond.textWrappingMode = TextWrappingModes.NoWrap;
                    bond.overflowMode = TextOverflowModes.Truncate;
                }
                stats.textWrappingMode = TextWrappingModes.NoWrap;
                stats.overflowMode = TextOverflowModes.Truncate;
                if (r.level > 0) UIKit.Label(t, Loc.F("Lv {0}", r.level), 24f, new Vector2(130f, 40f), new Vector2(150f, 16f + up), TextAlignmentOptions.Center, UIKit.Muted, true);
                UIKit.Label(t, Loc.F("{0} pts", r.points.ToString("N0")), 30f, new Vector2(200f, 50f), new Vector2(340f, up), TextAlignmentOptions.Right, UIKit.Gold, true);
                if (!r.me)
                {
                    string id = r.id;
                    var theirs = FriendWatch.RoomOf(id);
                    bool join = theirs != null && theirs.CanJoin, busy = theirs != null && !join;
                    var play = UIKit.Button(t, join ? "Join" : busy ? "Playing" : "Invite", new Vector2(150f, 72f), new Vector2(530f, 0f), () => PlayWith(id), !busy, 28f);
                    play.interactable = !busy;
                    if (join) play.gameObject.AddComponent<Pulse>();
                }
                y -= tall + 12f;
            }

            if (Friends.Recent.Count > 0)
            {
                y -= 16f;
                Text(Loc.T("Recently played"), 30f, UIKit.Gold, new Vector2(0f, y - 22f), true);
                Text(Loc.T("People from your random games. Ask the ones you'd like as friends, or tap someone to report or block them."), 22f, UIKit.Muted, new Vector2(0f, y - 60f));
                y -= 92f;
                foreach (var f in Friends.Recent)
                {
                    var card = UIKit.Panel(content, new Vector2(1240f, 84f), new Vector2(0f, y - 42f), new Color(0f, 0f, 0f, 0.28f));
                    Pin(card.rectTransform);
                    TapForCard(card, f.id);
                    Avatar(card.transform, f.avatar, f.frame, f.name, new Vector2(-460f, 0f));
                    UIKit.Label(card.transform, f.name ?? "?", 28f, new Vector2(400f, 44f), new Vector2(-130f, 0f), TextAlignmentOptions.Left, UIKit.Text, true).textWrappingMode = TextWrappingModes.NoWrap;
                    if (f.level > 0) UIKit.Label(card.transform, Loc.F("Lv {0}", f.level), 24f, new Vector2(130f, 40f), new Vector2(150f, 0f), TextAlignmentOptions.Center, UIKit.Muted, true);
                    string id = f.id;
                    UIKit.Button(card.transform, "+ Friend", new Vector2(180f, 56f), new Vector2(510f, 0f), () => Friends.Add(id), true, 24f);
                    y -= 94f;
                }
            }

            string note = rows.Count <= 1
                ? Loc.T("Play an online game and the people you play with appear here, with their level, frame and points.")
                : Loc.T("Friends' points update whenever you play together. Everyone you play with a join code is added. Tap the star to make someone a favourite: favourites stay on your list.");
            Text(note, 22f, UIKit.Muted, new Vector2(0f, y - 30f));
            return -(y - 80f);
        }

        // Under a name on the leaderboard: wins and Shedheads this week, then (friends) the head-to-head record and any streak.
        private static string RowStats(string id, bool me)
        {
            int wins, sheds;
            Friends.Friend f = me ? null : Friends.FindAnyone(id);
            if (me) { wins = Friends.MyWeekWins; sheds = Friends.MyWeekShedheads; }
            else if (f != null) { wins = Friends.WinsThisWeek(f); sheds = Friends.ShedheadsThisWeek(f); }
            else return "";
            string line = Loc.F(wins == 1 ? "{0} win" : "{0} wins", wins) + "  ·  " + Loc.F(sheds == 1 ? "{0} Shedhead" : "{0} Shedheads", sheds);
            if (me) return line + "  " + Loc.T("this week");
            if (f.together == 0) return line + "  ·  " + Loc.T("not played together yet");
            line += "  ·  " + Loc.F("you {0}-{1} them", f.ahead, f.behind);
            if (f.streak >= 2) line += "  ·  " + Loc.F("you've won {0} in a row", f.streak);
            else if (f.streak <= -2) line += "  ·  " + Loc.F("they've won {0} in a row", -f.streak);
            return line;
        }

        // How close the race is: the friend just above you, or (if you're top) the one chasing you.
        private static string RivalLine()
        {
            int mine = Friends.MyWeekPoints;
            Friends.Friend above = null, below = null;
            foreach (var f in Friends.All)
            {
                int pts = Friends.PointsThisWeek(f);
                if (pts <= 0) continue;
                if (pts >= mine && (above == null || pts < Friends.PointsThisWeek(above))) above = f;
                else if (pts < mine && (below == null || pts > Friends.PointsThisWeek(below))) below = f;
            }
            if (above != null)
            {
                int gap = Friends.PointsThisWeek(above) - mine;
                return gap == 0 ? Loc.F("You're level with {0}. Next game decides it!", above.name)
                                : Loc.F("You're {0} pts behind {1}. Catch them!", gap, above.name);
            }
            if (below != null) return Loc.F("You lead {0} by {1} pts. Hold on!", below.name, mine - Friends.PointsThisWeek(below));
            return null;
        }

        // A tappable star: gold when the friend is a favourite, a faint outline-grey when not.
        private static void FavouriteStar(Transform parent, string id, bool on, Vector2 pos)
        {
            var hit = UIBuild.Image("Favourite", parent, FxSprites.Dot, new Color(0f, 0f, 0f, 0.001f), new Vector2(64f, 64f), pos);
            hit.raycastTarget = true;
            if (!on) UIBuild.Image("Edge", hit.transform, FxSprites.Star, new Color(1f, 0.82f, 0.3f, 0.55f), new Vector2(46f, 46f), Vector2.zero).raycastTarget = false;
            var star = UIBuild.Image("Star", hit.transform, FxSprites.Star, on ? new Color(1f, 0.82f, 0.3f) : new Color(0.12f, 0.1f, 0.08f, 0.9f),
                on ? new Vector2(46f, 46f) : new Vector2(36f, 36f), Vector2.zero);
            star.raycastTarget = false;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Select, 0.7f);
                Friends.SetFavourite(id, !on); // Friends.Changed redraws the list
            });
        }

        // A player's picture (or initial) with their avatar frame round it.
        private static void Avatar(Transform parent, int avatar, string frameId, string name, Vector2 pos)
        {
            const float size = 60f;
            var disc = UIBuild.Image("Avatar", parent, UIKit.CircleSprite, new Color(0.3f, 0.22f, 0.14f), new Vector2(size, size), pos);
            Sprite pic = avatar >= 0 ? AvatarArt.Get(avatar) : null;
            if (pic != null) UIBuild.Image("Picture", disc.transform, pic, Color.white, new Vector2(size, size), Vector2.zero);
            else UIKit.Label(disc.transform, string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1).ToUpperInvariant(), 30f,
                new Vector2(size, size), Vector2.zero, TextAlignmentOptions.Center, UIKit.Text, true);
            var frame = AvatarFrames.Items.FirstOrDefault(f => f.id == frameId) as FrameSkin;
            if (frame != null && frame.Sprite != null)
            {
                float fs = size / AvatarFrames.Inner * 1.04f;
                var img = UIBuild.Image("Frame", parent, frame.Sprite, Color.white, new Vector2(fs, fs), pos);
                img.raycastTarget = false;
                FrameAnimator.Apply(img, frame);
            }
        }

        // A light-hearted line about your stats. Changes each day and after each game (not on every refresh).
        private static string FunFact()
        {
            int S(Progress.Stat s) => Progress.Get(s);
            var facts = new List<string>();
            int hoovered = S(Progress.Stat.CardsPickedUp);
            if (hoovered >= 104) facts.Add(Loc.F("You've hoovered up {0} cards. That's about {1} whole decks!", hoovered.ToString("N0"), hoovered / 52));
            int burns = S(Progress.Stat.Burns);
            if (burns >= 10) facts.Add(Loc.F("{0} piles torched. The fire brigade knows your name.", burns.ToString("N0")));
            int skipped = S(Progress.Stat.PlayersSkipped);
            if (skipped >= 10) facts.Add(Loc.F("You've skipped {0} players. They remember.", skipped.ToString("N0")));
            int gotSkipped = S(Progress.Stat.TimesSkipped);
            if (gotSkipped >= 10) facts.Add(Loc.F("You've been skipped {0} times. Rude.", gotSkipped.ToString("N0")));
            int crowns = S(Progress.Stat.Shedheads);
            if (crowns >= 3) facts.Add(Loc.F("You've worn the Shedhead crown {0} times. It suits you.", crowns));
            int escapeRun = S(Progress.Stat.BestEscapeStreak);
            if (escapeRun >= 3) facts.Add(Loc.F("Your best run: {0} games in a row without the crown.", escapeRun));
            int queens = S(Progress.Stat.Reverses);
            if (queens >= 10) facts.Add(Loc.F("{0} Queens played. Round and round we go.", queens.ToString("N0")));
            int biggest = S(Progress.Stat.BiggestPickUp);
            if (biggest >= 12) facts.Add(Loc.F("Your biggest haul was {0} cards. Ouch.", biggest));
            int reactions = S(Progress.Stat.ReactionsSent);
            if (reactions >= 20) facts.Add(Loc.F("{0} reactions sent. The table's chattiest player.", reactions.ToString("N0")));
            if (facts.Count == 0) return Loc.T("Play a few games and your fun facts will appear here.");
            int pick = DateTime.Today.DayOfYear + S(Progress.Stat.GamesPlayed);
            return facts[pick % facts.Count];
        }

        // Crew

        private string crewNameDraft = "", crewTagDraft = "", crewCodeDraft = "", crewNote = "";
        private int crewColourDraft;
        private bool leaveArmed; // "Leave Crew" needs a second tap

        private float BuildCrew()
        {
            float y = -20f;
            if (!Crew.InCrew)
            {
                Text(Loc.T("Crews"), 34f, UIKit.Gold, new Vector2(0f, y - 22f), true);
                Text(Loc.F("Team up with your friends! Play online together for bonus coins and XP: +{0}% with one Crewmate, +{1}% with two or more.", Crew.BonusOne, Crew.BonusMore),
                    24f, UIKit.Text, new Vector2(0f, y - 70f));
                Text(Loc.F("Every week: a Crew goal ({0} games together for {1} free wheel spins), a Crew streak, Crew battles and a Crew leaderboard.", Crew.GoalGames, Crew.GoalSpins),
                    22f, UIKit.Muted, new Vector2(0f, y - 112f));
                y -= 150f;

                // Start a Crew: a name, a short tag and a colour.
                var make = UIKit.Panel(content, new Vector2(1240f, 250f), new Vector2(0f, y - 125f), new Color(0f, 0f, 0f, 0.35f));
                Pin(make.rectTransform);
                Transform m = make.transform;
                UIKit.Label(m, "Start a Crew", 30f, new Vector2(1100f, 44f), new Vector2(0f, 92f), TextAlignmentOptions.Left, UIKit.Gold, true);
                UIKit.Input(m, new Vector2(520f, 64f), new Vector2(-300f, 26f), crewNameDraft, Loc.T("Crew name"), Crew.NameMax, v => crewNameDraft = v);
                var tagInput = UIKit.Input(m, new Vector2(220f, 64f), new Vector2(110f, 26f), crewTagDraft, Loc.T("Tag (2-4)"), Crew.TagMax, v => crewTagDraft = Crew.CleanTag(v));
                tagInput.onValueChanged.AddListener(v =>
                {
                    string clean = Crew.CleanTag(v);
                    if (clean != v) tagInput.SetTextWithoutNotify(clean);
                });
                UIKit.Label(m, "Colour", 24f, new Vector2(140f, 40f), new Vector2(-490f, -62f), TextAlignmentOptions.Left, UIKit.Muted, true);
                for (int c = 0; c < Crew.Colours.Length; c++)
                {
                    int colour = c;
                    var dot = UIBuild.Image("Colour", m, UIKit.CircleSprite, Crew.Colours[c], new Vector2(48f, 48f), new Vector2(-370f + c * 64f, -62f));
                    dot.raycastTarget = true;
                    if (c == crewColourDraft)
                        UIBuild.Image("Picked", dot.transform, FxSprites.Ring, Color.white, new Vector2(64f, 64f), Vector2.zero).raycastTarget = false;
                    var pick = dot.gameObject.AddComponent<Button>();
                    pick.targetGraphic = dot;
                    pick.onClick.AddListener(() => { crewColourDraft = colour; AudioManager.Play(Sfx.Select, 0.6f); Refresh(); });
                }
                UIKit.Button(m, "Create Crew", new Vector2(280f, 72f), new Vector2(440f, -40f), () =>
                {
                    string problem = Crew.Create(crewNameDraft, crewTagDraft, crewColourDraft);
                    crewNote = problem ?? "";
                    if (problem == null) { AudioManager.Play(Sfx.Win, 0.6f); crewNameDraft = crewTagDraft = ""; }
                    Refresh();
                }, true, 28f);
                y -= 266f;

                // Join with a code from a friend.
                var join = UIKit.Panel(content, new Vector2(1240f, 170f), new Vector2(0f, y - 85f), new Color(0f, 0f, 0f, 0.35f));
                Pin(join.rectTransform);
                Transform j = join.transform;
                UIKit.Label(j, "Join a friend's Crew", 30f, new Vector2(1100f, 44f), new Vector2(0f, 52f), TextAlignmentOptions.Left, UIKit.Gold, true);
                var codeInput = UIKit.Input(j, new Vector2(440f, 64f), new Vector2(-330f, -22f), crewCodeDraft, "ACE-7K3M9Q", 12, v => crewCodeDraft = v);
                UIKit.Button(j, "Paste", new Vector2(160f, 60f), new Vector2(-10f, -22f), () =>
                {
                    string code = Crew.PasteCode();
                    if (code == null) { crewNote = Loc.T("There's no Crew code to paste. Copy the code from your friend's message first."); Refresh(); return; }
                    crewCodeDraft = code;
                    codeInput.SetTextWithoutNotify(code);
                }, false, 24f);
                UIKit.Button(j, "Join", new Vector2(220f, 64f), new Vector2(200f, -22f), () =>
                {
                    string problem = Crew.Join(codeInput.text);
                    crewNote = problem ?? "";
                    if (problem == null) { AudioManager.Play(Sfx.Win, 0.6f); crewCodeDraft = ""; }
                    Refresh();
                }, true, 26f);
                y -= 186f;

                if (!string.IsNullOrEmpty(crewNote))
                {
                    Text(crewNote, 24f, new Color(1f, 0.6f, 0.5f), new Vector2(0f, y - 20f));
                    y -= 50f;
                }

                // The Crews your friends are in: join one with a tap.
                var met = Crew.Leaderboard();
                if (met.Count > 0)
                {
                    Text(Loc.T("Your friends' Crews"), 28f, UIKit.Gold, new Vector2(0f, y - 24f), true);
                    y -= 60f;
                    foreach (var c in met)
                    {
                        var row = CrewRow(c.tag, c.name, c.colour, c.members, c.points, null, y);
                        string id = c.id;
                        UIKit.Button(row, "Join", new Vector2(160f, 54f), new Vector2(535f, 0f), () =>
                        {
                            Crew.JoinFriendsCrew(Friends.All.FirstOrDefault(f => f.crewId == id));
                            AudioManager.Play(Sfx.Win, 0.6f);
                        }, false, 22f);
                        y -= 92f;
                    }
                }
                Text(Loc.T("No server needed: your Crew is shared with the people you play online."), 20f, UIKit.Muted, new Vector2(0f, y - 30f));
                return -(y - 80f);
            }

            // In a Crew: the badge, the code to share, this week's numbers, the Crewmates and the Crew leaderboard.
            crewNote = "";
            var head = UIKit.Panel(content, new Vector2(1240f, 150f), new Vector2(0f, y - 75f), new Color(0f, 0f, 0f, 0.35f));
            Pin(head.rectTransform);
            Transform h = head.transform;
            var title = UIKit.Label(h, "<color=#" + ColorUtility.ToHtmlStringRGB(Crew.Colour) + ">[" + Crew.Tag + "]</color> " + Crew.DisplayName, 40f,
                new Vector2(700f, 56f), new Vector2(-250f, 28f), TextAlignmentOptions.Left, UIKit.Text, true);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            UIKit.Label(h, Loc.F("Crew code: {0}", Crew.Code), 26f, new Vector2(700f, 40f), new Vector2(-250f, -30f), TextAlignmentOptions.Left, UIKit.Muted, true);
            UIKit.Button(h, "Copy", new Vector2(150f, 56f), new Vector2(206f, 0f), () =>
            {
                NativeShare.Copy(Crew.Code);
                AudioManager.Play(Sfx.Select, 0.7f);
            }, false, 22f);
            UIKit.Button(h, "Share", new Vector2(150f, 56f), new Vector2(368f, 0f), () =>
                NativeShare.Share(Loc.F("Join my Shedhead Crew \"{0}\"! Open Progress > Crew and enter the code {1}", Crew.DisplayName, Crew.Code), Loc.T("Join my Crew")),
                true, 22f);
            var leave = UIKit.Button(h, leaveArmed ? Loc.T("Sure? Tap again") : Loc.T("Leave"), new Vector2(150f, 56f), new Vector2(530f, 0f), () =>
            {
                if (!leaveArmed) { leaveArmed = true; Refresh(); return; }
                leaveArmed = false;
                Crew.Leave();
            }, false, leaveArmed ? 16f : 22f);
            ((Image)leave.targetGraphic).color = new Color(0.5f, 0.17f, 0.13f, 0.95f);
            y -= 166f;

            // This week, in four boxes.
            int games = Crew.GamesThisWeek;
            StatBox(Loc.T("Crew points"), Crew.PointsThisWeek.ToString("N0"), Loc.T("this week"), -465f, y);
            var goal = StatBox(Loc.T("Crew goal"), Crew.GoalClaimed ? Loc.T("Done!") : Loc.F("{0} / {1}", Mathf.Min(games, Crew.GoalGames), Crew.GoalGames),
                Loc.F("games together: {0} free spins", Crew.GoalSpins), -155f, y);
            SetBar(Bar(goal, new Vector2(240f, 14f), new Vector2(0f, -58f)), 240f, Crew.GoalClaimed ? 1f : games / (float)Crew.GoalGames);
            StatBox(Loc.T("Crew streak"), Loc.F(Crew.Streak == 1 ? "{0} day" : "{0} days", Crew.Streak), Loc.T("playing together"), 155f, y);
            StatBox(Loc.T("Crew battles"), Crew.BattlesWonThisWeek.ToString(), Loc.T("won this week"), 465f, y);
            y -= 170f;
            Text(Loc.F("Play online with your Crew: +{0}% coins and XP with one Crewmate, +{1}% with two or more.", Crew.BonusOne, Crew.BonusMore),
                22f, UIKit.Muted, new Vector2(0f, y - 16f));
            y -= 50f;

            // The Crewmates, best this week first.
            Text(Loc.T("Crewmates"), 30f, UIKit.Gold, new Vector2(0f, y - 22f), true);
            y -= 56f;
            var mates = new List<(string name, int avatar, string frame, int level, int points, bool me)>
            {
                (GameSettings.PlayerName, GameSettings.AvatarIfUnlocked, Cosmetics.WornId(CosmeticCategory.Frame), Progress.Level, Friends.MyWeekPoints, true)
            };
            foreach (var f in Crew.Members) mates.Add((f.name, f.avatar, f.frame, f.level, Friends.PointsThisWeek(f), false));
            foreach (var r in mates.OrderByDescending(r => r.points).ThenBy(r => r.me ? 0 : 1))
            {
                var card = UIKit.Panel(content, new Vector2(1240f, 84f), new Vector2(0f, y - 42f),
                    r.me ? new Color(0.36f, 0.28f, 0.1f, 0.95f) : new Color(0f, 0f, 0f, 0.35f));
                Pin(card.rectTransform);
                Transform t = card.transform;
                Avatar(t, r.avatar, r.frame, r.name, new Vector2(-560f, 0f));
                UIKit.Label(t, (r.name ?? "?") + (r.me ? "  " + Loc.T("(you)") : ""), 28f, new Vector2(520f, 44f), new Vector2(-220f, 0f),
                    TextAlignmentOptions.Left, r.me ? UIKit.Gold : UIKit.Text, true).textWrappingMode = TextWrappingModes.NoWrap;
                if (r.level > 0) UIKit.Label(t, Loc.F("Lv {0}", r.level), 24f, new Vector2(130f, 40f), new Vector2(150f, 0f), TextAlignmentOptions.Center, UIKit.Muted, true);
                UIKit.Label(t, Loc.F("{0} pts", r.points.ToString("N0")), 30f, new Vector2(240f, 50f), new Vector2(470f, 0f), TextAlignmentOptions.Right, UIKit.Gold, true);
                y -= 94f;
            }
            if (mates.Count == 1)
            {
                Text(Loc.T("No Crewmates yet. Share your code, then play an online game together and they'll appear here."), 22f, UIKit.Muted, new Vector2(0f, y - 20f));
                y -= 50f;
            }

            // Every Crew you know of, ranked by this week's points.
            var board = Crew.Leaderboard();
            if (board.Count > 1)
            {
                y -= 10f;
                Text(Loc.T("Crew leaderboard this week"), 30f, UIKit.Gold, new Vector2(0f, y - 22f), true);
                y -= 56f;
                for (int i = 0; i < board.Count; i++)
                {
                    var c = board[i];
                    CrewRow(c.tag, c.name, c.colour, c.members, c.points, "#" + (i + 1), y, c.mine);
                    y -= 92f;
                }
            }
            Text(Loc.T("Crewmates' points update whenever you play together."), 20f, UIKit.Muted, new Vector2(0f, y - 30f));
            return -(y - 80f);
        }

        // One small box of the Crew's week: a heading, a big number and a note under it. Returns the box.
        private Transform StatBox(string heading, string value, string note, float x, float y)
        {
            var box = UIKit.Panel(content, new Vector2(290f, 150f), new Vector2(x, y - 75f), new Color(0f, 0f, 0f, 0.35f));
            Pin(box.rectTransform);
            Transform t = box.transform;
            UIKit.Label(t, heading, 22f, new Vector2(270f, 32f), new Vector2(0f, 50f), TextAlignmentOptions.Center, UIKit.Muted, true);
            UIKit.Label(t, value, 38f, new Vector2(270f, 50f), new Vector2(0f, 8f), TextAlignmentOptions.Center, UIKit.Gold, true);
            var n = UIKit.Label(t, note, 17f, new Vector2(270f, 26f), new Vector2(0f, -32f), TextAlignmentOptions.Center, UIKit.Muted);
            n.enableAutoSizing = true;
            n.fontSizeMin = 12f;
            n.fontSizeMax = 17f;
            return t;
        }

        // A Crew on a list: its rank (if any), tag and name, how many members you know of, and its points.
        private Transform CrewRow(string tag, string name, int colour, int members, int points, string rank, float y, bool mine = false)
        {
            var card = UIKit.Panel(content, new Vector2(1240f, 80f), new Vector2(0f, y - 40f),
                mine ? new Color(0.36f, 0.28f, 0.1f, 0.95f) : new Color(0f, 0f, 0f, 0.35f));
            Pin(card.rectTransform);
            Transform t = card.transform;
            if (rank != null) UIKit.Label(t, rank, 30f, new Vector2(90f, 50f), new Vector2(-560f, 0f), TextAlignmentOptions.Center, UIKit.Muted, true);
            var label = UIKit.Label(t, Crew.TagPrefix(tag, colour) + name, 28f, new Vector2(560f, 44f), new Vector2(-220f, 0f), TextAlignmentOptions.Left, mine ? UIKit.Gold : UIKit.Text, true);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            UIKit.Label(t, Loc.F(members == 1 ? "{0} member" : "{0} members", members), 22f, new Vector2(200f, 40f), new Vector2(170f, 0f), TextAlignmentOptions.Center, UIKit.Muted);
            UIKit.Label(t, Loc.F("{0} pts", points.ToString("N0")), 28f, new Vector2(200f, 44f), new Vector2(rank != null ? 470f : 350f, 0f), TextAlignmentOptions.Right, UIKit.Gold, true);
            return t;
        }

        // helpers

        private void Text(string text, float size, Color color, Vector2 pos, bool bold = false)
        {
            var t = UIKit.Label(content, text, size, new Vector2(1300f, size * 1.6f), pos, TextAlignmentOptions.Center, color, bold);
            t.textWrappingMode = TextWrappingModes.Normal;
            Pin(t.rectTransform);
        }

        // Positions inside the scrolling content are measured down from its top edge.
        private static void Pin(RectTransform rt)
        {
            Vector2 p = rt.anchoredPosition;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = p;
        }

        // A thin progress bar; returns the fill image.
        private static Image Bar(Transform parent, Vector2 size, Vector2 pos)
        {
            var bg = UIBuild.Image("Bar", parent, UIKit.PanelSprite, new Color(0f, 0f, 0f, 0.55f), size, pos);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 3f;
            var fill = UIBuild.Image("Fill", bg.transform, UIKit.PrimarySprite != null ? UIKit.PrimarySprite : UIKit.PanelSprite,
                UIKit.PrimarySprite != null ? Color.white : UIKit.Gold, size - new Vector2(6f, 6f), Vector2.zero);
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 3f;
            var rt = fill.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(3f, 0f);
            return fill;
        }

        private static void SetBar(Image fill, float width, float fraction)
        {
            var rt = fill.rectTransform;
            float inner = width - 6f;
            rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.y, inner * Mathf.Clamp01(fraction)), rt.sizeDelta.y);
            fill.enabled = fraction > 0.001f;
        }
    }
}
