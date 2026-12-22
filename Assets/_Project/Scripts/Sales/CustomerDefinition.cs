using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    [Serializable]
    public class CustomerReferral
    {
        [Tooltip("The new customer this one introduces.")]
        public CustomerDefinition Customer;
        [Tooltip("Loyalty (0-100) this customer needs before they pass your number on.")]
        [Range(0, 100)] public int LoyaltyThreshold = 30;
    }

    /// <summary>A black-market customer: who they are, what they want and how they behave.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Customer", fileName = "Customer")]
    public class CustomerDefinition : ScriptableObject
    {
        [Tooltip("Stable id used in saves and logs. Never change it once shipped.")]
        public string Id = "customer";
        public string DisplayName = "Customer";
        [TextArea] public string Bio = "";
        public Color Color = Color.gray;

        [Header("Orders")]
        public List<ProductDefinition> WantedProducts = new List<ProductDefinition>();
        [Min(1)] public int MinQuantity = 1;
        [Min(1)] public int MaxQuantity = 2;
        [Tooltip("The most this customer will pay for one order.")]
        [Min(1)] public int BudgetPerOrder = 40;

        [Header("Personality")]
        [Tooltip("0 = relaxed, 1 = sees officers everywhere. Raises how far away a watcher spooks them.")]
        [Range(0f, 1f)] public float Paranoia = 0.3f;
        [Tooltip("0 = never accepts a counter-offer, 1 = loves to haggle.")]
        [Range(0f, 1f)] public float HaggleTolerance = 0.5f;
        [Tooltip("0 = hates the regime, 1 = would report their own gran. How likely they report you when you offer them something on the street.")]
        [Range(0f, 1f)] public float RegimeLoyalty = 0.1f;

        [Header("Home")]
        [Tooltip("Their usual street hangout and fallback meeting point.")]
        public Vector3 HomePosition;
        [Tooltip("Where they live and spend their free time. Nobody introduces them before it opens.")]
        public TownArea Area;
        [Tooltip("Their hangout in that area. Until it opens, customers you already know stay at the hangout above.")]
        public Vector3 AreaHangout;
        [Tooltip("Scene name of their modular house or estate. Leave blank for street meetings only.")]
        public string HomeAddress;
        [Tooltip("Knows you from the start of a new game.")]
        public bool KnownAtStart;
        public List<CustomerReferral> Referrals = new List<CustomerReferral>();

        /// <summary>Where they spend their free time. Behind a closed gate only strangers do: the crew couldn't reach the others.</summary>
        public Vector3 Hangout(bool known, bool areaOpen) =>
            Area != TownArea.Burrows && (areaOpen || !known) ? AreaHangout : HomePosition;

        [Header("Story arc (0.1.34)")]
        [Tooltip("Three texts, sent as loyalty passes the sales settings' arc thresholds. The last comes with the gift below.")]
        [TextArea(2, 4)] public string[] ArcLines = new string[0];
        public ArcGift ArcGift;
        [Tooltip("Dollars, reputation, or district heat cooled, by the gift.")]
        [Min(0)] public int ArcGiftAmount;
        [Tooltip("Three texts as they grow on your product (the sales settings' size thresholds): how life reacts to their new size.")]
        [TextArea(2, 4)] public string[] SizeLines = new string[0];

        [Header("Texts")]
        [Tooltip("Order texts. Placeholders: {amount} {price} {spot} {time}.")]
        [TextArea] public string[] OrderLines = new string[0];
        [Tooltip("Special order texts (a bigger order for tomorrow). The placeholders above, and {bonus}.")]
        [TextArea] public string[] SpecialLines = new string[0];
        [Tooltip("First text after a referral. Placeholder: {referrer}.")]
        [TextArea] public string IntroLine = "{referrer} sent me. Heard you can get the good stuff.";
        [TextArea] public string ThanksLine = "Pleasure doing business.";
        [TextArea] public string AnnoyedLine = "I waited for ages. Not cool.";
        [TextArea] public string LateLine = "You're late. My gains were shrinking.";
        [TextArea] public string SpookedLine = "Not with someone watching. Later.";

        [Header("As a runner (0.1.9)")]
        [Tooltip("Can offer to run deliveries for the crew once loyal enough.")]
        public bool CanRun = true;
        [Tooltip("0 = a slow stroll, 1 = the fastest legs in the district.")]
        [Range(0f, 1f)] public float RunnerSpeed = 0.5f;
        [Tooltip("0 = officers notice them at once, 1 = practically invisible. Also helps them talk their way out of a search.")]
        [Range(0f, 1f)] public float RunnerStealth = 0.5f;
        [Tooltip("0 = skims from nearly every delivery, 1 = never takes a cent.")]
        [Range(0f, 1f)] public float RunnerHonesty = 0.8f;
        [Tooltip("Paid from the garage wage tin at the start of every day they work.")]
        [Min(0)] public int RunnerWage = 25;
        [Tooltip("Paid once, when hired.")]
        [Min(0)] public int RunnerSigningFee = 0;
        [Tooltip("Multiplies how fast officers get suspicious of them (a granny: almost never).")]
        [Min(0f)] public float RunnerNoticeMultiplier = 1f;
        [Tooltip("Multiplies the heat when they are caught (an off-duty officer caught smuggling: a scandal).")]
        [Min(0f)] public float RunnerCaughtHeatMultiplier = 1f;
        [Tooltip("Their text offering to work for you.")]
        [TextArea] public string RunnerPitch = "I know every alley in this town. Let me run for you.";
        [Tooltip("One line for the crew list, for example \"Fast. Very fast.\"")]
        public string RunnerQuirk = "";
    }
}
