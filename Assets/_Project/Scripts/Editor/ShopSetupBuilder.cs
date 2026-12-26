using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.29: one shop screen for every shopkeeper. The co-op's display tables go and Cashier Fern gets a counter in the middle that
    /// sells everything; Granny Edda and Dmitri get a shop name and look. Safe to run again.
    /// </summary>
    public static class ShopSetupBuilder
    {
        const string k_Data = "Assets/_Project/Data";
        const string k_Counter = "CashierFern";

        [MenuItem("Protein Underground/Add Shop Screen (0.1.29)", priority = 27)]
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
            var coop = GameObject.Find("GreenLeafCoop");
            var director = Object.FindAnyObjectByType<DisguiseDirector>();
            var edda = AssetDatabase.LoadAssetAtPath<VendorDefinition>($"{k_Data}/GrannyEdda.asset");
            var dmitri = AssetDatabase.LoadAssetAtPath<VendorDefinition>($"{k_Data}/Dmitri.asset");
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/Shop.uxml");
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/GamePanelSettings.asset");
            if (coop == null || director == null || edda == null || dmitri == null || tree == null || panel == null)
                return "Shop screen setup failed: the co-op, a vendor or the screen's files are missing.";

            // --- the co-op: no more tables, everything from Fern.
            var removed = RemoveTables(coop.transform);
            var so = new SerializedObject(director);
            so.FindProperty("m_CoopCounter").objectReferenceValue = BuildCounter(coop.transform);
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- the other two.
            edda.ShopName = "Edda's Kitchen Table";
            edda.Motto = "Fresh. Local. A felony.";
            edda.Theme = "farm";
            EditorUtility.SetDirty(edda);
            dmitri.ShopName = "Dmitri's Truck";
            dmitri.Motto = "Totally Legal Vegetable Logistics";
            dmitri.Theme = "truck";
            EditorUtility.SetDirty(dmitri);

            // --- the screen.
            var screen = Object.FindAnyObjectByType<ShopScreen>();
            if (screen == null)
            {
                var go = new GameObject("ShopUI");
                go.AddComponent<UIDocument>();
                screen = go.AddComponent<ShopScreen>();
            }
            var document = screen.GetComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = tree;
            document.sortingOrder = -0.45f; // above the HUD and the phone's pop-ups, below the day summary and the menus
            EditorUtility.SetDirty(document);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Shop screen: {removed} co-op tables removed, Fern sells everything; the same screen for {edda.DisplayName} and {dmitri.DisplayName}.";
        }

        static int RemoveTables(Transform coop)
        {
            var old = new List<GameObject>();
            foreach (Transform child in coop)
                if (child.name.StartsWith("Display_") || child.name == "BakingShelf")
                    old.Add(child.gameObject);
            foreach (var go in old)
                Object.DestroyImmediate(go);
            return old.Count;
        }

        /// <summary>Cashier Fern at the rear of the shop. Her local +z points at the street.</summary>
        internal static Transform BuildCounter(Transform coop)
        {
            foreach (var name in new[] { k_Counter, "Counter" })
            {
                var old = coop.Find(name);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }
            var wood = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopWood", new Color(0.55f, 0.4f, 0.25f));
            var green = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopGreen", new Color(0.55f, 0.78f, 0.5f));
            var cream = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopCream", new Color(0.96f, 0.94f, 0.85f));
            var apron = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopApron", new Color(0.3f, 0.6f, 0.3f));
            var skin = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopSkin", new Color(0.9f, 0.75f, 0.62f));
            var dark = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopGlass", new Color(0.25f, 0.35f, 0.35f));

            var fern = new GameObject(k_Counter).transform;
            fern.SetParent(coop, false);
            fern.localPosition = World.GreenLeafMarket.Cashier;
            HeatSetupBuilder.Part(fern, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.85f, 0f), new Vector3(0.5f, 0.85f, 0.4f), apron);
            HeatSetupBuilder.Part(fern, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.85f, 0f), new Vector3(0.32f, 0.36f, 0.32f), skin);
            HeatSetupBuilder.Part(fern, PrimitiveType.Cube, "Badge", new Vector3(0f, 1.25f, 0.21f), new Vector3(0.12f, 0.06f, 0.01f), cream);
            GrocerySetupBuilder.Sign(fern, "CASHIER FERN", new Vector3(0f, 2.3f, 0f), 0.014f, new Color(0.75f, 1f, 0.7f));

            HeatSetupBuilder.Part(fern, PrimitiveType.Cube, "Counter", new Vector3(0f, 0.5f, 0.65f), new Vector3(2.4f, 1f, 0.55f), wood).AddComponent<BoxCollider>();
            HeatSetupBuilder.Part(fern, PrimitiveType.Cube, "CounterTop", new Vector3(0f, 1.02f, 0.65f), new Vector3(2.55f, 0.06f, 0.68f), cream);
            for (var i = 0; i < 5; i++) // the counter's striped front
                HeatSetupBuilder.Part(fern, PrimitiveType.Cube, $"Stripe_{i}", new Vector3(-0.96f + i * 0.48f, 0.5f, 0.93f), new Vector3(0.24f, 0.9f, 0.02f), green);
            HeatSetupBuilder.Part(fern, PrimitiveType.Cube, "Till", new Vector3(0.75f, 1.16f, 0.6f), new Vector3(0.38f, 0.22f, 0.32f), dark);
            HeatSetupBuilder.Part(fern, PrimitiveType.Cylinder, "Pot", new Vector3(-0.85f, 1.13f, 0.65f), new Vector3(0.2f, 0.08f, 0.2f), wood);
            HeatSetupBuilder.Part(fern, PrimitiveType.Sphere, "Plant", new Vector3(-0.85f, 1.33f, 0.65f), new Vector3(0.32f, 0.3f, 0.32f), apron);
            World.StreetPiece.DressBeside(fern, "Counter look", World.StreetPiece.Kind.Counter);

            var reach = fern.gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, 1.1f, 0.5f);
            reach.size = new Vector3(2.7f, 2.2f, 1.2f);
            NpcRosterBuilder.Attach(fern.gameObject);
            fern.gameObject.AddComponent<CoopCounter>();
            return fern;
        }
    }
}
