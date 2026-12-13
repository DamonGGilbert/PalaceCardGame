using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Palace.EditorTools
{
    /// <summary>
    /// Palace > Release: the Google Play upload file (.aab) in one click, with the release checks done first:
    ///  - version name 1.0.0 or later, and the version code (raise it for every upload with "Raise Version Code"),
    ///  - an app bundle, not a development build, with only the game's two scenes,
    ///  - signed with your upload keystore (type its passwords into Player Settings > Publishing Settings first:
    ///    Unity keeps them only until it closes, and they're never saved in the project),
    ///  - none of the test-only code (the ads Test Suite).
    /// The file goes to Documents/Shedhead/Release.
    /// </summary>
    public static class PalaceReleaseBuild
    {
        private const string FirstVersion = "1.0.0";

        [MenuItem("Palace/Release/Build Google Play Upload (.aab)", priority = 1)]
        public static void BuildAab()
        {
            // Unity forgets the keystore passwords each time it closes: ask for it here instead of in Player Settings.
            if (PlayerSettings.Android.useCustomKeystore && File.Exists(PlayerSettings.Android.keystoreName) &&
                (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass)))
            {
                KeystorePasswordWindow.Open();
                return;
            }
            string problems = Prepare();
            if (problems != null)
            {
                EditorUtility.DisplayDialog("Shedhead: not ready to build", problems, "OK");
                return;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUtility.DisplayDialog("Shedhead: switch to Android first",
                    "Open File > Build Profiles, choose Android and press Switch Platform, then run this again.", "OK");
                return;
            }

            string folder = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "Shedhead", "Release");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, "Shedhead-" + PlayerSettings.bundleVersion + "-" + PlayerSettings.Android.bundleVersionCode + ".aab");
            var options = new BuildPlayerOptions
            {
                scenes = GameScenes(),
                locationPathName = file,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.RevealInFinder(file);
                EditorUtility.DisplayDialog("Shedhead: upload file ready",
                    "Built " + Path.GetFileName(file) + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB).\n\n" +
                    "Upload it in Google Play Console > Testing > Closed testing. For every later upload, run Palace > Release > Raise Version Code first.",
                    "OK");
            }
            else
            {
                // Often a mistyped password: clear it so the next try asks again.
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasPass = "";
                EditorUtility.DisplayDialog("Shedhead: build failed", "The build didn't finish (" + report.summary.result + "). " +
                    "If the password was mistyped, run Palace > Release > Build Google Play Upload again and paste it carefully. The Console has the details.", "OK");
            }
        }

        [MenuItem("Palace/Release/Raise Version Code (before each upload)", priority = 2)]
        public static void RaiseVersionCode()
        {
            PlayerSettings.Android.bundleVersionCode++;
            PlayerSettings.iOS.buildNumber = PlayerSettings.Android.bundleVersionCode.ToString();
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Shedhead", "Version code is now " + PlayerSettings.Android.bundleVersionCode +
                " (version name " + PlayerSettings.bundleVersion + "). Change the version name in Player Settings for a bigger update.", "OK");
        }

        /// <summary>Applies the release settings. Returns what still needs doing (or null when ready).</summary>
        public static string Prepare()
        {
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = FirstVersion;
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.iOS.buildNumber = PlayerSettings.Android.bundleVersionCode.ToString();

            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;

            // Only the game's own scenes (the template's sample scene stays out of the build).
            var wanted = GameScenes();
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Select(s => new EditorBuildSettingsScene(s.path, wanted.Contains(s.path))).ToArray();

            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
            if (defines.Contains("PALACE_ADS_TESTSUITE"))
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,
                    string.Join(";", defines.Split(';').Where(d => d != "PALACE_ADS_TESTSUITE")));

            AssetDatabase.SaveAssets();

            if (!PlayerSettings.Android.useCustomKeystore || !File.Exists(PlayerSettings.Android.keystoreName))
                return "The upload keystore isn't set. In Player Settings > Android > Publishing Settings, tick Custom Keystore and choose Documents/Shedhead/shedhead.keystore (alias shedhead).";
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                return "Type the keystore password and the key password into Player Settings > Android > Publishing Settings (they're in Documents/Shedhead/Password.txt). Unity forgets them when it closes, so this is needed once each time you open the project.";
            return null;
        }

        private static string[] GameScenes() => new[] { PalaceSceneBuilder.MenuScenePath, PalaceSceneBuilder.ScenePath };
    }

    /// <summary>
    /// A small box that asks for the upload keystore password, then starts the Google Play build.
    /// The password goes only into Unity's own signing settings for this session; it's never saved or logged.
    /// </summary>
    public class KeystorePasswordWindow : EditorWindow
    {
        private string password = "";
        private bool focused;

        public static void Open()
        {
            var w = GetWindow<KeystorePasswordWindow>(true, "Shedhead: keystore password", true);
            w.minSize = w.maxSize = new Vector2(420, 170);
            w.ShowUtility();
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            EditorGUILayout.LabelField("Paste your keystore password (from Documents/Shedhead/Password.txt), then press Build.", EditorStyles.wordWrappedLabel);
            GUILayout.Space(8);
            GUI.SetNextControlName("pw");
            password = EditorGUILayout.PasswordField("Password", password);
            if (!focused) { EditorGUI.FocusTextInControl("pw"); focused = true; }
            GUILayout.Space(12);

            bool enter = Event.current.type == EventType.KeyDown &&
                         (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Cancel", GUILayout.Width(90))) Close();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(password)))
                {
                    if ((GUILayout.Button("Build", GUILayout.Width(90)) || enter) && !string.IsNullOrEmpty(password))
                    {
                        PlayerSettings.Android.keystorePass = password;
                        PlayerSettings.Android.keyaliasPass = password;
                        password = "";
                        Close();
                        EditorApplication.delayCall += PalaceReleaseBuild.BuildAab;
                    }
                }
            }
        }
    }
}
