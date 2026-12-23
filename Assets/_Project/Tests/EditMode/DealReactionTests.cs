using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Tests
{
    public class DealReactionTests
    {
        static Dictionary<DealMood, int> Many(bool pleased, bool watched, float size, DealMood last)
        {
            var seen = new Dictionary<DealMood, int>();
            for (var i = 0; i <= 200; i++)
            {
                var mood = DealReactions.Pick(pleased, watched, size, i / 200f, last);
                seen[mood] = seen.GetValueOrDefault(mood) + 1;
            }
            return seen;
        }

        [Test]
        public void HappyBuyersDoAllFourThings()
        {
            CollectionAssert.AreEquivalent(new[] { DealMood.Sniff, DealMood.Flex, DealMood.Stash, DealMood.LookAround },
                Many(true, false, .3f, DealMood.None).Keys);
        }

        [Test]
        public void NobodyFlexesInFrontOfAnOfficer()
        {
            foreach (DealMood last in Enum.GetValues(typeof(DealMood)))
                foreach (var mood in Many(true, true, 1f, last).Keys)
                    Assert.That(mood, Is.EqualTo(DealMood.Stash).Or.EqualTo(DealMood.LookAround));
        }

        [Test]
        public void TwoSalesInARowLookDifferent()
        {
            foreach (var last in new[] { DealMood.Sniff, DealMood.Flex, DealMood.Stash, DealMood.LookAround })
                CollectionAssert.DoesNotContain(Many(true, false, .5f, last).Keys, last);
        }

        [Test]
        public void BigBuyersFlexMore()
        {
            Assert.Greater(Many(true, false, 1f, DealMood.None)[DealMood.Flex], Many(true, false, 0f, DealMood.None)[DealMood.Flex]);
        }

        [Test]
        public void ABadDealIsNeverCelebrated()
        {
            CollectionAssert.AreEqual(new[] { DealMood.Unimpressed }, Many(false, false, 1f, DealMood.None).Keys);
        }

        [Test]
        public void EveryReactionHasWordsAndTimeToSayThem()
        {
            foreach (DealMood mood in Enum.GetValues(typeof(DealMood)))
            {
                if (mood == DealMood.None) continue;
                Assert.Greater(DealReactions.Lines(mood).Length, 3);
                Assert.Less(DealReactions.SpeaksAt(mood), DealReactions.Seconds(mood));
                Assert.LessOrEqual(DealReactions.HoldsUntil(mood), DealReactions.Seconds(mood));
                for (var i = 0; i < 256; i++) Assert.IsNotEmpty(DealReactions.Line(mood, i));
            }
        }
    }
}
