using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class BuyerGrowthTests
    {
        [Test]
        public void RepeatPurchasesKeepEarnedAndPendingGrowthThroughSave()
        {
            var buyer = new BuyerGrowth { Buyer = BuyerGrowth.CitizenKey(0) };
            buyer.Purchase(1, 8);
            Assert.AreEqual(0, buyer.At(1));
            double hour = 1d / 24;
            buyer.Purchase(1 + hour, 4);
            Assert.AreEqual(2, buyer.At(1 + hour), .001);
            var save = new SaveData();
            save.BuyerGrowth.Add(buyer);
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save)).BuyerGrowth[0];
            Assert.IsTrue(buyer.Equals(loaded));
            Assert.Less(loaded.Buyer, 0);
            Assert.AreEqual(6, loaded.At(1 + 3 * hour), .001);
            Assert.AreEqual(12, loaded.At(3));
        }

        [Test]
        public void IdleTimeCannotBeBankedAndGrowthIsBounded()
        {
            var buyer = new BuyerGrowth();
            buyer.Purchase(0, 4);
            buyer.Purchase(10, 500);
            Assert.AreEqual(4, buyer.At(10));
            Assert.AreEqual(100, buyer.At(20));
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
