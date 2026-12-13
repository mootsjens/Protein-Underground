using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.19: customers only text about what's up on Flexlist.</summary>
    public class ListingTests
    {
        [Test]
        public void Listing_AndTakingDown_FlipOneProduct()
        {
            var mask = 0;
            Assert.That(SalesRules.IsListed(mask, 0), Is.False, "a new crew has nothing up");
            mask = SalesRules.WithListed(mask, 2, true);
            Assert.That(SalesRules.IsListed(mask, 2), Is.True);
            Assert.That(SalesRules.IsListed(mask, 1), Is.False);
            mask = SalesRules.WithListed(mask, 2, false);
            Assert.That(mask, Is.Zero);
            Assert.That(SalesRules.IsListed(SalesRules.AllListed, 5), Is.True, "older saves list everything");
            Assert.That(SalesRules.IsListed(mask, -1), Is.False);
        }

        [Test]
        public void Customers_OnlyOrderWhatIsListed()
        {
            var eggs = ScriptableObject.CreateInstance<ProductDefinition>();
            var milk = ScriptableObject.CreateInstance<ProductDefinition>();
            eggs.BaseSellPrice = milk.BaseSellPrice = 10;
            var catalog = ScriptableObject.CreateInstance<ProductCatalog>();
            catalog.Products.Add(eggs);
            catalog.Products.Add(milk);
            var customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            customer.WantedProducts.Add(eggs);
            customer.WantedProducts.Add(milk);
            customer.BudgetPerOrder = 100;
            var s = ScriptableObject.CreateInstance<SalesSettings>();

            var listed = 0;
            System.Predicate<ProductDefinition> onFlexlist = p => SalesRules.IsListed(listed, catalog.IndexOf(p));
            Assert.That(SalesRules.TryCreateOrder(1, 0, customer, catalog, 0, -1, s, 0f, 0f, 0f, 0f, out _, onFlexlist), Is.False,
                "nothing listed, nobody texts");
            listed = SalesRules.WithListed(listed, 0, true);
            for (var roll = 0f; roll <= 1f; roll += 0.25f)
            {
                Assert.That(SalesRules.TryCreateOrder(1, 0, customer, catalog, 0, -1, s, roll, 0f, 0f, 0f, out var order, onFlexlist), Is.True);
                Assert.That(order.ProductIndex, Is.EqualTo(0), "only eggs are listed, so they ask for eggs");
            }

            Object.DestroyImmediate(eggs);
            Object.DestroyImmediate(milk);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(customer);
            Object.DestroyImmediate(s);
        }

        [Test]
        public void TheListingsAreSaved()
        {
            var loaded = SaveRules.FromJson(SaveRules.ToJson(new SaveData { ListedProducts = 3 }));
            Assert.That(loaded.ListedProducts, Is.EqualTo(3));
            Assert.That(SaveData.CurrentVersion, Is.GreaterThanOrEqualTo(11));
        }
    }
}
