using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Palace
{
    /// <summary>Testing only (-palace-perf): runs as fast as it can and logs frame times and memory use as [Perf] lines.</summary>
    public sealed class FrameStats : MonoBehaviour
    {
        private readonly List<float> frames = new List<float>(60000);
        private string label;
        private int collections;
        private bool started;

        public static bool Wanted => Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-perf") >= 0;

        public static FrameStats Begin(string label)
        {
            var stats = new GameObject("FrameStats").AddComponent<FrameStats>();
            stats.label = label;
            return stats;
        }

        private void Update()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            if (LoadingCover.Showing) return;
            if (!started) { started = true; collections = GC.CollectionCount(0); Debug.Log("[Perf] " + label + " showing at " + Time.realtimeSinceStartup.ToString("0.00") + "s"); return; }
            frames.Add(Time.unscaledDeltaTime * 1000f);
        }

        public void Finish()
        {
            if (frames.Count == 0) return;
            var sorted = frames.OrderBy(f => f).ToList();
            float At(float part) => sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * part))];
            Debug.Log("[Perf] " + label + ": " + frames.Count + " frames, average " + frames.Average().ToString("0.00") + " ms, 99% under " + At(0.99f).ToString("0.0")
                      + " ms, 99.9% under " + At(0.999f).ToString("0.0") + " ms, worst " + sorted[sorted.Count - 1].ToString("0.0") + " ms, over 16 ms: " + frames.Count(f => f > 16.7f)
                      + ", memory clean-ups " + (GC.CollectionCount(0) - collections));
            Destroy(gameObject);
        }
    }
}
