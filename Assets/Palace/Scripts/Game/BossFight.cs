using System.Collections;
using TMPro;
using UnityEngine;

namespace Palace
{
    // The secret boss, SShedhead. Once every achievement is unlocked, an eye opens on the main menu: tap it and you're pulled into the void,
    // with four of the characters on your side. Normal rules, played fairly. Finish before SShedhead and their picture is yours.
    public static class BossFight
    {
        public const int Allies = 4;                          // two each side, with the boss at the top of the table
        private const string OpenKey = "palace.boss.open", NoticedKey = "palace.boss.noticed";
        public static System.Action IntroShown;
        public static bool TestOpen;                          // test pictures only

        // Earned by completing every achievement, and kept for good (even if more achievements are added later).
        public static bool Open
        {
            get
            {
                if (TestOpen || PlayerPrefs.GetInt(OpenKey, 0) == 1) return true;
                if (Progress.UnlockedCount < Progress.Achievements.Length) return false;
                PlayerPrefs.SetInt(OpenKey, 1);
                return true;
            }
        }

        // The first time the eye is there, it makes itself known.
        public static bool Noticed
        {
            get => PlayerPrefs.GetInt(NoticedKey, 0) == 1;
            set => PlayerPrefs.SetInt(NoticedKey, value ? 1 : 0);
        }

        public static IEnumerator Notice(RectTransform menu)
        {
            AudioManager.Play(Sfx.Dread, 0.7f);
            yield return Glimpse(menu);
        }

        // The eyes fill the screen for a moment, then they're gone, all but one.
        private static IEnumerator Glimpse(RectTransform menu)
        {
            if (menu == null) yield break;
            var layer = UIBuild.Stretch("Glimpse", menu);
            layer.SetAsLastSibling();
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;
            WatchingVoid.Create(layer, 0, 0.6f);
            CoroutineHost.Run(Words(layer, "SOMETHING HAS OPENED ITS EYES", 70f, new Vector2(0f, 40f), 3f));
            yield return Tween.Run(3.2f, t => { if (group != null) group.alpha = Mathf.Clamp01(Mathf.Min(t * 5f, (1f - t) * 4f)) * 0.96f; }, t => t);
            if (layer != null) Object.Destroy(layer.gameObject);
        }

        // Everything goes dark, the eyes open one after another, and you're gone.
        public static IEnumerator Summon(RectTransform menu, System.Action go)
        {
            var layer = UIKit.Layer(menu, "Summons", new Color(0f, 0f, 0f, 0.001f));
            layer.SetAsLastSibling();
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            AudioManager.Play(Sfx.Dread, 0.9f);
            var eyes = WatchingVoid.Create(layer, 0, 2.2f);
            eyes.LookAt(new Vector2(0f, -200f));
            yield return Tween.Run(0.8f, t => { if (group != null) group.alpha = t; });
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Words(layer, "YOU HAVE BEEN SEEN", 92f, new Vector2(0f, 60f), 1.7f);
            if (layer == null) yield break;
            eyes.Startle();
            var flash = UIBuild.StretchImage("Flash", layer, null, new Color(1f, 0.93f, 0.9f, 0f));
            yield return Tween.Run(0.35f, t => { if (flash != null) flash.color = new Color(1f, 0.93f, 0.9f, t); });
            go();
        }

        // Before the cards are dealt: who you're up against. A tap skips it.
        public static IEnumerator Intro(RectTransform hud)
        {
            var layer = UIKit.Layer(hud, "BossIntro", new Color(0.02f, 0f, 0.03f, 0.72f));
            layer.SetAsLastSibling();
            bool skip = false;
            layer.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => skip = true);
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            AudioManager.Play(Sfx.Dread, 0.7f);
            var face = UIBuild.Image("Boss", layer, CharacterArt.Get(Characters.Boss.Picture), Color.white, new Vector2(330f, 330f), new Vector2(0f, 190f));
            face.raycastTarget = false;
            UIKit.Label(layer, Characters.Boss.Name.ToUpperInvariant(), 120f, new Vector2(1600f, 150f), new Vector2(0f, -70f), TextAlignmentOptions.Center, new Color(1f, 0.34f, 0.24f), true).characterSpacing = 10f;
            UIKit.Label(layer, "Made this game. Has already seen how it ends.", 36f, new Vector2(1500f, 54f), new Vector2(0f, -168f), TextAlignmentOptions.Center, UIKit.Text);
            UIKit.Label(layer, "You and everyone else against SShedhead. Get rid of your cards first to win.", 28f, new Vector2(1500f, 46f), new Vector2(0f, -236f), TextAlignmentOptions.Center, UIKit.Gold);
            yield return Tween.Run(0.5f, t =>
            {
                if (group == null) return;
                group.alpha = t;
                face.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, t);
            });
            IntroShown?.Invoke(); // test pictures only
            for (float end = Time.unscaledTime + 3.6f; Time.unscaledTime < end && !skip;) yield return null;
            yield return Tween.Run(0.35f, t => { if (group != null) group.alpha = 1f - t; });
            if (layer != null) Object.Destroy(layer.gameObject);
        }

        private static IEnumerator Words(RectTransform layer, string words, float size, Vector2 at, float seconds)
        {
            if (layer == null) yield break;
            var text = UIKit.Label(layer, words, size, new Vector2(1700f, 140f), at, TextAlignmentOptions.Center, new Color(1f, 0.36f, 0.28f), true);
            text.characterSpacing = 14f;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 220);
            yield return Tween.Run(seconds, t =>
            {
                if (text == null) return;
                text.alpha = Mathf.Clamp01(t * 5f);
                text.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1.06f, t);
            }, t => t);
        }
    }
}
