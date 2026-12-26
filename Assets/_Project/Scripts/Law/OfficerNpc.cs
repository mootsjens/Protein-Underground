using System.Collections.Generic;
using ProteinUnderground.Sales;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Law
{
    public enum OfficerMode : byte
    {
        Patrol,
        Chase,
        Search,
        OffDuty,
        Post,
        /// <summary>Breaking up a raging customer's fight (steroids): not watching anyone meanwhile.</summary>
        Brawl,
        /// <summary>Flattened by a player who lost control (steroids): on the floor for a few seconds.</summary>
        Down,
    }

    /// <summary>
    /// A Nutrition Enforcement Officer. The host walks it along a patrol route on the NavMesh. It watches a
    /// cone in front of it: seeing a player with undisguised contraband builds suspicion of that player, and
    /// at full suspicion it walks over and searches them. Tagged "Watcher", so customers get nervous near it.
    /// The checkpoint officer can leave the post to pursue a player who provokes them.
    /// A reserve officer only goes on duty when the district is hot.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public partial class OfficerNpc : NetworkBehaviour, Interaction.IInteractable, IOfferTarget
    {
        const float k_ThinkSeconds = 0.2f;
        const float k_WaypointReach = 1.2f;
        const float k_EyeHeight = 1.6f;

        static readonly List<OfficerNpc> s_All = new List<OfficerNpc>();

        [SerializeField] string m_DisplayName = "Officer";
        [SerializeField] Vector3[] m_Route = new Vector3[0];
        [Tooltip("Stands at its post (the checkpoint) instead of patrolling.")]
        [SerializeField] bool m_Post;
        [Tooltip("Only on duty when district heat is high; waits at the station otherwise.")]
        [SerializeField] bool m_Reserve;
        [Tooltip("On patrol only while decrees put at least this many extra officers out (0: not a decree officer).")]
        [SerializeField] int m_DecreeSlot;
        [SerializeField] Vector3 m_Station;
        [SerializeField] float m_PostYaw;
        [SerializeField] TextMesh m_Indicator;

        readonly NetworkVariable<OfficerMode> m_Mode = new NetworkVariable<OfficerMode>();
        readonly NetworkVariable<float> m_Alert = new NetworkVariable<float>();
        readonly NetworkVariable<bool> m_Provoked = new();
        Player.CharacterModel m_ScowlingModel;

        readonly Dictionary<ulong, float> m_Suspicion = new Dictionary<ulong, float>();
        // Players this officer saw handing goods over: when he gets to them, it's a search that ends in jail if they carry anything.
        readonly HashSet<ulong> m_Witnessed = new HashSet<ulong>();
        NavMeshAgent m_Agent;
        float m_NextThink;
        int m_Waypoint;
        PlayerHeat m_Target;
        float m_ChaseStartedAt;
        // 0.1.9: the runner (customer index) this officer is chasing or searching, or -1.
        int m_RunnerTarget = -1;
        readonly List<Runners.RunnerTarget> m_RunnerTargets = new List<Runners.RunnerTarget>();
        // Steroids: the raging customer this officer is on his way to, and how long he stays after.
        CustomerNpc m_Brawler;
        readonly NetworkVariable<double> m_FellAt = new();
        readonly NetworkVariable<double> m_UpAt = new();
        readonly NetworkVariable<Vector3> m_FallDirection = new();
        Player.CharacterModel m_DownedModel;
        Vector3 m_BrawlSpot;
        float m_BrawlLeaveAt = float.MaxValue;
        float m_StatementSeconds;

        public static IReadOnlyList<OfficerNpc> All => s_All;
        public string DisplayName => m_DisplayName;
        public OfficerMode Mode => m_Mode.Value;
        public bool IsOnDuty => Mode != OfficerMode.OffDuty && Mode != OfficerMode.Down;
        public float Alert => m_Alert.Value;

        HeatSettings Settings => HeatDirector.Instance != null ? HeatDirector.Instance.Settings : null;

        void Awake()
        {
            m_Agent = GetComponent<NavMeshAgent>();
            EnsureHitbox(gameObject);
            BuildAlertIcon();
        }

        // ---- the alert mark (0.1.14): a chunky "!" over the officer's head instead of floating text. Yellow and small while
        // they wonder, bigger as they get sure, red when they've seen you, orange and spinning while they search someone.
        static readonly int s_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int s_Color = Shader.PropertyToID("_Color");
        Transform m_Icon;
        Renderer[] m_IconParts;
        MaterialPropertyBlock m_IconBlock;
        // Unity's own material for new shapes is only there in the editor: in a build the mark would be bright pink.
        static Material s_IconMaterial;

        void BuildAlertIcon()
        {
            if (!s_IconMaterial)
                s_IconMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.DontSave };
            m_Icon = new GameObject("AlertIcon").transform;
            m_Icon.SetParent(transform, false);
            m_Icon.localPosition = m_Indicator != null ? transform.InverseTransformPoint(m_Indicator.transform.position) : new Vector3(0f, 2.5f, 0f);
            var bar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bar.transform.SetParent(m_Icon, false);
            bar.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            bar.transform.localScale = new Vector3(0.16f, 0.2f, 0.16f);
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.transform.SetParent(m_Icon, false);
            dot.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            dot.transform.localScale = new Vector3(0.15f, 0.15f, 0.15f);
            Destroy(bar.GetComponent<Collider>());
            Destroy(dot.GetComponent<Collider>());
            m_IconParts = new[] { bar.GetComponent<Renderer>(), dot.GetComponent<Renderer>() };
            foreach (var part in m_IconParts)
            {
                part.sharedMaterial = s_IconMaterial;
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            m_IconBlock = new MaterialPropertyBlock();
            m_Icon.gameObject.SetActive(false);
        }

        void ShowAlertIcon(bool show, Color color, float scale, bool spin)
        {
            if (m_Icon == null)
                return;
            if (m_Icon.gameObject.activeSelf != show)
                m_Icon.gameObject.SetActive(show);
            if (!show)
                return;
            m_IconBlock.SetColor(s_BaseColor, color);
            m_IconBlock.SetColor(s_Color, color);
            foreach (var part in m_IconParts)
                part.SetPropertyBlock(m_IconBlock);
            var bob = 1f + Mathf.Sin(Time.time * 6f) * 0.06f;
            m_Icon.localScale = Vector3.one * (scale * bob);
            var camera = Camera.main;
            if (spin)
                m_Icon.rotation = Quaternion.Euler(0f, Time.time * 240f, 0f);
            else if (camera != null)
                m_Icon.rotation = Quaternion.LookRotation(m_Icon.position - camera.transform.position, Vector3.up);
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this))
                s_All.Add(this);
            m_Mode.OnValueChanged += OnModeChanged;
            m_Agent.enabled = IsServer;
            m_March.OnValueChanged += OnMarchChanged;
            if (IsServer)
            {
                m_March.Value = MarchRole.None;
                ServerSetDog(-1);
                var start = PartTime ? m_Station : m_Post || m_Route.Length == 0 ? transform.position : m_Route[0];
                if (NavMesh.SamplePosition(start, out var hit, 4f, NavMesh.AllAreas))
                    m_Agent.Warp(hit.position);
                m_Mode.Value = PartTime ? OfficerMode.OffDuty : m_Post ? OfficerMode.Post : OfficerMode.Patrol;
            }
            ApplyTag();
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            SetScowl(false);
            RemoveDogModel();
            ReleasePatrol();
            m_Mode.OnValueChanged -= OnModeChanged;
            m_March.OnValueChanged -= OnMarchChanged;
        }

        void OnMarchChanged(MarchRole previous, MarchRole current) => ApplyTag();

        void OnModeChanged(OfficerMode previous, OfficerMode current)
        {
            if (IsServer && previous == OfficerMode.Chase && current != OfficerMode.Chase)
            {
                SetTackle(TacklePhase.None);
                m_Pursued.Value = ulong.MaxValue;
                m_Escape.Value = 0;
            }
            if (IsServer && current != OfficerMode.Chase)
                EndHideSearch();
            if (IsServer && current is not (OfficerMode.Chase or OfficerMode.Search))
                m_Provoked.Value = false;
            if (IsServer && current is not (OfficerMode.Chase or OfficerMode.Search))
                m_Sniffed.Clear();
            ApplyTag();
        }

        void SetScowl(bool active)
        {
            // The modular character can spawn after the officer or be rebuilt mid-chase.
            if (active && !m_ScowlingModel)
                m_ScowlingModel = GetComponentInChildren<Player.CharacterModel>();
            if (m_ScowlingModel) m_ScowlingModel.GestureScowl = active;
            if (!active) m_ScowlingModel = null;
        }

        /// <summary>Off-duty officers wait inside the station and do not count as watchers.</summary>
        void ApplyTag()
        {
            gameObject.tag = IsOnDuty ? CustomerNpc.WatcherTag : "Untagged";
            // Keep the navigation root upright. The fallen body must let the player pass.
            GetComponent<CapsuleCollider>().isTrigger = Mode == OfficerMode.Down || m_March.Value == MarchRole.Joined;
            if (Mode != OfficerMode.Down && m_DownedModel)
            {
                m_DownedModel.EndOfficerFall();
                m_DownedModel = null;
            }
        }

        // ---------------------------------------------------------------- shared helpers

        /// <summary>Whether the officer can see a point right now (vision cone plus line of sight).</summary>
        public bool CanSee(Vector3 point)
        {
            var settings = Settings;
            if (settings == null || !IsOnDuty)
                return false;
            var eye = transform.position + Vector3.up * k_EyeHeight;
            if (!HeatRules.InVisionCone(eye, transform.forward, point, settings.VisionRange, settings.VisionAngle))
                return false;
            if (!Physics.Linecast(eye, point, out var hit, ~0, QueryTriggerInteraction.Ignore))
                return true;
            // Hitting the player we look at (or ourselves) still counts as seeing.
            var distance = Vector3.Distance(eye, point);
            return hit.distance >= distance - 0.6f || hit.transform.IsChildOf(transform);
        }

        /// <summary>Host: whether this officer can see the player now (heat-scaled range, walls block).</summary>
        public bool ServerSees(PlayerHeat player) => player != null && CanSeePlayer(player);

        internal bool AtCheckpoint => Mode == OfficerMode.Post &&
            FlatDistance(transform.position, m_Station) <= k_WaypointReach;

        // The host uses the replicated pose and facing. A client cannot nominate an officer or another player.
        internal static bool ServerNoticeGesture(PlayerHeat player)
        {
            OfficerNpc nearest = null;
            float best = float.PositiveInfinity;
            var origin = player.transform.position;
            foreach (var officer in s_All)
            {
                if (!officer || !officer.IsSpawned || !officer.IsServer) continue;
                if (officer.Mode == OfficerMode.Chase && officer.m_Target == player)
                {
                    if (HeatRules.GestureDirectedAt(origin, player.transform.forward, officer.transform.position)
                        && officer.CanSeePlayer(player))
                        officer.m_Provoked.Value = true;
                    return officer.m_Provoked.Value;
                }
                if (officer.Mode is not (OfficerMode.Patrol or OfficerMode.Post) || !officer.m_Agent.isOnNavMesh) continue;
                var position = officer.transform.position;
                float distance = (position - origin).sqrMagnitude;
                if (distance >= best || !HeatRules.GestureDirectedAt(origin, player.transform.forward, position)
                    || !officer.CanSeePlayer(player)) continue;
                nearest = officer;
                best = distance;
            }
            if (!nearest) return false;
            nearest.SetAlert(1f);
            nearest.StartPlayerChase(player);
            nearest.m_Provoked.Value = true;
            return true;
        }

        bool CanSeePlayer(PlayerHeat player)
        {
            var settings = Settings;
            if (settings == null || !IsOnDuty || player.IsHidden)
                return false;
            var eye = transform.position + Vector3.up * k_EyeHeight;
            var target = player.transform.position + Vector3.up * 1.2f;
            // Hot players are noticed from further away; walls still block the view.
            if (!HeatRules.InVisionCone(eye, transform.forward, target, HeatRules.VisionRangeFor(player.Heat, settings), settings.VisionAngle))
                return false;
            return ClearViewOf(player);
        }

        bool ClearViewOf(PlayerHeat player)
        {
            var eye = transform.position + Vector3.up * k_EyeHeight;
            var target = player.transform.position + Vector3.up * 1.2f;
            return !Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore)
                   || hit.transform.IsChildOf(player.transform) || hit.transform.IsChildOf(transform);
        }

        void Update()
        {
            if (IsSpawned) UpdateTackle();
            if (IsSpawned) ShowWriteUp();
            if (IsSpawned) ShowDog();
            SetScowl(IsSpawned && (m_Provoked.Value || Tackling));
            if (IsSpawned && Mode == OfficerMode.Down)
            {
                double now = NetworkManager.ServerTime.Time;
                if (!m_DownedModel) m_DownedModel = GetComponentInChildren<Player.CharacterModel>();
                if (m_DownedModel)
                    m_DownedModel.OfficerFall(m_FallDirection.Value, (float)(now - m_FellAt.Value), (float)(m_UpAt.Value - now));
                if (IsServer && now >= m_UpAt.Value) GetUp();
            }
            if (m_Indicator != null)
            {
                var mode = m_Mode.Value;
                var alert = m_Alert.Value;
                if (m_March.Value == MarchRole.Line)
                {
                    m_Indicator.text = "HALT!";
                    m_Indicator.color = new Color(1f, 0.85f, 0.3f);
                    ShowAlertIcon(false, default, 0f, false);
                }
                else if (mode == OfficerMode.Down)
                {
                    m_Indicator.text = "OOF";
                    m_Indicator.color = new Color(0.8f, 0.8f, 0.8f);
                    ShowAlertIcon(false, default, 0f, false);
                }
                else if (mode == OfficerMode.Brawl)
                {
                    m_Indicator.text = "BREAK IT UP!";
                    m_Indicator.color = new Color(0.55f, 0.75f, 1f);
                    ShowAlertIcon(false, default, 0f, false);
                }
                else if (mode == OfficerMode.Search)
                {
                    m_Indicator.text = "SEARCHING";
                    m_Indicator.color = new Color(1f, 0.85f, 0.3f);
                    ShowAlertIcon(true, new Color(1f, 0.55f, 0.15f), 1.1f, true);
                }
                else if (m_WritingUp.Value)
                {
                    m_Indicator.text = "EVIDENCE!";
                    m_Indicator.color = new Color(0.55f, 0.75f, 1f);
                    ShowAlertIcon(false, default, 0f, false);
                }
                else if (LookingForPlayer)
                {
                    m_Indicator.text = "?";
                    m_Indicator.color = new Color(1f, .75f, .15f);
                    ShowAlertIcon(true, m_Indicator.color, 1f, true);
                }
                else if (mode == OfficerMode.Chase || alert >= 0.999f)
                {
                    m_Indicator.text = "!";
                    m_Indicator.color = new Color(1f, 0.3f, 0.25f);
                    ShowAlertIcon(true, new Color(1f, 0.2f, 0.15f), 1.35f, false);
                }
                else if (alert > 0.1f)
                {
                    m_Indicator.text = alert > 0.5f ? "??" : "?";
                    m_Indicator.color = new Color(1f, 0.85f, 0.3f);
                    ShowAlertIcon(true, new Color(1f, 0.85f, 0.2f), alert > 0.5f ? 1f : 0.7f, false);
                }
                else
                {
                    m_Indicator.text = string.Empty;
                    ShowAlertIcon(false, default, 0f, false);
                }
            }

            if (IsServer && IsSpawned && Time.time >= m_NextThink)
            {
                var dt = Time.time - (m_NextThink - k_ThinkSeconds);
                m_NextThink = Time.time + k_ThinkSeconds;
                ServerThink(Mathf.Clamp(dt, 0f, 1f));
            }
            if (IsServer && IsSpawned) CheckPatrolPath();
        }

        // ---------------------------------------------------------------- host behaviour

        void ServerThink(float dt)
        {
            var director = HeatDirector.Instance;
            var settings = Settings;
            if (director == null || settings == null || !m_Agent.isOnNavMesh || OffHisFeet)
                return;
            if (World.LiberationDirector.OnTheDay)
            {
                MarchThink(settings);
                return;
            }

            if (PartTime)
            {
                var onDuty = (m_Reserve && HeatRules.ReserveOfficerOnDuty(director.DistrictHeat, settings))
                             || (m_DecreeSlot > 0 && Regime.RegimeDirector.Modifiers.ExtraOfficers >= m_DecreeSlot)
                             || (m_NightGuard && Heist.HeistDirector.GuardOnDuty)
                             || (m_Customs && Progress.ProgressDirector.HarbourOpen)
                             || (m_SewerInspector && World.SewerDirector.InspectorOnDuty)
                             || OnMinistryShift;
                if (!onDuty && m_Mode.Value == OfficerMode.Patrol)
                    m_Mode.Value = OfficerMode.OffDuty;
                else if (onDuty && m_Mode.Value == OfficerMode.OffDuty)
                    m_Mode.Value = OfficerMode.Patrol;
            }

            switch (m_Mode.Value)
            {
                case OfficerMode.OffDuty:
                    m_Agent.speed = settings.PatrolSpeed;
                    GoTo(m_Station);
                    ForgetAll();
                    break;
                case OfficerMode.Post:
                    GoTo(m_Station);
                    if (!m_Agent.hasPath || m_Agent.remainingDistance < 0.3f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, m_PostYaw, 0f), 0.3f);
                    ForgetAll();
                    break;
                case OfficerMode.Search:
                    if (m_Target != null)
                        Face(m_Target.transform.position);
                    break;
                case OfficerMode.Patrol:
                    m_Agent.speed = settings.PatrolSpeed;
                    Patrol();
                    if (DogScent >= DogRules.Noticed)
                        m_Agent.speed = DogScent < DogRules.Halt ? settings.PatrolSpeed * 0.4f : 0f; // the dog isn't coming along until it knows
                    if (!Sniff(dt, director, settings))
                        Watch(dt, director, settings);
                    break;
                case OfficerMode.Chase:
                    m_Agent.speed = settings.ChaseSpeed;
                    Chase(director, settings);
                    break;
                case OfficerMode.Brawl:
                    m_Agent.speed = settings.ChaseSpeed;
                    Brawl(settings);
                    break;
            }
        }

        // ---------------------------------------------------------------- flattened (steroids)

        /// <summary>Host: a player out of control flattened this officer. He drops the chase or search and lies there a while,
        /// still suspicious of them when he gets up.</summary>
        public void ServerKnockDown(float seconds, PlayerHeat by)
        {
            if (!IsServer || m_Mode.Value == OfficerMode.OffDuty || m_Mode.Value == OfficerMode.Down)
                return;
            if (by != null)
                m_Suspicion[by.OwnerClientId] = 0.6f;
            m_Target = null;
            m_RunnerTarget = -1;
            m_Brawler = null;
            ReleasePatrol();
            var away = by ? transform.position - by.transform.position : -transform.forward;
            away.y = 0;
            m_FallDirection.Value = away.sqrMagnitude > .001f ? away.normalized : -transform.forward;
            m_FellAt.Value = NetworkManager.ServerTime.Time;
            m_UpAt.Value = m_FellAt.Value + seconds;
            if (m_Agent.isOnNavMesh)
            {
                if (m_Agent.hasPath)
                    m_Agent.ResetPath();
                m_Agent.velocity = Vector3.zero;
                m_Agent.isStopped = true;
            }
            m_Agent.updateRotation = false;
            SetAlert(0f);
            m_Mode.Value = OfficerMode.Down;
        }

        void GetUp()
        {
            m_Agent.updateRotation = true;
            if (m_Agent.isOnNavMesh)
                m_Agent.isStopped = false;
            m_Mode.Value = m_Post ? OfficerMode.Post : OfficerMode.Patrol;
        }

        // ---------------------------------------------------------------- breaking up fights (steroids)

        /// <summary>Free to go: patrolling, or chasing a player (who gets away for now). Not searching, not on a post.</summary>
        public bool CanRespondToBrawl => IsServer && IsSpawned && !m_Post && !OffHisFeet && (m_Mode.Value == OfficerMode.Patrol
                                         || (m_Mode.Value == OfficerMode.Chase && m_RunnerTarget < 0));

        /// <summary>Host: drop everything and go and break up this customer's outburst.</summary>
        public bool ServerRespondToBrawl(CustomerNpc brawler, float statementSeconds)
        {
            if (!CanRespondToBrawl || brawler == null)
                return false;
            if (m_Mode.Value == OfficerMode.Chase && m_Target != null)
                m_Suspicion[m_Target.OwnerClientId] = 0.5f; // he'll remember you, though
            m_Target = null;
            m_Brawler = brawler;
            m_BrawlSpot = brawler.transform.position;
            m_BrawlLeaveAt = float.MaxValue;
            m_StatementSeconds = statementSeconds;
            SetAlert(0f);
            m_Mode.Value = OfficerMode.Brawl;
            return true;
        }

        void Brawl(HeatSettings settings)
        {
            if (m_Brawler != null && m_Brawler.IsRaging)
            {
                m_BrawlSpot = m_Brawler.transform.position;
                if (FlatDistance(transform.position, m_BrawlSpot) <= settings.SearchDistance)
                {
                    m_Brawler.ServerCaughtRaging();
                    m_BrawlLeaveAt = Time.time + m_StatementSeconds;
                }
                else
                    GoTo(m_BrawlSpot, 0.3f);
                return;
            }
            // It's over: take statements at the scene for a bit, then back to the beat.
            if (m_BrawlLeaveAt == float.MaxValue)
                m_BrawlLeaveAt = Time.time + m_StatementSeconds;
            if (FlatDistance(transform.position, m_BrawlSpot) > settings.SearchDistance)
                GoTo(m_BrawlSpot);
            if (Time.time < m_BrawlLeaveAt)
                return;
            m_Brawler = null;
            m_BrawlLeaveAt = float.MaxValue;
            m_Mode.Value = OfficerMode.Patrol;
        }

        readonly NetworkVariable<double> m_CoffeeUntil = new();
        float m_NextCoffee;
        internal bool CoffeeBreak => IsSpawned && Mode == OfficerMode.Patrol && Alert <= 0
            && NetworkManager.ServerTime.Time < m_CoffeeUntil.Value;

        void Patrol()
        {
            if (Investigate())
                return;
            if (m_Route.Length == 0)
                return;
            if (Alert > 0 || m_HoldingPatrol || m_FollowUp) m_CoffeeUntil.Value = 0;
            if (CoffeeBreak) return;
            m_Waypoint %= m_Route.Length;
            if (FlatDistance(transform.position, m_Route[m_Waypoint]) <= k_WaypointReach)
            {
                m_Waypoint = (m_Waypoint + 1) % m_Route.Length;
                if (m_NextCoffee == 0) m_NextCoffee = Time.time + Random.Range(15f,35f);
                else if (Time.time >= m_NextCoffee && Alert <= 0 && !m_HoldingPatrol && !m_FollowUp)
                {
                    m_NextCoffee = Time.time + Random.Range(45f,85f);
                    m_Agent.ResetPath();
                    m_CoffeeUntil.Value = NetworkManager.ServerTime.Time + 5;
                    return;
                }
            }
            GoTo(m_Route[m_Waypoint]);
        }

        void Watch(float dt, HeatDirector director, HeatSettings settings)
        {
            // Hot districts, jumpy (or friendly) decrees, big muscles and decree products all change how fast suspicion builds.
            var regime = Regime.RegimeDirector.Modifiers;
            var catalog = Economy.GameState.Instance != null ? Economy.GameState.Instance.Catalog : null;
            var baseMultiplier = HeatRules.NoticeMultiplier(director.DistrictHeat, settings) * regime.SuspicionMultiplier;
            var muscleSettings = Gains.MuscleConfig.Settings;
            var highest = 0f;
            PlayerHeat suspect = null;
            m_Eyeing = null;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null)
                    continue;
                var id = player.OwnerClientId;
                var days = Days.DayDirector.Instance;
                if (days != null && days.ServerLetGo(id))
                {
                    m_Suspicion[id] = 0f;
                    continue;
                }
                m_Suspicion.TryGetValue(id, out var suspicion);
                var before = suspicion;
                var seesPlayer = !player.IsBusy && CanSeePlayer(player);
                // Out after curfew and not somewhere safe: reported, and the officer comes over at once.
                if (seesPlayer && days != null && days.IsCurfewNow && !days.IsSafe(player.transform.position))
                {
                    director.ServerReportCurfewBreak(id, days.Settings.CurfewReportCooldownSeconds);
                    before = 1f;
                }
                // Wrapping goods in plain sight is even more suspicious than carrying them.
                var wrapping = seesPlayer && ((DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsWrapping(id))
                                              || Powder.BlendDirector.IsBlending(id));
                // Handing goods over in plain sight (any deal, a regular too): the worst thing to be seen doing.
                var handing = seesPlayer && Sales.SalesDirector.IsHandingOver(id);
                if (handing)
                    m_Witnessed.Add(id);
                var carrying = wrapping || handing || HeatDirector.CarriesUndisguised(player);
                // Covered in spilled whey: nobody in this town has ever been that white. Suspicious even empty-handed.
                var dust = Progress.ProgressDirector.DustSuspicionMultiplier(id);
                // Shaking with rage (steroids): suspicious even empty-handed, and noticed faster.
                var rageMuscle = player.GetComponent<Gains.PlayerMuscle>();
                var shaking = rageMuscle != null && rageMuscle.IsShaking;
                var sees = seesPlayer && (carrying || dust > 1f || shaking || Trespassing(id));
                if (m_SewerInspector && sees)
                    m_Eyeing = player;
                var multiplier = baseMultiplier * dust * Sales.SalesDirector.ServerWatchMultiplier(player) * (rageMuscle != null ? rageMuscle.AngerSuspicionMultiplier : 1f);
                if (wrapping)
                    multiplier *= settings.WrapSeenSuspicionMultiplier;
                if (handing)
                    multiplier *= settings.HandoverSeenSuspicionMultiplier;
                if (sees)
                {
                    var backpack = HeatDirector.FindBackpack(player.NetworkObject);
                    if (backpack != null)
                        multiplier *= regime.VisibleSearchMultiplier(backpack.Snapshot(), catalog);
                    var muscle = Gains.PlayerMuscle.Find(id);
                    if (muscle != null && muscleSettings != null)
                        multiplier *= Gains.MuscleRules.SuspicionMultiplier(muscle.Muscle, muscle.Stage, muscleSettings);
                }
                suspicion = HeatRules.StepSuspicion(suspicion, sees, dt, multiplier, settings);
                m_Suspicion[id] = suspicion;
                if (suspicion <= 0f)
                    m_Witnessed.Remove(id); // lost interest before getting there
                if (sees && carrying)
                    director.ServerAddHeat(player, (handing ? settings.HandoverSeenHeatPerSecond
                        : wrapping ? settings.WrapSeenHeatPerSecond : settings.ContrabandSeenHeatPerSecond) * dt);
                // A full bar (for example from seeing a deal) sends the officer over even if it is fading.
                if (before >= 1f || (seesPlayer && OtherPursuer(player)))
                    suspicion = 1f;
                if (suspicion > highest && !player.IsBusy && !player.IsHidden)
                {
                    highest = suspicion;
                    suspect = player;
                }
            }
            // 0.1.9: hired runners carrying goods or cash. Stealthy ones (and grannies) take much longer to notice.
            var runnerSuspect = -1;
            var runnerHighest = 0f;
            var runners = Runners.RunnerDirector.Instance;
            if (runners != null)
            {
                runners.ServerTargets(m_RunnerTargets);
                foreach (var target in m_RunnerTargets)
                {
                    m_Suspicion.TryGetValue(target.Key, out var suspicion);
                    var before = suspicion;
                    var sees = !target.Busy && target.Multiplier > 0f && CanSee(target.Position + Vector3.up * 1.2f);
                    suspicion = HeatRules.StepSuspicion(suspicion, sees, dt, baseMultiplier * target.Multiplier, settings);
                    if (before >= 1f && !target.Busy)
                        suspicion = 1f; // seen doing a deal
                    m_Suspicion[target.Key] = suspicion;
                    if (!target.Busy && suspicion > runnerHighest)
                    {
                        runnerHighest = suspicion;
                        runnerSuspect = target.CustomerIndex;
                    }
                }
            }

            SetAlert(Mathf.Max(DogScent, Mathf.Max(highest, runnerHighest)));
            if (suspect != null && highest >= 1f)
            {
                StartPlayerChase(suspect);
            }
            else if (runnerSuspect >= 0 && runnerHighest >= 1f)
            {
                m_Target = null;
                m_RunnerTarget = runnerSuspect;
                m_ChaseStartedAt = Time.time;
                m_Mode.Value = OfficerMode.Chase;
            }
        }

        void ChaseRunner(HeatSettings settings)
        {
            var runners = Runners.RunnerDirector.Instance;
            if (runners == null || !runners.ServerTryGetTarget(m_RunnerTarget, out var position, out var busy) || busy)
            {
                StopChase();
                return;
            }
            var key = Runners.RunnerRules.SuspicionKey(m_RunnerTarget);
            var days = Days.DayDirector.Instance;
            if (days != null && days.IsSafe(position))
            {
                m_Suspicion[key] = 0f;
                StopChase();
                return;
            }
            if (Time.time - m_ChaseStartedAt > settings.ChaseGiveUpSeconds)
            {
                m_Suspicion[key] = 0.5f;
                StopChase();
                return;
            }
            if (FlatDistance(transform.position, position) <= settings.SearchDistance)
            {
                if (m_Agent.hasPath)
                    m_Agent.ResetPath();
                if (!runners.ServerStartRunnerSearch(m_RunnerTarget, this))
                    StopChase();
                return;
            }
            GoTo(position, 0.3f);
        }

        /// <summary>Host (0.1.9): this officer stops a runner and searches them; the runner director ends it.</summary>
        public void ServerBeginRunnerSearch(int customerIndex, Vector3 position)
        {
            if (!IsServer)
                return;
            m_Target = null;
            m_RunnerTarget = customerIndex;
            if (m_Agent.isOnNavMesh)
            {
                if (m_Agent.hasPath)
                    m_Agent.ResetPath();
                m_Agent.velocity = Vector3.zero;
                m_Agent.isStopped = true;
            }
            m_Mode.Value = OfficerMode.Search;
            Face(position);
        }

        void StopChase()
        {
            if (m_Agent.isOnNavMesh) m_Agent.ResetPath();
            SetAlert(0f);
            m_Target = null;
            m_RunnerTarget = -1;
            m_Mode.Value = m_Post ? OfficerMode.Post : OfficerMode.Patrol;
        }

        /// <summary>Host: the night is over, and so is every chase.</summary>
        public static void ServerCallOffChases()
        {
            foreach (var officer in s_All)
            {
                if (!officer || !officer.IsServer || officer.Mode != OfficerMode.Chase) continue;
                officer.ForgetAll();
                officer.StopChase();
            }
        }

        void ForgetAll()
        {
            m_Suspicion.Clear();
            m_Witnessed.Clear();
            ForgetScents();
            m_Target = null;
            m_RunnerTarget = -1;
            SetAlert(0f);
        }

        void SetAlert(float value)
        {
            // Rounded so the variable is not resent for tiny changes.
            value = Mathf.Round(value * 20f) / 20f;
            if (!Mathf.Approximately(m_Alert.Value, value))
                m_Alert.Value = value;
        }

        // ---------------------------------------------------------------- called by the HeatDirector

        public void ServerAddSuspicion(ulong clientId, float amount)
        {
            if (!IsServer || m_Mode.Value != OfficerMode.Patrol)
                return;
            m_Suspicion.TryGetValue(clientId, out var suspicion);
            m_Suspicion[clientId] = Mathf.Clamp01(suspicion + amount);
        }

        public void ServerBeginSearch(PlayerHeat target)
        {
            if (!IsServer)
                return;
            m_Target = target;
            if (m_Agent.isOnNavMesh)
            {
                if (m_Agent.hasPath)
                    m_Agent.ResetPath();
                m_Agent.velocity = Vector3.zero;
                m_Agent.isStopped = true;
            }
            m_Mode.Value = OfficerMode.Search;
            Face(target.transform.position);
        }

        /// <summary>Host: this officer saw the player hand goods over.</summary>
        public void ServerWitnessed(ulong clientId)
        {
            if (IsServer)
                m_Witnessed.Add(clientId);
        }

        public void ServerEndSearch(bool caught)
        {
            if (!IsServer)
                return;
            if (m_Target != null)
            {
                m_Suspicion[m_Target.OwnerClientId] = 0f;
                m_Witnessed.Remove(m_Target.OwnerClientId);
                if (m_SewerInspector)
                    m_Papers[m_Target.OwnerClientId] = Time.time + World.SewerRules.PapersSeconds;
            }
            m_Target = null;
            if (m_RunnerTarget >= 0)
                m_Suspicion[Runners.RunnerRules.SuspicionKey(m_RunnerTarget)] = 0f;
            m_RunnerTarget = -1;
            if (m_Agent.isOnNavMesh)
                m_Agent.isStopped = false;
            SetAlert(0f);
            m_Mode.Value = m_Post ? OfficerMode.Post : OfficerMode.Patrol;
        }

        // ---------------------------------------------------------------- movement helpers

        void GoTo(Vector3 target, float tolerance = 0.5f)
        {
            if (!NavMesh.SamplePosition(target, out var hit, 3f, NavMesh.AllAreas))
                return;
            if (!m_Agent.hasPath || FlatDistance(m_Agent.destination, hit.position) > tolerance)
                m_Agent.SetDestination(hit.position);
        }

        void Face(Vector3 point)
        {
            var flat = new Vector3(point.x - transform.position.x, 0f, point.z - transform.position.z);
            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(flat);
        }

        // ---------------------------------------------------------------- offers (0.1.6): a very bad idea

        public bool CanInteract => InLine || IsSpawned && !World.LiberationDirector.OnTheDay && (m_Mode.Value == OfficerMode.Patrol || m_Mode.Value == OfficerMode.Post) && SalesDirector.Instance != null
                                   && SalesDirector.Instance.StreetSettings != null;
        public string InteractionText => InLine ? MarchText : $"Offer {m_DisplayName} something";
        public void Interact()
        {
            if (InLine)
                MarchInteract();
            else
                StreetOffer.Open(this);
        }
        public string OfferName => m_DisplayName;
        public int CustomerIndex => -1;
        public OfferTarget ServerOfferTarget(Economy.ProductDefinition product, int productIndex) =>
            new OfferTarget { IsOfficer = true, RegimeLoyalty = 1f };

        static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
