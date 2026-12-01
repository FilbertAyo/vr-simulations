using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace VirtualLab.EditorTools
{
    /// <summary>
    /// Menu: Tools > Virtual Lab > Build Lab Scene
    /// Creates realistic URP materials and a complete lab scene:
    /// room, lab bench, series circuit, disappearing cross beaker and stopwatch.
    /// Safe to run again: materials are reused and the scene is rebuilt.
    /// </summary>
    public static class BuildLabScene
    {
        const string Root = "Assets/VirtualLab";
        const string MatFolder = Root + "/Materials";
        const string ScenePath = Root + "/Scenes/VirtualLab.unity";

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [MenuItem("Tools/Virtual Lab/Build Lab Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CreateMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildRoom();
            var bench = BuildBench();
            var circuit = BuildCircuit(bench, new Vector3(-0.45f, 0f, 0.05f));
            var beaker = BuildBeaker(bench, new Vector3(0.30f, 0f, 0.05f));
            var stopwatch = BuildStopwatch(bench, new Vector3(0.45f, 0f, 0.02f));
            var cameraController = SetupCameraAndLights();

            var manager = new GameObject("Simulation Controller").AddComponent<ExperimentManager>();
            manager.circuit = circuit;
            manager.beaker = beaker;
            manager.stopwatch = stopwatch;
            manager.cameraController = cameraController;
            manager.circuitView = ViewPoint("View_Circuit", circuit.transform, new Vector3(0f, 0.03f, 0f));
            manager.crossView = ViewPoint("View_Cross", beaker.transform, new Vector3(0.06f, 0.05f, 0f));
            cameraController.focus = manager.crossView;

            System.IO.Directory.CreateDirectory(Root + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild();
            Debug.Log("[VirtualLab] Lab scene built and saved to " + ScenePath + ". Press Play.");
        }

        // ---------- Materials ----------

        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        static void CreateMaterials()
        {
            mats.Clear();
            System.IO.Directory.CreateDirectory(MatFolder);

            Opaque("Floor_Tile", new Color(0.62f, 0.63f, 0.62f), 0f, 0.35f);
            Opaque("Wall_Paint", new Color(0.86f, 0.88f, 0.86f), 0f, 0.15f);
            Opaque("Bench_Resin", new Color(0.06f, 0.065f, 0.07f), 0f, 0.7f);   // black epoxy resin worktop
            Opaque("Bench_Frame", new Color(0.55f, 0.57f, 0.6f), 1f, 0.55f);    // powder-coated steel
            Opaque("Cabinet_Wood", new Color(0.55f, 0.40f, 0.26f), 0f, 0.35f);
            Opaque("PCB_Green", new Color(0.03f, 0.22f, 0.09f), 0f, 0.55f);
            Opaque("Plastic_Black", new Color(0.03f, 0.03f, 0.035f), 0f, 0.6f);
            Opaque("Plastic_Red", new Color(0.6f, 0.03f, 0.02f), 0f, 0.55f);
            Opaque("Battery_Label", new Color(0.85f, 0.55f, 0.08f), 0f, 0.45f);
            Opaque("Metal_Nickel", new Color(0.8f, 0.8f, 0.78f), 1f, 0.75f);
            Opaque("Metal_Copper", new Color(0.95f, 0.64f, 0.54f), 1f, 0.7f);
            Opaque("Metal_Steel", new Color(0.75f, 0.76f, 0.78f), 1f, 0.8f);
            Opaque("Resistor_Ceramic", new Color(0.78f, 0.66f, 0.46f), 0f, 0.4f);
            Opaque("Band_Orange", new Color(0.9f, 0.4f, 0.05f), 0f, 0.5f);
            Opaque("Band_Brown", new Color(0.3f, 0.12f, 0.05f), 0f, 0.5f);
            Opaque("Band_Gold", new Color(0.83f, 0.66f, 0.25f), 1f, 0.75f);
            Opaque("Paper_White", new Color(0.95f, 0.95f, 0.93f), 0f, 0.1f);
            Opaque("Ink_Black", new Color(0.02f, 0.02f, 0.02f), 0f, 0.2f);
            Opaque("LCD_Screen", new Color(0.55f, 0.62f, 0.52f), 0f, 0.6f);

            var led = Transparent("LED_Red", new Color(0.85f, 0.05f, 0.03f, 0.75f), 0.95f);
            led.EnableKeyword("_EMISSION");
            led.SetColor("_EmissionColor", Color.black);
            led.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            Transparent("Glass_Clear", new Color(0.88f, 0.94f, 0.97f, 0.18f), 0.97f);
            Transparent("Solution_Liquid", new Color(0.80f, 0.90f, 0.95f, 0.25f), 0.95f);

            AssetDatabase.SaveAssets();
        }

        static Material GetOrCreate(string name)
        {
            string path = $"{MatFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Lit);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Lit;
            mats[name] = m;
            return m;
        }

        static Material Opaque(string name, Color color, float metallic, float smoothness)
        {
            var m = GetOrCreate(name);
            m.SetFloat("_Surface", 0f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = -1;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Transparent(string name, Color color, float smoothness)
        {
            var m = GetOrCreate(name);
            m.SetFloat("_Surface", 1f);   // transparent
            m.SetFloat("_Blend", 0f);     // alpha
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_SpecularHighlights", 1f);
            m.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- Helpers ----------

        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, string mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mats[mat];
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>A round wire or rod running from a to b (local positions).</summary>
        static void Rod(string name, Transform parent, Vector3 a, Vector3 b, float radius, string mat)
        {
            var go = Part(PrimitiveType.Cylinder, name, parent, (a + b) * 0.5f, Vector3.one, mat);
            Vector3 dir = b - a;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            go.transform.localScale = new Vector3(radius * 2f, dir.magnitude * 0.5f, radius * 2f);
        }

        static void Wire(string name, Transform parent, string mat, params Vector3[] points)
        {
            const float r = 0.0012f;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Rod($"{name}_{i}", parent, points[i], points[i + 1], r, mat);
                // small joint so bends look smooth
                Part(PrimitiveType.Sphere, $"{name}_joint{i}", parent, points[i + 1], Vector3.one * r * 2f, mat);
            }
        }

        static TextMesh Label(string name, Transform parent, Vector3 localPos, float charSize, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.fontSize = 120;
            tm.characterSize = charSize;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            return tm;
        }

        // ---------- Room and bench ----------

        static void BuildRoom()
        {
            var room = new GameObject("Lab Room").transform;
            Part(PrimitiveType.Cube, "Floor", room, new Vector3(0, -0.05f, 0), new Vector3(8, 0.1f, 8), "Floor_Tile", true);
            Part(PrimitiveType.Cube, "Wall_Back", room, new Vector3(0, 1.5f, 4f), new Vector3(8, 3, 0.1f), "Wall_Paint", true);
            Part(PrimitiveType.Cube, "Wall_Left", room, new Vector3(-4f, 1.5f, 0), new Vector3(0.1f, 3, 8), "Wall_Paint", true);
            Part(PrimitiveType.Cube, "Wall_Right", room, new Vector3(4f, 1.5f, 0), new Vector3(0.1f, 3, 8), "Wall_Paint", true);
            Part(PrimitiveType.Cube, "Ceiling", room, new Vector3(0, 3.05f, 0), new Vector3(8, 0.1f, 8), "Wall_Paint");
        }

        static Transform BuildBench()
        {
            var bench = new GameObject("Lab Bench").transform;
            bench.position = new Vector3(0f, 0.9f, 0.6f);
            // worktop surface is at local y = 0
            Part(PrimitiveType.Cube, "Worktop", bench, new Vector3(0, -0.02f, 0), new Vector3(2.0f, 0.04f, 0.8f), "Bench_Resin", true);
            Part(PrimitiveType.Cube, "Cabinet_Left", bench, new Vector3(-0.7f, -0.47f, 0.02f), new Vector3(0.5f, 0.84f, 0.72f), "Cabinet_Wood", true);
            Part(PrimitiveType.Cube, "Cabinet_Right", bench, new Vector3(0.7f, -0.47f, 0.02f), new Vector3(0.5f, 0.84f, 0.72f), "Cabinet_Wood", true);
            Part(PrimitiveType.Cube, "Frame_Mid", bench, new Vector3(0, -0.1f, 0.35f), new Vector3(0.9f, 0.08f, 0.04f), "Bench_Frame");
            // reagent shelf at the back
            Part(PrimitiveType.Cube, "Shelf_Upright_L", bench, new Vector3(-0.95f, 0.3f, 0.36f), new Vector3(0.03f, 0.6f, 0.03f), "Bench_Frame");
            Part(PrimitiveType.Cube, "Shelf_Upright_R", bench, new Vector3(0.95f, 0.3f, 0.36f), new Vector3(0.03f, 0.6f, 0.03f), "Bench_Frame");
            Part(PrimitiveType.Cube, "Shelf", bench, new Vector3(0, 0.45f, 0.33f), new Vector3(1.95f, 0.02f, 0.18f), "Bench_Resin");
            return bench;
        }

        // ---------- Circuit ----------

        static Transform ViewPoint(string name, Transform parent, Vector3 offset)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = offset;
            return go;
        }

        static CircuitSimulation BuildCircuit(Transform bench, Vector3 pos)
        {
            var root = new GameObject("Series Circuit").transform;
            root.SetParent(bench, false);
            root.localPosition = pos;
            root.localScale = Vector3.one * 1.6f; // slightly enlarged so pupils can see it clearly
            var sim = root.gameObject.AddComponent<CircuitSimulation>();

            const float top = 0.006f; // board surface
            Part(PrimitiveType.Cube, "Board", root, new Vector3(0, top * 0.5f, 0), new Vector3(0.30f, top, 0.20f), "PCB_Green");
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 12; col++)
                    Part(PrimitiveType.Cylinder, $"Socket_{row}_{col}", root,
                        new Vector3(-0.055f + col * 0.01f, top + 0.0002f, 0.03f + row * 0.01f),
                        new Vector3(0.003f, 0.0003f, 0.003f), "Metal_Nickel");

            // 9 V battery (48.5 x 26.5 x 17.5 mm), standing upright
            var bx = new Vector3(-0.10f, 0, -0.04f);
            Part(PrimitiveType.Cube, "Battery", root, bx + new Vector3(0, top + 0.024f, 0), new Vector3(0.0265f, 0.048f, 0.0175f), "Plastic_Black");
            Part(PrimitiveType.Cube, "Battery_Label", root, bx + new Vector3(0, top + 0.022f, -0.0089f), new Vector3(0.024f, 0.02f, 0.0004f), "Battery_Label");
            var batteryText = Label("Battery_Text", root, bx + new Vector3(0, top + 0.022f, -0.0094f), 0.0006f, Color.black);
            batteryText.text = "9V";
            sim.batteryLabel = batteryText;
            var posT = bx + new Vector3(-0.006f, top + 0.050f, 0);
            var negT = bx + new Vector3(0.006f, top + 0.050f, 0);
            Part(PrimitiveType.Cylinder, "Terminal_Positive", root, posT, new Vector3(0.006f, 0.002f, 0.006f), "Metal_Nickel");
            Part(PrimitiveType.Cylinder, "Terminal_Negative", root, negT, new Vector3(0.008f, 0.002f, 0.008f), "Metal_Nickel");

            // knife switch
            var sx = new Vector3(0.0f, 0, -0.05f);
            Part(PrimitiveType.Cube, "Switch_Base", root, sx + new Vector3(0, top + 0.004f, 0), new Vector3(0.036f, 0.008f, 0.02f), "Plastic_Black");
            var contactA = sx + new Vector3(-0.013f, top + 0.010f, 0);
            var contactB = sx + new Vector3(0.013f, top + 0.010f, 0);
            Part(PrimitiveType.Cube, "Switch_ContactA", root, contactA, new Vector3(0.003f, 0.006f, 0.008f), "Metal_Copper");
            Part(PrimitiveType.Cube, "Switch_ContactB", root, contactB, new Vector3(0.003f, 0.006f, 0.008f), "Metal_Copper");
            var pivot = new GameObject("Switch_Pivot").transform;
            pivot.SetParent(root, false);
            pivot.localPosition = sx + new Vector3(0, top + 0.010f, 0);
            Part(PrimitiveType.Cube, "Switch_Blade", pivot, new Vector3(0, 0.012f, 0), new Vector3(0.003f, 0.024f, 0.006f), "Metal_Copper");
            var handle = Part(PrimitiveType.Cylinder, "Switch_Handle", pivot, new Vector3(0, 0.026f, 0), new Vector3(0.007f, 0.005f, 0.007f), "Plastic_Red", true);
            var handleCol = handle.GetComponent<CapsuleCollider>();
            if (handleCol != null) handleCol.radius = 1.5f; // easier to click
            sim.switchLever = pivot;
            sim.switchCollider = handleCol;

            // resistor (330 ohm: orange orange brown gold), lying along x
            var rx = new Vector3(0.06f, top + 0.004f, -0.0f);
            var res = Part(PrimitiveType.Cylinder, "Resistor_Body", root, rx, new Vector3(0.0055f, 0.0085f, 0.0055f), "Resistor_Ceramic");
            res.transform.localRotation = Quaternion.Euler(0, 0, 90);
            string[] bands = { "Band_Orange", "Band_Orange", "Band_Brown", "Band_Gold" };
            float[] bandX = { -0.0055f, -0.0025f, 0.0005f, 0.005f };
            for (int i = 0; i < 4; i++)
            {
                var b = Part(PrimitiveType.Cylinder, $"Resistor_Band{i}", root, rx + new Vector3(bandX[i], 0, 0), new Vector3(0.006f, 0.0007f, 0.006f), bands[i]);
                b.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            Rod("Resistor_LeadL", root, rx + new Vector3(-0.0085f, 0, 0), rx + new Vector3(-0.016f, 0, 0), 0.0004f, "Metal_Steel");
            Rod("Resistor_LeadR", root, rx + new Vector3(0.0085f, 0, 0), rx + new Vector3(0.016f, 0, 0), 0.0004f, "Metal_Steel");

            // 5 mm red LED with legs
            var lx = new Vector3(0.10f, 0, 0.0f);
            Rod("LED_LegA", root, lx + new Vector3(-0.0013f, top, 0), lx + new Vector3(-0.0013f, top + 0.012f, 0), 0.0003f, "Metal_Steel");
            Rod("LED_LegB", root, lx + new Vector3(0.0013f, top, 0), lx + new Vector3(0.0013f, top + 0.012f, 0), 0.0003f, "Metal_Steel");
            Part(PrimitiveType.Cylinder, "LED_Rim", root, lx + new Vector3(0, top + 0.0125f, 0), new Vector3(0.0058f, 0.0005f, 0.0058f), "LED_Red");
            Part(PrimitiveType.Cylinder, "LED_Body", root, lx + new Vector3(0, top + 0.0155f, 0), new Vector3(0.005f, 0.0028f, 0.005f), "LED_Red");
            var dome = Part(PrimitiveType.Sphere, "LED_Dome", root, lx + new Vector3(0, top + 0.0183f, 0), new Vector3(0.005f, 0.005f, 0.005f), "LED_Red");
            sim.ledDome = dome.GetComponent<Renderer>();

            var lightGo = new GameObject("LED_Light");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = lx + new Vector3(0, top + 0.02f, 0);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.1f, 0.05f);
            light.range = 0.4f;
            light.intensity = 0f;
            sim.ledLight = light;

            // wiring: red from + terminal, black back to - terminal
            float h = top + 0.0015f;
            Wire("Wire_Red1", root, "Plastic_Red",
                posT + new Vector3(0, 0.001f, 0), posT + new Vector3(0, 0.008f, 0), new Vector3(posT.x, h, -0.07f), new Vector3(contactA.x, h, -0.07f), contactA + new Vector3(0, -0.002f, 0));
            Wire("Wire_Red2", root, "Plastic_Red",
                contactB + new Vector3(0, -0.002f, 0), new Vector3(0.03f, h, -0.05f), new Vector3(0.03f, h, 0f), rx + new Vector3(-0.016f, 0, 0));
            Wire("Wire_Red3", root, "Plastic_Red",
                rx + new Vector3(0.016f, 0, 0), new Vector3(lx.x - 0.0013f, h, 0f) + new Vector3(-0.004f, 0, 0), lx + new Vector3(-0.0013f, top + 0.001f, 0));
            Wire("Wire_Black", root, "Plastic_Black",
                lx + new Vector3(0.0013f, top + 0.001f, 0), new Vector3(lx.x + 0.012f, h, 0f), new Vector3(lx.x + 0.012f, h, 0.085f),
                new Vector3(negT.x, h, 0.085f), new Vector3(negT.x, h, -0.02f), negT + new Vector3(0, 0.008f, 0.01f), negT + new Vector3(0, 0.001f, 0));

            // labels and readout (faces the person standing in front of the bench)
            var readout = Label("Readout", root, new Vector3(0, 0.075f, 0.09f), 0.0009f, Color.white);
            sim.readout = readout;
            Part(PrimitiveType.Cube, "Readout_Panel", root, new Vector3(0, 0.075f, 0.093f), new Vector3(0.2f, 0.05f, 0.002f), "Plastic_Black");
            Rod("Readout_Stand", root, new Vector3(0, top, 0.095f), new Vector3(0, 0.05f, 0.095f), 0.002f, "Metal_Steel");
            return sim;
        }

        // ---------- Disappearing cross ----------

        static ReactionBeaker BuildBeaker(Transform bench, Vector3 pos)
        {
            var root = new GameObject("Disappearing Cross").transform;
            root.SetParent(bench, false);
            root.localPosition = pos;
            var beaker = root.gameObject.AddComponent<ReactionBeaker>();

            // white paper with a black cross
            Part(PrimitiveType.Cube, "Paper", root, new Vector3(0, 0.0005f, 0), new Vector3(0.15f, 0.001f, 0.15f), "Paper_White");
            var c1 = Part(PrimitiveType.Cube, "Cross_A", root, new Vector3(0, 0.0012f, 0), new Vector3(0.09f, 0.0004f, 0.008f), "Ink_Black");
            c1.transform.localRotation = Quaternion.Euler(0, 45, 0);
            var c2 = Part(PrimitiveType.Cube, "Cross_B", root, new Vector3(0, 0.0012f, 0), new Vector3(0.09f, 0.0004f, 0.008f), "Ink_Black");
            c2.transform.localRotation = Quaternion.Euler(0, -45, 0);

            // 250 cm3 beaker: about 70 mm wide and 95 mm tall, thin glass walls
            const float outerR = 0.035f;
            const float height = 0.095f;
            var glass = new GameObject("Beaker_Glass").transform;
            glass.SetParent(root, false);
            glass.localPosition = new Vector3(0, 0.0015f, 0);
            Part(PrimitiveType.Cylinder, "Beaker_Base", glass, new Vector3(0, 0.0015f, 0), new Vector3(outerR * 2f, 0.0015f, outerR * 2f), "Glass_Clear");
            const int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var p = new Vector3(Mathf.Cos(a) * outerR, height * 0.5f, Mathf.Sin(a) * outerR);
                var wall = Part(PrimitiveType.Cube, $"Beaker_Wall{i}", glass, p, new Vector3(0.0016f, height, 2f * Mathf.PI * outerR / segments + 0.0005f), "Glass_Clear");
                wall.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            // rim and spout
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var p = new Vector3(Mathf.Cos(a) * outerR, height, Mathf.Sin(a) * outerR);
                var rim = Part(PrimitiveType.Cube, $"Beaker_Rim{i}", glass, p, new Vector3(0.0035f, 0.002f, 2f * Mathf.PI * outerR / segments + 0.0005f), "Glass_Clear");
                rim.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            // graduation marks (50, 100, 150, 200 cm3)
            for (int i = 1; i <= 4; i++)
            {
                float y = 0.003f + i * 50f * 1e-6f / (Mathf.PI * 0.0335f * 0.0335f);
                Part(PrimitiveType.Cube, $"Mark_{i * 50}", glass, new Vector3(0, y, -outerR - 0.0009f), new Vector3(0.012f, 0.0006f, 0.0002f), "Paper_White");
            }

            var liquid = Part(PrimitiveType.Cylinder, "Solution", glass, new Vector3(0, 0.02f, 0), Vector3.one * 0.06f, "Solution_Liquid");
            beaker.liquid = liquid.GetComponent<Renderer>();
            beaker.beakerInnerRadius = outerR - 0.0015f;

            var label = Label("Beaker_Label", root, new Vector3(0, 0.12f, 0), 0.0008f, Color.black);
            label.text = "Na\u2082S\u2082O\u2083 + HCl";
            return beaker;
        }

        static Stopwatch BuildStopwatch(Transform bench, Vector3 pos)
        {
            var root = new GameObject("Stopwatch").transform;
            root.SetParent(bench, false);
            root.localPosition = pos;
            root.localRotation = Quaternion.Euler(-15, 0, 0); // leaning back slightly so it can be read
            var sw = root.gameObject.AddComponent<Stopwatch>();
            Part(PrimitiveType.Cube, "Body", root, new Vector3(0, 0.04f, 0), new Vector3(0.065f, 0.08f, 0.018f), "Plastic_Black");
            Part(PrimitiveType.Cube, "Screen", root, new Vector3(0, 0.05f, -0.0092f), new Vector3(0.052f, 0.026f, 0.0006f), "LCD_Screen");
            Part(PrimitiveType.Cylinder, "Button_Start", root, new Vector3(-0.015f, 0.085f, 0), new Vector3(0.008f, 0.004f, 0.008f), "Metal_Steel");
            Part(PrimitiveType.Cylinder, "Button_Reset", root, new Vector3(0.015f, 0.085f, 0), new Vector3(0.008f, 0.004f, 0.008f), "Metal_Steel");
            var text = Label("Display", root, new Vector3(0, 0.05f, -0.0098f), 0.001f, new Color(0.05f, 0.05f, 0.05f));
            sw.display = text;
            return sw;
        }

        // ---------- Camera and lights ----------

        static LabCameraController SetupCameraAndLights()
        {
            var cam = Camera.main;
            cam.transform.position = new Vector3(0f, 1.45f, -0.25f);
            cam.transform.rotation = Quaternion.Euler(32f, 0f, 0f);
            cam.nearClipPlane = 0.005f;
            cam.fieldOfView = 45f;
            var controller = cam.gameObject.AddComponent<LabCameraController>();

            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.intensity = 0.6f;
                sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
                sun.shadows = LightShadows.None; // the ceiling would otherwise shade the whole room
            }

            // ceiling lights like a classroom lab
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject($"Ceiling_Light_{i + 1}");
                go.transform.position = new Vector3(i == 0 ? -0.8f : 0.8f, 2.6f, 0.4f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 5f;
                l.intensity = 3f;
                l.color = new Color(1f, 0.97f, 0.92f);
                l.shadows = LightShadows.Soft;
                Part(PrimitiveType.Cube, "Fitting", go.transform, new Vector3(0, 0.38f, 0), new Vector3(0.6f, 0.03f, 0.15f), "Wall_Paint");
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.57f, 0.6f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.2f);
            return controller;
        }

        static void AddSceneToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
