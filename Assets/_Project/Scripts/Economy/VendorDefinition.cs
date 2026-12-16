using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    [Serializable]
    public class VendorOffer
    {
        public ProductDefinition Product;
        [Tooltip("Units you may buy per in-game day at trust 0.")]
        [Min(0)] public int BaseDailyLimit = 1;
        [Tooltip("Extra units per day for each point of trust.")]
        [Min(0f)] public float DailyLimitPerTrust = 0.5f;
        [Tooltip("The daily limit never goes above this.")]
        [Min(0)] public int MaxDailyLimit = 12;
        [Tooltip("This one stays under the counter until the crew reaches this street rank (peptides). 0: always on sale.")]
        [Min(0)] public int RequiredRank;
    }

    /// <summary>A supplier: what they sell, how trust works, and what they say.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Vendor", fileName = "Vendor")]
    public class VendorDefinition : ScriptableObject
    {
        public string DisplayName = "Vendor";
        [Header("Shop screen (0.1.29)")]
        public string ShopName = "The shop";
        public string Motto = "";
        [Tooltip("The screen's look: farm or truck.")]
        public string Theme = "farm";

        public List<VendorOffer> Offers = new List<VendorOffer>();

        [Header("Trust")]
        [Min(0)] public int StartingTrust = 0;
        [Tooltip("Trust gained with each completed purchase.")]
        [Min(0)] public int TrustPerPurchase = 1;
        [Min(0)] public int MaxTrust = 20;

        [Header("Dialogue")]
        [TextArea] public string[] GreetingLines = new string[0];
        [TextArea] public string[] ThanksLines = new string[0];
        [TextArea] public string NotEnoughMoneyLine = "You can't afford that.";
        [TextArea] public string DailyLimitLine = "That's all for today.";
        [TextArea] public string BackpackFullLine = "Your bag is full.";
        [TextArea] public string TooFarLine = "Come closer, I can't hear you.";

        [Header("Who they deal with")]
        [Tooltip("The crew must reach this street rank (index into the progress settings' ranks) before this vendor sells.")]
        [Min(0)] public int RequiredRank;
        [TextArea] public string LockedLine = "I don't know you.";
    }
}
