using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Shown before each game of Five Waves: which wave it is, how many face-down cards there are, and which card powers work this time.
    public static class WaveIntro
    {
        public static System.Action Shown; // test pictures only

        private static readonly Rank[] Faces = { Rank.Two, Rank.Three, Rank.Seven, Rank.Eight, Rank.Ten, Rank.Queen, Rank.Ace, Rank.Five };
        private static readonly Color Off = new Color(1f, 0.42f, 0.36f);

        public static IEnumerator Show(RectTransform hud, CardTheme theme, WaveRules wave, bool chanceUsed)
        {
            var layer = UIKit.Layer(hud, "WaveIntro", UIKit.Scrim);
            layer.SetAsLastSibling();
            Transform p = UIKit.PopupPanel(layer, new Vector2(1560f, 930f), 1.3f);
            Pips(p, new Vector2(0f, 408f), 84f, wave.Number - 1, wave.Number, true);
            UIKit.Label(p, Loc.F("Wave {0} of {1}", wave.Number, WaveRules.Count), 66f, new Vector2(1200f, 84f), new Vector2(0f, 312f), TextAlignmentOptions.Center, UIKit.Gold, true);
            string who = wave.Players == 2 ? Loc.T("Just you and one computer") : Loc.F("You and {0} computers", wave.Players - 1);
            UIKit.Label(p, who + ", " + Loc.T(wave.Level == 0 ? "easy" : wave.Level == 1 ? "normal" : "hard"), 28f, new Vector2(1200f, 42f), new Vector2(0f, 256f), TextAlignmentOptions.Center, UIKit.Text);

            var pop = new List<Transform>();
            int down = wave.Rules.FaceDownCards;
            for (int i = 0; i < down; i++)
            {
                var spot = UIBuild.Rect("Down", p, new Vector2(100f, 140f), new Vector2((i - (down - 1) * 0.5f) * 112f, 152f));
                DailyGamesPanel.Back(spot, Vector2.zero, 100f, 140f);
                pop.Add(spot);
            }
            UIKit.Label(p, down == 1 ? Loc.T("1 face-down card each") : Loc.F("{0} face-down cards each", down), 30f, new Vector2(1000f, 44f), new Vector2(0f, 58f), TextAlignmentOptions.Center, down == 3 ? UIKit.Text : UIKit.Gold, true);

            for (int i = 0; i < WaveRules.Names.Length; i++)
            {
                bool on = WaveRules.IsOn(wave.Rules, i);
                var tile = UIKit.Panel(p, new Vector2(362f, 128f), new Vector2((i % 4 - 1.5f) * 374f, i < 4 ? -36f : -172f), new Color(0f, 0f, 0f, on ? 0.35f : 0.55f)).transform;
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
                pop.Add(tile);
            }
            UIKit.Label(p, chanceUsed ? "Don't come last! Your extra try is used, so this is the one that counts." : "Don't come last! You can lose once and try the wave again.", 27f, new Vector2(1400f, 44f),
                new Vector2(0f, -272f), TextAlignmentOptions.Center, chanceUsed ? Off : UIKit.Text, true);
            bool go = false;
            UIKit.Button(p, "START", new Vector2(420f, 100f), new Vector2(0f, -372f), () => go = true, true, 42f);
            AudioManager.Play(Sfx.Win, 0.4f);
            CoroutineHost.Run(UIMotion.Appear(p));
            if (UIMotion.Enabled) CoroutineHost.Run(UIMotion.PopIn(pop));
            Shown?.Invoke();
            for (float t = 0f; !go && layer != null; t += Time.unscaledDeltaTime)
            {
                if (AutoPlayHarness.Active && t > 1.6f) break;
                yield return null;
            }
            if (layer != null) Object.Destroy(layer.gameObject);
        }

        // Five numbered discs joined by a line: gold when done, lit up for the one you're on.
        public static void Pips(Transform parent, Vector2 at, float size, int done, int current, bool line)
        {
            float step = size * (line ? 1.9f : 1.2f);
            for (int i = 0; i < WaveRules.Count; i++)
            {
                bool past = i < done, now = i + 1 == current;
                var here = at + new Vector2((i - 2) * step, 0f);
                if (line && i > 0) UIBuild.Image("Line", parent, null, past || now ? UIKit.Gold : new Color(1f, 1f, 1f, 0.18f), new Vector2(step - size, 6f), here - new Vector2(step * 0.5f, 0f)).raycastTarget = false;
                if (now)
                {
                    var glow = UIBuild.Image("Glow", parent, FxSprites.Dot, new Color(1f, 0.6f, 0.15f, 0.75f), Vector2.one * size * 2f, here);
                    glow.raycastTarget = false;
                    glow.gameObject.AddComponent<Pulse>().Amount = 0.1f;
                }
                var disc = UIBuild.Image("Wave " + (i + 1), parent, UIKit.CircleSprite, past ? UIKit.Gold : now ? new Color(0.86f, 0.34f, 0.08f) : new Color(0f, 0f, 0f, 0.55f), Vector2.one * size, here);
                disc.raycastTarget = false;
                UIKit.Label(disc.transform, (i + 1).ToString(), size * 0.55f, Vector2.one * size, Vector2.zero, TextAlignmentOptions.Center, past ? UIKit.Ink : now ? Color.white : UIKit.Muted, true);
            }
        }
    }
}
