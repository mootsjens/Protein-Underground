using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Milestone 5 setup: heat settings and the two covers (created once, then left to the designer),
    /// the HeatDirector and DisguiseDirector, four Nutrition Enforcement Officers, the cover crates and
    /// packing bench in the garage, the jail desk and the law HUD. Rebuilds the greybox (for the jail) and
    /// runs the milestone 4 setup first. Safe to run again.
    /// </summary>
    public static class HeatSetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_LawFolder = "Assets/_Project/Data/Law";
        const string k_ArtFolder = "Assets/_Project/Art/Greybox";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_LawUxmlPath = "Assets/_Project/UI/Law.uxml";
        const string k_WorldTextMaterialPath = "Assets/_Project/Art/Greybox/GB_WorldText.mat";
        const string k_LawRoot = "Law";

        [MenuItem("Protein Underground/Set Up Law (Milestone 5)", priority = 4)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var greyboxReport = GreyboxBuilder.Build();
            var salesReport = SalesSetupBuilder.Setup();

            var eggs = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Eggs.asset");
            var milk = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Milk.asset");
            if (!AssetDatabase.IsValidFolder(k_LawFolder))
                AssetDatabase.CreateFolder(k_DataFolder, "Law");
            var settings = LoadOrCreate<HeatSettings>($"{k_LawFolder}/HeatSettings.asset", s => { });
            var tofu = LoadOrCreate<CoverDefinition>($"{k_LawFolder}/Cover_TofuBox.asset", c =>
            {
                c.Id = "tofu_box"; c.DisplayName = "Tofu box"; c.PluralName = "tofu boxes"; c.Product = eggs;
                c.UiColor = new Color(0.95f, 0.95f, 0.85f);
            });
            var oat = LoadOrCreate<CoverDefinition>($"{k_LawFolder}/Cover_OatMilkCarton.asset", c =>
            {
                c.Id = "oat_milk_carton"; c.DisplayName = "Oat milk carton"; c.PluralName = "oat milk cartons"; c.Product = milk;
                c.UiColor = new Color(0.85f, 0.75f, 0.55f);
            });
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);

            var old = GameObject.Find(k_LawRoot);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_LawRoot).transform;

            // Officers.
            var officers = new GameObject("Officers").transform;
            officers.SetParent(root, false);
            BuildOfficer(officers, "Officer Kale", false, false, 0f, GreyboxBuilder.JailStationPoint, new[]
            {
                new Vector3(-2f, 0f, -50f), new Vector3(-2f, 0f, 22f), new Vector3(-45f, 0f, 25f),
                new Vector3(-45f, 0f, -25f), new Vector3(-2f, 0f, -25f),
            });
            // Walks the north-east and past the fence gap.
            BuildOfficer(officers, "Officer Quinoa", false, false, 0f, GreyboxBuilder.JailStationPoint, new[]
            {
                new Vector3(10f, 0f, 25f), new Vector3(60f, 0f, 25f), new Vector3(61f, 0f, 40f),
                new Vector3(61f, 0f, 52f), new Vector3(61f, 0f, 40f), new Vector3(60f, 0f, 25f),
            });
            // Reserve: only on patrol when district heat is high.
            BuildOfficer(officers, "Officer Chard", false, true, 0f, GreyboxBuilder.JailStationPoint, new[]
            {
                new Vector3(3f, 0f, -45f), new Vector3(3f, 0f, 45f), new Vector3(32.5f, 0f, 28f), new Vector3(32.5f, 0f, -28f),
            });
            var sergeant = BuildOfficer(officers, "Sergeant Lentil", true, false, 90f, new Vector3(-2.6f, 0f, -61.6f), new Vector3[0]);

            // Directors.
            var heat = new GameObject("HeatDirector");
            heat.transform.SetParent(root, false);
            heat.AddComponent<NetworkObject>();
            var heatDirector = heat.AddComponent<HeatDirector>();
            var cell = Marker(root, "JailCell", GreyboxBuilder.JailCellPoint, GreyboxBuilder.JailCellYaw);
            var door = Marker(root, "JailDoor", GreyboxBuilder.JailDoorPoint, GreyboxBuilder.JailDoorYaw);
            var desk = BuildJailDesk(root);
            var heatSo = new SerializedObject(heatDirector);
            heatSo.FindProperty("m_Settings").objectReferenceValue = settings;
            heatSo.FindProperty("m_JailCell").objectReferenceValue = cell;
            heatSo.FindProperty("m_JailDoor").objectReferenceValue = door;
            heatSo.FindProperty("m_JailDesk").objectReferenceValue = desk;
            heatSo.FindProperty("m_CheckpointCentre").vector3Value = new Vector3(0f, 1f, -64f);
            heatSo.FindProperty("m_CheckpointSize").vector3Value = new Vector3(14f, 4f, 3f);
            heatSo.FindProperty("m_CheckpointOfficer").objectReferenceValue = sergeant;
            heatSo.ApplyModifiedPropertiesWithoutUndo();

            var tofuStall = BuildCoverCrate(root, 0, tofu, new Vector3(12.6f, 0.45f, -6.1f));
            var oatStall = BuildCoverCrate(root, 1, oat, new Vector3(14.8f, 0.45f, -6.1f));
            var spots = BuildPackingSpots(root);
            var disguise = new GameObject("DisguiseDirector");
            disguise.transform.SetParent(root, false);
            disguise.AddComponent<NetworkObject>();
            var disguiseDirector = disguise.AddComponent<DisguiseDirector>();
            var disguiseSo = new SerializedObject(disguiseDirector);
            SetArray(disguiseSo.FindProperty("m_Covers"), tofu, oat);
            SetArray(disguiseSo.FindProperty("m_Stalls"), tofuStall, oatStall);
            SetArray(disguiseSo.FindProperty("m_PackingSpots"), spots);
            disguiseSo.ApplyModifiedPropertiesWithoutUndo();

            SetupLawUI(root);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{greyboxReport}. {salesReport} Law set up: 4 officers, 2 covers, jail desk, law HUD.";
        }

        // ------------------------------------------------------------------ data

        internal static T LoadOrCreate<T>(string path, System.Action<T> initialise) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            initialise(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static void SetArray(SerializedProperty property, params Object[] values)
        {
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // ------------------------------------------------------------------ scene objects

        internal static OfficerNpc BuildOfficer(Transform parent, string displayName, bool post, bool reserve, float postYaw, Vector3 station,
            Vector3[] route)
        {
            var uniform = LoadOrCreateMaterial("GB_Officer", new Color(0.62f, 0.88f, 0.64f));
            var cap = LoadOrCreateMaterial("GB_OfficerCap", new Color(0.18f, 0.42f, 0.24f));
            var badge = LoadOrCreateMaterial("GB_OfficerBadge", new Color(0.98f, 0.85f, 0.25f));

            var go = new GameObject(displayName.Replace(' ', '_'));
            go.transform.SetParent(parent, false);
            go.transform.position = reserve || post || route.Length == 0 ? station : route[0];
            go.transform.rotation = Quaternion.Euler(0f, postYaw, 0f);
            go.tag = Sales.CustomerNpc.WatcherTag;
            go.AddComponent<NetworkObject>();
            var networkTransform = go.AddComponent<NetworkTransform>();
            networkTransform.SyncRotAngleX = false;
            networkTransform.SyncRotAngleZ = false;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
            networkTransform.Interpolate = true;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.9f;
            agent.speed = 2f;
            agent.angularSpeed = 300f;
            agent.acceleration = 10f;
            agent.stoppingDistance = 0.3f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.enabled = false; // OnNetworkSpawn turns it on for the host, after the NavMesh has loaded

            // A trigger: officers must not shove players along (a character controller is pushed out of
            // solid colliders that walk into it).
            var collider = go.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.95f, 0f);
            collider.height = 1.9f;
            collider.radius = 0.4f;
            collider.isTrigger = true;

            Part(go.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.92f, 0f), new Vector3(0.78f, 0.92f, 0.78f), uniform);
            Part(go.transform, PrimitiveType.Cylinder, "Cap", new Vector3(0f, 1.9f, 0f), new Vector3(0.62f, 0.09f, 0.62f), cap);
            Part(go.transform, PrimitiveType.Cube, "CapBrim", new Vector3(0f, 1.84f, 0.32f), new Vector3(0.5f, 0.04f, 0.3f), cap);
            Part(go.transform, PrimitiveType.Cube, "Badge", new Vector3(0.16f, 1.35f, 0.38f), new Vector3(0.14f, 0.16f, 0.04f), badge);
            Part(go.transform, PrimitiveType.Cube, "Clipboard", new Vector3(-0.42f, 1.0f, 0.15f), new Vector3(0.05f, 0.4f, 0.3f), cap);

            var nameTag = Label(go.transform, displayName, new Vector3(0f, 2.35f, 0f), 0.03f, new Color(0.75f, 1f, 0.7f));
            nameTag.gameObject.AddComponent<NameTag>();
            var indicator = Label(go.transform, string.Empty, new Vector3(0f, 2.8f, 0f), 0.06f, new Color(1f, 0.85f, 0.3f));
            indicator.gameObject.AddComponent<NameTag>();

            var officer = go.AddComponent<OfficerNpc>();
            var so = new SerializedObject(officer);
            so.FindProperty("m_DisplayName").stringValue = displayName;
            so.FindProperty("m_Post").boolValue = post;
            so.FindProperty("m_Reserve").boolValue = reserve;
            so.FindProperty("m_Station").vector3Value = station;
            so.FindProperty("m_PostYaw").floatValue = postYaw;
            so.FindProperty("m_Indicator").objectReferenceValue = indicator;
            var routeProperty = so.FindProperty("m_Route");
            routeProperty.arraySize = route.Length;
            for (var i = 0; i < route.Length; i++)
                routeProperty.GetArrayElementAtIndex(i).vector3Value = route[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return officer;
        }

        static Transform Marker(Transform parent, string name, Vector3 position, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go.transform;
        }

        static Transform BuildJailDesk(Transform root)
        {
            var go = new GameObject("JailDesk");
            go.transform.SetParent(root, false);
            go.transform.position = GreyboxBuilder.JailDeskPoint + Vector3.up * 0.2f;
            // A trigger a little bigger than the desk, so looking at the desk finds it.
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3.3f, 3f, 1.2f);
            trigger.center = new Vector3(0f, 0.6f, 0f); // tall, so looking straight ahead finds it
            go.AddComponent<JailDesk>();
            Label(go.transform, "FRONT DESK\nBAIL PAID HERE", new Vector3(0f, 1.3f, -0.2f), 0.025f, new Color(0.75f, 1f, 0.7f))
                .gameObject.AddComponent<NameTag>();
            return go.transform;
        }

        internal static Transform BuildCoverCrate(Transform root, int coverIndex, CoverDefinition cover, Vector3 position, bool atFarm = false, string line = null)
        {
            var material = LoadOrCreateMaterial($"GB_Cover_{cover.Id}", cover.UiColor);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = atFarm ? $"FarmCoverCrate_{cover.Id}" : $"CoverCrate_{cover.Id}";
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(1.4f, 0.9f, 0.8f);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            // A taller trigger than the crate, so looking straight ahead at it finds it.
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.size = new Vector3(1f, 2.6f, 1.1f);
            reach.center = new Vector3(0f, 0.8f, 0f);
            var stall = go.AddComponent<CoverStall>();
            var so = new SerializedObject(stall);
            so.FindProperty("m_CoverIndex").intValue = coverIndex;
            so.FindProperty("m_AtFarm").boolValue = atFarm;
            so.FindProperty("m_Line").stringValue = line ?? string.Empty;
            so.ApplyModifiedPropertiesWithoutUndo();

            // The label is not a child, so it is not squashed by the crate's scale.
            var price = atFarm ? cover.FarmPrice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : cover.Price.ToString();
            var label = Label(root, $"{cover.PluralName.ToUpperInvariant()}\n${price} each", Vector3.zero, 0.022f, Color.white);
            label.transform.position = position + new Vector3(0f, 1f, 0f);
            label.gameObject.AddComponent<NameTag>();
            return go.transform;
        }

        static Transform[] BuildPackingSpots(Transform root)
        {
            // Two packing spots on the garage workbench (one per end). The bench stands against the back wall (+x),
            // so each spot faces into the room (-x), where the player stands.
            var facing = Quaternion.Euler(0f, -90f, 0f);
            return new[]
            {
                BuildPackingSpot(root, 0, new Vector3(20.8f, 1.0f, 2.2f), facing, "PACKING SPOT A"),
                BuildPackingSpot(root, 1, new Vector3(20.8f, 1.0f, 3.8f), facing, "PACKING SPOT B"),
            };
        }

        /// <summary>
        /// One packing spot on a table top: <paramref name="position"/> is the table top, and the spot's forward (+z) points
        /// at where the player stands. The label floats above the back of the table.
        /// </summary>
        internal static Transform BuildPackingSpot(Transform root, int index, Vector3 position, Quaternion rotation, string labelText)
        {
            var cardboard = LoadOrCreateMaterial("PackingBusyBox", new Color(0.72f, 0.56f, 0.36f));
            var go = new GameObject($"PackSpot_{index}");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(position, rotation);
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.5f, 2.4f, 1.9f);
            trigger.center = new Vector3(0f, 0.4f, 0f); // tall, so looking straight ahead finds it
            var busy = Part(go.transform, PrimitiveType.Cube, "BusyBox", new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.2f, 0.25f), cardboard);
            busy.SetActive(false);
            var bench = go.AddComponent<PackingBench>();
            var so = new SerializedObject(bench);
            so.FindProperty("m_Spot").intValue = index;
            so.FindProperty("m_BusyMarker").objectReferenceValue = busy.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            var label = Label(root, labelText, Vector3.zero, 0.012f, new Color(0.85f, 0.75f, 1f));
            label.transform.position = go.transform.TransformPoint(new Vector3(0f, 1.05f, -0.35f)); // above the back of the table
            label.gameObject.AddComponent<NameTag>();
            return go.transform;
        }
        static void SetupLawUI(Transform root)
        {
            var go = new GameObject("LawUI");
            go.transform.SetParent(root, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_LawUxmlPath);
            document.sortingOrder = -0.75f; // above the HUD, below the phone and the menus
            go.AddComponent<LawHudController>();
        }

        // ------------------------------------------------------------------ helpers

        internal static Material LoadOrCreateMaterial(string name, Color color)
        {
            var path = $"{k_ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        internal static TextMesh Label(Transform parent, string text, Vector3 localPosition, float characterSize, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var mesh = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.fontSize = 48;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;
            mesh.text = text;
            var worldText = AssetDatabase.LoadAssetAtPath<Material>(k_WorldTextMaterialPath);
            go.GetComponent<MeshRenderer>().sharedMaterial = worldText != null ? worldText : font.material;
            return mesh;
        }
    }
}
