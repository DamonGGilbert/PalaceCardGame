using System;
using UnityEngine;

namespace Palace
{
    // Easter eggs. Each one unlocks a secret profile picture (Customise > Picture): poke a computer character until they lose their temper (one each),
    // keep tapping the title on the main menu, be there when Big Van Stan brings the van out, or find and beat the boss (BossFight). Looks only: no coins, and nothing that changes a game.
    public static class Secrets
    {
        public const int FirstPicture = 100;                  // secret pictures are numbered from here, well clear of the ones unlocked by level
        public const int PokesNeeded = 5, TapsNeeded = 7;
        private const string Key = "palace.secrets";
        public static bool Testing; // test runs put things back afterwards, so nothing they find goes to the cloud

        public static int Count => CharacterArt.Names.Length;
        public static int GoldenGoose => Array.IndexOf(CharacterArt.Names, "Golden Goose");
        public static int GoldenVan => Array.IndexOf(CharacterArt.Names, "Golden Van");
        public static int Boss => Array.IndexOf(CharacterArt.Names, "The Shed");

        // Which have been found, one bit each (also kept in the cloud save).
        public static int Bits => PlayerPrefs.GetInt(Key, 0);
        public static bool Found(int secret) => secret >= 0 && secret < Count && (Bits & (1 << secret)) != 0;
        public static int FoundCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Count; i++) if (Found(i)) n++;
                return n;
            }
        }

        // True the first time: the picture is yours, and the menu offers it to you next time you're there.
        public static bool Find(int secret)
        {
            if (secret < 0 || secret >= Count || Found(secret)) return false;
            PlayerPrefs.SetInt(Key, Bits | (1 << secret));
            PlayerPrefs.Save();
            ItemReveal.NewPicture(FirstPicture + secret);
            if (!Testing) CloudProgress.MarkLocalChange();
            return true;
        }

        public static void MergeFromCloud(int bits) => PlayerPrefs.SetInt(Key, Bits | bits);

        // The name on the picture: the character's own, or the golden one's.
        public static string NameOf(int secret)
        {
            string picture = CharacterArt.Names[secret];
            var c = Array.Find(Characters.All, x => x.Picture == picture);
            return c != null ? c.Name : picture;
        }

        // A nudge in the right direction, shown under a picture that hasn't been found.
        public static string HintOf(int secret) =>
            secret == GoldenGoose ? "The title is hiding something" :
            secret == GoldenVan ? "Someone gets loud near the finish" :
            secret == Boss ? "Complete every achievement" : "Someone hates being poked";
    }
}
