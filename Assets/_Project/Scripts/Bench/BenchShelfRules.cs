using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Bench
{
    /// <summary>Pure rules for the garage bench shelf (0.1.10).</summary>
    public static class BenchShelfRules
    {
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
        /// The cover (packaging) of each prop to show, in place order: the shelf's packed stacks in slot order, each
        /// giving its share of props. Raw goods and empty slots show nothing. Length is at most <paramref name="places"/>.
        /// </summary>
        public static int[] PropCovers(ItemStack[] slots, int places, int unitsPerProp)
        {
            var units = new List<int>(); // the cover of each packed unit, in slot order
            if (slots != null)
            {
                foreach (var stack in slots)
                {
                    if (stack.IsEmpty || !stack.IsDisguised)
                        continue;
                    for (var u = 0; u < stack.Quantity; u++)
                        units.Add(stack.CoverIndex);
                }
            }
            var per = Math.Max(1, unitsPerProp);
            var count = PropCount(units.Count, places, per);
            var result = new int[count];
            for (var k = 0; k < count; k++)
                result[k] = units[k * per]; // each prop looks like the first unit it stands for
            return result;
        }

        /// <summary>
        /// The backpack stacks a finished pack sends to the shelf: packed goods of this product in this cover.
        /// </summary>
        public static List<int> FinishedPackSlots(ItemStack[] backpack, int productIndex, int coverIndex)
        {
            var list = new List<int>();
            for (var i = 0; i < backpack.Length; i++)
            {
                var s = backpack[i];
                if (!s.IsEmpty && s.IsDisguised && s.ProductIndex == productIndex && s.CoverIndex == coverIndex)
                    list.Add(i);
            }
            return list;
        }

        /// <summary>
        /// Moves those stacks from the backpack onto the shelf where they fit (same spoil rate, so no rebasing).
        /// Returns the number of stacks moved; a stack that does not fit stays in the backpack.
        /// </summary>
        public static int SendToShelf(ItemStack[] backpack, ItemStack[] shelf, List<int> slots, double now, ProductCatalog catalog)
        {
            var moved = 0;
            foreach (var i in slots)
            {
                if (InventoryRules.TryMove(backpack, i, shelf, now, Spoilage.NormalRate, Spoilage.NormalRate, catalog, shelf.Length))
                    moved++;
            }
            return moved;
        }

        /// <summary>Saves before version 5 had no bench shelf: it starts empty and finished packs go to the backpack.</summary>
        public static void Migrate(int saveVersion, ref bool finishedToShelf)
        {
            if (saveVersion < 5)
                finishedToShelf = false;
        }
    }
}
