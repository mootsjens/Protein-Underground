using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>A front door in world space: where the step meets the door, and the way out of the building.</summary>
    public readonly struct Doorway
    {
        public readonly Vector3 Position;
        public readonly Vector3 Outward;
        public readonly bool Home;

        public Doorway(Vector3 position, Vector3 outward, bool home)
        {
            Position = position;
            Outward = Vector3.ProjectOnPlane(outward, Vector3.up).normalized;
            Home = home;
        }

        internal static Doorway Local(Transform owner, Vector3 point, Vector3 outward, bool home) =>
            new(owner.TransformPoint(point), owner.TransformDirection(outward), home);

        /// <summary>Every door of the generated houses, town blocks and villas in the loaded scenes.</summary>
        public static List<Doorway> All()
        {
            var doors = new List<Doorway>();
            foreach (var house in Object.FindObjectsByType<ModularHouse>())
                if (house.isActiveAndEnabled) house.AddDoorways(doors);
            foreach (var block in Object.FindObjectsByType<ModularBuilding>())
                if (block.isActiveAndEnabled) block.AddDoorways(doors);
            foreach (var estate in Object.FindObjectsByType<ModularEstate>())
                if (estate.isActiveAndEnabled) estate.AddDoorways(doors);
            // Scene search order is not stable, and the host hands out homes by index.
            doors.Sort((a, b) => a.Position.x != b.Position.x ? a.Position.x.CompareTo(b.Position.x) : a.Position.z.CompareTo(b.Position.z));
            return doors;
        }
    }
}
