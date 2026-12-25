using System;
using UnityEngine;

namespace Palace
{
    // TESTING ONLY: every screenshot the test options take goes through here.
    public static class TestShots
    {
        private static int scale = -1;

        public static void Capture(string path)
        {
            if (scale < 0)
            {
                scale = 1;
                string[] args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, "-palace-shotscale");
                if (at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n)) scale = Mathf.Clamp(n, 1, 4);
            }
            ScreenCapture.CaptureScreenshot(path, scale);
        }

        // Lists every item with its price and how it moves: -palace-pricelist.
        public static bool PriceList()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-pricelist") < 0) return false;
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
                foreach (var x in CosmeticLibrary.Instance.Items(c))
                    Debug.Log("[Price] " + c + "|" + x.id + "|" + x.displayName + "|" + Cosmetics.PriceOf(x) + "|" + (x.premium ? "P" : "-") + "|" + (SeasonalEvents.IsEventItem(x.id) || x.storeOnly ? "event" : "sold") + "|"
                        + (x is CodeBack b ? b.style.motion.ToString() + " " + b.style.motif : x is CodeBanner n ? n.style.motion.ToString() + " " + n.style.motif : x is FrameSkin f ? f.animation.ToString() + " " + f.pattern : x is EffectSkin e ? e.style.ToString() : x is CelebrationSkin w ? w.style.ToString() : x is TableSkin t ? t.life + " " + t.world : ""));
            Application.Quit();
            return true;
        }

        // Paints card backs (or banners) side by side into one picture: -palace-artsheet <file> <id,id> [how far through the loop, 0-1].
        public static bool ArtSheet()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-palace-artsheet");
            if (at < 0) return false;
            string[] ids = args[at + 2].Split(',');
            float t = at + 3 < args.Length && float.TryParse(args[at + 3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : 0f;
            bool banners = ids[0].StartsWith("cbn_"), frames = ids[0].StartsWith("frame");
            if (ids[0] == "frames") ids = AvatarFrames.Items.ConvertAll(x => x.id).ToArray();
            int w = frames ? AvatarFrames.Size : banners ? 384 : 196, h = frames ? AvatarFrames.Size : banners ? 96 : 274, across = frames ? 11 : banners ? 3 : 7, rows = (ids.Length + across - 1) / across;
            var sheet = new Texture2D(across * (w + 8), rows * (h + 8), TextureFormat.RGBA32, false);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < ids.Length; i++)
            {
                if (frames)
                {
                    var ring = AvatarFrames.Paint((FrameSkin)AvatarFrames.Items.Find(x => x.id == ids[i]));
                    for (int p = 0; p < ring.Length; p++) ring[p] = Color.Lerp(new Color(0.12f, 0.14f, 0.18f), ring[p], ring[p].a / 255f);
                    sheet.SetPixels32(i % across * (w + 8), (rows - 1 - i / across) * (h + 8), w, h, ring);
                    continue;
                }
                ArtStyle style = banners ? ((CodeBanner)CodeCosmetics.Banners.Find(b => b.id == ids[i])).style : ((CodeBack)CodeCosmetics.Backs.Find(b => b.id == ids[i])).style;
                long from = clock.ElapsedMilliseconds;
                sheet.SetPixels32(i % across * (w + 8), (rows - 1 - i / across) * (h + 8), w, h, banners ? CodeCosmetics.PaintBanner(style, t) : CodeCosmetics.PaintBack(style, t));
                Debug.Log("[Art] " + ids[i] + " " + (clock.ElapsedMilliseconds - from) + " ms");
            }
            System.IO.File.WriteAllBytes(args[at + 1], sheet.EncodeToPNG());
            Application.Quit();
            return true;
        }
    }
}
