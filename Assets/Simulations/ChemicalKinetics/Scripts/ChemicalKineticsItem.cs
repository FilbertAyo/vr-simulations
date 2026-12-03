using UnityEngine;

namespace Adilisha.Sim.ChemicalKinetics
{
    public enum ChemicalKineticsEquipment
    {
        ThiosulphateBottle,
        AcidBottle,
        WaterBottle,
        MeasuringCylinder,
        ReactionBeaker,
        CrossTile,
        WaterBath,
        Thermometer,
        Stopwatch,
        Pipette,
        ConicalFlask,
        SpareBeaker,
        GlassRod,
        Balance,
        Spatula,
        TestTubeRack,
        SafetyGoggles,
        LabCoat
    }

    public sealed class ChemicalKineticsItem : MonoBehaviour
    {
        public ChemicalKineticsEquipment equipment;
        public string displayName;
        public float measuredVolumeMl;
        public float maxVolumeMl = 100f;
        public Transform liquidVisual;

        [HideInInspector] public Vector3 startPosition;
        [HideInInspector] public Quaternion startRotation;

        public void SetLiquidHeight(float volumeMl, float maxVolumeMl)
        {
            if (liquidVisual == null) return;

            float fraction = Mathf.Clamp01(volumeMl / maxVolumeMl);
            Vector3 scale = liquidVisual.localScale;
            scale.y = Mathf.Max(0.001f, fraction * 0.07f);
            liquidVisual.localScale = scale;
            liquidVisual.localPosition = new Vector3(
                liquidVisual.localPosition.x, 0.008f + scale.y, liquidVisual.localPosition.z);
            liquidVisual.gameObject.SetActive(volumeMl > 0f);
        }
    }
}
