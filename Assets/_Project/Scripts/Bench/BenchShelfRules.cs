using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Bench
{
    /// <summary>Pure rules for the garage bench shelf (0.1.10): what it takes and how full it looks.</summary>
    public static class BenchShelfRules
    {
        /// <summary>The shelf takes packaging only: a wrapper product (<paramref name="wrapperProducts"/> by cover index) or
        /// store-bought packaging (<paramref name="storeWrapperProducts"/>: rinsed cartons, silken tofu; 0.1.11), never goods.</summary>
        public static bool IsPackaging(ItemStack stack, int[] wrapperProducts, int[] storeWrapperProducts = null) =>
            !stack.IsEmpty && !stack.IsDisguised && CoverOfWrapper(stack.ProductIndex, wrapperProducts, storeWrapperProducts) >= 0;

        /// <summary>The cover whose packaging (crate wrapper or store-bought) this product is, or -1.</summary>
        public static int CoverOfWrapper(int productIndex, int[] wrapperProducts, int[] storeWrapperProducts = null)
        {
            if (productIndex < 0)
                return -1;
            var cover = wrapperProducts != null ? Array.IndexOf(wrapperProducts, productIndex) : -1;
            if (cover < 0 && storeWrapperProducts != null)
                cover = Array.IndexOf(storeWrapperProducts, productIndex);
            return cover;
        }

        /// <summary>How many props the shelves show for this many units: one per <paramref name="unitsPerProp"/>
        /// (a part-filled prop counts), never more than there are places.</summary>
        public static int PropCount(int units, int places, int unitsPerProp)
        {
            if (units <= 0 || places <= 0)
                return 0;
            var per = Math.Max(1, unitsPerProp);
            return Math.Min(places, (units + per - 1) / per);
        }

        /// <summary>
        /// The cover (packaging kind) of each prop to show, in place order: the shelf's empty packaging in slot order,
        /// each stack giving its share of props. Anything else and empty slots show nothing. Length is at most
        /// <paramref name="places"/>.
        /// </summary>
        public static int[] PropCovers(ItemStack[] slots, int places, int unitsPerProp, int[] wrapperProducts, int[] storeWrapperProducts = null)
        {
            var units = new List<int>(); // the cover of each unit of packaging, in slot order
            if (slots != null)
            {
                foreach (var stack in slots)
                {
                    if (!IsPackaging(stack, wrapperProducts, storeWrapperProducts))
                        continue;
                    var cover = CoverOfWrapper(stack.ProductIndex, wrapperProducts, storeWrapperProducts);
                    for (var u = 0; u < stack.Quantity; u++)
                        units.Add(cover);
                }
            }
            var per = Math.Max(1, unitsPerProp);
            var count = PropCount(units.Count, places, per);
            var result = new int[count];
            for (var k = 0; k < count; k++)
                result[k] = units[k * per]; // each prop looks like the first unit it stands for
            return result;
        }
    }
}
