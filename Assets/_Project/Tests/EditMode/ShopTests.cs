using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Economy;
using UnityEditor;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.29: one basket, one checkout, all or nothing.</summary>
    public class ShopTests
    {
        EconomyTestData m_Data;
        List<ShopItem> m_Items;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Items = new List<ShopItem>
            {
                new ShopItem { Product = m_Data.Catalog.Get(0), Price = 10, PackSize = 2, IsPackaging = true },
                new ShopItem { Product = m_Data.Catalog.Get(1), Price = 3, Left = 4 },
            };
        }

        [TearDown]
        public void TearDown() => m_Data.Dispose();

        PurchaseResult Checkout(int[] basket, int cash, ItemStack[] slots, out int cost, int usable = -1) =>
            ShopRules.TryCheckout(m_Items, basket, slots, cash, m_Data.Catalog, 0.3, 1f, usable, out cost);

        static int Units(ItemStack[] slots, int product) => slots.Where(s => !s.IsEmpty && s.ProductIndex == product).Sum(s => s.Quantity);

        [Test]
        public void TheWholeBasket_IsBoughtAtOnce()
        {
            var slots = InventoryRules.CreateEmpty(10);
            Assert.That(Checkout(new[] { 2, 3 }, 29, slots, out var cost), Is.EqualTo(PurchaseResult.Ok));
            Assert.That(cost, Is.EqualTo(29));
            Assert.That(Units(slots, 0), Is.EqualTo(4), "two packs of two");
            Assert.That(Units(slots, 1), Is.EqualTo(3));
        }

        [Test]
        public void ABasketTooDear_OrPastTheStock_IsRefused()
        {
            var slots = InventoryRules.CreateEmpty(10);
            Assert.That(Checkout(new[] { 2, 3 }, 28, slots, out var cost), Is.EqualTo(PurchaseResult.NotEnoughMoney));
            Assert.That(cost, Is.Zero);
            Assert.That(Checkout(new[] { 0, 5 }, 1000, slots, out _), Is.EqualTo(PurchaseResult.DailyLimitReached));
            Assert.That(slots.All(s => s.IsEmpty), Is.True);
        }

        [Test]
        public void ABasketThatDoesNotFit_IsRefused()
        {
            Assert.That(Checkout(new[] { 1, 1 }, 1000, InventoryRules.CreateEmpty(1), out var cost), Is.EqualTo(PurchaseResult.BackpackFull));
            Assert.That(cost, Is.Zero);
            Assert.That(Checkout(new[] { 1, 1 }, 1000, InventoryRules.CreateEmpty(10), out _, 1), Is.EqualTo(PurchaseResult.BackpackFull), "locked slots don't count");
        }

        [Test]
        public void NonsenseBaskets_AreRefused()
        {
            foreach (var basket in new[] { null, new int[0], new[] { 1 }, new[] { 0, 0 }, new[] { -1, 1 }, new[] { 3, -5 }, new[] { int.MaxValue, 0 }, new[] { 1, 1, 1 } })
                Assert.That(Checkout(basket, 1000, InventoryRules.CreateEmpty(10), out _), Is.EqualTo(PurchaseResult.InvalidQuantity));
        }

        [Test]
        public void TheStock_LimitsWhatFitsInTheBasket()
        {
            Assert.That(m_Items[0].MaxPacks, Is.EqualTo(ShopRules.MaxPacks), "no daily limit");
            Assert.That(m_Items[1].MaxPacks, Is.EqualTo(4));
            Assert.That(new ShopItem { PackSize = 5, Left = 12 }.MaxPacks, Is.EqualTo(2));
            Assert.That(new ShopItem { PackSize = 5, Left = 4 }.SoldOut, Is.True);
            Assert.That(new ShopItem { Left = 0 }.SoldOut, Is.True);
            Assert.That(new ShopItem().SoldOut, Is.False);
        }

        [Test]
        public void TheCashier_OnlyCountsPackaging()
        {
            Assert.That(ShopRules.PackagingUnits(m_Items, new[] { 3, 4 }), Is.EqualTo(6));
            Assert.That(ShopRules.PackagingUnits(m_Items, new[] { 0, 4 }), Is.Zero);
        }

        [Test]
        public void TheGamesVendors_HaveAShopScreen()
        {
            foreach (var (asset, theme) in new[] { ("GrannyEdda", "farm"), ("Dmitri", "truck") })
            {
                var vendor = AssetDatabase.LoadAssetAtPath<VendorDefinition>($"Assets/_Project/Data/{asset}.asset");
                Assert.That(vendor.Theme, Is.EqualTo(theme));
                Assert.That(vendor.ShopName, Is.Not.Empty);
                Assert.That(vendor.Motto, Is.Not.Empty);
                Assert.That(vendor.Offers.Select(o => o.Product).Distinct().Count(), Is.EqualTo(vendor.Offers.Count), "the basket finds an offer by its product");
            }
        }
    }
}
