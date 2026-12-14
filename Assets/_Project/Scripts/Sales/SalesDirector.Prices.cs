using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;

namespace ProteinUnderground.Sales
{
    /// <summary>The crew's own prices (0.1.26): on Flexlist per product, and any price in answer to a text.</summary>
    public partial class SalesDirector
    {
        // Per catalog index: the price per unit on Flexlist, 0 for the normal price. The host is the only writer.
        NetworkList<int> m_ListPrices;

        void OnListPricesChanged(NetworkListEvent<int> e) => Changed?.Invoke();

        /// <summary>What a unit normally sells for today, with the day's demand in it.</summary>
        public static int NormalPrice(ProductDefinition product) =>
            product == null ? 0 : DemandRules.Apply(product.BaseSellPrice, Days.DayDirector.PriceFactor(product));

        /// <summary>The price the crew set on Flexlist, or 0 when it's the normal price.</summary>
        public int CustomPrice(int productIndex) =>
            m_ListPrices != null && productIndex >= 0 && productIndex < m_ListPrices.Count ? m_ListPrices[productIndex] : 0;

        /// <summary>The price on Flexlist: the crew's own, or the normal price.</summary>
        public int ListPrice(int productIndex)
        {
            var custom = CustomPrice(productIndex);
            return custom > 0 ? custom : NormalPrice(GameState.Instance != null ? GameState.Instance.Catalog.Get(productIndex) : null);
        }

        /// <summary>0-1: how likely a customer who wants this orders it at the price on Flexlist.</summary>
        public float ListBuyChance(int productIndex) => PriceRules.BuyChance(ListPrice(productIndex),
            NormalPrice(GameState.Instance != null ? GameState.Instance.Catalog.Get(productIndex) : null), m_Settings);

        /// <summary>0-1: how likely this customer says yes to that price for their order.</summary>
        public float CounterChance(in Order order, int price)
        {
            var customer = m_Roster.Get(order.CustomerIndex);
            var state = GetCustomerState(order.CustomerIndex);
            return customer == null ? 0f : DustRules.Eager(PriceRules.CounterChance(price, order.Price, NormalTotal(order),
                customer.HaggleTolerance, state.Loyalty, m_Settings), state.Hook, m_Settings);
        }

        static int NormalTotal(in Order order) =>
            NormalPrice(GameState.Instance != null ? GameState.Instance.Catalog.Get(order.ProductIndex) : null) * order.Quantity;

        // ================================================================ requests (clients)

        /// <summary>Sets a product's price on Flexlist; 0 goes back to the normal price.</summary>
        public void RequestListPrice(int productIndex, int price) => ListPriceRpc(productIndex, price);

        /// <summary>Asks a customer for another price for their order. Once per order.</summary>
        public void RequestCounter(int orderId, int price) => CounterRpc(orderId, price);

        [Rpc(SendTo.Server)]
        void ListPriceRpc(int productIndex, int price)
        {
            if (!SellableProducts().Contains(productIndex))
                return;
            var product = GameState.Instance.Catalog.Get(productIndex);
            while (m_ListPrices.Count <= productIndex)
                m_ListPrices.Add(0);
            var clean = PriceRules.CleanListPrice(price, NormalPrice(product), product.BaseSellPrice, m_Settings);
            if (m_ListPrices[productIndex] != clean)
                m_ListPrices[productIndex] = clean;
        }

        [Rpc(SendTo.Server)]
        void CounterRpc(int orderId, int price)
        {
            var index = FindOrderIndex(orderId);
            if (index < 0)
                return;
            var order = m_Orders[index];
            var outcome = SalesRules.ResolveCounter(ref order, price, CounterChance(order, price), UnityEngine.Random.value);
            if (outcome == CounterOutcome.Invalid)
                return;
            m_Orders[index] = order;
            ServerAddMessage(order.CustomerIndex, outcome == CounterOutcome.Accepted ? MessageKind.CounterAccepted
                : outcome == CounterOutcome.Refused ? MessageKind.CounterRefused : MessageKind.CounterWalkedAway, order.Id,
                outcome == CounterOutcome.WalkedAway ? price : order.Price);
            if (outcome == CounterOutcome.WalkedAway)
                ServerChangeLoyalty(order.CustomerIndex, m_Settings.LoyaltyDeclined);
        }

        // ================================================================ saving (version 15)

        public void ServerCapturePrices(Days.SaveData data)
        {
            data.ListPrices.Clear();
            for (var i = 0; i < m_ListPrices.Count; i++)
                data.ListPrices.Add(m_ListPrices[i]);
        }

        public void ServerLoadPrices(List<int> prices)
        {
            if (!IsServer)
                return;
            m_ListPrices.Clear();
            if (prices == null)
                return;
            foreach (var price in prices)
                m_ListPrices.Add(price > 0 ? price : 0);
        }
    }
}
