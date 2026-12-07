using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class SalesTests
    {
        const int k_Eggs = EconomyTestData.EggsIndex;
        const int k_Milk = EconomyTestData.MilkIndex;
        const double k_Hour = 1.0 / 24.0;

        EconomyTestData m_Data;
        SalesSettings m_Settings;
        CustomerDefinition m_Brock;
        CustomerDefinition m_Priya;
        CustomerDefinition m_Gary;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Settings = ScriptableObject.CreateInstance<SalesSettings>();
            m_Priya = ScriptableObject.CreateInstance<CustomerDefinition>();
            m_Gary = ScriptableObject.CreateInstance<CustomerDefinition>();
            m_Brock = ScriptableObject.CreateInstance<CustomerDefinition>();
            m_Brock.WantedProducts = new List<ProductDefinition> { m_Data.Eggs };
            m_Brock.MinQuantity = 2;
            m_Brock.MaxQuantity = 2;
            m_Brock.BudgetPerOrder = 100;
            m_Brock.HaggleTolerance = 0.5f;
            m_Brock.Referrals = new List<CustomerReferral>
            {
                new CustomerReferral { Customer = m_Priya, LoyaltyThreshold = 30 },
                new CustomerReferral { Customer = m_Gary, LoyaltyThreshold = 60 },
            };
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Settings);
            Object.DestroyImmediate(m_Brock);
            Object.DestroyImmediate(m_Priya);
            Object.DestroyImmediate(m_Gary);
        }

        Order MakeOrder(double now = 0.5, int price = 30)
        {
            Assert.IsTrue(SalesRules.TryCreateOrder(1, 0, m_Brock, m_Data.Catalog, now, -1, m_Settings, 0f, 0f, 0.5f, 0f, out var order));
            order.Price = price;
            return order;
        }

        // ---------------------------------------------------------------- creating orders

        [Test]
        public void CreateOrder_UsesTheCustomersProductQuantityAndTimes()
        {
            Assert.IsTrue(SalesRules.TryCreateOrder(7, 3, m_Brock, m_Data.Catalog, 0.5, 2, m_Settings, 0f, 0f, 0.5f, 0f, out var order));

            Assert.AreEqual(7, order.Id);
            Assert.AreEqual(3, order.CustomerIndex);
            Assert.AreEqual(k_Eggs, order.ProductIndex);
            Assert.AreEqual(2, order.Quantity);
            Assert.AreEqual(30, order.Price); // 2 x $15 at a price factor of 1.0
            Assert.AreEqual(2, order.SpotIndex);
            Assert.AreEqual(OrderState.Pending, order.State);
            Assert.AreEqual(0.5 + m_Settings.MinLeadHours * k_Hour, order.WindowStart, 1e-9);
            Assert.AreEqual(order.WindowStart + m_Settings.WindowHours * k_Hour, order.WindowEnd, 1e-9);
        }

        [Test]
        public void CreateOrder_StaysWithinBudget()
        {
            m_Brock.MinQuantity = 4;
            m_Brock.MaxQuantity = 4;
            m_Brock.BudgetPerOrder = 40;
            Assert.IsTrue(SalesRules.TryCreateOrder(1, 0, m_Brock, m_Data.Catalog, 0.5, -1, m_Settings, 0f, 0f, 0.5f, 0f, out var order));
            Assert.AreEqual(2, order.Quantity);
            Assert.LessOrEqual(order.Price, 40);
        }

        [Test]
        public void LoyalCustomers_OrderMoreOften()
        {
            var stranger = SalesRules.NextOrderDelay(0, m_Settings, 0.5f);
            var regular = SalesRules.NextOrderDelay(100, m_Settings, 0.5f);
            Assert.AreEqual(m_Settings.BaseHoursBetweenOrders * k_Hour, stranger, 1e-9);
            Assert.Less(regular, stranger);
        }

        // ---------------------------------------------------------------- answering

        [Test]
        public void Accept_And_Decline_OnlyWorkOnPendingOrders()
        {
            var order = MakeOrder();
            Assert.IsTrue(SalesRules.Accept(ref order));
            Assert.AreEqual(OrderState.Accepted, order.State);
            Assert.IsFalse(SalesRules.Decline(ref order));
            Assert.AreEqual(OrderState.Accepted, order.State);

            var other = MakeOrder();
            Assert.IsTrue(SalesRules.Decline(ref other));
            Assert.AreEqual(OrderState.Declined, other.State);
        }

        [Test]
        public void Counter_Accepted_RaisesThePriceAndAcceptsTheOrder()
        {
            var order = MakeOrder(price: 40);
            var outcome = SalesRules.ResolveCounter(ref order, 25, 0.5f, 0, 0f, m_Settings);
            Assert.AreEqual(CounterOutcome.Accepted, outcome);
            Assert.AreEqual(50, order.Price);
            Assert.AreEqual(OrderState.Accepted, order.State);
        }

        [Test]
        public void Counter_Refused_KeepsTheOldPrice_AndCannotBeRepeated()
        {
            var order = MakeOrder(price: 40);
            Assert.AreEqual(CounterOutcome.Refused, SalesRules.ResolveCounter(ref order, 10, 0.5f, 0, 0.999f, m_Settings));
            Assert.AreEqual(40, order.Price);
            Assert.AreEqual(OrderState.Pending, order.State);
            Assert.AreEqual(CounterOutcome.Invalid, SalesRules.ResolveCounter(ref order, 10, 0.5f, 0, 0f, m_Settings));
            Assert.IsTrue(SalesRules.Accept(ref order), "the original offer still stands");
        }

        [Test]
        public void CounterChance_IsHigherForSmallAsks_Hagglers_AndLoyalCustomers()
        {
            var small = SalesRules.CounterChance(10, 0.5f, 0, m_Settings);
            var big = SalesRules.CounterChance(25, 0.5f, 0, m_Settings);
            var haggler = SalesRules.CounterChance(25, 1f, 0, m_Settings);
            var loyal = SalesRules.CounterChance(25, 0.5f, 100, m_Settings);
            Assert.Greater(small, big);
            Assert.Greater(haggler, big);
            Assert.Greater(loyal, big);
            Assert.That(small, Is.InRange(0f, 1f));
        }

        [Test]
        public void UnansweredOrders_Lapse_AndMissedMeetings_AreMissed()
        {
            var pending = MakeOrder(now: 0.5);
            Assert.IsFalse(SalesRules.Expire(ref pending, 0.5 + 0.5 * k_Hour, m_Settings));
            Assert.IsTrue(SalesRules.Expire(ref pending, 0.5 + 2 * k_Hour, m_Settings));
            Assert.AreEqual(OrderState.Ignored, pending.State);

            var accepted = MakeOrder(now: 0.5);
            SalesRules.Accept(ref accepted);
            Assert.IsFalse(SalesRules.Expire(ref accepted, accepted.WindowEnd + 0.5 * k_Hour, m_Settings), "still in the late grace");
            Assert.IsTrue(SalesRules.Expire(ref accepted, accepted.WindowEnd + 1.5 * k_Hour, m_Settings));
            Assert.AreEqual(OrderState.Missed, accepted.State);
        }

        // ---------------------------------------------------------------- deals

        ItemStack[] BackpackWithEggs(int quantity, double spoilAt)
        {
            var backpack = InventoryRules.CreateEmpty(6);
            backpack[0] = ItemStack.Create(k_Eggs, quantity, spoilAt);
            return backpack;
        }

        Order AcceptedOrder()
        {
            var order = MakeOrder(now: 0.5);
            SalesRules.Accept(ref order);
            return order;
        }

        DealResult Validate(in Order order, double now, ItemStack[] backpack, float distance = 1f, bool customerThere = true) =>
            SalesRules.ValidateDeal(order, now, m_Settings, distance, customerThere, backpack, m_Data.Catalog);

        [Test]
        public void Deal_WithEverythingRight_IsOk()
        {
            var order = AcceptedOrder();
            Assert.AreEqual(DealResult.Ok, Validate(order, order.WindowStart + k_Hour, BackpackWithEggs(2, 5.0)));
        }

        [Test]
        public void Deal_MissingStock_IsRefused()
        {
            var order = AcceptedOrder();
            Assert.AreEqual(DealResult.MissingStock, Validate(order, order.WindowStart, BackpackWithEggs(1, 5.0)));
            Assert.AreEqual(DealResult.MissingStock, Validate(order, order.WindowStart, InventoryRules.CreateEmpty(6)));
        }

        [Test]
        public void Deal_SpoiledStock_CannotBeSold()
        {
            var order = AcceptedOrder();
            var backpack = BackpackWithEggs(2, 0.52); // spoiled before the meeting window opens
            Assert.AreEqual(DealResult.SpoiledStock, Validate(order, order.WindowStart, backpack));
        }

        [Test]
        public void Deal_WrongTime_IsRefused()
        {
            var order = AcceptedOrder();
            var backpack = BackpackWithEggs(2, 5.0);
            Assert.AreEqual(DealResult.TooEarly, Validate(order, order.WindowStart - 0.1 * k_Hour, backpack));
            Assert.AreEqual(DealResult.TooLate, Validate(order, order.WindowEnd + 1.1 * k_Hour, backpack));
        }

        [Test]
        public void Deal_WrongPlace_OrCustomerAway_IsRefused()
        {
            var order = AcceptedOrder();
            var backpack = BackpackWithEggs(2, 5.0);
            Assert.AreEqual(DealResult.WrongPlace, Validate(order, order.WindowStart, backpack, distance: m_Settings.MeetingRadius + 1f));
            Assert.AreEqual(DealResult.CustomerNotThere, Validate(order, order.WindowStart, backpack, customerThere: false));
        }

        [Test]
        public void Deal_NotAccepted_IsRefused()
        {
            var order = MakeOrder();
            Assert.AreEqual(DealResult.NotAccepted, Validate(order, order.WindowStart, BackpackWithEggs(2, 5.0)));
        }

        [Test]
        public void CompleteDeal_OnTime_TakesStock_PaysWithFreshnessTip_AndRaisesLoyalty()
        {
            var order = AcceptedOrder();
            var now = order.WindowStart;
            var backpack = BackpackWithEggs(3, now + 5.0); // brand new eggs
            Assert.IsTrue(SalesRules.TryCompleteDeal(ref order, backpack, now, 1f, m_Data.Catalog, m_Settings, out var outcome));

            Assert.AreEqual(OrderState.Completed, order.State);
            Assert.AreEqual(1, backpack[0].Quantity);
            Assert.AreEqual(5, outcome.Tip); // 15% of $30, rounded up from $4.50
            Assert.AreEqual(30 + outcome.Tip, outcome.Payment);
            Assert.AreEqual(m_Settings.LoyaltyOnTimeDeal, outcome.LoyaltyDelta);
            Assert.IsFalse(outcome.Late);
        }

        [Test]
        public void CompleteDeal_WithOldStock_PaysNoTip()
        {
            var order = AcceptedOrder();
            var now = order.WindowStart;
            var backpack = BackpackWithEggs(2, now + 1.0); // 1 of 5 days left
            Assert.IsTrue(SalesRules.TryCompleteDeal(ref order, backpack, now, 1f, m_Data.Catalog, m_Settings, out var outcome));
            Assert.AreEqual(0, outcome.Tip);
            Assert.AreEqual(30, outcome.Payment);
        }

        [Test]
        public void CompleteDeal_Late_StillPays_ButLowersLoyalty()
        {
            var order = AcceptedOrder();
            var now = order.WindowEnd + 0.5 * k_Hour;
            Assert.IsTrue(SalesRules.TryCompleteDeal(ref order, BackpackWithEggs(2, now + 5.0), now, 1f, m_Data.Catalog, m_Settings, out var outcome));
            Assert.IsTrue(outcome.Late);
            Assert.AreEqual(30, outcome.Payment);
            Assert.AreEqual(m_Settings.LoyaltyLateDeal, outcome.LoyaltyDelta);
            Assert.Less(outcome.LoyaltyDelta, 0);
        }

        [Test]
        public void TakeFresh_UsesTheOldestFreshStockFirst_AndSkipsSpoiled()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            backpack[0] = ItemStack.Create(k_Eggs, 2, 4.0);
            backpack[1] = ItemStack.Create(k_Eggs, 2, 2.0);
            backpack[2] = ItemStack.Create(k_Eggs, 4, 0.5); // spoiled
            backpack[3] = ItemStack.Create(k_Milk, 4, 9.0);

            Assert.IsTrue(SalesRules.TryTakeFresh(backpack, k_Eggs, 3, 1.0, 1f, 5f, out _));
            Assert.IsTrue(backpack[1].IsEmpty);
            Assert.AreEqual(1, backpack[0].Quantity);
            Assert.AreEqual(4, backpack[2].Quantity, "spoiled stock is never sold");
            Assert.AreEqual(4, backpack[3].Quantity);
        }

        // ---------------------------------------------------------------- loyalty and referrals

        [Test]
        public void Loyalty_StaysBetweenZeroAndOneHundred()
        {
            Assert.AreEqual(0, SalesRules.ApplyLoyalty(5, -15));
            Assert.AreEqual(100, SalesRules.ApplyLoyalty(95, 12));
            Assert.AreEqual(m_Settings.LoyaltyMissedDeal, SalesRules.LoyaltyChangeFor(OrderState.Missed, m_Settings));
            Assert.Less(SalesRules.LoyaltyChangeFor(OrderState.Missed, m_Settings), 0);
        }

        [Test]
        public void Referrals_UnlockAtTheirThresholds_OnlyOnce()
        {
            CollectionAssert.IsEmpty(SalesRules.NewReferrals(m_Brock, 29, 0));
            CollectionAssert.AreEqual(new[] { 0 }, SalesRules.NewReferrals(m_Brock, 30, 0));
            CollectionAssert.IsEmpty(SalesRules.NewReferrals(m_Brock, 45, 1), "already given");
            CollectionAssert.AreEqual(new[] { 1 }, SalesRules.NewReferrals(m_Brock, 60, 1));
            CollectionAssert.AreEqual(new[] { 0, 1 }, SalesRules.NewReferrals(m_Brock, 100, 0));
        }

        // ---------------------------------------------------------------- watchers

        [Test]
        public void ParanoidCustomers_SpotWatchersFromFurtherAway()
        {
            Assert.IsFalse(SalesRules.SpotsWatcher(0f, 15f, true, m_Settings));
            Assert.IsTrue(SalesRules.SpotsWatcher(1f, 15f, true, m_Settings));
            Assert.IsFalse(SalesRules.SpotsWatcher(1f, 15f, false, m_Settings), "no line of sight, no problem");
        }

        [Test]
        public void Regression016_CustomersOnTheirWay_IgnoreWatchersAStreetAway()
        {
            // 0.1.5: Kevin was spooked by a patrol while still walking across town, long before the meeting.
            Assert.IsFalse(SalesRules.WatchesForWatchers(m_Settings.SpookCheckRadius + 20f, m_Settings), "on the walk there");
            Assert.IsTrue(SalesRules.WatchesForWatchers(m_Settings.SpookCheckRadius - 1f, m_Settings), "near the spot");
            Assert.IsTrue(SalesRules.WatchesForWatchers(0f, m_Settings), "at the spot");
        }

        [Test]
        public void SpookedCustomers_ComeBackBeforeTheGraceRunsOut()
        {
            var order = MakeOrder();
            order.State = OrderState.Accepted;
            var soon = SalesRules.SpookedBackAt(order, order.WindowStart, m_Settings);
            Assert.AreEqual(order.WindowStart + m_Settings.SpookedHours * k_Hour, soon, 1e-9);
            var late = SalesRules.SpookedBackAt(order, order.WindowEnd + 0.9 * m_Settings.LateGraceHours * k_Hour, m_Settings);
            Assert.AreEqual(order.WindowEnd + m_Settings.LateGraceHours * k_Hour, late, 1e-9, "never after the deal would lapse");
        }

        [Test]
        public void UnansweredOrders_GetOneReminderHalfWay()
        {
            var order = MakeOrder();
            var half = order.CreatedAt + m_Settings.ResponseHours * m_Settings.ReminderShare * k_Hour;
            Assert.IsFalse(SalesRules.NeedsReminder(order, half - 0.001, m_Settings));
            Assert.IsTrue(SalesRules.NeedsReminder(order, half + 0.001, m_Settings));
            order.State = OrderState.Accepted;
            Assert.IsFalse(SalesRules.NeedsReminder(order, half + 0.001, m_Settings), "answered");
        }

        [Test]
        public void PackedStock_SellsLikeLooseStock()
        {
            var order = MakeOrder(price: 30);
            order.State = OrderState.Accepted;
            var now = order.WindowStart + 0.1 * k_Hour;
            var slots = new[] { ItemStack.Create(k_Eggs, 2, now + 3, cover: 1, quality: 90), ItemStack.Empty };
            Assert.AreEqual(DealResult.Ok, SalesRules.ValidateDeal(order, now, m_Settings, 1f, true, slots, m_Data.Catalog));
            Assert.IsTrue(SalesRules.TryCompleteDeal(ref order, slots, now, 1f, m_Data.Catalog, m_Settings, out var outcome));
            Assert.GreaterOrEqual(outcome.Payment, 30);
            Assert.IsTrue(slots[0].IsEmpty, "the customer unwraps and takes them");
        }

        [Test]
        public void OrderingHours_AreRespected()
        {
            Assert.IsFalse(SalesRules.IsOrderingHour(3 * k_Hour, m_Settings));
            Assert.IsTrue(SalesRules.IsOrderingHour(1 + 9 * k_Hour, m_Settings));
            Assert.IsFalse(SalesRules.IsOrderingHour(23 * k_Hour, m_Settings));
        }
    }
}
