using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    public enum CoverRequestResult : byte
    {
        Bought,
        Packed,
        NothingToPack,
        NotEnoughCash,
        TooFar,
        Invalid,
        /// <summary>The backpack has no room for the empty wrappers.</summary>
        NoRoom,
        /// <summary>Hand wrapping started (count = the slot).</summary>
        WrapStarted,
        /// <summary>Hand wrapping finished (count = units wrapped).</summary>
        Wrapped,
        /// <summary>Hand wrapping stopped before it finished.</summary>
        WrapCancelled,
        /// <summary>Not enough empty wrappers of the right kind in the backpack.</summary>
        NeedWrappers,
        /// <summary>Busy being searched, jailed or already wrapping.</summary>
        Busy,
    }

    /// <summary>
    /// Host-owned disguise state: the Ministry's flag level for each cover, and anyone wrapping goods by hand.
    /// Empty wrappers (tofu boxes, oat-milk cartons) are ordinary backpack items bought at the crates. Only a
    /// stack that has been wrapped is disguised: at the garage workbench every stack is wrapped at once, and
    /// anywhere else a player holds the wrap button for a few seconds per unit. Clients only ask.
    /// </summary>
    public class DisguiseDirector : NetworkBehaviour
    {
        const float k_TickSeconds = 1f;

        [SerializeField] CoverDefinition[] m_Covers = new CoverDefinition[0];
        [Tooltip("Where each cover is sold, by cover index (for the host's distance check).")]
        [SerializeField] Transform[] m_Stalls = new Transform[0];
        [SerializeField] Transform m_PackingBench;

        NetworkList<float> m_Flags;
        double m_LastDecayAt = double.NaN;
        float m_NextTick;

        class WrapJob
        {
            public int Slot;
            public int ProductIndex;
            public int Quantity;
            public float EndsAt;
            public Vector3 Start;
        }

        readonly Dictionary<ulong, WrapJob> m_Wrapping = new Dictionary<ulong, WrapJob>();
        readonly List<ulong> m_Finished = new List<ulong>();

        public static DisguiseDirector Instance { get; private set; }

        public int CoverCount => m_Covers.Length;
        public CoverDefinition GetCover(int index) => index >= 0 && index < m_Covers.Length ? m_Covers[index] : null;
        public float Flag(int index) => index >= 0 && index < m_Flags.Count ? m_Flags[index] : 0f;
        public float EffectiveProtection(int index) => DisguiseRules.EffectiveProtection(GetCover(index), Flag(index));

        /// <summary>Host: whether a player is wrapping goods by hand right now (officers who see it get suspicious).</summary>
        public bool IsWrapping(ulong clientId) => m_Wrapping.ContainsKey(clientId);

        public event Action Changed;
        /// <summary>Raised on the client that asked, with the host's answer, a cover index and a count.</summary>
        public static event Action<CoverRequestResult, int, int> RequestAnswered;
        /// <summary>Raised on every peer when the Ministry starts noticing a cover.</summary>
        public static event Action<int> CoverFlagged;
        /// <summary>Host only: stacks wrapped (at the workbench or by hand).</summary>
        public static event Action<int> ServerPacked;

        /// <summary>What a bundle of a cover costs right now (decrees can raise it).</summary>
        public int BundlePrice(int index)
        {
            var cover = GetCover(index);
            return cover == null ? 0 : Regime.RegimeModifiers.ScaledPrice(cover.Price * cover.BundleSize, Regime.RegimeDirector.Modifiers.CoverPriceMultiplier(cover));
        }

        /// <summary>The blender licence: dollars per stack packed (0 without the decree).</summary>
        public int PackFeePerStack => Regime.RegimeDirector.Modifiers.PackFeePerStack;

        void Awake()
        {
            Instance = this;
            m_Flags = new NetworkList<float>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Flags.OnListChanged += OnFlagsChanged;
            if (IsServer)
            {
                m_Flags.Clear();
                for (var i = 0; i < m_Covers.Length; i++)
                    m_Flags.Add(0f);
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Flags.OnListChanged -= OnFlagsChanged;
            m_Wrapping.Clear();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnFlagsChanged(NetworkListEvent<float> e) => Changed?.Invoke();

        /// <summary>Effective protection of every cover right now, by cover index.</summary>
        public float[] Protections()
        {
            var result = new float[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = EffectiveProtection(i);
            return result;
        }

        /// <summary>Each cover's product (what it hides) by cover index; -1 if unknown.</summary>
        public int[] CoverProducts(ProductCatalog catalog)
        {
            var result = new int[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = m_Covers[i] != null && catalog != null ? catalog.IndexOf(m_Covers[i].Product) : -1;
            return result;
        }

        /// <summary>Each cover's empty-wrapper product by cover index; -1 if unknown.</summary>
        public int[] WrapperProducts(ProductCatalog catalog)
        {
            var result = new int[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = m_Covers[i] != null && m_Covers[i].Wrapper != null && catalog != null ? catalog.IndexOf(m_Covers[i].Wrapper) : -1;
            return result;
        }

        /// <summary>The cover whose empty wrapper is this product, or null.</summary>
        public CoverDefinition CoverOfWrapper(ProductDefinition product)
        {
            if (product == null)
                return null;
            foreach (var cover in m_Covers)
            {
                if (cover != null && cover.Wrapper == product)
                    return cover;
            }
            return null;
        }

        static HeatSettings Settings => HeatDirector.Instance != null ? HeatDirector.Instance.Settings : null;

        // ================================================================ requests

        public void RequestBuy(int coverIndex) => BuyRpc(coverIndex);

        public void RequestPack() => PackRpc();

        /// <summary>Starts wrapping one backpack stack by hand (hold the wrap button).</summary>
        public void RequestStartWrap(int slot) => StartWrapRpc(slot);

        public void RequestCancelWrap() => CancelWrapRpc();

        [Rpc(SendTo.Server)]
        void BuyRpc(int coverIndex, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerBuy(sender, coverIndex, out var count);
            AnswerRpc(result, coverIndex, count, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        CoverRequestResult ServerBuy(ulong sender, int coverIndex, out int count)
        {
            count = 0;
            var cover = GetCover(coverIndex);
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            if (cover == null || cover.Wrapper == null || state == null || backpack == null)
                return CoverRequestResult.Invalid;
            if (coverIndex < m_Stalls.Length && m_Stalls[coverIndex] != null &&
                !InteractionRules.IsClientInRange(NetworkManager, sender, m_Stalls[coverIndex].position))
                return CoverRequestResult.TooFar;
            var wrapper = state.Catalog.IndexOf(cover.Wrapper);
            var slots = backpack.Snapshot();
            var spoilAt = Spoilage.SpoilTimeForNew(state.Now, cover.Wrapper.ShelfLifeDays, backpack.SpoilRate);
            if (!InventoryRules.TryAdd(slots, wrapper, cover.BundleSize, spoilAt, state.Now, state.Catalog, 0, backpack.UsableSlots))
                return CoverRequestResult.NoRoom;
            if (!state.TrySpend(BundlePrice(coverIndex)))
                return CoverRequestResult.NotEnoughCash;
            backpack.ServerApply(slots);
            count = cover.BundleSize;
            return CoverRequestResult.Bought;
        }

        [Rpc(SendTo.Server)]
        void PackRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerPack(sender, out var packed);
            AnswerRpc(result, -1, packed, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void StartWrapRpc(int slot, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerStartWrap(sender, slot, out var coverIndex);
            AnswerRpc(result, coverIndex, slot, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void CancelWrapRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (m_Wrapping.Remove(sender))
                AnswerRpc(CoverRequestResult.WrapCancelled, -1, 0, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(CoverRequestResult result, int coverIndex, int count, RpcParams rpcParams) =>
            RequestAnswered?.Invoke(result, coverIndex, count);

        [Rpc(SendTo.Everyone)]
        void CoverFlaggedRpc(int coverIndex) => CoverFlagged?.Invoke(coverIndex);

        InventoryContainer FindBackpack(ulong clientId) =>
            NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                ? HeatDirector.FindBackpack(client.PlayerObject)
                : null;

        CoverRequestResult ServerPack(ulong sender, out int packed)
        {
            packed = 0;
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            if (state == null || backpack == null)
                return CoverRequestResult.Invalid;
            if (m_PackingBench != null && !InteractionRules.IsClientInRange(NetworkManager, sender, m_PackingBench.position))
                return CoverRequestResult.TooFar;
            if (m_Wrapping.ContainsKey(sender))
                return CoverRequestResult.Busy;

            var slots = backpack.Snapshot();
            var uses = DisguiseRules.Pack(slots, CoverProducts(state.Catalog), WrapperProducts(state.Catalog), state.Now);
            foreach (var used in uses)
                packed += used;
            if (packed == 0)
            {
                return NeedsWrappers(backpack.Snapshot(), state) ? CoverRequestResult.NeedWrappers : CoverRequestResult.NothingToPack;
            }
            if (!ServerCommit(backpack, slots, uses, packed))
            {
                packed = 0;
                return CoverRequestResult.NotEnoughCash;
            }
            return CoverRequestResult.Packed;
        }

        /// <summary>Whether something could be wrapped if only there were enough empty wrappers.</summary>
        bool NeedsWrappers(ItemStack[] slots, GameState state)
        {
            var covers = CoverProducts(state.Catalog);
            var wrappers = WrapperProducts(state.Catalog);
            for (var i = 0; i < slots.Length; i++)
            {
                if (DisguiseRules.CheckWrap(slots, i, covers, wrappers, state.Now, out _) == DisguiseRules.WrapCheck.NeedWrappers)
                    return true;
            }
            return false;
        }

        /// <summary>Charges the blender licence, applies the wrapped backpack and raises the Ministry flags.</summary>
        bool ServerCommit(InventoryContainer backpack, ItemStack[] slots, int[] uses, int stacks)
        {
            var state = GameState.Instance;
            var fee = stacks * PackFeePerStack;
            if (fee > 0 && !state.TrySpend(fee))
                return false;
            backpack.ServerApply(slots);
            ServerPacked?.Invoke(stacks);
            for (var i = 0; i < uses.Length; i++)
            {
                if (uses[i] == 0)
                    continue;
                var before = m_Flags[i];
                var after = DisguiseRules.AddUses(before, uses[i], m_Covers[i].FlagPerUse * Regime.RegimeDirector.Modifiers.FlagMultiplier(m_Covers[i]));
                m_Flags[i] = after;
                if (DisguiseRules.CrossedWarning(before, after, m_Covers[i].WarningLevel))
                    CoverFlaggedRpc(i);
            }
            return true;
        }

        // ================================================================ wrapping by hand (host)

        CoverRequestResult ServerStartWrap(ulong sender, int slot, out int coverIndex)
        {
            coverIndex = -1;
            var state = GameState.Instance;
            var settings = Settings;
            var backpack = FindBackpack(sender);
            var player = HeatDirector.FindPlayer(sender);
            if (state == null || settings == null || backpack == null || player == null)
                return CoverRequestResult.Invalid;
            if (player.IsBusy || m_Wrapping.ContainsKey(sender))
                return CoverRequestResult.Busy;
            var slots = backpack.Snapshot();
            switch (DisguiseRules.CheckWrap(slots, slot, CoverProducts(state.Catalog), WrapperProducts(state.Catalog), state.Now, out coverIndex))
            {
                case DisguiseRules.WrapCheck.Ok:
                    break;
                case DisguiseRules.WrapCheck.NeedWrappers:
                    return CoverRequestResult.NeedWrappers;
                default:
                    return CoverRequestResult.NothingToPack;
            }
            var stack = slots[slot];
            m_Wrapping[sender] = new WrapJob
            {
                Slot = slot,
                ProductIndex = stack.ProductIndex,
                Quantity = stack.Quantity,
                EndsAt = Time.time + DisguiseRules.WrapSeconds(stack.Quantity, settings),
                Start = player.transform.position,
            };
            return CoverRequestResult.WrapStarted;
        }

        void UpdateWrapping()
        {
            if (m_Wrapping.Count == 0)
                return;
            var settings = Settings;
            m_Finished.Clear();
            foreach (var pair in m_Wrapping)
            {
                var player = HeatDirector.FindPlayer(pair.Key);
                if (player == null || settings == null)
                {
                    m_Finished.Add(pair.Key); // left the game
                    continue;
                }
                var moved = Vector3.Distance(player.transform.position, pair.Value.Start) > settings.WrapMaxMove;
                if (player.IsBusy || moved || Time.time >= pair.Value.EndsAt)
                    m_Finished.Add(pair.Key);
            }
            foreach (var clientId in m_Finished)
            {
                var job = m_Wrapping[clientId];
                m_Wrapping.Remove(clientId);
                if (!NetworkManager.ConnectedClients.ContainsKey(clientId))
                    continue;
                var done = Time.time >= job.EndsAt;
                var player = HeatDirector.FindPlayer(clientId);
                var coverIndex = -1;
                var result = done && player != null && !player.IsBusy && Vector3.Distance(player.transform.position, job.Start) <= settings.WrapMaxMove
                    ? ServerFinishWrap(clientId, job, out coverIndex)
                    : CoverRequestResult.WrapCancelled;
                AnswerRpc(result, coverIndex,
                    result == CoverRequestResult.Wrapped ? job.Quantity : 0, RpcTarget.Single(clientId, RpcTargetUse.Temp));
            }
        }

        CoverRequestResult ServerFinishWrap(ulong clientId, WrapJob job, out int coverIndex)
        {
            coverIndex = -1;
            var state = GameState.Instance;
            var backpack = FindBackpack(clientId);
            if (state == null || backpack == null)
                return CoverRequestResult.Invalid;
            var slots = backpack.Snapshot();
            // The stack must still be the one the player started on (it may have been sold, eaten or moved).
            var slot = job.Slot;
            if (slot < 0 || slot >= slots.Length || slots[slot].ProductIndex != job.ProductIndex || slots[slot].Quantity != job.Quantity)
                return CoverRequestResult.WrapCancelled;
            if (!DisguiseRules.TryWrap(slots, slot, CoverProducts(state.Catalog), WrapperProducts(state.Catalog), state.Now, out coverIndex))
                return CoverRequestResult.NeedWrappers;
            var uses = new int[m_Covers.Length];
            uses[coverIndex] = 1;
            if (!ServerCommit(backpack, slots, uses, 1))
                return CoverRequestResult.NotEnoughCash;
            return CoverRequestResult.Wrapped;
        }

        // ================================================================ host simulation

        void Update()
        {
            if (!IsServer || !IsSpawned || GameState.Instance == null || !GameState.Instance.IsSpawned)
                return;
            UpdateWrapping();
            if (Time.unscaledTime < m_NextTick)
                return;
            m_NextTick = Time.unscaledTime + k_TickSeconds;

            DecayFlags(GameState.Instance.Now, false);
        }

        /// <summary>Host: decays the Ministry flags up to <paramref name="now"/> straight away (after the clock jumps overnight).</summary>
        public void ServerCatchUpDecay(double now) => DecayFlags(now, true);

        void DecayFlags(double now, bool force)
        {
            if (double.IsNaN(m_LastDecayAt) || now < m_LastDecayAt)
            {
                m_LastDecayAt = now;
                return;
            }
            // Decay in 15-minute game steps so the list is not resent every second.
            var days = now - m_LastDecayAt;
            if (days <= 0.0 || (days < 1.0 / 96.0 && !force))
                return;
            m_LastDecayAt = now;
            for (var i = 0; i < m_Flags.Count && i < m_Covers.Length; i++)
            {
                var flag = m_Flags[i];
                if (flag > 0f)
                    m_Flags[i] = DisguiseRules.Decay(flag, days, m_Covers[i].FlagDecayPerDay);
            }
        }

        // ================================================================ save and debug (host)

        /// <summary>
        /// Host: restores the Ministry flags from a save. Saves from before 0.1.3 also hold a team cover stock;
        /// covers are backpack items now, so that old stock is ignored.
        /// </summary>
        public void ServerLoad(IReadOnlyList<float> flags)
        {
            if (!IsServer)
                return;
            m_LastDecayAt = double.NaN; // the clock was just moved to the saved time
            m_Wrapping.Clear();
            for (var i = 0; i < m_Flags.Count; i++)
                m_Flags[i] = flags != null && i < flags.Count ? Mathf.Clamp(flags[i], 0f, DisguiseRules.MaxFlag) : 0f;
        }

        public void ServerDebugSetFlag(int coverIndex, float flag)
        {
            if (IsServer && coverIndex >= 0 && coverIndex < m_Flags.Count)
                m_Flags[coverIndex] = Mathf.Clamp(flag, 0f, DisguiseRules.MaxFlag);
        }

        /// <summary>Host: puts empty wrappers of a cover straight into a player's backpack.</summary>
        public bool ServerDebugGiveWrappers(ulong clientId, int coverIndex, int amount)
        {
            var cover = GetCover(coverIndex);
            var state = GameState.Instance;
            var backpack = IsServer ? FindBackpack(clientId) : null;
            if (cover == null || cover.Wrapper == null || state == null || backpack == null)
                return false;
            var slots = backpack.Snapshot();
            var spoilAt = Spoilage.SpoilTimeForNew(state.Now, cover.Wrapper.ShelfLifeDays, backpack.SpoilRate);
            if (!InventoryRules.TryAdd(slots, state.Catalog.IndexOf(cover.Wrapper), amount, spoilAt, state.Now, state.Catalog, 0, backpack.UsableSlots))
                return false;
            backpack.ServerApply(slots);
            return true;
        }
    }
}
