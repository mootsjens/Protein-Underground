using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// A disguise for one product, e.g. eggs packed in a "Tofu box". One cover hides one backpack stack.
    /// The Ministry notices covers the town uses a lot: each packed stack raises the cover's flag level,
    /// which fades over days, and a flagged cover protects much less.
    /// </summary>
    [CreateAssetMenu(menuName = "Protein Underground/Cover", fileName = "Cover")]
    public class CoverDefinition : ScriptableObject
    {
        public string Id = "cover";
        public string DisplayName = "Cover";
        [Tooltip("Plural for prompts, e.g. \"tofu boxes\".")]
        public string PluralName = "covers";
        [Tooltip("Fits a small backpack slot, e.g. \"Tofu\". Empty: the first word of the display name.")]
        public string ShortName;
        [Tooltip("The product this cover can hide.")]
        public ProductDefinition Product;
        [Min(0)] public int Price = 1;
        [Tooltip("How many covers one purchase gives.")]
        [Min(1)] public int BundleSize = 4;

        [Header("Protection")]
        [Tooltip("Chance that a searching officer misses a stack in this cover while it is not flagged.")]
        [Range(0f, 1f)] public float Protection = 0.85f;
        [Tooltip("Share of the protection lost at a flag level of 100.")]
        [Range(0f, 1f)] public float FlaggedProtectionLoss = 0.8f;

        [Header("Ministry flag (0-100)")]
        [Tooltip("Flag level added each time a stack is packed in this cover.")]
        [Min(0f)] public float FlagPerUse = 12f;
        [Tooltip("Flag level that fades each game day.")]
        [Min(0f)] public float FlagDecayPerDay = 30f;
        [Tooltip("When the flag level rises past this, players get a warning.")]
        [Range(0f, 100f)] public float WarningLevel = 50f;
        [Tooltip("{cover} is replaced by the plural name.")]
        public string WarningLine = "Inspectors are getting suspicious of {cover}.";

        public Color UiColor = new Color(0.75f, 0.6f, 0.95f);

        public string Warning => WarningLine.Replace("{cover}", PluralName);

        public string Short => string.IsNullOrEmpty(ShortName) ? DisplayName.Split(' ')[0] : ShortName;
    }
}
