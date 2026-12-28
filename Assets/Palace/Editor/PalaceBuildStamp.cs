using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Palace.EditorTools
{
    // Before each build: puts the store's build number in the game, so Settings can show it.
    public class PalaceBuildStamp : IPreprocessBuildWithReport
    {
        private const string FilePath = "Assets/Palace/Resources/BuildNumber.txt";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            string number = report.summary.platform == BuildTarget.Android ? PlayerSettings.Android.bundleVersionCode.ToString()
                : report.summary.platform == BuildTarget.iOS ? PlayerSettings.iOS.buildNumber : "";
            File.WriteAllText(FilePath, number);
            AssetDatabase.ImportAsset(FilePath, ImportAssetOptions.ForceSynchronousImport);
            // Crash reports (Unity Dashboard > Diagnostics) are always on in the phone builds.
            if (report.summary.platform == BuildTarget.Android || report.summary.platform == BuildTarget.iOS)
                UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled = true;
        }
    }
}
