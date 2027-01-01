namespace Palace
{
    // Short tips, told by the character on the main menu when they're tapped. A different one to start with each day.
    public static class DailyTip
    {
        private static readonly string[] Tips =
        {
            "Save your 10s for a big pile. A 10 burns it and you go again.",
            "A 2 goes on almost anything, so keep one for when you're stuck.",
            "Play two or three of the same number together to empty your hand faster.",
            "Four of one number in a row burns the pile. Watch for a chance to finish the set!",
            "An 8 skips the next player. With only two players, you go again.",
            "A 3 copies the card under it: on an 8 it skips, on a Queen it turns play around.",
            "An Ace can be almost any number. It's your best card, so don't waste it early.",
            "Swapping before play? Put your strongest cards face up. You'll need them at the end.",
            "After a 7, you choose: the next card must be higher or lower than 7.",
            "Someone nearly out? A Queen or an 8 can stop them getting their turn.",
            "Picking up isn't always bad: a pile with 10s and Aces in it can win you the game.",
            "Play your low cards first and keep the special ones for later.",
            "Tap the pile in a game to see every card in it.",
            "Not sure what a card does? Press Help in any game."
        };

        private static int extra; // tips heard today

        public static string Text => Loc.T(Tips[(Progress.Today + extra) % Tips.Length]);
        public static void Next() => extra++;
    }
}
