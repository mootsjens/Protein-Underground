using System;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// A supplier NPC (Granny Edda). The host keeps the team's trust and today's purchases,
    /// and decides every purchase with <see cref="VendorRules"/>.
    /// </summary>
    public class VendorNpc : NetworkBehaviour, IInteractable
    {
        [SerializeField] VendorDefinition m_Vendor;
        [SerializeField] TextMesh m_NameTag;

        readonly NetworkVariable<int> m_Trust = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_CountDay = new NetworkVariable<int>();
        NetworkList<int> m_BoughtToday;

        /// <summary>Raised on the local client when the player talks to a vendor.</summary>
        public static event Action<VendorNpc> OpenRequested;
        /// <summary>Host: someone bought goods from a vendor (Ron's Plan).</summary>
        public static event Action ServerBought;

        /// <summary>Raised on the buying client with the host's answer.</summary>
        public event Action<PurchaseResult, int, int> PurchaseResolved;

        public event Action Changed;

        public VendorDefinition Definition => m_Vendor;
        public int Trust => m_Trust.Value;
        public string InteractionText => $"Talk to {(m_Vendor != null ? m_Vendor.DisplayName : name)}";
        public bool CanInteract => IsSpawned && m_Vendor != null;

        void Awake() => m_BoughtToday = new NetworkList<int>();

        void Start()
        {
            if (m_NameTag != null && m_Vendor != null)
                m_NameTag.text = m_Vendor.DisplayName;
        }

        public override void OnNetworkSpawn()
        {
            m_Trust.OnValueChanged += OnIntChanged;
            m_CountDay.OnValueChanged += OnIntChanged;
            m_BoughtToday.OnListChanged += OnListChanged;
            if (IsServer && m_Vendor != null)
            {
                m_Trust.Value = m_Vendor.StartingTrust;
                m_CountDay.Value = GameState.Instance != null ? GameState.Instance.Day : 1;
                m_BoughtToday.Clear();
                foreach (var _ in m_Vendor.Offers)
                    m_BoughtToday.Add(0);
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Trust.OnValueChanged -= OnIntChanged;
            m_CountDay.OnValueChanged -= OnIntChanged;
            m_BoughtToday.OnListChanged -= OnListChanged;
        }

        void OnIntChanged(int previous, int current) => Changed?.Invoke();
        void OnListChanged(NetworkListEvent<int> change) => Changed?.Invoke();

        public void Interact() => OpenRequested?.Invoke(this);

        /// <summary>Units of an offer bought today by the team (0 once a new day has started).</summary>
        public int BoughtToday(int offerIndex)
        {
            var state = GameState.Instance;
            if (state == null || state.Day != m_CountDay.Value)
                return 0;
            return offerIndex >= 0 && offerIndex < m_BoughtToday.Count ? m_BoughtToday[offerIndex] : 0;
        }

        VendorOffer Offer(int offerIndex) =>
            m_Vendor != null && offerIndex >= 0 && offerIndex < m_Vendor.Offers.Count ? m_Vendor.Offers[offerIndex] : null;

        /// <summary>Today's limit, with any decree on top of trust.</summary>
        public int DailyLimit(int offerIndex)
        {
            var offer = Offer(offerIndex);
            return offer == null ? 0 : VendorRules.DailyLimit(offer, m_Trust.Value, Regime.RegimeDirector.Modifiers.DailyLimitChange(offer.Product));
        }

        /// <summary>Price of one unit right now (decrees can raise it).</summary>
        public int UnitPrice(int offerIndex)
        {
            var offer = Offer(offerIndex);
            return offer == null ? 0 : VendorRules.UnitPrice(offer, Regime.RegimeDirector.Modifiers.PriceMultiplier(offer.Product));
        }

        /// <summary>Host: restores trust from a save.</summary>
        public void ServerSetTrust(int trust)
        {
            if (IsServer)
                m_Trust.Value = Mathf.Max(0, trust);
        }

        public int RemainingToday(int offerIndex) => Mathf.Max(0, DailyLimit(offerIndex) - BoughtToday(offerIndex));

        public void RequestBuy(int offerIndex, int quantity) => BuyRpc(offerIndex, quantity);

        [Rpc(SendTo.Server)]
        void BuyRpc(int offerIndex, int quantity, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerBuy(sender, offerIndex, quantity);
            PurchaseResultRpc((int)result, offerIndex, quantity, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        PurchaseResult ServerBuy(ulong sender, int offerIndex, int quantity)
        {
            var state = GameState.Instance;
            if (state == null || m_Vendor == null || offerIndex < 0 || offerIndex >= m_Vendor.Offers.Count)
                return PurchaseResult.InvalidProduct;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, transform.position))
                return PurchaseResult.TooFarAway;
            if (!Progress.ProgressDirector.HasRank(m_Vendor.RequiredRank))
                return PurchaseResult.Locked;

            var backpack = FindBackpack(sender);
            if (backpack == null)
                return PurchaseResult.BackpackFull;

            if (state.Day != m_CountDay.Value)
            {
                m_CountDay.Value = state.Day;
                for (var i = 0; i < m_BoughtToday.Count; i++)
                    m_BoughtToday[i] = 0;
            }

            var offer = m_Vendor.Offers[offerIndex];
            var request = new PurchaseRequest
            {
                Offer = offer,
                ProductIndex = state.Catalog.IndexOf(offer.Product),
                Quantity = quantity,
                Cash = state.Cash,
                BoughtToday = m_BoughtToday[offerIndex],
                Trust = m_Trust.Value,
                Now = state.Now,
                BackpackSpoilRate = backpack.SpoilRate,
                PriceMultiplier = Regime.RegimeDirector.Modifiers.PriceMultiplier(offer.Product),
                DailyLimitChange = Regime.RegimeDirector.Modifiers.DailyLimitChange(offer.Product),
                BackpackUsable = backpack.UsableSlots,
            };

            var slots = backpack.Snapshot();
            var result = VendorRules.TryBuy(request, slots, state.Catalog, out var cost);
            if (result != PurchaseResult.Ok)
                return result;
            if (!state.TrySpend(cost))
                return PurchaseResult.NotEnoughMoney;

            backpack.ServerApply(slots);
            m_BoughtToday[offerIndex] += quantity;
            m_Trust.Value = VendorRules.TrustAfterPurchase(m_Vendor, m_Trust.Value);
            ServerBought?.Invoke();
            return PurchaseResult.Ok;
        }

        InventoryContainer FindBackpack(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return null;
            foreach (var container in client.PlayerObject.GetComponentsInChildren<InventoryContainer>())
            {
                if (container.Kind == ContainerKind.Backpack)
                    return container;
            }
            return null;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void PurchaseResultRpc(int result, int offerIndex, int quantity, RpcParams rpcParams)
        {
            PurchaseResolved?.Invoke((PurchaseResult)result, offerIndex, quantity);
        }

        /// <summary>What the vendor says about a purchase result.</summary>
        public string LineFor(PurchaseResult result)
        {
            if (m_Vendor == null)
                return string.Empty;
            switch (result)
            {
                case PurchaseResult.Ok: return Pick(m_Vendor.ThanksLines);
                case PurchaseResult.NotEnoughMoney: return m_Vendor.NotEnoughMoneyLine;
                case PurchaseResult.DailyLimitReached: return m_Vendor.DailyLimitLine;
                case PurchaseResult.BackpackFull: return m_Vendor.BackpackFullLine;
                case PurchaseResult.TooFarAway: return m_Vendor.TooFarLine;
                case PurchaseResult.Locked: return m_Vendor.LockedLine;
                default: return "Hm?";
            }
        }

        public string Greeting() => m_Vendor != null ? Pick(m_Vendor.GreetingLines) : string.Empty;

        static string Pick(string[] lines) =>
            lines == null || lines.Length == 0 ? string.Empty : lines[UnityEngine.Random.Range(0, lines.Length)];
    }
}
