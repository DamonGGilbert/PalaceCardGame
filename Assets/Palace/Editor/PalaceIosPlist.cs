#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Palace.EditorTools
{
    /// <summary>
    /// iPhone builds: adds the sentence for Apple's "Allow tracking?" prompt. (Same-Wi-Fi play was removed, so the
    /// game no longer asks to use the local network; online play doesn't need that.)
    /// </summary>
    public static class PalaceIosPlist
    {

        private const string TrackingReason =
            "This lets Shedhead show you ads that suit you better. The game is free and plays exactly the same either way.";

        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            // Apple's "Allow tracking?" prompt (only shown to players who chose personalised ads; see IosTracking).
            plist.root.SetString("NSUserTrackingUsageDescription", TrackingReason);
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
