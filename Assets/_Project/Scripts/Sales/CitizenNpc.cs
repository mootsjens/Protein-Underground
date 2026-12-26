using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// A passer-by (0.1.6). The host walks it between random points in town; everyone follows the synced transform.
    /// Players can walk up and offer it goods (the host decides the answer). The name tag only shows up close.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class CitizenNpc : NetworkBehaviour, IInteractable, IOfferTarget, ISnitch
    {
        const float k_ThinkSeconds = 0.3f;
        const float k_TagDistance = 7f;

        [SerializeField] int m_CitizenIndex;
        [SerializeField] TextMesh m_NameTag;
        [SerializeField] Renderer[] m_TintedRenderers = new Renderer[0];
        [Tooltip("Corners of the area they wander in (x/z).")]
        [SerializeField] Vector2 m_WanderMin = new Vector2(-55f, -55f);
        [SerializeField] Vector2 m_WanderMax = new Vector2(55f, 55f);
        [SerializeField] float m_WalkSpeed = 1.3f;

        NavMeshAgent m_Agent;
        float m_NextThink;
        float m_WaitUntil;
        bool m_TagShown = true;

        public int CitizenIndex => m_CitizenIndex;
        public int CustomerIndex => -1;

        CitizenProfile Profile
        {
            get
            {
                var director = SalesDirector.Instance;
                return director != null && director.Citizens != null ? director.Citizens.Get(m_CitizenIndex) : null;
            }
        }

        /// <summary>A true believer: reports whatever they notice, and won't be talked out of it.</summary>
        public bool AlwaysSnitches => Profile is { AlwaysSnitches: true };

        public string OfferName => Profile?.DisplayName ?? "Citizen";

        void Awake() => m_Agent = GetComponent<NavMeshAgent>();

        void Start()
        {
            var profile = Profile;
            if (profile == null)
                return;
            if (m_NameTag != null)
                m_NameTag.text = profile.DisplayName;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", profile.Color);
            foreach (var r in m_TintedRenderers)
            {
                if (r != null)
                    r.SetPropertyBlock(block);
            }
        }

        public override void OnNetworkSpawn()
        {
            m_Agent.enabled = IsServer;
            if (IsServer)
            {
                m_Agent.speed = m_WalkSpeed;
                if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas))
                    m_Agent.Warp(hit.position);
            }
            SpawnHomes();
        }

        void Update()
        {
            ShowTagWhenClose();
            ShowSnitchTag();
            MakeWay();
            if (!IsServer || !IsSpawned || m_Marching || ServerDoorTick() || !m_Agent.isOnNavMesh || Time.time < m_NextThink)
                return;
            m_NextThink = Time.time + k_ThinkSeconds;
            if (Snitching || Curfew)
            {
                EndBreak();
                ServerLeaveQueue();
            }
            if (ServerPhotoTick())
                return;
            if (ServerSnitchTick())
                return;
            if (ServerCurfewWalkHome())
                return;
            ServerWatchClock();
            if (!Curfew && ServerStreetLife()) return;
            if (ServerQueueTick())
                return;
            if (m_Agent.pathPending || m_Agent.remainingDistance > 0.4f)
                return;
            if (ServerReachedDoor())
                return;
            if (m_WaitUntil == 0f)
            {
                m_WaitUntil = Time.time + Random.Range(2f, 7f);
                if (!Curfew && Random.value < .4f) m_Break.Value = Coffee;
                return;
            }
            if (Time.time < m_WaitUntil)
                return;
            EndBreak();
            m_WaitUntil = 0;
            if (ServerFollowRoutine() || ServerStartDoorTrip())
                return;
            m_Agent.speed = m_WalkSpeed;
            for (var tries = 0; tries < 5; tries++)
            {
                var target = new Vector3(Random.Range(m_WanderMin.x, m_WanderMax.x), 0f, Random.Range(m_WanderMin.y, m_WanderMax.y));
                if (NavMesh.SamplePosition(target, out var hit, 3f, NavMesh.AllAreas))
                {
                    m_Agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        void ShowTagWhenClose()
        {
            if (m_NameTag == null)
                return;
            var camera = Camera.main;
            var show = !Indoors && camera != null && (camera.transform.position - transform.position).sqrMagnitude < k_TagDistance * k_TagDistance;
            if (show != m_TagShown)
            {
                m_TagShown = show;
                m_NameTag.gameObject.SetActive(show);
            }
        }

        /// <summary>Host: stand still and face the player while they are offering.</summary>
        public void ServerPause(Vector3 lookAt, float seconds)
        {
            if (!IsServer || m_Marching || Indoors || !m_Agent.isOnNavMesh)
                return;
            EndBreak();
            m_NextChat = Time.time + seconds + 3;
            CancelDoorTrip();
            m_Agent.ResetPath();
            m_WaitUntil = Time.time + seconds;
            var to = lookAt - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(to);
        }

        public OfferTarget ServerOfferTarget(ProductDefinition product, int productIndex)
        {
            var profile = Profile;
            return profile == null
                ? new OfferTarget { Budget = 0, RegimeLoyalty = 1f }
                : new OfferTarget { Likes = StreetOffer.Likes(profile.Likes, product), Budget = profile.Budget, RegimeLoyalty = profile.RegimeLoyalty, AlwaysReports = profile.AlwaysSnitches };
        }

        // ---------------------------------------------------------------- interaction (local)

        // Indoors the only thing to do is knock on the door they went through.
        public bool CanInteract => IsSpawned && !World.LiberationDirector.OnTheDay && !Filming && (Indoors || SalesDirector.Instance != null && SalesDirector.Instance.StreetSettings != null);

        public string InteractionText => Indoors
            ? KnockText
            : Snitching
            ? AlwaysSnitches ? $"Beg {OfferName} to delete that photo\n\"{SnitchRules.Outrage(m_CitizenIndex, false)}\"" : $"Talk {OfferName} out of posting that photo"
            : $"Offer {OfferName} something{SalesDirector.Instance.RelationshipSuffix(BuyerGrowth.CitizenKey(CitizenIndex))}";

        public void Interact()
        {
            if (Indoors)
                Knock();
            else if (Snitching)
                SalesDirector.Instance?.RequestStopTip(this);
            else
                StreetOffer.Open(this);
        }
    }
}
