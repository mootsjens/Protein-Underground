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
            ForgetScents();
            m_Target = player;
            m_RunnerTarget = -1;
            m_ChaseStartedAt = Time.time;
            m_SeesTarget = false;
            m_TargetVelocity = Vector3.zero;
            m_LastSeen = m_PreviousPosition = m_TargetWas = player.transform.position;
            m_Sweeping = false;
            m_LostAt = Time.time;
            ResetHideSearch();
            m_Pursued.Value = player.OwnerClientId;
            m_Escape.Value = 0;
            m_Mode.Value = OfficerMode.Chase;
            SetAlert(1);
            GoTo(m_LastSeen);
        }

        void Chase(HeatDirector director, HeatSettings settings)
        {
            m_SeesTarget = false;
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

            if (WriteUpLure()) return;
            if (!m_Target.IsHidden) m_SawHide = false;
            else if (ChaseHidden(director, settings)) return;
            float speed = PursuitRules.Speed(m_Target.Heat, settings) * World.WillowPond.Pace(transform.position);
            // Already alerted: track a wider arc than a patrolling officer. Never see through cover.
            bool visible = !m_Target.IsHidden && Tracks(m_Target, settings);
            var goal = m_LastSeen;
            m_SeesTarget = visible;
            if (visible)
            {
                m_LastSeen = position;
                m_Escape.Value = 0;
                m_Sweeping = m_LookedInBin = false;
                m_CheckBin = HideRules.Nowhere;
                goal = ChaseGoal(director, speed);
            }
            else if (Smells(m_Target, settings) > 0f)
            {
                // Round the corner isn't out of reach of the dog.
                m_SawHide = m_Target.IsTuckedAway;
                goal = m_LastSeen = position;
                m_Escape.Value = 0;
                m_Sweeping = m_LookedInBin = false;
                m_CheckBin = HideRules.Nowhere;
            }
            else
            {
                if (!LookingForPlayer) m_LostAt = Time.time;
                float lost = Time.time - m_LostAt;
                float progress = lost / PursuitRules.HideSeconds(m_Target.Heat, settings);
                if (progress >= 1 && m_CheckBin == HideRules.Nowhere)
                {
                    m_Suspicion[id] = .35f;
                    m_Witnessed.Remove(id);
                    if (!OtherPursuer(m_Target, this)) director.ServerReportFled(m_Target);
                    StopChase();
                    return;
                }
                m_Escape.Value = (byte)Mathf.Clamp(Mathf.RoundToInt(progress * 100), 1, 99);
                m_SeenFor = 0f;
                // A colleague still sees them: follow instead of standing here. His own patience keeps running out.
                if (m_CheckBin == HideRules.Nowhere && ColleagueSees(out var seen))
                {
                    goal = m_LastSeen = seen;
                    m_Sweeping = false;
                }
                if (m_Sweeping && CheckBins(director)) return;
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
            m_Agent.speed = speed;
            GoTo(goal, .3f);
        }
    }
}
