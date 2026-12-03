using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if PALACE_NOTIFICATIONS && UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif
#if PALACE_NOTIFICATIONS && UNITY_IOS && !UNITY_EDITOR
using Unity.Notifications.iOS;
#endif

namespace Palace
{
    /// <summary>
    /// Optional reminders (one switch, Settings > Reminders, off until the player turns it on there or on the daily
    /// reward pop-up): a friendly notification the next day at 6pm ("Keep your streak going! Day 4 reward: 50 coins."),
    /// "Winter Festival ends tomorrow" at midday the day before an event ends (only if rewards are still to earn), and
    /// "Spring Egg Hunt has started!" at midday on the next event's first day. All are moved along every time the
    /// game is opened, so they never nag someone who already played.
    ///
    /// Needs the free Mobile Notifications package (Window > Package Manager > Unity Registry);
    /// installing it switches this on automatically (PALACE_NOTIFICATIONS). Without it, or in
    /// the editor and on PC, everything here quietly does nothing.
    /// </summary>
    public static class StreakReminder
    {
        private const string ChannelId = "palace_streak";
        private const int NotificationId = 4071;
        private const int ReminderHour = 18;
        private const int EventEndingId = 4072, EventStartId = 4073;
        private const int EventHour = 12; // event reminders at midday, so they never land with the 6pm one

#if PALACE_NOTIFICATIONS && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        public static bool Supported => true;
#else
        public static bool Supported => false;
#endif

        /// <summary>Cancel any pending reminder and, if enabled, schedule tomorrow's.</summary>
        public static void Refresh(bool enabled)
        {
            if (!Supported) return;
            try
            {
                Cancel();
                if (enabled) Schedule();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] Streak reminder: " + e.Message);
            }
        }

        /// <summary>Ask the phone for permission to show notifications, then report the answer.</summary>
        public static void RequestPermission(Action<bool> done)
        {
            if (!Supported)
            {
                done?.Invoke(false);
                return;
            }
            CoroutineHost.Run(Ask(done));
        }

        private static string Title => "Shedhead";

        private static string Body()
        {
            int next = Progress.DayStreak + 1;
            return next <= 1
                ? Loc.T("Your daily reward and new daily challenges are waiting. Fancy a quick game?")
                : Loc.F("Keep your streak going! Day {0} reward: {1}.", DailyRewards.DayFor(next), DailyRewards.Describe(DailyRewards.Tomorrow));
        }

        private static DateTime FireTime => DateTime.Now.Date.AddDays(1).AddHours(ReminderHour);

        /// <summary>Everything to schedule now: tomorrow's daily reminder, "ends tomorrow" for the event on now (if
        /// there are rewards still to earn), and "has started" for the next event. Times are local.</summary>
        private static List<(int id, string key, string body, DateTime when)> Planned()
        {
            var list = new List<(int, string, string, DateTime)> { (NotificationId, ChannelId, Body(), FireTime) };
            DateTime now = DateTime.Now;
            var ev = SeasonalEvents.Active;
            if (ev != null && string.IsNullOrEmpty(SeasonalEvents.TestEventId) && SeasonalEvents.NextReward(ev) != null)
            {
                DateTime when = SeasonalEvents.LastDay(ev).AddDays(-1).AddHours(EventHour);
                if (when > now && when.Date != FireTime.Date) // never two on the same day
                    list.Add((EventEndingId, ChannelId + "_ending", Loc.F("{0} ends tomorrow. Play now to collect your rewards!", Loc.T(ev.Name)), when));
            }
            var next = SeasonalEvents.NextStarting(now.Date, out DateTime start);
            if (next != null && start.AddHours(EventHour) > now)
                list.Add((EventStartId, ChannelId + "_start", Loc.F("{0} has started! Play for exclusive rewards.", Loc.T(next.Name)), start.AddHours(EventHour)));
            return list;
        }

#if PALACE_NOTIFICATIONS && UNITY_ANDROID && !UNITY_EDITOR
        private static bool channelMade;

        private static void Schedule()
        {
            if (!channelMade)
            {
                AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
                {
                    Id = ChannelId, Name = "Reminders", Importance = Importance.Default,
                    Description = "Daily rewards and challenges, and seasonal events starting and ending."
                });
                channelMade = true;
            }
            foreach (var (id, _, body, when) in Planned())
                AndroidNotificationCenter.SendNotificationWithExplicitID(new AndroidNotification { Title = Title, Text = body, FireTime = when }, ChannelId, id);
        }

        private static void Cancel()
        {
            AndroidNotificationCenter.CancelNotification(NotificationId);
            AndroidNotificationCenter.CancelNotification(EventEndingId);
            AndroidNotificationCenter.CancelNotification(EventStartId);
        }

        private static IEnumerator Ask(Action<bool> done)
        {
            var request = new PermissionRequest(); // Android 13+ asks; older phones allow straight away
            while (request.Status == PermissionStatus.RequestPending) yield return null;
            done?.Invoke(request.Status == PermissionStatus.Allowed);
        }
#elif PALACE_NOTIFICATIONS && UNITY_IOS && !UNITY_EDITOR
        private static void Schedule()
        {
            foreach (var (_, key, body, when) in Planned())
                iOSNotificationCenter.ScheduleNotification(new iOSNotification
                {
                    Identifier = key, Title = Title, Body = body, ShowInForeground = false,
                    Trigger = new iOSNotificationTimeIntervalTrigger { TimeInterval = when - DateTime.Now, Repeats = false }
                });
        }

        private static void Cancel()
        {
            iOSNotificationCenter.RemoveScheduledNotification(ChannelId);
            iOSNotificationCenter.RemoveScheduledNotification(ChannelId + "_ending");
            iOSNotificationCenter.RemoveScheduledNotification(ChannelId + "_start");
        }

        private static IEnumerator Ask(Action<bool> done)
        {
            using (var req = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Sound, false))
            {
                while (!req.IsFinished) yield return null;
                done?.Invoke(req.Granted);
            }
        }
#else
        private static void Schedule() { }
        private static void Cancel() { }

        private static IEnumerator Ask(Action<bool> done)
        {
            done?.Invoke(false);
            yield break;
        }
#endif
    }
}
