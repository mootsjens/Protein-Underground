using ProteinUnderground.Base;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.Raids;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.30: raids. Adds the raid director, a loose floorboard in each of the crew's places, Nosy Nigel by the lock-up, Minister
    /// Basil Thyme's squad and the raid screen. Safe to run again: it rebuilds its own objects and leaves the settings alone.
    /// </summary>
    public static class RaidSetupBuilder
    {
        const string k_Folder = "Assets/_Project/Data/Raids";

        // Per place, in the furniture director's order (lock-up, garage): where the squad comes from, the doorway, the floorboard.
        static readonly Vector3[] k_Starts = { new Vector3(3.5f, 0f, -33f), new Vector3(3.5f, 0f, 18f) };
        static readonly Vector3[] k_Doors = { new Vector3(8.2f, 0.06f, -15f), new Vector3(8.2f, 0.06f, 0f) };
        static readonly Vector3[] k_Boards = { new Vector3(9.15f, 0.06f, -14.5f), new Vector3(9.4f, 0.06f, -3.2f) };
        static readonly string[] k_BoardNames = { "Floorboard_A_LockUp", "Floorboard_B_Garage" };

        [MenuItem("Protein Underground/Add Raids (0.1.30)", priority = 28)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        /// <summary>For batch mode (-executeMethod): opens the game scene, runs the setup and fails the run if it didn't work.</summary>
        public static void SetupBatch()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity");
            var result = Setup();
            Debug.Log(result);
            if (result.Contains("failed"))
                EditorApplication.Exit(1);
        }

        public static string Setup()
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Raid.uxml");
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/GamePanelSettings.asset");
            if (tree == null || panel == null || Object.FindAnyObjectByType<FurnitureDirector>() == null)
                return "Raid setup failed: the furniture director or the screen's files are missing.";
            if (!AssetDatabase.IsValidFolder(k_Folder))
                AssetDatabase.CreateFolder("Assets/_Project/Data", "Raids");
            var settings = HeatSetupBuilder.LoadOrCreate<RaidSettings>($"{k_Folder}/RaidSettings.asset", _ => { });

            // The networked objects are kept when they exist, so their ids don't change.
            var director = Object.FindAnyObjectByType<RaidDirector>();
            if (director == null)
            {
                var go = new GameObject("RaidDirector");
                go.AddComponent<NetworkObject>();
                director = go.AddComponent<RaidDirector>();
            }
            var so = new SerializedObject(director);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
            for (var i = 0; i < k_Boards.Length; i++)
                BuildBoard(k_BoardNames[i], k_Boards[i]);

            var old = GameObject.Find("Raids");
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject("Raids").transform;
            BuildNigel(root, new Vector3(7.1f, 0f, -17.4f));
            BuildSquad(root);

            var hud = Object.FindAnyObjectByType<RaidHud>();
            if (hud == null)
            {
                var go = new GameObject("RaidUI");
                go.AddComponent<UIDocument>();
                hud = go.AddComponent<RaidHud>();
            }
            var document = hud.GetComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = tree;
            document.sortingOrder = -0.42f; // above the storage and shop screens: the countdown has to stay in sight
            EditorUtility.SetDirty(document);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "Raids: the director, two loose floorboards, Nosy Nigel, Minister Thyme's squad and the raid screen are in.";
        }

        static void BuildBoard(string name, Vector3 position)
        {
            var wood = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Board", new Color(0.56f, 0.4f, 0.24f));
            var gap = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Gap", new Color(0.09f, 0.07f, 0.06f));
            var nail = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Nail", new Color(0.7f, 0.7f, 0.72f));
            var go = GameObject.Find(name);
            if (go == null)
            {
                go = new GameObject(name);
                go.AddComponent<NetworkObject>();
                go.AddComponent<InventoryContainer>();
                go.AddComponent<HideoutStash>();
                go.AddComponent<StorageInteractable>();
                go.AddComponent<BoxCollider>();
            }
            go.transform.SetPositionAndRotation(position, Quaternion.identity);
            for (var i = go.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(go.transform.GetChild(i).gameObject);

            var so = new SerializedObject(go.GetComponent<InventoryContainer>());
            so.FindProperty("m_Kind").enumValueIndex = (int)ContainerKind.Stash;
            so.FindProperty("m_DisplayName").stringValue = "loose floorboard";
            so.FindProperty("m_SlotCount").intValue = 4;
            so.ApplyModifiedPropertiesWithoutUndo();
            var verb = new SerializedObject(go.GetComponent<StorageInteractable>());
            verb.FindProperty("m_Verb").stringValue = "Lift the";
            verb.ApplyModifiedPropertiesWithoutUndo();
            // A low trigger: you look down at it, and nobody trips over it.
            var reach = go.GetComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, 0.06f, 0f);
            reach.size = new Vector3(1.05f, 0.16f, 0.75f);

            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Gap", new Vector3(0f, 0.005f, 0f), new Vector3(1f, 0.012f, 0.62f), gap);
            for (var i = 0; i < 3; i++)
            {
                var board = HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, $"Board_{i}", new Vector3(i == 1 ? 0.03f : 0f, 0.02f, -0.2f + i * 0.2f),
                    new Vector3(0.96f, 0.025f, 0.18f), wood).transform;
                if (i == 1) // the loose one
                    board.localRotation = Quaternion.Euler(0f, 3.5f, 2.2f);
                HeatSetupBuilder.Part(go.transform, PrimitiveType.Sphere, $"Nail_{i}", new Vector3(-0.42f, 0.035f, -0.2f + i * 0.2f), Vector3.one * 0.025f, nail);
            }
        }

        /// <summary>Nigel on his folding chair, back to the lock-up's front wall, watching the street.</summary>
        static void BuildNigel(Transform root, Vector3 position)
        {
            var skin = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopSkin", new Color(0.9f, 0.75f, 0.62f));
            var cardigan = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Cardigan", new Color(0.72f, 0.6f, 0.34f));
            var trousers = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Trousers", new Color(0.36f, 0.34f, 0.4f));
            var hair = HeatSetupBuilder.LoadOrCreateMaterial("Raid_GreyHair", new Color(0.85f, 0.85f, 0.87f));
            var dark = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Binoculars", new Color(0.14f, 0.14f, 0.16f));
            var paper = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Notebook", new Color(0.97f, 0.94f, 0.82f));
            var chair = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Chair", new Color(0.28f, 0.52f, 0.62f));

            var nigel = new GameObject("NosyNigel").transform;
            nigel.SetParent(root, false);
            nigel.SetPositionAndRotation(position, Quaternion.Euler(0f, -90f, 0f));
            // The chair.
            HeatSetupBuilder.Part(nigel, PrimitiveType.Cube, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.05f, 0.5f), chair);
            HeatSetupBuilder.Part(nigel, PrimitiveType.Cube, "Back", new Vector3(0f, 0.78f, -0.26f), new Vector3(0.55f, 0.65f, 0.05f), chair);
            foreach (var x in new[] { -0.24f, 0.24f })
                foreach (var z in new[] { -0.22f, 0.22f })
                    HeatSetupBuilder.Part(nigel, PrimitiveType.Cube, "Leg", new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.44f, 0.04f), dark);
            // Nigel.
            HeatSetupBuilder.Part(nigel, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.86f, -0.02f), new Vector3(0.46f, 0.42f, 0.38f), cardigan);
            foreach (var x in new[] { -0.13f, 0.13f })
            {
                HeatSetupBuilder.Part(nigel, PrimitiveType.Cube, "Thigh", new Vector3(x, 0.54f, 0.22f), new Vector3(0.16f, 0.15f, 0.5f), trousers);
                HeatSetupBuilder.Part(nigel, PrimitiveType.Cube, "Shin", new Vector3(x, 0.26f, 0.42f), new Vector3(0.13f, 0.48f, 0.13f), trousers);
                HeatSetupBuilder.Part(nigel, PrimitiveType.Cube, "Slipper", new Vector3(x, 0.05f, 0.5f), new Vector3(0.14f, 0.09f, 0.28f), chair);
            }
            HeatSetupBuilder.Part(nigel, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.42f, 0.02f), new Vector3(0.32f, 0.36f, 0.32f), skin);
            HeatSetupBuilder.Part(nigel, PrimitiveType.Sphere, "HairL", new Vector3(-0.15f, 1.44f, -0.03f), new Vector3(0.12f, 0.2f, 0.22f), hair);
            HeatSetupBuilder.Part(nigel, PrimitiveType.Sphere, "HairR", new Vector3(0.15f, 1.44f, -0.03f), new Vector3(0.12f, 0.2f, 0.22f), hair);
            HeatSetupBuilder.Part(nigel, PrimitiveType.Sphere, "Nose", new Vector3(0f, 1.39f, 0.2f), new Vector3(0.09f, 0.08f, 0.14f), skin);
            foreach (var x in new[] { -0.065f, 0.065f })
                HeatSetupBuilder.Part(nigel, PrimitiveType.Cylinder, "Binocular", new Vector3(x, 1.47f, 0.24f), new Vector3(0.09f, 0.09f, 0.09f), dark)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var arm = HeatSetupBuilder.Part(nigel, PrimitiveType.Capsule, "Arm", new Vector3(-0.2f, 1.2f, 0.16f), new Vector3(0.11f, 0.2f, 0.11f), cardigan);
            arm.transform.localRotation = Quaternion.Euler(-40f, 0f, -20f);
            var notebook = HeatSetupBuilder.Part(nigel, PrimitiveType.Cube, "Notebook", new Vector3(0.12f, 0.68f, 0.3f), new Vector3(0.2f, 0.02f, 0.26f), paper);
            NpcRosterBuilder.Attach(nigel.gameObject);
            notebook.transform.localRotation = Quaternion.Euler(-12f, 14f, 0f);
            HeatSetupBuilder.Label(nigel, "NOSY NIGEL", new Vector3(0f, 1.95f, 0f), 0.025f, new Color(1f, 0.9f, 0.6f)).gameObject.AddComponent<NameTag>();

            var reach = nigel.gameObject.AddComponent<CapsuleCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, 1.1f, 0.1f); // up to eye height: he's sitting, you aren't
            reach.height = 2.3f;
            reach.radius = 0.5f;
            // People walk round him.
            var obstacle = nigel.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.center = new Vector3(0f, 0.8f, 0.1f);
            obstacle.size = new Vector3(0.7f, 1.6f, 1f);
            obstacle.carving = true;
            nigel.gameObject.AddComponent<NosyNigel>();
        }

        static void BuildSquad(Transform root)
        {
            var uniform = HeatSetupBuilder.LoadOrCreateMaterial("GB_Officer", new Color(0.62f, 0.88f, 0.64f));
            var cap = HeatSetupBuilder.LoadOrCreateMaterial("GB_OfficerCap", new Color(0.18f, 0.42f, 0.24f));
            var badge = HeatSetupBuilder.LoadOrCreateMaterial("GB_OfficerBadge", new Color(0.98f, 0.85f, 0.25f));
            var skin = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopSkin", new Color(0.9f, 0.75f, 0.62f));
            var coat = HeatSetupBuilder.LoadOrCreateMaterial("Raid_ThymeCoat", new Color(0.16f, 0.3f, 0.2f));
            var leaf = HeatSetupBuilder.LoadOrCreateMaterial("Raid_ThymeLeaf", new Color(0.42f, 0.72f, 0.32f));
            var dark = HeatSetupBuilder.LoadOrCreateMaterial("Raid_Binoculars", new Color(0.14f, 0.14f, 0.16f));

            var squad = new GameObject("RaidSquad").transform;
            squad.SetParent(root, false);
            var members = new Transform[3];

            // Minister Basil Thyme: tall, thin, a long coat, a tall hat with a sprig in it, a thin moustache and a magnifying glass.
            var thyme = members[0] = new GameObject("MinisterThyme").transform;
            thyme.SetParent(squad, false);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Cylinder, "Coat", new Vector3(0f, 0.72f, 0f), new Vector3(0.52f, 0.66f, 0.44f), coat);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Capsule, "Chest", new Vector3(0f, 1.3f, 0f), new Vector3(0.46f, 0.42f, 0.36f), coat);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Cube, "Sash", new Vector3(0f, 1.25f, 0.19f), new Vector3(0.1f, 0.62f, 0.02f), badge).transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.86f, 0f), new Vector3(0.28f, 0.4f, 0.3f), skin);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Sphere, "Nose", new Vector3(0f, 1.87f, 0.18f), new Vector3(0.06f, 0.06f, 0.18f), skin);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Cube, "Moustache", new Vector3(0f, 1.79f, 0.15f), new Vector3(0.26f, 0.02f, 0.03f), dark);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Cylinder, "HatBrim", new Vector3(0f, 2.02f, 0f), new Vector3(0.5f, 0.015f, 0.5f), dark);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Cylinder, "Hat", new Vector3(0f, 2.2f, 0f), new Vector3(0.31f, 0.18f, 0.31f), coat);
            for (var i = 0; i < 3; i++)
                HeatSetupBuilder.Part(thyme, PrimitiveType.Sphere, "Sprig", new Vector3(0.16f, 2.2f + i * 0.11f, 0.06f), new Vector3(0.05f, 0.13f, 0.09f), leaf)
                    .transform.localRotation = Quaternion.Euler(0f, 0f, -20f + i * 20f);
            var glass = HeatSetupBuilder.Part(thyme, PrimitiveType.Cylinder, "Glass", new Vector3(0.36f, 1.35f, 0.3f), new Vector3(0.26f, 0.015f, 0.26f), badge);
            glass.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            HeatSetupBuilder.Part(thyme, PrimitiveType.Cylinder, "GlassHandle", new Vector3(0.36f, 1.12f, 0.3f), new Vector3(0.04f, 0.12f, 0.04f), dark);
            HeatSetupBuilder.Label(thyme, "MINISTER BASIL THYME", new Vector3(0f, 2.75f, 0f), 0.025f, new Color(1f, 0.85f, 0.5f)).gameObject.AddComponent<NameTag>();

            for (var i = 1; i < members.Length; i++)
            {
                var officer = members[i] = new GameObject($"RaidOfficer_{i}").transform;
                officer.SetParent(squad, false);
                HeatSetupBuilder.Part(officer, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.92f, 0f), new Vector3(0.78f, 0.92f, 0.78f), uniform);
                HeatSetupBuilder.Part(officer, PrimitiveType.Cylinder, "Cap", new Vector3(0f, 1.9f, 0f), new Vector3(0.62f, 0.09f, 0.62f), cap);
                HeatSetupBuilder.Part(officer, PrimitiveType.Cube, "CapBrim", new Vector3(0f, 1.84f, 0.32f), new Vector3(0.5f, 0.04f, 0.3f), cap);
                HeatSetupBuilder.Part(officer, PrimitiveType.Cube, "Badge", new Vector3(0.16f, 1.35f, 0.38f), new Vector3(0.14f, 0.16f, 0.04f), badge);
                HeatSetupBuilder.Part(officer, PrimitiveType.Cube, "EvidenceBag", new Vector3(-0.5f, 0.75f, 0.1f), new Vector3(0.22f, 0.42f, 0.34f), cap);
            }
            foreach (var member in members)
            {
                NpcRosterBuilder.Attach(member.gameObject);
                member.gameObject.SetActive(false);
            }

            var component = squad.gameObject.AddComponent<RaidSquad>();
            var so = new SerializedObject(component);
            HeatSetupBuilder.SetArray(so.FindProperty("m_Members"), members);
            SetVectors(so.FindProperty("m_Starts"), k_Starts);
            SetVectors(so.FindProperty("m_Doors"), k_Doors);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetVectors(SerializedProperty property, Vector3[] values)
        {
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).vector3Value = values[i];
        }
    }
}
