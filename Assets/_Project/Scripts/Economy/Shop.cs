using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>One thing on a shopkeeper's list (0.1.29).</summary>
    public class ShopItem
    {
        public ProductDefinition Product;
        /// <summary>Heading it stands under.</summary>
        public string Section = string.Empty;
        /// <summary>What it's good for, in a sentence or two.</summary>
        public string Line = string.Empty;
        /// <summary>Units per pack: the basket counts packs.</summary>
        public int PackSize = 1;
        /// <summary>Price of one pack right now.</summary>
        public int Price;
        /// <summary>A decree made it dearer.</summary>
        public bool Raised;
        /// <summary>Units left today, or -1 when there's no limit.</summary>
        public int Left = -1;
        /// <summary>Groceries to pack with: the co-op's cashier counts these.</summary>
        public bool IsPackaging;

        public bool SoldOut => Left >= 0 && Left < PackSize;
        /// <summary>The most packs that can go in one basket.</summary>
        public int MaxPacks => Left < 0 ? ShopRules.MaxPacks : Math.Min(ShopRules.MaxPacks, Left / Math.Max(1, PackSize));
    }

    /// <summary>A shopkeeper the shop screen can show: Cashier Fern, Granny Edda, Dmitri (0.1.29).</summary>
    public interface IShop
    {
        string ShopName { get; }
        string Motto { get; }
        string Keeper { get; }
        /// <summary>The screen's look: "coop", "farm" or "truck".</summary>
        string Theme { get; }
        /// <summary>A short status, such as the trust so far.</summary>
        string Badge { get; }
        /// <summary>Why they won't sell to the crew yet, or null.</summary>
        string Locked { get; }
        /// <summary>False when the shop is gone (the game ended).</summary>
        bool IsOpen { get; }
        Vector3 Position { get; }

        string Greeting();
        /// <summary>The list as it is now. The order never changes: the basket refers to it by position.</summary>
        List<ShopItem> Items();
        /// <summary>Something to think about before paying for this basket, or null.</summary>
        string Warning(List<ShopItem> items, int[] basket);
        /// <summary>The screen opened: ask the host for anything it needs.</summary>
        void OnOpened();
        /// <summary>Asks the host for this basket (packs per item): all of it or nothing.</summary>
        void RequestCheckout(int[] basket);
        /// <summary>The host's answer for the local player, with what the keeper says about it.</summary>
        event Action<PurchaseResult, string> Answered;
    }

    public static class Shops
    {
        /// <summary>The local player talks to a shopkeeper.</summary>
        public static event Action<IShop> OpenRequested;

        public static void Open(IShop shop) => OpenRequested?.Invoke(shop);
    }

    /// <summary>Pure rules for a basket. The host decides with these, and the screen previews with the same ones.</summary>
    public static class ShopRules
    {
        /// <summary>Most packs of one thing in a basket.</summary>
        public const int MaxPacks = 20;

        /// <summary>Whether a basket (from a client) fits this list and has anything in it.</summary>
        public static bool IsValid(List<ShopItem> items, int[] basket)
        {
            if (items == null || basket == null || basket.Length != items.Count)
                return false;
            var any = false;
            foreach (var packs in basket)
            {
                if (packs < 0 || packs > MaxPacks)
                    return false;
                any |= packs > 0;
            }
            return any;
        }

        public static int Total(List<ShopItem> items, int[] basket)
        {
            var total = 0;
            for (var i = 0; i < items.Count && i < basket.Length; i++)
                total += items[i].Price * basket[i];
            return total;
        }

        /// <summary>Units of groceries the co-op's cashier counts in this basket.</summary>
        public static int PackagingUnits(List<ShopItem> items, int[] basket)
        {
            var units = 0;
            for (var i = 0; i < items.Count && i < basket.Length; i++)
                if (items[i].IsPackaging)
                    units += items[i].PackSize * basket[i];
            return units;
        }

        /// <summary>
        /// Puts the whole basket in the backpack. On anything but Ok nothing was bought; <paramref name="backpack"/> may be half
        /// filled by then, so hand it a copy.
        /// </summary>
        public static PurchaseResult TryCheckout(List<ShopItem> items, int[] basket, ItemStack[] backpack, int cash, ProductCatalog catalog, double now,
            float spoilRate, int usable, out int cost)
        {
            cost = 0;
            if (!IsValid(items, basket))
                return PurchaseResult.InvalidQuantity;
            for (var i = 0; i < basket.Length; i++)
                if (items[i].Left >= 0 && basket[i] * items[i].PackSize > items[i].Left)
                    return PurchaseResult.DailyLimitReached;
            var total = Total(items, basket);
            if (total > cash)
                return PurchaseResult.NotEnoughMoney;
            for (var i = 0; i < basket.Length; i++)
            {
                if (basket[i] == 0)
                    continue;
                var product = items[i].Product;
                var index = catalog.IndexOf(product);
                if (index < 0)
                    return PurchaseResult.InvalidProduct;
                if (!InventoryRules.TryAdd(backpack, index, basket[i] * items[i].PackSize, Spoilage.SpoilTimeForNew(now, product.ShelfLifeDays, spoilRate),
                        now, catalog, 0, usable))
                    return PurchaseResult.BackpackFull;
            }
            cost = total;
            return PurchaseResult.Ok;
        }
    }
}
