using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Tuning for offering goods to anyone on the street (0.1.6). Chances are 0-1.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Street Sale Settings", fileName = "StreetSaleSettings")]
    public class StreetSaleSettings : ScriptableObject
    {
        [Header("Prices (times the product's base sell price, per unit)")]
        [Min(0.1f)] public float CheapFactor = 0.8f;
        [Min(0.1f)] public float FairFactor = 1.1f;
        [Min(0.1f)] public float GreedyFactor = 1.5f;
        [Tooltip("Most units you can offer in one go.")]
        [Min(1)] public int MaxQuantity = 5;

        [Header("Will they buy?")]
        [Tooltip("Chance to buy something they like, at a fair price.")]
        [Range(0f, 1f)] public float LikedBuyChance = 0.7f;
        [Tooltip("Chance to buy something they don't care for, at a fair price.")]
        [Range(0f, 1f)] public float DislikedBuyChance = 0.2f;
        [Range(-1f, 1f)] public float CheapBonus = 0.15f;
        [Range(-1f, 1f)] public float GreedyPenalty = 0.3f;
        [Tooltip("A known customer's loyalty (0-100) adds up to this much.")]
        [Range(0f, 1f)] public float LoyaltyBonus = 0.2f;
        [Tooltip("Buy chance is multiplied by this when the total is over their budget.")]
        [Range(0f, 1f)] public float OverBudgetFactor = 0.25f;
        [Tooltip("Taken off the buy chance when an officer can see you.")]
        [Range(0f, 1f)] public float WatchedPenalty = 0.25f;

        [Header("If they don't buy")]
        [Tooltip("Report chance = loyalty to the regime (0-1) times this, scaled by the factors below.")]
        [Range(0f, 1f)] public float ReportWeight = 0.35f;
        [Min(0f)] public float DislikedReportFactor = 1.6f;
        [Min(0f)] public float GreedyReportFactor = 1.4f;
        [Tooltip("Added to the report chance when an officer can see you.")]
        [Range(0f, 1f)] public float WatchedReportBonus = 0.25f;
        [Tooltip("Chance to get annoyed (instead of a polite no) when they don't buy and don't report.")]
        [Range(0f, 1f)] public float AnnoyedChance = 0.2f;
        [Range(0f, 1f)] public float DislikedAnnoyedBonus = 0.2f;
        [Range(0f, 1f)] public float GreedyAnnoyedBonus = 0.2f;

        [Header("Consequences")]
        [Tooltip("Heat (0-100) for an annoyed citizen: they make a scene. A normal deal adds 4.")]
        [Min(0f)] public float AnnoyedHeat = 5f;
        [Tooltip("Heat (0-100) when someone reports you.")]
        [Min(0f)] public float ReportHeat = 15f;
        [Tooltip("The nearest on-duty officer within this many metres is sent over when someone reports you.")]
        [Min(0f)] public float ReportAlertRadius = 60f;
        [Tooltip("Hours before someone you offered to listens to another offer.")]
        [Min(0f)] public float CooldownHours = 2f;
        [Tooltip("Chance that a stranger who buys passes your number on (a new contact who texts orders).")]
        [Range(0f, 1f)] public float ReferralChance = 0.25f;
        [Tooltip("Chance that a not-yet-known customer who buys keeps your number and starts texting orders.")]
        [Range(0f, 1f)] public float ContactChance = 0.7f;
        [Tooltip("Loyalty change for known customers.")]
        public int LoyaltyOnBuy = 4;
        public int LoyaltyOnAnnoyed = -4;

        [Header("Lines (picked at random)")]
        [TextArea] public string[] BoughtLines =
        {
            "Is this... real egg? Shut up and take my money.",
            "My gains thank you. My doctor doesn't need to know.",
            "Wrap it in a newspaper. Two newspapers.",
        };
        [TextArea] public string[] PoliteLines =
        {
            "No thanks, I'm on a kale cleanse. Day 400.",
            "Ooh, tempting. But no. Probably. No.",
            "I'll pass. My mum checks my fridge.",
        };
        [TextArea] public string[] AnnoyedLines =
        {
            "Do I LOOK like I lift? Get away from me.",
            "Ugh. Not again. Leave me alone or I'm calling someone.",
            "Disgusting. Animal products, at this hour?",
        };
        [TextArea] public string[] ReportLines =
        {
            "OFFICER! This one's got PROTEIN!",
            "I'm telling the Ministry. They give out stickers for this.",
            "Stay weak, stay compliant! HELP! POLICE!",
        };
        [TextArea] public string[] OfficerLines =
        {
            "You're offering ME? Hands where I can see them.",
            "Bold. Very bold. Empty your bag, please.",
        };
        [TextArea] public string[] NotNowLines =
        {
            "I already said no. Shoo.",
            "Ask me again tomorrow. Or never.",
        };
        [TextArea] public string[] DislikedHints =
        {
            "(They didn't look interested in that.)",
        };

        [Header("Snitch boxes and block wardens")]
        public SnitchSettings Snitch = new SnitchSettings();

        public float FactorFor(PriceTier tier) =>
            tier == PriceTier.Cheap ? CheapFactor : tier == PriceTier.Greedy ? GreedyFactor : FairFactor;
    }
}
