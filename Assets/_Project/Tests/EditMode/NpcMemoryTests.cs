using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class NpcMemoryTests
    {
        [Test]
        public void ARepeatedWaveCannotFarmTrustOrUndoAnInsult()
        {
            var m = new NpcMemory();
            Assert.IsTrue(m.Remember(Encounter.Wave, .98));
            Assert.IsFalse(m.Remember(Encounter.Wave, 1.01));
            Assert.AreEqual(4, m.Score(1.01));
            m.Remember(Encounter.Insult, 2);
            Assert.IsFalse(m.Remember(Encounter.Insult, 2.001));
            Assert.IsFalse(m.Remember(Encounter.Wave, 2.1));
            Assert.IsTrue(m.Upset(2.1));
            Assert.AreEqual(Encounter.Insult, m.Last);
            Assert.IsTrue(m.Remember(Encounter.Wave, 2.3));
            Assert.Greater(m.Score(2.3), -14);
        }

        [Test]
        public void AHelloDoesNotEraseTheLastDeal()
        {
            var m = new NpcMemory();
            m.Remember(Encounter.StreetSale, 1, 3);
            m.Remember(Encounter.Wave, 1.2);
            Assert.AreEqual(3, m.LastProduct);
            StringAssert.Contains("eggs", m.Greeting(1.2, "eggs"));
            m.Remember(Encounter.Missed, 2);
            m.Remember(Encounter.Wave, 2.3);
            StringAssert.Contains("waited", m.Greeting(2.3));
            Assert.AreEqual(1, m.Purchases);
        }

        [Test]
        public void TrustCanBeLostAndEarnedBack()
        {
            var m = new NpcMemory();
            m.Remember(Encounter.Delivery, 1);
            Assert.IsTrue(m.Friendly(1));
            m.Remember(Encounter.Missed, 1.1);
            Assert.IsFalse(m.Friendly(1.1));
            Assert.AreEqual(1, m.Purchases);
            m.Remember(Encounter.OnTime, 1.2);
            m.Remember(Encounter.OnTime, 1.3);
            Assert.IsTrue(m.Friendly(1.3));
            Assert.AreEqual(3, m.Purchases);
        }

        [Test]
        public void EvenATrustedCustomerReactsToARecentInsult()
        {
            var m = new NpcMemory();
            for (int i = 0; i < 10; i++) m.Remember(Encounter.Delivery, 1);
            Assert.AreEqual(50, m.Score(1));
            m.Remember(Encounter.Insult, 1.1);
            Assert.IsTrue(m.Upset(1.2));
            Assert.IsFalse(m.Friendly(1.2));
            Assert.IsTrue(m.Friendly(1.3));
        }

        [Test]
        public void TimeSoftensGrudgesWithoutReversingThem()
        {
            var m = new NpcMemory();
            m.Remember(Encounter.Missed, 1);
            Assert.AreEqual(-20, m.Score(2));
            Assert.AreEqual(-12, m.Score(3));
            Assert.AreEqual(0, m.Score(9));
            Assert.AreEqual(0, m.TradeModifier(9));
        }

        [Test]
        public void MemoryChangesTradeAndReportingWithoutChangingLoyalty()
        {
            var s = ScriptableObject.CreateInstance<StreetSaleSettings>();
            try
            {
                var fan = new OfferTarget { Likes = true, Budget = 100, RegimeLoyalty = .5f };
                var other = fan;
                var memory = new NpcMemory();
                memory.Remember(Encounter.Delivery, 1);
                fan.Relationship = memory.TradeModifier(1);
                memory.Remember(Encounter.Insult, 1.1);
                other.Relationship = memory.TradeModifier(1.1);
                Assert.Greater(StreetSaleRules.BuyChance(fan, PriceTier.Fair, 10, false, s),
                    StreetSaleRules.BuyChance(other, PriceTier.Fair, 10, false, s));
                Assert.Less(StreetSaleRules.ReportChance(fan, PriceTier.Fair, false, s),
                    StreetSaleRules.ReportChance(other, PriceTier.Fair, false, s));
            }
            finally { Object.DestroyImmediate(s); }
        }

        [Test]
        public void OlderSavesLoadAndBuyerKeysStayDistinct()
        {
            var old = SaveRules.FromJson("{\"Version\":20}");
            Assert.IsNotNull(old);
            Assert.IsTrue(old.Memories == null || old.Memories.Count == 0);
            var data = new SaveData();
            var citizen = new NpcMemory { Buyer = BuyerGrowth.CitizenKey(0) };
            citizen.Remember(Encounter.Insult, 3.4);
            var customer = new NpcMemory { Buyer = 0 };
            customer.Remember(Encounter.StreetSale, 3.5);
            data.Memories.Add(citizen);
            data.Memories.Add(customer);
            var saved = SaveRules.FromJson(SaveRules.ToJson(data));
            CollectionAssert.AreEqual(data.Memories, saved.Memories);
            Assert.AreNotEqual(saved.Memories[0].Buyer, saved.Memories[1].Buyer);
        }
    }
}
