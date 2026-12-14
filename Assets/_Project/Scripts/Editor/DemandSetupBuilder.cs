using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.25: daily demand swings. Creates the demand settings with a trend for each product and hooks them into the sales
    /// settings. Data only: the scene doesn't change. Running it again rewrites the trends.
    /// </summary>
    public static class DemandSetupBuilder
    {
        const string k_Data = "Assets/_Project/Data";

        [MenuItem("Protein Underground/Add Daily Demand (0.1.25)", priority = 24)]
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
            var sales = Load<SalesSettings>("SalesSettings");
            var eggs = Load<ProductDefinition>("Eggs");
            var milk = Load<ProductDefinition>("Milk");
            var whey = Load<ProductDefinition>("Whey");
            var powder = Load<ProductDefinition>("Powder/HomemadePowder");
            var shake = Load<ProductDefinition>("Powder/ProteinShake");
            var bars = Load<ProductDefinition>("Powder/ProteinBars");
            if (sales == null || eggs == null || milk == null || whey == null || powder == null || shake == null || bars == null)
                return "Daily demand setup failed: run the 0.1.24 shakes and bars setup first.";

            var demand = HeatSetupBuilder.LoadOrCreate<DemandSettings>($"{k_Data}/DemandSettings.asset", _ => { });
            demand.QuietChance = 0.2f;
            demand.Sender = "Flexlist Trends";
            demand.Trends = new[]
            {
                Trend(shake, 1.3f, 0.5f, 1f, "+30% today",
                    "The Ministry shut the last juice bar. Everyone's thirsty: protein shakes sell for 30% more today."),
                Trend(bars, 1.3f, 0.5f, 1f, "+30% today",
                    "An illegal marathon is on tonight. The runners want bars: protein bars sell for 30% more today."),
                Trend(eggs, 1.4f, 0.5f, 1f, "+40% today",
                    "It's Easter. Easter is banned. Eggs sell for 40% more today."),
                Trend(milk, 1.25f, 0.4f, 1f, "+25% today",
                    "Police busted a cereal smuggling ring. The whole street has dry cornflakes: milk sells for 25% more today."),
                Trend(whey, 1.3f, 0.4f, 1f, "+30% today",
                    "A gym influencer got arrested live on stream. Whey sells for 30% more today."),
                Trend(powder, 1.25f, 0.4f, 1f, "+25% today",
                    "Someone reviewed your powder on the forum: 'tastes like freedom'. It sells for 25% more today."),
                Trend(whey, 1.2f, 0.2f, 2f, "+20%, double heat",
                    "Ministry sniffer dogs are on the streets. Whey pays 20% more today, but every deal draws twice the heat."),
                Trend(powder, 1.2f, 0.2f, 2f, "+20%, double heat",
                    "Ministry sniffer dogs are on the streets. Homemade powder pays 20% more today, but every deal draws twice the heat."),
                Trend(eggs, 0.75f, 0f, 1f, "-25% today",
                    "Granny Edda's cousin flooded the market with eggs. Eggs sell for 25% less today. Sell something else."),
                Trend(shake, 0.8f, 0f, 0.5f, "-20%, half heat",
                    "The Ministry is pushing 'Kale Shake Week'. Shakes look like everyone else's: 20% cheaper, but half the heat today."),
            };
            EditorUtility.SetDirty(demand);
            sales.Demand = demand;
            EditorUtility.SetDirty(sales);
            AssetDatabase.SaveAssets();
            return $"Daily demand: {demand.Trends.Length} trends, hooked into the sales settings.";
        }

        static DemandTrend Trend(ProductDefinition product, float price, float bias, float heat, string shortText, string text) => new DemandTrend
        {
            Product = product,
            PriceMultiplier = price,
            OrderBias = bias,
            HeatMultiplier = heat,
            Short = shortText,
            Text = text,
        };

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{k_Data}/{path}.asset");
    }
}
