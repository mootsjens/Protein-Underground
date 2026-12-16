using NUnit.Framework;
using ProteinUnderground.Bench;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;

namespace ProteinUnderground.Tests
{
    /// <summary>
    /// 0.1.10: the garage bench shelf holds empty packaging only, the garage bench packs with it (not with the backpack's),
    /// how full it looks, and saves.
    /// </summary>
    public class BenchShelfTests
    {
        const double k_Now = 1.4;
        const int k_Eggs = 0, k_Milk = 1;
        // Empty wrappers are their own products here: 2 tofu boxes, 3 oat-milk cartons, 4 kale bags (by cover 0, 1, 2).
        const int k_TofuBoxes = 2, k_OatCartons = 3, k_KaleBags = 4;
        const int k_Tofu = 0, k_Carton = 1, k_Bag = 2;
        static readonly int[] k_Wrappers = { k_TofuBoxes, k_OatCartons, k_KaleBags };
        static readonly int[] k_CoverProducts = { k_Eggs, k_Milk, -1 };

        EconomyTestData m_Data;

        [SetUp]
        public void SetUp() => m_Data = new EconomyTestData();

        [TearDown]
        public void TearDown() => m_Data.Dispose();

        static ItemStack Raw(int product, int quantity) => ItemStack.Create(product, quantity, k_Now + 2);
        static ItemStack Packed(int product, int quantity, int cover) => ItemStack.Create(product, quantity, k_Now + 2, cover + 1, 80);
        static ItemStack Wrappers(int product, int quantity) => ItemStack.Create(product, quantity, k_Now + 999);

        [Test]
        public void Shelf_TakesEmptyPackagingOnly()
        {
            Assert.That(BenchShelfRules.IsPackaging(Wrappers(k_TofuBoxes, 10), k_Wrappers), Is.True);
            Assert.That(BenchShelfRules.IsPackaging(Wrappers(k_KaleBags, 1), k_Wrappers), Is.True);
            Assert.That(BenchShelfRules.IsPackaging(Raw(k_Eggs, 2), k_Wrappers), Is.False, "raw goods");
            Assert.That(BenchShelfRules.IsPackaging(Packed(k_Eggs, 2, k_Tofu), k_Wrappers), Is.False, "packed goods");
            Assert.That(BenchShelfRules.IsPackaging(ItemStack.Empty, k_Wrappers), Is.False);
            Assert.That(BenchShelfRules.IsPackaging(Wrappers(k_TofuBoxes, 1), null), Is.False);
        }

        [Test]
        public void PropCount_EmptyFewFull()
        {
            Assert.That(BenchShelfRules.PropCount(0, 48, 3), Is.EqualTo(0), "empty shelf, bare shelves");
            Assert.That(BenchShelfRules.PropCount(10, 48, 3), Is.EqualTo(4), "one bundle: a few");
            Assert.That(BenchShelfRules.PropCount(120, 48, 3), Is.EqualTo(40), "a full shelf (12 bundles): nearly every place");
            Assert.That(BenchShelfRules.PropCount(300, 48, 3), Is.EqualTo(48), "never more props than places");
            Assert.That(BenchShelfRules.PropCount(5, 0, 1), Is.EqualTo(0));
            Assert.That(BenchShelfRules.PropCount(5, 48, 0), Is.EqualTo(5), "0 per prop means 1");
        }

        [Test]
        public void PropCovers_FollowThePackaging_InSlotOrder_GoodsShowNothing()
        {
            var shelf = InventoryRules.CreateEmpty(4);
            shelf[0] = Wrappers(k_TofuBoxes, 2);
            shelf[1] = Packed(k_Eggs, 3, k_Tofu); // an old save's packed goods: never shown
            shelf[3] = Wrappers(k_OatCartons, 1);
            Assert.That(BenchShelfRules.PropCovers(shelf, 48, 1, k_Wrappers), Is.EqualTo(new[] { k_Tofu, k_Tofu, k_Carton }));
            Assert.That(BenchShelfRules.PropCovers(shelf, 2, 1, k_Wrappers), Is.EqualTo(new[] { k_Tofu, k_Tofu }), "capped at the places");
            Assert.That(BenchShelfRules.PropCovers(shelf, 48, 2, k_Wrappers), Is.EqualTo(new[] { k_Tofu, k_Carton }), "two a prop");
            shelf[2] = Wrappers(k_KaleBags, 1);
            Assert.That(BenchShelfRules.PropCovers(shelf, 48, 1, k_Wrappers), Is.EqualTo(new[] { k_Tofu, k_Tofu, k_Bag, k_Carton }));
            Assert.That(BenchShelfRules.PropCovers(InventoryRules.CreateEmpty(4), 48, 1, k_Wrappers), Is.Empty);
            Assert.That(BenchShelfRules.PropCovers(null, 48, 1, k_Wrappers), Is.Empty);
        }

        [Test]
        public void MorePackaging_NeverFewerProps()
        {
            var shelf = InventoryRules.CreateEmpty(12);
            var last = 0;
            for (var i = 0; i < 12; i++)
            {
                shelf[i] = Wrappers(k_Wrappers[i % 3], 10);
                var shown = BenchShelfRules.PropCovers(shelf, 48, 3, k_Wrappers).Length;
                Assert.That(shown, Is.GreaterThanOrEqualTo(last));
                last = shown;
            }
            Assert.That(last, Is.EqualTo(40));
        }

        [Test]
        public void BenchPacking_NeedsPackagingOnTheShelf_NotInTheBackpack()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            backpack[0] = Raw(k_Eggs, 2);
            backpack[1] = Wrappers(k_TofuBoxes, 5); // in the backpack: no use at the bench
            var shelf = InventoryRules.CreateEmpty(12);

            Assert.That(DisguiseRules.CheckWrap(backpack, 0, k_CoverProducts, k_Wrappers, k_Now, out _, shelf),
                Is.EqualTo(DisguiseRules.WrapCheck.NeedWrappers), "an empty shelf: the bench can't be used");
            Assert.That(DisguiseRules.NextWrappable(backpack, k_CoverProducts, k_Wrappers, k_Now, shelf), Is.EqualTo(-1));
            Assert.That(PackingRules.Validate(backpack, 0, k_Tofu, k_CoverProducts, k_Wrappers, true, 10f, 6f, k_Now, shelf),
                Is.EqualTo(PackResult.NoWrapper));

            shelf[4] = Wrappers(k_OatCartons, 10); // the wrong kind for eggs
            Assert.That(DisguiseRules.NextWrappable(backpack, k_CoverProducts, k_Wrappers, k_Now, shelf), Is.EqualTo(-1));

            shelf[7] = Wrappers(k_TofuBoxes, 3);
            Assert.That(DisguiseRules.NextWrappable(backpack, k_CoverProducts, k_Wrappers, k_Now, shelf), Is.EqualTo(0));
            Assert.That(PackingRules.Validate(backpack, 0, k_Tofu, k_CoverProducts, k_Wrappers, true, 10f, 6f, k_Now, shelf),
                Is.EqualTo(PackResult.Ok));

            // Away from the garage bench (no shelf), the backpack's own wrappers still work as before.
            Assert.That(DisguiseRules.NextWrappable(backpack, k_CoverProducts, k_Wrappers, k_Now), Is.EqualTo(0));
        }

        [Test]
        public void BenchPacking_UsesUpTheShelfsPackaging_AndKeepsTheBackpacks()
        {
            var backpack = InventoryRules.CreateEmpty(6);
            backpack[0] = Raw(k_Eggs, 2);
            backpack[1] = Wrappers(k_TofuBoxes, 5);
            var shelf = InventoryRules.CreateEmpty(12);
            shelf[2] = Wrappers(k_TofuBoxes, 1);

            Assert.That(PackingRules.Apply(backpack, 0, k_Tofu, k_TofuBoxes, 90, false, k_Now, m_Data.Catalog, -1, shelf),
                Is.EqualTo(PackResult.Ok));
            Assert.That(shelf[2].IsEmpty, Is.True, "the shelf's last tofu box went");
            Assert.That(backpack[1].Quantity, Is.EqualTo(5), "the backpack's wrappers are untouched");
            Assert.That(DisguiseRules.CountUnits(backpack, k_Eggs), Is.EqualTo(2), "one raw, one packed");

            // Out of packaging on the shelf: nothing changes.
            var before = (ItemStack[])backpack.Clone();
            Assert.That(PackingRules.Apply(backpack, 0, k_Tofu, k_TofuBoxes, 90, false, k_Now, m_Data.Catalog, -1, shelf),
                Is.EqualTo(PackResult.NoWrapper));
            Assert.That(backpack, Is.EqualTo(before));
        }

        [Test]
        public void BenchPacking_ARuinedUnitKeepsTheShelfsPackaging()
        {
            var backpack = InventoryRules.CreateEmpty(4);
            backpack[0] = Raw(k_Eggs, 2);
            var shelf = InventoryRules.CreateEmpty(2);
            shelf[0] = Wrappers(k_TofuBoxes, 2);
            Assert.That(PackingRules.Apply(backpack, 0, k_Tofu, k_TofuBoxes, 1, true, k_Now, m_Data.Catalog, -1, shelf),
                Is.EqualTo(PackResult.Ruined));
            Assert.That(shelf[0].Quantity, Is.EqualTo(2));
            Assert.That(backpack[0].Quantity, Is.EqualTo(1));
        }

        [Test]
        public void Save_RoundTripsTheShelf_AndAVersion4SaveStartsEmpty()
        {
            var data = new SaveData();
            data.BenchShelf = SaveRules.FromSlots(new[] { Wrappers(k_OatCartons, 7), ItemStack.Empty });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            var slots = SaveRules.ToSlots(loaded.BenchShelf, 2);
            Assert.That(slots[0].Quantity, Is.EqualTo(7));
            Assert.That(slots[0].ProductIndex, Is.EqualTo(k_OatCartons));
            Assert.That(slots[1].IsEmpty, Is.True);

            var old = SaveRules.FromJson("{\"Version\":4,\"Day\":5}");
            Assert.That(old, Is.Not.Null, "a version 4 save still loads");
            Assert.That(SaveRules.ToSlots(old.BenchShelf, 12)[0].IsEmpty, Is.True, "with an empty bench shelf");
        }
    }
}
