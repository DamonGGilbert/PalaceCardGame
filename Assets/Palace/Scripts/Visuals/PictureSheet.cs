using System.Collections.Generic;
using UnityEngine;

namespace Palace
{
    // Faces, profile pictures and burn props, cut out of the drawn sheets in Resources/Cast.
    public static class PictureSheet
    {
        private static readonly Dictionary<(string sheet, int cell), Sprite> cut = new Dictionary<(string, int), Sprite>();

        // Cells count along the rows from the top left; across is how many there are in a row.
        public static Sprite Cut(string sheet, int cell, int across = 8)
        {
            if (cut.TryGetValue((sheet, cell), out Sprite sprite) && sprite != null) return sprite;
            var tex = Resources.Load<Texture2D>("Cast/" + sheet);
            if (tex == null) return null;
            float size = tex.width / (float)across;
            var box = new Rect(cell % across * size, tex.height - (cell / across + 1) * size, size, size);
            return cut[(sheet, cell)] = Sprite.Create(tex, box, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
