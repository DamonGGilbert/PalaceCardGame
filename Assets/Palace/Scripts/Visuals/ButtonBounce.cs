using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Palace
{
    // Buttons squish when pressed, spring back past their size, and light spreads from where you touched. They grow a touch on hover (mouse).
    public sealed class ButtonBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private float target = 1f, current = 1f, speed;
        private bool over, down;
        private Selectable selectable;
        private RectTransform window, light;
        private Image lightImage;
        private float lit = 1f, reach;

        private void Awake() => selectable = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData e) { over = true; Retarget(); }
        public void OnPointerExit(PointerEventData e) { over = false; down = false; Retarget(); }
        public void OnPointerUp(PointerEventData e) { down = false; Retarget(); }

        public void OnPointerDown(PointerEventData e)
        {
            down = true;
            Retarget();
            if (selectable != null && !selectable.IsInteractable()) return;
            MenuFx.Tap(transform);
            if (UIMotion.Enabled) Light(e);
        }

        private void Light(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (window == null)
            {
                window = UIBuild.Rect("Touch", transform, rt.rect.size - new Vector2(12f, 12f), Vector2.zero);
                window.gameObject.AddComponent<RectMask2D>();
                lightImage = UIBuild.Image("Light", window, FxSprites.Dot, Color.clear, Vector2.one, Vector2.zero);
                lightImage.raycastTarget = false;
                light = lightImage.rectTransform;
            }
            window.SetAsFirstSibling(); // under the words
            RectTransformUtility.ScreenPointToLocalPointInRectangle(window, e.position, e.pressEventCamera, out Vector2 at);
            light.anchoredPosition = at;
            bool round = TryGetComponent(out Image image) && image.sprite == UIKit.CircleSprite;
            reach = round ? Mathf.Min(rt.rect.width, rt.rect.height) * 0.9f : rt.rect.width * 2.2f;
            lit = 0f;
        }

        private void Retarget()
        {
            bool active = selectable == null || selectable.IsInteractable();
            target = !active || !UIMotion.Enabled ? 1f : down ? 0.92f : over ? 1.05f : 1f;
        }

        private void OnDisable()
        {
            over = down = false;
            target = current = 1f;
            speed = 0f;
            lit = 1f;
            if (lightImage != null) lightImage.color = Color.clear;
            if (transform.localScale.x > 0.01f) transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (lit < 1f)
            {
                lit = Mathf.Min(1f, lit + Time.unscaledDeltaTime / 0.45f);
                light.sizeDelta = Vector2.one * reach * Tween.EaseOutCubic(lit);
                lightImage.color = new Color(1f, 1f, 0.92f, 0.55f * (1f - lit));
            }
            if (Mathf.Abs(current - target) < 0.001f && Mathf.Abs(speed) < 0.01f) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            speed += ((target - current) * 900f - speed * 26f) * dt;
            current += speed * dt;
            transform.localScale = Vector3.one * current;
        }
    }
}
