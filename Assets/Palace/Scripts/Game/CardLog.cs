using System.Collections.Generic;
using System.Linq;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The card log: a "Log" button at the bottom left of the table opens a panel listing every card played this
    /// game, turn by turn, and everything else that happened (pick-ups, burns, skips, 7 calls...). Tap a player's
    /// name to see only their moves. Works the same in single player and online (each phone logs the moves it
    /// shows). Only shows what everyone at the table saw: other players' drawn cards are just a count.
    /// Settings > Display > Card log switches the button off.
    /// </summary>
    public sealed class CardLog : MonoBehaviour
    {
        private struct Entry
        {
            public int Turn, Player;
            public string Text;
        }

        private const int MaxEntries = 500;
        private const float PanelW = 560f, PanelH = 840f;

        private readonly List<Entry> entries = new List<Entry>();
        private int turn = 1;
        private int filter = -1;   // -1 = everyone
        private int localPlayer = -1;
        private GameState state;

        private RectTransform hud, panel, chips, list;
        private ScrollRect scroll;
        private Button toggle;

        public static CardLog Attach(RectTransform hudRoot)
        {
            var log = hudRoot.gameObject.AddComponent<CardLog>();
            log.hud = hudRoot;
            log.BuildToggle();
            return log;
        }

        private void BuildToggle()
        {
            toggle = UIKit.Button(hud, "Log", new Vector2(130f, 60f), Vector2.zero, Toggle, false, 24f);
            var rt = (RectTransform)toggle.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(85f, 50f);
            toggle.gameObject.SetActive(GameSettings.ShowCardLog);
        }

        /// <summary>Show or hide the Log button (e.g. hidden during the guided game).</summary>
        public void SetAvailable(bool available)
        {
            if (toggle != null) toggle.gameObject.SetActive(available && GameSettings.ShowCardLog);
            if (!available) Close();
        }

        /// <summary>Testing only: press the Log button.</summary>
        public void TestToggle() => Toggle();

        private void Toggle()
        {
            if (panel != null) Close();
            else Open();
        }

        private void Close()
        {
            if (panel != null) Destroy(panel.gameObject);
            panel = null;
        }

        private void Open()
        {
            panel = UIKit.Panel(hud, new Vector2(PanelW, PanelH), Vector2.zero).rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(0f, 0.5f);
            panel.anchoredPosition = new Vector2(PanelW * 0.5f + 20f, 10f);
            panel.SetAsLastSibling();
            UIKit.Label(panel, "Card log", 34f, new Vector2(400f, 50f), new Vector2(-60f, PanelH * 0.5f - 40f), TextAlignmentOptions.Left, UIKit.Gold, true);
            UIKit.Button(panel, "X", new Vector2(60f, 54f), new Vector2(PanelW * 0.5f - 46f, PanelH * 0.5f - 40f), Close, false, 26f);

            chips = UIBuild.Rect("Players", panel, new Vector2(PanelW - 30f, 120f), new Vector2(0f, PanelH * 0.5f - 130f));
            BuildChips();

            // The list scrolls; newest at the bottom.
            var view = UIBuild.Image("Viewport", panel, null, new Color(0f, 0f, 0f, 0.25f), new Vector2(PanelW - 30f, PanelH - 230f), new Vector2(0f, -95f));
            view.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            list = UIBuild.Rect("Entries", view.transform, new Vector2(PanelW - 50f, 10f), Vector2.zero);
            list.anchorMin = new Vector2(0f, 1f);
            list.anchorMax = new Vector2(1f, 1f);
            list.pivot = new Vector2(0.5f, 1f);
            list.sizeDelta = new Vector2(-20f, 0f);
            list.anchoredPosition = Vector2.zero;
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 6f;
            layout.padding = new RectOffset(8, 8, 8, 8);
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = list;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            Rebuild();
        }

        /// <summary>"All" plus a button per player, to show just their moves.</summary>
        private void BuildChips()
        {
            foreach (Transform c in chips) Destroy(c.gameObject);
            var names = new List<(int index, string name)> { (-1, Loc.T("All")) };
            if (state != null)
                for (int i = 0; i < state.Players.Count; i++) names.Add((i, NameOf(i)));
            const int perRow = 4;
            float w = (PanelW - 40f) / perRow;
            for (int k = 0; k < names.Count; k++)
            {
                var (index, name) = names[k];
                int row = k / perRow, col = k % perRow;
                var b = UIKit.Button(chips, name, new Vector2(w - 8f, 48f), new Vector2(-((perRow - 1) * w) * 0.5f + col * w, 34f - row * 56f),
                    () => { filter = index; BuildChips(); Rebuild(); }, index == filter, 20f);
                var label = b.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null) { label.text = name; label.overflowMode = TextOverflowModes.Ellipsis; }
            }
        }

        private void Rebuild()
        {
            if (list == null) return;
            foreach (Transform c in list) Destroy(c.gameObject);
            var shown = entries.Where(e => filter < 0 || e.Player == filter).ToList();
            if (shown.Count == 0) AddLine("<color=#A89A80>" + Loc.T("No cards played yet.") + "</color>");
            int lastTurn = -1;
            foreach (var e in shown)
            {
                if (e.Turn != lastTurn)
                {
                    AddLine("<size=80%><color=#C9A55A>" + Loc.F("Turn {0}", e.Turn) + "</color></size>");
                    lastTurn = e.Turn;
                }
                AddLine(e.Text);
            }
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0f; // newest at the bottom, in view
        }

        private void AddLine(string text)
        {
            var t = UIBuild.Text("Line", list, text, 22f, UIKit.Text, new Vector2(PanelW - 70f, 30f), Vector2.zero, TextAlignmentOptions.TopLeft, UIKit.Font, false, false);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.richText = true;
        }

        // ------------------------------------------------------------------ recording

        private string NameOf(int player)
        {
            if (state == null || player < 0 || player >= state.Players.Count) return "?";
            return player == localPlayer ? Loc.T("You") : state.Players[player].Name;
        }

        private static string Cards(IEnumerable<Card> cards) =>
            string.Join(" ", cards.Select(c => (c.IsRed ? "<color=#FF8C8C>" : "<color=#F2EEE6>") + "<b>" + c + "</b></color>"));

        /// <summary>Records one thing that happened (called as each event is shown on the table).</summary>
        public void Add(GameEvent e, GameState s, int local)
        {
            state = s;
            localPlayer = local;
            if (e.Type == GameEventType.GameStarted)
            {
                entries.Clear();
                turn = 1;
                if (panel != null) { BuildChips(); Rebuild(); }
                return;
            }
            if (e.Type == GameEventType.TurnChanged) { turn++; return; }

            string text = Describe(e);
            if (text == null) return;
            var entry = new Entry { Turn = turn, Player = e.Player, Text = "<b><color=#F2C24D>" + NameOf(e.Player) + "</color></b> " + text };
            entries.Add(entry);
            if (entries.Count > MaxEntries) entries.RemoveAt(0);
            if (panel != null && (filter < 0 || filter == e.Player)) Rebuild();
        }

        private string Describe(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.CardsPlayed: return Loc.T("played") + " " + Cards(e.Cards);
                case GameEventType.FaceDownRevealed: return e.Cards.Count > 0 ? Loc.T("turned over") + " " + Cards(e.Cards) : null;
                case GameEventType.PileCollected:
                    return e.Count == 1 ? Loc.F("chose to pick up the pile ({0} cards)", e.Cards.Count) : Loc.F("picked up the pile ({0} cards)", e.Cards.Count);
                case GameEventType.FaceUpTaken: return Loc.F("took {0} with the pile", Cards(e.Cards));
                case GameEventType.FaceDownTaken: return Loc.F("took {0} into their hand", Cards(e.Cards));
                case GameEventType.PileBurned: return Loc.F("burned the pile ({0} cards)", e.Cards.Count);
                case GameEventType.PlayersSkipped: return Loc.F("skipped {0}", string.Join(", ", e.Players.Select(NameOf)));
                case GameEventType.DirectionReversed: return Loc.T("reversed the direction") + (e.Count > 1 ? " x" + e.Count : "");
                case GameEventType.Reset: return Loc.T("reset the pile with a 2");
                case GameEventType.SevenDeclared: return Loc.T(e.Call == SevenCall.Higher ? "called HIGHER than 7" : "called LOWER than 7");
                case GameEventType.AceChosen: return e.Burn ? Loc.T("burned with the Ace") : Loc.F("used the Ace as {0}", Card.RankToLabel(e.AceValue));
                case GameEventType.CardsDrawn:
                    // Only your own drawn cards are shown; everyone else's are a count (that's all the table saw).
                    if (e.Cards.Count == 0) return null;
                    return Loc.F("drew {0}", e.Player == localPlayer ? Cards(e.Cards) : e.Cards.Count.ToString());
                case GameEventType.PlayerFinished: return Loc.F("finished {0}", "#" + e.Position);
                case GameEventType.TurnTimedOut: return Loc.T("ran out of time");
                case GameEventType.SkipPassedOn: return Loc.F("passed the skip on (skip x{0})", e.Count);
                default: return null;
            }
        }
    }
}
