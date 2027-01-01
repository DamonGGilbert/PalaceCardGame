using UnityEngine;

namespace Palace
{
    // The small pictures used all over the game: coins and prizes. Drawn in Blender (Art-Source/Blender/icons.py).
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
        public static Sprite Duel => Icon(13);
    }

    // The main menu's own set: brass and enamel badges in four colours, so they look like they belong together (Art-Source/Blender/badges.py).
    public static class MenuArt
    {
        private static Sprite Badge(int cell) => PictureSheet.Cut("Badges", cell, 4);

        public static Sprite Gift => Badge(0);
        public static Sprite Star => Badge(1);
        public static Sprite Wheel => Badge(2);
        public static Sprite Mystery => Badge(3);
        public static Sprite Tasks => Badge(4);
        public static Sprite Friends => Badge(5);
        public static Sprite Book => Badge(6);
        public static Sprite Cog => Badge(7);
        public static Sprite Cards => Badge(8);
        public static Sprite ShopBag => Badge(9);
    }
}
