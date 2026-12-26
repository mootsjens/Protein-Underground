using System;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>How far Protein Liberation Day is. Saves hold the number: only add to the end.</summary>
    public enum LiberationStage : byte
    {
        /// <summary>No notice on the table yet.</summary>
        None,
        /// <summary>The notice is up: it starts at the next noon.</summary>
        Posted,
        /// <summary>From the fountain to the gate, calling people out of their houses.</summary>
        March,
        /// <summary>The officers have given in: everybody walks onto the Ministry's square.</summary>
        Square,
    }

    /// <summary>
    /// Protein Liberation Day (pure, testable): when it starts, what one flex does, how the officers at the gate give in, and where
    /// everybody stands. Nobody can lose it, so every number only decides how long it takes.
    /// </summary>
    public static class LiberationRules
    {
        /// <summary>Portions on the long table before the crowd is fed.</summary>
        public const int Portions = 20;
        /// <summary>Officers in the line across the gate.</summary>
        public const int Line = 6;
        /// <summary>Seconds before the same player's next flex counts.</summary>
        public const float FlexRest = 1.2f;
        /// <summary>How close to an officer you have to be to flex at them.</summary>
        public const float LineReach = 8f;
        /// <summary>What an officer can take. Food is worth all of it.</summary>
        public const int Resolve = 2;

        /// <summary>The line across the Ministry's gate, on the Maple Square side, and how far the crowd comes up to it.</summary>
        public static readonly Vector3 Gate = new(-24.4f, 0f, Ministry.Axis);
        public const float CrowdStop = -21.4f;

        const double k_Morning = 7.0 / 24.0, k_Noon = 0.5;

        /// <summary>Noon tomorrow. After midnight, tomorrow is still the day that hasn't started yet.</summary>
        public static double NoonTomorrow(double now) => Math.Floor(now - k_Morning + 1e-9) + 1 + k_Noon;

        /// <summary>The town knows, there's proof, there's dinner, and every regular is jacked enough to stand up to an officer.</summary>
        public static bool Ready(bool told, bool steak, int portions, int jacked, int regulars) =>
            told && steak && portions >= Portions && regulars > 0 && jacked >= regulars;

        /// <summary>Food, and nothing you'd need a needle for.</summary>
        public static bool IsFood(string productId, bool contraband) => contraband && productId is not ("peptides" or "steroids" or "syringes" or null);

        /// <summary>How many people one flex brings out: three, and one more for every 40 muscle.</summary>
        public static int Called(float muscle, int left) => Mathf.Clamp(3 + Mathf.FloorToInt(Mathf.Max(0f, muscle) / 40f), 0, Mathf.Max(0, left));

        /// <summary>How big the crowd has to be before an officer gets nervous.</summary>
        public static int Needed(int town) => Mathf.CeilToInt(town * 0.35f);

        /// <summary>How much of an officer's resolve one flex takes: all of it with most of the town behind you.</summary>
        public static int FlexPower(int crowd, int town) => crowd < Needed(town) ? 0 : crowd >= Mathf.CeilToInt(town * 0.8f) ? Resolve : 1;

        /// <summary>Where the number i person of the crowd stands, from the middle of it: a sunflower, so it grows evenly.</summary>
        public static Vector3 Spot(int i)
        {
            const float golden = 2.39996323f;
            var r = 0.85f * Mathf.Sqrt(i + 0.6f);
            return new Vector3(Mathf.Cos(i * golden) * r, 0f, Mathf.Sin(i * golden) * r);
        }

        /// <summary>The middle of the crowd: behind whoever leads, away from the gate.</summary>
        public static Vector3 Middle(Vector3 leader, int crowd)
        {
            var way = Gate - leader;
            way.y = 0f;
            var ahead = way.sqrMagnitude > 1f ? way.normalized : Vector3.left;
            return leader - ahead * (1.6f + 0.85f * Mathf.Sqrt(Mathf.Max(1, crowd)));
        }

        /// <summary>Nobody walks up to the officers before you do.</summary>
        public static Vector3 Hold(Vector3 spot)
        {
            // Only round the gate itself: the Burrows are partly further west.
            if (spot.z > 100f && spot.x < CrowdStop && spot.x > Ministry.East - 4f)
                spot.x = CrowdStop;
            return spot;
        }

        /// <summary>On the Ministry's square, in rows in front of the statue, with a way through the middle.</summary>
        public static Vector3 SquareSpot(int i)
        {
            const int across = 10;
            int row = i / across, col = i % across;
            // From the middle outwards, so a small crowd doesn't stand to one side.
            var side = (col & 1) == 0 ? -1 : 1;
            return new Vector3(-43.5f + row * 1.7f, 0f, Ministry.Axis + side * (1.3f + (col / 2) * 1.45f) + (row & 1) * 0.4f);
        }

        /// <summary>The place of officer i of n in the line.</summary>
        public static Vector3 LineSpot(int i, int n) => Gate + Vector3.forward * ((i - (n - 1) / 2f) * 0.95f);

        /// <summary>At the top of the screen, or null.</summary>
        public static string Banner(LiberationStage stage, bool today, int crowd, int town, int line, bool dog) => stage switch
        {
            LiberationStage.Posted => today ? "Protein Liberation Day. Be in Maple Square at noon." : null,
            LiberationStage.March when crowd < Needed(town) => $"THE MARCH: {crowd} of {town} people. Flex by the houses to call them out.",
            LiberationStage.March when dog => $"THE MARCH: {crowd} of {town} people. Flex at the police dog by the Ministry's gate, or feed him.",
            LiberationStage.March => $"THE MARCH: {crowd} of {town} people. {line} {(line == 1 ? "officer" : "officers")} left at the gate: flex at them, or feed them.",
            LiberationStage.Square => "THE GATE IS YOURS. Onto the Minister's square!",
            _ => null,
        };

        /// <summary>At the end of Ron's chat, once the chapters are done.</summary>
        public static string Story(LiberationStage stage, bool marched) => stage switch
        {
            LiberationStage.Posted => "Protein Liberation Day starts at noon. Be in Maple Square.",
            LiberationStage.March or LiberationStage.Square => "It's today. Put the phone away.",
            _ => marched ? "The town marched, and Thyme hid behind his curtains. To march again, nail a new notice to the long table in Maple Square."
                : "Nail the notice to the long table in Maple Square. You choose the day.",
        };
    }

    [Serializable]
    public class LiberationSave
    {
        /// <summary>The products on the long table, a number per portion.</summary>
        public System.Collections.Generic.List<int> Table = new();
        /// <summary>The notice is up, and the noon it's about (game time).</summary>
        public bool Posted;
        public double Noon;
        /// <summary>The crew has marched to the square before.</summary>
        public bool Marched;
    }
}
