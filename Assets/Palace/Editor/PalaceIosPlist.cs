#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Palace.EditorTools
{
    // iPhone builds: the sentences for Apple's permission prompts, and the export-compliance answer.
    public static class PalaceIosPlist
    {

        private const string TrackingReason =
            "This lets Shedhead show you ads that suit you better. The game is free and plays exactly the same either way.";

        private const string LocalNetworkReason = "Shedhead uses your Wi-Fi to find games hosted by friends nearby.";

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            // Apple's "Allow tracking?" prompt. Left out while the iPhone version has no ads: Apple rejects the text if the app says it doesn't track.
            if (string.IsNullOrEmpty(AdsConfig.IosAppKey)) plist.root.values.Remove("NSUserTrackingUsageDescription");
            else plist.root.SetString("NSUserTrackingUsageDescription", TrackingReason);
            // Same-Wi-Fi games find each other on the local network (Net/LanDiscovery), which iPhones ask about first.
            plist.root.SetString("NSLocalNetworkUsageDescription", LocalNetworkReason);
            // Only the standard encryption built into iOS (HTTPS), so App Store Connect doesn't ask about it on every upload.
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            // shedhead:// links open the game (App/InviteLinks).
            var link = plist.root.CreateArray("CFBundleURLTypes").AddDict();
            link.SetString("CFBundleURLName", "com.shedhead.game");
            link.CreateArray("CFBundleURLSchemes").AddString(InviteLinks.Scheme);
            plist.WriteToFile(plistPath);

            // StoreKit for Apple's own "rate this app" box (Plugins/iOS/ShedheadNative.mm, used by RatePrompt).
            string projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "StoreKit.framework", false);
            project.WriteToFile(projectPath);
        }
    }
}
#endif
