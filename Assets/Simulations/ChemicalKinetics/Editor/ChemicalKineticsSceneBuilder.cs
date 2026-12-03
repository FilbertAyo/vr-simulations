using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Adilisha.Sim.ChemicalKinetics;

namespace Adilisha.Sim.ChemicalKinetics.Editor
{
    public static class ChemicalKineticsSceneBuilder
    {
        const string Root = "Assets/Simulations/ChemicalKinetics";
        const string ScenePath = Root + "/Scenes/ChemicalKinetics.unity";
        const string LabScenePath = "Assets/VirtualLab/Scenes/LabEnvironment.unity";
        const string EnvironmentMaterialsPath = "Assets/VirtualLab/Materials/Environment";

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem("Adilisha/Scenes/Build Chemical Kinetics Lab")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[ChemicalKinetics] Stop Play Mode before building the scene.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            LoadMaterials();

            var lab = FindRoot(scene, "Lab Environment");
            if (lab == null)
                throw new System.InvalidOperationException($"Could not find Lab Environment in {LabScenePath}.");

            KeepChemistryBenchOnly(lab);
            SimplifyRearArea(lab);
            var bench = lab.Find("Chemistry Bench");
            if (bench == null)
                throw new System.InvalidOperationException("The generated lab has no Chemistry Bench.");

            ClearChemistryProps(bench);
            var beaker = BuildApparatus(bench);
            ConfigureExperimentCamera(beaker.transform);

            var controller = new GameObject("Chemical Kinetics Controller").AddComponent<ChemicalKineticsController>();
            controller.beaker = beaker;
            controller.experimentCamera = Camera.main;
            ValidateInteractiveApparatus();
            var display = GameObject.Find("Stopwatch Display");
            if (display == null)
                throw new System.InvalidOperationException("The generated stopwatch has no display.");
            controller.timerDisplay = display.GetComponent<TextMesh>();
            if (controller.timerDisplay == null)
                throw new System.InvalidOperationException("The generated stopwatch display has no TextMesh.");

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException($"Could not save the practical scene to {ScenePath}.");
            AssetDatabase.SaveAssets();
            var practicalScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (practicalScene.path != ScenePath)
                throw new System.InvalidOperationException($"Could not open the practical scene at {ScenePath}.");
            Debug.Log($"[ChemicalKinetics] Built and opened the interactive practical scene at {ScenePath}.");
        }

        static void ValidateInteractiveApparatus()
        {
            var items = Object.FindObjectsByType<ChemicalKineticsItem>(FindObjectsSortMode.None);
            if (items.Length < 20)
                throw new System.InvalidOperationException(
                    $"Expected 20 interactive apparatus items, but found {items.Length}. The scene was not saved.");

            foreach (var item in items)
                if (item.GetComponent<Collider>() == null)
                    throw new System.InvalidOperationException(
                        $"Interactive apparatus '{item.name}' has no collider. The scene was not saved.");
        }

        static void LoadMaterials()
        {
            Materials.Clear();
            LoadMaterial("Epoxy Worktop");
            LoadMaterial("Plinth");
            LoadMaterial("Cabinet Wood");
            LoadMaterial("White Metal");
            LoadMaterial("Brushed Steel");
            LoadMaterial("Black Plastic");
            LoadMaterial("Label Paper");
            LoadMaterial("Rack Wood");
            LoadMaterial("Lab Glass");
            LoadMaterial("Amber Glass");
            LoadMaterial("Liquid Clear");
            LoadMaterial("Liquid Blue");
            LoadMaterial("Liquid Orange");
            LoadMaterial("Screen");
        }

        static void LoadMaterial(string name)
        {
            string path = $"{EnvironmentMaterialsPath}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
                throw new System.InvalidOperationException($"Required laboratory material not found at {path}.");
            Materials.Add(name, material);
        }

        static Transform FindRoot(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == name) return root.transform;
            return null;
        }

        static void KeepChemistryBenchOnly(Transform lab)
        {
            var remove = new List<GameObject>();
            foreach (Transform child in lab)
                if ((child.name.EndsWith("Bench") || child.name == "Teacher Demonstration Bench") &&
                    child.name != "Chemistry Bench")
                    remove.Add(child.gameObject);

            foreach (var gameObject in remove) Object.DestroyImmediate(gameObject);
        }

        static void SimplifyRearArea(Transform lab)
        {
            RemoveChild(lab, "Engineering Station");

            var counter = lab.Find("Back Wall Counter");
            if (counter == null)
                throw new System.InvalidOperationException("The generated lab has no Back Wall Counter.");

            var keep = new HashSet<string>
            {
                "Wall Cabinets", "Counter Top", "Splashback", "Sink Rim", "Sink Basin", "Faucet"
            };
            var remove = new List<GameObject>();
            foreach (Transform child in counter)
                if (!keep.Contains(child.name) && !child.name.StartsWith("Wall Cabinets"))
                    remove.Add(child.gameObject);

            foreach (var gameObject in remove) Object.DestroyImmediate(gameObject);
        }

        static void RemoveChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        static void ClearChemistryProps(Transform bench)
        {
            string[] oldProps =
            {
                "Reagent 0", "Reagent 1", "Reagent 2", "Reagent 3", "Reagent 4",
                "Beaker", "Conical Flask", "Test Tube Rack", "Bunsen Burner"
            };

            foreach (string name in oldProps)
            {
                var existing = bench.Find(name);
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
            }
        }

        static FieldReactionBeaker BuildApparatus(Transform bench)
        {
            const float top = 0.9f;

            BuildCrossTile(bench, new Vector3(-0.48f, top, -0.37f));

            var beakerRoot = Group("Reaction Beaker", bench, new Vector3(-0.2f, top, -0.37f));
            var beaker = beakerRoot.gameObject.AddComponent<FieldReactionBeaker>();
            beaker.thiosulphateVolume = 0f;
            beaker.waterVolume = 0f;
            beaker.acidVolume = 0f;
            BuildBeakerGlass(beakerRoot, beaker);
            AddItem(beakerRoot, ChemicalKineticsEquipment.ReactionBeaker, new Vector3(0f, 0.055f, 0f),
                new Vector3(0.11f, 0.12f, 0.11f));

            BuildGraduatedCylinder(bench, "100 mL Measuring Cylinder",
                new Vector3(0.12f, top, -0.37f), 100f);
            BuildGraduatedCylinder(bench, "10 mL Measuring Cylinder",
                new Vector3(0.42f, top, 0.34f), 10f);

            BuildReagentBottle(bench, "Sodium Thiosulphate Bottle", new Vector3(-1.0f, top, -0.37f),
                "0.15 M\nNa\u2082S\u2082O\u2083", "Liquid Clear", ChemicalKineticsEquipment.ThiosulphateBottle);
            BuildReagentBottle(bench, "Hydrochloric Acid Bottle", new Vector3(-0.74f, top, -0.37f),
                "2 M\nHCl", "Liquid Orange", ChemicalKineticsEquipment.AcidBottle);
            BuildReagentBottle(bench, "Distilled Water Bottle", new Vector3(-0.98f, top, 0.34f),
                "Distilled\nwater", "Liquid Blue", ChemicalKineticsEquipment.WaterBottle);

            BuildWaterBath(bench, new Vector3(0.78f, top, -0.36f));
            BuildStopwatch(bench, new Vector3(0.43f, top, -0.37f));
            BuildThermometer(bench, new Vector3(-0.2f, top, 0.02f));
            BuildConicalFlask(bench, "Conical Flask 250 mL", new Vector3(-0.65f, top, 0.34f));
            BuildConicalFlask(bench, "Conical Flask 100 mL", new Vector3(-0.37f, top, 0.34f));
            BuildSpareBeaker(bench, new Vector3(-0.1f, top, 0.34f));
            BuildPipette(bench, new Vector3(0.15f, top, 0.34f));
            BuildBalance(bench, new Vector3(0.7f, top, 0.32f));
            BuildTestTubeRack(bench, new Vector3(0.98f, top, 0.31f));
            BuildSpatula(bench, new Vector3(-0.52f, top, -0.02f));
            BuildStirringRod(bench, new Vector3(-0.35f, top + 0.006f, 0.02f));
            BuildSafetyGoggles(bench, new Vector3(0.0f, top, -0.02f));
            BuildLabCoat(bench, new Vector3(1.0f, top, -0.03f));
            return beaker;
        }

        static void BuildCrossTile(Transform bench, Vector3 position)
        {
            var tile = Group("White Tile with Black Cross", bench, position);
            Part(PrimitiveType.Cube, "White Tile", tile, new Vector3(0f, 0.003f, 0f),
                new Vector3(0.15f, 0.006f, 0.15f), "Label Paper");
            Part(PrimitiveType.Cube, "Cross Horizontal", tile, new Vector3(0f, 0.0065f, 0f),
                new Vector3(0.095f, 0.002f, 0.009f), "Black Plastic");
            Part(PrimitiveType.Cube, "Cross Vertical", tile, new Vector3(0f, 0.0065f, 0f),
                new Vector3(0.009f, 0.002f, 0.095f), "Black Plastic");
            AddItem(tile, ChemicalKineticsEquipment.CrossTile, new Vector3(0f, 0.004f, 0f),
                new Vector3(0.16f, 0.012f, 0.16f));
        }

        static void BuildBeakerGlass(Transform root, FieldReactionBeaker beaker)
        {
            const int segments = 32;
            const float radius = 0.043f;
            const float height = 0.105f;
            float segmentWidth = 2f * Mathf.PI * radius / segments + 0.0004f;

            Part(PrimitiveType.Cylinder, "Beaker Base", root, new Vector3(0f, 0.003f, 0f),
                new Vector3(radius * 2f, 0.003f, radius * 2f), "Lab Glass");
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                Vector3 position = new Vector3(Mathf.Cos(angle) * radius, height * 0.5f + 0.003f,
                    Mathf.Sin(angle) * radius);
                var panel = Part(PrimitiveType.Cube, $"Beaker Glass Wall {i}", root, position,
                    new Vector3(0.0018f, height, segmentWidth), "Lab Glass");
                panel.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);

                Vector3 rimPosition = new Vector3(Mathf.Cos(angle) * radius, height + 0.006f,
                    Mathf.Sin(angle) * radius);
                var rim = Part(PrimitiveType.Cube, $"Beaker Rim {i}", root, rimPosition,
                    new Vector3(0.0035f, 0.0025f, segmentWidth), "Lab Glass");
                rim.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            for (int mark = 1; mark <= 4; mark++)
            {
                float y = 0.006f + mark * 0.020f;
                Part(PrimitiveType.Cube, $"Graduation {mark * 25} mL", root,
                    new Vector3(0f, y, -radius - 0.001f),
                    new Vector3(mark % 2 == 0 ? 0.018f : 0.012f, 0.0012f, 0.001f), "White Metal");
                Label($"Graduation Label {mark * 25}", root, new Vector3(0.021f, y, -radius - 0.002f),
                    mark % 2 == 0 ? $"{mark * 25}" : string.Empty, 0.00045f, Color.white);
            }

            var liquid = Part(PrimitiveType.Cylinder, "Thiosulphate Solution", root, Vector3.zero,
                new Vector3(radius * 1.8f, 0.01f, radius * 1.8f), "Liquid Clear");
            beaker.liquid = liquid.GetComponent<Renderer>();
            beaker.beakerInnerRadius = radius - 0.002f;
            liquid.SetActive(false);
            beaker.UpdateLiquidLevel();
        }

        static Transform BuildGraduatedCylinder(Transform bench, string name, Vector3 position, float maxVolumeMl)
        {
            var cylinder = Group(name, bench, position);
            const float radius = 0.018f;
            const float height = 0.19f;
            Part(PrimitiveType.Cylinder, "Measuring Cylinder Foot", cylinder, new Vector3(0f, 0.008f, 0f),
                new Vector3(0.07f, 0.008f, 0.07f), "Lab Glass");
            Part(PrimitiveType.Cylinder, "Measuring Cylinder Glass", cylinder, new Vector3(0f, height * 0.5f, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), "Lab Glass");
            Part(PrimitiveType.Cylinder, "Measuring Cylinder Lip", cylinder, new Vector3(0f, height, 0f),
                new Vector3(radius * 2.2f, 0.002f, radius * 2.2f), "Lab Glass");
            var measuredLiquid = Part(PrimitiveType.Cylinder, "Measured Liquid", cylinder, new Vector3(0f, 0.008f, 0f),
                new Vector3(radius * 1.65f, 0.001f, radius * 1.65f), "Liquid Blue");
            measuredLiquid.SetActive(false);

            int markings = 10;
            for (int mark = 1; mark <= markings; mark++)
            {
                float y = 0.02f + mark * (height - 0.035f) / markings;
                int volume = Mathf.RoundToInt(mark * maxVolumeMl / markings);
                Part(PrimitiveType.Cube, $"Cylinder Graduation {volume} mL", cylinder,
                    new Vector3(0f, y, -radius - 0.001f),
                    new Vector3(mark % 2 == 0 ? 0.014f : 0.008f, 0.0008f, 0.001f), "White Metal");
            }

            var item = cylinder.gameObject.AddComponent<ChemicalKineticsItem>();
            item.equipment = ChemicalKineticsEquipment.MeasuringCylinder;
            item.displayName = name;
            item.maxVolumeMl = maxVolumeMl;
            item.liquidVisual = measuredLiquid.transform;
            var collider = cylinder.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, height * 0.5f, 0f);
            collider.size = new Vector3(0.075f, height + 0.02f, 0.075f);
            return cylinder;
        }

        static void BuildReagentBottle(Transform bench, string name, Vector3 position, string label,
            string liquid, ChemicalKineticsEquipment equipment)
        {
            var bottle = Group(name, bench, position);
            Part(PrimitiveType.Cylinder, "Bottle Body", bottle, new Vector3(0f, 0.052f, 0f),
                new Vector3(0.06f, 0.052f, 0.06f), "Amber Glass");
            Part(PrimitiveType.Cylinder, "Bottle Contents", bottle, new Vector3(0f, 0.04f, 0f),
                new Vector3(0.052f, 0.039f, 0.052f), liquid);
            Part(PrimitiveType.Cylinder, "Bottle Shoulder", bottle, new Vector3(0f, 0.105f, 0f),
                new Vector3(0.043f, 0.018f, 0.043f), "Amber Glass");
            Part(PrimitiveType.Cylinder, "Bottle Neck", bottle, new Vector3(0f, 0.13f, 0f),
                new Vector3(0.025f, 0.02f, 0.025f), "Amber Glass");
            Part(PrimitiveType.Cylinder, "Bottle Cap", bottle, new Vector3(0f, 0.15f, 0f),
                new Vector3(0.03f, 0.012f, 0.03f), "Black Plastic");
            Part(PrimitiveType.Cube, "Bottle Label", bottle, new Vector3(0f, 0.055f, -0.0305f),
                new Vector3(0.047f, 0.029f, 0.0015f), "Label Paper");
            Label("Bottle Label Text", bottle, new Vector3(0f, 0.056f, -0.032f), label,
                0.00055f, Color.black);
            AddItem(bottle, equipment, new Vector3(0f, 0.075f, 0f), new Vector3(0.08f, 0.17f, 0.08f));
        }

        static void BuildThermometer(Transform bench, Vector3 position)
        {
            var thermometer = Group("Laboratory Thermometer", bench, position);
            Part(PrimitiveType.Cylinder, "Thermometer Stem", thermometer, new Vector3(0f, 0.09f, 0f),
                new Vector3(0.009f, 0.09f, 0.009f), "White Metal");
            Part(PrimitiveType.Cylinder, "Thermometer Bulb", thermometer, new Vector3(0f, 0.012f, 0f),
                new Vector3(0.018f, 0.012f, 0.018f), "Liquid Orange");
            Part(PrimitiveType.Cube, "Thermometer Scale", thermometer, new Vector3(0f, 0.105f, -0.0055f),
                new Vector3(0.004f, 0.11f, 0.001f), "Liquid Orange");
            for (int i = 0; i < 6; i++)
                Part(PrimitiveType.Cube, $"Thermometer Graduation {i}", thermometer,
                    new Vector3(0f, 0.04f + i * 0.022f, -0.0065f),
                    new Vector3(0.012f, 0.001f, 0.001f), "Black Plastic");
            Label("Thermometer Scale Label", thermometer, new Vector3(0.012f, 0.14f, -0.008f),
                "°C", 0.0004f, Color.black);
            AddItem(thermometer, ChemicalKineticsEquipment.Thermometer, new Vector3(0f, 0.1f, 0f),
                new Vector3(0.04f, 0.21f, 0.025f));
        }

        static void BuildStopwatch(Transform bench, Vector3 position)
        {
            var watch = Group("Stopwatch", bench, position);
            Part(PrimitiveType.Cube, "Stopwatch Body", watch, new Vector3(0f, 0.0275f, 0f),
                new Vector3(0.11f, 0.055f, 0.018f), "Black Plastic");
            Part(PrimitiveType.Cube, "Stopwatch Screen", watch, new Vector3(0f, 0.03f, -0.010f),
                new Vector3(0.09f, 0.026f, 0.002f), "Screen");
            var display = Label("Stopwatch Display", watch, new Vector3(0f, 0.03f, -0.012f),
                "00:00.0", 0.0011f, Color.black);
            display.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Part(PrimitiveType.Cylinder, "Stopwatch Start Button", watch, new Vector3(-0.025f, 0.062f, 0f),
                new Vector3(0.014f, 0.006f, 0.014f), "Plinth");
            Part(PrimitiveType.Cylinder, "Stopwatch Reset Button", watch, new Vector3(0.025f, 0.062f, 0f),
                new Vector3(0.014f, 0.006f, 0.014f), "Plinth");
            AddItem(watch, ChemicalKineticsEquipment.Stopwatch, new Vector3(0f, 0.03f, 0f),
                new Vector3(0.12f, 0.09f, 0.05f));
        }

        static void BuildConicalFlask(Transform bench, string name, Vector3 position)
        {
            var flask = Group(name, bench, position);
            Part(PrimitiveType.Sphere, "Conical Flask Body", flask, new Vector3(0f, 0.06f, 0f),
                new Vector3(0.095f, 0.11f, 0.095f), "Lab Glass");
            Part(PrimitiveType.Cylinder, "Flask Neck", flask, new Vector3(0f, 0.15f, 0f),
                new Vector3(0.028f, 0.045f, 0.028f), "Lab Glass");
            Part(PrimitiveType.Cylinder, "Flask Lip", flask, new Vector3(0f, 0.197f, 0f),
                new Vector3(0.034f, 0.004f, 0.034f), "Lab Glass");
            Part(PrimitiveType.Sphere, "Flask Solution", flask, new Vector3(0f, 0.04f, 0f),
                new Vector3(0.072f, 0.055f, 0.072f), "Liquid Blue");
            AddItem(flask, ChemicalKineticsEquipment.ConicalFlask, new Vector3(0f, 0.1f, 0f),
                new Vector3(0.12f, 0.22f, 0.12f));
        }

        static void BuildSpareBeaker(Transform bench, Vector3 position)
        {
            var spare = Group("Spare 100 mL Beaker", bench, position);
            Part(PrimitiveType.Cylinder, "Spare Beaker Base", spare, new Vector3(0f, 0.003f, 0f),
                new Vector3(0.07f, 0.003f, 0.07f), "Lab Glass");
            Part(PrimitiveType.Cylinder, "Spare Beaker Body", spare, new Vector3(0f, 0.055f, 0f),
                new Vector3(0.07f, 0.052f, 0.07f), "Lab Glass");
            Part(PrimitiveType.Cylinder, "Spare Beaker Rim", spare, new Vector3(0f, 0.109f, 0f),
                new Vector3(0.074f, 0.003f, 0.074f), "Lab Glass");
            for (int i = 1; i <= 4; i++)
                Part(PrimitiveType.Cube, $"Spare Beaker Mark {i}", spare,
                    new Vector3(0f, 0.015f + i * 0.02f, -0.036f),
                    new Vector3(0.018f, 0.001f, 0.001f), "White Metal");
            AddItem(spare, ChemicalKineticsEquipment.SpareBeaker, new Vector3(0f, 0.06f, 0f),
                new Vector3(0.09f, 0.13f, 0.09f));
        }

        static void BuildPipette(Transform bench, Vector3 position)
        {
            var pipette = Group("Pipette and Filler", bench, position);
            Rod("Graduated Pipette", pipette, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.19f, 0f),
                0.003f, "Lab Glass");
            Part(PrimitiveType.Sphere, "Pipette Filler Bulb", pipette, new Vector3(0f, 0.205f, 0f),
                new Vector3(0.035f, 0.04f, 0.035f), "Black Plastic");
            Part(PrimitiveType.Cylinder, "Pipette Filler Neck", pipette, new Vector3(0f, 0.235f, 0f),
                new Vector3(0.012f, 0.025f, 0.012f), "Black Plastic");
            for (int i = 1; i <= 5; i++)
                Part(PrimitiveType.Cube, $"Pipette Graduation {i}", pipette,
                    new Vector3(0.006f, 0.025f + i * 0.025f, -0.003f),
                    new Vector3(0.008f, 0.001f, 0.001f), "White Metal");
            AddItem(pipette, ChemicalKineticsEquipment.Pipette, new Vector3(0f, 0.12f, 0f),
                new Vector3(0.05f, 0.28f, 0.05f));
        }

        static void BuildWaterBath(Transform bench, Vector3 position)
        {
            var bath = Group("Water Bath", bench, position);
            Part(PrimitiveType.Cube, "Bath Base", bath, new Vector3(0f, 0.045f, 0f),
                new Vector3(0.34f, 0.09f, 0.26f), "Black Plastic");
            Part(PrimitiveType.Cube, "Bath Water", bath, new Vector3(0f, 0.094f, 0f),
                new Vector3(0.29f, 0.012f, 0.21f), "Liquid Blue");
            Part(PrimitiveType.Cube, "Bath Rim Front", bath, new Vector3(0f, 0.11f, -0.125f),
                new Vector3(0.34f, 0.025f, 0.012f), "White Metal");
            Part(PrimitiveType.Cube, "Bath Rim Back", bath, new Vector3(0f, 0.11f, 0.125f),
                new Vector3(0.34f, 0.025f, 0.012f), "White Metal");
            Part(PrimitiveType.Cube, "Bath Rim Left", bath, new Vector3(-0.164f, 0.11f, 0f),
                new Vector3(0.012f, 0.025f, 0.24f), "White Metal");
            Part(PrimitiveType.Cube, "Bath Rim Right", bath, new Vector3(0.164f, 0.11f, 0f),
                new Vector3(0.012f, 0.025f, 0.24f), "White Metal");
            Part(PrimitiveType.Cube, "Bath Temperature Display", bath, new Vector3(0f, 0.075f, -0.137f),
                new Vector3(0.11f, 0.04f, 0.006f), "Screen");
            Label("Bath Temperature", bath, new Vector3(0f, 0.075f, -0.141f),
                "40°C", 0.001f, Color.black);
            AddItem(bath, ChemicalKineticsEquipment.WaterBath, new Vector3(0f, 0.06f, 0f),
                new Vector3(0.36f, 0.14f, 0.28f));
        }

        static void BuildBalance(Transform bench, Vector3 position)
        {
            var balance = Group("Measuring Balance", bench, position);
            Part(PrimitiveType.Cube, "Balance Base", balance, new Vector3(0f, 0.025f, 0f),
                new Vector3(0.22f, 0.05f, 0.16f), "White Metal");
            Part(PrimitiveType.Cube, "Balance Display", balance, new Vector3(0f, 0.045f, -0.083f),
                new Vector3(0.12f, 0.035f, 0.006f), "Screen");
            Label("Balance Reading", balance, new Vector3(0f, 0.045f, -0.087f),
                "0.00 g", 0.0008f, Color.black);
            Part(PrimitiveType.Cylinder, "Balance Pan Support", balance, new Vector3(0f, 0.06f, 0.015f),
                new Vector3(0.012f, 0.015f, 0.012f), "Brushed Steel");
            Part(PrimitiveType.Cylinder, "Balance Pan", balance, new Vector3(0f, 0.078f, 0.015f),
                new Vector3(0.15f, 0.006f, 0.13f), "Brushed Steel");
            AddItem(balance, ChemicalKineticsEquipment.Balance, new Vector3(0f, 0.04f, 0f),
                new Vector3(0.25f, 0.1f, 0.19f));
        }

        static void BuildTestTubeRack(Transform bench, Vector3 position)
        {
            var rack = Group("Test Tube Rack with Six Tubes", bench, position);
            Part(PrimitiveType.Cube, "Rack Base", rack, new Vector3(0f, 0.018f, 0f),
                new Vector3(0.2f, 0.025f, 0.1f), "Rack Wood");
            Part(PrimitiveType.Cube, "Rack Top", rack, new Vector3(0f, 0.09f, 0f),
                new Vector3(0.2f, 0.018f, 0.1f), "Rack Wood");
            for (int i = 0; i < 6; i++)
            {
                float x = -0.075f + i * 0.03f;
                Part(PrimitiveType.Cylinder, $"Test Tube {i + 1}", rack, new Vector3(x, 0.12f, 0f),
                    new Vector3(0.014f, 0.09f, 0.014f), "Lab Glass");
                Part(PrimitiveType.Sphere, $"Test Tube Rounded Bottom {i + 1}", rack,
                    new Vector3(x, 0.035f, 0f), new Vector3(0.014f, 0.015f, 0.014f), "Lab Glass");
                Part(PrimitiveType.Cylinder, $"Test Tube Contents {i + 1}", rack,
                    new Vector3(x, 0.055f, 0f), new Vector3(0.009f, 0.025f, 0.009f),
                    i % 2 == 0 ? "Liquid Clear" : "Liquid Blue");
            }
            AddItem(rack, ChemicalKineticsEquipment.TestTubeRack, new Vector3(0f, 0.09f, 0f),
                new Vector3(0.22f, 0.22f, 0.12f));
        }

        static void BuildSpatula(Transform bench, Vector3 position)
        {
            var spatula = Group("Laboratory Spatula", bench, position);
            Rod("Spatula Handle", spatula, new Vector3(-0.08f, 0.015f, 0f),
                new Vector3(0.08f, 0.015f, 0f), 0.004f, "Brushed Steel");
            Part(PrimitiveType.Cube, "Spatula Blade", spatula, new Vector3(0.105f, 0.015f, 0f),
                new Vector3(0.06f, 0.004f, 0.025f), "White Metal");
            AddItem(spatula, ChemicalKineticsEquipment.Spatula, new Vector3(0f, 0.015f, 0f),
                new Vector3(0.24f, 0.025f, 0.05f));
        }

        static void BuildStirringRod(Transform bench, Vector3 position)
        {
            var rod = Part(PrimitiveType.Cylinder, "Glass Stirring Rod", bench, position,
                new Vector3(0.004f, 0.085f, 0.004f), "Lab Glass");
            rod.transform.localRotation = Quaternion.Euler(0f, 0f, 72f);
            var group = Group("Glass Stirring Rod Equipment", bench, position);
            rod.transform.SetParent(group, true);
            AddItem(group, ChemicalKineticsEquipment.GlassRod, Vector3.zero, new Vector3(0.025f, 0.19f, 0.025f));
        }

        static void BuildSafetyGoggles(Transform bench, Vector3 position)
        {
            var goggles = Group("Safety Goggles", bench, position);
            Part(PrimitiveType.Cube, "Left Goggle Lens", goggles, new Vector3(-0.035f, 0.025f, 0f),
                new Vector3(0.05f, 0.035f, 0.012f), "Lab Glass");
            Part(PrimitiveType.Cube, "Right Goggle Lens", goggles, new Vector3(0.035f, 0.025f, 0f),
                new Vector3(0.05f, 0.035f, 0.012f), "Lab Glass");
            Part(PrimitiveType.Cube, "Goggle Bridge", goggles, new Vector3(0f, 0.025f, 0f),
                new Vector3(0.02f, 0.008f, 0.016f), "Black Plastic");
            Rod("Goggle Strap Left", goggles, new Vector3(-0.06f, 0.025f, 0f),
                new Vector3(-0.1f, 0.02f, 0.045f), 0.003f, "Black Plastic");
            Rod("Goggle Strap Right", goggles, new Vector3(0.06f, 0.025f, 0f),
                new Vector3(0.1f, 0.02f, 0.045f), 0.003f, "Black Plastic");
            AddItem(goggles, ChemicalKineticsEquipment.SafetyGoggles, new Vector3(0f, 0.025f, 0f),
                new Vector3(0.22f, 0.06f, 0.08f));
        }

        static void BuildLabCoat(Transform bench, Vector3 position)
        {
            var coat = Group("Laboratory Coat and Hanger", bench, position);
            Part(PrimitiveType.Cube, "Coat Torso", coat, new Vector3(0f, 0.15f, 0f),
                new Vector3(0.16f, 0.22f, 0.06f), "Label Paper");
            Part(PrimitiveType.Cube, "Coat Left Sleeve", coat, new Vector3(-0.105f, 0.16f, 0f),
                new Vector3(0.055f, 0.18f, 0.055f), "Label Paper");
            Part(PrimitiveType.Cube, "Coat Right Sleeve", coat, new Vector3(0.105f, 0.16f, 0f),
                new Vector3(0.055f, 0.18f, 0.055f), "Label Paper");
            Part(PrimitiveType.Cube, "Coat Collar Left", coat, new Vector3(-0.025f, 0.27f, -0.031f),
                new Vector3(0.045f, 0.035f, 0.006f), "White Metal");
            Part(PrimitiveType.Cube, "Coat Collar Right", coat, new Vector3(0.025f, 0.27f, -0.031f),
                new Vector3(0.045f, 0.035f, 0.006f), "White Metal");
            Part(PrimitiveType.Cube, "Coat Hanger", coat, new Vector3(0f, 0.29f, 0f),
                new Vector3(0.22f, 0.008f, 0.012f), "Brushed Steel");
            Rod("Coat Hanger Hook", coat, new Vector3(0f, 0.29f, 0f),
                new Vector3(0f, 0.32f, 0f), 0.004f, "Brushed Steel");
            AddItem(coat, ChemicalKineticsEquipment.LabCoat, new Vector3(0f, 0.16f, 0f),
                new Vector3(0.3f, 0.34f, 0.08f));
        }

        static void ConfigureExperimentCamera(Transform beaker)
        {
            var camera = Camera.main;
            if (camera == null)
                throw new System.InvalidOperationException("The generated lab scene has no Main Camera.");

            var oldViews = GameObject.Find("Lab Views");
            if (oldViews != null) Object.DestroyImmediate(oldViews);

            var focus = new GameObject("View Chemical Kinetics Apparatus").transform;
            focus.SetParent(beaker.parent, false);
            focus.localPosition = beaker.localPosition + new Vector3(0.12f, 0.14f, 0.12f);

            var controllerType = System.Type.GetType("VirtualLab.LabCameraController, Assembly-CSharp");
            if (controllerType == null)
                throw new System.InvalidOperationException("Could not find the laboratory camera controller.");

            var orbit = camera.GetComponent(controllerType);
            if (orbit == null) orbit = camera.gameObject.AddComponent(controllerType);
            SetControllerField(orbit, "minDistance", 1.1f);
            SetControllerField(orbit, "maxDistance", 4f);
            SetControllerField(orbit, "clampToRoom", true);
            SetControllerField(orbit, "roomMin", new Vector3(-4.8f, 0.3f, -3.8f));
            SetControllerField(orbit, "roomMax", new Vector3(4.8f, 3f, 3.8f));
            var setFocus = controllerType.GetMethod("SetFocus",
                new[] { typeof(Transform), typeof(float), typeof(float), typeof(float) });
            if (setFocus == null)
                throw new System.InvalidOperationException("The laboratory camera controller has no SetFocus method.");
            setFocus.Invoke(orbit, new object[] { focus, 2.6f, 23f, 0f });

            Quaternion rotation = Quaternion.Euler(23f, 0f, 0f);
            camera.transform.position = focus.position - rotation * Vector3.forward * 2.6f;
            camera.transform.LookAt(focus.position);
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.02f;
            camera.farClipPlane = 100f;
        }

        static void SetControllerField(Component component, string name, object value)
        {
            var field = component.GetType().GetField(name);
            if (field == null)
                throw new System.InvalidOperationException(
                    $"The laboratory camera controller has no '{name}' setting.");
            field.SetValue(component, value);
        }

        static Transform Group(string name, Transform parent, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 position,
            Vector3 scale, string materialName)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = Materials[materialName];
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        static void Rod(string name, Transform parent, Vector3 start, Vector3 end, float radius, string materialName)
        {
            Vector3 direction = end - start;
            var rod = Part(PrimitiveType.Cylinder, name, parent, (start + end) * 0.5f,
                Vector3.one, materialName);
            rod.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            rod.transform.localScale = new Vector3(radius * 2f, direction.magnitude * 0.5f, radius * 2f);
        }

        static TextMesh Label(string name, Transform parent, Vector3 position, string value,
            float characterSize, Color color)
        {
            var label = new GameObject(name);
            label.transform.SetParent(parent, false);
            label.transform.localPosition = position;
            label.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = label.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.fontSize = 100;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.text = value;
            return text;
        }

        static void AddItem(Transform root, ChemicalKineticsEquipment equipment, Vector3 center, Vector3 size)
        {
            var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
            var item = root.gameObject.AddComponent<ChemicalKineticsItem>();
            item.equipment = equipment;
            item.displayName = root.name;
        }
    }
}
