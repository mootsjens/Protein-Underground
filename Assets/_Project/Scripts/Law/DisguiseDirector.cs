using System;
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
    }

    /// <summary>
    /// Host-owned disguise state: the team's stock of each cover and the Ministry's flag level for each
    /// cover. Clients buy covers at a stall and pack their backpack at the garage workbench by request.
    /// </summary>
    public class DisguiseDirector : NetworkBehaviour
    {
        const float k_TickSeconds = 1f;

        [SerializeField] CoverDefinition[] m_Covers = new CoverDefinition[0];
        [Tooltip("Where each cover is sold, by cover index (for the host's distance check).")]
        [SerializeField] Transform[] m_Stalls = new Transform[0];
        [SerializeField] Transform m_PackingBench;

        NetworkList<int> m_Stock;
        NetworkList<float> m_Flags;
        double m_LastDecayAt = double.NaN;
        float m_NextTick;

        public static DisguiseDirector Instance { get; private set; }

        public int CoverCount => m_Covers.Length;
        public CoverDefinition GetCover(int index) => index >= 0 && index < m_Covers.Length ? m_Covers[index] : null;
        public int Stock(int index) => index >= 0 && index < m_Stock.Count ? m_Stock[index] : 0;
        public float Flag(int index) => index >= 0 && index < m_Flags.Count ? m_Flags[index] : 0f;
        public float EffectiveProtection(int index) => DisguiseRules.EffectiveProtection(GetCover(index), Flag(index));

        public event Action Changed;
        /// <summary>Raised on the client that asked, with the host's answer and a count (covers bought or stacks packed).</summary>
        public static event Action<CoverRequestResult, int, int> RequestAnswered;
        /// <summary>Raised on every peer when the Ministry starts noticing a cover.</summary>
        public static event Action<int> CoverFlagged;
        /// <summary>Host only: stacks packed at the workbench.</summary>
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
            m_Stock = new NetworkList<int>();
            m_Flags = new NetworkList<float>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Stock.OnListChanged += OnStockChanged;
            m_Flags.OnListChanged += OnFlagsChanged;
            if (IsServer)
            {
                m_Stock.Clear();
                m_Flags.Clear();
                for (var i = 0; i < m_Covers.Length; i++)
                {
                    m_Stock.Add(0);
                    m_Flags.Add(0f);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Stock.OnListChanged -= OnStockChanged;
            m_Flags.OnListChanged -= OnFlagsChanged;
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnStockChanged(NetworkListEvent<int> e) => Changed?.Invoke();
        void OnFlagsChanged(NetworkListEvent<float> e) => Changed?.Invoke();

        /// <summary>Effective protection of every cover right now, by cover index.</summary>
        public float[] Protections()
        {
            var result = new float[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = EffectiveProtection(i);
            return result;
        }

        public int[] CoverProducts(ProductCatalog catalog)
        {
            var result = new int[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = m_Covers[i] != null && catalog != null ? catalog.IndexOf(m_Covers[i].Product) : -1;
            return result;
        }

        public int[] StockSnapshot()
        {
            var result = new int[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = Stock(i);
            return result;
        }

        // ================================================================ requests

        public void RequestBuy(int coverIndex) => BuyRpc(coverIndex);

        public void RequestPack() => PackRpc();

        [Rpc(SendTo.Server)]
        void BuyRpc(int coverIndex, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var cover = GetCover(coverIndex);
            var state = GameState.Instance;
            CoverRequestResult result;
            var count = 0;
            if (cover == null || state == null)
                result = CoverRequestResult.Invalid;
            else if (coverIndex < m_Stalls.Length && m_Stalls[coverIndex] != null &&
                     !InteractionRules.IsClientInRange(NetworkManager, sender, m_Stalls[coverIndex].position))
                result = CoverRequestResult.TooFar;
            else if (!state.TrySpend(BundlePrice(coverIndex)))
                result = CoverRequestResult.NotEnoughCash;
            else
            {
                m_Stock[coverIndex] += cover.BundleSize;
                count = cover.BundleSize;
                result = CoverRequestResult.Bought;
            }
            AnswerRpc(result, coverIndex, count, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void PackRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerPack(sender, out var packed);
            AnswerRpc(result, -1, packed, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(CoverRequestResult result, int coverIndex, int count, RpcParams rpcParams) =>
            RequestAnswered?.Invoke(result, coverIndex, count);

        [Rpc(SendTo.Everyone)]
        void CoverFlaggedRpc(int coverIndex) => CoverFlagged?.Invoke(coverIndex);

        CoverRequestResult ServerPack(ulong sender, out int packed)
        {
            packed = 0;
            var state = GameState.Instance;
            if (state == null || !NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return CoverRequestResult.Invalid;
            if (m_PackingBench != null && !InteractionRules.IsClientInRange(NetworkManager, sender, m_PackingBench.position))
                return CoverRequestResult.TooFar;
            var backpack = HeatDirector.FindBackpack(client.PlayerObject);
            if (backpack == null)
                return CoverRequestResult.Invalid;

            var slots = backpack.Snapshot();
            var stock = StockSnapshot();
            var uses = DisguiseRules.Pack(slots, CoverProducts(state.Catalog), stock, state.Now);
            for (var i = 0; i < uses.Length; i++)
                packed += uses[i];
            if (packed == 0)
                return CoverRequestResult.NothingToPack;
            var fee = packed * PackFeePerStack;
            if (fee > 0 && !state.TrySpend(fee))
            {
                packed = 0;
                return CoverRequestResult.NotEnoughCash;
            }

            backpack.ServerApply(slots);
            ServerPacked?.Invoke(packed);
            for (var i = 0; i < uses.Length; i++)
            {
                if (uses[i] == 0)
                    continue;
                m_Stock[i] = stock[i];
                var before = m_Flags[i];
                var after = DisguiseRules.AddUses(before, uses[i], m_Covers[i].FlagPerUse * Regime.RegimeDirector.Modifiers.FlagMultiplier(m_Covers[i]));
                m_Flags[i] = after;
                if (DisguiseRules.CrossedWarning(before, after, m_Covers[i].WarningLevel))
                    CoverFlaggedRpc(i);
            }
            return CoverRequestResult.Packed;
        }

        // ================================================================ host simulation

        void Update()
        {
            if (!IsServer || !IsSpawned || GameState.Instance == null || !GameState.Instance.IsSpawned || Time.unscaledTime < m_NextTick)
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

        // ================================================================ debug (host)

        /// <summary>Host: restores cover stock and flags from a save.</summary>
        public void ServerLoad(System.Collections.Generic.IReadOnlyList<int> stock, System.Collections.Generic.IReadOnlyList<float> flags)
        {
            if (!IsServer)
                return;
            m_LastDecayAt = double.NaN; // the clock was just moved to the saved time
            for (var i = 0; i < m_Stock.Count; i++)
            {
                m_Stock[i] = stock != null && i < stock.Count ? Mathf.Max(0, stock[i]) : 0;
                m_Flags[i] = flags != null && i < flags.Count ? Mathf.Clamp(flags[i], 0f, DisguiseRules.MaxFlag) : 0f;
            }
        }

        public void ServerDebugSetFlag(int coverIndex, float flag)
        {
            if (IsServer && coverIndex >= 0 && coverIndex < m_Flags.Count)
                m_Flags[coverIndex] = Mathf.Clamp(flag, 0f, DisguiseRules.MaxFlag);
        }

        public void ServerDebugAddStock(int coverIndex, int amount)
        {
            if (IsServer && coverIndex >= 0 && coverIndex < m_Stock.Count)
                m_Stock[coverIndex] += amount;
        }
    }
}
