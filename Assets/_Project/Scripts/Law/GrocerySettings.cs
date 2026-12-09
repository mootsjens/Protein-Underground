using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// Tuning for the Green Leaf Co-op and the garage sink (0.1.11): buying real groceries to pack with, what bulk buying costs in
    /// heat, pouring out at the sink, and how much better store-bought packaging fools a search.
    /// </summary>
    [CreateAssetMenu(menuName = "Protein Underground/Grocery Settings", fileName = "GrocerySettings")]
    public class GrocerySettings : ScriptableObject
    {
        [Header("Bulk buying")]
        [Tooltip("Groceries one player can buy in a game day before the cashier starts to wonder.")]
        [Min(0)] public int FreeUnitsPerDay = 20;
        [Tooltip("Personal heat for each grocery bought past the free amount.")]
        [Min(0f)] public float HeatPerExtraUnit = 0.8f;

        [Header("The crates (0.1.12)")]
        [Tooltip("The crates of empty wrappers are gone: only store-bought packaging packs. Crate wrappers in older saves turn into their store-bought equivalents.")]
        public bool CratesRetired = true;

        [Header("The sink")]
        [Tooltip("Groceries poured out with one press of E at the sink.")]
        [Min(1)] public int PourUnitsPerUse = 5;
        [Tooltip("Real seconds before the same player can pour again.")]
        [Min(0f)] public float PourCooldownSeconds = 1.2f;

        [Header("Packing")]
        [Tooltip("Quality points added to a unit packed in store-bought packaging (real tofu on top, a carton that smells of oats).")]
        [Range(0, 50)] public int StorePackQualityBonus = 20;

        [Header("The cashier")]
        public string CashierName = "Cashier Fern";
        [TextArea] public string[] ThanksLines =
        {
            "Have a compliant day!",
            "Every leaf counts. Thank you for shopping green.",
            "Don't forget your free pamphlet: 'Protein: Do You Really Need It?'",
        };
        [TextArea] public string[] NoticedLines =
        {
            "That's... a lot of tofu. Hosting a party? A very large, very beige party?",
            "Nobody needs this much oat milk. I'm not judging. I'm just writing it down.",
            "My manager says to ask bulk buyers to fill in a form. I lost the form. Lucky you.",
        };
    }
}
