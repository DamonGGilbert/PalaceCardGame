using System.Collections;
using System.Collections.Generic;
using Palace.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Shown before each Five Waves game: the wave, the face-down cards and which powers work.
    public static class WaveIntro
    {
        private static readonly Color BossRed = new Color(1f, 0.36f, 0.28f);
        public static System.Action Shown; // test pictures only

        public static IEnumerator Show(RectTransform hud, CardTheme theme, WaveRules wave, bool chanceUsed, string boss = null, string face = null, Sprite picture = null)
        {
            var layer = UIKit.Layer(hud, "WaveIntro", UIKit.Scrim);
            layer.SetAsLastSibling();
            Transform p = UIKit.PopupPanel(layer, new Vector2(1560f, 930f), 1.3f);
            Pips(p, new Vector2(0f, 408f), 84f, wave.Number - 1, wave.Number, true);
            UIKit.Label(p, boss != null ? Loc.T("Final wave: the boss") : Loc.F("Wave {0} of {1}", wave.Number, WaveRules.Count), 66f, new Vector2(1200f, 84f), new Vector2(0f, 312f), TextAlignmentOptions.Center, boss != null ? BossRed : UIKit.Gold, true);
            if (boss != null)
            {
                // The boss, glowing red.
                var at = new Vector2(-590f, 270f);
                var glow = UIBuild.Image("Boss glow", p, FxSprites.Dot, new Color(1f, 0.12f, 0.06f, 0.85f), new Vector2(330f, 330f), at);
                glow.raycastTarget = false;
                glow.gameObject.AddComponent<Pulse>().Amount = 0.08f;
                UIBuild.Image("Ring", p, UIKit.CircleSprite, BossRed, new Vector2(188f, 188f), at).raycastTarget = false;
                if (face != null) CastFace.Create(p, face, 182f, at, Mood.Cross);
                else if (picture != null) UIBuild.Image("Picture", p, picture, Color.white, new Vector2(176f, 176f), at).raycastTarget = false;
            }
            string who = boss != null ? Loc.F("Just you against {0}, in {1}", boss, Cosmetics.BossTable.displayName) : wave.Players == 2 ? Loc.T("Just you and one computer") : Loc.F("You and {0} computers", wave.Players - 1);
            UIKit.Label(p, who + ", " + Loc.T(wave.Level == 0 ? "easy" : wave.Level == 1 ? "normal" : "hard"), 28f, new Vector2(1200f, 42f), new Vector2(0f, 256f), TextAlignmentOptions.Center, UIKit.Text);

            var pop = new List<Transform>();
            int down = wave.Rules.FaceDownCards;
            for (int i = 0; i < down; i++)
            {
                var spot = UIBuild.Rect("Down", p, new Vector2(100f, 140f), new Vector2((i - (down - 1) * 0.5f) * 112f, 152f));
                DailyGamesPanel.Back(spot, Vector2.zero, 100f, 140f);
                pop.Add(spot);
            }
            UIKit.Label(p, (down == 1 ? Loc.T("1 face-down card each") : Loc.F("{0} face-down cards each", down)) + "  <color=#FFFFFF66>•</color>  <color=#7FE3FF>" + Loc.T(WaveRules.TwistNames[(int)wave.Extra]) + "</color>", 30f, new Vector2(1440f, 44f), new Vector2(0f, 58f), TextAlignmentOptions.Center, down == 3 ? UIKit.Text : UIKit.Gold, true);

            pop.AddRange(RulesPanel.Tiles(p, theme, wave.Rules, -36f));
            UIKit.Label(p, boss != null ? chanceUsed ? "Beat the boss! Your extra try is used, so this is the one that counts." : "Beat the boss! You can lose once and try again." : chanceUsed ? "Don't come last! Your extra try is used, so this is the one that counts." : "Don't come last! You can lose once and try the wave again.", 27f, new Vector2(1400f, 44f),
                new Vector2(0f, -272f), TextAlignmentOptions.Center, chanceUsed ? RulesPanel.Off : UIKit.Text, true);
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
