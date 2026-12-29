using UnityEngine;

namespace Palace
{
    // Keeps something turning clockwise, easing to a new speed when Speed changes (degrees a second).
    public sealed class SpinAround : MonoBehaviour
    {
        public float Speed = 14f;

        private float current;

        private void Update()
        {
            if (!UIMotion.Enabled) return;
            current = Mathf.MoveTowards(current, Speed, Mathf.Max(120f, Speed) * 1.5f * Time.unscaledDeltaTime);
            transform.Rotate(0f, 0f, -current * Time.unscaledDeltaTime);
        }
    }
}
