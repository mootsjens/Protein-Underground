namespace ProteinUnderground.Sales
{
    /// <summary>What a regular gives you at the end of their story (0.1.34).</summary>
    public enum ArcGift : byte
    {
        None,
        Cash,
        Reputation,
        CoolDistrict,
    }

    /// <summary>The regulars' stories (pure): a beat each time loyalty passes the next threshold, one at a time.</summary>
    public static class ArcRules
    {
        /// <summary>The beat to tell now (0-based), or -1.</summary>
        public static int NextBeat(int loyalty, int told, int[] thresholds, int lines)
        {
            if (thresholds == null || told < 0 || told >= lines || told >= thresholds.Length)
                return -1;
            return loyalty >= thresholds[told] ? told : -1;
        }

        /// <summary>The same, when each beat also needs the regular to have grown this much on your product.</summary>
        public static int NextBeat(int loyalty, int told, int[] thresholds, int lines, float muscle, int[] muscleNeeded)
        {
            var beat = NextBeat(loyalty, told, thresholds, lines);
            return beat >= 0 && muscle < MuscleFor(beat, muscleNeeded) ? -1 : beat;
        }

        /// <summary>Muscle the beat needs; 0 when the list has no entry for it.</summary>
        public static int MuscleFor(int beat, int[] muscleNeeded) =>
            muscleNeeded != null && beat >= 0 && beat < muscleNeeded.Length ? muscleNeeded[beat] : 0;

        /// <summary>Loyal enough for the next beat, but not big enough yet (for the contacts list).</summary>
        public static bool WaitingToGrow(int loyalty, int told, int[] thresholds, int lines, float muscle, int[] muscleNeeded) =>
            NextBeat(loyalty, told, thresholds, lines) >= 0 && NextBeat(loyalty, told, thresholds, lines, muscle, muscleNeeded) < 0;

        /// <summary>The size text to send now (0-based), or -1: one step at a time, as their muscle from you passes each threshold.</summary>
        public static int NextSize(float muscle, int told, int[] thresholds, int lines)
        {
            if (thresholds == null || told < 0 || told >= lines || told >= thresholds.Length)
                return -1;
            return muscle >= thresholds[told] ? told : -1;
        }

        /// <summary>Quite jacked: the size text at 75 muscle, a player's Buff, has been sent. It counts from then on, also when they shrink.</summary>
        public const int JackedSize = 3;
        public const float JackedMuscle = 75f;

        public static bool IsJacked(in CustomerState state) => state.Known && state.Size >= JackedSize;

        public static bool IsLast(int beat, int lines) => lines > 0 && beat == lines - 1;

        /// <summary>The gift, in brackets after the last text.</summary>
        public static string GiftLine(ArcGift gift, int amount)
        {
            switch (gift)
            {
                case ArcGift.Cash: return $" (+${amount} crew cash)";
                case ArcGift.Reputation: return $" (+{amount} rep)";
                case ArcGift.CoolDistrict: return $" (district heat -{amount})";
                default: return string.Empty;
            }
        }
    }
}
