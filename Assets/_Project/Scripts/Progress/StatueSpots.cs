using System;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>One place the crew's statue can stand.</summary>
    public readonly struct StatueSpot
    {
        /// <summary>As in "next stop: Maple Square".</summary>
        public readonly string Name;
        /// <summary>As in a sentence: "in Maple Square".</summary>
        public readonly string Where;
        /// <summary>What the Parks Department says when it turns up there.</summary>
        public readonly string News;
        /// <summary>The part of town it is in: not on offer until that is open.</summary>
        public readonly TownArea Area;
        /// <summary>The middle of the plinth, in the world, and which way it flexes.</summary>
        public readonly Vector3 Position;
        public readonly float Yaw;

        public StatueSpot(string name, string where, string news, TownArea area, Vector3 position, float yaw)
        {
            Name = name;
            Where = where;
            News = news;
            Area = area;
            Position = position;
            Yaw = yaw;
        }
    }

    /// <summary>Where the crew's statue can stand (pure). Saves hold the number, so only ever add to the end; 0 is where it starts.</summary>
    public static class StatueSpots
    {
        public static readonly StatueSpot[] All =
        {
            // Between the bandstand, the garden path and the north path.
            new("Willow Green", "on Willow Green", "It is back on Willow Green. The ducks had started a petition.",
                TownArea.Burrows, WillowGreen.Centre + CrewStatue.Spot, CrewStatue.Yaw),
            // Behind the fountain, looking down Main Street at whoever comes up it.
            new("Maple Square", "in Maple Square", "It now flexes at Maple Square. House prices are up. So are the eyebrows.",
                TownArea.MapleHeights, new(0f, 0f, 129.6f), 180f),
            // Beside the carpet, one step in front of the Minister's own statue, looking at the gate.
            new("the Ministry", "outside the Ministry", "It now stands outside the Ministry, right in front of the Minister's own statue. His looks smaller. Nobody is allowed to measure.",
                TownArea.Ministry, new(-44.6f, 0f, 130f), 90f),
        };

        public static bool Valid(int spot) => spot >= 0 && spot < All.Length;

        /// <summary>It exists, and people can get there.</summary>
        public static bool Available(int spot, Func<TownArea, bool> open) => Valid(spot) && open(All[spot].Area);

        /// <summary>From a save: a number that means nothing, or a spot behind a closed gate, is Willow Green.</summary>
        public static int Clean(int spot, Func<TownArea, bool> open) => Available(spot, open) ? spot : 0;

        /// <summary>The next one the crew can move it to, round and round. -1: nowhere else yet.</summary>
        public static int Next(int spot, Func<TownArea, bool> open)
        {
            for (var i = 1; i < All.Length; i++)
            {
                var next = ((Valid(spot) ? spot : 0) + i) % All.Length;
                if (Available(next, open))
                    return next;
            }
            return -1;
        }

        /// <summary>In the catalogue, once the crew owns it. <paramref name="next"/> as <see cref="Next"/> gives it.</summary>
        public static string StandsLine(int spot, int next) =>
            $"Stands {All[Valid(spot) ? spot : 0].Where}." +
            (Valid(next) ? $" Free to move, next stop: {All[next].Name}. Lifting it is somebody else's problem." : string.Empty);

        /// <summary>What everybody hears when somebody moves it.</summary>
        public static string MovedLine(int spot, string mover) =>
            $"{(string.IsNullOrWhiteSpace(mover) ? "Someone" : mover)} moved the statue. {All[Valid(spot) ? spot : 0].News}";
    }
}
