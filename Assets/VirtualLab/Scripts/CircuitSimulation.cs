using UnityEngine;
using UnityEngine.InputSystem;

namespace VirtualLab
{
    /// <summary>
    /// Series circuit: battery, switch, resistor and a red LED.
    /// Ohm's law with the LED's forward voltage: I = (V - Vf) / R when V > Vf, otherwise 0.
    /// The switch can be clicked in the scene or toggled from the control panel.
    /// </summary>
    public class CircuitSimulation : MonoBehaviour
    {
        [Header("Parts")]
        public Transform switchLever;
        public Collider switchCollider;
        public Renderer ledDome;
        public Light ledLight;
        public TextMesh readout;
        public TextMesh batteryLabel;

        [Header("Circuit values")]
        [Range(0f, 12f)] public float batteryVoltage = 9.0f;
        public float resistanceOhms = 330f;
        public float ledForwardVoltage = 2.0f;
        public float ledMaxCurrent = 0.030f; // 30 mA: above this a real LED is damaged

        [Header("LED look")]
        public Color ledGlowColor = new Color(1f, 0.08f, 0.04f);
        public float ledGlowAtRatedCurrent = 6f;
        public float ledLightAtRatedCurrent = 0.6f;
        public float ratedCurrent = 0.020f;

        public bool IsClosed { get; private set; }

        public float Current => IsClosed ? Mathf.Max(0f, batteryVoltage - ledForwardVoltage) / resistanceOhms : 0f;
        public float ResistorVoltage => Current * resistanceOhms;
        public float LedVoltage => IsClosed && Current > 0f ? ledForwardVoltage : (IsClosed ? batteryVoltage : 0f);
        public float LedPower => Current * ledForwardVoltage;
        public float ResistorPower => Current * Current * resistanceOhms;
        public bool LedOverloaded => Current > ledMaxCurrent;

        Material ledMaterial;

        void Start()
        {
            if (ledDome != null)
            {
                ledMaterial = ledDome.material;
                ledMaterial.EnableKeyword("_EMISSION");
            }
            Apply();
        }

        void Update()
        {
            var cam = Camera.main;
            var mouse = Mouse.current;
            if (cam == null || switchCollider == null || mouse == null) return;
            if (!mouse.leftButton.wasPressedThisFrame) return;

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (switchCollider.Raycast(ray, out _, 10f)) SetClosed(!IsClosed);
        }

        public void SetClosed(bool closed)
        {
            IsClosed = closed;
            Apply();
        }

        public void SetValues(float voltage, float resistance)
        {
            batteryVoltage = voltage;
            resistanceOhms = Mathf.Max(1f, resistance);
            Apply();
        }

        public void Apply()
        {
            if (switchLever != null)
                switchLever.localRotation = Quaternion.Euler(0f, 0f, IsClosed ? -25f : 25f);

            // brightness follows current, capped so an overloaded LED does not blind the view
            float b = Mathf.Clamp(Current / ratedCurrent, 0f, 2f);

            if (ledMaterial != null)
                ledMaterial.SetColor("_EmissionColor", ledGlowColor * ledGlowAtRatedCurrent * b);

            if (ledLight != null)
                ledLight.intensity = ledLightAtRatedCurrent * b;

            if (batteryLabel != null)
                batteryLabel.text = $"{batteryVoltage:0.#}V";

            if (readout != null)
            {
                readout.text =
                    $"Ammeter  {Current * 1000f:0.0} mA\n" +
                    $"V(resistor)  {ResistorVoltage:0.00} V\n" +
                    $"V(LED)  {LedVoltage:0.00} V";
            }
        }
    }
}
