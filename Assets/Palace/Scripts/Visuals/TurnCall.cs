using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // "YOUR TURN" below the table: big gold letters that pop in with a flash and glow while it waits, with what you can play in small letters underneath.
    public sealed class TurnCall : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.82f, 0.32f);

        private RectTransform title;
        private TextMeshProUGUI need;
        private Image glow, flash;
        private float shownAt;

        public static TurnCall Create(Transform parent, Vector2 position)
        {
            var root = UIBuild.Rect("TurnCall", parent, new Vector2(430f, 110f), position);
            var call = root.gameObject.AddComponent<TurnCall>();
            call.glow = UIBuild.Image("Glow", root, FxSprites.Dot, Color.clear, new Vector2(520f, 190f), new Vector2(0f, 18f));
            call.flash = UIBuild.Image("Flash", root, FxSprites.Dot, Color.clear, new Vector2(560f, 90f), new Vector2(0f, 20f));
            call.glow.raycastTarget = call.flash.raycastTarget = false;
            var text = UIKit.Label(root, "YOUR TURN", 56f, new Vector2(430f, 70f), new Vector2(0f, 25f), TextAlignmentOptions.Center, Gold, true);
            Fit(text, 56f);
            text.outlineWidth = 0.18f;
            text.outlineColor = new Color32(60, 22, 0, 255);
            call.title = text.rectTransform;
            TextGleam.Add(text, 1.8f, 0.5f, 0.8f);
            call.need = UIKit.Label(root, "", 28f, new Vector2(430f, 38f), new Vector2(0f, -26f), TextAlignmentOptions.Center, UIKit.Text, true);
            Fit(call.need, 28f);
            root.gameObject.SetActive(false);
            return call;
        }

        private static void Fit(TextMeshProUGUI text, float most)
        {
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = most * GameSettings.TextScale;
        }

        // null hides it.
        public void Set(string whatToDo)
        {
            bool on = !string.IsNullOrEmpty(whatToDo);
            if (on && need.text != whatToDo) need.text = whatToDo;
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
        }

        // Pops in again with its flash: as it appears, and as a reminder when you've been sitting on your go.
        public void Pop()
        {
            shownAt = Time.unscaledTime;
            Update();
        }

        private void OnEnable() => Pop();

        private void Update()
        {
            if (title == null) return;
            if (!UIMotion.Enabled)
            {
                title.localScale = Vector3.one;
                flash.color = Color.clear;
                glow.color = new Color(1f, 0.6f, 0.15f, 0.4f);
                return;
            }
            float t = Time.unscaledTime - shownAt, wave = 0.5f + 0.5f * Mathf.Sin(t * 3.6f), pop = Mathf.Clamp01(t / 0.4f);
            float back = 1f + 2.7f * Mathf.Pow(pop - 1f, 3f) + 1.7f * Mathf.Pow(pop - 1f, 2f); // lands with a little overshoot
            title.localScale = Vector3.one * (pop < 1f ? Mathf.LerpUnclamped(0.4f, 1f, back) : 1f + 0.04f * wave);
            glow.color = new Color(1f, 0.6f, 0.15f, (0.3f + 0.3f * wave) * pop);
            glow.rectTransform.localScale = Vector3.one * (0.94f + 0.12f * wave);
            float burst = Mathf.Clamp01(t / 0.55f);
            flash.color = new Color(1f, 0.93f, 0.7f, 0.85f * (1f - burst));
            flash.rectTransform.localScale = new Vector3(0.4f + burst, 1f - 0.6f * burst, 1f);
        }
    }
}
