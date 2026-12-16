using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>One street rank: the reputation it starts at and what it opens up.</summary>
    [Serializable]
    public class RankDefinition
    {
        public string Name = "Rank";
        [Tooltip("Reputation needed to reach this rank. The first rank should start at 0.")]
        [Min(0)] public int Threshold;
        [Tooltip("Shown on the rank-up banner, in the Ministry's poster voice.")]
        [TextArea] public string Slogan = string.Empty;
        [Tooltip("One line per thing this rank unlocks, for the phone's Rank tab.")]
        [TextArea] public string Unlocks = string.Empty;
    }

    /// <summary>Tuning for reputation, ranks, Big Ron's loan, upgrades, the lookout and the dusty state.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Progress Settings", fileName = "ProgressSettings")]
    public class ProgressSettings : ScriptableObject
    {
        [Header("Ranks (lowest first)")]
        public List<RankDefinition> Ranks = new List<RankDefinition>();

        [Header("Reputation")]
        [Tooltip("For every completed order.")]
        public int DealReputation = 4;
        [Tooltip("Extra for an order delivered inside its time window.")]
        public int OnTimeReputation = 3;
        [Tooltip("Extra when every unit handed over was packed at least this well.")]
        public int WellPackedReputation = 3;
        [Range(0, 100)] public int WellPackedQuality = 85;
        [Tooltip("Extra when the customer ends up happier (loyalty went up).")]
        public int HappyCustomerReputation = 2;
        [Tooltip("For a sale to a passer-by on the street.")]
        public int StreetSaleReputation = 2;
        [Tooltip("Lost when a crew member is arrested (never below 0).")]
        [Min(0)] public int ArrestReputationLoss = 8;

        [Header("Big Ron's loan")]
        [Tooltip("What the crew owes Big Ron once he's lent them the money.")]
        [Min(0)] public int LoanAmount = 500;
        [Tooltip("What Big Ron actually hands over when you meet him (0.1.18). The rest is 'for his trouble'.")]
        [Min(0)] public int LoanCash = 200;
        [Tooltip("Days to pay it all back, counting the day you take it (taken on day 1: due by the end of day 7).")]
        [Min(1)] public int LoanDueDay = 7;
        [Tooltip("Added to what is still owed when a deadline passes (percent, at least $1).")]
        [Min(0f)] public float LateInterestPercent = 10f;
        [Tooltip("Days added to the deadline after it is missed.")]
        [Min(1)] public int ExtensionDays = 3;
        [Tooltip("A save from before the loan gets at least this many days to pay.")]
        [Min(1)] public int MigratedDaysToPay = 3;
        public int LoanPaidReputation = 40;
        [Tooltip("Big Ron's texts when the deadline passes. {owed} = the new amount, {day} = the new deadline day.")]
        [TextArea] public string[] GuiltTrips = new string[0];
        [TextArea] public string PaidOffText = "Paid in full. I'm not crying, you're crying. The Bolt & Brick catalogue is open, kid.";
        [Tooltip("Big Ron's text to the whole crew when someone takes the loan. {name}, {cash}, {owed}, {day}.")]
        [TextArea] public string LoanTakenText = "{name} came round. ${cash} in the crew pot, ${owed} back to me by the end of day {day}. " +
                                                  "The other bit's for my trouble. Pay at my envelope in the lock-up.";

        [Header("Upgrades (order is saved: append only)")]
        public List<UpgradeDefinition> Upgrades = new List<UpgradeDefinition>();

        [Header("Homemade powder (0.1.23)")]
        [Tooltip("Only orderable once the crew owns the blender setup.")]
        public ProductDefinition Homemade;
        [Tooltip("The other things the blender makes (0.1.24: shakes, bars): also only orderable once the crew owns it.")]
        public List<ProductDefinition> MadeAtBlender = new List<ProductDefinition>();

        [Header("Whey")]
        public ProductDefinition Whey;
        [Tooltip("Whey orders and Dmitri's truck open at this rank (index into Ranks).")]
        [Min(0)] public int WheyRank = 1;
        [TextArea] public string DmitriIntroText = "Friend. I hear your name around. I have truck, I have whey. Old rail yard, east of the wall. Come alone. Or with friends. I am not picky.";

        [Header("Peptides")]
        public ProductDefinition Peptides;
        [Tooltip("Peptides on Flexlist and Dmitri's truck from this rank (index into Ranks).")]
        [Min(0)] public int PeptidesRank = 2;
        [TextArea] public string DmitriPeptidesText = "Friend. You are big name now, so I show you the cold box. Peptides. Tiny vials, enormous arms. " +
                                                      "Nobody buys only peptides, they buy peptides AND protein. Is like wine and cheese. Old rail yard.";

        [Header("Dusty (spilled powder)")]
        [Tooltip("Spilling at least this many grams while packing powder leaves you dusty.")]
        [Min(0f)] public float DustSpillGrams = 15f;
        [Tooltip("Game hours the dust stays on unless washed off at a sink.")]
        [Min(0f)] public float DustHours = 4f;
        [Tooltip("Officers' suspicion rises this many times faster at a dusty player they can see.")]
        [Min(1f)] public float DustSuspicionMultiplier = 2.5f;

        [Header("Lookout")]
        [Tooltip("The lookout texts when an officer comes this close to the garage.")]
        [Min(1f)] public float LookoutRadius = 24f;
        public Vector3 GarageCentre = new Vector3(15f, 0f, 0f);
        [Tooltip("Real seconds before the lookout texts about the same officer again.")]
        [Min(1f)] public float LookoutCooldownSeconds = 60f;
    }
}
