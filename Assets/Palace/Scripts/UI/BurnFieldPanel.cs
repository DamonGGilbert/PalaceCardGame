using System;
using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Palace
{
    // Don't Get Burned: the four 10s are the burn cards. Turn over every other card, using the numbers to work out where they are. No clock, and never a guess.
    public sealed class BurnFieldPanel : MonoBehaviour
    {
        private const float CardW = 122f, CardH = 170f, StepX = 132f, StepY = 181f, AreaW = 840f, AreaH = 760f;
        private const int Flame = 8, HintsEach = 3; // the flame picture in EmojiArt; hints for each table

        private CardTheme cardTheme;
        private Transform box;
        private RectTransform grid;
        private BurnField field;
        private readonly BurnFieldTile[] tiles = new BurnFieldTile[BurnField.Cells];
        private TableFx fx;
        private TextMeshProUGUI left, message, prize;
        private Button hint, again;
        private Button[] modes;
        private bool marking, busy;
        private int hints, table;

        public static BurnFieldPanel Open(Transform parent, CardTheme cards)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var layer = UIKit.Layer(canvas != null ? canvas.rootCanvas.transform : parent, "BurnField", UIKit.Scrim);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<BurnFieldPanel>();
            panel.cardTheme = cards;
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            box = UIKit.FullPanel(layer, new Vector2(1500f, 860f));
            var under = UIKit.Panel(box, new Vector2(AreaW, AreaH), new Vector2(-300f, 0f), new Color(0f, 0f, 0f, 0.35f));
            grid = UIBuild.Rect("Grid", under.transform, new Vector2(AreaW, AreaH), Vector2.zero);
            var stage = UIBuild.Rect("Burn", under.transform, new Vector2(AreaW, AreaH), Vector2.zero); // the burn plays over the cards
            stage.gameObject.AddComponent<RectMask2D>();
            fx = TableFx.AttachTo(stage, cardTheme);

            const float x = 428f, w = 580f;
            UIKit.Label(box, "Don't Get Burned", 46f, new Vector2(w, 60f), new Vector2(x, 362f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(box, "The four 10s burn! Turn over every other card. A number says how many 10s touch it, corners too.", 25f, new Vector2(w, 104f), new Vector2(x, 276f),
                TextAlignmentOptions.Center, UIKit.Text).textWrappingMode = TextWrappingModes.Normal;
            var pill = UIKit.Panel(box, new Vector2(440f, 66f), new Vector2(x, 178f), new Color(0f, 0f, 0f, 0.4f));
            UIBuild.Image("Flame", pill.transform, EmojiArt.Get(Flame), Color.white, new Vector2(48f, 48f), new Vector2(-180f, 0f)).raycastTarget = false;
            left = UIKit.Label(pill.transform, "", 27f, new Vector2(350f, 46f), new Vector2(26f, 0f), TextAlignmentOptions.Center, UIKit.Gold, true);
            modes = UIKit.Segmented(box, new[] { "Turn over", "Mark" }, 0, new Vector2(w, 84f), new Vector2(x, 86f), i => marking = i == 1);
            UIKit.Label(box, "You can also hold a card to mark it.", 21f, new Vector2(w, 32f), new Vector2(x, 26f), TextAlignmentOptions.Center, UIKit.Muted);
            message = UIKit.Label(box, "", 32f, new Vector2(w, 92f), new Vector2(x, -52f), TextAlignmentOptions.Center, UIKit.Text, true);
            message.textWrappingMode = TextWrappingModes.Normal;
            prize = UIKit.Label(box, "", 23f, new Vector2(w, 36f), new Vector2(x, -124f), TextAlignmentOptions.Center, UIKit.Muted);
            hint = UIKit.Button(box, "Hint", new Vector2(280f, 82f), new Vector2(x - 148f, -214f), Hint, false, 28f);
            again = UIKit.Button(box, "New table", new Vector2(280f, 82f), new Vector2(x + 148f, -214f), NewTable, false, 28f);
            UIKit.Button(box, "Close", new Vector2(260f, 72f), new Vector2(x, -336f), Close, false, 30f);
            NewTable();
            StartCoroutine(UIMotion.Appear(box));
            StartCoroutine(GetBurnReady());
        }

        // Draws the pictures of the burn you have on, once the screen is up, so it plays smoothly later.
        private static IEnumerator GetBurnReady()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            BurnArt.Warm(Cosmetics.EffectStyle);
        }

        private void Close()
        {
            DailyGamesPanel.Open(transform.parent, cardTheme);
            Destroy(gameObject);
        }

        private void NewTable()
        {
            if (busy) return;
            table++;
            field = new BurnField(UnityEngine.Random.Range(1, int.MaxValue));
            hints = HintsEach;
            foreach (Transform c in grid) Destroy(c.gameObject);
            for (int i = 0; i < tiles.Length; i++)
            {
                var at = new Vector2((i % BurnField.Columns - (BurnField.Columns - 1) * 0.5f) * StepX, ((BurnField.Rows - 1) * 0.5f - i / BurnField.Columns) * StepY);
                var hit = UIBuild.Image("Card " + i, grid, null, Color.clear, new Vector2(StepX, StepY), at); // the whole square can be tapped
                hit.raycastTarget = true;
                int cell = i;
                tiles[i] = hit.gameObject.AddComponent<BurnFieldTile>();
                tiles[i].Tapped = () => Tap(cell);
                tiles[i].Held = () => Mark(cell);
                ShowBack(cell);
            }
            message.color = UIKit.Text;
            message.text = Loc.T("Turn over any card to start. The first one is always safe.");
            UIKit.SetButtonLabel(again, "New table");
            UIKit.SetButtonStyle(again, false);
            marking = false;
            for (int b = 0; b < modes.Length; b++) UIKit.SetButtonStyle(modes[b], b == 0);
            Refresh();
        }

        private void Refresh()
        {
            left.text = Loc.F("10s to find: {0}", Mathf.Max(0, BurnField.BurnCards - field.Marks));
            prize.text = DailyGames.CanFieldPay ? Loc.F("Your first cleared table today: {0} coins", DailyGames.FieldPrize) : Loc.T("Today's prize is won. Play on for fun!");
            hint.interactable = !busy && field.State == BurnField.Result.Playing && hints > 0 && field.SafeLeft < BurnField.Cells - BurnField.BurnCards;
            UIKit.SetButtonLabel(hint, Loc.F("Hint ({0})", hints));
        }

        private void Tap(int cell)
        {
            if (busy || field.State != BurnField.Result.Playing) return;
            if (marking) { Mark(cell); return; }
            if (field.IsMarked(cell))
            {
                message.text = Loc.T("That card is marked. Hold it to take the mark off.");
                return;
            }
            Turn(cell);
        }

        private void Mark(int cell)
        {
            if (busy || !field.ToggleMark(cell)) return;
            AudioManager.Play(Sfx.Select, 0.6f);
            Haptics.Buzz();
            ShowBack(cell);
            Refresh();
        }

        private void Turn(int cell)
        {
            var turned = field.Turn(cell);
            if (turned.Count == 0) return;
            AudioManager.Play(Sfx.CardDraw, 0.8f);
            if (field.State == BurnField.Result.Burned) { StartCoroutine(Burned(cell)); return; }
            float gap = Mathf.Min(0.022f, 0.35f / turned.Count);
            for (int i = 0; i < turned.Count; i++) Flip(turned[i], i * gap);
            if (field.State == BurnField.Result.Cleared) { StartCoroutine(Cleared(turned.Count * gap + 0.25f)); return; }
            message.color = UIKit.Text;
            message.text = Loc.F("{0} safe cards to go", field.SafeLeft);
            Refresh();
        }

        // Shows a card that the numbers prove is safe, and glows until it's turned over.
        private void Hint()
        {
            int cell = field.SafeCard();
            if (busy || hints <= 0 || cell < 0) return;
            hints--;
            ShowBack(cell);
            var glow = UIBuild.Image("Glow", tiles[cell].Face, cardTheme.glow != null ? cardTheme.glow : FxSprites.Dot, UIKit.Gold, new Vector2(CardW * 1.24f, CardH * 1.2f), Vector2.zero);
            glow.raycastTarget = false;
            glow.transform.SetAsFirstSibling();
            tiles[cell].Face.gameObject.AddComponent<Pulse>();
            message.color = UIKit.Text;
            message.text = Loc.T("The glowing card is safe.");
            Refresh();
        }

        private IEnumerator Burned(int cell)
        {
            busy = true;
            Refresh();
            Flip(cell, 0f);
            yield return new WaitForSecondsRealtime(0.18f);
            AudioManager.Play(Sfx.Burn, 0.7f);
            Haptics.Buzz();
            Glow(cell, new Color(1f, 0.4f, 0.08f, 0.8f));
            message.color = new Color(1f, 0.6f, 0.35f);
            message.text = Loc.T("Burned! That was a 10.");
            yield return new WaitForSecondsRealtime(0.5f);
            int shown = 0;
            for (int i = 0; i < BurnField.Cells; i++) if (field.IsBurn(i) && i != cell) Flip(i, shown++ * 0.05f);
            yield return new WaitForSecondsRealtime(0.9f);
            if (UIMotion.Enabled) yield return BurnEverything(); // with animations off the cards just stay showing
            Finish("TRY AGAIN");
        }

        // Every card sweeps into one pile, and the pile burns in the style you have on.
        private IEnumerator BurnEverything()
        {
            foreach (Transform t in grid) foreach (Transform c in t) if (c.name == "Heat") Destroy(c.gameObject);
            AudioManager.Play(Sfx.Whoosh, 0.5f);
            var pile = new Vector2(0f, -40f);
            var from = new Vector2[tiles.Length];
            for (int i = 0; i < tiles.Length; i++) from[i] = ((RectTransform)tiles[i].transform).anchoredPosition;
            const float seconds = 0.45f;
            for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < tiles.Length; i++)
                {
                    float k = Mathf.Clamp01(time / seconds * 1.35f - 0.35f * (i % 7) / 6f), go = k * k * (3f - 2f * k);
                    ((RectTransform)tiles[i].transform).anchoredPosition = Vector2.Lerp(from[i], pile, go);
                    tiles[i].transform.localEulerAngles = new Vector3(0f, 0f, (i * 37 % 50 - 25) * go);
                }
                yield return null;
            }
            foreach (var tile in tiles) tile.gameObject.SetActive(false);
            var cards = new List<Card> { new Card(9001, Rank.Three, (Suit)(table % 4)), new Card(9002, Rank.Four, (Suit)((table + 1) % 4)) };
            for (int i = 0; i < 4; i++) cards.Add(new Card(9003 + i, Rank.Ten, (Suit)i)); // four 10s burn the pile, as in the real game
            FxStyle style = Cosmetics.EffectStyle;
            AudioManager.Play(Sfx.Burn, TableFx.BurnVolume(style));
            yield return fx.Burn(cards, pile, 0.92f, style);
        }

        private IEnumerator Cleared(float wait)
        {
            busy = true;
            int coins = DailyGames.ClearedField(); // paid straight away, so closing the game now loses nothing
            Refresh();
            yield return new WaitForSecondsRealtime(wait);
            AudioManager.Play(Sfx.Win, 0.7f);
            Haptics.Buzz();
            message.color = UIKit.Gold;
            message.text = coins > 0 ? Loc.T("Table cleared!") + "\n" + Loc.F("+{0} coins", coins) : Loc.T("Table cleared!");
            int shown = 0;
            for (int i = 0; i < BurnField.Cells; i++)
                if (field.IsBurn(i)) { Flip(i, shown * 0.06f); Glow(i, new Color(1f, 0.78f, 0.25f, 0.6f)); shown++; }
            yield return new WaitForSecondsRealtime(0.8f);
            Finish("PLAY AGAIN");
        }

        private void Finish(string label)
        {
            busy = false;
            UIKit.SetButtonLabel(again, label);
            UIKit.SetButtonStyle(again, true);
            Refresh();
        }

        // The card's face-down side, with a flame on it if it's marked.
        private void ShowBack(int cell)
        {
            Transform face = tiles[cell].Fresh(new Vector2(CardW, CardH));
            DailyGamesPanel.Back(face, Vector2.zero, CardW, CardH);
            if (!field.IsMarked(cell)) return;
            UIBuild.Image("Shade", face, UIKit.CircleSprite, new Color(0f, 0f, 0f, 0.62f), new Vector2(98f, 98f), Vector2.zero).raycastTarget = false;
            UIBuild.Image("Mark", face, EmojiArt.Get(Flame), Color.white, new Vector2(78f, 78f), new Vector2(0f, 2f)).raycastTarget = false;
        }

        private void ShowFace(int cell)
        {
            Transform face = tiles[cell].Fresh(new Vector2(CardW, CardH));
            bool burn = field.IsBurn(cell);
            int n = field.Number(cell);
            if (!burn && n == 0) // nothing near it: the card is lifted away
            {
                var gap = UIBuild.Image("Gap", face, UIKit.PanelSprite, new Color(0f, 0f, 0f, 0.28f), new Vector2(CardW - 12f, CardH - 12f), Vector2.zero);
                gap.type = Image.Type.Sliced;
                gap.raycastTarget = false;
                return;
            }
            if (burn) // one of the four 10s, in the player's own deck
            {
                DailyGamesPanel.RealCard(face, cardTheme, new Card(-1, Rank.Ten, BurnSuit(cell)), CardH);
                UIBuild.Image("Flame", face, EmojiArt.Get(Flame), Color.white, new Vector2(92f, 92f), Vector2.zero).raycastTarget = false;
                return;
            }
            // a card from the player's own deck, with the number in its suit's colour
            var suit = (Suit)((cell * 7 + table) % 4);
            DailyGamesPanel.NumberCard(face, cardTheme, n, suit, new Vector2(CardW, CardH), Color.white, 14f);
            UIBuild.Image("Flame", face, EmojiArt.Get(Flame), new Color(1f, 1f, 1f, 0.9f), new Vector2(34f, 34f), new Vector2(0f, -52f)).raycastTarget = false;
        }

        // The burn cards are the 10 of each suit.
        private Suit BurnSuit(int cell)
        {
            int before = 0;
            for (int i = 0; i < cell; i++) if (field.IsBurn(i)) before++;
            return (Suit)(before % 4);
        }

        private void Flip(int cell, float wait) => StartCoroutine(FlipRoutine(cell, wait));

        private IEnumerator FlipRoutine(int cell, float wait)
        {
            int mine = table;
            const float half = 0.09f;
            if (UIMotion.Enabled)
            {
                if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
                for (float t = 0f; t < half && mine == table; t += Time.unscaledDeltaTime)
                {
                    tiles[cell].Face.localScale = new Vector3(1f - t / half, 1f, 1f);
                    yield return null;
                }
            }
            if (mine != table) yield break; // a new table was dealt meanwhile
            ShowFace(cell);
            if (!UIMotion.Enabled) yield break;
            for (float t = 0f; t < half && mine == table; t += Time.unscaledDeltaTime)
            {
                tiles[cell].Face.localScale = new Vector3(t / half, 1f, 1f);
                yield return null;
            }
            if (mine == table) tiles[cell].Face.localScale = Vector3.one;
        }

        private void Glow(int cell, Color colour)
        {
            var glow = UIBuild.Image("Heat", tiles[cell].transform, FxSprites.Dot, colour, new Vector2(CardW * 2.1f, CardH * 1.7f), Vector2.zero);
            glow.raycastTarget = false;
            glow.transform.SetAsFirstSibling();
            glow.gameObject.AddComponent<Pulse>();
        }

        // Testing only: plays safe cards until the table is cleared, or turns over a burn card near the end. Returns when it's over.
        public IEnumerator TestPlay(Action<string> shot, bool lose)
        {
            shot("start");
            yield return new WaitForSecondsRealtime(0.3f);
            tiles[8].Tapped();
            yield return new WaitForSecondsRealtime(0.8f);
            shot("first");
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0, n = 0; i < BurnField.Cells && n < 2; i++) if (field.IsBurn(i)) { tiles[i].Held(); n++; }
            Hint();
            yield return new WaitForSecondsRealtime(0.4f);
            shot("marks");
            yield return new WaitForSecondsRealtime(0.3f);
            while (field.State == BurnField.Result.Playing)
            {
                int cell = field.SafeCard();
                if (lose && field.SafeLeft < 99) for (int i = 0; i < BurnField.Cells; i++) if (field.IsBurn(i) && !field.IsMarked(i)) cell = i;
                tiles[cell].Tapped();
                yield return new WaitForSecondsRealtime(0.08f);
            }
            if (lose) for (int i = 0; i < 8; i++) { yield return new WaitForSecondsRealtime(0.45f); shot("burn_" + i); }
            yield return new WaitForSecondsRealtime(2.2f);
            shot("end");
            yield return new WaitForSecondsRealtime(0.4f);
            Debug.Log("[BurnField] ended " + field.State + ", safe cards left " + field.SafeLeft + ", busy " + busy);
        }
    }

    // One card on a minigame's table: a tap plays it; holding it (or a right click) marks it, where the game has marks.
    public sealed class BurnFieldTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const float HoldFor = 0.38f;

        public Action Tapped, Held;
        public string Look; // what the card shows now, for screens that only redraw changes
        public RectTransform Face { get; private set; }

        private float downAt = -1f;
        private bool held;

        // An empty holder for the card's new side.
        public Transform Fresh(Vector2 size)
        {
            if (Face != null) Destroy(Face.gameObject);
            return Face = UIBuild.Rect("Face", transform, size, Vector2.zero);
        }

        public void OnPointerDown(PointerEventData e)
        {
            held = false;
            downAt = e.button == PointerEventData.InputButton.Left ? Time.unscaledTime : -1f;
        }

        public void OnPointerUp(PointerEventData e) => downAt = -1f;
        public void OnPointerExit(PointerEventData e) => downAt = -1f;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) Held?.Invoke();
            else if (!held) Tapped?.Invoke();
        }

        private void Update()
        {
            if (Held == null || downAt < 0f || Time.unscaledTime - downAt < HoldFor) return;
            downAt = -1f;
            held = true;
            Held?.Invoke();
        }
    }
}
