using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Special orders: a loyal customer asks for a bigger amount for a set time tomorrow, with a bonus for being on time.
    /// Pure rules like <see cref="SalesRules"/>; random numbers come in as 0-1 rolls.
    /// </summary>
    public static class SpecialOrderRules
    {
        /// <summary>Game days until the team's next special order.</summary>
        public static double NextDelay(SalesSettings s, float jitterRoll) =>
            SalesRules.Hours(s.SpecialHoursBetween * (1f + (Clamp01(jitterRoll) * 2f - 1f) * s.OrderTimeJitter));

        public static bool CanAsk(in CustomerState customer, SalesSettings s) => customer.Known && customer.Loyalty >= s.SpecialMinLoyalty;

        /// <summary>
        /// Builds a pending special order for tomorrow. Goods from the blender go first, so there is something to plan for.
        /// False when nothing they want is for sale, or their budget doesn't stretch to at least two units.
        /// </summary>
        public static bool TryCreate(int id, int customerIndex, CustomerDefinition customer, ProductCatalog catalog, double now,
            int spotIndex, SalesSettings s, float productRoll, float quantityRoll, float hourRoll, out Order order,
            Predicate<ProductDefinition> isAvailable = null, Predicate<ProductDefinition> isMade = null)
        {
            order = default;
            if (customer == null)
                return false;
            var wanted = new List<ProductDefinition>();
            foreach (var product in customer.WantedProducts)
            {
                if (product != null && catalog.IndexOf(product) >= 0 && (isAvailable == null || isAvailable(product)))
                    wanted.Add(product);
            }
            if (isMade != null && wanted.Exists(isMade))
                wanted.RemoveAll(p => !isMade(p));
            if (wanted.Count == 0)
                return false;
            var pick = wanted[Pick(wanted.Count, productRoll)];

            var minExtra = Math.Max(0, s.SpecialMinExtra);
            var maxExtra = Math.Max(minExtra, s.SpecialMaxExtra);
            var quantity = Math.Min(s.SpecialMaxQuantity, Math.Max(1, customer.MaxQuantity) + minExtra + Pick(maxExtra - minExtra + 1, quantityRoll));
            var unitPrice = Math.Max(1, pick.BaseSellPrice);
            quantity = Math.Min(quantity, (int)(customer.BudgetPerOrder * s.SpecialBudgetFactor) / unitPrice);
            if (quantity < 2)
                return false;

            var price = unitPrice * quantity;
            var hour = s.SpecialFromHour + (Math.Max(s.SpecialFromHour, s.SpecialUntilHour) - s.SpecialFromHour) * Clamp01(hourRoll);
            hour = (float)(Math.Round(hour * 2f) / 2f); // on the hour or half past
            var start = Math.Floor(now) + 1 + SalesRules.Hours(hour);
            order = new Order
            {
                Id = id,
                CustomerIndex = customerIndex,
                ProductIndex = catalog.IndexOf(pick),
                Quantity = quantity,
                Price = price,
                Bonus = Math.Max(1, (int)Math.Round(price * (double)s.SpecialBonusShare, MidpointRounding.AwayFromZero)),
                SpotIndex = spotIndex,
                CreatedAt = now,
                WindowStart = start,
                WindowEnd = start + SalesRules.Hours(s.SpecialWindowHours),
                State = OrderState.Pending,
                Countered = true, // the bonus is the deal: no haggling on top
            };
            return true;
        }

        /// <summary>
        /// Whether a customer with this open order can still place an ordinary one: yes while an accepted special order is far
        /// enough off that an ordinary meeting, however late, is over before it.
        /// </summary>
        public static bool LeavesRoomForOrder(in Order open, double now, SalesSettings s) =>
            open.IsSpecial && open.State == OrderState.Accepted
            && now + SalesRules.Hours(Math.Max(s.MinLeadHours, s.MaxLeadHours) + s.WindowHours + s.LateGraceHours + s.TravelLeadHours) <= open.WindowStart;

        static int Pick(int count, float roll) => Math.Min(count - 1, (int)(Clamp01(roll) * count));

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
