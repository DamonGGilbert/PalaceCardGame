using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Analytics;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.CrashReporting;
using UnityEditor.EngineDiagnostics;
using UnityEngine;

namespace Palace.EditorTools
{
    // Phone builds go out with every one of Unity's own reports switched off (App/Privacy does the rest while the game runs).
    public sealed class PalacePrivacyBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 1;

        // Kits that follow players. LevelPlay (the ads) is the one exception, with its tracking switched off in Shop/LevelPlayAds.
        private static readonly string[] NotWelcome =
        {
            "com.unity.ads", "com.unity.services.analytics", "com.unity.analytics",
            "com.google.firebase.analytics", "com.google.ads.mobile", "com.facebook.sdk"
        };

        // Also when the project opens, because a change made during a build is too late for that build's hardware report.
        [InitializeOnLoadMethod]
        private static void OnLoad() => EditorApplication.delayCall += SwitchOff;

        private static void SwitchOff()
        {
            if (EngineDiagnosticsSettings.enabled) EngineDiagnosticsSettings.enabled = false;
            if (CrashReportingSettings.enabled) CrashReportingSettings.enabled = false;
            if (AnalyticsSettings.enabled) AnalyticsSettings.enabled = false;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android && report.summary.platform != BuildTarget.iOS) return;

            SwitchOff();
            if (AnalyticsSettings.deviceStatsEnabledInBuild)
                Debug.LogWarning("[Palace] Unity will still send the phone's hardware details: check Project Settings > Services.");

            var found = NotWelcome.Where(p => UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + p + "/package.json") != null).ToArray();
            if (found.Length > 0)
                throw new BuildFailedException("Shedhead promises no ads and no tracking, but these packages do that: " + string.Join(", ", found)
                    + ". Remove them in Window > Package Manager, or change the privacy policy and store forms first.");

#if PALACE_IAP
            // The purchasing package reports every sign-in unless App/Privacy finds these two and stops it.
            const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;
            Type type = Type.GetType(Privacy.ReportType);
            if (type?.GetMethod(Privacy.ReportOff, hidden) == null || type.GetField(Privacy.ReportField, hidden) == null)
                throw new BuildFailedException("Unity's In App Purchasing package has changed, so Shedhead can't switch off its sign-in report any more. "
                    + "Go back to the version you had, or update App/Privacy.cs for the new one.");
#endif
            Debug.Log("[Palace] privacy: Unity's diagnostics, crash and analytics reports are off");
        }
    }
}
