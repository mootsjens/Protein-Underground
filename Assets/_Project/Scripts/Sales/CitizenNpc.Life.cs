using ProteinUnderground.Gains;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    public partial class CitizenNpc
    {
        // Nonnegative values are the other citizen's index. Only the host assigns partners.
        const int Walking = -1, Coffee = -2, Bench = -3, Flee = -4;
        readonly NetworkVariable<int> m_Break = new(Walking);
        float m_NextChat, m_NextVisit, m_SafeAt;
        bool m_Visiting;
        Vector3 m_Approach;

        internal bool Fleeing => m_Break.Value == Flee;
        internal bool OnBench => m_Break.Value == Bench;
        internal bool HasCup => m_Break.Value == Coffee || OnBench;
        internal CitizenNpc Partner => m_Break.Value >= 0 ? Find(m_Break.Value) : null;
        internal Vector3 Seat => new(3.29f,.12f,CitizenIndex == 0 ? 4.43f : 5.57f);

        CapsuleCollider seatCollider;
        Vector3 standingCentre, standingTag;
        float standingHeight;

        // The navigation root stays on the pavement. Keep the offer target and label over the sitter.
        internal void AlignSeat(bool sitting,Vector3 point)
        {
            if (!sitting && !seatCollider) return;
            if (!seatCollider)
            {
                if (!TryGetComponent(out seatCollider)) return;
                standingCentre = seatCollider.center;
                standingHeight = seatCollider.height;
                if (m_NameTag) standingTag = m_NameTag.transform.localPosition;
            }
            var offset = sitting ? transform.InverseTransformPoint(point) - Vector3.up*.31f : Vector3.zero;
            if (m_NameTag) m_NameTag.transform.localPosition = standingTag + offset;
            seatCollider.height = sitting ? standingHeight + offset.y : standingHeight;
            offset.y *= .5f;
            seatCollider.center = standingCentre + offset;
            if (!sitting) seatCollider = null;
        }

        void EndBreak()
        {
            if (Fleeing && !Snitching) m_Agent.speed = m_WalkSpeed;
            if (m_Break.Value != Walking && !Snitching) m_WaitUntil = 0;
            m_Visiting = false;
            m_Break.Value = Walking;
        }

        bool TryVisitPark()
        {
            // Two regulars, one place each on the east bench. Leave the agent on the path.
            if ((CitizenIndex != 0 && CitizenIndex != 2) || Time.time < m_NextVisit || ModularNpc.Raining) return false;
            m_NextVisit = Time.time + Random.Range(180f,270f);
            var park = FindAnyObjectByType<WillowGreen>();
            if (!park) return false;
            var goal = park.transform.TransformPoint(Seat + Vector3.left);
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(goal,out var hit,.65f,NavMesh.AllAreas)
                || !m_Agent.CalculatePath(hit.position,path) || path.status != NavMeshPathStatus.PathComplete
                || !m_Agent.SetPath(path)) return false;
            m_Approach = hit.position;
            m_Visiting = true;
            return true;
        }

        bool FreeToChat => IsSpawned && !Snitching && m_Trip == Trip.None && !m_Visiting
            && m_Break.Value == Walking && Time.time >= m_NextChat && m_Agent.isOnNavMesh && !m_Agent.isStopped;

        void ChatWith(CitizenNpc other)
        {
            m_Agent.ResetPath();
            m_Break.Value = other.CitizenIndex;
            m_WaitUntil = Time.time + 6;
            m_NextChat = Time.time + 45;
        }

        bool ServerStreetLife()
        {
            if (m_Agent.isStopped) return true;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (!player || !player.TryGetComponent<PlayerMuscle>(out var muscle) || !muscle.IsOutOfControl) continue;
                var away = transform.position - player.transform.position;
                if (away.sqrMagnitude > 81 || Physics.Linecast(transform.position + Vector3.up*1.35f,
                    player.transform.position + Vector3.up*1.4f,out var obstacle,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && !obstacle.transform.IsChildOf(player.transform)) continue;
                m_SafeAt = Time.time + 2.5f;
                if (Fleeing && m_Agent.remainingDistance > 3 && Vector3.Dot(m_Agent.steeringTarget-transform.position,away)>0) return true;
                away.y = 0;
                if (away.sqrMagnitude < .01f) away = transform.forward;
                for (int i=0;i<10;i++)
                {
                    var offset = NpcLife.EscapeOffset(away,i);
                    if (!NavMesh.SamplePosition(transform.position+offset,out var exit,1,NavMesh.AllAreas)
                        || Vector3.Dot(exit.position-transform.position,away) <= 0
                        || m_Agent.Raycast(exit.position,out _)) continue;
                    CancelDoorTrip();
                    EndBreak();
                    m_WaitUntil = 0;
                    m_Break.Value = Flee;
                    m_Agent.speed = 4.6f;
                    m_Agent.SetDestination(exit.position);
                    return true;
                }
            }
            if (Fleeing)
            {
                if (Time.time < m_SafeAt) return true;
                EndBreak();
            }
            if (m_Visiting)
            {
                if (m_Agent.pathPending || m_Agent.hasPath && m_Agent.remainingDistance > .4f) return true;
                m_Visiting = false;
                if ((transform.position-m_Approach).sqrMagnitude < .36f && !ModularNpc.Raining)
                {
                    m_Agent.ResetPath();
                    m_Break.Value = Bench;
                    m_WaitUntil = Time.time + 36;
                    return true;
                }
            }
            if (OnBench && ModularNpc.Raining) EndBreak();
            if (m_Break.Value >= 0)
            {
                var friend = Partner;
                if (!friend || friend.m_Break.Value != CitizenIndex) EndBreak();
            }
            if (!FreeToChat || ModularNpc.Raining) return false;
            foreach (var other in All)
            {
                if (!other || other == this || !other.FreeToChat) continue;
                float distance = (other.transform.position-transform.position).sqrMagnitude;
                if (distance < 1.6f || distance > 10 || m_Agent.Raycast(other.transform.position,out _)) continue;
                ChatWith(other);
                other.ChatWith(this);
                return true;
            }
            return false;
        }
    }
}
