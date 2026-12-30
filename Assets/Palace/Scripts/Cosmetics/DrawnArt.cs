using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // An item whose picture is painted in code and can be thrown away and painted again.
    public interface IDrawnArt
    {
        // Throw the pictures away unless one of them is in use.
        void ReleaseArt(HashSet<Sprite> inUse);
    }

    // Frees the art painted while browsing Customise. Without this it filled the phone's memory.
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

            foreach (CosmeticCategory category in new[] { CosmeticCategory.CardBack, CosmeticCategory.Banner })
            {
                string worn = Cosmetics.WornId(category);
                foreach (var item in library.Items(category))
                    if (item.id != worn && item is IDrawnArt art) art.ReleaseArt(inUse);
            }
            foreach (var frame in library.Items(CosmeticCategory.Frame)) if (frame.id != Cosmetics.WornId(CosmeticCategory.Frame)) ((FrameSkin)frame).Release();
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
