using System.Collections.Generic;
using System.Linq;
using Palace.Core;
using TMPro;
using UnityEngine;

namespace Palace
{
    // The tips: all of them in the guided first game, then once each in a new player's ordinary games.
    public sealed class TutorialCoach
    {
        private readonly GameController game;
        private readonly RectTransform hud;
        private readonly int local;
        private readonly HashSet<string> shown = new HashSet<string>();
        private readonly Queue<string> queue = new Queue<string>();
        private RectTransform panel;
        private bool skipped;
        private int tipNumber;

        private readonly bool guided;
        private readonly bool online;     // the others can't wait for you: the tips sit at the top and close by themselves
        private const float OnlineSeconds = 11f;
        private float closeAt;

        public TutorialCoach(GameController game, RectTransform hud, int localPlayer, bool guided = true, bool online = false)
        {
            this.game = game;
            this.hud = hud;
            local = localPlayer;
            this.guided = guided;
            this.online = online;
            if (guided) return;
            Want("welcome");
            Want("stages");
        }

        // Every tip there is (so they can be shown again).
        public static readonly string[] TipIds =
        {
            "welcome", "stages", "play", "multi", "draw", "two", "seven", "eight", "three", "facedownrun", "ten", "queen", "ace",
            "pickup", "faceup", "pickupfaceup", "facedown", "viewpile", "finish", "help"
        };

        // True while a tip is on screen or waiting: the computer players hold off.
        public bool Holding => !skipped && !online && (panel != null || queue.Count > 0);
        public bool Showing => panel != null;

        // the tips

        // Five Waves and house rules change some numbers and powers, so those come from the game being played.
        private string Text(string id)
        {
            HouseRules rules = game.Game.Rules;
            int down = rules.FaceDownCards;
            switch (id)
            {
                case "welcome": return "Welcome to Shedhead! Try to get rid of all your cards. The last player left holding cards is the Shedhead.";
                case "stages": return Loc.F("You have {0} cards in your hand, 3 face-up cards on the table, and {1} underneath. Play your hand first, then your face-up cards. What's face down comes last, and you don't get to look at it first.", rules.HandCards, down == 1 ? Loc.T("1 face-down card") : Loc.F("{0} face-down cards", down));
                case "play": return "Your turn! Play a card that's the same as or higher than the top card on the pile. Drag it onto the pile, or tap it and press PLAY. Cards you can't play look darker.";
                case "multi": return "You have more than one card with the same number. Tap them all, then press PLAY, to get rid of them in one go.";
                case "draw": return Loc.F("After your turn, you take cards from the deck until you have {0} in your hand again (as long as the deck has cards left).", rules.HandCards);
                case "two": return "A 2 resets the pile. It can go on anything, and the next player can play any card on top of it.";
                case "seven": return "When you play a 7, you choose HIGHER or LOWER. The next player must then play a card higher than 7, or lower than 7.";
                case "eight": return "An 8 makes the next player miss their turn. Play two 8s together and the next two players miss a turn. With only two players left, an 8 means you go again.";
                case "three": return "A 3 copies the card underneath it. Put a 3 on an 8 and it skips like an 8; put it on a Queen and it reverses. You can also add 3s to a set: 9, 9 and 3 count as three 9s. A 3 goes on anything, except after HIGHER on a 7.";
                case "facedownrun": return "You can keep going! Play another card with the same number: one you just drew, one of your face-up cards, or turn over a face-down card. " + (rules.ThreeCopies && rules.AceChoice ? "A 3 or an Ace counts as a match too. " : rules.ThreeCopies ? "A 3 counts as a match too. " : rules.AceChoice ? "An Ace counts as a match too. " : "") + "If a face-down card doesn't match, it goes into your hand. When you're done, press END TURN. Once you're down to your face-down cards, though, there's no END TURN: you must keep turning them over until one doesn't match.";
                case "ten": return "A 10 burns the pile: those cards are out of the game, and whoever played the 10 goes again. A 10 can go on anything, except after LOWER on a 7.";
                case "queen": return "A Queen changes the direction of play. The arrows around the table show which way it's going.";
                case "ace": return "An Ace is the highest card, and you choose what it counts as: any number the same as or higher than the top card. It gets that card's power too! Or choose 10 to burn the pile.";
                case "pickup": return "None of your cards can go on the pile, so you have to pick up the whole pile. Press PICK UP PILE. Don't worry, it happens to everyone!";
                case "faceup": return "Your hand is empty and the deck has run out, so now you play your face-up cards. The rules are the same as before.";
                case "pickupfaceup": return "None of your face-up cards can go on the pile, so you must choose one to take into your hand with it. Tap the card you want, then press PICK UP PILE.";
                case "facedown": return "Last stage! Tap one of your face-down cards to turn it over. If it can't go on the pile, you pick up the pile and that card.";
                case "viewpile": return "Tip: tap the pile (or View pile) to see every card in it and plan your next move.";
                case "help": return "Stuck? Press Hint and the game shows you a good card to play. Press Help to see what every special card does.";
                case "finish": return "Someone has played all their cards and is out! The game carries on until only one player is left holding cards.";
                default: return id;
            }
        }

        private void Want(string id)
        {
            if (skipped || shown.Contains(id) || queue.Contains(id)) return;
            if (!guided && GameSettings.TipSeen(id)) return;
            queue.Enqueue(id);
        }

        // The rank tip for a card, or null if it isn't a special card.
        private string RankTip(Rank r)
        {
            if (HelpSheet.PowerWord(r, game.Game.Rules) == null) return null; // switched off in the house rules
            switch (r)
            {
                case Rank.Two: return "two";
                case Rank.Three: return "three";
                case Rank.Seven: return "seven";
                case Rank.Eight: return "eight";
                case Rank.Ten: return "ten";
                case Rank.Queen: return "queen";
                case Rank.Ace: return "ace";
                default: return null;
            }
        }

        // hooks from the game

        // Called for every event as it is animated.
        public void OnEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.GameStarted:
                    Want("welcome");
                    Want("stages");
                    break;
                case GameEventType.CardsPlayed:
                {
                    string tip = RankTip(e.Cards[0].Rank);
                    if (tip != null) Want(tip);
                    if (e.Player == local && game.Game.State.DrawPile.Count > 0) Want("draw");
                    break;
                }
                case GameEventType.SevenCallNeeded:
                    if (e.Player == local) Want("seven");
                    break;
                case GameEventType.AceChoiceNeeded:
                    if (e.Player == local) Want("ace");
                    break;
                case GameEventType.PlayerFinished:
                    if (game.Game.State.Phase != GamePhase.GameOver) Want("finish");
                    break;
            }
        }

        // Every frame: tips about your own turn, and showing the next tip once the table is still.
        private (int, int, int, PlaySource, int) lastLook;

        // False when nothing has happened since the last look, so there's nothing new to explain.
        private bool Changed(GameState s)
        {
            var me = s.Players[local];
            var look = (s.TurnNumber, s.Discard.Count, me.TotalCards, me.ActiveSource, shown.Count);
            if (look == lastLook) return false;
            lastLook = look;
            return true;
        }

        public void Tick()
        {
            if (online && panel != null && Time.unscaledTime > closeAt) Dismiss();
            if (skipped || game.Game == null || game.IsBusy) return;
            GameState s = game.Game.State;

            if (panel == null && s.Phase == GamePhase.FaceDownRun && s.PendingPlayer == local) Want("facedownrun");
            if (panel == null && s.Phase == GamePhase.Playing && s.Current == local && !s.Players[local].IsFinished && Changed(s))
            {
                PlayerState me = s.Players[local];
                Want("play");
                if (!guided && !online) Want("help");
                if (me.ActiveSource == PlaySource.FaceUp) Want("faceup");
                if (me.ActiveSource == PlaySource.FaceDown) Want("facedown");
                if (game.Game.MustPickUp(local)) Want(game.Game.PickUpNeedsFaceUpChoice(local) ? "pickupfaceup" : "pickup");
                else if (me.ActiveSource != PlaySource.FaceDown)
                {
                    var cards = me.ActiveSource == PlaySource.Hand ? me.Hand : me.FaceUp.Where(c => c.HasValue).Select(c => c.Value).ToList();
                    var legal = cards.Where(c => game.Game.CheckRank(c.Rank).Legal).ToList();
                    foreach (var c in legal)
                    {
                        string tip = RankTip(c.Rank);
                        if (tip != null && tip != "seven" && tip != "ace") Want(tip); // 7 and Ace are explained when played
                    }
                    if (legal.GroupBy(c => c.Rank).Any(g => g.Count() > 1)) Want("multi");
                }
                if (s.Discard.Count >= 5 && (shown.Count >= 6 || !guided)) Want("viewpile");
            }

            if (panel == null && queue.Count > 0) Show(queue.Dequeue());
        }

        // the tip panel

        private void Show(string id)
        {
            shown.Add(id);
            GameSettings.MarkTipSeen(id);
            tipNumber++;
            Debug.Log("[Tutorial] tip " + tipNumber + ": " + id);
            if (online)
            {
                ShowOnline(id);
                return;
            }
            panel = UIKit.Layer(hud, "Tip", new Color(0f, 0f, 0f, 0.45f));
            panel.SetAsLastSibling();
            var box = UIKit.Panel(panel, new Vector2(1060f, 340f), new Vector2(0f, 100f));
            box.rectTransform.localScale = Vector3.one * 1.18f;
            UIKit.Label(box.transform, guided ? Loc.F("Tip {0}", tipNumber) : Loc.T("Tip"), 30f, new Vector2(980f, 46f), new Vector2(0f, 128f),
                TextAlignmentOptions.Center, UIKit.Gold, true);
            var body = UIKit.Label(box.transform, Text(id), 32f, new Vector2(980f, 160f), new Vector2(0f, 26f), TextAlignmentOptions.Center, UIKit.Text);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true; // a long tip (or a longer language) gets a slightly smaller size rather than spilling out
            body.fontSizeMin = 22f;
            body.fontSizeMax = 32f * GameSettings.TextScale;
            UIKit.Button(box.transform, "Got it", new Vector2(260f, 76f), new Vector2(160f, -112f), Dismiss, true, 30f);
            UIKit.Button(box.transform, "Skip all tips", new Vector2(300f, 76f), new Vector2(-150f, -112f), SkipAll, false, 28f);
            AudioManager.Play(Sfx.Button, 0.5f);
        }

        // Online: a slim strip at the top that never stops you playing.
        private void ShowOnline(string id)
        {
            closeAt = Time.unscaledTime + OnlineSeconds;
            var box = UIKit.Panel(hud, new Vector2(1080f, 160f), Vector2.zero);
            panel = box.rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
            panel.anchoredPosition = new Vector2(0f, -85f);
            panel.SetAsLastSibling();
            var body = UIKit.Label(box.transform, Text(id), 26f, new Vector2(820f, 126f), new Vector2(-110f, 0f), TextAlignmentOptions.Left, UIKit.Text);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.enableAutoSizing = true;
            body.fontSizeMin = 17f;
            body.fontSizeMax = 26f * GameSettings.TextScale;
            UIKit.Button(box.transform, "Got it", new Vector2(180f, 60f), new Vector2(430f, 32f), Dismiss, true, 25f);
            UIKit.Button(box.transform, "Skip all tips", new Vector2(180f, 50f), new Vector2(430f, -34f), SkipAll, false, 20f);
        }

        public void Dismiss()
        {
            if (panel != null) Object.Destroy(panel.gameObject);
            panel = null;
        }

        public void SkipAll()
        {
            skipped = true;
            foreach (string id in TipIds) GameSettings.MarkTipSeen(id); // the Hint button and the card labels stay
            if (!online) GameSettings.Tips = false; // no more in single player, until switched back on
            GameSettings.Save();
            queue.Clear();
            Dismiss();
        }
    }
}
