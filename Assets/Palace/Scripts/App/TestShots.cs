using System;
using UnityEngine;

namespace Palace
{
    /// <summary>
    /// TESTING ONLY: every screenshot the test options take goes through here. With -palace-shotscale N the picture is
    /// N times the window size (sharp enough for store listings: a 1600 x 740 window at 2 gives 3200 x 1480).
    /// </summary>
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
    }
}
