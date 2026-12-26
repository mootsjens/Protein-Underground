using ProteinUnderground.Gains;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    public partial class CitizenNpc
    {
        // Nonnegative values are the other citizen's index, Bench and below the seat they're on (Bench - seat). Only the host writes it.
        const int Walking = -1, Coffee = -2, Flee = -4, Bench = -10;
        readonly NetworkVariable<int> m_Break = new(Walking);
        float m_NextChat, m_SafeAt;
        bool m_Visiting; // on the way to seat m_Seat
        int m_Seat;
        Vector3 m_Approach;

        internal bool Fleeing => m_Break.Value == Flee;
        internal bool OnBench => m_Break.Value <= Bench;
        internal bool HasCup => m_Break.Value == Coffee || OnBench;
        internal CitizenNpc Partner => m_Break.Value >= 0 ? Find(m_Break.Value) : null;
        internal Seating.Seat Seat => Seating.All.Count > Bench - m_Break.Value && OnBench ? Seating.All[Bench - m_Break.Value] : default;
        /// <summary>Whoever sits next to them, or null.</summary>
        internal CitizenNpc BenchNeighbour
        {
            get
            {
                if (!OnBench) return null;
                int beside = Bench - ((Bench - m_Break.Value) ^ 1);
                foreach (var other in s_All)
                    if (other && other.m_Break.Value == beside) return other;
                return null;
            }
        }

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

        // Somebody on their way to work has a minute too, unless they're nearly at the door.
        bool FreeToChat => IsSpawned && !m_Marching && !Snitching && !m_Visiting && !ServerInQueue
            && (m_Trip == Trip.None || m_Trip == Trip.Walking && m_Agent.hasPath && m_Agent.remainingDistance > 5)
            && m_Break.Value == Walking && Time.time >= m_NextChat && m_Agent.isOnNavMesh && !m_Agent.isStopped;

        void ChatWith(CitizenNpc other,float seconds)
        {
            CancelDoorTrip();
            m_Agent.ResetPath();
            m_Break.Value = other.CitizenIndex;
            m_WaitUntil = Time.time + seconds;
            m_NextChat = Time.time + seconds + Random.Range(18f,35f);
        }

        /// <summary>Host: stop and gossip, for as long as they have something to say.</summary>
        internal static void ServerChat(CitizenNpc a,CitizenNpc b)
        {
            var sales = SalesDirector.Instance;
            float seconds = sales ? sales.ServerStartGossip(a,b) : 6;
            a.ChatWith(b,seconds);
            b.ChatWith(a,seconds);
        }

        /// <summary>Host: still in the same chat, or side by side on a bench.</summary>
        internal bool ServerChattingWith(CitizenNpc other) => other && (Partner == other || BenchNeighbour == other);

        /// <summary>Host: out in the open and not up to anything serious, so they can say something in passing.</summary>
        internal bool ServerCanTalk => IsSpawned && !m_Marching && !AtDoor && !Filming && !Snitching && !Fleeing;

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
                    ServerLeaveQueue();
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
                if ((transform.position-m_Approach).sqrMagnitude < .36f && (!ModularNpc.Raining || Seating.All[m_Seat].Indoors))
                {
                    m_Agent.ResetPath();
                    m_Break.Value = Bench - m_Seat;
                    m_DutyDone = true;
                    m_WaitUntil = Time.time + Random.Range(34f,55f);
                    return true;
                }
            }
            if (OnBench && ModularNpc.Raining && !Seat.Indoors) EndBreak();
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
                ServerChat(this,other);
                return true;
            }
            return false;
        }
    }
}
