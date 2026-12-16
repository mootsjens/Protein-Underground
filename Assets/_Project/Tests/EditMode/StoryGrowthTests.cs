using NUnit.Framework;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Tests
{
    /// <summary>The regulars' stories move as they grow on your product, and they text when their size starts to show.</summary>
    public class StoryGrowthTests
    {
        static readonly int[] k_Loyalty = { 30, 60, 90 };
        static readonly int[] k_Muscle = { 0, 15, 35 };
        static readonly int[] k_Size = { 20, 45, 75 };

        [Test]
        public void TheFirstBeat_NeedsOnlyLoyalty()
        {
            Assert.That(ArcRules.NextBeat(30, 0, k_Loyalty, 3, 0f, k_Muscle), Is.EqualTo(0));
        }

        [Test]
        public void LaterBeats_WaitUntilTheyHaveGrown()
        {
            Assert.That(ArcRules.NextBeat(70, 1, k_Loyalty, 3, 10f, k_Muscle), Is.EqualTo(-1), "loyal, but not big enough yet");
            Assert.That(ArcRules.WaitingToGrow(70, 1, k_Loyalty, 3, 10f, k_Muscle), Is.True);
            Assert.That(ArcRules.NextBeat(70, 1, k_Loyalty, 3, 15f, k_Muscle), Is.EqualTo(1));
            Assert.That(ArcRules.WaitingToGrow(70, 1, k_Loyalty, 3, 15f, k_Muscle), Is.False);
            Assert.That(ArcRules.NextBeat(50, 1, k_Loyalty, 3, 99f, k_Muscle), Is.EqualTo(-1), "big, but not loyal enough");
            Assert.That(ArcRules.WaitingToGrow(50, 1, k_Loyalty, 3, 99f, k_Muscle), Is.False, "that's a loyalty wait, not a growth wait");
        }

        [Test]
        public void NoMuscleList_MeansLoyaltyAlone()
        {
            Assert.That(ArcRules.NextBeat(95, 2, k_Loyalty, 3, 0f, null), Is.EqualTo(2));
            Assert.That(ArcRules.MuscleFor(5, k_Muscle), Is.Zero);
        }

        [Test]
        public void SizeTexts_ComeOneStepAtATime()
        {
            Assert.That(ArcRules.NextSize(19f, 0, k_Size, 3), Is.EqualTo(-1));
            Assert.That(ArcRules.NextSize(20f, 0, k_Size, 3), Is.EqualTo(0));
            Assert.That(ArcRules.NextSize(90f, 1, k_Size, 3), Is.EqualTo(1), "a big jump still tells them in order");
            Assert.That(ArcRules.NextSize(90f, 3, k_Size, 3), Is.EqualTo(-1), "all told");
            Assert.That(ArcRules.NextSize(90f, 0, k_Size, 0), Is.EqualTo(-1), "no size texts for this customer");
        }
    }
}
