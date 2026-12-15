using NUnit.Framework;
using ProteinUnderground.Progress;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.32: the story's chapters, read from what the crew has now.</summary>
    public class ChapterTests
    {
        static ChapterDefinition[] Chapters() => new[]
        {
            new ChapterDefinition
            {
                Title = "THE LOCK-UP",
                Goals = new[]
                {
                    new ChapterGoal { Kind = ChapterGoalKind.PayRon },
                    new ChapterGoal { Kind = ChapterGoalKind.ReachRank, Value = 1 },
                    new ChapterGoal { Kind = ChapterGoalKind.OwnUpgrade, UpgradeId = "garage" },
                },
            },
            new ChapterDefinition
            {
                Title = "THE GARAGE",
                Goals = new[]
                {
                    new ChapterGoal { Kind = ChapterGoalKind.LaunchBrand },
                    new ChapterGoal { Kind = ChapterGoalKind.HireRunners, Value = 2 },
                },
            },
        };

        [Test]
        public void TheCurrentChapter_IsTheFirstWithAGoalLeft()
        {
            var chapters = Chapters();
            var p = new ChapterProgress { Owns = id => false };
            Assert.That(ChapterRules.Current(chapters, p), Is.EqualTo(0));
            Assert.That(ChapterRules.DoneCount(chapters[0], p), Is.EqualTo(0));

            p.LoanPaid = true;
            p.Rank = 1;
            Assert.That(ChapterRules.DoneCount(chapters[0], p), Is.EqualTo(2));
            Assert.That(ChapterRules.Current(chapters, p), Is.EqualTo(0), "the garage is still to buy");

            p.Owns = id => id == "garage";
            Assert.That(ChapterRules.Current(chapters, p), Is.EqualTo(1));

            p.HasBrand = true;
            p.Runners = 1;
            Assert.That(ChapterRules.Current(chapters, p), Is.EqualTo(1), "one runner isn't two");
            p.Runners = 2;
            Assert.That(ChapterRules.Current(chapters, p), Is.EqualTo(2), "every chapter done");
        }

        [Test]
        public void LaterGoals_CanBeDoneEarly()
        {
            var chapters = Chapters();
            var p = new ChapterProgress { HasBrand = true, Runners = 3, Owns = id => false };
            Assert.That(ChapterRules.IsDone(chapters[1], p), Is.True);
            Assert.That(ChapterRules.Current(chapters, p), Is.EqualTo(0), "chapters still go in order");
        }

        [Test]
        public void Chapters_StartAfterTheFirstSale()
        {
            Assert.That(ChapterRules.Showing(PlanStep.MeetRon | PlanStep.BuyGoods), Is.False, "Kevin's job (or Ron's Plan) comes first");
            Assert.That(ChapterRules.Showing(PlanStep.Sell), Is.True);
            Assert.That(ChapterRules.Fill("Sold as {brand}.", "Gainz"), Is.EqualTo("Sold as Gainz."));
        }
    }
}
