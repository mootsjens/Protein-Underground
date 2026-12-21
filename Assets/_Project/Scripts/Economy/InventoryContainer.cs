using System;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    public enum ContainerKind
    {
        Backpack,
        Fridge,
        /// <summary>An open shelf (the garage bench shelf, 0.1.10): normal spoiling.</summary>
        Shelf,
        /// <summary>The loose floorboard at home (0.1.30): normal spoiling, and raids overlook it at first.</summary>
        Stash,
        /// <summary>The bag a dealer carries: normal spoiling, goods only, and it goes where they go.</summary>
        Dealer,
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
        [Tooltip("Extra slots that exist but stay locked until they are unlocked (a Toned player's backpack).")]
        [SerializeField] int m_LockedExtraSlots;
        [Tooltip("Slots for a container other than the backpack or the fridge (0: the game settings decide).")]
        [SerializeField] int m_SlotCount;
        [Tooltip("Only empty packaging (wrappers) may go in: the garage bench shelf.")]
        [SerializeField] bool m_PackagingOnly;

        NetworkList<ItemStack> m_Slots;
        readonly NetworkVariable<int> m_UsableSlots = new NetworkVariable<int>(-1);

        public ContainerKind Kind => m_Kind;
        public bool PackagingOnly => m_PackagingOnly;

        /// <summary>Whether this stack may go in (the bench shelf takes empty packaging only, no goods).</summary>
        public bool Accepts(ItemStack stack)
        {
            if (m_Kind == ContainerKind.Dealer)
                return GameState.Instance != null && GameState.Instance.Catalog.Get(stack.ProductIndex) is { BaseSellPrice: > 0 };
            if (!m_PackagingOnly)
                return true;
            var director = Law.DisguiseDirector.Instance;
            var state = GameState.Instance;
            return director != null && state != null
                   && Bench.BenchShelfRules.IsPackaging(stack, director.WrapperProducts(state.Catalog), director.StoreWrapperProducts(state.Catalog));
        }
        public string DisplayName => m_DisplayName;
        /// <summary>Every slot, locked ones included.</summary>
        public int Capacity => m_Slots != null ? m_Slots.Count : 0;
        /// <summary>Slots that take goods right now (the rest are locked).</summary>
        public int UsableSlots => m_UsableSlots.Value < 0 ? Capacity : Mathf.Min(m_UsableSlots.Value, Capacity);
        /// <summary>The slots a container has without any extras.</summary>
        public int BaseSlots => Mathf.Max(0, Capacity - Mathf.Max(0, m_LockedExtraSlots));
        public bool IsOverloaded => GameState.Instance != null && InventoryRules.IsOverloaded(Snapshot(), UsableSlots, GameState.Instance.Catalog);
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
                return (settings != null ? settings.FridgeSpoilRate : 0.25f) * Progress.ProgressDirector.FridgeMultiplier;
            }
        }

        void Awake() => m_Slots = new NetworkList<ItemStack>();

        public override void OnNetworkSpawn()
        {
            m_Slots.OnListChanged += OnListChanged;
            m_UsableSlots.OnValueChanged += OnUsableChanged;
            if (IsServer && m_Slots.Count == 0)
            {
                var capacity = ConfiguredCapacity();
                var extra = Mathf.Max(0, m_LockedExtraSlots);
                for (var i = 0; i < capacity + extra; i++)
                    m_Slots.Add(ItemStack.Empty);
                m_UsableSlots.Value = extra > 0 ? capacity : -1;
            }
            if (m_Kind == ContainerKind.Backpack && IsOwner)
                LocalBackpack = this;
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            m_Slots.OnListChanged -= OnListChanged;
            m_UsableSlots.OnValueChanged -= OnUsableChanged;
            if (LocalBackpack == this)
                LocalBackpack = null;
        }

        int ConfiguredCapacity()
        {
            if (m_SlotCount > 0)
                return m_SlotCount;
            var settings = GameState.Instance != null ? GameState.Instance.Settings : null;
            if (settings == null)
                return m_Kind == ContainerKind.Fridge ? 12 : 6;
            return m_Kind == ContainerKind.Fridge ? settings.FridgeSlots : settings.BackpackSlots;
        }

        void OnListChanged(NetworkListEvent<ItemStack> change) => Changed?.Invoke();
        void OnUsableChanged(int previous, int current) => Changed?.Invoke();

        /// <summary>Server only: unlocks or locks the extra slots. Goods already in a locked slot stay there.</summary>
        public void ServerSetUsableSlots(int usable)
        {
            if (IsServer)
                m_UsableSlots.Value = Mathf.Clamp(usable, 0, Capacity);
        }

        public ItemStack Get(int index) => index >= 0 && index < Capacity ? m_Slots[index] : ItemStack.Empty;

        public ItemStack[] Snapshot()
        {
            var copy = new ItemStack[Capacity];
            for (var i = 0; i < copy.Length; i++)
                copy[i] = m_Slots[i];
            return copy;
        }

        /// <summary>Server only. Writes back the slots that differ.</summary>
        /// <summary>Host: the spoil rate changed (a better fridge): every stack keeps the fresh days it has left.</summary>
        public void ServerRebase(float fromRate, float toRate, double now)
        {
            if (!IsServer)
                return;
            for (var i = 0; i < m_Slots.Count; i++)
            {
                var stack = m_Slots[i];
                if (stack.IsEmpty || Spoilage.IsSpoiled(stack, now))
                    continue;
                stack.SpoilAt = Spoilage.Rebase(stack.SpoilAt, now, fromRate, toRate);
                m_Slots[i] = stack;
            }
        }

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
            if (target == null || target == this || !CanBeUsedBy(sender) || !target.CanBeUsedBy(sender) || !target.Accepts(Get(slot))
                || Raids.RaidDirector.Blocks(this) || Raids.RaidDirector.Blocks(target)) // officers are going through it
                return;

            var state = GameState.Instance;
            if (state == null)
                return;
            var from = Snapshot();
            var to = target.Snapshot();
            if (!InventoryRules.TryMove(from, slot, to, state.Now, SpoilRate, target.SpoilRate, state.Catalog, target.UsableSlots))
                return;
            ServerApply(from);
            target.ServerApply(to);
            Runners.RunnerDirector.ServerBagTouched(this);
            Runners.RunnerDirector.ServerBagTouched(target);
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

        // Keep network storage spawned for save/load, but inaccessible until its furniture is installed.
        public bool Installed
        {
            get
            {
                if (m_Kind == ContainerKind.Dealer)
                    return false; // not part of any room: raids and inspections search the dealer, not the furniture
                var piece = GetComponentInParent<Base.Furniture>(true);
                return !piece || piece.Available;
            }
        }

        /// <summary>Server side: a backpack only by its owner, a shared container only from close by.</summary>
        public bool CanBeUsedBy(ulong clientId)
        {
            if (m_Kind == ContainerKind.Backpack)
                return OwnerClientId == clientId;
            if (m_Kind == ContainerKind.Dealer && !Runners.RunnerDirector.BagOpen(this))
                return false;
            return (Installed || m_Kind == ContainerKind.Dealer) && InteractionRules.IsClientInRange(NetworkManager, clientId, transform.position);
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
