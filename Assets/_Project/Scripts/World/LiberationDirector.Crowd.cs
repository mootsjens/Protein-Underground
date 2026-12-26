using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    /// <summary>Somebody from town who drops everything for the march. The host moves them; everybody else sees the synced result.</summary>
    internal interface IMarcher
    {
        NavMeshAgent MarchAgent { get; }
        /// <summary>A true believer in the Ministry: comes out last, to see what the noise is.</summary>
        bool ComesLast { get; }
        /// <summary>Host: stop whatever they were doing, and don't start anything else.</summary>
        void ServerBeginMarch();
        /// <summary>Host: indoors and out of sight, or not.</summary>
        void ServerHide(bool hidden);
        /// <summary>Host: back to their own life, from where they stand.</summary>
        void ServerEndMarch();
    }

    public partial class LiberationDirector
    {
        const float k_StepSeconds = 1.1f, k_DoorGap = .9f, k_StaysInSight = 30f;

        enum Step { Waiting, BehindDoor, Doorstep, Walking }

        sealed class Marcher
        {
            public IMarcher Who;
            public Transform Body;
            public Step Step;
            public bool Hidden;
            public int Place;          // in the crowd, once called
            public Vector3 Inside, Street, Goal;
            public float Until;
            public bool Arrived;
        }

        readonly List<Marcher> m_People = new();
        readonly List<OfficerNpc> m_Officers = new();
        readonly Dictionary<OfficerNpc, int> m_Resolve = new();
        // When somebody can come out of a door again, so they don't walk through each other.
        readonly Dictionary<Vector3, float> m_DoorFree = new();
        Vector3 m_LeadAt;
        float m_NextWalk;

        // ================================================================ the town

        void ServerGatherTown()
        {
            m_People.Clear();
            m_DoorFree.Clear();
            foreach (var customer in FindObjectsByType<CustomerNpc>())
                if (customer.IsSpawned)
                    m_People.Add(new Marcher { Who = customer, Body = customer.transform });
            foreach (var citizen in CitizenNpc.All)
                if (citizen != null && citizen.IsSpawned)
                    m_People.Add(new Marcher { Who = citizen, Body = citizen.transform });
            foreach (var person in m_People)
            {
                person.Who.ServerBeginMarch();
                // Whoever a player is looking at stays there and stares back. The others are at home, behind the curtains.
                person.Hidden = !NearAPlayer(person.Body.position, k_StaysInSight);
                person.Who.ServerHide(person.Hidden);
            }
            m_Crowd.Value = 0;
            m_Town.Value = m_People.Count;
            m_LeadAt = Vector3.positiveInfinity;
        }

        static bool NearAPlayer(Vector3 at, float range)
        {
            foreach (var player in PlayerHeat.All)
                if (player != null && player.IsSpawned && (player.transform.position - at).sqrMagnitude < range * range)
                    return true;
            return false;
        }

        /// <summary>Host: the nearest people who haven't come yet, out of the doors round here.</summary>
        void ServerCallPeople(Vector3 from, int count)
        {
            for (; count > 0; count--)
            {
                Marcher next = null;
                var best = float.PositiveInfinity;
                foreach (var person in m_People)
                {
                    if (person.Step != Step.Waiting)
                        continue;
                    // People in the street first, then the houses.
                    var away = person.Hidden ? 200f + Random.value * 100f : Vector3.Distance(person.Body.position, from);
                    if (person.Who.ComesLast)
                        away += 10000f;
                    if (away >= best)
                        continue;
                    best = away;
                    next = person;
                }
                if (next == null)
                    return;
                next.Place = m_Crowd.Value++;
                m_NextWalk = 0f;
                if (!next.Hidden)
                {
                    next.Step = Step.Walking;
                    continue;
                }
                var door = Door(from);
                next.Inside = door.Inside;
                next.Street = door.Street;
                m_DoorFree.TryGetValue(door.Street, out var free);
                next.Until = Mathf.Max(Time.time + .35f + Random.value * .5f, free);
                m_DoorFree[door.Street] = next.Until + k_DoorGap;
                next.Step = Step.BehindDoor;
                // Move them now, while they can't be seen, so nobody sees them slide across town.
                next.Who.MarchAgent.enabled = false;
                next.Body.SetPositionAndRotation(door.Inside, Facing(door.Street - door.Inside, next.Body.rotation));
            }
        }

        /// <summary>Host: a front door close by, but not on top of the player, and not one that is busy.</summary>
        CitizenNpc.Entrance Door(Vector3 from)
        {
            var doors = CitizenNpc.Entrances();
            CitizenNpc.Entrance best = default;
            var least = float.PositiveInfinity;
            foreach (var door in doors)
            {
                var away = Vector3.Distance(door.Street, from);
                m_DoorFree.TryGetValue(door.Street, out var free);
                var score = away + (away < 5f ? 40f : 0f) + Mathf.Max(0f, free - Time.time) * 12f + Random.value * 10f;
                if (score >= least)
                    continue;
                least = score;
                best = door;
            }
            return best;
        }

        static Quaternion Facing(Vector3 way, Quaternion otherwise)
        {
            way.y = 0f;
            return way.sqrMagnitude > .001f ? Quaternion.LookRotation(way) : otherwise;
        }

        /// <summary>Host: the player closest to the gate leads.</summary>
        static bool Lead(out Vector3 at)
        {
            at = default;
            var best = float.PositiveInfinity;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned)
                    continue;
                var away = Vector3.Distance(player.transform.position, LiberationRules.Gate);
                if (away >= best)
                    continue;
                best = away;
                at = player.transform.position;
            }
            return best < float.PositiveInfinity;
        }

        void ServerMoveCrowd()
        {
            foreach (var person in m_People)
            {
                if (person.Step == Step.BehindDoor && Time.time >= person.Until)
                {
                    person.Hidden = false;
                    person.Who.ServerHide(false);
                    person.Step = Step.Doorstep;
                    person.Until = Time.time;
                }
            }
            if (Time.time < m_NextWalk || !Lead(out var lead))
                return;
            m_NextWalk = Time.time + .3f;
            var square = m_Stage.Value == LiberationStage.Square;
            // Somebody who came up through the sewers doesn't lead the town round the officers.
            if (!square && Ministry.Covers(lead))
                lead = LiberationRules.Gate + Vector3.right * 4f;
            if ((lead - m_LeadAt).sqrMagnitude > 1f)
                m_LeadAt = lead;
            var middle = LiberationRules.Middle(m_LeadAt, m_Crowd.Value);
            var start = NavMesh.SamplePosition(m_LeadAt, out var near, 3f, NavMesh.AllAreas) ? near.position : m_LeadAt;
            foreach (var person in m_People)
                if (person.Step == Step.Walking)
                    Walk(person, square ? LiberationRules.SquareSpot(person.Place) : BehindLead(start, middle, person.Place), square);
            for (var i = 0; i < m_Officers.Count; i++)
                if (m_Officers[i] && m_Officers[i].HasJoined)
                    m_Officers[i].ServerMarchTo(square ? LiberationRules.SquareSpot(m_Town.Value + i) : BehindLead(start, middle, m_Town.Value + i),
                        square ? -90f : float.NaN, false);
        }

        /// <summary>A place in the crowd that can be reached from where the leader stands: not inside a house or over a hedge.</summary>
        static Vector3 BehindLead(Vector3 start, Vector3 middle, int place)
        {
            var spot = LiberationRules.Hold(middle + LiberationRules.Spot(place));
            if (NavMesh.Raycast(start, spot, out var edge, NavMesh.AllAreas))
                spot = Vector3.MoveTowards(edge.position, start, .4f + place % 5 * .5f);
            return spot;
        }

        static void Walk(Marcher person, Vector3 goal, bool square)
        {
            var agent = person.Who.MarchAgent;
            if (!agent || !agent.isOnNavMesh)
            {
                // Something moved them off the pavement: put them back on it.
                if (agent && NavMesh.SamplePosition(person.Body.position, out var back, 6f, NavMesh.AllAreas))
                {
                    agent.enabled = true;
                    agent.Warp(back.position);
                }
                return;
            }
            var offset = goal - person.Body.position;
            offset.y = 0f;
            var away = offset.magnitude;
            person.Arrived = away < 2.5f;
            if (away < .7f)
            {
                if (agent.hasPath)
                    agent.ResetPath();
                person.Body.rotation = Quaternion.RotateTowards(person.Body.rotation,
                    square ? Quaternion.Euler(0f, -90f, 0f) : Facing(LiberationRules.Gate - person.Body.position, person.Body.rotation), 40f);
                return;
            }
            agent.isStopped = false;
            agent.speed = away > 14f ? 4.2f : away > 5f ? 3f : 1.7f;
            if (agent.pathPending || agent.hasPath && (person.Goal - goal).sqrMagnitude < .5f)
                return;
            if (!NavMesh.SamplePosition(goal, out var hit, 2f, NavMesh.AllAreas))
                return;
            person.Goal = goal;
            agent.SetDestination(hit.position);
        }

        /// <summary>Host, every frame: the last metre out of the door, which the navmesh doesn't cover.</summary>
        void LateUpdate()
        {
            if (!Ready || !IsServer || !OnTheDay)
                return;
            foreach (var person in m_People)
            {
                if (person.Step != Step.Doorstep)
                    continue;
                var t = Mathf.Clamp01((Time.time - person.Until) / k_StepSeconds);
                person.Body.position = Vector3.Lerp(person.Inside, person.Street, t);
                if (t < 1f)
                    continue;
                person.Step = Step.Walking;
                person.Who.MarchAgent.enabled = true;
                person.Who.MarchAgent.Warp(person.Street);
            }
        }

        /// <summary>Host: the part of the crowd that has reached its place on the square.</summary>
        float ServerArrived()
        {
            var there = 0;
            foreach (var person in m_People)
                if (person.Step == Step.Walking && person.Arrived)
                    there++;
            return m_People.Count > 0 ? there / (float)m_People.Count : 1f;
        }

        void ServerSendHome()
        {
            foreach (var person in m_People)
            {
                if (!person.Body)
                    continue;
                if (person.Hidden)
                    person.Who.ServerHide(false);
                person.Who.ServerEndMarch();
            }
            foreach (var officer in OfficerNpc.All)
                if (officer && officer.IsSpawned)
                    officer.ServerEndMarch();
            m_People.Clear();
            m_Officers.Clear();
            m_Resolve.Clear();
        }

        // ================================================================ the line at the gate

        void ServerFormLine()
        {
            m_Officers.Clear();
            m_Resolve.Clear();
            foreach (var officer in OfficerNpc.All)
                if (officer && officer.IsSpawned)
                {
                    officer.ServerBeginMarch();
                    if (officer.CanStandInLine)
                        m_Officers.Add(officer);
                }
            // Whoever is on the street anyway comes first.
            m_Officers.Sort((a, b) => a.IsPartTime != b.IsPartTime ? a.IsPartTime.CompareTo(b.IsPartTime)
                : string.CompareOrdinal(a.DisplayName, b.DisplayName));
            if (m_Officers.Count > LiberationRules.Line)
                m_Officers.RemoveRange(LiberationRules.Line, m_Officers.Count - LiberationRules.Line);
            for (var i = 0; i < m_Officers.Count; i++)
            {
                m_Resolve[m_Officers[i]] = LiberationRules.Resolve;
                m_Officers[i].ServerStandInLine(LiberationRules.LineSpot(i, m_Officers.Count), 90f);
            }
            m_Left.Value = m_Officers.Count;
            // Sergeant Sprout, with whoever is in the middle.
            m_DogLeft.Value = m_Officers.Count > 0;
            if (m_Officers.Count > 0)
                m_Officers[m_Officers.Count / 2].ServerSetDog(0);
        }

        /// <summary>Host: somebody flexes at the line. The dog goes first, then whoever is closest. False when nobody is near enough.</summary>
        bool ServerPressLine(Vector3 from, int power)
        {
            OfficerNpc nearest = null;
            var best = LiberationRules.LineReach;
            foreach (var officer in m_Officers)
            {
                if (!officer || !officer.InLine)
                    continue;
                var away = Vector3.Distance(officer.transform.position, from);
                if (m_DogLeft.Value && officer.HasDog && away < LiberationRules.LineReach)
                    away = -1f;
                if (away >= best)
                    continue;
                best = away;
                nearest = officer;
            }
            if (!nearest)
                return false;
            if (power <= 0)
            {
                LaughRpc(nearest.NetworkObjectId, m_Crowd.Value, LiberationRules.Needed(m_Town.Value));
                return false; // it still brings people out
            }
            if (m_DogLeft.Value)
            {
                ServerDogJoins();
                return true;
            }
            m_Resolve.TryGetValue(nearest, out var left);
            left -= power;
            m_Resolve[nearest] = left;
            if (left <= 0)
                ServerJoin(nearest, false);
            else
                WaverRpc(nearest.NetworkObjectId);
            return true;
        }

        [Rpc(SendTo.Server)]
        void FeedRpc(ulong officerId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = HeatDirector.FindPlayer(sender);
            if (player == null || player.IsBusy || Stage != LiberationStage.March
                || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(officerId, out var found) || !found.TryGetComponent<OfficerNpc>(out var officer)
                || !officer.InLine || !InteractionRules.IsClientInRange(NetworkManager, sender, officer.transform.position))
                return;
            if (ServerTake(player, 1, out _) == 0)
                return;
            if (m_DogLeft.Value)
                ServerDogJoins(); // he can smell it from here, and he's faster
            else
                ServerJoin(officer, true);
        }

        void ServerDogJoins()
        {
            m_DogLeft.Value = false;
            foreach (var officer in m_Officers)
                if (officer && officer.HasDog)
                    officer.ServerDogJoined();
            DogRpc();
        }

        void ServerJoin(OfficerNpc officer, bool fed)
        {
            officer.ServerJoinMarch();
            m_NextWalk = 0f;
            var left = 0;
            foreach (var other in m_Officers)
                if (other && other.InLine)
                    left++;
            m_Left.Value = left;
            JoinedRpc(officer.NetworkObjectId, fed, left);
        }

        // ================================================================ what everyone sees

        static readonly string[] s_Laughs = { "You and whose lentils?", "Move along. Both of you.", "Is that a parade? It's very small." };
        static readonly string[] s_Wavers = { "Stop that. It's... it's not that impressive.", "I'm writing this down. My hand is shaking.", "Don't look. Don't look. I looked." };
        static readonly string[] s_Joins = { "Officer off duty!", "I've had lentils for nine years!", "My notebook's full. Of regrets.", "Is there room at the back?", "Tell my sergeant. No, wait, he's here too." };
        static readonly string[] s_Fed = { "Is that... for me? ME?", "Nobody ever brings US anything.", "I'm eating the evidence!" };
        static readonly string[] s_Cheers = { "GAINS!", "Out of my way, lentils!", "PRO-TE-IN! PRO-TE-IN!", "I've been flexing indoors for years!", "Is it today? It's TODAY!", "Wait for me!", "To the gate!" };

        static ModularNpc Body(ulong id) => Instance.NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var found)
            && found.TryGetComponent<ModularNpc>(out var body) ? body : null;

        static string Any(string[] lines) => lines[Random.Range(0, lines.Length)];

        /// <summary>Somebody flexed: the people round them who came along flex back. Only for show, so every PC picks its own.</summary>
        [Rpc(SendTo.Everyone)]
        void FlexedRpc(Vector3 at)
        {
            var words = 2;
            foreach (var npc in ModularNpc.Everyone)
            {
                if (!npc || npc.Reacting || !npc.OutAndAbout || (npc.transform.position - at).sqrMagnitude > 18f * 18f || Random.value > .6f)
                    continue;
                if (npc.TryGetComponent<OfficerNpc>(out var officer) ? !officer.HasJoined : !npc.TryGetComponent<IMarcher>(out _))
                    continue;
                npc.React(DealMood.Flex, null, words-- > 0 ? Any(s_Cheers) : null, null, .2f + Random.value * .9f);
            }
        }

        [Rpc(SendTo.Everyone)]
        void LaughRpc(ulong officer, int crowd, int needed)
        {
            SpeechBubbles.Say(Body(officer), Any(s_Laughs), 2.6f);
            if (PlayerHeat.Local != null && Vector3.Distance(PlayerHeat.Local.transform.position, LiberationRules.Gate) < 15f)
                PhoneController.Toast("They aren't impressed", $"{crowd} people. With {needed} behind you, they'd get nervous. Flex by the houses.", true);
        }

        [Rpc(SendTo.Everyone)]
        void WaverRpc(ulong officer) => SpeechBubbles.Say(Body(officer), Any(s_Wavers), 2.6f);

        [Rpc(SendTo.Everyone)]
        void DogRpc()
        {
            GameAudio.PlayLocal(SoundId.CashIn);
            PhoneController.Toast("Sergeant Sprout has joined the resistance", "He sat down, rolled over and showed the whole town his belly. The officers saw it.", false);
        }

        [Rpc(SendTo.Everyone)]
        void JoinedRpc(ulong id, bool fed, int left)
        {
            GameAudio.Instance?.PlayAt(SoundId.CashIn, LiberationRules.Gate + Vector3.up);
            var body = Body(id);
            if (body)
                body.React(DealMood.Flex, null, Any(fed ? s_Fed : s_Joins), null, .1f);
            if (body && body.TryGetComponent<OfficerNpc>(out var officer))
                PhoneController.Toast($"{officer.DisplayName} put the notebook away", left == 0 ? "That was the last one." : $"{left} left at the gate.", false);
        }
    }
}
