using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>One thing a buyer is waiting for in a handover: so many units of a product.</summary>
    public struct HandoverNeed
    {
        public int ProductIndex;
        public int Quantity;

        public HandoverNeed(int productIndex, int quantity)
        {
            ProductIndex = productIndex;
            Quantity = quantity;
        }
    }

    public enum GiveResult : byte
    {
        Given,
        /// <summary>Not something they're getting in this sale.</summary>
        NotWanted,
        /// <summary>They already have all of that they're getting.</summary>
        Enough,
        /// <summary>Nothing (fresh) left in that slot to give.</summary>
        Empty,
    }

    /// <summary>
    /// Handing goods over, pure: the player drags units from their bag into the buyer's until the buyer has what was agreed.
    /// Nothing leaves the bag until the host settles the sale; this only counts what has been put across, per bag slot.
    /// </summary>
    public sealed class HandoverRules
    {
        readonly List<HandoverNeed> m_Needs;
        readonly int[] m_Given;

        public HandoverRules(IEnumerable<HandoverNeed> needs, int slots)
        {
            m_Needs = new List<HandoverNeed>();
            foreach (var need in needs)
            {
                if (need.Quantity <= 0)
                    continue;
                var i = m_Needs.FindIndex(n => n.ProductIndex == need.ProductIndex);
                if (i >= 0)
                    m_Needs[i] = new HandoverNeed(need.ProductIndex, m_Needs[i].Quantity + need.Quantity);
                else
                    m_Needs.Add(need);
            }
            m_Given = new int[Math.Max(0, slots)];
        }

        public IReadOnlyList<HandoverNeed> Needs => m_Needs;

        /// <summary>Units put across from this bag slot so far.</summary>
        public int GivenFrom(int slot) => slot >= 0 && slot < m_Given.Length ? m_Given[slot] : 0;

        public int Needed(int productIndex)
        {
            foreach (var need in m_Needs)
                if (need.ProductIndex == productIndex)
                    return need.Quantity;
            return 0;
        }

        /// <summary>Units of a product in the buyer's bag.</summary>
        public int Given(int productIndex, ItemStack[] bag)
        {
            var units = 0;
            for (var i = 0; i < m_Given.Length && i < bag.Length; i++)
                if (!bag[i].IsEmpty && bag[i].ProductIndex == productIndex)
                    units += m_Given[i];
            return units;
        }

        public int Remaining(int productIndex, ItemStack[] bag) => Math.Max(0, Needed(productIndex) - Given(productIndex, bag));

        /// <summary>Puts up to <paramref name="units"/> from a bag slot across: never more than the slot holds (fresh) or the buyer is
        /// still waiting for. <paramref name="moved"/> is how many went.</summary>
        public GiveResult Give(ItemStack[] bag, int slot, int units, double now, out int moved)
        {
            moved = 0;
            if (slot < 0 || slot >= m_Given.Length || slot >= bag.Length || bag[slot].IsEmpty || Spoilage.IsSpoiled(bag[slot], now))
                return GiveResult.Empty;
            var product = bag[slot].ProductIndex;
            if (Needed(product) <= 0)
                return GiveResult.NotWanted;
            var left = bag[slot].Quantity - m_Given[slot];
            if (left <= 0)
                return GiveResult.Empty;
            var remaining = Remaining(product, bag);
            if (remaining <= 0)
                return GiveResult.Enough;
            moved = Math.Min(Math.Max(1, units), Math.Min(left, remaining));
            m_Given[slot] += moved;
            return GiveResult.Given;
        }

        /// <summary>Takes one unit back from the buyer's bag into this slot. False when none came from it.</summary>
        public bool TakeBack(int slot)
        {
            if (slot < 0 || slot >= m_Given.Length || m_Given[slot] <= 0)
                return false;
            m_Given[slot]--;
            return true;
        }

        /// <summary>The buyer has everything agreed.</summary>
        public bool IsComplete(ItemStack[] bag)
        {
            if (m_Needs.Count == 0)
                return false;
            foreach (var need in m_Needs)
                if (Given(need.ProductIndex, bag) < need.Quantity)
                    return false;
            return true;
        }
    }
}
