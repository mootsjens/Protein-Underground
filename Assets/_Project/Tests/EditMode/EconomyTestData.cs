using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>In-memory products, catalog and vendor matching the milestone 3 tuning.</summary>
    public sealed class EconomyTestData : System.IDisposable
    {
        public const int EggsIndex = 0;
        public const int MilkIndex = 1;

        public readonly ProductDefinition Eggs;
        public readonly ProductDefinition Milk;
        public readonly ProductCatalog Catalog;
        public readonly VendorDefinition Edda;

        public EconomyTestData()
        {
            Eggs = ScriptableObject.CreateInstance<ProductDefinition>();
            Eggs.DisplayName = "Eggs";
            Eggs.BuyPrice = 4;
            Eggs.BaseSellPrice = 15;
            Eggs.ShelfLifeDays = 5f;
            Eggs.SlotSize = 1;
            Eggs.MaxStack = 4;

            Milk = ScriptableObject.CreateInstance<ProductDefinition>();
            Milk.DisplayName = "Milk";
            Milk.BuyPrice = 3;
            Milk.BaseSellPrice = 12;
            Milk.ShelfLifeDays = 3f;
            Milk.SlotSize = 1;
            Milk.MaxStack = 4;

            Catalog = ScriptableObject.CreateInstance<ProductCatalog>();
            Catalog.Products.Add(Eggs);
            Catalog.Products.Add(Milk);

            Edda = ScriptableObject.CreateInstance<VendorDefinition>();
            Edda.Offers.Add(new VendorOffer { Product = Eggs, BaseDailyLimit = 2, DailyLimitPerTrust = 0.5f, MaxDailyLimit = 12 });
            Edda.Offers.Add(new VendorOffer { Product = Milk, BaseDailyLimit = 4, DailyLimitPerTrust = 1f, MaxDailyLimit = 16 });
            Edda.TrustPerPurchase = 1;
            Edda.MaxTrust = 20;
        }

        public PurchaseRequest Request(int offerIndex, int quantity, int cash, int boughtToday = 0, int trust = 0, double now = 0.3)
        {
            var offer = Edda.Offers[offerIndex];
            return new PurchaseRequest
            {
                Offer = offer,
                ProductIndex = Catalog.IndexOf(offer.Product),
                Quantity = quantity,
                Cash = cash,
                BoughtToday = boughtToday,
                Trust = trust,
                Now = now,
                BackpackSpoilRate = Spoilage.NormalRate,
            };
        }

        public void Dispose()
        {
            Object.DestroyImmediate(Eggs);
            Object.DestroyImmediate(Milk);
            Object.DestroyImmediate(Catalog);
            Object.DestroyImmediate(Edda);
        }
    }
}
