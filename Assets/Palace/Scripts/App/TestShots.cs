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
                string[] args = TestArgs.All;
                int at = Array.IndexOf(args, "-palace-shotscale");
                if (at >= 0 && at + 1 < args.Length && int.TryParse(args[at + 1], out int n)) scale = Mathf.Clamp(n, 1, 4);
            }
            ScreenCapture.CaptureScreenshot(path, scale);
        }

        // Lists every item with its price and how it moves: -palace-pricelist.
        public static bool PriceList()
        {
            if (!TestArgs.Has("-palace-pricelist")) return false;
            foreach (CosmeticCategory c in Enum.GetValues(typeof(CosmeticCategory)))
                foreach (var x in CosmeticLibrary.Instance.Items(c))
                    Debug.Log("[Price] " + c + "|" + x.id + "|" + x.displayName + "|" + Cosmetics.PriceOf(x) + "|" + (x.premium ? "P" : "-") + "|" + (SeasonalEvents.IsEventItem(x.id) || x.storeOnly ? "event" : "sold") + "|"
                        + (x is BackSkin || x is BannerSkin ? ShopPrices.Of(x).ToString() : x is FrameSkin f ? f.animation.ToString() : x is EffectSkin e ? e.style.ToString() : x is CelebrationSkin w ? w.style.ToString() : x is TableSkin t ? t.world.ToString() : ""));
            Application.Quit();
            return true;
        }
    }
}
