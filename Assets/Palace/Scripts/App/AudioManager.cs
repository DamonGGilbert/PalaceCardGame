using System;
using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    public enum Sfx { CardPlay, CardDraw, Reveal, PickUp, Burn, Skip, Reverse, Reset, Win, Select, Button, YourTurn, EventStart, Note, Honk, Horn, Boing, Dread, Kick, Crowd, Pew, Pop, Glug, Crack, Whoosh, Thunder, Laser, Splash, Chomp, Roar, Slash, Boom, Coin, Creak, Growl, Sizzle, Hiss, Bells, Toaster, Pluck, Whistle, Clang, Vacuum, Squeak }

    // Plays sound effects (the game has no background music). They're all made from scratch by Art-Source/Sound/make_sounds.js.
    public class AudioManager : MonoBehaviour
    {
        private const float Master = 0.7f; // everything about 3 dB down, so it is never harsh on a phone speaker

        private const float Jingle = 0.5f; // tunes and chimes are a further 6 dB down: testers found them loud

        // The musical ones, as opposed to card noises and bangs.
        private static bool IsJingle(Sfx s) => s == Sfx.Win || s == Sfx.EventStart || s == Sfx.YourTurn || s == Sfx.Skip || s == Sfx.Reverse || s == Sfx.Reset || s == Sfx.Horn || s == Sfx.Crowd;

        private static AudioManager instance;
        private static Dictionary<Sfx, List<AudioClip>> takes; // a few of each, so the same one is never heard twice running
        private static readonly Dictionary<Sfx, int> last = new Dictionary<Sfx, int>();

        // Fetches every sound as the game opens, so the first tap isn't late.
        public static void Warm()
        {
            if (takes != null || Application.isBatchMode) return;
            takes = new Dictionary<Sfx, List<AudioClip>>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Sounds")) // named CardPlay_0, CardPlay_1 and so on
            {
                if (!Enum.TryParse(clip.name.Substring(0, clip.name.LastIndexOf('_')), out Sfx sfx)) continue;
                if (!takes.TryGetValue(sfx, out var list)) takes[sfx] = list = new List<AudioClip>();
                list.Add(clip);
            }
        }

        private static AudioClip Clip(Sfx sfx)
        {
            Warm();
            if (!takes.TryGetValue(sfx, out var list)) return null;
            if (list.Count == 1) return list[0];
            last.TryGetValue(sfx, out int before);
            int pick = (before + UnityEngine.Random.Range(1, list.Count)) % list.Count;
            last[sfx] = pick;
            return list[pick];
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
            sfxSources = new AudioSource[8];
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
    }
}
