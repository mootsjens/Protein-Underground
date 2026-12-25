using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Progress;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.18: the crew starts broke and meets Big Ron for the loan.</summary>
    public class LoanTests
    {
        static ProgressSettings Settings()
        {
            var s = ScriptableObject.CreateInstance<ProgressSettings>();
            s.LoanAmount = 500;
            s.LoanCash = 200;
            s.LoanDueDay = 7;
            return s;
        }

        [Test]
        public void MeetingRonOnDayOne_Hands200_AndWants500BackByDaySeven()
        {
            var s = Settings();
            var terms = ProgressRules.TakeLoan(1, s);
            Assert.That(terms.Cash, Is.EqualTo(200));
            Assert.That(terms.Owed, Is.EqualTo(500));
            Assert.That(terms.DueDay, Is.EqualTo(7));
            Object.DestroyImmediate(s);
        }

        [Test]
        public void MeetingRonLater_StillGivesAWeek()
        {
            var s = Settings();
            Assert.That(ProgressRules.TakeLoan(3, s).DueDay, Is.EqualTo(9));
            Object.DestroyImmediate(s);
        }

        [Test]
        public void NoLoanYet_NoDeadline()
        {
            var s = Settings();
            var result = ProgressRules.CheckDeadline(20, 0, 7, s);
            Assert.That(result.Missed, Is.False, "nothing owed before meeting Ron, so no deadline can pass");
            Object.DestroyImmediate(s);
        }

        [Test]
        public void TheLoanIsSaved()
        {
            var data = new SaveData { LoanTaken = true, LoanOwed = 300 };
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.LoanTaken, Is.True);
            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(new SaveData().LoanTaken, Is.False, "a new game has no loan");
        }

        [Test]
        public void PayingRonBack_MeansYouMetHim()
        {
            Assert.That(GuideRules.Migrate(9, 0, 50, true) & PlanStep.MeetRon, Is.EqualTo(PlanStep.MeetRon));
        }

        [TestCase(0, "No money. See Big Ron for a loan.")]
        [TestCase(5, "Big Ron offers a loan.")]
        public void BeforeAnyLoan_OnlyAnEmptyPot_IsCalledBroke(int money, string text) =>
            Assert.That(ProgressRules.NoLoanText(money), Is.EqualTo(text));
    }
}
