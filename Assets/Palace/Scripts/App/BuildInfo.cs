using UnityEngine;

namespace Palace
{
    // Which build this is, e.g. "Version 1.0.0 (5)": the number the stores show (PalaceBuildStamp writes it into each phone build).
    public static class BuildInfo
    {
        private static string label;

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
