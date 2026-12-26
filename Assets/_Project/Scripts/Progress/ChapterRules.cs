using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>What a chapter goal asks for (0.1.32). Everything is read from what the crew has now, so nothing new is saved.</summary>
    public enum ChapterGoalKind : byte
    {
        PayRon,
        ReachRank,
        OwnUpgrade,
        LaunchBrand,
        HireRunners,
        /// <summary>The job for a rank (see <see cref="RankJobRules"/>).</summary>
        RankJob,
        /// <summary>The truth about Thyme's dinner, on the air (<see cref="World.MinistryDirector.Told"/>).</summary>
        TellTheTown,
        /// <summary>A crate from the Minister's freezer, at home.</summary>
        FindTheProof,
        /// <summary>The long table in Maple Square is full (<see cref="World.LiberationRules.Portions"/>).</summary>
        FeedTheCrowd,
        /// <summary>Every regular in town has been jacked on your product (<see cref="Sales.ArcRules.IsJacked"/>).</summary>
        JackTheRegulars,
    }

    [Serializable]
    public class ChapterGoal
    {
        public ChapterGoalKind Kind;
        [Tooltip("ReachRank, RankJob: the rank index. HireRunners: how many runners.")]
        public int Value;
        [Tooltip("OwnUpgrade: the upgrade's Id (garage, blender...).")]
        public string UpgradeId = string.Empty;
        public string Text = string.Empty;
    }

    /// <summary>One chapter of the story, from garage dealer to resistance leader: Ron's goals, and what happens when they're done.</summary>
    [Serializable]
    public class ChapterDefinition
    {
        public string Title = "Chapter";
        [Tooltip("Ron's text when the chapter starts (not for the first chapter, which follows the Kevin Job).")]
        [TextArea(2, 4)] public string Intro = string.Empty;
        public ChapterGoal[] Goals = new ChapterGoal[0];
        [Tooltip("Ron's text when the chapter's goals are all done.")]
        [TextArea(2, 4)] public string Outro = string.Empty;
        [Tooltip("Minister Thyme on TV when the chapter ends. Empty: no broadcast. {brand} = the crew's brand.")]
        public string BroadcastTitle = string.Empty;
        [TextArea(2, 5)] public string BroadcastText = string.Empty;
        public string BroadcastSlogan = string.Empty;
    }

    /// <summary>What the crew has now, as far as chapter goals care.</summary>
    public struct ChapterProgress
    {
        public bool LoanPaid;
        public int Rank;
        public bool HasBrand;
        public int Runners;
        /// <summary>Whether the crew owns the upgrade with this Id.</summary>
        public Func<string, bool> Owns;
        /// <summary>The finished rank jobs, a bit per rank.</summary>
        public int Jobs;
        /// <summary>The last chapter's goals.</summary>
        public bool Told, SteakHome, Fed;
        public int Jacked, Regulars;
    }

    /// <summary>The story's chapters (pure).</summary>
    public static class ChapterRules
    {
        public static bool IsDone(ChapterGoal goal, in ChapterProgress p)
        {
            if (goal == null)
                return true;
            switch (goal.Kind)
            {
                case ChapterGoalKind.PayRon: return p.LoanPaid;
                case ChapterGoalKind.ReachRank: return p.Rank >= goal.Value;
                case ChapterGoalKind.OwnUpgrade: return p.Owns != null && p.Owns(goal.UpgradeId);
                case ChapterGoalKind.LaunchBrand: return p.HasBrand;
                case ChapterGoalKind.RankJob: return (p.Jobs & (1 << goal.Value)) != 0;
                case ChapterGoalKind.HireRunners: return p.Runners >= goal.Value;
                case ChapterGoalKind.TellTheTown: return p.Told;
                case ChapterGoalKind.FindTheProof: return p.SteakHome;
                case ChapterGoalKind.FeedTheCrowd: return p.Fed;
                case ChapterGoalKind.JackTheRegulars: return p.Regulars > 0 && p.Jacked >= p.Regulars;
                default: return false;
            }
        }

        public static bool IsDone(ChapterDefinition chapter, in ChapterProgress p)
        {
            if (chapter == null || chapter.Goals == null)
                return true;
            foreach (var goal in chapter.Goals)
            {
                if (!IsDone(goal, p))
                    return false;
            }
            return true;
        }

        public static int DoneCount(ChapterDefinition chapter, in ChapterProgress p)
        {
            var n = 0;
            if (chapter?.Goals == null)
                return n;
            foreach (var goal in chapter.Goals)
            {
                if (IsDone(goal, p))
                    n++;
            }
            return n;
        }

        /// <summary>The first chapter not done yet; chapters.Count once the story so far is all done.</summary>
        public static int Current(IReadOnlyList<ChapterDefinition> chapters, in ChapterProgress p)
        {
            if (chapters == null)
                return 0;
            for (var i = 0; i < chapters.Count; i++)
            {
                if (!IsDone(chapters[i], p))
                    return i;
            }
            return chapters.Count;
        }

        /// <summary>The chapters run after the first sale (the Kevin Job, or Ron's Plan up to it).</summary>
        public static bool Showing(PlanStep plan) => GuideRules.IsDone(plan, PlanStep.Sell);

        public static string Fill(string text, string brand) => string.IsNullOrEmpty(text) ? text : text.Replace("{brand}", brand ?? string.Empty);
    }
}
