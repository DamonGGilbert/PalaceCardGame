using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Palace
{
    /// <summary>
    /// The "Getting the table ready…" screen shown while a game is set up. It goes up before the Game scene loads
    /// (so the pause while the table, seats and banners are built is hidden) and fades away once the table is ready
    /// and the game is running smoothly. Its own file, named after the class, so Unity finds it.
    /// </summary>
    public sealed class LoadingCover : MonoBehaviour
    {
        private static LoadingCover current;

        /// <summary>Testing: the loading screen is up.</summary>
        public static bool Showing => current != null;

        private CanvasGroup group;
        private TextMeshProUGUI line;
        private RectTransform[] cards;
        private float shownAt;
        private bool hiding;

        public static void Show()
        {
            if (current != null) return;
            var go = new GameObject("LoadingCover");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 990; // over the game, under a test ad
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var cover = go.AddComponent<LoadingCover>();
            cover.group = go.AddComponent<CanvasGroup>();
            var bg = UIBuild.StretchImage("Backdrop", go.transform, null, new Color(0.035f, 0.045f, 0.06f, 1f));
            bg.raycastTarget = true; // no taps reach the table until it's ready
            var glow = UIBuild.Image("Glow", go.transform, FxSprites.Dot, new Color(0.95f, 0.76f, 0.3f, 0.12f), new Vector2(1100f, 700f), new Vector2(0f, 40f));
            glow.raycastTarget = false;

            // Three card backs fanning gently, like a deck being shuffled.
            cover.cards = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var card = UIBuild.Image("Card" + i, go.transform, UIKit.PanelSprite, new Color(0.55f, 0.12f, 0.12f, 1f), new Vector2(92f, 130f), new Vector2(0f, 120f));
                card.type = UIKit.PanelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                card.raycastTarget = false;
                var inner = UIBuild.Image("Edge", card.transform, UIKit.PanelSprite, new Color(0.95f, 0.76f, 0.3f, 0.9f), new Vector2(76f, 114f), Vector2.zero);
                inner.type = card.type;
                inner.raycastTarget = false;
                var face = UIBuild.Image("Back", inner.transform, UIKit.PanelSprite, new Color(0.45f, 0.08f, 0.1f, 1f), new Vector2(68f, 106f), Vector2.zero);
                face.type = card.type;
                face.raycastTarget = false;
                cover.cards[i] = card.rectTransform;
            }

            var title = UIBuild.Text("Title", go.transform, Loc.T("Getting the table ready…"), 56f, UIKit.Gold, new Vector2(1400f, 90f),
                new Vector2(0f, -40f), TextAlignmentOptions.Center, UIKit.Font, true);
            title.raycastTarget = false;
            cover.line = UIBuild.Text("Line", go.transform, "", 30f, UIKit.Muted, new Vector2(1000f, 50f), new Vector2(0f, -110f),
                TextAlignmentOptions.Center, UIKit.Font, false);
            cover.line.raycastTarget = false;
            cover.shownAt = Time.realtimeSinceStartup;
            current = cover;
            if (GameSettings.ClassicFaces) cover.StartCoroutine(cover.LoadPictures());
            SceneManager.activeSceneChanged += cover.OnSceneChanged;
            Debug.Log("[Palace] loading screen up");
        }

        private bool picturesReady = true;

        private IEnumerator LoadPictures()
        {
            picturesReady = false;
            yield return CourtArt.Preload();
            picturesReady = true;
        }

        /// <summary>The table is built: fade the cover away once the game is running smoothly.</summary>
        public static void TableReady()
        {
            if (current != null && !current.hiding) current.StartCoroutine(current.HideWhenSmooth());
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            // Back to the menu (a failed join, say): nothing to wait for.
            if (to.name != GameLaunch.GameScene && !hiding) StartCoroutine(FadeOut());
        }

        private IEnumerator HideWhenSmooth()
        {
            hiding = true;
            // Wait for a few smooth frames in a row (the first frames after building the table are slow), but
            // never more than a few seconds, and keep the screen up long enough to read.
            float giveUp = Time.realtimeSinceStartup + 4f;
            int smooth = 0;
            while ((smooth < 4 || !picturesReady) && Time.realtimeSinceStartup < giveUp)
            {
                yield return null;
                smooth = Time.unscaledDeltaTime < 0.05f ? smooth + 1 : 0;
            }
            while (Time.realtimeSinceStartup - shownAt < 0.4f) yield return null;
            yield return FadeOut();
        }

        private IEnumerator FadeOut()
        {
            hiding = true;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.3f;
                group.alpha = 1f - Mathf.Clamp01(t);
                yield return null;
            }
            Debug.Log("[Palace] loading screen down after " + (Time.realtimeSinceStartup - shownAt).ToString("0.0") + "s");
            Destroy(gameObject);
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            float age = now - shownAt;
            // A safety net: never cover the game for long whatever happens.
            if (age > 20f && !hiding) StartCoroutine(FadeOut());

            line.text = Loc.T("Shuffling the cards") + new string('.', 1 + (int)(age * 3f) % 3);
            if (!UIMotion.Enabled) return;
            for (int i = 0; i < cards.Length; i++)
            {
                float wave = Mathf.Sin(now * 3.2f + i * 2.1f);
                cards[i].anchoredPosition = new Vector2((i - 1) * 46f + wave * 14f, 120f + Mathf.Abs(wave) * 10f);
                cards[i].localRotation = Quaternion.Euler(0f, 0f, (1 - i) * 12f + wave * 6f);
            }
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (current == this) current = null;
        }
    }
}
