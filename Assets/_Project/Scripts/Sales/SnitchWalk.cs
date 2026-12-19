using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>Anyone a player can talk out of posting a tip: citizens and customers.</summary>
    public interface ISnitch
    {
        Unity.Netcode.NetworkObject NetworkObject { get; }
        Transform transform { get; }
        string OfferName { get; }
        /// <summary>The NpcMemory key (customer index, or the citizen key).</summary>
        int SnitchBuyerKey { get; }
        bool Snitching { get; }
        /// <summary>Host: a player talked them out of it.</summary>
        void ServerStopSnitch(Vector3 player);
    }

    /// <summary>
    /// Host: a walk to a snitch box with a tip about a player, shared by citizens and customers. The NPC calls
    /// <see cref="Tick"/> each think; when it says <see cref="Step.Arrived"/>, the tip is in the box.
    /// </summary>
    internal sealed class SnitchWalk
    {
        public const float Reach = 1.6f;
        public const float SpeedUp = 1.35f; // they walk with purpose

        public enum Step { Walking, Arrived, GaveUp }

        public int Box { get; private set; } = -1;
        public string About { get; private set; }
        Vector3 m_Spot;
        int m_Repaths;

        public bool Active => Box >= 0;

        public bool Start(NavMeshAgent agent, int box, Vector3 spot, string about)
        {
            if (Active || agent == null || !agent.isOnNavMesh || !NavMesh.SamplePosition(spot, out var hit, 3f, NavMesh.AllAreas)
                || !agent.SetDestination(hit.position))
                return false;
            Box = box;
            About = about;
            m_Spot = hit.position;
            m_Repaths = 0;
            return true;
        }

        public void End()
        {
            Box = -1;
            About = null;
        }

        /// <summary>Walks on, or posts the tip on arrival. On <see cref="Step.GaveUp"/> or <see cref="Step.Arrived"/> the walk is over.</summary>
        public Step Tick(NavMeshAgent agent, Transform body, bool customer)
        {
            var sales = SalesDirector.Instance;
            if (!Active || sales == null || !sales.BoxUp(Box) || agent == null || !agent.isOnNavMesh)
                return Finish(Step.GaveUp);
            if (agent.pathPending)
                return Step.Walking;
            var gap = m_Spot - body.position;
            gap.y = 0f;
            if (gap.magnitude > Reach)
            {
                if (agent.hasPath && agent.remainingDistance > 0.4f)
                    return Step.Walking;
                // The path keeps running out short of the box.
                return ++m_Repaths > 3 || !agent.SetDestination(m_Spot) ? Finish(Step.GaveUp) : Step.Walking;
            }
            sales.ServerPostTip(Box, About, false, customer);
            var face = sales.BoxSiteAt(Box).Position - body.position;
            face.y = 0f;
            if (face.sqrMagnitude > 0.01f)
                body.rotation = Quaternion.LookRotation(face);
            agent.ResetPath();
            return Finish(Step.Arrived);
        }

        Step Finish(Step step)
        {
            End();
            return step;
        }

        /// <summary>Local: the name tag while carrying a tip.</summary>
        public static readonly Color TagColour = new Color(1f, 0.85f, 0.1f);
        public static string Tag(string name, bool snitching) => snitching ? $"{name}\n(tip in hand)" : name;
    }
}
