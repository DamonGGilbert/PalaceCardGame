using UnityEngine;

namespace Palace
{
    // Which build this is, e.g. "Version 1.0.0 (5)": the number the stores show (PalaceBuildStamp writes it into each phone build).
    public static class BuildInfo
    {
        private static string label;
        private static int number = -1;

        // The build number on its own (Google's version code), or 0 if this build has none.
        public static int Number
        {
            get
            {
                if (number >= 0) return number;
                var stamp = Resources.Load<TextAsset>("BuildNumber");
                return number = stamp != null && int.TryParse(stamp.text.Trim(), out int n) ? n : 0;
            }
            internal set => number = value; // testing only
        }

        public static string Label
        {
            get
            {
                if (label != null) return label;
                var stamp = Resources.Load<TextAsset>("BuildNumber");
                string number = stamp != null ? stamp.text.Trim() : "";
                return label = Loc.F("Version {0}", Application.version) + (number.Length > 0 ? " (" + number + ")" : "");
            }
        }
    }
}
