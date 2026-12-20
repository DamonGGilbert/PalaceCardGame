using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The card quiz: what does each special card do? Get every one right to win coins, once.
    public sealed class CardQuiz : MonoBehaviour
    {
        public const int Reward = 1000;
        public static bool Passed => Progress.QuizPassed;

        private static readonly Color Right = new Color(0.45f, 1f, 0.5f), Wrong = new Color(1f, 0.5f, 0.42f);

        private HelpSheet.Power[] powers;
        private readonly List<int> order = new List<int>();
        private readonly List<HelpSheet.Power> missed = new List<HelpSheet.Power>();
        private int at;
        private Transform box, page;
        private Action onClosed;
        private bool answered;
        private Button[] options;
        private int rightOption;

        public static CardQuiz Open(Transform parent, Action onClosed = null)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            var layer = UIKit.Layer(canvas != null ? canvas.rootCanvas.transform : parent, "CardQuiz", UIKit.Scrim);
            layer.SetAsLastSibling();
            var quiz = layer.gameObject.AddComponent<CardQuiz>();
            quiz.onClosed = onClosed;
            quiz.box = UIKit.FullPanel(layer, new Vector2(1320f, 780f));
            quiz.powers = HelpSheet.Powers(null);
            quiz.Begin();
            quiz.StartCoroutine(UIMotion.Appear(quiz.box));
            return quiz;
        }

        private void Begin()
        {
            at = 0;
            missed.Clear();
            order.Clear();
            order.AddRange(Enumerable.Range(0, powers.Length).OrderBy(_ => UnityEngine.Random.value));
            Ask();
        }

        private void NewPage()
        {
            if (page != null) Destroy(page.gameObject);
            page = UIBuild.Stretch("Page", box);
        }

        private void Ask()
        {
            NewPage();
            answered = false;
            var power = powers[order[at]];

            // One dot per question: gold for the one you're on, green or red once answered.
            for (int i = 0; i < order.Count; i++)
            {
                bool done = i < at, ok = done && !missed.Contains(powers[order[i]]);
                var dot = UIBuild.Image("Dot", page, UIKit.CircleSprite, done ? (ok ? Right : Wrong) : i == at ? UIKit.Gold : new Color(0f, 0f, 0f, 0.45f),
                    Vector2.one * (i == at ? 34f : 24f), new Vector2((i - (order.Count - 1) * 0.5f) * 56f, 345f));
                dot.raycastTarget = false;
            }

            FaceCard(page, power, new Vector2(-455f, 140f), 1f);
            var question = UIKit.Label(page, power.face == "x4" ? "What happens when four the same are played in a row?" : "What does this card do?", 50f,
                new Vector2(850f, 130f), new Vector2(160f, 215f), TextAlignmentOptions.Center, UIKit.Gold, true);
            question.textWrappingMode = TextWrappingModes.Normal;
            var feedback = UIKit.Label(page, Passed ? Loc.T("Just for fun: you've already won the coins.") : Loc.F("Get all {0} right to win {1} coins!", order.Count, Reward.ToString("N0")), 32f,
                new Vector2(850f, 100f), new Vector2(160f, 80f), TextAlignmentOptions.Center, UIKit.Text);
            feedback.textWrappingMode = TextWrappingModes.Normal;

            // The right answer and three from other cards, in any order.
            var answers = powers.Where(p => p.text != power.text).OrderBy(_ => UnityEngine.Random.value).Take(3).ToList();
            rightOption = UnityEngine.Random.Range(0, 4);
            answers.Insert(rightOption, power);
            options = new Button[4];
            Button next = null;
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                options[i] = UIKit.Button(page, answers[i].text, new Vector2(630f, 124f), new Vector2(i % 2 == 0 ? -325f : 325f, i < 2 ? -62f : -198f), () =>
                {
                    if (answered) return;
                    answered = true;
                    bool ok = index == rightOption;
                    if (!ok) missed.Add(power);
                    for (int b = 0; b < 4; b++)
                    {
                        if (b != index && b != rightOption) options[b].interactable = false;
                        else ((Image)options[b].targetGraphic).color = b == rightOption ? Right : Wrong;
                    }
                    feedback.text = "<b>" + Loc.T(ok ? "Right!" : "Not quite!") + "</b>  " + Loc.T(power.title) + ": " + Loc.T(power.text);
                    feedback.color = ok ? Right : Wrong;
                    AudioManager.Play(ok ? Sfx.Win : Sfx.PickUp, ok ? 0.4f : 0.5f);
                    if (ok) MenuFx.Prize(options[index].transform, 18, 560f, 34f);
                    UIKit.SetButtonLabel(next, at + 1 < order.Count ? "Next" : "See how you did");
                    next.gameObject.SetActive(true);
                    StartCoroutine(UIMotion.PopIn(new[] { next.transform }));
                }, false, 30f);
                var label = options[i].GetComponentInChildren<TextMeshProUGUI>();
                label.textWrappingMode = TextWrappingModes.Normal;
                label.rectTransform.sizeDelta = new Vector2(590f, 104f);
            }
            StartCoroutine(UIMotion.PopIn(options.Select(o => o.transform).ToList(), 0.04f));

            UIKit.Button(page, "Close", new Vector2(260f, 78f), new Vector2(-510f, -332f), Close, false, 30f);
            next = UIKit.Button(page, "Next", new Vector2(420f, 84f), new Vector2(0f, -332f), () =>
            {
                at++;
                if (at < order.Count) Ask();
                else Finish();
            }, true, 34f);
            next.gameObject.SetActive(false);
        }

        private void Finish()
        {
            NewPage();
            bool all = missed.Count == 0, pays = all && !Passed;
            var title = UIKit.Label(page, all ? "You know them all!" : "Nearly there!", 76f, new Vector2(1200f, 110f), new Vector2(0f, 290f), TextAlignmentOptions.Center, UIKit.Gold, true);
            UIKit.Label(page, Loc.F("You got {0} of {1} right.", order.Count - missed.Count, order.Count), 38f, new Vector2(1200f, 56f), new Vector2(0f, 205f), TextAlignmentOptions.Center, UIKit.Text, true);
            if (all)
            {
                MenuFx.Rays(page, new Vector2(0f, 10f), 620f, new Color(1f, 0.8f, 0.35f, 0.35f));
                var coin = UIBuild.Image("Coin", page, FxSprites.Coin, new Color(1f, 0.82f, 0.3f), Vector2.one * 190f, new Vector2(0f, 45f));
                coin.gameObject.AddComponent<Pulse>().Amount = 0.08f;
                UIKit.Label(page, pays ? Loc.F("+{0} coins!", Reward.ToString("N0")) : Loc.T("You've already won the coins, but well played!"), pays ? 64f : 34f, new Vector2(1200f, 90f), new Vector2(0f, -110f),
                    TextAlignmentOptions.Center, UIKit.Gold, true);
                if (pays)
                {
                    Progress.PassQuiz();
                    Cosmetics.AddCoins(Reward);
                    owed = coin.transform;
                }
                MenuFx.Prize(title.transform, 50);
                AudioManager.Play(Sfx.Win);
                Haptics.Buzz();
                UIKit.Button(page, "Great!", new Vector2(420f, 92f), new Vector2(0f, -312f), Close, true, 38f);
                return;
            }

            // The ones to learn, then another go.
            UIKit.Label(page, "These are the ones to learn:", 30f, new Vector2(1200f, 44f), new Vector2(0f, 148f), TextAlignmentOptions.Center, UIKit.Muted);
            int rows = (missed.Count + 1) / 2;
            float step = Mathf.Min(150f, 360f / rows);
            for (int i = 0; i < missed.Count; i++)
            {
                bool alone = i == missed.Count - 1 && i % 2 == 0;
                var row = UIBuild.Rect("Row", page, new Vector2(630f, step - 10f), new Vector2(alone ? 0f : i % 2 == 0 ? -325f : 325f, 110f - step * 0.5f - i / 2 * step));
                FaceCard(row, missed[i], new Vector2(-262f, 0f), Mathf.Min(0.44f, (step - 14f) / 264f));
                var text = UIKit.Label(row, "<b><color=#F2C24D>" + Loc.T(missed[i].title) + "</color></b>  " + Loc.T(missed[i].text), 27f, new Vector2(500f, step - 12f), new Vector2(55f, 0f), TextAlignmentOptions.Left, UIKit.Text);
                text.textWrappingMode = TextWrappingModes.Normal;
            }
            UIKit.Button(page, "Close", new Vector2(300f, 88f), new Vector2(-250f, -320f), Close, false, 32f);
            MenuFx.Shine(UIKit.Button(page, "Try again", new Vector2(420f, 88f), new Vector2(140f, -320f), Begin, true, 36f));
        }

        // A big cream card with the number on it.
        private static void FaceCard(Transform parent, HelpSheet.Power power, Vector2 pos, float scale)
        {
            var card = UIBuild.Image("Card", parent, FxSprites.Bubble, new Color(0.98f, 0.95f, 0.87f), new Vector2(190f, 264f), pos);
            card.type = Image.Type.Sliced;
            card.rectTransform.localScale = Vector3.one * scale;
            Color ink = HelpSheet.PowerColour(power.rank);
            UIBuild.Text("Face", card.transform, power.face, power.face.Length > 1 ? 104f : 132f, ink, new Vector2(180f, 170f), Vector2.zero, TextAlignmentOptions.Center, UIKit.Font, true, false);
            if (FitScreen.SuitSprites != null && scale > 0.6f)
                foreach (float side in new[] { -1f, 1f })
                {
                    var pip = UIBuild.Image("Pip", card.transform, FitScreen.SuitSprites[0], ink, Vector2.one * 38f, new Vector2(60f * side, -96f * side));
                    pip.preserveAspect = true;
                    if (side > 0f) pip.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
                }
        }

        private Transform owed; // the coins just won: they fly to the total as the quiz closes, where you can see it

        private void Close()
        {
            onClosed?.Invoke();
            if (owed != null) MenuFx.Coins(owed, Reward);
            Destroy(gameObject);
        }

        // Testing only: answer the question on screen (rightly or not), then press Next.
        public void TestAnswer(bool rightly) => options[rightly ? rightOption : (rightOption + 1) % 4].onClick.Invoke();
        public void TestNext()
        {
            at++;
            if (at < order.Count) Ask();
            else Finish();
        }
        public void TestAgain() => Begin();
        public void TestClose() => Close();
        public int TestCount => order.Count;
    }
}
