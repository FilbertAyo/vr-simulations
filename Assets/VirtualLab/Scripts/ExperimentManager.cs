using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace VirtualLab
{
    /// <summary>
    /// Control panel for the simulations.
    /// Tab 1: series circuit (battery voltage, resistor, switch, meter readings, readings table).
    /// Tab 2: disappearing cross (thiosulphate volume, temperature, trials, results table, rate graph).
    /// </summary>
    public class ExperimentManager : MonoBehaviour
    {
        public CircuitSimulation circuit;
        public ReactionBeaker beaker;
        public Stopwatch stopwatch;
        public LabCameraController cameraController;
        public Transform circuitView;
        public Transform crossView;

        [Header("Disappearing cross")]
        public float totalThioPlusWater = 50f;

        enum Tab { Circuit, Cross }
        Tab tab = Tab.Cross;

        // ---------- data ----------
        public struct CircuitReading { public float v, r, i, vr, vled, p; }
        public struct Trial { public int number; public float thio, water, acid, tempC, conc, time, rate; }

        public readonly List<CircuitReading> circuitReadings = new List<CircuitReading>();
        public readonly List<Trial> trials = new List<Trial>();

        static readonly float[] Resistors = { 100f, 220f, 330f, 470f, 1000f };
        static readonly string[] ResistorNames = { "100 \u03A9", "220 \u03A9", "330 \u03A9", "470 \u03A9", "1 k\u03A9" };
        static readonly float[] Speeds = { 1f, 5f, 10f };

        int resistorIndex = 2;
        int speedIndex;
        Vector2 scroll;
        string copiedNote = "";
        GUIStyle title, small, mono, warn;

        void Start()
        {
            if (beaker != null) beaker.CrossDisappeared += RecordTrial;
            SelectTab(tab);
        }

        void Update()
        {
            // keep the apparatus in the free space to the right of the control panel
            var cam = cameraController != null ? cameraController.GetComponent<Camera>() : null;
            if (cam != null && Screen.width > 0)
            {
                float left = Mathf.Clamp01(440f / Screen.width);
                cam.rect = new Rect(left, 0f, 1f - left, 1f);
            }
        }

        void OnDestroy()
        {
            if (beaker != null) beaker.CrossDisappeared -= RecordTrial;
            Time.timeScale = 1f;
        }

        void SelectTab(Tab t)
        {
            tab = t;
            if (cameraController == null) return;
            if (t == Tab.Circuit) cameraController.SetFocus(circuitView, 0.55f, 50f);
            else cameraController.SetFocus(crossView, 0.40f, 30f);
        }

        // ---------- disappearing cross ----------

        void StartTrial()
        {
            stopwatch?.StartWatch();
            if (!beaker.StartReaction()) stopwatch?.StopWatch();
        }

        void ResetTrial()
        {
            beaker.ResetReaction();
            stopwatch?.ResetWatch();
        }

        void RecordTrial(float time)
        {
            stopwatch?.StopWatch();
            trials.Add(new Trial
            {
                number = trials.Count + 1,
                thio = beaker.thiosulphateVolume,
                water = beaker.waterVolume,
                acid = beaker.acidVolume,
                tempC = beaker.temperatureC,
                conc = beaker.concentrationAfterDilution,
                time = time,
                rate = time > 0f ? 1f / time : 0f
            });
        }

        // ---------- GUI ----------

        void Styles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            mono = new GUIStyle(GUI.skin.label) { fontSize = 13, font = Font.CreateDynamicFontFromOSFont("Consolas", 13) };
            warn = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = true };
            warn.normal.textColor = new Color(1f, 0.45f, 0.35f);
        }

        void OnGUI()
        {
            Styles();
            GUI.skin.label.fontSize = 14;
            GUI.skin.button.fontSize = 14;

            GUILayout.BeginArea(new Rect(10, 10, 420, Screen.height - 20), GUI.skin.box);
            GUILayout.Label("Virtual Science Lab", title);

            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(tab == Tab.Circuit, "Electric circuit", GUI.skin.button, GUILayout.Height(30)) && tab != Tab.Circuit) SelectTab(Tab.Circuit);
            if (GUILayout.Toggle(tab == Tab.Cross, "Rate of reaction", GUI.skin.button, GUILayout.Height(30)) && tab != Tab.Cross) SelectTab(Tab.Cross);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            if (tab == Tab.Circuit) CircuitPanel();
            else CrossPanel();

            GUILayout.FlexibleSpace();
            GUILayout.Label("View: hold right mouse button and drag to rotate, scroll to zoom.", small);
            GUILayout.EndArea();
        }

        void CircuitPanel()
        {
            if (circuit == null) return;
            GUILayout.Label("Series circuit: battery, switch, resistor and LED.", small);

            GUILayout.Label($"Battery voltage: {circuit.batteryVoltage:0.0} V");
            float v = Mathf.Round(GUILayout.HorizontalSlider(circuit.batteryVoltage, 0f, 12f) * 2f) / 2f;

            GUILayout.Label("Resistor:");
            int r = GUILayout.Toolbar(resistorIndex, ResistorNames);

            if (!Mathf.Approximately(v, circuit.batteryVoltage) || r != resistorIndex)
            {
                resistorIndex = r;
                circuit.SetValues(v, Resistors[r]);
            }

            if (GUILayout.Button(circuit.IsClosed ? "Open switch" : "Close switch", GUILayout.Height(30)))
                circuit.SetClosed(!circuit.IsClosed);

            GUILayout.Space(4);
            GUILayout.Label("Meter readings", title);
            GUILayout.Label($"Current (I): {circuit.Current * 1000f:0.0} mA");
            GUILayout.Label($"Voltage across resistor: {circuit.ResistorVoltage:0.00} V");
            GUILayout.Label($"Voltage across LED: {circuit.LedVoltage:0.00} V");
            GUILayout.Label($"Power in resistor: {circuit.ResistorPower * 1000f:0} mW    in LED: {circuit.LedPower * 1000f:0} mW");

            if (circuit.IsClosed && circuit.Current <= 0f)
                GUILayout.Label($"The battery voltage is below the LED's {circuit.ledForwardVoltage:0.0} V, so no current flows.", warn);
            if (circuit.LedOverloaded)
                GUILayout.Label("Warning: current is above 30 mA. A real LED would burn out. Use a bigger resistor.", warn);

            GUILayout.Label("I = (V \u2212 V_LED) / R", small);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Record reading") && circuit.IsClosed)
            {
                circuitReadings.Add(new CircuitReading
                {
                    v = circuit.batteryVoltage, r = circuit.resistanceOhms, i = circuit.Current,
                    vr = circuit.ResistorVoltage, vled = circuit.LedVoltage, p = circuit.LedPower
                });
            }
            if (GUILayout.Button("Clear")) circuitReadings.Clear();
            if (GUILayout.Button("Copy table")) CopyCircuit();
            GUILayout.EndHorizontal();

            GUILayout.Label(" V (V)   R (\u03A9)   I (mA)   V_R (V)   V_LED (V)", mono);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(140));
            foreach (var c in circuitReadings)
                GUILayout.Label($"{c.v,6:0.0} {c.r,7:0} {c.i * 1000f,8:0.0} {c.vr,9:0.00} {c.vled,10:0.00}", mono);
            GUILayout.EndScrollView();

            if (circuitReadings.Count >= 2)
                Graph("Current (mA) vs battery voltage (V)", circuitReadings.ConvertAll(c => new Vector2(c.v, c.i * 1000f)));
            if (copiedNote.Length > 0) GUILayout.Label(copiedNote, small);
        }

        void CrossPanel()
        {
            if (beaker == null) return;
            GUILayout.Label("Na\u2082S\u2082O\u2083 + 2HCl \u2192 2NaCl + S + SO\u2082 + H\u2082O\nTime how long the cross takes to disappear.", small);

            bool locked = beaker.IsRunning;
            GUI.enabled = !locked;

            GUILayout.Label($"Sodium thiosulphate (0.15 M): {beaker.thiosulphateVolume:0} cm\u00B3     Water: {beaker.waterVolume:0} cm\u00B3");
            float thio = Mathf.Round(GUILayout.HorizontalSlider(beaker.thiosulphateVolume, 10f, totalThioPlusWater) / 5f) * 5f;
            GUILayout.Label($"Hydrochloric acid (2 M): {beaker.acidVolume:0} cm\u00B3");
            GUILayout.Label($"Temperature: {beaker.temperatureC:0} \u00B0C");
            float temp = Mathf.Round(GUILayout.HorizontalSlider(beaker.temperatureC, 15f, 60f) / 5f) * 5f;

            if (!locked && (!Mathf.Approximately(thio, beaker.thiosulphateVolume) || !Mathf.Approximately(temp, beaker.temperatureC)))
            {
                beaker.thiosulphateVolume = thio;
                beaker.waterVolume = totalThioPlusWater - thio;
                beaker.temperatureC = temp;
                beaker.UpdateLiquidLevel();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Start", GUILayout.Height(30))) StartTrial();
            GUI.enabled = true;
            if (GUILayout.Button("Reset", GUILayout.Height(30))) ResetTrial();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Simulation speed:", GUILayout.Width(130));
            for (int i = 0; i < Speeds.Length; i++)
                if (GUILayout.Toggle(speedIndex == i, $"{Speeds[i]:0}x", GUI.skin.button) && speedIndex != i) speedIndex = i;
            Time.timeScale = Speeds[speedIndex];
            GUILayout.EndHorizontal();

            string status = beaker.IsRunning
                ? $"Reacting... cloudiness {beaker.cloudiness * 100f:0}%   ({beaker.Elapsed:0.0} s)"
                : (beaker.cloudiness >= 1f ? "The cross has disappeared. Result recorded." : "Ready.");
            GUILayout.Label(status);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Results", title);
            if (GUILayout.Button("Clear", GUILayout.Width(70))) trials.Clear();
            if (GUILayout.Button("Copy table", GUILayout.Width(100))) CopyTrials();
            GUILayout.EndHorizontal();

            GUILayout.Label("No. Thio Water  T(\u00B0C)  Conc(M)  Time(s)  1/t(s\u207B\u00B9)", mono);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(130));
            foreach (var t in trials)
                GUILayout.Label($"{t.number,3} {t.thio,4:0} {t.water,5:0} {t.tempC,6:0} {t.conc,8:0.000} {t.time,8:0.0} {t.rate,9:0.0000}", mono);
            GUILayout.EndScrollView();

            if (trials.Count >= 2)
                Graph("Rate (1/t) vs concentration (M)", trials.ConvertAll(t => new Vector2(t.conc, t.rate)));
            if (copiedNote.Length > 0) GUILayout.Label(copiedNote, small);
        }

        // ---------- simple scatter graph ----------

        void Graph(string label, List<Vector2> pts)
        {
            GUILayout.Label(label, small);
            Rect area = GUILayoutUtility.GetRect(400, 150);
            GUI.Box(area, GUIContent.none);

            float maxX = 0f, maxY = 0f;
            foreach (var p in pts) { maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
            if (maxX <= 0f || maxY <= 0f) return;
            maxX *= 1.1f; maxY *= 1.1f;

            Rect plot = new Rect(area.x + 40, area.y + 8, area.width - 52, area.height - 30);
            var tex = Texture2D.whiteTexture;
            var old = GUI.color;

            GUI.color = new Color(1, 1, 1, 0.6f);
            GUI.DrawTexture(new Rect(plot.x, plot.yMax, plot.width, 1), tex);
            GUI.DrawTexture(new Rect(plot.x, plot.y, 1, plot.height), tex);
            GUI.color = old;
            GUI.Label(new Rect(area.x + 2, plot.y - 4, 40, 18), maxY.ToString("0.###"), small);
            GUI.Label(new Rect(area.x + 18, plot.yMax - 10, 20, 18), "0", small);
            GUI.Label(new Rect(plot.xMax - 40, plot.yMax + 2, 50, 18), maxX.ToString("0.###"), small);

            GUI.color = new Color(0.3f, 0.8f, 1f);
            foreach (var p in pts)
            {
                float x = plot.x + p.x / maxX * plot.width;
                float y = plot.yMax - p.y / maxY * plot.height;
                GUI.DrawTexture(new Rect(x - 3, y - 3, 6, 6), tex);
            }
            GUI.color = old;
        }

        // ---------- copy results (paste into Excel or Word) ----------

        void CopyTrials()
        {
            var sb = new StringBuilder("Trial\tThiosulphate (cm3)\tWater (cm3)\tAcid (cm3)\tTemperature (C)\tConcentration (M)\tTime (s)\t1/t (s-1)\n");
            foreach (var t in trials)
                sb.AppendLine($"{t.number}\t{t.thio:0}\t{t.water:0}\t{t.acid:0}\t{t.tempC:0}\t{t.conc:0.000}\t{t.time:0.0}\t{t.rate:0.0000}");
            GUIUtility.systemCopyBuffer = sb.ToString();
            copiedNote = "Table copied. Paste it into Excel or Word.";
        }

        void CopyCircuit()
        {
            var sb = new StringBuilder("Battery (V)\tResistor (ohm)\tCurrent (mA)\tV resistor (V)\tV LED (V)\n");
            foreach (var c in circuitReadings)
                sb.AppendLine($"{c.v:0.0}\t{c.r:0}\t{c.i * 1000f:0.0}\t{c.vr:0.00}\t{c.vled:0.00}");
            GUIUtility.systemCopyBuffer = sb.ToString();
            copiedNote = "Table copied. Paste it into Excel or Word.";
        }
    }
}
