using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>On Protein Liberation Day the <see cref="LiberationDirector"/> moves them: everything else waits.</summary>
    public partial class CustomerNpc : IMarcher
    {
        bool m_Marching; // host
        CapsuleCollider m_MarchBody;
        bool m_WasTrigger, m_Yielding;

        NavMeshAgent IMarcher.MarchAgent => m_Agent;
        bool IMarcher.ComesLast => false;

        void IMarcher.ServerBeginMarch()
        {
            if (GymClub != 0)
                ServerSnapOutOfGym();
            ServerDropSnitch();
            if (m_Raging.Value)
                ServerEndRage(false);
            LeaveMeeting();
            m_StretchUntil.Value = 0;
            m_Marching = true;
            if (m_Agent.isOnNavMesh)
            {
                m_Agent.isStopped = false;
                m_Agent.ResetPath();
            }
        }

        void IMarcher.ServerHide(bool hidden) => m_InsideHome.Value = hidden;

        void IMarcher.ServerEndMarch()
        {
            m_Marching = false;
            m_InsideHome.Value = false;
            BackOnTheStreet(m_Agent);
        }

        /// <summary>Host: they may still have been in a doorway.</summary>
        internal static void BackOnTheStreet(NavMeshAgent agent)
        {
            agent.enabled = true;
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(agent.transform.position, out var hit, 6f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            if (!agent.isOnNavMesh)
                return;
            agent.isStopped = false;
            agent.ResetPath();
        }

        /// <summary>Every peer: a crowd you can walk through, or it would trap you.</summary>
        void MakeWay() => MakeWay(this, ref m_MarchBody, ref m_WasTrigger, ref m_Yielding);

        internal static void MakeWay(Component npc, ref CapsuleCollider body, ref bool wasTrigger, ref bool yielding)
        {
            var now = LiberationDirector.OnTheDay;
            if (now == yielding || !body && !npc.TryGetComponent(out body))
                return;
            yielding = now;
            if (now)
                wasTrigger = body.isTrigger;
            body.isTrigger = now || wasTrigger;
        }
    }
}
