using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Palace
{
    // Android's back button (Esc on a computer): finds the button on screen that closes whatever is open.
    public static class BackKey
    {
        // Buttons that only close things (UIKit names each button after its label).
        private static readonly HashSet<string> Closers = new HashSet<string>
        {
            "Button Back", "Button Close", "Button Done", "Button OK", "Button Not now", "Button Go back", "Button Skip", "Button Exit"
        };

        // The closing button in front, or null: one covered by something else, greyed out or still off screen doesn't count.
        public static Button InFront(Transform root)
        {
            Button found = null;
            foreach (var b in root.GetComponentsInChildren<Button>())
                if (Closers.Contains(b.name) && b.interactable && CanBeTapped(b)) found = b; // the last one is drawn on top
            return found;
        }

        // The player is typing: back closes the keyboard, not the screen.
        public static bool Typing
        {
            get
            {
                var picked = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                var input = picked != null ? picked.GetComponent<TMP_InputField>() : null;
                return input != null && input.isFocused;
            }
        }

        private static bool CanBeTapped(Button b)
        {
            var canvas = b.GetComponentInParent<Canvas>();
            if (EventSystem.current == null || canvas == null) return false;
            canvas = canvas.rootCanvas;
            var rt = (RectTransform)b.transform;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var tap = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(camera, rt.TransformPoint(rt.rect.center)) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(tap, hits);
            return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(b.transform);
        }
    }
}
