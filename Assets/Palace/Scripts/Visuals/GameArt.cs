using UnityEngine;

namespace Palace
{
    // The small pictures used all over the game: coins, prizes and the menu's icons. Drawn in Blender (Art-Source/Blender/icons.py).
    public static class GameArt
    {
        private static Sprite Icon(int cell) => PictureSheet.Cut("Icons", cell, 4);

        public static Sprite Gift => Icon(0);
        public static Sprite Coin => Icon(1);
        public static Sprite Crown => Icon(2);
        public static Sprite ChestOpen => Icon(3);
        public static Sprite ChestShut => Icon(4);
        public static Sprite Trophy => Icon(5);
        public static Sprite CoinBag(int fill) => Icon(5 + fill); // 1 a pouch, 2 a full sack, 3 a treasure chest
        public static Sprite NoAds => Icon(9);
        public static Sprite Tasks => Icon(10);
        public static Sprite Book => Icon(11);
        public static Sprite Cog => Icon(12);
        public static Sprite Duel => Icon(13);
        public static Sprite ShopBag => Icon(14);
    }
}
