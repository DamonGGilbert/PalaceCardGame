using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Lets go of the pictures loaded or painted while browsing Customise. Without this they filled the phone's memory.
    public static class DrawnArt
    {
        public static void ReleaseUnused()
        {
            ArtPainter.DropWaiting();
            var library = CosmeticLibrary.Instance;
            if (library == null) return;

            var inUse = new HashSet<Sprite>();
            foreach (var image in Resources.FindObjectsOfTypeAll<Image>())
                if (image.sprite != null) inUse.Add(image.sprite);

            foreach (CosmeticCategory category in new[] { CosmeticCategory.CardBack, CosmeticCategory.Banner, CosmeticCategory.Frame })
            {
                string worn = Cosmetics.WornId(category);
                foreach (var item in library.Items(category)) if (item.id != worn) ((PictureSkin)item).Release();
            }
            LivingPicture.ReleaseUnused();
            BurnArt.ReleaseUnused(inUse);
            foreach (var table in library.tables) if (table != Cosmetics.Table) table.Release(); // big previews of tables
        }

        public static void Destroy(Sprite sprite)
        {
            if (sprite == null) return;
            if (sprite.texture != null) Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }
    }
}
