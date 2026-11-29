using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Shrinks this RectTransform to the device's safe area, so buttons and text are never
    /// hidden behind a phone's notch, camera hole or rounded corners.
    /// Put it on a full-screen panel and place HUD elements (buttons, menus) inside it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea || Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y)
                Apply();
        }

        private void Apply()
        {
            lastSafeArea = Screen.safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 min = lastSafeArea.position;
            Vector2 max = lastSafeArea.position + lastSafeArea.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            // Phones with curved screen edges don't report the curve as unsafe, so keep the buttons a little
            // way in from the sides and top on phones anyway (only where the safe area doesn't already).
            if (Application.isMobilePlatform)
            {
                const float side = 0.025f, top = 0.015f;
                min.x = Mathf.Max(min.x, side);
                max.x = Mathf.Min(max.x, 1f - side);
                max.y = Mathf.Min(max.y, 1f - top);
            }

            var rt = (RectTransform)transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
