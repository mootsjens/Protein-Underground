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
        NothingToPack,
        NotEnoughCash,
        TooFar,
        Invalid,
        /// <summary>The backpack has no room (for the empty wrappers, or for the packed unit).</summary>
        NoRoom,
        /// <summary>No empty wrapper of the right kind in the backpack.</summary>
        NeedWrappers,
        /// <summary>Busy being searched or jailed, or already packing.</summary>
        Busy,
        /// <summary>Someone else is packing at that spot.</summary>
        SpotTaken,
        /// <summary>The packing view may open (index = the spot).</summary>
        PackStarted,
        /// <summary>One unit packed (count = its quality).</summary>
        UnitPacked,
        /// <summary>One unit ruined and thrown away (too many cracked eggs).</summary>
        UnitRuined,
        /// <summary>Faster than anyone could really pack: refused.</summary>
        TooFast,
        /// <summary>The packing session is over (left, moved away, searched or disconnected).</summary>
        PackEnded,
        /// <summary>Groceries bought at the co-op (index = cover, count = units).</summary>
        GroceryBought,
        /// <summary>Groceries bought, past the day's free amount: the cashier remarks on it and it adds heat.</summary>
        GroceryNoticed,
        /// <summary>Groceries poured out at the sink (count = units).</summary>
        Poured,
        /// <summary>Nothing in the backpack needs pouring out.</summary>
        NothingToPour,
        /// <summary>Asked again too soon (the sink is still glugging).</summary>
        Wait,
    }

    /// <summary>
    /// Host-owned disguise state: the Ministry's flag level for each cover, and who is packing at which spot of
    /// the garage workbench. Packaging (silken tofu, rinsed oat-milk cartons and kale bags from the Green Leaf Co-op; the crates
    /// of empty wrappers were retired in 0.1.12) is ordinary backpack items. Packing is a minigame each player runs on their own machine (<see cref="UI.PackingSession"/>);
    /// it sends one request per finished unit with its quality, and the host checks it (at the bench, the goods
    /// and a wrapper are there, not impossibly fast) before turning the unit into a packed one.
    /// </summary>
    public class DisguiseDirector : NetworkBehaviour
    {
        const float k_TickSeconds = 1f;
        const ulong k_Free = ulong.MaxValue;

        [SerializeField] CoverDefinition[] m_Covers = new CoverDefinition[0];
        [Tooltip("Where each cover is sold, by cover index (for the host's distance check).")]
        [SerializeField] Transform[] m_Stalls = new Transform[0];
        [Tooltip("Granny Edda's crates at the farm, by cover index (dearer, see CoverDefinition.FarmPrice).")]
        [SerializeField] Transform[] m_FarmStalls = new Transform[0];
        [Tooltip("The packing spots (garage workbench, Edda's back table), one player each.")]
        [SerializeField] Transform[] m_PackingSpots = new Transform[0];
        [SerializeField] PackingSettings m_PackingSettings;
        [Header("Groceries (0.1.11)")]
        [SerializeField] GrocerySettings m_GrocerySettings;
        [Tooltip("The co-op's displays, by cover index (for the host's distance check).")]
        [SerializeField] Transform[] m_GroceryStalls = new Transform[0];
        [Tooltip("Sinks where groceries are poured out.")]
        [SerializeField] Transform[] m_Sinks = new Transform[0];

        NetworkList<float> m_Flags;
        NetworkList<ulong> m_SpotOwners;
        double m_LastDecayAt = double.NaN;
        float m_NextTick;

        class PackJob
        {
            public int Spot;
            public float LastUnitAt;
        }

        readonly Dictionary<ulong, PackJob> m_Jobs = new Dictionary<ulong, PackJob>();
        readonly List<ulong> m_Ended = new List<ulong>();
        // Host: groceries each player bought today (key: client), and when each may pour again.
        readonly Dictionary<ulong, (int day, int units)> m_BoughtToday = new Dictionary<ulong, (int, int)>();
        readonly Dictionary<ulong, float> m_PourReadyAt = new Dictionary<ulong, float>();

        public static DisguiseDirector Instance { get; private set; }

        public PackingSettings PackingSettings => m_PackingSettings;
        public GrocerySettings GrocerySettings => m_GrocerySettings;
        /// <summary>Quality added to a unit packed in store-bought packaging.</summary>
        public int StorePackBonus => m_GrocerySettings != null ? m_GrocerySettings.StorePackQualityBonus : 0;
        public int CoverCount => m_Covers.Length;
        public CoverDefinition GetCover(int index) => index >= 0 && index < m_Covers.Length ? m_Covers[index] : null;
        public float Flag(int index) => index >= 0 && index < m_Flags.Count ? m_Flags[index] : 0f;
        public float EffectiveProtection(int index) => DisguiseRules.EffectiveProtection(GetCover(index), Flag(index));

        public int SpotCount => m_PackingSpots.Length;
        public Transform GetSpot(int index) => index >= 0 && index < m_PackingSpots.Length ? m_PackingSpots[index] : null;

        /// <summary>Every peer: who is packing at a spot, or null.</summary>
        public ulong? SpotOwner(int index) =>
            index >= 0 && index < m_SpotOwners.Count && m_SpotOwners[index] != k_Free ? m_SpotOwners[index] : (ulong?)null;

        /// <summary>Host: whether a player is packing right now (officers who see it get suspicious).</summary>
        public bool IsWrapping(ulong clientId) => m_Jobs.ContainsKey(clientId);

        public event Action Changed;
        /// <summary>Raised on the client that asked, with the host's answer, a cover (or spot) index and a count.</summary>
        public static event Action<CoverRequestResult, int, int> RequestAnswered;
        /// <summary>Raised on every peer when the Ministry starts noticing a cover.</summary>
        public static event Action<int> CoverFlagged;
        /// <summary>Host only: units packed.</summary>
        public static event Action<int> ServerPacked;
        /// <summary>Host: someone bought groceries at the co-op (Ron's Plan).</summary>
        public static event Action ServerGroceryBought;

        /// <summary>What a bundle of a cover costs right now (decrees can raise it).</summary>
        public int BundlePrice(int index, bool atFarm = false)
        {
            var cover = GetCover(index);
            if (cover == null)
                return 0;
            var bundle = DisguiseRules.BundleCost(atFarm ? cover.FarmPrice : cover.Price, cover.BundleSize);
            return Regime.RegimeModifiers.ScaledPrice(bundle, Regime.RegimeDirector.Modifiers.CoverPriceMultiplier(cover));
        }

        /// <summary>The blender licence: dollars per unit packed (0 without the decree).</summary>
        public int PackFeePerStack => Regime.RegimeDirector.Modifiers.PackFeePerStack;

        void Awake()
        {
            Instance = this;
            m_Flags = new NetworkList<float>();
            m_SpotOwners = new NetworkList<ulong>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Flags.OnListChanged += OnFlagsChanged;
            m_SpotOwners.OnListChanged += OnSpotsChanged;
            if (IsServer)
            {
                m_Flags.Clear();
                for (var i = 0; i < m_Covers.Length; i++)
                    m_Flags.Add(0f);
                m_SpotOwners.Clear();
                for (var i = 0; i < m_PackingSpots.Length; i++)
                    m_SpotOwners.Add(k_Free);
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Flags.OnListChanged -= OnFlagsChanged;
            m_SpotOwners.OnListChanged -= OnSpotsChanged;
            m_Jobs.Clear();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnFlagsChanged(NetworkListEvent<float> e) => Changed?.Invoke();
        void OnSpotsChanged(NetworkListEvent<ulong> e) => Changed?.Invoke();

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

        /// <summary>True once the crates are gone (0.1.12): crate wrappers no longer pack, only store-bought packaging does.</summary>
        public bool CratesRetired => m_GrocerySettings != null && m_GrocerySettings.CratesRetired;

        /// <summary>Each cover's empty-wrapper product by cover index; -1 if unknown, and all -1 once the crates are retired.</summary>
        public int[] WrapperProducts(ProductCatalog catalog)
        {
            var result = new int[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = !CratesRetired && m_Covers[i] != null && m_Covers[i].Wrapper != null && catalog != null ? catalog.IndexOf(m_Covers[i].Wrapper) : -1;
            return result;
        }

        /// <summary>
        /// For converting older saves (0.1.12): each cover's crate wrapper and the store-bought packaging that replaces it, as
        /// product indices (pairs with no store packaging are left out).
        /// </summary>
        public void CrateToStore(ProductCatalog catalog, out int[] from, out int[] to)
        {
            var f = new System.Collections.Generic.List<int>();
            var t = new System.Collections.Generic.List<int>();
            foreach (var cover in m_Covers)
            {
                if (catalog == null || cover == null || cover.Wrapper == null || cover.StoreWrapper == null)
                    continue;
                f.Add(catalog.IndexOf(cover.Wrapper));
                t.Add(catalog.IndexOf(cover.StoreWrapper));
            }
            from = f.ToArray();
            to = t.ToArray();
        }

        /// <summary>Each cover's store-bought packaging product by cover index (0.1.11); -1 if none.</summary>
        public int[] StoreWrapperProducts(ProductCatalog catalog)
        {
            var result = new int[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = m_Covers[i] != null && m_Covers[i].StoreWrapper != null && catalog != null ? catalog.IndexOf(m_Covers[i].StoreWrapper) : -1;
            return result;
        }

        /// <summary>Each cover's grocery (what the co-op sells) by cover index (0.1.11); -1 if none.</summary>
        public int[] GroceryProducts(ProductCatalog catalog)
        {
            var result = new int[m_Covers.Length];
            for (var i = 0; i < result.Length; i++)
                result[i] = m_Covers[i] != null && m_Covers[i].Grocery != null && catalog != null ? catalog.IndexOf(m_Covers[i].Grocery) : -1;
            return result;
        }

        /// <summary>The cover whose packaging (empty wrapper or store-bought) this product is, or null.</summary>
        public CoverDefinition CoverOfWrapper(ProductDefinition product)
        {
            if (product == null)
                return null;
            foreach (var cover in m_Covers)
            {
                if (cover != null && (cover.Wrapper == product || cover.StoreWrapper == product))
                    return cover;
            }
            return null;
        }

        /// <summary>The cover whose grocery this product is, when it still has to be poured out (oat milk), or null.</summary>
        public CoverDefinition CoverToPour(ProductDefinition product)
        {
            if (product == null)
                return null;
            foreach (var cover in m_Covers)
            {
                if (cover != null && cover.NeedsPouring && cover.Grocery == product)
                    return cover;
            }
            return null;
        }

        /// <summary>What a purchase of a cover's groceries costs.</summary>
        public int GroceryBundlePrice(int index)
        {
            var cover = GetCover(index);
            return cover == null ? 0 : Regime.RegimeModifiers.ScaledPrice(cover.GroceryPrice * cover.GroceryBundle,
                Regime.RegimeDirector.Modifiers.CoverPriceMultiplier(cover));
        }

        // ================================================================ requests

        /// <summary>Buys a bundle of empty wrappers at a crate: in the garage, or from Granny Edda at the farm (dearer).</summary>
        public void RequestBuy(int coverIndex, bool atFarm = false) => BuyRpc(coverIndex, atFarm);

        /// <summary>Asks to start packing at a workbench spot (the packing view opens when the host agrees).</summary>
        public void RequestStartPack(int spot) => StartPackRpc(spot);

        /// <summary>One unit from <paramref name="slot"/> finished in the minigame, with its quality (1-100).</summary>
        public void RequestPackUnit(int slot, int coverIndex, int quality, bool ruined, float spilledGrams = 0f) =>
            PackUnitRpc(slot, coverIndex, quality, ruined, spilledGrams);

        public void RequestEndPack() => EndPackRpc();

        /// <summary>Buys a bundle of a cover's groceries at the co-op (0.1.11).</summary>
        public void RequestBuyGrocery(int coverIndex) => BuyGroceryRpc(coverIndex);

        /// <summary>Pours out groceries from the backpack at a sink (0.1.11).</summary>
        public void RequestPour() => PourRpc();

        [Rpc(SendTo.Server)]
        void BuyGroceryRpc(int coverIndex, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerBuyGrocery(sender, coverIndex, out var count);
            Answer(sender, result, coverIndex, count);
        }

        CoverRequestResult ServerBuyGrocery(ulong sender, int coverIndex, out int count)
        {
            count = 0;
            var cover = GetCover(coverIndex);
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            if (cover == null || cover.Grocery == null || state == null || backpack == null || m_GrocerySettings == null)
                return CoverRequestResult.Invalid;
            if (coverIndex >= m_GroceryStalls.Length || m_GroceryStalls[coverIndex] == null)
                return CoverRequestResult.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, m_GroceryStalls[coverIndex].position))
                return CoverRequestResult.TooFar;
            var slots = backpack.Snapshot();
            var spoilAt = Spoilage.SpoilTimeForNew(state.Now, cover.Grocery.ShelfLifeDays, backpack.SpoilRate);
            if (!InventoryRules.TryAdd(slots, state.Catalog.IndexOf(cover.Grocery), cover.GroceryBundle, spoilAt, state.Now, state.Catalog, 0, backpack.UsableSlots))
                return CoverRequestResult.NoRoom;
            if (!state.TrySpend(GroceryBundlePrice(coverIndex)))
                return CoverRequestResult.NotEnoughCash;
            backpack.ServerApply(slots);
            count = cover.GroceryBundle;
            ServerGroceryBought?.Invoke();

            var day = state.Day;
            var before = m_BoughtToday.TryGetValue(sender, out var bought) && bought.day == day ? bought.units : 0;
            m_BoughtToday[sender] = (day, before + count);
            if (!GroceryRules.Noticed(before, count, m_GrocerySettings))
                return CoverRequestResult.GroceryBought;
            HeatDirector.Instance?.ServerAddHeat(HeatDirector.FindPlayer(sender), GroceryRules.BuyHeat(before, count, m_GrocerySettings));
            return CoverRequestResult.GroceryNoticed;
        }

        [Rpc(SendTo.Server)]
        void PourRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerPour(sender, out var count);
            Answer(sender, result, 0, count);
        }

        CoverRequestResult ServerPour(ulong sender, out int count)
        {
            count = 0;
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            if (state == null || backpack == null || m_GrocerySettings == null)
                return CoverRequestResult.Invalid;
            var atSink = false;
            foreach (var sink in m_Sinks)
                atSink |= sink != null && InteractionRules.IsClientInRange(NetworkManager, sender, sink.position);
            if (!atSink)
                return CoverRequestResult.TooFar;
            if (m_PourReadyAt.TryGetValue(sender, out var readyAt) && Time.time < readyAt)
                return CoverRequestResult.Wait;
            var slots = backpack.Snapshot();
            var groceries = GroceryProducts(state.Catalog);
            var storeWrappers = StoreWrapperProducts(state.Catalog);
            if (GroceryRules.Pourable(slots, groceries, storeWrappers) <= 0)
                return CoverRequestResult.NothingToPour;
            count = GroceryRules.Pour(slots, groceries, storeWrappers, m_GrocerySettings.PourUnitsPerUse, state.Now, state.Catalog, backpack.UsableSlots);
            if (count <= 0)
                return CoverRequestResult.NoRoom;
            backpack.ServerApply(slots);
            m_PourReadyAt[sender] = Time.time + m_GrocerySettings.PourCooldownSeconds;
            return CoverRequestResult.Poured;
        }

        [Rpc(SendTo.Server)]
        void BuyRpc(int coverIndex, bool atFarm, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerBuy(sender, coverIndex, atFarm, out var count);
            Answer(sender, result, coverIndex, count);
        }

        CoverRequestResult ServerBuy(ulong sender, int coverIndex, bool atFarm, out int count)
        {
            count = 0;
            var cover = GetCover(coverIndex);
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            if (cover == null || cover.Wrapper == null || state == null || backpack == null || CratesRetired)
                return CoverRequestResult.Invalid;
            var stalls = atFarm ? m_FarmStalls : m_Stalls;
            if (coverIndex >= stalls.Length || stalls[coverIndex] == null)
                return CoverRequestResult.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, stalls[coverIndex].position))
                return CoverRequestResult.TooFar;
            var wrapper = state.Catalog.IndexOf(cover.Wrapper);
            var slots = backpack.Snapshot();
            var spoilAt = Spoilage.SpoilTimeForNew(state.Now, cover.Wrapper.ShelfLifeDays, backpack.SpoilRate);
            if (!InventoryRules.TryAdd(slots, wrapper, cover.BundleSize, spoilAt, state.Now, state.Catalog, 0, backpack.UsableSlots))
                return CoverRequestResult.NoRoom;
            if (!state.TrySpend(BundlePrice(coverIndex, atFarm)))
                return CoverRequestResult.NotEnoughCash;
            backpack.ServerApply(slots);
            count = cover.BundleSize;
            return CoverRequestResult.Bought;
        }

        [Rpc(SendTo.Server)]
        void StartPackRpc(int spot, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            Answer(sender, ServerStartPack(sender, spot), spot, 0);
        }

        [Rpc(SendTo.Server)]
        void PackUnitRpc(int slot, int coverIndex, int quality, bool ruined, float spilledGrams, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerPackUnit(sender, slot, coverIndex, ref quality, ruined);
            // A big powder spill leaves the packer dusty, packed or not.
            var cover = GetCover(coverIndex);
            if (cover != null && cover.Style == PackStyle.Powder && result != CoverRequestResult.TooFast && result != CoverRequestResult.Invalid)
                Progress.ProgressDirector.Instance?.ServerOnPowderSpilled(sender, spilledGrams);
            Answer(sender, result, coverIndex, result == CoverRequestResult.UnitPacked ? Mathf.Clamp(quality, 1, 100) : 0);
        }

        [Rpc(SendTo.Server)]
        void EndPackRpc(RpcParams rpcParams = default) => ServerEndPack(rpcParams.Receive.SenderClientId);

        void Answer(ulong clientId, CoverRequestResult result, int index, int count) =>
            AnswerRpc(result, index, count, RpcTarget.Single(clientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(CoverRequestResult result, int coverIndex, int count, RpcParams rpcParams) =>
            RequestAnswered?.Invoke(result, coverIndex, count);

        [Rpc(SendTo.Everyone)]
        void CoverFlaggedRpc(int coverIndex) => CoverFlagged?.Invoke(coverIndex);

        InventoryContainer FindBackpack(ulong clientId) =>
            NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                ? HeatDirector.FindBackpack(client.PlayerObject)
                : null;

        // ================================================================ packing (host)

        /// <summary>False for the third garage spot until the crew buys it on the upgrade board.</summary>
        public bool SpotUnlocked(int spot)
        {
            var bench = GetSpot(spot) != null ? GetSpot(spot).GetComponentInChildren<PackingBench>(true) : null;
            return bench == null || bench.Unlocked;
        }

        /// <summary>Whether this spot is on the garage workbench, which packs with the wrappers on the bench shelf (0.1.10).</summary>
        public bool UsesBenchShelf(int spot)
        {
            var bench = GetSpot(spot) != null ? GetSpot(spot).GetComponentInChildren<PackingBench>(true) : null;
            var shelf = Bench.BenchShelf.Instance;
            return bench != null && bench.UsesBenchShelf && shelf != null && shelf.IsSpawned;
        }

        /// <summary>Where a spot's empty wrappers come from: the bench shelf's slots for the garage workbench, else null
        /// (the packer's own backpack).</summary>
        public ItemStack[] WrapperSlots(int spot) => UsesBenchShelf(spot) ? Bench.BenchShelf.Instance.Container.Snapshot() : null;

        bool AtSpot(ulong clientId, int spot) =>
            GetSpot(spot) != null && InteractionRules.IsClientInRange(NetworkManager, clientId, GetSpot(spot).position);

        CoverRequestResult ServerStartPack(ulong sender, int spot)
        {
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            var player = HeatDirector.FindPlayer(sender);
            if (state == null || backpack == null || player == null || GetSpot(spot) == null)
                return CoverRequestResult.Invalid;
            if (!AtSpot(sender, spot))
                return CoverRequestResult.TooFar;
            if (!SpotUnlocked(spot))
                return CoverRequestResult.Invalid;
            if (player.IsBusy || m_Jobs.ContainsKey(sender))
                return CoverRequestResult.Busy;
            if (m_SpotOwners[spot] != k_Free)
                return CoverRequestResult.SpotTaken;
            var slots = backpack.Snapshot();
            var covers = CoverProducts(state.Catalog);
            var wrappers = WrapperProducts(state.Catalog);
            var wrapperSlots = WrapperSlots(spot);
            var storeWrappers = StoreWrapperProducts(state.Catalog);
            if (DisguiseRules.NextWrappable(slots, covers, wrappers, state.Now, wrapperSlots, storeWrappers) < 0)
            {
                for (var i = 0; i < slots.Length; i++)
                {
                    if (DisguiseRules.CheckWrap(slots, i, covers, wrappers, state.Now, out _, wrapperSlots, storeWrappers) == DisguiseRules.WrapCheck.NeedWrappers)
                        return CoverRequestResult.NeedWrappers;
                }
                return CoverRequestResult.NothingToPack;
            }
            m_SpotOwners[spot] = sender;
            m_Jobs[sender] = new PackJob { Spot = spot, LastUnitAt = Time.time };
            return CoverRequestResult.PackStarted;
        }

        CoverRequestResult ServerPackUnit(ulong sender, int slot, int coverIndex, ref int quality, bool ruined)
        {
            var state = GameState.Instance;
            var backpack = FindBackpack(sender);
            var cover = GetCover(coverIndex);
            if (!m_Jobs.TryGetValue(sender, out var job) || state == null || backpack == null || cover == null)
                return CoverRequestResult.Invalid;
            var slots = backpack.Snapshot();
            var wrappers = WrapperProducts(state.Catalog);
            var wrapperSlots = WrapperSlots(job.Spot);
            var storeWrappers = StoreWrapperProducts(state.Catalog);
            var check = PackingRules.Validate(slots, slot, coverIndex, CoverProducts(state.Catalog), wrappers,
                AtSpot(sender, job.Spot), Time.time - job.LastUnitAt, cover.MinPackSeconds, state.Now, wrapperSlots, storeWrappers);
            if (check != PackResult.Ok)
                return ToAnswer(check);

            var fee = ruined ? 0 : PackFeePerStack;
            if (fee > 0 && state.Cash < fee)
                return CoverRequestResult.NotEnoughCash;
            var storeUsed = DisguiseRules.UsesStorePackaging(wrapperSlots ?? slots, coverIndex, storeWrappers);
            var applied = PackingRules.Apply(slots, slot, coverIndex, wrappers[coverIndex], quality, ruined, state.Now, state.Catalog, backpack.UsableSlots,
                wrapperSlots, DisguiseRules.StoreWrapperOf(coverIndex, storeWrappers), StorePackBonus);
            if (applied != PackResult.Ok && applied != PackResult.Ruined)
                return ToAnswer(applied);
            if (fee > 0 && !state.TrySpend(fee))
                return CoverRequestResult.NotEnoughCash;
            backpack.ServerApply(slots);
            if (wrapperSlots != null && applied == PackResult.Ok)
                Bench.BenchShelf.Instance.Container.ServerApply(wrapperSlots);
            job.LastUnitAt = Time.time;
            if (applied == PackResult.Ruined)
                return CoverRequestResult.UnitRuined;
            if (storeUsed)
                quality += StorePackBonus; // as Apply stored it: the answer shows the unit's real quality

            ServerPacked?.Invoke(1);
            ServerAddFlagUses(coverIndex, 1);
            return CoverRequestResult.UnitPacked;
        }

        /// <summary>Host: units went into this cover (packed at a bench, or made wrapped at the blender): the Ministry notices.</summary>
        public void ServerAddFlagUses(int coverIndex, int units)
        {
            var cover = GetCover(coverIndex);
            if (!IsServer || cover == null || coverIndex >= m_Flags.Count || units <= 0)
                return;
            var before = m_Flags[coverIndex];
            var after = DisguiseRules.AddUses(before, units, cover.FlagPerUse * Regime.RegimeDirector.Modifiers.FlagMultiplier(cover));
            m_Flags[coverIndex] = after;
            if (DisguiseRules.CrossedWarning(before, after, cover.WarningLevel))
                CoverFlaggedRpc(coverIndex);
        }

        static CoverRequestResult ToAnswer(PackResult result) => result switch
        {
            PackResult.NotAtBench => CoverRequestResult.TooFar,
            PackResult.NoWrapper => CoverRequestResult.NeedWrappers,
            PackResult.TooFast => CoverRequestResult.TooFast,
            PackResult.NoRoom => CoverRequestResult.NoRoom,
            PackResult.Ruined => CoverRequestResult.UnitRuined,
            _ => CoverRequestResult.NothingToPack,
        };

        void ServerEndPack(ulong clientId)
        {
            if (!m_Jobs.TryGetValue(clientId, out var job))
                return;
            m_Jobs.Remove(clientId);
            if (job.Spot >= 0 && job.Spot < m_SpotOwners.Count && m_SpotOwners[job.Spot] == clientId)
                m_SpotOwners[job.Spot] = k_Free;
            if (NetworkManager.ConnectedClients.ContainsKey(clientId))
                Answer(clientId, CoverRequestResult.PackEnded, job.Spot, 0);
        }

        /// <summary>Host: ends packing for anyone who left, was searched or jailed, or wandered off.</summary>
        void UpdatePacking()
        {
            if (m_Jobs.Count == 0 && !AnySpotTaken())
                return;
            m_Ended.Clear();
            foreach (var pair in m_Jobs)
            {
                var player = HeatDirector.FindPlayer(pair.Key);
                if (player == null || player.IsBusy || !NetworkManager.ConnectedClients.ContainsKey(pair.Key) || !AtSpot(pair.Key, pair.Value.Spot))
                    m_Ended.Add(pair.Key);
            }
            foreach (var clientId in m_Ended)
                ServerEndPack(clientId);
            for (var i = 0; i < m_SpotOwners.Count; i++)
            {
                if (m_SpotOwners[i] != k_Free && !m_Jobs.ContainsKey(m_SpotOwners[i]))
                    m_SpotOwners[i] = k_Free;
            }
        }

        bool AnySpotTaken()
        {
            for (var i = 0; i < m_SpotOwners.Count; i++)
            {
                if (m_SpotOwners[i] != k_Free)
                    return true;
            }
            return false;
        }

        // ================================================================ host simulation

        void Update()
        {
            if (!IsServer || !IsSpawned || GameState.Instance == null || !GameState.Instance.IsSpawned || Time.unscaledTime < m_NextTick)
                return;
            m_NextTick = Time.unscaledTime + k_TickSeconds;
            UpdatePacking();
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
            foreach (var clientId in new List<ulong>(m_Jobs.Keys))
                ServerEndPack(clientId);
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
