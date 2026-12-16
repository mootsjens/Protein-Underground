using System.Collections.Generic;
using ProteinUnderground.Base;
using ProteinUnderground.Economy;
using ProteinUnderground.Powder;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Raids
{
    /// <summary>
    /// Minister Basil Thyme and his two officers, as everyone sees them (0.1.30). Nothing here is synced: every machine works out where
    /// they walk from the raid's phase and time (<see cref="RaidDirector"/>), so they're in the same place everywhere.
    /// </summary>
    public class RaidSquad : MonoBehaviour
    {
        [Tooltip("The Minister first, then the officers.")]
        [SerializeField] Transform[] m_Members = new Transform[0];
        [Tooltip("Per place (the furniture director's areas): where they come from, and the middle of the doorway.")]
        [SerializeField] Vector3[] m_Starts = new Vector3[0];
        [SerializeField] Vector3[] m_Doors = new Vector3[0];

        const float k_Gap = 1.1f; // metres between them on the way

        RaidPhase m_Seen = RaidPhase.None;
        readonly List<Vector3> m_Approach = new List<Vector3>();
        readonly List<Vector3>[] m_Rounds = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
        float[] m_LastX;

        void Start()
        {
            for (int i = 1; i < m_Members.Length; i++)
                if (m_Members[i]) Law.OfficerNpc.EnsureHitbox(m_Members[i].gameObject);
            Show(false);
        }

        void Show(bool shown)
        {
            foreach (var member in m_Members)
            {
                if (member != null && member.gameObject.activeSelf != shown)
                    member.gameObject.SetActive(shown);
            }
        }

        void Update()
        {
            var director = RaidDirector.Instance;
            var phase = director != null ? director.Phase : RaidPhase.None;
            if (phase != m_Seen)
            {
                m_Seen = phase;
                if (phase != RaidPhase.None)
                    Plan(director.Place);
            }
            if (phase == RaidPhase.None || m_Approach.Count < 2)
            {
                Show(false);
                return;
            }
            var s = director.Settings;
            var left = (float)director.SecondsLeft;
            if (phase == RaidPhase.Warning && left > s.WalkSeconds)
            {
                Show(false);
                return;
            }
            Show(true);
            var length = Length(m_Approach);
            for (var i = 0; i < m_Members.Length; i++)
            {
                if (m_Members[i] == null)
                    continue;
                switch (phase)
                {
                    case RaidPhase.Warning:
                        Walk(m_Members[i], m_Approach, (1f - left / s.WalkSeconds) * (length + k_Gap * m_Members.Length) - k_Gap * i, false);
                        break;
                    case RaidPhase.Search:
                        var round = m_Rounds[Mathf.Min(i, m_Rounds.Length - 1)];
                        Inspect(m_Members[i], round, Mathf.Clamp01(1f - left / s.SearchSeconds), i);
                        break;
                    default:
                        Walk(m_Members[i], m_Approach, left / s.LeaveSeconds * (length + k_Gap * m_Members.Length) - k_Gap * i, true);
                        break;
                }
            }
        }

        /// <summary>Works out the way to the door and everyone's round inside, along the navmesh.</summary>
        void Plan(int place)
        {
            m_Approach.Clear();
            foreach (var round in m_Rounds)
                round.Clear();
            var area = FurnitureDirector.Instance != null ? FurnitureDirector.Instance.GetArea(place) : null;
            if (area == null || place >= m_Starts.Length || place >= m_Doors.Length)
                return;
            Route(m_Starts[place], m_Doors[place], m_Approach);

            var middle = new Vector3(area.Room.center.x, m_Doors[place].y, area.Room.center.y);
            var spots = new List<Vector3>();
            foreach (var container in FindObjectsByType<InventoryContainer>())
            {
                if (container.Kind != ContainerKind.Backpack && container.GetComponent<HideoutStash>() == null
                    && RaidDirector.InPlace(container.transform.position, place))
                    spots.Add(InFrontOf(container.transform.position, middle));
            }
            if (BlendDirector.Instance != null && BlendDirector.Instance.IsIn(place))
                spots.Add(InFrontOf(BlendDirector.Instance.StationPosition, middle));
            spots.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z));
            if (spots.Count == 0)
                spots.Add(middle);

            // Thyme stops just inside (on the loose floorboard, more often than he'd like to know).
            Route(m_Doors[place], Vector3.MoveTowards(m_Doors[place], middle, 1.3f), m_Rounds[0]);
            for (var officer = 1; officer < m_Rounds.Length; officer++)
            {
                var from = m_Doors[place];
                for (var i = 0; i < spots.Count; i++)
                {
                    if (i % (m_Rounds.Length - 1) != officer - 1 && spots.Count > 1)
                        continue;
                    Route(from, spots[i], m_Rounds[officer]);
                    from = spots[i];
                }
                var corner = middle + new Vector3(officer == 1 ? -0.9f : 0.9f, 0f, officer == 1 ? 0.8f : -0.8f);
                Route(from, corner, m_Rounds[officer]);
            }
        }

        static Vector3 InFrontOf(Vector3 spot, Vector3 middle)
        {
            spot.y = middle.y;
            return Vector3.MoveTowards(spot, middle, 1.1f);
        }

        static void Route(Vector3 from, Vector3 to, List<Vector3> into)
        {
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(from, out var a, 2f, NavMesh.AllAreas) && NavMesh.SamplePosition(to, out var b, 2f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                into.AddRange(path.corners);
                return;
            }
            into.Add(from);
            into.Add(to);
        }

        static float Length(List<Vector3> points)
        {
            var length = 0f;
            for (var i = 1; i < points.Count; i++)
                length += Vector3.Distance(points[i - 1], points[i]);
            return length;
        }

        static Vector3 Along(List<Vector3> points, float distance, out Vector3 direction)
        {
            direction = Vector3.zero;
            for (var i = 1; i < points.Count; i++)
            {
                var step = points[i] - points[i - 1];
                var length = step.magnitude;
                if (length < 0.001f)
                    continue;
                direction = step / length;
                if (distance <= length)
                    return points[i - 1] + direction * Mathf.Max(0f, distance);
                distance -= length;
            }
            return points[points.Count - 1];
        }

        static void Walk(Transform member, List<Vector3> points, float distance, bool back)
        {
            var length = Length(points);
            var walking = distance > 0f && distance < length;
            var position = Along(points, Mathf.Clamp(distance, 0f, length), out var direction);
            Place(member, position, back ? -direction : direction, walking);
        }

        /// <summary>Walks the round in the first three quarters of the search, stopping to poke at things, then stands about.</summary>
        static void Inspect(Transform member, List<Vector3> round, float share, int index)
        {
            if (round.Count < 2)
                return;
            var length = Length(round);
            // Stop and go: half of every step is spent looking.
            const int stops = 4;
            var t = Mathf.Clamp01(share / 0.8f) * stops;
            var step = Mathf.Min(stops, Mathf.Floor(t) + Mathf.SmoothStep(0f, 1f, (t - Mathf.Floor(t)) * 2f));
            var distance = step / stops * length;
            var walking = t < stops && t - Mathf.Floor(t) < 0.5f && length > 0.2f;
            var position = Along(round, Mathf.Min(distance, length), out var direction);
            if (!walking)
                direction = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.7f + index * 2f) * 55f, 0f) * direction;
            Place(member, position, direction, walking);
        }

        static void Place(Transform member, Vector3 position, Vector3 direction, bool walking)
        {
            direction.y = 0f;
            // Thyme plants his own feet using distance travelled.
            member.position = position + Vector3.up * (walking && !member.TryGetComponent<World.MinisterThymeModel>(out _) ? Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.06f : 0f);
            if (direction.sqrMagnitude > 0.001f)
                member.rotation = Quaternion.Slerp(member.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
    }
}
