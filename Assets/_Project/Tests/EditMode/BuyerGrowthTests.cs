using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class BuyerGrowthTests
    {
        static readonly BuyerGrowthRates Keep = new BuyerGrowthRates(2f, 24f, 0f);
        const double Hour = 1d / 24;

        [Test]
        public void RepeatPurchasesKeepEarnedAndPendingGrowthThroughSave()
        {
            var buyer = new BuyerGrowth { Buyer = BuyerGrowth.CitizenKey(0) };
            buyer.Purchase(1, 8, Keep);
            Assert.AreEqual(0, buyer.At(1, Keep));
            double hour = Hour;
            buyer.Purchase(1 + hour, 4, Keep);
            Assert.AreEqual(2, buyer.At(1 + hour, Keep), .001);
            var save = new SaveData();
            save.BuyerGrowth.Add(buyer);
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save)).BuyerGrowth[0];
            Assert.IsTrue(buyer.Equals(loaded));
            Assert.Less(loaded.Buyer, 0);
            Assert.AreEqual(6, loaded.At(1 + 3 * hour, Keep), .001);
            Assert.AreEqual(12, loaded.At(3, Keep));
        }

        [Test]
        public void IdleTimeCannotBeBankedAndGrowthIsBounded()
        {
            var buyer = new BuyerGrowth();
            buyer.Purchase(0, 4, Keep);
            buyer.Purchase(10, 500, Keep);
            Assert.AreEqual(4, buyer.At(10, Keep));
            Assert.AreEqual(100, buyer.At(20, Keep));
        }

        [Test]
        public void GainsHoldForTheGracePeriodThenFadeToNothing()
        {
            var r = BuyerGrowthRates.Default; // 2 per hour, 24 hours grace, 0.5 per hour after
            var buyer = new BuyerGrowth();
            buyer.Purchase(0, 20, r);
            Assert.AreEqual(20, buyer.At(10 * Hour, r), .001);
            Assert.AreEqual(20, buyer.At(34 * Hour, r), .001);
            Assert.AreEqual(34 * Hour, buyer.ShrinkStartsAt(r), 1e-9);
            Assert.AreEqual(15, buyer.At(44 * Hour, r), .001);
            Assert.AreEqual(0, buyer.At(10, r));
        }

        [Test]
        public void BuyingAgainWhileFadingStartsFromWhatIsLeft()
        {
            var r = BuyerGrowthRates.Default;
            var buyer = new BuyerGrowth();
            buyer.Purchase(0, 20, r);
            buyer.Purchase(44 * Hour, 10, r); // faded to 15, nothing pending
            Assert.AreEqual(15, buyer.At(44 * Hour, r), .001);
            Assert.AreEqual(25, buyer.Target, .001);
            Assert.AreEqual(25, buyer.At(49 * Hour, r), .001);
        }

        [Test]
        public void BuyingAgainWhileGrowingKeepsWhatIsStillToCome()
        {
            var r = BuyerGrowthRates.Default;
            var buyer = new BuyerGrowth();
            buyer.Purchase(0, 20, r);
            buyer.Purchase(5 * Hour, 10, r); // at 10, 10 still to come
            Assert.AreEqual(30, buyer.Target, .001);
            Assert.AreEqual(30, buyer.At(15 * Hour, r), .001);
        }

        [Test]
        public void QuestioningTakesAShareAndFadingStartsAtOnce()
        {
            var r = BuyerGrowthRates.Default;
            var buyer = new BuyerGrowth();
            buyer.Purchase(0, 80, r);
            buyer.Questioned(40 * Hour, .5f, r);
            Assert.AreEqual(40, buyer.At(40 * Hour, r), .001);
            Assert.AreEqual(35, buyer.At(50 * Hour, r), .001);
        }

        [Test]
        public void OnlyBigBuyersDrawHeatAndTheBiggestGetQuestioned()
        {
            var s = ScriptableObject.CreateInstance<ProteinUnderground.Law.HeatSettings>();
            s.ConspicuousBonus = 30; s.ConspicuousHeatPerHour = .6f;
            s.QuestionBonus = 60; s.QuestionChancePerHour = .03f;
            Assert.AreEqual(0, BuyerGrowthRules.ConspicuousHeatPerHour(30, s));
            Assert.AreEqual(.3f, BuyerGrowthRules.ConspicuousHeatPerHour(65, s), .001);
            Assert.AreEqual(.6f, BuyerGrowthRules.ConspicuousHeatPerHour(100, s), .001);
            Assert.AreEqual(0, BuyerGrowthRules.QuestionChance(59, 10, s));
            Assert.AreEqual(.03f, BuyerGrowthRules.QuestionChance(100, 1, s), .0001);
            Assert.Greater(BuyerGrowthRules.QuestionChance(100, 12, s), BuyerGrowthRules.QuestionChance(100, 1, s));
            Assert.Less(BuyerGrowthRules.QuestionChance(100, 12, s), 12 * .03f);
            UnityEngine.Object.DestroyImmediate(s);
        }

        [Test]
        public void StanceFootTracksDistanceAtDifferentSpeedsAndScales()
        {
            foreach (float height in new[] { .85f, 1f, 1.15f })
            foreach (float speed in new[] { 1.1f, 1.3f, 2.8f, 4.5f })
            {
                var stride = new NpcStride();
                float distance = speed / 60;
                int samples = 0;
                for (int frame = 0; frame < 180; frame++)
                {
                    var previous = stride;
                    stride.Advance(distance / height, speed / height);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (previous.Lift(side) > 0 || stride.Lift(side) > 0) continue;
                        float footTravel = distance - (stride.Back(side) - previous.Back(side)) * height;
                        Assert.AreEqual(0, footTravel, .0001f);
                        samples++;
                    }
                }
                Assert.Greater(samples, 140);
            }
        }
    }
}
