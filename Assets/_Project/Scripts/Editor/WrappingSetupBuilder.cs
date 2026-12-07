using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.3 "Wrapping": runs the Milestone 9 setup, then makes the empty wrappers real backpack items. It creates
    /// one harmless product per cover (empty tofu boxes, empty oat-milk cartons), appends them to the product
    /// catalog (never reordering it), links each cover to its wrapper, and adds the hold-to-wrap controller to the
    /// juice UI. Assets are created once and then left to the designer.
    /// </summary>
    public static class WrappingSetupBuilder
    {
        const string k_LawFolder = "Assets/_Project/Data/Law";
        const string k_CatalogPath = "Assets/_Project/Data/ProductCatalog.asset";
        const int k_OldBundleSize = 4;
        const int k_BundleSize = 10;

        [MenuItem("Protein Underground/Set Up Wrapping (0.1.3)", priority = 9)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var feelReport = FeelSetupBuilder.Setup();

            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>(k_CatalogPath);
            var tofu = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_TofuBox.asset");
            var oat = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_OatMilkCarton.asset");
            if (catalog == null || tofu == null || oat == null)
                return $"{feelReport} Wrapping setup failed: product catalog or covers missing.";

            var tofuWrapper = Wrapper($"{k_LawFolder}/Wrapper_TofuBox.asset", "empty_tofu_box", "Tofu boxes", "box", "boxes", tofu.UiColor);
            var oatWrapper = Wrapper($"{k_LawFolder}/Wrapper_OatMilkCarton.asset", "empty_oat_milk_carton", "Oat milk cartons", "carton", "cartons", oat.UiColor);

            // Items are sent over the network by catalog index: only ever append.
            if (!catalog.Products.Contains(tofuWrapper))
                catalog.Products.Add(tofuWrapper);
            if (!catalog.Products.Contains(oatWrapper))
                catalog.Products.Add(oatWrapper);
            EditorUtility.SetDirty(catalog);

            Link(tofu, tofuWrapper);
            Link(oat, oatWrapper);

            var juice = GameObject.Find("FeelAndFeedback/JuiceUI");
            if (juice != null && juice.GetComponent<WrapController>() == null)
                juice.AddComponent<WrapController>();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{feelReport} Wrapping set up: {catalog.Count} products, wrappers for tofu boxes and oat milk cartons " +
                   $"({tofu.BundleSize} and {oat.BundleSize} per bundle), " +
                   $"{(juice != null ? "hold-to-wrap controller" : "NO JuiceUI found for the hold-to-wrap controller")}.";
        }

        static ProductDefinition Wrapper(string path, string id, string displayName, string unit, string units, Color color) =>
            HeatSetupBuilder.LoadOrCreate<ProductDefinition>(path, p =>
            {
                p.Id = id;
                p.DisplayName = displayName;
                p.UnitName = unit;
                p.UnitNamePlural = units;
                p.BuyPrice = 0;
                p.BaseSellPrice = 0;
                p.ShelfLifeDays = 10000f; // cardboard does not go off
                p.SlotSize = 1;
                p.MaxStack = 10;
                p.UiColor = color;
                p.IsContraband = false;
            });

        static void Link(CoverDefinition cover, ProductDefinition wrapper)
        {
            if (cover.Wrapper == null)
                cover.Wrapper = wrapper;
            // Covers used to be bought four at a time for a whole stack each; now one wrapper covers one unit.
            if (cover.BundleSize == k_OldBundleSize)
                cover.BundleSize = k_BundleSize;
            EditorUtility.SetDirty(cover);
        }
    }
}
