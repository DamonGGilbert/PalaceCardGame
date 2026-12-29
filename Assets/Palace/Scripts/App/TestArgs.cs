using System;

namespace Palace
{
    // The "-palace-..." switches used for testing on a PC. Phone releases ignore them, so nobody can use them to unlock things.
    public static class TestArgs
    {
#if UNITY_EDITOR || UNITY_STANDALONE || DEVELOPMENT_BUILD
        public static readonly string[] All = Environment.GetCommandLineArgs();
#else
        public static readonly string[] All = Array.Empty<string>();
#endif

        public static bool Any => Array.Exists(All, a => a.StartsWith("-palace-", StringComparison.Ordinal));

        public static bool Has(string name) => Array.IndexOf(All, name) >= 0;

        // What follows a switch, or null.
        public static string Value(string name)
        {
            int at = Array.IndexOf(All, name);
            return at >= 0 && at + 1 < All.Length ? All[at + 1] : null;
        }

        public static int Int(string name, int fallback) => int.TryParse(Value(name), out int n) ? n : fallback;
    }
}
