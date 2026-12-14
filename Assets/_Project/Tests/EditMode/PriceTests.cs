using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.26: the crew's own prices, on Flexlist and in answer to a text.</summary>
    public class PriceTests
    {
        EconomyTestData m_Data;
        SalesSettings m_Settings;
        CustomerDefinition m_Customer;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Settings = ScriptableObject.CreateInstance<SalesSettings>();
            m_Customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            m_Customer.WantedProducts = new List<ProductDefinition> { m_Data.Eggs };
            m_Customer.MinQuantity = m_Customer.MaxQuantity = 2;
            m_Customer.BudgetPerOrder = 50;
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Settings);
            Object.DestroyImmediate(m_Customer);
        }

        bool Order(int listPrice, out Order order) => SalesRules.TryCreateOrder(1, 0, m_Customer, m_Data.Catalog, 0.5, -1, m_Settings,
            0f, 0f, 0f, 0f, out order, listPrice: _ => listPrice);

        [Test]
        public void TheMoreYouAsk_TheFewerBuy_AndAtDoubleNobodyDoes()
        {
            Assert.That(PriceRules.BuyChance(5, 10, m_Settings), Is.EqualTo(1f));
            Assert.That(PriceRules.BuyChance(10, 10, m_Settings), Is.EqualTo(1f));
            var last = 1f;
            for (var price = 11; price < 20; price++)
            {
                var chance = PriceRules.BuyChance(price, 10, m_Settings);
                Assert.That(chance, Is.GreaterThan(0f).And.LessThan(last), $"${price}");
                last = chance;
            }
            Assert.That(PriceRules.BuyChance(20, 10, m_Settings), Is.Zero);
            Assert.That(PriceRules.BuyChance(99999, 10, m_Settings), Is.Zero);
        }

        [Test]
        public void ABargain_BringsThemBackSooner()
        {
            Assert.That(PriceRules.OrderRate(10, 10, m_Settings), Is.EqualTo(1f));
            Assert.That(PriceRules.OrderRate(15, 10, m_Settings), Is.EqualTo(1f));
            Assert.That(PriceRules.OrderRate(7, 10, m_Settings), Is.EqualTo(1.3f).Within(1e-4f));
            Assert.That(PriceRules.OrderRate(1, 10, m_Settings), Is.EqualTo(1.3f).Within(1e-4f), "no more than that");
        }

        [Test]
        public void Customers_OrderAtThePriceOnFlexlist()
        {
            Assert.That(Order(20, out var order), Is.True);
            Assert.That(order.Price, Is.EqualTo(40));
            Assert.That(Order(30, out order), Is.True);
            Assert.That(order.Quantity, Is.EqualTo(1), "two would be over their budget");
            Assert.That(order.Price, Is.EqualTo(30));
            Assert.That(Order(51, out _), Is.False, "they haven't got that much");
            Assert.That(Order(0, out order), Is.True);
            Assert.That(order.Price, Is.EqualTo(26), "the normal price of 15, at the low end of the usual 10% either way");
        }

        [Test]
        public void ThePriceOnFlexlist_IsCleanedUp()
        {
            Assert.That(PriceRules.CleanListPrice(18, 15, 15, m_Settings), Is.EqualTo(18));
            Assert.That(PriceRules.CleanListPrice(15, 15, 15, m_Settings), Is.Zero, "normal again, so it follows the day");
            Assert.That(PriceRules.CleanListPrice(-4, 15, 15, m_Settings), Is.Zero);
            Assert.That(PriceRules.CleanListPrice(int.MaxValue, 15, 15, m_Settings), Is.EqualTo(45));
        }

        [Test]
        public void ACounterOffer_CountsFromTheNormalPrice()
        {
            Assert.That(PriceRules.CounterChance(100, 100, 100, 0.5f, 0, m_Settings), Is.EqualTo(1f));
            Assert.That(PriceRules.CounterChance(200, 100, 100, 1f, 100, m_Settings), Is.Zero, "nobody, however loyal");
            Assert.That(PriceRules.CounterChance(200, 180, 100, 1f, 100, m_Settings), Is.Zero, "Flexlist was already high");
            Assert.That(PriceRules.CounterChance(190, 150, 100, 0.5f, 0, m_Settings),
                Is.LessThan(PriceRules.CounterChance(127, 100, 100, 0.5f, 0, m_Settings)), "the same step up, from a higher price");
            Assert.That(PriceRules.CounterChance(60, 30, 40, 0.5f, 0, m_Settings), Is.Zero, "double what they could offer");
        }

        [Test]
        public void AskingWayTooMuch_LosesTheSale()
        {
            Assert.That(Order(0, out var order), Is.True);
            var offer = order.Price;
            Assert.That(SalesRules.ResolveCounter(ref order, offer, 1f, 0f), Is.EqualTo(CounterOutcome.Invalid), "that's their own offer");
            Assert.That(SalesRules.ResolveCounter(ref order, offer * 5, 0f, 0f), Is.EqualTo(CounterOutcome.WalkedAway));
            Assert.That(order.State, Is.EqualTo(OrderState.Declined));
            Assert.That(order.Price, Is.EqualTo(offer));
            Assert.That(SalesRules.Accept(ref order), Is.False);
        }

        [Test]
        public void ThePrices_AreSaved()
        {
            var loaded = SaveRules.FromJson(SaveRules.ToJson(new SaveData { ListPrices = new List<int> { 0, 14 } }));
            Assert.That(loaded.ListPrices, Is.EqualTo(new[] { 0, 14 }));
            Assert.That(SaveRules.FromJson("{\"Version\":14}").ListPrices, Is.Empty);
        }

        [Test]
        public void TheGamesSettings_StopAtDouble()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SalesSettings>("Assets/_Project/Data/SalesSettings.asset");
            Assert.That(settings.MaxMarkup, Is.EqualTo(2f));
            Assert.That(settings.MarkupCurve, Is.GreaterThan(0f));
            Assert.That(settings.CounterCaution, Is.GreaterThan(settings.CounterHaggleWeight + settings.CounterLoyaltyWeight));
        }
    }
}
