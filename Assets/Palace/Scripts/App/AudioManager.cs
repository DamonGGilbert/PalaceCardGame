using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Palace
{
    public enum Sfx { CardPlay, CardDraw, Reveal, PickUp, Burn, Skip, Reverse, Reset, Win, Select, Button, YourTurn, EventStart, Note, Honk, Horn, Boing, Dread, Kick, Crowd, Pew, Pop, Glug, Crack, Whoosh, Thunder, Laser, Splash, Chomp, Roar, Slash, Boom, Coin }

    // Plays sound effects (the game has no background music).
    public class AudioManager : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const float Master = 0.7f; // everything about 3 dB down, so it is never harsh on a phone speaker

        private const float Jingle = 0.5f; // tunes and chimes are a further 6 dB down: testers found them loud

        // The musical ones, as opposed to card noises and bangs.
        private static bool IsJingle(Sfx s) => s == Sfx.Win || s == Sfx.EventStart || s == Sfx.YourTurn || s == Sfx.Skip || s == Sfx.Reverse || s == Sfx.Reset || s == Sfx.Horn || s == Sfx.Crowd;

        private static AudioManager instance;
        private static readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private static readonly Dictionary<Sfx, float[]> sounds = new Dictionary<Sfx, float[]>(); // worked out, not yet needed
        private static Task making;

        // Works out every sound in the background as the game opens, so the first tap doesn't freeze while they're made.
        public static void Warm()
        {
            if (making == null && !Application.isBatchMode) making = Task.Run(MakeSounds);
        }

        private static AudioClip Clip(Sfx sfx)
        {
            if (clips.TryGetValue(sfx, out AudioClip clip) && clip != null) return clip;
            Warm();
            if (!making.IsCompleted) Task.WaitAny(making); // only if a sound is wanted in the first moments
            if (!sounds.TryGetValue(sfx, out float[] data)) return null;
            clip = AudioClip.Create(sfx.ToString(), data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            sounds.Remove(sfx);
            return clips[sfx] = clip;
        }

        private AudioSource[] sfxSources;
        private AudioSource[] noteSources; // their own, so a new note never bends one that's still ringing
        private int nextSource;
        private int nextNote;

        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("AudioManager");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<AudioManager>();
                    instance.Init();
                }
                return instance;
            }
        }

        public static void Play(Sfx sfx, float volume = 1f)
        {
            if (Application.isBatchMode) return;
            AudioManager a = Instance;
            AudioClip clip = Clip(sfx);
            if (clip == null) return;
            AudioSource src = a.sfxSources[a.nextSource];
            a.nextSource = (a.nextSource + 1) % a.sfxSources.Length;
            src.pitch = 1f + UnityEngine.Random.Range(-0.04f, 0.04f); // tiny variation so repeats don't sound robotic
            src.PlayOneShot(clip, volume * GameSettings.SfxVolume * Master * (IsJingle(sfx) ? Jingle : 1f));
        }

        // A musical note: semitones above (or below) the C it's tuned to.
        public static void PlayNote(int semitone, float volume = 1f)
        {
            if (Application.isBatchMode) return;
            AudioManager a = Instance;
            AudioSource src = a.noteSources[a.nextNote];
            a.nextNote = (a.nextNote + 1) % a.noteSources.Length;
            src.pitch = Mathf.Pow(2f, semitone / 12f);
            src.PlayOneShot(Clip(Sfx.Note), volume * GameSettings.SfxVolume * Master * Jingle);
        }

        private static readonly int[] CoinSteps = { 0, 2, 4, 7, 9 }; // a scale with no sour notes

        // A coin landing: each one a step higher than the last.
        public static void PlayCoin(int step, float volume = 1f)
        {
            if (Application.isBatchMode) return;
            AudioManager a = Instance;
            AudioSource src = a.noteSources[a.nextNote];
            a.nextNote = (a.nextNote + 1) % a.noteSources.Length;
            step = Mathf.Clamp(step, 0, 11);
            src.pitch = Mathf.Pow(2f, (CoinSteps[step % 5] + step / 5 * 12 - 7) / 12f);
            src.PlayOneShot(Clip(Sfx.Coin), volume * GameSettings.SfxVolume * Master * Jingle);
        }

        private void Init()
        {
            sfxSources = new AudioSource[4];
            for (int i = 0; i < sfxSources.Length; i++)
            {
                sfxSources[i] = gameObject.AddComponent<AudioSource>();
                sfxSources[i].playOnAwake = false;
            }

            noteSources = new AudioSource[10];
            for (int i = 0; i < noteSources.Length; i++)
            {
                noteSources[i] = gameObject.AddComponent<AudioSource>();
                noteSources[i].playOnAwake = false;
            }
        }

        private static void MakeSounds()
        {
            var rnd = new System.Random(42);
            sounds[Sfx.CardPlay] = Make(0.10f, (t, i) => Noise(rnd, 0.35f) * Mathf.Exp(-t * 55f) * 0.8f
                                                                       + Mathf.Sin(Tau * 150f * t) * Mathf.Exp(-t * 40f) * 0.45f);
            sounds[Sfx.CardDraw] = Make(0.16f, (t, i) => Noise(rnd, 0.2f) * Window(t, 0.16f) * 0.55f);
            sounds[Sfx.Reveal] = Make(0.12f, (t, i) => Noise(rnd, 0.5f) * Mathf.Exp(-t * 30f) * 0.95f
                                                               + Mathf.Sin(Tau * 2200f * t) * Mathf.Exp(-t * 120f) * 0.2f);
            sounds[Sfx.PickUp] = Make(0.5f, (t, i) =>
            {
                float v = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float lt = t - k * 0.1f;
                    if (lt > 0f && lt < 0.15f) v += Window(lt, 0.15f);
                }
                return Noise(rnd, 0.25f) * v * 0.5f;
            });
            sounds[Sfx.Burn] = Make(0.85f, (t, i) =>
            {
                float env = Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t * 3.5f);
                float crackle = rnd.NextDouble() < 0.004 ? (float)(rnd.NextDouble() * 2 - 1) * 0.7f : 0f;
                return (Noise(rnd, 0.15f + 0.3f * Mathf.Exp(-t * 4f)) * 0.7f + crackle + Mathf.Sin(Tau * 60f * t) * 0.35f) * env;
            });
            sounds[Sfx.Skip] = Make(0.22f, (t, i) => Blip(t, 0f, 0.08f, 880f) + Blip(t, 0.11f, 0.08f, 660f));
            sounds[Sfx.Reverse] = MakeSweep(0.35f, t => 450f + 450f * Mathf.Sin(Mathf.PI * t / 0.35f));
            sounds[Sfx.Reset] = MakeSweep(0.25f, t => 300f + 2000f * t);
            sounds[Sfx.Win] = Make(1.1f, (t, i) =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                float v = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - k * 0.11f;
                    if (lt > 0f) v += (Mathf.Sin(Tau * notes[k] * lt) + 0.3f * Mathf.Sin(Tau * notes[k] * 2f * lt)) * Mathf.Exp(-lt * 4f) * 0.22f;
                }
                return v;
            });
            sounds[Sfx.Select] = Make(0.04f, (t, i) => Mathf.Sin(Tau * 1800f * t) * Mathf.Exp(-t * 180f) * 0.35f);
            sounds[Sfx.Button] = Make(0.06f, (t, i) => (Mathf.Sin(Tau * 1200f * t) + Mathf.Sin(Tau * 600f * t)) * Mathf.Exp(-t * 90f) * 0.25f);
            sounds[Sfx.YourTurn] = Make(0.5f, (t, i) => Blip(t, 0f, 0.35f, 784f) * 0.6f + Blip(t, 0.12f, 0.38f, 1046.5f) * 0.6f);
            // A seasonal event has started: a bright bell arpeggio with a sparkle on top.
            sounds[Sfx.EventStart] = Make(1.6f, (t, i) =>
            {
                float[] notes = { 783.99f, 987.77f, 1174.66f, 1567.98f };
                float v = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - k * 0.09f;
                    if (lt > 0f) v += (Mathf.Sin(Tau * notes[k] * lt) + 0.25f * Mathf.Sin(Tau * notes[k] * 2.76f * lt) * Mathf.Exp(-lt * 6f))
                                     * Mathf.Exp(-lt * 2.6f) * Mathf.Clamp01(lt / 0.004f) * 0.17f;
                }
                for (int k = 0; k < 6; k++) v += Blip(t, 0.42f + k * 0.07f, 0.12f, 2637f + 330f * (k % 3)) * 0.22f; // twinkles
                return v;
            });
            // Two goose honks: a nasal buzz that cracks upwards.
            sounds[Sfx.Honk] = Make(0.5f, (t, i) => Honk(t, 0f, 0.17f, 290f) + Honk(t, 0.23f, 0.24f, 330f));
            // Beep beep! A cheerful two-tone van horn.
            sounds[Sfx.Horn] = Make(0.55f, (t, i) =>
            {
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.16f - t) / 0.02f);
                if (t > 0.22f) env = Mathf.Clamp01((t - 0.22f) / 0.01f) * Mathf.Clamp01((0.52f - t) / 0.03f);
                float v = 0f;
                foreach (float f in new[] { 370f, 466f })
                    for (int h = 1; h <= 5; h += 2) v += Mathf.Sin(Tau * f * h * t) / h;
                return v * env * 0.16f;
            });
            // Something enormous waking up: a low, beating drone that swells, with a slow heartbeat.
            sounds[Sfx.Dread] = Make(4.2f, (t, i) =>
            {
                float swell = Mathf.Clamp01(t / 2.2f) * Mathf.Clamp01((4.2f - t) / 1.2f);
                float drone = Mathf.Sin(Tau * 55f * t) + 0.8f * Mathf.Sin(Tau * 58.3f * t) + 0.5f * Mathf.Sin(Tau * 82.4f * t) + 0.35f * Mathf.Sin(Tau * 116.5f * t) + 0.2f * Mathf.Sin(Tau * 233f * t);
                float beat = t % 1.05f, thump = Mathf.Sin(Tau * (70f - 28f * beat) * beat) * Mathf.Exp(-beat * 9f);
                return drone * swell * 0.14f + thump * 0.4f + Noise(rnd, 0.04f) * swell * 0.35f;
            });
            // A football being struck: a deep thump with a soft slap of leather.
            sounds[Sfx.Kick] = Make(0.22f, (t, i) => Mathf.Sin(Tau * (62f * t + 2.6f * (1f - Mathf.Exp(-t * 26f)))) * Mathf.Exp(-t * 17f) * 0.75f
                                                             + Noise(rnd, 0.18f) * Mathf.Exp(-t * 60f) * 0.5f);
            // A crowd cheering: a warm roar that swells and dies away.
            sounds[Sfx.Crowd] = Make(2.2f, (t, i) =>
            {
                float swell = Mathf.Clamp01(t / 0.28f) * Mathf.Pow(Mathf.Clamp01((2.2f - t) / 1.7f), 1.4f);
                float voices = 0f;
                for (int k = 0; k < 7; k++) voices += Mathf.Sin(Tau * (215f + k * 31f) * t + 2.4f * Mathf.Sin(Tau * (3.1f + k * 0.7f) * t + k));
                return (Noise(rnd, 0.09f) * 0.75f + voices * 0.02f) * swell;
            });
            // One coin dropping on others: a small, warm "ching".
            sounds[Sfx.Coin] = Make(0.42f, (t, i) =>
            {
                float v = 0f;
                foreach (float start in new[] { 0f, 0.055f })
                {
                    float lt = t - start, w = Tau * (start == 0f ? 1046.5f : 1318.5f) * lt;
                    if (lt > 0f) v += (Mathf.Sin(w) + 0.4f * Mathf.Sin(w * 2.01f) * Mathf.Exp(-lt * 14f) + 0.16f * Mathf.Sin(w * 2.76f) * Mathf.Exp(-lt * 26f)) * Mathf.Exp(-lt * 10f) * Mathf.Clamp01(lt / 0.003f);
                }
                return v * 0.34f;
            });
            MakeBurnSounds(rnd);
            sounds[Sfx.Boing] = Make(0.4f, (t, i) => Mathf.Sin(Tau * (190f * t + 9f * Mathf.Sin(Tau * 7f * t) * Mathf.Exp(-t * 5f))) * Mathf.Exp(-t * 8f) * Mathf.Clamp01(t / 0.004f) * 0.5f);
            // One warm, bell-like piano note (C), played at different pitches for tunes.
            sounds[Sfx.Note] = Make(1.3f, (t, i) =>
            {
                float w = Tau * 523.25f * t;
                return (Mathf.Sin(w) * Mathf.Exp(-t * 3.2f) + 0.42f * Mathf.Sin(w * 2f) * Mathf.Exp(-t * 4.5f) + 0.18f * Mathf.Sin(w * 3f) * Mathf.Exp(-t * 7f)
                        + 0.1f * Mathf.Sin(w * 5f) * Mathf.Exp(-t * 14f)) * Mathf.Clamp01(t / 0.004f) * 0.3f;
            });
        }

        // The burn shows' own sounds: all short, round and fairly low, so they're never harsh on a phone.
        private static void MakeBurnSounds(System.Random rnd)
        {
            sounds[Sfx.Pew] = Make(0.2f, (t, i) => Mathf.Sin(Tau * (260f * t + 34f * (1f - Mathf.Exp(-t * 20f)))) * Mathf.Exp(-t * 17f) * 0.5f);
            sounds[Sfx.Pop] = Make(0.12f, (t, i) => (Mathf.Sin(Tau * (300f * t + 900f * t * t)) * 0.5f + Noise(rnd, 0.3f) * 0.25f) * Mathf.Exp(-t * 42f));
            sounds[Sfx.Glug] = Make(1.1f, (t, i) =>
            {
                float beat = t % 0.16f; // a run of bubbles
                return Mathf.Sin(Tau * ((170f + 40f * Mathf.Sin(t * 9f)) * beat + 700f * beat * beat)) * Mathf.Exp(-beat * 20f) * Mathf.Clamp01(beat / 0.006f) * Mathf.Clamp01((1.1f - t) * 3f) * 0.5f;
            });
            sounds[Sfx.Crack] = Make(0.5f, (t, i) =>
            {
                float v = 0f;
                foreach (float at in new[] { 0f, 0.05f, 0.11f, 0.2f })
                    if (t >= at) v += (Noise(rnd, 0.55f) * 0.5f + Mathf.Sin(Tau * (900f + at * 2600f) * t) * 0.16f) * Mathf.Exp(-(t - at) * 32f) * (1f - at * 2.5f);
                return v * 0.6f;
            });
            sounds[Sfx.Whoosh] = Make(1f, (t, i) => Noise(rnd, 0.03f + 0.09f * Window(t, 1f)) * Window(t, 1f) * 0.9f);
            sounds[Sfx.Thunder] = Make(0.8f, (t, i) => Noise(rnd, 0.05f) * Mathf.Exp(-t * 5f) * (1f + 0.4f * Mathf.Sin(t * 50f)) * 0.9f);
            sounds[Sfx.Laser] = Make(0.9f, (t, i) => (Mathf.Sin(Tau * 180f * t + 2.2f * Mathf.Sin(Tau * 90f * t)) * 0.6f + Mathf.Sin(Tau * 361f * t) * 0.25f) * Window(t, 0.9f) * 0.3f);
            sounds[Sfx.Splash] = Make(0.8f, (t, i) => Noise(rnd, 0.16f) * Mathf.Clamp01(t / 0.03f) * Mathf.Exp(-t * 5.5f) * 0.7f);
            sounds[Sfx.Chomp] = Make(0.18f, (t, i) => (Mathf.Sin(Tau * (150f * t - 180f * t * t)) * 0.6f + Noise(rnd, 0.3f) * 0.35f) * Mathf.Exp(-t * 24f));
            sounds[Sfx.Roar] = Make(1.1f, (t, i) => Noise(rnd, 0.07f) * Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((1.1f - t) / 0.45f) * (0.85f + 0.15f * Mathf.Sin(Tau * 23f * t)) * 0.85f);
            sounds[Sfx.Slash] = Make(0.3f, (t, i) => Noise(rnd, 0.12f + 0.3f * Mathf.Clamp01(t * 6f)) * Window(t, 0.3f) * 0.55f);
            sounds[Sfx.Boom] = Make(0.9f, (t, i) => Mathf.Sin(Tau * (46f * t + 3.4f * (1f - Mathf.Exp(-t * 18f)))) * Mathf.Exp(-t * 5f) * 0.7f + Noise(rnd, 0.06f) * Mathf.Exp(-t * 6f) * 0.7f);
        }

        // synthesis helpers

        private const float Tau = Mathf.PI * 2f;
        private static float lowpassState;

        private static float Noise(System.Random rnd, float smoothing)
        {
            float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lowpassState += (white - lowpassState) * smoothing;
            return lowpassState * 2f;
        }

        private static float Window(float t, float length)
        {
            float x = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / length));
            return x * x;
        }

        private static float Honk(float t, float start, float length, float freq)
        {
            float lt = t - start;
            if (lt < 0f || lt > length) return 0f;
            float bend = freq * (1f + 0.28f * Mathf.Sin(Mathf.PI * lt / length)), v = 0f;
            for (int h = 1; h <= 9; h++) v += Mathf.Sin(Tau * bend * h * lt) * (h >= 3 && h <= 5 ? 1f : 0.4f) / Mathf.Sqrt(h);
            return v * Mathf.Clamp01(lt / 0.012f) * Mathf.Clamp01((length - lt) / 0.05f) * 0.11f;
        }

        private static float Blip(float t, float start, float length, float freq)
        {
            float lt = t - start;
            if (lt < 0f || lt > length) return 0f;
            return Mathf.Sin(Tau * freq * lt) * Mathf.Exp(-lt * 12f) * Mathf.Clamp01(lt / 0.005f) * 0.4f;
        }

        // Takes the sharp edge off a sound: rolls off the hiss above about 3 kHz (small speakers exaggerate it) and eases the first few milliseconds in.
        private static void Soften(float[] data)
        {
            const float keep = 0.35f, easeIn = SampleRate * 0.003f;
            float one = 0f, two = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                one += (data[i] - one) * keep;
                two += (one - two) * keep;
                data[i] = Mathf.Clamp(two * Mathf.Clamp01(i / easeIn), -1f, 1f);
            }
        }

        private static float[] Make(float seconds, Func<float, int, float> sample, bool fadeEnd = true)
        {
            int count = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float fade = fadeEnd ? Mathf.Clamp01((count - i) / (SampleRate * 0.01f)) : 1f; // avoid clicks at the end
                data[i] = sample(i / (float)SampleRate, i) * fade;
            }
            Soften(data);
            return data;
        }

        private static float[] MakeSweep(float seconds, Func<float, float> frequency)
        {
            float phase = 0f;
            return Make(seconds, (t, i) =>
            {
                phase += Tau * frequency(t) / SampleRate;
                return Mathf.Sin(phase) * Window(t, seconds) * 0.35f;
            });
        }
    }
}
