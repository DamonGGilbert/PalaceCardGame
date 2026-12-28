using System;
using System.IO;
using Palace.Core;
using UnityEngine;

namespace Palace
{
    // Your game against computers, kept after every move, so it can be carried on if the phone closes Shedhead or you leave part way.
    // Not used for online games, the guided game, or the daily games.
    public sealed class SavedMatch
    {
        private const string Key = "palace.match";
        private const int Version = 1; // raise it when what's saved changes: older saves are then dropped

        public PalaceGame Game;
        public int BotLevel;
        public PlayCoins Coins;
        public int Xp; // earned in this game so far

        public static bool Exists => PlayerPrefs.GetString(Key, "").Length > 0;

        public static void Clear() => PlayerPrefs.DeleteKey(Key);

        public void Save()
        {
            using (var bytes = new MemoryStream())
            using (var w = new BinaryWriter(bytes))
            {
                w.Write(Version);
                w.Write(BotLevel);
                w.Write(Xp);
                Coins.Write(w);
                GameSave.Write(w, Game);
                w.Flush();
                PlayerPrefs.SetString(Key, Convert.ToBase64String(bytes.ToArray()));
            }
        }

        // Null if there isn't one, or it can't be read (it's then thrown away).
        public static SavedMatch Load()
        {
            string text = PlayerPrefs.GetString(Key, "");
            if (text.Length == 0) return null;
            try
            {
                using (var r = new BinaryReader(new MemoryStream(Convert.FromBase64String(text))))
                {
                    if (r.ReadInt32() != Version) throw new InvalidDataException("another version");
                    return new SavedMatch { BotLevel = Mathf.Clamp(r.ReadInt32(), 0, 2), Xp = r.ReadInt32(), Coins = PlayCoins.Read(r), Game = GameSave.Read(r, Environment.TickCount) };
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Palace] the saved game couldn't be read: " + e.Message);
                Clear();
                return null;
            }
        }
    }
}
