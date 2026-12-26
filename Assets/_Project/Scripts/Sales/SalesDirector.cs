using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Host-owned selling state: customers the team knows and their loyalty, orders and the phone's
    /// messages. The host generates orders, answers requests from clients and settles deals with
    /// <see cref="SalesRules"/>. Clients only read the lists and send requests.
    /// </summary>
    public partial class SalesDirector : NetworkBehaviour
    {
        const int k_MaxMessages = 60;
        const int k_KeepClosedOrders = 30;
        const float k_TickSeconds = 0.5f;

        [SerializeField] SalesSettings m_Settings;
        [SerializeField] CustomerRoster m_Roster;
        [SerializeField] MeetingSpot[] m_Spots = new MeetingSpot[0];
        [Tooltip("Chance that a customer wants to meet at their own door instead of an alley spot.")]
        [Range(0f, 1f)] [SerializeField] float m_DoorMeetingChance = 0.4f;
        [Header("Street sales (0.1.6)")]
        [SerializeField] StreetSaleSettings m_StreetSettings;
        [SerializeField] CitizenRoster m_Citizens;
        [Header("The Kevin Job (0.1.31)")]
        [Tooltip("While day one's story runs, this customer texts first and nobody else texts until they have.")]
        [SerializeField] string m_StoryCustomerId = "kevin";

        NetworkList<Order> m_Orders;
        NetworkList<PhoneMessage> m_Messages;
        NetworkList<CustomerState> m_CustomerStates;
        readonly NetworkVariable<int> m_LastOrderId = new NetworkVariable<int>();
        // Flexlist (0.1.19): the products the crew has put up for sale; customers only text about these.
        readonly NetworkVariable<int> m_Listed = new NetworkVariable<int>();

        double m_NextIntroductionAt;
        double[] m_NextOrderAt = new double[0];
        float m_NextTick;
        bool m_StoryOrderSent; // Kevin has texted in this game (not saved: after a load he texts first again)

        public static SalesDirector Instance { get; private set; }

        public SalesSettings Settings => m_Settings;
        public CustomerRoster Roster => m_Roster;
        public int SpotCount => m_Spots.Length;

        /// <summary>Raised on every peer when the orders, messages or customers change.</summary>
        public event Action Changed;
        /// <summary>Raised on every peer when a new text arrives.</summary>
        public static event Action<PhoneMessage> MessageReceived;
        /// <summary>Raised on the client that asked for a deal, with the host's answer.</summary>
        public static event Action<DealResult, int, int> DealResolved;
        /// <summary>Host only: a deal was completed / an order lapsed, ignored or missed (for the day's summary).</summary>
        public static event Action ServerDealDone;
        public static event Action ServerOrderMissed;
        /// <summary>Host only: units of a product sold in a deal, and who sold them.</summary>
        public static event Action<int, int, ulong> ServerSold;

        public StreetSaleSettings StreetSettings => m_StreetSettings;
        public CitizenRoster Citizens => m_Citizens;

        /// <summary>Raised on the client that made a street offer: outcome, money paid, line index, whether they liked the product.</summary>
        public static event Action<OfferOutcome, int, int, bool> OfferResolved;

        public int CustomerCount => m_CustomerStates != null ? m_CustomerStates.Count : 0;

        /// <summary>The products on Flexlist, a bit per catalog index.</summary>
        public int ListedMask => m_Listed.Value;
        public bool IsListed(int productIndex) => SalesRules.IsListed(m_Listed.Value, productIndex);
        /// <summary>Raised on the client that changed a listing, with the product and whether it is listed now.</summary>
        public static event Action<int, bool> ListingAnswered;
        /// <summary>Host only: something was put up on Flexlist (Ron's Plan).</summary>
        public static event Action ServerListed;

        /// <summary>Products some customer wants, in catalog order: what Flexlist can list.</summary>
        public List<int> SellableProducts()
        {
            var list = new List<int>();
            var catalog = GameState.Instance != null ? GameState.Instance.Catalog : null;
            if (catalog == null || m_Roster == null)
                return list;
            for (var p = 0; p < catalog.Count; p++)
            {
                var product = catalog.Get(p);
                if (product != null && product == Peptides)
                {
                    list.Add(p); // nobody wants them alone, but anyone may add them to an order
                    continue;
                }
                for (var c = 0; c < m_Roster.Count; c++)
                {
                    var customer = m_Roster.Get(c);
                    if (customer != null && product != null && customer.WantedProducts.Contains(product))
                    {
                        list.Add(p);
                        break;
                    }
                }
            }
            return list;
        }

        /// <summary>How many customers the crew knows who want this product.</summary>
        public int KnownCustomersWanting(int productIndex)
        {
            var product = GameState.Instance != null ? GameState.Instance.Catalog.Get(productIndex) : null;
            var count = 0;
            for (var c = 0; c < m_Roster.Count && c < CustomerCount; c++)
            {
                var customer = m_Roster.Get(c);
                if (product != null && customer != null && GetCustomerState(c).Known && customer.WantedProducts.Contains(product))
                    count++;
            }
            return count;
        }

        public void RequestSetListed(int productIndex, bool listed) => SetListedRpc(productIndex, listed);

        [Rpc(SendTo.Server)]
        void SetListedRpc(int productIndex, bool listed, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!SellableProducts().Contains(productIndex))
                return;
            var product = GameState.Instance.Catalog.Get(productIndex);
            if (listed && !Progress.ProgressDirector.IsProductAvailable(product))
                listed = false;
            m_Listed.Value = SalesRules.WithListed(m_Listed.Value, productIndex, listed);
            if (listed)
                ServerListed?.Invoke();
            ListingAnswerRpc(productIndex, listed, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void ListingAnswerRpc(int productIndex, bool listed, RpcParams rpcParams) => ListingAnswered?.Invoke(productIndex, listed);

        /// <summary>Host: saving and loading the listings (version 11; older saves list everything).</summary>
        public int ServerCaptureListed() => m_Listed.Value;

        public void ServerLoadListed(int version, int listed)
        {
            if (IsServer)
                m_Listed.Value = version < 11 ? SalesRules.AllListed : listed;
        }

        /// <summary>Host: restores known customers, loyalty, deal counts and referrals from a save.</summary>
        public void ServerLoadCustomers(IReadOnlyList<CustomerState> states)
        {
            if (!IsServer)
                return;
            m_Orders.Clear();
            m_Messages.Clear();
            var now = GameState.Instance != null ? GameState.Instance.Now : 0;
            var known = 0;
            // A save can be older than some of the customers: those start as strangers.
            var loaded = SalesRules.LoadedStates(states, m_CustomerStates.Count, i => m_Roster.Get(i)?.KnownAtStart == true);
            for (var i = 0; i < loaded.Length; i++)
            {
                m_CustomerStates[i] = loaded[i];
                m_NextOrderAt[i] = loaded[i].Known
                    ? now + SalesRules.Hours(m_Settings.FirstOrderDelayHours) + known++ % SalesRules.FirstWave * SalesRules.Hours(m_Settings.BaseHoursBetweenOrders * 0.35f)
                    : double.MaxValue;
            }
        }

        void Awake()
        {
            Instance = this;
            m_Orders = new NetworkList<Order>();
            m_Messages = new NetworkList<PhoneMessage>();
            m_CustomerStates = new NetworkList<CustomerState>();
            m_Growth = new NetworkList<BuyerGrowth>();
            m_Memories = new NetworkList<NpcMemory>();
            m_ListPrices = new NetworkList<int>();
            CreateSnitchLists();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            FindHomes();
            SpawnSnitchFixtures();
            SpawnChatter();
            World.WellnessInspector.Install(transform);
            m_Orders.OnListChanged += OnOrdersChanged;
            m_Messages.OnListChanged += OnMessagesChanged;
            m_CustomerStates.OnListChanged += OnCustomersChanged;
            m_Memories.OnListChanged += OnMemoryChanged;
            m_Listed.OnValueChanged += OnListedChanged;
            m_ListPrices.OnListChanged += OnListPricesChanged;
            if (IsServer)
                ServerStartNewGame();
        }

        public override void OnNetworkDespawn()
        {
            ClearHomes();
            ClearSnitchFixtures();
            DespawnChatter();
            m_Orders.OnListChanged -= OnOrdersChanged;
            m_Messages.OnListChanged -= OnMessagesChanged;
            m_CustomerStates.OnListChanged -= OnCustomersChanged;
            m_Memories.OnListChanged -= OnMemoryChanged;
            m_Listed.OnValueChanged -= OnListedChanged;
            m_ListPrices.OnListChanged -= OnListPricesChanged;
        }

        void OnListedChanged(int previous, int current) => Changed?.Invoke();

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnOrdersChanged(NetworkListEvent<Order> e)
        {
            foreach (var home in m_Homes.Values) home.Refresh(this);
            Changed?.Invoke();
        }
        void OnCustomersChanged(NetworkListEvent<CustomerState> e) => Changed?.Invoke();

        void OnMessagesChanged(NetworkListEvent<PhoneMessage> e)
        {
            if (e.Type == NetworkListEvent<PhoneMessage>.EventType.Add)
                MessageReceived?.Invoke(e.Value);
            Changed?.Invoke();
        }

        // ================================================================ reading (all peers)

        public int OrderCount => m_Orders.Count;
        public Order GetOrderAt(int index) => m_Orders[index];
        public int MessageCount => m_Messages.Count;
        public PhoneMessage GetMessageAt(int index) => m_Messages[index];

        public CustomerState GetCustomerState(int index) =>
            index >= 0 && index < m_CustomerStates.Count ? m_CustomerStates[index] : default;

        public bool TryGetOrder(int id, out Order order)
        {
            var index = FindOrderIndex(id);
            order = index >= 0 ? m_Orders[index] : default;
            return index >= 0;
        }

        /// <summary>The accepted order this customer should be at the meeting spot for right now, if any.</summary>
        public bool TryGetMeetingOrder(int customerIndex, double now, out Order order)
        {
            for (var i = 0; i < m_Orders.Count; i++)
            {
                var o = m_Orders[i];
                if (o.CustomerIndex == customerIndex && SalesRules.CustomerShouldBeAtMeeting(o, now, m_Settings,
                        Vector3.Distance(HangoutOf(customerIndex), SpotPosition(o))))
                {
                    order = o;
                    return true;
                }
            }
            order = default;
            return false;
        }

        // Preserve saved spot indices. Only the choice of new destinations is gated.
        int ChooseMeetingSpot(int customer = -1)
        {
            if (m_Spots.Length == 0 || UnityEngine.Random.value < m_DoorMeetingChance)
            {
                if (customer < 0) return -1;
                if (m_Homes.TryGetValue(customer, out var home) && home.Available) return Order.DeliverySpot;
            }
            var area = m_Roster.Get(customer)?.Area ?? World.TownArea.Burrows;
            if (area != World.TownArea.Burrows && UnityEngine.Random.value < m_Settings.OwnAreaChance)
            {
                int nearby = RandomSpot(area);
                if (nearby >= 0) return nearby;
            }
            return RandomSpot(null);
        }

        /// <summary>A meeting spot that can be reached now, in one area or anywhere. -1 if there is none.</summary>
        int RandomSpot(World.TownArea? area)
        {
            bool Fits(MeetingSpot spot) => spot && spot.Available && (area == null || spot.Area == area);
            int count = 0;
            foreach (var spot in m_Spots)
                if (Fits(spot)) count++;
            if (count == 0) return -1;
            int choice = UnityEngine.Random.Range(0, count);
            for (int i = 0; i < m_Spots.Length; i++)
                if (Fits(m_Spots[i]) && choice-- == 0) return i;
            return -1;
        }

        /// <summary>Where a customer spends their free time right now.</summary>
        internal Vector3 HangoutOf(int customer)
        {
            var definition = m_Roster.Get(customer);
            return definition == null ? Vector3.zero : definition.Hangout(GetCustomerState(customer).Known, World.TownAreas.IsOpen(definition.Area));
        }

        public Vector3 SpotPosition(in Order order)
        {
            if (DeliveryHome(order, out var home)) return home.Step;
            if (order.SpotIndex >= 0 && order.SpotIndex < m_Spots.Length && m_Spots[order.SpotIndex] != null)
                return m_Spots[order.SpotIndex].transform.position;
            var customer = m_Roster.Get(order.CustomerIndex);
            return customer != null ? HangoutOf(order.CustomerIndex) : Vector3.zero;
        }

        public string SpotName(in Order order)
        {
            if (DeliveryHome(order, out var home)) return home.Address;
            if (order.SpotIndex >= 0 && order.SpotIndex < m_Spots.Length && m_Spots[order.SpotIndex] != null)
                return m_Spots[order.SpotIndex].DisplayName;
            var customer = m_Roster.Get(order.CustomerIndex);
            return customer != null ? $"{customer.DisplayName}'s hangout" : "their hangout";
        }

        int FindOrderIndex(int id)
        {
            for (var i = 0; i < m_Orders.Count; i++)
            {
                if (m_Orders[i].Id == id)
                    return i;
            }
            return -1;
        }

        // ================================================================ requests (clients)

        public void RequestResponse(int orderId, OrderResponse response) => RespondRpc(orderId, response);

        public void RequestDeal(int orderId) => DealRpc(orderId);

        [Rpc(SendTo.Server)]
        void RespondRpc(int orderId, OrderResponse response)
        {
            var index = FindOrderIndex(orderId);
            if (index < 0)
                return;
            var order = m_Orders[index];
            var customer = m_Roster.Get(order.CustomerIndex);
            if (customer == null || order.State != OrderState.Pending)
                return;

            switch (response)
            {
                case OrderResponse.Accept:
                    if (SalesRules.Accept(ref order))
                        m_Orders[index] = order;
                    break;
                case OrderResponse.Decline:
                    if (SalesRules.Decline(ref order))
                    {
                        m_Orders[index] = order;
                        ServerChangeLoyalty(order.CustomerIndex, SalesRules.LoyaltyChangeFor(OrderState.Declined, m_Settings));
                    }
                    break;
            }
        }

        [Rpc(SendTo.Server)]
        void DealRpc(int orderId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerDeal(sender, orderId, out var payment, out var tip);
            ServerEndHandover(sender);
            DealResultRpc(result, payment, tip, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void DealResultRpc(DealResult result, int payment, int tip, RpcParams rpcParams) => DealResolved?.Invoke(result, payment, tip);

        DealResult ServerDeal(ulong sender, int orderId, out int payment, out int tip)
        {
            payment = tip = 0;
            var state = GameState.Instance;
            var index = FindOrderIndex(orderId);
            if (state == null || index < 0)
                return DealResult.NoSuchOrder;
            if (!NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return DealResult.WrongPlace;
            var backpack = FindBackpack(client.PlayerObject);
            if (backpack == null)
                return DealResult.MissingStock;

            var order = m_Orders[index];
            if (Gains.PlayerMuscle.ServerBlocksDeal(sender, AngerAt(order.CustomerIndex, state.Now)))
                return DealResult.TooAngry;
            var spot = SpotPosition(order);
            var playerPosition = client.PlayerObject.transform.position;
            var distance = Vector2.Distance(new Vector2(playerPosition.x, playerPosition.z), new Vector2(spot.x, spot.z));
            var npc = CustomerNpc.Find(order.CustomerIndex);
            var customerThere = npc != null && npc.IsAtMeetingFor(order.Id);
            var now = state.Now;

            var slots = backpack.Snapshot();
            var result = SalesRules.ValidateDeal(order, now, m_Settings, distance, customerThere, slots, state.Catalog);
            if (result != DealResult.Ok)
                return result;
            var packedQuality = Progress.ProgressRules.PackedQuality(slots, order.ProductIndex, order.Quantity, now, order.Dust);
            var grade = Powder.BlendRules.GradeTaken(slots, order.ProductIndex, order.Quantity, now, order.Dust);
            var dose = DustRules.DoseTaken(slots, order.ProductIndex, order.Quantity, now, order.Dust);
            var extra = Powder.BlendDirector.EffectTaken(slots, order.ProductIndex, order.Quantity, now, order.Dust);
            if (!SalesRules.TryCompleteDeal(ref order, slots, now, backpack.SpoilRate, state.Catalog, m_Settings, out var outcome))
                return DealResult.MissingStock;
            ApplyPowder(state.Catalog.Get(order.ProductIndex), order, grade, extra.PricePercent, ref outcome);
            ApplyDeliveryTip(order, ref outcome);
            outcome.LoyaltyDelta = Powder.AdditiveRules.Loyalty(outcome.LoyaltyDelta, extra);
            if (dose < order.Dust)
                outcome.LoyaltyDelta = Math.Min(0, outcome.LoyaltyDelta); // not what they asked for

            // Customers do not haggle with a Toned dealer, or anyone bigger.
            var muscle = Gains.PlayerMuscle.Find(sender);
            if (muscle != null && Gains.MuscleConfig.Settings != null)
            {
                var bonus = Gains.MuscleRules.DealBonus(order.Price, muscle.Stage, Gains.MuscleConfig.Settings);
                outcome.Payment += bonus;
                outcome.Tip += bonus;
            }

            backpack.ServerApply(slots);
            m_Orders[index] = order;
            state.AddCash(outcome.Payment);
            ServerDealDone?.Invoke();
            ServerFeedBuyer(order.CustomerIndex, state.Catalog.Get(order.ProductIndex), order.Quantity, now, null, order.Peptides,
                RageRules.FromGoods(extra.Anger, dose, order.Quantity, m_Settings));
            ServerSold?.Invoke(order.ProductIndex, order.Quantity, sender);
            ServerSoldPeptides(order.Peptides, sender);
            payment = outcome.Payment;
            tip = outcome.Tip;

            var customerState = m_CustomerStates[order.CustomerIndex];
            customerState.Deals++;
            m_CustomerStates[order.CustomerIndex] = customerState;
            ServerAddMessage(order.CustomerIndex, outcome.Late ? MessageKind.DealLate : MessageKind.DealDone, order.Id, outcome.Tip);
            ServerRemember(order.CustomerIndex, outcome.Late ? Encounter.Late : order.IsDelivery ? Encounter.Delivery : Encounter.OnTime, order.ProductIndex);
            ServerChangeLoyalty(order.CustomerIndex, outcome.LoyaltyDelta);
            ServerDeliverDust(order.CustomerIndex, dose, order.Dust);
            Progress.ProgressDirector.Instance?.ServerOnDeal(outcome.Late, packedQuality, outcome.LoyaltyDelta, outcome.Payment);

            // Anyone who sees it now has a few seconds to get it on camera.
            ServerMarkSale(sender, order.CustomerIndex);
            ServerReactToSale(npc, client.PlayerObject, order.ProductIndex, !outcome.Late && outcome.LoyaltyDelta >= 0 && outcome.Tip >= 0);
            if (order.IsDelivery) CheckNeighbours(sender, playerPosition);

            // Every deal warms you up a little; one an officer sees warms you up a lot.
            if (Law.HeatDirector.Instance != null)
                Law.HeatDirector.Instance.ServerReportDeal(sender, playerPosition,
                    WithPeptideHeat(Powder.BlendDirector.HeatWeight(state.Catalog.Get(order.ProductIndex)) * extra.Heat, order.Peptides));
            return DealResult.Ok;
        }

        /// <summary>Homemade powder (0.1.23), shakes and bars (0.1.24) are paid by how good the batch was (and the powder by its
        /// flavour), instead of a tip for freshness. The tip can be negative: gritty powder gets money knocked off.</summary>
        static void ApplyPowder(ProductDefinition product, in Order order, int grade, float extraPercent, ref DealOutcome outcome)
        {
            if (!Powder.BlendDirector.IsMade(product))
                return;
            outcome.Tip = Powder.BlendDirector.PriceChange(product, order.Price, grade, extraPercent);
            outcome.Payment = order.Price + outcome.Tip + outcome.Bonus + outcome.PeptidePayment;
        }

        static InventoryContainer FindBackpack(NetworkObject player)
        {
            foreach (var container in player.GetComponentsInChildren<InventoryContainer>())
            {
                if (container.Kind == ContainerKind.Backpack)
                    return container;
            }
            return null;
        }

        // ================================================================ host simulation

        void ServerStartNewGame()
        {
            var now = GameState.Instance != null ? GameState.Instance.Now : 0;
            m_Orders.Clear();
            m_Messages.Clear();
            m_CustomerStates.Clear();
            m_Growth.Clear();
            m_InspectedClub.Value = 0;
            m_NextInspectionDay = 0;
            m_Memories.Clear();
            m_LastGrowthTick = double.NaN;
            m_NextSpecialAt = now;
            m_NextIntroductionAt = 0;
            m_ListPrices.Clear();
            m_Listed.Value = 0; // a new crew has nothing up for sale yet
            m_StoryOrderSent = false;
            ServerResetSnitch();
            m_NextOrderAt = new double[m_Roster.Count];
            var known = 0;
            for (var i = 0; i < m_Roster.Count; i++)
            {
                var customer = m_Roster.Get(i);
                var isKnown = customer != null && customer.KnownAtStart;
                m_CustomerStates.Add(new CustomerState { Known = isKnown });
                // The first known customer texts soon; the others are spread out after them.
                m_NextOrderAt[i] = isKnown
                    ? now + SalesRules.Hours(m_Settings.FirstOrderDelayHours) + known++ * SalesRules.Hours(m_Settings.BaseHoursBetweenOrders * 0.35f)
                    : double.MaxValue;
            }
        }

        void Update()
        {
            if (!IsServer || !IsSpawned || GameState.Instance == null || !GameState.Instance.IsSpawned)
                return;
            if (World.LiberationDirector.OnTheDay)
                return; // the clock stands still, and everybody is in the street
            ServerChatterTick();
            if (Time.unscaledTime < m_NextTick)
                return;
            m_NextTick = Time.unscaledTime + k_TickSeconds;
            ServerTick(GameState.Instance.Now);
            ServerSnitchTick(GameState.Instance.Now);
            ServerInspectionTick(GameState.Instance.Now);
        }

        void ServerTick(double now)
        {
            // Lapse unanswered orders and missed meetings.
            for (var i = 0; i < m_Orders.Count; i++)
            {
                var order = m_Orders[i];
                if (!order.IsOpen || !SalesRules.Expire(ref order, now, m_Settings))
                    continue;
                m_Orders[i] = order;
                if (order.State == OrderState.Missed) ServerRemember(order.CustomerIndex, Encounter.Missed);
                ServerChangeLoyalty(order.CustomerIndex, SalesRules.LoyaltyChangeFor(order, m_Settings));
                ServerAddMessage(order.CustomerIndex, order.State == OrderState.Missed ? MessageKind.Missed : MessageKind.Ignored, order.Id, 0);
                if (order.State == OrderState.Missed && order.Dust > 0)
                    ServerDustLetDown(order.CustomerIndex, now);
                ServerOrderMissed?.Invoke(); // ignored texts and no-shows are both missed deals
                m_NextOrderAt[order.CustomerIndex] = Math.Max(m_NextOrderAt[order.CustomerIndex],
                    now + SalesRules.NextOrderDelay(GetCustomerState(order.CustomerIndex).Loyalty, m_Settings, UnityEngine.Random.value));
            }

            // Forget old closed orders so the list stays small.
            var closed = 0;
            for (var i = m_Orders.Count - 1; i >= 0; i--)
            {
                if (!m_Orders[i].IsOpen && ++closed > k_KeepClosedOrders)
                    m_Orders.RemoveAt(i);
            }

            ServerTickGrowth(now);

            if (!SalesRules.IsOrderingHour(now, m_Settings))
                return;

            ServerWaitingIntroductions(now);
            ServerTickDust(now);
            ServerTickSpecial(now);

            var open = 0;
            for (var i = 0; i < m_Orders.Count; i++)
            {
                if (m_Orders[i].IsOpen && !m_Orders[i].IsSpecial && !Runners.RunnerDirector.IsDealerOrder(m_Orders[i].Id))
                    open++;
            }

            // The Kevin Job: while day one's story runs, Kevin is the first to text, as soon as something he wants is listed.
            var storyCustomer = !m_StoryOrderSent && Progress.StoryMission.Active ? StoryCustomerIndex() : -1;
            var knownCustomers = 0;
            foreach (var state in m_CustomerStates)
                if (state.Known) knownCustomers++;
            var radio = Progress.ProgressDirector.Factor(Progress.UpgradeEffect.PirateRadio);
            var maxOpen = Progress.LateGameRules.OpenOrders(SalesRules.MaxOpenOrders(m_Settings, knownCustomers), radio);
            // Whoever has waited longest texts first, so a full order book never shuts out the end of the roster.
            foreach (var c in SalesRules.LongestWaitingFirst(m_NextOrderAt))
            {
                if (open >= maxOpen)
                    break;
                var story = c == storyCustomer;
                if (storyCustomer >= 0 && !story)
                    continue;
                if (!GetCustomerState(c).Known || (!story && now < m_NextOrderAt[c]) || HasOpenOrder(c, now) || Runners.RunnerDirector.IsEmployed(c)
                    || Runners.RunnerDirector.BuysFromDealer(c))
                    continue;
                var spot = ChooseMeetingSpot(story ? -1 : c);
                var id = m_LastOrderId.Value + 1;
                if (!SalesRules.TryCreateOrder(id, c, m_Roster.Get(c), GameState.Instance.Catalog, now, spot, m_Settings,
                        UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value, out var order,
                        WhatTheyLookAt(c),
                        Days.DayDirector.Trend, p => CustomPrice(GameState.Instance.Catalog.IndexOf(p))))
                {
                    // Nothing they want is on Flexlist (or unlocked) yet: they check again later.
                    m_NextOrderAt[c] = now + SalesRules.Hours(m_Settings.FirstOrderDelayHours);
                    continue;
                }
                var hook = GetCustomerState(c).Hook;
                var delay = SalesRules.NextOrderDelay(GetCustomerState(c).Loyalty, m_Settings, UnityEngine.Random.value) / DustRules.OrderRate(hook, m_Settings) / radio;
                // 0.1.33: a rival crew on the street (a street event) takes some of the orders.
                if (!story && UnityEngine.Random.value >= DustRules.Eager(ListBuyChance(order.ProductIndex), hook, m_Settings)
                        * Regime.RegimeDirector.Modifiers.OrderChanceMultiplier)
                {
                    // Saw the price on Flexlist and thought better of it: no text, and they look again when they'd next order.
                    m_NextOrderAt[c] = now + delay;
                    continue;
                }
                if (Powder.BlendDirector.IsMade(GameState.Instance.Catalog.Get(order.ProductIndex)))
                    order.Dust = WantedDust(c);
                ServerMaybeAddPeptides(ref order, c);
                m_LastOrderId.Value = id;
                m_Orders.Add(order);
                open++;
                if (story)
                    m_StoryOrderSent = true;
                ServerAddMessage(c, MessageKind.OrderRequest, id, order.Price);
                m_NextOrderAt[c] = now + delay / PriceRules.OrderRate(ListPrice(order.ProductIndex), NormalPrice(GameState.Instance.Catalog.Get(order.ProductIndex)), m_Settings);
            }
        }

        /// <summary>The story's customer (Kevin), by roster index; -1 if the roster hasn't got them, and then nobody waits.</summary>
        int StoryCustomerIndex()
        {
            for (var c = 0; c < m_Roster.Count; c++)
            {
                var customer = m_Roster.Get(c);
                if (customer == null || customer.Id != m_StoryCustomerId)
                    continue;
                if (HasOpenOrder(c))
                {
                    m_StoryOrderSent = true; // already texted (a loaded game): the others can go ahead
                    return -1;
                }
                return GetCustomerState(c).Known && !Runners.RunnerDirector.IsEmployed(c) && !Runners.RunnerDirector.BuysFromDealer(c) ? c : -1;
            }
            return -1;
        }

        /// <summary>With a time: an accepted special order far enough off doesn't count.</summary>
        bool HasOpenOrder(int customerIndex, double now = double.MaxValue)
        {
            for (var i = 0; i < m_Orders.Count; i++)
            {
                if (m_Orders[i].CustomerIndex == customerIndex && m_Orders[i].IsOpen
                    && !SpecialOrderRules.LeavesRoomForOrder(m_Orders[i], now, m_Settings))
                    return true;
            }
            return false;
        }

        void ServerChangeLoyalty(int customerIndex, int delta)
        {
            if (delta == 0 || customerIndex < 0 || customerIndex >= m_CustomerStates.Count)
                return;
            var state = m_CustomerStates[customerIndex];
            state.Loyalty = SalesRules.ApplyLoyalty(state.Loyalty, DustRules.Loyalty(delta, state.Hook, m_Settings));

            // Happy customers pass your number on.
            ServerGiveReferrals(customerIndex, ref state);
            ServerCheckStory(customerIndex, ref state);
            m_CustomerStates[customerIndex] = state;
        }

        /// <summary>Nobody sends you to somebody behind a closed gate: that introduction waits.</summary>
        static bool CanIntroduce(CustomerDefinition customer) => World.TownAreas.IsOpen(customer.Area);

        /// <summary>Host: a gate has opened (or an older save is loaded), so introductions that waited come in, one at a time.</summary>
        void ServerWaitingIntroductions(double now)
        {
            if (now < m_NextIntroductionAt)
                return;
            for (var i = 0; i < m_CustomerStates.Count; i++)
            {
                var state = m_CustomerStates[i];
                if (!state.Known || !ServerGiveReferrals(i, ref state, true))
                    continue;
                m_CustomerStates[i] = state;
                m_NextIntroductionAt = now + SalesRules.Hours(m_Settings.WaitingIntroductionHours);
                return;
            }
        }

        /// <summary>Host: everybody this customer now introduces, or just the first who lives in a later area. True if anybody was new.</summary>
        bool ServerGiveReferrals(int customerIndex, ref CustomerState state, bool waiting = false)
        {
            var customer = m_Roster.Get(customerIndex);
            var introduced = false;
            foreach (var referralIndex in SalesRules.NewReferrals(customer, state.Loyalty, state.ReferralsGiven, CanIntroduce))
            {
                if (waiting && customer.Referrals[referralIndex].Customer.Area == World.TownArea.Burrows)
                    continue;
                state.ReferralsGiven |= 1 << referralIndex;
                var newIndex = m_Roster.IndexOf(customer.Referrals[referralIndex].Customer);
                if (newIndex < 0 || m_CustomerStates[newIndex].Known)
                    continue;
                var newState = m_CustomerStates[newIndex];
                newState.Known = true;
                m_CustomerStates[newIndex] = newState;
                var now = GameState.Instance != null ? GameState.Instance.Now : 0;
                m_NextOrderAt[newIndex] = now + SalesRules.Hours(m_Settings.ReferralFirstOrderHours);
                ServerAddMessage(newIndex, MessageKind.Referral, 0, customerIndex);
                introduced = true;
                if (waiting)
                    break;
            }
            return introduced;
        }

        /// <summary>Host: their story moves on when they trust you enough and have grown enough on your product (0.1.34), and
        /// they text when their new size starts to show. One beat of each at a time.</summary>
        bool ServerCheckStory(int customerIndex, ref CustomerState state)
        {
            var customer = m_Roster.Get(customerIndex);
            if (customer == null || !state.Known)
                return false;
            var muscle = GrowthAt(customerIndex, GameState.Instance != null ? GameState.Instance.Now : 0);
            var changed = false;
            var lines = customer.ArcLines != null ? customer.ArcLines.Length : 0;
            var beat = ArcRules.NextBeat(state.Loyalty, state.Arc, m_Settings.ArcThresholds, lines, muscle, m_Settings.ArcMuscle);
            if (beat >= 0)
            {
                state.Arc = beat + 1;
                ServerAddMessage(customerIndex, MessageKind.ArcBeat, 0, beat);
                if (ArcRules.IsLast(beat, lines))
                    ServerGiveArcGift(customer);
                changed = true;
            }
            var size = ArcRules.NextSize(muscle, state.Size, m_Settings.SizeThresholds, customer.SizeLines != null ? customer.SizeLines.Length : 0);
            if (size >= 0)
            {
                state.Size = size + 1;
                ServerAddMessage(customerIndex, MessageKind.SizeBeat, 0, size);
                changed = true;
            }
            return changed;
        }

        void ServerGiveArcGift(CustomerDefinition customer)
        {
            var amount = customer.ArcGiftAmount;
            switch (customer.ArcGift)
            {
                case ArcGift.Cash:
                    GameState.Instance?.AddCash(amount);
                    break;
                case ArcGift.Reputation:
                    Progress.ProgressDirector.Instance?.ServerAddReputation(amount);
                    break;
                case ArcGift.CoolDistrict:
                    Law.HeatDirector.Instance?.ServerCoolDistrict(amount);
                    break;
            }
            Debug.Log($"[Sales] {customer.DisplayName}'s story is done: {customer.ArcGift} {amount}.");
        }

        /// <summary>Server only: a customer saw a watcher and left the meeting.</summary>
        public void ServerReportSpooked(int customerIndex, int orderId, double backAt)
        {
            // Value: the minute of the day they are back at the spot, so the text can say so.
            if (IsServer)
                ServerAddMessage(customerIndex, MessageKind.Spooked, orderId, (int)Math.Floor(SalesRules.HourOfDay(backAt) * 60));
        }

        void ServerAddMessage(int customerIndex, MessageKind kind, int orderId, int value)
        {
            var now = GameState.Instance != null ? GameState.Instance.Now : 0;
            while (m_Messages.Count >= k_MaxMessages)
                m_Messages.RemoveAt(0);
            m_Messages.Add(new PhoneMessage { CustomerIndex = customerIndex, Kind = kind, OrderId = orderId, Time = now, Value = value });
        }

        // ================================================================ street offers (0.1.6)

        const float k_OfferReach = 4.5f;
        readonly Dictionary<ulong, double> m_LastOfferAt = new Dictionary<ulong, double>();

        /// <summary>Local: offer goods to anyone. The host answers with <see cref="OfferResolved"/>.</summary>
        /// <param name="peptides">Vials of peptides on top of the protein (0: none). Peptides are never offered alone.</param>
        public void RequestOffer(IOfferTarget target, int productIndex, int quantity, PriceTier tier, int peptides = 0)
        {
            if (target?.NetworkObject != null)
                OfferRpc(target.NetworkObject, productIndex, quantity, tier, peptides);
        }

        [Rpc(SendTo.Server)]
        void OfferRpc(NetworkObjectReference targetRef, int productIndex, int quantity, PriceTier tier, int peptides,
            RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var outcome = ServerOffer(sender, targetRef, productIndex, quantity, tier, peptides, out var payment, out var liked);
            ServerEndHandover(sender);
            var lines = m_StreetSettings != null ? StreetSaleRules.LinesFor(outcome, m_StreetSettings) : null;
            var line = StreetSaleRules.PickLine(lines, UnityEngine.Random.value);
            OfferResultRpc(outcome, payment, line, liked, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void OfferResultRpc(OfferOutcome outcome, int payment, int line, bool liked, RpcParams rpcParams) =>
            OfferResolved?.Invoke(outcome, payment, line, liked);

        OfferOutcome ServerOffer(ulong sender, NetworkObjectReference targetRef, int productIndex, int quantity, PriceTier tier,
            int peptides, out int payment, out bool liked)
        {
            payment = 0;
            liked = false;
            var state = GameState.Instance;
            var s = m_StreetSettings;
            if (state == null || s == null || !targetRef.TryGet(out var targetObject))
                return OfferOutcome.Invalid;
            var target = targetObject.GetComponent<IOfferTarget>();
            if (target is CustomerNpc customerNpc && (customerNpc.InsideHome || customerNpc.Answering || customerNpc.Lifting))
                return OfferOutcome.Invalid;
            if (target is ISnitch { Filming: true })
                return OfferOutcome.NotNow; // busy with their phone
            var product = state.Catalog.Get(productIndex);
            if (target == null || product == null || product.BaseSellPrice <= 0 || quantity < 1 || quantity > s.MaxQuantity)
                return OfferOutcome.Invalid;
            // Peptides only go on top of protein, and only when they're unlocked.
            var peptideIndex = PeptideIndex;
            if (PeptideRules.IsAddOn(product) || peptides < 0 || peptides > (m_Settings != null ? m_Settings.MaxPeptideVials : 0)
                || (peptides > 0 && (peptideIndex < 0 || !PeptideRules.CanCarryAddOn(product) || !Progress.ProgressDirector.IsProductAvailable(Peptides))))
                return OfferOutcome.Invalid;
            if (!NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return OfferOutcome.Invalid;
            var heat = client.PlayerObject.GetComponentInChildren<Law.PlayerHeat>();
            if (heat != null && heat.IsBusy)
                return OfferOutcome.Invalid;
            if (Gains.PlayerMuscle.ServerBlocksDeal(sender, BuyerAngerOf(target, state.Now)))
                return OfferOutcome.Invalid;
            var playerPosition = client.PlayerObject.transform.position;
            if (Vector3.Distance(playerPosition, targetObject.transform.position) > k_OfferReach)
                return OfferOutcome.TooFar;
            var backpack = FindBackpack(client.PlayerObject);
            if (backpack == null)
                return OfferOutcome.MissingStock;
            var slots = backpack.Snapshot();
            var now = state.Now;
            if (SalesRules.CountFresh(slots, productIndex, now) < quantity
                || (peptides > 0 && SalesRules.CountFresh(slots, peptideIndex, now) < peptides))
                return OfferOutcome.MissingStock;

            var facts = target.ServerOfferTarget(product, productIndex);
            var buyerKey = BuyerKey(target);
            if (buyerKey.HasValue) facts.Relationship = MemoryOf(buyerKey.Value).TradeModifier(now);
            if (!facts.IsOfficer)
                facts.RegimeLoyalty *= Regime.RegimeDirector.StreetLoyaltyFactor; // crew posters (and a better fountain) make the street think twice
            var seller = Gains.PlayerMuscle.Find(sender);
            if (seller != null && Gains.MuscleConfig.Settings != null)
                facts.Intimidation = Gains.MuscleRules.Intimidation(seller.Stage, Gains.MuscleConfig.Settings);
            liked = facts.Likes;
            if (targetObject.TryGetComponent<CitizenNpc>(out var citizen))
                citizen.ServerPause(playerPosition, 4f);
            var key = targetObject.NetworkObjectId;
            if (!facts.IsOfficer && m_LastOfferAt.TryGetValue(key, out var last) && StreetSaleRules.OnCooldown(last, now, s))
                return OfferOutcome.NotNow;

            var watched = false;
            foreach (var officer in Law.OfficerNpc.All)
            {
                if (officer != null && officer.gameObject != targetObject.gameObject && officer.IsOnDuty && officer.CanSee(playerPosition + Vector3.up * 1.2f))
                    watched = true;
            }
            var total = DemandRules.Apply(StreetSaleRules.TotalPrice(product, tier, quantity, s), Days.DayDirector.PriceFactor(product));
            var peptideTotal = peptides > 0
                ? DemandRules.Apply(StreetSaleRules.TotalPrice(Peptides, tier, peptides, s), Days.DayDirector.PriceFactor(Peptides))
                : 0;
            var outcome = StreetSaleRules.Resolve(facts, tier, total + peptideTotal, watched, UnityEngine.Random.value, UnityEngine.Random.value, s);
            m_LastOfferAt[key] = now;
            var customerIndex = target.CustomerIndex;
            var wanted = WantedDust(customerIndex);
            var lawDirector = Law.HeatDirector.Instance;

            switch (outcome)
            {
                case OfferOutcome.Bought:
                    var extra = Powder.BlendDirector.EffectTaken(slots, productIndex, quantity, now, wanted);
                    total += Powder.BlendDirector.PriceChange(product, total, Powder.BlendRules.GradeTaken(slots, productIndex, quantity, now, wanted), extra.PricePercent);
                    var dose = DustRules.DoseTaken(slots, productIndex, quantity, now, wanted);
                    if (!SalesRules.TryTakeFresh(slots, productIndex, quantity, now, backpack.SpoilRate, product.ShelfLifeDays, out _, wanted))
                        return OfferOutcome.MissingStock;
                    if (peptides > 0)
                        SalesRules.TryTakeFresh(slots, peptideIndex, peptides, now, backpack.SpoilRate, Peptides.ShelfLifeDays, out _);
                    total += peptideTotal;
                    backpack.ServerApply(slots);
                    state.AddCash(total);
                    payment = total;
                    ServerDealDone?.Invoke();
                    ServerFeedBuyer(customerIndex, product, quantity, now, citizen, peptides, RageRules.FromGoods(extra.Anger, dose, quantity, m_Settings));
                    ServerSold?.Invoke(productIndex, quantity, sender);
                    ServerSoldPeptides(peptides, sender);
                    if (lawDirector != null)
                        lawDirector.ServerReportDeal(sender, playerPosition, WithPeptideHeat(Powder.BlendDirector.HeatWeight(product) * extra.Heat, peptides));
                    ServerAfterStreetSale(customerIndex, citizen);
                    ServerMarkSale(sender, buyerKey);
                    ServerReactToSale(targetObject, client.PlayerObject, productIndex, extra.Loyalty >= 0);
                    if (GetCustomerState(customerIndex).Known)
                        ServerChangeLoyalty(customerIndex, (int)Math.Round(extra.Loyalty));
                    ServerDeliverDust(customerIndex, dose, 0);
                    Progress.ProgressDirector.Instance?.ServerOnStreetSale(total);
                    break;
                case OfferOutcome.DeclinedPolitely:
                    ServerReactToRefusal(targetObject, client.PlayerObject);
                    break;
                case OfferOutcome.DeclinedAnnoyed:
                    ServerReactToRefusal(targetObject, client.PlayerObject);
                    if (lawDirector != null && heat != null)
                        lawDirector.ServerAddHeat(heat, s.AnnoyedHeat);
                    if (customerIndex >= 0 && GetCustomerState(customerIndex).Known)
                        ServerChangeLoyalty(customerIndex, s.LoyaltyOnAnnoyed);
                    break;
                case OfferOutcome.Reported:
                    // They need a picture first. With one, they show it to the nearest officer (ServerPhotoDone).
                    ServerMarkAct(sender, IllegalAct.Selling);
                    if (citizen != null)
                        citizen.ServerStartPhoto(heat, PhotoUse.Officer, s.ReportHeat);
                    else if (target is CustomerNpc witness)
                        witness.ServerStartPhoto(heat, PhotoUse.Officer, s.ReportHeat);
                    break;
                case OfferOutcome.OfficerSearch:
                    var officerNpc = targetObject.GetComponent<Law.OfficerNpc>();
                    if (lawDirector != null && heat != null && officerNpc != null)
                        lawDirector.ServerStartSearch(heat, officerNpc, Law.SearchKind.Patrol);
                    break;
            }
            if (buyerKey.HasValue)
                ServerRemember(buyerKey.Value, outcome switch
                {
                    OfferOutcome.Bought => tier == PriceTier.Greedy ? Encounter.GreedySale : Encounter.StreetSale,
                    OfferOutcome.DeclinedAnnoyed => Encounter.Annoyed,
                    _ => Encounter.None
                }, productIndex);
            return outcome;
        }

        void ServerAfterStreetSale(int customerIndex, CitizenNpc citizen)
        {
            var s = m_StreetSettings;
            if (customerIndex >= 0 && customerIndex < m_CustomerStates.Count)
            {
                var customerState = m_CustomerStates[customerIndex];
                if (customerState.Known)
                {
                    customerState.Deals++;
                    m_CustomerStates[customerIndex] = customerState;
                    ServerChangeLoyalty(customerIndex, s.LoyaltyOnBuy);
                }
                else if (UnityEngine.Random.value < s.ContactChance)
                {
                    ServerMakeKnown(customerIndex, MessageKind.StreetContact, 0);
                }
                return;
            }
            if (citizen == null || UnityEngine.Random.value >= s.ReferralChance)
                return;
            ServerPassNumberOn(citizen.CitizenIndex);
        }

        /// <summary>Host: someone they know is looking for a dealer. <paramref name="from"/> is the citizen, or -1 for a stranger.</summary>
        void ServerPassNumberOn(int from)
        {
            var unknown = new List<int>();
            for (var i = 0; i < m_CustomerStates.Count; i++)
            {
                if (!m_CustomerStates[i].Known && CanIntroduce(m_Roster.Get(i)))
                    unknown.Add(i);
            }
            if (unknown.Count > 0)
                ServerMakeKnown(unknown[UnityEngine.Random.Range(0, unknown.Count)], MessageKind.StreetReferral, from);
        }

        void ServerMakeKnown(int customerIndex, MessageKind kind, int value)
        {
            var known = m_CustomerStates[customerIndex];
            known.Known = true;
            m_CustomerStates[customerIndex] = known;
            var now = GameState.Instance != null ? GameState.Instance.Now : 0;
            m_NextOrderAt[customerIndex] = now + SalesRules.Hours(m_Settings.ReferralFirstOrderHours);
            ServerAddMessage(customerIndex, kind, 0, value);
        }

        static Law.OfficerNpc NearestOfficer(Vector3 position, float radius)
        {
            Law.OfficerNpc best = null;
            var bestDistance = radius;
            foreach (var officer in Law.OfficerNpc.All)
            {
                // Only patrolling officers leave what they are doing; one on his post stays put.
                if (officer == null || officer.Mode != Law.OfficerMode.Patrol)
                    continue;
                var distance = Vector3.Distance(officer.transform.position, position);
                if (distance <= bestDistance)
                {
                    best = officer;
                    bestDistance = distance;
                }
            }
            return best;
        }

        // ================================================================ runners (0.1.9, host)

        /// <summary>Host: a text from a customer about running for the crew (an offer).</summary>
        public void ServerAddRunnerMessage(int customerIndex, MessageKind kind, int value)
        {
            if (IsServer)
                ServerAddMessage(customerIndex, kind, 0, value);
        }

        /// <summary>Host: loyalty changes for a runner who is fired or quits.</summary>
        public void ServerChangeLoyaltyBy(int customerIndex, int delta)
        {
            if (IsServer)
                ServerChangeLoyalty(customerIndex, delta);
        }

        /// <summary>Host: a customer was hired as a runner; their open orders are called off without hard feelings.</summary>
        public void ServerCancelOpenOrders(int customerIndex)
        {
            if (!IsServer)
                return;
            for (var i = 0; i < m_Orders.Count; i++)
            {
                var order = m_Orders[i];
                if (order.CustomerIndex != customerIndex || !order.IsOpen)
                    continue;
                order.State = OrderState.Declined;
                m_Orders[i] = order;
            }
        }

        /// <summary>Host: a fired runner starts ordering again after a while.</summary>
        public void ServerResumeOrders(int customerIndex)
        {
            if (!IsServer || customerIndex < 0 || customerIndex >= m_NextOrderAt.Length || GameState.Instance == null)
                return;
            m_NextOrderAt[customerIndex] = GameState.Instance.Now + SalesRules.Hours(m_Settings.BaseHoursBetweenOrders);
            var state = m_CustomerStates[customerIndex];
            state.CraveAt = Math.Max(state.CraveAt, GameState.Instance.Now + m_Settings.CravingDays); // no panic on their first day back
            m_CustomerStates[customerIndex] = state;
        }

        /// <summary>
        /// Host: a runner hands over an order at the meeting spot from what they carry. On Ok the carried stock is taken,
        /// the order is done and <paramref name="payment"/> is the cash they now carry. <paramref name="quiet"/>: no text to the crew.
        /// </summary>
        public DealResult ServerRunnerDeal(int orderId, ItemStack[] carried, Vector3 runnerPosition, ulong suspicionKey, out int payment,
            bool quiet = false)
        {
            payment = 0;
            var state = GameState.Instance;
            var index = FindOrderIndex(orderId);
            if (!IsServer || state == null || index < 0)
                return DealResult.NoSuchOrder;
            var order = m_Orders[index];
            var now = state.Now;
            var spot = SpotPosition(order);
            var distance = Vector2.Distance(new Vector2(runnerPosition.x, runnerPosition.z), new Vector2(spot.x, spot.z));
            var npc = CustomerNpc.Find(order.CustomerIndex);
            if (npc && distance <= m_Settings.MeetingRadius && now >= order.WindowStart && DeliveryHome(order, out _))
                npc.ServerRing(order);
            var result = SalesRules.ValidateDeal(order, now, m_Settings, distance, npc != null && npc.IsAtMeetingFor(order.Id), carried,
                state.Catalog);
            if (result != DealResult.Ok)
                return result;
            var packedQuality = Progress.ProgressRules.PackedQuality(carried, order.ProductIndex, order.Quantity, now, order.Dust);
            var grade = Powder.BlendRules.GradeTaken(carried, order.ProductIndex, order.Quantity, now, order.Dust);
            var dose = DustRules.DoseTaken(carried, order.ProductIndex, order.Quantity, now, order.Dust);
            var extra = Powder.BlendDirector.EffectTaken(carried, order.ProductIndex, order.Quantity, now, order.Dust);
            if (!SalesRules.TryCompleteDeal(ref order, carried, now, Spoilage.NormalRate, state.Catalog, m_Settings, out var outcome))
                return DealResult.MissingStock;
            ApplyPowder(state.Catalog.Get(order.ProductIndex), order, grade, extra.PricePercent, ref outcome);
            ApplyDeliveryTip(order, ref outcome);
            outcome.LoyaltyDelta = Powder.AdditiveRules.Loyalty(outcome.LoyaltyDelta, extra);
            if (dose < order.Dust)
                outcome.LoyaltyDelta = Math.Min(0, outcome.LoyaltyDelta);
            m_Orders[index] = order;
            payment = outcome.Payment;
            ServerReactToSale(npc, null, order.ProductIndex, !outcome.Late && outcome.LoyaltyDelta >= 0 && outcome.Tip >= 0);
            ServerDealDone?.Invoke();
            ServerFeedBuyer(order.CustomerIndex, state.Catalog.Get(order.ProductIndex), order.Quantity, now, null, order.Peptides,
                RageRules.FromGoods(extra.Anger, dose, order.Quantity, m_Settings));
            ServerSold?.Invoke(order.ProductIndex, order.Quantity, NetworkManager.ServerClientId);
            ServerSoldPeptides(order.Peptides, NetworkManager.ServerClientId);
            var customerState = m_CustomerStates[order.CustomerIndex];
            customerState.Deals++;
            m_CustomerStates[order.CustomerIndex] = customerState;
            if (!quiet) // a dealer's customers thank the dealer
                ServerAddMessage(order.CustomerIndex, outcome.Late ? MessageKind.DealLate : MessageKind.DealDone, order.Id, outcome.Tip);
            ServerRemember(order.CustomerIndex, outcome.Late ? Encounter.Late : order.IsDelivery ? Encounter.Delivery : Encounter.OnTime, order.ProductIndex);
            ServerChangeLoyalty(order.CustomerIndex, outcome.LoyaltyDelta);
            ServerDeliverDust(order.CustomerIndex, dose, order.Dust);
            Progress.ProgressDirector.Instance?.ServerOnDeal(outcome.Late, packedQuality, outcome.LoyaltyDelta, outcome.Payment);
            if (Law.HeatDirector.Instance != null)
                Law.HeatDirector.Instance.ServerReportRunnerDeal(suspicionKey, runnerPosition,
                    WithPeptideHeat(Powder.BlendDirector.HeatWeight(state.Catalog.Get(order.ProductIndex)) * extra.Heat, order.Peptides));
            return DealResult.Ok;
        }

        // ================================================================ debug (host)

        /// <summary>Host only: an order from this customer right now (for testing).</summary>
        public int ServerDebugForceOrder(int customerIndex)
        {
            if (!IsServer)
                return 0;
            m_NextOrderAt[customerIndex] = 0;
            var state = m_CustomerStates[customerIndex];
            state.Known = true;
            m_CustomerStates[customerIndex] = state;
            ServerTick(GameState.Instance.Now);
            return m_LastOrderId.Value;
        }
    }
}
