using ProteinUnderground.Economy;
using ProteinUnderground.Powder;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.27: Pump Dust. Adds the product (last in the catalog: saves store the position), puts it on Dmitri's truck and tells the
    /// blender about it. Data only: the scene doesn't change. Safe to run again.
    /// </summary>
    public static class DustSetupBuilder
    {
        const string k_Data = "Assets/_Project/Data";
        const string k_Greeting = "The pink powder? Nobody knows what is in it. Not even the pink. A pinch, customers smile. A scoop, customers move in.";

        [MenuItem("Protein Underground/Add Pump Dust (0.1.27)", priority = 25)]
        public static void SetupMenu() => Debug.Log(Setup());

        /// <summary>For batch mode (-executeMethod); fails the run if it didn't work.</summary>
        public static void SetupBatch()
        {
            var result = Setup();
            Debug.Log(result);
            if (result.Contains("failed"))
                EditorApplication.Exit(1);
        }

        public static string Setup()
        {
            var catalog = Load<ProductCatalog>("ProductCatalog");
            var blend = Load<BlendSettings>("Powder/BlendSettings");
            var dmitri = Load<VendorDefinition>("Dmitri");
            var sales = Load<SalesSettings>("SalesSettings");
            if (catalog == null || blend == null || dmitri == null || sales == null || blend.Recipes.Length == 0)
                return "Pump Dust setup failed: run the 0.1.24 shakes and bars setup first.";

            var dust = HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_Data}/Powder/PumpDust.asset", p =>
            {
                p.Id = "pump_dust";
                p.DisplayName = "Pump Dust";
                p.UnitName = "pinch";
                p.UnitNamePlural = "pinches";
                p.UnitTakesOf = true;
                p.BuyPrice = 10;
                p.BaseSellPrice = 0; // never sold as it is: it goes in a batch
                p.ShelfLifeDays = 10000f;
                p.SlotSize = 1;
                p.MaxStack = 8;
                p.IsContraband = false; // the Ministry hasn't worked out what it is yet
                p.HeatWeight = 0f;
                p.UiColor = new Color(1f, 0.35f, 0.75f);
            });
            if (!catalog.Products.Contains(dust))
                catalog.Products.Add(dust);
            EditorUtility.SetDirty(catalog);

            if (!dmitri.Offers.Exists(o => o.Product == dust))
                dmitri.Offers.Add(new VendorOffer { Product = dust, BaseDailyLimit = 4, DailyLimitPerTrust = 0.5f, MaxDailyLimit = 12 });
            if (System.Array.IndexOf(dmitri.GreetingLines, k_Greeting) < 0)
                ArrayUtility.Add(ref dmitri.GreetingLines, k_Greeting);
            EditorUtility.SetDirty(dmitri);

            blend.Dust = dust;
            EditorUtility.SetDirty(blend);
            EditorUtility.SetDirty(sales); // writes the new settings into the asset
            AssetDatabase.SaveAssets();
            return $"Pump Dust: product #{catalog.IndexOf(dust)}, ${dust.BuyPrice} a pinch at Dmitri's ({dmitri.Offers.Count} offers).";
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{k_Data}/{path}.asset");
    }
}
