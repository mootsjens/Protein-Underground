using System;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>One day's mood on the black market for one product (0.1.25): it sells for more (or less), more customers ask for
    /// it, and deals in it draw more (or less) heat.</summary>
    [Serializable]
    public class DemandTrend
    {
        public ProductDefinition Product;
        [Tooltip("Customers' offers and street prices are multiplied by this.")]
        [Range(0.3f, 3f)] public float PriceMultiplier = 1.3f;
        [Tooltip("Chance that a customer who wants it orders this rather than something else.")]
        [Range(0f, 1f)] public float OrderBias = 0.4f;
        [Tooltip("Heat from deals in it is multiplied by this.")]
        [Range(0f, 4f)] public float HeatMultiplier = 1f;
        [Tooltip("The morning text.")]
        [TextArea] public string Text = "Everyone wants it today.";
        [Tooltip("Short line for Flexlist, e.g. \"+30% today\".")]
        public string Short = "Hot today";
    }

    /// <summary>Tuning for daily demand swings (0.1.25): each morning one product is hot, risky or flooding the market.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Demand Settings", fileName = "DemandSettings")]
    public class DemandSettings : ScriptableObject
    {
        [Tooltip("Chance of a quiet day with no trend.")]
        [Range(0f, 1f)] public float QuietChance = 0.2f;
        [Tooltip("Who the morning text is from.")]
        public string Sender = "Flexlist Trends";
        [Tooltip("Only add at the end: the day's trend is synced by position.")]
        public DemandTrend[] Trends = new DemandTrend[0];
    }
}
