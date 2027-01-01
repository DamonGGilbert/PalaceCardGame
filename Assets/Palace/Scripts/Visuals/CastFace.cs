using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A character's face in their picture. It blinks, reacts, then goes back to how they feel about the game.
    public sealed class CastFace : MonoBehaviour
    {
        private const float DiscShare = 208f / 256f, DiscDrop = 12f / 256f; // the disc is smaller than its square, and a little low, so heads can poke out

        private Image image;
        private string who;
        private Mood rest, now;
        private float until, blinkAt, popAt = -1f;

        public RectTransform Rect => image.rectTransform;            // for moving the face about
        public RectTransform Place => (RectTransform)transform.parent.parent; // where the whole thing sits

        // across: the width of the disc, so it matches an ordinary profile picture of that size.
        public static CastFace Create(Transform parent, string who, float across, Vector2 at, Mood mood = Mood.Idle)
        {
            float size = across / DiscShare;
            var place = UIBuild.Rect("Face", parent, Vector2.one * size, at + new Vector2(0f, size * DiscDrop));
            var squash = UIBuild.Rect("Squash", place, Vector2.one * size, Vector2.zero);
            var img = UIBuild.Image("Picture", squash, null, Color.white, Vector2.one * size, Vector2.zero);
            img.raycastTarget = false;
            var face = img.gameObject.AddComponent<CastFace>();
            face.image = img;
            face.Become(who, mood);
            return face;
        }

        public void Become(string character, Mood mood = Mood.Idle)
        {
            who = character;
            rest = now = mood;
            until = 0f;
            blinkAt = Time.unscaledTime + Random.Range(1f, 5f);
            image.sprite = CharacterArt.Face(who, mood);
        }

        // How they feel until something happens.
        public void Rest(Mood mood)
        {
            rest = mood;
            if (Time.unscaledTime >= until) Show(mood);
        }

        public void React(Mood mood, float seconds)
        {
            until = Time.unscaledTime + seconds;
            Show(mood);
        }

        private void Show(Mood mood)
        {
            if (mood == now) return;
            now = mood;
            image.sprite = CharacterArt.Face(who, mood);
            popAt = Time.unscaledTime;
            blinkAt = Time.unscaledTime + Random.Range(2f, 5f);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (until > 0f && t >= until) { until = 0f; Show(rest); }
            if (now == Mood.Idle && t >= blinkAt)
            {
                bool shut = t < blinkAt + 0.13f;
                image.sprite = CharacterArt.Face(who, shut ? Mood.Blink : Mood.Idle);
                if (!shut) blinkAt = t + (Random.value < 0.2f ? 0.12f : Random.Range(2.5f, 6.5f)); // now and then, twice
            }
            if (popAt < 0f) return;
            // A little squash and stretch as the face changes.
            float k = Mathf.Clamp01((t - popAt) / 0.3f), spring = UIMotion.Enabled ? Mathf.Sin(k * Mathf.PI * 2f) * (1f - k) * 0.12f : 0f;
            transform.parent.localScale = new Vector3(1f - spring, 1f + spring, 1f);
            if (k >= 1f) popAt = -1f;
        }
    }
}
