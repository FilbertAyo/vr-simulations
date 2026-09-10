using UnityEngine;
using Adilisha.Shared.Bridge;

namespace Adilisha.Shared.Navigation
{
    /// <summary>
    /// Thin convenience wrapper used by lab stations and experiment
    /// "back to lab" buttons. Keeps callers off the low-level bridge
    /// so we can swap the transport later without touching game code.
    /// </summary>
    public static class ExperimentLauncher
    {
        public static void Open(string slug)
        {
            if (!ExperimentRegistry.IsValidSlug(slug))
            {
                Debug.LogWarning($"[ExperimentLauncher] Ignored invalid slug '{slug}'.");
                return;
            }

            LaravelBridge.OpenExperiment(slug);
        }

        public static void ReturnToLab()
        {
            LaravelBridge.ReturnToLab();
        }
    }
}
