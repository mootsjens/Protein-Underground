using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>On Protein Liberation Day the <see cref="LiberationDirector"/> moves them: everything else waits.</summary>
    public partial class CitizenNpc : IMarcher
    {
        bool m_Marching; // host
        CapsuleCollider m_MarchBody;
        bool m_WasTrigger, m_Yielding;

        NavMeshAgent IMarcher.MarchAgent => m_Agent;
        bool IMarcher.ComesLast => AlwaysSnitches;

        void IMarcher.ServerBeginMarch()
        {
            if (m_Shot.Active || Filming)
                ServerEndPhoto();
            if (m_SnitchWalk.Active || Snitching)
                EndSnitch();
            ServerLeaveQueue();
            EndBreak();
            m_Marching = true;
            m_Trip = Trip.None;
            m_Door = -1;
            m_Answering = false;
            CustomerNpc.BackOnTheStreet(m_Agent);
        }

        void IMarcher.ServerHide(bool hidden) => m_Indoors.Value = hidden;

        void IMarcher.ServerEndMarch()
        {
            m_Marching = false;
            m_Indoors.Value = false;
            m_WaitUntil = 0f;
            m_Duty = (Duty)255; // whatever the hour says, from the start
            CustomerNpc.BackOnTheStreet(m_Agent);
        }

        void MakeWay() => CustomerNpc.MakeWay(this, ref m_MarchBody, ref m_WasTrigger, ref m_Yielding);
    }
}
