using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    [Serializable]
    public class CustomerReferral
    {
        [Tooltip("The new customer this one introduces.")]
        public CustomerDefinition Customer;
        [Tooltip("Loyalty (0-100) this customer needs before they pass your number on.")]
        [Range(0, 100)] public int LoyaltyThreshold = 30;
    }

    /// <summary>A black-market customer: who they are, what they want and how they behave.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Customer", fileName = "Customer")]
    public class CustomerDefinition : ScriptableObject
    {
        [Tooltip("Stable id used in saves and logs. Never change it once shipped.")]
        public string Id = "customer";
        public string DisplayName = "Customer";
        [TextArea] public string Bio = "";
        public Color Color = Color.gray;

        [Header("Orders")]
        public List<ProductDefinition> WantedProducts = new List<ProductDefinition>();
        [Min(1)] public int MinQuantity = 1;
        [Min(1)] public int MaxQuantity = 2;
        [Tooltip("The most this customer will pay for one order.")]
        [Min(1)] public int BudgetPerOrder = 40;

        [Header("Personality")]
        [Tooltip("0 = relaxed, 1 = sees officers everywhere. Raises how far away a watcher spooks them.")]
        [Range(0f, 1f)] public float Paranoia = 0.3f;
        [Tooltip("0 = never accepts a counter-offer, 1 = loves to haggle.")]
        [Range(0f, 1f)] public float HaggleTolerance = 0.5f;
        [Tooltip("0 = hates the regime, 1 = would report their own gran. How likely they report you when you offer them something on the street.")]
        [Range(0f, 1f)] public float RegimeLoyalty = 0.1f;

        [Header("Home")]
        [Tooltip("Where their front door is in the Burrows. They idle near it and can meet you there.")]
        public Vector3 HomePosition;
        [Tooltip("Knows you from the start of a new game.")]
        public bool KnownAtStart;
        public List<CustomerReferral> Referrals = new List<CustomerReferral>();

        [Header("Texts")]
        [Tooltip("Order texts. Placeholders: {amount} {price} {spot} {time}.")]
        [TextArea] public string[] OrderLines = new string[0];
        [Tooltip("First text after a referral. Placeholder: {referrer}.")]
        [TextArea] public string IntroLine = "{referrer} sent me. Heard you can get the good stuff.";
        [TextArea] public string ThanksLine = "Pleasure doing business.";
        [TextArea] public string AnnoyedLine = "I waited for ages. Not cool.";
        [TextArea] public string LateLine = "You're late. My gains were shrinking.";
        [TextArea] public string SpookedLine = "Not with someone watching. Later.";
    }
}
