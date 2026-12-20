using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Springy card movement: cards glide to their place in your hand, spring up when picked, and a glint runs across them.
    // It sleeps when nothing is moving.
    public sealed class CardSpring : MonoBehaviour
    {
        private CardView view;
        private RectTransform rt;
        private Vector2 to, speed;
        private float toAngle, angleSpeed, lift, liftSpeed, hopAt = -1f, glintAt = -1f;
        private bool gliding;
        private RectTransform window, band;

        public bool HasPlace { get; private set; } // false: only the lift is sprung (cards on the table)

        public static CardSpring Of(CardView view)
        {
            if (view.TryGetComponent(out CardSpring spring)) return spring;
            spring = view.gameObject.AddComponent<CardSpring>();
            spring.view = view;
            spring.rt = (RectTransform)view.transform;
            return spring;
        }

        // Glide from one place to another.
        public void Glide(Vector2 from, float fromAngle, Vector2 target, float angle, bool sameCard)
        {
            HasPlace = true;
            to = target;
            toAngle = angle;
            if (!sameCard) { speed = Vector2.zero; angleSpeed = 0f; }
            if (!UIMotion.Enabled || !isActiveAndEnabled) { Settle(); return; }
            Put(from, fromAngle);
            gliding = enabled = true;
        }

        public void Pause() => gliding = false; // something else is moving it (a card being dragged)
        public void Resume() { if (HasPlace) gliding = enabled = true; }

        public void Lift(float height)
        {
            lift = height;
            enabled = true;
            if (height > 0f) Glint(0f);
        }

        // A little jump: "you can play me".
        public void Hop(float delay)
        {
            if (!UIMotion.Enabled) return;
            hopAt = Time.unscaledTime + delay;
            enabled = true;
            Glint(delay);
        }

        public void Glint(float delay)
        {
            if (!UIMotion.Enabled) return;
            if (window == null)
            {
                window = UIBuild.Rect("Glint", view.TagRoot, new Vector2(CardView.Width - 10f, CardView.Height - 10f), Vector2.zero);
                window.gameObject.AddComponent<RectMask2D>();
                band = UIBuild.Image("Band", window, FxSprites.Dot, new Color(1f, 1f, 0.94f, 0.85f), new Vector2(84f, CardView.Height * 2.2f), Vector2.zero).rectTransform;
                band.localEulerAngles = new Vector3(0f, 0f, -24f);
            }
            window.gameObject.SetActive(false);
            window.SetAsLastSibling();
            glintAt = Time.unscaledTime + delay;
            enabled = true;
        }

        private void Put(Vector2 at, float angle)
        {
            rt.anchoredPosition = at;
            rt.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        private void Settle()
        {
            gliding = false;
            speed = Vector2.zero;
            angleSpeed = 0f;
            if (HasPlace && rt != null) Put(to, toAngle);
        }

        private void OnDisable()
        {
            if (view == null) return;
            if (gliding && !view.Held) Settle();
            liftSpeed = 0f;
            hopAt = glintAt = -1f;
            ((RectTransform)view.TagRoot).anchoredPosition = new Vector2(0f, lift);
            if (window != null) window.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f), now = Time.unscaledTime;
            float stiff = 17f / Mathf.Max(0.5f, GameSettings.AnimationScale);
            bool busy = false;

            if (gliding && !view.Held)
            {
                Vector2 at = rt.anchoredPosition;
                float angle = Mathf.DeltaAngle(0f, rt.localEulerAngles.z);
                speed += ((to - at) * stiff * stiff - speed * stiff * 1.5f) * dt;
                angleSpeed += ((toAngle - angle) * stiff * stiff - angleSpeed * stiff * 1.5f) * dt;
                at += speed * dt;
                angle += angleSpeed * dt;
                if ((to - at).sqrMagnitude < 0.2f && speed.sqrMagnitude < 30f && Mathf.Abs(toAngle - angle) < 0.1f) Settle();
                else { Put(at, angle); busy = true; }
            }
            else if (view.Held) busy = true;

            // Picked: springs up past its mark and settles.
            var visual = (RectTransform)view.TagRoot;
            float y = visual.anchoredPosition.y, hop = 0f;
            if (hopAt >= 0f)
            {
                float t = (now - hopAt) / 0.36f;
                if (t >= 1f) hopAt = -1f;
                else if (t > 0f) hop = 26f * Mathf.Sin(t * Mathf.PI);
                busy = true;
            }
            liftSpeed += ((lift + hop - y) * 700f - liftSpeed * 30f) * dt;
            y += liftSpeed * dt;
            if (hop == 0f && Mathf.Abs(lift - y) < 0.2f && Mathf.Abs(liftSpeed) < 8f) { y = lift; liftSpeed = 0f; }
            else busy = true;
            visual.anchoredPosition = new Vector2(0f, y);

            if (glintAt >= 0f)
            {
                float t = (now - glintAt) / 0.42f;
                busy = true;
                if (t >= 1f) { glintAt = -1f; window.gameObject.SetActive(false); }
                else if (t > 0f)
                {
                    if (!window.gameObject.activeSelf) window.gameObject.SetActive(true);
                    band.anchoredPosition = new Vector2(Mathf.Lerp(-150f, 150f, t), 0f);
                }
            }
            if (!busy) enabled = false;
        }
    }
}
