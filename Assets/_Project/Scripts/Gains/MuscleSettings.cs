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

        [Header("Juiced: past the max (steroids)")]
        [Tooltip("How far past MaxMuscle steroids can take a player. Training and food still stop at MaxMuscle. Buyers use " +
                 "BuyerGrowth.Limit (150).")]
        [Min(0f)] public float JuicedExtraMuscle = 50f;
        [Tooltip("Muscle above MaxMuscle fades this many times faster than normal: the juice wears off.")]
        [Min(1f)] public float JuicedDecayMultiplier = 3f;
        [Tooltip("Officers' suspicion speed at the very top of the juiced range (SuspicionAtMaxMuscle applies at MaxMuscle).")]
        [Min(1f)] public float SuspicionAtJuicedLimit = 3.5f;

        [Header("Anger (hidden, 0-100): steroids fill it")]
        [Tooltip("Anger lost per game hour, for players and buyers.")]
        [Min(0f)] public float AngerFadePerHour = 1f;
        [Tooltip("Anger at which someone becomes Grumpy, Angry and Raging.")]
        public float[] AngerThresholds = { 25f, 50f, 75f };

        [Header("What anger does to a player")]
        [Tooltip("Above this, no delicate work: packing, blending, pouring at the sink, cooking at the lab.")]
        public float DelicateWorkAnger = 50f;
        [Tooltip("Above this, you can only deal with people who are this angry too.")]
        public float DealAnger = 60f;
        [Tooltip("Above this you shake, and officers notice you faster (even empty-handed).")]
        public float ShakeAnger = 75f;
        [Min(1f)] public float ShakeSuspicionMultiplier = 1.75f;
        [Tooltip("At full anger you lose control for this many real seconds.")]
        [Min(1f)] public float LoseControlSeconds = 40f;
        [Tooltip("Sprint speed while out of control.")]
        [Min(1f)] public float LoseControlSprintMultiplier = 1.35f;
        [Tooltip("An officer who tries to stop you while you're out of control is flattened for this many seconds.")]
        [Min(0f)] public float KnockdownSeconds = 6f;
        [Tooltip("District heat for each officer you flatten.")]
        [Min(0f)] public float KnockdownHeat = 5f;
        [Tooltip("Anger left once it's over: the crash.")]
        [Min(0f)] public float CrashAnger = 40f;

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
        [Tooltip("Muscle a buyer gains per game hour while working through what you sold them. How much and how long it lasts is set per product.")]
        [Min(0.01f)] public float BuyerGrowthPerHour = 2f;

        [Header("Toned")]
        [Min(0)] public int ExtraBackpackSlots = 2;
        [Min(1f)] public float SprintMultiplier = 1.15f;
        [Tooltip("Officers' suspicion of a Toned player builds this much faster.")]
        [Min(1f)] public float SuspicionMultiplier = 1.35f;
        [Tooltip("However big you are: at full muscle, officers' suspicion builds this many times faster (and they come for you " +
                 "that much sooner). It scales with your muscle; a Toned player never gets less than the Toned multiplier above.")]
        [Min(1f)] public float SuspicionAtMaxMuscle = 2.5f;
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
