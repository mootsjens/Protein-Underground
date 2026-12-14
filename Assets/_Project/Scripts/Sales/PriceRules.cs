using System;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Asking your own price (0.1.26), on Flexlist and in answer to a text. One curve decides both: at the normal price
    /// everyone buys, the further above it the fewer do, and from <see cref="SalesSettings.MaxMarkup"/> times the normal price nobody does.
    /// </summary>
    public static class PriceRules
    {
        /// <summary>0-1: how likely a buyer pays <paramref name="asked"/> for something that normally costs <paramref name="normal"/>.</summary>
        public static float BuyChance(float asked, float normal, SalesSettings s)
        {
            if (normal <= 0f || asked <= normal)
                return 1f;
            var room = 1f - (asked / normal - 1f) / Math.Max(0.01f, s.MaxMarkup - 1f);
            return room <= 0f ? 0f : (float)Math.Pow(room, s.MarkupCurve);
        }

        /// <summary>Cheap goods bring customers back sooner: 1 at the normal price, up to the bonus at 30% off or more.</summary>
        public static float OrderRate(float asked, float normal, SalesSettings s) =>
            normal <= 0f ? 1f : 1f + Clamp01((1f - asked / normal) / 0.3f) * s.BargainOrderBonus;

        /// <summary>
        /// How likely a customer who offered <paramref name="offer"/> pays <paramref name="asked"/> instead. Measured from the normal
        /// price, so a high price on Flexlist and a counter-offer on top of it don't start over. Hagglers and loyal customers mind less.
        /// </summary>
        public static float CounterChance(int asked, int offer, int normal, float haggleTolerance, int loyalty, SalesSettings s)
        {
            if (asked <= offer)
                return 1f;
            normal = Math.Min(normal, offer); // they offered less (a tight budget): that is what they think it's worth
            var before = BuyChance(offer, normal, s);
            if (before <= 0f)
                return 0f;
            var caution = s.CounterCaution - Clamp01(haggleTolerance) * s.CounterHaggleWeight
                          - Clamp01(loyalty / (float)SalesRules.MaxLoyalty) * s.CounterLoyaltyWeight;
            return (float)Math.Pow(BuyChance(asked, normal, s) / before, Math.Max(0.1f, caution));
        }

        /// <summary>The most a price on Flexlist can be set to: well past where anyone buys, but no silly numbers.</summary>
        public static int MaxListPrice(int basePrice, SalesSettings s) => Math.Max(1, (int)Math.Ceiling(basePrice * s.MaxMarkup * 1.5f));

        /// <summary>What to remember for a price set on Flexlist: 0 (the normal price, whatever the day does) when it is the normal price.</summary>
        public static int CleanListPrice(int price, int normal, int basePrice, SalesSettings s)
        {
            if (price <= 0)
                return 0;
            price = Math.Min(price, MaxListPrice(basePrice, s));
            return price == normal ? 0 : price;
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
