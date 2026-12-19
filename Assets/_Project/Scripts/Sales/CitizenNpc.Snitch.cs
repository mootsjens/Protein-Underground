using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>A citizen with a tip about the crew, on the way to a snitch box (see <see cref="SalesDirector"/>.Snitch).</summary>
    public partial class CitizenNpc
    {
        static readonly List<CitizenNpc> s_All = new();

        /// <summary>Every citizen in the loaded scenes.</summary>
        public static IReadOnlyList<CitizenNpc> All => s_All;

        public static CitizenNpc Find(int citizenIndex)
        {
            foreach (var citizen in s_All)
            {
                if (citizen != null && citizen.m_CitizenIndex == citizenIndex)
                    return citizen;
            }
            return null;
        }

        readonly NetworkVariable<bool> m_Snitching = new();
        readonly SnitchWalk m_SnitchWalk = new();
        bool m_TagSnitching;
        Color m_TagColour;

        /// <summary>On the way to a snitch box with a tip. Synced, so players can see and stop them.</summary>
        public bool Snitching => m_Snitching.Value;
        int ISnitch.SnitchBuyerKey => BuyerGrowth.CitizenKey(m_CitizenIndex);

        void OnEnable() => s_All.Add(this);
        void OnDisable() => s_All.Remove(this);

        /// <summary>Host: their front door, once the host has given them a home.</summary>
        internal bool ServerHomeDoor(out Vector3 door, out Vector3 outward)
        {
            door = outward = default;
            if (!IsServer || m_Home < 0)
                return false;
            var entrance = Entrances()[m_Home];
            door = entrance.Inside;
            var o = entrance.Street - entrance.Inside;
            o.y = 0f;
            outward = o.sqrMagnitude > 0.001f ? o.normalized : Vector3.forward;
            return true;
        }

        /// <summary>Host: inside their own home right now.</summary>
        internal bool ServerAtHome => IsServer && Indoors && m_Door == m_Home && m_Home >= 0;

        /// <summary>Host: set off for a box with a tip about a player. False if they can't get there.</summary>
        internal bool ServerStartSnitch(int box, Vector3 spot, string about)
        {
            if (!IsServer || AtDoor || Snitching || !m_Agent.isOnNavMesh)
                return false;
            CancelDoorTrip();
            if (!m_SnitchWalk.Start(m_Agent, box, spot, about))
                return false;
            m_WaitUntil = 0f;
            m_Agent.speed = m_WalkSpeed * SnitchWalk.SpeedUp;
            m_Snitching.Value = true;
            return true;
        }

        /// <summary>Host: a player talked them out of it. They stop and glare for a moment.</summary>
        public void ServerStopSnitch(Vector3 player)
        {
            EndSnitch();
            ServerPause(player, 4f);
        }

        void EndSnitch()
        {
            m_SnitchWalk.End();
            m_Agent.speed = m_WalkSpeed;
            if (m_Snitching.Value)
                m_Snitching.Value = false;
        }

        /// <summary>Host, each think: walking to the box, and posting the tip there. True while that is going on.</summary>
        bool ServerSnitchTick()
        {
            if (!m_SnitchWalk.Active)
                return false;
            if (Curfew)
            {
                EndSnitch(); // the box is gone, or it's curfew: home instead
                return false;
            }
            if (Time.time < m_WaitUntil || m_Agent.pathPending)
                return true; // someone stopped them for a chat: they carry on afterwards
            var step = m_SnitchWalk.Tick(m_Agent, transform, false);
            if (step == SnitchWalk.Step.Walking)
                return true;
            EndSnitch();
            if (step == SnitchWalk.Step.GaveUp)
                return false;
            m_WaitUntil = Time.time + 2.5f; // stand at the box a moment, looking pleased with themselves
            return true;
        }

        /// <summary>Local: the name tag says when they're carrying a tip.</summary>
        void ShowSnitchTag()
        {
            if (m_NameTag == null || m_TagSnitching == Snitching)
                return;
            if (Snitching)
                m_TagColour = m_NameTag.color;
            m_TagSnitching = Snitching;
            var name = Profile?.DisplayName ?? "Citizen";
            m_NameTag.text = SnitchWalk.Tag(name, Snitching);
            m_NameTag.color = Snitching ? SnitchWalk.TagColour : m_TagColour;
        }
    }
}
