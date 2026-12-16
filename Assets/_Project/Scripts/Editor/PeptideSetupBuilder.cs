using ProteinUnderground.Economy;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Peptides: adds the product (last in the catalog: saves store the position), puts it in Dmitri's cold box from Supplier rank and
    /// tells sales and progress about it. Data only: the scene doesn't change. Safe to run again.
    /// </summary>
    public static class PeptideSetupBuilder
    {
        const string k_Data = "Assets/_Project/Data";
        const int k_Rank = 2; // Supplier
        const string k_Greeting = "The cold box? Peptides. Nobody buys only peptides, friend. They buy protein, and THEN peptides. Like a hat on a bigger hat.";
        const string k_Unlock = "Peptides from Dmitri's cold box, sold on top of protein";

        [MenuItem("Protein Underground/Add Peptides", priority = 26)]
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
            var dmitri = Load<VendorDefinition>("Dmitri");
            var sales = Load<SalesSettings>("SalesSettings");
            var progress = Load<ProgressSettings>("Progress/ProgressSettings");
            if (catalog == null || dmitri == null || sales == null || progress == null || progress.Ranks.Count <= k_Rank)
                return "Peptides setup failed: run the progress setup (ranks and Dmitri) first.";

            var peptides = HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_Data}/Peptides.asset", p =>
            {
                p.Id = "peptides";
                p.DisplayName = "Peptides";
                p.UnitName = "vial";
                p.UnitNamePlural = "vials";
                p.UnitTakesOf = true;
                p.BuyPrice = 32;
                p.BaseSellPrice = 75;
                p.ShelfLifeDays = 4f; // keep them in the fridge
                p.SlotSize = 1;
                p.MaxStack = 6;
                p.IsContraband = true;
                p.HeatWeight = 3f;
                p.BuyerMuscle = 18f;
                p.BuyerRetentionHours = 72f;
                p.BuyerFadePerHour = 0.3f;
                p.SoldWithProtein = true;
                p.ProteinBoost = 0.5f;
                p.UiColor = new Color(0.4f, 0.85f, 1f);
            });
            if (!catalog.Products.Contains(peptides))
                catalog.Products.Add(peptides);
            EditorUtility.SetDirty(catalog);

            if (!dmitri.Offers.Exists(o => o.Product == peptides))
                dmitri.Offers.Add(new VendorOffer { Product = peptides, BaseDailyLimit = 2, DailyLimitPerTrust = 0.25f, MaxDailyLimit = 6, RequiredRank = k_Rank });
            if (System.Array.IndexOf(dmitri.GreetingLines, k_Greeting) < 0)
                ArrayUtility.Add(ref dmitri.GreetingLines, k_Greeting);
            EditorUtility.SetDirty(dmitri);

            sales.Peptides = peptides;
            EditorUtility.SetDirty(sales);

            progress.Peptides = peptides;
            progress.PeptidesRank = k_Rank;
            var rank = progress.Ranks[k_Rank];
            if (rank.Unlocks == null || !rank.Unlocks.Contains(k_Unlock))
                rank.Unlocks = string.IsNullOrEmpty(rank.Unlocks) ? k_Unlock : $"{rank.Unlocks}\n{k_Unlock}";
            EditorUtility.SetDirty(progress);

            AssetDatabase.SaveAssets();
            return $"Peptides: product #{catalog.IndexOf(peptides)}, ${peptides.BuyPrice} a vial at Dmitri's from {rank.Name}.";
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{k_Data}/{path}.asset");
    }
}
