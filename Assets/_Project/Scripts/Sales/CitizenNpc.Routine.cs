using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Host: citizens live by <see cref="CitizenRoutine"/>. They commute to the same workplace every day and step out for air now and
    /// then, queue outside the co-op or at the ration depot, eat lunch on a bench or at Dot's, stroll, and are home for the evening. Photos, snitching, players who
    /// stop them, rain and curfew all come first; afterwards they pick up whatever the hour says.
    /// </summary>
    public partial class CitizenNpc
    {
        const float k_CommuteSpeed = 1.7f;
        const float k_ServeSeconds = 7f;
        const float k_QueueGap = 1.05f;
        const int k_QueueLength = 5;
        const int k_Coop = 0, k_Depot = 1;
        const int k_DepotLength = 6;
        const float k_StampSeconds = 16f; // the clerk is in no hurry
        const float k_LunchWalk = 110f; // from the far ends of Main Street to Willow Green
        const float k_GrocerySeconds = 75f;

        // Host: who is in line at the co-op and at the ration depot, front first.
        static readonly List<CitizenNpc>[] s_Lines = { new(), new() };
        static Transform s_Coop;

        /// <summary>Been to the co-op or the depot: carrying the shopping home. Synced for the bag in their hand.</summary>
        readonly NetworkVariable<bool> m_Groceries = new();

        ModularNpc m_Voice;
        Duty m_Duty = (Duty)255;
        bool m_DutyDone;    // shopped or had lunch: the rest of that block is free time
        float m_NextTry;    // the benches were full, or the line was too long
        float m_GroceriesUntil;
        float m_ServedAt;
        int m_Work = -1;

        /// <summary>The body that says things in this citizen's name.</summary>
        internal ModularNpc Voice => m_Voice || TryGetComponent(out m_Voice) ? m_Voice : null;
        internal bool HasGroceries => m_Groceries.Value;
        /// <summary>Host: standing in line at the co-op or the depot.</summary>
        internal bool ServerInQueue => LineOf(this) >= 0;
        /// <summary>Host: what the hour says they should be doing.</summary>
        internal Duty ServerDuty => m_Duty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetQueue()
        {
            foreach (var line in s_Lines)
                line.Clear();
            s_Coop = null;
        }

        static double HourNow => GameState.Instance != null && GameState.Instance.IsSpawned ? DayRules.HourOfDay(GameState.Instance.Now) : 12.0;

        /// <summary>Host: a workplace in their own part of town that they can walk to, always the same one.</summary>
        void ServerFindWork()
        {
            m_Work = -1;
            if (m_Home < 0)
                return;
            var entrances = Entrances();
            var home = entrances[m_Home].Street;
            var area = TownAreas.At(home);
            var choices = new List<int>();
            for (var i = 0; i < entrances.Count; i++)
            {
                var away = (entrances[i].Street - home).magnitude;
                if (!entrances[i].Home && away > 8f && away < 70f && TownAreas.At(entrances[i].Street) == area)
                    choices.Add(i);
            }
            var path = new NavMeshPath();
            for (var i = 0; i < Mathf.Min(6, choices.Count); i++)
            {
                var door = choices[(m_CitizenIndex * 53 + 7 + i) % choices.Count];
                if (!NavMesh.CalculatePath(home, entrances[door].Street, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    continue;
                m_Work = door;
                return;
            }
        }

        /// <summary>Host, each think: notice that the next part of the day has started. Drops an aimless stroll, nothing else.</summary>
        void ServerWatchClock()
        {
            if (m_Groceries.Value && (Time.time >= m_GroceriesUntil || Curfew))
                m_Groceries.Value = false;
            var duty = CitizenRoutine.At(m_CitizenIndex, AlwaysSnitches, HourNow);
            if (duty == m_Duty)
                return;
            m_Duty = duty;
            m_DutyDone = false;
            m_NextTry = 0f;
            CancelDoorTrip(); // walking to work when it's lunchtime already
            if (m_Trip != Trip.None || m_Visiting || m_Break.Value != Walking || ServerInQueue || Time.time < m_WaitUntil || m_Agent.isStopped)
                return;
            m_Agent.ResetPath();
            m_WaitUntil = 0.01f; // no pause first
        }

        /// <summary>Host: start on what the hour says. False when they're free to wander.</summary>
        bool ServerFollowRoutine()
        {
            switch (m_Duty)
            {
                case Duty.Home:
                    return WalkToDoor(m_Home);
                case Duty.Work:
                    return WalkToDoor(m_Work);
                case Duty.Shop:
                    // Half the town swears by the co-op, the other half by the depot.
                    var first = m_CitizenIndex % 2 == 0 ? k_Coop : k_Depot;
                    return !m_DutyDone && Time.time >= m_NextTry && (ServerJoinQueue(first) || ServerJoinQueue(1 - first));
                case Duty.Stroll:
                    // Nothing on: there's always company in the ration line.
                    return Time.time >= m_NextTry && s_Lines[k_Depot].Count < 3 && Random.value < .35f && ServerJoinQueue(k_Depot);
                case Duty.Lunch:
                    return !m_DutyDone && Time.time >= m_NextTry && ServerGoToLunch();
                default:
                    return false;
            }
        }

        /// <summary>How long they stay behind a door, in seconds.</summary>
        float ServerIndoorsFor() =>
            m_Door == m_Home ? m_Duty == Duty.Home ? Random.Range(20f, 40f) : Random.Range(25f, 50f)
            : m_Door == m_Work && m_Duty == Duty.Work ? Random.Range(50f, 95f)
            : Random.Range(10f, 30f);

        /// <summary>The timetable moved on while they were at work or at home.</summary>
        bool ServerDutyOver => !Curfew && (m_Door == m_Home && m_Duty == Duty.Home || m_Door == m_Work && m_Duty == Duty.Work)
            && CitizenRoutine.At(m_CitizenIndex, AlwaysSnitches, HourNow) != m_Duty;

        /// <summary>Nobody leaves the house while the timetable says they're at home.</summary>
        bool ServerStaysIn => m_Door == m_Home && (Curfew || !m_Answering && CitizenRoutine.At(m_CitizenIndex, AlwaysSnitches, HourNow) == Duty.Home);

        /// <summary>Stepped out for some air: a coffee by the door, long enough to be offered something.</summary>
        bool ServerCoffeeBreak()
        {
            if (m_Duty != Duty.Work || Raining || CitizenRoutine.At(m_CitizenIndex, AlwaysSnitches, HourNow) != Duty.Work)
                return false;
            m_WaitUntil = Time.time + Random.Range(14f, 24f);
            m_Break.Value = Coffee;
            return true;
        }

        static bool Raining => ModularNpc.Raining;

        // ---------------------------------------------------------------- lunch

        bool ServerGoToLunch()
        {
            m_NextTry = Time.time + 12f;
            var seats = Seating.All;
            var area = TownAreas.At(transform.position);
            var best = -1;
            var bestScore = k_LunchWalk;
            for (var i = 0; i < seats.Count; i++)
            {
                if (TownAreas.At(seats[i].Approach) != area || Raining && !seats[i].Indoors || SeatTaken(i))
                    continue;
                // Beside somebody is nicer than alone: there's gossip.
                var score = Vector3.Distance(transform.position, seats[i].Approach) - (SeatTaken(i ^ 1) ? 25f : 0f);
                if (score >= bestScore)
                    continue;
                bestScore = score;
                best = i;
            }
            var path = new NavMeshPath();
            if (best < 0 || !NavMesh.SamplePosition(seats[best].Approach, out var hit, .65f, NavMesh.AllAreas)
                || !m_Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete || !m_Agent.SetPath(path))
                return false;
            m_Agent.speed = k_CommuteSpeed;
            m_Approach = hit.position;
            m_Seat = best;
            m_Visiting = true;
            m_WaitUntil = 0f;
            return true;
        }

        bool SeatTaken(int seat)
        {
            foreach (var other in s_All)
                if (other && other != this && (other.m_Visiting && other.m_Seat == seat || other.m_Break.Value == Bench - seat))
                    return true;
            return false;
        }

        // ---------------------------------------------------------------- the queues

        static int LineOf(CitizenNpc citizen)
        {
            for (var i = 0; i < s_Lines.Length; i++)
                if (s_Lines[i].Contains(citizen))
                    return i;
            return -1;
        }

        /// <summary>Host: people in line at the depot, those on their way included.</summary>
        internal static int ServerDepotLineLength => s_Lines[k_Depot].Count;

        /// <summary>Host: whoever stands nearest in the depot's line and would tell you something, or null. Believers wouldn't.</summary>
        internal static CitizenNpc ServerInDepotLine(Vector3 near)
        {
            CitizenNpc best = null;
            var bestDistance = 36f;
            foreach (var citizen in s_Lines[k_Depot])
            {
                if (!citizen || citizen.AlwaysSnitches || !citizen.ServerCanTalk || !citizen.Voice)
                    continue;
                var distance = (citizen.transform.position - near).sqrMagnitude;
                if (distance >= bestDistance)
                    continue;
                bestDistance = distance;
                best = citizen;
            }
            return best;
        }

        // The co-op's line runs along the shop front, clear of the entrance. The depot's is indoors, up to window one.
        static bool QueuePlace(int line, int place, out Vector3 at, out Vector3 ahead)
        {
            at = ahead = default;
            Vector3 spot;
            if (line == k_Depot)
            {
                var depot = ModularBuilding.Find(ModularBuilding.Site.RationDepot);
                if (!depot)
                    return false;
                spot = depot.RationLinePlace(place);
                ahead = depot.RationLinePlace(place - 1);
            }
            else
            {
                if (!s_Coop)
                {
                    var market = FindAnyObjectByType<GreenLeafMarket>();
                    if (!market)
                        return false;
                    s_Coop = market.transform;
                }
                spot = s_Coop.TransformPoint(new Vector3(1.75f + place * k_QueueGap, 0f, 1.25f));
                ahead = s_Coop.TransformPoint(place == 0 ? new Vector3(0f, 0f, -.5f) : new Vector3(1.75f + (place - 1) * k_QueueGap, 0f, 1.25f));
            }
            if (!NavMesh.SamplePosition(spot, out var hit, 1f, NavMesh.AllAreas))
                return false;
            at = hit.position;
            return true;
        }

        /// <summary>Nobody queues in the rain, unless there's a roof. The depot keeps office hours.</summary>
        static bool QueueOpen(int line) => line == k_Depot ? GossipRules.IsOpen(HourNow) : !Raining;

        bool ServerJoinQueue(int line)
        {
            m_NextTry = Time.time + 15f;
            if (!QueueOpen(line))
                return false;
            var queue = s_Lines[line];
            queue.RemoveAll(c => !c || !c.IsSpawned);
            var path = new NavMeshPath();
            if (queue.Count >= (line == k_Depot ? k_DepotLength : k_QueueLength) || TownAreas.At(transform.position) != TownArea.Burrows
                || !QueuePlace(line, queue.Count, out var at, out _) || !m_Agent.CalculatePath(at, path)
                || path.status != NavMeshPathStatus.PathComplete || !m_Agent.SetPath(path))
                return false;
            m_Agent.speed = k_CommuteSpeed;
            m_WaitUntil = 0f;
            m_ServedAt = 0f;
            queue.Add(this);
            return true;
        }

        void ServerLeaveQueue()
        {
            var line = LineOf(this);
            if (line < 0)
                return;
            s_Lines[line].Remove(this);
            m_WaitUntil = 0f;
        }

        /// <summary>Host, each think: shuffle forward, face the door or the window, and leave with a bag of kale.</summary>
        bool ServerQueueTick()
        {
            var line = LineOf(this);
            if (line < 0)
                return false;
            var queue = s_Lines[line];
            var place = queue.IndexOf(this);
            if (!QueueOpen(line) || !QueuePlace(line, place, out var at, out var ahead))
            {
                ServerLeaveQueue();
                return false;
            }
            if (Time.time < m_WaitUntil)
                return true; // talking to a player
            // Whoever is still on the way doesn't hold up the people behind them.
            var away = Flat(at - transform.position);
            if (away > 6f && place < queue.Count - 1 && Flat(at - queue[place + 1].transform.position) < away)
            {
                (queue[place], queue[place + 1]) = (queue[place + 1], this);
                return true;
            }
            if (away > .5f)
            {
                m_ServedAt = 0f;
                if (!m_Agent.pathPending && (!m_Agent.hasPath || Flat(m_Agent.destination - at) > .3f))
                    m_Agent.SetDestination(at);
                return true;
            }
            if (m_Agent.hasPath)
                m_Agent.ResetPath();
            SnitchWalk.Face(transform, ahead);
            if (place > 0)
                return true;
            if (m_ServedAt == 0f)
                m_ServedAt = Time.time + (line == k_Depot ? k_StampSeconds : k_ServeSeconds);
            if (Time.time < m_ServedAt)
                return true;
            queue.RemoveAt(0);
            m_DutyDone = true;
            m_NextTry = Time.time + 120f; // once is enough for a while
            m_Groceries.Value = true;
            m_GroceriesUntil = Time.time + k_GrocerySeconds;
            m_WaitUntil = 0.01f;
            return true;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
