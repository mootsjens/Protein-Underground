using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    public static class PursuitRules
    {
        public static float Speed(float heat, HeatSettings settings) =>
            Mathf.Lerp(settings.PursuitSpeed, settings.HotPursuitSpeed, heat / 100f);

        public static float HideSeconds(float heat, HeatSettings settings) =>
            Mathf.Max(1, settings.LoseSightSeconds + Mathf.Clamp01(heat / 100f) * settings.ExtraSearchSeconds);

        public static bool CanStartTackle(float elapsed, float distance, bool clear, HeatSettings settings) =>
            elapsed >= settings.ReactionSeconds && distance <= settings.CatchDistance && clear;
    }

    public partial class OfficerNpc
    {
        // Only the target id and an escape percentage need to cross the network.
        readonly NetworkVariable<ulong> m_Pursued = new(ulong.MaxValue);
        readonly NetworkVariable<byte> m_Escape = new();
        Vector3 m_LastSeen;
        float m_LostAt, m_SweepYaw;
        bool m_Sweeping;

        public bool Pursuing(ulong clientId) => Mode == OfficerMode.Chase && m_Pursued.Value == clientId;
        public bool LookingForPlayer => Mode == OfficerMode.Chase && m_Escape.Value > 0;
        public int EscapePercent => m_Escape.Value;

        static bool OtherPursuer(PlayerHeat player, OfficerNpc except = null)
        {
            foreach (var officer in s_All)
                if (officer && officer != except && officer.Mode == OfficerMode.Chase && officer.m_Target == player)
                    return true;
            return false;
        }

        void StartPlayerChase(PlayerHeat player)
        {
            ReleasePatrol();
            m_Target = player;
            m_RunnerTarget = -1;
            m_ChaseStartedAt = Time.time;
            m_LastSeen = player.transform.position;
            m_Sweeping = false;
            m_Pursued.Value = player.OwnerClientId;
            m_Escape.Value = 0;
            m_Mode.Value = OfficerMode.Chase;
            SetAlert(1);
            GoTo(m_LastSeen);
        }

        void Chase(HeatDirector director, HeatSettings settings)
        {
            if (m_RunnerTarget >= 0)
            {
                ChaseRunner(settings);
                return;
            }
            if (!m_Target || !m_Target.IsSpawned)
            {
                StopChase();
                return;
            }
            var id = m_Target.OwnerClientId;
            var position = m_Target.transform.position;
            var days = Days.DayDirector.Instance;
            if (m_Target.IsBusy || (days && days.IsSafe(position)))
            {
                // One search per arrest. The other officers and safe-zone arrivals stand down.
                m_Suspicion[id] = 0;
                m_Witnessed.Remove(id);
                StopChase();
                return;
            }

            if (m_Tackle.Value != TacklePhase.None) return;
            var elapsed = Time.time - m_ChaseStartedAt;
            var distance = Vector3.Distance(transform.position, position);
            var eye = transform.position + Vector3.up * k_EyeHeight;
            // Already alerted: track a wider arc than a patrolling officer. Never see through cover.
            bool inRange = distance <= settings.SearchDistance || HeatRules.InVisionCone(eye, transform.forward,
                position + Vector3.up * 1.2f, HeatRules.VisionRangeFor(m_Target.Heat, settings) * 1.6f, 120);
            bool visible = inRange && ClearViewOf(m_Target);
            if (visible)
            {
                m_LastSeen = position;
                m_Escape.Value = 0;
                m_Sweeping = false;
                if (PursuitRules.CanStartTackle(elapsed, distance, visible, settings))
                {
                    BeginTackle(position);
                    return;
                }
            }
            else
            {
                if (!LookingForPlayer) m_LostAt = Time.time;
                float lost = Time.time - m_LostAt;
                float progress = lost / PursuitRules.HideSeconds(m_Target.Heat, settings);
                if (progress >= 1)
                {
                    m_Suspicion[id] = .35f;
                    m_Witnessed.Remove(id);
                    if (!OtherPursuer(m_Target, this)) director.ServerReportFled(m_Target);
                    StopChase();
                    return;
                }
                m_Escape.Value = (byte)Mathf.Clamp(Mathf.RoundToInt(progress * 100), 1, 99);
                // Sweep the last visible corner, never the hidden player's current location.
                if (m_Sweeping || FlatDistance(transform.position, m_LastSeen) < 1.1f ||
                    (!m_Agent.pathPending && m_Agent.hasPath && m_Agent.remainingDistance < .55f))
                {
                    if (!m_Sweeping)
                    {
                        m_Sweeping = true;
                        m_SweepYaw = transform.eulerAngles.y;
                        m_Agent.ResetPath();
                    }
                    var yaw = m_SweepYaw + Mathf.Sin(lost * 1.8f) * 100;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, yaw, 0), 37);
                    return;
                }
            }
            m_Agent.speed = PursuitRules.Speed(m_Target.Heat, settings) * World.WillowPond.Pace(transform.position);
            GoTo(m_LastSeen, .3f);
        }
    }
}
