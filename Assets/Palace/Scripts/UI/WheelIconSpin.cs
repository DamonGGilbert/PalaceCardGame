using UnityEngine;

namespace Palace
{
    /// <summary>
    /// Turns the main menu's little prize wheel: a lazy drift normally, a livelier spin when a spin is
    /// waiting. Respects Settings > Animations. Its own file, named after the class, so Unity finds it.
    /// </summary>
    public sealed class WheelIconSpin : MonoBehaviour
    {
        public bool Ready;   // a spin is waiting

        private float speed;

        private void Update()
        {
            if (!UIMotion.Enabled) return;
            float target = Ready ? 90f : 14f;
            speed = Mathf.MoveTowards(speed, target, 120f * Time.unscaledDeltaTime);
            transform.Rotate(0f, 0f, -speed * Time.unscaledDeltaTime);
        }
    }
}
