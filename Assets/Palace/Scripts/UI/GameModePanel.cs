using System;
using Palace.Core;
using TMPro;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// The "House rules" pop-up: a checklist of card powers to switch on or off (gold = on), plus the
    /// number of decks, cards in hand and Swap before play. Opened from the Single Player screen and by
    /// the host of a multiplayer room (everyone in the room plays by the host's choices).
    /// </summary>
    public static class GameModePanel
    {
        public const string PowersInfoTitle = "Card powers";
        public const string PowersInfoText =
            "2: goes on anything (except a HIGHER 7) and resets the pile.\n" +
            "3: copies the card under it, power and all (a 3 on an 8 skips). It can't go on a HIGHER 7.\n" +
            "7: the player calls HIGHER or LOWER for the next player.\n" +
            "8: skips the next player. In a 1v1 that means you go again. 8s can be passed on: if an 8 is about to skip you, play an 8 of your own (or an Ace, as an 8) and the skips land on the players after you.\n" +
            "10: goes on anything and burns the pile; you go again.\n" +
            "Queen: reverses the direction of play.\n" +
            "Ace: counts as any value you pick (equal or higher), with that card's power, or burns like a 10. Played with other cards it counts as their rank (J J A is three Jacks).\n" +
            "Four of a kind: four of the same rank in a row burn the pile.\n" +
            "Runs: when your hand runs out, carry on with face-up cards of the same rank; after your last face-up card (or a face-down one), turn over another. The same rank (or a 3) is played too; anything else goes into your hand (an Ace is kept for a burn, unless it makes four of a kind).\n" +
            "Pick up any time: on your turn you may pick up the pile instead of playing, while you have cards in your hand.\n\n" +
            "Switch a power off and that card plays as a normal card of its value.";

        public const string DecksInfoTitle = "Decks";
        public const string DecksInfoText =
            "How many 52-card decks are shuffled together. Auto uses one deck, or two for 6 or more players.\n\n" +
            "More decks mean a longer game with more 10s, 2s and Aces, and four of a kinds come up more often.\n\n" +
            "If the table needs more cards for the deal, another deck is added automatically.";

        /// <param name="players">How many players will be at the table (for the summary line).</param>
        /// <param name="changed">Called after every change, e.g. to update a label or tell the room.</param>
        public static void Open(Transform parent, Func<int> players, Action changed)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas.transform : parent;
            var layer = UIKit.Layer(root, "HouseRulesPanel", UIKit.Scrim);
            layer.SetAsLastSibling();
            Build(layer, players, changed);
        }

        private static void Build(RectTransform layer, Func<int> players, Action changed)
        {
            for (int i = layer.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(layer.GetChild(i).gameObject);

            void Changed()
            {
                GameSettings.Save();
                changed?.Invoke();
                Build(layer, players, changed);
            }

            var panel = UIKit.Panel(layer, new Vector2(1100f, 1000f), Vector2.zero).transform;
            UIKit.Label(panel, "House rules", 46f, new Vector2(900f, 64f), new Vector2(0f, 440f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(panel, "Tap a card power to switch it off or on (gold = on).", 24f, new Vector2(900f, 40f), new Vector2(0f, 382f),
                TextAlignmentOptions.Center, UIKit.Muted);
            UIKit.InfoButton(panel, new Vector2(470f, 440f), PowersInfoTitle, PowersInfoText);

            // The card powers: two columns of toggle buttons.
            var powers = GameModes.Powers;
            for (int i = 0; i < powers.Length; i++)
            {
                var power = powers[i];
                bool on = power.On;
                bool usable = (power != GameModes.EightOneVsOne && power != GameModes.EightPassOn) || GameModes.Eight.On; // only matter if 8s skip at all
                // Six rows fit above the line at -72; a last odd one out sits in the middle.
                bool alone = i == powers.Length - 1 && i % 2 == 0;
                var pos = new Vector2(alone ? 0f : i % 2 == 0 ? -262f : 262f, 312f - (i / 2) * 66f);
                string label = Loc.T(power.Label) + ":  " + Loc.T(on && usable ? "On" : "Off");
                var button = UIKit.Button(panel, label, new Vector2(500f, 58f), pos, () => { power.On = !power.On; Changed(); }, on && usable, 24f);
                button.interactable = usable;
            }

            UIBuild.Image("Line", panel, null, new Color(1f, 1f, 1f, 0.12f), new Vector2(980f, 3f), new Vector2(0f, -72f));

            // The table: decks, cards in hand, Swap before play.
            Row(panel, "Decks", -120f, DecksInfoTitle, DecksInfoText);
            UIKit.Segmented(panel, GameModes.DeckNames, GameModes.Decks, new Vector2(520f, 62f), new Vector2(230f, -120f),
                i => { GameModes.Decks = i; Changed(); });

            Row(panel, "Cards in hand", -196f, null, null);
            UIKit.Segmented(panel, GameModes.HandNames, GameModes.HandCards - GameModes.MinHand, new Vector2(520f, 62f), new Vector2(230f, -196f),
                i => { GameModes.HandCards = GameModes.MinHand + i; Changed(); });

            Row(panel, "Swap before play", -272f, UIKit.SwapInfoTitle, UIKit.SwapInfoText);
            UIKit.Segmented(panel, GameSettings.OnOffNames, GameModes.Swap ? 1 : 0, new Vector2(520f, 62f), new Vector2(230f, -272f),
                i => { GameModes.Swap = i == 1; Changed(); });

            // What that means for this table.
            HouseRules rules = GameModes.BuildRules();
            int n = Mathf.Clamp(players != null ? players() : 4, 2, 10);
            int decks = rules.DecksFor(n);
            string table = decks == 1 ? Loc.F("{0} players, 1 deck ({1} cards)", n, 52) : Loc.F("{0} players, {1} decks ({2} cards)", n, decks, decks * 52);
            UIKit.Label(panel, table, 26f, new Vector2(940f, 44f), new Vector2(0f, -340f), TextAlignmentOptions.Center, UIKit.Text, false).text = table;

            UIKit.Button(panel, "Classic rules", new Vector2(300f, 80f), new Vector2(-170f, -425f), () => { GameModes.ResetToClassic(); Changed(); }, false, 28f);
            UIKit.Button(panel, "Done", new Vector2(300f, 80f), new Vector2(170f, -425f), () => UnityEngine.Object.Destroy(layer.gameObject), true, 32f);
        }

        private static void Row(Transform panel, string label, float y, string infoTitle, string infoText)
        {
            UIKit.Label(panel, label, 28f, new Vector2(400f, 56f), new Vector2(-300f, y), TextAlignmentOptions.Left, UIKit.Muted, true);
            if (infoTitle != null) UIKit.InfoButton(panel, new Vector2(-75f, y), infoTitle, infoText);
        }
    }
}
