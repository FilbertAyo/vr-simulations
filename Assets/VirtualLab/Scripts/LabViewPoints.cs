using System;
using UnityEngine;

namespace VirtualLab
{
    /// <summary>
    /// Buttons along the top of the screen that move the camera to each area of the lab.
    /// </summary>
    public class LabViewPoints : MonoBehaviour
    {
        [Serializable]
        public class View
        {
            public string name;
            public Transform focus;
            public float distance = 3f;
            public float pitch = 25f;
            public float yaw = 0f;
        }

        public LabCameraController cameraController;
        public View[] views = Array.Empty<View>();
        public int startView = 0;
        public bool showButtons = true;

        int current = -1;
        GUIStyle button;

        void Start()
        {
            if (cameraController == null) cameraController = FindAnyObjectByType<LabCameraController>();
            Go(startView);
        }

        public void Go(int index)
        {
            if (cameraController == null || index < 0 || index >= views.Length) return;
            var v = views[index];
            cameraController.SetFocus(v.focus, v.distance, v.pitch, v.yaw);
            current = index;
        }

        void OnGUI()
        {
            if (!showButtons || views.Length == 0) return;
            if (button == null) button = new GUIStyle(GUI.skin.button) { fontSize = 14 };

            float gap = 6f, h = 32f;
            float w = Mathf.Min(150f, (Screen.width - 20f - gap * (views.Length - 1)) / views.Length);
            float total = views.Length * w + (views.Length - 1) * gap;
            float x = (Screen.width - total) * 0.5f;
            for (int i = 0; i < views.Length; i++)
            {
                bool on = GUI.Toggle(new Rect(x + i * (w + gap), 10, w, h), current == i, views[i].name, button);
                if (on && current != i) Go(i);
            }
            GUI.Label(new Rect(10, Screen.height - 28, 600, 24), "Hold right mouse button and drag to look around. Scroll to zoom.");
        }
    }
}
