using UnityEngine;

namespace VirtualLab
{
    /// <summary>Digital stopwatch shown on the bench.</summary>
    public class Stopwatch : MonoBehaviour
    {
        public TextMesh display;

        public float Elapsed { get; private set; }
        public bool IsRunning { get; private set; }

        void Start() => Refresh();

        void Update()
        {
            if (!IsRunning) return;
            Elapsed += Time.deltaTime;
            Refresh();
        }

        public void StartWatch()
        {
            Elapsed = 0f;
            IsRunning = true;
            Refresh();
        }

        public void StopWatch()
        {
            IsRunning = false;
            Refresh();
        }

        public void ResetWatch()
        {
            IsRunning = false;
            Elapsed = 0f;
            Refresh();
        }

        void Refresh()
        {
            if (display == null) return;
            int minutes = Mathf.FloorToInt(Elapsed / 60f);
            float seconds = Elapsed - minutes * 60f;
            display.text = $"{minutes:00}:{seconds:00.0}";
        }
    }
}
