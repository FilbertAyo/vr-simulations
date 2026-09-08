using UnityEngine;
using Adilisha.Shared.Navigation;

namespace Adilisha.Lab
{
    /// <summary>
    /// A workstation inside the lab. When the player interacts with
    /// its collider, <see cref="Activate"/> opens the mapped experiment
    /// via the shared bridge. Instances live in <c>Lab.unity</c>; the
    /// prefab lives under <c>Prefabs/Stations/</c>.
    /// </summary>
    public class Station : MonoBehaviour
    {
        [SerializeField, Tooltip("kebab-case slug that identifies the experiment")]
        private string slug = "build-circuit";

        [SerializeField, Tooltip("Human-readable label shown when the player is nearby")]
        private string label = "Build a Circuit";

        public string Slug => slug;
        public string Label => label;

        public void Activate()
        {
            ExperimentLauncher.Open(slug);
        }
    }
}
