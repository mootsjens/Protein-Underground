using System.Collections.Generic;
using ProteinUnderground.Base;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.17: runs the 0.1.16 setup, then gives the crew a small starter lock-up by the main street (Lock-Up 7) and moves
    /// every station into it: Ron's rickety workbench, the fridge, the sink, the bed, the crate gym, Big Ron's envelope, the
    /// wage tin and the cash drop. The big garage next door is shut and for sale. The upgrade board is gone: its entries
    /// are the Bolt &amp; Brick catalogue on the phone, and the third packing spot is a folding table that comes flat-packed.
    /// </summary>
    public static class PropertySetupBuilder
    {
        const string k_ProgressFolder = "Assets/_Project/Data/Progress";
        const string k_NavMeshPath = "Assets/_Project/Scenes/Burrows/NavMesh-Greybox.asset";

        // The lock-up: outside x 8..15, z -18.5..-11.5, 0.4 m walls, a 1.8 m door in the west wall facing the street.
        const float k_X0 = 8f, k_X1 = 15f, k_Z0 = -18.5f, k_Z1 = -11.5f, k_H = 3.2f, k_T = 0.4f;
        const float k_DoorZ = -15f, k_DoorHalf = 0.9f, k_DoorHeight = 2.3f;
        static readonly Rect k_LockUpRoom = Rect.MinMaxRect(k_X0 + k_T, k_Z0 + k_T, k_X1 - k_T, k_Z1 - k_T);
        static readonly Rect k_LockUpDoor = Rect.MinMaxRect(k_X0 + k_T, k_DoorZ - k_DoorHalf, k_X0 + k_T + 1.2f, k_DoorZ + k_DoorHalf);
        static readonly Rect k_GarageRoom = Rect.MinMaxRect(8.4f, -6.6f, 21.6f, 6.6f);
        static readonly Rect k_GarageDoor = Rect.MinMaxRect(8.4f, -4.2f, 10.2f, 4.2f);

        [MenuItem("Protein Underground/Set Up Lock-Up and Catalogue (0.1.17)", priority = 19)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var earlier = FurnitureSetupBuilder.Setup();
            var report = new List<string>();

            // --- the catalogue: the old board's entries, renamed, plus the garage (appended: saves store list positions).
            var settings = AssetDatabase.LoadAssetAtPath<ProgressSettings>($"{k_ProgressFolder}/ProgressSettings.asset");
            var garageIndex = -1;
            var tableIndex = -1;
            if (settings != null)
            {
                var garage = HeatSetupBuilder.LoadOrCreate<UpgradeDefinition>($"{k_ProgressFolder}/Upgrade_garage.asset", _ => { });
                Set(garage, "garage", "The big garage", 900, 1, true, UpgradeEffect.Garage, CatalogueKind.Property,
                    "Fourteen by fourteen metres of concrete and possibility, right next to the lock-up. Room for everything you'll ever buy.");
                if (!settings.Upgrades.Contains(garage))
                    settings.Upgrades.Add(garage);
                foreach (var u in settings.Upgrades)
                {
                    if (u == null)
                        continue;
                    switch (u.Effect)
                    {
                        case UpgradeEffect.Fridge:
                            Set(u, u.Id, "Fridge seal kit", u.Cost, u.RequiredRank, u.RequiresLoanPaid, u.Effect, CatalogueKind.Gear,
                                "A rubber seal that actually seals. Your fridges spoil goods half as fast.");
                            break;
                        case UpgradeEffect.Backpack:
                            Set(u, u.Id, "Hiking rucksacks", u.Cost, u.RequiredRank, u.RequiresLoanPaid, u.Effect, CatalogueKind.Gear,
                                "With NATURE WALK patches. Everyone in the crew gets 2 more backpack slots.");
                            break;
                        case UpgradeEffect.Lookout:
                            Set(u, u.Id, "Lookout Lenny", u.Cost, u.RequiredRank, u.RequiresLoanPaid, u.Effect, CatalogueKind.Gear,
                                "Lenny sits on your roof eating sunflower seeds. He texts the crew when an officer comes near home.");
                            break;
                        case UpgradeEffect.PackingSpot:
                            Set(u, u.Id, "Folding packing table", u.Cost, u.RequiredRank, u.RequiresLoanPaid, u.Effect, CatalogueKind.Furniture,
                                "A wobbly table with its own packing spot. Comes flat-packed: put it up at home and three of you can pack at once.");
                            break;
                        case UpgradeEffect.Permit:
                            Set(u, u.Id, "Forged permit", u.Cost, u.RequiredRank, u.RequiresLoanPaid, u.Effect, CatalogueKind.Gear,
                                "'Certified Kale Courier'. Once a day, the first checkpoint check treats you as low heat.");
                            break;
                    }
                }
                garageIndex = settings.Upgrades.IndexOf(garage);
                tableIndex = settings.Upgrades.FindIndex(u => u != null && u.Effect == UpgradeEffect.PackingSpot);
                if (settings.Ranks.Count >= 3)
                {
                    settings.Ranks[0].Unlocks = "Big Ron's loan\nThe Bolt & Brick catalogue on your phone";
                    settings.Ranks[1].Unlocks = "Dmitri's whey truck at the old rail yard\nWhey orders from gym types\n" +
                                                "The big garage, Lookout Lenny and a folding packing table in the catalogue";
                    settings.Ranks[2].Unlocks = "A forged checkpoint permit in the catalogue\nMaple Heights and fountain deliveries via the north gate";
                }
                settings.GarageCentre = new Vector3((k_X0 + k_X1) * 0.5f, 0f, k_DoorZ);
                EditorUtility.SetDirty(settings);
                report.Add($"catalogue: {settings.Upgrades.Count} entries (garage #{garageIndex}, table #{tableIndex})");
            }

            // --- the lock-up building (under the greybox so the navmesh sees its walls).
            var greybox = GameObject.Find("Greybox");
            var oldLockUp = GameObject.Find("LockUp7");
            if (oldLockUp != null)
                Object.DestroyImmediate(oldLockUp);
            var lockUp = new GameObject("LockUp7").transform;
            lockUp.SetParent(greybox != null ? greybox.transform : null, false);
            BuildLockUp(lockUp);
            lockUp.gameObject.AddComponent<World.TownExterior>().site = World.TownExterior.Site.LockUp;

            // --- the stations move in (all keep their rotation; labels are children).
            var moved = new List<string>();
            Move("GarageBench", new Vector3(13.8f, 0f, -13.2f), moved);
            Move("GarageFridge", new Vector3(14.1f, 0f, -15.6f), moved);
            Move("CashDrop", new Vector3(14.2f, 0f, -17.6f), moved);
            Move("GymBench", new Vector3(12.2f, 0f, -16.95f), moved);
            Move("GarageSink", new Vector3(9.8f, 0f, -17.6f), moved);
            Move("Bed", new Vector3(10.1f, 0f, -12.55f), moved);
            Move("WageTin", new Vector3(12.6f, 0f, -11.95f), moved);
            Move("BigRonEnvelope", new Vector3(11.65f, 1.6f, -11.95f), moved);
            Move("CrewCorner", new Vector3(12.4f, 0f, -14.6f), moved);
            report.Add($"moved into the lock-up: {string.Join(", ", moved)}");

            var bench = GameObject.Find("GarageBench");
            if (bench != null)
            {
                var benchFurniture = bench.GetComponent<Furniture>();
                var so = new SerializedObject(benchFurniture);
                so.FindProperty("m_DisplayName").stringValue = "Rickety workbench";
                so.ApplyModifiedPropertiesWithoutUndo();
                Legacy(bench, -1, new Vector3(20.8f, 3f, 0f));
            }
            var fridge = GameObject.Find("GarageFridge");
            if (fridge != null)
                Legacy(fridge, -1, new Vector3(21.1f, -0.8f, 270f));
            var bed = GameObject.Find("Bed");
            if (bed != null)
            {
                report.Add(FurnitureSetupBuilder.Make(bed, 3, "Bed"));
                Legacy(bed, -1, new Vector3(11.8f, 5.9f, 0f));
            }
            var gym = GameObject.Find("GymBench");
            if (gym != null)
            {
                report.Add(FurnitureSetupBuilder.Make(gym, 4, "Crate gym"));
                Legacy(gym, -1, new Vector3(18.6f, -4.4f, 90f));
            }
            var table = BuildFoldingTable(tableIndex);
            if (table != null)
                report.Add(table);

            // The rest of the old garage kit.
            var board = GameObject.Find("UpgradeBoard");
            if (board != null)
                Object.DestroyImmediate(board);

            // Nothing that moves is baked into the navmesh: it carves its own hole wherever it stands.
            foreach (var piece in Object.FindObjectsByType<Furniture>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                var modifier = piece.GetComponent<NavMeshModifier>();
                if (modifier == null)
                    modifier = piece.gameObject.AddComponent<NavMeshModifier>();
                modifier.ignoreFromBuild = true;
            }

            // --- spawn points and the map pin.
            var spawns = Object.FindAnyObjectByType<PlayerSpawnPoints>();
            if (spawns != null)
            {
                var positions = new[] { new Vector3(10.0f, 0.1f, -14.4f), new Vector3(10.0f, 0.1f, -15.4f), new Vector3(11.2f, 0.1f, -14.4f), new Vector3(11.2f, 0.1f, -15.4f) };
                for (var i = 0; i < spawns.transform.childCount && i < positions.Length; i++)
                    spawns.transform.GetChild(i).SetPositionAndRotation(positions[i], Quaternion.Euler(0f, -90f, 0f));
            }
            var garagePin = GameObject.Find("MapPin_GARAGE");
            if (garagePin != null)
            {
                var oldPin = GameObject.Find("MapPin_LOCKUP");
                if (oldPin != null)
                    Object.DestroyImmediate(oldPin);
                var pin = Object.Instantiate(garagePin, garagePin.transform.parent);
                pin.name = "MapPin_LOCKUP";
                pin.transform.position = new Vector3(11.5f, 0f, k_DoorZ);
                var pinSo = new SerializedObject(pin.GetComponent<MapPin>());
                pinSo.FindProperty("m_Label").stringValue = "LOCK-UP";
                pinSo.FindProperty("m_Color").colorValue = new Color(1f, 0.6f, 0.25f);
                pinSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // --- the garage, shut and for sale; the two places the crew can have.
            var oldProperties = GameObject.Find("Properties");
            if (oldProperties != null)
                Object.DestroyImmediate(oldProperties);
            var properties = new GameObject("Properties").transform;
            var forSale = BuildGarageDoor(properties, garageIndex);

            var director = Object.FindAnyObjectByType<FurnitureDirector>();
            if (director != null)
            {
                var so = new SerializedObject(director);
                var areas = so.FindProperty("m_Areas");
                areas.arraySize = 2;
                Area(areas.GetArrayElementAtIndex(0), "Lock-up", k_LockUpRoom, k_LockUpDoor, -1, null);
                Area(areas.GetArrayElementAtIndex(1), "Garage", k_GarageRoom, k_GarageDoor, garageIndex, forSale);
                so.FindProperty("m_DeliverySpot").vector3Value = new Vector3(7.35f, 0f, -13.3f);
                so.FindProperty("m_DeliveryStep").vector3Value = new Vector3(0f, 0f, 0.95f);
                so.FindProperty("m_BoxMaterial").objectReferenceValue = HeatSetupBuilder.LoadOrCreateMaterial("FlatPackCardboard", new Color(0.74f, 0.57f, 0.36f));
                so.FindProperty("m_TapeMaterial").objectReferenceValue = HeatSetupBuilder.LoadOrCreateMaterial("FlatPackTape", new Color(0.9f, 0.86f, 0.72f));
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // --- texts that said "the garage".
            var rewrites = 0;
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                if (behaviour is BigRonHints || behaviour is ProgressDirector || behaviour is Economy.InventoryContainer)
                    rewrites += Rewrite(behaviour);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/_Project/Data" }))
                rewrites += Rewrite(AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid)));
            report.Add($"{rewrites} texts now say lock-up or home");

            // --- rebake the navmesh with the lock-up walls in it.
            var surface = greybox != null ? greybox.GetComponent<NavMeshSurface>() : null;
            if (surface != null)
            {
                Physics.SyncTransforms();
                surface.BuildNavMesh();
                if (surface.navMeshData != null)
                {
                    if (AssetDatabase.LoadAssetAtPath<NavMeshData>(k_NavMeshPath) != null)
                        AssetDatabase.DeleteAsset(k_NavMeshPath);
                    AssetDatabase.CreateAsset(surface.navMeshData, k_NavMeshPath);
                    EditorUtility.SetDirty(surface);
                    report.Add("navmesh rebaked");
                }
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{earlier} Lock-up: {string.Join("; ", report)}.";
        }

        /// <summary>The texts that said "the garage" now say the lock-up or home (the code defaults were changed too).</summary>
        static readonly Dictionary<string, string> k_Rewrites = new Dictionary<string, string>
        {
            { "You've got $100, a garage and me.", "You've got $100, a lock-up the size of a wardrobe, and me." },
            { "envelope by the garage noticeboard", "envelope in the lock-up" },
            { "the one by the garage door, or Edda's kitchen", "the one in the lock-up, or Edda's kitchen" },
            { "the shelf under the garage bench", "the shelf under your workbench" },
            { "Be in bed in the garage by then", "Be in bed at home (the lock-up, or the garage once it's yours) by then" },
            { "The crate gym in the garage", "The crate gym at home" },
            { "is sniffing round the garage", "is sniffing round the lock-up" },
            { "is near the garage, eating", "is near home, eating" },
            { "\"{name} is near the garage.\"", "\"{name} is near home.\"" },
            { "I'll hang around the garage", "I'll hang around the lock-up" },
            { "Back at the garage.", "Back at the lock-up." },
            { "waiting at the garage", "waiting at home" },
            { "heading to the garage fridge", "heading to the fridge at home" },
            { "walking back to the garage", "walking back home" },
            { "Keep the wage tin in the garage topped up", "Keep the wage tin in the lock-up topped up" },
            { "They'll walk back to the garage", "They'll walk back home" },
            { "is coming back to the garage", "is coming back home" },
            { "You can only sleep in the garage.", "You can only sleep at home: the lock-up, or the garage once it's yours." },
            { "woke up in the garage", "woke up in the lock-up" },
            { "The garage bench packs with what is stored here.", "Your workbench packs with what is stored here." },
            { "at the garage workbench (E)", "at your workbench (E)" },
            { "at the sink in the garage (by the door) or", "at the sink in the lock-up or" },
            { "Train at the crate bench in the garage.", "Train at the crate gym at home." },
            { "from the garage fridge", "from your fridge" },
            { "from the wage tin in the garage", "from the wage tin in the lock-up" },
            { "Wash at a sink (garage, Edda's kitchen)", "Wash at a sink (lock-up, Edda's kitchen)" },
            { "pour it out at the garage sink", "pour it out at the lock-up sink" },
            { "Garage Fridge", "Fridge" },
        };

        /// <summary>Rewrites every string field on an object (scene components and data assets keep their own copies).</summary>
        static int Rewrite(Object target)
        {
            if (target == null)
                return 0;
            var so = new SerializedObject(target);
            var it = so.GetIterator();
            var changed = 0;
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.String)
                    continue;
                var value = it.stringValue;
                var updated = value;
                foreach (var pair in k_Rewrites)
                    updated = updated.Replace(pair.Key, pair.Value);
                if (updated != value)
                {
                    it.stringValue = updated;
                    changed++;
                }
            }
            if (changed > 0)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
            return changed;
        }

        static void Set(UpgradeDefinition u, string id, string name, int cost, int rank, bool loan, UpgradeEffect effect, CatalogueKind kind, string description)
        {
            u.Id = id;
            u.DisplayName = name;
            u.Cost = cost;
            u.RequiredRank = rank;
            u.RequiresLoanPaid = loan;
            u.Effect = effect;
            u.Kind = kind;
            u.Description = description;
            if (u.Value <= 0f)
                u.Value = 1f;
            EditorUtility.SetDirty(u);
        }

        static void Area(SerializedProperty area, string name, Rect room, Rect door, int upgrade, GameObject lockedDoor)
        {
            area.FindPropertyRelative("Name").stringValue = name;
            area.FindPropertyRelative("Room").rectValue = room;
            var doors = area.FindPropertyRelative("Doors");
            doors.arraySize = 1;
            doors.GetArrayElementAtIndex(0).rectValue = door;
            area.FindPropertyRelative("RequiresUpgrade").intValue = upgrade;
            area.FindPropertyRelative("LockedDoor").objectReferenceValue = lockedDoor;
        }

        static void Move(string name, Vector3 position, List<string> moved)
        {
            var go = GameObject.Find(name);
            if (go == null)
                return;
            go.transform.position = position;
            moved.Add(name);
        }

        static void Legacy(GameObject go, int upgrade, Vector3 pose)
        {
            var furniture = go.GetComponent<Furniture>();
            if (furniture == null)
                return;
            var so = new SerializedObject(furniture);
            so.FindProperty("m_RequiresUpgrade").intValue = upgrade;
            so.FindProperty("m_HasLegacyPose").boolValue = true;
            so.FindProperty("m_LegacyPose").vector3Value = pose;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The old third packing spot (side table, spot and label) becomes one piece of furniture you buy.</summary>
        static string BuildFoldingTable(int tableIndex)
        {
            var side = GameObject.Find("SideTable");
            var spot = GameObject.Find("UpgradeSpot");
            if (side == null || spot == null || tableIndex < 0)
                return null;
            var parent = side.transform.parent;
            var root = parent != null && parent.name == "FoldingTable" ? parent.gameObject : null;
            if (root == null)
            {
                root = new GameObject("FoldingTable");
                root.transform.SetParent(parent, false);
                root.transform.SetPositionAndRotation(new Vector3(20.9f, 0f, 5.6f), Quaternion.identity);
            }
            // The spot's floating label stood by itself.
            foreach (var text in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                if (text.text.StartsWith("PACKING SPOT X") || text.text.StartsWith("PACKING SPOT C"))
                {
                    text.text = "PACKING SPOT C\n(folding table)";
                    if (!text.transform.IsChildOf(root.transform) && !text.transform.IsChildOf(spot.transform))
                        text.transform.SetParent(root.transform, true);
                }
            }
            side.transform.SetParent(root.transform, true);
            spot.transform.SetParent(root.transform, true);
            side.SetActive(true);
            foreach (Transform child in root.transform)
                child.gameObject.SetActive(true);
            if (side.GetComponent<BoxCollider>() == null)
                side.AddComponent<BoxCollider>();
            // The plastic folding table model (Art/Models/FoldingTable, built by Source/make_folding_table.py); the side
            // table stays as an invisible box collider the size of the top.
            side.transform.localPosition = new Vector3(0f, 0.718f, 0f);
            side.transform.localScale = new Vector3(0.78f, 0.05f, 1.54f);
            var sideRenderer = side.GetComponent<MeshRenderer>();
            if (sideRenderer != null)
                Object.DestroyImmediate(sideRenderer);
            var sideFilter = side.GetComponent<MeshFilter>();
            if (sideFilter != null)
                Object.DestroyImmediate(sideFilter);
            for (var i = root.transform.childCount - 1; i >= 0; i--)
            {
                var child = root.transform.GetChild(i);
                if (child.name.StartsWith("Leg") || child.name == "Model")
                    Object.DestroyImmediate(child.gameObject);
            }
            var model = FoldingTableModel();
            if (model != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                instance.name = "Model";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.sharedMaterial = renderer.name.Contains("Top") ? Plastic() : renderer.name.Contains("Feet") ? Rubber() : Steel();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                GameObjectUtility.SetStaticEditorFlags(instance, 0);
            }
            // Packing happens on the top, which is lower than the old side table.
            spot.transform.localPosition = new Vector3(0f, 0.775f, 0f);
            var bench = spot.GetComponent<Law.PackingBench>();
            if (bench != null)
            {
                var benchSo = new SerializedObject(bench);
                HeatSetupBuilder.SetArray(benchSo.FindProperty("m_UnlockedVisuals"));
                benchSo.ApplyModifiedPropertiesWithoutUndo();
            }
            var made = FurnitureSetupBuilder.Make(root, 5, "Folding packing table");
            Legacy(root, tableIndex, new Vector3(20.9f, 5.6f, 0f));
            return made;
        }

        const string k_TableFolder = "Assets/_Project/Art/Models/FoldingTable";

        static GameObject FoldingTableModel()
        {
            var path = $"{k_TableFolder}/FoldingTable.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return null;
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importAnimation || !importer.bakeAxisConversion)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.bakeAxisConversion = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static Material TableMaterial(string name, Color color, float smoothness, float metallic)
        {
            var path = $"{k_TableFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(material);
            return material;
        }

        // Off-white blow-moulded plastic with a soft sheen, grey powder-coated steel, black rubber feet.
        static Material Plastic() => TableMaterial("FoldingTable_Plastic", new Color(0.9f, 0.9f, 0.86f), 0.42f, 0f);
        static Material Steel() => TableMaterial("FoldingTable_Steel", new Color(0.32f, 0.33f, 0.35f), 0.55f, 0.65f);
        static Material Rubber() => TableMaterial("FoldingTable_Rubber", new Color(0.06f, 0.06f, 0.06f), 0.15f, 0f);

        static void BuildLockUp(Transform root)
        {
            var wall = HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Wall", new Color(0.43f, 0.52f, 0.49f));
            var rib = HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Rib", new Color(0.36f, 0.44f, 0.42f));
            var floor = HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Floor", new Color(0.37f, 0.35f, 0.32f));
            var roof = HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Roof", new Color(0.32f, 0.29f, 0.29f));
            var trim = HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Trim", new Color(0.9f, 0.48f, 0.2f));
            var sign = HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Sign", new Color(0.16f, 0.2f, 0.2f));
            var mat = HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Mat", new Color(0.55f, 0.2f, 0.18f));
            var cx = (k_X0 + k_X1) * 0.5f;
            var cz = (k_Z0 + k_Z1) * 0.5f;

            Solid(root, "Floor", new Vector3(cx, 0.03f, cz), new Vector3(k_X1 - k_X0, 0.06f, k_Z1 - k_Z0), floor);
            Solid(root, "BackWall", new Vector3(k_X1 - k_T * 0.5f, k_H * 0.5f, cz), new Vector3(k_T, k_H, k_Z1 - k_Z0), wall);
            Solid(root, "NorthWall", new Vector3(cx, k_H * 0.5f, k_Z1 - k_T * 0.5f), new Vector3(k_X1 - k_X0, k_H, k_T), wall);
            Solid(root, "SouthWall", new Vector3(cx, k_H * 0.5f, k_Z0 + k_T * 0.5f), new Vector3(k_X1 - k_X0, k_H, k_T), wall);
            var southLen = (k_DoorZ - k_DoorHalf) - k_Z0;
            var northLen = k_Z1 - (k_DoorZ + k_DoorHalf);
            Solid(root, "FrontWall_S", new Vector3(k_X0 + k_T * 0.5f, k_H * 0.5f, k_Z0 + southLen * 0.5f), new Vector3(k_T, k_H, southLen), wall);
            Solid(root, "FrontWall_N", new Vector3(k_X0 + k_T * 0.5f, k_H * 0.5f, k_Z1 - northLen * 0.5f), new Vector3(k_T, k_H, northLen), wall);
            Solid(root, "Lintel", new Vector3(k_X0 + k_T * 0.5f, (k_DoorHeight + k_H) * 0.5f, k_DoorZ), new Vector3(k_T, k_H - k_DoorHeight, k_DoorHalf * 2f), wall);
            // A slightly crooked roof with a patch nobody fixed.
            var top = Solid(root, "Roof", new Vector3(cx, k_H + 0.12f, cz), new Vector3(k_X1 - k_X0 + 0.5f, 0.24f, k_Z1 - k_Z0 + 0.5f), roof);
            top.transform.rotation = Quaternion.Euler(0f, 0f, 2.5f);
            var patch = HeatSetupBuilder.Part(root, PrimitiveType.Cube, "RoofPatch", new Vector3(cx + 1.4f, k_H + 0.3f, cz - 1.2f), new Vector3(1.6f, 0.05f, 1.1f), rib);
            patch.transform.rotation = Quaternion.Euler(0f, 17f, 2.5f);

            // Corrugated ribs on the street side, an orange door frame, a doormat and the sign.
            for (var z = k_Z0 + 0.35f; z < k_Z1 - 0.2f; z += 0.7f)
            {
                if (Mathf.Abs(z - k_DoorZ) < k_DoorHalf + 0.1f)
                    continue;
                HeatSetupBuilder.Part(root, PrimitiveType.Cube, "Rib", new Vector3(k_X0 - 0.03f, k_H * 0.5f, z), new Vector3(0.06f, k_H - 0.1f, 0.12f), rib);
            }
            HeatSetupBuilder.Part(root, PrimitiveType.Cube, "DoorFrame_S", new Vector3(k_X0 - 0.04f, k_DoorHeight * 0.5f, k_DoorZ - k_DoorHalf - 0.06f), new Vector3(0.1f, k_DoorHeight, 0.12f), trim);
            HeatSetupBuilder.Part(root, PrimitiveType.Cube, "DoorFrame_N", new Vector3(k_X0 - 0.04f, k_DoorHeight * 0.5f, k_DoorZ + k_DoorHalf + 0.06f), new Vector3(0.1f, k_DoorHeight, 0.12f), trim);
            HeatSetupBuilder.Part(root, PrimitiveType.Cube, "DoorFrame_Top", new Vector3(k_X0 - 0.04f, k_DoorHeight + 0.06f, k_DoorZ), new Vector3(0.1f, 0.12f, k_DoorHalf * 2f + 0.24f), trim);
            HeatSetupBuilder.Part(root, PrimitiveType.Cube, "Doormat", new Vector3(k_X0 - 0.45f, 0.07f, k_DoorZ), new Vector3(0.6f, 0.02f, 1.1f), mat);

            var board = new GameObject("Sign").transform;
            board.SetParent(root, false);
            board.SetPositionAndRotation(new Vector3(k_X0 - 0.08f, k_DoorHeight + 0.5f, k_DoorZ), Quaternion.Euler(0f, 90f, 0f));
            HeatSetupBuilder.Part(board, PrimitiveType.Cube, "Board", Vector3.zero, new Vector3(2.3f, 0.55f, 0.05f), sign);
            var title = HeatSetupBuilder.Label(board, "LOCK-UP 7", new Vector3(0f, 0.07f, -0.04f), 0.032f, new Color(1f, 0.82f, 0.35f));
            title.transform.localRotation = Quaternion.identity;
            var small = HeatSetupBuilder.Label(board, "rent: overdue  ·  knock twice", new Vector3(0f, -0.17f, -0.04f), 0.014f, new Color(0.95f, 0.9f, 0.8f));
            small.transform.localRotation = Quaternion.identity;

            // One bare bulb.
            HeatSetupBuilder.Part(root, PrimitiveType.Sphere, "Bulb", new Vector3(cx, k_H - 0.35f, k_DoorZ), Vector3.one * 0.14f,
                HeatSetupBuilder.LoadOrCreateMaterial("LockUp_Bulb", new Color(1f, 0.92f, 0.65f)));
            var light = new GameObject("BulbLight").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.position = new Vector3(cx, k_H - 0.5f, k_DoorZ);
            light.type = LightType.Point;
            light.range = 7f;
            light.intensity = 1.4f;
            light.color = new Color(1f, 0.85f, 0.6f);
            light.shadows = LightShadows.None;
        }

        /// <summary>The garage's roller door, down, with a FOR SALE sign: hidden once the crew buys the place.</summary>
        static GameObject BuildGarageDoor(Transform root, int garageIndex)
        {
            var metal = HeatSetupBuilder.LoadOrCreateMaterial("Garage_RollerDown", new Color(0.55f, 0.6f, 0.66f));
            var slat = HeatSetupBuilder.LoadOrCreateMaterial("Garage_RollerSlat", new Color(0.45f, 0.5f, 0.56f));
            var red = HeatSetupBuilder.LoadOrCreateMaterial("ForSale_Red", new Color(0.85f, 0.18f, 0.16f));
            var go = new GameObject("GarageForSale");
            go.transform.SetParent(root, false);
            // Local +z points into the garage (world +x); local x runs along the door.
            go.transform.SetPositionAndRotation(new Vector3(8.2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            Solid(go.transform, "RollerDoor", new Vector3(0f, 1.9f, 0f), new Vector3(8f, 3.8f, 0.22f), metal, local: true);
            for (var y = 0.35f; y < 3.7f; y += 0.42f)
                HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Slat", new Vector3(0f, y, -0.12f), new Vector3(7.9f, 0.05f, 0.02f), slat);
            var sign = new GameObject("ForSaleSign").transform;
            sign.SetParent(go.transform, false);
            sign.localPosition = new Vector3(0f, 1.7f, -0.15f);
            HeatSetupBuilder.Part(sign, PrimitiveType.Cube, "Board", Vector3.zero, new Vector3(2.4f, 1.1f, 0.04f), red);
            var title = HeatSetupBuilder.Label(sign, "FOR SALE", new Vector3(0f, 0.2f, -0.03f), 0.04f, Color.white);
            title.transform.localRotation = Quaternion.identity;
            var small = HeatSetupBuilder.Label(sign, "the big garage  ·  ask Bolt & Brick\n(phone, SHOP) or press E here", new Vector3(0f, -0.25f, -0.03f), 0.017f, Color.white);
            small.transform.localRotation = Quaternion.identity;
            var sale = go.AddComponent<PropertyForSale>();
            var so = new SerializedObject(sale);
            so.FindProperty("m_Upgrade").intValue = garageIndex;
            so.FindProperty("m_PlaceName").stringValue = "the big garage";
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        static GameObject Solid(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool local = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (local)
                go.transform.localPosition = position;
            else
                go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
    }
}
