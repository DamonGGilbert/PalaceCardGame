using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // A character on the main menu, sat across the table or standing in your world. Somebody different each time the game is opened. Tap them for a chat or a tip.
    public sealed class MenuHost : MonoBehaviour
    {
        private const float Wide = 560f, High = 707f;    // the pictures
        private const float ThreadX = -0.031f;           // where Nettie's thread leaves the top of hers
        private const float Hop = 0.55f, Chuffed = 2.4f; // seconds

        private static readonly string[] tonight = new string[2];
        private static bool greeted;

        private RectTransform body, bubble;
        private Image picture;
        private TextMeshProUGUI words;
        private Character who;
        private Sprite idle, happy;
        private bool hangs;
        private float swing; // less on a longer thread
        private float hopAt = -10f, hushAt;
        private int chats;

        // Two different characters for this visit. A newcomer meets Shedley first.
        private static string Tonight(int seat)
        {
            if (tonight[0] == null)
            {
                string[] cast = CharacterArt.Cast, asked = TestArgs.Value("-palace-host")?.Split(',');
                int first = asked != null ? Array.IndexOf(cast, asked[0]) : Progress.TotalXp <= 0 ? 0 : UnityEngine.Random.Range(0, cast.Length);
                tonight[0] = cast[first];
                tonight[1] = asked != null && asked.Length > 1 ? asked[1] : cast[(first + UnityEngine.Random.Range(1, cast.Length)) % cast.Length];
            }
            return tonight[seat];
        }

        // feet: where they stand. high: how tall the picture is there. chat: what their words are drawn on, if they're sat behind a table.
        public static MenuHost Create(Transform parent, int seat, Vector2 feet, float high, Transform chat = null, Vector2 wordsAt = default)
        {
            string name = Tonight(seat);
            Character who = Characters.Find(name);
            Sprite idle = CharacterArt.Figure(name, false);
            if (who == null || idle == null) return null;
            bool sat = chat != null;

            float wide = high * Wide / High;
            var root = UIBuild.Rect("Host", parent, Vector2.zero, feet);
            var host = root.gameObject.AddComponent<MenuHost>();
            host.who = who;
            host.idle = idle;
            host.happy = CharacterArt.Figure(name, true);
            host.hangs = name == "Nettie";

            var moving = UIBuild.Rect("Moving", root, Vector2.zero, Vector2.zero);
            UIBuild.OwnCanvas(moving.gameObject); // they breathe, so they're redrawn every frame
            if (!host.hangs && !sat) UIBuild.Image("Shadow", moving, FxSprites.Dot, new Color(0.02f, 0f, 0.05f, 0.6f), new Vector2(wide * 0.92f, high * 0.13f), new Vector2(0f, high * 0.035f)).raycastTarget = false;
            // Everyone else stands; Nettie hangs from the leaves, so she swings from there. Her thread stays below the level panel.
            float pivot = !host.hangs ? 0f : sat ? FitScreen.Area.y * 0.5f - feet.y + 30f : high * 1.26f;
            host.swing = host.hangs ? high * 1.26f / pivot : 0f;
            host.body = UIBuild.Rect("Body", moving, Vector2.zero, new Vector2(0f, pivot));
            if (host.hangs) UIBuild.Image("Thread", host.body, null, new Color(0.86f, 0.84f, 0.92f, 0.85f), new Vector2(3f, pivot - high * 0.98f), new Vector2(ThreadX * wide, (high * 0.98f - pivot) * 0.5f)).raycastTarget = false;
            host.picture = UIBuild.Image("Picture", host.body, idle, Color.white, new Vector2(wide, high), new Vector2(0f, high * 0.5f - pivot));
            host.picture.raycastTarget = false;

            var touch = UIBuild.Image("Touch", root, null, Color.clear, new Vector2(wide * 0.72f, high * 0.86f), new Vector2(-wide * 0.06f, high * (host.hangs ? 0.6f : 0.45f)));
            touch.raycastTarget = true;
            touch.gameObject.AddComponent<Button>().onClick.AddListener(host.Tapped);

            host.bubble = UIBuild.Rect("Bubble", sat ? chat : root, new Vector2(440f, 104f), sat ? feet + wordsAt : new Vector2(wide * 0.06f, high + 62f));
            UIBuild.OwnCanvas(host.bubble.gameObject);
            var paper = new Color(1f, 0.96f, 0.88f);
            var tail = UIBuild.Image("Tail", host.bubble, null, paper, Vector2.one * 24f, sat ? new Vector2(0f, 50f) : new Vector2(-40f, -50f));
            tail.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
            ShopLook.Box("Paper", host.bubble, paper, host.bubble.sizeDelta, Vector2.zero, 30f);
            host.words = UIKit.Label(host.bubble, "", 27f, new Vector2(404f, 92f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Ink, true);
            host.words.textWrappingMode = TextWrappingModes.Normal;
            host.words.enableAutoSizing = true;
            host.words.fontSizeMin = 19f;
            host.words.fontSizeMax = 27f;
            host.bubble.localScale = Vector3.zero;
            return host;
        }

        // Once each time the game is opened.
        public void Greet()
        {
            if (greeted) return;
            greeted = true;
            Say(Characters.Line(Characters.LineIndex(who, Moment.Hello)), 3.6f);
        }

        public void Tapped()
        {
            Moment[] chat = { Moment.Quip, Moment.Quirk2, Moment.Hello };
            bool tip = ++chats % 2 == 0;
            Say(tip ? DailyTip.Text : Characters.Line(Characters.LineIndex(who, chat[chats / 2 % chat.Length])), tip ? 5.5f : 3.2f);
            if (tip) DailyTip.Next();
            if (who.Voice.HasValue) AudioManager.Play(who.Voice.Value, 0.6f);
            else AudioManager.Play(Sfx.Pop, 0.6f);
            hopAt = Time.unscaledTime;
            if (happy != null) picture.sprite = happy;
        }

        private void Say(string line, float seconds)
        {
            words.text = line;
            hushAt = Time.unscaledTime + seconds;
        }

        private void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool talking = t < hushAt, moving = UIMotion.Enabled;
            bubble.localScale = Vector3.one * (moving ? Mathf.MoveTowards(bubble.localScale.x, talking ? 1f : 0f, dt * 7f) : talking ? 1f : 0f);
            if (picture.sprite != idle && t > hopAt + Chuffed) picture.sprite = idle;
            if (!moving) return;

            float k = Mathf.Clamp01((t - hopAt) / Hop), jump = Mathf.Sin(k * Mathf.PI);
            float breath = 0.008f * Mathf.Sin(t * 1.9f), squash = k < 1f ? 0.05f * Mathf.Sin(k * Mathf.PI * 3f) : 0f;
            if (hangs)
            {
                body.localEulerAngles = new Vector3(0f, 0f, swing * (1.6f * Mathf.Sin(t * 0.9f) + (k < 1f ? 3f * Mathf.Sin(k * Mathf.PI * 2f) : 0f)));
                picture.rectTransform.localScale = new Vector3(1f - breath, 1f + breath + squash, 1f);
                return;
            }
            body.anchoredPosition = new Vector2(0f, jump * 46f);
            body.localScale = new Vector3(1f - breath - squash, 1f + breath + squash, 1f);
            body.localEulerAngles = new Vector3(0f, 0f, 0.5f * Mathf.Sin(t * 0.8f));
        }
    }
}
