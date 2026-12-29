using System.Collections;
using UnityEngine;

namespace Palace
{
    // One hidden object for the whole session, for coroutines that don't belong to a GameObject.
    public sealed class CoroutineHost : MonoBehaviour
    {
        private static CoroutineHost instance;

        public static Coroutine Run(IEnumerator routine)
        {
            if (instance == null) // also true after the object is destroyed (e.g. leaving play mode)
            {
                var go = new GameObject("CoroutineHost");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<CoroutineHost>();
            }
            return instance.StartCoroutine(routine);
        }
    }
}
