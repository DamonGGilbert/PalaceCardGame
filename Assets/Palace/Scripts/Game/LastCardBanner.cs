using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // Big banners that sweep across: LAST CARD, the winner and the Shedhead.
    public static class LastCardBanner
    {
        private enum Kind { LastCard, Win, Shedhead }

        private static GameObject current; // the banner on screen (null once it's gone, even if a coroutine was killed)
        private static int generation;     // goes up when a winner or Shedhead banner takes over

        // Takes down any banner straight away (a new game is starting, which stops the banner's own animation).
        public static void Clear()
        {
            generation++; // drops queued ones too
            if (current != null) UnityEngine.Object.Destroy(current);
            current = null;
        }

        // The LAST CARD banner. Gold for you, red for everyone else.
        public static IEnumerator Play(RectTransform parent, string playerName, bool isYou, string face = null)
        {
            int token = generation;
            while (current != null) yield return null; // one at a time
            if (token != generation) yield break;     // a bigger banner came along: this one is old news
            yield return Run(parent, playerName, isYou, Kind.LastCard, token, face: face);
        }

        // The WINNER banner, for the first player out. Gold, bigger, with a couple of proud pulses.
        public static IEnumerator PlayWin(RectTransform parent, string playerName, bool isYou, bool hasOwnTune = false, bool hasOwnCrown = false, string face = null) =>
            TakeOver(parent, playerName, isYou, Kind.Win, hasOwnTune, hasOwnCrown, face);

        // The SHEDHEAD banner, for the player left holding cards. Purple; the title drops in and droops.
        public static IEnumerator PlayShedhead(RectTransform parent, string playerName, bool isYou, string face = null) =>
            TakeOver(parent, playerName, isYou, Kind.Shedhead, false, false, face);

        private static IEnumerator TakeOver(RectTransform parent, string playerName, bool isYou, Kind kind, bool hasOwnTune, bool hasOwnCrown, string face)
        {
            int token = ++generation; // cuts short whatever is showing
            while (current != null) yield return null;
            if (token != generation) yield break;
            yield return Run(parent, playerName, isYou, kind, token, hasOwnTune, hasOwnCrown, face);
        }

        private static IEnumerator Run(RectTransform parent, string playerName, bool isYou, Kind kind, int token, bool hasOwnTune = false, bool hasOwnCrown = false, string face = null)
        {
            if (parent == null) yield break;
            bool win = kind == Kind.Win, shed = kind == Kind.Shedhead, big = win || shed;
            Color accent = shed ? new Color(0.74f, 0.5f, 1f)
                : win || isYou ? new Color(1f, 0.78f, 0.25f) : new Color(1f, 0.22f, 0.18f);
            float bandH = win ? 280f : big ? 220f : 190f;
            const float y = 70f;

            var root = UIBuild.Stretch(kind + "Banner", parent);
            root.SetAsLastSibling();
            GameObject go = root.gameObject;
            current = go;
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var holder = UIBuild.Rect("Holder", root, new Vector2(2600f, bandH + 40f), new Vector2(0f, y));

            // The band, two accent stripes and a light glint.
            var band = UIBuild.Image("Band", holder, null, new Color(0.075f, 0.04f, 0.02f, 0.93f), new Vector2(0f, bandH), Vector2.zero);
            float stripeH = big ? 9f : 7f;
            var stripeTop = UIBuild.Image("StripeTop", holder, null, accent, new Vector2(2600f, stripeH), new Vector2(-2600f, bandH * 0.5f));
            var stripeBottom = UIBuild.Image("StripeBottom", holder, null, accent, new Vector2(2600f, stripeH), new Vector2(2600f, -bandH * 0.5f));
            band.gameObject.AddComponent<RectMask2D>(); // the glint only shines across the band
            var glint = UIBuild.Image("Glint", band.transform, null, new Color(1f, 1f, 1f, win ? 0.22f : 0.16f), new Vector2(90f, bandH * 1.6f), new Vector2(-1500f, 0f));
            glint.rectTransform.localEulerAngles = new Vector3(0f, 0f, -22f);
            foreach (var img in new[] { band, stripeTop, stripeBottom, glint }) img.raycastTarget = false;

            // First place: a warm glow behind the words, and a crown that drops onto the band.
            Image crown = null, glow = null;
            if (win)
            {
                glow = UIBuild.Image("Glow", band.transform, FxSprites.Dot, new Color(1f, 0.66f, 0.12f, 0f), new Vector2(1700f, 620f), Vector2.zero);
                crown = UIBuild.Image("Crown", holder, GameArt.Crown, new Color(1f, 1f, 1f, 0f), Vector2.one * 230f, new Vector2(0f, bandH * 0.5f + 74f));
                glow.raycastTarget = crown.raycastTarget = false;
                crown.enabled = !hasOwnCrown; // Take Flight brings its own
            }

            if (face != null)
            {
                // A computer character, looking how they feel about it.
                var cast = CastFace.Create(holder, face, bandH * 0.92f, new Vector2(-650f, 0f), win ? Mood.Happy : shed ? Mood.Lose : Mood.Worry);
                if (UIMotion.Enabled)
                {
                    cast.Place.localScale = Vector3.zero;
                    CoroutineHost.Run(Tween.Run(0.5f, t => { if (cast != null) cast.Place.localScale = Vector3.one * (t < 0.3f ? 0f : UIMotion.BackOut((t - 0.3f) / 0.7f)); }, x => x));
                }
            }

            string name = (playerName ?? "").ToUpperInvariant();
            string who = shed ? (isYou ? Loc.T("YOU'RE THE") : Loc.F("{0} IS THE", name))
                : isYou ? Loc.T("YOU") : name;
            var nameText = UIBuild.Text("Name", holder, who, big ? 40f : 36f, new Color(1f, 1f, 1f, 0.92f), new Vector2(1400f, 54f),
                new Vector2(0f, win ? 76f : big ? 60f : 50f), TextAlignmentOptions.Center, UIKit.Font, true, false);
            nameText.alpha = 0f;
            string titleText = win ? Loc.T(isYou ? "WIN!" : "WINS!") : shed ? Loc.T("SHEDHEAD!") : Loc.T("LAST CARD");
            var title = UIBuild.Text("Title", holder, titleText, win ? 150f : big ? 112f : 96f, accent, new Vector2(1600f, win ? 180f : 140f),
                new Vector2(0f, win ? -12f : big ? -22f : -18f), TextAlignmentOptions.Center, UIKit.Font, true, false);
            UIBuild.Outline(title, 0.2f, new Color32(0, 0, 0, 220));
            title.alpha = 0f;
            TextMeshProUGUI place = null;
            if (win)
            {
                place = UIBuild.Text("Place", holder, Loc.T("FIRST PLACE"), 34f, new Color(1f, 0.95f, 0.8f), new Vector2(1400f, 48f), new Vector2(0f, -106f), TextAlignmentOptions.Center, UIKit.Font, true, false);
                place.characterSpacing = 22f;
                place.alpha = 0f;
            }
            var titleRt = title.rectTransform;
            Vector2 titleHome = titleRt.anchoredPosition;

            Func<bool> cut = () => token != generation || go == null;

            if (UIMotion.Enabled)
            {
                if (kind == Kind.LastCard) AudioManager.Play(Sfx.Reveal, 0.9f);
                // 1. The band opens from the middle while the stripes race in from opposite sides.
                yield return Step(Tween.Run(0.28f, t =>
                {
                    band.rectTransform.sizeDelta = new Vector2(2600f * t, bandH * Mathf.Lerp(0.4f, 1f, t));
                    stripeTop.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-2600f, 0f, t), bandH * 0.5f);
                    stripeBottom.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(2600f, 0f, t), -bandH * 0.5f);
                }), cut);
                // 2. The name slides in with wide letter spacing that tightens up.
                if (!cut()) yield return Step(Tween.Run(0.22f, t =>
                {
                    nameText.alpha = t;
                    nameText.characterSpacing = Mathf.Lerp(40f, 12f, t);
                }), cut);

                if (shed)
                {
                    // 3. SHEDHEAD! drops in from above and bounces, then droops to one side.
                    if (!cut())
                    {
                        AudioManager.Play(Sfx.PickUp, 0.8f);
                        yield return Step(Tween.Run(0.42f, t =>
                        {
                            title.alpha = Mathf.Clamp01(t * 3f);
                            titleRt.anchoredPosition = titleHome + new Vector2(0f, Mathf.LerpUnclamped(260f, 0f, UIMotion.BackOut(t)));
                        }, x => x), cut);
                    }
                    if (!cut()) yield return Step(Tween.Run(0.5f, t =>
                        titleRt.localEulerAngles = new Vector3(0f, 0f, -6f * t + 3f * Mathf.Sin(t * Mathf.PI * 3f) * (1f - t))), cut);
                    if (!cut()) yield return Step(Tween.Run(0.55f, t => glint.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-1500f, 1500f, t), 0f), x => x), cut);
                    if (!cut()) yield return Step(Tween.Wait(0.9f), cut);
                }
                else
                {
                    // 3. The title slams in from big to normal, with a short shake on landing.
                    if (!cut())
                    {
                        if (win && !hasOwnTune) AudioManager.Play(Sfx.Win, 0.85f);
                        else if (!win) AudioManager.Play(Sfx.Burn, 0.6f);
                        yield return Step(Tween.Run(0.24f, t =>
                        {
                            title.alpha = Mathf.Clamp01(t * 2f);
                            titleRt.localScale = Vector3.one * Mathf.Lerp(win ? 4f : 2.4f, 1f, t);
                            if (win) glow.color = new Color(1f, 0.66f, 0.12f, 0.5f * t);
                        }, x => x * x), cut);
                    }
                    if (win && !cut())
                    {
                        Vector2 rest = crown.rectTransform.anchoredPosition;
                        yield return Step(Tween.Run(0.26f, t =>
                        {
                            crown.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f));
                            crown.rectTransform.anchoredPosition = rest + new Vector2(0f, 520f * (1f - t));
                            crown.rectTransform.localEulerAngles = new Vector3(0f, 0f, 30f * (1f - t));
                            place.alpha = t;
                        }, x => x * x), cut);
                        if (!cut()) AudioManager.Play(Sfx.Kick, 0.6f);
                    }
                    float shake = 0f, shakeTime = win ? 0.4f : 0.18f, punch = win ? 2.2f : 1f;
                    while (!cut() && shake < shakeTime)
                    {
                        shake += Time.unscaledDeltaTime;
                        float k = 1f - shake / shakeTime;
                        holder.anchoredPosition = new Vector2(Random.Range(-9f, 9f) * k * punch, y + Random.Range(-6f, 6f) * k * punch);
                        if (win) crown.rectTransform.localScale = new Vector3(1f + 0.25f * k * Mathf.Cos(shake * 40f), 1f - 0.25f * k * Mathf.Cos(shake * 40f), 1f);
                        yield return null;
                    }
                    if (!cut()) holder.anchoredPosition = new Vector2(0f, y);
                    // 4. A light glint sweeps across while it holds. The winner's title gives a couple of proud pulses.
                    if (!cut()) yield return Step(Tween.Run(0.55f, t => glint.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-1500f, 1500f, t), 0f), x => x), cut);
                    if (win && !cut())
                        yield return Step(Tween.Run(1f, t =>
                        {
                            float beat = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f));
                            titleRt.localScale = Vector3.one * (1f + 0.08f * beat);
                            crown.rectTransform.localScale = Vector3.one * (1f + 0.12f * beat);
                            crown.rectTransform.localEulerAngles = new Vector3(0f, 0f, 7f * Mathf.Sin(t * Mathf.PI * 4f));
                            glow.color = new Color(1f, 0.66f, 0.12f, 0.42f + 0.25f * beat);
                        }, x => x), cut);
                    if (!cut()) yield return Step(Tween.Wait(win ? 0.8f : 0.9f), cut);
                }
                // 5. Whoosh away to the right.
                if (!cut()) yield return Step(Tween.Run(0.3f, t =>
                {
                    holder.anchoredPosition = new Vector2(Mathf.Lerp(0f, 900f, t * t), y);
                    group.alpha = 1f - t;
                }, x => x), cut);
            }
            else
            {
                // Animations off: just show it for a moment.
                if (win) AudioManager.Play(Sfx.Win, 0.85f);
                if (shed) AudioManager.Play(Sfx.PickUp, 0.8f);
                band.rectTransform.sizeDelta = new Vector2(2600f, bandH);
                stripeTop.rectTransform.anchoredPosition = new Vector2(0f, bandH * 0.5f);
                stripeBottom.rectTransform.anchoredPosition = new Vector2(0f, -bandH * 0.5f);
                nameText.alpha = 1f;
                title.alpha = 1f;
                if (win)
                {
                    crown.color = Color.white;
                    place.alpha = 1f;
                }
                float time = 0f, hold = big ? 2f : 1.6f;
                while (!cut() && time < hold)
                {
                    time += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            if (go != null) UnityEngine.Object.Destroy(go);
            if (current == go) current = null;
        }

        // Runs an animation step, stopping early if the banner has been cut short.
        private static IEnumerator Step(IEnumerator inner, Func<bool> cut)
        {
            while (!cut() && inner.MoveNext()) yield return inner.Current;
        }
    }
}
