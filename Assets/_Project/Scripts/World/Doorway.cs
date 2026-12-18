using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// A front door on a generated building that townspeople can walk into.
    /// Position is on the ground just outside the door; Outward points away from the building.
    /// </summary>
    public readonly struct Doorway
    {
        public readonly Vector3 Position;
        public readonly Vector3 Outward;
        public readonly GeneratedModel Building;

        public Doorway(Vector3 position, Vector3 outward, GeneratedModel building)
        {
            Position = position;
            Outward = outward;
            Building = building;
        }

        /// <summary>Where someone stands once they have stepped through the door (inside the wall).</summary>
        public Vector3 Inside => Position - Outward * 0.6f;
    }

    /// <summary>Every building in the loaded scenes that has doors marked while it was sculpted.</summary>
    public static class Doorways
    {
        static readonly HashSet<GeneratedModel> s_Buildings = new();

        internal static void Register(GeneratedModel building) => s_Buildings.Add(building);
        internal static void Unregister(GeneratedModel building) => s_Buildings.Remove(building);

        /// <summary>All known doors whose position lies inside the x/z rectangle.</summary>
        public static List<Doorway> Within(Vector2 min, Vector2 max)
        {
            var all = new List<Doorway>();
            var result = new List<Doorway>();
            s_Buildings.RemoveWhere(b => !b);
            foreach (var building in s_Buildings)
                building.CollectDoorways(all);
            foreach (var door in all)
            {
                var p = door.Position;
                if (p.x >= min.x && p.x <= max.x && p.z >= min.y && p.z <= max.y)
                    result.Add(door);
            }
            // Same order on every run, whatever order the buildings woke up in.
            result.Sort((a, b) => a.Position.x != b.Position.x ? a.Position.x.CompareTo(b.Position.x) : a.Position.z.CompareTo(b.Position.z));
            return result;
        }
    }
}
