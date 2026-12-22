using System;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Runners
{
    public enum AssignResult : byte
    {
        Ok,
        NotADealer,
        Stranger,
        WorksForYou,
        AlreadyOnList,
        OtherDealer,
        ListFull,
    }

    /// <summary>
    /// Pure rules for dealers: a customer who trusts the crew enough sells for it, from a bag the crew fills, to the
    /// customers the crew picks, for a cut of the money.
    /// </summary>
    public static class DealerRules
    {
        /// <summary>A known customer offers to deal once they trust you enough. Runners can move up too.</summary>
        public static bool ShouldOffer(CustomerDefinition customer, bool known, int loyalty, int rank, bool offered, bool dealing,
            int dealers, RunnerSettings s) =>
            customer != null && customer.CanRun && s != null && known && !offered && !dealing && dealers < s.MaxDealers
            && loyalty >= s.DealerLoyalty && rank >= s.DealerRank;

        public static HireResult CanStart(CustomerDefinition customer, bool offered, bool dealing, int dealers, int maxDealers)
        {
            if (customer == null)
                return HireResult.Unknown;
            if (dealing)
                return HireResult.AlreadyHired;
            if (!offered)
                return HireResult.NotOffered;
            return dealers >= maxDealers ? HireResult.CrewFull : HireResult.Ok;
        }

        // ---------------------------------------------------------------- the client list (a bit per customer)

        public static int Count(long clients)
        {
            var count = 0;
            for (var bits = (ulong)clients; bits != 0; bits &= bits - 1)
                count++;
            return count;
        }

        public static AssignResult CanAssign(long clients, int customer, bool known, bool employed, bool otherDealer, int max)
        {
            if (!known)
                return AssignResult.Stranger;
            if (employed)
                return AssignResult.WorksForYou;
            if (RunnerRules.HasBit(clients, customer))
                return AssignResult.AlreadyOnList;
            if (otherDealer)
                return AssignResult.OtherDealer;
            return Count(clients) >= max ? AssignResult.ListFull : AssignResult.Ok;
        }

        /// <summary>A saved list, checked again: only customers who may still be on it, and never more than the cap.</summary>
        public static long CleanClients(long clients, int customers, int max, Func<int, bool> allowed)
        {
            long clean = 0;
            for (var c = 0; c < customers; c++)
                if (RunnerRules.HasBit(clients, c) && Count(clean) < max && allowed(c))
                    clean = RunnerRules.WithBit(clean, c);
            return clean;
        }

        // ---------------------------------------------------------------- the bag

        /// <summary>Units in the bag that can still be sold.</summary>
        public static int FreshUnits(ItemStack[] slots, double now)
        {
            var units = 0;
            foreach (var stack in slots)
                if (!stack.IsEmpty && !Spoilage.IsSpoiled(stack, now))
                    units += stack.Quantity;
            return units;
        }

        public static bool Stocks(ItemStack[] slots, CustomerDefinition customer, ProductCatalog catalog, double now)
        {
            if (customer == null)
                return false;
            foreach (var product in customer.WantedProducts)
                if (product != null && SalesRules.CountFresh(slots, catalog.IndexOf(product), now) > 0)
                    return true;
            return false;
        }

        /// <summary>Sells what there is: fewer units for less money, and no peptides without the vials. False with nothing to sell.</summary>
        public static bool FitToStock(ref Order order, ItemStack[] slots, int peptideIndex, double now)
        {
            var have = SalesRules.CountFresh(slots, order.ProductIndex, now);
            if (have <= 0 || order.Quantity <= 0)
                return false;
            if (have < order.Quantity)
            {
                order.Price = Math.Max(1, (int)Math.Round(order.Price * (double)have / order.Quantity));
                order.Quantity = have;
            }
            if (order.Peptides > 0 && !PeptideRules.HasVials(order, slots, peptideIndex, now))
                PeptideRules.AddTo(ref order, 0, 0);
            return true;
        }

        // ---------------------------------------------------------------- the money

        /// <summary>What the dealer keeps of a sale; the rest is the crew's.</summary>
        public static int Cut(int payment, float share) =>
            payment <= 0 ? 0 : Math.Min(payment, (int)Math.Round(payment * (double)Math.Max(0f, Math.Min(1f, share))));
    }
}
