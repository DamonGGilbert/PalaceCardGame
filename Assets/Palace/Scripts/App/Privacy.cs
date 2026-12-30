using System;
using System.Reflection;
using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.UnityConsent;

namespace Palace
{
    // Shedhead has no analytics, but some Unity packages send reports of their own unless they're told not to.
    public static class Privacy
    {
        // The purchasing package's sign-in report. PalacePrivacyBuild stops a phone build if an update moves it.
        public const string ReportType = "UnityEngine.Purchasing.Registration.IapCoreInitializeCallback, Unity.Purchasing.Stores";
        public const string ReportOff = "ResetStatics", ReportField = "s_SessionEventEmitter";

        // Before anything else runs: no to analytics and no to advertising, for every Unity package that asks.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void SayNo()
        {
            UnityEngine.Analytics.Analytics.enabled = false;
            UnityEngine.Analytics.Analytics.deviceStatsEnabled = false; // the hardware report Unity games send by default
            EndUserConsent.SetConsentState(new ConsentState { AnalyticsIntent = ConsentStatus.Denied, AdsIntent = ConsentStatus.Denied });
        }

        // Call once Unity's services have started, and before signing in.
        public static void BeforeSignIn()
        {
            // Signing in would otherwise send a description of the phone, down to whether it's been rooted.
            AuthenticationService.Instance.Targeting.SetEnabled(false);
            try
            {
                Type.GetType(ReportType)?.GetMethod(ReportOff, BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] Couldn't switch off the purchasing sign-in report: " + e.Message);
            }
        }

        // For the checks: is the sign-in report still waiting for someone to sign in?
        public static bool SignInReportOn =>
            Type.GetType(ReportType)?.GetField(ReportField, BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) != null;
    }
}
