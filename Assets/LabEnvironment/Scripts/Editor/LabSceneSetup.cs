using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Adilisha.Lab;

namespace Adilisha.Lab.Editor
{
    /// <summary>
    /// Deterministic builder for the walkable Adilisha lab. Menu items here
    /// throw away any previously generated content and rebuild the scene from
    /// primitives + URP materials. Safe to re-run at any time.
    /// </summary>
    public static class LabSceneSetup
    {
        // ------ paths ------
        private const string LabScenePath      = "Assets/LabEnvironment/Scenes/Lab.unity";
        private const string MaterialsFolder   = "Assets/LabEnvironment/Art/Materials";
        private const string PlayerPrefabPath  = "Assets/LabEnvironment/Prefabs/LabPlayer.prefab";
        private const string StationPrefabPath = "Assets/LabEnvironment/Prefabs/Stations/Station.prefab";
        private const string LogoTexturePath   = "Assets/_Shared/Art/Brand/adilisha-logo-light.png";

        // ------ room dimensions ------
        private const float RoomHalf      = 8f;    // 16 x 16 m
        private const float WallHeight    = 4f;
        private const float WallThickness = 0.3f;

        // ==================================================================
        // Menu items
        // ==================================================================

        [MenuItem("Adilisha/Lab/Build Walkable Lab")]
        public static void BuildWalkableLab()
        {
            RunWhenEditMode(() =>
            {
                RebuildStationPrefabNow();
                RebuildPlaceholderRoomNow();
            });
        }

        [MenuItem("Adilisha/Lab/Rebuild Placeholder Room")]
        public static void RebuildPlaceholderRoom()
        {
            RunWhenEditMode(RebuildPlaceholderRoomNow);
        }

        private static void RebuildPlaceholderRoomNow()
        {
            var scene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            EnsureMaterials();
            StripGenerated();
            BuildEnvironment();
            PlacePlayer();
            PlaceStations();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Adilisha] Lab.unity rebuilt. Press Play: W/S walk, A/D turn, E to use a nearby station.");
        }

        [MenuItem("Adilisha/Lab/Rebuild Station Prefab Visuals")]
        public static void RebuildStationPrefab()
        {
            RunWhenEditMode(RebuildStationPrefabNow);
        }

        private static void RebuildStationPrefabNow()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[Adilisha] Missing station prefab at {StationPrefabPath}");
                return;
            }

            EnsureMaterials();
            var root = PrefabUtility.LoadPrefabContents(StationPrefabPath);

            foreach (Transform child in root.transform)
                Object.DestroyImmediate(child.gameObject);

            var deskMat    = LoadMat("LabStation");
            var monitorMat = LoadMat("LabScreen");
            var trimMat    = LoadMat("LabAccent");

            var desk = MakeChild(root.transform, "Desk", PrimitiveType.Cube,
                new Vector3(0f, 0.4f, 0f), new Vector3(1.6f, 0.8f, 0.8f), deskMat);
            Object.DestroyImmediate(desk.GetComponent<Collider>());

            var monitor = MakeChild(root.transform, "Monitor", PrimitiveType.Cube,
                new Vector3(0f, 1.15f, -0.25f), new Vector3(1.0f, 0.6f, 0.06f), monitorMat);
            Object.DestroyImmediate(monitor.GetComponent<Collider>());

            var monitorTrim = MakeChild(root.transform, "MonitorTrim", PrimitiveType.Cube,
                new Vector3(0f, 1.15f, -0.28f), new Vector3(1.05f, 0.05f, 0.02f), trimMat);
            Object.DestroyImmediate(monitorTrim.GetComponent<Collider>());

            var collider = root.GetComponent<BoxCollider>();
            if (collider == null) collider = root.AddComponent<BoxCollider>();
            collider.size   = new Vector3(1.7f, 1.5f, 1.0f);
            collider.center = new Vector3(0f, 0.75f, 0f);

            PrefabUtility.SaveAsPrefabAsset(root, StationPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[Adilisha] Station.prefab has a desk, screen, and brand trim.");
        }

        /// <summary>
        /// Scene open/save APIs throw during Play mode. Stop Play, wait until
        /// the editor is back in edit mode, then run the action.
        /// </summary>
        private static void RunWhenEditMode(System.Action action)
        {
            if (action == null) return;

            if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                action();
                return;
            }

            Debug.Log("[Adilisha] Exiting Play mode, then rebuilding the lab.");
            EditorApplication.playModeStateChanged += OnChanged;
            EditorApplication.isPlaying = false;

            void OnChanged(PlayModeStateChange state)
            {
                if (state != PlayModeStateChange.EnteredEditMode) return;
                EditorApplication.playModeStateChanged -= OnChanged;
                action();
            }
        }

        // ==================================================================
        // Scene rebuild
        // ==================================================================

        private static void StripGenerated()
        {
            foreach (var name in new[] { "Environment", "LabPlayer", "Main Camera" })
            {
                var go = GameObject.Find(name);
                if (go != null) Object.DestroyImmediate(go);
            }
            foreach (var station in Object.FindObjectsByType<Station>(FindObjectsSortMode.None))
                Object.DestroyImmediate(station.gameObject);
        }

        private static void BuildEnvironment()
        {
            var env = new GameObject("Environment");

            BuildFloor(env.transform);
            BuildFloorTrim(env.transform);
            BuildCeiling(env.transform);
            BuildCeilingLights(env.transform);

            BuildWalls(env.transform);
            BuildWallLogo(env.transform);
            BuildWindowsOnWall(env.transform, WallSide.South);
            BuildWindowsOnWall(env.transform, WallSide.East);
            BuildWindowsOnWall(env.transform, WallSide.West);

            BuildShelving(env.transform, "Shelving_East_A",
                new Vector3(RoomHalf - 0.25f, 0f, -3.5f), Quaternion.Euler(0f, -90f, 0f));
            BuildShelving(env.transform, "Shelving_East_B",
                new Vector3(RoomHalf - 0.25f, 0f, 3.5f),  Quaternion.Euler(0f, -90f, 0f));

            BuildWorkbench(env.transform, "Workbench_West",
                new Vector3(-RoomHalf + 0.7f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));

            BuildSafetyPoster(env.transform,
                new Vector3(4.5f, 2.4f, -RoomHalf + WallThickness * 0.5f + 0.02f));
        }

        // ------ floor + ceiling ------

        private static void BuildFloor(Transform parent)
        {
            // Default plane is 10x10; scale 1.6 => 16x16.
            MakeChild(parent, "Floor", PrimitiveType.Plane,
                Vector3.zero, new Vector3(1.6f, 1f, 1.6f), LoadMat("LabFloor"));
        }

        private static void BuildFloorTrim(Transform parent)
        {
            var trim = LoadMat("LabAccent");
            var group = MakeEmpty(parent, "FloorTrim");
            float y = 0.02f;
            float h = 0.04f;
            float w = 0.12f;
            float inset = w * 0.5f + 0.02f;

            MakeDecor(group.transform, "Trim_North",
                new Vector3(0f, y, RoomHalf - inset),
                new Vector3(RoomHalf * 2f, h, w), trim);
            MakeDecor(group.transform, "Trim_South",
                new Vector3(0f, y, -RoomHalf + inset),
                new Vector3(RoomHalf * 2f, h, w), trim);
            MakeDecor(group.transform, "Trim_East",
                new Vector3(RoomHalf - inset, y, 0f),
                new Vector3(w, h, RoomHalf * 2f), trim);
            MakeDecor(group.transform, "Trim_West",
                new Vector3(-RoomHalf + inset, y, 0f),
                new Vector3(w, h, RoomHalf * 2f), trim);
        }

        private static void BuildCeiling(Transform parent)
        {
            MakeDecor(parent, "Ceiling",
                new Vector3(0f, WallHeight, 0f),
                new Vector3(RoomHalf * 2f + WallThickness, 0.1f, RoomHalf * 2f + WallThickness),
                LoadMat("LabCeiling"));
        }

        private static void BuildCeilingLights(Transform parent)
        {
            var mat = LoadMat("LabPanel");
            var group = MakeEmpty(parent, "CeilingLights");
            float y = WallHeight - 0.06f;
            float[] xs = { -3.5f, 3.5f };
            float[] zs = { -3.5f, 3.5f };
            int i = 0;
            foreach (var x in xs)
            foreach (var z in zs)
            {
                MakeDecor(group.transform, $"Panel_{++i}",
                    new Vector3(x, y, z), new Vector3(2.6f, 0.08f, 1.2f), mat);
            }
        }

        // ------ walls ------

        private static void BuildWalls(Transform parent)
        {
            var wallMat = LoadMat("LabWall");
            var group = MakeEmpty(parent, "Walls");

            MakeChild(group.transform, "Wall_North", PrimitiveType.Cube,
                new Vector3(0f, WallHeight * 0.5f, RoomHalf),
                new Vector3(RoomHalf * 2f + WallThickness, WallHeight, WallThickness), wallMat);
            MakeChild(group.transform, "Wall_South", PrimitiveType.Cube,
                new Vector3(0f, WallHeight * 0.5f, -RoomHalf),
                new Vector3(RoomHalf * 2f + WallThickness, WallHeight, WallThickness), wallMat);
            MakeChild(group.transform, "Wall_East", PrimitiveType.Cube,
                new Vector3(RoomHalf, WallHeight * 0.5f, 0f),
                new Vector3(WallThickness, WallHeight, RoomHalf * 2f), wallMat);
            MakeChild(group.transform, "Wall_West", PrimitiveType.Cube,
                new Vector3(-RoomHalf, WallHeight * 0.5f, 0f),
                new Vector3(WallThickness, WallHeight, RoomHalf * 2f), wallMat);
        }

        private static void BuildWallLogo(Transform parent)
        {
            var logo = MakeChild(parent, "AdilishaLogo", PrimitiveType.Quad,
                new Vector3(0f, 2.5f, RoomHalf - WallThickness * 0.5f - 0.02f),
                new Vector3(4.0f, 1.25f, 1f), LoadMat("LabLogo"));
            logo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Object.DestroyImmediate(logo.GetComponent<Collider>());
        }

        private enum WallSide { South, East, West }

        private static void BuildWindowsOnWall(Transform parent, WallSide side)
        {
            var (facing, positions) = WallWindowLayout(side);
            var group = MakeEmpty(parent, $"Windows_{side}");
            foreach (var pos in positions)
                BuildWindow(group.transform, $"Window_{side}_{positions.IndexOf(pos)}", pos, facing);
        }

        private static (Quaternion facing, List<Vector3> positions) WallWindowLayout(WallSide side)
        {
            const float inset = 0.05f;
            const float y = 2.3f;
            var offset = RoomHalf - WallThickness * 0.5f - inset;

            switch (side)
            {
                case WallSide.South:
                    return (Quaternion.Euler(0f, 0f, 0f),
                        new List<Vector3>
                        {
                            new(-3f, y, -offset),
                            new( 3f, y, -offset),
                        });
                case WallSide.East:
                    return (Quaternion.Euler(0f, -90f, 0f),
                        new List<Vector3>
                        {
                            new(offset, y, -1.5f),
                            new(offset, y,  6f),
                        });
                case WallSide.West:
                default:
                    return (Quaternion.Euler(0f, 90f, 0f),
                        new List<Vector3>
                        {
                            new(-offset, y, -4f),
                            new(-offset, y,  4f),
                        });
            }
        }

        private static void BuildWindow(Transform parent, string name, Vector3 center, Quaternion facing)
        {
            const float w = 2.0f;
            const float h = 1.5f;
            const float frame = 0.06f;
            const float depth = 0.05f;

            var window = MakeEmpty(parent, name);
            window.transform.SetPositionAndRotation(center, facing);

            var glass = MakeChild(window.transform, "Glass", PrimitiveType.Quad,
                Vector3.zero, new Vector3(w, h, 1f), LoadMat("LabWindow"));
            Object.DestroyImmediate(glass.GetComponent<Collider>());

            var frameMat = LoadMat("LabAccent");
            MakeDecor(window.transform, "Frame_Top",
                new Vector3(0f,  h * 0.5f + frame * 0.5f, -depth),
                new Vector3(w + frame * 2f, frame, depth * 2f), frameMat);
            MakeDecor(window.transform, "Frame_Bottom",
                new Vector3(0f, -h * 0.5f - frame * 0.5f, -depth),
                new Vector3(w + frame * 2f, frame, depth * 2f), frameMat);
            MakeDecor(window.transform, "Frame_Left",
                new Vector3(-w * 0.5f - frame * 0.5f, 0f, -depth),
                new Vector3(frame, h, depth * 2f), frameMat);
            MakeDecor(window.transform, "Frame_Right",
                new Vector3(w * 0.5f + frame * 0.5f, 0f, -depth),
                new Vector3(frame, h, depth * 2f), frameMat);
            MakeDecor(window.transform, "Mullion",
                new Vector3(0f, 0f, -depth),
                new Vector3(frame * 0.6f, h, depth * 2f), frameMat);

            // Sill
            MakeDecor(window.transform, "Sill",
                new Vector3(0f, -h * 0.5f - frame - 0.02f, -depth * 2f),
                new Vector3(w + 0.3f, 0.05f, 0.15f), frameMat);
        }

        // ------ shelving ------

        private static void BuildShelving(Transform parent, string name, Vector3 origin, Quaternion rotation)
        {
            var unit = MakeEmpty(parent, name);
            unit.transform.SetPositionAndRotation(origin, rotation);

            var shelfMat = LoadMat("LabShelf");

            const float width  = 1.8f;
            const float height = 2.2f;
            const float depth  = 0.4f;

            // Back panel
            MakeDecor(unit.transform, "Back",
                new Vector3(0f, height * 0.5f, depth * 0.5f - 0.02f),
                new Vector3(width, height, 0.04f), shelfMat);

            // Sides
            MakeDecor(unit.transform, "Side_Left",
                new Vector3(-width * 0.5f + 0.02f, height * 0.5f, depth * 0.25f),
                new Vector3(0.04f, height, depth), shelfMat);
            MakeDecor(unit.transform, "Side_Right",
                new Vector3(width * 0.5f - 0.02f, height * 0.5f, depth * 0.25f),
                new Vector3(0.04f, height, depth), shelfMat);

            // Shelves + contents
            float[] shelfYs = { 0.02f, 0.65f, 1.20f, 1.75f };
            for (int i = 0; i < shelfYs.Length; i++)
            {
                var y = shelfYs[i];
                MakeDecor(unit.transform, $"Shelf_{i}",
                    new Vector3(0f, y, depth * 0.25f),
                    new Vector3(width - 0.08f, 0.04f, depth - 0.05f), shelfMat);
                PopulateShelf(unit.transform, i, y + 0.02f, width);
            }

            // Brand accent header
            MakeDecor(unit.transform, "Header",
                new Vector3(0f, height + 0.03f, depth * 0.25f),
                new Vector3(width, 0.08f, depth), LoadMat("LabAccent"));
        }

        private static void PopulateShelf(Transform parent, int index, float y, float width)
        {
            float z = 0.05f;
            switch (index)
            {
                case 0:
                    FillWithConicalFlasks(parent, y, width, z);
                    break;
                case 1:
                    FillWithRoundFlasksAndTubes(parent, y, width, z);
                    break;
                case 2:
                    FillWithBottlesAndCylinders(parent, y, width, z);
                    break;
                case 3:
                    FillWithDishesAndFunnels(parent, y, width, z);
                    break;
                default:
                    FillWithConicalFlasks(parent, y, width, z);
                    break;
            }
        }

        private static void FillWithConicalFlasks(Transform parent, float y, float width, float z)
        {
            var liquids = new[]
            {
                LoadMat("LabLiquidBlue"), LoadMat("LabLiquidGreen"), LoadMat("LabLiquidAmber"),
                LoadMat("LabRed"), LoadMat("LabLiquidBlue"),
            };
            float[] sizes = { 0.95f, 1.15f, 1.0f, 0.85f, 1.1f };
            float startX = -width * 0.5f + 0.22f;
            float spacing = (width - 0.44f) / (sizes.Length - 1);
            for (int i = 0; i < sizes.Length; i++)
            {
                BuildConicalFlask(parent, $"ConicalFlask_{i}",
                    new Vector3(startX + i * spacing, y, z), sizes[i], liquids[i]);
            }
        }

        private static void FillWithRoundFlasksAndTubes(Transform parent, float y, float width, float z)
        {
            BuildRoundFlask(parent, "RoundFlask_L",
                new Vector3(-width * 0.32f, y, z), 1.05f, LoadMat("LabLiquidGreen"));
            BuildTestTubeRack(parent, "TubeRack",
                new Vector3(0.05f, y, z));
            BuildRoundFlask(parent, "RoundFlask_R",
                new Vector3(width * 0.36f, y, z), 0.9f, LoadMat("LabLiquidAmber"));
        }

        private static void FillWithBottlesAndCylinders(Transform parent, float y, float width, float z)
        {
            var bottles = new[]
            {
                LoadMat("LabLiquidBlue"), LoadMat("LabRed"), LoadMat("LabLiquidGreen"),
            };
            float startX = -width * 0.5f + 0.22f;
            for (int i = 0; i < bottles.Length; i++)
            {
                BuildReagentBottle(parent, $"Bottle_{i}",
                    new Vector3(startX + i * 0.28f, y, z), bottles[i]);
            }

            BuildGraduatedCylinder(parent, "GradCylinder_A",
                new Vector3(0.35f, y, z), 1.0f, LoadMat("LabLiquidBlue"));
            BuildGraduatedCylinder(parent, "GradCylinder_B",
                new Vector3(0.58f, y, z), 0.8f, LoadMat("LabLiquidAmber"));
            BuildBeaker(parent, "ShelfBeaker",
                new Vector3(0.82f, y, z), 0.9f, LoadMat("LabLiquidGreen"));
        }

        private static void FillWithDishesAndFunnels(Transform parent, float y, float width, float z)
        {
            BuildPetriDish(parent, "Petri_A", new Vector3(-0.62f, y, z), LoadMat("LabLiquidGreen"));
            BuildPetriDish(parent, "Petri_B", new Vector3(-0.32f, y, z), LoadMat("LabLiquidAmber"));
            BuildFunnel(parent, "Funnel", new Vector3(0.05f, y, z));
            BuildConicalFlask(parent, "ConicalFlask_Top",
                new Vector3(0.42f, y, z), 0.8f, LoadMat("LabLiquidBlue"));
            BuildBeaker(parent, "Beaker_Top",
                new Vector3(0.72f, y, z), 0.75f, LoadMat("LabRed"));
        }

        private static void BuildConicalFlask(Transform parent, string name, Vector3 pos, float size, Material liquid)
        {
            var glass = LoadMat("LabWindow");
            var accent = LoadMat("LabAccent");
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecorPrimitive(root.transform, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.09f * size, 0f), new Vector3(0.18f * size, 0.09f * size, 0.18f * size), glass);
            MakeDecorPrimitive(root.transform, "Shoulder", PrimitiveType.Cylinder,
                new Vector3(0f, 0.20f * size, 0f), new Vector3(0.11f * size, 0.05f * size, 0.11f * size), glass);
            MakeDecorPrimitive(root.transform, "Neck", PrimitiveType.Cylinder,
                new Vector3(0f, 0.30f * size, 0f), new Vector3(0.05f * size, 0.08f * size, 0.05f * size), glass);
            MakeDecorPrimitive(root.transform, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.38f * size, 0f), new Vector3(0.07f * size, 0.012f * size, 0.07f * size), accent);
            if (liquid != null)
            {
                MakeDecorPrimitive(root.transform, "Liquid", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.07f * size, 0f), new Vector3(0.14f * size, 0.05f * size, 0.14f * size), liquid);
            }
        }

        private static void BuildRoundFlask(Transform parent, string name, Vector3 pos, float size, Material liquid)
        {
            var glass = LoadMat("LabWindow");
            var accent = LoadMat("LabAccent");
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecorPrimitive(root.transform, "Body", PrimitiveType.Sphere,
                new Vector3(0f, 0.10f * size, 0f), Vector3.one * (0.20f * size), glass);
            MakeDecorPrimitive(root.transform, "Neck", PrimitiveType.Cylinder,
                new Vector3(0f, 0.24f * size, 0f), new Vector3(0.05f * size, 0.08f * size, 0.05f * size), glass);
            MakeDecorPrimitive(root.transform, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.32f * size, 0f), new Vector3(0.07f * size, 0.012f * size, 0.07f * size), accent);
            if (liquid != null)
            {
                MakeDecorPrimitive(root.transform, "Liquid", PrimitiveType.Sphere,
                    new Vector3(0f, 0.09f * size, 0f), Vector3.one * (0.14f * size), liquid);
            }
        }

        private static void BuildBeaker(Transform parent, string name, Vector3 pos, float size, Material liquid)
        {
            var glass = LoadMat("LabWindow");
            var accent = LoadMat("LabAccent");
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecorPrimitive(root.transform, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f * size, 0f), new Vector3(0.14f * size, 0.12f * size, 0.14f * size), glass);
            MakeDecorPrimitive(root.transform, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.24f * size, 0f), new Vector3(0.16f * size, 0.012f * size, 0.16f * size), accent);
            if (liquid != null)
            {
                MakeDecorPrimitive(root.transform, "Liquid", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.08f * size, 0f), new Vector3(0.11f * size, 0.07f * size, 0.11f * size), liquid);
            }
        }

        private static void BuildReagentBottle(Transform parent, string name, Vector3 pos, Material liquid)
        {
            var glass = LoadMat("LabWindow");
            var cap = LoadMat("LabAccentDeep");
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecorPrimitive(root.transform, "Body", PrimitiveType.Cylinder,
                new Vector3(0f, 0.14f, 0f), new Vector3(0.10f, 0.14f, 0.10f), glass);
            MakeDecorPrimitive(root.transform, "Liquid", PrimitiveType.Cylinder,
                new Vector3(0f, 0.10f, 0f), new Vector3(0.08f, 0.09f, 0.08f), liquid);
            MakeDecorPrimitive(root.transform, "Neck", PrimitiveType.Cylinder,
                new Vector3(0f, 0.30f, 0f), new Vector3(0.05f, 0.04f, 0.05f), glass);
            MakeDecorPrimitive(root.transform, "Cap", PrimitiveType.Cylinder,
                new Vector3(0f, 0.35f, 0f), new Vector3(0.07f, 0.03f, 0.07f), cap);
        }

        private static void BuildGraduatedCylinder(Transform parent, string name, Vector3 pos, float size, Material liquid)
        {
            var glass = LoadMat("LabWindow");
            var metal = LoadMat("LabMetal");
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecor(root.transform, "Base",
                new Vector3(0f, 0.015f * size, 0f), new Vector3(0.12f * size, 0.03f * size, 0.12f * size), metal);
            MakeDecorPrimitive(root.transform, "Tube", PrimitiveType.Cylinder,
                new Vector3(0f, 0.22f * size, 0f), new Vector3(0.07f * size, 0.20f * size, 0.07f * size), glass);
            MakeDecorPrimitive(root.transform, "Liquid", PrimitiveType.Cylinder,
                new Vector3(0f, 0.14f * size, 0f), new Vector3(0.05f * size, 0.11f * size, 0.05f * size), liquid);
            MakeDecorPrimitive(root.transform, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.42f * size, 0f), new Vector3(0.09f * size, 0.012f * size, 0.09f * size), LoadMat("LabAccent"));
        }

        private static void BuildTestTubeRack(Transform parent, string name, Vector3 pos)
        {
            var wood = LoadMat("LabShelf");
            var glass = LoadMat("LabWindow");
            var liquids = new[]
            {
                LoadMat("LabLiquidBlue"), LoadMat("LabRed"), LoadMat("LabLiquidGreen"),
                LoadMat("LabLiquidAmber"), LoadMat("LabLiquidBlue"), LoadMat("LabRed"),
            };
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecor(root.transform, "Base",
                new Vector3(0f, 0.03f, 0f), new Vector3(0.48f, 0.06f, 0.16f), wood);
            MakeDecor(root.transform, "FrontRail",
                new Vector3(0f, 0.14f, -0.07f), new Vector3(0.48f, 0.03f, 0.02f), wood);
            MakeDecor(root.transform, "BackRail",
                new Vector3(0f, 0.14f, 0.07f), new Vector3(0.48f, 0.03f, 0.02f), wood);

            float startX = -0.18f;
            for (int i = 0; i < liquids.Length; i++)
            {
                var x = startX + i * 0.072f;
                MakeDecorPrimitive(root.transform, $"Tube_{i}", PrimitiveType.Cylinder,
                    new Vector3(x, 0.20f, 0f), new Vector3(0.035f, 0.16f, 0.035f), glass);
                MakeDecorPrimitive(root.transform, $"TubeLiquid_{i}", PrimitiveType.Cylinder,
                    new Vector3(x, 0.12f, 0f), new Vector3(0.025f, 0.07f, 0.025f), liquids[i]);
            }
        }

        private static void BuildPetriDish(Transform parent, string name, Vector3 pos, Material contents)
        {
            var glass = LoadMat("LabWindow");
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecorPrimitive(root.transform, "Base", PrimitiveType.Cylinder,
                new Vector3(0f, 0.012f, 0f), new Vector3(0.16f, 0.012f, 0.16f), glass);
            MakeDecorPrimitive(root.transform, "Contents", PrimitiveType.Cylinder,
                new Vector3(0f, 0.02f, 0f), new Vector3(0.13f, 0.008f, 0.13f), contents);
            MakeDecorPrimitive(root.transform, "Lid", PrimitiveType.Cylinder,
                new Vector3(0f, 0.04f, 0f), new Vector3(0.17f, 0.008f, 0.17f), glass);
        }

        private static void BuildFunnel(Transform parent, string name, Vector3 pos)
        {
            var glass = LoadMat("LabWindow");
            var accent = LoadMat("LabAccent");
            var root = MakeEmpty(parent, name);
            root.transform.localPosition = pos;

            MakeDecorPrimitive(root.transform, "Cone", PrimitiveType.Cylinder,
                new Vector3(0f, 0.16f, 0f), new Vector3(0.16f, 0.06f, 0.16f), glass);
            MakeDecorPrimitive(root.transform, "Mid", PrimitiveType.Cylinder,
                new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.04f, 0.08f), glass);
            MakeDecorPrimitive(root.transform, "Stem", PrimitiveType.Cylinder,
                new Vector3(0f, 0.02f, 0f), new Vector3(0.03f, 0.05f, 0.03f), glass);
            MakeDecorPrimitive(root.transform, "Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 0.22f, 0f), new Vector3(0.18f, 0.012f, 0.18f), accent);
        }

        // ------ workbench ------

        private static void BuildWorkbench(Transform parent, string name, Vector3 origin, Quaternion rotation)
        {
            var bench = MakeEmpty(parent, name);
            bench.transform.SetPositionAndRotation(origin, rotation);

            var woodMat  = LoadMat("LabStation");
            var metalMat = LoadMat("LabMetal");
            var accent   = LoadMat("LabAccent");

            const float length = 6.0f;
            const float depth  = 0.9f;
            const float top    = 0.9f;

            // Top
            MakeDecor(bench.transform, "Top",
                new Vector3(0f, top, 0f),
                new Vector3(length, 0.08f, depth), woodMat);
            // Brand edge trim
            MakeDecor(bench.transform, "EdgeTrim",
                new Vector3(0f, top + 0.05f, -depth * 0.5f - 0.02f),
                new Vector3(length, 0.03f, 0.05f), accent);

            // Legs
            float[] legZs = { -depth * 0.5f + 0.1f, depth * 0.5f - 0.1f };
            float[] legXs = { -length * 0.5f + 0.15f, -length * 0.16f, length * 0.16f, length * 0.5f - 0.15f };
            foreach (var lx in legXs)
            foreach (var lz in legZs)
                MakeDecor(bench.transform, $"Leg_{lx:F1}_{lz:F1}",
                    new Vector3(lx, top * 0.5f, lz),
                    new Vector3(0.06f, top, 0.06f), metalMat);

            // Equipment on top (local coords)
            BuildMicroscope(bench.transform, new Vector3(-2.0f, top + 0.04f, 0f));
            BuildComputer  (bench.transform, new Vector3(-0.3f, top + 0.04f, 0.1f));
            BuildBeakerRow (bench.transform, new Vector3( 1.4f, top + 0.04f, 0.15f));
            BuildBookStack (bench.transform, new Vector3( 2.5f, top + 0.04f, -0.15f));
        }

        private static void BuildMicroscope(Transform parent, Vector3 origin)
        {
            var m = LoadMat("LabMetal");
            var accent = LoadMat("LabAccent");
            var scope = MakeEmpty(parent, "Microscope");
            scope.transform.localPosition = origin;

            MakeDecor(scope.transform, "Base", new Vector3(0f, 0.03f, 0f),
                new Vector3(0.35f, 0.06f, 0.28f), m);
            MakeDecor(scope.transform, "Arm", new Vector3(0f, 0.28f, -0.1f),
                new Vector3(0.10f, 0.45f, 0.08f), m);
            MakeDecor(scope.transform, "Head", new Vector3(0f, 0.52f, 0.02f),
                new Vector3(0.18f, 0.10f, 0.25f), m);
            var eyepiece = MakeChild(scope.transform, "Eyepiece", PrimitiveType.Cylinder,
                new Vector3(0f, 0.62f, 0.02f), new Vector3(0.06f, 0.06f, 0.06f), m);
            Object.DestroyImmediate(eyepiece.GetComponent<Collider>());
            var lens = MakeChild(scope.transform, "Objective", PrimitiveType.Cylinder,
                new Vector3(0f, 0.40f, 0.09f), new Vector3(0.05f, 0.05f, 0.05f), m);
            Object.DestroyImmediate(lens.GetComponent<Collider>());
            var stage = MakeChild(scope.transform, "Stage", PrimitiveType.Cube,
                new Vector3(0f, 0.30f, 0.06f), new Vector3(0.20f, 0.02f, 0.14f), accent);
            Object.DestroyImmediate(stage.GetComponent<Collider>());
        }

        private static void BuildComputer(Transform parent, Vector3 origin)
        {
            var metal = LoadMat("LabMetal");
            var screen = LoadMat("LabScreen");
            var accent = LoadMat("LabAccent");
            var pc = MakeEmpty(parent, "Computer");
            pc.transform.localPosition = origin;

            MakeDecor(pc.transform, "Stand", new Vector3(0f, 0.06f, 0f),
                new Vector3(0.20f, 0.04f, 0.18f), metal);
            MakeDecor(pc.transform, "Neck", new Vector3(0f, 0.18f, 0f),
                new Vector3(0.04f, 0.20f, 0.04f), metal);
            MakeDecor(pc.transform, "MonitorBack", new Vector3(0f, 0.42f, 0.03f),
                new Vector3(0.70f, 0.42f, 0.05f), metal);
            MakeDecor(pc.transform, "MonitorScreen", new Vector3(0f, 0.42f, -0.001f),
                new Vector3(0.66f, 0.38f, 0.02f), screen);
            MakeDecor(pc.transform, "MonitorTrim", new Vector3(0f, 0.63f, -0.001f),
                new Vector3(0.70f, 0.03f, 0.01f), accent);
            MakeDecor(pc.transform, "Keyboard", new Vector3(0f, 0.02f, -0.28f),
                new Vector3(0.55f, 0.03f, 0.18f), metal);
        }

        private static void BuildBeakerRow(Transform parent, Vector3 origin)
        {
            var glass = LoadMat("LabWindow");
            var accent = LoadMat("LabAccent");
            var row = MakeEmpty(parent, "Glassware");
            row.transform.localPosition = origin;

            float[] xs = { -0.15f, 0f, 0.15f };
            float[] scales = { 0.11f, 0.14f, 0.09f };
            for (int i = 0; i < xs.Length; i++)
            {
                var pos = new Vector3(xs[i], scales[i] * 0.5f, 0f);
                var scale = new Vector3(scales[i], scales[i], scales[i]);
                var beaker = MakeChild(row.transform, $"Beaker_{i}", PrimitiveType.Cylinder,
                    pos, scale, glass);
                Object.DestroyImmediate(beaker.GetComponent<Collider>());
                MakeDecor(row.transform, $"Rim_{i}",
                    pos + new Vector3(0f, scales[i] * 0.5f, 0f),
                    new Vector3(scales[i] + 0.02f, 0.01f, scales[i] + 0.02f), accent);
            }
        }

        private static void BuildBookStack(Transform parent, Vector3 origin)
        {
            var stack = MakeEmpty(parent, "BookStack");
            stack.transform.localPosition = origin;
            var palette = new[] { LoadMat("LabAccentDeep"), LoadMat("LabRed"), LoadMat("LabAccent"), LoadMat("LabStation") };
            float y = 0f;
            for (int i = 0; i < palette.Length; i++)
            {
                float h = 0.05f;
                MakeDecor(stack.transform, $"Book_{i}",
                    new Vector3(0f, y + h * 0.5f, 0f),
                    new Vector3(0.28f, h, 0.22f), palette[i]);
                y += h + 0.005f;
            }
        }

        // ------ decor ------

        private static void BuildSafetyPoster(Transform parent, Vector3 center)
        {
            var poster = MakeEmpty(parent, "SafetyPoster");
            poster.transform.SetPositionAndRotation(center, Quaternion.identity);

            MakeDecor(poster.transform, "Back",
                new Vector3(0f, 0f, -0.01f),
                new Vector3(1.5f, 1.1f, 0.02f), LoadMat("LabRed"));
            MakeDecor(poster.transform, "TopBand",
                new Vector3(0f, 0.4f, -0.02f),
                new Vector3(1.5f, 0.2f, 0.01f), LoadMat("LabAccentDeep"));
            MakeDecor(poster.transform, "BottomBand",
                new Vector3(0f, -0.4f, -0.02f),
                new Vector3(1.5f, 0.2f, 0.01f), LoadMat("LabAccentDeep"));
            MakeDecor(poster.transform, "CenterMark",
                new Vector3(0f, 0f, -0.02f),
                new Vector3(0.4f, 0.4f, 0.01f), LoadMat("LabCeiling"));
        }

        // ==================================================================
        // Player + stations
        // ==================================================================

        private static void PlacePlayer()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[Adilisha] Missing LabPlayer prefab at {PlayerPrefabPath}");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "LabPlayer";
            instance.transform.SetPositionAndRotation(new Vector3(0f, 0f, -5f), Quaternion.identity);
        }

        private static void PlaceStations()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[Adilisha] Missing Station prefab at {StationPrefabPath}");
                return;
            }
            PlaceStation(prefab, "Station_BuildCircuit", new Vector3(-2.5f, 0f, 2f),
                "build-circuit", "Build a Circuit");
            PlaceStation(prefab, "Station_Placeholder",  new Vector3( 2.5f, 0f, 2f),
                "", "Coming soon");
        }

        private static void PlaceStation(GameObject prefab, string name, Vector3 position,
            string slug, string label)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            var station = instance.GetComponent<Station>();
            if (station == null) return;
            var so = new SerializedObject(station);
            so.FindProperty("slug").stringValue  = slug;
            so.FindProperty("label").stringValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================================================================
        // Materials
        // ==================================================================

        private static void EnsureMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
                AssetDatabase.CreateFolder("Assets/LabEnvironment/Art", "Materials");

            var lit   = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (lit == null)
            {
                Debug.LogError("[Adilisha] URP Lit shader not found. Is URP installed?");
                return;
            }

            // Solids
            CreateLit(lit, "LabFloor",       new Color(0.24f, 0.27f, 0.32f), 0.30f);
            CreateLit(lit, "LabWall",        new Color(0.96f, 0.96f, 0.97f), 0.10f);
            CreateLit(lit, "LabCeiling",     new Color(0.95f, 0.95f, 0.96f), 0.05f);
            CreateLit(lit, "LabStation",     new Color(0.32f, 0.24f, 0.19f), 0.20f);
            CreateLit(lit, "LabAccent",      new Color(0.23f, 0.51f, 0.96f), 0.55f);
            CreateLit(lit, "LabAccentDeep",  new Color(0.10f, 0.20f, 0.45f), 0.40f);
            CreateLit(lit, "LabMetal",       new Color(0.40f, 0.42f, 0.46f), 0.75f);
            CreateLit(lit, "LabShelf",       new Color(0.72f, 0.60f, 0.48f), 0.20f);
            CreateLit(lit, "LabScreen",      new Color(0.05f, 0.08f, 0.15f), 0.85f);
            CreateLit(lit, "LabRed",         new Color(0.82f, 0.20f, 0.20f), 0.30f);
            CreateLit(lit, "LabLiquidBlue",  new Color(0.20f, 0.45f, 0.95f), 0.70f);
            CreateLit(lit, "LabLiquidGreen", new Color(0.20f, 0.72f, 0.38f), 0.70f);
            CreateLit(lit, "LabLiquidAmber", new Color(0.92f, 0.62f, 0.12f), 0.70f);

            // Emissives (windows, ceiling panels)
            CreateEmissive(lit, "LabWindow", new Color(0.55f, 0.75f, 1.00f), 1.6f);
            CreateEmissive(lit, "LabPanel",  new Color(1.00f, 0.98f, 0.92f), 2.4f);

            EnsureLogoMaterial(unlit != null ? unlit : lit);

            AssetDatabase.SaveAssets();
        }

        private static void CreateLit(Shader shader, string name, Color color, float smoothness)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor"))  mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))      mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
        }

        private static void CreateEmissive(Shader shader, string name, Color color, float intensity)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor"))    mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))        mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness"))   mat.SetFloat("_Smoothness", 0.0f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * intensity);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
        }

        private static void EnsureLogoMaterial(Shader shader)
        {
            var path = $"{MaterialsFolder}/LabLogo.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoTexturePath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap"))   mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex"))   mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            }
            EditorUtility.SetDirty(mat);
        }

        private static Material LoadMat(string name)
            => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/{name}.mat");

        // ==================================================================
        // Primitive helpers
        // ==================================================================

        private static GameObject MakeEmpty(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject MakeChild(Transform parent, string name, PrimitiveType type,
            Vector3 localPosition, Vector3 localScale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            if (material != null)
            {
                var renderer = go.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sharedMaterial = material;
            }
            return go;
        }

        /// <summary>Primitive that never collides with the player.</summary>
        private static GameObject MakeDecor(Transform parent, string name,
            Vector3 localPosition, Vector3 localScale, Material material)
        {
            return MakeDecorPrimitive(parent, name, PrimitiveType.Cube, localPosition, localScale, material);
        }

        private static GameObject MakeDecorPrimitive(Transform parent, string name, PrimitiveType type,
            Vector3 localPosition, Vector3 localScale, Material material)
        {
            var go = MakeChild(parent, name, type, localPosition, localScale, material);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }
    }
}
