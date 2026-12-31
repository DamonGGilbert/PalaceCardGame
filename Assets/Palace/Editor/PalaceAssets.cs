using System.IO;
using UnityEditor;

namespace Palace.EditorTools
{
    // Where the assets the tools need are. All the pictures are finished files, so nothing is painted here.
    public static class PalaceAssets
    {
        public const string CardTheme = "Assets/Palace/Settings/CardTheme.asset";
        public const string TableTheme = "Assets/Palace/Settings/TableTheme.asset";
        public const string Library = "Assets/Palace/Resources/CosmeticLibrary.asset";
        public const string SerifFont = "Assets/Palace/Fonts/Alegreya SDF.asset";

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
