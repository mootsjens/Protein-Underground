using UnityEngine;

namespace ProteinUnderground.Progress
{
    public enum UpgradeEffect : byte
    {
        /// <summary>The garage fridge's spoil rate is multiplied by Value.</summary>
        Fridge,
        /// <summary>Every backpack gets Value extra slots.</summary>
        Backpack,
        /// <summary>A text when an officer comes near the garage.</summary>
        Lookout,
        /// <summary>A third packing spot on the garage workbench.</summary>
        PackingSpot,
        /// <summary>Once a day, the first checkpoint search treats you as low heat.</summary>
        Permit,
        /// <summary>The big garage next to the lock-up becomes the crew's (0.1.17).</summary>
        Garage,
        /// <summary>The blender setup: homemade protein powder in the garage (0.1.23).</summary>
        Blender,
        /// <summary>The chemist's lab table: cook steroids in your hideout.</summary>
        Lab,
        StarterBench,
        HomeFridge,
        CrateGym,
        FloorStash,
        ReinforcedBench,
        SouthWorkshop,
        WestHall,
        WestGym,
        EastDepot,
        EastGym,
        WallDecor,
        FloorDecor,
        /// <summary>Runners and dealers move Value times as fast.</summary>
        CargoBikes,
        /// <summary>Raid warnings last Value times as long, and deals warm up the district less.</summary>
        MinistryFriend,
        /// <summary>Radio Gains: Value times as many orders, and some resistance every day.</summary>
        PirateRadio,
        /// <summary>The crew in bronze on Willow Green.</summary>
        CrewStatue,
        /// <summary>The Maple Heights fountain runs with protein shake; people's loyalty to the regime is multiplied by Value.</summary>
        ShakeFountain,
    }

    /// <summary>What a catalogue entry is (0.1.17): gear works at once, furniture comes as a flat-pack box, a property opens up.</summary>
    public enum CatalogueKind : byte
    {
        Gear,
        Furniture,
        Property,
    }

    /// <summary>One entry in the Bolt &amp; Brick catalogue on the phone (the garage corkboard before 0.1.17): shared by the whole
    /// crew and saved.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Upgrade", fileName = "Upgrade")]
    public class UpgradeDefinition : ScriptableObject
    {
        [Tooltip("Stable id for logs. Saves store the position in the list, so only append new upgrades.")]
        public string Id = "upgrade";
        public string DisplayName = "Upgrade";
        [TextArea] public string Description = string.Empty;
        [Min(0)] public int Cost = 100;
        [Tooltip("Only for display: which row of the board it hangs on.")]
        [Min(1)] public int Tier = 1;
        [Tooltip("Index into the progress settings' ranks.")]
        [Min(0)] public int RequiredRank;
        [Tooltip("Big Ron's loan must be paid off first.")]
        public bool RequiresLoanPaid;
        [Tooltip("Another entry the crew must own first (the blender needs the garage), or none.")]
        public UpgradeDefinition Requires;
        public UpgradeEffect Effect;
        [Tooltip("Gear works at once; furniture is delivered as a flat-pack box; a property opens up.")]
        public CatalogueKind Kind;
        [Tooltip("Fridge: spoil rate multiplier. Backpack: extra slots. Bikes, Ministry friend, radio, fountain: what they multiply. Others: unused.")]
        public float Value = 1f;
        [Tooltip("Not in the Bolt & Brick catalogue: someone else sells it (the chemist's lab). Saved like any other upgrade.")]
        public bool SoldElsewhere;
        [Tooltip("Paid in dirty cash, like anything from a black-market contact. Off: a legal purchase, paid in clean NutriPay money " +
                 "(or in cash at the Cashless Wellness Act surcharge).")]
        public bool BlackMarket;
    }
}
