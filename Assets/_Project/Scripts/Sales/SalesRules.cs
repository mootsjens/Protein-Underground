using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    public enum CounterOutcome
    {
        Invalid,
        Accepted,
        /// <summary>No, but their own offer still stands.</summary>
        Refused,
        /// <summary>Far too much: the sale is gone.</summary>
        WalkedAway,
    }

    public struct DealOutcome
    {
        public int Payment;
        public int Tip;
        /// <summary>The on-time bonus of a special order.</summary>
        public int Bonus;
        /// <summary>What the peptides on the order paid (part of <see cref="Payment"/>).</summary>
        public int PeptidePayment;
        public int LoyaltyDelta;
        public bool Late;
    }

    /// <summary>
    /// Pure selling rules: order creation, answers and counter-offers, timing, deal checks, payment,
    /// loyalty and referrals. Random numbers come in as 0-1 rolls so every rule is testable.
    /// </summary>
    public static class SalesRules
    {
        public static bool DeliveryAvailable(string address, bool mapleOpen, bool crownOpen) =>
            !string.IsNullOrEmpty(address) && (address.Contains(" Willow ") ||
                (mapleOpen && address.Contains(" Maple ")) || (crownOpen && address.Contains(" Crown ")));

        public static int DeliveryTip(in Order order, string address, bool late = false)
        {
            if (!order.IsDelivery || late || order.Price <= 0 || !DeliveryAvailable(address, true, true)) return 0;
            int percent = address.Contains(" Crown ") ? 25 : address.Contains(" Maple ") ? 15 : 10;
            return System.Math.Max(1, (order.Price * percent + 50) / 100);
        }

        public const int MaxLoyalty = 100;

        /// <summary>The regulars the order settings were tuned for.</summary>
        public const int FirstWave = 8;

        /// <summary>Orders open at once: a bigger circle keeps the phone busier, but only a little.</summary>
        public static int MaxOpenOrders(SalesSettings s, int knownCustomers) =>
            s.MaxOpenOrders + Math.Max(0, knownCustomers - FirstWave) / Math.Max(1, s.CustomersPerExtraOrder);

        /// <summary>Customer indices by when they next want to order, the most overdue first.</summary>
        public static int[] LongestWaitingFirst(double[] nextOrderAt)
        {
            var order = new int[nextOrderAt.Length];
            for (var i = 0; i < order.Length; i++)
                order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                var byTime = nextOrderAt[a].CompareTo(nextOrderAt[b]);
                return byTime != 0 ? byTime : a.CompareTo(b);
            });
            return order;
        }

        /// <summary>A saved list of customers, brought to today's roster: anyone the save has never heard of starts fresh.</summary>
        public static CustomerState[] LoadedStates(IReadOnlyList<CustomerState> saved, int count, Func<int, bool> knownAtStart)
        {
            var states = new CustomerState[count];
            for (var i = 0; i < count; i++)
                states[i] = i < saved.Count ? saved[i] : new CustomerState { Known = knownAtStart(i) };
            return states;
        }

        public static double Hours(float hours) => hours / 24.0;

        public static double HourOfDay(double gameTime) => (gameTime - Math.Floor(gameTime)) * 24.0;

        public static bool IsOrderingHour(double now, SalesSettings s)
        {
            var hour = HourOfDay(now);
            return hour >= s.OrdersFromHour && hour < s.OrdersUntilHour;
        }

        /// <summary>Game days until this customer's next order. Loyal customers order more often.</summary>
        public static double NextOrderDelay(int loyalty, SalesSettings s, float jitterRoll)
        {
            var frequency = 1f + Clamp01(loyalty / (float)MaxLoyalty) * s.LoyaltyFrequencyBonus;
            var jitter = 1f + (Clamp01(jitterRoll) * 2f - 1f) * s.OrderTimeJitter;
            return Hours(s.BaseHoursBetweenOrders / frequency * jitter);
        }

        /// <summary>Builds a pending order. False when the customer wants nothing the catalog sells.</summary>
        /// <summary>Whether a product (catalog index) is up for sale on Flexlist (0.1.19): a bit per index.</summary>
        public static bool IsListed(int listedMask, int productIndex) =>
            productIndex >= 0 && productIndex < 31 && (listedMask & (1 << productIndex)) != 0;

        public static int WithListed(int listedMask, int productIndex, bool listed) =>
            productIndex < 0 || productIndex >= 31 ? listedMask : listed ? listedMask | (1 << productIndex) : listedMask & ~(1 << productIndex);

        /// <summary>Everything listed: what saves from before Flexlist get, so nothing changes for them.</summary>
        public const int AllListed = int.MaxValue;

        /// <param name="listPrice">The crew's own price per unit on Flexlist (0.1.26), 0 for the normal price.</param>
        public static bool TryCreateOrder(int id, int customerIndex, CustomerDefinition customer, ProductCatalog catalog,
            double now, int spotIndex, SalesSettings s, float productRoll, float quantityRoll, float priceRoll, float leadRoll,
            out Order order, Predicate<ProductDefinition> isAvailable = null, DemandTrend trend = null,
            Func<ProductDefinition, int> listPrice = null)
        {
            order = default;
            if (customer == null || customer.WantedProducts.Count == 0)
                return false;
            // Products not unlocked yet (whey before Dmitri) are left out; a customer who only wants those orders nothing.
            var wanted = new List<ProductDefinition>(customer.WantedProducts.Count);
            foreach (var candidate in customer.WantedProducts)
            {
                if (candidate != null && (isAvailable == null || isAvailable(candidate)))
                    wanted.Add(candidate);
            }
            if (wanted.Count == 0)
                return false;
            // The day's trend (0.1.25) pulls customers who want its product towards it, and moves its price.
            var product = wanted[DemandRules.PickWanted(wanted.Count, trend != null ? wanted.IndexOf(trend.Product) : -1, productRoll,
                trend != null ? trend.OrderBias : 0f)];
            var productIndex = catalog.IndexOf(product);
            if (productIndex < 0)
                return false;

            var minQ = Math.Max(1, customer.MinQuantity);
            var maxQ = Math.Max(minQ, customer.MaxQuantity);
            var quantity = minQ + Pick(maxQ - minQ + 1, quantityRoll);
            var factor = s.MinPriceFactor + (s.MaxPriceFactor - s.MinPriceFactor) * Clamp01(priceRoll);
            var unitPrice = Math.Max(1, (int)Math.Round(product.BaseSellPrice * factor * DemandRules.PriceFactor(product, trend)));
            var custom = listPrice != null ? listPrice(product) : 0;
            if (custom > 0)
            {
                unitPrice = custom;
                if (custom > customer.BudgetPerOrder && custom > DemandRules.Apply(product.BaseSellPrice, DemandRules.PriceFactor(product, trend)))
                    return false; // they haven't got that much
            }
            // Stay within budget: fewer units first, then a lower price for a single unit.
            while (quantity > 1 && unitPrice * quantity > customer.BudgetPerOrder)
                quantity--;
            var price = Math.Min(unitPrice * quantity, customer.BudgetPerOrder);

            var lead = s.MinLeadHours + (Math.Max(s.MinLeadHours, s.MaxLeadHours) - s.MinLeadHours) * Clamp01(leadRoll);
            var start = now + Hours(lead);
            order = new Order
            {
                Id = id,
                CustomerIndex = customerIndex,
                ProductIndex = productIndex,
                Quantity = quantity,
                Price = price,
                SpotIndex = spotIndex,
                CreatedAt = now,
                WindowStart = start,
                WindowEnd = start + Hours(s.WindowHours),
                State = OrderState.Pending,
            };
            return true;
        }

        // ---------------------------------------------------------------- answers

        /// <summary>
        /// A counter-offer on a pending order, with its chance from <see cref="PriceRules.CounterChance"/>. Accepted: the price goes
        /// up and the order is on. Refused: the order stays pending at the old price and cannot be countered again. With no chance at
        /// all they walk away and the order is gone.
        /// </summary>
        public static CounterOutcome ResolveCounter(ref Order order, int price, float chance, float roll)
        {
            if (order.State != OrderState.Pending || order.Countered || price <= order.Price)
                return CounterOutcome.Invalid;
            order.Countered = true;
            if (chance <= 0f)
            {
                order.State = OrderState.Declined;
                return CounterOutcome.WalkedAway;
            }
            if (Clamp01(roll) >= chance)
                return CounterOutcome.Refused;
            order.Price = price;
            order.State = OrderState.Accepted;
            return CounterOutcome.Accepted;
        }

        public static bool Accept(ref Order order)
        {
            if (order.State != OrderState.Pending)
                return false;
            order.State = OrderState.Accepted;
            return true;
        }

        public static bool Decline(ref Order order)
        {
            if (order.State != OrderState.Pending)
                return false;
            order.State = OrderState.Declined;
            return true;
        }

        public static float ResponseHours(in Order order, SalesSettings s) => order.IsSpecial ? s.SpecialResponseHours : s.ResponseHours;

        /// <summary>Lapses unanswered orders and missed meetings. True when the state changed.</summary>
        public static bool Expire(ref Order order, double now, SalesSettings s)
        {
            if (order.State == OrderState.Pending && now > order.CreatedAt + Hours(ResponseHours(order, s)))
            {
                order.State = OrderState.Ignored;
                return true;
            }
            if (order.State == OrderState.Accepted && now > order.WindowEnd + Hours(s.LateGraceHours))
            {
                order.State = OrderState.Missed;
                return true;
            }
            return false;
        }

        /// <summary>How long before a street meeting they set off, in hours: long enough for the walk.</summary>
        public static float TravelLead(float metres, SalesSettings s) => Math.Max(s.TravelLeadHours, metres / Math.Max(1f, s.WalkMetresPerHour));

        /// <summary>Head home on acceptance to allow for the walk across town. Street meetings start later, by the distance.</summary>
        public static bool CustomerShouldBeAtMeeting(in Order order, double now, SalesSettings s, float metres = 0f) =>
            order.State == OrderState.Accepted
            && (order.IsDelivery || now >= order.WindowStart - Hours(TravelLead(metres, s)))
            && now <= order.WindowEnd + Hours(s.LateGraceHours);

        // ---------------------------------------------------------------- deals

        public static DealResult ValidateDeal(in Order order, double now, SalesSettings s, float playerDistanceToSpot,
            bool customerAtSpot, ItemStack[] backpack, ProductCatalog catalog)
        {
            if (order.Id <= 0)
                return DealResult.NoSuchOrder;
            if (order.State != OrderState.Accepted)
                return DealResult.NotAccepted;
            if (now < order.WindowStart)
                return DealResult.TooEarly;
            if (now > order.WindowEnd + Hours(s.LateGraceHours))
                return DealResult.TooLate;
            if (playerDistanceToSpot > s.MeetingRadius)
                return DealResult.WrongPlace;
            if (!customerAtSpot)
                return DealResult.CustomerNotThere;
            if (CountFresh(backpack, order.ProductIndex, now) < order.Quantity)
                return CountSpoiled(backpack, order.ProductIndex, now) > 0 ? DealResult.SpoiledStock : DealResult.MissingStock;
            // Peptides come with the protein: no vials, no deal.
            var peptides = PeptideRules.Index(catalog, s);
            if (!PeptideRules.HasVials(order, backpack, peptides, now))
                return peptides >= 0 && CountSpoiled(backpack, peptides, now) > 0 ? DealResult.SpoiledStock : DealResult.MissingStock;
            return catalog.Get(order.ProductIndex) == null ? DealResult.NoSuchOrder : DealResult.Ok;
        }

        public static int CountFresh(ItemStack[] slots, int productIndex, double now)
        {
            var count = 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty && stack.ProductIndex == productIndex && !Spoilage.IsSpoiled(stack, now))
                    count += stack.Quantity;
            }
            return count;
        }

        public static int CountSpoiled(ItemStack[] slots, int productIndex, double now)
        {
            var count = 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty && stack.ProductIndex == productIndex && Spoilage.IsSpoiled(stack, now))
                    count += stack.Quantity;
            }
            return count;
        }

        /// <summary>The stack the next unit of a deal comes from: the dose the customer wants (0.1.27), then the one that spoils first.
        /// -1 when there is none.</summary>
        public static int NextFresh(ItemStack[] slots, int productIndex, double now, int wantedDust = 0)
        {
            var best = -1;
            for (var i = 0; i < slots.Length; i++)
            {
                var stack = slots[i];
                if (stack.IsEmpty || stack.ProductIndex != productIndex || Spoilage.IsSpoiled(stack, now))
                    continue;
                var rank = best < 0 ? -1 : DustRules.Rank(stack.Dust, wantedDust) - DustRules.Rank(slots[best].Dust, wantedDust);
                if (rank < 0 || (rank == 0 && stack.SpoilAt < slots[best].SpoilAt))
                    best = i;
            }
            return best;
        }

        /// <summary>
        /// Removes fresh units, oldest first (so the stock closest to spoiling goes first).
        /// Returns the average share of shelf life left on what was taken (1 = brand new). All or nothing.
        /// </summary>
        public static bool TryTakeFresh(ItemStack[] slots, int productIndex, int quantity, double now, float spoilRate,
            float shelfLifeDays, out double freshShare, int wantedDust = 0)
        {
            freshShare = 0;
            if (quantity <= 0 || CountFresh(slots, productIndex, now) < quantity)
                return false;

            var remaining = quantity;
            var freshSum = 0.0;
            while (remaining > 0)
            {
                var best = NextFresh(slots, productIndex, now, wantedDust);
                var take = Math.Min(remaining, slots[best].Quantity);
                var share = Spoilage.FreshDaysLeft(slots[best], now, spoilRate) / Math.Max(0.01, shelfLifeDays);
                freshSum += Math.Min(1.0, share) * take;
                slots[best].Quantity -= take;
                if (slots[best].Quantity <= 0)
                    slots[best] = ItemStack.Empty;
                remaining -= take;
            }
            freshShare = freshSum / quantity;
            return true;
        }

        public static int Tip(int price, double freshShare, SalesSettings s)
        {
            if (freshShare >= s.VeryFreshShare)
                return (int)Math.Round(price * (double)s.VeryFreshTip, MidpointRounding.AwayFromZero);
            if (freshShare >= s.FreshShare)
                return (int)Math.Round(price * (double)s.FreshTip, MidpointRounding.AwayFromZero);
            return 0;
        }

        /// <summary>Completes a validated deal: takes the stock and works out the payment and loyalty change.</summary>
        public static bool TryCompleteDeal(ref Order order, ItemStack[] backpack, double now, float backpackSpoilRate,
            ProductCatalog catalog, SalesSettings s, out DealOutcome outcome)
        {
            outcome = default;
            var product = catalog.Get(order.ProductIndex);
            if (order.State != OrderState.Accepted || product == null)
                return false;
            var peptideIndex = PeptideRules.Index(catalog, s);
            if (!PeptideRules.HasVials(order, backpack, peptideIndex, now))
                return false; // checked first, so nothing is taken
            if (!TryTakeFresh(backpack, order.ProductIndex, order.Quantity, now, backpackSpoilRate, product.ShelfLifeDays, out var share, order.Dust))
                return false;
            if (order.Peptides > 0)
            {
                TryTakeFresh(backpack, peptideIndex, order.Peptides, now, backpackSpoilRate, s.Peptides.ShelfLifeDays, out _);
                outcome.PeptidePayment = order.PeptidePrice;
            }

            var late = now > order.WindowEnd;
            outcome.Late = late;
            outcome.Tip = late ? 0 : Tip(order.Price, share, s);
            outcome.Bonus = late ? 0 : order.Bonus;
            outcome.Payment = order.Price + outcome.Tip + outcome.Bonus + outcome.PeptidePayment;
            outcome.LoyaltyDelta = late ? s.LoyaltyLateDeal : order.IsSpecial ? s.LoyaltySpecialOnTime : s.LoyaltyOnTimeDeal;
            order.State = OrderState.Completed;
            return true;
        }

        public static int ApplyLoyalty(int loyalty, int delta) => Math.Max(0, Math.Min(MaxLoyalty, loyalty + delta));

        /// <summary>Like the one below, but letting someone down on a special order hurts more.</summary>
        public static int LoyaltyChangeFor(in Order order, SalesSettings s) =>
            order.IsSpecial && order.State == OrderState.Missed ? s.LoyaltySpecialMissed : LoyaltyChangeFor(order.State, s);

        public static int LoyaltyChangeFor(OrderState newState, SalesSettings s)
        {
            switch (newState)
            {
                case OrderState.Declined: return s.LoyaltyDeclined;
                case OrderState.Ignored: return s.LoyaltyIgnored;
                case OrderState.Missed: return s.LoyaltyMissedDeal;
                default: return 0;
            }
        }

        // ---------------------------------------------------------------- referrals

        /// <summary>Indices of this customer's referrals that the loyalty now unlocks and that were not given yet. One to somebody
        /// <paramref name="reachable"/> rules out stays open for later.</summary>
        public static List<int> NewReferrals(CustomerDefinition customer, int loyalty, int givenMask, Func<CustomerDefinition, bool> reachable = null)
        {
            var result = new List<int>();
            if (customer == null)
                return result;
            for (var i = 0; i < customer.Referrals.Count && i < 31; i++)
            {
                var referral = customer.Referrals[i];
                if (referral.Customer != null && (givenMask & (1 << i)) == 0 && loyalty >= referral.LoyaltyThreshold
                    && (reachable == null || reachable(referral.Customer)))
                    result.Add(i);
            }
            return result;
        }

        // ---------------------------------------------------------------- watchers

        public static float WatcherRange(float paranoia, SalesSettings s) =>
            s.WatcherRangeCalm + (s.WatcherRangeParanoid - s.WatcherRangeCalm) * Clamp01(paranoia);

        public static bool SpotsWatcher(float paranoia, float distance, bool lineOfSight, SalesSettings s) =>
            lineOfSight && distance <= WatcherRange(paranoia, s);

        /// <summary>
        /// Customers only watch out near the meeting spot. (Before 0.1.6 they checked on the whole walk, up to 30 m, so a patrol a
        /// street away scared them off before the player ever saw them.)
        /// </summary>
        public static bool WatchesForWatchers(float distanceToSpot, SalesSettings s) => distanceToSpot <= s.SpookCheckRadius;

        /// <summary>When a spooked customer is back at the spot: game time, or the end of the grace if that comes first.</summary>
        public static double SpookedBackAt(in Order order, double now, SalesSettings s) =>
            Math.Min(now + Hours(s.SpookedHours), order.WindowEnd + Hours(s.LateGraceHours));

        /// <summary>True once, when an unanswered order has used up the reminder share of its answer time.</summary>
        public static bool NeedsReminder(in Order order, double now, SalesSettings s) =>
            order.State == OrderState.Pending && s.ReminderShare > 0f && now >= order.CreatedAt + Hours(ResponseHours(order, s) * s.ReminderShare);

        // ---------------------------------------------------------------- helpers

        static int Pick(int count, float roll) => Math.Min(count - 1, (int)(Clamp01(roll) * count));

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
