using NUnit.Framework;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Tests
{
    public class BuyingTests
    {
        EconomyTestData m_Data;

        [SetUp] public void SetUp() => m_Data = new EconomyTestData();
        [TearDown] public void TearDown() => m_Data.Dispose();

        [Test]
        public void Buy_WithEnoughMoney_AddsGoodsAndCharges()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            var result = VendorRules.TryBuy(m_Data.Request(0, 2, cash: 100), backpack, m_Data.Catalog, out var cost);

            Assert.AreEqual(PurchaseResult.Ok, result);
            Assert.AreEqual(8, cost);
            Assert.AreEqual(EconomyTestData.EggsIndex, backpack[0].ProductIndex);
            Assert.AreEqual(2, backpack[0].Quantity);
            Assert.AreEqual(0.3 + 5.0, backpack[0].SpoilAt, 1e-9);
        }

        [Test]
        public void Buy_NotEnoughMoney_IsRefusedAndChangesNothing()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            var result = VendorRules.TryBuy(m_Data.Request(0, 2, cash: 7), backpack, m_Data.Catalog, out var cost);

            Assert.AreEqual(PurchaseResult.NotEnoughMoney, result);
            Assert.AreEqual(0, cost);
            Assert.IsTrue(backpack[0].IsEmpty);
        }

        [Test]
        public void Buy_ExactMoney_IsAllowed()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            Assert.AreEqual(PurchaseResult.Ok, VendorRules.TryBuy(m_Data.Request(0, 2, cash: 8), backpack, m_Data.Catalog, out _));
        }

        [Test]
        public void Buy_OverDailyLimit_IsRefused()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            // Trust 0: two dozen eggs a day. One already bought today, two more is too many.
            var result = VendorRules.TryBuy(m_Data.Request(0, 2, cash: 100, boughtToday: 1), backpack, m_Data.Catalog, out _);

            Assert.AreEqual(PurchaseResult.DailyLimitReached, result);
            Assert.IsTrue(backpack[0].IsEmpty);
        }

        [Test]
        public void DailyLimit_RisesWithTrust_AndIsCapped()
        {
            var eggs = m_Data.Edda.Offers[0];
            var milk = m_Data.Edda.Offers[1];
            Assert.AreEqual(2, VendorRules.DailyLimit(eggs, 0));
            Assert.AreEqual(2, VendorRules.DailyLimit(eggs, 1));
            Assert.AreEqual(3, VendorRules.DailyLimit(eggs, 2));
            Assert.AreEqual(12, VendorRules.DailyLimit(eggs, 100));
            Assert.AreEqual(4, VendorRules.DailyLimit(milk, 0));
            Assert.AreEqual(7, VendorRules.DailyLimit(milk, 3));
            Assert.AreEqual(16, VendorRules.DailyLimit(milk, 100));
        }

        [Test]
        public void Trust_GoesUpPerPurchase_UpToTheMaximum()
        {
            Assert.AreEqual(1, VendorRules.TrustAfterPurchase(m_Data.Edda, 0));
            Assert.AreEqual(20, VendorRules.TrustAfterPurchase(m_Data.Edda, 20));
        }

        [Test]
        public void Buy_FullBackpack_IsRefused()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            for (var i = 0; i < backpack.Length; i++)
                backpack[i] = ItemStack.Create(EconomyTestData.MilkIndex, 4, 10);

            var result = VendorRules.TryBuy(m_Data.Request(0, 1, cash: 100), backpack, m_Data.Catalog, out var cost);

            Assert.AreEqual(PurchaseResult.BackpackFull, result);
            Assert.AreEqual(0, cost);
            Assert.AreEqual(EconomyTestData.MilkIndex, backpack[0].ProductIndex);
        }

        [Test]
        public void Buy_TopsUpAMatchingStack_EvenWhenNoSlotIsFree()
        {
            var backpack = InventoryRules.CreateEmpty(2);
            backpack[0] = ItemStack.Create(EconomyTestData.EggsIndex, 1, 0.3 + 5.0);
            backpack[1] = ItemStack.Create(EconomyTestData.MilkIndex, 4, 10);

            var result = VendorRules.TryBuy(m_Data.Request(0, 2, cash: 100), backpack, m_Data.Catalog, out _);

            Assert.AreEqual(PurchaseResult.Ok, result);
            Assert.AreEqual(3, backpack[0].Quantity);
        }

        [Test]
        public void Buy_InvalidQuantity_IsRefused()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            Assert.AreEqual(PurchaseResult.InvalidQuantity, VendorRules.TryBuy(m_Data.Request(0, 0, cash: 100), backpack, m_Data.Catalog, out _));
            Assert.AreEqual(PurchaseResult.InvalidQuantity, VendorRules.TryBuy(m_Data.Request(0, -3, cash: 100), backpack, m_Data.Catalog, out _));
        }
    }
}
