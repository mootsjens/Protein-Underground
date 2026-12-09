using NUnit.Framework;
using ProteinUnderground.Bench;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>
    /// 0.1.11: groceries from the Green Leaf Co-op. Bulk buying costs heat, the sink pours drinks out into rinsed cartons, and
    /// store-bought packaging is packed first and fools officers better. Crate wrappers still work.
    /// </summary>
    public class GroceryTests
    {
        const double k_Now = 1.4;
        // Products: 0 eggs, 1 milk, 2 empty tofu boxes, 3 silken tofu, 4 oat milk, 5 rinsed oat cartons.
        const int k_Eggs = 0, k_Milk = 1, k_TofuBoxes = 2, k_SilkenTofu = 3, k_OatMilk = 4, k_RinsedCartons = 5;
        // Covers: 0 tofu box (eggs), 1 oat-milk carton (milk).
        const int k_Tofu = 0, k_Carton = 1;
        static readonly int[] k_CoverProducts = { k_Eggs, k_Milk };
        static readonly int[] k_Wrappers = { k_TofuBoxes, -1 };
        static readonly int[] k_Groceries = { k_SilkenTofu, k_OatMilk };
        static readonly int[] k_StoreWrappers = { k_SilkenTofu, k_RinsedCartons };

        ProductCatalog m_Catalog;
        GrocerySettings m_Settings;
        PackingSettings m_Packing;

        [SetUp]
        public void SetUp()
        {
            m_Catalog = ScriptableObject.CreateInstance<ProductCatalog>();
            for (var i = 0; i < 6; i++)
            {
                var p = ScriptableObject.CreateInstance<ProductDefinition>();
                p.MaxStack = i <= k_Milk ? 4 : 10;
                p.ShelfLifeDays = i <= k_Milk ? 3f : 10000f;
                p.IsContraband = i <= k_Milk;
                m_Catalog.Products.Add(p);
            }
            m_Settings = ScriptableObject.CreateInstance<GrocerySettings>();
            m_Settings.FreeUnitsPerDay = 20;
            m_Settings.HeatPerExtraUnit = 0.8f;
            m_Packing = ScriptableObject.CreateInstance<PackingSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var p in m_Catalog.Products)
                Object.DestroyImmediate(p);
            Object.DestroyImmediate(m_Catalog);
            Object.DestroyImmediate(m_Settings);
            Object.DestroyImmediate(m_Packing);
        }

        static ItemStack Stack(int product, int quantity) => ItemStack.Create(product, quantity, k_Now + 999);
        static ItemStack Raw(int product, int quantity) => ItemStack.Create(product, quantity, k_Now + 2);

        [Test]
        public void BulkBuying_OnlyPastTheFreeAmount_CostsHeat()
        {
            Assert.That(GroceryRules.BuyHeat(0, 10, m_Settings), Is.EqualTo(0f));
            Assert.That(GroceryRules.Noticed(10, 10, m_Settings), Is.False, "exactly the free amount");
            Assert.That(GroceryRules.BuyHeat(15, 10, m_Settings), Is.EqualTo(5 * 0.8f).Within(1e-4), "half of it past the line");
            Assert.That(GroceryRules.BuyHeat(30, 5, m_Settings), Is.EqualTo(5 * 0.8f).Within(1e-4));
            Assert.That(GroceryRules.Noticed(15, 10, m_Settings), Is.True);
        }

        [Test]
        public void TheSink_PoursOutDrinks_IntoRinsedCartons_AFewAtATime_AndLeavesTheTofu()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Stack(k_OatMilk, 7);
            slots[1] = Stack(k_SilkenTofu, 5);
            Assert.That(GroceryRules.Pourable(slots, k_Groceries, k_StoreWrappers), Is.EqualTo(7), "tofu needs no pouring");

            Assert.That(GroceryRules.Pour(slots, k_Groceries, k_StoreWrappers, 5, k_Now, m_Catalog), Is.EqualTo(5));
            Assert.That(DisguiseRules.CountUnits(slots, k_OatMilk), Is.EqualTo(2));
            Assert.That(DisguiseRules.CountUnits(slots, k_RinsedCartons), Is.EqualTo(5));
            Assert.That(DisguiseRules.CountUnits(slots, k_SilkenTofu), Is.EqualTo(5), "the tofu is untouched");

            Assert.That(GroceryRules.Pour(slots, k_Groceries, k_StoreWrappers, 5, k_Now, m_Catalog), Is.EqualTo(2));
            Assert.That(DisguiseRules.CountUnits(slots, k_RinsedCartons), Is.EqualTo(7));
            Assert.That(GroceryRules.Pour(slots, k_Groceries, k_StoreWrappers, 5, k_Now, m_Catalog), Is.EqualTo(0), "nothing left to pour");
        }

        [Test]
        public void PouringByHand_ShowsTheCartonTheHostPoursNext()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Stack(k_SilkenTofu, 5);
            Assert.That(GroceryRules.NextPour(slots, k_Groceries, k_StoreWrappers), Is.EqualTo(-1), "tofu is never poured");
            slots[2] = Stack(k_OatMilk, 2);
            Assert.That(GroceryRules.NextPour(slots, k_Groceries, k_StoreWrappers), Is.EqualTo(k_OatMilk));
            Assert.That(GroceryRules.Pour(slots, k_Groceries, k_StoreWrappers, 1, k_Now, m_Catalog), Is.EqualTo(1), "one carton per pour");
            Assert.That(GroceryRules.NextPour(slots, k_Groceries, k_StoreWrappers), Is.EqualTo(k_OatMilk));
            Assert.That(GroceryRules.Pour(slots, k_Groceries, k_StoreWrappers, 1, k_Now, m_Catalog), Is.EqualTo(1));
            Assert.That(GroceryRules.NextPour(slots, k_Groceries, k_StoreWrappers), Is.EqualTo(-1));
        }

        [Test]
        public void PouringByHand_FullCartonsPourEarly_TheLastDropsNeedAFullTip()
        {
            m_Settings.PourSecondsAtFullTilt = 1.6f;
            m_Settings.PourStartTilt = 0.25f;
            m_Settings.PourEmptyExtraTilt = 0.4f;
            Assert.That(GroceryRules.PourFlow(0.2f, 1f, 0.1f, m_Settings), Is.EqualTo(0f), "barely tipped: nothing comes out");
            Assert.That(GroceryRules.PourFlow(0.4f, 1f, 0.1f, m_Settings), Is.GreaterThan(0f), "a full one pours at a small tilt");
            Assert.That(GroceryRules.PourFlow(0.4f, 0.1f, 0.1f, m_Settings), Is.EqualTo(0f), "a nearly empty one doesn't");
            Assert.That(GroceryRules.PourFlow(1f, 0.1f, 0.1f, m_Settings), Is.GreaterThan(0f), "tipped right over it does");
            Assert.That(GroceryRules.PourFlow(1f, 0.05f, 1f, m_Settings), Is.EqualTo(0.05f).Within(1e-5), "never more than is left");

            // Tipped right over the whole time, a full carton empties in about PourSecondsAtFullTilt.
            var left = 1f;
            var seconds = 0f;
            while (left > 0f && seconds < 10f)
            {
                left -= GroceryRules.PourFlow(1f, left, 0.02f, m_Settings);
                seconds += 0.02f;
            }
            Assert.That(seconds, Is.EqualTo(1.6f).Within(0.05f));
            Assert.That(GroceryRules.PourFlow(1f, 1f, 0f, m_Settings), Is.EqualTo(0f));
        }

        [Test]
        public void TheSink_StopsWhenTheCartonsDoNotFit()
        {
            var slots = InventoryRules.CreateEmpty(2);
            slots[0] = Stack(k_OatMilk, 10);
            slots[1] = Stack(k_SilkenTofu, 10);
            // The whole stack turns into cartons in its own slot.
            Assert.That(GroceryRules.Pour(slots, k_Groceries, k_StoreWrappers, 10, k_Now, m_Catalog), Is.EqualTo(10));
            Assert.That(slots[0].ProductIndex, Is.EqualTo(k_RinsedCartons));

            var full = InventoryRules.CreateEmpty(2);
            full[0] = Stack(k_OatMilk, 6);
            full[1] = Stack(k_RinsedCartons, 10);
            var before = (ItemStack[])full.Clone();
            Assert.That(GroceryRules.Pour(full, k_Groceries, k_StoreWrappers, 3, k_Now, m_Catalog), Is.EqualTo(0), "part of a stack: no slot to put it in");
            Assert.That(full, Is.EqualTo(before));
        }

        [Test]
        public void StorePackaging_Counts_IsUsedFirst_AndAddsTheBonus()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = Raw(k_Eggs, 2);
            slots[1] = Stack(k_TofuBoxes, 3);
            slots[2] = Stack(k_SilkenTofu, 1);
            Assert.That(DisguiseRules.UsesStorePackaging(slots, k_Tofu, k_StoreWrappers), Is.True);

            Assert.That(PackingRules.Apply(slots, 0, k_Tofu, k_TofuBoxes, 70, false, k_Now, m_Catalog, -1, null, k_SilkenTofu, 20),
                Is.EqualTo(PackResult.Ok));
            Assert.That(DisguiseRules.CountUnits(slots, k_SilkenTofu), Is.EqualTo(0), "the silken tofu went first");
            Assert.That(DisguiseRules.CountUnits(slots, k_TofuBoxes), Is.EqualTo(3), "the crate boxes are kept");
            var packed = System.Array.Find(slots, s => s.IsDisguised);
            Assert.That(packed.Quality, Is.EqualTo(90), "70 + 20 for real tofu on top");

            // Out of tofu: the crate box is used, with no bonus.
            Assert.That(DisguiseRules.UsesStorePackaging(slots, k_Tofu, k_StoreWrappers), Is.False);
            Assert.That(PackingRules.Apply(slots, 0, k_Tofu, k_TofuBoxes, 70, false, k_Now, m_Catalog, -1, null, k_SilkenTofu, 20),
                Is.EqualTo(PackResult.Ok));
            Assert.That(DisguiseRules.CountUnits(slots, k_TofuBoxes), Is.EqualTo(2));
            Assert.That(System.Array.Find(slots, s => s.IsDisguised).Quality, Is.EqualTo(80), "merged: (90 + 70) / 2");
        }

        [Test]
        public void OnlyStorePackaging_IsEnoughToPack_AndTheBonusNeverPassesAHundred()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Raw(k_Milk, 1);
            slots[1] = Stack(k_RinsedCartons, 1);
            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out var cover, null, k_StoreWrappers),
                Is.EqualTo(DisguiseRules.WrapCheck.Ok));
            Assert.That(cover, Is.EqualTo(k_Carton));
            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out _), Is.Not.EqualTo(DisguiseRules.WrapCheck.Ok),
                "without the store packaging list it is not counted");
            Assert.That(PackingRules.Validate(slots, 0, k_Carton, k_CoverProducts, k_Wrappers, true, 10f, 3f, k_Now, null, k_StoreWrappers),
                Is.EqualTo(PackResult.Ok));
            Assert.That(PackingRules.Apply(slots, 0, k_Carton, -1, 95, false, k_Now, m_Catalog, -1, null, k_RinsedCartons, 20),
                Is.EqualTo(PackResult.Ok));
            Assert.That(System.Array.Find(slots, s => s.IsDisguised).Quality, Is.EqualTo(100));
        }

        [Test]
        public void TheBenchShelf_TakesStorePackaging_ButNotUnpouredDrinks()
        {
            Assert.That(BenchShelfRules.IsPackaging(Stack(k_SilkenTofu, 5), k_Wrappers, k_StoreWrappers), Is.True);
            Assert.That(BenchShelfRules.IsPackaging(Stack(k_RinsedCartons, 5), k_Wrappers, k_StoreWrappers), Is.True);
            Assert.That(BenchShelfRules.IsPackaging(Stack(k_OatMilk, 5), k_Wrappers, k_StoreWrappers), Is.False, "pour it out first");
            Assert.That(BenchShelfRules.IsPackaging(Stack(k_TofuBoxes, 5), k_Wrappers, k_StoreWrappers), Is.True, "crate wrappers still go");
            var shelf = new[] { Stack(k_SilkenTofu, 2), Stack(k_RinsedCartons, 1) };
            Assert.That(BenchShelfRules.PropCovers(shelf, 10, 1, k_Wrappers, k_StoreWrappers), Is.EqualTo(new[] { k_Tofu, k_Tofu, k_Carton }));
        }

        [Test]
        public void OlderSaves_TurnCrateWrappersIntoStorePackaging_AndLeavePackedGoodsAlone()
        {
            var data = new Days.SaveData();
            data.Fridge.Add(new Days.StackSave { Product = k_TofuBoxes, Quantity = 4 });
            data.Fridge.Add(new Days.StackSave { Product = k_Eggs, Quantity = 2, Cover = k_Tofu + 1, Quality = 80 });
            data.BenchShelf.Add(new Days.StackSave { Product = k_TofuBoxes, Quantity = 6 });
            data.BenchShelf.Add(new Days.StackSave());
            data.Players.Add(new Days.PlayerSave { Backpack = { new Days.StackSave { Product = k_TofuBoxes, Quantity = 1 }, null } });

            Assert.That(Days.SaveRules.ReplaceProducts(data, new[] { k_TofuBoxes, -1 }, new[] { k_SilkenTofu, k_RinsedCartons }), Is.EqualTo(11));
            Assert.That(data.Fridge[0].Product, Is.EqualTo(k_SilkenTofu));
            Assert.That(data.Fridge[0].Quantity, Is.EqualTo(4), "unit for unit");
            Assert.That(data.Fridge[1].Product, Is.EqualTo(k_Eggs), "packed eggs stay eggs");
            Assert.That(data.BenchShelf[0].Product, Is.EqualTo(k_SilkenTofu));
            Assert.That(data.BenchShelf[1].Product, Is.EqualTo(-1));
            Assert.That(data.Players[0].Backpack[0].Product, Is.EqualTo(k_SilkenTofu));
        }

        [Test]
        public void WithoutCrateWrappers_OnlyStorePackagingPacks()
        {
            var none = new[] { -1, -1 };
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Raw(k_Eggs, 1);
            slots[1] = Stack(k_TofuBoxes, 3); // an old crate box: no longer packaging
            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, none, k_Now, out _, null, k_StoreWrappers),
                Is.EqualTo(DisguiseRules.WrapCheck.NeedWrappers));
            Assert.That(BenchShelfRules.IsPackaging(Stack(k_TofuBoxes, 3), none, k_StoreWrappers), Is.False);
            slots[2] = Stack(k_SilkenTofu, 1);
            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, none, k_Now, out _, null, k_StoreWrappers),
                Is.EqualTo(DisguiseRules.WrapCheck.Ok));
            Assert.That(PackingRules.Apply(slots, 0, k_Tofu, -1, 70, false, k_Now, m_Catalog, -1, null, k_SilkenTofu, 20), Is.EqualTo(PackResult.Ok));
            Assert.That(DisguiseRules.CountUnits(slots, k_TofuBoxes), Is.EqualTo(3), "the crate boxes were not used");
        }

        [Test]
        public void ScoopingThroughTheTofu_CostsPoints()
        {
            var clean = PackingRules.EggScore(new EggPack(), m_Packing);
            var torn = PackingRules.EggScore(new EggPack { TornCups = 3 }, m_Packing);
            Assert.That(clean - torn, Is.EqualTo(Mathf.RoundToInt(3 * m_Packing.TornCupPenalty)));
        }
    }
}
