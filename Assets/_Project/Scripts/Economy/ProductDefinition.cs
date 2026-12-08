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

        /// <summary>Shelf lives this long count as never spoiling (whey).</summary>
        public bool NeverSpoils => ShelfLifeDays >= 1000f;

        public string SpoiledName => $"Spoiled {DisplayName.ToLowerInvariant()}";

        public string FormatQuantity(int quantity) => $"{quantity} {(quantity == 1 ? UnitName : UnitNamePlural)}";

        /// <summary>"2 dozen eggs", "3 litres of milk".</summary>
        public string FormatAmount(int quantity) =>
            $"{FormatQuantity(quantity)}{(UnitTakesOf ? " of " : " ")}{DisplayName.ToLowerInvariant()}";
    }
}
