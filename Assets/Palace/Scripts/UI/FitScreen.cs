using UnityEngine;

namespace Palace
{
    // Menu panels fill nearly the whole screen: the wood stretches to the safe area and everything on it is scaled up to fit.
    public sealed class FitScreen : MonoBehaviour
    {
        private const float Margin = 14f;

        private RectTransform wood, content;
        private Vector2 size;
        private float maxScale;
        private bool fill;
        private Rect lastSafe;
        private readonly UnityEngine.UI.Image[] suits = new UnityEngine.UI.Image[4];

        // The suit pictures (spades, hearts, diamonds, clubs), drawn faintly on the wood either side of narrow menus.
        public static Sprite[] SuitSprites;
        private Vector2 lastCanvas;

        // content: what the menu code builds on, size units big. fill: the wood covers the screen; otherwise it's just round the content.
        public static FitScreen Create(Transform parent, Vector2 size, bool fill, float maxScale)
        {
            var holder = UIBuild.Rect("Fit", parent, Vector2.zero, Vector2.zero);
            var fit = holder.gameObject.AddComponent<FitScreen>();
            fit.wood = UIKit.Panel(holder, size, Vector2.zero).rectTransform;
            fit.content = UIBuild.Rect("Content", holder, size, Vector2.zero);
            fit.size = size;
            fit.fill = fill;
            fit.maxScale = maxScale;
            if (fill && SuitSprites != null)
                for (int i = 0; i < 4; i++)
                {
                    fit.suits[i] = UIBuild.Image("Suit", fit.wood, SuitSprites[i], new Color(1f, 0.82f, 0.45f, 0.13f), Vector2.one * 170f, Vector2.zero);
                    fit.suits[i].preserveAspect = true;
                }
            fit.Apply();
            return fit;
        }

        public Transform Content => content;
        public Transform Wood => wood;

        // The room a menu has, in canvas units: the safe area less a small margin.
        public static Vector2 Area => SafeRect().size - Vector2.one * Margin * 2f;

        // How wide a menu of this height can be in its own units when it fills the screen (never less than min).
        public static float WidthFor(float height, float min)
        {
            Vector2 area = Area;
            return Mathf.Max(min, area.x / Mathf.Min(area.y / height, area.x / min));
        }

        // The canvas is 1920 x 1080, stretched longer or taller to match the screen's shape (CanvasScaler "Expand").
        private static Vector2 CanvasSize
        {
            get
            {
                if (Screen.width <= 0 || Screen.height <= 0) return new Vector2(1920f, 1080f);
                float scale = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
                return new Vector2(Screen.width / scale, Screen.height / scale);
            }
        }

        // Keeps a rect the size of the safe area (the main menu, whose buttons sit in the real corners).
        public static void Cover(RectTransform rt)
        {
            var fit = rt.gameObject.AddComponent<FitScreen>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            fit.Apply();
        }

        // The safe area in canvas units, measured from the middle of the canvas.
        private static Rect SafeRect()
        {
            Vector2 full = CanvasSize;
            if (Screen.width <= 0 || Screen.height <= 0) return new Rect(-full * 0.5f, full);
            Rect s = Screen.safeArea;
            Vector2 min = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height), max = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
            if (Application.isMobilePlatform) // curved screen edges aren't reported (see SafeAreaFitter)
            {
                min.x = Mathf.Max(min.x, 0.02f);
                max.x = Mathf.Min(max.x, 0.98f);
            }
            return Rect.MinMaxRect((min.x - 0.5f) * full.x, (min.y - 0.5f) * full.y, (max.x - 0.5f) * full.x, (max.y - 0.5f) * full.y);
        }

        private void Apply()
        {
            Rect safe = SafeRect();
            lastCanvas = CanvasSize;
            lastSafe = Screen.safeArea;
            Vector2 area = safe.size - Vector2.one * Margin * 2f;
            // The parent may already sit in the safe area (the HUD in a game), so measure from the canvas.
            Vector2 centre = safe.center;
            var canvas = GetComponentInParent<Canvas>(true);
            if (canvas != null && transform.parent != null) centre = transform.parent.InverseTransformPoint(canvas.rootCanvas.transform.TransformPoint(centre));
            if (wood == null)
            {
                var rt = (RectTransform)transform;
                rt.sizeDelta = area;
                rt.anchoredPosition = centre;
                return;
            }
            float scale = Mathf.Min(maxScale, Mathf.Min(area.x / size.x, area.y / size.y));
            wood.anchoredPosition = content.anchoredPosition = centre;
            wood.sizeDelta = fill ? area : size * scale;
            content.localScale = Vector3.one * scale;
            float side = (area.x - size.x * scale) * 0.5f; // bare wood left and right
            for (int i = 0; i < 4 && suits[i] != null; i++)
            {
                suits[i].gameObject.SetActive(side > 110f);
                float across = Mathf.Min(230f, side * 0.78f);
                suits[i].rectTransform.sizeDelta = Vector2.one * across;
                suits[i].rectTransform.anchoredPosition = new Vector2((area.x - side) * 0.5f * (i < 2 ? -1f : 1f), area.y * (i % 2 == 0 ? 0.22f : -0.22f));
                suits[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, i == 0 || i == 3 ? 12f : -12f);
            }
        }

        private void LateUpdate()
        {
            if (CanvasSize != lastCanvas || Screen.safeArea != lastSafe) Apply();
        }
    }
}
