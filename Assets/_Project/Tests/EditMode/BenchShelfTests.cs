using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Bench;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.10: the garage bench shelf. How full it looks, finished packs going onto it, and saves.</summary>
    public class BenchShelfTests
    {
        const double k_Now = 1.4;
        const int k_Tofu = 0, k_Carton = 1, k_Bag = 2;

        EconomyTestData m_Data;

        [SetUp]
        public void SetUp() => m_Data = new EconomyTestData();

        [TearDown]
        public void TearDown() => m_Data.Dispose();

        static ItemStack Packed(int product, int quantity, int cover) => ItemStack.Create(product, quantity, k_Now + 2, cover + 1, 80);

        [Test]
        public void PropCount_EmptyFewFull()
        {
            Assert.That(BenchShelfRules.PropCount(0, 48, 1), Is.EqualTo(0), "empty shelf, bare shelves");
            Assert.That(BenchShelfRules.PropCount(3, 48, 1), Is.EqualTo(3), "one prop per unit");
            Assert.That(BenchShelfRules.PropCount(60, 48, 1), Is.EqualTo(48), "never more props than places");
            Assert.That(BenchShelfRules.PropCount(5, 48, 2), Is.EqualTo(3), "a part-filled prop still shows");
            Assert.That(BenchShelfRules.PropCount(5, 0, 1), Is.EqualTo(0));
            Assert.That(BenchShelfRules.PropCount(5, 48, 0), Is.EqualTo(5), "0 per prop means 1");
        }

        [Test]
        public void PropCovers_FollowThePackaging_InSlotOrder_RawShowsNothing()
        {
            var shelf = InventoryRules.CreateEmpty(4);
            shelf[0] = Packed(0, 2, k_Tofu);
            shelf[1] = ItemStack.Create(1, 3, k_Now + 2); // raw milk: should never be here, and shows nothing
            shelf[3] = Packed(1, 1, k_Carton);
            Assert.That(BenchShelfRules.PropCovers(shelf, 48, 1), Is.EqualTo(new[] { k_Tofu, k_Tofu, k_Carton }));
            Assert.That(BenchShelfRules.PropCovers(shelf, 2, 1), Is.EqualTo(new[] { k_Tofu, k_Tofu }), "capped at the places");
            Assert.That(BenchShelfRules.PropCovers(shelf, 48, 2), Is.EqualTo(new[] { k_Tofu, k_Carton }), "two units a prop");
            Assert.That(BenchShelfRules.PropCovers(InventoryRules.CreateEmpty(4), 48, 1), Is.Empty);
            Assert.That(BenchShelfRules.PropCovers(null, 48, 1), Is.Empty);
        }

        [Test]
        public void MoreGoods_NeverFewerProps()
        {
            var shelf = InventoryRules.CreateEmpty(12);
            var last = 0;
            for (var i = 0; i < 12; i++)
            {
                shelf[i] = Packed(i % 2, 4, i % 2 == 0 ? k_Tofu : k_Carton);
                var shown = BenchShelfRules.PropCovers(shelf, 48, 1).Length;
                Assert.That(shown, Is.GreaterThanOrEqualTo(last));
                last = shown;
            }
            Assert.That(last, Is.EqualTo(48), "a full shelf (12 x 4) fills every place");
        }

        [Test]
        public void FinishedPacks_MoveOntoTheShelf_OnlyThatProductAndCover()
        {
            var backpack = InventoryRules.CreateEmpty(4);
            backpack[0] = Packed(0, 2, k_Tofu);         // just packed
            backpack[1] = ItemStack.Create(0, 1, k_Now + 2); // still to pack: stays
            backpack[2] = Packed(1, 1, k_Carton);       // other packaging: stays
            var shelf = InventoryRules.CreateEmpty(2);

            var slots = BenchShelfRules.FinishedPackSlots(backpack, 0, k_Tofu);
            Assert.That(slots, Is.EqualTo(new List<int> { 0 }));
            Assert.That(BenchShelfRules.SendToShelf(backpack, shelf, slots, k_Now, m_Data.Catalog), Is.EqualTo(1));
            Assert.That(backpack[0].IsEmpty, Is.True);
            Assert.That(backpack[1].Quantity, Is.EqualTo(1));
            Assert.That(backpack[2].Quantity, Is.EqualTo(1));
            var onShelf = shelf[0].IsEmpty ? shelf[1] : shelf[0];
            Assert.That(onShelf.Quantity, Is.EqualTo(2));
            Assert.That(onShelf.IsDisguised, Is.True);
            Assert.That(onShelf.SpoilAt, Is.EqualTo(k_Now + 2).Within(1e-9), "same spoiling on the shelf as in the backpack");
        }

        [Test]
        public void FinishedPacks_StayInTheBackpack_WhenTheShelfIsFull()
        {
            var backpack = InventoryRules.CreateEmpty(2);
            backpack[0] = Packed(0, 2, k_Tofu);
            var shelf = InventoryRules.CreateEmpty(1);
            shelf[0] = Packed(1, 4, k_Carton);
            var moved = BenchShelfRules.SendToShelf(backpack, shelf, BenchShelfRules.FinishedPackSlots(backpack, 0, k_Tofu), k_Now, m_Data.Catalog);
            Assert.That(moved, Is.EqualTo(0));
            Assert.That(backpack[0].Quantity, Is.EqualTo(2), "nothing lost");
        }

        [Test]
        public void Migration_V4HasNoShelf()
        {
            var data = SaveRules.FromJson("{\"Version\":4,\"Day\":5}");
            Assert.That(data, Is.Not.Null, "a version 4 save still loads");
            Assert.That(data.BenchShelf == null || data.BenchShelf.Count == 0, Is.True);
            var finished = true;
            BenchShelfRules.Migrate(data.Version, ref finished);
            Assert.That(finished, Is.False, "finished packs go to the backpack, as before");
            finished = true;
            BenchShelfRules.Migrate(5, ref finished);
            Assert.That(finished, Is.True);
        }

        [Test]
        public void Save_RoundTripsTheShelf()
        {
            var data = new SaveData { BenchFinishedToShelf = true };
            data.BenchShelf = SaveRules.FromSlots(new[] { Packed(0, 3, k_Tofu), ItemStack.Empty });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.BenchFinishedToShelf, Is.True);
            var slots = SaveRules.ToSlots(loaded.BenchShelf, 2);
            Assert.That(slots[0].Quantity, Is.EqualTo(3));
            Assert.That(slots[0].CoverIndex, Is.EqualTo(k_Tofu));
            Assert.That(slots[1].IsEmpty, Is.True);
        }
    }
}
