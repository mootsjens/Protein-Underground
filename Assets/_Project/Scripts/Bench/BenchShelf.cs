using System;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Bench
{
    /// <summary>
    /// The garage bench shelf (0.1.10): a shared, packed-only <see cref="InventoryContainer"/> under the workbench, and
    /// the crew's choice whether finished packs go straight onto it. The host writes both; clients send requests.
    /// </summary>
    [RequireComponent(typeof(InventoryContainer))]
    public class BenchShelf : NetworkBehaviour
    {
        [SerializeField] BenchShelfSettings m_Settings;

        readonly NetworkVariable<bool> m_FinishedToShelf = new NetworkVariable<bool>();
        InventoryContainer m_Container;

        public static BenchShelf Instance { get; private set; }
        public static event Action Changed;

        public BenchShelfSettings Settings => m_Settings;
        public InventoryContainer Container => m_Container != null ? m_Container : m_Container = GetComponent<InventoryContainer>();
        /// <summary>Finished packs at a bench near the shelf go onto it instead of into the packer's backpack.</summary>
        public bool FinishedToShelf => m_FinishedToShelf.Value;

        void Awake() => Instance = this;

        public override void OnNetworkSpawn()
        {
            m_FinishedToShelf.OnValueChanged += OnFlagChanged;
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn() => m_FinishedToShelf.OnValueChanged -= OnFlagChanged;

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnFlagChanged(bool previous, bool current) => Changed?.Invoke();

        public void RequestFinishedToShelf(bool on) => FinishedToShelfRpc(on);

        [Rpc(SendTo.Server)]
        void FinishedToShelfRpc(bool on, RpcParams rpcParams = default)
        {
            if (Container.CanBeUsedBy(rpcParams.Receive.SenderClientId))
                m_FinishedToShelf.Value = on;
        }

        /// <summary>
        /// Host, after a unit was packed: when the crew wants finished packs on the shelf and the packer is near it,
        /// the packed goods of that product and cover move from their backpack onto the shelf (what fits).
        /// </summary>
        public void ServerAfterPack(ulong clientId, InventoryContainer backpack, int productIndex, int coverIndex)
        {
            var state = GameState.Instance;
            if (!IsServer || !m_FinishedToShelf.Value || backpack == null || state == null || !InRange(clientId))
                return;
            var from = backpack.Snapshot();
            var to = Container.Snapshot();
            if (BenchShelfRules.SendToShelf(from, to, BenchShelfRules.FinishedPackSlots(from, productIndex, coverIndex), state.Now, state.Catalog) > 0)
            {
                backpack.ServerApply(from);
                Container.ServerApply(to);
            }
        }

        bool InRange(ulong clientId)
        {
            var range = m_Settings != null ? m_Settings.PackingRange : 6f;
            return NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                   && InteractionRules.IsWithin(client.PlayerObject.transform.position, transform.position, range);
        }

        // ---- saves (host) ----

        public void ServerLoad(bool finishedToShelf)
        {
            if (IsServer)
                m_FinishedToShelf.Value = finishedToShelf;
        }
    }
}
