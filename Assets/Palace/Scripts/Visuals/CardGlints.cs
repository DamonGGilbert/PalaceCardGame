using UnityEngine;

namespace Palace
{
    // A glint runs across a show card every few seconds (the main menu's fans).
    public sealed class CardGlints : MonoBehaviour
    {
        public float Delay = 2f;
        private float nextAt = -1f;

        private void OnEnable() => nextAt = -1f;

        private void Update()
        {
            if (nextAt < 0f) nextAt = Time.unscaledTime + Delay;
            if (Time.unscaledTime < nextAt) return;
            nextAt = Time.unscaledTime + 6f;
            if (TryGetComponent(out CardView view)) CardSpring.Of(view).Glint(0f);
        }
    }
}
