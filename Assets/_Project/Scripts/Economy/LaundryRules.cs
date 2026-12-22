using System;
using Unity.Netcode;

namespace ProteinUnderground.Economy
{
    /// <summary>One washing machine at the laundrette: the dirty cash in it and when it comes out clean (0 = empty).</summary>
    [Serializable]
    public struct LaundryLoad : INetworkSerializable, IEquatable<LaundryLoad>
    {
        public int Dirty;
        public double ReadyAt;

        public bool IsEmpty => Dirty <= 0;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Dirty);
            serializer.SerializeValue(ref ReadyAt);
        }

        public bool Equals(LaundryLoad other) => Dirty == other.Dirty && ReadyAt.Equals(other.ReadyAt);
    }

    public enum MachineState { Empty, Washing, Done }

    public enum LaundryAnswer { Loaded, Collected, StillWashing, NoCash, TooFar, Invalid }

    /// <summary>
    /// The Suds &amp; Duds laundrette (pure, testable). Dirty cash goes into a machine and comes out as clean NutriPay money a couple
    /// of game hours later, minus Wanda's cut. A laundrette can only plausibly take so much in a day: washing past that adds
    /// district heat, because the Ministry reads the takings.
    /// </summary>
    public static class LaundryRules
    {
        public static MachineState State(LaundryLoad load, double now) =>
            load.IsEmpty ? MachineState.Empty : now + 1e-9 >= load.ReadyAt ? MachineState.Done : MachineState.Washing;

        /// <summary>How much of the crew's cash fits in one wash.</summary>
        public static int LoadSize(int dirty, int maxLoad) => Math.Max(0, Math.Min(dirty, maxLoad));

        /// <summary>What comes out clean once Wanda has taken her cut. Decimal, so a 15% cut of $200 is exactly $30.</summary>
        public static int CleanFrom(int dirty, float cut) =>
            dirty <= 0 ? 0 : (int)Math.Floor(dirty * (1m - (decimal)Math.Clamp(cut, 0f, 1f)));

        /// <summary>Wanda's cut of a wash, in dollars.</summary>
        public static int Cut(int dirty, float cut) => Math.Max(0, dirty - CleanFrom(dirty, cut));

        /// <summary>District heat for a wash that takes the day's takings past the limit: one point per <paramref name="dollarsPerHeat"/>
        /// over it. Nothing while the day's washing stays under.</summary>
        public static float OverLimitHeat(int washedBefore, int amount, int dailyLimit, float dollarsPerHeat)
        {
            if (amount <= 0 || dollarsPerHeat <= 0)
                return 0f;
            var over = Math.Max(0, washedBefore + amount - Math.Max(0, dailyLimit)) - Math.Max(0, washedBefore - Math.Max(0, dailyLimit));
            return over / dollarsPerHeat;
        }

        /// <summary>Game time a wash put in now is done.</summary>
        public static double ReadyAt(double now, float hours) => now + Math.Max(0f, hours) / 24.0;
    }
}
