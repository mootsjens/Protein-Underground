using System;
using ProteinUnderground.Gains;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Members at the crew's gyms and the Ministry's wellness inspections (pure, so every rule is testable).
    /// Positions are local to the gym wing: +z points up the aisle to the street door.</summary>
    public static class GymRules
    {
        // ---------------------------------------------------------------- workouts

        public const int SetsPerVisit = 2;
        /// <summary>Real seconds for ten reps: the same pace as a player's set.</summary>
        public const float SetSeconds = 25f;
        /// <summary>Each finished set brings this many hours of growth forward.</summary>
        public const float GrowthHoursPerSet = 3f;
        public const float WaitSeconds = 60f;
        public const float FirstHour = 9f, LastHour = 19f;
        /// <summary>Members don't set off when a customer's order is due within this many game hours.</summary>
        public const float ClearBeforeOrderHours = 3f;

        /// <summary>When a member turns up: spread over the day, and at another time tomorrow.</summary>
        public static float VisitHour(int customer, int day) => FirstHour + Mathf.Repeat(customer * 2.7f + day * 1.9f, 8f);

        public static bool TimeToTrain(int customer, int day, int lastWorkout, double hour) =>
            day > lastWorkout && hour >= VisitHour(customer, day) && hour < LastHour;

        /// <summary>The heaviest weight this strength (0-1) can lift.</summary>
        public static int LoadFor(float strength)
        {
            for (int load = YardGym.LoadCount - 1; load > 0; load--)
                if (YardGym.CanLift(load, strength)) return load;
            return 0;
        }

        // ---------------------------------------------------------------- the floor

        const float WingHalf = 3.5f, Lane = 2.6f, Floor = .04f;
        static readonly Vector3[] Waiting =
        {
            new(-2.6f,Floor,1.7f), new(2.6f,Floor,1.7f), new(-3.3f,Floor,-.2f), new(3.1f,Floor,-.2f), new(-3f,Floor,-2f)
        };

        /// <summary>On the pavement outside the front door.</summary>
        public static Vector3 Street(float mainDepth) => new(0,Floor,mainDepth + WingHalf + 1.2f);
        /// <summary>Where the aisle meets the training wing, in front of reception.</summary>
        public static Vector3 Corner => new(0,Floor,Lane);
        public static Vector3 WaitingSpot(int index) => Waiting[(index % Waiting.Length + Waiting.Length) % Waiting.Length];
        public static Vector3 Stand(Exercise exercise) => exercise == Exercise.BenchPress
            ? new Vector3(5.67f,Floor,.95f) : new Vector3(-6.31f,Floor,.46f);

        /// <summary>The walk between two places in the wing: out to the clear lane, along it, and in again.</summary>
        public static Vector3[] Route(Vector3 from, Vector3 to) =>
            new[] { new Vector3(from.x,Floor,Lane), new Vector3(to.x,Floor,Lane), to };

        // ---------------------------------------------------------------- wellness inspections

        public const float WarningSeconds = 60f, RoundSeconds = 24f, LeaveSeconds = 14f, ApproachSeconds = 8f;
        public const int FinePerMember = 60, FineForGoods = 100;
        public const float HeatPerMember = 4f, HeatForGoods = 10f, CleanRelief = 6f;

        public static float InspectionHour(int day) => 10f + Mathf.Repeat(day * 3.7f, 7f);

        public static bool InspectionDue(int day, int nextDay, double hour) =>
            nextDay > 0 && day >= nextDay && hour >= InspectionHour(day) && hour < 18;

        public static int NextInspectionDay(int day, float roll) => day + 3 + Mathf.Clamp((int)(roll * 3), 0, 2);

        public static int Fine(int bigMembers, bool goods, float multiplier, int cash) => Mathf.Clamp(
            Mathf.RoundToInt((Math.Max(0, bigMembers) * FinePerMember + (goods ? FineForGoods : 0)) * Mathf.Max(0, multiplier)),
            0, Math.Max(0, cash));

        /// <summary>Where the inspector is, <paramref name="seconds"/> after walking in (negative: still on the way).</summary>
        public static Vector3 InspectorAt(float seconds, float mainDepth)
        {
            var street = Street(mainDepth);
            var away = street + new Vector3(-6f,0,4f);
            var bench = new Vector3(4.2f,Floor,2.2f);
            var rack = new Vector3(-4.6f,Floor,2.2f);
            // Two real pauses: a long look at the bench, and another at the dumbbells.
            ReadOnlySpan<(float time, Vector3 at)> round = stackalloc[]
            {
                (-ApproachSeconds,away), (0f,street), (8f,Corner), (10.5f,bench), (14f,bench), (18f,rack),
                (22f,rack), (RoundSeconds,Corner), (RoundSeconds+8f,street), (RoundSeconds+LeaveSeconds,away)
            };
            if (seconds <= round[0].time) return round[0].at;
            for (int i = 1; i < round.Length; i++)
                if (seconds < round[i].time)
                    return Vector3.Lerp(round[i-1].at,round[i].at,
                        Mathf.InverseLerp(round[i-1].time,round[i].time,seconds));
            return away;
        }
    }
}
