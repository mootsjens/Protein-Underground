using System.Collections.Generic;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Every citizen lives behind one front door in town. Now and then they walk home, step through the door
    /// and stay in for a while. At curfew they all head home and stay in until morning.
    /// The host runs the errand; clients follow the synced transform and the Inside flag.
    /// While they are in, players can knock on the door and they come out to see who it is (not after curfew).
    /// </summary>
    public partial class CitizenNpc
    {
        enum Errand { Wander, Homeward, Entering, Inside, Leaving }

        const float k_DoorReach = 0.5f;
        const float k_DoorStepSpeed = 1.1f;
        const float k_AnswerSeconds = 1.4f;
        const float k_ChatSeconds = 6f;

        [Header("Home")]
        [Tooltip("Walks around town this many times (min/max) before popping home.")]
        [SerializeField] Vector2Int m_WalksBetweenVisits = new Vector2Int(2, 5);
        [Tooltip("Seconds spent indoors on an ordinary visit (min/max).")]
        [SerializeField] Vector2 m_SecondsInside = new Vector2(15f, 45f);

        readonly NetworkVariable<bool> m_Inside = new NetworkVariable<bool>();
        readonly List<GameObject> m_HiddenParts = new List<GameObject>();
        Collider m_Body;
        Errand m_Errand;
        Doorway m_Home;
        bool m_HasHome, m_LookedForHome;
        int m_WalksLeft = -1;
        float m_InsideUntil, m_NextHomeSearch;
        bool m_Answering;
        Vector3 m_Knocker;

        /// <summary>True while the citizen is indoors and out of sight.</summary>
        public bool IsInside => m_Inside.Value;

        static bool Curfew => Days.DayDirector.Instance != null && Days.DayDirector.Instance.IsCurfewNow;

        void SpawnHome()
        {
            m_Body = GetComponent<Collider>();
            m_Inside.OnValueChanged += OnInsideChanged;
            ShowIndoors(m_Inside.Value);
        }

        public override void OnNetworkDespawn()
        {
            m_Inside.OnValueChanged -= OnInsideChanged;
            base.OnNetworkDespawn();
        }

        void OnInsideChanged(bool was, bool now) => ShowIndoors(now);

        void ShowIndoors(bool inside)
        {
            if (inside)
            {
                m_HiddenParts.Clear();
                foreach (Transform child in transform)
                {
                    if (!child.gameObject.activeSelf)
                        continue;
                    m_HiddenParts.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
            }
            else
            {
                foreach (var part in m_HiddenParts)
                {
                    if (part != null)
                        part.SetActive(true);
                }
                m_HiddenParts.Clear();
                m_TagShown = m_NameTag != null && m_NameTag.gameObject.activeSelf;
            }
            // Indoors the body stays in the doorway as a trigger, so players can still aim at the door and knock.
            if (m_Body != null)
                m_Body.isTrigger = inside;
        }

        /// <summary>Host: returns true while the home errand owns the citizen this frame.</summary>
        bool ServerUpdateHome()
        {
            switch (m_Errand)
            {
                case Errand.Wander:
                    if (Curfew && m_Agent.isOnNavMesh && ServerHeadHome())
                        return true;
                    return false;

                case Errand.Homeward:
                    if (!m_Agent.isOnNavMesh)
                        return true;
                    if (m_Agent.pathPending)
                        return true;
                    if (!m_Agent.hasPath && m_WaitUntil > Time.time)
                        return true; // paused by a player's offer; carry on afterwards
                    if (!m_Agent.hasPath || m_Agent.pathStatus == NavMeshPathStatus.PathInvalid)
                    {
                        m_Agent.SetDestination(m_Home.Position);
                        return true;
                    }
                    if (m_Agent.pathStatus == NavMeshPathStatus.PathPartial && m_Agent.remainingDistance <= k_DoorReach)
                    {
                        // The door can't be reached from here after all. Find another one next time.
                        m_HasHome = m_LookedForHome = false;
                        m_Errand = Errand.Wander;
                        m_Agent.ResetPath();
                        return false;
                    }
                    if (m_Agent.remainingDistance > k_DoorReach)
                        return true;
                    m_Agent.ResetPath();
                    m_Agent.enabled = false; // step through the door by hand
                    transform.rotation = Quaternion.LookRotation(-m_Home.Outward);
                    m_Errand = Errand.Entering;
                    return true;

                case Errand.Entering:
                    if (!StepTowards(m_Home.Inside))
                        return true;
                    m_Inside.Value = true;
                    m_InsideUntil = Time.time + Random.Range(m_SecondsInside.x, m_SecondsInside.y);
                    m_Errand = Errand.Inside;
                    return true;

                case Errand.Inside:
                    if (Curfew && !m_Answering)
                        m_InsideUntil = Time.time + Random.Range(1f, 25f); // spill out in ones and twos once it lifts
                    if (Time.time < m_InsideUntil)
                        return true;
                    transform.SetPositionAndRotation(m_Home.Inside, Quaternion.LookRotation(m_Home.Outward));
                    m_Inside.Value = false;
                    m_Errand = Errand.Leaving;
                    return true;

                case Errand.Leaving:
                    if (!StepTowards(m_Home.Position))
                        return true;
                    m_Agent.enabled = true;
                    if (NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas))
                        m_Agent.Warp(hit.position);
                    m_WalksLeft = Random.Range(m_WalksBetweenVisits.x, m_WalksBetweenVisits.y + 1);
                    m_WaitUntil = 0f;
                    m_Errand = Errand.Wander;
                    if (m_Answering)
                    {
                        // Stand on the doorstep facing whoever knocked, long enough to be offered something.
                        m_Answering = false;
                        ServerPause(m_Knocker, k_ChatSeconds);
                    }
                    return false;
            }
            return false;
        }

        // ---------------------------------------------------------------- knocking

        string KnockText => "Knock on the door";

        void Knock()
        {
            if (Curfew)
                UI.PhoneController.Toast("No answer", "Nobody opens their door after curfew. Not even for protein.", true);
            var camera = Camera.main;
            KnockRpc(camera != null ? camera.transform.position : transform.position);
        }

        [Rpc(SendTo.Server)]
        void KnockRpc(Vector3 knocker)
        {
            if (m_Errand != Errand.Inside || !m_HasHome || (knocker - m_Home.Position).sqrMagnitude > 25f)
                return;
            KnockSoundRpc();
            if (m_Answering || Curfew)
                return;
            m_Answering = true;
            m_Knocker = knocker;
            m_InsideUntil = Time.time + k_AnswerSeconds; // a moment to get to the door
        }

        [Rpc(SendTo.Everyone)]
        void KnockSoundRpc() => Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Knock, m_HasHome ? m_Home.Position : transform.position);

        /// <summary>Host, wandering: counts a finished walk and heads home when it is time.</summary>
        bool ServerTimeToGoHome()
        {
            if (m_WalksLeft < 0)
                m_WalksLeft = Random.Range(0, m_WalksBetweenVisits.y + 1); // stagger the first visits
            if (m_WalksLeft-- > 0)
                return false;
            return ServerHeadHome();
        }

        bool ServerHeadHome()
        {
            if (!m_LookedForHome)
            {
                if (Time.time < m_NextHomeSearch)
                    return false;
                m_HasHome = ServerChooseHome(out m_Home);
                // Buildings can finish building after the citizens spawn, so look again later if nothing fits yet.
                m_LookedForHome = m_HasHome;
                m_NextHomeSearch = Time.time + 10f;
            }
            if (!m_HasHome)
            {
                m_WalksLeft = m_WalksBetweenVisits.y;
                return false;
            }
            m_WaitUntil = 0f;
            m_Errand = Errand.Homeward;
            m_Agent.SetDestination(m_Home.Position);
            return true;
        }

        /// <summary>A reachable door in the citizen's part of town, spread out so neighbours don't all share one.</summary>
        bool ServerChooseHome(out Doorway home)
        {
            home = default;
            var doors = Doorways.Within(m_WanderMin - Vector2.one * 8f, m_WanderMax + Vector2.one * 8f);
            if (doors.Count == 0)
                return false;
            var path = new NavMeshPath();
            var start = (m_CitizenIndex * 37 + 11) % doors.Count;
            for (var i = 0; i < doors.Count; i++)
            {
                var door = doors[(start + i * 7) % doors.Count];
                if (!NavMesh.SamplePosition(door.Position, out var hit, 1.2f, NavMesh.AllAreas))
                    continue;
                if (!NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    continue;
                home = new Doorway(hit.position, door.Outward, door.Building);
                return true;
            }
            return false;
        }

        /// <summary>Walks the transform straight at a point. True once it gets there.</summary>
        bool StepTowards(Vector3 target)
        {
            target.y = transform.position.y;
            transform.position = Vector3.MoveTowards(transform.position, target, k_DoorStepSpeed * Time.deltaTime);
            return (transform.position - target).sqrMagnitude < 0.0004f;
        }
    }
}
