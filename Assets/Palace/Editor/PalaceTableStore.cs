using System.IO;
using UnityEditor;
using UnityEngine;
using static Palace.EditorTools.PalaceArtGenerator;

namespace Palace.EditorTools
{
    /// <summary>
    /// Keeps table art out of memory until it's used. Tables are the biggest images in the game
    /// (2048 x 1024, over 50 of them), and the cosmetics catalogue used to point straight at all of
    /// them, which loaded every table the moment the catalogue was read. Now:
    ///  - each table image lives in Resources/Tables and the catalogue stores only its path,
    ///    so the game loads just the one being used (TableSkin.Load);
    ///  - the Customise screen shows a small thumbnail instead of the full image;
    ///  - tables use normal compression, and flag tables (flat colours) are stored a little smaller,
    ///    which keeps the download size down.
    /// Runs at the end of Generate Art and the flag / premium regenerations.
    /// </summary>
    public static class PalaceTableStore
    {
        public const string Folder = "Assets/Palace/Resources/Tables";
        private const int ThumbWidth = 320, ThumbHeight = 160;

        [MenuItem("Palace/Setup/Organise Table Art (load on demand)", priority = 35)]
        public static void OrganiseMenu()
        {
            var lib = AssetDatabase.LoadAssetAtPath<CosmeticLibrary>(LibraryPath);
            if (lib == null) return;
            Organise(lib);
            AssetDatabase.SaveAssets();
            Debug.Log("[Palace] Table art organised: " + lib.tables.Count + " tables load on demand.");
        }

        public static void Organise(CosmeticLibrary lib)
        {
            EnsureFolder(Folder);
            foreach (var skin in lib.tables)
            {
                string file = null;
                if (skin.table != null)
                {
                    string path = AssetDatabase.GetAssetPath(skin.table);
                    file = Path.GetFileNameWithoutExtension(path);
                    string dest = Folder + "/" + file + ".png";
                    if (path != dest)
                    {
                        if (File.Exists(dest)) AssetDatabase.DeleteAsset(dest); // an older copy: the new one replaces it
                        string error = AssetDatabase.MoveAsset(path, dest);      // keeps the image's id, so nothing else breaks
                        if (!string.IsNullOrEmpty(error))
                        {
                            Debug.LogWarning("[Palace] Couldn't move " + path + ": " + error);
                            continue;
                        }
                    }
                }
                else if (!string.IsNullOrEmpty(skin.tablePath)) file = Path.GetFileName(skin.tablePath);
                if (file == null) continue;

                bool flag = file.StartsWith("flag_table_");
                ConfigureSprite(file, flag ? 1536 : 2048, default, 100f, TextureImporterCompression.Compressed);

                skin.tablePath = "Tables/" + file;
                skin.table = null;                          // the catalogue no longer holds the big image
                skin.preview = Thumbnail(file) ?? skin.preview;
            }
            EditorUtility.SetDirty(lib);
        }

        /// <summary>A small copy of a table for the Customise screen (made once, and again if the table changes).</summary>
        private static Sprite Thumbnail(string file)
        {
            string source = Folder + "/" + file + ".png";
            string thumb = ArtFolder + "/thumb_" + file + ".png";
            if (!File.Exists(source)) return null;
            bool upToDate = File.Exists(thumb) && File.GetLastWriteTimeUtc(thumb) >= File.GetLastWriteTimeUtc(source);
            if (!upToDate)
            {
                var full = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                full.LoadImage(File.ReadAllBytes(source));
                // Shrunk on the CPU (each small pixel is the average of the block it covers), so it's smooth and also
                // works when Unity runs without a graphics card (batch builds), where a GPU copy comes out blank grey.
                Color32[] src = full.GetPixels32();
                int sw = full.width, sh = full.height;
                var dst = new Color32[ThumbWidth * ThumbHeight];
                for (int y = 0; y < ThumbHeight; y++)
                {
                    int y0 = y * sh / ThumbHeight, y1 = Mathf.Max(y0 + 1, (y + 1) * sh / ThumbHeight);
                    for (int x = 0; x < ThumbWidth; x++)
                    {
                        int x0 = x * sw / ThumbWidth, x1 = Mathf.Max(x0 + 1, (x + 1) * sw / ThumbWidth);
                        long r = 0, g = 0, b = 0, a = 0, n = 0;
                        for (int yy = y0; yy < y1; yy++)
                            for (int xx = x0; xx < x1; xx++)
                            {
                                Color32 c = src[yy * sw + xx];
                                r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a; n++;
                            }
                        dst[y * ThumbWidth + x] = a == 0 ? new Color32(0, 0, 0, 0)
                            : new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / n));
                    }
                }
                var small = new Texture2D(ThumbWidth, ThumbHeight, TextureFormat.RGBA32, false);
                small.SetPixels32(dst);
                small.Apply();

                File.WriteAllBytes(thumb, small.EncodeToPNG());
                Object.DestroyImmediate(full);
                Object.DestroyImmediate(small);
                AssetDatabase.ImportAsset(thumb);
            }
            ConfigureSprite("thumb_" + file, 512);
            return LoadSprite("thumb_" + file);
        }
    }
}
