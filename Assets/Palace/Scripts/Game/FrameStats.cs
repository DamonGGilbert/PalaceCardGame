using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Palace
{
    // Testing only (-palace-perf): runs as fast as it can and logs frame times and memory use as [Perf] lines.
    public sealed class FrameStats : MonoBehaviour
    {
        private readonly List<float> frames = new List<float>(200000);
        private readonly List<(float ms, float at, string doing)> slow = new List<(float, float, string)>(256);
        private string label, doing = "start";
        private int collections, lastCollections;
        private bool started;
        private long memory, used;
        private float startAt, quietTime;
        private int quietFrames;
        private float doingAt;

        public static bool Wanted => Array.IndexOf(Environment.GetCommandLineArgs(), "-palace-perf") >= 0;

        // What the game is doing now, shown beside the slowest frames.
        public void Doing(string what) { doing = what; doingAt = Time.realtimeSinceStartup; }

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
            long now = GC.GetTotalMemory(false);
            if (!started)
            {
                started = true;
                collections = GC.CollectionCount(0);
                memory = now;
                startAt = Time.realtimeSinceStartup;
                Debug.Log("[Perf] " + label + " showing at " + startAt.ToString("0.00") + "s");
                return;
            }
            if (now > memory) used += now - memory;
            memory = now;
            int cleaned = GC.CollectionCount(0);
            bool clean = cleaned != lastCollections;
            lastCollections = cleaned;
            float ms = Time.unscaledDeltaTime * 1000f, since = Time.realtimeSinceStartup - doingAt;
            frames.Add(ms);
            if (since > 0.8f) { quietFrames++; quietTime += ms; }
            if (ms > 8f) slow.Add((ms, Time.realtimeSinceStartup - startAt, doing + " +" + since.ToString("0.00") + "s" + (clean ? ", memory clean-up" : "")));
        }

        public void Finish()
        {
            if (frames.Count == 0) return;
            var sorted = frames.OrderBy(f => f).ToList();
            float At(float part) => sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * part))];
            Debug.Log("[Perf] " + label + ": " + frames.Count + " frames, average " + frames.Average().ToString("0.00") + " ms, 99% under " + At(0.99f).ToString("0.0")
                      + " ms, 99.9% under " + At(0.999f).ToString("0.0") + " ms, worst " + sorted[sorted.Count - 1].ToString("0.0") + " ms, over 16 ms: " + frames.Count(f => f > 16.7f)
                      + ", over 8 ms: " + slow.Count + ", memory clean-ups " + (GC.CollectionCount(0) - collections));
            float seconds = Time.realtimeSinceStartup - startAt;
            Debug.Log("[Perf] " + label + ": memory used up " + (used / 1048576f).ToString("0.0") + " MB, " + (used / 1024f / frames.Count).ToString("0.00") + " KB a frame, " + (used / 1024f / seconds).ToString("0") + " KB a second; "
                      + quietFrames + " quiet frames average " + (quietTime / Mathf.Max(1, quietFrames)).ToString("0.00") + " ms");
            foreach (var s in slow.OrderByDescending(x => x.ms).Take(16)) Debug.Log("[Perf]   " + s.ms.ToString("0.0") + " ms at " + s.at.ToString("0.0") + "s, " + s.doing);
            Destroy(gameObject);
        }
    }
}
