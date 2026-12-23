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
        readonly float[,] m_Stops = new float[3, InspectionRules.Count];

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
            if (phase != m_Seen || (phase != RaidPhase.None && m_Approach.Count < 2))
            {
                m_Seen = phase;
                if (phase != RaidPhase.None && FurnitureDirector.Instance != null)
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
                        Inspect(m_Members[i], round, Mathf.Clamp01(1f - left / s.SearchSeconds), Mathf.Min(i,m_Rounds.Length-1));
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
            if (area == null) return;
            Vector3 door, start;
            if (place < m_Starts.Length && place < m_Doors.Length)
            {
                door = m_Doors[place];
                start = m_Starts[place];
            }
            else
            {
                // The commercial blocks have north-facing entrances onto a cross street.
                if (area.Doors.Length == 0) return;
                var entry = area.Doors[0];
                door = new Vector3(entry.center.x,.06f,entry.yMax+.18f);
                start = door + Vector3.forward*5f - Vector3.right*Mathf.Sign(door.x)*18f;
            }
            Route(start, door, m_Approach);

            var middle = new Vector3(area.Room.center.x, door.y, area.Room.center.y);
            // The new storefronts have no baked interior mesh. Keep the approach on the
            // street, then enter along the clear central aisle through the actual doorway.
            if (m_Approach.Count > 0 && Vector3.Distance(m_Approach[^1], door) > .02f)
                m_Approach.Add(door);
            var spots = new List<Vector3>();
            var boards = new List<Vector3>();
            foreach (var container in FindObjectsByType<InventoryContainer>())
            {
                if (!container.Installed || container.Kind == ContainerKind.Backpack ||
                    !RaidDirector.InPlace(container.transform.position, place)) continue;
                var targets = container.GetComponent<HideoutStash>() ? boards : spots;
                targets.Add(InFrontOf(container.transform.position, middle));
            }
            if (BlendDirector.Instance != null && BlendDirector.Instance.IsIn(place))
                spots.Add(InFrontOf(BlendDirector.Instance.StationPosition, middle));
            static int Order(Vector3 a, Vector3 b) => a.x != b.x ? a.x.CompareTo(b.x) : a.z.CompareTo(b.z);
            spots.Sort(Order);
            boards.Sort(Order);
            Vector3 inward = (middle-door).normalized;
            Vector3 side = Vector3.Cross(Vector3.up,inward);
            for (int i=0; i<m_Rounds.Length; i++)
            {
                var path = m_Rounds[i];
                var from = door;
                void Visit(Vector3 target)
                {
                    if (place >= m_Doors.Length)
                    {
                        // Approach a side bay from the aisle, rather than crossing the storefront wall.
                        var lane = door + inward * Vector3.Dot(target-door,inward);
                        path.Add(from);
                        path.Add(door + inward * Vector3.Dot(from-door,inward));
                        path.Add(lane);
                        path.Add(target);
                    }
                    else Route(from,target,path);
                    from = target;
                }
                // Thyme watches the crew from the doorway. The officers split the room.
                var laneOffset = i == 1 ? -side : side;
                if (i == 0) Visit(door + inward*1.5f + side*.68f);
                else if (spots.Count < i) Visit(Vector3.MoveTowards(door,middle,4f) + laneOffset);
                else for (int j=i-1; j<spots.Count; j+=2) Visit(spots[j]);
                m_Stops[i,0] = Length(path);
                if (i > 0) Visit(boards.Count >= i ? boards[i-1] : middle + laneOffset);
                m_Stops[i,1] = Length(path);
                Visit(door);
                m_Stops[i,2] = Length(path);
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
            var position = Along(points, Mathf.Clamp(distance, 0f, length), out var direction);
            Place(member, position, back ? -direction : direction);
        }

        void Inspect(Transform member, List<Vector3> round, float share, int index)
        {
            if (round.Count < 2) return;
            float clock = share * InspectionRules.Count;
            int stage = Mathf.Min((int)clock, InspectionRules.Bags);
            float begin = stage == 0 ? 0 : m_Stops[index,stage-1];
            float end = m_Stops[index,stage];
            float t = clock - stage;
            // Pause over storage and floorboards, then return to the entrance for the bag check.
            float travel = stage == InspectionRules.Bags ? Mathf.InverseLerp(.44f,1f,t) : Mathf.Clamp01(t/.72f);
            bool walking = travel > 0 && travel < 1 && end-begin > .1f;
            var position = Along(round, Mathf.Lerp(begin,end,travel), out var direction);
            if (!walking)
            {
                direction = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.7f + index * 2f) * 55f, 0f) * direction;
                var raid = RaidDirector.Instance;
                var responder = raid.Responder;
                if (responder && InspectionRules.Result(raid.Answers,stage) == InspectionRules.Passed
                    && RaidDirector.InPlace(responder.transform.position,raid.Place))
                {
                    direction = responder.transform.position-position;
                }
                else if (index == 0)
                {
                    float nearest = float.PositiveInfinity;
                    foreach (var player in Law.PlayerHeat.All)
                    {
                        if (!player || !RaidDirector.InPlace(player.transform.position, RaidDirector.Instance.Place)) continue;
                        var offset = player.transform.position-position;
                        if (offset.sqrMagnitude >= nearest) continue;
                        nearest = offset.sqrMagnitude;
                        direction = offset;
                    }
                }
            }
            Place(member, position, direction);
        }

        static void Place(Transform member, Vector3 position, Vector3 direction)
        {
            direction.y = 0f;
            // The route runs straight over kerbs and doorsteps, the shoes don't.
            if (Physics.Raycast(position + Vector3.up * .5f, Vector3.down, out var ground, .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && Mathf.Abs(ground.point.y - position.y) < .2f)
            {
                var y = member.position.y;
                position.y = Mathf.Abs(y - ground.point.y) < .3f ? Mathf.MoveTowards(y, ground.point.y, Time.deltaTime * .8f) : ground.point.y;
            }
            member.position = position; // everyone's own model takes the steps
            if (direction.sqrMagnitude > 0.001f)
                member.rotation = Quaternion.Slerp(member.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-10f * Time.deltaTime));
        }
    }
}
