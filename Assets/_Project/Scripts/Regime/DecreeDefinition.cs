using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Regime
{
    /// <summary>What the team did that makes the Ministry more likely to pick a decree.</summary>
    public enum DecreeTrigger
    {
        None,
        ProductSold,
        CoversPacked,
        CurfewBreaks,
        DealsDone,
        Arrests,
    }

    [Serializable]
    public class ProductDecreeEffect
    {
        public ProductDefinition Product;
        [Tooltip("Granny Edda's price is multiplied by this.")]
        [Min(0.1f)] public float BuyPriceMultiplier = 1f;
        [Tooltip("Added to Edda's daily limit for this product (negative: fewer).")]
        public int DailyLimitChange;
        [Tooltip("Checkpoint chance and officer suspicion for this product are multiplied by this.")]
        [Min(0f)] public float SearchMultiplier = 1f;
    }

    [Serializable]
    public class CoverDecreeEffect
    {
        public CoverDefinition Cover;
        [Tooltip("The Ministry flag added per packed stack is multiplied by this.")]
        [Min(0f)] public float FlagPerUseMultiplier = 1f;
        [Tooltip("The price of the cover's groceries at the co-op is multiplied by this.")]
        [Min(0.1f)] public float PriceMultiplier = 1f;
    }

    /// <summary>
    /// One of Minister Basil Thyme's decrees: what he says, the poster that goes up, what the team did to
    /// deserve it, and what it changes (all as data).
    /// </summary>
    [CreateAssetMenu(menuName = "Protein Underground/Decree", fileName = "Decree")]
    public class DecreeDefinition : ScriptableObject
    {
        public string Id = "decree";
        public string DisplayName = "Decree";
        [TextArea(3, 8)] public string BroadcastText = "Citizens.";
        [Tooltip("Goes up on billboards and the square screen while the decree is active.")]
        public string PosterSlogan = "OBEY.";
        [Tooltip("Why the Ministry says it did this, when the crew caused it (said before the broadcast text). {count} = what the trigger " +
                 "counted since the last decree, {brand} = the crew's brand, {product} = the trigger product. Empty: the built-in line for this Id.")]
        [TextArea(2, 4)] public string Reason = string.Empty;
        [Tooltip("The reason when the crew did nothing to cause it. Empty: the built-in line for this Id.")]
        [TextArea(2, 4)] public string QuietReason = string.Empty;

        [Header("Why the Ministry picks it")]
        public DecreeTrigger Trigger = DecreeTrigger.None;
        [Tooltip("For ProductSold: which product.")]
        public ProductDefinition TriggerProduct;
        [Tooltip("Weight it always has.")]
        [Min(0f)] public float BaseWeight = 1f;
        [Tooltip("Extra weight for each unit sold, stack packed, curfew break, deal or arrest since the last decree.")]
        [Min(0f)] public float WeightPerTriggerEvent = 0.5f;

        [Header("Effects")]
        public List<ProductDecreeEffect> ProductEffects = new List<ProductDecreeEffect>();
        public List<CoverDecreeEffect> CoverEffects = new List<CoverDecreeEffect>();
        [Tooltip("Curfew starts at this hour while the decree is active (-1: no change). The earliest active one wins.")]
        [Range(-1f, 23.5f)] public float CurfewHour = -1f;
        [Tooltip("Extra officers on patrol.")]
        [Min(0)] public int ExtraOfficers;
        [Tooltip("Officers who walk a sniffer dog, on top of any the heat brings out.")]
        [Min(0)] public int PoliceDogs;
        [Tooltip("How fast officers get suspicious (below 1: friendlier).")]
        [Min(0f)] public float SuspicionMultiplier = 1f;
        [Tooltip("Fines are multiplied by this.")]
        [Min(0f)] public float FineMultiplier = 1f;
        [Tooltip("Dollars per stack packed at the workbench.")]
        [Min(0)] public int PackFeePerStack;
        [Tooltip("How far the blender carries (0.1.33; below 1: quieter).")]
        [Min(0f)] public float NoiseMultiplier = 1f;
        [Tooltip("Chance that a customer who'd order actually texts (0.1.33; below 1: fewer orders).")]
        [Min(0f)] public float OrderChanceMultiplier = 1f;

        [Header("Public order")]
        [Tooltip("Sprinting or cycling in public where an officer can see it raises heat (the Walk, Don't Run Act).")]
        public bool NoRunning;
        [Tooltip("At most this many players may stand together in public; more, in an officer's sight, raises heat (0: no limit).")]
        [Min(0)] public int AssemblyLimit;
        [Tooltip("Days the decree stays in force (0: until newer decrees push it out).")]
        [Min(0)] public int DurationDays;

        [Header("Fighting back")]
        [Tooltip("How the crew can force it out early. Auto: the built-in task for this Id (see RepealRules).")]
        public RepealTask RepealTask = RepealTask.Auto;
        [Tooltip("Posters to paste, good deals to do or snitch boxes to smash (0: the built-in number, or 2).")]
        [Min(0)] public int RepealGoal;
        [Tooltip("For a bribe: what the official wants (0: the built-in price, or $250).")]
        [Min(0)] public int RepealCost;
        [Tooltip("For a bribe: who takes the envelope. Empty: the built-in official.")]
        public string RepealOfficial = string.Empty;
        [Tooltip("What the Ministry says when it gives in. {decree} = the decree's name. Empty: the built-in line.")]
        [TextArea(2, 4)] public string RepealBroadcast = string.Empty;
    }
}
