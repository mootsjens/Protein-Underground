using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// A disguise for one product, e.g. eggs packed in a "Tofu box". Players carry empty wrappers (the
    /// <see cref="Wrapper"/> product, one per unit) and wrap a stack at the workbench or by hand; only wrapped stacks are disguised.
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
        [Tooltip("The empty wrapper players carry in their backpack and put round the product (one per unit).")]
        public ProductDefinition Wrapper;
        [Tooltip("Which packing minigame the workbench runs for this cover.")]
        public PackStyle Style;
        [Tooltip("Fastest believable real seconds to pack one unit; the host refuses faster requests.")]
        [Min(0f)] public float MinPackSeconds = 4f;
        [Tooltip("Price of one empty wrapper.")]
        [Min(0)] public int Price = 1;
        [Tooltip("Price of one empty wrapper from Granny Edda at the farm (she charges extra for the convenience).")]
        [Min(0f)] public float FarmPrice = 1.5f;
        [Tooltip("How many empty wrappers one purchase gives.")]
        [Min(1)] public int BundleSize = 10;

        [Header("From the grocery store (0.1.11)")]
        [Tooltip("What the Green Leaf Co-op sells for this cover: a full product (oat milk, silken tofu, a kale smoothie). Legal.")]
        public ProductDefinition Grocery;
        [Tooltip("The store-bought packaging you pack with: the rinsed carton or bag the sink turns the grocery into, or the grocery " +
                 "itself when nothing needs pouring out (silken tofu: the eggs go under it).")]
        public ProductDefinition StoreWrapper;
        [Tooltip("Price of one grocery at the co-op.")]
        [Min(0)] public int GroceryPrice = 2;
        [Tooltip("How many groceries one purchase gives.")]
        [Min(1)] public int GroceryBundle = 5;

        /// <summary>Whether the grocery has to be poured out at a sink before it is packaging.</summary>
        public bool NeedsPouring => Grocery != null && StoreWrapper != null && Grocery != StoreWrapper;

        [Header("Protection")]
        [Tooltip("Chance that a searching officer misses a stack in this cover while it is not flagged.")]
        [Range(0f, 1f)] public float Protection = 0.85f;
        [Tooltip("Share of the protection lost at a flag level of 100.")]
        [Range(0f, 1f)] public float FlaggedProtectionLoss = 0.8f;

        [Header("Ministry flag (0-100)")]
        [Tooltip("Flag level added each time a unit is packed in this cover.")]
        [Min(0f)] public float FlagPerUse = 5f;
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
