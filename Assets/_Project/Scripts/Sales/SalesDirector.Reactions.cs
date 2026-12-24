using ProteinUnderground.Law;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Buyers react to a deal. The host picks how (<see cref="DealReactions"/>), makes them stand still for it and tells everyone;
    /// <see cref="ModularNpc"/> acts it out. Nothing is saved and no rule depends on it.
    /// </summary>
    public partial class SalesDirector
    {
        const float k_Nervous = 22f; // metres to the nearest officer
        const ulong k_Nobody = ulong.MaxValue;
        DealMood m_LastMood;

        internal static bool OfficerNear(Vector3 at)
        {
            foreach (var officer in OfficerNpc.All)
                if (officer != null && officer.IsOnDuty && (officer.transform.position - at).sqrMagnitude < k_Nervous * k_Nervous)
                    return true;
            return false;
        }

        /// <summary>Host: a sale went through. <paramref name="seller"/>: who they turn to, or null when they're already on their way.</summary>
        internal void ServerReactToSale(Component buyer, NetworkObject seller, int product, bool pleased)
        {
            if (!buyer || !buyer.TryGetComponent<ModularNpc>(out var body))
                return;
            var mood = DealReactions.Pick(pleased, OfficerNear(buyer.transform.position), body.Size, UnityEngine.Random.value, m_LastMood);
            ServerReact(body, seller, product, mood);
        }

        /// <summary>Host: they don't want it.</summary>
        internal void ServerReactToRefusal(Component buyer, NetworkObject seller)
        {
            if (buyer && buyer.TryGetComponent<ModularNpc>(out var body))
                ServerReact(body, seller, -1, DealMood.Refuse);
        }

        /// <summary>Host: no small talk from them for this long.</summary>
        internal void ServerHush(ModularNpc body, float seconds) => m_QuietUntil[body] = m_SpeaksUntil[body] = Time.time + seconds;

        void ServerReact(ModularNpc body, NetworkObject seller, int product, DealMood mood)
        {
            if (!IsServer || !body.TryGetComponent<NetworkObject>(out var id) || !id.IsSpawned || !InEarshot(body.transform.position))
                return;
            if (mood != DealMood.Refuse) m_LastMood = mood;
            var seconds = DealReactions.Delay + DealReactions.Seconds(mood);
            if (body.TryGetComponent<CustomerNpc>(out var customer))
                customer.ServerHoldFor(seconds);
            m_QuietUntil[body] = m_SpeaksUntil[body] = Time.time + seconds + 1f;
            ReactRpc(id.NetworkObjectId, seller ? seller.NetworkObjectId : k_Nobody, mood, product, (byte)UnityEngine.Random.Range(0, 60));
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void ReactRpc(ulong buyer, ulong seller, DealMood mood, int product, byte line)
        {
            var spawned = NetworkManager.SpawnManager.SpawnedObjects;
            if (!spawned.TryGetValue(buyer, out var body) || !body.TryGetComponent<ModularNpc>(out var npc))
                return;
            var goods = product >= 0 && Economy.GameState.Instance != null ? Economy.GameState.Instance.Catalog.Get(product) : null;
            npc.React(mood, goods != null ? goods.Id : null, DealReactions.Line(mood, line),
                spawned.TryGetValue(seller, out var from) ? from.transform : null);
        }

        // ---------------------------------------------------------------- development builds

        DealMood m_TestMood;

        /// <summary>Host: a citizen in front of the player acts out the next reaction. Nothing is sold.</summary>
        public void ServerTestReaction()
        {
            var me = PlayerHeat.Local;
            var state = Economy.GameState.Instance;
            if (!IsServer || me == null || state == null)
                return;
            foreach (var citizen in CitizenNpc.All)
            {
                if (!citizen || citizen.AlwaysSnitches || !citizen.ServerFreeToFilm || !citizen.Voice
                    || !citizen.ServerDebugBring(me.transform.position + me.transform.forward * 2.2f, me.transform.position))
                    continue;
                m_TestMood = m_TestMood >= DealMood.Refuse ? DealMood.Sniff : m_TestMood + 1;
                var product = 0;
                for (var p = 0; p < state.Catalog.Count; p++)
                    if (state.Catalog.Get(p) != null && state.Catalog.Get(p).BaseSellPrice > 0) { product = p; break; }
                ServerReact(citizen.Voice, me.NetworkObject, m_TestMood == DealMood.Refuse ? -1 : product, m_TestMood);
                return;
            }
            UI.PhoneController.Toast("Street", "Everyone's indoors or busy, or there's no pavement in front of you.", true);
        }
    }
}
