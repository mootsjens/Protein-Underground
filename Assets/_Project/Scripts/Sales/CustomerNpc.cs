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
    public partial class CustomerNpc : NetworkBehaviour, IInteractable, IOfferTarget
    {
        public const string WatcherTag = "Watcher";
        const float k_ThinkSeconds = 0.25f;
        const float k_ArriveDistance = 1.6f;
        const float k_WalkSpeed = 2.8f;
        const float k_IdleSpeed = 1.1f;
        const float k_IdleRadius = 3f;
        const float k_FarFromHome = 40f;

        static readonly Dictionary<int, CustomerNpc> s_ByCustomer = new Dictionary<int, CustomerNpc>();

        [SerializeField] int m_CustomerIndex;
        [SerializeField] TextMesh m_NameTag;
        [SerializeField] Renderer[] m_TintedRenderers = new Renderer[0];

        readonly NetworkVariable<int> m_MeetingOrderId = new NetworkVariable<int>();
        readonly NetworkVariable<bool> m_AtMeeting = new NetworkVariable<bool>();
        // Steroids: kicking off in the street. Synced so every machine can show it.
        readonly NetworkVariable<bool> m_Raging = new NetworkVariable<bool>();
        Vector3 m_RageSpot;
        float m_RageEndsAt;
        float m_NextRageShuffle;
        string m_NameText;
        Color m_NameColor = Color.white;

        NavMeshAgent m_Agent;
        float m_NextThink;
        float m_NextIdleMove;
        double m_SpookedUntil = double.MinValue;
        int m_SpookedOrderId;

        public int CustomerIndex => m_CustomerIndex;
        public bool IsAtMeeting => m_AtMeeting.Value;
        /// <summary>Kicking off in the street right now (steroids). The hook for the rage visuals.</summary>
        public bool IsRaging => m_Raging.Value;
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

        /// <summary>Host: where they spend their free time right now.</summary>
        internal Vector3 Hangout
        {
            get
            {
                var director = SalesDirector.Instance;
                return director != null && Definition != null ? director.HangoutOf(m_CustomerIndex) : transform.position;
            }
        }

        /// <summary>Host: while the gate to their area is closed, nobody may stand on the wrong side of it (a new game, or an older save).</summary>
        void ServerKeepToSide(CustomerDefinition definition)
        {
            if (World.TownAreas.IsOpen(definition.Area) || !SalesDirector.Instance)
                return;
            var known = SalesDirector.Instance.GetCustomerState(m_CustomerIndex).Known;
            var inside = World.TownAreas.At(transform.position) == definition.Area;
            if (inside != known) // strangers inside, friends outside
                return;
            if (NavMesh.SamplePosition(Hangout, out var hit, 4f, NavMesh.AllAreas))
                m_Agent.Warp(hit.position);
        }

        void Awake() => m_Agent = GetComponent<NavMeshAgent>();

        void Start()
        {
            var definition = Definition;
            if (definition == null)
                return;
            if (m_NameTag != null)
            {
                m_NameTag.text = m_NameText = definition.DisplayName;
                m_NameColor = m_NameTag.color;
            }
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
            m_InsideHome.OnValueChanged += ShowAtDoor;
            ShowAtDoor(false, InsideHome);
            // Only the host steers; everyone else follows the synced transform.
            m_Agent.enabled = IsServer;
            if (IsServer)
            {
                ResetGym();
                m_Agent.speed = k_IdleSpeed;
                var home = Hangout;
                if (NavMesh.SamplePosition(home, out var hit, 4f, NavMesh.AllAreas))
                    m_Agent.Warp(hit.position);
            }
        }

        public override void OnNetworkDespawn()
        {
            m_InsideHome.OnValueChanged -= ShowAtDoor;
            ShowAtDoor(InsideHome, false);
            if (s_ByCustomer.TryGetValue(m_CustomerIndex, out var npc) && npc == this)
                s_ByCustomer.Remove(m_CustomerIndex);
        }

        // ---------------------------------------------------------------- host behaviour

        void Update()
        {
            ShowRage();
            MakeWay();
            if (m_Marching)
                return;
            if (IsServer && GymClub != 0)
            {
                ServerGymFrame();
                return;
            }
            if (!IsServer || !IsSpawned || Time.time < m_NextThink)
                return;
            m_NextThink = Time.time + k_ThinkSeconds;

            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            var definition = Definition;
            if (director == null || state == null || !state.IsSpawned || definition == null || !m_Agent.isOnNavMesh)
                return;

            ServerKeepToSide(definition);

            // 0.1.9: a customer who works for the crew is walked by the runner director instead.
            if (Runners.RunnerDirector.ServerDrive(this, m_Agent))
            {
                ServerDropSnitch();
                LeaveMeeting();
                if (m_Raging.Value)
                    ServerEndRage(false);
                return;
            }

            if (m_Raging.Value)
            {
                ServerDropSnitch();
                ServerRage();
                return;
            }

            // Still busy with what you just sold them.
            if (Time.time < m_HoldUntil)
            {
                LeaveMeeting();
                if (m_Agent.hasPath)
                    m_Agent.ResetPath();
                return;
            }

            var now = state.Now;
            if (now >= m_SpookedUntil && director.TryGetMeetingOrder(m_CustomerIndex, now, out var order))
            {
                ServerDropSnitch(); // the crew's order comes before the Ministry's
                if (director.DeliveryHome(order, out var home))
                {
                    VisitHome(order, home, now);
                    return;
                }
                EndVisit();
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
                    SetDestination(Hangout);
                }
                return;
            }

            LeaveMeeting();
            if (ServerPhotoTick() || ServerSnitchTick() || ServerGymTrip(director, now))
                return;
            Idle(Hangout);
        }

        float m_HoldUntil;
        /// <summary>Host: stand still for a moment, to react to a deal.</summary>
        internal void ServerHoldFor(float seconds) => m_HoldUntil = Time.time + seconds;

        void LeaveMeeting()
        {
            EndVisit();
            if (m_AtMeeting.Value)
                m_AtMeeting.Value = false;
            if (m_MeetingOrderId.Value != 0)
                m_MeetingOrderId.Value = 0;
        }

        readonly NetworkVariable<double> m_StretchUntil = new();
        float m_NextStretch;
        internal bool Stretching => IsSpawned && NetworkManager.ServerTime.Time < m_StretchUntil.Value
            && MeetingOrderId == 0 && !Snitching && !Filming && !IsRaging && !InsideHome && !Answering;

        void Idle(Vector3 home)
        {
            m_Agent.speed = k_IdleSpeed;
            if (Heist.HeistDirector.ShutsOut(transform.position, out var street))
            {
                m_Agent.speed = k_WalkSpeed;
                SetDestination(street);
                return;
            }
            var away = FlatDistance(transform.position, home);
            if (away > k_IdleRadius * 2f)
            {
                if (away > k_FarFromHome)
                    m_Agent.speed = k_WalkSpeed; // a long way back: no strolling
                SetDestination(home);
                return;
            }
            if (m_Agent.pathPending || m_Agent.remainingDistance > 0.3f || Time.time < m_NextIdleMove)
                return;
            if (Time.time >= m_NextStretch && !m_Agent.isStopped && !World.ModularNpc.Raining
                && !Physics.Raycast(transform.position + Vector3.up*1.9f,Vector3.up,8,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                m_NextStretch = Time.time + Random.Range(28f,55f);
                if (Random.value < .55f)
                {
                    m_StretchUntil.Value = NetworkManager.ServerTime.Time + 6;
                    m_NextIdleMove = Time.time + 6;
                    return;
                }
            }
            m_NextIdleMove = Time.time + Random.Range(3f, 8f);
            var target = home + new Vector3(Random.Range(-k_IdleRadius, k_IdleRadius), 0f, Random.Range(-k_IdleRadius, k_IdleRadius));
            if (!Heist.HeistDirector.ShutsOut(target, out _))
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

        World.ModularNpc m_Voice;
        /// <summary>The body that says things in this customer's name.</summary>
        internal World.ModularNpc Voice => m_Voice || TryGetComponent(out m_Voice) ? m_Voice : null;

        /// <summary>Host: hanging about with nothing better to do than comment on people.</summary>
        internal bool ServerCanTalk => IsServer && IsSpawned && !m_Marching && !InsideHome && !Answering && !Lifting && !Filming && !Snitching && !IsRaging
            && MeetingOrderId == 0 && !Runners.RunnerDirector.IsEmployed(m_CustomerIndex);

        // ---------------------------------------------------------------- rage (steroids)

        /// <summary>Host: free to kick off (not working for the crew, not waiting at a meeting, not already at it).</summary>
        public bool ServerCanRage => IsServer && IsSpawned && !m_Marching && !m_Raging.Value && !m_AtMeeting.Value && m_MeetingOrderId.Value == 0
                                     && !Runners.RunnerDirector.IsEmployed(m_CustomerIndex) && m_Agent.isOnNavMesh;

        /// <summary>Host: storm over to <paramref name="spot"/> (a billboard, an officer, or right here) and kick off for a while.</summary>
        public bool ServerStartRage(Vector3 spot, float seconds)
        {
            if (!ServerCanRage)
                return false;
            m_RageSpot = spot;
            m_RageEndsAt = Time.time + Mathf.Max(1f, seconds);
            m_Raging.Value = true;
            return true;
        }

        /// <summary>Host: an officer got to the fight.</summary>
        public void ServerCaughtRaging()
        {
            if (IsServer && m_Raging.Value)
                ServerEndRage(true);
        }

        void ServerRage()
        {
            if (Time.time >= m_RageEndsAt)
            {
                ServerEndRage(false);
                return;
            }
            m_Agent.speed = k_WalkSpeed * 1.4f;
            if (FlatDistance(transform.position, m_RageSpot) > 1.8f)
            {
                SetDestination(m_RageSpot);
                return;
            }
            // At it: stomp about and swing at the thing.
            if (Time.time < m_NextRageShuffle)
                return;
            m_NextRageShuffle = Time.time + Random.Range(0.6f, 1.4f);
            SetDestination(m_RageSpot + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f)));
        }

        void ServerEndRage(bool caught)
        {
            m_Raging.Value = false;
            if (m_Agent.isOnNavMesh && m_Agent.hasPath)
                m_Agent.ResetPath();
            SalesDirector.Instance?.ServerRageEnded(m_CustomerIndex, caught);
        }

        /// <summary>A stand-in for the rage visuals: the name tag shouts, in red, and shakes a little.</summary>
        void ShowRage()
        {
            if (m_NameTag == null || m_NameText == null)
                return;
            var raging = IsSpawned && m_Raging.Value;
            var snitching = IsSpawned && Snitching;
            var filming = IsSpawned && Filming;
            var text = raging ? $"{m_NameText.ToUpperInvariant()}\nRAAAGH!" : SnitchWalk.Tag(m_NameText, filming, snitching);
            if (m_NameTag.text != text)
            {
                m_NameTag.text = text;
                m_NameTag.color = raging ? new Color(1f, 0.25f, 0.2f) : snitching || filming ? SnitchWalk.TagColour : m_NameColor;
            }
        }

        // ---------------------------------------------------------------- interaction (local)

        bool HasDealHere => m_AtMeeting.Value && m_MeetingOrderId.Value > 0 && CurrentOrder(out _);

        // Since 0.1.6 you can offer a customer something any time; at a meeting the button hands over the order instead.
        public bool CanInteract => IsSpawned && !World.LiberationDirector.OnTheDay && !InsideHome && !Answering && !Lifting && !Filming && !m_Raging.Value && (HasDealHere || SalesDirector.Instance != null && SalesDirector.Instance.StreetSettings != null);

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
                if (Runners.RunnerDirector.IsDealer(m_CustomerIndex))
                    return Runners.RunnerDirector.Instance.MeetText(m_CustomerIndex);
                if (Runners.RunnerDirector.IsEmployed(m_CustomerIndex))
                    return $"{OfferName} (your runner): {Runners.RunnerText.Status(m_CustomerIndex)}";
                if (Snitching)
                    return $"Talk {OfferName} out of posting that photo";
                if (!HasDealHere || !CurrentOrder(out var order))
                    return $"Offer {OfferName} something{SalesDirector.Instance.RelationshipSuffix(CustomerIndex)}";
                var state = GameState.Instance;
                if (state != null && state.Now < order.WindowStart)
                    return $"{Definition?.DisplayName}: \"Not yet. {SalesText.Clock(order.WindowStart)}.\"";
                return $"Hand over {SalesText.Amount(order, state.Catalog)}";
            }
        }

        public void Interact()
        {
            if (Runners.RunnerDirector.IsDealer(m_CustomerIndex))
            {
                Runners.RunnerDirector.Instance.MeetDealer(m_CustomerIndex);
                return;
            }
            if (Runners.RunnerDirector.IsEmployed(m_CustomerIndex))
                return;
            if (Snitching)
            {
                SalesDirector.Instance?.RequestStopTip(this);
                return;
            }
            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            if (!HasDealHere)
            {
                StreetOffer.Open(this);
                return;
            }
            if (director == null || state == null || !CurrentOrder(out var order) || state.Now < order.WindowStart)
                return;
            var tooAngry = SalesDirector.LocalDealBlock(this);
            if (tooAngry != null)
            {
                UI.PhoneController.Toast("Too angry", tooAngry, true);
                return;
            }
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
