using System.Collections.Generic;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    public partial class SalesDirector
    {
        readonly Dictionary<int, HomeBell> m_Homes = new();

        void FindHomes()
        {
            if (!m_Roster) return;
            var doors = new Dictionary<string, (Doorway door, float height)>();
            var list = new List<Doorway>();
            foreach (var house in FindObjectsByType<ModularHouse>())
            {
                list.Clear();
                house.AddDoorways(list);
                doors[house.name] = (list[0], house.porch == ModularHouse.Porch.None ? 0 : .18f);
            }
            foreach (var estate in FindObjectsByType<ModularEstate>())
            {
                list.Clear();
                estate.AddDoorways(list);
                if (list.Count > 0) doors[estate.name] = (list[0], .48f);
            }
            var first = new Dictionary<string, HomeBell>();
            for (int i = 0; i < m_Roster.Count; i++)
            {
                var address = m_Roster.Get(i)?.HomeAddress;
                if (string.IsNullOrEmpty(address) || !doors.TryGetValue(address, out var place)) continue;
                var bell = HomeBell.Install(i, address, place.door, place.height, first.GetValueOrDefault(address));
                first[address] = bell;
                m_Homes.Add(i, bell);
                bell.Refresh(this);
            }
        }

        void ClearHomes()
        {
            foreach (var bell in m_Homes.Values)
                if (bell) Destroy(bell.gameObject);
            m_Homes.Clear();
        }

        internal bool DeliveryHome(in Order order, out HomeBell home)
        {
            home = null;
            return order.IsDelivery && m_Homes.TryGetValue(order.CustomerIndex, out home) && home;
        }

        [Rpc(SendTo.Server)]
        internal void RingRpc(int orderId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!TryGetOrder(orderId, out var order) || !DeliveryHome(order, out var home) || !home.Available
                || !NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || !client.PlayerObject
                || HeatDirector.FindPlayer(sender)?.IsBusy == true) return;
            var delta = client.PlayerObject.transform.position - home.transform.position;
            if (delta.sqrMagnitude > 3.6f * 3.6f || Vector3.Dot(delta, home.transform.forward) < 0) return;
            var npc = CustomerNpc.Find(order.CustomerIndex);
            if (npc) npc.ServerRing(order);
        }

        void ApplyDeliveryTip(in Order order, ref DealOutcome outcome)
        {
            if (!DeliveryHome(order, out var home)) return;
            var amount = SalesRules.DeliveryTip(order, home.Address, outcome.Late);
            outcome.Tip += amount;
            outcome.Payment += amount;
        }

        void CheckNeighbours(ulong sender, Vector3 position)
        {
            var law = HeatDirector.Instance;
            var player = HeatDirector.FindPlayer(sender);
            if (!law || !player || !m_Citizens) return;
            foreach (var citizen in FindObjectsByType<CitizenNpc>())
            {
                if (citizen.AtDoor || !citizen.IsSpawned) continue;
                var profile = m_Citizens.Get(citizen.CitizenIndex);
                if (profile == null || profile.RegimeLoyalty < .5f) continue;
                var eye = citizen.transform.position + Vector3.up * 1.55f;
                var target = position + Vector3.up * 1.25f;
                var delta = target - eye;
                if (delta.sqrMagnitude > 225f || Vector3.Dot(delta.normalized, citizen.transform.forward) < .35f) continue;
                if (Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(player.transform.root)) continue;
                var key = BuyerGrowth.CitizenKey(citizen.CitizenIndex);
                float trust = MemoryOf(key).TradeModifier(Economy.GameState.Instance.Now);
                if (Random.value > profile.RegimeLoyalty * (1 - 2 * trust)) continue;
                ServerRemember(key, Encounter.Reported);
                law.ServerAddHeat(player, law.Settings.DealSeenHeat);
                ReportedRpc(RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void ReportedRpc(RpcParams rpcParams) =>
            UI.PhoneController.Toast("Neighbour watch", "Someone saw the handover and reported you. Heat increased.", true);
    }
}
