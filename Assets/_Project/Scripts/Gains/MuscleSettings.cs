using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    public enum MuscleStage : byte
    {
        Noodle,
        Toned,
    }

    [Serializable]
    public class ConsumeGain
    {
        public ProductDefinition Product;
        [Tooltip("Muscle for eating or drinking one unit.")]
        [Min(0f)] public float Gain = 1.5f;
        [Tooltip("What the HUD says, e.g. \"eat 1 egg\".")]
        public string Verb = "eat 1";
    }

    /// <summary>All tuning for muscle: training, eating, decay and what being Toned does.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Muscle Settings", fileName = "MuscleSettings")]
    public class MuscleSettings : ScriptableObject
    {
        [Header("Muscle (0-100)")]
        [Min(1f)] public float MaxMuscle = 100f;
        [Tooltip("Reach this to become Toned.")]
        public float TonedAt = 50f;
        [Tooltip("A Toned player drops back to Noodle below this (a little lower, so the stage does not flicker).")]
        public float NoodleBelow = 44f;
        [Tooltip("Muscle lost per game hour.")]
        [Min(0f)] public float DecayPerGameHour = 0.4f;

        [Header("Training at the garage and Big Ron's yard")]
        [Tooltip("Game minutes for one set at any training station.")]
        [Min(1f)] public float SetGameMinutes = 30f;
        [Tooltip("Muscle for a full garage set or ten clean yard reps at the standard weight.")]
        [Min(0f)] public float GainPerSet = 8f;

        [Header("Eating your own product")]
        public List<ConsumeGain> ConsumeGains = new List<ConsumeGain>();
        [Tooltip("For a product not in the list.")]
        [Min(0f)] public float DefaultConsumeGain = 1f;

        [Header("Buyers (customers and citizens you sell to)")]
        [Tooltip("Muscle a buyer gains per game hour while working through what you sold them.")]
        [Min(0.01f)] public float BuyerGrowthPerHour = 2f;
        [Tooltip("Game hours a buyer keeps their gains after the last of the supply is used up.")]
        [Min(0f)] public float BuyerShrinkGraceHours = 24f;
        [Tooltip("Muscle a buyer loses per game hour after that, until they are back to their own build.")]
        [Min(0f)] public float BuyerShrinkPerHour = 0.5f;

        [Header("Toned")]
        [Min(0)] public int ExtraBackpackSlots = 2;
        [Min(1f)] public float SprintMultiplier = 1.15f;
        [Tooltip("Officers' suspicion of a Toned player builds this much faster.")]
        [Min(1f)] public float SuspicionMultiplier = 1.35f;
        [Tooltip("Customers haggle less with a Toned dealer: payment is raised by this share.")]
        [Range(0f, 1f)] public float DealBonus = 0.1f;

        public ConsumeGain GainFor(ProductDefinition product)
        {
            foreach (var gain in ConsumeGains)
            {
                if (gain != null && gain.Product == product)
                    return gain;
            }
            return null;
        }
    }
}
