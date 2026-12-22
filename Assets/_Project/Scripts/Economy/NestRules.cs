namespace ProteinUnderground.Economy
{
    public enum NestAnswer : byte { Taken, NoRoom, TooFar, Empty, Invalid }

    /// <summary>Pure rules for the two places in the game where eggs are free: Edda's henhouse and the ducks' islet in the park.</summary>
    public static class NestRules
    {
        public const int Count = 2;
        /// <summary>Eggs come by the dozen.</summary>
        public const int Dozens = 1;

        /// <summary>Days until a nest is full again: the hens lay every night, the ducks take their time.</summary>
        public static int DaysToRefill(int nest) => nest == World.EggNest.DuckNest ? 2 : 1;

        public static bool Ready(int day, int readyDay) => day >= readyDay;

        public static int NextDay(int day, int nest) => day + DaysToRefill(nest);
    }
}
