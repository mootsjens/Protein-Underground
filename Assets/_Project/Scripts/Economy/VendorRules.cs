using System;

namespace ProteinUnderground.Economy
{
    public enum PurchaseResult
    {
        Ok,
        InvalidProduct,
        InvalidQuantity,
        NotEnoughMoney,
        DailyLimitReached,
        BackpackFull,
        TooFarAway,
    }

    /// <summary>Everything the host needs to decide a purchase, gathered in one place.</summary>
    public struct PurchaseRequest
    {
        public VendorOffer Offer;
        public int ProductIndex;
        public int Quantity;
        public int Cash;
        public int BoughtToday;
        public int Trust;
        public double Now;
        public float BackpackSpoilRate;
    }

    /// <summary>Pure buying rules. The host runs these; clients only send requests.</summary>
    public static class VendorRules
    {
        public static int DailyLimit(VendorOffer offer, int trust)
        {
            if (offer == null)
                return 0;
            var limit = offer.BaseDailyLimit + (int)Math.Floor(offer.DailyLimitPerTrust * Math.Max(0, trust));
            return Math.Min(limit, offer.MaxDailyLimit);
        }

        public static int Cost(VendorOffer offer, int quantity) =>
            offer?.Product == null ? 0 : offer.Product.BuyPrice * quantity;

        public static int TrustAfterPurchase(VendorDefinition vendor, int trust) =>
            Math.Min(vendor.MaxTrust, trust + vendor.TrustPerPurchase);

        /// <summary>Checks a purchase without changing anything.</summary>
        public static PurchaseResult Validate(in PurchaseRequest request, ItemStack[] backpack, ProductCatalog catalog)
        {
            var offer = request.Offer;
            if (offer?.Product == null || catalog.Get(request.ProductIndex) != offer.Product)
                return PurchaseResult.InvalidProduct;
            if (request.Quantity <= 0)
                return PurchaseResult.InvalidQuantity;
            if (request.BoughtToday + request.Quantity > DailyLimit(offer, request.Trust))
                return PurchaseResult.DailyLimitReached;
            if (Cost(offer, request.Quantity) > request.Cash)
                return PurchaseResult.NotEnoughMoney;

            var spoilAt = Spoilage.SpoilTimeForNew(request.Now, offer.Product.ShelfLifeDays, request.BackpackSpoilRate);
            if (!InventoryRules.CanAdd(backpack, request.ProductIndex, request.Quantity, spoilAt, request.Now, catalog))
                return PurchaseResult.BackpackFull;
            return PurchaseResult.Ok;
        }

        /// <summary>Validates and, when allowed, puts the goods in the backpack. Returns the cost charged.</summary>
        public static PurchaseResult TryBuy(in PurchaseRequest request, ItemStack[] backpack, ProductCatalog catalog, out int cost)
        {
            cost = 0;
            var result = Validate(request, backpack, catalog);
            if (result != PurchaseResult.Ok)
                return result;

            var spoilAt = Spoilage.SpoilTimeForNew(request.Now, request.Offer.Product.ShelfLifeDays, request.BackpackSpoilRate);
            InventoryRules.TryAdd(backpack, request.ProductIndex, request.Quantity, spoilAt, request.Now, catalog);
            cost = Cost(request.Offer, request.Quantity);
            return PurchaseResult.Ok;
        }
    }
}
