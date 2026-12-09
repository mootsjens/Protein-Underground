using System;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Law
{
    /// <summary>Pure rules for the grocery store and the sink (0.1.11).</summary>
    public static class GroceryRules
    {
        /// <summary>Heat for buying <paramref name="units"/> after <paramref name="boughtToday"/> earlier today: only the part past
        /// the free amount counts.</summary>
        public static float BuyHeat(int boughtToday, int units, GrocerySettings s)
        {
            var before = Math.Max(0, boughtToday - s.FreeUnitsPerDay);
            var after = Math.Max(0, boughtToday + Math.Max(0, units) - s.FreeUnitsPerDay);
            return (after - before) * s.HeatPerExtraUnit;
        }

        /// <summary>Whether this purchase is past the free amount (the cashier remarks on it).</summary>
        public static bool Noticed(int boughtToday, int units, GrocerySettings s) => boughtToday + Math.Max(0, units) > s.FreeUnitsPerDay;

        /// <summary>
        /// Pours out up to <paramref name="maxUnits"/> groceries that need it (oat milk, kale smoothies), turning each into its
        /// store-bought packaging (a rinsed carton or bag) in the same slots. <paramref name="groceryProduct"/> and
        /// <paramref name="storeWrapperProduct"/> are by cover index; a cover whose two are the same (silken tofu) is skipped.
        /// Returns the units poured; the slots change only as far as the packaging fits.
        /// </summary>
        public static int Pour(ItemStack[] slots, int[] groceryProduct, int[] storeWrapperProduct, int maxUnits, double now, ProductCatalog catalog,
            int usable = -1)
        {
            var poured = 0;
            for (var c = 0; c < groceryProduct.Length && poured < maxUnits; c++)
            {
                var grocery = groceryProduct[c];
                var wrapper = c < storeWrapperProduct.Length ? storeWrapperProduct[c] : -1;
                if (grocery < 0 || wrapper < 0 || grocery == wrapper)
                    continue;
                for (var i = 0; i < slots.Length && poured < maxUnits; i++)
                {
                    if (slots[i].IsEmpty || slots[i].ProductIndex != grocery)
                        continue;
                    var take = Math.Min(slots[i].Quantity, maxUnits - poured);
                    var work = (ItemStack[])slots.Clone();
                    var rest = work[i];
                    rest.Quantity -= take;
                    work[i] = rest.Quantity > 0 ? rest : ItemStack.Empty;
                    var product = catalog.Get(wrapper);
                    var spoilAt = Spoilage.SpoilTimeForNew(now, product != null ? product.ShelfLifeDays : 1000f, 1f);
                    if (!InventoryRules.TryAdd(work, wrapper, take, spoilAt, now, catalog, 0, usable))
                        return poured;
                    Array.Copy(work, slots, slots.Length);
                    poured += take;
                }
            }
            return poured;
        }

        /// <summary>
        /// The grocery <see cref="Pour"/> would pour out next (the product index), or -1. The sink view shows this one in your hand,
        /// so what you tip over the drain is what the host turns into a rinsed carton.
        /// </summary>
        public static int NextPour(ItemStack[] slots, int[] groceryProduct, int[] storeWrapperProduct)
        {
            for (var c = 0; c < groceryProduct.Length; c++)
            {
                var grocery = groceryProduct[c];
                var wrapper = c < storeWrapperProduct.Length ? storeWrapperProduct[c] : -1;
                if (grocery >= 0 && wrapper >= 0 && grocery != wrapper && DisguiseRules.CountUnits(slots, grocery) > 0)
                    return grocery;
            }
            return -1;
        }

        /// <summary>
        /// How much of a carton flows out this frame when it is tipped <paramref name="tilt"/> (0 upright, 1 upside down) with
        /// <paramref name="left"/> (1 full, 0 empty) inside: a full carton starts pouring at a small tilt, a nearly empty one only
        /// when tipped right over. Tipped all the way it empties in <see cref="GrocerySettings.PourSecondsAtFullTilt"/>.
        /// </summary>
        public static float PourFlow(float tilt, float left, float deltaTime, GrocerySettings s)
        {
            if (left <= 0f || deltaTime <= 0f)
                return 0f;
            var start = s.PourStartTilt + (1f - Clamp01(left)) * s.PourEmptyExtraTilt;
            if (tilt <= start)
                return 0f;
            var rate = Clamp01((tilt - start) / Math.Max(0.01f, 1f - start));
            return Math.Min(left, rate * deltaTime / Math.Max(0.05f, s.PourSecondsAtFullTilt));
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Units of groceries that need pouring out, all kinds together.</summary>
        public static int Pourable(ItemStack[] slots, int[] groceryProduct, int[] storeWrapperProduct)
        {
            var units = 0;
            for (var c = 0; c < groceryProduct.Length; c++)
            {
                var wrapper = c < storeWrapperProduct.Length ? storeWrapperProduct[c] : -1;
                if (groceryProduct[c] >= 0 && wrapper >= 0 && groceryProduct[c] != wrapper)
                    units += DisguiseRules.CountUnits(slots, groceryProduct[c]);
            }
            return units;
        }
    }
}
