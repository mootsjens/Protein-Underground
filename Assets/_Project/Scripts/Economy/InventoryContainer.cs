using System;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    public enum ContainerKind
    {
        Backpack,
        Fridge,
    }

    /// <summary>
    /// A host-owned list of item stacks: a player's backpack (on the player prefab) or a shared
    /// storage container such as the garage fridge (in the scene). Clients only send requests;
    /// the host checks them with <see cref="InventoryRules"/> and writes the list.
    /// </summary>
    public class InventoryContainer : NetworkBehaviour
    {
        [SerializeField] ContainerKind m_Kind = ContainerKind.Backpack;
        [SerializeField] string m_DisplayName = "Backpack";

        NetworkList<ItemStack> m_Slots;

        public ContainerKind Kind => m_Kind;
        public string DisplayName => m_DisplayName;
        public int Capacity => m_Slots != null ? m_Slots.Count : 0;
        public event Action Changed;

        /// <summary>The local player's backpack.</summary>
        public static InventoryContainer LocalBackpack { get; private set; }

        public float SpoilRate
        {
            get
            {
                if (m_Kind != ContainerKind.Fridge)
                    return Spoilage.NormalRate;
                var settings = GameState.Instance != null ? GameState.Instance.Settings : null;
                return settings != null ? settings.FridgeSpoilRate : 0.25f;
            }
        }

        void Awake() => m_Slots = new NetworkList<ItemStack>();

        public override void OnNetworkSpawn()
        {
            m_Slots.OnListChanged += OnListChanged;
            if (IsServer && m_Slots.Count == 0)
            {
                var capacity = ConfiguredCapacity();
                for (var i = 0; i < capacity; i++)
                    m_Slots.Add(ItemStack.Empty);
            }
            if (m_Kind == ContainerKind.Backpack && IsOwner)
                LocalBackpack = this;
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            m_Slots.OnListChanged -= OnListChanged;
            if (LocalBackpack == this)
                LocalBackpack = null;
        }

        int ConfiguredCapacity()
        {
            var settings = GameState.Instance != null ? GameState.Instance.Settings : null;
            if (settings == null)
                return m_Kind == ContainerKind.Fridge ? 12 : 6;
            return m_Kind == ContainerKind.Fridge ? settings.FridgeSlots : settings.BackpackSlots;
        }

        void OnListChanged(NetworkListEvent<ItemStack> change) => Changed?.Invoke();

        public ItemStack Get(int index) => index >= 0 && index < Capacity ? m_Slots[index] : ItemStack.Empty;

        public ItemStack[] Snapshot()
        {
            var copy = new ItemStack[Capacity];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = m_Slots[i];
            return copy;
        }

        /// <summary>Server only. Writes back the slots that differ.</summary>
        public void ServerApply(ItemStack[] slots)
        {
            if (!IsServer || slots.Length != Capacity)
                return;
            for (var i = 0; i < slots.Length; i++)
            {
                if (!m_Slots[i].Equals(slots[i]))
                    m_Slots[i] = slots[i];
            }
        }

        // ---- Requests from clients ----

        public void RequestMoveTo(int slot, InventoryContainer target)
        {
            if (target != null)
                MoveRpc(slot, target.NetworkObject);
        }

        public void RequestDiscard(int slot) => DiscardRpc(slot);

        [Rpc(SendTo.Server)]
        void MoveRpc(int slot, NetworkObjectReference targetRef, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!targetRef.TryGet(out var targetObject))
                return;
            var target = targetObject.GetComponent<InventoryContainer>();
            if (target == null || target == this || !CanBeUsedBy(sender) || !target.CanBeUsedBy(sender))
                return;

            var state = GameState.Instance;
            if (state == null)
                return;
            var from = Snapshot();
            var to = target.Snapshot();
            if (!InventoryRules.TryMove(from, slot, to, state.Now, SpoilRate, target.SpoilRate, state.Catalog))
                return;
            ServerApply(from);
            target.ServerApply(to);
        }

        [Rpc(SendTo.Server)]
        void DiscardRpc(int slot, RpcParams rpcParams = default)
        {
            var state = GameState.Instance;
            if (state == null || !CanBeUsedBy(rpcParams.Receive.SenderClientId))
                return;
            var slots = Snapshot();
            if (InventoryRules.TryDiscardSpoiled(slots, slot, state.Now))
                ServerApply(slots);
        }

        /// <summary>Server side: a backpack only by its owner, a shared container only from close by.</summary>
        public bool CanBeUsedBy(ulong clientId)
        {
            if (m_Kind == ContainerKind.Backpack)
                return OwnerClientId == clientId;
            return InteractionRules.IsClientInRange(NetworkManager, clientId, transform.position);
        }
    }

    /// <summary>Server-side distance checks for requests from clients.</summary>
    public static class InteractionRules
    {
        public static bool IsClientInRange(NetworkManager manager, ulong clientId, Vector3 point)
        {
            if (manager == null || !manager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return false;
            var settings = GameState.Instance != null ? GameState.Instance.Settings : null;
            var range = settings != null ? settings.InteractRange + settings.InteractRangeTolerance : 4.5f;
            return IsWithin(client.PlayerObject.transform.position, point, range);
        }

        /// <summary>Distance on the ground plane plus a little height, so tall objects still count.</summary>
        public static bool IsWithin(Vector3 player, Vector3 point, float range)
        {
            var flat = new Vector2(player.x - point.x, player.z - point.z).magnitude;
            var height = Mathf.Max(0f, Mathf.Abs(player.y - point.y) - 2f);
            return flat <= range && height <= range;
        }
    }
}
