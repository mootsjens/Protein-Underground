using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// A customer in the world. The host moves it with the NavMesh: it idles near home, walks to the
    /// meeting spot for an accepted order and waits there. Players hand over the goods with the
    /// interact button. A paranoid customer leaves if it sees anything tagged "Watcher".
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class CustomerNpc : NetworkBehaviour, IInteractable, IOfferTarget
    {
        public const string WatcherTag = "Watcher";
        const float k_ThinkSeconds = 0.25f;
        const float k_ArriveDistance = 1.6f;
        const float k_WalkSpeed = 2.8f;
        const float k_IdleSpeed = 1.1f;
        const float k_IdleRadius = 3f;

        static readonly Dictionary<int, CustomerNpc> s_ByCustomer = new Dictionary<int, CustomerNpc>();

        [SerializeField] int m_CustomerIndex;
        [SerializeField] TextMesh m_NameTag;
        [SerializeField] Renderer[] m_TintedRenderers = new Renderer[0];

        readonly NetworkVariable<int> m_MeetingOrderId = new NetworkVariable<int>();
        readonly NetworkVariable<bool> m_AtMeeting = new NetworkVariable<bool>();

        NavMeshAgent m_Agent;
        float m_NextThink;
        float m_NextIdleMove;
        double m_SpookedUntil = double.MinValue;
        int m_SpookedOrderId;

        public int CustomerIndex => m_CustomerIndex;
        public bool IsAtMeeting => m_AtMeeting.Value;
        public int MeetingOrderId => m_MeetingOrderId.Value;

        public static CustomerNpc Find(int customerIndex) =>
            s_ByCustomer.TryGetValue(customerIndex, out var npc) ? npc : null;

        public bool IsAtMeetingFor(int orderId) => m_AtMeeting.Value && m_MeetingOrderId.Value == orderId;

        CustomerDefinition Definition
        {
            get
            {
                var director = SalesDirector.Instance;
                return director != null ? director.Roster.Get(m_CustomerIndex) : null;
            }
        }

        void Awake() => m_Agent = GetComponent<NavMeshAgent>();

        void Start()
        {
            var definition = Definition;
            if (definition == null)
                return;
            if (m_NameTag != null)
                m_NameTag.text = definition.DisplayName;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", definition.Color);
            foreach (var r in m_TintedRenderers)
            {
                if (r != null)
                    r.SetPropertyBlock(block);
            }
        }

        public override void OnNetworkSpawn()
        {
            s_ByCustomer[m_CustomerIndex] = this;
            // Only the host steers; everyone else follows the synced transform.
            m_Agent.enabled = IsServer;
            if (IsServer)
            {
                m_Agent.speed = k_IdleSpeed;
                var home = Definition != null ? Definition.HomePosition : transform.position;
                if (NavMesh.SamplePosition(home, out var hit, 4f, NavMesh.AllAreas))
                    m_Agent.Warp(hit.position);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (s_ByCustomer.TryGetValue(m_CustomerIndex, out var npc) && npc == this)
                s_ByCustomer.Remove(m_CustomerIndex);
        }

        // ---------------------------------------------------------------- host behaviour

        void Update()
        {
            if (!IsServer || !IsSpawned || Time.time < m_NextThink)
                return;
            m_NextThink = Time.time + k_ThinkSeconds;

            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            var definition = Definition;
            if (director == null || state == null || !state.IsSpawned || definition == null || !m_Agent.isOnNavMesh)
                return;

            // 0.1.9: a customer who works for the crew is walked by the runner director instead.
            if (Runners.RunnerDirector.ServerDrive(this, m_Agent))
            {
                LeaveMeeting();
                return;
            }

            var now = state.Now;
            if (now >= m_SpookedUntil && director.TryGetMeetingOrder(m_CustomerIndex, now, out var order))
            {
                var spot = director.SpotPosition(order);
                if (m_MeetingOrderId.Value != order.Id)
                    m_MeetingOrderId.Value = order.Id;
                m_Agent.speed = k_WalkSpeed;
                var arrived = FlatDistance(transform.position, spot) <= k_ArriveDistance;
                if (!arrived)
                    SetDestination(spot);
                else if (m_Agent.hasPath)
                    m_Agent.ResetPath();
                if (m_AtMeeting.Value != arrived)
                    m_AtMeeting.Value = arrived;

                var nearSpot = SalesRules.WatchesForWatchers(FlatDistance(transform.position, spot), director.Settings);
                if (nearSpot && SeesWatcher(definition.Paranoia, director.Settings))
                {
                    m_SpookedUntil = SalesRules.SpookedBackAt(order, now, director.Settings);
                    if (m_SpookedOrderId != order.Id)
                    {
                        m_SpookedOrderId = order.Id;
                        director.ServerReportSpooked(m_CustomerIndex, order.Id, m_SpookedUntil);
                    }
                    LeaveMeeting();
                    SetDestination(definition.HomePosition);
                }
                return;
            }

            LeaveMeeting();
            Idle(definition.HomePosition);
        }

        void LeaveMeeting()
        {
            if (m_AtMeeting.Value)
                m_AtMeeting.Value = false;
            if (m_MeetingOrderId.Value != 0)
                m_MeetingOrderId.Value = 0;
        }

        void Idle(Vector3 home)
        {
            m_Agent.speed = k_IdleSpeed;
            if (FlatDistance(transform.position, home) > k_IdleRadius * 2f)
            {
                SetDestination(home);
                return;
            }
            if (m_Agent.pathPending || m_Agent.remainingDistance > 0.3f || Time.time < m_NextIdleMove)
                return;
            m_NextIdleMove = Time.time + Random.Range(3f, 8f);
            var target = home + new Vector3(Random.Range(-k_IdleRadius, k_IdleRadius), 0f, Random.Range(-k_IdleRadius, k_IdleRadius));
            SetDestination(target);
        }

        void SetDestination(Vector3 target)
        {
            if (!NavMesh.SamplePosition(target, out var hit, 3f, NavMesh.AllAreas))
                return;
            if (!m_Agent.hasPath || FlatDistance(m_Agent.destination, hit.position) > 0.5f)
                m_Agent.SetDestination(hit.position);
        }

        bool SeesWatcher(float paranoia, SalesSettings settings)
        {
            GameObject[] watchers;
            try
            {
                watchers = GameObject.FindGameObjectsWithTag(WatcherTag);
            }
            catch (UnityException)
            {
                return false; // the tag is not defined in this project
            }

            var eye = transform.position + Vector3.up * 1.6f;
            foreach (var watcher in watchers)
            {
                var target = watcher.transform.position + Vector3.up * 1.2f;
                var distance = Vector3.Distance(eye, target);
                var lineOfSight = !Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore)
                                  || hit.transform.IsChildOf(watcher.transform);
                if (SalesRules.SpotsWatcher(paranoia, distance, lineOfSight, settings))
                    return true;
            }
            return false;
        }

        static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // ---------------------------------------------------------------- interaction (local)

        bool HasDealHere => m_AtMeeting.Value && m_MeetingOrderId.Value > 0 && CurrentOrder(out _);

        // Since 0.1.6 you can offer a customer something any time; at a meeting the button hands over the order instead.
        public bool CanInteract => IsSpawned && (HasDealHere || SalesDirector.Instance != null && SalesDirector.Instance.StreetSettings != null);

        public string OfferName => Definition?.DisplayName ?? "Customer";
        int IOfferTarget.CustomerIndex => m_CustomerIndex;

        public OfferTarget ServerOfferTarget(ProductDefinition product, int productIndex)
        {
            var definition = Definition;
            var director = SalesDirector.Instance;
            if (definition == null || director == null)
                return new OfferTarget { RegimeLoyalty = 1f };
            var state = director.GetCustomerState(m_CustomerIndex);
            return new OfferTarget
            {
                Likes = StreetOffer.Likes(definition.WantedProducts, product),
                Budget = definition.BudgetPerOrder,
                RegimeLoyalty = definition.RegimeLoyalty,
                IsKnownCustomer = state.Known,
                Loyalty = state.Loyalty,
            };
        }

        public string InteractionText
        {
            get
            {
                if (Runners.RunnerDirector.IsEmployed(m_CustomerIndex))
                    return $"{OfferName} (your runner): {Runners.RunnerText.Status(m_CustomerIndex)}";
                if (!HasDealHere || !CurrentOrder(out var order))
                    return $"Offer {OfferName} something";
                var state = GameState.Instance;
                if (state != null && state.Now < order.WindowStart)
                    return $"{Definition?.DisplayName}: \"Not yet. {SalesText.Clock(order.WindowStart)}.\"";
                return $"Hand over {SalesText.Amount(order, state.Catalog)}";
            }
        }

        public void Interact()
        {
            if (Runners.RunnerDirector.IsEmployed(m_CustomerIndex))
                return;
            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            if (!HasDealHere)
            {
                StreetOffer.Open(this);
                return;
            }
            if (director == null || state == null || !CurrentOrder(out var order) || state.Now < order.WindowStart)
                return;
            // Drag the goods into their bag first, in plain sight of anyone watching.
            var request = new HandoverRequest { BuyerName = OfferName, Buyer = NetworkObject, Done = () => director.RequestDeal(order.Id) };
            request.Needs.Add(new HandoverNeed(order.ProductIndex, order.Quantity));
            if (order.Peptides > 0)
                request.Needs.Add(new HandoverNeed(director.PeptideIndex, order.Peptides));
            StreetOffer.Handover(request);
        }

        bool CurrentOrder(out Order order)
        {
            order = default;
            var director = SalesDirector.Instance;
            return director != null && director.TryGetOrder(m_MeetingOrderId.Value, out order) && order.State == OrderState.Accepted;
        }
    }
}
