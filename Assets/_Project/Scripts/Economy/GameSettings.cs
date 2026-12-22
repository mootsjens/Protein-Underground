using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>Global tuning values. Change them in the asset, not in code.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Game Settings", fileName = "GameSettings")]
    public class GameSettings : ScriptableObject
    {
        [Header("Clock")]
        [Tooltip("Real seconds in one in-game day (20 minutes = 1200).")]
        [Min(1f)] public float RealSecondsPerGameDay = 1200f;
        [Min(1)] public int StartDay = 1;
        [Range(0f, 23.99f)] public float StartHour = 7f;

        [Header("Money")]
        [Min(0)] public int StartingCash = 100;
        [Tooltip("Clean NutriPay money a new game starts with.")]
        [Min(0)] public int StartingClean = 0;
        [Tooltip("Cashless Wellness Act: paying a legal shop in dirty cash costs this much more (1 = double).")]
        [Range(0f, 3f)] public float CashSurcharge = 1f;
        [Tooltip("A legal shopkeeper won't take cash from a player with at least this much heat: too risky with the cops on them.")]
        [Range(0f, 100f)] public float CashRefusedHeat = 50f;
        [Tooltip("Personal heat for paying a legal shop in dirty cash at all, plus one point per $50 of cash.")]
        [Min(0f)] public float CashPaymentHeat = 3f;
        [Tooltip("The share of Big Ron's loan that comes as clean NutriPay money (\"he knows a guy\").")]
        [Range(0f, 1f)] public float LoanCleanShare = 0.5f;

        [Header("Storage")]
        [Min(1)] public int BackpackSlots = 6;
        [Min(1)] public int FridgeSlots = 12;
        [Tooltip("Spoil speed inside a fridge, relative to normal (0.25 = 4x slower).")]
        [Range(0.01f, 1f)] public float FridgeSpoilRate = 0.25f;

        [Header("Interaction")]
        [Min(0.5f)] public float InteractRange = 3f;
        [Tooltip("Extra distance the host allows on top of InteractRange, to absorb movement lag.")]
        [Min(0f)] public float InteractRangeTolerance = 1.5f;

        /// <summary>Game time (in days since day 0, 00:00) at which a new game starts.</summary>
        public double StartGameTime => (StartDay - 1) + StartHour / 24.0;
    }
}
