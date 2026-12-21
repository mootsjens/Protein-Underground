using System;

namespace ProteinUnderground.Raids
{
    // The crew gets one response per check. Each pair of bits records pending, passed or missed.
    public static class InspectionRules
    {
        public const int Storage = 0, Floorboards = 1, Bags = 2, Count = 3;
        public const int Pending = 0, Passed = 1, Missed = 2;

        public static int Stage(double left, double duration) =>
            left <= 0 || duration <= 0 ? Count : left <= duration / 3 ? Bags :
            left <= 2 * duration / 3 ? Floorboards : Storage;

        public static double WindowLeft(int stage, double left, double duration) =>
            Math.Max(0, left - (Count - 1 - stage) * duration / Count);

        // Ordered samples without replacement from four poses. No repeated cue on a held pose.
        public static int Cue(int pattern, int stage)
        {
            int first = pattern % 4;
            if (stage == Storage) return first;
            int second = (first + 1 + pattern / 4 % 3) % 4;
            if (stage == Floorboards) return second;
            int third = pattern / 12;
            if (third >= Math.Min(first,second)) third++;
            if (third >= Math.Max(first,second)) third++;
            return third;
        }

        // Advance before applying any side effects. Repeated ticks and forced day-end cannot charge twice.
        public static bool TryComplete(ref int completed, int due, out int check)
        {
            check = completed;
            if (completed >= Count || completed >= due) return false;
            completed++;
            return true;
        }

        public static int Result(int answers, int stage) => (answers >> (2 * stage)) & 3;

        public static int Answer(int answers, int stage, bool correct)
        {
            if (stage < 0 || stage >= Count || Result(answers,stage) != Pending) return answers;
            return answers | ((correct ? Passed : Missed) << (2 * stage));
        }

        // Only disguised stacks roll for protection. Loose goods are still taken.
        public static float CoverRoll(float roll, int answers) =>
            Result(answers, Storage) == Passed ? Math.Max(0f, roll - .25f) : roll;

        public static float BoardRisk(float risk, int answers) =>
            Result(answers, Floorboards) == Passed ? 0f : risk;

        public static int Fine(int normal, int answers) =>
            Result(answers, Bags) == Passed ? normal - normal / 2 : normal;
    }
}
