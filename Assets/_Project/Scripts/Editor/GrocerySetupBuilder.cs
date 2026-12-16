using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.11: runs the 0.1.10 setup, then adds real groceries to pack with. The Green Leaf Co-op on Main Street sells silken tofu,
    /// oat milk and kale smoothies (legal, dearer than the crates' empty wrappers). The sinks pour the drinks out, leaving rinsed
    /// cartons and bags; silken tofu is packed as it is, with holes scooped out for the eggs. Store-bought packaging fools officers
    /// better. (0.1.12 removed the crates of empty wrappers: see <see cref="NoCratesSetupBuilder"/>.)
    /// </summary>
    public static class GrocerySetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_GroceryFolder = "Assets/_Project/Data/Grocery";
        const string k_LawFolder = "Assets/_Project/Data/Law";
        const string k_Root = "GreenLeafCoop";

        internal const string OldTipStart = "Store-bought beats crate-bought.";
        const string k_Tip = "Don't buy the whole Green Leaf Co-op in one day: past 20 items Cashier Fern starts talking, and talk is heat. " +
                             "At the bench, scoop the tofu gently: go through the bottom and the eggs show.";

        [MenuItem("Protein Underground/Set Up Grocery Store (0.1.11)", priority = 13)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var benchReport = BenchSetupBuilder.Setup();

            if (!AssetDatabase.IsValidFolder(k_GroceryFolder))
                AssetDatabase.CreateFolder(k_DataFolder, "Grocery");
            var settings = HeatSetupBuilder.LoadOrCreate<GrocerySettings>($"{k_GroceryFolder}/GrocerySettings.asset", _ => { });

            // ---- products (appended to the catalog: saved slots refer to products by index)
            var tofu = Product("SilkenTofu", "silken_tofu", "Silken tofu", "block", "blocks", new Color(0.97f, 0.95f, 0.85f));
            var oatMilk = Product("OatMilk", "oat_milk", "Oat milk", "carton", "cartons", new Color(0.88f, 0.78f, 0.55f));
            var oatCarton = Product("RinsedOatCarton", "rinsed_oat_carton", "Rinsed oat-milk cartons", "carton", "cartons", new Color(0.8f, 0.72f, 0.5f));
            var smoothie = Product("KaleSmoothie", "kale_smoothie", "Kale smoothie", "bag", "bags", new Color(0.35f, 0.7f, 0.3f));
            var kaleBag = Product("RinsedKaleBag", "rinsed_kale_bag", "Rinsed kale bags", "bag", "bags", new Color(0.4f, 0.68f, 0.35f));
            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>($"{k_DataFolder}/ProductCatalog.asset");
            if (catalog == null)
                return $"{benchReport} Grocery setup failed: no product catalog.";
            foreach (var product in new[] { tofu, oatMilk, oatCarton, smoothie, kaleBag })
            {
                if (!catalog.Products.Contains(product))
                    catalog.Products.Add(product);
            }
            EditorUtility.SetDirty(catalog);

            // ---- covers: what the co-op sells for each, and the packaging it becomes
            var tofuCover = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_TofuBox.asset");
            var oatCover = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_OatMilkCarton.asset");
            var kaleCover = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_KaleBag.asset");
            if (tofuCover == null || oatCover == null || kaleCover == null)
                return $"{benchReport} Grocery setup failed: covers missing.";
            SetGrocery(tofuCover, tofu, tofu, 2);
            SetGrocery(oatCover, oatMilk, oatCarton, 2);
            SetGrocery(kaleCover, smoothie, kaleBag, 3);

            // ---- the shop
            var market = GameObject.Find(k_Root);
            if (!market || !market.GetComponent<World.GreenLeafMarket>())
                return "Grocery setup failed: the Green Leaf shop building is missing.";
            var director = Object.FindAnyObjectByType<DisguiseDirector>(FindObjectsInactive.Include);
            if (director == null)
                return $"{benchReport} Grocery setup failed: no disguise director.";
            var root = market.transform;
            var counter = ShopSetupBuilder.BuildCounter(root);

            // ---- the director: settings, the counter, and the sinks (the whey-washing ones in the garage and kitchen)
            var so = new SerializedObject(director);
            so.FindProperty("m_GrocerySettings").objectReferenceValue = settings;
            so.FindProperty("m_CoopCounter").objectReferenceValue = counter;
            var sinks = new List<Object>();
            foreach (var sink in Object.FindObjectsByType<Progress.Sink>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                sinks.Add(sink.transform);
            HeatSetupBuilder.SetArray(so.FindProperty("m_Sinks"), sinks.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();

            AddTip();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{benchReport} Grocery store set up: Green Leaf Co-op, {sinks.Count} sinks pour out, " +
                   $"5 grocery products (catalog now {catalog.Products.Count}).";
        }

        static ProductDefinition Product(string asset, string id, string name, string unit, string units, Color color)
        {
            var product = HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_GroceryFolder}/{asset}.asset", p =>
            {
                p.Id = id;
                p.DisplayName = name;
                p.UnitName = unit;
                p.UnitNamePlural = units;
                p.BuyPrice = 0;
                p.BaseSellPrice = 0;
                p.ShelfLifeDays = 10000f; // long-life: "best before 2031"
                p.SlotSize = 1;
                p.MaxStack = 10;
                p.UiColor = color;
                p.IsContraband = false;
                p.HeatWeight = 0f;
            });
            return product;
        }

        static void SetGrocery(CoverDefinition cover, ProductDefinition grocery, ProductDefinition storeWrapper, int price)
        {
            if (cover.Grocery == null)
            {
                cover.GroceryPrice = price;
                cover.GroceryBundle = 5;
            }
            cover.Grocery = grocery;
            cover.StoreWrapper = storeWrapper;
            EditorUtility.SetDirty(cover);
        }

        internal static void Sign(Transform parent, string text, Vector3 position, float size, Color color)
        {
            var label = HeatSetupBuilder.Label(parent, text, position, size, color);
            label.gameObject.AddComponent<NameTag>(); // faces the camera, so it reads from the street
        }

        static void AddTip()
        {
            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints == null)
                return;
            var so = new SerializedObject(hints);
            ProgressSetupBuilder.AddTip(so.FindProperty("m_Hints"), 10.6f, k_Tip);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
