using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Adilisha.Shared.Navigation;

namespace Adilisha.Sim.ChemicalKinetics
{
    public sealed class ChemicalKineticsController : MonoBehaviour
    {
        enum Reagent
        {
            None,
            Thiosulphate,
            Water,
            Acid
        }

        struct Trial
        {
            public int number;
            public float thiosulphate;
            public float water;
            public float acid;
            public float temperature;
            public float concentration;
            public float time;
        }

        public FieldReactionBeaker beaker;
        public Camera experimentCamera;
        public TextMesh timerDisplay;

        readonly List<Trial> trials = new List<Trial>();
        readonly List<ChemicalKineticsItem> items = new List<ChemicalKineticsItem>();
        ChemicalKineticsItem crossTile;
        ChemicalKineticsItem dragging;
        ChemicalKineticsItem selectedItem;
        Collider draggingCollider;
        Plane dragPlane;
        Vector2 dragStartPointer;
        bool dragMovementStarted;
        Reagent measuredReagent;
        float measuredVolumeMl;
        string selectedDescription = "Click an apparatus to see what it is for and how it is used.";
        string status = "Place the cross tile under the beaker, then measure each reagent.";
        string lastResult = string.Empty;
        GUIStyle hintStyle;
        GUIStyle statusStyle;
        GUIStyle apparatusNameStyle;
        GUIStyle apparatusDescriptionStyle;

        void Start()
        {
            if (beaker != null) beaker.CrossDisappeared += RecordTrial;
            if (experimentCamera != null) experimentCamera.rect = new Rect(0f, 0f, 1f, 1f);

            items.AddRange(FindObjectsByType<ChemicalKineticsItem>(FindObjectsSortMode.None));
            foreach (var item in items)
            {
                item.startPosition = item.transform.position;
                item.startRotation = item.transform.rotation;
                if (item.equipment == ChemicalKineticsEquipment.CrossTile) crossTile = item;
            }

            if (items.Count == 0)
            {
                status = "This scene has no clickable apparatus. Stop Play Mode and run Adilisha > Scenes > Build Chemical Kinetics Lab.";
                Debug.LogError($"[ChemicalKinetics] {status}", this);
            }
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

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) BeginDrag(mouse.position.ReadValue());
                if (dragging != null && mouse.leftButton.isPressed) UpdateDrag(mouse.position.ReadValue());
                if (dragging != null && mouse.leftButton.wasReleasedThisFrame) EndDrag(mouse.position.ReadValue());
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.rKey.wasPressedThisFrame) ResetPractical();
            if (keyboard.cKey.wasPressedThisFrame) CopyTrials();
            if (keyboard.escapeKey.wasPressedThisFrame) ExperimentLauncher.ReturnToLab();
        }

        void BeginDrag(Vector2 pointer)
        {
            dragging = FindItemAt(pointer);
            if (dragging == null) return;

            SelectItem(dragging);
            dragStartPointer = pointer;
            dragMovementStarted = false;
            dragPlane = new Plane(Vector3.up, dragging.transform.position);
        }

        ChemicalKineticsItem FindItemAt(Vector2 pointer)
        {
            if (experimentCamera == null) return null;

            var ray = experimentCamera.ScreenPointToRay(pointer);
            var hits = Physics.RaycastAll(ray, Mathf.Infinity, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var item = hit.collider.GetComponentInParent<ChemicalKineticsItem>();
                if (item != null) return item;
            }

            return null;
        }

        void SelectItem(ChemicalKineticsItem item)
        {
            selectedItem = item;
            selectedDescription = EquipmentDescription(item.equipment);
        }

        void UpdateDrag(Vector2 pointer)
        {
            if (!dragMovementStarted)
            {
                if ((pointer - dragStartPointer).sqrMagnitude < 36f) return;
                dragMovementStarted = true;
                draggingCollider = dragging.GetComponent<Collider>();
                if (draggingCollider != null) draggingCollider.enabled = false;
            }

            MoveDraggedItem(pointer);
        }

        void MoveDraggedItem(Vector2 pointer)
        {
            var ray = experimentCamera.ScreenPointToRay(pointer);
            if (!dragPlane.Raycast(ray, out float distance)) return;

            Vector3 point = ray.GetPoint(distance);
            dragging.transform.position = new Vector3(point.x, dragging.transform.position.y, point.z);
        }

        void EndDrag(Vector2 pointer)
        {
            var source = dragging;
            if (!dragMovementStarted)
            {
                dragging = null;
                dragMovementStarted = false;
                return;
            }

            MoveDraggedItem(pointer);
            if (draggingCollider != null) draggingCollider.enabled = true;
            dragging = null;
            draggingCollider = null;
            dragMovementStarted = false;

            var target = FindDropTarget(pointer, source);
            if (target == null || source == target) return;
            HandleDrop(source, target);
            if (source.equipment == ChemicalKineticsEquipment.ThiosulphateBottle ||
                source.equipment == ChemicalKineticsEquipment.AcidBottle ||
                source.equipment == ChemicalKineticsEquipment.WaterBottle ||
                source.equipment == ChemicalKineticsEquipment.Pipette ||
                source.equipment == ChemicalKineticsEquipment.Thermometer)
            {
                source.transform.position = source.startPosition;
                source.transform.rotation = source.startRotation;
            }
            else if (source.equipment == ChemicalKineticsEquipment.MeasuringCylinder &&
                     target.equipment == ChemicalKineticsEquipment.ReactionBeaker)
            {
                source.transform.position = source.startPosition;
                source.transform.rotation = source.startRotation;
            }
        }

        ChemicalKineticsItem FindDropTarget(Vector2 pointer, ChemicalKineticsItem source)
        {
            var ray = experimentCamera.ScreenPointToRay(pointer);
            var hits = Physics.RaycastAll(ray);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var item = hit.collider.GetComponentInParent<ChemicalKineticsItem>();
                if (item != null && item != source) return item;
            }
            return null;
        }

        void HandleDrop(ChemicalKineticsItem source, ChemicalKineticsItem target)
        {
            if (beaker == null)
            {
                status = "The reaction beaker is not assigned. Rebuild the Chemical Kinetics scene.";
                return;
            }

            if (beaker.IsRunning)
            {
                status = "Wait for the reaction to finish before changing the mixture.";
                return;
            }

            if (target.equipment == ChemicalKineticsEquipment.MeasuringCylinder &&
                TryGetReagent(source.equipment, out var reagent, out float dose))
            {
                if (dose > target.maxVolumeMl)
                {
                    status = $"This cylinder holds only {target.maxVolumeMl:0} mL. Choose a larger measuring cylinder.";
                    return;
                }
                measuredReagent = reagent;
                measuredVolumeMl = dose;
                target.measuredVolumeMl = dose;
                target.SetLiquidHeight(dose, target.maxVolumeMl);
                status = $"Measured {dose:0} mL. Drag the measuring cylinder to the reaction beaker.";
                return;
            }

            if (source.equipment == ChemicalKineticsEquipment.Pipette &&
                target.equipment == ChemicalKineticsEquipment.MeasuringCylinder &&
                measuredReagent != Reagent.None && measuredVolumeMl > 0f)
            {
                measuredVolumeMl = Mathf.Max(0f, measuredVolumeMl - 1f);
                target.measuredVolumeMl = measuredVolumeMl;
                target.SetLiquidHeight(measuredVolumeMl, target.maxVolumeMl);
                status = $"Adjusted the measured dose to {measuredVolumeMl:0} mL.";
                return;
            }

            if (source.equipment == ChemicalKineticsEquipment.MeasuringCylinder &&
                target.equipment == ChemicalKineticsEquipment.ReactionBeaker)
            {
                PourMeasuredDose(source);
                return;
            }

            if (source.equipment == ChemicalKineticsEquipment.CrossTile &&
                target.equipment == ChemicalKineticsEquipment.ReactionBeaker)
            {
                source.transform.position = target.transform.position + Vector3.down * 0.003f;
                status = "Cross tile positioned beneath the beaker.";
                return;
            }

            if (source.equipment == ChemicalKineticsEquipment.ReactionBeaker &&
                target.equipment == ChemicalKineticsEquipment.CrossTile)
            {
                source.transform.position = target.transform.position;
                status = "Beaker placed over the cross tile.";
                return;
            }

            if (source.equipment == ChemicalKineticsEquipment.ReactionBeaker &&
                target.equipment == ChemicalKineticsEquipment.WaterBath)
            {
                beaker.temperatureC = 40f;
                source.transform.position = target.transform.position + Vector3.up * 0.09f;
                status = "Water bath set the reaction mixture to 40 °C. Move the beaker back over the cross.";
                return;
            }

            if (source.equipment == ChemicalKineticsEquipment.Thermometer &&
                target.equipment == ChemicalKineticsEquipment.ReactionBeaker)
            {
                status = $"Thermometer reading: {beaker.temperatureC:0} °C.";
                return;
            }

            status = "Use the measuring cylinder to transfer measured reagent into the reaction beaker.";
        }

        void PourMeasuredDose(ChemicalKineticsItem cylinder)
        {
            if (measuredReagent == Reagent.None || measuredVolumeMl <= 0f)
            {
                status = "Measure a reagent first: drag its bottle onto the measuring cylinder.";
                return;
            }

            bool addedAcid = measuredReagent == Reagent.Acid;
            switch (measuredReagent)
            {
                case Reagent.Thiosulphate:
                    beaker.thiosulphateVolume += measuredVolumeMl;
                    break;
                case Reagent.Water:
                    beaker.waterVolume += measuredVolumeMl;
                    break;
                case Reagent.Acid:
                    if (beaker.thiosulphateVolume <= 0f)
                    {
                        status = "Add sodium thiosulphate before adding hydrochloric acid.";
                        return;
                    }
                    if (crossTile == null ||
                        (crossTile.transform.position - beaker.transform.position).sqrMagnitude > 0.04f)
                    {
                        status = "Position the white tile beneath the beaker before adding hydrochloric acid.";
                        return;
                    }
                    beaker.acidVolume += measuredVolumeMl;
                    break;
            }

            beaker.UpdateLiquidLevel();
            string added = $"{measuredVolumeMl:0} mL of {ReagentName(measuredReagent)}";
            measuredReagent = Reagent.None;
            measuredVolumeMl = 0f;
            cylinder.measuredVolumeMl = 0f;
            cylinder.SetLiquidHeight(0f, cylinder.maxVolumeMl);

            if (addedAcid)
            {
                if (beaker.StartReaction())
                    status = $"Reaction started after adding {added}. Watch the cross and stopwatch.";
            }
            else
            {
                status = $"Added {added}. Measure the next solution or place the beaker in the water bath.";
            }
        }

        static bool TryGetReagent(ChemicalKineticsEquipment equipment, out Reagent reagent, out float volume)
        {
            switch (equipment)
            {
                case ChemicalKineticsEquipment.ThiosulphateBottle:
                    reagent = Reagent.Thiosulphate;
                    volume = 25f;
                    return true;
                case ChemicalKineticsEquipment.WaterBottle:
                    reagent = Reagent.Water;
                    volume = 25f;
                    return true;
                case ChemicalKineticsEquipment.AcidBottle:
                    reagent = Reagent.Acid;
                    volume = 5f;
                    return true;
                default:
                    reagent = Reagent.None;
                    volume = 0f;
                    return false;
            }
        }

        static string ReagentName(Reagent reagent)
        {
            switch (reagent)
            {
                case Reagent.Thiosulphate: return "sodium thiosulphate";
                case Reagent.Water: return "water";
                case Reagent.Acid: return "hydrochloric acid";
                default: return "solution";
            }
        }

        void RecordTrial(float time)
        {
            var trial = new Trial
            {
                number = trials.Count + 1,
                thiosulphate = beaker.thiosulphateVolume,
                water = beaker.waterVolume,
                acid = beaker.acidVolume,
                temperature = beaker.temperatureC,
                concentration = beaker.concentrationAfterDilution,
                time = time
            };
            trials.Add(trial);
            lastResult = $"Trial {trial.number}: cross disappeared in {time:0.0} s at {trial.temperature:0} °C.";
            status = lastResult;
        }

        void ResetPractical()
        {
            if (draggingCollider != null) draggingCollider.enabled = true;
            dragging = null;
            draggingCollider = null;
            dragMovementStarted = false;

            if (beaker != null)
            {
                beaker.thiosulphateVolume = 0f;
                beaker.waterVolume = 0f;
                beaker.acidVolume = 0f;
                beaker.temperatureC = 25f;
                beaker.ResetReaction();
            }

            measuredReagent = Reagent.None;
            measuredVolumeMl = 0f;
            foreach (var item in items)
            {
                if (item == null) continue;
                item.transform.position = item.startPosition;
                item.transform.rotation = item.startRotation;
                item.measuredVolumeMl = 0f;
                if (item.equipment == ChemicalKineticsEquipment.MeasuringCylinder)
                    item.SetLiquidHeight(0f, item.maxVolumeMl);
            }

            if (timerDisplay != null) timerDisplay.text = "00:00.0";
            status = "Reset. Place the cross tile under the beaker, then measure the reagents.";
        }

        void CopyTrials()
        {
            if (trials.Count == 0)
            {
                status = "No completed trials to copy yet.";
                return;
            }

            var table = new StringBuilder(
                "Trial\tThiosulphate (cm3)\tWater (cm3)\tAcid (cm3)\tTemperature (C)\tConcentration (M)\tTime (s)\tRate (s-1)\n");
            foreach (var trial in trials)
                table.AppendLine(
                    $"{trial.number}\t{trial.thiosulphate:0}\t{trial.water:0}\t{trial.acid:0}\t{trial.temperature:0}\t{trial.concentration:0.000}\t{trial.time:0.0}\t{1f / trial.time:0.0000}");
            GUIUtility.systemCopyBuffer = table.ToString();
            status = "Trial results copied. Paste into a spreadsheet.";
        }

        void OnGUI()
        {
            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true
                };
                hintStyle.normal.textColor = Color.white;
                statusStyle = new GUIStyle(hintStyle) { fontStyle = FontStyle.Normal, fontSize = 13 };
                apparatusNameStyle = new GUIStyle(hintStyle) { fontSize = 22 };
                apparatusDescriptionStyle = new GUIStyle(statusStyle)
                {
                    fontSize = 17,
                    wordWrap = true
                };
            }

            Rect infoPanel = new Rect(12f, 38f, Mathf.Min(620f, Screen.width - 24f), 118f);
            Event currentEvent = Event.current;
            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0)
            {
                Vector2 guiPointer = currentEvent.mousePosition;
                if (!infoPanel.Contains(guiPointer))
                {
                    Vector2 screenPointer = new Vector2(guiPointer.x, Screen.height - guiPointer.y);
                    var item = FindItemAt(screenPointer);
                    if (item != null) SelectItem(item);
                }
            }

            GUI.Label(new Rect(12f, 10f, Mathf.Min(900f, Screen.width - 24f), 24f),
                "Adilisha STEM Lab  |  Chemical kinetics: disappearing cross", hintStyle);
            Color previousGuiColor = GUI.color;
            GUI.color = new Color(0.03f, 0.06f, 0.09f, 0.92f);
            GUI.Box(infoPanel, GUIContent.none);
            GUI.color = previousGuiColor;
            string apparatusName = selectedItem != null
                ? selectedItem.displayName
                : "Apparatus information";
            GUI.Label(new Rect(24f, 47f, infoPanel.width - 24f, 30f),
                apparatusName, apparatusNameStyle);
            GUI.Label(new Rect(24f, 80f, infoPanel.width - 24f, 68f),
                selectedDescription, apparatusDescriptionStyle);
            GUI.Label(new Rect(12f, 164f, Mathf.Min(1050f, Screen.width - 24f), 40f),
                $"{status}   |   Drag with left mouse  |  R reset  |  C copy  |  Esc return",
                statusStyle);
            if (!string.IsNullOrEmpty(lastResult))
                GUI.Label(new Rect(12f, Screen.height - 32f, Mathf.Min(900f, Screen.width - 24f), 24f),
                    lastResult, statusStyle);
        }

        static string EquipmentDescription(ChemicalKineticsEquipment equipment)
        {
            switch (equipment)
            {
                case ChemicalKineticsEquipment.ThiosulphateBottle:
                    return "Contains sodium thiosulphate solution; measure 25 mL for the reaction.";
                case ChemicalKineticsEquipment.AcidBottle:
                    return "Contains hydrochloric acid; add 5 mL last to start the reaction and timer.";
                case ChemicalKineticsEquipment.WaterBottle:
                    return "Contains distilled water; measure 25 mL to dilute the thiosulphate.";
                case ChemicalKineticsEquipment.MeasuringCylinder:
                    return "Measures liquid volume. Pour a measured solution into the reaction beaker.";
                case ChemicalKineticsEquipment.ReactionBeaker:
                    return "Holds the reacting solutions. Place it over the cross tile before adding acid.";
                case ChemicalKineticsEquipment.CrossTile:
                    return "Provides the visible endpoint: time how long the cross remains visible through the mixture.";
                case ChemicalKineticsEquipment.WaterBath:
                    return "Warms the reaction mixture so you can investigate the effect of temperature.";
                case ChemicalKineticsEquipment.Thermometer:
                    return "Drag it onto the reaction beaker to read the mixture temperature in °C; use this when comparing trials at different temperatures.";
                case ChemicalKineticsEquipment.Stopwatch:
                    return "Displays elapsed reaction time; timing begins when hydrochloric acid is added.";
                case ChemicalKineticsEquipment.Pipette:
                    return "Adjusts a measured cylinder dose in 1 mL steps.";
                case ChemicalKineticsEquipment.ConicalFlask:
                    return "Holds liquids for mixing or swirling with less risk of splashing.";
                case ChemicalKineticsEquipment.SpareBeaker:
                    return "A spare container for holding or transferring liquids.";
                case ChemicalKineticsEquipment.GlassRod:
                    return "Stirs liquids to help mix them evenly.";
                case ChemicalKineticsEquipment.Balance:
                    return "Measures the mass of solid chemicals.";
                case ChemicalKineticsEquipment.Spatula:
                    return "Transfers small quantities of solid chemicals.";
                case ChemicalKineticsEquipment.TestTubeRack:
                    return "Keeps test tubes upright and organized.";
                case ChemicalKineticsEquipment.SafetyGoggles:
                    return "Wear these to protect your eyes from splashes.";
                case ChemicalKineticsEquipment.LabCoat:
                    return "Wear a lab coat to protect your clothing and skin.";
                default:
                    return "Laboratory apparatus used during the practical.";
            }
        }
    }
}
