using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>A product that can be bought, carried, stored and (from milestone 4) sold.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Product", fileName = "Product")]
    public class ProductDefinition : ScriptableObject
    {
        [Tooltip("Stable id used in saves and logs. Never change it once shipped.")]
        public string Id = "product";
        public string DisplayName = "Product";
        [Tooltip("What one unit is called, for example 'dozen' or 'litre'.")]
        public string UnitName = "unit";
        [Tooltip("Plural of the unit, for example 'dozen' or 'litres'.")]
        public string UnitNamePlural = "units";
        [Tooltip("Write 'of' between the amount and the name: '2 litres of milk' rather than '2 dozen eggs'.")]
        public bool UnitTakesOf;
        [Tooltip("Price per unit when buying.")]
        [Min(0)] public int BuyPrice = 1;
        [Tooltip("Base price per unit when selling (used from milestone 4).")]
        [Min(0)] public int BaseSellPrice = 1;
        [Tooltip("In-game days before it spoils at normal speed (outside a fridge).")]
        [Min(0.01f)] public float ShelfLifeDays = 1f;
        [Tooltip("How many inventory slots one stack takes.")]
        [Min(1)] public int SlotSize = 1;
        [Tooltip("Most units that fit in one stack.")]
        [Min(1)] public int MaxStack = 4;
        [Tooltip("Colour used for this product in the UI.")]
        public Color UiColor = Color.white;
        [Tooltip("Banned goods: officers confiscate it, it can be eaten and it needs a wrapper to pass a search. Off for harmless things like empty wrappers.")]
        public bool IsContraband = true;
        [Tooltip("Heat from a deal in this product is multiplied by this (whey draws more attention than eggs).")]
        [Min(0f)] public float HeatWeight = 1f;

        [Header("Buyers (contraband you sell)")]
        [Tooltip("Muscle a customer or citizen gains from one unit (whey builds more than milk).")]
        [Min(0f)] public float BuyerMuscle = 4f;
        [Tooltip("Game hours a buyer keeps those gains after using it up.")]
        [Min(0f)] public float BuyerRetentionHours = 24f;
        [Tooltip("Muscle per game hour a buyer loses after that.")]
        [Min(0f)] public float BuyerFadePerHour = 0.5f;

        [Header("Add-on (peptides)")]
        [Tooltip("Only ever sold on top of protein: nobody buys it alone. Customers add it to a protein order, and on the street it " +
                 "goes with whatever protein you offer.")]
        public bool SoldWithProtein;
        [Tooltip("For an add-on: extra muscle from the protein it was bought with (0.5 = the protein in that deal builds 50% more).")]
        [Min(0f)] public float ProteinBoost;

        [Header("Past the max (steroids)")]
        [Tooltip("Can take a player or a buyer past the normal muscle maximum, up to the juiced limit. Everything else stops at the maximum.")]
        public bool BreaksMuscleCap;
        [Tooltip("Hidden anger (0-100) one unit adds to whoever takes it, player or buyer. It drains by itself over time.")]
        [Min(0f)] public float AngerPerUnit;

        /// <summary>Shelf lives this long count as never spoiling (whey).</summary>
        public bool NeverSpoils => ShelfLifeDays >= 1000f;

        /// <summary>The crew's own name for it (homemade powder, 0.1.23), set on every machine while a game runs; never saved here.</summary>
        [System.NonSerialized] public string Brand;

        /// <summary>What the crew sells it as.</summary>
        public string SaleName => string.IsNullOrEmpty(Brand) ? DisplayName : Brand;
        /// <summary>The same, for the middle of a sentence: a brand keeps its capitals.</summary>
        public string SaleNameInText => string.IsNullOrEmpty(Brand) ? DisplayName.ToLowerInvariant() : Brand;

        public string SpoiledName => $"Spoiled {DisplayName.ToLowerInvariant()}";

        public string FormatQuantity(int quantity) => $"{quantity} {(quantity == 1 ? UnitName : UnitNamePlural)}";

        /// <summary>"2 dozen eggs", "3 litres of milk", and just "7 steaks".</summary>
        public string FormatAmount(int quantity) => string.Equals(UnitName, SaleNameInText, System.StringComparison.OrdinalIgnoreCase) ? FormatQuantity(quantity)
            : $"{FormatQuantity(quantity)}{(UnitTakesOf ? " of " : " ")}{SaleNameInText}";
    }
}
