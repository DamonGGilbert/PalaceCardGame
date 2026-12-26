using System;
using System.Collections.Generic;
using Palace.Core;
using TMPro;
using UnityEngine;

namespace Palace
{
    // The Rules button: what's switched on and off in the game being played. Five Waves shows the same tiles before each wave.
    public static class RulesPanel
    {
        private static readonly Rank[] Faces = { Rank.Two, Rank.Three, Rank.Seven, Rank.Eight, Rank.Ten, Rank.Queen, Rank.Ace, Rank.Five };
        public static readonly Color Off = new Color(1f, 0.42f, 0.36f);

        public static RectTransform Open(RectTransform hud, CardTheme theme, HouseRules rules, int players, WaveRules wave, bool duel, Action close)
        {
            var layer = UIKit.Layer(hud, "Rules", UIKit.Scrim);
            layer.SetAsLastSibling();
            Transform p = UIKit.FullPanel(layer, new Vector2(1560f, 920f));
            UIKit.Label(p, "Rules for this game", 52f, new Vector2(1200f, 72f), new Vector2(0f, 398f), TextAlignmentOptions.Center, UIKit.Gold, true);
            string mode = duel ? Loc.T("Quick duel") : wave != null ? Loc.F("Five Waves: wave {0} of {1}", wave.Number, WaveRules.Count) : null;
            UIKit.Label(p, (mode != null ? mode + "  •  " : "") + Loc.F("{0} players", players) + "  •  " + (rules.DecksFor(players) == 1 ? Loc.T("1 deck of cards") : Loc.F("{0} decks of cards", rules.DecksFor(players))),
                28f, new Vector2(1400f, 42f), new Vector2(0f, 342f), TextAlignmentOptions.Center, UIKit.Text);
            Tiles(p, theme, rules, 246f);

            var facts = new List<(string text, string value, bool on)>
            {
                ("Cards in your hand", (duel ? rules.DuelHand : rules.HandCards).ToString(), true),
                ("Face-down cards each", rules.FaceDownCards.ToString(), true),
                ("Swap cards before you start", null, rules.SwapBeforePlay),
                ("Pass a skip on with your own 8", null, rules.EightSkips && rules.EightCounters),
                ("Pick up the pile whenever you like", null, rules.PickUpByChoice),
                ("Keep turning over face-down cards", null, rules.FaceDownRuns)
            };
            for (int i = 0; i < facts.Count; i++)
            {
                var (text, value, on) = facts[i];
                var row = UIKit.Panel(p, new Vector2(736f, 78f), new Vector2(i % 2 == 0 ? -374f : 374f, -38f - i / 2 * 90f), new Color(0f, 0f, 0f, on ? 0.35f : 0.55f)).transform;
                UIKit.Label(row, text, 27f, new Vector2(540f, 44f), new Vector2(-70f, 0f), TextAlignmentOptions.Left, on ? UIKit.Text : UIKit.Muted, true);
                UIKit.Label(row, value ?? (on ? "ON" : "OFF"), 32f, new Vector2(130f, 48f), new Vector2(280f, 0f), TextAlignmentOptions.Center, value != null ? UIKit.Gold : on ? UIKit.Good : Off, true);
            }
            UIKit.Label(p, "Switched-off cards still play as plain cards of their number.", 25f, new Vector2(1400f, 38f), new Vector2(0f, -300f), TextAlignmentOptions.Center, UIKit.Muted);
            UIKit.Button(p, "Close", new Vector2(320f, 84f), new Vector2(0f, -384f), close, true);
            return layer;
        }

        // The eight card powers, four to a row, each with its card and ON or OFF. top is the middle of the first row.
        public static List<Transform> Tiles(Transform parent, CardTheme theme, HouseRules rules, float top)
        {
            var tiles = new List<Transform>();
            for (int i = 0; i < WaveRules.Names.Length; i++)
            {
                bool on = WaveRules.IsOn(rules, i);
                var tile = UIKit.Panel(parent, new Vector2(362f, 128f), new Vector2((i % 4 - 1.5f) * 374f, i < 4 ? top : top - 136f), new Color(0f, 0f, 0f, on ? 0.35f : 0.55f)).transform;
                var card = UIBuild.Rect("Card", tile, new Vector2(74f, 104f), new Vector2(i == 7 ? -112f : -128f, 0f));
                int copies = i == 7 ? 4 : 1; // four of a kind: a little fan
                for (int k = 0; k < copies; k++)
                {
                    var one = UIBuild.Rect("Face", card, new Vector2(74f, 104f), new Vector2((k - (copies - 1) * 0.5f) * 13f, 0f));
                    one.localEulerAngles = new Vector3(0f, 0f, -(k - (copies - 1) * 0.5f) * 9f);
                    DailyGamesPanel.RealCard(one, theme, new Card(-1, Faces[i], (Suit)((k + (i == 7 ? 0 : i)) % 4)), copies > 1 ? 88f : 104f);
                }
                if (!on) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.3f;
                UIKit.Label(tile, WaveRules.Names[i], 25f, new Vector2(214f, 40f), new Vector2(i == 7 ? 66f : 48f, 22f), TextAlignmentOptions.Center, on ? UIKit.Text : UIKit.Muted, true);
                UIKit.Label(tile, on ? "ON" : "OFF", 30f, new Vector2(214f, 42f), new Vector2(i == 7 ? 66f : 48f, -20f), TextAlignmentOptions.Center, on ? UIKit.Good : Off, true);
                tiles.Add(tile);
            }
            return tiles;
        }
    }
}
