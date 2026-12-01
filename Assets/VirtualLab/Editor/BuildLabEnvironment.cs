using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VirtualLab.EditorTools
{
    /// <summary>
    /// Menu: Tools > Virtual Lab > Build Lab Environment
    /// Builds a realistic school science laboratory (10 m x 8 m) with photo-based PBR materials:
    /// terrazzo floor, painted plaster walls, ceiling tiles with light panels, windows with daylight,
    /// student island benches, teacher's demonstration bench, whiteboard, wall counter with sink,
    /// tiled splashback, shelves of glassware, fume hood, door, fire extinguisher and safety sign.
    /// Textures are CC0 from ambientCG.com, sky is CC0 from polyhaven.com.
    /// </summary>
    public static class BuildLabEnvironment
    {
        const string Root = "Assets/VirtualLab";
        const string TexFolder = Root + "/Textures";
        const string MatFolder = Root + "/Materials/Environment";
        const string GenFolder = Root + "/Generated";
        const string ScenePath = Root + "/Scenes/LabEnvironment.unity";
        // large whiteboard: Adilisha STEM Labs logo filling the board (4096 x 1536, matches the 3.2 x 1.2 m board)
        const string BoardLogoPath = TexFolder + "/Whiteboard_Adilisha.png";
        // small board beside it: periodic table (3072 x 2048, matches the 1.2 x 0.8 m board)
        const string PeriodicTablePath = TexFolder + "/SmallBoard_PeriodicTable.png";
        const string PeriodicTableMaterialPath = MatFolder + "/Periodic_Table_Board.mat";
        const string BoardLogoMaterialPath = MatFolder + "/Adilisha_Board_Logo.mat";

        // room size
        const float RoomX = 5f;     // half width  (x from -5 to 5)
        const float RoomZ = 4f;     // half depth  (z from -4 to 4)
        const float RoomH = 3.2f;   // ceiling height
        const float Wall = 0.2f;    // wall thickness

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly List<Mesh> meshes = new List<Mesh>();
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        [MenuItem("Tools/Virtual Lab/Build Lab Environment")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            System.IO.Directory.CreateDirectory(MatFolder);
            System.IO.Directory.CreateDirectory(GenFolder);
            System.IO.Directory.CreateDirectory(Root + "/Scenes");
            AssetDatabase.Refresh();

            FixTextureImports();
            CreateMaterials();
            meshes.Clear();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var env = new GameObject("Lab Environment").transform;
            BuildShell(env);
            BuildWindows(env);
            BuildDoorSide(env);
            BuildFrontWall(env);
            BuildBackCounter(env);
            BuildFumeHood(env, new Vector3(4.05f, 0f, 3.55f));
            var benches = new List<Transform>();
            benches.Add(BuildIslandBench(env, "Student Bench 1", new Vector3(-2.2f, 0f, -0.6f)));
            benches.Add(BuildIslandBench(env, "Student Bench 2", new Vector3(1.0f, 0f, -0.6f)));
            benches.Add(BuildIslandBench(env, "Student Bench 3", new Vector3(-2.2f, 0f, 1.7f)));
            benches.Add(BuildIslandBench(env, "Student Bench 4", new Vector3(1.0f, 0f, 1.7f)));
            var teacher = BuildTeacherBench(env, new Vector3(0f, 0f, -2.75f));
            BuildCeilingLights(env);
            SetupSunSkyAndPost();
            MarkStatic(env.gameObject);

            var viewer = SetupCamera(env, benches[0], teacher);

            SaveMeshes();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild();
            Selection.activeGameObject = viewer;
            Debug.Log("[VirtualLab] Lab environment built and saved to " + ScenePath + ". Press Play.");
        }

        // =====================================================================
        // Textures and materials
        // =====================================================================

        static void FixTextureImports()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool changed = false;
                if (path.Contains("_Normal") && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    changed = true;
                }
                if (path.Contains("_MetalSmooth") && imp.sRGBTexture)
                {
                    imp.sRGBTexture = false;
                    changed = true;
                }
                if (imp.anisoLevel < 8) { imp.anisoLevel = 8; changed = true; }
                if (changed) imp.SaveAndReimport();
            }
        }

        static Texture2D Tex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexFolder}/{file}");

        static Material NewMat(string name)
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

        /// <summary>Photo-based material. tileMeters = how many metres one copy of the texture covers.</summary>
        static Material Textured(string name, string set, float tileMeters, Color tint, float smoothScale = 1f, float bump = 1f)
        {
            var m = NewMat(name);
            Opaque(m);
            var albedo = Tex($"{set}_Albedo.jpg");
            var normal = Tex($"{set}_Normal.jpg");
            var ms = Tex($"{set}_MetalSmooth.png");
            m.SetTexture("_BaseMap", albedo);
            m.SetColor("_BaseColor", tint);
            m.SetTextureScale("_BaseMap", Vector2.one / tileMeters);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", bump);
                m.EnableKeyword("_NORMALMAP");
            }
            if (ms != null)
            {
                m.SetTexture("_MetallicGlossMap", ms);
                m.SetFloat("_Smoothness", smoothScale);
                m.SetFloat("_SmoothnessTextureChannel", 0f); // metallic map alpha
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Plain(string name, Color color, float metallic, float smoothness)
        {
            var m = NewMat(name);
            Opaque(m);
            m.SetTexture("_BaseMap", null);
            m.SetTexture("_BumpMap", null);
            m.SetTexture("_MetallicGlossMap", null);
            m.DisableKeyword("_NORMALMAP");
            m.DisableKeyword("_METALLICSPECGLOSSMAP");
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Glass(string name, Color color, float smoothness = 0.97f)
        {
            var m = NewMat(name);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Emissive(string name, Color color, float intensity)
        {
            var m = Plain(name, color, 0f, 0.2f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Opaque(Material m)
        {
            m.SetFloat("_Surface", 0f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_EMISSION");
            m.renderQueue = -1;
        }

        static void CreateMaterials()
        {
            mats.Clear();
            Textured("Floor", "Floor_Terrazzo", 1.5f, new Color(0.92f, 0.92f, 0.92f), 0.9f, 0.6f);
            Textured("Walls", "Wall_Plaster", 2.0f, new Color(0.93f, 0.94f, 0.92f), 0.6f, 0.5f);
            Textured("Ceiling", "Ceiling_Tiles", 1.2f, Color.white, 0.5f, 0.6f);
            Textured("Splashback", "Wall_Tiles", 0.6f, Color.white, 1f, 1f);
            Textured("Cabinet Wood", "Cabinet_Wood", 1.0f, new Color(1f, 0.95f, 0.9f), 0.8f, 0.6f);
            Textured("Brushed Steel", "Steel_Brushed", 0.5f, Color.white, 1f, 0.4f);

            Plain("Epoxy Worktop", new Color(0.045f, 0.05f, 0.055f), 0f, 0.82f);   // black chemical-resistant resin
            Plain("Plinth", new Color(0.08f, 0.08f, 0.09f), 0f, 0.3f);
            Plain("White Metal", new Color(0.88f, 0.89f, 0.9f), 0.2f, 0.6f);       // powder-coated fume hood
            Plain("Window Frame", new Color(0.82f, 0.83f, 0.84f), 0.6f, 0.55f);    // anodised aluminium
            Plain("Door Wood", new Color(0.45f, 0.3f, 0.18f), 0f, 0.4f);
            Plain("Whiteboard", new Color(0.97f, 0.97f, 0.97f), 0f, 0.92f);
            Plain("Black Plastic", new Color(0.03f, 0.03f, 0.035f), 0f, 0.55f);
            Plain("Stool Seat", new Color(0.12f, 0.18f, 0.32f), 0f, 0.45f);
            Plain("Red Paint", new Color(0.7f, 0.04f, 0.03f), 0.3f, 0.7f);
            Plain("Green Sign", new Color(0.0f, 0.5f, 0.25f), 0f, 0.3f);
            Plain("Yellow Sign", new Color(0.95f, 0.78f, 0.05f), 0f, 0.3f);
            Plain("Label Paper", new Color(0.95f, 0.95f, 0.92f), 0f, 0.2f);
            Plain("Rack Wood", new Color(0.62f, 0.45f, 0.28f), 0f, 0.35f);
            Plain("Sink Basin", new Color(0.55f, 0.56f, 0.58f), 1f, 0.75f);
            Plain("Hood Interior", new Color(0.7f, 0.72f, 0.72f), 0f, 0.4f);

            mats["Adilisha Board Logo"] = BoardArtMaterial(BoardLogoPath, BoardLogoMaterialPath);
            mats["Periodic Table Board"] = BoardArtMaterial(PeriodicTablePath, PeriodicTableMaterialPath);

            Glass("Window Glass", new Color(0.85f, 0.93f, 0.97f, 0.12f));
            Glass("Lab Glass", new Color(0.9f, 0.96f, 0.98f, 0.2f));
            Glass("Amber Glass", new Color(0.45f, 0.22f, 0.05f, 0.75f), 0.9f);
            Glass("Liquid Blue", new Color(0.1f, 0.35f, 0.85f, 0.65f), 0.95f);
            Glass("Liquid Green", new Color(0.15f, 0.7f, 0.25f, 0.6f), 0.95f);
            Glass("Liquid Clear", new Color(0.8f, 0.9f, 0.95f, 0.3f), 0.95f);
            Glass("Liquid Orange", new Color(0.95f, 0.45f, 0.05f, 0.65f), 0.95f);
            Glass("Liquid Purple", new Color(0.45f, 0.1f, 0.6f, 0.65f), 0.95f);

            Emissive("Light Panel", new Color(1f, 0.98f, 0.94f), 2.2f);

            AssetDatabase.SaveAssets();
        }

        // =====================================================================
        // Geometry helpers
        // =====================================================================

        /// <summary>
        /// A box whose texture coordinates are in metres, so textures keep the same size
        /// on every surface instead of stretching.
        /// </summary>
        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, string mat, bool collider = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, go.transform.position);
            go.AddComponent<MeshRenderer>().sharedMaterial = mats[mat];
            if (collider) go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        static Mesh BoxMesh(Vector3 size, Vector3 worldCenter)
        {
            Vector3 h = size * 0.5f;
            var faces = new (Vector3 n, Vector3 u, Vector3 v)[]
            {
                (Vector3.back,    Vector3.right, Vector3.up),
                (Vector3.forward, Vector3.left,  Vector3.up),
                (Vector3.right,   Vector3.forward, Vector3.up),
                (Vector3.left,    Vector3.back,  Vector3.up),
                (Vector3.up,      Vector3.right, Vector3.forward),
                (Vector3.down,    Vector3.right, Vector3.back),
            };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (var f in faces)
            {
                float hn = Mathf.Abs(Vector3.Dot(h, f.n));
                float hu = Mathf.Abs(Vector3.Dot(h, f.u));
                float hv = Mathf.Abs(Vector3.Dot(h, f.v));
                int start = verts.Count;
                Vector2[] corners = { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) };
                foreach (var c in corners)
                {
                    Vector3 p = f.n * hn + f.u * (c.x * hu) + f.v * (c.y * hv);
                    verts.Add(p);
                    norms.Add(f.n);
                    Vector3 w = worldCenter + p; // world-aligned so neighbouring pieces line up
                    uvs.Add(new Vector2(Vector3.Dot(w, f.u), Vector3.Dot(w, f.v)));
                }
                tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
            var mesh = new Mesh { name = "Box" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            meshes.Add(mesh);
            return mesh;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, string mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
            go.GetComponent<Renderer>().sharedMaterial = mats[mat];
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static void Rod(string name, Transform parent, Vector3 a, Vector3 b, float radius, string mat)
        {
            var go = Prim(PrimitiveType.Cylinder, name, parent, (a + b) * 0.5f, Vector3.one, mat);
            Vector3 d = b - a;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            go.transform.localScale = new Vector3(radius * 2f, d.magnitude * 0.5f, radius * 2f);
        }

        static Transform Group(string name, Transform parent, Vector3 pos, float yaw = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }

        static TextMesh Text(string name, Transform parent, Vector3 pos, string text, float size, Color color, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var tm = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            tm.fontSize = 100;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            return tm;
        }

        // =====================================================================
        // Room
        // =====================================================================

        static void BuildShell(Transform env)
        {
            var shell = Group("Room", env, Vector3.zero);
            Box("Floor", shell, new Vector3(0, -0.05f, 0), new Vector3(RoomX * 2, 0.1f, RoomZ * 2), "Floor", true);
            Box("Ceiling", shell, new Vector3(0, RoomH + 0.05f, 0), new Vector3(RoomX * 2, 0.1f, RoomZ * 2), "Ceiling");
            // back wall (z = +4) and front wall (z = -4) are solid; front wall details are added separately
            Box("Wall Back", shell, new Vector3(0, RoomH / 2, RoomZ + Wall / 2), new Vector3(RoomX * 2 + Wall * 2, RoomH, Wall), "Walls", true);
            Box("Wall Front", shell, new Vector3(0, RoomH / 2, -RoomZ - Wall / 2), new Vector3(RoomX * 2 + Wall * 2, RoomH, Wall), "Walls", true);

            // skirting boards
            Box("Skirting Back", shell, new Vector3(0, 0.05f, RoomZ - 0.006f), new Vector3(RoomX * 2, 0.1f, 0.012f), "Plinth");
            Box("Skirting Front", shell, new Vector3(0, 0.05f, -RoomZ + 0.006f), new Vector3(RoomX * 2, 0.1f, 0.012f), "Plinth");
            Box("Skirting Left", shell, new Vector3(-RoomX + 0.006f, 0.05f, 0), new Vector3(0.012f, 0.1f, RoomZ * 2), "Plinth");
            Box("Skirting Right", shell, new Vector3(RoomX - 0.006f, 0.05f, 0), new Vector3(0.012f, 0.1f, RoomZ * 2), "Plinth");
        }

        static void BuildWindows(Transform env)
        {
            // left wall (x = -5) with three large windows
            var w = Group("Window Wall", env, Vector3.zero);
            float x = -RoomX - Wall / 2;
            const float sill = 1.0f, top = 2.45f;
            float[,] openings = { { -2.8f, -1.2f }, { -0.8f, 0.8f }, { 1.2f, 2.8f } };

            Box("Below Windows", w, new Vector3(x, sill / 2, 0), new Vector3(Wall, sill, RoomZ * 2), "Walls", true);
            Box("Above Windows", w, new Vector3(x, (top + RoomH) / 2, 0), new Vector3(Wall, RoomH - top, RoomZ * 2), "Walls");

            float prev = -RoomZ;
            for (int i = 0; i < 3; i++)
            {
                float z0 = openings[i, 0], z1 = openings[i, 1];
                Box($"Pier {i}", w, new Vector3(x, (sill + top) / 2, (prev + z0) / 2), new Vector3(Wall, top - sill, z0 - prev), "Walls", true);
                prev = z1;

                float zc = (z0 + z1) / 2, width = z1 - z0, hgt = top - sill;
                var win = Group($"Window {i + 1}", w, new Vector3(x, sill, zc));
                const float f = 0.05f;
                Box("Frame Bottom", win, new Vector3(0, f / 2, 0), new Vector3(0.12f, f, width), "Window Frame");
                Box("Frame Top", win, new Vector3(0, hgt - f / 2, 0), new Vector3(0.12f, f, width), "Window Frame");
                Box("Frame Left", win, new Vector3(0, hgt / 2, -width / 2 + f / 2), new Vector3(0.12f, hgt, f), "Window Frame");
                Box("Frame Right", win, new Vector3(0, hgt / 2, width / 2 - f / 2), new Vector3(0.12f, hgt, f), "Window Frame");
                Box("Mullion", win, new Vector3(0, hgt / 2, 0), new Vector3(0.08f, hgt, 0.04f), "Window Frame");
                Box("Transom", win, new Vector3(0, hgt * 0.72f, 0), new Vector3(0.08f, 0.04f, width), "Window Frame");
                Box("Glass", win, new Vector3(0, hgt / 2, 0), new Vector3(0.01f, hgt, width), "Window Glass");
                Box("Sill", win, new Vector3(Wall / 2 + 0.06f, -0.015f, 0), new Vector3(0.16f, 0.03f, width + 0.1f), "Epoxy Worktop");
            }
            Box("Pier 3", w, new Vector3(x, (sill + top) / 2, (prev + RoomZ) / 2), new Vector3(Wall, top - sill, RoomZ - prev), "Walls", true);
        }

        static void BuildDoorSide(Transform env)
        {
            // right wall (x = +5) with a door, fire extinguisher and a safety sign
            var w = Group("Door Wall", env, Vector3.zero);
            float x = RoomX + Wall / 2;
            const float d0 = -3.0f, d1 = -2.0f, dh = 2.1f;
            Box("Wall Right A", w, new Vector3(x, RoomH / 2, (-RoomZ + d0) / 2), new Vector3(Wall, RoomH, d0 + RoomZ), "Walls", true);
            Box("Wall Right B", w, new Vector3(x, RoomH / 2, (d1 + RoomZ) / 2), new Vector3(Wall, RoomH, RoomZ - d1), "Walls", true);
            Box("Above Door", w, new Vector3(x, (dh + RoomH) / 2, (d0 + d1) / 2), new Vector3(Wall, RoomH - dh, d1 - d0), "Walls");

            var door = Group("Door", w, new Vector3(RoomX - 0.03f, 0, (d0 + d1) / 2));
            Box("Door Leaf", door, new Vector3(0, dh / 2, 0), new Vector3(0.045f, dh - 0.01f, d1 - d0 - 0.02f), "Door Wood");
            Box("Frame L", door, new Vector3(-0.02f, dh / 2, -(d1 - d0) / 2 - 0.03f), new Vector3(0.06f, dh, 0.06f), "Window Frame");
            Box("Frame R", door, new Vector3(-0.02f, dh / 2, (d1 - d0) / 2 + 0.03f), new Vector3(0.06f, dh, 0.06f), "Window Frame");
            Box("Frame T", door, new Vector3(-0.02f, dh + 0.03f, 0), new Vector3(0.06f, 0.06f, d1 - d0 + 0.12f), "Window Frame");
            Box("Vision Panel", door, new Vector3(-0.024f, 1.5f, 0.15f), new Vector3(0.005f, 0.5f, 0.15f), "Window Glass");
            Rod("Handle", door, new Vector3(-0.07f, 1.0f, 0.38f), new Vector3(-0.07f, 1.0f, 0.22f), 0.012f, "Brushed Steel");
            Rod("Handle Post", door, new Vector3(-0.025f, 1.0f, 0.38f), new Vector3(-0.07f, 1.0f, 0.38f), 0.01f, "Brushed Steel");
            var exit = Box("Exit Sign", door, new Vector3(-0.03f, dh + 0.25f, 0), new Vector3(0.02f, 0.15f, 0.4f), "Green Sign");
            Text("Exit Text", exit.transform.parent, new Vector3(-0.045f, dh + 0.25f, 0), "EXIT", 0.012f, Color.white, 90f);

            // fire extinguisher on a bracket
            var fe = Group("Fire Extinguisher", w, new Vector3(RoomX - 0.12f, 0, -1.55f));
            Prim(PrimitiveType.Cylinder, "Body", fe, new Vector3(0, 0.62f, 0), new Vector3(0.16f, 0.25f, 0.16f), "Red Paint");
            Prim(PrimitiveType.Sphere, "Top", fe, new Vector3(0, 0.87f, 0), new Vector3(0.16f, 0.08f, 0.16f), "Red Paint");
            Prim(PrimitiveType.Cylinder, "Valve", fe, new Vector3(0, 0.93f, 0), new Vector3(0.04f, 0.04f, 0.04f), "Black Plastic");
            Box("Bracket", fe, new Vector3(0.09f, 0.7f, 0), new Vector3(0.02f, 0.3f, 0.1f), "Brushed Steel");

            // safety sign
            Box("Safety Sign", w, new Vector3(RoomX - 0.012f, 1.7f, 0.5f), new Vector3(0.01f, 0.6f, 0.45f), "Yellow Sign");
            Text("Sign Text", w, new Vector3(RoomX - 0.02f, 1.7f, 0.5f), "LAB SAFETY\n\nWear goggles\nNo food or drink\nReport spills\nWash hands", 0.0045f, Color.black, 90f);
        }

        /// Glossy whiteboard material showing a picture; makes sure the picture imports sharp.
        static Material BoardArtMaterial(string texPath, string matPath)
        {
            if (AssetImporter.GetAtPath(texPath) is TextureImporter imp)
            {
                bool changed = false;
                if (imp.maxTextureSize < 4096) { imp.maxTextureSize = 4096; changed = true; }
                if (imp.textureCompression != TextureImporterCompression.CompressedHQ) { imp.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }
                if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; changed = true; }
                if (imp.anisoLevel < 8) { imp.anisoLevel = 8; changed = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (changed) imp.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
                throw new System.InvalidOperationException($"Board picture not found at {texPath}.");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new System.InvalidOperationException("Universal Render Pipeline/Lit shader not found.");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.75f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildFrontWall(Transform env)
        {
            // whiteboard on the front wall (z = -4), facing into the room
            var fw = Group("Front Wall Fittings", env, new Vector3(0, 0, -RoomZ));
            Box("Whiteboard", fw, new Vector3(0, 1.6f, 0.015f), new Vector3(3.2f, 1.2f, 0.02f), "Whiteboard");
            Box("Board Frame Top", fw, new Vector3(0, 2.215f, 0.02f), new Vector3(3.25f, 0.03f, 0.03f), "Window Frame");
            Box("Board Frame Bottom", fw, new Vector3(0, 0.985f, 0.02f), new Vector3(3.25f, 0.03f, 0.03f), "Window Frame");
            Box("Board Frame L", fw, new Vector3(-1.615f, 1.6f, 0.02f), new Vector3(0.03f, 1.26f, 0.03f), "Window Frame");
            Box("Board Frame R", fw, new Vector3(1.615f, 1.6f, 0.02f), new Vector3(0.03f, 1.26f, 0.03f), "Window Frame");
            Box("Pen Tray", fw, new Vector3(0, 0.96f, 0.06f), new Vector3(1.2f, 0.02f, 0.08f), "Window Frame");
            // large board: Adilisha STEM Labs logo across the whole board
            BoardArt("Board Adilisha Logo", fw, new Vector3(0, 1.6f, 0.027f), new Vector2(3.16f, 1.185f), mats["Adilisha Board Logo"]);

            // small board beside it: periodic table, with a frame like the big board
            Box("Periodic Table Board", fw, new Vector3(-3.4f, 1.7f, 0.015f), new Vector3(1.2f, 0.8f, 0.02f), "Whiteboard");
            Box("PT Frame Top", fw, new Vector3(-3.4f, 2.115f, 0.02f), new Vector3(1.25f, 0.03f, 0.03f), "Window Frame");
            Box("PT Frame Bottom", fw, new Vector3(-3.4f, 1.285f, 0.02f), new Vector3(1.25f, 0.03f, 0.03f), "Window Frame");
            Box("PT Frame L", fw, new Vector3(-4.015f, 1.7f, 0.02f), new Vector3(0.03f, 0.86f, 0.03f), "Window Frame");
            Box("PT Frame R", fw, new Vector3(-2.785f, 1.7f, 0.02f), new Vector3(0.03f, 0.86f, 0.03f), "Window Frame");
            BoardArt("Board Periodic Table", fw, new Vector3(-3.4f, 1.7f, 0.027f), new Vector2(1.185f, 0.79f), mats["Periodic Table Board"]);
        }

        /// A picture laid on a board face. A Quad's visible side faces -Z, so it is turned 180 degrees to face into the room (+Z).
        static void BoardArt(string name, Transform parent, Vector3 pos, Vector2 size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.DestroyImmediate(q.GetComponent<Collider>());
        }

        // =====================================================================
        // Furniture
        // =====================================================================

        static void Cabinet(Transform parent, string name, Vector3 center, Vector3 size, int doors, bool handlesFront, bool handlesBack)
        {
            // carcass in wood on a dark plinth, with door gaps and steel handles
            Box(name + " Plinth", parent, new Vector3(center.x, 0.05f, center.z), new Vector3(size.x - 0.06f, 0.1f, size.z - 0.06f), "Plinth");
            Box(name, parent, new Vector3(center.x, 0.1f + (size.y - 0.1f) / 2, center.z), new Vector3(size.x, size.y - 0.1f, size.z), "Cabinet Wood", true);
            float doorW = size.x / doors;
            for (int i = 0; i < doors; i++)
            {
                float dx = center.x - size.x / 2 + doorW * (i + 0.5f);
                if (handlesFront)
                {
                    Box($"{name} Gap F{i}", parent, new Vector3(center.x - size.x / 2 + doorW * i, 0.1f + (size.y - 0.1f) / 2, center.z - size.z / 2 - 0.001f), new Vector3(0.004f, size.y - 0.12f, 0.003f), "Plinth");
                    Rod($"{name} Handle F{i}", parent, new Vector3(dx - 0.07f, size.y - 0.12f, center.z - size.z / 2 - 0.03f), new Vector3(dx + 0.07f, size.y - 0.12f, center.z - size.z / 2 - 0.03f), 0.007f, "Brushed Steel");
                    Box($"{name} Drawer Line F{i}", parent, new Vector3(dx, size.y - 0.2f, center.z - size.z / 2 - 0.001f), new Vector3(doorW - 0.01f, 0.004f, 0.003f), "Plinth");
                }
                if (handlesBack)
                {
                    Box($"{name} Gap B{i}", parent, new Vector3(center.x - size.x / 2 + doorW * i, 0.1f + (size.y - 0.1f) / 2, center.z + size.z / 2 + 0.001f), new Vector3(0.004f, size.y - 0.12f, 0.003f), "Plinth");
                    Rod($"{name} Handle B{i}", parent, new Vector3(dx - 0.07f, size.y - 0.12f, center.z + size.z / 2 + 0.03f), new Vector3(dx + 0.07f, size.y - 0.12f, center.z + size.z / 2 + 0.03f), 0.007f, "Brushed Steel");
                    Box($"{name} Drawer Line B{i}", parent, new Vector3(dx, size.y - 0.2f, center.z + size.z / 2 + 0.001f), new Vector3(doorW - 0.01f, 0.004f, 0.003f), "Plinth");
                }
            }
        }

        static Transform BuildIslandBench(Transform env, string name, Vector3 pos)
        {
            var b = Group(name, env, pos);
            const float L = 2.4f, D = 1.2f, H = 0.9f;
            Cabinet(b, "Cabinets", new Vector3(0, 0, 0), new Vector3(L - 0.1f, H - 0.03f, D - 0.1f), 6, true, true);
            Box("Worktop", b, new Vector3(0, H - 0.015f, 0), new Vector3(L, 0.03f, D), "Epoxy Worktop", true);

            // service spine down the middle: gas taps, sockets and a reagent shelf
            Box("Spine", b, new Vector3(0, H + 0.1f, 0), new Vector3(L - 0.2f, 0.2f, 0.12f), "White Metal");
            for (int i = 0; i < 3; i++)
            {
                float x = -0.8f + i * 0.8f;
                foreach (float side in new[] { -1f, 1f })
                {
                    Rod($"Gas Tap {i}{side}", b, new Vector3(x - 0.12f, H + 0.12f, side * 0.06f), new Vector3(x - 0.12f, H + 0.12f, side * 0.11f), 0.008f, "Brushed Steel");
                    Prim(PrimitiveType.Cylinder, $"Gas Tap Handle {i}{side}", b, new Vector3(x - 0.12f, H + 0.15f, side * 0.1f), new Vector3(0.012f, 0.02f, 0.012f), "Yellow Sign");
                    Box($"Socket {i}{side}", b, new Vector3(x + 0.12f, H + 0.12f, side * 0.061f), new Vector3(0.09f, 0.09f, 0.004f), "Label Paper");
                }
            }
            Rod("Shelf Post L", b, new Vector3(-L / 2 + 0.15f, H + 0.2f, 0), new Vector3(-L / 2 + 0.15f, H + 0.48f, 0), 0.015f, "Brushed Steel");
            Rod("Shelf Post R", b, new Vector3(L / 2 - 0.15f, H + 0.2f, 0), new Vector3(L / 2 - 0.15f, H + 0.48f, 0), 0.015f, "Brushed Steel");
            Box("Reagent Shelf", b, new Vector3(0, H + 0.48f, 0), new Vector3(L - 0.2f, 0.02f, 0.22f), "Epoxy Worktop");
            string[] liquids = { "Liquid Blue", "Liquid Clear", "Liquid Green", "Liquid Orange", "Liquid Clear" };
            for (int i = 0; i < 5; i++)
                Bottle(b, $"Reagent {i}", new Vector3(-0.8f + i * 0.4f, H + 0.49f, 0), i % 2 == 0 ? "Amber Glass" : "Lab Glass", liquids[i]);

            // a few items on the worktop
            Beaker(b, "Beaker A", new Vector3(-0.7f, H, -0.35f), 0.04f, 0.1f, "Liquid Clear");
            Flask(b, "Flask A", new Vector3(-0.45f, H, -0.3f), "Liquid Blue");
            TestTubeRack(b, "Rack A", new Vector3(0.5f, H, -0.35f));

            // stools
            for (int i = 0; i < 3; i++)
            {
                Stool(b, $"Stool F{i}", new Vector3(-0.8f + i * 0.8f, 0, -D / 2 - 0.35f));
                Stool(b, $"Stool B{i}", new Vector3(-0.8f + i * 0.8f, 0, D / 2 + 0.35f));
            }
            return b;
        }

        static Transform BuildTeacherBench(Transform env, Vector3 pos)
        {
            var b = Group("Teacher Demonstration Bench", env, pos);
            const float L = 2.4f, D = 0.8f, H = 0.92f;
            Cabinet(b, "Cabinets", Vector3.zero, new Vector3(L - 0.1f, H - 0.03f, D - 0.1f), 4, true, false);
            Box("Worktop", b, new Vector3(0, H - 0.015f, 0), new Vector3(L, 0.03f, D), "Epoxy Worktop", true);
            Box("Small Sink", b, new Vector3(0.8f, H + 0.001f, 0), new Vector3(0.4f, 0.004f, 0.32f), "Sink Basin");
            Faucet(b, new Vector3(0.8f, H, 0.2f), 0f);
            Beaker(b, "Demo Beaker", new Vector3(-0.3f, H, 0.1f), 0.045f, 0.12f, "Liquid Purple");
            Flask(b, "Demo Flask", new Vector3(0.0f, H, 0.05f), "Liquid Orange");
            Bottle(b, "Demo Bottle", new Vector3(-0.6f, H, -0.05f), "Amber Glass", "Liquid Clear");
            TestTubeRack(b, "Demo Rack", new Vector3(0.35f, H, 0.15f));
            return b;
        }

        static void BuildBackCounter(Transform env)
        {
            // wall counter along the back wall with sink, splashback and glassware shelves
            var c = Group("Back Wall Counter", env, new Vector3(0, 0, RoomZ));
            const float x0 = -4.8f, x1 = 3.1f, D = 0.65f, H = 0.9f;
            float cx = (x0 + x1) / 2, len = x1 - x0;
            Cabinet(c, "Wall Cabinets", new Vector3(cx, 0, -D / 2), new Vector3(len, H - 0.03f, D - 0.05f), 10, true, false);
            Box("Counter Top", c, new Vector3(cx, H - 0.015f, -D / 2), new Vector3(len, 0.03f, D), "Epoxy Worktop", true);
            Box("Splashback", c, new Vector3(cx, H + 0.3f, -0.006f), new Vector3(len, 0.6f, 0.012f), "Splashback");

            // sink
            Box("Sink Rim", c, new Vector3(-1.0f, H + 0.002f, -D / 2), new Vector3(0.7f, 0.006f, 0.5f), "Brushed Steel");
            Box("Sink Basin", c, new Vector3(-1.0f, H + 0.004f, -D / 2), new Vector3(0.6f, 0.004f, 0.4f), "Sink Basin");
            Faucet(c, new Vector3(-1.0f, H, -0.08f), 0f);
            Box("Draining Rack", c, new Vector3(-0.45f, H + 0.01f, -D / 2), new Vector3(0.35f, 0.02f, 0.4f), "White Metal");
            for (int i = 0; i < 4; i++)
                Rod($"Drying Peg {i}", c, new Vector3(-0.58f + i * 0.09f, H + 0.02f, -0.3f), new Vector3(-0.58f + i * 0.09f, H + 0.12f, -0.3f), 0.004f, "Black Plastic");

            // open shelves with glassware
            float[] shelfY = { 1.65f, 2.05f };
            for (int s = 0; s < shelfY.Length; s++)
            {
                Box($"Shelf {s}", c, new Vector3(cx, shelfY[s], -0.15f), new Vector3(len, 0.025f, 0.3f), "Epoxy Worktop");
                for (int k = 0; k <= 4; k++)
                    Box($"Bracket {s}{k}", c, new Vector3(x0 + 0.1f + k * (len - 0.2f) / 4, shelfY[s] - 0.06f, -0.1f), new Vector3(0.02f, 0.1f, 0.2f), "Brushed Steel");

                string[] liquids = { "Liquid Blue", "Liquid Green", "Liquid Clear", "Liquid Orange", "Liquid Purple" };
                for (int i = 0; i < 14; i++)
                {
                    float x = x0 + 0.3f + i * 0.55f;
                    var pos = new Vector3(x, shelfY[s] + 0.0125f, -0.15f);
                    switch ((i + s) % 4)
                    {
                        case 0: Bottle(c, $"Bottle {s}-{i}", pos, "Amber Glass", liquids[i % 5]); break;
                        case 1: Beaker(c, $"Beaker {s}-{i}", pos, 0.04f, 0.1f, (i % 3 == 0) ? "Liquid Clear" : null); break;
                        case 2: Flask(c, $"Flask {s}-{i}", pos, liquids[(i + 2) % 5]); break;
                        default: Bottle(c, $"Bottle {s}-{i}", pos, "Lab Glass", liquids[(i + 1) % 5]); break;
                    }
                }
            }
        }

        static void BuildFumeHood(Transform env, Vector3 pos)
        {
            var h = Group("Fume Hood", env, pos);
            const float W = 1.5f, D = 0.8f, H = 0.9f;
            Cabinet(h, "Hood Base", new Vector3(0, 0, -0.05f), new Vector3(W, H - 0.03f, D - 0.15f), 2, true, false);
            Box("Hood Worktop", h, new Vector3(0, H - 0.015f, -0.05f), new Vector3(W, 0.03f, D - 0.05f), "Epoxy Worktop", true);
            const float top = 2.35f;
            Box("Side L", h, new Vector3(-W / 2 + 0.04f, (H + top) / 2, -0.05f), new Vector3(0.08f, top - H, D - 0.05f), "White Metal");
            Box("Side R", h, new Vector3(W / 2 - 0.04f, (H + top) / 2, -0.05f), new Vector3(0.08f, top - H, D - 0.05f), "White Metal");
            Box("Back Baffle", h, new Vector3(0, (H + top) / 2, D / 2 - 0.12f), new Vector3(W - 0.16f, top - H, 0.03f), "Hood Interior");
            Box("Hood Top", h, new Vector3(0, top + 0.12f, -0.05f), new Vector3(W, 0.24f, D - 0.05f), "White Metal");
            Box("Duct", h, new Vector3(0, (top + 0.24f + RoomH) / 2, 0.1f), new Vector3(0.35f, RoomH - top - 0.24f, 0.35f), "White Metal");
            Box("Header Panel", h, new Vector3(0, top - 0.1f, -D / 2 + 0.03f), new Vector3(W, 0.2f, 0.04f), "White Metal");
            Box("Control Panel", h, new Vector3(W / 2 - 0.04f, 1.5f, -D / 2 + 0.02f), new Vector3(0.081f, 0.35f, 0.04f), "Black Plastic");
            Prim(PrimitiveType.Sphere, "Airflow Light", h, new Vector3(W / 2 - 0.04f, 1.6f, -D / 2 - 0.0f), new Vector3(0.025f, 0.025f, 0.025f), "Green Sign");
            // glass sash, raised to working height
            Box("Sash Glass", h, new Vector3(0, 1.62f, -D / 2 + 0.05f), new Vector3(W - 0.18f, 0.9f, 0.012f), "Window Glass");
            Box("Sash Handle", h, new Vector3(0, 1.17f, -D / 2 + 0.03f), new Vector3(W - 0.18f, 0.04f, 0.03f), "Brushed Steel");
            Box("Interior Light", h, new Vector3(0, top - 0.005f, 0.0f), new Vector3(W - 0.3f, 0.01f, 0.15f), "Light Panel");
            var l = new GameObject("Hood Light").AddComponent<Light>();
            l.transform.SetParent(h, false);
            l.transform.localPosition = new Vector3(0, top - 0.1f, 0);
            l.type = LightType.Point;
            l.range = 1.6f;
            l.intensity = 0.8f;
            l.color = new Color(1f, 0.98f, 0.95f);
            Flask(h, "Hood Flask", new Vector3(-0.2f, H, 0.05f), "Liquid Green");
            Beaker(h, "Hood Beaker", new Vector3(0.15f, H, 0.1f), 0.045f, 0.12f, "Liquid Orange");
        }

        static void BuildCeilingLights(Transform env)
        {
            var g = Group("Ceiling Lights", env, Vector3.zero);
            float[] xs = { -2.6f, 0f, 2.6f };
            float[] zs = { -1.7f, 1.6f };
            int n = 0;
            foreach (float z in zs)
                foreach (float x in xs)
                {
                    var p = Group($"Light Panel {++n}", g, new Vector3(x, RoomH, z));
                    Box("Housing", p, new Vector3(0, -0.015f, 0), new Vector3(1.22f, 0.03f, 0.62f), "White Metal");
                    Box("Diffuser", p, new Vector3(0, -0.032f, 0), new Vector3(1.18f, 0.004f, 0.58f), "Light Panel");
                    var l = new GameObject("Light").AddComponent<Light>();
                    l.transform.SetParent(p, false);
                    l.transform.localPosition = new Vector3(0, -0.15f, 0);
                    l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    l.type = LightType.Spot;
                    l.spotAngle = 150f;
                    l.innerSpotAngle = 80f;
                    l.range = 6f;
                    l.intensity = 2.2f;
                    l.color = new Color(1f, 0.97f, 0.92f);
                    l.shadows = n == 2 || n == 5 ? LightShadows.Soft : LightShadows.None;
                }
        }

        // =====================================================================
        // Small props
        // =====================================================================

        static void Beaker(Transform parent, string name, Vector3 basePos, float r, float h, string liquid)
        {
            var g = Group(name, parent, basePos);
            Prim(PrimitiveType.Cylinder, "Glass", g, new Vector3(0, h / 2, 0), new Vector3(r * 2, h / 2, r * 2), "Lab Glass");
            if (liquid != null)
                Prim(PrimitiveType.Cylinder, "Liquid", g, new Vector3(0, h * 0.25f + 0.002f, 0), new Vector3(r * 1.85f, h * 0.25f, r * 1.85f), liquid);
        }

        static void Flask(Transform parent, string name, Vector3 basePos, string liquid)
        {
            var g = Group(name, parent, basePos);
            Prim(PrimitiveType.Sphere, "Bulb", g, new Vector3(0, 0.055f, 0), new Vector3(0.11f, 0.11f, 0.11f), "Lab Glass");
            Prim(PrimitiveType.Cylinder, "Neck", g, new Vector3(0, 0.135f, 0), new Vector3(0.028f, 0.04f, 0.028f), "Lab Glass");
            Prim(PrimitiveType.Sphere, "Liquid", g, new Vector3(0, 0.04f, 0), new Vector3(0.095f, 0.07f, 0.095f), liquid);
        }

        static void Bottle(Transform parent, string name, Vector3 basePos, string glass, string liquid)
        {
            var g = Group(name, parent, basePos);
            Prim(PrimitiveType.Cylinder, "Glass", g, new Vector3(0, 0.07f, 0), new Vector3(0.07f, 0.07f, 0.07f), glass);
            Prim(PrimitiveType.Cylinder, "Liquid", g, new Vector3(0, 0.045f, 0), new Vector3(0.062f, 0.043f, 0.062f), liquid);
            Prim(PrimitiveType.Cylinder, "Neck", g, new Vector3(0, 0.15f, 0), new Vector3(0.03f, 0.012f, 0.03f), glass);
            Prim(PrimitiveType.Cylinder, "Cap", g, new Vector3(0, 0.17f, 0), new Vector3(0.034f, 0.01f, 0.034f), "Black Plastic");
            Box("Label", g, new Vector3(0, 0.075f, -0.0352f), new Vector3(0.045f, 0.05f, 0.001f), "Label Paper");
        }

        static void TestTubeRack(Transform parent, string name, Vector3 basePos)
        {
            var g = Group(name, parent, basePos);
            Box("Base", g, new Vector3(0, 0.005f, 0), new Vector3(0.22f, 0.01f, 0.07f), "Rack Wood");
            Box("Top", g, new Vector3(0, 0.07f, 0), new Vector3(0.22f, 0.012f, 0.07f), "Rack Wood");
            Box("End L", g, new Vector3(-0.105f, 0.04f, 0), new Vector3(0.01f, 0.07f, 0.07f), "Rack Wood");
            Box("End R", g, new Vector3(0.105f, 0.04f, 0), new Vector3(0.01f, 0.07f, 0.07f), "Rack Wood");
            string[] liquids = { "Liquid Blue", "Liquid Green", "Liquid Orange", "Liquid Purple", "Liquid Clear", "Liquid Blue" };
            for (int i = 0; i < 6; i++)
            {
                float x = -0.08f + i * 0.032f;
                Prim(PrimitiveType.Cylinder, $"Tube {i}", g, new Vector3(x, 0.07f, 0), new Vector3(0.016f, 0.06f, 0.016f), "Lab Glass");
                Prim(PrimitiveType.Cylinder, $"Tube Liquid {i}", g, new Vector3(x, 0.035f, 0), new Vector3(0.013f, 0.025f, 0.013f), liquids[i]);
            }
        }

        static void Stool(Transform parent, string name, Vector3 pos)
        {
            var g = Group(name, parent, pos);
            Prim(PrimitiveType.Cylinder, "Seat", g, new Vector3(0, 0.66f, 0), new Vector3(0.36f, 0.025f, 0.36f), "Stool Seat");
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2 + Mathf.PI / 4;
                Rod($"Leg {i}", g, new Vector3(Mathf.Cos(a) * 0.12f, 0.64f, Mathf.Sin(a) * 0.12f), new Vector3(Mathf.Cos(a) * 0.2f, 0f, Mathf.Sin(a) * 0.2f), 0.012f, "Brushed Steel");
            }
            Prim(PrimitiveType.Cylinder, "Foot Ring", g, new Vector3(0, 0.25f, 0), new Vector3(0.33f, 0.006f, 0.33f), "Brushed Steel");
        }

        static void Faucet(Transform parent, Vector3 basePos, float yaw)
        {
            var g = Group("Faucet", parent, basePos, yaw);
            Rod("Riser", g, Vector3.zero, new Vector3(0, 0.3f, 0), 0.014f, "Brushed Steel");
            Rod("Spout", g, new Vector3(0, 0.3f, 0), new Vector3(0, 0.3f, -0.2f), 0.012f, "Brushed Steel");
            Rod("Nozzle", g, new Vector3(0, 0.3f, -0.2f), new Vector3(0, 0.24f, -0.2f), 0.01f, "Brushed Steel");
            Rod("Lever", g, new Vector3(0, 0.12f, 0), new Vector3(0.1f, 0.12f, 0), 0.006f, "Brushed Steel");
        }

        // =====================================================================
        // Lighting, sky, post-processing, camera
        // =====================================================================

        static void SetupSunSkyAndPost()
        {
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.name = "Sun";
                sun.transform.rotation = Quaternion.Euler(32f, 75f, 0f); // low afternoon sun through the windows
                sun.intensity = 1.6f;
                sun.color = new Color(1f, 0.95f, 0.86f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.9f;
            }

            var hdr = Tex("Sky_Daylight.hdr");
            if (hdr != null)
            {
                string skyPath = $"{MatFolder}/Sky.mat";
                var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (sky == null)
                {
                    sky = new Material(Shader.Find("Skybox/Panoramic"));
                    AssetDatabase.CreateAsset(sky, skyPath);
                }
                sky.SetTexture("_MainTex", hdr);
                sky.SetFloat("_Exposure", 1.1f);
                RenderSettings.skybox = sky;
            }

            // indoor ambient light: brighter from above, darker near the floor
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.64f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.47f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.24f, 0.23f);

            // reflections for glass, steel and the epoxy worktops
            var probeGo = new GameObject("Room Reflection Probe");
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probeGo.transform.position = new Vector3(0, 1.6f, 0);
            probe.size = new Vector3(RoomX * 2, RoomH, RoomZ * 2);
            probe.boxProjection = true;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;

            // post-processing: soft contrast, gentle bloom on the light panels, slight vignette
            string profilePath = $"{GenFolder}/LabPostProcessing.asset";
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.25f);
            color.contrast.Override(8f);
            color.saturation.Override(5f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.5f);
            foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volGo = new GameObject("Post Processing");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        static GameObject SetupCamera(Transform env, Transform studentBench, Transform teacherBench)
        {
            var cam = Camera.main;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 200f;
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            var controller = cam.gameObject.AddComponent<LabCameraController>();
            controller.minDistance = 0.4f;
            controller.maxDistance = 7f;

            var points = Group("View Points", env, Vector3.zero);
            Transform P(string n, Vector3 p) { var t = Group(n, points, p); return t; }

            var viewer = new GameObject("Lab Views");
            var views = viewer.AddComponent<LabViewPoints>();
            views.cameraController = controller;
            views.views = new[]
            {
                new LabViewPoints.View { name = "Whole lab",      focus = P("View Whole Lab", new Vector3(-0.5f, 1.0f, 0.6f)), distance = 6.0f, pitch = 20f, yaw = -40f },
                new LabViewPoints.View { name = "Student bench",  focus = P("View Student Bench", studentBench.position + new Vector3(0, 1.0f, 0)), distance = 2.2f, pitch = 28f, yaw = 0f },
                new LabViewPoints.View { name = "Teacher's bench", focus = P("View Teacher Bench", teacherBench.position + new Vector3(0, 1.05f, 0)), distance = 2.4f, pitch = 18f, yaw = 180f },
                new LabViewPoints.View { name = "Sink & shelves", focus = P("View Sink", new Vector3(-1.0f, 1.45f, 3.6f)), distance = 2.4f, pitch = 12f, yaw = 0f },
                new LabViewPoints.View { name = "Fume hood",      focus = P("View Fume Hood", new Vector3(4.05f, 1.35f, 3.5f)), distance = 2.4f, pitch = 10f, yaw = 15f },
            };
            controller.focus = views.views[0].focus;
            controller.distance = views.views[0].distance;
            controller.pitch = views.views[0].pitch;
            controller.yaw = views.views[0].yaw;
            // place the editor camera where play mode starts
            var v0 = views.views[0];
            Quaternion r = Quaternion.Euler(v0.pitch, v0.yaw, 0);
            cam.transform.position = v0.focus.position - r * Vector3.forward * v0.distance;
            cam.transform.LookAt(v0.focus.position);
            return viewer;
        }

        // =====================================================================
        // Housekeeping
        // =====================================================================

        static void MarkStatic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        static void SaveMeshes()
        {
            string path = $"{GenFolder}/LabEnvironmentMeshes.asset";
            AssetDatabase.DeleteAsset(path);
            if (meshes.Count == 0) return;
            AssetDatabase.CreateAsset(meshes[0], path);
            for (int i = 1; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], path);
            AssetDatabase.SaveAssets();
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
