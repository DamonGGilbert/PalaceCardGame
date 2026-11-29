using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Keeps a UI piece turning clockwise, easing to a new speed when <see cref="Speed"/> changes (degrees per
    /// second): the main menu's little prize wheel, the hand on the game's speed-up stopwatch.
    /// Respects Settings > Animations. Its own file, named after the class, so Unity finds it.
    /// </summary>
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
