using System;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Pure inventory rules on a slot array. The array length is the container's capacity in slots;
    /// a stack uses <see cref="ProductDefinition.SlotSize"/> slots of that capacity.
    /// Every change is all-or-nothing: a call that fails leaves the array untouched.
    /// </summary>
    public static class InventoryRules
    {
        /// <summary>Stacks of the same product merge when their spoil times are this close (in days, ~1 game hour).</summary>
        public const double MergeWindowDays = 1.0 / 24.0;

        public static int UsedCapacity(ItemStack[] slots, ProductCatalog catalog)
        {
            var used = 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty)
                    used += catalog.Get(stack.ProductIndex)?.SlotSize ?? 1;
            }
            return used;
        }

        public static bool CanMerge(in ItemStack a, in ItemStack b, double now)
        {
            if (a.IsEmpty || b.IsEmpty || a.ProductIndex != b.ProductIndex || a.Cover != b.Cover || a.Dust != b.Dust || a.Extra != b.Extra)
                return false;
            var aSpoiled = Spoilage.IsSpoiled(a, now);
            var bSpoiled = Spoilage.IsSpoiled(b, now);
            if (aSpoiled != bSpoiled)
                return false;
            return aSpoiled || Math.Abs(a.SpoilAt - b.SpoilAt) <= MergeWindowDays;
        }

        /// <summary>Adds the whole quantity or nothing. Fills matching stacks first, then empty slots.</summary>
        /// <param name="usable">Only the first this many slots take goods (-1: all). A container holding more than that
        /// (a backpack after its owner lost their gains) takes nothing until it is back under the limit.</param>
        public static bool TryAdd(ItemStack[] slots, int productIndex, int quantity, double spoilAt, double now, ProductCatalog catalog,
            int cover = 0, int usable = -1, int quality = 0, int grade = 0, int dust = 0, int extra = 0)
        {
            var product = catalog.Get(productIndex);
            if (product == null || quantity <= 0)
                return false;
            if (IsOverloaded(slots, usable, catalog))
                return false;
            var limit = usable < 0 ? slots.Length : Math.Min(usable, slots.Length);

            var work = (ItemStack[])slots.Clone();
            var incoming = ItemStack.Create(productIndex, quantity, spoilAt, cover, quality, grade, dust, extra);
            var remaining = quantity;

            for (var i = 0; i < limit && remaining > 0; i++)
            {
                if (!CanMerge(work[i], incoming, now))
                    continue;
                var room = product.MaxStack - work[i].Quantity;
                if (room <= 0)
                    continue;
                var moved = Math.Min(room, remaining);
                // Packed stacks of the same cover merge; their packing quality becomes the average per unit.
                if (incoming.IsDisguised)
                    work[i].Quality = ItemStack.MergeQuality(work[i].Quality, work[i].Quantity, incoming.Quality, moved);
                work[i].Grade = ItemStack.MergeGrade(work[i].Grade, work[i].Quantity, grade, moved);
                work[i].Quantity += moved;
                work[i].SpoilAt = Math.Min(work[i].SpoilAt, spoilAt);
                remaining -= moved;
            }

            var used = UsedCapacity(work, catalog);
            for (var i = 0; i < limit && remaining > 0; i++)
            {
                if (!work[i].IsEmpty || used + product.SlotSize > limit)
                    continue;
                var moved = Math.Min(product.MaxStack, remaining);
                work[i] = ItemStack.Create(productIndex, moved, spoilAt, cover, quality, grade, dust, extra);
                used += product.SlotSize;
                remaining -= moved;
            }

            if (remaining > 0)
                return false;
            Array.Copy(work, slots, slots.Length);
            return true;
        }

        public static bool CanAdd(ItemStack[] slots, int productIndex, int quantity, double spoilAt, double now, ProductCatalog catalog,
            int usable = -1) =>
            TryAdd((ItemStack[])slots.Clone(), productIndex, quantity, spoilAt, now, catalog, 0, usable);

        /// <summary>Holds more than its usable slots allow: goods in a locked slot, or more capacity used than usable.</summary>
        public static bool IsOverloaded(ItemStack[] slots, int usable, ProductCatalog catalog)
        {
            if (usable < 0 || usable >= slots.Length)
                return false;
            for (var i = usable; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty)
                    return true;
            }
            return UsedCapacity(slots, catalog) > usable;
        }

        /// <summary>
        /// Moves the whole stack in <paramref name="fromIndex"/> into another container, rescaling its
        /// spoil time to the target's spoil rate. All or nothing.
        /// </summary>
        public static bool TryMove(ItemStack[] from, int fromIndex, ItemStack[] to, double now,
            float fromRate, float toRate, ProductCatalog catalog, int toUsable = -1)
        {
            if (fromIndex < 0 || fromIndex >= from.Length || from[fromIndex].IsEmpty)
                return false;

            var stack = from[fromIndex];
            var spoilAt = Spoilage.Rebase(stack.SpoilAt, now, fromRate, toRate);
            if (!TryAdd(to, stack.ProductIndex, stack.Quantity, spoilAt, now, catalog, stack.Cover, toUsable, stack.Quality, stack.Grade, stack.Dust, stack.Extra))
                return false;
            from[fromIndex] = ItemStack.Empty;
            return true;
        }

        /// <summary>Throws away a spoiled stack. Fresh stacks cannot be thrown away by accident.</summary>
        public static bool TryDiscardSpoiled(ItemStack[] slots, int index, double now)
        {
            if (index < 0 || index >= slots.Length || !Spoilage.IsSpoiled(slots[index], now))
                return false;
            slots[index] = ItemStack.Empty;
            return true;
        }

        public static ItemStack[] CreateEmpty(int capacity)
        {
            var slots = new ItemStack[capacity];
            for (var i = 0; i < slots.Length; i++)
                slots[i] = ItemStack.Empty;
            return slots;
        }
    }
}
