using NUnit.Framework;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Tests
{
    public class InventoryTests
    {
        const float k_Fridge = 0.25f;
        const int k_Eggs = EconomyTestData.EggsIndex;
        const int k_Milk = EconomyTestData.MilkIndex;

        EconomyTestData m_Data;

        [SetUp] public void SetUp() => m_Data = new EconomyTestData();
        [TearDown] public void TearDown() => m_Data.Dispose();

        [Test]
        public void Move_BackpackToFridge_MovesTheWholeStackAndRebasesSpoilage()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            var fridge = InventoryRules.CreateEmpty(12);
            backpack[2] = ItemStack.Create(k_Eggs, 3, 5.0);

            var moved = InventoryRules.TryMove(backpack, 2, fridge, 1.0, Spoilage.NormalRate, k_Fridge, m_Data.Catalog);

            Assert.IsTrue(moved);
            Assert.IsTrue(backpack[2].IsEmpty);
            Assert.AreEqual(k_Eggs, fridge[0].ProductIndex);
            Assert.AreEqual(3, fridge[0].Quantity);
            Assert.AreEqual(17.0, fridge[0].SpoilAt, 1e-9);
        }

        [Test]
        public void Move_FridgeToBackpack_Works()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            var fridge = InventoryRules.CreateEmpty(12);
            fridge[5] = ItemStack.Create(k_Milk, 2, 9.0);

            Assert.IsTrue(InventoryRules.TryMove(fridge, 5, backpack, 1.0, k_Fridge, Spoilage.NormalRate, m_Data.Catalog));
            Assert.IsTrue(fridge[5].IsEmpty);
            Assert.AreEqual(2, backpack[0].Quantity);
            Assert.AreEqual(3.0, backpack[0].SpoilAt, 1e-9);
        }

        [Test]
        public void Move_IntoFullContainer_FailsAndKeepsBothSidesUnchanged()
        {
            var backpack = InventoryRules.CreateEmpty(2);
            backpack[0] = ItemStack.Create(k_Milk, 4, 9.0);
            backpack[1] = ItemStack.Create(k_Milk, 4, 9.5);
            var fridge = InventoryRules.CreateEmpty(12);
            fridge[0] = ItemStack.Create(k_Eggs, 2, 20.0);

            var moved = InventoryRules.TryMove(fridge, 0, backpack, 1.0, k_Fridge, Spoilage.NormalRate, m_Data.Catalog);

            Assert.IsFalse(moved);
            Assert.AreEqual(2, fridge[0].Quantity);
            Assert.AreEqual(k_Milk, backpack[0].ProductIndex);
            Assert.AreEqual(k_Milk, backpack[1].ProductIndex);
        }

        [Test]
        public void Move_EmptySlot_DoesNothing()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            var fridge = InventoryRules.CreateEmpty(12);
            Assert.IsFalse(InventoryRules.TryMove(backpack, 0, fridge, 1.0, 1f, k_Fridge, m_Data.Catalog));
            Assert.IsFalse(InventoryRules.TryMove(backpack, 99, fridge, 1.0, 1f, k_Fridge, m_Data.Catalog));
        }

        [Test]
        public void Move_MergesWithAMatchingStack_AndKeepsTheEarlierSpoilTime()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            var fridge = InventoryRules.CreateEmpty(12);
            fridge[0] = ItemStack.Create(k_Eggs, 1, 17.01);
            backpack[0] = ItemStack.Create(k_Eggs, 2, 5.0); // becomes 17.0 in the fridge

            Assert.IsTrue(InventoryRules.TryMove(backpack, 0, fridge, 1.0, 1f, k_Fridge, m_Data.Catalog));
            Assert.AreEqual(3, fridge[0].Quantity);
            Assert.AreEqual(17.0, fridge[0].SpoilAt, 1e-9);
            Assert.IsTrue(fridge[1].IsEmpty);
        }

        [Test]
        public void Add_DoesNotMergeStacksWithVeryDifferentFreshness()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = ItemStack.Create(k_Eggs, 1, 2.0);

            Assert.IsTrue(InventoryRules.TryAdd(slots, k_Eggs, 1, 5.0, 1.0, m_Data.Catalog));
            Assert.AreEqual(1, slots[0].Quantity);
            Assert.AreEqual(5.0, slots[1].SpoilAt, 1e-9);
        }

        [Test]
        public void Add_SplitsAcrossStacksAtTheStackLimit()
        {
            var slots = InventoryRules.CreateEmpty(6);
            Assert.IsTrue(InventoryRules.TryAdd(slots, k_Milk, 6, 4.0, 1.0, m_Data.Catalog));
            Assert.AreEqual(4, slots[0].Quantity);
            Assert.AreEqual(2, slots[1].Quantity);
        }

        [Test]
        public void Add_IsAllOrNothing()
        {
            var slots = InventoryRules.CreateEmpty(1);
            Assert.IsFalse(InventoryRules.TryAdd(slots, k_Milk, 5, 4.0, 1.0, m_Data.Catalog));
            Assert.IsTrue(slots[0].IsEmpty);
        }

        [Test]
        public void Discard_OnlyThrowsAwaySpoiledStacks()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = ItemStack.Create(k_Eggs, 2, 3.0);
            slots[1] = ItemStack.Create(k_Milk, 2, 9.0);

            Assert.IsTrue(InventoryRules.TryDiscardSpoiled(slots, 0, 4.0));
            Assert.IsTrue(slots[0].IsEmpty);
            Assert.IsFalse(InventoryRules.TryDiscardSpoiled(slots, 1, 4.0));
            Assert.AreEqual(2, slots[1].Quantity);
        }

        [Test]
        public void SpoiledStacksOfTheSameProduct_Merge()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = ItemStack.Create(k_Eggs, 1, 2.0);
            Assert.IsTrue(InventoryRules.TryAdd(slots, k_Eggs, 1, 3.0, 10.0, m_Data.Catalog));
            Assert.AreEqual(2, slots[0].Quantity);
        }
    }
}
