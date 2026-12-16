using System;

namespace ProteinUnderground.Regime
{
    public enum PasteResult : byte
    {
        Ok,
        NoSuchBillboard,
        AlreadyOurs,
        TooFar,
        NotEnoughMoney,
        Busy,
    }

    /// <summary>
    /// Crew posters, pure: the crew pastes its own slogans over the regime's billboards. Each one up makes the street less loyal to
    /// the regime but warms the district, until the Ministry's painters cover it. Random numbers come in as 0-1 rolls.
    /// </summary>
    public static class PosterRules
    {
        /// <summary>Billboards are a bit each in an int.</summary>
        public const int MaxPosters = 31;

        public static bool IsCrew(int mask, int index) => index >= 0 && index < MaxPosters && (mask & (1 << index)) != 0;

        public static int With(int mask, int index, bool crew) =>
            index < 0 || index >= MaxPosters ? mask : crew ? mask | (1 << index) : mask & ~(1 << index);

        public static int Count(int mask)
        {
            var count = 0;
            for (var m = (uint)mask; m != 0; m &= m - 1)
                count++;
            return count;
        }

        /// <summary>Multiplies how loyal passers-by are to the regime (and so how often they report you).</summary>
        public static float LoyaltyFactor(int posters, RegimeSettings s) =>
            s == null ? 1f : Math.Max(s.PosterLoyaltyFloor, 1f - Math.Max(0, posters) * s.PosterLoyaltyDrop);

        /// <summary>District heat per game hour from the crew posters up.</summary>
        public static float HeatPerHour(int posters, RegimeSettings s) => s == null ? 0f : Math.Max(0, posters) * s.PosterHeatPerHour;

        /// <summary>Game hours until the painters cover a new poster: sooner when the district is hot.</summary>
        public static float PaintHours(float roll, float districtHeat, RegimeSettings s)
        {
            var min = Math.Min(s.PaintMinHours, s.PaintMaxHours);
            var max = Math.Max(s.PaintMinHours, s.PaintMaxHours);
            var hours = min + (max - min) * Clamp01(roll);
            return hours * (1f - s.PaintHeatHaste * Clamp01(districtHeat / 100f));
        }

        public static PasteResult CanPaste(int mask, int index, int count, float distance, float reach, int cash, RegimeSettings s)
        {
            if (index < 0 || index >= count || index >= MaxPosters)
                return PasteResult.NoSuchBillboard;
            if (IsCrew(mask, index))
                return PasteResult.AlreadyOurs;
            if (distance > reach)
                return PasteResult.TooFar;
            return cash < s.PosterCost ? PasteResult.NotEnoughMoney : PasteResult.Ok;
        }

        /// <summary>The crew slogan a billboard shows: each board its own, so a street of them reads like a campaign.</summary>
        public static string CrewSlogan(int index, RegimeSettings s) =>
            s == null || s.CrewSlogans == null || s.CrewSlogans.Length == 0 ? "PROTEIN BUILDS\nREBELLION!"
                : s.CrewSlogans[Math.Abs(index) % s.CrewSlogans.Length];

        /// <summary>The painters' text when they cover a poster at this place.</summary>
        public static string PaintedOverText(int index, string place, RegimeSettings s)
        {
            var texts = s?.PaintedOverTexts;
            var text = texts == null || texts.Length == 0 ? "Ministry Painting Dept.: your poster at {place} is gone." : texts[Math.Abs(index) % texts.Length];
            return text.Replace("{place}", place);
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
