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
        /// <summary>The vendor does not deal with the crew yet (their rank is too low).</summary>
        Locked,
        /// <summary>A legal shopkeeper won't take this player's cash: their heat is too high (the Cashless Wellness Act).</summary>
        CashRefused,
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
        /// <summary>Price multiplier from decrees (0 counts as 1).</summary>
        public float PriceMultiplier;
        /// <summary>Change to the daily limit from decrees.</summary>
        public int DailyLimitChange;
        /// <summary>Slots of the backpack that take goods (0: all).</summary>
        public int BackpackUsable;
    }

    /// <summary>Pure buying rules. The host runs these; clients only send requests.</summary>
    public static class VendorRules
    {
        public static int DailyLimit(VendorOffer offer, int trust, int change = 0)
        {
            if (offer == null)
                return 0;
            var limit = offer.BaseDailyLimit + (int)Math.Floor(offer.DailyLimitPerTrust * Math.Max(0, trust));
            return Math.Max(0, Math.Min(limit, offer.MaxDailyLimit) + change);
        }

        /// <summary>Price of one unit with a decree multiplier (rounded up; 0 counts as 1).</summary>
        public static int UnitPrice(VendorOffer offer, float multiplier = 1f)
        {
            if (offer?.Product == null)
                return 0;
            if (multiplier <= 0f)
                multiplier = 1f;
            return Math.Max(0, (int)Math.Ceiling(offer.Product.BuyPrice * multiplier - 1e-4));
        }

        public static int Cost(VendorOffer offer, int quantity, float multiplier = 1f) => UnitPrice(offer, multiplier) * quantity;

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
            if (request.BoughtToday + request.Quantity > DailyLimit(offer, request.Trust, request.DailyLimitChange))
                return PurchaseResult.DailyLimitReached;
            if (Cost(offer, request.Quantity, request.PriceMultiplier) > request.Cash)
                return PurchaseResult.NotEnoughMoney;

            var spoilAt = Spoilage.SpoilTimeForNew(request.Now, offer.Product.ShelfLifeDays, request.BackpackSpoilRate);
            if (!InventoryRules.CanAdd(backpack, request.ProductIndex, request.Quantity, spoilAt, request.Now, catalog, Usable(request)))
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
            InventoryRules.TryAdd(backpack, request.ProductIndex, request.Quantity, spoilAt, request.Now, catalog, 0, Usable(request));
            cost = Cost(request.Offer, request.Quantity, request.PriceMultiplier);
            return PurchaseResult.Ok;
        }

        static int Usable(in PurchaseRequest request) => request.BackpackUsable > 0 ? request.BackpackUsable : -1;
    }
}
