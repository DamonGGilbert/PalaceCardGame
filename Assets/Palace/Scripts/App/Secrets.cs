using System;
using UnityEngine;

namespace Palace
{
    // Pictures of the computer characters, from when the game had hidden surprises to find. There's nothing left to find, but whoever has one keeps it.
    public static class Secrets
    {
        public const int FirstPicture = 100; // numbered from here, well clear of the ones unlocked by level
        private const string Key = "palace.secrets";

        public static int Count => CharacterArt.Names.Length;

        // Which are yours, one bit each (also kept in the cloud save).
        public static int Bits => PlayerPrefs.GetInt(Key, 0);
        public static bool Found(int secret) => secret >= 0 && secret < Count && (Bits & (1 << secret)) != 0;
        public static void MergeFromCloud(int bits) => PlayerPrefs.SetInt(Key, Bits | bits);

        // The name on the picture: the character's own, or the golden one's.
        public static string NameOf(int secret)
        {
            string picture = CharacterArt.Names[secret];
            var c = Array.Find(Characters.All, x => x.Picture == picture);
            return c != null ? c.Name : picture;
        }
    }
}
