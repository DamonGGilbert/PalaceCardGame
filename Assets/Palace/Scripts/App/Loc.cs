using System;

namespace Palace
{
    // The words on screen. The game is in English only; everything still goes through here, so a language could be added later.
    public static class Loc
    {
        public static string T(string english) => english;

        public static string F(string format, params object[] args)
        {
            try { return string.Format(format, args); }
            catch (FormatException) { return format; }
        }

        // 1st, 2nd, 3rd...
        public static string Ordinal(int n)
        {
            int mod100 = n % 100;
            string suffix = mod100 >= 11 && mod100 <= 13 ? "th" : (n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th");
            return n + suffix;
        }
    }
}
