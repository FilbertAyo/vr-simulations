using UnityEngine;

namespace Adilisha.Shared.Loading
{
    /// <summary>
    /// Minimal shared loading screen. Any experiment can drop this in
    /// as a Canvas child, then call <see cref="Hide"/> once its scene
    /// is fully ready. The <see cref="minDisplaySeconds"/> guard stops
    /// the panel from flashing when a scene loads instantly.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField, Min(0f)] private float minDisplaySeconds = 0.5f;

        private float _startTime;

        private void Awake()
        {
            _startTime = Time.unscaledTime;
            if (group != null) group.alpha = 1f;
        }

        public void Hide()
        {
            var remaining = minDisplaySeconds - (Time.unscaledTime - _startTime);
            if (remaining > 0f) Invoke(nameof(HideNow), remaining);
            else HideNow();
        }

        private void HideNow()
        {
            if (group != null) group.alpha = 0f;
            gameObject.SetActive(false);
        }
    }
}
