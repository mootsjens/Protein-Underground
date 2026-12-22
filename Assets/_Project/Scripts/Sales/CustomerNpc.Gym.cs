using System.Collections.Generic;
using ProteinUnderground.Gains;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// A member's daily workout at one of the crew's gyms. They walk to the street door on the NavMesh. The gyms have no baked
    /// interior, so the host then switches the agent off and walks them along the aisle, which furniture can't block.
    /// The lift itself is the player's own animation (<see cref="Player.CharacterModel"/>), sampled on every peer from the start time.
    /// </summary>
    public partial class CustomerNpc
    {
        const float k_GymSpeed = 1.7f;
        const float k_GymTripSeconds = 240f; // from the far end of Crown Park
        const float k_GymRetrySeconds = 120f;

        readonly NetworkVariable<int> m_GymClub = new();
        readonly NetworkVariable<Exercise> m_Lift = new();
        readonly NetworkVariable<double> m_SetStarted = new();

        // Host only.
        readonly List<Vector3> m_GymPath = new();
        readonly List<Exercise> m_SetsDone = new();
        Exercise m_Claim;
        bool m_LeavingGym, m_HurryOut;
        float m_GymTripStarted = -1, m_GymRetryAt, m_WaitingSince, m_NextGymCheck;

        /// <summary>The club they're inside right now, or 0.</summary>
        internal int GymClub => IsSpawned ? m_GymClub.Value : 0;
        internal bool Lifting => GymClub != 0 && m_Lift.Value != Exercise.Rest;
        internal float SetProgress => Lifting
            ? Mathf.Clamp01((float)(NetworkManager.ServerTime.Time - m_SetStarted.Value) / GymRules.SetSeconds) : 0;

        /// <summary>The bench or rack they're training on, on every peer.</summary>
        internal YardGym LiftStation
        {
            get
            {
                if (!Lifting) return null;
                var desk = MembershipDesk.Find(m_GymClub.Value);
                return desk ? desk.Station(m_Lift.Value) : null;
            }
        }

        /// <summary>Host, each think when nothing more important is on: off to the gym? True while they're on the way.</summary>
        bool ServerGymTrip(SalesDirector director, double now)
        {
            if (Time.time < m_GymRetryAt || !director.ServerWantsWorkout(m_CustomerIndex, now, out var desk))
            {
                m_GymTripStarted = -1;
                return false;
            }
            if (m_GymTripStarted < 0) m_GymTripStarted = Time.time;
            else if (Time.time - m_GymTripStarted > k_GymTripSeconds)
            {
                // Something is in the way. Go home and try again later.
                m_GymTripStarted = -1;
                m_GymRetryAt = Time.time + k_GymRetrySeconds;
                return false;
            }
            var door = desk.World(GymRules.Street(desk.MainDepth));
            if (FlatDistance(transform.position, door) > 1.3f)
            {
                m_Agent.speed = k_WalkSpeed;
                SetDestination(door);
                return true;
            }
            m_GymTripStarted = -1;
            m_Agent.ResetPath();
            m_Agent.enabled = false;
            m_GymClub.Value = desk.Club;
            m_SetsDone.Clear();
            m_LeavingGym = m_HurryOut = false;
            m_WaitingSince = Time.time;
            m_GymPath.Clear();
            m_GymPath.Add(GymRules.Street(desk.MainDepth));
            m_GymPath.Add(GymRules.Corner);
            ServerNextStop(desk, GymRules.Corner);
            return true;
        }

        /// <summary>Host, every frame while they're inside.</summary>
        void ServerGymFrame()
        {
            var desk = MembershipDesk.Find(m_GymClub.Value);
            var director = SalesDirector.Instance;
            var state = Economy.GameState.Instance;
            if (!desk || !director || !state)
            {
                ServerSnapOutOfGym();
                return;
            }
            if (Time.time >= m_NextGymCheck)
            {
                m_NextGymCheck = Time.time + k_ThinkSeconds;
                if (!m_HurryOut && director.ServerMustLeaveGym(m_CustomerIndex, m_GymClub.Value, state.Now))
                {
                    m_HurryOut = true;
                    if (!m_LeavingGym) ServerLeaveGym(desk);
                }
            }
            if (Lifting)
            {
                if (SetProgress < 1) return;
                m_SetsDone.Add(m_Lift.Value);
                m_Lift.Value = Exercise.Rest;
                m_Claim = Exercise.Rest;
                m_WaitingSince = Time.time;
                director.ServerFinishedSet(m_CustomerIndex, state.Now);
                if (m_SetsDone.Count >= GymRules.SetsPerVisit) ServerLeaveGym(desk);
                else ServerNextStop(desk, desk.Local(transform.position));
                return;
            }
            if (m_GymPath.Count > 0)
            {
                WalkGymPath(desk);
                return;
            }
            if (m_LeavingGym)
            {
                ServerSnapOutOfGym();
                return;
            }
            if (m_Claim != Exercise.Rest)
            {
                var station = desk.Station(m_Claim);
                if (station && !station.Occupied)
                {
                    transform.rotation = station.transform.rotation;
                    m_SetStarted.Value = NetworkManager.ServerTime.Time;
                    m_Lift.Value = m_Claim;
                    return;
                }
                // A player got there first.
                ServerNextStop(desk, desk.Local(transform.position));
                return;
            }
            // Warm up until something comes free.
            if (Time.time - m_WaitingSince > GymRules.WaitSeconds)
            {
                ServerLeaveGym(desk);
                return;
            }
            if (NetworkManager.ServerTime.Time < m_StretchUntil.Value - .5) return;
            if (ServerClaim(desk)) m_GymPath.AddRange(GymRules.Route(desk.Local(transform.position), GymRules.Stand(m_Claim)));
            else m_StretchUntil.Value = NetworkManager.ServerTime.Time + 2;
        }

        void ServerNextStop(MembershipDesk desk, Vector3 from)
        {
            var to = ServerClaim(desk) ? GymRules.Stand(m_Claim) : GymRules.WaitingSpot(m_CustomerIndex);
            m_GymPath.AddRange(GymRules.Route(from, to));
        }

        /// <summary>Takes a free station they haven't used today, if there is one.</summary>
        bool ServerClaim(MembershipDesk desk)
        {
            m_Claim = Exercise.Rest;
            bool curlsFirst = m_CustomerIndex % 2 == 1;
            for (int i = 0; i < 2; i++)
            {
                var exercise = (i == 1) != curlsFirst ? Exercise.DumbbellCurl : Exercise.BenchPress;
                var station = desk.Station(exercise);
                if (!station || station.Occupied || m_SetsDone.Contains(exercise)) continue;
                bool taken = false;
                foreach (var other in All)
                    if (other && other != this && other.GymClub == desk.Club && other.m_Claim == exercise) taken = true;
                if (taken) continue;
                m_Claim = exercise;
                return true;
            }
            return false;
        }

        void ServerLeaveGym(MembershipDesk desk)
        {
            var from = desk.Local(transform.position);
            m_LeavingGym = true;
            m_Claim = Exercise.Rest;
            m_Lift.Value = Exercise.Rest;
            m_StretchUntil.Value = 0;
            m_GymPath.Clear();
            // Already in the aisle: straight to the door.
            if (from.z < GymRules.Corner.z + .1f) m_GymPath.AddRange(GymRules.Route(from, GymRules.Corner));
            m_GymPath.Add(GymRules.Street(desk.MainDepth));
        }

        void WalkGymPath(MembershipDesk desk)
        {
            float left = (m_HurryOut ? k_WalkSpeed : k_GymSpeed) * Time.deltaTime;
            var position = transform.position;
            while (left > 0 && m_GymPath.Count > 0)
            {
                var target = desk.World(m_GymPath[0]);
                var step = target - position;
                float distance = step.magnitude;
                step.y = 0;
                if (step.sqrMagnitude > .0001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(step), 540 * Time.deltaTime);
                position = Vector3.MoveTowards(position, target, left);
                left -= distance;
                if (left >= 0) m_GymPath.RemoveAt(0);
            }
            transform.position = position;
        }

        /// <summary>Host: back on the pavement, with the NavMesh in charge again.</summary>
        void ServerSnapOutOfGym()
        {
            var desk = MembershipDesk.Find(m_GymClub.Value);
            var target = desk ? desk.World(GymRules.Street(desk.MainDepth))
                : Hangout;
            ResetGym();
            if (NavMesh.SamplePosition(target, out var hit, 4f, NavMesh.AllAreas)) transform.position = target = hit.position;
            m_Agent.enabled = true;
            m_Agent.Warp(target);
        }

        void ResetGym()
        {
            m_GymPath.Clear();
            m_SetsDone.Clear();
            m_Claim = Exercise.Rest;
            m_LeavingGym = m_HurryOut = false;
            m_GymTripStarted = -1;
            m_GymRetryAt = Time.time + 20;
            m_Lift.Value = Exercise.Rest;
            m_GymClub.Value = 0;
        }
    }
}
