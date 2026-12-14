using System;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>Customers and Pump Dust (0.1.27), on the host. The hook is part of <see cref="CustomerState"/>; the rules are in
    /// <see cref="DustRules"/>.</summary>
    public partial class SalesDirector
    {
        /// <summary>The dose this customer needs: 0 when they aren't hooked.</summary>
        public int WantedDust(int customerIndex) => DustRules.Wanted(GetCustomerState(customerIndex).Hook, m_Settings);

        bool OnSale(ProductDefinition p) =>
            Progress.ProgressDirector.IsProductAvailable(p) && IsListed(GameState.Instance.Catalog.IndexOf(p));

        /// <summary>A hooked customer only looks at what can be made pink, when any of it is for sale.</summary>
        Predicate<ProductDefinition> WhatTheyLookAt(int customerIndex)
        {
            var customer = m_Roster.Get(customerIndex);
            if (customer != null && WantedDust(customerIndex) > 0)
            {
                foreach (var p in customer.WantedProducts)
                    if (p != null && OnSale(p) && Powder.BlendDirector.IsMade(p))
                        return q => OnSale(q) && Powder.BlendDirector.IsMade(q);
            }
            return OnSale;
        }

        /// <summary>Host: a customer got goods with this dose. <paramref name="asked"/> is the dose the order asked for (0: none).</summary>
        void ServerDeliverDust(int customerIndex, int dose, int asked)
        {
            if (customerIndex < 0 || customerIndex >= m_CustomerStates.Count || GameState.Instance == null)
                return;
            var state = m_CustomerStates[customerIndex];
            if (!state.Known)
                return;
            var effect = DustRules.Deliver(ref state, dose, GameState.Instance.Now, m_Settings);
            m_CustomerStates[customerIndex] = state;
            if (effect == DustEffect.Hooked)
                ServerAddMessage(customerIndex, MessageKind.DustHooked, 0, dose);
            else if (effect == DustEffect.WantsScoop)
                ServerAddMessage(customerIndex, MessageKind.DustWantsScoop, 0, dose);
            else if (effect == DustEffect.TooWeak && (asked > 0 || dose > 0))
                ServerAddMessage(customerIndex, MessageKind.DustTooWeak, 0, dose);
        }

        /// <summary>Host: nobody turned up for a customer who was waiting for the pink one.</summary>
        void ServerDustLetDown(int customerIndex, double now)
        {
            var state = m_CustomerStates[customerIndex];
            if (!DustRules.LetDown(ref state, now, m_Settings))
                return;
            m_CustomerStates[customerIndex] = state;
            ServerPanic(customerIndex);
        }

        void ServerTickDust(double now)
        {
            for (var c = 0; c < m_CustomerStates.Count; c++)
            {
                var state = m_CustomerStates[c];
                if (!state.Known || state.Hook <= 0 || now < state.CraveAt || Runners.RunnerDirector.IsEmployed(c))
                    continue;
                var effect = DustRules.Wait(ref state, now, m_Settings);
                m_CustomerStates[c] = state;
                if (effect == DustEffect.Craving)
                    ServerPanic(c);
                else if (effect == DustEffect.OverIt)
                    ServerAddMessage(c, MessageKind.DustOverIt, 0, 0);
            }
        }

        void ServerPanic(int customerIndex)
        {
            ServerAddMessage(customerIndex, MessageKind.DustCraving, 0, 0);
            ServerChangeLoyalty(customerIndex, m_Settings.CravingLoyalty);
            if (Law.HeatDirector.Instance != null)
                Law.HeatDirector.Instance.ServerAddDistrictHeat(m_Settings.CravingDistrictHeat);
        }
    }
}
