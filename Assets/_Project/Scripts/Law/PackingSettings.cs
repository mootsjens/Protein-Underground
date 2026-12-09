using System;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>All tuning for packing goods at the garage workbench: the milk and egg minigames, scores and practice.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Packing Settings", fileName = "PackingSettings")]
    public class PackingSettings : ScriptableObject
    {
        [Serializable]
        public struct Grade
        {
            [Tooltip("Lowest score that gets this grade.")]
            [Range(0, 100)] public int MinScore;
            public string Name;
            [Tooltip("What Big Ron's packing manual says about it.")]
            public string Line;
            [Tooltip("Said instead for a carton of milk (empty = the line above).")]
            public string CartonLine;
        }

        [Header("Milk: pour")]
        [Tooltip("The fill line on the carton (0-1).")]
        [Range(0.3f, 1f)] public float TargetFill = 0.85f;
        [Tooltip("How far from the line still counts as spot on.")]
        [Range(0f, 0.3f)] public float FillTolerance = 0.06f;
        [Tooltip("Fill per second at full tilt.")]
        [Min(0.05f)] public float PourRate = 0.55f;
        [Tooltip("Tilt (0-1) above which milk sloshes past the carton.")]
        [Range(0.2f, 1f)] public float SpillTilt = 0.8f;
        [Tooltip("Score lost per 0.01 of fill away from the line (beyond the tolerance).")]
        public float FillPenaltyPerPercent = 2.5f;
        [Tooltip("Score lost per 0.01 of milk spilled.")]
        public float SpillPenaltyPerPercent = 3f;
        [Tooltip("Score lost for folding the gable top before both side flaps.")]
        public float CrookedPenalty = 20f;
        [Tooltip("Score lost for an unsealed top (times the share left unpressed).")]
        public float SealPenalty = 25f;
        [Tooltip("Score before the optional stamp.")]
        [Range(0, 100)] public int MilkBaseScore = 95;
        [Tooltip("Bonus for a perfectly straight BEST BEFORE stamp.")]
        public float StampBonus = 5f;

        [Header("Eggs")]
        [Tooltip("Eggs dropped while the hand moves faster than this (screen heights per second) crack.")]
        [Min(0.1f)] public float CrackSpeed = 1.3f;
        [Tooltip("Carrying an egg faster than this (screen heights per second) breaks it in your hand.")]
        [Min(0.1f)] public float CarryBreakSpeed = 3.5f;
        [Tooltip("Score lost for each cracked egg.")]
        public float CrackPenalty = 7f;
        [Tooltip("A dozen with this many cracked eggs is ruined and thrown away.")]
        [Min(1)] public int RuinCracks = 6;
        [Tooltip("Score lost for each yolk drip not wiped up with the cloth.")]
        public float DripPenalty = 6f;
        [Tooltip("Turns of cling film round the box.")]
        [Min(0.5f)] public float FilmTurns = 2.5f;
        [Tooltip("Score lost for a label at the worst angle (scaled by how crooked it is).")]
        public float LabelPenalty = 15f;
        [Range(0, 100)] public int EggBaseScore = 100;
        [Tooltip("Store-bought silken tofu (0.1.11): real seconds of scooping that hollow out one cup.")]
        [Min(0.05f)] public float ScrapeSecondsPerCup = 0.45f;
        [Tooltip("Scooping on past this share of a cup goes right through the tofu (1.8 = 80% too long).")]
        [Min(1.05f)] public float ScrapeTearAt = 1.8f;
        [Tooltip("Points off per cup scooped right through.")]
        public float TornCupPenalty = 4f;

        [Header("Powder (whey into kale smoothie bags)")]
        [Tooltip("Grams one bag should hold.")]
        [Min(10f)] public float TargetGrams = 500f;
        [Tooltip("How far from the target still counts as spot on.")]
        [Min(0f)] public float GramsTolerance = 15f;
        [Tooltip("Grams in one full scoop (a shaky hand drops some on the way).")]
        [Min(1f)] public float ScoopGrams = 90f;
        [Tooltip("Grams per second poured from a tilted scoop at full tilt.")]
        [Min(1f)] public float PowderPourRate = 140f;
        [Tooltip("Moving a full scoop faster than this (metres per second on the bench, smoothed) spills powder.")]
        [Min(0.1f)] public float PowderSpillSpeed = 0.8f;
        [Tooltip("Score lost per gram away from the target (beyond the tolerance).")]
        public float PenaltyPerGramOff = 0.35f;
        [Tooltip("Score lost per gram spilled.")]
        public float PenaltyPerGramSpilled = 0.8f;
        [Tooltip("Score lost for an unsealed top (times the share left unsealed).")]
        public float PowderSealPenalty = 30f;
        [Tooltip("Score lost for a label at the worst angle.")]
        public float PowderLabelPenalty = 15f;
        [Range(0, 100)] public int PowderBaseScore = 100;

        [Header("Wobble (stamp and label)")]
        [Tooltip("Largest wobble angle in degrees.")]
        public float WobbleDegrees = 25f;
        [Tooltip("Wobbles per second.")]
        public float WobbleSpeed = 1.6f;

        [Header("Practice")]
        [Tooltip("Units of one kind a player must pack before it gets easier.")]
        [Min(1)] public int PracticeUnits = 10;
        [Tooltip("How much looser the timings get after practice (0.25 = 25%).")]
        [Range(0f, 1f)] public float PracticeLoosen = 0.25f;

        [Header("Grades (highest first)")]
        public Grade[] Grades =
        {
            new Grade { MinScore = 95, Name = "Flawless", Line = "Flawless. Even the Ministry would eat this." },
            new Grade { MinScore = 85, Name = "Neat", Line = "Neat. Looks suspiciously vegan." },
            new Grade { MinScore = 60, Name = "Passable", Line = "Passable. Just don't let anyone shake it." },
            new Grade { MinScore = 40, Name = "Lumpy", Line = "Lumpy. Pray they don't open it." },
            new Grade { MinScore = 0, Name = "Disaster", Line = "This tofu is leaking yolk.", CartonLine = "Most of this milk is on the bench." },
        };
    }
}
