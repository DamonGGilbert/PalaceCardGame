using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Palace.EmojiArt;

namespace Palace
{
    // Where the secret boss waits: no table, just darkness, drifting smoke and floating eyes that follow whoever's turn it is.
    public class WatchingVoid : MonoBehaviour
    {
        private class Eye
        {
            public RectTransform root, iris;
            public Vector2 home, size, gaze;
            public float phase, drift, opensAt, nextBlink, blink;
        }

        private readonly List<Eye> eyes = new List<Eye>();
        private readonly List<(RectTransform rt, Vector2 home, float speed, float phase)> smoke = new List<(RectTransform, Vector2, float, float)>();
        private readonly List<(Image image, float phase)> stars = new List<(Image, float)>();
        private Vector2 target;
        private float startledAt = -10f, bornAt;

        // Fills the area behind everything else in parent. The eyes open one by one over openOver seconds.
        public static WatchingVoid Create(Transform parent, int siblingIndex, float openOver)
        {
            var root = UIBuild.Stretch("WatchingVoid", parent);
            UIBuild.OwnCanvas(root.gameObject); // it moves every frame
            root.SetSiblingIndex(siblingIndex);
            var v = root.gameObject.AddComponent<WatchingVoid>();
            v.Build(openOver);
            return v;
        }

        // One eye on its own, looking about: the mystery button on the menu (BossFight).
        public static WatchingVoid CreateEye(Transform parent, Vector2 at, float width)
        {
            var root = UIBuild.Rect("WatchingEye", parent, new Vector2(width, width * 0.5f), at);
            UIBuild.OwnCanvas(root.gameObject);
            var v = root.gameObject.AddComponent<WatchingVoid>();
            v.wandering = true;
            v.AddEye(Vector2.zero, width, 1f, 0.4f, 0f, new System.Random(7));
            v.eyes[0].opensAt = Time.unscaledTime + 0.4f;
            return v;
        }
        private bool wandering;
        private float nextLook;

        public void LookAt(Vector2 point) => target = point;

        // Every eye goes wide for a moment.
        public void Startle() => startledAt = Time.unscaledTime;

        private void Build(float openOver)
        {
            bornAt = Time.unscaledTime;
            var rng = new System.Random(666);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Image Add(string n, Sprite s, Color c, Vector2 size, Vector2 at)
            {
                var img = UIBuild.Image(n, transform, s, c, size, at);
                img.raycastTarget = false;
                return img;
            }

            Add("Dark", null, new Color(0.018f, 0.004f, 0.030f, 1f), new Vector2(3400f, 2000f), Vector2.zero);
            Add("Violet", FxSprites.Dot, new Color(0.30f, 0.06f, 0.52f, 0.34f), new Vector2(2500f, 1300f), new Vector2(-380f, 260f));
            Add("Red", FxSprites.Dot, new Color(0.62f, 0.03f, 0.07f, 0.34f), new Vector2(2300f, 1200f), new Vector2(420f, -240f));
            for (int i = 0; i < 46; i++)
                stars.Add((Add("Star", FxSprites.Dot, new Color(1f, 0.86f, 0.9f, 0.6f), Vector2.one * R(3f, 8f), new Vector2(R(-1000f, 1000f), R(-540f, 540f))), R(0f, 6.3f)));
            for (int i = 0; i < 14; i++)
            {
                var at = new Vector2(R(-1000f, 1000f), R(-520f, 520f));
                var puff = Add("Smoke", FxSprites.Puff, i % 3 == 0 ? new Color(0.34f, 0.02f, 0.07f, 0.26f) : new Color(0f, 0f, 0f, 0.42f), Vector2.one * R(420f, 820f), at);
                smoke.Add((puff.rectTransform, at, R(0.05f, 0.14f), R(0f, 6.3f)));
            }

            // One enormous eye where the table used to be, and a crowd of smaller ones around the edges.
            AddEye(new Vector2(0f, 40f), 1180f, 0.34f, 0f, 0.05f, rng);
            var spots = new[]
            {
                new Vector3(-800f, 430f, 230f), new Vector3(800f, 400f, 250f), new Vector3(-470f, 470f, 150f), new Vector3(400f, 480f, 130f), new Vector3(-880f, -330f, 260f),
                new Vector3(880f, -300f, 230f), new Vector3(-620f, -455f, 170f), new Vector3(640f, -460f, 190f), new Vector3(-930f, 150f, 120f), new Vector3(935f, 130f, 130f),
                new Vector3(-420f, 210f, 120f), new Vector3(430f, 205f, 110f), new Vector3(-400f, -120f, 100f), new Vector3(420f, -110f, 120f), new Vector3(-250f, 330f, 90f), new Vector3(240f, 345f, 84f)
            };
            for (int i = 0; i < spots.Length; i++)
                AddEye(new Vector2(spots[i].x, spots[i].y), spots[i].z, spots[i].z > 160f ? 0.95f : 0.8f, openOver * (i + 1) / spots.Length, R(0.25f, 0.55f), rng);
        }

        private void AddEye(Vector2 at, float width, float strength, float opensAfter, float drift, System.Random rng)
        {
            var size = new Vector2(width, width);
            var lid = UIBuild.Image("Eye", transform, Lid, new Color(1f, 1f, 1f, strength), size, at);
            lid.raycastTarget = false;
            lid.rectTransform.localScale = new Vector3(1f, 0f, 1f);
            var iris = UIBuild.Image("Iris", lid.transform, Iris, new Color(1f, 1f, 1f, strength), size * 0.4f, Vector2.zero);
            iris.raycastTarget = false;
            eyes.Add(new Eye
            {
                root = lid.rectTransform, iris = iris.rectTransform, home = at, size = size, drift = drift,
                phase = (float)rng.NextDouble() * 6.3f, opensAt = bornAt + opensAfter, nextBlink = bornAt + opensAfter + 2f + (float)rng.NextDouble() * 6f
            });
        }

        private void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            bool moving = UIMotion.Enabled;
            if (wandering && moving && now > nextLook)
            {
                nextLook = now + Random.Range(0.8f, 2.6f);
                target = new Vector2(Random.Range(-600f, 600f), Random.Range(-300f, 300f));
            }
            float startle = Mathf.Clamp01(1f - (now - startledAt) / 0.9f);
            foreach (var e in eyes)
            {
                Vector2 at = e.home;
                if (moving) at += new Vector2(Mathf.Sin(now * e.drift + e.phase) * 34f, Mathf.Sin(now * e.drift * 1.3f + e.phase * 2f) * 24f);
                e.root.anchoredPosition = at;

                // Look towards the player whose turn it is, never leaving the lid.
                Vector2 to = target - at;
                Vector2 want = to.sqrMagnitude < 1f ? Vector2.zero : to.normalized * Mathf.Min(1f, to.magnitude / 420f);
                e.gaze = Vector2.Lerp(e.gaze, want, 1f - Mathf.Exp(-dt * 5f));
                e.iris.anchoredPosition = new Vector2(e.gaze.x * e.size.x * 0.21f, e.gaze.y * e.size.y * 0.06f);
                e.iris.localScale = Vector3.one * (1f - 0.22f * startle);

                if (moving && now > e.nextBlink) { e.blink = now; e.nextBlink = now + Random.Range(3f, 9f); }
                float lid = Mathf.Clamp01((now - e.opensAt) / 0.45f);
                lid = 1f - Mathf.Pow(1f - lid, 3f);
                float sinceBlink = now - e.blink;
                if (e.blink > 0f && sinceBlink < 0.24f) lid *= Mathf.Max(0.04f, Mathf.Abs(sinceBlink / 0.12f - 1f));
                e.root.localScale = new Vector3(1f, lid * (1f + 0.25f * startle), 1f);
            }
            if (!moving) return;
            foreach (var (rt, home, speed, phase) in smoke)
            {
                rt.anchoredPosition = home + new Vector2(Mathf.Sin(now * speed + phase) * 150f, Mathf.Cos(now * speed * 0.8f + phase) * 80f);
                rt.localEulerAngles = new Vector3(0f, 0f, now * speed * 22f + phase * 57f);
            }
            foreach (var (image, phase) in stars)
            {
                Color c = image.color;
                c.a = 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(now * 0.7f + phase));
                image.color = c;
            }
        }

        // drawings

        private static Sprite lidSprite, irisSprite;

        // A dark almond with a burning red edge.
        private static Sprite Lid => lidSprite != null ? lidSprite : lidSprite = AvatarArt.Make("void_lid", (u, v) =>
        {
            float k = Mathf.Pow(Mathf.Clamp01(1f - u * u), 1.25f) * 0.44f;
            float d = Mathf.Abs(v) - k; // below 0 inside
            float inside = Mathf.Clamp01(-d * 60f + 0.5f);
            float rim = Mathf.Exp(-Mathf.Abs(d) * 38f) * Mathf.Clamp01((1f - Mathf.Abs(u)) * 14f);
            float glow = Mathf.Exp(-Mathf.Max(0f, d) * 11f) * 0.4f * Mathf.Clamp01((1f - Mathf.Abs(u)) * 4f);
            float veins = inside * Mathf.Clamp01(Mathf.PerlinNoise(u * 4f + 9f, v * 26f + 5f) * 2.4f - 1.5f) * Mathf.Abs(u);
            var body = Color.Lerp(new Color(0.16f, 0.01f, 0.03f), new Color(0.03f, 0f, 0.015f), Mathf.Clamp01(1f - Mathf.Abs(u) * 1.3f));
            body = Color.Lerp(body, new Color(0.75f, 0.05f, 0.08f), veins * 0.8f);
            var c = Color.Lerp(body, new Color(1f, 0.22f, 0.14f), Mathf.Clamp01(rim));
            if (inside < 0.5f) c = new Color(0.95f, 0.10f, 0.10f);
            c.a = Mathf.Clamp01(Mathf.Max(inside * 0.96f, Mathf.Max(rim, glow)));
            return c;
        }, 256);

        // A glowing iris with three pupils turning around one another.
        private static Sprite Iris => irisSprite != null ? irisSprite : irisSprite = AvatarArt.Make("void_iris", (u, v) =>
        {
            var p = new Vector2(u, v);
            float r = p.magnitude, a = Mathf.Atan2(v, u);
            float rays = 0.5f + 0.5f * Mathf.Sin(a * 22f + Mathf.Sin(r * 9f) * 2f);
            var c = Color.Lerp(new Color(1f, 0.74f, 0.28f), new Color(0.80f, 0.05f, 0.07f), Mathf.Clamp01(r * 1.25f));
            c = Color.Lerp(c, new Color(0.35f, 0f, 0.04f), rays * 0.45f * Mathf.Clamp01(r * 1.6f));
            c.a = Mathf.Clamp01((0.86f - r) * 40f);
            float halo = Mathf.Exp(-Mathf.Max(0f, r - 0.86f) * 16f) * 0.5f * Mathf.Clamp01((1f - r) * 12f);
            if (c.a < halo) c = new Color(1f, 0.2f, 0.12f, halo);
            for (int i = 0; i < 3; i++)
            {
                float t = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 3f;
                Layer(ref c, new Color(0.02f, 0f, 0.02f), Circle(p, new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * 0.34f, 0.2f));
                Layer(ref c, new Color(1f, 0.92f, 0.85f), Circle(p, new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * 0.34f + new Vector2(0.06f, 0.07f), 0.045f));
            }
            Layer(ref c, new Color(0.02f, 0f, 0.02f), Mathf.Abs(r - 0.62f) - 0.014f);
            return c;
        }, 256);
    }
}
