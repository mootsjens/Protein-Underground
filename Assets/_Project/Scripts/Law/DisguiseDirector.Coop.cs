using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>The Green Leaf Co-op (0.1.29): everything comes from Cashier Fern's counter, one basket at a time.</summary>
    public partial class DisguiseDirector
    {
        [Tooltip("Cashier Fern's counter (for the host's distance check).")]
        [SerializeField] Transform m_CoopCounter;

        /// <summary>Raised on the client that asked: the answer, and whether Fern noticed how much they bought.</summary>
        public static event Action<PurchaseResult, bool> CoopAnswered;

        /// <summary>Groceries the local player has bought today, as far as the host told them.</summary>
        public int LocalBoughtToday => GameState.Instance != null && m_LocalBought.day == GameState.Instance.Day ? m_LocalBought.units : 0;
        (int day, int units) m_LocalBought;

        /// <summary>What Fern sells, in the same order on every machine: the groceries by cover, then the baking aisle.</summary>
        public List<ShopItem> CoopItems()
        {
            var items = new List<ShopItem>();
            for (var i = 0; i < m_Covers.Length; i++)
            {
                var cover = GetCover(i);
                if (cover == null || cover.Grocery == null)
                    continue;
                var hides = cover.Product != null ? cover.Product.DisplayName.ToLowerInvariant() : "goods";
                var price = GroceryBundlePrice(i);
                items.Add(new ShopItem
                {
                    Product = cover.Grocery,
                    Section = "Packaging",
                    Line = $"Hides {hides}",
                    PackSize = cover.GroceryBundle,
                    Price = price,
                    Raised = price > cover.GroceryPrice * cover.GroceryBundle,
                    IsPackaging = true,
                });
            }
            var blend = Powder.BlendDirector.Instance != null ? Powder.BlendDirector.Instance.Settings : null;
            if (blend == null)
                return items;
            foreach (var additive in blend.Additives)
                if (additive != null && additive.InStore && additive.Product != null)
                    items.Add(new ShopItem { Product = additive.Product, Section = "Baking aisle", Line = additive.Line, Price = additive.Product.BuyPrice });
            return items;
        }

        public void RequestCoopStatus() => CoopStatusRpc();
        public void RequestCoopCheckout(int[] basket) => CoopCheckoutRpc(basket);

        [Rpc(SendTo.Server)]
        void CoopStatusRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            CoopBoughtRpc(ServerBoughtToday(sender), RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void CoopCheckoutRpc(int[] basket, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerCoopCheckout(sender, basket, out var noticed);
            CoopBoughtRpc(ServerBoughtToday(sender), RpcTarget.Single(sender, RpcTargetUse.Temp));
            CoopAnswerRpc((int)result, noticed, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        int ServerBoughtToday(ulong clientId) =>
            GameState.Instance != null && m_BoughtToday.TryGetValue(clientId, out var bought) && bought.day == GameState.Instance.Day ? bought.units : 0;

        PurchaseResult ServerCoopCheckout(ulong sender, int[] basket, out bool noticed)
        {
            noticed = false;
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            if (state == null || backpack == null || m_GrocerySettings == null || m_CoopCounter == null)
                return PurchaseResult.InvalidProduct;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, m_CoopCounter.position))
                return PurchaseResult.TooFarAway;
            var items = CoopItems();
            var slots = backpack.Snapshot();
            // A legal shop (the Cashless Wellness Act): NutriPay first, cash at the surcharge, and Fern reports cash.
            var result = ShopRules.TryCheckout(items, basket, slots, state.LegalPower, state.Catalog, state.Now, backpack.SpoilRate, backpack.UsableSlots, out var cost);
            if (result != PurchaseResult.Ok)
                return result;
            switch (state.TrySpendLegal(cost, sender))
            {
                case LegalPayResult.CashRefused: return PurchaseResult.CashRefused;
                case LegalPayResult.NotEnough: return PurchaseResult.NotEnoughMoney;
            }
            backpack.ServerApply(slots);

            for (var i = 0; i < items.Count; i++)
                if (basket[i] > 0 && !items[i].IsPackaging)
                    Powder.BlendDirector.Instance?.ServerGotAdditive();
            var units = ShopRules.PackagingUnits(items, basket);
            if (units == 0)
                return result;
            ServerGroceryBought?.Invoke();
            var before = ServerBoughtToday(sender);
            m_BoughtToday[sender] = (state.Day, before + units);
            noticed = GroceryRules.Noticed(before, units, m_GrocerySettings);
            if (noticed)
                HeatDirector.Instance?.ServerAddHeat(HeatDirector.FindPlayer(sender), GroceryRules.BuyHeat(before, units, m_GrocerySettings));
            return result;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void CoopBoughtRpc(int units, RpcParams rpcParams) => m_LocalBought = (GameState.Instance != null ? GameState.Instance.Day : 0, units);

        [Rpc(SendTo.SpecifiedInParams)]
        void CoopAnswerRpc(int result, bool noticed, RpcParams rpcParams) => CoopAnswered?.Invoke((PurchaseResult)result, noticed);
    }
}
