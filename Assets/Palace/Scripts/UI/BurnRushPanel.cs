using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Palace
{
    // The Burn Rush screen: one tap plays a card, 10s and Aces burn the pile, and the room gets hotter as the combo climbs. The rules are in Core/BurnRush.
    public sealed class BurnRushPanel : MonoBehaviour
    {
        private const float HandScale = 1.45f, PileScale = 1.3f, HandY = -330f, SlotGap = 232f;
        private static readonly Vector2 PileAt = new Vector2(0f, 96f);

        // Plays the card the moment a finger lands, not when it lifts.
        private sealed class TapPad : MonoBehaviour, IPointerDownHandler
        {
            public System.Action Down;
            public void OnPointerDown(PointerEventData e) => Down?.Invoke();
        }

        private CardTheme cardTheme;
        private BurnRush game;
        private bool forCoins, started, finished;
        private RectTransform stage, pileLayer, fxLayer, hud;
        private TableFx fx;
        private readonly CardView[] hand = new CardView[BurnRush.HandSize];
        private readonly Coroutine[] shakes = new Coroutine[BurnRush.HandSize];
        private readonly List<CardView> pile = new List<CardView>();
        private TextMeshProUGUI timeText, scoreText, comboText, needText, hintText, pileCount;
        private Image comboBar, heat, lowHeat;
        private Button higher, lower;
        private int lastTick = 99, shownScore;
        private float sweepAt = -1f, scorePop, heatNow;

        public static BurnRushPanel Open(Transform parent, CardTheme cards)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var layer = UIKit.Layer(canvas != null ? canvas.rootCanvas.transform : parent, "BurnRush", new Color(0.05f, 0.025f, 0.02f, 1f));
            layer.SetAsLastSibling();
            var panel = layer.gameObject.AddComponent<BurnRushPanel>();
            panel.cardTheme = cards;
            panel.Build(layer);
            return panel;
        }

        private static FxStyle Style => Cosmetics.Effect != null ? Cosmetics.Effect.style : FxStyle.Classic;

        private void Build(RectTransform layer)
        {
            game = DailyGames.NewRush(out forCoins);

            // Your own table, dimmed, with the heat glowing up from below.
            Sprite table = Cosmetics.Table != null ? Cosmetics.Table.Load() : null;
            if (table != null)
            {
                var felt = UIBuild.Image("Table", layer, table, new Color(1f, 1f, 1f, 0.32f), new Vector2(1900f, 950f), new Vector2(0f, 10f));
                felt.preserveAspect = true;
                felt.raycastTarget = false;
            }
            heat = UIBuild.Image("Heat", layer, FxSprites.Dot, new Color(1f, 0.3f, 0.05f, 0f), new Vector2(3000f, 1500f), new Vector2(0f, -620f));
            lowHeat = UIBuild.Image("Heart", layer, FxSprites.Dot, new Color(1f, 0.62f, 0.15f, 0f), new Vector2(2000f, 800f), new Vector2(0f, -640f));
            heat.raycastTarget = lowHeat.raycastTarget = false;

            stage = UIBuild.Rect("Stage", layer, new Vector2(1920f, 1080f), Vector2.zero);
            fxLayer = UIBuild.Rect("Effects", stage, new Vector2(1920f, 1080f), Vector2.zero);
            fx = TableFx.AttachTo(fxLayer, cardTheme);
            pileLayer = UIBuild.Rect("Pile", stage, new Vector2(1920f, 1080f), Vector2.zero); // over the effects, so the card to beat is never hidden
            var handLayer = UIBuild.Rect("Hand", stage, new Vector2(1920f, 1080f), Vector2.zero);
            hud = UIBuild.Rect("Hud", stage, new Vector2(1920f, 1080f), Vector2.zero);

            // Along the top: the time, the score and the combo.
            Plate(new Vector2(-700f, 448f), new Vector2(330f, 130f));
            timeText = UIKit.Label(hud, "60", 92f, new Vector2(310f, 120f), new Vector2(-700f, 448f), TextAlignmentOptions.Center, UIKit.Text, true);
            UIKit.Label(hud, "BURN RUSH", 30f, new Vector2(600f, 42f), new Vector2(0f, 506f), TextAlignmentOptions.Center, new Color(1f, 0.55f, 0.2f), true);
            scoreText = UIKit.Label(hud, "0", 96f, new Vector2(700f, 120f), new Vector2(0f, 432f), TextAlignmentOptions.Center, UIKit.Gold, true);
            Plate(new Vector2(700f, 448f), new Vector2(330f, 130f));
            comboText = UIKit.Label(hud, "", 70f, new Vector2(310f, 84f), new Vector2(700f, 464f), TextAlignmentOptions.Center, UIKit.Muted, true);
            UIBuild.Image("BarBack", hud, null, new Color(0f, 0f, 0f, 0.5f), new Vector2(280f, 16f), new Vector2(700f, 404f));
            comboBar = UIBuild.Image("Bar", hud, null, new Color(1f, 0.55f, 0.15f), new Vector2(0f, 16f), new Vector2(560f, 404f));
            comboBar.rectTransform.pivot = new Vector2(0f, 0.5f);

            // Around the pile: what fits, how many cards, and the two 7 buttons.
            var need = UIBuild.Image("Need", hud, UIKit.PanelSprite, new Color(0f, 0f, 0f, 0.6f), new Vector2(380f, 52f), PileAt + new Vector2(0f, -172f));
            need.type = Image.Type.Sliced;
            needText = UIKit.Label(hud, "", 30f, new Vector2(360f, 46f), PileAt + new Vector2(0f, -172f), TextAlignmentOptions.Center, UIKit.Text, true);
            pileCount = UIKit.Label(hud, "", 30f, new Vector2(380f, 44f), PileAt + new Vector2(0f, 160f), TextAlignmentOptions.Center, UIKit.Text, true);
            higher = UIKit.Button(hud, "HIGHER", new Vector2(320f, 130f), PileAt + new Vector2(320f, 0f), () => Call(true), true, 44f);
            lower = UIKit.Button(hud, "LOWER", new Vector2(320f, 130f), PileAt + new Vector2(-320f, 0f), () => Call(false), true, 44f);
            hintText = UIKit.Label(hud, "Play cards onto the pile, then burn it with a 10 or an Ace. The clock starts on your first tap.", 27f, new Vector2(1500f, 42f), new Vector2(0f, -152f),
                TextAlignmentOptions.Center, UIKit.Gold, true);

            for (int i = 0; i < hand.Length; i++)
            {
                int slot = i;
                hand[i] = Spawn(handLayer, SlotAt(i), HandScale);
                hand[i].SetInteractable(false);
                foreach (var g in hand[i].GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                var pad = UIBuild.Image("Tap", handLayer, null, new Color(0f, 0f, 0f, 0.001f), new Vector2(SlotGap - 6f, 330f), SlotAt(i) + new Vector2(0f, 6f));
                pad.raycastTarget = true;
                pad.gameObject.AddComponent<TapPad>().Down = () => Tap(slot);
            }
            UIKit.Button(hud, "Finish", new Vector2(190f, 66f), new Vector2(835f, -490f), Leave, false, 26f);
            ShowPile(null);
            Refresh();
            StartCoroutine(UIMotion.Appear(stage));
        }

        private void Plate(Vector2 at, Vector2 size) => UIKit.Panel(hud, size, at, new Color(0f, 0f, 0f, 0.5f)).raycastTarget = false;

        private static Vector2 SlotAt(int slot) => new Vector2((slot - (BurnRush.HandSize - 1) * 0.5f) * SlotGap, HandY);

        private CardView Spawn(Transform parent, Vector2 at, float scale)
        {
            CardView view = CardFactory.Spawn(null, cardTheme, parent);
            var rt = (RectTransform)view.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at;
            rt.localScale = Vector3.one * scale;
            return view;
        }

        // playing

        private void Update()
        {
            if (finished) return;
            for (int i = 0; i < BurnRush.HandSize; i++) if (KeyInput.Pressed((char)('1' + i))) Tap(i);
            if (game.Calling && KeyInput.Pressed('h')) Call(true);
            if (game.Calling && KeyInput.Pressed('l')) Call(false);
            if (KeyInput.Escape()) { Leave(); return; }

            if (started)
            {
                game.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f)); // a phone call or a switch to another app doesn't eat the time
                if (sweepAt > 0f && Time.unscaledTime >= sweepAt) Sweep();
                if (game.Over) { Finish(); return; }
            }
            ShowTime();
        }

        private void Tap(int slot)
        {
            if (finished || sweepAt > 0f) return;
            Card card = game.Hand[slot];
            if (!game.CanPlay(slot))
            {
                if (shakes[slot] != null) StopCoroutine(shakes[slot]);
                shakes[slot] = StartCoroutine(Shake(slot));
                return;
            }
            if (!started)
            {
                started = true;
                hintText.gameObject.SetActive(false);
                if (forCoins) DailyGames.RushStarted();
            }
            BurnRush.Move move = game.Play(slot);
            ShowPile(card, SlotAt(slot));
            AudioManager.Play(Sfx.CardPlay, 0.8f);
            if (shakes[slot] != null) StopCoroutine(shakes[slot]);
            shakes[slot] = StartCoroutine(Deal(slot));
            if (move.Burned != null) Burn(move);
            Refresh();
            if (game.Stuck) WarnOfSweep();
        }

        private void Call(bool up)
        {
            if (finished || !game.Calling) return;
            game.Call(up);
            fx.SevenArrow(PileAt, up);
            Refresh();
            if (game.Stuck) WarnOfSweep();
        }

        private void Burn(BurnRush.Move move)
        {
            AudioManager.Play(Sfx.Burn, Style == FxStyle.Crescendo ? 0.35f : 0.9f);
            AudioManager.PlayNote(move.Combo * 3 - 3, 0.35f); // each step of the combo rings a little higher
            Haptics.Buzz();
            StartCoroutine(BurnRoutine(move, new List<CardView>(pile)));
            pile.Clear();
            Color colour = move.FourOfAKind ? UIKit.Gold : new Color(1f, 0.55f, 0.15f);
            string points = "+" + move.Points.ToString("N0") + (move.Combo > 1 ? "  x" + move.Combo : "");
            StartCoroutine(Float(move.FourOfAKind ? Loc.T("FOUR OF A KIND!") + "\n" + points : points, colour, move.Points >= 300 ? 96f : 76f, PileAt + new Vector2(600f, 20f)));
            scorePop = 1f;
        }

        private IEnumerator BurnRoutine(BurnRush.Move move, List<CardView> views)
        {
            yield return new WaitForSecondsRealtime(UIMotion.Enabled ? 0.11f : 0f); // the burning card lands first
            foreach (var v in views) if (v != null) Destroy(v.gameObject);
            fx.BurnFlare(PileAt);
            if (move.FourOfAKind || move.Points >= 300) fx.AceBurnBurst(PileAt, Style);
            int from = Mathf.Max(0, move.Burned.Count - 6);
            yield return fx.Burn(move.Burned.GetRange(from, move.Burned.Count - from), PileAt, PileScale, Style);
        }

        // Nothing fits. A moment to see why, then the pile goes.
        private void WarnOfSweep()
        {
            sweepAt = Time.unscaledTime + 0.45f;
            AudioManager.Play(Sfx.Boing, 0.7f);
        }

        private void Sweep()
        {
            sweepAt = -1f;
            game.Sweep();
            AudioManager.Play(Sfx.PickUp, 0.9f);
            foreach (var v in pile) if (v != null) StartCoroutine(SlideOff(v));
            pile.Clear();
            StartCoroutine(Float(Loc.T("NOTHING FITS!") + "\n" + Loc.F("-{0} seconds", (int)BurnRush.SweepPenalty), new Color(1f, 0.4f, 0.35f), 64f, PileAt + new Vector2(600f, 20f)));
            Refresh();
        }

        private IEnumerator SlideOff(CardView v)
        {
            var rt = (RectTransform)v.transform;
            Vector2 from = rt.anchoredPosition;
            yield return Tween.Run(UIMotion.Enabled ? 0.35f : 0f, t =>
            {
                if (rt == null) return;
                rt.anchoredPosition = from + new Vector2(1500f * t, 60f * t);
                rt.localEulerAngles = new Vector3(0f, 0f, -90f * t);
            }, t => t * t);
            if (v != null) Destroy(v.gameObject);
        }

        // showing

        // Puts a card on the pile, flying over from the hand. Only the top few are kept on screen.
        private void ShowPile(Card? card, Vector2? from = null)
        {
            Card shown = card ?? game.Pile[game.Pile.Count - 1];
            CardView view = Spawn(pileLayer, PileAt, PileScale);
            view.SetInteractable(false);
            foreach (var g in view.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            view.ShowCard(shown, true);
            float angle = (shown.Id * 37 % 13) - 6f;
            var rt = (RectTransform)view.transform;
            rt.localEulerAngles = new Vector3(0f, 0f, angle);
            pile.Add(view);
            if (pile.Count > 5) { Destroy(pile[0].gameObject); pile.RemoveAt(0); }
            if (from.HasValue && UIMotion.Enabled) StartCoroutine(Tween.Move(rt, from.Value, PileAt, 0.1f, HandScale, PileScale, 0f, angle));
        }

        private IEnumerator Deal(int slot)
        {
            var rt = (RectTransform)hand[slot].transform;
            rt.anchoredPosition = SlotAt(slot);
            yield return Tween.Run(UIMotion.Enabled ? 0.14f : 0f, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(HandScale * 0.55f, HandScale, t), UIMotion.BackOut);
            rt.localScale = Vector3.one * HandScale;
        }

        private IEnumerator Shake(int slot)
        {
            var rt = (RectTransform)hand[slot].transform;
            rt.localScale = Vector3.one * HandScale;
            AudioManager.Play(Sfx.Select, 0.4f);
            yield return Tween.Run(UIMotion.Enabled ? 0.25f : 0f, t => rt.anchoredPosition = SlotAt(slot) + new Vector2(Mathf.Sin(t * Mathf.PI * 5f) * 12f * (1f - t), 0f), t => t);
            rt.anchoredPosition = SlotAt(slot);
        }

        private void Refresh()
        {
            for (int i = 0; i < hand.Length; i++)
            {
                hand[i].ShowCard(game.Hand[i], true);
                hand[i].SetDimmed(!game.CanPlay(i));
            }
            higher.gameObject.SetActive(game.Calling);
            lower.gameObject.SetActive(game.Calling);
            needText.text = game.Calling ? Loc.T("HIGHER or LOWER?") : game.Stuck ? Loc.T("NOTHING FITS!") : game.Top == 0 ? Loc.T("any card")
                : game.Top == 7 && game.Seven == SevenCall.Higher ? Loc.T("HIGHER than 7") : game.Top == 7 && game.Seven == SevenCall.Lower ? Loc.T("LOWER than 7")
                : Loc.F("{0} or higher", Card.RankToLabel((Rank)game.Top));
            pileCount.text = game.Pile.Count == 0 ? "" : Loc.F("Pile {0}", game.Pile.Count);
        }

        private void ShowTime()
        {
            // The last ten seconds turn red and tick, each a touch higher.
            int seconds = Mathf.CeilToInt(game.Left);
            if (seconds != lastTick)
            {
                lastTick = seconds;
                timeText.text = seconds.ToString();
                timeText.color = seconds <= 10 ? new Color(1f, 0.35f, 0.3f) : UIKit.Text;
                if (started && seconds <= 10 && seconds > 0) AudioManager.PlayNote(12 - seconds, 0.5f);
            }
            float beat = started && seconds <= 10 && UIMotion.Enabled ? 1f + 0.16f * Mathf.Clamp01(1f - (seconds - game.Left) * 3f) : 1f;
            timeText.rectTransform.localScale = Vector3.one * beat;

            if (shownScore != game.Score)
            {
                int step = Mathf.Max(5, Mathf.CeilToInt((game.Score - shownScore) * Mathf.Min(1f, Time.unscaledDeltaTime * 12f)));
                shownScore = Mathf.Min(game.Score, shownScore + step);
                scoreText.text = shownScore.ToString("N0");
            }
            scorePop = Mathf.MoveTowards(scorePop, 0f, Time.unscaledDeltaTime * 4f);
            scoreText.rectTransform.localScale = Vector3.one * (1f + 0.18f * (UIMotion.Enabled ? scorePop : 0f));

            bool hot = game.Combo > 0;
            comboText.text = hot ? Loc.F("COMBO x{0}", game.Combo) : Loc.T("COMBO");
            comboText.color = hot ? Color.Lerp(UIKit.Gold, new Color(1f, 0.35f, 0.15f), (game.Combo - 1) / 4f) : UIKit.Muted;
            comboBar.rectTransform.sizeDelta = new Vector2(280f * game.ComboLeft / BurnRush.ComboSeconds, 16f);

            heatNow = Mathf.MoveTowards(heatNow, game.Combo / (float)BurnRush.MaxCombo, Time.unscaledDeltaTime * 0.8f);
            float flicker = UIMotion.Enabled ? 0.93f + 0.07f * Mathf.Sin(Time.unscaledTime * 7f) * Mathf.Sin(Time.unscaledTime * 3.1f) : 1f;
            heat.color = new Color(1f, 0.28f, 0.05f, 0.75f * heatNow * flicker);
            lowHeat.color = new Color(1f, 0.62f, 0.15f, 0.55f * heatNow * flicker);
        }

        // Big words that rise and fade (beside the pile, clear of the cards burning on it).
        private IEnumerator Float(string text, Color colour, float size, Vector2 at)
        {
            var label = UIKit.Label(hud, text, size, new Vector2(660f, size * (text.Contains("\n") ? 2.7f : 1.4f)), at, TextAlignmentOptions.Center, colour, true);
            label.outlineWidth = 0.22f;
            label.outlineColor = new Color32(30, 8, 2, 255);
            float time = 0f;
            while (time < 1f)
            {
                time += Time.unscaledDeltaTime;
                if (label == null) yield break;
                label.rectTransform.localScale = Vector3.one * (UIMotion.Enabled ? UIMotion.BackOut(Mathf.Clamp01(time * 6f)) : 1f);
                label.rectTransform.anchoredPosition = at + new Vector2(0f, 60f * time);
                label.alpha = Mathf.Clamp01((1f - time) * 3f);
                yield return null;
            }
            Destroy(label.gameObject);
        }

        // the end

        // Part way through, this ends the go there and then and the score still counts. Before the first tap nothing is used up.
        private void Leave()
        {
            if (finished) return;
            if (!started) { Close(); return; }
            game.Stop();
            Finish();
        }

        private void Close()
        {
            Transform parent = transform.parent;
            Destroy(gameObject);
            DailyGamesPanel.Open(parent, cardTheme);
        }

        private void Finish()
        {
            finished = true;
            sweepAt = -1f;
            var (coins, best) = DailyGames.FinishRush(game.Score, forCoins);
            shownScore = game.Score;
            scoreText.text = game.Score.ToString("N0");
            timeText.text = "0";
            Refresh();
            StartCoroutine(Results(coins, best));
        }

        private IEnumerator Results(int coins, bool best)
        {
            AudioManager.Play(Sfx.Reverse, 0.8f);
            yield return new WaitForSecondsRealtime(0.8f); // let the last burn finish
            AudioManager.Play(Sfx.Win, 0.7f);
            if (best && game.Score > 0 && Cosmetics.Celebration != null)
            {
                fxLayer.SetAsLastSibling();
                fx.Celebrate(new Vector2(0f, 120f), Cosmetics.Celebration.style);
            }
            var scrim = UIKit.Layer(transform, "Results", new Color(0f, 0f, 0f, 0.6f));
            Transform box = UIKit.Panel(scrim, new Vector2(900f, 720f), Vector2.zero).transform;
            UIKit.Label(box, best ? "New best score!" : "Time's up!", 50f, new Vector2(820f, 70f), new Vector2(0f, 296f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(box, game.Score.ToString("N0"), 120f, new Vector2(820f, 150f), new Vector2(0f, 186f), TextAlignmentOptions.Center, UIKit.Text, true);
            UIKit.Label(box, Loc.F("Best: {0}", DailyGames.RushBest.ToString("N0")), 28f, new Vector2(820f, 40f), new Vector2(0f, 98f), TextAlignmentOptions.Center, UIKit.Muted);
            Stat(box, -270f, "Burns", game.Burns);
            Stat(box, 0f, "Biggest pile", game.BiggestPile);
            Stat(box, 270f, "Cards played", game.CardsPlayed);
            string prize = coins > 0 ? Loc.F("+{0} coins", coins) : Loc.T("Just for fun: no coins for this one.");
            UIKit.Label(box, prize, coins > 0 ? 44f : 28f, new Vector2(820f, 60f), new Vector2(0f, -124f), TextAlignmentOptions.Center, coins > 0 ? UIKit.Gold : UIKit.Muted, true);
            if (forCoins)
            {
                int next = System.Array.FindIndex(DailyGames.RushScores, s => s > game.Score);
                string line = next < 0 ? Loc.T("The top prize! Come back tomorrow for another go.") : Loc.F("{0} points would have won {1} coins.", DailyGames.RushScores[next].ToString("N0"), DailyGames.RushPrizes[next]);
                UIKit.Label(box, line, 26f, new Vector2(820f, 40f), new Vector2(0f, -178f), TextAlignmentOptions.Center, UIKit.Muted);
            }
            UIKit.Button(box, "Play for fun", new Vector2(340f, 88f), new Vector2(-190f, -276f), () =>
            {
                Transform parent = transform.parent;
                Destroy(gameObject);
                Open(parent, cardTheme);
            }, true, 32f);
            UIKit.Button(box, "Close", new Vector2(340f, 88f), new Vector2(190f, -276f), Close, false, 32f);
            StartCoroutine(UIMotion.Appear(box));
        }

        private static void Stat(Transform box, float x, string name, int value)
        {
            var tile = UIKit.Panel(box, new Vector2(252f, 124f), new Vector2(x, -12f), new Color(0f, 0f, 0f, 0.35f)).transform;
            UIKit.Label(tile, value.ToString(), 50f, new Vector2(236f, 64f), new Vector2(0f, 20f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(tile, name, 23f, new Vector2(236f, 34f), new Vector2(0f, -36f), TextAlignmentOptions.Center, UIKit.Muted);
        }

        // Testing only: plays a whole go by tapping sensibly, taking pictures on the way. Every few taps it plays carelessly, so it gets stuck now and then.
        public IEnumerator TestPlay(System.Action<string> shot, float tap)
        {
            var rng = new System.Random(3);
            bool hot = false, seven = false, last = false, stuck = false;
            while (!finished)
            {
                yield return new WaitForSecondsRealtime(tap);
                if (finished || sweepAt > 0f) { if (!finished && !stuck) { stuck = true; shot("rush_stuck"); } continue; }
                int s = game.Suggest(6);
                if (s >= 0 && rng.Next(4) == 0)
                    for (int i = 0; i < BurnRush.HandSize; i++) if (game.CanPlay(i) && !BurnRush.Burns10(game.Hand[i].Rank)) s = i;
                int before = game.Burns;
                if (s < 0)
                {
                    if (!seven) { seven = true; shot("rush_seven"); yield return new WaitForSecondsRealtime(0.2f); }
                    Call(game.SuggestHigher());
                }
                else Tap(s);
                if (!hot && game.Burns > before && game.Combo >= 4) { hot = true; yield return new WaitForSecondsRealtime(0.4f); shot("rush_hot"); }
                if (!last && game.Left < 9f) { last = true; shot("rush_last"); }
            }
            yield return new WaitForSecondsRealtime(1.8f);
            shot("rush_results");
            Debug.Log($"[BurnRush] test go: score {game.Score}, burns {game.Burns}, cards {game.CardsPlayed}, today {DailyGames.RushScoreToday}, best {DailyGames.RushBest}, can play for coins {DailyGames.CanRush}");
        }
    }
}
