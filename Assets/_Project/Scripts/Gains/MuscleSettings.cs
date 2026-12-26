using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    public enum MuscleStage : byte
    {
        Noodle,
        Wiry,
        Toned,
        Buff,
        Unit,
    }

    [Serializable]
    public class ConsumeGain
    {
        public ProductDefinition Product;
        [Tooltip("Muscle straight away from one unit. Only for doses (steroids): food counts as protein and grows you overnight.")]
        [Min(0f)] public float Gain;
        [Tooltip("What the HUD says, e.g. \"eat a dozen eggs\".")]
        public string Verb = "eat 1";
    }

    /// <summary>All tuning for muscle: training, eating, growing overnight, decay and the perks.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Muscle Settings", fileName = "MuscleSettings")]
    public class MuscleSettings : ScriptableObject
    {
        [Header("Muscle (0-100)")]
        [Min(1f)] public float MaxMuscle = 100f;
        [Tooltip("Reach these for the perks: Wiry, Toned, Buff, and at full muscle an Absolute Unit.")]
        public float WiryAt = 25f;
        public float TonedAt = 50f;
        public float BuffAt = 75f;
        [Tooltip("A perk is only lost this far below its mark, so a normal day's fading does not take it away.")]
        [Min(0f)] public float StageSlack = 6f;
        [Tooltip("Muscle lost per game hour.")]
        [Min(0f)] public float DecayPerGameHour = 0.1f;

        [Header("Juiced: past the max (steroids)")]
        [Tooltip("How far past MaxMuscle steroids can take a player. Training and food still stop at MaxMuscle. Buyers use " +
                 "BuyerGrowth.Limit (150).")]
        [Min(0f)] public float JuicedExtraMuscle = 50f;
        [Tooltip("Muscle above MaxMuscle fades this many times faster than normal: the juice wears off.")]
        [Min(1f)] public float JuicedDecayMultiplier = 12f;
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
        [Tooltip("Training for ten clean yard reps at the standard weight. It turns into muscle overnight, if there is protein for it.")]
        [Min(0f)] public float GainPerSet = 8f;
        [Tooltip("A garage set takes no skill, so it counts for this share of that.")]
        [Range(0f, 1f)] public float GarageSetShare = 0.5f;

        [Header("Growing overnight: the smaller of today's training and today's protein, up to the limit")]
        [Tooltip("The most muscle one night can add for a beginner. It is also the most training and protein that count in a day.")]
        [Min(0f)] public float NightLimitAtStart = 16f;
        [Tooltip("The same at full muscle: the bigger you are, the slower it goes.")]
        [Min(0f)] public float NightLimitAtMax = 10f;

        [Header("Eating your own product (protein per unit is the product's BuyerMuscle, the same as for customers)")]
        public List<ConsumeGain> ConsumeGains = new List<ConsumeGain>();
        [Tooltip("Protein for a product without a BuyerMuscle.")]
        [Min(0f)] public float DefaultConsumeGain = 1f;

        [Header("Buyers (customers and citizens you sell to)")]
        [Tooltip("Muscle a buyer gains per game hour while working through what you sold them. How much and how long it lasts is set per product.")]
        [Min(0.01f)] public float BuyerGrowthPerHour = 2f;

        [Header("Wiry (25)")]
        [Min(1f)] public float SprintMultiplier = 1.15f;

        [Header("Toned (50)")]
        [Min(0)] public int ExtraBackpackSlots = 2;
        [Tooltip("Officers' suspicion of a Toned player builds this much faster.")]
        [Min(1f)] public float SuspicionMultiplier = 1.35f;
        [Tooltip("However big you are: at full muscle, officers' suspicion builds this many times faster (and they come for you " +
                 "that much sooner). It scales with your muscle; a Toned player never gets less than the Toned multiplier above.")]
        [Min(1f)] public float SuspicionAtMaxMuscle = 2.5f;
        [Tooltip("Customers haggle less with a Toned dealer: payment is raised by this share.")]
        [Range(0f, 1f)] public float DealBonus = 0.1f;

        [Header("Buff (75)")]
        [Tooltip("People you offer goods to are this much less likely to report you.")]
        [Range(0f, 1f)] public float FewerReports = 0.5f;

        [Header("Absolute Unit (full muscle)")]
        [Tooltip("Replaces the Toned share: nobody haggles with a wardrobe.")]
        [Range(0f, 1f)] public float UnitDealBonus = 0.2f;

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
