using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>All tuning for heat, officers, the checkpoint, searches, fines and jail.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Heat Settings", fileName = "HeatSettings")]
    public class HeatSettings : ScriptableObject
    {
        [Header("Personal heat (0-100)")]
        [Tooltip("Heat for every completed deal.")]
        public float DealHeat = 4f;
        [Tooltip("Extra heat when an officer sees the deal.")]
        public float DealSeenHeat = 20f;
        [Tooltip("Heat per second while an officer sees you carrying undisguised contraband.")]
        public float ContrabandSeenHeatPerSecond = 2f;
        [Tooltip("Heat when a search finds something.")]
        public float FailedSearchHeat = 25f;
        [Tooltip("Heat when you run from an officer who wanted to search you.")]
        public float FledHeat = 10f;
        [Tooltip("Heat for being out after curfew (curfew arrives in milestone 6).")]
        public float CurfewHeat = 8f;
        [Tooltip("Personal heat lost per game hour.")]
        public float PersonalDecayPerHour = 3f;

        [Header("District heat (0-100, the Burrows)")]
        [Tooltip("Share of every personal heat gain that also goes to the district.")]
        [Range(0f, 1f)] public float DistrictShare = 0.35f;
        [Tooltip("District heat lost per game hour.")]
        public float DistrictDecayPerHour = 1f;

        [Header("Conspicuous buyers (muscle you sold them, 0-100)")]
        [Tooltip("Buyers with more muscle from your product than this start heating up the district.")]
        [Range(0f, 100f)] public float ConspicuousBonus = 30f;
        [Tooltip("District heat per game hour from one buyer at 100 bonus muscle (scales down to 0 at the threshold).")]
        [Min(0f)] public float ConspicuousHeatPerHour = 0.6f;
        [Tooltip("Buyers with more muscle from your product than this can be stopped and questioned.")]
        [Range(0f, 100f)] public float QuestionBonus = 60f;
        [Tooltip("Chance per game hour that a buyer at 100 bonus muscle is questioned (scales down to 0 at the threshold).")]
        [Range(0f, 1f)] public float QuestionChancePerHour = 0.03f;
        [Tooltip("District heat when a buyer is questioned.")]
        [Min(0f)] public float QuestionHeat = 8f;
        [Tooltip("Share of the buyer's bonus muscle lost when questioned (confiscated shaker, celery plan).")]
        [Range(0f, 1f)] public float QuestionBonusLost = 0.5f;

        [Header("Checkpoint search chance (0-1)")]
        public float CheckpointBaseChance = 0.05f;
        [Tooltip("Added per point of personal heat.")]
        public float CheckpointChancePerHeat = 0.006f;
        [Tooltip("Added per undisguised unit of contraband.")]
        public float CheckpointChancePerUnit = 0.12f;
        [Tooltip("Added per disguised unit, times what the cover fails to hide (1 - protection).")]
        public float CheckpointChancePerDisguisedUnit = 0.12f;
        [Range(0f, 1f)] public float CheckpointMaxChance = 0.95f;
        [Tooltip("Real seconds before the same player can be checked at the gate again.")]
        public float CheckpointCooldownSeconds = 20f;

        [Header("Getting caught")]
        [Tooltip("Share of the team's cash taken as a fine.")]
        [Range(0f, 1f)] public float FineShare = 0.2f;
        [Tooltip("Smallest fine, if the team has that much.")]
        [Min(0)] public int MinimumFine = 10;
        [Tooltip("Caught with personal heat at or above this: arrested instead of just fined.")]
        public float ArrestHeat = 70f;

        [Header("Jail")]
        public float JailHours = 3f;
        [Min(0)] public int Bail = 40;
        [Tooltip("Personal heat is multiplied by this on release.")]
        [Range(0f, 1f)] public float ReleaseHeatFactor = 0.5f;

        [Header("Officers")]
        public float VisionRange = 14f;
        [Tooltip("The hotter you are, the further officers notice you (still only in line of sight): at 100 personal heat their " +
                 "range is this much longer. 1 = twice as far.")]
        [Min(0f)] public float HeatVisionBonus = 1f;
        [Tooltip("Full width of the vision cone in degrees.")]
        public float VisionAngle = 70f;
        [Tooltip("Suspicion (0-1) per second while an officer sees undisguised contraband.")]
        public float SuspicionPerSecond = 0.35f;
        [Tooltip("Suspicion added at once when an officer sees a deal.")]
        public float DealSeenSuspicion = 1f;
        public float SuspicionDecayPerSecond = 0.12f;
        [Tooltip("At district heat 100 officers notice this many times faster.")]
        public float DistrictNoticeMultiplier = 2f;
        [Tooltip("District heat at which the reserve officer starts patrolling.")]
        public float ExtraOfficerHeat = 40f;
        public float PatrolSpeed = 2f;
        public float ChaseSpeed = 4.2f;
        [Tooltip("Real seconds before giving up on a hired runner. Player chases depend on sight.")]
        public float ChaseGiveUpSeconds = 25f;
        public float SearchDistance = 2.6f;

        [Header("Player pursuit")]
        [Min(1f)] public float PursuitSpeed = 6.25f;
        [Min(1f)] public float HotPursuitSpeed = 7.1f;
        [Min(0f)] public float ReactionSeconds = .6f;
        [Tooltip("Metres from which he leaps. Further away leaves more time to sidestep.")]
        [Min(.5f)] public float CatchDistance = 3.5f;
        [Min(1f)] public float LoseSightSeconds = 7f;
        [Min(0f)] public float ExtraSearchSeconds = 5f;
        [Tooltip("Real seconds a search takes.")]
        public float SearchSeconds = 3.5f;

        [Header("Handing goods over")]
        [Tooltip("An officer who sees you handing goods over gets suspicious this many times faster than for carrying.")]
        [Min(0f)] public float HandoverSeenSuspicionMultiplier = 4f;
        [Tooltip("Heat per second while an officer watches you hand goods over.")]
        [Min(0f)] public float HandoverSeenHeatPerSecond = 3f;
        [Tooltip("Real seconds a handover counts as going on without news from the player (a crash or a closed game).")]
        [Min(1f)] public float HandoverTimeoutSeconds = 30f;

        [Header("Packing")]
        [Tooltip("An officer who sees you packing gets suspicious this many times faster than for carrying.")]
        [Min(0f)] public float WrapSeenSuspicionMultiplier = 3f;
        [Tooltip("Heat per second while an officer watches you pack.")]
        [Min(0f)] public float WrapSeenHeatPerSecond = 4f;
        [Tooltip("Packed stacks below this quality (0-100) are found more often.")]
        [Range(0, 100)] public int LowPackQuality = 40;
        [Tooltip("A poorly packed stack's cover protection is multiplied by this.")]
        [Range(0f, 1f)] public float LowPackProtectionFactor = 0.5f;
        [Tooltip("Packed stacks at or above this quality get a small bonus.")]
        [Range(0, 100)] public int HighPackQuality = 85;
        [Tooltip("Added to the cover protection of a beautifully packed stack.")]
        [Range(0f, 0.5f)] public float HighPackProtectionBonus = 0.05f;
        [Tooltip("A search that finds at least this many empty wrappers makes the officer wonder.")]
        [Min(1)] public int LooseWrapperThreshold = 8;
        [Tooltip("Heat for being searched with that many empty wrappers.")]
        [Min(0f)] public float LooseWrapperHeat = 4f;
        [Header("Public order (Walk, Don't Run Act and Assembly Limit)")]
        [Tooltip("Heat when an officer sees a player break a public-order decree.")]
        [Min(0f)] public float PublicOrderHeat = 6f;
        [Tooltip("How much that officer's suspicion of the player grows.")]
        [Range(0f, 1f)] public float PublicOrderSuspicion = 0.35f;
        [Tooltip("Real seconds before the same player can be caught breaking it again.")]
        [Min(0f)] public float PublicOrderCooldownSeconds = 20f;
        [Tooltip("Players this close together (metres) count as one gathering.")]
        [Min(0.5f)] public float AssemblyRadius = 4f;

        public string[] LooseWrapperLines =
        {
            "That's a lot of tofu boxes for one person.",
            "All these empty oat cartons? Planning a very thirsty picnic?",
            "Why do you carry so much packaging and so little food?",
        };

        [Header("Lines")]
        public string[] SearchLines =
        {
            "Arms up, citizen. Is that a bicep? Those are restricted.",
            "Routine nutrition check. Why do you smell faintly of omelette?",
            "Empty your bag. Slowly. No sudden gains.",
            "You look... sturdy. Suspiciously sturdy.",
        };
        public string[] CaughtLines =
        {
            "Contraband! This is going in the compost, and so is your afternoon.",
            "Animal protein! I'm telling the Minister. And my mum.",
            "Confiscated. Eat a lentil and think about what you've done.",
        };
        public string[] CleanLines =
        {
            "Clean. Suspiciously clean. Move along.",
            "Nothing. Go eat some kale, citizen.",
            "Fine. But I've got my eye on your shoulders.",
        };
        public string[] JailLines =
        {
            "Your cellmate offers you a raw carrot. You decline. Respect.",
            "The guard reads you the Ministry's 400-page leaflet on fibre. Twice.",
            "Lunch is a single cucumber, thinly sliced, served with a lecture.",
            "You do push-ups in the corner. The guard pretends not to notice.",
        };
    }
}
