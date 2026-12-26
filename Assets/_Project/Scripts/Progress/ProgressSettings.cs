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
        [Tooltip("What the crew has to do for this rank, besides the reputation.")]
        public RankJobKind Job;
        [Tooltip("How many: posters, people or resistance.")]
        [Min(1)] public int JobGoal = 1;
        [Tooltip("The job in a few words, for the rank box and the phone.")]
        public string JobText = string.Empty;
        [Tooltip("Ron's text when the reputation is there and the job isn't.")]
        [TextArea] public string JobNudge = string.Empty;
        [Tooltip("Ron's text when the job is done before the reputation is there. Empty: he says nothing.")]
        [TextArea] public string JobDoneText = string.Empty;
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
        [Tooltip("One extra for every full this many dollars paid for the order.")]
        [Min(1)] public int DollarsPerReputation = 20;
        [Tooltip("The most an order's size can add.")]
        [Min(0)] public int MostSizeReputation = 8;
        [Tooltip("From this rank the size of an order counts double: the whole town is watching what you move.")]
        [Min(0)] public int DoubleSizeRank = 4;
        [Tooltip("For a sale to a passer-by on the street.")]
        public int StreetSaleReputation = 2;
        [Tooltip("The most a street sale's size can add.")]
        [Min(0)] public int MostStreetSizeReputation = 3;
        [Tooltip("The first time a crate from a heist, the night boat or the Minister's freezer reaches home.")]
        [Min(0)] public int CrateHomeReputation = 10;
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

        [Header("The Harbour")]
        [Tooltip("Fish, from the captain at the Harbour. Sells from the moment the tunnel is open.")]
        public ProductDefinition Fish;

        [Header("Peptides")]
        public ProductDefinition Peptides;
        [Tooltip("Peptides on Flexlist and Dmitri's truck from this rank (index into Ranks).")]
        [Min(0)] public int PeptidesRank = 2;
        [TextArea] public string DmitriPeptidesText = "Friend. You are big name now, so I show you the cold box. Peptides. Tiny vials, enormous arms. " +
                                                      "Nobody buys only peptides, they buy peptides AND protein. Is like wine and cheese. Old rail yard.";

        [Header("Steroids: the old book, Big Ron, the chemist and the lab")]
        public ProductDefinition Steroids;
        public ProductDefinition Syringes;
        [Tooltip("The lab table (furniture, sold by the chemist, not the catalogue).")]
        public UpgradeDefinition Lab;
        [Tooltip("The old book's spot: the little free library by the Maple Heights fountain.")]
        public Vector3 BookPosition = new Vector3(5.5f, 0f, 113.5f);
        [Tooltip("Where the chemist hangs about: behind the old rail yard, past Dmitri's truck.")]
        public Vector3 ChemistPosition = new Vector3(71f, 0f, 47f);
        public float ChemistYaw = 200f;
        [Min(1)] public int WheyPerBatch = 1;
        [Min(1)] public int SyringesPerBatch = 2;
        [Min(1)] public int DosesPerBatch = 3;
        [Tooltip("Personal heat for cooking a batch: the fumes get into your hoodie.")]
        [Min(0f)] public float CookHeat = 6f;
        [TextArea(4, 10)] public string BookText =
            "MIGHTY MEN OF THE OLD DAYS (1987, water-damaged)\n\n" +
            "\"Before the Wellness Acts, a strongman named Big Sven pulled a city bus up Maple Hill with his teeth, then went back down " +
            "for the bus driver. Gyms stood on every corner. Grandmothers deadlifted their grandsons for fun. Arms were the size of " +
            "hams, and hams were legal.\n\nThe secret of the champions? Discipline, eggs, and something they called THE JUICE: " +
            "steroids, cooked up in back rooms by men in lab coats. It made the strong stronger and the big enormous. Then the " +
            "Ministry banned it, then banned the word, then banned the shelf it was written on.\"\n\n" +
            "Someone has underlined \"steroids\" three times. Big Ron would know about this.";
        [TextArea(3, 8)] public string RonSteroidsText =
            "Steroids? Kid, where did you dig that up. Back in the day the big lads had the juice: made-up hormones that made your " +
            "muscles think they were being paid overtime. Made you huge. Made your heart work like a Ministry clerk on deadline. " +
            "Banned twice, then the ban got banned. A smart guy like you could probably cook it. You need a proper lab table and " +
            "clean syringes. There's a fella behind the old rail yard, past Dmitri's truck. Calls himself the Professor. Sells both. " +
            "Tell him Ron sent you. Don't touch his hair.";
        public string ChemistName = "The Professor";
        [TextArea] public string ChemistLockedLine = "\"I'm a retired botanist. I sell... ferns. Who sent you? Nobody? Then ferns.\"";
        [TextArea] public string[] ChemistGreetings =
        {
            "\"Ron sent you. Of course he did. Lab tables, syringes, no receipts. Mind the beakers, they're older than you.\"",
            "\"Science! Forbidden science! Also, cash only.\"",
        };
        [TextArea] public string ChemistThanksLine = "\"Pleasure. If anything explodes, you never met me. If it works, tell everyone.\"";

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
