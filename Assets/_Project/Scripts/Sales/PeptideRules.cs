using System;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Pure rules for peptides: a premium add-on that nobody buys on its own. A customer only ever adds vials to a protein order,
    /// and on the street they go on top of the protein you offer. The protein they come with builds more muscle. Random numbers
    /// come in as 0-1 rolls so every rule is testable.
    /// </summary>
    public static class PeptideRules
    {
        /// <summary>Only sold on top of protein (peptides).</summary>
        public static bool IsAddOn(ProductDefinition product) => product != null && product.SoldWithProtein;

        /// <summary>What peptides can ride along with: contraband that is not itself an add-on.</summary>
        public static bool CanCarryAddOn(ProductDefinition product) =>
            product != null && product.IsContraband && !product.SoldWithProtein && product.BaseSellPrice > 0;

        /// <summary>The peptides' catalog index, -1 when the game has none.</summary>
        public static int Index(ProductCatalog catalog, SalesSettings s) =>
            catalog == null || s == null || s.Peptides == null ? -1 : catalog.IndexOf(s.Peptides);

        /// <summary>The most vials a customer with this budget will pay for on top of their protein.</summary>
        public static int Affordable(int budget, int unitPrice, SalesSettings s)
        {
            if (s == null || unitPrice <= 0)
                return 0;
            var vials = (int)Math.Floor(Math.Max(0, budget) * s.PeptideBudgetShare / unitPrice);
            return Math.Max(0, Math.Min(Math.Max(1, s.MaxPeptideVials), vials));
        }

        /// <summary>The chance a customer who can afford them adds peptides: more for regulars, less at a steep Flexlist price.</summary>
        public static float Chance(int loyalty, float buyChance, SalesSettings s) =>
            s == null ? 0f : Clamp01(s.PeptideChance + Clamp01(loyalty / (float)SalesRules.MaxLoyalty) * s.PeptideLoyaltyBonus) * Clamp01(buyChance);

        /// <summary>
        /// Vials a customer adds to a protein order: 0 when they don't. <paramref name="buyChance"/> is how they feel about the price
        /// on Flexlist (<see cref="PriceRules.BuyChance"/>).
        /// </summary>
        public static int VialsWanted(ProductDefinition protein, int budget, int loyalty, int unitPrice, float buyChance, SalesSettings s,
            float roll)
        {
            if (!CanCarryAddOn(protein))
                return 0;
            var vials = Affordable(budget, unitPrice, s);
            return vials > 0 && Clamp01(roll) < Chance(loyalty, buyChance, s) ? vials : 0;
        }

        /// <summary>Puts peptides on an order: the vials and what they pay for them.</summary>
        public static void AddTo(ref Order order, int vials, int unitPrice)
        {
            order.Peptides = Math.Max(0, vials);
            order.PeptidePrice = order.Peptides * Math.Max(0, unitPrice);
        }

        /// <summary>Whether a deal has the vials it needs (always true without peptides).</summary>
        public static bool HasVials(in Order order, ItemStack[] slots, int peptideIndex, double now) =>
            order.Peptides <= 0 || (peptideIndex >= 0 && SalesRules.CountFresh(slots, peptideIndex, now) >= order.Peptides);

        /// <summary>Muscle from the protein in a deal, boosted when peptides came with it.</summary>
        public static float ProteinMuscle(ProductDefinition protein, int quantity, ProductDefinition peptides, int vials)
        {
            if (protein == null || quantity <= 0)
                return 0f;
            var boost = vials > 0 && peptides != null ? 1f + Math.Max(0f, peptides.ProteinBoost) : 1f;
            return protein.BuyerMuscle * quantity * boost;
        }

        /// <summary>How peptides read in a text or on the phone: "2 vials of peptides".</summary>
        public static string Amount(ProductDefinition peptides, int vials) =>
            peptides != null ? peptides.FormatAmount(vials) : $"{vials} vials of peptides";

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
