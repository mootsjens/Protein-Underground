using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.34: the regulars' stories.</summary>
    public class ArcTests
    {
        static readonly int[] k_Thresholds = { 30, 60, 90 };

        [Test]
        public void ABeat_ComesAsLoyaltyPassesTheNextThreshold_OneAtATime()
        {
            Assert.That(ArcRules.NextBeat(29, 0, k_Thresholds, 3), Is.EqualTo(-1));
            Assert.That(ArcRules.NextBeat(30, 0, k_Thresholds, 3), Is.EqualTo(0));
            Assert.That(ArcRules.NextBeat(95, 1, k_Thresholds, 3), Is.EqualTo(1), "an old save catches up one beat at a time");
            Assert.That(ArcRules.NextBeat(95, 3, k_Thresholds, 3), Is.EqualTo(-1), "the story is told");
            Assert.That(ArcRules.NextBeat(95, 0, k_Thresholds, 0), Is.EqualTo(-1), "no story for this customer");
            Assert.That(ArcRules.NextBeat(95, 0, null, 3), Is.EqualTo(-1));
        }

        [Test]
        public void TheLastBeat_ComesWithTheGift()
        {
            Assert.That(ArcRules.IsLast(2, 3), Is.True);
            Assert.That(ArcRules.IsLast(1, 3), Is.False);
            Assert.That(ArcRules.GiftLine(ArcGift.Cash, 60), Is.EqualTo(" (+$60 crew cash)"));
            Assert.That(ArcRules.GiftLine(ArcGift.CoolDistrict, 25), Is.EqualTo(" (district heat -25)"));
            Assert.That(ArcRules.GiftLine(ArcGift.None, 10), Is.Empty);
        }

        [Test]
        public void TheStory_IsSaved()
        {
            var state = new CustomerState { Known = true, Loyalty = 70, Arc = 2 };
            Assert.That(SaveRules.ToCustomer(SaveRules.FromCustomer(state)).Arc, Is.EqualTo(2));
            Assert.That(SaveRules.ToCustomer(new CustomerSave { Arc = -4 }).Arc, Is.EqualTo(0));
        }
    }
}
