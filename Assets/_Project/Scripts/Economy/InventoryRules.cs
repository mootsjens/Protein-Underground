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
            if (a.IsEmpty || b.IsEmpty || a.ProductIndex != b.ProductIndex || a.Cover != b.Cover)
                return false;
            var aSpoiled = Spoilage.IsSpoiled(a, now);
            var bSpoiled = Spoilage.IsSpoiled(b, now);
            if (aSpoiled != bSpoiled)
                return false;
            return aSpoiled || Math.Abs(a.SpoilAt - b.SpoilAt) <= MergeWindowDays;
        }

        /// <summary>Adds the whole quantity or nothing. Fills matching stacks first, then empty slots.</summary>
        public static bool TryAdd(ItemStack[] slots, int productIndex, int quantity, double spoilAt, double now, ProductCatalog catalog,
            int cover = 0)
        {
            var product = catalog.Get(productIndex);
            if (product == null || quantity <= 0)
                return false;

            var work = (ItemStack[])slots.Clone();
            var incoming = ItemStack.Create(productIndex, quantity, spoilAt, cover);
            var remaining = quantity;

            for (var i = 0; i < work.Length && remaining > 0; i++)
            {
                if (!CanMerge(work[i], incoming, now))
                    continue;
                var room = product.MaxStack - work[i].Quantity;
                if (room <= 0)
                    continue;
                var moved = Math.Min(room, remaining);
                work[i].Quantity += moved;
                work[i].SpoilAt = Math.Min(work[i].SpoilAt, spoilAt);
                remaining -= moved;
            }

            var used = UsedCapacity(work, catalog);
            for (var i = 0; i < work.Length && remaining > 0; i++)
            {
                if (!work[i].IsEmpty || used + product.SlotSize > work.Length)
                    continue;
                var moved = Math.Min(product.MaxStack, remaining);
                work[i] = ItemStack.Create(productIndex, moved, spoilAt, cover);
                used += product.SlotSize;
                remaining -= moved;
            }

            if (remaining > 0)
                return false;
            Array.Copy(work, slots, slots.Length);
            return true;
        }

        public static bool CanAdd(ItemStack[] slots, int productIndex, int quantity, double spoilAt, double now, ProductCatalog catalog) =>
            TryAdd((ItemStack[])slots.Clone(), productIndex, quantity, spoilAt, now, catalog);

        /// <summary>
        /// Moves the whole stack in <paramref name="fromIndex"/> into another container, rescaling its
        /// spoil time to the target's spoil rate. All or nothing.
        /// </summary>
        public static bool TryMove(ItemStack[] from, int fromIndex, ItemStack[] to, double now,
            float fromRate, float toRate, ProductCatalog catalog)
        {
            if (fromIndex < 0 || fromIndex >= from.Length || from[fromIndex].IsEmpty)
                return false;

            var stack = from[fromIndex];
            var spoilAt = Spoilage.Rebase(stack.SpoilAt, now, fromRate, toRate);
            if (!TryAdd(to, stack.ProductIndex, stack.Quantity, spoilAt, now, catalog, stack.Cover))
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
