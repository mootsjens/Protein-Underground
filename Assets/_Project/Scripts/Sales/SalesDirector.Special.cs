using System.Collections.Generic;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>Special orders (host): who asks, when, and keeping accepted ones across a save.</summary>
    public partial class SalesDirector
    {
        double m_NextSpecialAt;

        /// <summary>At most one open special order for the team; now and then a loyal customer with nothing else going on asks.</summary>
        void ServerTickSpecial(double now)
        {
            if (now < m_NextSpecialAt || HasOpenSpecial())
                return;
            var candidates = new List<int>();
            for (var c = 0; c < m_Roster.Count && c < m_CustomerStates.Count; c++)
            {
                if (SpecialOrderRules.CanAsk(m_CustomerStates[c], m_Settings) && !HasOpenOrder(c) && !Runners.RunnerDirector.IsEmployed(c)
                    && !Runners.RunnerDirector.BuysFromDealer(c))
                    candidates.Add(c);
            }
            while (candidates.Count > 0)
            {
                var pick = UnityEngine.Random.Range(0, candidates.Count);
                if (ServerTrySpecial(candidates[pick], now))
                {
                    m_NextSpecialAt = now + SpecialOrderRules.NextDelay(m_Settings, UnityEngine.Random.value);
                    return;
                }
                candidates.RemoveAt(pick);
            }
            // Nobody could ask for anything: look again in a while, not every tick.
            m_NextSpecialAt = now + SalesRules.Hours(0.25f);
        }

        bool ServerTrySpecial(int customerIndex, double now)
        {
            var catalog = GameState.Instance.Catalog;
            var spot = ChooseMeetingSpot();
            var id = m_LastOrderId.Value + 1;
            if (!SpecialOrderRules.TryCreate(id, customerIndex, m_Roster.Get(customerIndex), catalog, now, spot, m_Settings,
                    UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value, out var order,
                    p => Progress.ProgressDirector.IsProductAvailable(p) && IsListed(catalog.IndexOf(p)), Powder.BlendDirector.IsMade))
                return false;
            ServerAddOrder(order);
            return true;
        }

        void ServerAddOrder(Order order)
        {
            m_LastOrderId.Value = order.Id;
            m_Orders.Add(order);
            ServerAddMessage(order.CustomerIndex, MessageKind.OrderRequest, order.Id, order.Price);
        }

        bool HasOpenSpecial()
        {
            for (var i = 0; i < m_Orders.Count; i++)
            {
                if (m_Orders[i].IsSpecial && m_Orders[i].IsOpen)
                    return true;
            }
            return false;
        }

        // ================================================================ saving (version 14)

        /// <summary>Host: the orders the crew has promised to deliver: every special one, and (for a mid-day save) the ordinary
        /// ones whose window is still open. Unanswered ones lapse anyway.</summary>
        public void ServerCaptureSpecial(Days.SaveData data)
        {
            data.NextSpecialOrderAt = m_NextSpecialAt;
            data.SpecialOrders.Clear();
            for (var i = 0; i < m_Orders.Count; i++)
            {
                var o = m_Orders[i];
                if (o.State == OrderState.Accepted && !Runners.RunnerDirector.IsDealerOrder(o.Id) && (o.IsSpecial || o.WindowEnd > GameState.Instance.Now))
                    data.SpecialOrders.Add(Days.SpecialOrderSave.From(m_Orders[i]));
            }
        }

        /// <summary>Host: after <see cref="ServerLoadCustomers"/>, which clears the orders. The customer's text comes again.</summary>
        public void ServerLoadSpecial(Days.SaveData data)
        {
            if (!IsServer)
                return;
            m_NextSpecialAt = data.NextSpecialOrderAt;
            if (data.SpecialOrders == null)
                return;
            foreach (var saved in data.SpecialOrders)
            {
                if (saved == null)
                    continue;
                var order = saved.ToOrder(m_LastOrderId.Value + 1);
                if (order.Quantity > 0 && (order.IsSpecial || order.WindowEnd > GameState.Instance.Now) && m_Roster.Get(order.CustomerIndex) != null
                    && GameState.Instance.Catalog.Get(order.ProductIndex) != null)
                    ServerAddOrder(order);
            }
        }

        // ================================================================ debug (host)

        /// <summary>Host only: a special order from this customer right now (for testing). 0 when they can't ask for anything.</summary>
        public int ServerDebugForceSpecial(int customerIndex) =>
            IsServer && ServerTrySpecial(customerIndex, GameState.Instance.Now) ? m_LastOrderId.Value : 0;
    }
}
