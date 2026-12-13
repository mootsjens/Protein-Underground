using System;
using UnityEngine;

namespace ProteinUnderground.Base
{
    /// <summary>Why a piece of furniture can or can't go somewhere (0.1.16).</summary>
    public enum PlaceCheck : byte
    {
        Ok,
        OutsideRoom,
        BlocksDoor,
        Blocked,
        InUse,
        TooFar,
        NotMovable,
        Invalid,
        /// <summary>It only goes in another of the crew's places (the blender in the garage, 0.1.23).</summary>
        WrongPlace,
    }

    /// <summary>The floor area a piece of furniture covers, in its own space on the ground plane (x right, y forward).</summary>
    [Serializable]
    public struct Footprint
    {
        public Vector2 Center;
        public Vector2 Size;

        public Footprint(Vector2 center, Vector2 size)
        {
            Center = center;
            Size = size;
        }
    }

    /// <summary>Pure placement rules: snapping, and whether a footprint fits a room without blocking its doors.</summary>
    public static class FurnitureRules
    {
        /// <summary>Snaps a ground position to the grid.</summary>
        public static Vector2 SnapPosition(Vector2 position, float grid)
        {
            if (grid <= 0f)
                return position;
            return new Vector2(Mathf.Round(position.x / grid) * grid, Mathf.Round(position.y / grid) * grid);
        }

        /// <summary>Snaps a yaw (degrees) to the step, in 0..360.</summary>
        public static float SnapYaw(float yaw, float step)
        {
            if (step > 0f)
                yaw = Mathf.Round(yaw / step) * step;
            yaw %= 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }

        /// <summary>A local ground point (x, forward) turned by <paramref name="yaw"/> as Unity turns around y, then moved to <paramref name="position"/>.</summary>
        public static Vector2 ToWorld(Vector2 local, Vector2 position, float yaw)
        {
            var r = yaw * Mathf.Deg2Rad;
            var c = Mathf.Cos(r);
            var s = Mathf.Sin(r);
            return new Vector2(position.x + local.x * c + local.y * s, position.y - local.x * s + local.y * c);
        }

        /// <summary>The four ground corners of the footprint at this pose.</summary>
        public static Vector2[] Corners(Vector2 position, float yaw, Footprint footprint)
        {
            var h = footprint.Size * 0.5f;
            var c = footprint.Center;
            return new[]
            {
                ToWorld(c + new Vector2(-h.x, -h.y), position, yaw),
                ToWorld(c + new Vector2(h.x, -h.y), position, yaw),
                ToWorld(c + new Vector2(h.x, h.y), position, yaw),
                ToWorld(c + new Vector2(-h.x, h.y), position, yaw),
            };
        }

        /// <summary>Whether every corner is inside the room.</summary>
        public static bool Inside(Vector2[] corners, Rect room)
        {
            foreach (var p in corners)
            {
                if (p.x < room.xMin - 1e-4f || p.x > room.xMax + 1e-4f || p.y < room.yMin - 1e-4f || p.y > room.yMax + 1e-4f)
                    return false;
            }
            return true;
        }

        /// <summary>Whether the turned footprint overlaps an upright zone (separating axis test; touching edges don't count).</summary>
        public static bool Overlaps(Vector2[] corners, Rect zone)
        {
            var box = new[]
            {
                new Vector2(zone.xMin, zone.yMin), new Vector2(zone.xMax, zone.yMin),
                new Vector2(zone.xMax, zone.yMax), new Vector2(zone.xMin, zone.yMax),
            };
            return !Separated(corners, box, Vector2.right) && !Separated(corners, box, Vector2.up)
                   && !Separated(corners, box, (corners[1] - corners[0]).normalized)
                   && !Separated(corners, box, (corners[3] - corners[0]).normalized);
        }

        static bool Separated(Vector2[] a, Vector2[] b, Vector2 axis)
        {
            if (axis.sqrMagnitude < 1e-8f)
                return false;
            Project(a, axis, out var aMin, out var aMax);
            Project(b, axis, out var bMin, out var bMax);
            return aMax <= bMin + 1e-4f || bMax <= aMin + 1e-4f;
        }

        static void Project(Vector2[] points, Vector2 axis, out float min, out float max)
        {
            min = float.MaxValue;
            max = float.MinValue;
            foreach (var p in points)
            {
                var d = Vector2.Dot(p, axis);
                min = Mathf.Min(min, d);
                max = Mathf.Max(max, d);
            }
        }

        /// <summary>
        /// The room part of a placement check: the footprint must be inside one of the rooms and clear of that room's door
        /// zones (the strip inside each doorway that must stay walkable). Physics (other furniture, walls, players) is checked
        /// separately.
        /// </summary>
        public static PlaceCheck CheckRoom(Vector2 position, float yaw, Footprint footprint, Rect room, Rect[] doors)
        {
            var corners = Corners(position, yaw, footprint);
            if (!Inside(corners, room))
                return PlaceCheck.OutsideRoom;
            if (doors != null)
            {
                foreach (var door in doors)
                {
                    if (Overlaps(corners, door))
                        return PlaceCheck.BlocksDoor;
                }
            }
            return PlaceCheck.Ok;
        }

        /// <summary>A short line for the player about a failed check.</summary>
        public static string Explain(PlaceCheck check) => check switch
        {
            PlaceCheck.Ok => "Fits.",
            PlaceCheck.OutsideRoom => "That's outside your place.",
            PlaceCheck.BlocksDoor => "That blocks the door. Keep the doorway clear.",
            PlaceCheck.Blocked => "Something's in the way.",
            PlaceCheck.InUse => "Someone's using it. Wait until they're done.",
            PlaceCheck.TooFar => "Too far away. Get closer.",
            PlaceCheck.WrongPlace => "Too big and too loud for here. It goes in the garage.",
            PlaceCheck.NotMovable => "That stays where it is.",
            _ => "Can't put it there.",
        };
    }
}
