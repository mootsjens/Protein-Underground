using System.Collections.Generic;
using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>A citizen who photographs the crew at something illegal and takes the picture to a snitch box (see <see cref="SalesDirector"/>.Snitch).</summary>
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
        readonly NetworkVariable<ulong> m_FilmTarget = new(); // see SnitchShot.Synced
        readonly SnitchShot m_Shot = new();
        string m_TagText;
        Color m_TagColour;

        /// <summary>Holding a phone up at a player. Synced, so players can see it coming.</summary>
        public bool Filming => m_FilmTarget.Value != 0;
        internal Transform FilmSubject => SnitchShot.Subject(this, m_FilmTarget.Value);

        /// <summary>On the way to a snitch box with a photo. Synced, so players can see and stop them.</summary>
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

        /// <summary>Host: free to take a picture right now.</summary>
        internal bool ServerFreeToFilm => IsServer && IsSpawned && !m_Marching && !AtDoor && !Snitching && !Filming && !Fleeing && m_Agent.isOnNavMesh;

        /// <summary>Host, development builds: put them on the pavement here. False while they're busy or there's no pavement.</summary>
        internal bool ServerDebugBring(Vector3 spot, Vector3 lookAt)
        {
            if (!ServerFreeToFilm || !UnityEngine.AI.NavMesh.SamplePosition(spot, out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas) || !m_Agent.Warp(hit.position))
                return false;
            ServerPause(lookAt, 6f);
            return true;
        }

        /// <summary>Host: stop and raise a phone at a player. False if they're not free to.</summary>
        internal bool ServerStartPhoto(PlayerHeat target, PhotoUse use, float heat)
        {
            if (!ServerFreeToFilm || target == null)
                return false;
            CancelDoorTrip();
            EndBreak();
            m_Agent.ResetPath();
            m_Shot.Start(target, use, heat);
            m_FilmTarget.Value = SnitchShot.Synced(target);
            SalesDirector.Instance?.ServerTellFilmed(target, OfferName);
            return true;
        }

        /// <summary>Host: put the phone away without a picture.</summary>
        internal void ServerEndPhoto()
        {
            m_Shot.End();
            if (m_FilmTarget.Value != 0)
                m_FilmTarget.Value = 0;
        }

        /// <summary>Host, each think: holding the phone up. True while that is going on.</summary>
        bool ServerPhotoTick()
        {
            if (!m_Shot.Active)
                return false;
            var sales = SalesDirector.Instance;
            var step = sales != null ? m_Shot.Tick(transform.position + Vector3.up * 1.5f, sales.Snitch) : AimStep.Missed;
            if (step == AimStep.Aiming)
            {
                SnitchWalk.Face(transform, m_Shot.Target.transform.position);
                return true;
            }
            ServerEndPhoto();
            m_WaitUntil = Time.time + 1f;
            sales?.ServerPhotoDone(this, m_Shot, step, false);
            return true;
        }

        /// <summary>Host: set off for a box with a photo of a player. False if they can't get there.</summary>
        public bool ServerStartSnitch(int box, Vector3 spot, SnitchPhoto photo)
        {
            if (!IsServer || AtDoor || Snitching || !m_Agent.isOnNavMesh)
                return false;
            CancelDoorTrip();
            if (!m_SnitchWalk.Start(m_Agent, box, spot, photo))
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

        /// <summary>Host, each think: walking to the box, and posting the photo there. True while that is going on.</summary>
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

        /// <summary>Local: the name tag says when they're taking or carrying a photo.</summary>
        void ShowSnitchTag()
        {
            var plain = m_TagText == null;
            var alert = IsSpawned && (Filming || Snitching);
            if (m_NameTag == null || plain && !alert)
                return;
            var name = Profile?.DisplayName ?? "Citizen";
            var text = alert && AlwaysSnitches
                ? $"{name}\n\"{SnitchRules.Outrage(m_CitizenIndex, Filming)}\""
                : SnitchWalk.Tag(name, alert && Filming, alert && Snitching);
            if (text == m_TagText)
                return;
            if (plain)
                m_TagColour = m_NameTag.color;
            m_NameTag.text = text;
            m_NameTag.color = alert ? SnitchWalk.TagColour : m_TagColour;
            m_TagText = alert ? text : null;
        }
    }
}
