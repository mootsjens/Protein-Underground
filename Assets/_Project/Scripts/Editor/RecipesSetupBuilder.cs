using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Powder;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.24: more to make at the blender. Adds two products and their recipes: protein shakes (milk and raw eggs, fill and blend
    /// only, spoil in a day, packed in oat-milk cartons like milk) and protein bars (whey or homemade powder and eggs, baked under the
    /// lamp, come out already wrapped as "Kale Krunch" bars). Who orders them, who likes them on the street, the covers, and the
    /// blender lock on Flexlist. Only adds to the data and the scene's cover list, like the 0.1.23 setup. Safe to run again.
    /// </summary>
    public static class RecipesSetupBuilder
    {
        const string k_Data = "Assets/_Project/Data";
        const string k_Folder = k_Data + "/Powder";

        [MenuItem("Protein Underground/Add Shakes and Bars (0.1.24)", priority = 23)]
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
            var catalog = Load<ProductCatalog>("ProductCatalog");
            var progress = Load<ProgressSettings>("Progress/ProgressSettings");
            var settings = Load<BlendSettings>("Powder/BlendSettings");
            var milk = Load<ProductDefinition>("Milk");
            var eggs = Load<ProductDefinition>("Eggs");
            var whey = Load<ProductDefinition>("Whey");
            var powder = Load<ProductDefinition>("Powder/HomemadePowder");
            var oat = Load<CoverDefinition>("Law/Cover_OatMilkCarton");
            var disguises = Object.FindAnyObjectByType<DisguiseDirector>();
            if (catalog == null || progress == null || settings == null || milk == null || eggs == null || whey == null || powder == null
                || oat == null || disguises == null)
                return "Shakes and bars setup failed: run the 0.1.23 powder setup first (blender, products or scene objects are missing).";

            // --- the products (appended: saves store the position).
            var shake = HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_Folder}/ProteinShake.asset", p =>
            {
                p.Id = "protein_shake";
                p.DisplayName = "Protein shake";
                p.UnitName = "bottle";
                p.UnitNamePlural = "bottles";
                p.UnitTakesOf = true;
                p.BuyPrice = 0;
                p.BaseSellPrice = 18;
                p.ShelfLifeDays = 1f;
                p.SlotSize = 1;
                p.MaxStack = 6;
                p.IsContraband = true;
                p.HeatWeight = 0.8f;
                p.BuyerMuscle = 5f;
                p.BuyerRetentionHours = 16f;
                p.BuyerFadePerHour = 0.7f;
                p.UiColor = new Color(0.95f, 0.78f, 0.7f);
            });
            var bars = HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_Folder}/ProteinBars.asset", p =>
            {
                p.Id = "protein_bars";
                p.DisplayName = "Protein bars";
                p.UnitName = "pack";
                p.UnitNamePlural = "packs";
                p.UnitTakesOf = true;
                p.BuyPrice = 0;
                p.BaseSellPrice = 18;
                p.ShelfLifeDays = 14f;
                p.SlotSize = 1;
                p.MaxStack = 8;
                p.IsContraband = true;
                p.HeatWeight = 0.6f;
                p.BuyerMuscle = 4f;
                p.BuyerRetentionHours = 30f;
                p.BuyerFadePerHour = 0.4f;
                p.UiColor = new Color(0.7f, 0.5f, 0.3f);
            });
            foreach (var product in new[] { shake, bars })
                if (!catalog.Products.Contains(product))
                    catalog.Products.Add(product);
            EditorUtility.SetDirty(catalog);

            // --- covers: shakes pour into oat-milk cartons like milk; bars come out of the oven already in Kale Krunch wrappers.
            var shakeCover = HeatSetupBuilder.LoadOrCreate<CoverDefinition>($"{k_Folder}/Cover_ShakeCarton.asset", c =>
            {
                EditorUtility.CopySerialized(oat, c);
                c.Id = "shake_carton";
                c.PluralName = "oat milk cartons (shakes)";
                c.WarningLine = "Oat milk sales are through the roof. The Ministry is weighing cartons.";
            });
            shakeCover.Product = shake;
            shakeCover.Grocery = null; // the oat-milk cover already sells and pours the oat milk
            EditorUtility.SetDirty(shakeCover);
            var barCover = HeatSetupBuilder.LoadOrCreate<CoverDefinition>($"{k_Folder}/Cover_KaleKrunch.asset", c =>
            {
                c.Id = "kale_krunch";
                c.DisplayName = "Kale Krunch wrapper";
                c.PluralName = "Kale Krunch bars";
                c.ShortName = "Krunch";
                c.Style = PackStyle.Box;
                c.MinPackSeconds = 4f;
                c.Price = 0;
                c.Protection = 0.75f;
                c.FlaggedProtectionLoss = 0.8f;
                c.FlagPerUse = 2f;
                c.FlagDecayPerDay = 30f;
                c.WarningLevel = 50f;
                c.WarningLine = "The Ministry wants to know why the whole street suddenly loves {cover}.";
                c.UiColor = new Color(0.55f, 0.75f, 0.35f);
            });
            barCover.Product = bars;
            barCover.Wrapper = null; // nothing to buy or pack: the blender wraps them
            barCover.StoreWrapper = null;
            barCover.Grocery = null;
            EditorUtility.SetDirty(barCover);
            var so = new SerializedObject(disguises);
            Append(so.FindProperty("m_Covers"), shakeCover);
            Append(so.FindProperty("m_Covers"), barCover);
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- the recipes, after powder.
            settings.Recipes = new[]
            {
                new BlendRecipe
                {
                    Name = "Shakes",
                    Product = shake,
                    Inputs = new[]
                    {
                        new BlendIngredient { Product = milk, Quantity = 2 },
                        new BlendIngredient { Product = eggs, Quantity = 1 },
                    },
                    Yield = 3,
                    FillLabel = "MIX",
                    FillWhat = "milk and raw eggs",
                    Dry = false,
                    MinBatchSeconds = 6f,
                    MixColor = new Color(0.96f, 0.86f, 0.72f),
                    DoneColor = new Color(0.96f, 0.86f, 0.72f),
                    FirstBatchText = "Milk and raw eggs in a blender. Kid, that's how I won my first trophy. Sell them today: shakes don't keep.",
                },
                new BlendRecipe
                {
                    Name = "Protein bars",
                    Product = bars,
                    Inputs = new[]
                    {
                        new BlendIngredient { Product = whey, Or = powder, Quantity = 1 },
                        new BlendIngredient { Product = eggs, Quantity = 1 },
                    },
                    Yield = 4,
                    FillLabel = "BATTER",
                    FillWhat = "the batter",
                    Dry = true,
                    DryLabel = "OVEN",
                    DryText = "BAKE: click when it's golden brown.",
                    MinBatchSeconds = 9f,
                    MadeInCover = barCover,
                    MixColor = new Color(0.86f, 0.74f, 0.52f),
                    DoneColor = new Color(0.62f, 0.42f, 0.22f),
                    FirstBatchText = "Bars! Wrapped as Kale Krunch, so any officer thinks you're a health nut. Nothing to pack. " +
                                     "Don't flood the street with them though: the Ministry reads wrappers too.",
                },
            };
            EditorUtility.SetDirty(settings);

            // --- locked on Flexlist until the crew owns the blender.
            foreach (var product in new[] { shake, bars })
                if (!progress.MadeAtBlender.Contains(product))
                    progress.MadeAtBlender.Add(product);
            EditorUtility.SetDirty(progress);

            // --- who orders them. Serenity hides a shaker in her singing bowl; Priya needs fuel for the 100 metres.
            Want(shake, "Serenity", "Serenity", "Kevin", "Brock", "Mildred");
            Want(bars, "Priya", "Priya", "Dolores", "Terry", "Gary");
            var citizens = Load<CitizenRoster>("CitizenRoster");
            if (citizens != null)
            {
                foreach (var citizen in citizens.Citizens)
                {
                    if (citizen.Likes.Contains(milk) && !citizen.Likes.Contains(shake))
                        citizen.Likes.Add(shake);
                    if (citizen.Likes.Contains(eggs) && !citizen.Likes.Contains(bars))
                        citizen.Likes.Add(bars);
                }
                EditorUtility.SetDirty(citizens);
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Shakes and bars: products #{catalog.IndexOf(shake)} and #{catalog.IndexOf(bars)}, {settings.Recipes.Length + 1} recipes, " +
                   $"{disguises.CoverCount} covers.";
        }

        /// <summary>Adds the product to these customers' wishes, once per time a name is listed.</summary>
        static void Want(ProductDefinition product, params string[] names)
        {
            foreach (var name in names)
            {
                var customer = Load<CustomerDefinition>($"Customers/{name}");
                if (customer == null)
                    continue;
                var want = System.Array.FindAll(names, n => n == name).Length;
                if (customer.WantedProducts.FindAll(p => p == product).Count >= want)
                    continue;
                customer.WantedProducts.Add(product);
                EditorUtility.SetDirty(customer);
            }
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{k_Data}/{path}.asset");

        static void Append(SerializedProperty array, Object value)
        {
            for (var i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == value)
                    return;
            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = value;
        }
    }
}
