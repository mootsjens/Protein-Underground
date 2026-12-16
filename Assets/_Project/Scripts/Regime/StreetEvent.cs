using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Regime
{
    /// <summary>
    /// Something going on in the Burrows for one day (0.1.33): a parade, a drizzle, quota day at the Ministry. It's announced in the
    /// residents' group chat in the morning and works like a one-day decree, with the same kinds of effects.
    /// </summary>
    [Serializable]
    public class StreetEvent
    {
        public string Id = "event";
        public string Title = "EVENT";
        [Tooltip("The morning text in the residents' chat.")]
        [TextArea(2, 4)] public string Text = string.Empty;

        [Header("Effects, for the day (like a decree's)")]
        public List<ProductDecreeEffect> ProductEffects = new List<ProductDecreeEffect>();
        public List<CoverDecreeEffect> CoverEffects = new List<CoverDecreeEffect>();
        [Range(-1f, 23.5f)] public float CurfewHour = -1f;
        [Min(0)] public int ExtraOfficers;
        [Min(0f)] public float SuspicionMultiplier = 1f;
        [Min(0f)] public float FineMultiplier = 1f;
        [Min(0f)] public float NoiseMultiplier = 1f;
        [Min(0f)] public float OrderChanceMultiplier = 1f;

        [NonSerialized] DecreeDefinition m_AsDecree;

        /// <summary>The event as a decree, so <see cref="RegimeModifiers"/> counts it with the real ones. Made once, not saved.</summary>
        public DecreeDefinition AsDecree()
        {
            if (m_AsDecree != null)
                return m_AsDecree;
            m_AsDecree = ScriptableObject.CreateInstance<DecreeDefinition>();
            m_AsDecree.hideFlags = HideFlags.DontSave;
            m_AsDecree.Id = "event_" + Id;
            m_AsDecree.DisplayName = Title;
            m_AsDecree.ProductEffects = ProductEffects ?? new List<ProductDecreeEffect>();
            m_AsDecree.CoverEffects = CoverEffects ?? new List<CoverDecreeEffect>();
            m_AsDecree.CurfewHour = CurfewHour;
            m_AsDecree.ExtraOfficers = ExtraOfficers;
            m_AsDecree.SuspicionMultiplier = SuspicionMultiplier;
            m_AsDecree.FineMultiplier = FineMultiplier;
            m_AsDecree.NoiseMultiplier = NoiseMultiplier;
            m_AsDecree.OrderChanceMultiplier = OrderChanceMultiplier;
            m_AsDecree.Trigger = DecreeTrigger.None;
            m_AsDecree.BaseWeight = 0f;
            return m_AsDecree;
        }
    }

    /// <summary>Which street event happens on a day (pure). Seeded like the day's trend, so a loaded game gets the same one.</summary>
    public static class StreetEventRules
    {
        public const int None = -1;

        /// <summary>The event on <paramref name="day"/>: none before <paramref name="firstDay"/>, sometimes none, never yesterday's.</summary>
        public static int Pick(int day, int seed, int count, float chance, int firstDay)
        {
            if (count <= 0 || day < firstDay)
                return None;
            // Replayed from the first day: a day that moved to the next event changes what the day after has to avoid.
            var pick = None;
            for (var d = firstDay; d <= day; d++)
            {
                var yesterday = pick;
                pick = PickOne(d, seed, count, chance);
                if (pick != None && pick == yesterday && count > 1)
                    pick = (pick + 1) % count;
            }
            return pick;
        }

        static int PickOne(int day, int seed, int count, float chance)
        {
            var random = new System.Random(unchecked(day * 6151 + seed * 92821 + 31));
            if (random.NextDouble() >= chance)
                return None;
            return random.Next(count);
        }

        /// <summary>The morning text: what's going on, then what it means, in brackets.</summary>
        public static string Announcement(StreetEvent e, float normalCurfew) =>
            e == null ? string.Empty : $"{e.Text}\n({string.Join(" · ", RegimeModifiers.Describe(e.AsDecree(), normalCurfew))})";
    }
}
