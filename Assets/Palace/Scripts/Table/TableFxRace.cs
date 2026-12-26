using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Palace
{
    // Carbon Strike's racing car and Gale's tornado: their burns and their wins.
    public partial class TableFx
    {
        // A racing car on turning wheels, facing right.
        private static Image Racer(Transform parent, Vector2 at, float length, out Image[] wheels)
        {
            var car = UIBuild.Image("Racer", parent, BurnArt.RaceCar, Color.white, Vector2.one * length, at);
            car.raycastTarget = false;
            wheels = new Image[BurnArt.CarWheels.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                wheels[i] = UIBuild.Image("Wheel", car.transform, BurnArt.RaceWheel, Color.white, Vector2.one * (length * 0.165f), new Vector2(BurnArt.CarWheels[i], -0.14f) * (length * 0.5f));
                wheels[i].raycastTarget = false;
            }
            return car;
        }

        // Carbon Strike: five red lights come on, they go out, and a racing car tears straight through the cards.
        private IEnumerator RaceShow(Show s)
        {
            float u = s.H, length = u * 3.1f, from = s.C.x - s.Half - length * 0.9f, to = s.C.x + s.Half + length * 1.3f, road = s.C.y - u * 0.02f;
            var red = new Color(1f, 0.12f, 0.14f);
            float lampSize = u * 0.30f;
            var gantry = s.Prop(FxSprites.Bubble, Clear(new Color(0.07f, 0.07f, 0.09f)), new Vector2(lampSize * 6.6f, lampSize * 1.45f), s.C + new Vector2(0f, u * 1.05f));
            gantry.type = Image.Type.Sliced;
            gantry.pixelsPerUnitMultiplier = 2f;
            var lamps = new List<Image>();
            var glows = new List<Image>();
            for (int i = 0; i < 5; i++)
            {
                Vector2 at = gantry.rectTransform.anchoredPosition + new Vector2((i - 2) * lampSize * 1.2f, 0f);
                glows.Add(s.Prop(FxSprites.Dot, Clear(red), Vector2.one * lampSize * 3f, at));
                lamps.Add(s.Prop(UIKit.CircleSprite, Clear(red), Vector2.one * lampSize, at));
            }
            int lit = 0;
            yield return Act(s, 0.72f, t =>
            {
                float show = Part(t, 0f, 0.12f);
                gantry.color = new Color(0.07f, 0.07f, 0.09f, 0.95f * show);
                int now = Mathf.Clamp(Mathf.FloorToInt(t * 6.4f), 0, 5);
                while (lit < now) { lit++; AudioManager.PlayNote(5, 0.3f); }
                for (int i = 0; i < 5; i++)
                {
                    lamps[i].color = i < lit ? new Color(1f, 0.16f, 0.16f, 1f) : new Color(0.22f, 0.05f, 0.06f, show);
                    glows[i].color = new Color(1f, 0.1f, 0.1f, i < lit ? 0.55f : 0f);
                }
                for (int i = 0; i < s.N; i++) s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (2.5f * t); // they can hear it coming
            });
            if (s.Root == null) yield break;
            foreach (var g in glows) g.color = Color.clear;
            foreach (var l in lamps) l.color = new Color(0.22f, 0.05f, 0.06f, 1f);

            AudioManager.Play(Sfx.Whoosh, 1f);
            AudioManager.Play(Sfx.Roar, 0.45f);
            var beam = s.Prop(FxSprites.Dot, Color.clear, new Vector2(length * 1.5f, u * 0.75f), s.C);
            var tail = new List<Image>();
            for (int i = 0; i < 3; i++) tail.Add(s.Prop(FxSprites.Dot, Color.clear, new Vector2(10f, 10f), s.C));
            var ghosts = new List<Image>();
            for (int i = 0; i < 3; i++) ghosts.Add(s.Prop(BurnArt.RaceCar, Color.clear, Vector2.one * length, s.C));
            Image car = Racer(s.Root, new Vector2(from, road), length, out Image[] wheels);
            var hit = new bool[s.N];
            yield return Act(s, 0.62f, t =>
            {
                float x = Mathf.Lerp(from, to, t), back = x - length * 0.46f, nose = x + length * 0.46f;
                car.rectTransform.anchoredPosition = new Vector2(x, road + Mathf.Sin(t * 60f) * u * 0.012f);
                foreach (var w in wheels) w.rectTransform.localEulerAngles = new Vector3(0f, 0f, -t * 2900f);
                for (int i = 0; i < ghosts.Count; i++) // a blur behind it
                {
                    ghosts[i].rectTransform.anchoredPosition = new Vector2(x - (i + 1) * length * 0.10f, road);
                    ghosts[i].color = new Color(1f, 0.55f, 0.55f, 0.30f - 0.08f * i);
                }
                beam.rectTransform.anchoredPosition = new Vector2(nose + length * 0.55f, road - u * 0.12f);
                beam.color = new Color(1f, 0.95f, 0.8f, 0.55f);
                for (int i = 0; i < tail.Count; i++) // the tail lights drawn out into ribbons
                {
                    float start = Mathf.Lerp(from, back, i == 2 ? 0.25f : 0.05f), wide = Mathf.Max(1f, back - start);
                    tail[i].rectTransform.sizeDelta = new Vector2(wide * 1.12f, u * (i == 2 ? 0.05f : 0.17f));
                    tail[i].rectTransform.anchoredPosition = new Vector2(start + wide * 0.5f, road + u * (i == 0 ? 0.08f : i == 1 ? -0.20f : 0.08f));
                    tail[i].color = i == 2 ? new Color(1f, 0.9f, 0.85f, 0.95f) : new Color(1f, 0.08f, 0.1f, 0.9f);
                }
                for (int i = 0; i < s.N; i++)
                {
                    if (hit[i] || nose < s.Homes[i].x) continue;
                    hit[i] = true;
                    s.Cards[i].anchoredPosition = s.Homes[i];
                    int first = pieces.Count;
                    Break(s, i, 2, 2, u * 1.25f, 620f, 0.95f);
                    for (int k = first; k < pieces.Count; k++) pieces[k].Velocity += new Vector2(u * Random.Range(1.2f, 3.2f), pieces[k].Velocity.y * 1.3f); // carried along, up and down
                    Flash(s.Homes[i], new Color(1f, 0.75f, 0.6f), u * 1.7f);
                    Spray(s.Homes[i], FxSprites.Sparkle, new Color(1f, 0.75f, 0.35f), 9, u * 3f, u * 0.20f, 0.5f);
                    AudioManager.Play(Sfx.Slash, 0.35f);
                }
                foreach (var w in wheels)
                    Emit(new Vector2(x + w.rectTransform.anchoredPosition.x, road - length * 0.115f), FxSprites.Dot, new Vector2(-Random.Range(3f, 7f) * u, Random.Range(0.3f, 2.2f) * u), 0.35f, u * Random.Range(0.05f, 0.11f), new Color(1f, 0.92f, 0.6f), new Color(1f, 0.3f, 0.05f, 0f), -500f, 0f, 0f);
                Emit(new Vector2(back, road - u * 0.2f), FxSprites.Dot, new Vector2(-u * 0.6f, u * Random.Range(0.1f, 0.7f)), 0.8f, u * Random.Range(0.4f, 0.75f), new Color(0.75f, 0.76f, 0.82f, 0.30f), new Color(0.5f, 0.5f, 0.55f, 0f), 10f, 60f, 10f);
            });
            if (s.Root == null) yield break;
            car.gameObject.SetActive(false);
            beam.gameObject.SetActive(false);
            foreach (var g in ghosts) g.gameObject.SetActive(false);
            yield return Act(s, 0.62f, t =>
            {
                float left = (1f - t) * (1f - t);
                for (int i = 0; i < tail.Count; i++)
                {
                    tail[i].rectTransform.sizeDelta = new Vector2(tail[i].rectTransform.sizeDelta.x, u * 0.16f * left);
                    tail[i].color = new Color(1f, i == 2 ? 0.7f : 0.08f, i == 2 ? 0.6f : 0.1f, 0.9f * left);
                }
                gantry.color = new Color(0.07f, 0.07f, 0.09f, 0.95f * (1f - t));
                foreach (var l in lamps) l.color = new Color(0.22f, 0.05f, 0.06f, 1f - t);
            });
        }

        // Gale: a tornado sweeps in, sucks the cards up one by one, whirls them round and flings them into the sky.
        private IEnumerator TornadoShow(Show s)
        {
            float u = s.H, tall = u * 3.1f, foot = s.C.y - u * 0.75f;
            var sky = s.Prop(FxSprites.Puff, Color.clear, new Vector2(s.Half * 2f + u * 4f, u * 1.5f), s.C + new Vector2(0f, u * 1.7f));
            var ground = s.Prop(FxSprites.Dot, Color.clear, new Vector2(u * 2.4f, u * 0.6f), s.C);
            var funnel = s.Prop(BurnArt.Tornado(0), Color.clear, new Vector2(u * 2.7f, tall), s.C);
            var dust = new List<Image>();
            for (int i = 0; i < 7; i++) dust.Add(s.Prop(FxSprites.Puff, Color.clear, Vector2.one * u * 0.8f, s.C));
            sky.transform.SetAsFirstSibling();
            var inFront = new bool[s.N];
            for (int i = 0; i < s.N; i++) inFront[i] = true;
            float start = s.C.x - s.Half - u * 1.6f, clock = 0f, blown = 0f;
            var picked = new float[s.N];
            for (int i = 0; i < s.N; i++) picked[i] = 0.10f + 0.30f * (s.N > 1 ? i / (s.N - 1f) : 0f); // when each one goes
            AudioManager.Play(Sfx.Whoosh, 1f);
            bool second = false;
            yield return Act(s, 1.95f, t =>
            {
                float dt = Time.unscaledDeltaTime;
                clock += dt;
                if (!second && t > 0.42f) { second = true; AudioManager.Play(Sfx.Whoosh, 0.8f); }
                float come = Part(t, 0f, 0.14f), go = Part(t, 0.80f, 1f), here = come * (1f - go);
                float x = Mathf.Lerp(start, s.C.x, Tween.EaseOutCubic(Part(t, 0f, 0.52f))) + Mathf.Sin(clock * 3.1f) * u * 0.10f;
                funnel.sprite = BurnArt.Tornado(Mathf.FloorToInt(clock * 26f));
                funnel.rectTransform.anchoredPosition = new Vector2(x, foot + tall * 0.5f + go * u * 1.4f);
                funnel.rectTransform.localScale = new Vector3(Mathf.Lerp(0.45f, 1f, come) * (1f - 0.55f * go), Mathf.Lerp(0.8f, 1f, come), 1f);
                funnel.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(clock * 2.3f) * 5f);
                funnel.color = new Color(1f, 1f, 1f, here);
                sky.color = new Color(0.10f, 0.22f, 0.27f, 0.75f * here);
                ground.rectTransform.anchoredPosition = new Vector2(x, foot + u * 0.05f);
                ground.color = new Color(0.5f, 0.95f, 0.88f, 0.35f * here);
                for (int i = 0; i < dust.Count; i++) // dust circling its foot
                {
                    float a = clock * 9f + i * 0.9f;
                    dust[i].rectTransform.anchoredPosition = new Vector2(x + Mathf.Cos(a) * u * 0.75f, foot + u * (0.08f + 0.10f * Mathf.Sin(a)));
                    dust[i].color = new Color(0.72f, 0.85f, 0.83f, (0.30f - 0.14f * Mathf.Sin(a)) * here);
                }
                for (int i = 0; i < s.N; i++)
                {
                    float k = Part(t, picked[i], 0.96f);
                    if (k <= 0f)
                    {
                        float tug = come * 0.8f;
                        s.Cards[i].anchoredPosition = s.Homes[i] + Random.insideUnitCircle * (3f * tug);
                        s.Cards[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(clock * 34f + i * 2f) * 4f * tug);
                        continue;
                    }
                    float turn = 2.4f + i * 1.3f + k * 19f + k * k * 7f, high = 0.12f + 0.72f * k, wide = Mathf.Lerp(0.55f, 1.45f, high) * u;
                    bool front = Mathf.Sin(turn) < 0f;
                    var ride = new Vector2(x + Mathf.Cos(turn) * wide, foot + tall * high + Mathf.Sin(turn) * u * 0.20f);
                    s.Cards[i].anchoredPosition = Vector2.Lerp(s.Homes[i], ride, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 5f)));
                    float flat = Mathf.Cos(turn * 1.7f + i); // tumbling over and over
                    s.Cards[i].localScale = new Vector3(Mathf.Lerp(1f, flat, Mathf.Clamp01(k * 4f)), 1f, 1f) * (Mathf.Lerp(1f, 0.46f, k) * (front ? 1.08f : 0.9f));
                    s.Cards[i].localEulerAngles = new Vector3(0f, 0f, k * 640f * (i % 2 == 0 ? 1f : -1f));
                    s.Fades[i].alpha = (1f - Part(k, 0.86f, 1f)) * (front ? 1f : 0.72f);
                    if (front != inFront[i])
                    {
                        inFront[i] = front;
                        if (front) s.Cards[i].SetAsLastSibling();
                        else s.Cards[i].SetSiblingIndex(funnel.transform.GetSiblingIndex()); // round the back of it
                    }
                }
                if (go > 0f) return;
                blown += dt;
                for (; blown > 0.022f; blown -= 0.022f)
                {
                    float side = Random.value < 0.5f ? -1f : 1f, up = Random.value;
                    Emit(new Vector2(x + side * u * Mathf.Lerp(0.3f, 1.3f, up), foot + tall * up), FxSprites.Leaf, new Vector2(-side * Random.Range(2f, 5f) * u, Random.Range(0.4f, 1.8f) * u), 0.6f, u * Random.Range(0.10f, 0.20f), new Color(0.75f, 1f, 0.92f), new Color(0.3f, 0.88f, 0.82f, 0f), 0f, 500f, 60f);
                    if (Random.value < 0.4f)
                        Emit(new Vector2(s.C.x - s.Half - u * 1.8f, foot + u * Random.Range(0f, 2.8f)), FxSprites.Streak, new Vector2(Random.Range(7f, 11f) * u, 0f), 0.55f, u * Random.Range(0.35f, 0.7f), new Color(0.9f, 1f, 1f, 0.45f), new Color(0.7f, 1f, 0.95f, 0f), 0f, 0f, 0f, 0.99f);
                }
            });
        }

        // The Chequered Flag win: cars flash past in both directions, right to the end.
        private IEnumerator RacePast(RectTransform root, float hw, float hh, float k, System.Func<bool> still)
        {
            for (int lap = 0; still() && root != null; lap++)
            {
                float length = 620f * k, way = lap % 2 == 0 ? 1f : -1f, y = -hh * (lap % 2 == 0 ? 0.70f : 0.34f), time = 0f;
                Image car = Racer(root, new Vector2(-way * (hw + length), y), length, out Image[] wheels);
                car.rectTransform.localScale = new Vector3(way, 1f, 1f);
                AudioManager.Play(Sfx.Whoosh, 0.6f);
                while (time < 0.75f && root != null)
                {
                    time += Time.unscaledDeltaTime;
                    float x = Mathf.Lerp(-1f, 1f, time / 0.75f) * (hw + length) * way;
                    car.rectTransform.anchoredPosition = new Vector2(x, y);
                    foreach (var w in wheels) w.rectTransform.localEulerAngles = new Vector3(0f, 0f, -time * 2400f);
                    var tail = new Vector2(x - way * length * 0.45f, y);
                    Emit(tail + new Vector2(0f, length * 0.02f), FxSprites.Dot, Vector2.zero, 0.45f, 90f * k, new Color(1f, 0.12f, 0.14f, 0.95f), new Color(1f, 0.05f, 0.1f, 0f), 0f, 0f, 0f);
                    Emit(tail - new Vector2(0f, length * 0.09f), FxSprites.Dot, new Vector2(-way * 90f, 60f) * k, 0.9f, 190f * k, new Color(0.9f, 0.9f, 0.95f, 0.35f), new Color(0.6f, 0.6f, 0.65f, 0f), 0f, 50f, 0f);
                    yield return null;
                }
                if (car != null) Destroy(car.gameObject);
                yield return new WaitForSecondsRealtime(0.12f);
            }
        }

        // The Gale Force win: tornadoes roam the table, dragging leaves round with them.
        private IEnumerator Twisters(RectTransform root, List<Vector2> homes, float size, float hw, float hh, float k, System.Func<bool> still)
        {
            float tall = Mathf.Min(hh * 1.85f, size * 2.5f), time = 0f, fade = 0f;
            var funnels = new List<Image>();
            foreach (Vector2 _ in homes) funnels.Add(Layered(root, BurnArt.Tornado(0), Color.clear, new Vector2(tall * 0.8f, tall), Vector2.zero));
            while (root != null && (still() || fade > 0f))
            {
                float dt = Time.unscaledDeltaTime;
                time += dt;
                fade = Mathf.MoveTowards(fade, still() ? 1f : 0f, dt * 2.4f);
                for (int i = 0; i < funnels.Count; i++)
                {
                    float x = homes[i].x + Mathf.Sin(time * 1.3f + i * 2.6f) * hw * (homes.Count > 1 ? 0.12f : 0.42f);
                    funnels[i].sprite = BurnArt.Tornado(Mathf.FloorToInt(time * 26f) + i * 3);
                    funnels[i].rectTransform.anchoredPosition = new Vector2(x, -hh + tall * 0.5f);
                    funnels[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(time * 1.9f + i) * 6f);
                    funnels[i].color = new Color(1f, 1f, 1f, fade);
                    float up = Random.value, side = Random.value < 0.5f ? -1f : 1f;
                    Emit(new Vector2(x + side * tall * Mathf.Lerp(0.06f, 0.40f, up), -hh + tall * up), FxSprites.Leaf, new Vector2(-side * Random.Range(400f, 900f), Random.Range(80f, 420f)) * k, 0.7f, Random.Range(26f, 54f) * k, new Color(0.8f, 1f, 0.94f), new Color(0.3f, 0.88f, 0.82f, 0f), 0f, 500f, 60f);
                }
                yield return null;
            }
        }
    }
}
