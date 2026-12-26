using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Progress;
using ProteinUnderground.Regime;
using UnityEditor;

namespace ProteinUnderground.Tests
{
    /// <summary>Every rank takes reputation and one job.</summary>
    public class RankJobTests
    {
        static readonly List<RankDefinition> s_Ranks = new List<RankDefinition>
        {
            new RankDefinition { Name = "Scrawny", Threshold = 0 },
            new RankDefinition { Name = "Hustler", Threshold = 60, Job = RankJobKind.PastePoster, JobText = "Paste" },
            new RankDefinition { Name = "Supplier", Threshold = 200, Job = RankJobKind.PayRon, JobText = "Pay" },
            new RankDefinition { Name = "Distributor", Threshold = 500, Job = RankJobKind.HireRunners, JobGoal = 2, JobText = "Hire" },
            new RankDefinition { Name = "Kingpin", Threshold = 1000, Job = RankJobKind.CrateHome, JobText = "Crate" },
        };

        [TestCase(59, 0b10, 0)]
        [TestCase(60, 0, 0)]
        [TestCase(60, 0b10, 1)]
        [TestCase(5000, 0b10, 1)]
        [TestCase(5000, 0b1010, 1)] // the third job doesn't make up for the second
        [TestCase(5000, 0b1110, 3)]
        [TestCase(210, 0b11110, 2)]
        public void Rank_TakesReputationAndEveryJobUpToIt(int reputation, int jobs, int rank) =>
            Assert.That(RankJobRules.RankFor(reputation, jobs, s_Ranks), Is.EqualTo(rank));

        [Test]
        public void WithoutAJob_ReputationIsEnough()
        {
            var ranks = new List<RankDefinition> { new RankDefinition(), new RankDefinition { Threshold = 60 } };
            Assert.That(RankJobRules.RankFor(60, 0, ranks), Is.EqualTo(1));
            Assert.That(RankJobRules.WaitsForJob(60, 0, ranks), Is.False);
            Assert.That(RankJobRules.RankFor(60, 0, null), Is.EqualTo(0));
        }

        [Test]
        public void WaitsForJob_OnlyWhenTheReputationIsThere()
        {
            Assert.That(RankJobRules.WaitsForJob(59, 0, s_Ranks), Is.False);
            Assert.That(RankJobRules.WaitsForJob(60, 0, s_Ranks), Is.True);
            Assert.That(RankJobRules.WaitsForJob(60, 0b10, s_Ranks), Is.False);
            Assert.That(RankJobRules.WaitsForJob(5000, 0b11110, s_Ranks), Is.False, "the top rank");
            Assert.That(ProgressRules.ProgressFrom(0, 90, s_Ranks), Is.EqualTo(1f), "the bar stays full while it waits");
        }

        [Test]
        public void FinishedJobs_StayFinished()
        {
            var jobs = RankJobRules.Collect(0, new RankJobProgress { Posters = 1, Runners = 2 }, s_Ranks);
            Assert.That(jobs, Is.EqualTo(0b1010));
            Assert.That(RankJobRules.Collect(jobs, new RankJobProgress { Runners = 1 }, s_Ranks), Is.EqualTo(0b1010), "painted over, and one quit");
            Assert.That(RankJobRules.Collect(0, new RankJobProgress { Runners = 1 }, s_Ranks), Is.EqualTo(0));
            Assert.That(RankJobRules.Collect(0, new RankJobProgress { LoanPaid = true }, s_Ranks), Is.EqualTo(0b100));
            Assert.That(RankJobRules.Finish(0b10, RankJobKind.CrateHome, s_Ranks), Is.EqualTo(0b10010));
            Assert.That(RankJobRules.Finish(0b10, RankJobKind.None, s_Ranks), Is.EqualTo(0b10));
        }

        [Test]
        public void Line_CountsAndTicks()
        {
            var one = new RankJobProgress { Runners = 1 };
            Assert.That(RankJobRules.Line(3, 0, one, s_Ranks), Is.EqualTo("Hire (1/2)"));
            Assert.That(RankJobRules.Line(3, 0b1000, one, s_Ranks), Is.EqualTo("✓ Hire"));
            Assert.That(RankJobRules.Line(1, 0, one, s_Ranks), Is.EqualTo("Paste"));
            Assert.That(RankJobRules.Line(0, 0, one, s_Ranks), Is.Empty);
            Assert.That(RankJobRules.Line(5, 0, one, s_Ranks), Is.Empty, "past the top rank");
        }

        [TestCase(0)]
        [TestCase(70)]
        [TestCase(700)]
        [TestCase(5000)]
        public void OlderSaves_KeepTheirRank(int reputation)
        {
            var jobs = RankJobRules.Migrate(41, 0, reputation, s_Ranks);
            var rank = ProgressRules.RankFor(reputation, s_Ranks);
            Assert.That(RankJobRules.RankFor(reputation, jobs, s_Ranks), Is.EqualTo(rank));
            Assert.That(RankJobRules.IsDone(rank + 1, jobs, s_Ranks), Is.EqualTo(rank == 4), "the next job is still to do");
            Assert.That(RankJobRules.Migrate(42, 0b10, reputation, s_Ranks), Is.EqualTo(0b10), "a new save knows its own jobs");
        }

        [Test]
        public void Jobs_AreSaved()
        {
            var loaded = SaveRules.FromJson(SaveRules.ToJson(new SaveData { Reputation = 250, RankJobs = 0b10 }));
            Assert.That((loaded.Version >= RankJobRules.FirstVersion, loaded.RankJobs), Is.EqualTo((true, 0b10)));
        }

        [Test]
        public void TheGame_HasAJobForEveryRank_AndTheStoryAsksForThem()
        {
            var ranks = AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset").Ranks;
            Assert.That(ranks[0].Job, Is.EqualTo(RankJobKind.None));
            for (var i = 1; i < ranks.Count; i++)
            {
                Assert.That(RankJobRules.HasJob(i, ranks), Is.True, ranks[i].Name);
                Assert.That(ranks[i].JobText, Is.Not.Empty, ranks[i].Name);
                Assert.That(ranks[i].JobNudge, Is.Not.Empty, ranks[i].Name);
            }
            Assert.That(RepealRules.Grip(ranks[ProgressRules.MinistryRank].JobGoal), Is.EqualTo(.5f).Within(.001f), "the Liberator's job says half");

            var guide = AssetDatabase.LoadAssetAtPath<GuideSettings>("Assets/_Project/Data/Progress/GuideSettings.asset");
            var crew = new ChapterProgress { LoanPaid = true, Rank = 5, HasBrand = true, Runners = 2, Owns = id => true };
            Assert.That(ChapterRules.Current(guide.Chapters, crew), Is.EqualTo(0), "no poster yet");
            crew.Jobs = 0b10;
            Assert.That(ChapterRules.Current(guide.Chapters, crew), Is.EqualTo(2), "no crate yet");
            crew.Jobs = 0b111110;
            Assert.That(ChapterRules.Current(guide.Chapters, crew), Is.EqualTo(4), "a Liberator still has the last chapter to do");
            Assert.That(guide.Chapters.Length, Is.EqualTo(5));
        }
    }
}
