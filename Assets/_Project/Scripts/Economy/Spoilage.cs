namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Spoilage maths. A container has a spoil rate (1 = normal, 0.25 = a fridge, four times slower).
    /// A stack stores the game time at which it spoils at its current container's rate; moving it
    /// to a container with another rate rescales the time it has left.
    /// </summary>
    public static class Spoilage
    {
        public const float NormalRate = 1f;

        /// <summary>Spoil time for a freshly bought product placed in a container with this rate.</summary>
        public static double SpoilTimeForNew(double now, float shelfLifeDays, float rate) =>
            now + shelfLifeDays / ClampRate(rate);

        /// <summary>Spoil time after moving a stack from a container with one rate to another.</summary>
        public static double Rebase(double spoilAt, double now, float fromRate, float toRate)
        {
            // "Fresh days" left at normal speed. Negative once spoiled, so a spoiled stack stays spoiled.
            var freshDaysLeft = (spoilAt - now) * ClampRate(fromRate);
            return now + freshDaysLeft / ClampRate(toRate);
        }

        public static bool IsSpoiled(in ItemStack stack, double now) => !stack.IsEmpty && now >= stack.SpoilAt;

        /// <summary>Fresh days left at normal speed (0 when spoiled).</summary>
        public static double FreshDaysLeft(in ItemStack stack, double now, float rate)
        {
            if (stack.IsEmpty)
                return 0;
            var left = (stack.SpoilAt - now) * ClampRate(rate);
            return left > 0 ? left : 0;
        }

        static float ClampRate(float rate) => rate < 0.0001f ? 0.0001f : rate;
    }
}
