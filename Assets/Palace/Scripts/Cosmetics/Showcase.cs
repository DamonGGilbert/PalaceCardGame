using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Palace
{
    // The favourite items you show off on your player card (up to four you own), sent to the people you play online with.
    public static class Showcase
    {
        public const int Max = 4;
        private const string SlotName = "Showcase";
        private const string Key = "palace.equip." + SlotName; // saved like an equipped item, so a cloud restore brings it back too

        private static readonly CosmeticCategory[] Categories = (CosmeticCategory[])Enum.GetValues(typeof(CosmeticCategory));

        // Something earned or bought (free items are everyone's, so there's nothing to show off).
        public static bool CanShow(CosmeticItem item) => item != null && (item.price > 0 || item.storeOnly) && Cosmetics.Owns(item);

        // Your picks that you still own, in the order you picked them.
        public static List<CosmeticItem> Mine => Parse(PlayerPrefs.GetString(Key, "")).Where(CanShow).ToList();

        // Your picks as text, for the game room.
        public static string MineText => string.Join(",", Mine.Select(i => i.id));

        public static bool Has(CosmeticItem item) => item != null && Mine.Any(i => i.id == item.id);

        // Show an item, or stop showing it. A fifth pick takes the place of the oldest one.
        public static void Toggle(CosmeticItem item)
        {
            var ids = Mine.Select(i => i.id).ToList();
            if (!ids.Remove(item.id))
            {
                if (!CanShow(item)) return;
                while (ids.Count >= Max) ids.RemoveAt(0);
                ids.Add(item.id);
            }
            PlayerPrefs.SetString(Key, string.Join(",", ids));
            PlayerPrefs.Save();
            CloudProgress.MarkLocalChange();
        }

        // The line for the cloud save ("Showcase=id,id"), or null with nothing picked yet.
        public static string CloudPair => PlayerPrefs.HasKey(Key) ? SlotName + "=" + PlayerPrefs.GetString(Key, "") : null;

        // Items from text sent by another phone: unknown ids (a newer version's items) are left out.
        public static List<CosmeticItem> Parse(string ids)
        {
            var found = new List<CosmeticItem>();
            if (string.IsNullOrEmpty(ids)) return found;
            foreach (string id in ids.Split(','))
            {
                var item = Find(id);
                if (item != null && !found.Contains(item)) found.Add(item);
                if (found.Count == Max) break;
            }
            return found;
        }

        private static CosmeticItem Find(string id)
        {
            var lib = CosmeticLibrary.Instance;
            if (lib == null) return null;
            foreach (var c in Categories)
                if (lib.Find(c, id) is CosmeticItem item) return item;
            return null;
        }

        // How many items you've collected, and how many there are (free ones not counted).
        public static int Collected => Everything.Count(Cosmetics.Owns);
        public static int Total => Everything.Count();

        private static IEnumerable<CosmeticItem> Everything
        {
            get
            {
                var lib = CosmeticLibrary.Instance;
                return lib == null ? Enumerable.Empty<CosmeticItem>() : Categories.SelectMany(c => lib.Items(c)).Where(i => i.price > 0 || i.storeOnly);
            }
        }
    }
}
