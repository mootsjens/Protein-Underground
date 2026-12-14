using System;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    /// <summary>A flavour the crew can put on the label: a trade between price and how much attention a deal draws.</summary>
    [Serializable]
    public class PowderFlavour
    {
        public string Name = "Vanilla Rebellion";
        [Tooltip("Shown under the brand on Flexlist.")]
        public string Tagline = "Tastes like treason.";
        [Tooltip("Customers pay this much more (or less) than the agreed price, in percent.")]
        [Range(-50, 50)] public int PricePercent;
        [Tooltip("Heat from selling it is multiplied by this.")]
        [Min(0f)] public float HeatMultiplier = 1f;
        public Color Color = new Color(0.96f, 0.91f, 0.74f);
    }

    /// <summary>How good a tub is, by its score, and what that does to the price.</summary>
    [Serializable]
    public class PowderGrade
    {
        public string Name = "Decent";
        [Range(0, 100)] public int MinScore;
        [Range(-90, 200)] public int PricePercent;
    }

    /// <summary>One thing that goes into a batch: so many units of a product (or of a stand-in for it, used once the first runs out).</summary>
    [Serializable]
    public class BlendIngredient
    {
        public ProductDefinition Product;
        [Tooltip("Used as well when there isn't enough of the product (homemade powder for whey).")]
        public ProductDefinition Or;
        [Min(1)] public int Quantity = 1;
    }

    /// <summary>
    /// Something else the blender makes (0.1.24): what goes in, what comes out and which of the three steps it takes. Powder is
    /// built from the fields above (<see cref="BlendSettings.MilkPerBatch"/> and so on); these come after it.
    /// </summary>
    [Serializable]
    public class BlendRecipe
    {
        public string Name = "Shakes";
        public ProductDefinition Product;
        public BlendIngredient[] Inputs = new BlendIngredient[0];
        [Tooltip("Units out of a batch; a batch at the bonus score makes one more.")]
        [Min(1)] public int Yield = 3;
        [Tooltip("Shown on the jug's gauge while filling.")]
        public string FillLabel = "MIX";
        [Tooltip("What's poured, for the instructions.")]
        public string FillWhat = "the mix";
        [Tooltip("Off: it's done when the blending is (shakes). On: it goes under the lamp, like powder.")]
        public bool Dry = true;
        public string DryLabel = "OVEN";
        [Tooltip("The third step's instruction.")]
        public string DryText = "BAKE: click when it's golden, not before and not after.";
        [Tooltip("Fastest believable real seconds from switching on to a finished batch; the host refuses faster ones.")]
        [Min(0f)] public float MinBatchSeconds = 6f;
        [Tooltip("Comes out already in this cover (bars are wrapped as they're cut): nothing to pack. Pack quality = the batch score.")]
        public Law.CoverDefinition MadeInCover;
        public Color MixColor = new Color(0.97f, 0.95f, 0.88f);
        public Color DoneColor = new Color(0.96f, 0.8f, 0.42f);
        [TextArea] public string FirstBatchText = "";
    }

    /// <summary>Tuning for homemade protein powder (0.1.23) and the other things the blender makes (0.1.24).</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Blend Settings", fileName = "BlendSettings")]
    public class BlendSettings : ScriptableObject
    {
        [Header("A batch")]
        [Min(1)] public int MilkPerBatch = 4;
        [Min(1)] public int TubsPerBatch = 2;
        [Tooltip("A batch this good stretches to one more tub.")]
        [Range(1, 100)] public int BonusTubScore = 85;
        [Tooltip("Fastest believable real seconds from switching on to a finished batch; the host refuses faster ones.")]
        [Min(0f)] public float MinBatchSeconds = 9f;
        [Tooltip("The Blender Licensing Law charges a batch as this many packed units.")]
        [Min(0)] public int LicenceUnits = 5;

        [Header("1. Fill the jug (share of the jug, 0-1)")]
        [Range(0f, 1f)] public float FillTarget = 0.75f;
        [Range(0f, 0.3f)] public float FillTolerance = 0.03f;
        [Tooltip("Filling past this spills over.")]
        [Range(0.5f, 1.2f)] public float FillMax = 1f;
        [Min(0.01f)] public float FillRate = 0.16f;
        [Tooltip("The longer you hold, the faster it pours (added per second).")]
        [Min(0f)] public float FillSpeedUp = 0.09f;

        [Header("2. Blend (motor speed, 0-1)")]
        [Min(0.01f)] public float SpinUp = 0.5f;
        [Min(0.01f)] public float SpinDown = 0.65f;
        [Range(0f, 1f)] public float ZoneCentre = 0.62f;
        [Tooltip("Half the height of the green zone.")]
        [Range(0.02f, 0.5f)] public float ZoneHalf = 0.12f;
        [Tooltip("The green zone wanders this far up and down.")]
        [Range(0f, 0.4f)] public float ZoneDrift = 0.12f;
        [Min(0f)] public float ZoneDriftSpeed = 0.55f;
        [Tooltip("Seconds in the green zone for a smooth mix.")]
        [Min(1f)] public float BlendSeconds = 9f;
        [Tooltip("The motor counts as running (and loud) above this speed.")]
        [Range(0f, 1f)] public float AudibleSpeed = 0.08f;

        [Header("3. Dry the powder")]
        [Tooltip("Seconds under the lamp until it's golden.")]
        [Min(0.5f)] public float DrySeconds = 4.5f;
        [Tooltip("This many seconds early or late is still perfect.")]
        [Min(0f)] public float DryTolerance = 0.35f;
        [Tooltip("Burnt to a crisp this long after golden: it comes out by itself.")]
        [Min(0.5f)] public float DryBurnSeconds = 3f;

        [Header("Score (from 100)")]
        [Min(0f)] public float PenaltyPerFillPercent = 2f;
        [Tooltip("For each second over the green zone.")]
        [Min(0f)] public float PenaltyPerBurnSecond = 7f;
        [Tooltip("For each second off perfect under the lamp.")]
        [Min(0f)] public float PenaltyPerDrySecond = 16f;

        [Header("Noise")]
        [Tooltip("Patrolling officers this close (metres) hear the motor.")]
        [Min(0f)] public float HearRadius = 22f;
        [Tooltip("After curfew the street is quiet: it carries this much further.")]
        [Min(1f)] public float CurfewRadiusMultiplier = 1.8f;
        [Tooltip("Suspicion (0-1) an officer who hears it gains each second. They forget some of it each second too.")]
        [Min(0f)] public float SuspicionPerSecond = 0.34f;
        [Tooltip("Heat for whoever is blending, each second an officer hears it.")]
        [Min(0f)] public float HeatPerSecond = 1.2f;
        [Tooltip("After curfew the neighbours complain: district heat each second the motor runs.")]
        [Min(0f)] public float CurfewDistrictHeatPerSecond = 0.6f;

        [Header("What it's worth")]
        public PowderGrade[] Grades =
        {
            new PowderGrade { Name = "Gritty", MinScore = 0, PricePercent = -25 },
            new PowderGrade { Name = "Decent", MinScore = 45, PricePercent = 0 },
            new PowderGrade { Name = "Smooth", MinScore = 70, PricePercent = 15 },
            new PowderGrade { Name = "Legendary", MinScore = 90, PricePercent = 30 },
        };

        [Header("Your brand")]
        [Tooltip("Only add flavours at the end: saves store the position.")]
        public PowderFlavour[] Flavours =
        {
            new PowderFlavour { Name = "Vanilla Rebellion", Tagline = "Tastes like treason.", PricePercent = 0, HeatMultiplier = 1f, Color = new Color(0.96f, 0.91f, 0.74f) },
            new PowderFlavour { Name = "Double Chocolate Defiance", Tagline = "You can smell it from the Ministry.", PricePercent = 12, HeatMultiplier = 1.4f, Color = new Color(0.45f, 0.28f, 0.18f) },
            new PowderFlavour { Name = "Strawberry Uprising", Tagline = "Pink. Loud. Anabolic.", PricePercent = 6, HeatMultiplier = 1.2f, Color = new Color(0.95f, 0.55f, 0.6f) },
            new PowderFlavour { Name = "Kale Camouflage", Tagline = "Officers walk right past it. So do tongues.", PricePercent = -15, HeatMultiplier = 0.5f, Color = new Color(0.5f, 0.7f, 0.38f) },
        };
        public string DefaultBrand = "Homemade powder";

        [Header("Other recipes (0.1.24; only add at the end: a batch in progress is sent by position)")]
        public BlendRecipe[] Recipes = new BlendRecipe[0];

        [Header("Pump Dust (0.1.27)")]
        [Tooltip("Goes into any batch, as a pinch or a scoop.")]
        public ProductDefinition Dust;
        [Min(1)] public int PinchUnits = 1;
        [Min(1)] public int ScoopUnits = 2;
        [TextArea] public string FirstDustText = "Kid. Why is it GLOWING? Listen: whoever eats that comes back for more. And more. Keep them supplied, or they'll come looking for you. Loudly.";

        [Header("Other additives (0.1.28; only add at the end: stacks and saves store the position)")]
        public BlendAdditive[] Additives = new BlendAdditive[0];
        [Tooltip("A place you've emptied has something again after this many days.")]
        [Min(1)] public int FindRefillDays = 3;
        [Tooltip("Chance that a find is two instead of one.")]
        [Range(0f, 1f)] public float DoubleFindChance = 0.35f;
        [TextArea] public string FirstAdditiveText = "Spicing things up? One additive per batch, kid. The co-op has the boring ones. The good stuff you have to find: ask Edda's bees, check old lockers, and never ask what grows in the drains.";

        [TextArea] public string FirstBatchText = "You MADE protein? In a garage? Kid, I have something in my eye. Now name it, slap a label on it and put it on Flexlist.";
    }
}
