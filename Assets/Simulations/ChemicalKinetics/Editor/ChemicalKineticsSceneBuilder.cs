using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Adilisha.Sim.ChemicalKinetics;

namespace Adilisha.Sim.ChemicalKinetics.Editor
{
    public static class ChemicalKineticsSceneBuilder
    {
        const string Root = "Assets/Simulations/ChemicalKinetics";
        const string ScenePath = Root + "/Scenes/ChemicalKinetics.unity";
        const string MaterialsPath = Root + "/Art/Materials";
        const string LogoPath = Root + "/Art/Adilisha_Organization_Logo.png";

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem("Adilisha/Scenes/Build Chemical Kinetics Field Lab")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[ChemicalKinetics] Stop Play Mode before building the scene.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            System.IO.Directory.CreateDirectory(Root + "/Scenes");
            System.IO.Directory.CreateDirectory(MaterialsPath);
            AssetDatabase.Refresh();
            CreateMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildField();
            var table = BuildFieldStation();
            var beaker = BuildApparatus(table);
            var camera = SetupCameraAndLighting();

            var controller = new GameObject("Chemical Kinetics Controller").AddComponent<ChemicalKineticsController>();
            controller.beaker = beaker;
            controller.experimentCamera = camera;
            controller.timerDisplay = GameObject.Find("Stopwatch Display").GetComponent<TextMesh>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChemicalKinetics] Field lab scene created at {ScenePath}.");
        }

        static void CreateMaterials()
        {
            Materials.Clear();
            Material("Grass", new Color(0.22f, 0.36f, 0.16f), 0.05f);
            Material("Hill", new Color(0.32f, 0.43f, 0.25f), 0.05f);
            Material("Canopy", new Color(0.08f, 0.25f, 0.36f), 0.15f);
            Material("CanopyTrim", new Color(0.9f, 0.55f, 0.12f), 0.25f);
            Material("Wood", new Color(0.38f, 0.25f, 0.15f), 0.25f);
            Material("Worktop", new Color(0.77f, 0.79f, 0.73f), 0.35f);
            Material("Metal", new Color(0.36f, 0.4f, 0.42f), 0.7f);
            Material("White", new Color(0.94f, 0.94f, 0.88f), 0.2f);
            Material("Black", new Color(0.025f, 0.03f, 0.035f), 0.2f);
            Material("Blue", new Color(0.08f, 0.38f, 0.72f), 0.35f);
            Material("Orange", new Color(0.92f, 0.34f, 0.07f), 0.3f);
            Material("Glass", new Color(0.82f, 0.93f, 0.97f, 0.18f), 0.9f, true);
            Material("Solution", new Color(0.8f, 0.9f, 0.95f, 0.3f), 0.95f, true);
            Material("LCD", new Color(0.64f, 0.72f, 0.58f), 0.6f);
            Material("Sign", new Color(0.96f, 0.95f, 0.88f), 0.1f);
            CreateLogoMaterial();
            AssetDatabase.SaveAssets();
        }

        static void CreateLogoMaterial()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);
            if (texture == null)
                throw new System.InvalidOperationException($"Field lab logo not found at {LogoPath}.");
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                throw new System.InvalidOperationException("Universal Render Pipeline/Unlit shader not found.");

            const string path = MaterialsPath + "/BrandLogo.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            Materials.Add("BrandLogo", material);
        }

        static Material Material(string name, Color color, float smoothness, bool transparent = false)
        {
            string path = $"{MaterialsPath}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new System.InvalidOperationException("Universal Render Pipeline/Lit shader not found.");

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smoothness);
            if (transparent)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                material.SetFloat("_Surface", 0f);
                material.SetOverrideTag("RenderType", "Opaque");
                material.SetFloat("_SrcBlend", (float)BlendMode.One);
                material.SetFloat("_DstBlend", (float)BlendMode.Zero);
                material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                material.SetFloat("_DstBlendAlpha", (float)BlendMode.Zero);
                material.SetFloat("_ZWrite", 1f);
                material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = -1;
            }

            EditorUtility.SetDirty(material);
            Materials.Add(name, material);
            return material;
        }

        static void BuildField()
        {
            Part(PrimitiveType.Cube, "Open Grass Field", null, new Vector3(0f, -0.2f, 0f), new Vector3(50f, 0.4f, 50f), "Grass");
            for (int i = 0; i < 7; i++)
            {
                float x = -16f + i * 5.3f;
                float depth = 11f + (i % 3) * 1.4f;
                Part(PrimitiveType.Sphere, $"Distant Hill {i + 1}", null,
                    new Vector3(x, 1.2f, depth), new Vector3(11f, 4f + (i % 2), 5f), "Hill");
            }
        }

        static Transform BuildFieldStation()
        {
            var station = new GameObject("Field Chemistry Station").transform;

            Part(PrimitiveType.Cube, "Field Table Top", station, new Vector3(0f, 0.91f, 0.45f),
                new Vector3(2.8f, 0.12f, 1.25f), "Worktop");
            foreach (float x in new[] { -1.2f, 1.2f })
                foreach (float z in new[] { -0.05f, 0.95f })
                    Part(PrimitiveType.Cube, "Table Leg", station, new Vector3(x, 0.44f, z),
                        new Vector3(0.09f, 0.88f, 0.09f), "Metal");
            Part(PrimitiveType.Cube, "Front Table Apron", station, new Vector3(0f, 0.66f, -0.03f),
                new Vector3(2.45f, 0.18f, 0.08f), "Wood");

            foreach (float x in new[] { -1.65f, 1.65f })
                foreach (float z in new[] { -0.3f, 1.35f })
                {
                    Part(PrimitiveType.Cylinder, "Canopy Pole", station, new Vector3(x, 1.55f, z),
                        new Vector3(0.045f, 1.55f, 0.045f), "Metal");
                }
            Part(PrimitiveType.Cube, "Field Canopy", station, new Vector3(0f, 3.08f, 0.52f),
                new Vector3(3.65f, 0.12f, 2.0f), "Canopy");
            Part(PrimitiveType.Cube, "Canopy Front Trim", station, new Vector3(0f, 3.0f, -0.48f),
                new Vector3(3.65f, 0.09f, 0.08f), "CanopyTrim");

            Part(PrimitiveType.Cube, "Field Station Sign", station, new Vector3(0f, 2.24f, 1.42f),
                new Vector3(2.65f, 0.72f, 0.08f), "Sign");
            var logo = Part(PrimitiveType.Quad, "Adilisha STEM Lab Logo", station,
                new Vector3(0f, 2.36f, 1.365f), new Vector3(1.7f, 0.54f, 1f), "BrandLogo");
            logo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Label("Field Station Subheading", station, new Vector3(0f, 2.05f, 1.365f),
                "CHEMICAL KINETICS  |  FIELD PRACTICAL", 0.0065f, new Color(0.12f, 0.15f, 0.17f));

            Part(PrimitiveType.Cube, "Equipment Case", station, new Vector3(-1.0f, 1.08f, 0.78f),
                new Vector3(0.3f, 0.18f, 0.3f), "Orange");
            Part(PrimitiveType.Cylinder, "Rinse Bottle", station, new Vector3(1.05f, 1.13f, 0.72f),
                new Vector3(0.12f, 0.25f, 0.12f), "Blue");
            Part(PrimitiveType.Cube, "Safety Goggles Frame", station, new Vector3(1.05f, 1.0f, 0.32f),
                new Vector3(0.22f, 0.025f, 0.07f), "Black");
            return station;
        }

        static FieldReactionBeaker BuildApparatus(Transform station)
        {
            var root = new GameObject("Disappearing Cross Beaker").transform;
            root.SetParent(station, false);
            root.localPosition = new Vector3(-0.15f, 0.975f, 0.25f);
            var beaker = root.gameObject.AddComponent<FieldReactionBeaker>();

            Part(PrimitiveType.Cube, "Cross Paper", root, new Vector3(0f, 0.001f, 0f),
                new Vector3(0.15f, 0.001f, 0.15f), "White");
            Part(PrimitiveType.Cube, "Cross Horizontal", root, new Vector3(0f, 0.002f, 0f),
                new Vector3(0.09f, 0.001f, 0.009f), "Black");
            Part(PrimitiveType.Cube, "Cross Vertical", root, new Vector3(0f, 0.002f, 0f),
                new Vector3(0.009f, 0.001f, 0.09f), "Black");
            Part(PrimitiveType.Cylinder, "Beaker Glass", root, new Vector3(0f, 0.048f, 0f),
                new Vector3(0.07f, 0.045f, 0.07f), "Glass");
            Part(PrimitiveType.Cylinder, "Beaker Rim", root, new Vector3(0f, 0.094f, 0f),
                new Vector3(0.073f, 0.002f, 0.073f), "Glass");
            var liquid = Part(PrimitiveType.Cylinder, "Reaction Solution", root, Vector3.zero,
                new Vector3(0.064f, 0.02f, 0.064f), "Solution");
            beaker.liquid = liquid.GetComponent<Renderer>();
            beaker.beakerInnerRadius = 0.032f;

            var timer = new GameObject("Stopwatch Display");
            timer.transform.SetParent(station, false);
            timer.transform.localPosition = new Vector3(0.8f, 1.12f, -0.06f);
            timer.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = timer.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            timer.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.fontSize = 100;
            text.characterSize = 0.0015f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = Color.black;
            text.text = "00:00.0";
            return beaker;
        }

        static Camera SetupCameraAndLighting()
        {
            var camera = Camera.main;
            if (camera == null) throw new System.InvalidOperationException("Default scene camera was not created.");
            camera.transform.position = new Vector3(2.2f, 2.05f, -3.2f);
            camera.transform.LookAt(new Vector3(0f, 1.35f, 0.55f));
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.56f, 0.76f, 0.88f);

            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.name = "Field Sun";
                sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
                sun.color = new Color(1f, 0.94f, 0.82f);
                sun.intensity = 1.3f;
                sun.shadows = LightShadows.Soft;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.63f, 0.72f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.55f, 0.43f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.33f, 0.22f);
            return camera;
        }

        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 position,
            Vector3 scale, string materialName)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            if (parent != null) part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = Materials[materialName];
            var collider = part.GetComponent<Collider>();
            if (collider != null) Object.DestroyImmediate(collider);
            return part;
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

    }
}
