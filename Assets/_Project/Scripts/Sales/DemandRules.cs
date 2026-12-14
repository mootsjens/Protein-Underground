using System;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>Pure rules for daily demand swings (0.1.25).</summary>
    public static class DemandRules
    {
        public const int None = -1;

        /// <summary>
        /// The trend for a day, or <see cref="None"/> on a quiet day. Only trends whose product the crew can sell count
        /// (<paramref name="canSell"/>). The same day and seed always give the same pick, so a reloaded day keeps its trend,
        /// and two days in a row never share one.
        /// </summary>
        public static int Pick(int day, int seed, DemandSettings s, Predicate<ProductDefinition> canSell)
        {
            // Replayed from day 1: a day that swapped its trend changes what the day after has to avoid.
            var pick = PickOne(Math.Min(day, 1), seed, s, canSell);
            for (var d = 2; d <= day; d++)
            {
                var yesterday = pick;
                pick = PickOne(d, seed, s, canSell);
                if (pick != None && pick == yesterday)
                    pick = NextUsable(pick, s, canSell);
            }
            return pick;
        }

        /// <summary>The next trend after this one that can be sold, or <see cref="None"/> when there is no other.</summary>
        static int NextUsable(int trend, DemandSettings s, Predicate<ProductDefinition> canSell)
        {
            for (var i = 1; i < s.Trends.Length; i++)
            {
                var next = (trend + i) % s.Trends.Length;
                if (Usable(s.Trends[next], canSell))
                    return next;
            }
            return None;
        }

        static int PickOne(int day, int seed, DemandSettings s, Predicate<ProductDefinition> canSell)
        {
            if (s == null || s.Trends == null || s.Trends.Length == 0)
                return None;
            var random = new Random(unchecked(day * 7919 + seed * 104729 + 17));
            if (random.NextDouble() < s.QuietChance)
                return None;
            var usable = 0;
            foreach (var trend in s.Trends)
                if (Usable(trend, canSell))
                    usable++;
            if (usable == 0)
                return None;
            var n = random.Next(usable);
            for (var i = 0; i < s.Trends.Length; i++)
            {
                if (!Usable(s.Trends[i], canSell))
                    continue;
                if (n-- == 0)
                    return i;
            }
            return None;
        }

        static bool Usable(DemandTrend trend, Predicate<ProductDefinition> canSell) =>
            trend != null && trend.Product != null && (canSell == null || canSell(trend.Product));

        public static DemandTrend Get(int index, DemandSettings s) =>
            s != null && s.Trends != null && index >= 0 && index < s.Trends.Length ? s.Trends[index] : null;

        public static float PriceFactor(ProductDefinition product, DemandTrend trend) =>
            trend != null && product != null && trend.Product == product ? Math.Max(0.1f, trend.PriceMultiplier) : 1f;

        public static float HeatFactor(ProductDefinition product, DemandTrend trend) =>
            trend != null && product != null && trend.Product == product ? Math.Max(0f, trend.HeatMultiplier) : 1f;

        /// <summary>A price with the day's mood in it, never below 1.</summary>
        public static int Apply(int price, float factor) => price <= 0 ? price : Math.Max(1, (int)Math.Round(price * factor, MidpointRounding.AwayFromZero));

        /// <summary>
        /// Which of the products a customer wants they order: the trend's product, when they want it, with its bias; otherwise
        /// one picked by the roll, as before. The roll is reused, so nothing else about the order changes.
        /// </summary>
        public static int PickWanted(int count, int favoured, float roll, float bias)
        {
            if (count <= 0)
                return -1;
            roll = roll < 0f ? 0f : roll > 1f ? 1f : roll;
            if (favoured >= 0 && favoured < count && bias > 0f)
            {
                if (roll < bias)
                    return favoured;
                roll = (roll - bias) / Math.Max(1e-4f, 1f - bias);
            }
            return Math.Min(count - 1, (int)(roll * count));
        }
    }
}
