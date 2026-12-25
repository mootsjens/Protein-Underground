using System;
using ProteinUnderground.Economy;
using ProteinUnderground.Runners;

namespace ProteinUnderground.Sales
{
    /// <summary>Orders that go to a dealer instead of the crew's phone (host). They are ordinary orders, with ordinary meetings and
    /// deals; only the dealer who took it knows about it, and nobody has to answer a text.</summary>
    public partial class SalesDirector
    {
        /// <summary>
        /// Host: the dealer's next sale, for whichever of their customers has waited longest and wants something in the bag.
        /// <paramref name="wanting"/> is a customer who was due but wants nothing the dealer has (-1: nobody).
        /// </summary>
        internal bool ServerDealerOrder(long clients, ItemStack[] stock, double now, out int orderId, out int wanting)
        {
            orderId = 0;
            wanting = -1;
            var state = GameState.Instance;
            if (!IsServer || state == null || !SalesRules.IsOrderingHour(now, m_Settings))
                return false;
            foreach (var c in SalesRules.LongestWaitingFirst(m_NextOrderAt))
            {
                if (now < m_NextOrderAt[c])
                    break; // sorted: nobody after this one is due either
                if (!RunnerRules.HasBit(clients, c) || !GetCustomerState(c).Known || HasOpenOrder(c, now) || RunnerDirector.IsEmployed(c))
                    continue;
                var customer = m_Roster.Get(c);
                if (!DealerRules.Stocks(stock, customer, state.Catalog, now))
                {
                    if (wanting < 0)
                        wanting = c;
                    m_NextOrderAt[c] = now + SalesRules.Hours(m_Settings.FirstOrderDelayHours);
                    continue;
                }
                var id = m_LastOrderId.Value + 1;
                if (!SalesRules.TryCreateOrder(id, c, customer, state.Catalog, now, ChooseMeetingSpot(c), m_Settings,
                        UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value, 0f, out var order,
                        p => SalesRules.CountFresh(stock, state.Catalog.IndexOf(p), now) > 0,
                        Days.DayDirector.Trend, p => CustomPrice(state.Catalog.IndexOf(p))))
                {
                    m_NextOrderAt[c] = now + SalesRules.Hours(m_Settings.FirstOrderDelayHours);
                    continue;
                }
                // The crew's prices, the mood on the street and rival crews count for the dealer too.
                var hook = GetCustomerState(c).Hook;
                var delay = SalesRules.NextOrderDelay(GetCustomerState(c).Loyalty, m_Settings, UnityEngine.Random.value) / DustRules.OrderRate(hook, m_Settings)
                    / Progress.ProgressDirector.Factor(Progress.UpgradeEffect.PirateRadio);
                if (UnityEngine.Random.value >= DustRules.Eager(ListBuyChance(order.ProductIndex), hook, m_Settings)
                        * Regime.RegimeDirector.Modifiers.OrderChanceMultiplier)
                {
                    m_NextOrderAt[c] = now + delay;
                    continue;
                }
                if (Powder.BlendDirector.IsMade(state.Catalog.Get(order.ProductIndex)))
                    order.Dust = WantedDust(c);
                ServerMaybeAddPeptides(ref order, c);
                if (!DealerRules.FitToStock(ref order, stock, PeptideIndex, now))
                    continue;
                // Agreed on the spot: both set off now, and it happens as soon as they meet. Nobody stands about with a full bag.
                order.WindowStart = now;
                order.State = OrderState.Accepted;
                order.Countered = true;
                m_LastOrderId.Value = id;
                m_Orders.Add(order);
                m_NextOrderAt[c] = now + delay / PriceRules.OrderRate(ListPrice(order.ProductIndex), NormalPrice(state.Catalog.Get(order.ProductIndex)), m_Settings);
                orderId = id;
                return true;
            }
            return false;
        }

        /// <summary>Host: a dealer's sale is off, without hard feelings.</summary>
        internal void ServerCancelOrder(int orderId)
        {
            var i = IsServer ? FindOrderIndex(orderId) : -1;
            if (i < 0 || !m_Orders[i].IsOpen)
                return;
            var order = m_Orders[i];
            order.State = OrderState.Declined;
            m_Orders[i] = order;
        }

        /// <summary>Host only (testing): this customer is due to order now.</summary>
        internal void ServerDebugDue(int customerIndex)
        {
            if (IsServer && customerIndex >= 0 && customerIndex < m_NextOrderAt.Length && GameState.Instance != null)
                m_NextOrderAt[customerIndex] = GameState.Instance.Now;
        }

        /// <summary>Host only (testing): this customer is known and trusts the crew this much.</summary>
        internal void ServerDebugTrust(int customerIndex, int loyalty)
        {
            if (!IsServer || customerIndex < 0 || customerIndex >= m_CustomerStates.Count || GameState.Instance == null)
                return;
            var state = m_CustomerStates[customerIndex];
            if (!state.Known)
                m_NextOrderAt[customerIndex] = GameState.Instance.Now + SalesRules.Hours(m_Settings.ReferralFirstOrderHours);
            state.Known = true;
            state.Loyalty = Math.Max(state.Loyalty, loyalty);
            m_CustomerStates[customerIndex] = state;
        }
    }
}
