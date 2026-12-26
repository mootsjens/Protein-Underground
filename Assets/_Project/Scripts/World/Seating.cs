using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The public benches citizens sit on, two places each: four on Willow Green and two by the Maple Heights fountain, and the booths at Dot's Diner. The number
    /// of a seat is synced, so the order must be the same on every PC. Two neighbours are seat and seat ^ 1.
    /// </summary>
    public static class Seating
    {
        public readonly struct Seat
        {
            /// <summary>Where the sitter's hips go, the way they face, and where to stand to sit down.</summary>
            public readonly Vector3 Point, Facing, Approach;
            /// <summary>Nobody gets wet here.</summary>
            public readonly bool Indoors;

            public Seat(Transform place, Vector3 point, Vector3 facing)
            {
                Point = place.TransformPoint(point);
                Facing = place.TransformDirection(facing);
                Approach = place.TransformPoint(new Vector3(point.x, 0f, point.z) + facing);
                Indoors = false;
            }

            /// <summary>A seat at a table, which you get to from the side.</summary>
            public Seat(Vector3 point, Vector3 facing, Vector3 approach)
            {
                Point = point;
                Facing = facing;
                Approach = approach;
                Indoors = true;
            }
        }

        static readonly List<Seat> s_Seats = new();
        static WillowGreen s_Green;

        public static IReadOnlyList<Seat> All
        {
            get
            {
                if (s_Green)
                    return s_Seats;
                s_Seats.Clear();
                s_Green = Object.FindAnyObjectByType<WillowGreen>();
                if (!s_Green)
                    return s_Seats;
                foreach (var side in new[] { 1, -1 })
                {
                    Bench(s_Green.transform, new Vector3(3.29f, .12f, 5f * side), Vector3.left);
                    Bench(s_Green.transform, new Vector3(-4.39f, .12f, 5f * side), Vector3.right);
                }
                var heights = Object.FindAnyObjectByType<MapleHeights>();
                if (heights)
                    foreach (var side in new[] { 1, -1 })
                        Bench(heights.transform, new Vector3(5.04f * side, .09f, 58f), Vector3.left * side);
                var diner = ModularBuilding.Find(ModularBuilding.Site.Diner);
                if (diner)
                    diner.AddBoothSeats(s_Seats);
                return s_Seats;
            }
        }

        static void Bench(Transform place, Vector3 middle, Vector3 facing)
        {
            foreach (var side in new[] { -.57f, .57f })
                s_Seats.Add(new Seat(place, middle + Vector3.forward * side, facing));
        }
    }
}
