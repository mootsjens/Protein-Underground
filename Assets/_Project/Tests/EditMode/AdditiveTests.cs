using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Powder;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.28: the other additives, in the goods, in deals, in searches and in saves.</summary>
    public class AdditiveTests
    {
        const int k_Eggs = 0;
        const int k_Heat = 1, k_Price = 2, k_Filler = 3, k_Boost = 4, k_Floor = 5, k_Glow = 6;
        EconomyTestData m_Data;
        BlendSettings m_S;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_S = ScriptableObject.CreateInstance<BlendSettings>();
            m_S.Additives = new[]
            {
                new BlendAdditive { Product = m_Data.Catalog.Get(k_Eggs), GradeChange = -8, HeatMultiplier = 0.7f },
                new BlendAdditive { PricePercent = 10 },
                new BlendAdditive { GradeChange = -20, ExtraUnits = 1 },
                new BlendAdditive { GradeChange = 25 },
                new BlendAdditive { MinGrade = 70, LoyaltyBonus = 6 },
                new BlendAdditive { HeatMultiplier = 0.5f, SearchFactor = 0.7f },
            };
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_S);
        }

        static ItemStack Stack(int quantity, int extra, double spoilAt = 5, int cover = 0) =>
            ItemStack.Create(k_Eggs, quantity, spoilAt, cover, 0, 50, 0, extra);

        [Test]
        public void TheGrade_ChangesWithTheAdditive()
        {
            Assert.That(AdditiveRules.Grade(50, 0, m_S), Is.EqualTo(50));
            Assert.That(AdditiveRules.Grade(50, k_Filler, m_S), Is.EqualTo(30));
            Assert.That(AdditiveRules.Grade(10, k_Filler, m_S), Is.EqualTo(1), "never below 1");
            Assert.That(AdditiveRules.Grade(90, k_Boost, m_S), Is.EqualTo(100), "never above 100");
            Assert.That(AdditiveRules.Grade(20, k_Floor, m_S), Is.EqualTo(70));
            Assert.That(AdditiveRules.Grade(85, k_Floor, m_S), Is.EqualTo(85));
            Assert.That(AdditiveRules.Grade(50, 99, m_S), Is.EqualTo(50), "unknown: nothing");
        }

        [Test]
        public void ABatch_TakesOneUnit()
        {
            var slots = new[] { ItemStack.Create(k_Eggs, 2, 5) };
            Assert.That(AdditiveRules.TryTake(slots, 0, m_Data.Catalog, 0, m_S), Is.True);
            Assert.That(slots[0].Quantity, Is.EqualTo(2));
            Assert.That(AdditiveRules.TryTake(slots, k_Heat, m_Data.Catalog, 0, m_S), Is.True);
            Assert.That(slots[0].Quantity, Is.EqualTo(1));
            Assert.That(AdditiveRules.TryTake(slots, 99, m_Data.Catalog, 0, m_S), Is.False);
            Assert.That(AdditiveRules.TryTake(InventoryRules.CreateEmpty(1), k_Heat, m_Data.Catalog, 0, m_S), Is.False);
        }

        [Test]
        public void AnAdditiveInTheIngredients_IsStillInTheBatch()
        {
            var before = new[] { Stack(2, k_Price), Stack(2, k_Glow), Stack(1, 0) };
            var after = new[] { Stack(2, k_Price), Stack(1, k_Glow), ItemStack.Empty };
            Assert.That(AdditiveRules.Used(before, after), Is.EqualTo(k_Glow));
            Assert.That(AdditiveRules.Used(before, before), Is.Zero);
        }

        [Test]
        public void StacksWithAnotherAdditive_NeverMerge_AndKeepItWhenMovedPackedOrSaved()
        {
            var slots = InventoryRules.CreateEmpty(4);
            Assert.That(InventoryRules.TryAdd(slots, k_Eggs, 1, 5, 0, m_Data.Catalog), Is.True);
            Assert.That(InventoryRules.TryAdd(slots, k_Eggs, 1, 5, 0, m_Data.Catalog, extra: k_Glow), Is.True);
            Assert.That(InventoryRules.TryAdd(slots, k_Eggs, 1, 5, 0, m_Data.Catalog, extra: k_Glow), Is.True);
            Assert.That(slots.Select(s => s.Quantity), Is.EqualTo(new[] { 1, 2, 0, 0 }));

            var fridge = InventoryRules.CreateEmpty(4);
            Assert.That(InventoryRules.TryMove(slots, 1, fridge, 0, 1f, 0.5f, m_Data.Catalog), Is.True);
            Assert.That(fridge[0].Extra, Is.EqualTo(k_Glow));

            var home = InventoryRules.CreateEmpty(4);
            Assert.That(RunnerRules.ReturnToFridge(home, new[] { Stack(1, k_Glow, 5, 1) }, 0, 1f, m_Data.Catalog), Is.Zero);
            Assert.That(home[0].Extra, Is.EqualTo(k_Glow));

            var loaded = SaveRules.FromJson(SaveRules.ToJson(new SaveData { Fridge = SaveRules.FromSlots(fridge) }));
            CollectionAssert.AreEqual(fridge, SaveRules.ToSlots(loaded.Fridge, 4));
        }

        [Test]
        public void ADeal_AveragesTheUnitsItTakes()
        {
            var slots = new[] { Stack(1, k_Heat, 1), Stack(1, 0, 2), Stack(4, k_Price, 3) };
            var one = AdditiveRules.Taken(slots, k_Eggs, 1, 0, 0, m_S);
            Assert.That(one.Heat, Is.EqualTo(0.7f).Within(0.001f));
            var four = AdditiveRules.Taken(slots, k_Eggs, 4, 0, 0, m_S);
            Assert.That(four.PricePercent, Is.EqualTo(5f).Within(0.001f), "two of the four have cinnamon");
            Assert.That(four.Heat, Is.EqualTo(0.925f).Within(0.001f));
            Assert.That(AdditiveRules.Taken(slots, k_Eggs, 99, 0, 0, m_S).Heat, Is.EqualTo(1f), "not enough: no effect");
            Assert.That(slots[0].Quantity, Is.EqualTo(1), "asking changes nothing");
            Assert.That(BlendRules.PriceChange(40, 50, null, m_S, 10f), Is.EqualTo(4));
        }

        [Test]
        public void ExtraLoyalty_OnlyForAGoodDeal()
        {
            var effect = AdditiveRules.Taken(new[] { Stack(2, k_Floor) }, k_Eggs, 2, 0, 0, m_S);
            Assert.That(AdditiveRules.Loyalty(5, effect), Is.EqualTo(11));
            Assert.That(AdditiveRules.Loyalty(0, effect), Is.Zero);
            Assert.That(AdditiveRules.Loyalty(-4, effect), Is.EqualTo(-4));
        }

        [Test]
        public void GlowingGoods_AreFoundMoreOften()
        {
            var factors = AdditiveRules.SearchFactors(m_S);
            Assert.That(factors, Has.Length.EqualTo(7));
            bool Caught(int extra) => SearchRules.Search(new[] { Stack(1, extra, 5, 1) }, new[] { 0.8f }, () => 0.6f, null, null, factors).Caught;
            Assert.That(Caught(0), Is.False);
            Assert.That(Caught(k_Price), Is.False);
            Assert.That(Caught(k_Glow), Is.True, "0.8 x 0.7 = 0.56 is below the roll");
        }

        [Test]
        public void Finds_AreSmall_AndTakeDaysToComeBack()
        {
            Assert.That(AdditiveRules.FindAmount(0f, m_S), Is.EqualTo(2));
            Assert.That(AdditiveRules.FindAmount(0.99f, m_S), Is.EqualTo(1));
            Assert.That(AdditiveRules.NextFindDay(4, m_S), Is.EqualTo(4 + m_S.FindRefillDays));
            m_S.FindRefillDays = 0;
            Assert.That(AdditiveRules.NextFindDay(4, m_S), Is.EqualTo(5), "never twice on one day");
        }

        [Test]
        public void TheSave_RemembersTheEmptiedPlaces_AndOlderSavesLoad()
        {
            var data = new SaveData();
            data.FindReady.AddRange(new[] { 0, 7, 3 });
            Assert.That(SaveRules.FromJson(SaveRules.ToJson(data)).FindReady, Is.EqualTo(new[] { 0, 7, 3 }));

            var old = SaveRules.FromJson("{\"Version\":16,\"Fridge\":[{\"Product\":0,\"Quantity\":1,\"SpoilAt\":5}]}");
            Assert.That(old, Is.Not.Null);
            Assert.That(old.FindReady, Is.Null.Or.Empty);
            Assert.That(SaveRules.ToSlots(old.Fridge, 1)[0].Extra, Is.Zero);
        }

        [Test]
        public void TheGamesData_HasSixAdditives_AfterEverythingElse()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>("Assets/_Project/Data/ProductCatalog.asset");
            var settings = AssetDatabase.LoadAssetAtPath<BlendSettings>("Assets/_Project/Data/Powder/BlendSettings.asset");
            Assert.That(settings.Additives, Has.Length.EqualTo(6));
            for (var i = 0; i < settings.Additives.Length; i++)
            {
                var additive = settings.Additives[i];
                Assert.That(catalog.IndexOf(additive.Product), Is.EqualTo(15 + i), "saves store the position");
                Assert.That(additive.Product.IsContraband, Is.False);
                Assert.That(additive.Product.BuyPrice > 0, Is.EqualTo(additive.InStore), $"{additive.Product.DisplayName}: only the co-op's have a price");
                Assert.That(additive.Line, Is.Not.Empty);
            }
            Assert.That(settings.Additives.Count(a => a.InStore), Is.EqualTo(3));
        }
    }
}
