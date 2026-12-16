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
        [Tooltip("Groceries the host pours out per request. Since 0.1.15 each carton is tipped out by hand, so one per request.")]
        [Min(1)] public int PourUnitsPerUse = 1;
        [Tooltip("Real seconds before the same player can pour again (a hand pour takes longer than this).")]
        [Min(0f)] public float PourCooldownSeconds = 0.8f;

        [Header("Pouring by hand (0.1.15)")]
        [Tooltip("Seconds to empty a full carton tipped right over.")]
        [Min(0.2f)] public float PourSecondsAtFullTilt = 1.6f;
        [Tooltip("Tilt (0 upright, 1 upside down) where a full carton starts to pour.")]
        [Range(0f, 0.9f)] public float PourStartTilt = 0.25f;
        [Tooltip("Extra tilt an almost empty carton needs before the last drops come out.")]
        [Range(0f, 0.6f)] public float PourEmptyExtraTilt = 0.4f;
        [Tooltip("Past this tilt it glugs out so fast it splashes the counter (only a mess, nothing is lost).")]
        [Range(0.5f, 1f)] public float PourSplashTilt = 0.92f;

        [Header("Packing")]
        [Tooltip("Quality points added to a unit packed in store-bought packaging (real tofu on top, a carton that smells of oats).")]
        [Range(0, 50)] public int StorePackQualityBonus = 20;

        [Header("The cashier")]
        public string CashierName = "Cashier Fern";
        [TextArea] public string[] GreetingLines =
        {
            "Welcome to the Green Leaf Co-op. Everything here is legal. That's why nobody smiles.",
            "Today's special is beige. Tomorrow's special is also beige.",
            "Bag? We have paper, or the memory of paper.",
            "You look like someone who reads labels. Please don't.",
        };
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
        [TextArea] public string NoCashLine = "We don't take card, crypto or promises. Cash is also plant-based.";
        [TextArea] public string NoRoomLine = "That won't fit in your bag. I could fold the tofu, but the tofu would remember.";
        [TextArea] public string TooFarLine = "Please approach the counter. Calmly. It's policy.";
    }
}
