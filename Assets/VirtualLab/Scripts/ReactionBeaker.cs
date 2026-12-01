using System;
using UnityEngine;

namespace VirtualLab
{
    /// <summary>
    /// Disappearing cross: sodium thiosulphate + hydrochloric acid.
    /// The liquid turns milky (sulphur) until the cross under the beaker can no longer be seen.
    /// </summary>
    public class ReactionBeaker : MonoBehaviour
    {
        [Header("Parts")]
        public Renderer liquid;
        public float beakerInnerRadius = 0.032f; // metres

        [Header("Solution (cm3 = mL)")]
        [Min(0)] public float thiosulphateVolume = 25f;
        [Min(0)] public float waterVolume = 25f;
        [Min(0)] public float acidVolume = 5f;
        [Min(0.001f)] public float thiosulphateMolarity = 0.15f;
        public float temperatureC = 25f;

        [Header("Results")]
        public float concentrationAfterDilution;
        public float reactionTimeSeconds;
        [Range(0, 1)] public float cloudiness;

        public bool IsRunning { get; private set; }
        public float Elapsed { get; private set; }

        /// <summary>Fires with the reaction time in seconds when the cross disappears.</summary>
        public event Action<float> CrossDisappeared;

        static readonly Color ClearColor = new Color(0.80f, 0.90f, 0.95f, 0.25f);
        static readonly Color MilkyColor = new Color(0.93f, 0.89f, 0.62f, 1.0f);

        Material liquidMaterial;

        void Start()
        {
            if (liquid != null) liquidMaterial = liquid.material;
            UpdateLiquidLevel();
            UpdateLook();
        }

        public float TotalVolume => thiosulphateVolume + waterVolume + acidVolume;

        public bool StartReaction()
        {
            ResetReaction();
            if (thiosulphateVolume <= 0f || acidVolume <= 0f || TotalVolume <= 0f)
            {
                Debug.LogWarning("Reaction needs some thiosulphate and some acid.");
                return false;
            }

            // Dilution spreads the thiosulphate across the whole mixture.
            concentrationAfterDilution = thiosulphateMolarity * (thiosulphateVolume / TotalVolume);

            // Rate roughly doubles for every 10 degC rise; time is inversely proportional to concentration.
            float temperatureFactor = Mathf.Pow(2f, -(temperatureC - 25f) / 10f);
            reactionTimeSeconds = 60f * (0.15f / concentrationAfterDilution) * temperatureFactor;

            UpdateLiquidLevel();
            IsRunning = true;
            return true;
        }

        public void ResetReaction()
        {
            IsRunning = false;
            Elapsed = 0f;
            cloudiness = 0f;
            concentrationAfterDilution = 0f;
            reactionTimeSeconds = 0f;
            UpdateLiquidLevel();
            UpdateLook();
        }

        void Update()
        {
            if (!IsRunning) return;

            Elapsed += Time.deltaTime;
            // Sulphur builds up slowly at first, then quickly: ease-in curve.
            float t = Mathf.Clamp01(Elapsed / reactionTimeSeconds);
            cloudiness = t * t;
            UpdateLook();

            if (t >= 1f)
            {
                IsRunning = false;
                CrossDisappeared?.Invoke(Elapsed);
            }
        }

        public void UpdateLiquidLevel()
        {
            if (liquid == null) return;
            float area = Mathf.PI * beakerInnerRadius * beakerInnerRadius; // m2
            float height = Mathf.Max(0.002f, TotalVolume * 1e-6f / area);  // cm3 to m3
            var t = liquid.transform;
            t.localScale = new Vector3(beakerInnerRadius * 2f, height * 0.5f, beakerInnerRadius * 2f);
            t.localPosition = new Vector3(0f, 0.003f + height * 0.5f, 0f);
        }

        void UpdateLook()
        {
            if (liquidMaterial == null) return;
            liquidMaterial.SetColor("_BaseColor", Color.Lerp(ClearColor, MilkyColor, cloudiness));
            liquidMaterial.SetFloat("_Smoothness", Mathf.Lerp(0.95f, 0.2f, cloudiness));
        }
    }
}
