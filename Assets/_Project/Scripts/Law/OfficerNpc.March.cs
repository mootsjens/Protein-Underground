using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    internal enum MarchRole : byte { None, Line, Joined }

    /// <summary>Protein Liberation Day: a few officers stand in a line across the Ministry's gate, and join the march one by one. The rest
    /// wait at their station. The <see cref="LiberationDirector"/> decides; nobody watches, chases or searches anyone meanwhile.</summary>
    public partial class OfficerNpc
    {
        readonly NetworkVariable<MarchRole> m_March = new();
        Vector3 m_MarchGoal;
        float m_MarchYaw;
        bool m_MarchHurry;

        /// <summary>Standing in the way at the gate.</summary>
        internal bool InLine => IsSpawned && m_March.Value == MarchRole.Line;
        /// <summary>Walks along with the crowd.</summary>
        internal bool HasJoined => IsSpawned && m_March.Value == MarchRole.Joined;
        /// <summary>Not the man with the moustache, and not the one who never comes up.</summary>
        internal bool CanStandInLine => !m_Undercover && !m_SewerInspector;
        internal bool IsPartTime => PartTime;

        /// <summary>Host: whatever they were doing, it can wait.</summary>
        internal void ServerBeginMarch()
        {
            if (Mode == OfficerMode.Chase)
                StopChase();
            m_Agent.updateRotation = true; // he may have been flat on his back
            ReleasePatrol();
            ForgetAll();
            m_NoiseUntil = 0f;
            m_Brawler = null;
            m_CoffeeUntil.Value = 0;
            m_March.Value = MarchRole.None;
            ServerSetDog(-1);
            m_Mode.Value = OfficerMode.OffDuty;
        }

        internal void ServerStandInLine(Vector3 spot, float yaw)
        {
            m_March.Value = MarchRole.Line;
            // From the Ministry's side of the gate, unless somebody would see it happen.
            if (Unwatched() && UnityEngine.AI.NavMesh.SamplePosition(spot + Vector3.left * 9f, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                m_Agent.Warp(hit.position);
            ServerMarchTo(spot, yaw, true);
        }

        internal void ServerJoinMarch() => m_March.Value = MarchRole.Joined;

        /// <summary>Host: he got his snack, and he isn't giving it back.</summary>
        internal void ServerDogJoined() => ServerFeedDog();

        /// <summary>Host: where to stand, and which way to look there (NaN: at the gate).</summary>
        internal void ServerMarchTo(Vector3 goal, float yaw, bool hurry)
        {
            m_MarchGoal = goal;
            m_MarchYaw = yaw;
            m_MarchHurry = hurry;
        }

        internal void ServerEndMarch()
        {
            m_March.Value = MarchRole.None;
            ServerSetDog(-1);
            m_Mode.Value = PartTime ? OfficerMode.OffDuty : m_Post ? OfficerMode.Post : OfficerMode.Patrol;
        }

        /// <summary>Host, each think.</summary>
        void MarchThink(HeatSettings settings)
        {
            if (m_Mode.Value != OfficerMode.OffDuty)
                m_Mode.Value = OfficerMode.OffDuty;
            m_Agent.isStopped = false;
            if (m_March.Value == MarchRole.None)
            {
                m_Agent.speed = settings.PatrolSpeed;
                GoTo(m_Station);
                return;
            }
            var away = FlatDistance(transform.position, m_MarchGoal);
            if (away > .35f)
            {
                m_Agent.speed = m_MarchHurry || away > 8f ? settings.ChaseSpeed : settings.PatrolSpeed;
                GoTo(m_MarchGoal, .2f);
                return;
            }
            if (m_Agent.hasPath)
                m_Agent.ResetPath();
            if (float.IsNaN(m_MarchYaw))
                Face(LiberationRules.Gate);
            else
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, m_MarchYaw, 0f), .3f);
        }

        // ---------------------------------------------------------------- local

        string MarchText
        {
            get
            {
                var food = LiberationDirector.LocalFood(1);
                return food != null ? $"Give {m_DisplayName} {food}\n\"I couldn't possibly. Is that for me?\""
                    : $"{m_DisplayName} won't let you through\nFlex, or bring something to eat";
            }
        }

        void MarchInteract()
        {
            if (LiberationDirector.LocalFood(1) != null)
                LiberationDirector.Instance.RequestFeed(this);
        }
    }
}
