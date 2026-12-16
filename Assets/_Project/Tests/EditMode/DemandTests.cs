using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.25: daily demand swings.</summary>
    public class DemandTests
    {
        EconomyTestData m_Data;
        DemandSettings m_Demand;
        SalesSettings m_Sales;
        CustomerDefinition m_Customer;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Demand = ScriptableObject.CreateInstance<DemandSettings>();
            m_Demand.QuietChance = 0f;
            m_Demand.Trends = new[]
            {
                new DemandTrend { Product = m_Data.Eggs, PriceMultiplier = 1.4f, OrderBias = 1f, HeatMultiplier = 2f },
                new DemandTrend { Product = m_Data.Milk, PriceMultiplier = 0.5f, OrderBias = 0f },
            };
            m_Sales = ScriptableObject.CreateInstance<SalesSettings>();
            m_Sales.MinPriceFactor = m_Sales.MaxPriceFactor = 1f;
            m_Customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            m_Customer.WantedProducts.Add(m_Data.Milk);
            m_Customer.WantedProducts.Add(m_Data.Eggs);
            m_Customer.MinQuantity = m_Customer.MaxQuantity = 1;
            m_Customer.BudgetPerOrder = 1000;
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Demand);
            Object.DestroyImmediate(m_Sales);
            Object.DestroyImmediate(m_Customer);
        }

        [Test]
        public void TheSameDay_AlwaysGetsTheSameTrend_AndNeverTwoDaysRunning()
        {
            for (var day = 1; day < 60; day++)
            {
                var pick = DemandRules.Pick(day, 1234, m_Demand, null);
                Assert.That(DemandRules.Pick(day, 1234, m_Demand, null), Is.EqualTo(pick), "a reloaded day keeps its trend");
                Assert.That(pick, Is.InRange(0, 1));
                if (day > 1)
                    Assert.That(pick, Is.Not.EqualTo(DemandRules.Pick(day - 1, 1234, m_Demand, null)), $"day {day} repeats yesterday");
            }
        }

        [Test]
        public void OnlyWhatTheCrewCanSell_CanTrend()
        {
            for (var day = 1; day < 30; day++)
                Assert.That(DemandRules.Pick(day, 7, m_Demand, p => p == m_Data.Milk), Is.Not.EqualTo(0));
            Assert.That(DemandRules.Pick(5, 7, m_Demand, p => false), Is.EqualTo(DemandRules.None));
            m_Demand.QuietChance = 1f;
            Assert.That(DemandRules.Pick(5, 7, m_Demand, null), Is.EqualTo(DemandRules.None), "a quiet day");
            Assert.That(DemandRules.Pick(5, 7, null, null), Is.EqualTo(DemandRules.None));
        }

        [Test]
        public void TheTrend_MovesPricesAndHeat_ForItsProductOnly()
        {
            var hot = m_Demand.Trends[0];
            Assert.That(DemandRules.PriceFactor(m_Data.Eggs, hot), Is.EqualTo(1.4f));
            Assert.That(DemandRules.PriceFactor(m_Data.Milk, hot), Is.EqualTo(1f));
            Assert.That(DemandRules.HeatFactor(m_Data.Eggs, hot), Is.EqualTo(2f));
            Assert.That(DemandRules.HeatFactor(m_Data.Eggs, null), Is.EqualTo(1f));
            Assert.That(DemandRules.Apply(15, 1.5f), Is.EqualTo(23));
            Assert.That(DemandRules.Apply(1, 0.1f), Is.EqualTo(1), "never free");
        }

        [Test]
        public void Customers_LeanTowardsTheTrend_AndPayItsPrice()
        {
            Assert.That(SalesRules.TryCreateOrder(1, 0, m_Customer, m_Data.Catalog, 0.3, -1, m_Sales, 0f, 0f, 0f, 0f, out var plain), Is.True);
            Assert.That(plain.ProductIndex, Is.EqualTo(EconomyTestData.MilkIndex), "without a trend the roll picks as before");
            Assert.That(SalesRules.TryCreateOrder(2, 0, m_Customer, m_Data.Catalog, 0.3, -1, m_Sales, 0f, 0f, 0f, 0f, out var hot,
                null, m_Demand.Trends[0]), Is.True);
            Assert.That(hot.ProductIndex, Is.EqualTo(EconomyTestData.EggsIndex));
            Assert.That(hot.Price, Is.EqualTo(21), "15 x 1.4");
            Assert.That(SalesRules.TryCreateOrder(3, 0, m_Customer, m_Data.Catalog, 0.3, -1, m_Sales, 0f, 0f, 0f, 0f, out var cheap,
                null, m_Demand.Trends[1]), Is.True);
            Assert.That(cheap.Price, Is.EqualTo(6), "12 x 0.5");
        }

        [Test]
        public void PickWanted_KeepsTheOldPick_WithoutATrend()
        {
            for (var r = 0f; r <= 1f; r += 0.05f)
                Assert.That(DemandRules.PickWanted(4, -1, r, 0.5f), Is.EqualTo(Mathf.Min(3, (int)(r * 4))));
            Assert.That(DemandRules.PickWanted(4, 2, 0.1f, 0.5f), Is.EqualTo(2));
            Assert.That(DemandRules.PickWanted(4, 2, 0.75f, 0.5f), Is.EqualTo(2), "the rest of the roll spreads over all four");
            Assert.That(DemandRules.PickWanted(0, -1, 0.5f, 0f), Is.EqualTo(-1));
        }

        [Test]
        public void TheGamesData_HasATrendForEveryProductYouCanMake()
        {
            var sales = AssetDatabase.LoadAssetAtPath<SalesSettings>("Assets/_Project/Data/SalesSettings.asset");
            Assert.That(sales.Demand, Is.Not.Null);
            foreach (var id in new[] { "eggs", "milk", "whey", "homemade_powder", "protein_shake", "protein_bars" })
                Assert.That(System.Array.Exists(sales.Demand.Trends, t => t.Product != null && t.Product.Id == id), Is.True, id);
        }
    }
}
