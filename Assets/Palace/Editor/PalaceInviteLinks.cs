#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Palace.EditorTools
{
    // Android builds: shedhead:// links open the game (App/InviteLinks). iPhone builds get theirs in PalaceIosPlist.
    public sealed class PalaceInviteLinks : IPostGenerateGradleAndroidProject
    {
        private const string Ns = "http://schemas.android.com/apk/res/android";
        public int callbackOrder => 50;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var doc = new XmlDocument();
            doc.Load(file);
            int added = 0;
            // The screen the phone's app icon opens: give it a second filter, for the links.
            foreach (XmlElement category in doc.SelectNodes("//activity/intent-filter/category"))
            {
                if (category.GetAttribute("name", Ns) != "android.intent.category.LAUNCHER") continue;
                var filter = doc.CreateElement("intent-filter");
                void Add(string tag, string key, string value)
                {
                    var e = doc.CreateElement(tag);
                    e.SetAttribute(key, Ns, value);
                    filter.AppendChild(e);
                }
                Add("action", "name", "android.intent.action.VIEW");
                Add("category", "name", "android.intent.category.DEFAULT");
                Add("category", "name", "android.intent.category.BROWSABLE");
                Add("data", "scheme", InviteLinks.Scheme);
                category.ParentNode.ParentNode.AppendChild(filter);
                added++;
            }
            if (added > 0) doc.Save(file);
            Debug.Log("[Palace] invite links: added to " + added + " screen(s)");
        }
    }
}
#endif
