using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // The pictures a world is made of, drawn in Blender (Art-Source/Blender/worlds_*.py).
    // A small map beside each one tells the graphics chip which way every part drifts, how near it is and how much it glows.
    public sealed partial class WorldView
    {
        private const float Wide = 2667f, High = 1500f; // what a backdrop covers

        private static Shader shader;
        private static readonly int Clock = Shader.PropertyToID("_Clock"), ViewId = Shader.PropertyToID("_View"), SwimId = Shader.PropertyToID("_Swim");

        private readonly List<string> taken = new List<string>(); // what to hand back when this world closes
        private readonly List<(Material material, float drift, float start)> living = new List<(Material, float, float)>();
        private Material backdropMaterial;
        private RectTransform stage; // holds everything, scaled up to cover the screen
        private RawImage backdrop;
        private float rush, lastPose; // seconds of drift: they pass faster while the pile burns
        private Vector3 view; // turned x and y (in pictures) and leaning in

        private RectTransform Stage => stage;

        // The scene behind everything. drift: how many times a second the flow starts again. water, haze and glow: see LivingWorld.shader.
        private void Backdrop(float drift = 0.1f, Vector4 glow = default, Vector4 water = default, Vector4 haze = default)
        {
            backdrop = UIBuild.Rect("Scene", stage, new Vector2(Wide, High), Vector2.zero).gameObject.AddComponent<RawImage>();
            backdrop.raycastTarget = false;
            string path = "Worlds/" + World;
            backdrop.texture = Take<Texture2D>(path + "_small"); // there at once; the sharp one follows
            backdropMaterial = Living(path, drift, glow, water, haze);
            if (backdropMaterial != null) backdropMaterial.SetFloat("_Solid", 1f);
            backdrop.material = backdropMaterial;
            if (still) return;
            waiting++;
            taken.Add(path);
            WorldStore.Take(path, asset =>
            {
                waiting--;
                if (this != null && backdrop != null && asset is Texture2D big) backdrop.texture = big;
            });
        }

        // A separate piece of the scene (Resources/Worlds/Bits), as wide as asked and in its own proportions.
        private Image Piece(string name, float width, Vector2 at, Color? tint = null, Transform parent = null)
        {
            var sprite = Take<Sprite>("Worlds/Bits/" + name);
            float shape = sprite != null ? sprite.rect.height / sprite.rect.width : 1f;
            return UIBuild.Image(name, parent != null ? parent : stage, sprite, tint ?? Color.white, new Vector2(width, width * shape), at);
        }

        // A piece that moves inside its own outline too. light: it glows, so it brightens what's behind it.
        private Image LivingPiece(string name, float width, Vector2 at, float drift, Vector4 glow = default, bool light = false, Transform parent = null)
        {
            var image = Piece(name, width, at, null, parent);
            var material = Living("Worlds/Bits/" + name, drift, glow, default, default);
            if (material != null && light) material.SetFloat("_Adds", 1f);
            image.material = material;
            return image;
        }

        // A piece that swims, waves or flaps: a wave runs along it from the end at `head` (0 to 1). waves: 0 for a tail seen side on, minus for something upright.
        private Image Swimmer(string name, float width, Vector2 at, float far, float waves, float speed, float head, Transform parent = null)
        {
            var image = LivingPiece(name, width, at, 0.1f, default, false, parent);
            if (image.material != null) image.material.SetVector(SwimId, new Vector4(far, waves, speed, head));
            return image;
        }

        private Material Living(string path, float drift, Vector4 glow, Vector4 water, Vector4 haze)
        {
            if (shader == null) shader = Resources.Load<Shader>("Living/LivingWorld");
            if (shader == null || !shader.isSupported) return null;
            var m = new Material(shader) { name = path };
            var map = Take<Texture2D>(path + "_map");
            if (map != null) m.SetTexture("_Map", map);
            m.SetVector("_Pulse", glow);
            m.SetVector("_Water", water);
            m.SetVector("_Haze", haze == default ? new Vector4(0f, 0f, 0f, 2f) : haze);
            living.Add((m, drift, R(0f, 40f)));
            return m;
        }

        private T Take<T>(string path) where T : UnityEngine.Object
        {
            var asset = WorldStore.Take<T>(path);
            if (asset != null) taken.Add(path);
            return asset;
        }

        // Where something appears once the view has turned. near: 0 far away, 0.25 fixed, 1 right in front.
        private Vector2 Seen(Vector2 at, float near) =>
            (at - new Vector2(view.x * Wide, view.y * High) * (near - 0.25f)) * (1f + view.z * (near - 0.25f));

        private void PosePictures(float t)
        {
            rush += Mathf.Clamp(t - lastPose, 0f, 0.1f) * (1f + 2.5f * stir);
            lastPose = t;
            view = new Vector3(look.x / Wide * 0.03f + 0.004f * Mathf.Sin(t * 0.21f), look.y / High * 0.03f + 0.005f * Mathf.Sin(t * 0.17f + 1f), 0.02f * (1f - Mathf.Cos(t * 0.13f)));
            foreach (var (material, drift, start) in living)
            {
                material.SetVector(Clock, new Vector4(t, Mathf.Repeat(rush * drift, 1f), start, 0f));
                material.SetVector(ViewId, material == backdropMaterial ? new Vector4(view.x, view.y, view.z, 0.7f * stir) : new Vector4(0f, 0f, 0f, 0.7f * stir));
            }
        }

        private float lift;

        // Moves the scene up, for when something covers the bottom of it.
        public void Raise(float by)
        {
            lift = by;
            Fit();
        }

        // A square tablet or an unfolded phone needs everything a bit bigger, or the edges would show.
        private void Fit()
        {
            if (stage == null) return;
            Vector2 room = ((RectTransform)transform).rect.size;
            stage.localScale = Vector3.one * Mathf.Max(1f, (room.x + 60f) / Wide, (room.y + 50f + lift * 2f) / High);
            stage.anchoredPosition = new Vector2(0f, lift);
        }

        private void OnRectTransformDimensionsChange() => Fit();

        private void HandBack()
        {
            foreach (string path in taken) WorldStore.Drop(path);
            taken.Clear();
            foreach (var (material, _, _) in living) Destroy(material);
            living.Clear();
        }
    }

    // World pictures in memory: shared by every view that shows them, and let go of with the last one.
    internal static class WorldStore
    {
        private sealed class Entry
        {
            public UnityEngine.Object asset;
            public ResourceRequest loading;
            public Action<UnityEngine.Object> ready;
            public int users;
        }

        private static readonly Dictionary<string, Entry> all = new Dictionary<string, Entry>();

#if UNITY_EDITOR || UNITY_STANDALONE
        // Testing only (-palace-worldart folder): pictures straight from the drawing folder, so trying new art needs no new build.
        private static readonly string testFolder = TestArgs.Value("-palace-worldart");

        private static UnityEngine.Object FromFile(string path, bool sprite)
        {
            string file = testFolder == null ? null : System.IO.Path.Combine(testFolder, path.Substring("Worlds/".Length) + ".png");
            if (file == null || !System.IO.File.Exists(file)) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, path.EndsWith("_map")) { wrapMode = TextureWrapMode.Clamp };
            tex.LoadImage(System.IO.File.ReadAllBytes(file));
            return sprite ? Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect) : (UnityEngine.Object)tex;
        }
#else
        private static UnityEngine.Object FromFile(string path, bool sprite) => null;
#endif

        public static T Take<T>(string path) where T : UnityEngine.Object
        {
            if (!all.TryGetValue(path, out Entry e) || e.asset == null && e.loading == null)
            {
                var asset = FromFile(path, typeof(T) == typeof(Sprite)) as T ?? Resources.Load<T>(path);
                if (asset == null) return null;
                e = all[path] = new Entry { asset = asset };
            }
            e.users++;
            return (e.asset != null ? e.asset : e.asset = Resources.Load<T>(path)) as T;
        }

        // In the background, for the big ones.
        public static void Take(string path, Action<UnityEngine.Object> ready)
        {
            if (!all.TryGetValue(path, out Entry e)) e = all[path] = new Entry();
            e.users++;
            if (e.asset == null) e.asset = FromFile(path, false);
            if (e.asset != null) { ready(e.asset); return; }
            e.ready += ready;
            if (e.loading != null) return;
            e.loading = Resources.LoadAsync<Texture2D>(path);
            e.loading.completed += _ =>
            {
                e.asset = e.loading.asset;
                e.loading = null;
                var waiting = e.ready;
                e.ready = null;
                waiting?.Invoke(e.asset);
                if (e.users <= 0) Free(path, e);
            };
        }

        public static void Drop(string path)
        {
            if (!all.TryGetValue(path, out Entry e) || --e.users > 0 || e.loading != null) return;
            Free(path, e);
        }

        private static void Free(string path, Entry e)
        {
            all.Remove(path);
            if (e.asset is Sprite s) Resources.UnloadAsset(s.texture);
            if (e.asset != null) Resources.UnloadAsset(e.asset);
        }
    }
}
