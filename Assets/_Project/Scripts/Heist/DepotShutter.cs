using ProteinUnderground.Audio;
using ProteinUnderground.Interaction;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Heist
{
    /// <summary>
    /// The roller shutter of the ration depot, down from curfew until the morning, and Clerk Turnip asleep behind it. Part of the
    /// generated building; the host decides (<see cref="HeistDirector"/>).
    /// </summary>
    public sealed class DepotShutter : MonoBehaviour, IUsableWithFullHands
    {
        const float k_RolledUp = 0.05f, k_CloseSeconds = 1.6f, k_RattleSeconds = 0.55f, k_SnoreRange = 11f;

        Transform m_Leaf;
        BoxCollider m_Solid;
        NavMeshObstacle m_Carve;
        ModularBuilding m_Depot;
        ModularNpc m_Clerk;
        Quaternion m_Upright;
        // 1 is down. Below zero: not drawn yet, so whoever joins finds it as it is.
        float m_Down = -1f;
        float m_NextRattle, m_NextSnore;

        static DepotShutter s_Instance;

        /// <summary>The clerk at window one, or null.</summary>
        internal static ModularNpc ClerkNpc => s_Instance && s_Instance.m_Clerk ? s_Instance.m_Clerk : null;

        internal void Configure(ModularBuilding depot, Transform leaf, float width, float height)
        {
            m_Depot = depot;
            m_Leaf = leaf;
            Draw(0f);
            m_Solid = gameObject.AddComponent<BoxCollider>();
            m_Solid.center = Vector3.up * (height * 0.5f);
            m_Solid.size = new Vector3(width, height, 0.24f);
            m_Solid.enabled = false; // open by day, and for the navmesh
            if (!Application.isPlaying)
                return;
            m_Carve = gameObject.AddComponent<NavMeshObstacle>();
            m_Carve.shape = NavMeshObstacleShape.Box;
            m_Carve.center = m_Solid.center;
            m_Carve.size = new Vector3(width + 0.3f, height, 0.5f);
            m_Carve.carving = true;
            m_Carve.carveOnlyStationary = false;
            m_Carve.enabled = false;
        }

        void OnEnable() => s_Instance = this;

        void Draw(float down) => m_Leaf.localScale = new Vector3(1f, Mathf.Lerp(k_RolledUp, 1f, down), 1f);

        static bool Inside(ModularBuilding depot) => FirstPersonController.Local != null && depot.InDepot(FirstPersonController.Local.transform.position);

        public bool CanInteract => HeistDirector.DepotIsShut;

        public string InteractionText => Inside(m_Depot) ? "Pull the shutter up from the inside" + (HeistDirector.DeliveryIsIn ? "\nLoud" : string.Empty)
            : HeistDirector.DeliveryIsIn ? "Force the shutter up\nLoud: officers nearby will come and look"
            : $"Ration Depot No. 4 (opens at {Sales.GossipRules.Opens:00}:00)";

        public void Interact() => HeistDirector.Instance.RequestShutter();

        void Update()
        {
            if (!Application.isPlaying || HeistDirector.Instance == null || !HeistDirector.Instance.IsSpawned)
                return;
            var goal = HeistDirector.DepotIsShut ? 1f : 0f;
            if (m_Down < 0f)
                Draw(m_Down = goal);
            else if (!Mathf.Approximately(m_Down, goal))
            {
                Draw(m_Down = Mathf.MoveTowards(m_Down, goal, Time.deltaTime / (goal > 0f ? k_CloseSeconds : DepotRules.ShutterSeconds)));
                if (Time.time >= m_NextRattle)
                {
                    m_NextRattle = Time.time + k_RattleSeconds;
                    GameAudio.Instance?.PlayAt(SoundId.Knock, transform.position + Vector3.up * 2f);
                }
            }
            // High enough to walk under.
            var blocks = m_Down > 0.2f;
            if (m_Solid.enabled != blocks)
                m_Solid.enabled = m_Carve.enabled = blocks;
            ShowClerk();
        }

        void ShowClerk()
        {
            if (!m_Clerk)
            {
                var clerk = m_Depot.transform.Find("RationClerk");
                if (!clerk || !clerk.TryGetComponent(out m_Clerk))
                    return;
                m_Upright = clerk.localRotation;
            }
            var asleep = HeistDirector.DepotNight && HeistDirector.Clerk != ClerkSleep.Awake;
            // On his feet, with his forehead towards the counter. He has had years of practice.
            var pose = asleep ? m_Upright * (HeistDirector.Clerk == ClerkSleep.Stirring ? Quaternion.Euler(6f, 0f, 4f) : Quaternion.Euler(24f + Mathf.Sin(Time.time * 1.3f) * 2f, 0f, 7f)) : m_Upright;
            m_Clerk.transform.localRotation = Quaternion.Slerp(m_Clerk.transform.localRotation, pose, Time.deltaTime * 5f);
            if (!asleep || HeistDirector.Clerk != ClerkSleep.Asleep || Time.time < m_NextSnore)
                return;
            m_NextSnore = Time.time + Random.Range(5f, 8f);
            var local = FirstPersonController.Local;
            if (local != null && Vector3.Distance(local.transform.position, m_Clerk.transform.position) < k_SnoreRange)
                UI.SpeechBubbles.Say(m_Clerk, DepotRules.Snores[Random.Range(0, DepotRules.Snores.Length)], 2.5f);
        }
    }
}
