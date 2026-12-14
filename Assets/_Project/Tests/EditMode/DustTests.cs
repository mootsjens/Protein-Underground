using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Powder;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.27: Pump Dust in the goods, and what it does to customers.</summary>
    public class DustTests
    {
        const int k_Eggs = 0;
        EconomyTestData m_Data;
        SalesSettings m_S;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_S = ScriptableObject.CreateInstance<SalesSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_S);
        }

        static ItemStack Stack(int quantity, int dust, double spoilAt = 5, int cover = 0) =>
            ItemStack.Create(k_Eggs, quantity, spoilAt, cover, 80, 50, dust);

        // ---------------------------------------------------------------- the goods

        [Test]
        public void StacksWithAnotherDose_NeverMerge_AndKeepTheirDoseWhenMoved()
        {
            var slots = InventoryRules.CreateEmpty(3);
            Assert.That(InventoryRules.TryAdd(slots, k_Eggs, 1, 5, 0, m_Data.Catalog, dust: 0), Is.True);
            Assert.That(InventoryRules.TryAdd(slots, k_Eggs, 1, 5, 0, m_Data.Catalog, dust: 1), Is.True);
            Assert.That(InventoryRules.TryAdd(slots, k_Eggs, 1, 5, 0, m_Data.Catalog, dust: 1), Is.True);
            Assert.That(slots.Select(s => s.Quantity), Is.EqualTo(new[] { 1, 2, 0 }));
            var fridge = InventoryRules.CreateEmpty(2);
            Assert.That(InventoryRules.TryMove(slots, 1, fridge, 0, 1f, 0.5f, m_Data.Catalog), Is.True);
            Assert.That(fridge[0].Dust, Is.EqualTo(1));
        }

        [Test]
        public void ADeal_TakesTheDoseTheCustomerWants()
        {
            var slots = new[] { Stack(1, 2, 1), Stack(1, 1, 2), Stack(1, 0, 3) };
            Assert.That(SalesRules.NextFresh(slots, k_Eggs, 0, 0), Is.EqualTo(2), "clean goods first for everyone else");
            Assert.That(SalesRules.NextFresh(slots, k_Eggs, 0, 1), Is.EqualTo(1));
            Assert.That(SalesRules.NextFresh(slots, k_Eggs, 0, 2), Is.Zero);
            slots[1] = ItemStack.Empty;
            Assert.That(SalesRules.NextFresh(slots, k_Eggs, 0, 1), Is.Zero, "a scoop is fine for a pinch");
            Assert.That(DustRules.DoseTaken(slots, k_Eggs, 2, 0, 2), Is.EqualTo(1), "a scoop and a clean one: a pinch on average");
            Assert.That(DustRules.DoseTaken(slots, k_Eggs, 5, 0, 2), Is.Zero, "not enough");
        }

        [Test]
        public void ACompletedDeal_HandsOverThePinkOnes()
        {
            var order = new Order { Id = 1, ProductIndex = k_Eggs, Quantity = 1, Price = 10, WindowEnd = 1, State = OrderState.Accepted, Dust = 1 };
            var slots = new[] { Stack(1, 0, 3), Stack(1, 1, 5) };
            Assert.That(SalesRules.TryCompleteDeal(ref order, slots, 0.5, 1f, m_Data.Catalog, m_S, out _), Is.True);
            Assert.That(slots[0].IsEmpty, Is.False);
            Assert.That(slots[1].IsEmpty, Is.True);
        }

        [Test]
        public void ARunner_BringsTheRightDose_ButPackedComesFirst()
        {
            var fridge = new[] { Stack(1, 0, 3, 1), Stack(1, 2, 5, 1), Stack(1, 2, 1) };
            Assert.That(RunnerRules.TryTakeForOrder(fridge, k_Eggs, 1, 0, false, 1f, out var carried, 2), Is.True);
            Assert.That(carried[0].Dust, Is.EqualTo(2));
            Assert.That(carried[0].IsDisguised, Is.True);
        }

        [Test]
        public void TheBlender_TakesTheDust_AndPinkIngredientsMakePinkGoods()
        {
            var blend = ScriptableObject.CreateInstance<BlendSettings>();
            blend.Dust = m_Data.Milk; // any product will do
            var dust = m_Data.Catalog.IndexOf(m_Data.Milk);
            var slots = new[] { ItemStack.Create(dust, 2, 100), ItemStack.Empty };
            Assert.That(BlendRules.TryTakeDust(slots, 0, m_Data.Catalog, 0, blend), Is.True);
            Assert.That(BlendRules.TryTakeDust(slots, DustRules.Pinch, m_Data.Catalog, 0, blend), Is.True);
            Assert.That(slots[0].Quantity, Is.EqualTo(1));
            Assert.That(BlendRules.TryTakeDust(slots, DustRules.Scoop, m_Data.Catalog, 0, blend), Is.False, "a scoop takes two");
            Assert.That(slots[0].Quantity, Is.EqualTo(1), "nothing taken");
            Object.DestroyImmediate(blend);

            var before = new[] { Stack(2, 2), Stack(1, 0) };
            Assert.That(DustRules.StrongestUsed(before, new[] { Stack(1, 2), Stack(1, 0) }), Is.EqualTo(2));
            Assert.That(DustRules.StrongestUsed(before, new[] { Stack(2, 2), ItemStack.Empty }), Is.Zero);
        }

        // ---------------------------------------------------------------- the customer

        [Test]
        public void OneScoop_OrTwoPinches_HooksSomeone()
        {
            var c = new CustomerState { Known = true };
            Assert.That(DustRules.Deliver(ref c, 0, 1, m_S), Is.EqualTo(DustEffect.None));
            Assert.That(c.Hook, Is.Zero);
            Assert.That(DustRules.Deliver(ref c, 1, 1, m_S), Is.EqualTo(DustEffect.Enjoyed));
            Assert.That(DustRules.Deliver(ref c, 1, 1, m_S), Is.EqualTo(DustEffect.Hooked));
            c = new CustomerState { Known = true };
            Assert.That(DustRules.Deliver(ref c, 2, 1, m_S), Is.EqualTo(DustEffect.Hooked), "one scoop too many is one scoop too far");
            Assert.That(DustRules.Wanted(c.Hook, m_S), Is.EqualTo(DustRules.Pinch));
        }

        [Test]
        public void Tolerance_APinchStopsWorking()
        {
            var c = new CustomerState { Known = true };
            var effect = DustEffect.None;
            for (var i = 0; i < 10 && effect != DustEffect.WantsScoop; i++)
                effect = DustRules.Deliver(ref c, 1, 1, m_S);
            Assert.That(effect, Is.EqualTo(DustEffect.WantsScoop));
            var before = c;
            Assert.That(DustRules.Deliver(ref c, 1, 2, m_S), Is.EqualTo(DustEffect.TooWeak));
            Assert.That(c, Is.EqualTo(before), "it doesn't settle them either");
            for (var i = 0; i < 10; i++)
                DustRules.Deliver(ref c, 2, 2, m_S);
            Assert.That(c.Hook, Is.EqualTo(DustRules.MaxHook));
        }

        [Test]
        public void TooLongWithout_TheyPanicOnce_ThenGetOverIt()
        {
            var c = new CustomerState { Known = true };
            DustRules.Deliver(ref c, 2, 1.0, m_S);
            Assert.That(DustRules.Wait(ref c, 2.9, m_S), Is.EqualTo(DustEffect.None));
            Assert.That(DustRules.Wait(ref c, 3.0, m_S), Is.EqualTo(DustEffect.Craving));
            Assert.That(c.Craving, Is.True);
            Assert.That(DustRules.Wait(ref c, 3.5, m_S), Is.EqualTo(DustEffect.None));
            Assert.That(DustRules.LetDown(ref c, 3.5, m_S), Is.False, "panicking already");
            Assert.That(DustRules.Wait(ref c, 4.0, m_S), Is.EqualTo(DustEffect.OverIt));
            Assert.That(c.Craving, Is.False);
            Assert.That(DustRules.Wait(ref c, 5.0, m_S), Is.EqualTo(DustEffect.None));
            Assert.That(c.Hook, Is.Zero);
        }

        [Test]
        public void ADelivery_EndsThePanic()
        {
            var c = new CustomerState { Known = true, Hook = 100, CraveAt = 3 };
            Assert.That(DustRules.LetDown(ref c, 1, m_S), Is.True, "nobody came");
            Assert.That(DustRules.Deliver(ref c, 2, 1.5, m_S), Is.EqualTo(DustEffect.Enjoyed));
            Assert.That(c.Craving, Is.False);
            Assert.That(c.CraveAt, Is.EqualTo(1.5 + m_S.CravingDays).Within(1e-6));
            var clean = new CustomerState { Known = true, Hook = 10 };
            Assert.That(DustRules.LetDown(ref clean, 1, m_S), Is.False, "not hooked, no drama");
        }

        [Test]
        public void HookedCustomers_OrderMore_MindPricesLess_ButTrustYouLess()
        {
            Assert.That(DustRules.OrderRate(0, m_S), Is.EqualTo(1f));
            Assert.That(DustRules.OrderRate(100, m_S), Is.EqualTo(1.6f).Within(1e-4f));
            Assert.That(DustRules.Eager(0.35f, 0, m_S), Is.EqualTo(0.35f).Within(1e-4f));
            Assert.That(DustRules.Eager(0.35f, 100, m_S), Is.GreaterThan(0.6f).And.LessThan(1f));
            Assert.That(DustRules.Eager(0f, 100, m_S), Is.Zero, "double the price never sells, hooked or not");
            Assert.That(DustRules.Loyalty(12, 0, m_S), Is.EqualTo(12));
            Assert.That(DustRules.Loyalty(12, 50, m_S), Is.EqualTo(6));
            Assert.That(DustRules.Loyalty(-15, 50, m_S), Is.EqualTo(-15));
        }

        // ---------------------------------------------------------------- saves and data

        [Test]
        public void TheDoseAndTheHook_AreSaved()
        {
            var data = new SaveData { Fridge = SaveRules.FromSlots(new[] { Stack(2, 2) }) };
            data.Customers.Add(SaveRules.FromCustomer(new CustomerState { Known = true, Loyalty = 30, Hook = 70, CraveAt = 4.5, Craving = true }));
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(SaveRules.ToSlots(loaded.Fridge, 1)[0], Is.EqualTo(Stack(2, 2)));
            Assert.That(SaveRules.ToCustomer(loaded.Customers[0]), Is.EqualTo(SaveRules.ToCustomer(data.Customers[0])));
            Assert.That(loaded.Customers[0].Hook, Is.EqualTo(70));
            var old = SaveRules.FromJson("{\"Version\":15,\"Customers\":[{\"Known\":true,\"Loyalty\":40}]}");
            Assert.That(SaveRules.ToCustomer(old.Customers[0]), Is.EqualTo(new CustomerState { Known = true, Loyalty = 40 }));
        }

        [Test]
        public void TheGamesData_HasPumpDust()
        {
            T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/{path}.asset");
            var catalog = Load<ProductCatalog>("ProductCatalog");
            var blend = Load<BlendSettings>("Powder/BlendSettings");
            Assert.That(blend.Dust, Is.Not.Null);
            Assert.That(catalog.IndexOf(blend.Dust), Is.EqualTo(catalog.Count - 1), "last: saves store the position");
            Assert.That(blend.Dust.BaseSellPrice, Is.Zero, "nobody buys it loose");
            Assert.That(Load<VendorDefinition>("Dmitri").Offers.Count(o => o.Product == blend.Dust), Is.EqualTo(1));
            var sales = Load<SalesSettings>("SalesSettings");
            Assert.That(sales.HookedAt, Is.LessThan(sales.ScoopAt));
        }
    }
}
