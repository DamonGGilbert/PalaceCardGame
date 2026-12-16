using System;
using UnityEngine;

namespace Palace
{
    // Makes it obvious when it's your go.
    public sealed class TurnPrompt : MonoBehaviour
    {
        private const float FirstNudge = 8f;    // seconds of waiting before the first reminder
        private const float NudgeEvery = 15f;   // then this often

        // True while the game is waiting for you to act.
        public Func<bool> IsWaiting;
        // True while a reminder makes sense (you haven't picked a card, no menu is open).
        public Func<bool> CanNudge;
        public Action Nudge;
        public Action<bool> Glow;

        private float waited;
        private float nextNudge = FirstNudge;

        public static TurnPrompt Create(Transform parent)
        {
            var go = new GameObject("TurnPrompt");
            go.transform.SetParent(parent, false);
            return go.AddComponent<TurnPrompt>();
        }

        private void Update()
        {
            bool waiting = IsWaiting != null && IsWaiting();
            Glow?.Invoke(waiting);

            if (!waiting || (CanNudge != null && !CanNudge()))
            {
                waited = 0f;
                nextNudge = FirstNudge;
                return;
            }
            waited += Time.unscaledDeltaTime;
            if (waited < nextNudge) return;
            nextNudge += NudgeEvery;
            Nudge?.Invoke();
        }
    }
}
