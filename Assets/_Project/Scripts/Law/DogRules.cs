using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>Police dogs (pure): when they are out, and how quickly they smell what you're carrying. Packaging doesn't help.</summary>
    public static class DogRules
    {
        public const int MaxDogs = 3;
        /// <summary>From this much scent (0-1) the dog pulls towards you, and you hear about it.</summary>
        public const float Noticed = 0.15f;
        /// <summary>From here the officer stops walking and waits for his dog. Standing still near it is no way out.</summary>
        public const float Halt = 0.4f;
        /// <summary>Seconds a dog spends eating.</summary>
        public const float EatSeconds = 4f;

        static readonly string[] s_Names = { "Sergeant Sprout", "Corporal Courgette", "Constable Chickpea" };

        public static string Name(int dog) => s_Names[(dog % s_Names.Length + s_Names.Length) % s_Names.Length];

        /// <summary>Dogs out because of heat. Once out, they stay until it has dropped a bit below the level that brought them.</summary>
        public static int ForHeat(float districtHeat, float hottestPlayer, int outNow, HeatSettings s)
        {
            var dogs = 0;
            for (var n = 1; n <= 2; n++)
            {
                var level = (n - 1) * s.SecondDogHeat - (n <= outNow ? s.DogHeatMargin : 0f);
                if (districtHeat >= s.DogDistrictHeat + level || hottestPlayer >= s.DogPlayerHeat + level)
                    dogs = n;
            }
            return dogs;
        }

        public static int Total(int forHeat, int forDecrees) => Mathf.Clamp(forHeat + forDecrees, 0, MaxDogs);

        /// <summary>Wet compost and pond water drown out any protein. Nothing else does.</summary>
        public static bool Masks(HideKind hiding) => hiding is HideKind.Bin or HideKind.Pond;

        /// <summary>How strongly a dog smells this many banned units at this distance: 0 for nothing, about 1 close by.</summary>
        public static float Smell(int units, float distance, float range)
        {
            if (units <= 0 || range <= 0f || distance > range)
                return 0f;
            return Mathf.Lerp(1f, 0.35f, distance / range) * Mathf.Lerp(0.7f, 1.3f, (units - 1) / 11f);
        }

        /// <summary>Scent of one player (0-1) after <paramref name="seconds"/>.</summary>
        public static float StepScent(float scent, float smell, float seconds, HeatSettings s) =>
            Mathf.Clamp01(scent + (smell > 0f ? smell / Mathf.Max(0.1f, s.ScentSeconds) : -1f / Mathf.Max(0.1f, s.ScentFadeSeconds)) * seconds);
    }
}
