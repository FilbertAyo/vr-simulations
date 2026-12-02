using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Adilisha.Shared.Navigation;

namespace Adilisha.Sim.ChemicalKinetics
{
    public sealed class ChemicalKineticsController : MonoBehaviour
    {
        public FieldReactionBeaker beaker;
        public Camera experimentCamera;
        public TextMesh timerDisplay;
        public float totalThioPlusWater = 50f;

        public struct Trial
        {
            public int number;
            public float thiosulphate;
            public float water;
            public float acid;
            public float temperature;
            public float concentration;
            public float time;
            public float rate;
        }

        static readonly float[] Speeds = { 1f, 5f, 10f };
        readonly List<Trial> trials = new List<Trial>();
        Vector2 resultsScroll;
        int speedIndex;
        string copiedNote = "";
        GUIStyle title;
        GUIStyle small;
        GUIStyle mono;

        void Start()
        {
            if (beaker != null) beaker.CrossDisappeared += RecordTrial;
        }

        void OnDestroy()
        {
            if (beaker != null) beaker.CrossDisappeared -= RecordTrial;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (timerDisplay != null && beaker != null)
            {
                int minutes = Mathf.FloorToInt(beaker.Elapsed / 60f);
                float seconds = beaker.Elapsed - minutes * 60f;
                timerDisplay.text = $"{minutes:00}:{seconds:00.0}";
            }

            if (experimentCamera != null && Screen.width > 0)
            {
                float panelWidth = Mathf.Min(410f, Screen.width * 0.45f);
                experimentCamera.rect = new Rect(panelWidth / Screen.width, 0f,
                    1f - panelWidth / Screen.width, 1f);
            }
        }

        void RecordTrial(float time)
        {
            trials.Add(new Trial
            {
                number = trials.Count + 1,
                thiosulphate = beaker.thiosulphateVolume,
                water = beaker.waterVolume,
                acid = beaker.acidVolume,
                temperature = beaker.temperatureC,
                concentration = beaker.concentrationAfterDilution,
                time = time,
                rate = time > 0f ? 1f / time : 0f
            });
        }

        void OnGUI()
        {
            EnsureStyles();
            if (beaker == null) return;

            float panelWidth = Mathf.Min(410f, Screen.width * 0.45f);
            GUILayout.BeginArea(new Rect(10f, 10f, panelWidth - 20f, Screen.height - 20f), GUI.skin.box);
            GUILayout.Label("Adilisha STEM Lab", title);
            GUILayout.Label("Chemical kinetics: disappearing cross", title);
            GUILayout.Label("Explore how concentration and temperature affect reaction rate.", small);
            GUILayout.Space(8f);

            bool locked = beaker.IsRunning;
            GUI.enabled = !locked;
            GUILayout.Label($"Sodium thiosulphate (0.15 M): {beaker.thiosulphateVolume:0} cm³");
            float thio = Mathf.Round(GUILayout.HorizontalSlider(beaker.thiosulphateVolume, 10f, totalThioPlusWater) / 5f) * 5f;
            GUILayout.Label($"Water: {beaker.waterVolume:0} cm³    Hydrochloric acid (2 M): {beaker.acidVolume:0} cm³");
            GUILayout.Label($"Temperature: {beaker.temperatureC:0} °C");
            float temperature = Mathf.Round(GUILayout.HorizontalSlider(beaker.temperatureC, 15f, 60f) / 5f) * 5f;

            if (!locked && (!Mathf.Approximately(thio, beaker.thiosulphateVolume) ||
                            !Mathf.Approximately(temperature, beaker.temperatureC)))
            {
                beaker.thiosulphateVolume = thio;
                beaker.waterVolume = totalThioPlusWater - thio;
                beaker.temperatureC = temperature;
                beaker.UpdateLiquidLevel();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Start reaction", GUILayout.Height(32f)))
                beaker.StartReaction();
            GUI.enabled = true;
            if (GUILayout.Button("Reset", GUILayout.Height(32f)))
            {
                beaker.ResetReaction();
                if (timerDisplay != null) timerDisplay.text = "00:00.0";
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Simulation speed:", GUILayout.Width(135f));
            for (int i = 0; i < Speeds.Length; i++)
                if (GUILayout.Toggle(speedIndex == i, $"{Speeds[i]:0}x", GUI.skin.button) && speedIndex != i)
                    speedIndex = i;
            Time.timeScale = Speeds[speedIndex];
            GUILayout.EndHorizontal();

            string status = beaker.IsRunning
                ? $"Reacting... {beaker.cloudiness * 100f:0}% cloudy"
                : (beaker.cloudiness >= 1f ? "Cross disappeared. Trial recorded." : "Ready.");
            GUILayout.Label(status, small);
            GUILayout.Space(6f);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Results", title);
            if (GUILayout.Button("Clear", GUILayout.Width(65f))) trials.Clear();
            if (GUILayout.Button("Copy table", GUILayout.Width(95f))) CopyTrials();
            GUILayout.EndHorizontal();
            GUILayout.Label("No.  Thio  Water  Temp  Conc.   Time    Rate (1/t)", mono);

            resultsScroll = GUILayout.BeginScrollView(resultsScroll, GUILayout.Height(Mathf.Min(180f, Screen.height * 0.25f)));
            foreach (var trial in trials)
                GUILayout.Label($"{trial.number,2} {trial.thiosulphate,5:0} {trial.water,5:0} {trial.temperature,5:0} {trial.concentration,6:0.000} {trial.time,6:0.0} {trial.rate,8:0.0000}", mono);
            GUILayout.EndScrollView();

            if (copiedNote.Length > 0) GUILayout.Label(copiedNote, small);
            if (GUILayout.Button("Return to lab")) ExperimentLauncher.ReturnToLab();
            GUILayout.FlexibleSpace();
            GUILayout.Label("Observe through the beaker as the cross disappears.", small);
            GUILayout.EndArea();
        }

        void EnsureStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, wordWrap = true };
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            mono = new GUIStyle(GUI.skin.label) { fontSize = 12, font = Font.CreateDynamicFontFromOSFont("Consolas", 12) };
        }

        void CopyTrials()
        {
            var table = new StringBuilder("Trial\tThiosulphate (cm3)\tWater (cm3)\tAcid (cm3)\tTemperature (C)\tConcentration (M)\tTime (s)\tRate (s-1)\n");
            foreach (var trial in trials)
                table.AppendLine($"{trial.number}\t{trial.thiosulphate:0}\t{trial.water:0}\t{trial.acid:0}\t{trial.temperature:0}\t{trial.concentration:0.000}\t{trial.time:0.0}\t{trial.rate:0.0000}");
            GUIUtility.systemCopyBuffer = table.ToString();
            copiedNote = "Results copied. Paste into a spreadsheet.";
        }
    }
}
