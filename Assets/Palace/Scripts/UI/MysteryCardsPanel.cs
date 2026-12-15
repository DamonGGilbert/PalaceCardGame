using System.Collections;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The Mystery cards screen: three slots (locked until levels 10 and 20), "Place a card" when a pick is waiting
    /// (choose one of five face-down cards), a countdown on each placed card, and "Turn over!" once it's ready,
    /// which shows the card and its prize. See <see cref="MysteryCards"/> for the rules.
    /// </summary>
    public sealed class MysteryCardsPanel : MonoBehaviour
    {
        private const float CardW = 190f, CardH = 266f, SlotGap = 360f;

        private CardTheme cardTheme;
        private Transform box;
        private RectTransform slotsRoot, chooser;
        private TextMeshProUGUI subtitle, result;
        private readonly TextMeshProUGUI[] timers = new TextMeshProUGUI[MysteryCards.MaxSlots];
        private readonly (bool shown, Card card)[] revealed = new (bool, Card)[MysteryCards.MaxSlots];

        /// <param name="cards">The card look to turn cards over with (the deck chosen in Customise).</param>
        public static MysteryCardsPanel Open(Transform parent, CardTheme cards)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform : parent;
            var layer = UIKit.Layer(root, "MysteryCards", UIKit.Scrim);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<MysteryCardsPanel>();
            panel.cardTheme = cards;
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            box = UIKit.Panel(layer, new Vector2(1180f, 820f), Vector2.zero).transform;
            UIKit.Label(box, "Mystery cards", 50f, new Vector2(900f, 70f), new Vector2(0f, 355f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.InfoButton(box, new Vector2(530f, 355f), "Mystery cards", MysteryCards.InfoText());
            subtitle = UIKit.Label(box, "", 26f, new Vector2(1080f, 44f), new Vector2(0f, 292f), TextAlignmentOptions.Center, UIKit.Text);
            slotsRoot = UIBuild.Rect("Slots", box, new Vector2(1100f, 480f), new Vector2(0f, 20f));
            result = UIKit.Label(box, "", 30f, new Vector2(1100f, 50f), new Vector2(0f, -258f), TextAlignmentOptions.Center, UIKit.Gold, true);
            var foot = UIKit.Label(box, Loc.F("Finish games to earn picks. Place a card face down and it turns over after {0} hours: the higher the card, the better the prize.", MysteryCards.RevealHours),
                21f, new Vector2(1080f, 56f), new Vector2(0f, -305f), TextAlignmentOptions.Center, UIKit.Muted);
            foot.textWrappingMode = TextWrappingModes.Normal;
            UIKit.Button(box, "Close", new Vector2(260f, 76f), new Vector2(0f, -365f), () => Destroy(gameObject), false, 30f);

            MysteryCards.Changed += Rebuild;
            Rebuild();
            StartCoroutine(Tick());
            StartCoroutine(UIMotion.Appear(box));
        }

        private void OnDestroy() => MysteryCards.Changed -= Rebuild;

        private IEnumerator Tick()
        {
            bool wasReady = false;
            while (true)
            {
                yield return new WaitForSecondsRealtime(1f);
                bool ready = MysteryCards.ReadyCount > 0;
                if (ready != wasReady) { wasReady = ready; Rebuild(); continue; }
                for (int i = 0; i < MysteryCards.MaxSlots; i++)
                    if (timers[i] != null && MysteryCards.IsFilled(i) && !MysteryCards.IsReady(i)) timers[i].text = Countdown(i);
            }
        }

        private static string Countdown(int slot)
        {
            var left = MysteryCards.TimeLeft(slot);
            return Loc.F("Turns over in {0}h {1}m", (int)left.TotalHours, left.Minutes);
        }

        private void Rebuild()
        {
            if (this == null || slotsRoot == null) return;
            foreach (Transform c in slotsRoot) Destroy(c.gameObject);
            int picks = MysteryCards.Picks;
            subtitle.text = picks > 0
                ? (picks == 1 ? Loc.T("You have a pick to place!") : Loc.F("You have {0} picks to place!", picks))
                : Loc.T("Finish a game to earn your next pick.");

            for (int i = 0; i < MysteryCards.MaxSlots; i++)
            {
                timers[i] = null;
                float x = (i - 1) * SlotGap;
                var frame = UIKit.Panel(slotsRoot, new Vector2(320f, 460f), new Vector2(x, 0f), new Color(0f, 0f, 0f, 0.35f));
                Transform t = frame.transform;
                UIKit.Label(t, Loc.F("Slot {0}", i + 1), 24f, new Vector2(300f, 36f), new Vector2(0f, 200f), TextAlignmentOptions.Center, UIKit.Muted, true);

                if (revealed[i].shown)
                {
                    Face(t, revealed[i].card, new Vector2(0f, 30f));
                    continue;
                }
                if (!MysteryCards.IsUnlocked(i))
                {
                    Back(t, new Vector2(0f, 30f), new Color(0.25f, 0.25f, 0.25f, 0.9f));
                    UIKit.Label(t, Loc.F("Unlocks at level {0}", MysteryCards.UnlockLevel(i)), 24f, new Vector2(300f, 60f), new Vector2(0f, -150f),
                        TextAlignmentOptions.Center, UIKit.Text, true).textWrappingMode = TextWrappingModes.Normal;
                    continue;
                }
                if (!MysteryCards.IsFilled(i))
                {
                    var empty = UIBuild.Image("Empty", t, UIKit.PanelSprite, new Color(1f, 1f, 1f, 0.08f), new Vector2(CardW, CardH), new Vector2(0f, 30f));
                    empty.type = Image.Type.Sliced;
                    if (MysteryCards.CanPlace)
                        UIKit.Button(t, "Place a card", new Vector2(250f, 64f), new Vector2(0f, -170f), OpenChooser, true, 24f);
                    else
                        UIKit.Label(t, "Empty", 24f, new Vector2(300f, 40f), new Vector2(0f, -170f), TextAlignmentOptions.Center, UIKit.Muted);
                    continue;
                }
                int slot = i;
                if (MysteryCards.IsReady(i))
                {
                    var glow = UIBuild.Image("Glow", t, FxSprites.Dot, new Color(1f, 0.8f, 0.3f, 0.8f), new Vector2(CardW * 1.7f, CardH * 1.5f), new Vector2(0f, 30f));
                    glow.raycastTarget = false;
                    glow.gameObject.AddComponent<Pulse>().Amount = 0.08f;
                    Back(t, new Vector2(0f, 30f), Color.white);
                    UIKit.Button(t, "Turn over!", new Vector2(250f, 64f), new Vector2(0f, -170f), () => RevealSlot(slot), true, 26f);
                }
                else
                {
                    Back(t, new Vector2(0f, 30f), Color.white);
                    timers[i] = UIKit.Label(t, Countdown(i), 22f, new Vector2(300f, 40f), new Vector2(0f, -170f), TextAlignmentOptions.Center, UIKit.Text, true);
                }
            }
        }

        /// <summary>The player's card back (the one they've chosen in Customise).</summary>
        private Image Back(Transform parent, Vector2 pos, Color tint)
        {
            Sprite back = Cosmetics.Back != null ? Cosmetics.Back.Back : null;
            if (back == null && CosmeticLibrary.Instance != null && CosmeticLibrary.Instance.backs.Count > 0) back = CosmeticLibrary.Instance.backs[0].Back;
            var img = UIBuild.Image("Back", parent, back, back != null ? tint : new Color(0.5f, 0.15f, 0.12f), new Vector2(CardW, CardH), pos);
            img.preserveAspect = true;
            return img;
        }

        /// <summary>A turned-over card, exactly as it looks in a game with the player's chosen cards, plus what it gave.</summary>
        private void Face(Transform parent, Card card, Vector2 pos)
        {
            CardView face = CardFactory.Spawn(null, cardTheme, parent);
            face.SetInteractable(false);
            face.ShowCard(card, true);
            var rt = (RectTransform)face.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.localScale = Vector3.one * (CardH / CardView.Height);
            foreach (var g in face.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            UIKit.Label(parent, MysteryCards.PrizeFor(card.Rank), 22f, new Vector2(300f, 60f), new Vector2(0f, -170f), TextAlignmentOptions.Center, UIKit.Gold, true)
                .textWrappingMode = TextWrappingModes.Normal;
        }

        private void RevealSlot(int slot)
        {
            var (card, line) = MysteryCards.Reveal(slot);
            if (line == null) return;
            revealed[slot] = (true, card);
            AudioManager.Play(card.Rank >= Rank.King ? Sfx.Win : Sfx.CardDraw, 0.9f);
            Haptics.Buzz();
            Rebuild();
            result.text = line;
            StartCoroutine(UIMotion.PopIn(new[] { result.transform }));
        }

        // ------------------------------------------------------------------ choosing a card

        private void OpenChooser()
        {
            if (chooser != null || !MysteryCards.CanPlace) return;
            chooser = UIBuild.Rect("Chooser", box, new Vector2(1180f, 820f), Vector2.zero);
            var dim = UIBuild.Image("Dim", chooser, null, new Color(0.10f, 0.065f, 0.035f, 1f), new Vector2(1150f, 790f), Vector2.zero); // solid, so the slots behind don't show through

            dim.raycastTarget = true;
            UIKit.Label(chooser, "Choose a card", 44f, new Vector2(900f, 60f), new Vector2(0f, 250f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(chooser, Loc.F("It goes into a slot face down and turns over in {0} hours.", MysteryCards.RevealHours), 24f,
                new Vector2(1000f, 40f), new Vector2(0f, 195f), TextAlignmentOptions.Center, UIKit.Muted);
            for (int i = 0; i < MysteryCards.Choices; i++)
            {
                var back = Back(chooser, new Vector2((i - 2) * 210f, 0f), Color.white);
                back.raycastTarget = true;
                var button = back.gameObject.AddComponent<Button>();
                back.gameObject.AddComponent<ButtonBounce>();
                var bob = back.gameObject.AddComponent<Bob>();
                bob.Height = 6f; bob.Degrees = 2f; bob.Speed = 0.5f; bob.Phase = i * 0.7f;
                button.onClick.AddListener(Choose);
            }
            UIKit.Button(chooser, "Not now", new Vector2(240f, 70f), new Vector2(0f, -250f), CloseChooser, false, 26f);
        }

        private void Choose()
        {
            int slot = MysteryCards.Place();
            CloseChooser();
            if (slot < 0) return;
            AudioManager.Play(Sfx.CardDraw, 0.9f);
            result.text = Loc.F("Placed! It turns over in {0} hours.", MysteryCards.RevealHours);
        }

        private void CloseChooser()
        {
            if (chooser != null) Destroy(chooser.gameObject);
            chooser = null;
        }

        /// <summary>Testing only: show a card turned over in the first slot (no prize is paid).</summary>
        public void TestShowFace(Card card)
        {
            revealed[0] = (true, card);
            Rebuild();
        }

        /// <summary>Testing only: open the card chooser.</summary>
        public void TestOpenChooser() => OpenChooser();
    }
}
