using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>The Evidence Room job: a night guard who is only on duty while the job is on, and officers who go and look at a noise.</summary>
    public partial class OfficerNpc
    {
        const float k_LookSeconds = 7f, k_NoiseForgottenAfter = 40f;

        [Tooltip("Guards the Detention Wing after curfew while there's an Evidence Room job.")]
        [SerializeField] bool m_NightGuard;

        [Tooltip("Customs: stays at the Harbour, and only once the tunnel is open.")]
        [SerializeField] bool m_Customs;

        /// <summary>Customs officers take crates that are still on the quay after curfew.</summary>
        internal bool IsCustoms => m_Customs;

        [Tooltip("Walks the tunnels under the town and never comes up.")]
        [SerializeField] bool m_SewerInspector;

        public bool IsSewerInspector => m_SewerInspector;

        /// <summary>A guard at the Ministry Quarter: none, on the square day and night, or only after curfew.</summary>
        public enum MinistryPost { None, Square, Night }

        [Tooltip("Guards the Ministry Quarter once its gate is open.")]
        [SerializeField] MinistryPost m_Ministry;

        public bool GuardsMinistry => m_Ministry != MinistryPost.None;
        public bool WorksNights => m_Ministry == MinistryPost.Night;
        bool OnMinistryShift => m_Ministry == MinistryPost.Square ? Progress.ProgressDirector.MinistryOpen
            : m_Ministry == MinistryPost.Night && World.MinistryDirector.NightShift;

        // Everyone down there is suspicious to him, but he has just looked at these people's papers.
        readonly System.Collections.Generic.Dictionary<ulong, float> m_Papers = new();
        bool Trespassing(ulong id) => m_SewerInspector && !(m_Papers.TryGetValue(id, out var until) && Time.time < until);

        PlayerHeat m_Eyeing; // the sewer inspector: somebody down there he sees right now

        Vector3 m_Noise;
        float m_NoiseUntil, m_LookUntil, m_LookYaw;

        /// <summary>Not on the street by default: waits at the station until called on duty.</summary>
        bool PartTime => m_Reserve || m_DecreeSlot > 0 || m_NightGuard || m_Customs || m_SewerInspector || GuardsMinistry || m_Undercover;

        /// <summary>Host: they heard something. A patrolling officer runs over, looks around and goes back to the round.</summary>
        public void ServerInvestigate(Vector3 noise)
        {
            if (!IsServer || Mode != OfficerMode.Patrol)
                return;
            ReleasePatrol();
            m_CoffeeUntil.Value = 0;
            m_Noise = noise;
            m_NoiseUntil = Time.time + k_NoiseForgottenAfter;
            m_LookUntil = 0f;
        }

        /// <summary>Host: still on the way to something they heard, or having a look at it.</summary>
        internal bool IsInvestigating => Time.time < m_NoiseUntil;

        /// <summary>Host: on the way to a noise, or looking around there.</summary>
        bool Investigate()
        {
            if (WriteUpLure())
                return true;
            if (Time.time >= m_NoiseUntil)
                return false;
            if (m_LookUntil <= 0f)
            {
                if (FlatDistance(transform.position, m_Noise) > 2.5f)
                {
                    if (Settings != null)
                        m_Agent.speed = Settings.ChaseSpeed;
                    GoTo(m_Noise);
                    return true;
                }
                m_LookUntil = Time.time + k_LookSeconds;
                m_LookYaw = transform.eulerAngles.y;
                m_Agent.ResetPath();
            }
            if (Time.time >= m_LookUntil)
            {
                m_NoiseUntil = 0f;
                return false;
            }
            if (m_Eyeing)
            {
                Face(m_Eyeing.transform.position); // there's the splashing: don't look away again
                return true;
            }
            var yaw = m_LookYaw + Mathf.Sin((m_LookUntil - Time.time) * 1.6f) * 110f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 37f);
            return true;
        }

        /// <summary>Host: the doors are about to be locked around them.</summary>
        public void ServerReturnToStation()
        {
            if (!IsServer || !m_Agent.enabled)
                return;
            if (Mode == OfficerMode.Chase)
                StopChase();
            m_NoiseUntil = 0f;
            if (UnityEngine.AI.NavMesh.SamplePosition(m_Station, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
                m_Agent.Warp(hit.position);
        }
    }
}
