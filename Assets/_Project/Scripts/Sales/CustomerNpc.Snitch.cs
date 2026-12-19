using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// A customer who dislikes the crew and saw a deal (not their own) walks to a snitch box with a tip, like a citizen does
    /// (see <see cref="SnitchWalk"/>). Orders, meetings, runner jobs and rages come first: any of them ends the walk.
    /// </summary>
    public partial class CustomerNpc : ISnitch
    {
        readonly NetworkVariable<bool> m_Snitching = new();
        readonly SnitchWalk m_SnitchWalk = new();

        /// <summary>Every customer in the loaded scenes.</summary>
        public static IEnumerable<CustomerNpc> All => s_ByCustomer.Values;

        /// <summary>On the way to a snitch box with a tip. Synced, so players can see and stop them.</summary>
        public bool Snitching => m_Snitching.Value;
        int ISnitch.SnitchBuyerKey => m_CustomerIndex;

        /// <summary>Host: free to go and post a tip: out in the street, not raging, not a runner, no meeting or delivery on.</summary>
        internal bool ServerFreeToSnitch =>
            IsServer && IsSpawned && !Snitching && !m_Raging.Value && !m_AtMeeting.Value && m_MeetingOrderId.Value == 0
            && !InsideHome && !Answering && !Runners.RunnerDirector.IsEmployed(m_CustomerIndex) && m_Agent.isOnNavMesh;

        /// <summary>Host: set off for a box with a tip about a player. False if they're busy or can't get there.</summary>
        internal bool ServerStartSnitch(int box, Vector3 spot, string about)
        {
            var director = SalesDirector.Instance;
            var state = Economy.GameState.Instance;
            if (!ServerFreeToSnitch || director == null || state == null
                || director.TryGetMeetingOrder(m_CustomerIndex, state.Now, out _)
                || !m_SnitchWalk.Start(m_Agent, box, spot, about))
                return false;
            m_Agent.speed = k_WalkSpeed * SnitchWalk.SpeedUp;
            m_Snitching.Value = true;
            return true;
        }

        /// <summary>Host: a player talked them out of it. They stop and glare for a moment.</summary>
        public void ServerStopSnitch(Vector3 player)
        {
            ServerEndSnitch();
            if (m_Agent.isOnNavMesh && m_Agent.hasPath)
                m_Agent.ResetPath();
            m_NextIdleMove = Time.time + 4f;
            var to = player - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(to);
        }

        void ServerEndSnitch()
        {
            m_SnitchWalk.End();
            m_Agent.speed = k_IdleSpeed;
            if (m_Snitching.Value)
                m_Snitching.Value = false;
        }

        /// <summary>Host, each think when nothing more important is on: walking to the box. True while that is going on.</summary>
        bool ServerSnitchTick()
        {
            if (!m_SnitchWalk.Active)
                return false;
            var step = m_SnitchWalk.Tick(m_Agent, transform, true);
            if (step == SnitchWalk.Step.Walking)
                return true;
            ServerEndSnitch();
            if (step == SnitchWalk.Step.Arrived)
                m_NextIdleMove = Time.time + 2.5f; // a smug moment at the box
            return false;
        }

        /// <summary>Host: something more important came up (a meeting, a runner job, a rage).</summary>
        void ServerDropSnitch()
        {
            if (m_SnitchWalk.Active || m_Snitching.Value)
                ServerEndSnitch();
        }
    }
}
