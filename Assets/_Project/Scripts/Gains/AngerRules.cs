using System;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    /// <summary>How angry someone is, in steps. Nobody sees the meter; these steps are what behaviour hooks on to.</summary>
    public enum AngerLevel : byte
    {
        Calm,
        Grumpy,
        Angry,
        Raging,
    }

    /// <summary>
    /// The hidden anger meter (0 to 100) for players and buyers. Steroids (<see cref="Economy.ProductDefinition.AngerPerUnit"/>)
    /// fill it, and it drains by itself over game time. It is stored as a value at a moment, so every machine works out the
    /// same anger from the shared game clock without per-frame writes. Pure, so it can be tested.
    /// </summary>
    public static class AngerRules
    {
        public const float Max = 100f;

        /// <summary>Anger at <paramref name="now"/> (game days), from <paramref name="value"/> at <paramref name="since"/>.</summary>
        public static float At(float value, double since, double now, float fadePerHour)
        {
            if (value <= 0f)
                return 0f;
            var hours = Math.Max(0.0, now - since) * 24.0;
            return Mathf.Clamp(value - (float)hours * Mathf.Max(0f, fadePerHour), 0f, Max);
        }

        /// <summary>Adds anger now: returns the new value, to be stored with <paramref name="now"/> as its moment.</summary>
        public static float Add(float value, double since, double now, float fadePerHour, float amount) =>
            Mathf.Clamp(At(value, since, now, fadePerHour) + Mathf.Max(0f, amount), 0f, Max);

        /// <summary>Anger for this many units of a product (0 for anything but steroids).</summary>
        public static float For(Economy.ProductDefinition product, int units) =>
            product == null ? 0f : product.AngerPerUnit * Mathf.Max(0, units);

        /// <summary>The step for a value, with the thresholds for Grumpy, Angry and Raging.</summary>
        public static AngerLevel LevelFor(float anger, float[] thresholds)
        {
            var level = AngerLevel.Calm;
            if (thresholds == null)
                return level;
            for (var i = 0; i < thresholds.Length && i < 3; i++)
            {
                if (anger >= thresholds[i])
                    level = (AngerLevel)(i + 1);
            }
            return level;
        }

        public static readonly float[] DefaultThresholds = { 25f, 50f, 75f };

        // ---------------------------------------------------------------- what it does to a player

        /// <summary>Packing, blending, pouring and cooking need steady hands.</summary>
        public static bool CanDoDelicateWork(float anger, bool outOfControl, MuscleSettings s) =>
            !outOfControl && (s == null || anger <= s.DelicateWorkAnger);

        /// <summary>Above the deal threshold you can only deal with someone just as wound up. Never while out of control.</summary>
        public static bool CanDeal(float playerAnger, float buyerAnger, bool outOfControl, MuscleSettings s) =>
            !outOfControl && (s == null || playerAnger <= s.DealAnger || buyerAnger > s.DealAnger);

        public static bool IsShaking(float anger, MuscleSettings s) => s != null && anger > s.ShakeAnger;

        /// <summary>How much faster officers' suspicion builds.</summary>
        public static float SuspicionMultiplier(float anger, MuscleSettings s) => IsShaking(anger, s) ? s.ShakeSuspicionMultiplier : 1f;

        /// <summary>How hard the camera shakes (degrees): from nothing at the shake threshold to a lot when out of control.</summary>
        public static float ShakeDegrees(float anger, bool outOfControl, MuscleSettings s)
        {
            if (outOfControl)
                return 2.5f;
            if (!IsShaking(anger, s))
                return 0f;
            return Mathf.Lerp(0.3f, 1.4f, Mathf.InverseLerp(s.ShakeAnger, Max, anger));
        }

        /// <summary>Full anger: you lose control.</summary>
        public static bool LosesControl(float anger) => anger >= Max - 0.01f;
    }
}
