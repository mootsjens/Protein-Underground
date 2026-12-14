using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Powder;
using ProteinUnderground.Progress;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.24: shakes and protein bars at the blender.</summary>
    public class RecipeTests
    {
        const int k_Whey = 2, k_Powder = 3, k_Shake = 4, k_Bars = 5;
        EconomyTestData m_Data;
        ProductDefinition m_WheyP, m_PowderP, m_ShakeP, m_BarsP;
        BlendSettings m_Settings;
        BlendRecipe m_ShakeR, m_BarsR;

        static ProductDefinition Product(string name, string unit, float shelfLife, int maxStack)
        {
            var p = ScriptableObject.CreateInstance<ProductDefinition>();
            p.DisplayName = name;
            p.UnitName = unit;
            p.UnitNamePlural = unit + "s";
            p.UnitTakesOf = true;
            p.ShelfLifeDays = shelfLife;
            p.MaxStack = maxStack;
            return p;
        }

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_WheyP = Product("Whey protein", "tub", 10000f, 2);
            m_PowderP = Product("Homemade powder", "tub", 10000f, 4);
            m_ShakeP = Product("Protein shake", "bottle", 1f, 6);
            m_BarsP = Product("Protein bars", "pack", 14f, 8);
            m_Data.Catalog.Products.AddRange(new[] { m_WheyP, m_PowderP, m_ShakeP, m_BarsP });
            m_Settings = ScriptableObject.CreateInstance<BlendSettings>();
            m_ShakeR = new BlendRecipe
            {
                Name = "Shakes", Product = m_ShakeP, Yield = 3, Dry = false,
                Inputs = new[] { new BlendIngredient { Product = m_Data.Milk, Quantity = 2 }, new BlendIngredient { Product = m_Data.Eggs, Quantity = 1 } },
            };
            m_BarsR = new BlendRecipe
            {
                Name = "Protein bars", Product = m_BarsP, Yield = 4, Dry = true,
                Inputs = new[] { new BlendIngredient { Product = m_WheyP, Or = m_PowderP, Quantity = 1 }, new BlendIngredient { Product = m_Data.Eggs, Quantity = 1 } },
            };
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            foreach (var p in new[] { m_WheyP, m_PowderP, m_ShakeP, m_BarsP })
                Object.DestroyImmediate(p);
            Object.DestroyImmediate(m_Settings);
        }

        [Test]
        public void Powder_IsTheFirstRecipe_WithAllThreeSteps()
        {
            var r = BlendRules.PowderRecipe(m_Data.Milk, m_PowderP, m_Settings);
            Assert.That(r.Product, Is.EqualTo(m_PowderP));
            Assert.That(r.Inputs[0].Quantity, Is.EqualTo(m_Settings.MilkPerBatch));
            Assert.That(BlendRules.Steps(r), Is.EqualTo(3));
            Assert.That(BlendRules.Steps(m_ShakeR), Is.EqualTo(2), "shakes skip the lamp");
            Assert.That(BlendRules.Yield(m_Settings.BonusTubScore - 1, r, m_Settings), Is.EqualTo(BlendRules.Tubs(m_Settings.BonusTubScore - 1, m_Settings)));
            Assert.That(BlendRules.Yield(m_Settings.BonusTubScore, r, m_Settings), Is.EqualTo(BlendRules.Tubs(m_Settings.BonusTubScore, m_Settings)));
            Assert.That(BlendRules.Yield(m_Settings.BonusTubScore, m_BarsR, m_Settings), Is.EqualTo(5), "a great batch makes one more");
        }

        [Test]
        public void AShake_TakesFreshMilkAndEggs_AllOrNothing()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = ItemStack.Create(EconomyTestData.MilkIndex, 2, 5.0);
            Assert.That(BlendRules.HasInputs(slots, m_ShakeR, m_Data.Catalog, 0.5), Is.False, "no eggs");
            Assert.That(BlendRules.TryTakeInputs(slots, m_ShakeR, m_Data.Catalog, 0.5), Is.False);
            Assert.That(slots[0].Quantity, Is.EqualTo(2), "nothing was taken");
            slots[1] = ItemStack.Create(EconomyTestData.EggsIndex, 1, 1.0);
            Assert.That(BlendRules.HasInputs(slots, m_ShakeR, m_Data.Catalog, 2.0), Is.False, "the eggs are off");
            Assert.That(BlendRules.TryTakeInputs(slots, m_ShakeR, m_Data.Catalog, 0.5), Is.True);
            Assert.That(slots[0].IsEmpty && slots[1].IsEmpty, Is.True);
        }

        [Test]
        public void Bars_UseWheyFirst_ThenHomemadePowder()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = ItemStack.Create(EconomyTestData.EggsIndex, 2, 5.0);
            slots[1] = ItemStack.Create(k_Powder, 1, 10000, grade: 80);
            Assert.That(BlendRules.Have(slots, m_BarsR.Inputs[0], m_Data.Catalog, 0), Is.EqualTo(1));
            slots[2] = ItemStack.Create(k_Whey, 1, 10000);
            Assert.That(BlendRules.TryTakeInputs(slots, m_BarsR, m_Data.Catalog, 0), Is.True);
            Assert.That(slots[2].IsEmpty, Is.True, "the whey went first");
            Assert.That(slots[1].Quantity, Is.EqualTo(1), "the powder is still there");
            Assert.That(BlendRules.TryTakeInputs(slots, m_BarsR, m_Data.Catalog, 0), Is.True, "then the powder stands in");
            Assert.That(slots[1].IsEmpty && slots[0].IsEmpty, Is.True);
            Assert.That(BlendRules.TryTakeInputs(slots, m_BarsR, m_Data.Catalog, 0), Is.False);
        }

        [Test]
        public void TheBatch_MustFit_AndBarsFitWrapped()
        {
            var slots = InventoryRules.CreateEmpty(1);
            Assert.That(BlendRules.WillFit(slots, m_BarsR, 3, 0, m_Data.Catalog, -1, m_Settings), Is.True, "five packs in one stack of eight");
            Assert.That(BlendRules.WillFit(slots, m_ShakeR, 0, 0, m_Data.Catalog, -1, m_Settings), Is.True);
            slots[0] = ItemStack.Create(EconomyTestData.EggsIndex, 1, 5);
            Assert.That(BlendRules.WillFit(slots, m_ShakeR, 0, 0, m_Data.Catalog, -1, m_Settings), Is.False);
            Assert.That(slots[0].Quantity, Is.EqualTo(1), "asking changes nothing");

            var bag = InventoryRules.CreateEmpty(2);
            Assert.That(InventoryRules.TryAdd(bag, k_Bars, 4, 14, 0, m_Data.Catalog, 3, -1, 88, 88), Is.True);
            Assert.That(bag[0].IsDisguised, Is.True, "bars come out already wrapped");
            Assert.That(bag[0].CoverIndex, Is.EqualTo(2));
            Assert.That(bag[0].Quality, Is.EqualTo(88));
        }

        [Test]
        public void TheRecipe_ReadsLikeAShoppingList()
        {
            Assert.That(BlendRules.Describe(m_ShakeR), Is.EqualTo($"{m_Data.Milk.FormatAmount(2)} + {m_Data.Eggs.FormatAmount(1)}"));
            Assert.That(BlendRules.Describe(m_BarsR), Does.StartWith("1 tub of whey protein (or homemade powder) + "));
            Assert.That(m_ShakeP.FormatAmount(3), Is.EqualTo("3 bottles of protein shake"));
            Assert.That(BlendRules.HasInputs(InventoryRules.CreateEmpty(1), new BlendRecipe(), m_Data.Catalog, 0), Is.False, "an empty recipe makes nothing");
        }

        [Test]
        public void TheGamesData_HasShakesAndBarsAtTheEnd()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>("Assets/_Project/Data/ProductCatalog.asset");
            var progress = AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset");
            var settings = AssetDatabase.LoadAssetAtPath<BlendSettings>("Assets/_Project/Data/Powder/BlendSettings.asset");
            Assert.That(catalog.Get(11), Is.EqualTo(progress.Homemade), "saves store positions: the old products stay put");
            Assert.That(catalog.Get(12).Id, Is.EqualTo("protein_shake"));
            Assert.That(catalog.Get(13).Id, Is.EqualTo("protein_bars"));
            Assert.That(progress.MadeAtBlender, Does.Contain(catalog.Get(12)));
            Assert.That(progress.MadeAtBlender, Does.Contain(catalog.Get(13)));
            Assert.That(settings.Recipes.Length, Is.EqualTo(2));
            Assert.That(settings.Recipes[1].MadeInCover, Is.Not.Null);
            Assert.That(settings.Recipes[1].MadeInCover.Product, Is.EqualTo(catalog.Get(13)));
            Assert.That(settings.Recipes[1].MadeInCover.Wrapper, Is.Null, "nothing to buy: the blender wraps them");
        }
    }
}
