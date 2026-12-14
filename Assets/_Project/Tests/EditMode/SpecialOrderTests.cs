using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Tests
{
    public class SpecialOrderTests
    {
        const double k_Hour = 1.0 / 24.0;
        const double k_Now = 2 + 10 * k_Hour; // day 3, 10:00

        EconomyTestData m_Data;
        SalesSettings m_Settings;
        CustomerDefinition m_Customer;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Settings = ScriptableObject.CreateInstance<SalesSettings>();
            m_Customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            m_Customer.WantedProducts = new List<ProductDefinition> { m_Data.Eggs, m_Data.Milk };
            m_Customer.MaxQuantity = 3;
            m_Customer.BudgetPerOrder = 100;
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Settings);
            Object.DestroyImmediate(m_Customer);
        }

        Order Make(float product = 0f, float quantity = 0f, float hour = 0f, Predicate<ProductDefinition> available = null,
            Predicate<ProductDefinition> made = null)
        {
            Assert.That(SpecialOrderRules.TryCreate(9, 2, m_Customer, m_Data.Catalog, k_Now, 1, m_Settings, product, quantity, hour,
                out var order, available, made), Is.True);
            return order;
        }

        Order Accepted()
        {
            var order = Make();
            Assert.That(SalesRules.Accept(ref order), Is.True);
            return order;
        }

        [Test]
        public void ItIsBigger_ForTomorrow_AndPaysABonus()
        {
            var order = Make();
            Assert.That(order.IsSpecial, Is.True);
            Assert.That(order.State, Is.EqualTo(OrderState.Pending));
            Assert.That(order.Quantity, Is.EqualTo(4), "more than they normally order");
            Assert.That(order.Price, Is.EqualTo(60));
            Assert.That(order.Bonus, Is.EqualTo(24));
            Assert.That(order.WindowStart, Is.EqualTo(3 + m_Settings.SpecialFromHour * k_Hour).Within(1e-9));
            Assert.That(order.WindowEnd, Is.EqualTo(order.WindowStart + m_Settings.SpecialWindowHours * k_Hour).Within(1e-9));
            Assert.That(Make(quantity: 1f).Quantity, Is.EqualTo(6));
            Assert.That(SalesRules.HourOfDay(Make(hour: 1f).WindowStart), Is.EqualTo(m_Settings.SpecialUntilHour).Within(1e-6));
            Assert.That(SalesText.Window(order), Does.StartWith("Day 4, 11:00"));
        }

        [Test]
        public void TheMeeting_IsOverBeforeCurfew()
        {
            var day = ScriptableObject.CreateInstance<DaySettings>();
            var latest = m_Settings.SpecialUntilHour + m_Settings.SpecialWindowHours + m_Settings.LateGraceHours;
            Assert.That(latest, Is.LessThanOrEqualTo(day.CurfewHour));
            Object.DestroyImmediate(day);
        }

        [Test]
        public void BlenderGoodsGoFirst_AndOnlyWhatIsForSale()
        {
            for (var roll = 0f; roll <= 1f; roll += 0.25f)
                Assert.That(Make(roll, made: p => p == m_Data.Milk).ProductIndex, Is.EqualTo(EconomyTestData.MilkIndex));
            Assert.That(Make(1f, available: p => p == m_Data.Eggs, made: p => p == m_Data.Milk).ProductIndex,
                Is.EqualTo(EconomyTestData.EggsIndex), "not for sale, so they ask for something else");
            Assert.That(SpecialOrderRules.TryCreate(1, 0, m_Customer, m_Data.Catalog, k_Now, -1, m_Settings, 0f, 0f, 0f, out _, p => false), Is.False);
        }

        [Test]
        public void TheBudget_KeepsItSensible()
        {
            m_Customer.BudgetPerOrder = 20; // saved up: 40, two dozen eggs
            Assert.That(Make().Quantity, Is.EqualTo(2));
            m_Customer.BudgetPerOrder = 10;
            Assert.That(SpecialOrderRules.TryCreate(1, 0, m_Customer, m_Data.Catalog, k_Now, -1, m_Settings, 0f, 0f, 0f, out _), Is.False);
        }

        [Test]
        public void OnlyLoyalCustomersAsk()
        {
            Assert.That(SpecialOrderRules.CanAsk(new CustomerState { Known = true, Loyalty = m_Settings.SpecialMinLoyalty }, m_Settings), Is.True);
            Assert.That(SpecialOrderRules.CanAsk(new CustomerState { Known = true, Loyalty = m_Settings.SpecialMinLoyalty - 1 }, m_Settings), Is.False);
            Assert.That(SpecialOrderRules.CanAsk(new CustomerState { Known = false, Loyalty = 100 }, m_Settings), Is.False);
        }

        [Test]
        public void ThereIsMoreTimeToAnswer_AndNoHaggling()
        {
            var order = Make();
            Assert.That(SalesRules.ResolveCounter(ref order, 10, 1f, 100, 0f, m_Settings), Is.EqualTo(CounterOutcome.Invalid));
            Assert.That(SalesRules.Expire(ref order, k_Now + (m_Settings.SpecialResponseHours - 0.1) * k_Hour, m_Settings), Is.False);
            Assert.That(SalesRules.Expire(ref order, k_Now + (m_Settings.SpecialResponseHours + 0.1) * k_Hour, m_Settings), Is.True);
            Assert.That(order.State, Is.EqualTo(OrderState.Ignored));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheBonus_IsOnlyForBeingOnTime(bool late)
        {
            var order = Accepted();
            var now = late ? order.WindowEnd + 0.5 * k_Hour : order.WindowStart + 0.5 * k_Hour;
            var slots = InventoryRules.CreateEmpty(2);
            slots[0] = ItemStack.Create(order.ProductIndex, order.Quantity, now + 0.1); // nearly off: no freshness tip
            Assert.That(SalesRules.TryCompleteDeal(ref order, slots, now, Spoilage.NormalRate, m_Data.Catalog, m_Settings, out var outcome), Is.True);
            Assert.That(outcome.Tip, Is.Zero);
            Assert.That(outcome.Payment, Is.EqualTo(order.Price + (late ? 0 : order.Bonus)));
            Assert.That(outcome.LoyaltyDelta, Is.EqualTo(late ? m_Settings.LoyaltyLateDeal : m_Settings.LoyaltySpecialOnTime));
        }

        [Test]
        public void LettingThemDown_HurtsMore()
        {
            var order = Accepted();
            Assert.That(SalesRules.Expire(ref order, order.WindowEnd + (m_Settings.LateGraceHours + 0.1) * k_Hour, m_Settings), Is.True);
            Assert.That(order.State, Is.EqualTo(OrderState.Missed));
            Assert.That(SalesRules.LoyaltyChangeFor(order, m_Settings), Is.EqualTo(m_Settings.LoyaltySpecialMissed));
            Assert.That(SalesRules.LoyaltyChangeFor(new Order { State = OrderState.Missed }, m_Settings), Is.EqualTo(m_Settings.LoyaltyMissedDeal));
        }

        [Test]
        public void TheyKeepOrderingAsUsual_UntilItGetsClose()
        {
            var pending = Make();
            Assert.That(SpecialOrderRules.LeavesRoomForOrder(pending, k_Now, m_Settings), Is.False, "answer them first");
            var order = Accepted();
            Assert.That(SpecialOrderRules.LeavesRoomForOrder(order, k_Now, m_Settings), Is.True);
            Assert.That(SpecialOrderRules.LeavesRoomForOrder(order, order.WindowStart - k_Hour, m_Settings), Is.False);
            Assert.That(SpecialOrderRules.LeavesRoomForOrder(new Order { State = OrderState.Accepted }, 0, m_Settings), Is.False);
        }

        [Test]
        public void APromise_SurvivesASave()
        {
            var order = Accepted();
            var data = new SaveData { NextSpecialOrderAt = 4.5 };
            data.SpecialOrders.Add(SpecialOrderSave.From(order));
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.NextSpecialOrderAt, Is.EqualTo(4.5));
            Assert.That(loaded.SpecialOrders[0].ToOrder(order.Id), Is.EqualTo(order));
            var older = SaveRules.FromJson("{\"Version\":13}");
            Assert.That(older.SpecialOrders, Is.Empty);
        }

        [Test]
        public void EveryCustomersTexts_FillIn()
        {
            var roster = AssetDatabase.LoadAssetAtPath<CustomerRoster>(
                AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:CustomerRoster", new[] { "Assets/_Project/Data" })[0]));
            var order = Make();
            for (var c = 0; c < roster.Count; c++)
            {
                var customer = roster.Get(c);
                Assert.That(customer.SpecialLines, Is.Not.Empty, customer.name);
                for (order.Id = 1; order.Id <= customer.SpecialLines.Length; order.Id++)
                {
                    var line = SalesText.OrderLine(customer, order, m_Data.Catalog, "the alley");
                    Assert.That(line, Does.Contain("$60").And.Contain("$24").And.Contain("the alley").And.Contain("Day 4"), customer.name);
                    Assert.That(line, Does.Not.Contain("{"), customer.name);
                }
            }
        }
    }
}
