using System.Collections.Generic;
using System.IO;
using ProteinUnderground.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Builds the placeholder level in Burrows.unity: the town district "The Burrows" inside a wall
    /// with one checkpoint gate and one fence gap, the player's garage, and Granny Edda's farm
    /// outside the wall. Everything lives under one "Greybox" root that is replaced on every run.
    /// </summary>
    public static class GreyboxBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Burrows.unity";
        const string k_MaterialFolder = "Assets/_Project/Art/Greybox";
        const string k_NavMeshPath = "Assets/_Project/Scenes/Burrows/NavMesh-Greybox.asset";
        const string k_RootName = "Greybox";

        // Town layout (metres). The town is 120 x 120 m centred on the origin.
        const float k_TownHalf = 60f;
        const float k_WallOffset = 64f;
        const float k_WallHeight = 6f;
        const float k_MainStreetHalfWidth = 5f;
        const float k_CrossStreetHalfWidth = 4f;
        static readonly float[] k_CrossStreetZ = { -25f, 25f };
        const float k_FenceGapZ = 40f;

        static readonly Vector3 k_FarmCentre = new Vector3(30f, 0f, -150f);

        static Dictionary<string, Material> s_Materials;
        static Font s_Font;
        static Material s_TextMaterial;

        [MenuItem("Protein Underground/Build Greybox", priority = 0)]
        public static void BuildGreyboxMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Build();
        }

        /// <summary>Rebuilds the greybox in Burrows.unity, bakes the NavMesh and saves the scene.</summary>
        public static string Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            LoadMaterials();
            s_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            s_TextMaterial = LoadTextMaterial(s_Font);

            var old = GameObject.Find(k_RootName);
            if (old != null)
                Object.DestroyImmediate(old);

            var root = new GameObject(k_RootName);
            BuildGround(root.transform);
            BuildStreets(root.transform);
            BuildBlocks(root.transform);
            BuildGarage(root.transform);
            BuildWall(root.transform);
            BuildFarm(root.transform);
            BuildJail(root.transform);
            BuildSigns(root.transform);
            BurrowsExpansionBuilder.Build(root.transform,s_TextMaterial);
            BuildSpawnPoints(root.transform);
            FrameMenuCamera();

            var surface = BakeNavMesh(root);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            var triangles = surface.navMeshData != null ? NavMesh.CalculateTriangulation().indices.Length / 3 : 0;
            return $"Greybox built: {root.transform.childCount} groups, NavMesh triangles: {triangles}";
        }

        // ------------------------------------------------------------------ ground and streets

        static void BuildGround(Transform root)
        {
            var group = Group(root, "Ground");
            // Countryside that also covers the farm.
            Box(group, "Countryside", new Vector3(0f, -0.25f, -60f), new Vector3(420f, 0.5f, 420f), "Grass");
            // Paved town floor inside the wall.
            Box(group, "TownFloor", new Vector3(0f, -0.09f, 0f), new Vector3(k_WallOffset * 2f, 0.2f, k_WallOffset * 2f), "Pavement");
        }

        static void BuildStreets(Transform root)
        {
            var group = Group(root, "Streets");
            const float y = 0.015f;
            const float t = 0.03f;
            // Main street runs north-south and leaves town through the checkpoint.
            Box(group, "MainStreet", new Vector3(0f, y, 0f), new Vector3(k_MainStreetHalfWidth * 2f, t, k_WallOffset * 2f), "Road");
            for (var i = 0; i < k_CrossStreetZ.Length; i++)
            {
                Box(group, $"CrossStreet_{i}", new Vector3(0f, y + 0.002f, k_CrossStreetZ[i]),
                    new Vector3(k_TownHalf * 2f, t, k_CrossStreetHalfWidth * 2f), "Road");
            }

            // Dirt road from the checkpoint to the farm gate.
            var gate = new Vector3(0f, 0f, -k_WallOffset);
            var farmGate = k_FarmCentre + new Vector3(0f, 0f, 20f);
            var mid = (gate + farmGate) * 0.5f;
            var length = Vector3.Distance(new Vector3(gate.x, 0f, gate.z), new Vector3(farmGate.x, 0f, farmGate.z)) + 4f;
            var road = Box(group, "DirtRoad", new Vector3(mid.x, 0.01f, mid.z), new Vector3(6f, 0.02f, length), "Dirt");
            road.transform.rotation = Quaternion.LookRotation(new Vector3(farmGate.x - gate.x, 0f, farmGate.z - gate.z));
        }

        // ------------------------------------------------------------------ town blocks

        static void BuildBlocks(Transform root)
        {
            var group = Group(root, "Blocks");
            const float alley = 4f;
            const float margin = 2f;

            var zBands = new List<(float min, float max)>
            {
                (-k_TownHalf + margin, k_CrossStreetZ[0] - k_CrossStreetHalfWidth - margin),
                (k_CrossStreetZ[0] + k_CrossStreetHalfWidth + margin, k_CrossStreetZ[1] - k_CrossStreetHalfWidth - margin),
                (k_CrossStreetZ[1] + k_CrossStreetHalfWidth + margin, k_TownHalf - margin),
            };
            var xBands = new[]
            {
                (min: -k_TownHalf + margin, max: -k_MainStreetHalfWidth - margin),
                (min: k_MainStreetHalfWidth + margin, max: k_TownHalf - margin),
            };

            // Deterministic heights so every rebuild looks the same.
            float[] heights = { 9f, 14f, 7f, 18f, 11f, 8f, 16f, 10f, 12f, 6f, 15f, 9f };
            var index = 0;

            for (var zi = 0; zi < zBands.Count; zi++)
            {
                for (var xi = 0; xi < xBands.Length; xi++)
                {
                    var (xMin, xMax) = xBands[xi];
                    var (zMin, zMax) = zBands[zi];
                    var isGarageCell = zi == 1 && xi == 1;

                    // Each block is split into two buildings with an alley between them.
                    var split = (xMin + xMax) * 0.5f;
                    var parts = new[] { (xMin, split - alley * 0.5f), (split + alley * 0.5f, xMax) };
                    for (var p = 0; p < parts.Length; p++)
                    {
                        // The street-side half of the middle-east block is the player's garage plot.
                        if (isGarageCell && p == 0)
                            continue;
                        // The far half of the north-west block is the Ministry's Detention Wing (BuildJail).
                        if (zi == 2 && xi == 0 && p == 0)
                            continue;

                        var (a, b) = parts[p];
                        var height = heights[index % heights.Length];
                        var size = new Vector3(b - a, height, zMax - zMin);
                        var centre = new Vector3((a + b) * 0.5f, height * 0.5f, (zMin + zMax) * 0.5f);
                        ModularBuildingEditor.CreateLot(group,index,centre,size);
                        index++;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ garage

        static void BuildGarage(Transform root)
        {
            var group = Group(root, "PlayerGarage");
            group.gameObject.AddComponent<World.TownExterior>().site = World.TownExterior.Site.Garage;
            // Plot: street side of the middle-east block. Door faces the main street (west).
            const float x0 = 8f, x1 = 22f, z0 = -7f, z1 = 7f, h = 5f, t = 0.4f;
            var cx = (x0 + x1) * 0.5f;
            var cz = (z0 + z1) * 0.5f;

            Box(group, "Floor", new Vector3(cx, 0.03f, cz), new Vector3(x1 - x0, 0.06f, z1 - z0), "Garage");
            Box(group, "BackWall", new Vector3(x1 - t * 0.5f, h * 0.5f, cz), new Vector3(t, h, z1 - z0), "Garage");
            Box(group, "NorthWall", new Vector3(cx, h * 0.5f, z1 - t * 0.5f), new Vector3(x1 - x0, h, t), "Garage");
            Box(group, "SouthWall", new Vector3(cx, h * 0.5f, z0 + t * 0.5f), new Vector3(x1 - x0, h, t), "Garage");
            Box(group, "Roof", new Vector3(cx, h + 0.2f, cz), new Vector3(x1 - x0 + 0.6f, 0.4f, z1 - z0 + 0.6f), "Roof");

            // Open roller door: a wide opening with short wall stubs either side and the door rolled up.
            const float doorWidth = 8f;
            var stub = ((z1 - z0) - doorWidth) * 0.5f;
            Box(group, "FrontStub_N", new Vector3(x0 + t * 0.5f, h * 0.5f, z1 - stub * 0.5f), new Vector3(t, h, stub), "Garage");
            Box(group, "FrontStub_S", new Vector3(x0 + t * 0.5f, h * 0.5f, z0 + stub * 0.5f), new Vector3(t, h, stub), "Garage");
            Box(group, "DoorLintel", new Vector3(x0 + t * 0.5f, h - 0.6f, cz), new Vector3(t, 1.2f, doorWidth), "Garage");
            Box(group, "RolledDoor", new Vector3(x0 + 0.6f, h - 0.5f, cz), new Vector3(0.8f, 0.8f, doorWidth), "Accent");

            // A workbench and a few crates so the space reads as "the base".
            Box(group, "Workbench", new Vector3(x1 - 1.2f, 0.5f, cz + 3f), new Vector3(1.6f, 1f, 3.5f), "Wood");
            Box(group, "Crate_A", new Vector3(x1 - 1.4f, 0.5f, cz - 4f), new Vector3(1f, 1f, 1f), "Crate");
            Box(group, "Crate_B", new Vector3(x1 - 2.6f, 0.5f, cz - 4.4f), new Vector3(1f, 1f, 1f), "Crate");
            Box(group, "Crate_C", new Vector3(x1 - 1.6f, 1.5f, cz - 4.2f), new Vector3(1f, 1f, 1f), "Crate");
            // Driveway to the main street.
            Box(group, "Driveway", new Vector3((k_MainStreetHalfWidth + x0) * 0.5f, 0.02f, cz),
                new Vector3(x0 - k_MainStreetHalfWidth, 0.03f, doorWidth), "Road");
        }

        // ------------------------------------------------------------------ jail (Ministry of Nutrition, Detention Wing)

        // Building footprint inside the north-west block; the door faces the cross street (south).
        const float k_JailX0 = -56f, k_JailX1 = -38f, k_JailZ0 = 33f, k_JailZ1 = 49f, k_JailHeight = 4.5f;
        const float k_JailDoorX = -47f, k_JailDoorHalf = 1.4f;
        const float k_CellX1 = -49f, k_CellZ0 = 43f;

        /// <summary>Where an arrested player is put (inside the cell, facing the bars).</summary>
        public static readonly Vector3 JailCellPoint = new Vector3(-52.5f, 0.1f, 46.5f);
        public const float JailCellYaw = 180f;
        /// <summary>Where a released player appears (outside the front door, facing the street).</summary>
        public static readonly Vector3 JailDoorPoint = new Vector3(k_JailDoorX, 0.1f, 30.8f);
        public const float JailDoorYaw = 180f;
        /// <summary>Centre of the front desk (bail).</summary>
        public static readonly Vector3 JailDeskPoint = new Vector3(-43.5f, 0.55f, 38.5f);
        /// <summary>Where off-duty officers wait (inside, behind the desk).</summary>
        public static readonly Vector3 JailStationPoint = new Vector3(-41f, 0f, 45f);

        static void BuildJail(Transform root)
        {
            var group = Group(root, "Jail");
            group.gameObject.AddComponent<World.TownExterior>().site = World.TownExterior.Site.DetentionWing;
            const float x0 = k_JailX0, x1 = k_JailX1, z0 = k_JailZ0, z1 = k_JailZ1, h = k_JailHeight, t = 0.4f;
            var cx = (x0 + x1) * 0.5f;
            var cz = (z0 + z1) * 0.5f;

            Box(group, "Floor", new Vector3(cx, 0.03f, cz), new Vector3(x1 - x0, 0.06f, z1 - z0), "JailFloor");
            Box(group, "Roof", new Vector3(cx, h + 0.2f, cz), new Vector3(x1 - x0 + 0.6f, 0.4f, z1 - z0 + 0.6f), "Roof");
            Box(group, "Wall_N", new Vector3(cx, h * 0.5f, z1 - t * 0.5f), new Vector3(x1 - x0, h, t), "Ministry");
            Box(group, "Wall_W", new Vector3(x0 + t * 0.5f, h * 0.5f, cz), new Vector3(t, h, z1 - z0), "Ministry");
            Box(group, "Wall_E", new Vector3(x1 - t * 0.5f, h * 0.5f, cz), new Vector3(t, h, z1 - z0), "Ministry");
            // Front wall with the door opening.
            var leftWidth = k_JailDoorX - k_JailDoorHalf - x0;
            var rightWidth = x1 - (k_JailDoorX + k_JailDoorHalf);
            Box(group, "Wall_S_West", new Vector3(x0 + leftWidth * 0.5f, h * 0.5f, z0 + t * 0.5f), new Vector3(leftWidth, h, t), "Ministry");
            Box(group, "Wall_S_East", new Vector3(x1 - rightWidth * 0.5f, h * 0.5f, z0 + t * 0.5f), new Vector3(rightWidth, h, t), "Ministry");
            Box(group, "DoorLintel", new Vector3(k_JailDoorX, h - 0.6f, z0 + t * 0.5f), new Vector3(k_JailDoorHalf * 2f, 1.2f, t), "Ministry");
            Box(group, "Awning", new Vector3(k_JailDoorX, 3.3f, z0 - 0.7f), new Vector3(4f, 0.15f, 1.4f), "Checkpoint");

            // The cell in the north-west corner: two lines of bars, no door (the Ministry walks you in).
            var bars = Group(group, "CellBars");
            BarLine(bars, new Vector3(x0 + t, 0f, k_CellZ0), new Vector3(k_CellX1, 0f, k_CellZ0), h);
            BarLine(bars, new Vector3(k_CellX1, 0f, k_CellZ0), new Vector3(k_CellX1, 0f, z1 - t), h);
            Box(group, "Bunk", new Vector3(x0 + 1.2f, 0.35f, z1 - 1.6f), new Vector3(1.6f, 0.7f, 2.4f), "Wood");
            Box(group, "Bucket", new Vector3(k_CellX1 - 0.7f, 0.25f, z1 - 0.9f), new Vector3(0.5f, 0.5f, 0.5f), "Accent");

            // Front desk, a filing cabinet and a "suggestion box" for snitches.
            Box(group, "FrontDesk", JailDeskPoint, new Vector3(3f, 1.1f, 0.9f), "Wood");
            Box(group, "FilingCabinet", new Vector3(x1 - 0.7f, 0.9f, z1 - 1f), new Vector3(0.9f, 1.8f, 0.7f), "Ministry");
            Box(group, "TipBox", new Vector3(k_JailDoorX + 2.2f, 0.6f, z0 + 0.7f), new Vector3(0.6f, 1.2f, 0.5f), "Checkpoint");

            var lightGo = new GameObject("CeilingLight");
            lightGo.transform.SetParent(group, false);
            lightGo.transform.position = new Vector3(cx, h - 0.4f, cz);
            var lamp = lightGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 16f;
            lamp.intensity = 3f;
            lamp.color = new Color(0.85f, 1f, 0.85f);
            lamp.shadows = LightShadows.None;

            Sign(group, "MINISTRY OF NUTRITION\nDETENTION WING", new Vector3(k_JailDoorX, 3.9f, z0 - 0.25f), 0f, 0.3f,
                new Color(0.75f, 1f, 0.7f));
            // Faces into the cell, so the prisoner can read it.
            Sign(group, "CELL 1\nTHINK ABOUT YOUR CHOICES", new Vector3((x0 + k_CellX1) * 0.5f, 3.2f, k_CellZ0 + 0.1f), 180f, 0.16f,
                Color.white);
        }

        /// <summary>A line of vertical bars with top and bottom rails, too narrow to squeeze through.</summary>
        static void BarLine(Transform parent, Vector3 from, Vector3 to, float height)
        {
            var length = Vector3.Distance(from, to);
            var count = Mathf.CeilToInt(length / 0.32f);
            for (var i = 0; i <= count; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)count);
                Box(parent, "Bar", p + Vector3.up * height * 0.5f, new Vector3(0.07f, height, 0.07f), "Bars");
            }
            var mid = (from + to) * 0.5f;
            var alongX = Mathf.Abs(to.x - from.x) > Mathf.Abs(to.z - from.z);
            var railSize = alongX ? new Vector3(length, 0.1f, 0.1f) : new Vector3(0.1f, 0.1f, length);
            Box(parent, "Rail_Bottom", mid + Vector3.up * 0.15f, railSize, "Bars");
            Box(parent, "Rail_Top", mid + Vector3.up * (height - 0.3f), railSize, "Bars");
        }

        // ------------------------------------------------------------------ wall, checkpoint, fence gap

        static void BuildWall(Transform root)
        {
            var group = Group(root, "TownWall");
            const float t = 1f;
            var w = k_WallOffset;
            var y = k_WallHeight * 0.5f;

            var north = Box(group, "Wall_N", new Vector3(0f, y, w), new Vector3(w * 2f + t, k_WallHeight, t), "Wall");
            MapleHeightsBuilder.Build(root, north, s_TextMaterial);
            Box(group, "Wall_W", new Vector3(-96f, y, 0f), new Vector3(t, k_WallHeight, w * 2f), "Wall");

            // East wall has a narrow gap in a chain-link section: the smuggler's shortcut.
            const float gap = 2.5f;
            const float fenceLength = 14f;
            var fenceStart = k_FenceGapZ - fenceLength * 0.5f;
            var fenceEnd = k_FenceGapZ + fenceLength * 0.5f;
            WallSpan(group, "Wall_E_South", new Vector3(w, 0f, -w), new Vector3(w, 0f, fenceStart), t);
            WallSpan(group, "Wall_E_North", new Vector3(w, 0f, fenceEnd), new Vector3(w, 0f, w), t);
            var fence = Group(group, "FenceSection");
            var fenceHalf = (fenceLength - gap) * 0.5f;
            Box(fence, "Fence_S", new Vector3(w, 1.75f, fenceStart + fenceHalf * 0.5f), new Vector3(0.1f, 3.5f, fenceHalf), "Fence");
            Box(fence, "Fence_N", new Vector3(w, 1.75f, fenceEnd - fenceHalf * 0.5f), new Vector3(0.1f, 3.5f, fenceHalf), "Fence");
            Box(fence, "BentPanel", new Vector3(w + 1.1f, 0.9f, k_FenceGapZ - gap * .5f), new Vector3(0.1f, 1.8f, 2.2f), "Fence")
                .transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (var z in new[] { fenceStart, fenceStart + fenceHalf, fenceEnd - fenceHalf, fenceEnd })
                Box(fence, "Post", new Vector3(w, 1.9f, z), new Vector3(0.25f, 3.8f, 0.25f), "Wall");

            // South wall has the checkpoint gate on the main street.
            const float gateHalf = 7f;
            WallSpan(group, "Wall_S_West", new Vector3(-w, 0f, -w), new Vector3(-gateHalf, 0f, -w), t);
            WallSpan(group, "Wall_S_East", new Vector3(gateHalf, 0f, -w), new Vector3(w, 0f, -w), t);

            var checkpoint = Group(group, "Checkpoint");
            Box(checkpoint, "Booth_W", new Vector3(-gateHalf + 1.5f, 1.6f, -w), new Vector3(3f, 3.2f, 3f), "Checkpoint");
            Box(checkpoint, "Booth_E", new Vector3(gateHalf - 1.5f, 1.6f, -w), new Vector3(3f, 3.2f, 3f), "Checkpoint");
            Box(checkpoint, "Canopy", new Vector3(0f, 5.2f, -w), new Vector3(gateHalf * 2f, 0.4f, 5f), "Checkpoint");
            Box(checkpoint, "CanopyPillar_W", new Vector3(-gateHalf + 0.3f, 2.6f, -w - 2.2f), new Vector3(0.4f, 5.2f, 0.4f), "Checkpoint");
            Box(checkpoint, "CanopyPillar_E", new Vector3(gateHalf - 0.3f, 2.6f, -w - 2.2f), new Vector3(0.4f, 5.2f, 0.4f), "Checkpoint");
            // Barrier arm across the road lane; the pedestrian lane beside it stays open.
            Box(checkpoint, "BarrierArm", new Vector3(-1.5f, 1.1f, -w - 1f), new Vector3(5.5f, 0.2f, 0.2f), "Barrier");
            Box(checkpoint, "BarrierPost", new Vector3(-4.3f, 0.6f, -w - 1f), new Vector3(0.4f, 1.2f, 0.4f), "Checkpoint");
            group.gameObject.AddComponent<World.Outskirts>().Rebuild();
        }

        static void WallSpan(Transform parent, string name, Vector3 from, Vector3 to, float thickness)
        {
            var mid = (from + to) * 0.5f;
            var length = Vector3.Distance(from, to);
            var alongX = Mathf.Abs(to.x - from.x) > Mathf.Abs(to.z - from.z);
            var size = alongX
                ? new Vector3(length + thickness, k_WallHeight, thickness)
                : new Vector3(thickness, k_WallHeight, length + thickness);
            Box(parent, name, new Vector3(mid.x, k_WallHeight * 0.5f, mid.z), size, "Wall");
        }

        // ------------------------------------------------------------------ Granny Edda's farm

        static void BuildFarm(Transform root)
        {
            var group = Group(root, "GrannyEddasFarm");
            group.gameObject.AddComponent<World.EddaFarm>();
            var c = k_FarmCentre;

            Box(group, "Yard", c + new Vector3(0f, 0.01f, 0f), new Vector3(40f, 0.02f, 40f), "Dirt");

            // Farmhouse with a simple gable roof. Since 0.1.7 it is hollow: a doorway in the north wall (towards town)
            // leads into Edda's kitchen, where her packing table stands out of sight.
            BuildFarmhouse(group, c + new Vector3(-10f, 0f, 8f));
            var roofL = Box(group, "HouseRoof_L", c + new Vector3(-10f, 7.1f, 6.1f), new Vector3(10.6f, 0.3f, 5.6f), "Roof");
            roofL.transform.rotation = Quaternion.Euler(-35f, 0f, 0f);
            var roofR = Box(group, "HouseRoof_R", c + new Vector3(-10f, 7.1f, 9.9f), new Vector3(10.6f, 0.3f, 5.6f), "Roof");
            roofR.transform.rotation = Quaternion.Euler(35f, 0f, 0f);

            // Big red barn.
            Box(group, "Barn", c + new Vector3(10f, 4f, 6f), new Vector3(14f, 8f, 10f), "Barn");
            Box(group, "BarnRoof", c + new Vector3(10f, 8.3f, 6f), new Vector3(14.6f, 0.6f, 10.6f), "Roof");
            Box(group, "BarnDoor", c + new Vector3(10f, 2.5f, 0.95f), new Vector3(5f, 5f, 0.1f), "Wood");

            // Hen coop with a little run.
            Box(group, "HenCoop", c + new Vector3(8f, 1.25f, -10f), new Vector3(4f, 2.5f, 3f), "Coop");
            Box(group, "CoopRoof", c + new Vector3(8f, 2.65f, -10f), new Vector3(4.4f, 0.3f, 3.4f), "Roof");
            Box(group, "HayBale_A", c + new Vector3(16f, 0.6f, -4f), new Vector3(1.6f, 1.2f, 1.2f), "Hay");
            Box(group, "HayBale_B", c + new Vector3(17.7f, 0.6f, -4f), new Vector3(1.6f, 1.2f, 1.2f), "Hay");
            Box(group, "HayBale_C", c + new Vector3(16.8f, 1.8f, -4f), new Vector3(1.6f, 1.2f, 1.2f), "Hay");

            // Fence around the yard, with a gate opening on the north side facing town.
            var fence = Group(group, "FarmFence");
            const float half = 20f;
            const float gateHalf = 3f;
            FenceLine(fence, c + new Vector3(-half, 0f, -half), c + new Vector3(half, 0f, -half));
            FenceLine(fence, c + new Vector3(-half, 0f, -half), c + new Vector3(-half, 0f, half));
            FenceLine(fence, c + new Vector3(half, 0f, -half), c + new Vector3(half, 0f, half));
            FenceLine(fence, c + new Vector3(-half, 0f, half), c + new Vector3(-gateHalf, 0f, half));
            FenceLine(fence, c + new Vector3(gateHalf, 0f, half), c + new Vector3(half, 0f, half));
        }

        /// <summary>Edda's house as a shell: 10 x 8 m, walls 6 m high, a 3.4 m ceiling, a doorway in the north wall.</summary>
        static void BuildFarmhouse(Transform parent, Vector3 floor)
        {
            var house = Group(parent, "Farmhouse");
            const float halfWidth = 5f, halfDepth = 4f, height = 6f, wall = 0.2f;
            const float doorX = 2.5f, doorHalf = 0.8f, doorHeight = 2.4f;
            var y = height * 0.5f;
            Box(house, "Wall_S", floor + new Vector3(0f, y, -halfDepth + wall * 0.5f), new Vector3(halfWidth * 2f, height, wall), "Farmhouse");
            Box(house, "Wall_W", floor + new Vector3(-halfWidth + wall * 0.5f, y, 0f), new Vector3(wall, height, halfDepth * 2f), "Farmhouse");
            Box(house, "Wall_E", floor + new Vector3(halfWidth - wall * 0.5f, y, 0f), new Vector3(wall, height, halfDepth * 2f), "Farmhouse");
            // The north wall in three pieces around the doorway.
            var north = halfDepth - wall * 0.5f;
            var westEnd = doorX - doorHalf;
            var eastStart = doorX + doorHalf;
            Box(house, "Wall_N_West", floor + new Vector3((-halfWidth + westEnd) * 0.5f, y, north), new Vector3(westEnd + halfWidth, height, wall), "Farmhouse");
            Box(house, "Wall_N_East", floor + new Vector3((eastStart + halfWidth) * 0.5f, y, north), new Vector3(halfWidth - eastStart, height, wall), "Farmhouse");
            Box(house, "Wall_N_OverDoor", floor + new Vector3(doorX, (doorHeight + height) * 0.5f, north), new Vector3(doorHalf * 2f, height - doorHeight, wall), "Farmhouse");
            Box(house, "DoorFrame", floor + new Vector3(doorX, doorHeight + 0.06f, north + 0.12f), new Vector3(doorHalf * 2f + 0.3f, 0.12f, 0.06f), "Wood");
            // The door stands open, swung in against the wall on the west side of the doorway.
            Box(house, "Door", floor + new Vector3(westEnd + 0.05f, doorHeight * 0.5f, north - wall * 0.5f - doorHalf), new Vector3(0.08f, doorHeight - 0.05f, doorHalf * 2f), "Wood");
            Box(house, "Floor", floor + new Vector3(0f, 0.05f, 0f), new Vector3(halfWidth * 2f - wall * 2f, 0.1f, halfDepth * 2f - wall * 2f), "Wood");
            Box(house, "Ceiling", floor + new Vector3(0f, 3.4f, 0f), new Vector3(halfWidth * 2f, 0.2f, halfDepth * 2f), "Farmhouse");
            // A little kitchen along the east wall: stove, cupboard and a table.
            Box(house, "Stove", floor + new Vector3(halfWidth - 0.6f, 0.55f, -1.6f), new Vector3(0.8f, 0.9f, 0.8f), "Accent");
            Box(house, "Cupboard", floor + new Vector3(halfWidth - 0.45f, 1.1f, 0.4f), new Vector3(0.5f, 2f, 1.6f), "Wood");
            Box(house, "KitchenTable", floor + new Vector3(1.8f, 0.5f, -1.8f), new Vector3(1.4f, 0.8f, 1f), "Crate");
            // Warm light, because the house is closed and would be pitch dark.
            var lamp = new GameObject("KitchenLamp").AddComponent<Light>();
            lamp.transform.SetParent(house, false);
            lamp.transform.position = floor + new Vector3(0f, 3f, 0f);
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 2.5f;
            lamp.color = new Color(1f, 0.85f, 0.6f);
            lamp.shadows = LightShadows.None;
        }

        static void FenceLine(Transform parent, Vector3 from, Vector3 to)
        {
            var length = Vector3.Distance(from, to);
            var direction = (to - from).normalized;
            var rotation = Quaternion.LookRotation(direction);
            var mid = (from + to) * 0.5f;

            var rail = Box(parent, "Rail", mid + Vector3.up * 0.9f, new Vector3(0.1f, 0.15f, length), "FarmFence");
            rail.transform.rotation = rotation;
            var lowRail = Box(parent, "Rail", mid + Vector3.up * 0.45f, new Vector3(0.1f, 0.15f, length), "FarmFence");
            lowRail.transform.rotation = rotation;

            var posts = Mathf.Max(2, Mathf.RoundToInt(length / 2.5f) + 1);
            for (var i = 0; i < posts; i++)
            {
                var p = Vector3.Lerp(from, to, i / (float)(posts - 1));
                Box(parent, "Post", p + Vector3.up * 0.6f, new Vector3(0.18f, 1.2f, 0.18f), "FarmFence");
            }
        }

        // ------------------------------------------------------------------ signs and propaganda

        static void BuildSigns(Transform root)
        {
            var group = Group(root, "Signs");
            var w = k_WallOffset;
            Sign(group, "THE BURROWS", new Vector3(0f, 6.2f, -w - 2.6f), 0f, 0.9f, new Color(0.98f, 0.85f, 0.25f));
            Sign(group, "CHECKPOINT\nHAVE YOUR VEGETABLES READY", new Vector3(0f, 4.2f, -w - 2.6f), 0f, 0.35f, Color.white);
            Sign(group, "GRANNY EDDA'S FARM\nNO MINISTRY ALLOWED", k_FarmCentre + new Vector3(0f, 2.6f, 21f), 180f, 0.4f, new Color(1f, 0.9f, 0.7f));

            // Propaganda billboards facing the streets.
            Billboard(group, "MEAT IS DEFEAT!", new Vector3(-k_MainStreetHalfWidth - 1.6f, 0f, -12f), -90f);
            Billboard(group, "STAY WEAK.\nSTAY COMPLIANT.", new Vector3(-30f, 0f, k_CrossStreetZ[1] - k_CrossStreetHalfWidth - 1.6f), 180f,
                raise: 1f, shift: 0.4f); // clear of the shop awning and flower box behind it
            Billboard(group, "REAL CITIZENS\nEAT THEIR GREENS!", new Vector3(k_MainStreetHalfWidth + 1.6f, 0f, BurrowsExpansionBuilder.BillboardZ), 90f);
            Billboard(group, "ONE SCOOP TOO MANY\nIS ONE SCOOP TOO FAR!", new Vector3(-k_MainStreetHalfWidth - 1.6f, 0f, 45f), -90f);
        }

        static void Billboard(Transform parent, string text, Vector3 position, float yaw, float raise = 0f, float shift = 0f)
        {
            var board = new GameObject($"Billboard_{text.Split('\n')[0]}");
            board.transform.SetParent(parent, false);
            board.transform.position = position;
            board.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Box(board.transform, "Pole", Vector3.zero, Vector3.one, "Wall", local: true,
                localPosition: new Vector3(0f, 1.5f + raise * 0.5f, 0.15f), localScale: new Vector3(0.25f, 3f + raise, 0.25f));
            Box(board.transform, "Panel", Vector3.zero, Vector3.one, "Propaganda", local: true,
                localPosition: new Vector3(shift, 4f + raise, 0f), localScale: new Vector3(6f, 2.6f, 0.2f));
            var label = Text(board.transform, text, 0.45f, Color.white);
            label.transform.localPosition = new Vector3(shift, 4f + raise, -0.12f);
        }

        static void Sign(Transform parent, string text, Vector3 position, float yaw, float size, Color color)
        {
            var label = Text(parent, text, size, color);
            label.transform.position = position;
            label.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static GameObject Text(Transform parent, string text, float size, Color color)
        {
            var go = new GameObject($"Text_{text.Split('\n')[0]}");
            go.transform.SetParent(parent, false);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.font = s_Font;
            mesh.fontSize = 64;
            mesh.characterSize = size * 0.1f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = s_TextMaterial;
            return go;
        }

        // ------------------------------------------------------------------ spawn points and camera

        static void BuildSpawnPoints(Transform root)
        {
            var group = Group(root, "SpawnPoints");
            var spawner = group.gameObject.AddComponent<PlayerSpawnPoints>();
            var points = new Transform[4];
            for (var i = 0; i < points.Length; i++)
            {
                var point = new GameObject($"Spawn_{i + 1}").transform;
                point.SetParent(group, false);
                // Inside the garage, facing out of the open door towards the main street.
                point.position = new Vector3(14f, 0.1f, -3f + i * 2f);
                point.rotation = Quaternion.Euler(0f, -90f, 0f);
                points[i] = point;
            }
            spawner.SetPoints(points);
        }

        static void FrameMenuCamera()
        {
            var camera = Camera.main;
            if (camera == null)
                return;
            camera.transform.position = new Vector3(-55f, 42f, -105f);
            camera.transform.rotation = Quaternion.LookRotation(new Vector3(10f, 0f, -10f) - camera.transform.position);
            camera.farClipPlane = 600f;
        }

        // ------------------------------------------------------------------ NavMesh

        static NavMeshSurface BakeNavMesh(GameObject root)
        {
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            if (surface.navMeshData != null)
            {
                var folder = Path.GetDirectoryName(k_NavMeshPath)!.Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder("Assets/_Project/Scenes", "Burrows");
                if (AssetDatabase.LoadAssetAtPath<NavMeshData>(k_NavMeshPath) != null)
                    AssetDatabase.DeleteAsset(k_NavMeshPath);
                AssetDatabase.CreateAsset(surface.navMeshData, k_NavMeshPath);
            }
            return surface;
        }

        // ------------------------------------------------------------------ helpers

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, string material,
            bool local = false, Vector3 localPosition = default, Vector3 localScale = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local)
            {
                go.transform.localPosition = localPosition;
                go.transform.localScale = localScale;
            }
            else
            {
                go.transform.position = position;
                go.transform.localScale = size;
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = s_Materials[material];
            return go;
        }

        /// <summary>Depth-tested text material, so signs do not draw through walls.</summary>
        static Material LoadTextMaterial(Font font)
        {
            const string path = k_MaterialFolder + "/GB_WorldText.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("ProteinUnderground/WorldText"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = font.material.mainTexture;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void LoadMaterials()
        {
            var palette = new Dictionary<string, Color>
            {
                { "Grass", new Color(0.45f, 0.70f, 0.30f) },
                { "Pavement", new Color(0.62f, 0.60f, 0.56f) },
                { "Road", new Color(0.24f, 0.25f, 0.27f) },
                { "Dirt", new Color(0.62f, 0.47f, 0.30f) },
                { "Building", new Color(0.85f, 0.80f, 0.70f) },
                { "BuildingAlt", new Color(0.60f, 0.72f, 0.80f) },
                { "BuildingWarm", new Color(0.90f, 0.62f, 0.45f) },
                { "Roof", new Color(0.32f, 0.30f, 0.30f) },
                { "Garage", new Color(0.95f, 0.55f, 0.15f) },
                { "Accent", new Color(0.20f, 0.20f, 0.22f) },
                { "Wood", new Color(0.50f, 0.33f, 0.20f) },
                { "Crate", new Color(0.78f, 0.62f, 0.38f) },
                { "Wall", new Color(0.40f, 0.42f, 0.46f) },
                { "Fence", new Color(0.70f, 0.75f, 0.78f) },
                { "Checkpoint", new Color(0.30f, 0.65f, 0.35f) },
                { "Barrier", new Color(0.92f, 0.20f, 0.18f) },
                { "Propaganda", new Color(0.25f, 0.55f, 0.25f) },
                { "Farmhouse", new Color(0.96f, 0.92f, 0.80f) },
                { "Barn", new Color(0.70f, 0.16f, 0.14f) },
                { "Coop", new Color(0.95f, 0.85f, 0.50f) },
                { "Hay", new Color(0.92f, 0.80f, 0.40f) },
                { "FarmFence", new Color(0.88f, 0.86f, 0.80f) },
                { "Ministry", new Color(0.72f, 0.86f, 0.70f) },
                { "JailFloor", new Color(0.50f, 0.55f, 0.50f) },
                { "Bars", new Color(0.22f, 0.24f, 0.26f) },
            };

            if (!AssetDatabase.IsValidFolder(k_MaterialFolder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Greybox");

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            s_Materials = new Dictionary<string, Material>();
            foreach (var entry in palette)
            {
                var path = $"{k_MaterialFolder}/GB_{entry.Key}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }
                material.SetColor("_BaseColor", entry.Value);
                material.SetFloat("_Smoothness", 0.05f);
                EditorUtility.SetDirty(material);
                s_Materials[entry.Key] = material;
            }
        }
    }
}
