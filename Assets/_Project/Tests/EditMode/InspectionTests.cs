using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Raids;
using ProteinUnderground.UI;
using static ProteinUnderground.Raids.InspectionRules;

namespace ProteinUnderground.Tests
{
    public class InspectionTests
    {
        [Test]
        public void EveryPatternHasThreeDistinctCommands()
        {
            var patterns = new HashSet<int>();
            for (int i=0; i<24; i++)
            {
                var poses = new HashSet<int>();
                int code = 0;
                for (int stage=0; stage<Count; stage++)
                {
                    int cue = Cue(i,stage);
                    Assert.That(cue,Is.InRange(0,3));
                    Assert.IsTrue(poses.Add(cue));
                    code = 4*code+cue;
                }
                Assert.IsTrue(patterns.Add(code));
            }
        }

        [Test]
        public void ClockClosesEachWindowExactlyOnce()
        {
            Assert.AreEqual(Storage,Stage(15,15));
            Assert.AreEqual(Floorboards,Stage(10,15));
            Assert.AreEqual(Bags,Stage(5,15));
            Assert.AreEqual(Count,Stage(0,15));
            Assert.AreEqual(2,WindowLeft(Floorboards,7,15));
            Assert.AreEqual(Count,Stage(-1,15));
        }

        [Test]
        public void CrewGetsOneAnswerPerCheck()
        {
            int answers = Answer(0, Storage, false);
            answers = Answer(answers, Storage, true);
            answers = Answer(answers, Floorboards, true);
            answers = Answer(answers, Floorboards, false);
            Assert.AreEqual(Missed,Result(answers,Storage));
            Assert.AreEqual(Passed,Result(answers,Floorboards));
            Assert.AreEqual(Pending,Result(answers,Bags));
            Assert.AreEqual(answers,Answer(answers,Count,true));
        }

        [Test]
        public void BedtimeCompletesOnlyOutstandingSearches()
        {
            for (int already=0; already<=Count; already++)
            {
                int completed = 0, answers = Answer(0, Storage, true);
                var visited = new List<int>();
                foreach (var limit in new[] { already, already, Count, Count })
                    while (TryComplete(ref completed,limit,out var check))
                    {
                        visited.Add(check);
                        answers = Answer(answers,check,false);
                    }
                CollectionAssert.AreEqual(new[] { Storage, Floorboards, Bags }, visited);
                Assert.AreEqual(Passed,Result(answers,Storage));
                Assert.AreEqual(Missed,Result(answers,Bags));
            }
        }

        [Test]
        public void DistractionHelpsPackedGoodsButNeverLooseStock()
        {
            var slots = new[] { ItemStack.Create(0,2,0,1), ItemStack.Create(0,3,0) };
            int answers = Answer(0,Storage,true);
            var outcome = SearchRules.Search(slots,new[] { .5f }, () => CoverRoll(.65f,answers));
            Assert.AreEqual(3,outcome.UnitsFound);
            Assert.IsFalse(slots[0].IsEmpty);
            Assert.IsTrue(slots[1].IsEmpty);
            Assert.AreEqual(.65f,CoverRoll(.65f,Answer(0,Storage,false)));
        }

        [Test]
        public void FloorboardBenefitIsIndependentFromOtherChecks()
        {
            Assert.AreEqual(0f,BoardRisk(.6f,Answer(0,Floorboards,true)));
            Assert.AreEqual(.6f,BoardRisk(.6f,Answer(0,Bags,true)));
            Assert.AreEqual(0f,BoardRisk(0,Answer(0,Floorboards,false)));
        }

        [Test]
        public void VerdictShowsSavingsAndRoundsOddFinesUp()
        {
            int answers = Answer(0,Bags,true);
            Assert.AreEqual(21,Fine(41,answers));
            Assert.AreEqual(41,Fine(41,0));
            Assert.AreEqual(0,Fine(0,answers));
            var report = new RaidReport { Verdict=RaidVerdict.Some, Fine=21, Saved=20, Answers=answers, Arrested=RaidReport.Nobody };
            Assert.That(RaidHud.Describe(report), Does.Contain("$21 fine").And.Contain("$20"));
        }
    }
}
