using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;

namespace ProteinUnderground.Sales
{
    /// <summary>Selling to a stranger, who may be an undercover officer (<see cref="StrangerNpc"/>).</summary>
    public partial class SalesDirector
    {
        /// <summary>Host: something this player carries that a stranger could ask for, and what they pay. False when there is nothing.</summary>
        internal static bool ServerStrangerWants(PlayerHeat player, out int product, out int quantity, out int price)
        {
            product = quantity = price = 0;
            var state = GameState.Instance;
            var settings = Instance != null ? Instance.m_StreetSettings : null;
            var backpack = FindBackpack(player.NetworkObject);
            var banned = HeatDirector.ContrabandMask();
            if (state == null || settings == null || backpack == null || banned == null)
                return false;
            var slots = backpack.Snapshot();
            var choices = new List<int>();
            for (var p = 0; p < state.Catalog.Count && p < banned.Length; p++)
            {
                var candidate = state.Catalog.Get(p);
                if (candidate != null && banned[p] && candidate.BaseSellPrice > 0 && !PeptideRules.IsAddOn(candidate)
                    && Progress.ProgressDirector.IsProductAvailable(candidate) && SalesRules.CountFresh(slots, p, state.Now) > 0)
                    choices.Add(p);
            }
            if (choices.Count == 0)
                return false;
            product = choices[UnityEngine.Random.Range(0, choices.Count)];
            var most = System.Math.Min(UndercoverRules.MostUnits, SalesRules.CountFresh(slots, product, state.Now));
            quantity = UnityEngine.Random.Range(1, most + 1);
            var wanted = state.Catalog.Get(product);
            price = UndercoverRules.Price(DemandRules.Apply(StreetSaleRules.TotalPrice(wanted, PriceTier.Fair, quantity, settings),
                Days.DayDirector.PriceFactor(wanted)));
            return true;
        }

        /// <summary>Host: the handover came to nothing.</summary>
        internal void ServerStrangerDealOff(ulong seller) => ServerEndHandover(seller);

        /// <summary>Host: the goods change hands. An officer keeps them as evidence and pays nothing.</summary>
        internal bool ServerStrangerDeal(PlayerHeat seller, in StrangerVisit visit, bool officer, out int paid)
        {
            paid = 0;
            var id = seller.OwnerClientId;
            ServerEndHandover(id);
            var state = GameState.Instance;
            var backpack = FindBackpack(seller.NetworkObject);
            var product = state != null ? state.Catalog.Get(visit.Product) : null;
            if (backpack == null || product == null || Gains.PlayerMuscle.ServerBlocksDeal(id, 0f))
                return false;
            var before = backpack.Snapshot();
            var slots = backpack.Snapshot();
            if (!SalesRules.TryTakeFresh(slots, visit.Product, visit.Quantity, state.Now, backpack.SpoilRate, product.ShelfLifeDays, out _))
                return false;
            backpack.ServerApply(slots);
            var law = HeatDirector.Instance;
            if (officer)
            {
                Heist.HeistDirector.ServerRecordSeized(before, slots);
                law?.ServerAddHeat(seller, UndercoverRules.StingHeat);
                return true;
            }
            paid = visit.Price;
            state.AddCash(paid);
            ServerDealDone?.Invoke();
            ServerSold?.Invoke(visit.Product, visit.Quantity, id);
            ServerMarkSale(id, null);
            law?.ServerReportDeal(id, seller.transform.position, Powder.BlendDirector.HeatWeight(product));
            Progress.ProgressDirector.Instance?.ServerOnStreetSale(paid);
            Regime.RegimeDirector.Instance?.ServerResistanceAct(Regime.RepealTask.WinOver);
            if (UnityEngine.Random.value < UndercoverRules.ContactChance)
                ServerPassNumberOn(-1);
            return true;
        }
    }
}
