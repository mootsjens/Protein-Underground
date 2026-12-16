using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Peptides, on the host: customers add vials to protein orders, and nobody ever buys them alone. The rules are in
    /// <see cref="PeptideRules"/>.</summary>
    public partial class SalesDirector
    {
        /// <summary>The peptides' catalog index, -1 when the game has none.</summary>
        public int PeptideIndex => PeptideRules.Index(GameState.Instance != null ? GameState.Instance.Catalog : null, m_Settings);

        public ProductDefinition Peptides => m_Settings != null ? m_Settings.Peptides : null;

        /// <summary>Unlocked and up on Flexlist: customers may add them to an order.</summary>
        public bool PeptidesOnSale => Peptides != null && OnSale(Peptides);

        /// <summary>What a vial costs a customer today: the Flexlist price.</summary>
        public int PeptideUnitPrice => PeptideIndex >= 0 ? ListPrice(PeptideIndex) : 0;

        /// <summary>How many known customers could afford peptides on top of their protein (for Flexlist).</summary>
        public int KnownPeptideBuyers()
        {
            var count = 0;
            var price = PeptideUnitPrice;
            for (var c = 0; c < m_Roster.Count && c < CustomerCount; c++)
            {
                var customer = m_Roster.Get(c);
                if (customer != null && GetCustomerState(c).Known && PeptideRules.Affordable(customer.BudgetPerOrder, price, m_Settings) > 0)
                    count++;
            }
            return count;
        }

        /// <summary>Host: a new protein order; the customer may add peptides on top.</summary>
        void ServerMaybeAddPeptides(ref Order order, int customerIndex)
        {
            if (order.IsSpecial || !PeptidesOnSale || GameState.Instance == null)
                return;
            var customer = m_Roster.Get(customerIndex);
            var protein = GameState.Instance.Catalog.Get(order.ProductIndex);
            if (customer == null)
                return;
            var price = PeptideUnitPrice;
            var vials = PeptideRules.VialsWanted(protein, customer.BudgetPerOrder, GetCustomerState(customerIndex).Loyalty, price,
                ListBuyChance(PeptideIndex), m_Settings, Random.value);
            if (vials > 0)
                PeptideRules.AddTo(ref order, vials, price);
        }

        /// <summary>Host: vials changed hands in a deal or a street sale. Feeds the stats; the heat goes with the deal.</summary>
        void ServerSoldPeptides(int vials, ulong seller)
        {
            if (vials > 0 && PeptideIndex >= 0)
                ServerSold?.Invoke(PeptideIndex, vials, seller);
        }

        /// <summary>A deal with peptides in it draws at least the peptides' heat.</summary>
        float WithPeptideHeat(float weight, int vials) =>
            vials > 0 && Peptides != null ? Mathf.Max(weight, Peptides.HeatWeight) : weight;
    }
}
