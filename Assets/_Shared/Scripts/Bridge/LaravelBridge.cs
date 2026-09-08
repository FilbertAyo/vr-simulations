using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Adilisha.Shared.Bridge
{
    /// <summary>
    /// Bridge between Unity and the hosting Laravel page.
    /// Reads the init payload from the WebGL host (query string) and posts
    /// events back to the parent frame via <c>window.postMessage</c>.
    /// In the editor and non-WebGL players this falls back to a mock context
    /// so simulations still run standalone.
    /// </summary>
    public static class LaravelBridge
    {
        [Serializable]
        public struct Context
        {
            public string userId;
            public string token;
            public string locale;
            public string returnUrl;
        }

        private static Context s_context;
        private static bool s_initialised;

        public static Context Current
        {
            get
            {
                if (!s_initialised) Init();
                return s_context;
            }
        }

        public static void Init()
        {
            if (s_initialised) return;
            s_initialised = true;

#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                var json = AdilishaBridge_ReadContext();
                if (!string.IsNullOrEmpty(json))
                {
                    s_context = JsonUtility.FromJson<Context>(json);
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LaravelBridge] Failed to read context: {e.Message}");
            }
#endif
            s_context = new Context
            {
                userId = "editor-user",
                token = "editor-token",
                locale = "en",
                returnUrl = "http://localhost:8090/",
            };
        }

        public static void SendEvent(string name, string jsonPayload = "{}")
        {
            Init();
#if UNITY_WEBGL && !UNITY_EDITOR
            AdilishaBridge_PostMessage(name, jsonPayload ?? "{}");
#else
            Debug.Log($"[LaravelBridge] event {name} {jsonPayload}");
#endif
        }

        public static void OpenExperiment(string slug)
        {
            Init();
#if UNITY_WEBGL && !UNITY_EDITOR
            AdilishaBridge_OpenExperiment(slug);
#else
            Debug.Log($"[LaravelBridge] OpenExperiment({slug})");
#endif
        }

        public static void ReturnToLab()
        {
            Init();
#if UNITY_WEBGL && !UNITY_EDITOR
            AdilishaBridge_ReturnToLab();
#else
            Debug.Log("[LaravelBridge] ReturnToLab()");
#endif
        }

        /// <summary>Editor / test helper. Ignored in a real WebGL build.</summary>
        public static void SetMockContext(Context ctx)
        {
            s_context = ctx;
            s_initialised = true;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern string AdilishaBridge_ReadContext();

        [DllImport("__Internal")]
        private static extern void AdilishaBridge_PostMessage(string name, string jsonPayload);

        [DllImport("__Internal")]
        private static extern void AdilishaBridge_OpenExperiment(string slug);

        [DllImport("__Internal")]
        private static extern void AdilishaBridge_ReturnToLab();
#endif
    }
}
