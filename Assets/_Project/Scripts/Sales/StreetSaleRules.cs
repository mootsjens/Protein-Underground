using System;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    public enum PriceTier : byte
    {
        Cheap,
        Fair,
        Greedy,
    }

    public enum OfferOutcome : byte
    {
        Bought,
        DeclinedPolitely,
        DeclinedAnnoyed,
        Reported,
        OfficerSearch,
        NotNow,
        MissingStock,
        TooFar,
        Invalid,
    }

    /// <summary>What the host knows about the person being offered to. Hidden from the players.</summary>
    public struct OfferTarget
    {
        public bool Likes;
        public int Budget;
        /// <summary>0 = hates the regime, 1 = would report their own gran.</summary>
        public float RegimeLoyalty;
        public bool IsKnownCustomer;
        public int Loyalty;
        public bool IsOfficer;
        public float Relationship;
        /// <summary>A true believer: every offer ends in a report.</summary>
        public bool AlwaysReports;
        /// <summary>The seller is so big that people are this much less likely to report them (0 = as usual).</summary>
        public float Intimidation;
    }

    /// <summary>
    /// Pure rules for offering goods to anyone (0.1.6): prices by tier, the chance to buy, and what happens when they
    /// don't. Random numbers come in as 0-1 rolls so every rule is testable.
    /// </summary>
    public static class StreetSaleRules
    {
        public static int UnitPrice(ProductDefinition product, PriceTier tier, StreetSaleSettings s) =>
            product == null ? 0 : Math.Max(1, (int)Math.Round(product.BaseSellPrice * s.FactorFor(tier), MidpointRounding.AwayFromZero));

        public static int TotalPrice(ProductDefinition product, PriceTier tier, int quantity, StreetSaleSettings s) =>
            UnitPrice(product, tier, s) * Math.Max(0, quantity);

        public static float BuyChance(in OfferTarget target, PriceTier tier, int total, bool watched, StreetSaleSettings s)
        {
            if (target.IsOfficer)
                return 0f;
            var chance = target.Likes ? s.LikedBuyChance : s.DislikedBuyChance;
            if (tier == PriceTier.Cheap)
                chance += s.CheapBonus;
            else if (tier == PriceTier.Greedy)
                chance -= s.GreedyPenalty;
            if (target.IsKnownCustomer)
                chance += Clamp01(target.Loyalty / (float)SalesRules.MaxLoyalty) * s.LoyaltyBonus;
            if (watched)
                chance -= s.WatchedPenalty;
            chance += target.Relationship;
            if (total > target.Budget)
                chance *= s.OverBudgetFactor;
            return Clamp01(chance);
        }

        public static float ReportChance(in OfferTarget target, PriceTier tier, bool watched, StreetSaleSettings s)
        {
            var chance = Clamp01(target.RegimeLoyalty) * s.ReportWeight;
            if (!target.Likes)
                chance *= s.DislikedReportFactor;
            if (tier == PriceTier.Greedy)
                chance *= s.GreedyReportFactor;
            if (watched)
                chance += s.WatchedReportBonus;
            chance *= 1f - 2f * target.Relationship;
            chance *= 1f - Clamp01(target.Intimidation);
            return Clamp01(chance);
        }

        public static float AnnoyedChance(in OfferTarget target, PriceTier tier, StreetSaleSettings s)
        {
            var chance = s.AnnoyedChance;
            if (!target.Likes)
                chance += s.DislikedAnnoyedBonus;
            if (tier == PriceTier.Greedy)
                chance += s.GreedyAnnoyedBonus;
            return Clamp01(chance);
        }

        /// <summary>
        /// The answer to an offer. Officers always search you. Otherwise the buy roll decides whether they buy; if not, the
        /// reaction roll picks a report, an annoyed no or a polite no, in that order.
        /// </summary>
        public static OfferOutcome Resolve(in OfferTarget target, PriceTier tier, int total, bool watched, float buyRoll,
            float reactionRoll, StreetSaleSettings s)
        {
            if (target.IsOfficer)
                return OfferOutcome.OfficerSearch;
            if (target.AlwaysReports)
                return OfferOutcome.Reported;
            if (Clamp01(buyRoll) < BuyChance(target, tier, total, watched, s))
                return OfferOutcome.Bought;
            var report = ReportChance(target, tier, watched, s);
            var roll = Clamp01(reactionRoll);
            if (roll < report)
                return OfferOutcome.Reported;
            // The annoyed share comes out of what is left after the report chance.
            if (roll < report + (1f - report) * AnnoyedChance(target, tier, s))
                return OfferOutcome.DeclinedAnnoyed;
            return OfferOutcome.DeclinedPolitely;
        }

        public static bool OnCooldown(double lastOfferAt, double now, StreetSaleSettings s) =>
            !double.IsNaN(lastOfferAt) && now < lastOfferAt + SalesRules.Hours(s.CooldownHours);

        public static int PickLine(string[] lines, float roll) =>
            lines == null || lines.Length == 0 ? -1 : Math.Min(lines.Length - 1, (int)(Clamp01(roll) * lines.Length));

        public static string[] LinesFor(OfferOutcome outcome, StreetSaleSettings s)
        {
            switch (outcome)
            {
                case OfferOutcome.Bought: return s.BoughtLines;
                case OfferOutcome.DeclinedPolitely: return s.PoliteLines;
                case OfferOutcome.DeclinedAnnoyed: return s.AnnoyedLines;
                case OfferOutcome.Reported: return s.ReportLines;
                case OfferOutcome.OfficerSearch: return s.OfficerLines;
                case OfferOutcome.NotNow: return s.NotNowLines;
                default: return null;
            }
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
