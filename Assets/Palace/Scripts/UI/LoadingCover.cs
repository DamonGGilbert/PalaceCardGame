using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Palace
{
    // The "Getting the table ready…" screen shown while a game is set up.
    public sealed class LoadingCover : MonoBehaviour
    {
        private static LoadingCover current;

        // Testing: the loading screen is up.
        public static bool Showing => current != null;

        public static bool Painting; // the burn and win pictures aren't ready yet

        private CanvasGroup group;
        private TextMeshProUGUI line;
        private RectTransform[] faces;
        private float shownAt;
        private bool hiding;

        public static void Show()
        {
            if (current != null) return;
            Painting = false;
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
            var bg = UIBuild.StretchImage("Backdrop", go.transform, null, new Color(0.075f, 0.042f, 0.03f, 1f));
            bg.raycastTarget = true; // no taps reach the table until it's ready
            var glow = UIBuild.Image("Glow", go.transform, FxSprites.Dot, new Color(0.95f, 0.76f, 0.3f, 0.12f), new Vector2(1100f, 700f), new Vector2(0f, 40f));
            glow.raycastTarget = false;

            // Three of the gang, waiting for their cards.
            cover.faces = new RectTransform[3];
            int first = Random.Range(0, CharacterArt.Cast.Length);
            for (int i = 0; i < 3; i++)
            {
                string who = CharacterArt.Cast[(first + i * 3) % CharacterArt.Cast.Length];
                var face = UIBuild.Image("Face" + i, go.transform, CharacterArt.Face(who, i == 1 ? Mood.Happy : Mood.Idle), Color.white, Vector2.one * 190f, Vector2.zero);
                face.raycastTarget = false;
                cover.faces[i] = face.rectTransform;
                cover.Place(i, 0f);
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

        // The table is built: fade the cover away once the game is running smoothly.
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
            // Waits for a few smooth frames in a row, but never more than a few seconds.
            float giveUp = Time.realtimeSinceStartup + 4f, latest = giveUp + 11f;
            int smooth = 0;
            while (Painting && Time.realtimeSinceStartup < latest || (smooth < 4 || !picturesReady) && Time.realtimeSinceStartup < giveUp)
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
            for (int i = 0; i < faces.Length; i++) Place(i, Mathf.Max(0f, Mathf.Sin(now * 4f - i * 1.1f))); // they hop one after the other
        }

        private void Place(int i, float hop)
        {
            faces[i].anchoredPosition = new Vector2((i - 1) * 205f, 130f + hop * 34f);
            faces[i].localScale = new Vector3(1f - hop * 0.04f, 1f + hop * 0.05f, 1f);
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (current == this) current = null;
        }
    }
}
