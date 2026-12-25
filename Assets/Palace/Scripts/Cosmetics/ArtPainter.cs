using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Palace
{
    // Paints the card backs and banners drawn in code on background threads, so opening Customise.
    public sealed class ArtPainter : MonoBehaviour
    {
        private sealed class Job
        {
            public Func<Color32[]> paint;
            public Action<Color32[]> done;
            public Action dropped;
            public Color32[] pixels;
            public string name;
        }

        private const float FrameBudgetMs = 4f; // main-thread time each frame for turning painted pixels into pictures

        private static readonly Queue<Job> urgent = new Queue<Job>(); // pictures that are showing as an empty space
        private static readonly Queue<Job> later = new Queue<Job>();  // the next frames of moving designs
        private static readonly ConcurrentQueue<Job> finished = new ConcurrentQueue<Job>();
        private static readonly object gate = new object();
        private static SemaphoreSlim signal;
        private static volatile bool running;
        private static bool noThreads; // couldn't start threads: paint on the main thread instead (still a few a frame)
        private static ArtPainter pump;

        // Paint in the background. paint must be pure maths (no Unity objects); done runs on the main thread.
        public static void Queue(Func<Color32[]> paint, Action<Color32[]> done, bool isUrgent, Action dropped, string name = null)
        {
            Start();
            var job = new Job { paint = paint, done = done, dropped = dropped, name = name };
            lock (gate) (isUrgent ? urgent : later).Enqueue(job);
            if (!noThreads) signal.Release();
        }

        // Someone is waiting for this one after all: it goes ahead of the pictures that can wait.
        public static void Hurry(string name)
        {
            lock (gate)
                for (int i = later.Count; i > 0; i--)
                {
                    Job job = later.Dequeue();
                    (job.name == name ? urgent : later).Enqueue(job);
                }
        }

        // Forget everything still waiting to be painted (the screen that wanted it has closed).
        public static void DropWaiting()
        {
            var gone = new List<Job>();
            lock (gate)
            {
                gone.AddRange(urgent);
                gone.AddRange(later);
                urgent.Clear();
                later.Clear();
            }
            while (finished.TryDequeue(out Job job)) gone.Add(job);
            foreach (var job in gone) job.dropped?.Invoke();
        }

        private static void Start()
        {
            if (pump == null)
            {
                var go = new GameObject("ArtPainter") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                pump = go.AddComponent<ArtPainter>();
            }
            if (running || noThreads) return;
            running = true;
            signal = new SemaphoreSlim(0);
            // Leave a core for the game itself; more than 4 painters doesn't help (they finish faster than we can show them).
            int count = Mathf.Clamp(SystemInfo.processorCount - 1, 1, 4);
            try
            {
                for (int i = 0; i < count; i++)
                    new Thread(Work) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "ArtPainter" + i }.Start();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ArtPainter] no background threads, painting on the main thread: " + e.Message);
                noThreads = true;
            }
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Stop;
#endif
            Application.quitting -= Stop;
            Application.quitting += Stop;
        }

        private static void Stop() => running = false;

        private static Job Next()
        {
            lock (gate)
            {
                if (urgent.Count > 0) return urgent.Dequeue();
                if (later.Count > 0) return later.Dequeue();
                return null;
            }
        }

        [ThreadStatic] private static bool painter; // true on the painter threads

        // Runs row(y) for every row of a picture. On the main thread the spare cores help, because the game is waiting for it.
        public static void Rows(int count, Action<int> row)
        {
            if (painter) for (int y = 0; y < count; y++) row(y);
            else Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(SystemInfo.processorCount - 1, 1, 8) }, row);
        }

        private static void Work()
        {
            painter = true;
            while (running)
            {
                if (!signal.Wait(500)) continue; // wake now and then so the thread can stop when the game closes
                Job job = Next();
                if (job == null) continue;
                try { job.pixels = job.paint(); }
                catch (Exception e) { Debug.LogWarning("[ArtPainter] " + e.Message); } // done gets null and paints it on the main thread
                finished.Enqueue(job);
            }
        }

        private void Update()
        {
            var watch = Stopwatch.StartNew();
            if (noThreads)
            {
                // No threads on this device: paint here, but stop for this frame once the budget is used.
                Job job;
                while (watch.Elapsed.TotalMilliseconds < FrameBudgetMs && (job = Next()) != null)
                {
                    try { job.pixels = job.paint(); } catch (Exception e) { Debug.LogException(e); }
                    finished.Enqueue(job);
                }
            }
            while (watch.Elapsed.TotalMilliseconds < FrameBudgetMs && finished.TryDequeue(out Job done))
            {
                try { done.done(done.pixels); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
