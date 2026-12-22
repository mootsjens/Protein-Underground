using System.Collections.Generic;
using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// A customer who dislikes the crew and sees something illegal (not their own deal) takes a photo and walks it to a snitch box, like a citizen does
    /// (see <see cref="SnitchWalk"/>). Orders, meetings, runner jobs and rages come first: any of them ends it.
    /// </summary>
    public partial class CustomerNpc : ISnitch
    {
        readonly NetworkVariable<bool> m_Snitching = new();
        readonly SnitchWalk m_SnitchWalk = new();

        /// <summary>Every customer in the loaded scenes.</summary>
        public static IEnumerable<CustomerNpc> All => s_ByCustomer.Values;

        readonly NetworkVariable<ulong> m_FilmTarget = new(); // see SnitchShot.Synced
        readonly SnitchShot m_Shot = new();

        /// <summary>Holding a phone up at a player. Synced, so players can see it coming.</summary>
        public bool Filming => m_FilmTarget.Value != 0;
        internal Transform FilmSubject => SnitchShot.Subject(this, m_FilmTarget.Value);

        /// <summary>On the way to a snitch box with a photo. Synced, so players can see and stop them.</summary>
        public bool Snitching => m_Snitching.Value;
        int ISnitch.SnitchBuyerKey => m_CustomerIndex;

        /// <summary>Host: free to take a picture and go and post it: out in the street, not raging, not a runner, no meeting or delivery on, not at the gym.</summary>
        internal bool ServerFreeToSnitch =>
            IsServer && IsSpawned && !Snitching && !Filming && GymClub == 0 && !m_Raging.Value && !m_AtMeeting.Value && m_MeetingOrderId.Value == 0
            && !InsideHome && !Answering && !Runners.RunnerDirector.IsEmployed(m_CustomerIndex) && m_Agent.isOnNavMesh;

        /// <summary>Host: stop and raise a phone at a player. False if they're not free to.</summary>
        internal bool ServerStartPhoto(PlayerHeat target, PhotoUse use, float heat)
        {
            if (!ServerFreeToSnitch || target == null)
                return false;
            if (m_Agent.hasPath)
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

        /// <summary>Host, each think when nothing more important is on: holding the phone up. True while that is going on.</summary>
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
            m_NextIdleMove = Time.time + 1f;
            sales?.ServerPhotoDone(this, m_Shot, step, true);
            return true;
        }

        /// <summary>Host: set off for a box with a photo of a player. False if they're busy or can't get there.</summary>
        public bool ServerStartSnitch(int box, Vector3 spot, SnitchPhoto photo)
        {
            var director = SalesDirector.Instance;
            var state = Economy.GameState.Instance;
            if (!ServerFreeToSnitch || director == null || state == null
                || director.TryGetMeetingOrder(m_CustomerIndex, state.Now, out _)
                || !m_SnitchWalk.Start(m_Agent, box, spot, photo))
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
            SnitchWalk.Face(transform, player);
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
            if (m_Shot.Active || Filming)
                ServerEndPhoto();
            if (m_SnitchWalk.Active || m_Snitching.Value)
                ServerEndSnitch();
        }
    }
}
