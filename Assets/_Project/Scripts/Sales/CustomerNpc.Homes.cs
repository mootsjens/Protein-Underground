using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    public partial class CustomerNpc
    {
        readonly NetworkVariable<bool> m_InsideHome = new();
        readonly NetworkVariable<bool> m_Answering = new();
        readonly List<GameObject> m_HiddenParts = new();
        float m_OpenAt;
        int m_VisitId;

        internal bool InsideHome => m_InsideHome.Value;
        internal bool Answering => m_Answering.Value;

        void ShowAtDoor(bool wasInside, bool inside)
        {
            if (inside)
            {
                foreach (Transform part in transform)
                {
                    if (!part.gameObject.activeSelf) continue;
                    m_HiddenParts.Add(part.gameObject);
                    part.gameObject.SetActive(false);
                }
            }
            else if (wasInside)
            {
                foreach (var part in m_HiddenParts) if (part) part.SetActive(true);
                m_HiddenParts.Clear();
            }
            if (TryGetComponent<Collider>(out var body)) body.enabled = !inside;
        }

        internal void ServerRing(Order order)
        {
            var director = SalesDirector.Instance;
            var now = GameState.Instance.Now;
            if (!IsServer || !IsSpawned || m_Marching || Answering || IsAtMeetingFor(order.Id) || IsRaging
                || now < order.WindowStart || !SalesRules.CustomerShouldBeAtMeeting(order, now, director.Settings)
                || Runners.RunnerDirector.IsEmployed(CustomerIndex) || !director.DeliveryHome(order, out var home)) return;
            if (GymClub != 0) ServerSnapOutOfGym(); // nobody sees them leave: the player is at their front door
            VisitHome(order, home, now);
            m_Answering.Value = true;
            m_OpenAt = Time.time + 1.4f;
            ChimeRpc(home.transform.position);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ChimeRpc(Vector3 door) => GameAudio.Instance?.PlayAt(SoundId.Doorbell, door);

        void VisitHome(Order order, HomeBell home, double now)
        {
            if (m_VisitId != order.Id)
            {
                LeaveMeeting();
                m_VisitId = order.Id;
                m_MeetingOrderId.Value = order.Id;
            }
            if (IsAtMeetingFor(order.Id)) return;
            var step = home.Step;
            if (!Answering && !InsideHome)
            {
                // Walk home during the lead time. A late acceptance must still be answerable.
                if (now < order.WindowStart && FlatDistance(transform.position, step) > .65f)
                {
                    m_Agent.speed = k_WalkSpeed;
                    SetDestination(step);
                    return;
                }
                m_Agent.ResetPath();
                m_InsideHome.Value = true;
                if (NavMesh.SamplePosition(step - home.transform.forward * .6f, out var hit, 1.2f, NavMesh.AllAreas))
                    m_Agent.Warp(hit.position);
                transform.rotation = home.transform.rotation;
            }
            if (!Answering || Time.time < m_OpenAt) return;
            if (InsideHome)
            {
                m_InsideHome.Value = false;
                m_Agent.speed = 1.2f;
                SetDestination(step);
                return;
            }
            if (FlatDistance(transform.position, step) > .25f && Time.time < m_OpenAt + 1f) return;
            m_Agent.ResetPath();
            transform.rotation = home.transform.rotation;
            m_Answering.Value = false;
            m_AtMeeting.Value = true;
        }

        void EndVisit()
        {
            if (m_VisitId == 0) return;
            m_VisitId = 0;
            m_InsideHome.Value = false;
            m_Answering.Value = false;
        }
    }
}
