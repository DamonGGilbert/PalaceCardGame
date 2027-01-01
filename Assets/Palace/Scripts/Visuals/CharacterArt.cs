using System;
using UnityEngine;

namespace Palace
{
    public enum Mood { Idle, Blink, Happy, Worry, Lose, Cross, Wow }

    // The computer characters' faces.
    public static class CharacterArt
    {
        // The newer eight have all seven moods. In the order they're drawn on the sheet.
        public static readonly string[] Cast = { "Shedley", "Moult", "Cinder", "Slip", "Pip", "Toastie", "Potts", "Nettie" };

        // The first twelve have the first five moods. Their numbers are kept in saves (Secrets), so never reorder them.
        public static readonly string[] Names =
        {
            "Monster Van", "Granny Apple", "Goose", "Knight", "Vampire", "Potion", "Pirate Cookie", "Disco Ball", "Zen Panda", "Grumpy Cloud", "Robot", "Pickle",
            "Golden Goose", "Golden Van" // only as profile pictures
        };

        private const int OldMoods = 5, FirstBadge = 56;

        public static Sprite Face(string who, Mood mood)
        {
            int i = Array.IndexOf(Cast, who);
            if (i >= 0) return PictureSheet.Cut("Faces", (int)mood * 8 + i);
            i = Array.IndexOf(Names, who);
            if (i < 0 || i >= Names.Length - 2) return null;
            if (mood == Mood.Cross) mood = Mood.Worry;
            if (mood == Mood.Wow) mood = Mood.Happy;
            return PictureSheet.Cut("Older", i * OldMoods + (int)mood);
        }

        // One of the first twelve (or a golden one) as an ordinary round profile picture.
        public static Sprite Badge(int index) =>
            index < 0 || index >= Names.Length ? null : index < 8 ? PictureSheet.Cut("Faces", FirstBadge + index) : PictureSheet.Cut("Pictures", AvatarArt.Count + index - 8);

        // The thunder cloud on its own, for the burns.
        public static Sprite Cloud => PictureSheet.Cut("Older", 60);

        // Standing up, for the main menu.
        public static Sprite Figure(string who, bool happy) => Resources.Load<Sprite>("Cast/" + who + (happy ? "_happy" : "_idle"));
    }
}
