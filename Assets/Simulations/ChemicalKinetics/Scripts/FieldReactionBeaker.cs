using System;
using UnityEngine;

namespace Adilisha.Sim.ChemicalKinetics
{
    public sealed class FieldReactionBeaker : MonoBehaviour
    {
        public Renderer liquid;
        public float beakerInnerRadius = 0.032f;
        public float thiosulphateVolume = 25f;
        public float waterVolume = 25f;
        public float acidVolume = 5f;
        public float thiosulphateMolarity = 0.15f;
        public float temperatureC = 25f;

        public float concentrationAfterDilution { get; private set; }
        public float reactionTimeSeconds { get; private set; }
        public float cloudiness { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsRunning { get; private set; }

        public event Action<float> CrossDisappeared;

        static readonly Color ClearColor = new Color(0.8f, 0.9f, 0.95f, 0.22f);
        static readonly Color MilkyColor = new Color(0.93f, 0.89f, 0.62f, 0.96f);

        Material liquidMaterial;

        void Start()
        {
            if (liquid != null) liquidMaterial = liquid.material;
            ResetReaction();
        }

        public bool StartReaction()
        {
            ResetReaction();
            if (thiosulphateVolume <= 0f || acidVolume <= 0f || TotalVolume <= 0f)
            {
                Debug.LogWarning("[ChemicalKinetics] Reaction needs thiosulphate and acid.");
                return false;
            }

            concentrationAfterDilution = thiosulphateMolarity * (thiosulphateVolume / TotalVolume);
            float temperatureFactor = Mathf.Pow(2f, -(temperatureC - 25f) / 10f);
            reactionTimeSeconds = 60f * (0.15f / concentrationAfterDilution) * temperatureFactor;
            IsRunning = true;
            UpdateLiquidLevel();
            return true;
        }

        public float TotalVolume => thiosulphateVolume + waterVolume + acidVolume;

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

        public void UpdateLiquidLevel()
        {
            if (liquid == null) return;

            liquid.gameObject.SetActive(TotalVolume > 0f);
            float area = Mathf.PI * beakerInnerRadius * beakerInnerRadius;
            float height = Mathf.Max(0.002f, TotalVolume * 1e-6f / area);
            liquid.transform.localScale = new Vector3(beakerInnerRadius * 2f, height * 0.5f, beakerInnerRadius * 2f);
            liquid.transform.localPosition = new Vector3(0f, 0.003f + height * 0.5f, 0f);
        }

        void Update()
        {
            if (!IsRunning) return;

            Elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(Elapsed / reactionTimeSeconds);
            cloudiness = progress * progress;
            UpdateLook();

            if (progress >= 1f)
            {
                IsRunning = false;
                CrossDisappeared?.Invoke(Elapsed);
            }
        }

        void UpdateLook()
        {
            if (liquidMaterial == null) return;
            liquidMaterial.SetColor("_BaseColor", Color.Lerp(ClearColor, MilkyColor, cloudiness));
            liquidMaterial.SetFloat("_Smoothness", Mathf.Lerp(0.95f, 0.2f, cloudiness));
        }

        void OnDestroy()
        {
            if (liquidMaterial != null) Destroy(liquidMaterial);
        }
    }
}
