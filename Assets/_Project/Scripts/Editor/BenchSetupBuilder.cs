using System.Collections.Generic;
using System.IO;
using ProteinUnderground.Bench;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.10: runs the 0.1.9 setup, then swaps the greybox garage workbench for the real model (one bench, with both
    /// packing spots on its top) and adds the bench shelf: a container under the bench for empty packaging, which the bench
    /// spots pack with, and which shows up as props on the shelves.
    /// </summary>
    public static class BenchSetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_BenchFolder = "Assets/_Project/Data/Bench";
        const string k_ModelName = "Workbench";
        const string k_PrefabPath = "Assets/_Project/Art/Models/Workbench/Workbench.prefab";
        const string k_ShelvesJson = "Art/Source/Workbench/shelves.json";
        const string k_Root = "GarageBench";

        // The greybox bench was 1.6 x 1 x 3.5 m centred here; the packing spots sit on its top at x 20.8.
        static readonly Vector3 k_BenchCentre = new Vector3(20.8f, 0f, 3f);
        const float k_BenchYaw = 270f;       // the model's front (+Z) faces into the room (-X)
        const float k_PropSpacing = 0.19f;   // metres between prop places along a shelf
        const float k_FrontRow = 0.24f;
        const float k_ZoneMargin = 0.04f;    // how far the shelf and packing zones reach past the bench's solid collider      // normalised depth of the row of props (0 = front edge)

        const string k_Tip = "The garage workbench packs with the empty packaging on its shelves, not what is in your backpack. " +
                             "Walk up to the shelves under the bench, press E and put your tofu boxes, oat-milk cartons or kale bags on them first.";
        // The first 0.1.10 build's tip, from before the shelf held packaging; removed when setting up again.
        const string k_OldTip = "Packed goods can live on the garage workbench shelf now: walk up to the shelves under the bench and press E. " +
                                "Packed only, and they spoil like in your backpack, but runners will take from it too. Tick 'finished packs onto this shelf' and packing fills it for you.";

        [System.Serializable]
        class Shelves
        {
            public float[] shelf_tops;
            public float[] shelf_clear_to;
            public float[] inner_x;
            public float post_x;
        }

        [MenuItem("Protein Underground/Set Up Bench Shelf (0.1.10)", priority = 12)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var runnerReport = RunnerSetupBuilder.Setup();

            if (!AssetDatabase.IsValidFolder(k_BenchFolder))
                AssetDatabase.CreateFolder(k_DataFolder, "Bench");
            var settings = HeatSetupBuilder.LoadOrCreate<BenchShelfSettings>($"{k_BenchFolder}/BenchShelfSettings.asset", _ => { });
            if (settings.UnitsPerProp == 1)
            {
                settings.UnitsPerProp = 4; // the shelf holds packaging in bundles of 10, not single packed units
                EditorUtility.SetDirty(settings);
            }
            var modelReport = ModelImportPipeline.Make(k_ModelName);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(k_PrefabPath);
            if (prefab == null)
                return $"{runnerReport} Bench: NO WORKBENCH PREFAB ({modelReport}).";
            var shelves = JsonUtility.FromJson<Shelves>(File.ReadAllText(k_ShelvesJson));

            // ---- the benches
            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var greybox = GameObject.Find(k_ModelName);
            var parent = greybox != null ? greybox.transform.parent : null;
            if (greybox != null)
                Object.DestroyImmediate(greybox);
            var root = new GameObject(k_Root).transform;
            root.SetParent(parent, false);
            root.position = k_BenchCentre;

            var size = BenchSize(prefab);
            var benchGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            benchGo.name = "Workbench";
            benchGo.transform.localPosition = Vector3.zero;
            benchGo.transform.localRotation = Quaternion.Euler(0f, k_BenchYaw, 0f);
            var benches = new List<Transform> { benchGo.transform };

            // ---- the shelf container (the bench's own)
            var shelfGo = new GameObject("BenchShelf");
            shelfGo.transform.SetParent(root, false);
            shelfGo.AddComponent<NetworkObject>();
            var container = shelfGo.AddComponent<InventoryContainer>();
            var cso = new SerializedObject(container);
            cso.FindProperty("m_Kind").enumValueIndex = (int)ContainerKind.Shelf;
            cso.FindProperty("m_DisplayName").stringValue = "bench shelf";
            cso.FindProperty("m_SlotCount").intValue = settings.Slots;
            cso.FindProperty("m_PackagingOnly").boolValue = true;
            cso.ApplyModifiedPropertiesWithoutUndo();
            var shelf = shelfGo.AddComponent<BenchShelf>();
            var sso = new SerializedObject(shelf);
            sso.FindProperty("m_Settings").objectReferenceValue = settings;
            sso.ApplyModifiedPropertiesWithoutUndo();
            var storage = shelfGo.AddComponent<StorageInteractable>();
            var stso = new SerializedObject(storage);
            stso.FindProperty("m_Verb").stringValue = "Open the";
            stso.ApplyModifiedPropertiesWithoutUndo();
            // Two zones wrap the bench, each a little bigger than its solid collider so the look ray meets them first:
            // everything under the top (front, ends, back, down to the floor) opens the shelf, and the top slab and the
            // space above it pack. The root is not turned: world x runs across the bench (front at -x), z along it.
            var slabUnderside = shelves.shelf_clear_to[shelves.shelf_clear_to.Length - 1] * size.y;
            var trigger = shelfGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, slabUnderside * 0.5f, 0f);
            trigger.size = new Vector3(size.z + 2f * k_ZoneMargin, slabUnderside, size.x + 2f * k_ZoneMargin);

            // Both packing spots share the one bench: a quarter of its length either side of the middle. Each one's trigger
            // is its half of the top: from the underside of the slab (so its edge counts) up to above eye height.
            foreach (var bench in Object.FindObjectsByType<PackingBench>(FindObjectsInactive.Include))
            {
                if (!bench.name.StartsWith("PackSpot_"))
                    continue;
                var spotIndex = bench.name == "PackSpot_0" ? 0 : 1;
                var spotPos = bench.transform.position;
                spotPos.z = k_BenchCentre.z + (spotIndex == 0 ? -0.25f : 0.25f) * size.x;
                bench.transform.position = spotPos;
                var labelText = spotIndex == 0 ? "PACKING SPOT A" : "PACKING SPOT B";
                foreach (var label in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                {
                    if (label.text != labelText)
                        continue;
                    var labelPos = label.transform.position;
                    labelPos.z = spotPos.z;
                    label.transform.position = labelPos;
                    EditorUtility.SetDirty(label.transform);
                }
                var benchSo = new SerializedObject(bench);
                benchSo.FindProperty("m_UsesBenchShelf").boolValue = true; // packs with the shelf's packaging
                benchSo.ApplyModifiedPropertiesWithoutUndo();
                var box = bench.GetComponent<BoxCollider>();
                if (box == null)
                    continue;
                var bottom = k_BenchCentre.y + slabUnderside;
                const float top = 1.7f;
                var endZ = k_BenchCentre.z + (spotIndex == 0 ? -1f : 1f) * (size.x * 0.5f + k_ZoneMargin);
                var worldMin = new Vector3(k_BenchCentre.x - size.z * 0.5f - k_ZoneMargin, bottom, Mathf.Min(endZ, k_BenchCentre.z));
                var worldMax = new Vector3(k_BenchCentre.x + size.z * 0.5f + k_ZoneMargin, top, Mathf.Max(endZ, k_BenchCentre.z));
                // The spot is turned a quarter round, so its local box is the world box with its axes swapped.
                box.center = bench.transform.InverseTransformPoint((worldMin + worldMax) * 0.5f);
                var localSize = bench.transform.InverseTransformVector(worldMax - worldMin);
                box.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
                EditorUtility.SetDirty(box);
            }

            // ---- the props on the shelves
            var viewGo = new GameObject("ShelfView");
            viewGo.transform.SetParent(root, false);
            var templates = new GameObject("PropTemplates").transform;
            templates.SetParent(viewGo.transform, false);
            templates.gameObject.SetActive(false);
            var props = new[] { TofuBox(templates), Carton(templates), KaleBag(templates) };
            var placesRoot = new GameObject("Places").transform;
            placesRoot.SetParent(viewGo.transform, false);
            var places = Places(shelves, size, benches, placesRoot);
            var view = viewGo.AddComponent<BenchShelfView>();
            var vso = new SerializedObject(view);
            vso.FindProperty("m_Container").objectReferenceValue = container;
            vso.FindProperty("m_Settings").objectReferenceValue = settings;
            HeatSetupBuilder.SetArray(vso.FindProperty("m_Places"), places.ToArray());
            HeatSetupBuilder.SetArray(vso.FindProperty("m_CoverProps"), props);
            vso.ApplyModifiedPropertiesWithoutUndo();

            AddTip();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{runnerReport} Bench set up: {modelReport} One bench ({size.x:0.00} m) with both packing spots, a {settings.Slots}-slot " +
                   $"packaging-only bench shelf the spots pack from, {places.Count} prop places on the shelves.";
        }

        /// <summary>Length (x), height (y) and depth (z) of the model in its own axes.</summary>
        static Vector3 BenchSize(GameObject prefab)
        {
            var box = prefab.GetComponent<BoxCollider>();
            return box != null ? box.size : new Vector3(1.75f, 1f, 0.9f);
        }

        /// <summary>
        /// Prop places in fill order: the top shelf first (most visible), then down; along each shelf from one end to
        /// the other. One row along the front of each shelf, clear of the middle post.
        /// shelves.json is normalised over the source model in Blender axes; the export turned it half round, so the
        /// model's local x runs the other way and its front is +z.
        /// </summary>
        static List<Transform> Places(Shelves s, Vector3 size, List<Transform> benches, Transform parent)
        {
            var spans = new List<(float from, float to)>
            {
                (s.inner_x[0], s.post_x - 0.03f),
                (s.post_x + 0.03f, s.inner_x[1]),
            };
            var along = new List<float>();
            foreach (var (from, to) in spans)
            {
                var length = (to - from) * size.x;
                var count = Mathf.Max(0, Mathf.FloorToInt(length / k_PropSpacing));
                var margin = (length - count * k_PropSpacing) * 0.5f;
                for (var k = 0; k < count; k++)
                    along.Add(from + (margin + (k + 0.5f) * k_PropSpacing) / size.x);
            }
            var places = new List<Transform>();
            for (var shelf = s.shelf_tops.Length - 1; shelf >= 0; shelf--)
            {
                foreach (var u in along)
                {
                    foreach (var bench in benches)
                    {
                        var local = new Vector3(-(u - 0.5f) * size.x, s.shelf_tops[shelf] * size.y, (0.5f - k_FrontRow) * size.z);
                        var place = new GameObject($"Place_{places.Count:00}").transform;
                        place.SetParent(parent, false);
                        place.position = bench.TransformPoint(local);
                        place.rotation = bench.rotation;
                        places.Add(place);
                    }
                }
            }
            return places;
        }

        // ---- placeholder props (to be replaced by the owner's models): x along the shelf, z towards the front

        static GameObject TofuBox(Transform parent)
        {
            var go = new GameObject("Prop_TofuBox");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 1.15f;
            var white = HeatSetupBuilder.LoadOrCreateMaterial("Prop_TofuWhite", new Color(0.95f, 0.94f, 0.88f));
            var green = HeatSetupBuilder.LoadOrCreateMaterial("Prop_TofuGreen", new Color(0.25f, 0.6f, 0.3f));
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Box", new Vector3(0f, 0.035f, 0f), new Vector3(0.16f, 0.07f, 0.11f), white);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Label", new Vector3(0f, 0.036f, 0.0555f), new Vector3(0.12f, 0.03f, 0.002f), green);
            return go;
        }

        static GameObject Carton(Transform parent)
        {
            var go = new GameObject("Prop_OatMilkCarton");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 1.4f;
            var beige = HeatSetupBuilder.LoadOrCreateMaterial("Prop_CartonBeige", new Color(0.93f, 0.86f, 0.7f));
            var blue = HeatSetupBuilder.LoadOrCreateMaterial("Prop_CartonBlue", new Color(0.3f, 0.5f, 0.85f));
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Body", new Vector3(0f, 0.055f, 0f), new Vector3(0.075f, 0.11f, 0.075f), beige);
            var top = HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Gable", new Vector3(0f, 0.12f, 0f), new Vector3(0.075f, 0.025f, 0.053f), blue);
            top.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Band", new Vector3(0f, 0.06f, 0.038f), new Vector3(0.06f, 0.03f, 0.002f), blue);
            return go;
        }

        static GameObject KaleBag(Transform parent)
        {
            var go = new GameObject("Prop_KaleBag");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 1.35f;
            var kale = HeatSetupBuilder.LoadOrCreateMaterial("Prop_KaleGreen", new Color(0.35f, 0.68f, 0.3f));
            var seal = HeatSetupBuilder.LoadOrCreateMaterial("Prop_KaleSeal", new Color(0.2f, 0.42f, 0.18f));
            var bag = HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Bag", new Vector3(0f, 0.06f, 0f), new Vector3(0.12f, 0.12f, 0.05f), kale);
            bag.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Seal", new Vector3(0f, 0.125f, -0.008f), new Vector3(0.12f, 0.015f, 0.02f), seal);
            return go;
        }

        static void AddTip()
        {
            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints == null)
                return;
            var so = new SerializedObject(hints);
            var list = so.FindProperty("m_Hints");
            for (var i = list.arraySize - 1; i >= 0; i--)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue == k_OldTip)
                    list.DeleteArrayElementAtIndex(i);
            }
            ProgressSetupBuilder.AddTip(list, 10.4f, k_Tip);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
