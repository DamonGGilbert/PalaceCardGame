#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Palace.EditorTools
{
    // Android builds: refuses permissions Shedhead has no use for, in case a package adds one by itself now or in an update.
    public sealed class PalaceAndroidPermissions : IPostGenerateGradleAndroidProject
    {
        private const string Android = "http://schemas.android.com/apk/res/android", Tools = "http://schemas.android.com/tools";

        private static readonly string[] Never =
        {
            // The advertising ID and Android's ad services.
            "com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID",
            "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
            "android.permission.ACCESS_ADSERVICES_TOPICS",
            "android.permission.ACCESS_ADSERVICES_CUSTOM_AUDIENCE",
            // The player and what's on their phone.
            "android.permission.ACCESS_FINE_LOCATION",
            "android.permission.ACCESS_COARSE_LOCATION",
            "android.permission.READ_PHONE_STATE",
            "android.permission.READ_CONTACTS",
            "android.permission.GET_ACCOUNTS",
            "android.permission.CAMERA",
            "android.permission.RECORD_AUDIO",
            "android.permission.QUERY_ALL_PACKAGES",
            "android.permission.READ_EXTERNAL_STORAGE",
            "android.permission.WRITE_EXTERNAL_STORAGE"
        };

        public int callbackOrder => 60;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // The launcher's manifest has the last word over every library's.
            string file = Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml");
            var doc = new XmlDocument();
            doc.Load(file);
            foreach (string permission in Never)
            {
                XmlElement refuse = doc.CreateElement("uses-permission");
                refuse.SetAttribute("name", Android, permission);
                refuse.SetAttribute("node", Tools, "remove");
                doc.DocumentElement.AppendChild(refuse);
            }
            doc.Save(file);
            Debug.Log("[Palace] privacy: " + Never.Length + " permissions refused");
        }
    }
}
#endif
