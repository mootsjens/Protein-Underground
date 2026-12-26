using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Citizens live in the town's houses and flats. Now and then the host walks one to its own front door,
    /// or to a shop or workshop door nearby, steps it through the doorway and hides it for a while.
    /// It comes back out of the same door. When they go where is up to <see cref="CitizenRoutine"/>. During curfew everyone goes home and stays in.
    /// </summary>
    public partial class CitizenNpc
    {
        const float k_StepSpeed = 1.1f;
        const float k_ErrandRange = 35f;
        const float k_AnswerSeconds = 1.4f; // a moment to get to the door
        const float k_ChatSeconds = 6f;     // on the doorstep, long enough to be offered something
        const float k_KnockReach = 5f;

        enum Trip { None, Walking, StepIn, Inside, StepOut }

        /// <summary>A door and the pavement spot in front of it that the navmesh can reach.</summary>
        internal readonly struct Entrance
        {
            public readonly Vector3 Inside;
            public readonly Vector3 Street;
            public readonly bool Home;

            public Entrance(Vector3 inside, Vector3 street, bool home)
            {
                Inside = inside;
                Street = street;
                Home = home;
            }
        }

        static List<Entrance> s_Entrances;
        static Object s_EntrancesOwner; // the citizen that found them; gone when its scene unloads

        readonly NetworkVariable<bool> m_Indoors = new();
        readonly List<GameObject> m_HiddenParts = new();
        Trip m_Trip;
        int m_Door = -1;
        int m_Home = -1;
        Vector3 m_StepFrom;
        float m_Step;
        float m_OutAt;
        bool m_Answering;
        Vector3 m_Knocker;
        GameObject m_DoorTarget;

        /// <summary>Inside a building, so out of sight. Synced to every player.</summary>
        public bool Indoors => m_Indoors.Value;

        /// <summary>Host: in a doorway or inside, so nobody should stop them for a chat or a wave.</summary>
        internal bool AtDoor => Indoors || m_Trip >= Trip.StepIn;

        static bool Curfew => DayDirector.Instance != null && DayDirector.Instance.IsCurfewNow;

        void SpawnHomes()
        {
            m_Indoors.OnValueChanged += OnIndoorsChanged;
            if (m_Indoors.Value)
                ShowBody(false);
            // Everybody works out who lives where: the windows light up when they come home.
            var entrances = Entrances();
            var homes = new List<int>();
            var area = Profile?.Area ?? TownArea.Burrows;
            for (var i = 0; i < entrances.Count; i++)
            {
                // On their own side of the gates, or they'd never get home while those are closed.
                if (entrances[i].Home && TownAreas.At(entrances[i].Street) == area)
                    homes.Add(i);
            }
            m_Home = homes.Count == 0 ? -1 : homes[(m_CitizenIndex * 37 + 11) % homes.Count];
            if (!IsServer)
                return;
            ServerStartOutside();
            ServerFindWork();
        }

        /// <summary>
        /// Host: the buildings are hollow and have walkable floor inside. Anybody who starts in there could never get out, so they
        /// start on their own doorstep instead.
        /// </summary>
        void ServerStartOutside()
        {
            if (m_Home < 0 || !m_Agent.isOnNavMesh)
                return;
            var street = Entrances()[m_Home].Street;
            var path = new UnityEngine.AI.NavMeshPath();
            if (!m_Agent.CalculatePath(street, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)
                m_Agent.Warp(street);
        }

        /// <summary>Their front door, on every PC.</summary>
        internal bool TryGetHome(out Vector3 door)
        {
            door = m_Home >= 0 ? Entrances()[m_Home].Inside : default;
            return m_Home >= 0;
        }

        /// <summary>Inside their own front door, on every PC.</summary>
        internal bool AtHome => Indoors && TryGetHome(out var door) && (transform.position - door).sqrMagnitude < 1f;

        public override void OnNetworkDespawn()
        {
            m_Indoors.OnValueChanged -= OnIndoorsChanged;
            ShowBody(true);
            m_Trip = Trip.None;
            m_Answering = false;
            foreach (var line in s_Lines)
                line.Remove(this);
            base.OnNetworkDespawn();
        }

        internal static List<Entrance> Entrances()
        {
            if (s_Entrances != null && s_EntrancesOwner)
                return s_Entrances;
            s_Entrances = new List<Entrance>();
            foreach (var door in Doorway.All())
            {
                // The pavement in front of the step. Porches and steps are not always on the navmesh.
                if (!UnityEngine.AI.NavMesh.SamplePosition(door.Position + door.Outward * 0.8f, out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas))
                    continue;
                var offset = hit.position - door.Position;
                offset.y = 0f;
                if (offset.magnitude > 3f || Vector3.Dot(offset, door.Outward) < 0.1f)
                    continue;
                s_Entrances.Add(new Entrance(door.Position - door.Outward * 0.35f, hit.position, door.Home));
            }
            s_EntrancesOwner = FindAnyObjectByType<CitizenNpc>();
            return s_Entrances;
        }

        void OnIndoorsChanged(bool was, bool now) => ShowBody(!now);

        // Hide every part of the body and the name tag, and restore only what was showing before.
        void ShowBody(bool show)
        {
            if (!show)
            {
                if (m_HiddenParts.Count > 0)
                    return;
                foreach (Transform child in transform)
                {
                    if (!child.gameObject.activeSelf)
                        continue;
                    m_HiddenParts.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
                ShowDoorTarget(true);
            }
            else
            {
                ShowDoorTarget(false);
                foreach (var part in m_HiddenParts)
                {
                    if (part)
                        part.SetActive(true);
                }
                m_HiddenParts.Clear();
                m_TagShown = true; // let the distance check decide again
            }
            if (TryGetComponent<Collider>(out var body))
                body.enabled = show;
        }

        // ---------------------------------------------------------------- host

        /// <summary>Host, every frame: steps through doorways and waits inside. True while that is going on.</summary>
        bool ServerDoorTick()
        {
            if (m_Trip < Trip.StepIn || m_Door < 0)
                return false;
            var entrance = Entrances()[m_Door];
            switch (m_Trip)
            {
                case Trip.StepIn:
                    if (Stepped(entrance.Inside))
                    {
                        m_Indoors.Value = true;
                        m_Trip = Trip.Inside;
                        m_OutAt = Time.time + ServerIndoorsFor();
                    }
                    break;
                case Trip.Inside:
                    if ((Time.time >= m_OutAt || ServerDutyOver) && !ServerStaysIn)
                    {
                        m_Indoors.Value = false;
                        m_Trip = Trip.StepOut;
                        m_StepFrom = transform.position;
                        m_Step = 0f;
                    }
                    break;
                case Trip.StepOut:
                    if (Stepped(entrance.Street))
                    {
                        m_Agent.enabled = true;
                        m_Agent.Warp(entrance.Street);
                        m_Agent.isStopped = false; // a wave reply can leave it paused
                        m_Trip = Trip.None;
                        m_Door = -1;
                        m_WaitUntil = Time.time + Random.Range(0.5f, 2f); // look up and down the street first
                        if (m_Answering)
                        {
                            m_Answering = false;
                            ServerPause(m_Knocker, k_ChatSeconds);
                        }
                        else
                            ServerCoffeeBreak();
                    }
                    break;
            }
            return true;
        }

        // Walk the last metre or two by hand: the doorway is off the navmesh. The rig animates from the movement.
        bool Stepped(Vector3 to)
        {
            var path = to - m_StepFrom;
            var length = path.magnitude;
            m_Step += Time.deltaTime * k_StepSpeed;
            var t = length < 0.01f ? 1f : Mathf.Clamp01(m_Step / length);
            transform.position = Vector3.Lerp(m_StepFrom, to, t);
            path.y = 0f;
            if (path.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(path), 540f * Time.deltaTime);
            return t >= 1f;
        }

        /// <summary>Host: after a wait in the street, sometimes pop home or into a shop nearby.</summary>
        bool ServerStartDoorTrip()
        {
            if (m_Home < 0)
                return false;
            var roll = Random.value;
            if (roll < 0.1f)
                return WalkToDoor(m_Home);
            return roll < 0.35f && WalkToDoor(NearbyErrand());
        }

        /// <summary>Host: at curfew, drop whatever they were doing and go home.</summary>
        bool ServerCurfewWalkHome()
        {
            if (m_Home < 0 || m_Trip != Trip.None && m_Trip != Trip.Walking || m_Door == m_Home || !Curfew)
                return false;
            m_WaitUntil = 0f;
            return WalkToDoor(m_Home);
        }

        /// <summary>Host: at the end of a walk to a door, start stepping inside. False if it was not a door trip.</summary>
        bool ServerReachedDoor()
        {
            if (m_Trip != Trip.Walking)
                return false;
            var street = Entrances()[m_Door].Street;
            var gap = street - transform.position;
            gap.y = 0f;
            if (gap.magnitude > 1.2f) // the path ran out short of the door
            {
                CancelDoorTrip();
                return false;
            }
            m_Agent.ResetPath();
            m_Agent.enabled = false; // the doorway is off the navmesh
            m_Trip = Trip.StepIn;
            m_StepFrom = transform.position;
            m_Step = 0f;
            return true;
        }

        void CancelDoorTrip()
        {
            if (m_Trip != Trip.Walking)
                return;
            m_Trip = Trip.None;
            m_Door = -1;
        }

        int NearbyErrand()
        {
            var entrances = Entrances();
            var choices = new List<int>();
            for (var i = 0; i < entrances.Count; i++)
            {
                if (!entrances[i].Home && (entrances[i].Street - transform.position).sqrMagnitude < k_ErrandRange * k_ErrandRange)
                    choices.Add(i);
            }
            return choices.Count == 0 ? -1 : choices[Random.Range(0, choices.Count)];
        }

        bool WalkToDoor(int door)
        {
            if (door < 0 || !m_Agent.isOnNavMesh || !m_Agent.SetDestination(Entrances()[door].Street))
                return false;
            m_Agent.speed = door == m_Home || door == m_Work ? k_CommuteSpeed : m_WalkSpeed;
            m_Trip = Trip.Walking;
            m_Door = door;
            return true;
        }

        // ---------------------------------------------------------------- knocking

        const string KnockText = "Knock on the door";

        // While they are in, the body collider is off, so a thin trigger just outside the door lets players aim at it
        // and knock. They stepped in facing the building, so the doorway is behind them.
        void ShowDoorTarget(bool show)
        {
            if (!show)
            {
                if (m_DoorTarget)
                    m_DoorTarget.SetActive(false);
                return;
            }
            if (!m_DoorTarget)
            {
                m_DoorTarget = new GameObject("Door (knock)") { layer = gameObject.layer };
                m_DoorTarget.transform.SetParent(transform, false);
                var box = m_DoorTarget.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.center = new Vector3(0f, 1.1f, -0.5f);
                box.size = new Vector3(1.3f, 2.2f, 0.3f);
            }
            m_DoorTarget.SetActive(true);
        }

        /// <summary>Local: knock on the door they went through. Nobody answers after curfew.</summary>
        void Knock()
        {
            if (Curfew)
                UI.PhoneController.Toast("No answer", "Nobody opens their door after curfew. Not even for protein.", true);
            var camera = Camera.main;
            KnockRpc(camera != null ? camera.transform.position : transform.position);
        }

        [Rpc(SendTo.Server)]
        void KnockRpc(Vector3 knocker)
        {
            if (m_Trip != Trip.Inside || m_Door < 0)
                return;
            var street = Entrances()[m_Door].Street;
            if ((knocker - street).sqrMagnitude > k_KnockReach * k_KnockReach)
                return;
            KnockSoundRpc(street);
            if (m_Answering || Curfew)
                return;
            // Come out a moment later and stand on the doorstep facing whoever knocked (see ServerDoorTick).
            m_Answering = true;
            m_Knocker = knocker;
            m_OutAt = Time.time + k_AnswerSeconds;
        }

        [Rpc(SendTo.Everyone)]
        void KnockSoundRpc(Vector3 door) => Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Knock, door);
    }
}
