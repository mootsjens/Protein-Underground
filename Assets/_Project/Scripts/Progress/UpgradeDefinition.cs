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
    }

    /// <summary>One upgrade on the garage corkboard: shared by the whole crew and saved.</summary>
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
        public UpgradeEffect Effect;
        [Tooltip("Fridge: spoil rate multiplier. Backpack: extra slots. Others: unused.")]
        public float Value = 1f;
    }
}
