using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The quick guide: the whole game on one screen, in a few short lines. Used by How to Play and the Help button in a game.
    public static class HelpSheet
    {
        public static readonly Vector2 Size = new Vector2(1480f, 640f);

        // What a special card does, in a word or two (also the little label on the cards in your hand). Null = an ordinary card in these rules.
        public static string PowerWord(Rank r, HouseRules rules)
        {
            switch (r)
            {
                case Rank.Two: return rules.TwoResets ? "RESET" : null;
                case Rank.Three: return rules.ThreeCopies ? "COPY" : null;
                case Rank.Seven: return rules.SevenHigherLower ? "HIGH / LOW" : null;
                case Rank.Eight: return rules.EightSkips ? "SKIP" : null;
                case Rank.Ten: return rules.TenBurns ? "BURN" : null;
                case Rank.Queen: return rules.QueenReverses ? "REVERSE" : null;
                case Rank.Ace: return rules.AceChoice ? "YOU CHOOSE" : null;
                default: return null;
            }
        }

        public static Color PowerColour(Rank r)
        {
            switch (r)
            {
                case Rank.Two: return new Color(0.16f, 0.50f, 0.78f);
                case Rank.Three: return new Color(0.20f, 0.56f, 0.40f);
                case Rank.Seven: return new Color(0.58f, 0.36f, 0.78f);
                case Rank.Eight: return new Color(0.20f, 0.52f, 0.62f);
                case Rank.Ten: return new Color(0.84f, 0.32f, 0.10f);
                case Rank.Queen: return new Color(0.78f, 0.28f, 0.52f);
                default: return new Color(0.72f, 0.50f, 0.08f);
            }
        }

        public struct Power
        {
            public string face, title, text;
            public Rank rank;
            public bool on;
        }

        // Every special card: what's on it, the name of its power and what it does. Also the questions in the card quiz.
        public static Power[] Powers(HouseRules rules)
        {
            rules = rules ?? new HouseRules();
            Power P(string face, Rank rank, string title, string text, bool on) => new Power { face = face, rank = rank, title = title, text = text, on = on };
            return new[]
            {
                P("2", Rank.Two, "Reset", "Goes on almost anything. The next player can play any card.", rules.TwoResets),
                P("3", Rank.Three, "Copy", "Goes on almost anything. It copies the card under it.", rules.ThreeCopies),
                P("7", Rank.Seven, "Higher or lower", "You choose: the next card must be higher or lower than 7.", rules.SevenHigherLower),
                P("8", Rank.Eight, "Skip", "The next player misses a turn.", rules.EightSkips),
                P("10", Rank.Ten, "Burn", "Throws the whole pile away, and you go again.", rules.TenBurns),
                P("Q", Rank.Queen, "Reverse", "Play goes round the other way.", rules.QueenReverses),
                P("A", Rank.Ace, "You choose", "The best card. Pick which number it counts as.", rules.AceChoice),
                P("x4", Rank.Ten, "Four the same", "Four of one number in a row burns the pile too.", rules.FourOfAKindBurns)
            };
        }

        // Fills an area of Size. The rules of the game being played, so a switched-off card says so.
        public static void Build(Transform parent, HouseRules rules)
        {
            rules = rules ?? new HouseRules();
            string[] steps =
            {
                "Get rid of all your cards. The last player holding cards is the Shedhead!",
                "Play a card the same as or higher than the top card. Can't? Pick up the pile.",
                "Play your hand first, then your face-up cards, then your face-down cards."
            };
            for (int i = 0; i < steps.Length; i++)
            {
                float y = 290f - i * 58f;
                var badge = UIBuild.Image("Step", parent, UIKit.CircleSprite, UIKit.Gold, new Vector2(46f, 46f), new Vector2(-680f, y));
                badge.raycastTarget = false;
                UIBuild.Text("Number", badge.transform, (i + 1).ToString(), 28f, new Color(0.15f, 0.08f, 0.03f), new Vector2(44f, 44f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
                var line = UIKit.Label(parent, steps[i], 32f, new Vector2(1330f, 54f), new Vector2(30f, y), TextAlignmentOptions.Left, UIKit.Text, true);
                Shrink(line, 19f, 32f);
            }

            var tiles = Powers(rules);
            for (int i = 0; i < tiles.Length; i++)
            {
                var t = tiles[i];
                var at = new Vector2(i % 2 == 0 ? -372f : 372f, 82f - i / 2 * 112f);
                var tile = UIBuild.Image("Tile", parent, UIKit.PanelSprite, new Color(0.05f, 0.04f, 0.04f, 0.75f), new Vector2(732f, 106f), at);
                tile.type = Image.Type.Sliced;
                tile.raycastTarget = false;
                var card = UIBuild.Image("Card", tile.transform, FxSprites.Bubble, new Color(0.98f, 0.95f, 0.87f), new Vector2(68f, 92f), new Vector2(-312f, 0f));
                card.type = Image.Type.Sliced;
                card.pixelsPerUnitMultiplier = 2.4f;
                card.raycastTarget = false;
                UIBuild.Text("Face", card.transform, t.face, t.face.Length > 1 ? 36f : 46f, PowerColour(t.rank), new Vector2(64f, 70f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
                UIKit.Label(tile.transform, t.title, 30f, new Vector2(610f, 38f), new Vector2(45f, 29f), TextAlignmentOptions.Left, UIKit.Gold, true);
                var text = UIKit.Label(tile.transform, t.on ? t.text : "Switched off in this game.", 26f, new Vector2(610f, 56f), new Vector2(45f, -20f), TextAlignmentOptions.TopLeft, t.on ? UIKit.Text : UIKit.Muted);
                text.textWrappingMode = TextWrappingModes.Normal;
                Shrink(text, 18f, 26f);
                if (!t.on) tile.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
            }
        }

        private static void Shrink(TextMeshProUGUI label, float min, float max)
        {
            max *= GameSettings.TextScale;
            label.enableAutoSizing = true; // longer languages get slightly smaller writing
            label.fontSizeMin = min;
            label.fontSizeMax = max;
        }
    }
}
