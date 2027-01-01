using System.Text.RegularExpressions;

namespace Palace
{
    // Tidying Crew text, kept apart from Unity so the rules tests can use it.
    public static partial class Crew
    {
        public const int NameMax = 18, TagMin = 2, TagMax = 4;

        // A tag tidied up: capital letters and numbers only, at most 4.
        public static string CleanTag(string tag)
        {
            string t = Regex.Replace((tag ?? "").ToUpperInvariant(), "[^A-Z0-9]", "");
            return t.Length > TagMax ? t.Substring(0, TagMax) : t;
        }

        // A Crew id from another phone, or nothing if it isn't one.
        public static string CleanId(string id) => Regex.IsMatch(id ?? "", "^[A-Z0-9]{6}$") ? id : "";

        public static string CleanName(string name)
        {
            string n = Regex.Replace((name ?? "").Trim(), @"\s+", " ");
            return n.Length > NameMax ? n.Substring(0, NameMax).Trim() : n;
        }
    }
}
