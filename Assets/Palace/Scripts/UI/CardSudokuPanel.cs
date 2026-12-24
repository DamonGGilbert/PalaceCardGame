using System;
using System.Collections;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Card Sudoku: one 6 x 6 puzzle a day, played with your own cards. No clock; a half-finished puzzle is kept until midnight.
    public sealed class CardSudokuPanel : MonoBehaviour
    {
        private const float CardW = 88f, CardH = 117f, StepX = 98f, StepY = 122f, BoxGap = 14f, AreaW = 660f, AreaH = 776f;
        private static readonly Color Wrong = new Color(1f, 0.55f, 0.48f), Fixed = new Color(0.8f, 0.8f, 0.8f), FixedDark = new Color(0.8f, 0.85f, 0.95f, 0.5f), Same = new Color(1f, 0.88f, 0.5f);

        private CardTheme cardTheme;
        private Transform box;
        private CardSudoku puzzle;
        private readonly BurnFieldTile[] tiles = new BurnFieldTile[CardSudoku.Cells];
        private readonly CanvasGroup[] pads = new CanvasGroup[CardSudoku.Size];
        private TextMeshProUGUI message, prize;
        private Button clear, hint, again;
        private int picked = -1, hints, day;
        private bool daily, busy;

        public static CardSudokuPanel Open(Transform parent, CardTheme cards)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var layer = UIKit.Layer(canvas != null ? canvas.rootCanvas.transform : parent, "CardSudoku", UIKit.Scrim);
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<CardSudokuPanel>();
            panel.cardTheme = cards;
            panel.Build(layer);
            return panel;
        }

        private void Build(RectTransform layer)
        {
            box = UIKit.FullPanel(layer, new Vector2(1500f, 860f));
            var under = UIKit.Panel(box, new Vector2(AreaW, AreaH), new Vector2(-370f, 0f), new Color(0f, 0f, 0f, 0.35f)).transform;
            for (int b = 0; b < CardSudoku.Size; b++) // a lighter panel behind each box of six
            {
                int first = b / 2 * CardSudoku.Size * CardSudoku.BoxRows + b % 2 * CardSudoku.BoxColumns;
                Vector2 middle = (Place(first) + Place(first + CardSudoku.Size + 2)) * 0.5f;
                UIKit.Panel(under, new Vector2(StepX * 3f + 6f, StepY * 2f + 6f), middle, new Color(1f, 0.85f, 0.55f, 0.16f)).raycastTarget = false;
            }
            for (int i = 0; i < CardSudoku.Cells; i++)
            {
                int cell = i;
                var hit = UIBuild.Image("Card " + i, under, null, Color.clear, new Vector2(StepX, StepY), Place(i));
                hit.raycastTarget = true;
                tiles[i] = hit.gameObject.AddComponent<BurnFieldTile>();
                tiles[i].Tapped = () => Pick(cell);
            }

            const float x = 346f, w = 720f;
            UIKit.Label(box, "Card Sudoku", 46f, new Vector2(w, 60f), new Vector2(x, 362f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(box, "Put 1 to 6 once in every row, column and box of six.", 25f, new Vector2(w, 72f), new Vector2(x, 292f),
                TextAlignmentOptions.Center, UIKit.Text).textWrappingMode = TextWrappingModes.Normal;
            message = UIKit.Label(box, "", 30f, new Vector2(w, 84f), new Vector2(x, 208f), TextAlignmentOptions.Center, UIKit.Text, true);
            message.textWrappingMode = TextWrappingModes.Normal;
            for (int n = 1; n <= CardSudoku.Size; n++)
            {
                int number = n;
                var hit = UIBuild.Image("Number " + n, box, null, Color.clear, new Vector2(116f, 158f), new Vector2(x + (n - 3.5f) * 118f, 78f));
                hit.raycastTarget = true;
                hit.gameObject.AddComponent<BurnFieldTile>().Tapped = () => Put(number);
                hit.gameObject.AddComponent<ButtonBounce>();
                pads[n - 1] = hit.gameObject.AddComponent<CanvasGroup>();
                DailyGamesPanel.NumberCard(hit.transform, cardTheme, n, SuitOf(n), new Vector2(106f, 146f), Color.white);
            }
            prize = UIKit.Label(box, "", 23f, new Vector2(w, 36f), new Vector2(x, -44f), TextAlignmentOptions.Center, UIKit.Muted);
            clear = UIKit.Button(box, "Clear card", new Vector2(300f, 82f), new Vector2(x - 158f, -118f), () => Put(0), false, 28f);
            hint = UIKit.Button(box, "Hint", new Vector2(300f, 82f), new Vector2(x + 158f, -118f), Hint, false, 28f);
            again = UIKit.Button(box, "Start again", new Vector2(300f, 82f), new Vector2(x, -220f), Again, false, 28f);
            UIKit.Button(box, "Close", new Vector2(260f, 72f), new Vector2(x, -336f), Close, false, 30f);
            Deal(DailyGames.CanSudokuPay);
            StartCoroutine(UIMotion.Appear(box));
        }

        private static Vector2 Place(int cell)
        {
            int c = cell % CardSudoku.Size, r = cell / CardSudoku.Size;
            return new Vector2((c - 2.5f) * StepX + (c / CardSudoku.BoxColumns - 0.5f) * BoxGap, (2.5f - r) * StepY - (r / CardSudoku.BoxRows - 1) * BoxGap);
        }

        // Each number always has the same suit, so it's easy to spot.
        internal static Suit SuitOf(int number) => new[] { Suit.Hearts, Suit.Spades, Suit.Diamonds, Suit.Clubs, Suit.Hearts, Suit.Spades }[number - 1];

        private void Close()
        {
            DailyGamesPanel.Open(transform.parent, cardTheme);
            Destroy(gameObject);
        }

        // Today's puzzle (as it was left), or a new one just for fun.
        private void Deal(bool today)
        {
            daily = today;
            day = Progress.Today;
            hints = DailyGames.SudokuHints;
            puzzle = new CardSudoku(today ? day : UnityEngine.Random.Range(100000, int.MaxValue));
            if (today)
            {
                var (saved, left) = DailyGames.SavedSudoku;
                puzzle.Load(saved);
                hints = left;
            }
            picked = -1;
            message.color = UIKit.Text;
            message.text = Loc.T("Tap a face-down card, then choose its number.");
            UIKit.SetButtonLabel(again, "Start again");
            UIKit.SetButtonStyle(again, false);
            Refresh();
        }

        private void Again()
        {
            if (busy) return;
            if (puzzle.Done) { Deal(DailyGames.CanSudokuPay); return; }
            for (int i = 0; i < CardSudoku.Cells; i++) puzzle.Set(i, 0);
            picked = -1;
            Keep();
            Say("Tap a face-down card, then choose its number.");
            Refresh();
        }

        private void Keep()
        {
            if (daily) DailyGames.SaveSudoku(day, puzzle.Save(), hints);
        }

        private void Say(string text)
        {
            message.color = UIKit.Text;
            message.text = Loc.T(text);
        }

        private void Pick(int cell)
        {
            if (busy || puzzle.Done) return;
            picked = cell;
            AudioManager.Play(Sfx.Select, 0.5f);
            Refresh();
        }

        private void Put(int number)
        {
            if (busy || puzzle.Done) return;
            if (picked < 0 || puzzle.IsGiven(picked))
            {
                Say(picked < 0 ? "Tap a card on the table first." : "That card can't be changed. Choose a face-down one.");
                return;
            }
            if (!puzzle.Set(picked, number)) return;
            AudioManager.Play(Sfx.CardDraw, 0.7f);
            Haptics.Buzz();
            Keep();
            if (number > 0 && puzzle.Clashes(picked)) Say("Already in the same row, column or box!");
            else Say(number == 0 ? "Tap a face-down card, then choose its number." : "");
            Changed(picked);
        }

        private void Hint()
        {
            if (busy || hints <= 0 || puzzle.Done) return;
            int cell = puzzle.Hint();
            if (cell < 0) return;
            hints--;
            picked = cell;
            AudioManager.Play(Sfx.CardDraw, 0.7f);
            Keep();
            Say("This card is now right.");
            Changed(cell);
        }

        private void Changed(int cell)
        {
            Refresh();
            if (UIMotion.Enabled) StartCoroutine(Pop(tiles[cell].Face, 0f));
            if (puzzle.Done) StartCoroutine(Won());
        }

        private IEnumerator Won()
        {
            busy = true;
            int coins = daily ? DailyGames.FinishSudoku(day) : 0; // paid straight away, so closing the game now loses nothing
            picked = -1;
            Refresh();
            yield return new WaitForSecondsRealtime(0.25f);
            AudioManager.Play(Sfx.Win, 0.7f);
            Haptics.Buzz();
            message.color = UIKit.Gold;
            message.text = coins > 0 ? Loc.T("Puzzle finished!") + "\n" + Loc.F("+{0} coins", coins) : Loc.T("Puzzle finished!");
            if (UIMotion.Enabled) // a wave across the cards
                for (int i = 0; i < CardSudoku.Cells; i++) StartCoroutine(Pop(tiles[i].Face, (i % 6 + i / 6) * 0.05f));
            yield return new WaitForSecondsRealtime(0.8f);
            busy = false;
            UIKit.SetButtonLabel(again, "New puzzle");
            UIKit.SetButtonStyle(again, true);
            Refresh();
        }

        private static IEnumerator Pop(RectTransform face, float wait)
        {
            if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
            const float seconds = 0.24f;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                if (face == null) yield break; // drawn again meanwhile
                face.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(t / seconds * Mathf.PI));
                yield return null;
            }
            if (face != null) face.localScale = Vector3.one;
        }

        private void Refresh()
        {
            for (int i = 0; i < CardSudoku.Cells; i++) Show(i);
            bool playing = !busy && !puzzle.Done;
            for (int n = 1; n <= CardSudoku.Size; n++) pads[n - 1].alpha = playing && puzzle.Count(n) < CardSudoku.Size ? 1f : 0.4f; // all six of it are down
            clear.interactable = playing && picked >= 0 && !puzzle.IsGiven(picked) && puzzle.At(picked) > 0;
            hint.interactable = playing && hints > 0;
            again.interactable = !busy;
            UIKit.SetButtonLabel(hint, Loc.F("Hint ({0})", hints));
            prize.text = daily && !puzzle.Done ? Loc.F("Finish today's puzzle: {0} coins", DailyGames.SudokuPrize) : Loc.T("Today's prize is won. Play on for fun!");
        }

        private void Show(int cell)
        {
            int number = puzzle.At(cell);
            bool chosen = cell == picked;
            // only draw a card again when it looks different, so moving backs keep moving
            Color paper = puzzle.Clashes(cell) ? Wrong : picked >= 0 && !chosen && number > 0 && number == puzzle.At(picked) ? Same : puzzle.IsGiven(cell) ? cardTheme.DarkDeck ? FixedDark : Fixed : Color.white;
            string look = number + (chosen ? "+" : "") + paper + puzzle.IsGiven(cell);
            if (tiles[cell].Look == look && tiles[cell].Face != null) return;
            tiles[cell].Look = look;
            var size = new Vector2(CardW, CardH);
            Transform face = tiles[cell].Fresh(size);
            if (chosen)
            {
                var glow = UIBuild.Image("Glow", face, cardTheme.glow != null ? cardTheme.glow : FxSprites.Dot, UIKit.Gold, new Vector2(CardW * 1.28f, CardH * 1.22f), Vector2.zero);
                glow.raycastTarget = false;
            }
            if (number == 0) DailyGamesPanel.Back(face, Vector2.zero, CardW, CardH);
            else DailyGamesPanel.NumberCard(face, cardTheme, number, SuitOf(number), size, paper);
        }

        // Testing only: fills in the puzzle, with a mistake on the way. Returns when it's finished.
        public IEnumerator TestPlay(Action<string> shot)
        {
            shot("start");
            yield return new WaitForSecondsRealtime(0.3f);
            int empty = 0;
            while (puzzle.At(empty) > 0) empty++;
            Pick(empty);
            for (int n = 1; n <= 6 && !puzzle.Clashes(empty); n++) Put(n);
            yield return new WaitForSecondsRealtime(0.4f);
            shot("mistake");
            yield return new WaitForSecondsRealtime(0.3f);
            string before = puzzle.Save();
            Deal(daily);
            if (daily) Debug.Log("[Sudoku] kept after closing: " + (puzzle.Save() == before));
            Hint();
            yield return new WaitForSecondsRealtime(0.4f);
            shot("hint");
            yield return new WaitForSecondsRealtime(0.3f);
            while (!puzzle.Done)
            {
                hints = 3;
                Hint();
                yield return new WaitForSecondsRealtime(0.03f);
            }
            yield return new WaitForSecondsRealtime(1.6f);
            shot("end");
            yield return new WaitForSecondsRealtime(0.4f);
            Debug.Log("[Sudoku] finished " + puzzle.Done + ", busy " + busy);
        }
    }
}
