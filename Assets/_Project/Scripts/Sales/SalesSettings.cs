using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Tuning for orders, deals, loyalty and tips. All times are in-game hours.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Sales Settings", fileName = "SalesSettings")]
    public class SalesSettings : ScriptableObject
    {
        [Header("Daily demand (0.1.25)")]
        [Tooltip("Each morning one product is hot, risky or flooding the market. Empty: no swings.")]
        public DemandSettings Demand;

        [Header("Order frequency")]
        [Tooltip("Average in-game hours between orders from one customer at loyalty 0.")]
        [Min(0.1f)] public float BaseHoursBetweenOrders = 5f;
        [Tooltip("At loyalty 100 a customer orders (1 + this) times as often.")]
        [Min(0f)] public float LoyaltyFrequencyBonus = 1.5f;
        [Tooltip("Random spread on the time between orders (0.3 = +/-30%).")]
        [Range(0f, 0.9f)] public float OrderTimeJitter = 0.3f;
        [Tooltip("Hours after a new game starts before the first order arrives.")]
        [Min(0f)] public float FirstOrderDelayHours = 0.25f;
        [Tooltip("Hours after a referral before the new customer's first order.")]
        [Min(0f)] public float ReferralFirstOrderHours = 0.5f;
        [Tooltip("0.1.34: the loyalty at which a regular tells the next beat of their story.")]
        public int[] ArcThresholds = { 30, 60, 90 };
        [Tooltip("Muscle from your product a regular also needs for each beat of their story: the story moves as they grow.")]
        public int[] ArcMuscle = { 0, 15, 35 };
        [Tooltip("Muscle from your product at which a regular sends each size text (how the world reacts to them getting big).")]
        public int[] SizeThresholds = { 20, 45, 75, 115 };
        [Tooltip("Customers only text between these hours.")]
        [Range(0f, 24f)] public float OrdersFromHour = 7f;
        [Range(0f, 24f)] public float OrdersUntilHour = 22f;
        [Tooltip("Most orders waiting for an answer or a meeting at once, team-wide.")]
        [Min(1)] public int MaxOpenOrders = 4;
        [Tooltip("One more order can wait for every this many customers you know past the first eight.")]
        [Min(1)] public int CustomersPerExtraOrder = 4;

        [Header("Order timing")]
        [Tooltip("Hours you have to answer an order before it lapses.")]
        [Min(0.1f)] public float ResponseHours = 1.5f;
        [Tooltip("Earliest and latest the meeting window starts after the order arrives.")]
        [Min(0f)] public float MinLeadHours = 1f;
        [Min(0f)] public float MaxLeadHours = 2f;
        [Min(0.1f)] public float WindowHours = 2f;
        [Tooltip("Hours after the window when the customer still waits, annoyed (late deal).")]
        [Min(0f)] public float LateGraceHours = 1f;
        [Tooltip("Hours before the window when the customer sets off to the meeting spot.")]
        [Min(0f)] public float TravelLeadHours = 0.4f;
        [Tooltip("How far they plan to walk in an hour, corners included. Sets off a long walk earlier than the time above.")]
        [Min(1f)] public float WalkMetresPerHour = 100f;
        [Tooltip("Chance that a customer from Maple Heights or Crown Park wants to meet in their own area.")]
        [Range(0f, 1f)] public float OwnAreaChance = 0.7f;
        [Tooltip("Hours between introductions that waited for an area to open.")]
        [Min(0f)] public float WaitingIntroductionHours = 1f;

        [Header("Prices")]
        [Tooltip("Offered price per unit is the product's base sell price times a random factor in this range.")]
        [Min(0.1f)] public float MinPriceFactor = 0.9f;
        [Min(0.1f)] public float MaxPriceFactor = 1.1f;

        [Header("Your own prices (0.1.26)")]
        [Tooltip("At this many times the normal price, and above, nobody ever buys.")]
        [Min(1.01f)] public float MaxMarkup = 2f;
        [Tooltip("1 = the chance falls in a straight line from the normal price to the most; higher = it drops faster at first.")]
        [Min(0.1f)] public float MarkupCurve = 1.5f;
        [Tooltip("At 30% off or more, customers come back (1 + this) times as often.")]
        [Min(0f)] public float BargainOrderBonus = 0.3f;

        [Header("Counter-offers")]
        [Tooltip("How much harder they judge a price you ask in a text than one on Flexlist (1 = the same). Haggle tolerance and loyalty take their weight off.")]
        [Min(0.1f)] public float CounterCaution = 2.5f;
        [Range(0f, 1f)] public float CounterHaggleWeight = 0.5f;
        [Range(0f, 1f)] public float CounterLoyaltyWeight = 0.3f;

        [Header("Loyalty (0-100)")]
        public int LoyaltyOnTimeDeal = 12;
        public int LoyaltyLateDeal = -5;
        public int LoyaltyMissedDeal = -15;
        public int LoyaltyDeclined = -1;
        public int LoyaltyIgnored = -3;

        [Header("Freshness tips")]
        [Tooltip("Sold stock with at least this share of its shelf life left earns the big tip.")]
        [Range(0f, 1f)] public float VeryFreshShare = 0.8f;
        [Range(0f, 1f)] public float VeryFreshTip = 0.15f;
        [Range(0f, 1f)] public float FreshShare = 0.5f;
        [Range(0f, 1f)] public float FreshTip = 0.05f;

        [Header("Special orders (a bigger order for tomorrow, with a bonus for being on time)")]
        [Tooltip("Loyalty a customer needs before they ask for something special.")]
        [Range(0, 100)] public int SpecialMinLoyalty = 24;
        [Tooltip("Average in-game hours between special orders, team-wide.")]
        [Min(0.1f)] public float SpecialHoursBetween = 20f;
        [Tooltip("Units on top of the most this customer normally orders.")]
        [Min(0)] public int SpecialMinExtra = 1;
        [Min(0)] public int SpecialMaxExtra = 3;
        [Min(2)] public int SpecialMaxQuantity = 6;
        [Tooltip("They save up: their usual budget times this.")]
        [Min(1f)] public float SpecialBudgetFactor = 2f;
        [Tooltip("Bonus for delivering on time, as a share of the price.")]
        [Range(0.05f, 2f)] public float SpecialBonusShare = 0.4f;
        [Tooltip("Hours you have to answer.")]
        [Min(0.1f)] public float SpecialResponseHours = 4f;
        [Tooltip("The meeting window starts between these hours the next day.")]
        [Range(0f, 24f)] public float SpecialFromHour = 11f;
        [Range(0f, 24f)] public float SpecialUntilHour = 15.5f;
        [Min(0.1f)] public float SpecialWindowHours = 3f;
        public int LoyaltySpecialOnTime = 20;
        public int LoyaltySpecialMissed = -25;

        [Header("Meeting")]
        [Tooltip("How close (metres) the player and the customer must be to the meeting spot.")]
        [Min(1f)] public float MeetingRadius = 5f;
        [Tooltip("How long (hours) a spooked customer stays away before trying again.")]
        [Min(0f)] public float SpookedHours = 0.4f;
        [Tooltip("Watcher spotting distance at paranoia 0 and at paranoia 1 (metres).")]
        [Min(0f)] public float WatcherRangeCalm = 6f;
        [Min(0f)] public float WatcherRangeParanoid = 30f;
        [Tooltip("Customers only look out for watchers within this distance (metres) of the meeting spot, not on the whole walk there.")]
        [Min(0f)] public float SpookCheckRadius = 12f;
        [Tooltip("Half-way through the answer time the phone reminds you once about an unanswered order.")]
        [Range(0f, 1f)] public float ReminderShare = 0.5f;

        [Header("Pump Dust (0.1.27): how hooked a customer is, 0-100")]
        [Range(1, 100)] public int HookPerPinch = 15;
        [Range(1, 100)] public int HookPerScoop = 25;
        [Tooltip("Hooked from here: they ask for the pink one.")]
        [Range(1, 100)] public int HookedAt = 25;
        [Tooltip("Tolerance: from here a pinch does nothing, they need a scoop.")]
        [Range(1, 100)] public int ScoopAt = 60;
        [Tooltip("Fully hooked customers order this much more often (0.6 = 60%).")]
        [Min(0f)] public float HookOrderBonus = 0.6f;
        [Tooltip("How much less a fully hooked customer minds a high price (0-1). At the maximum markup nobody buys, hooked or not.")]
        [Range(0f, 0.95f)] public float HookPriceEase = 0.6f;
        [Tooltip("The share of the loyalty from a good deal that a hooked customer still gives you.")]
        [Range(0f, 1f)] public float HookLoyaltyShare = 0.5f;
        [Tooltip("In-game days without enough dust before a hooked customer panics.")]
        [Min(0.1f)] public float CravingDays = 2f;
        public int CravingLoyalty = -8;
        [Min(0f)] public float CravingDistrictHeat = 5f;
        [Tooltip("After the panic, the hook fades by this much each day without.")]
        [Range(1, 100)] public int HookFadePerDay = 20;

        [Header("Rage: angry customers kick off (steroids)")]
        [Tooltip("Chance per game hour that an Angry customer kicks off.")]
        [Range(0f, 1f)] public float AngryOutburstPerHour = 0.05f;
        [Tooltip("Chance per game hour that a Raging customer kicks off.")]
        [Range(0f, 1f)] public float RagingOutburstPerHour = 0.3f;
        [Tooltip("Game hours before the same customer can kick off again.")]
        [Min(0f)] public float RageCooldownHours = 6f;
        [Tooltip("How long an outburst lasts if nobody stops it (real seconds).")]
        [Min(1f)] public float RageSeconds = 25f;
        [Tooltip("They go for a Ministry billboard or an officer within this many metres.")]
        [Min(0f)] public float RageTargetRadius = 30f;
        [Tooltip("District heat for an outburst (twice this for punching an officer).")]
        [Min(0f)] public float RageHeat = 4f;
        [Tooltip("Patrolling or chasing officers within this many metres drop everything to break it up.")]
        [Min(0f)] public float RageOfficerRadius = 40f;
        [Min(0)] public int RageOfficersSent = 2;
        [Tooltip("Seconds an officer stays at the scene taking statements after the fight is over.")]
        [Min(0f)] public float RageStatementSeconds = 12f;
        [Tooltip("Hidden anger per unit for each step of Pump Dust in it (a pinch counts once, a scoop twice). Pink makes you mean.")]
        [Min(0f)] public float AngerPerDustDose = 5f;
        [Tooltip("Anger they let out in an outburst.")]
        [Min(0f)] public float RageVent = 40f;

        [Header("Peptides: only ever bought on top of a protein order")]
        [Tooltip("The add-on product (Peptides). Empty: nobody asks for any.")]
        public ProductDefinition Peptides;
        [Tooltip("Chance that a customer who can afford them adds peptides to an order, at loyalty 0.")]
        [Range(0f, 1f)] public float PeptideChance = 0.3f;
        [Tooltip("Added to that chance at full loyalty: regulars trust you with the serious stuff.")]
        [Range(0f, 1f)] public float PeptideLoyaltyBonus = 0.35f;
        [Tooltip("What a customer will spend on peptides, as a share of their order budget (on top of the protein).")]
        [Min(0f)] public float PeptideBudgetShare = 1.6f;
        [Tooltip("Most vials on one order.")]
        [Min(1)] public int MaxPeptideVials = 2;
    }
}
