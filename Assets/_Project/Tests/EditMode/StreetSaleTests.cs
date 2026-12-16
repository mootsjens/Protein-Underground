using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class StreetSaleTests
    {
        EconomyTestData m_Data;
        StreetSaleSettings m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Settings = ScriptableObject.CreateInstance<StreetSaleSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Settings);
        }

        static OfferTarget Fan(float regime = 0.2f, int budget = 100) => new OfferTarget { Likes = true, Budget = budget, RegimeLoyalty = regime };
        static OfferTarget Sceptic(float regime = 0.2f, int budget = 100) => new OfferTarget { Likes = false, Budget = budget, RegimeLoyalty = regime };

        // ---------------------------------------------------------------- prices

        [Test]
        public void Prices_FollowTheTier()
        {
            // Eggs sell for $15 a dozen in the test catalog.
            Assert.AreEqual(12, StreetSaleRules.UnitPrice(m_Data.Eggs, PriceTier.Cheap, m_Settings));
            Assert.AreEqual(17, StreetSaleRules.UnitPrice(m_Data.Eggs, PriceTier.Fair, m_Settings));
            Assert.AreEqual(23, StreetSaleRules.UnitPrice(m_Data.Eggs, PriceTier.Greedy, m_Settings));
            Assert.AreEqual(34, StreetSaleRules.TotalPrice(m_Data.Eggs, PriceTier.Fair, 2, m_Settings));
        }

        // ---------------------------------------------------------------- will they buy

        [Test]
        public void SomethingTheyLike_SellsMoreOftenThanSomethingTheyDont()
        {
            Assert.Greater(StreetSaleRules.BuyChance(Fan(), PriceTier.Fair, 20, false, m_Settings),
                StreetSaleRules.BuyChance(Sceptic(), PriceTier.Fair, 20, false, m_Settings));
        }

        [Test]
        public void GreedyPrices_OverBudgetAndWatchers_AllLowerTheChance()
        {
            var fair = StreetSaleRules.BuyChance(Fan(), PriceTier.Fair, 20, false, m_Settings);
            Assert.Less(StreetSaleRules.BuyChance(Fan(), PriceTier.Greedy, 20, false, m_Settings), fair);
            Assert.Greater(StreetSaleRules.BuyChance(Fan(), PriceTier.Cheap, 20, false, m_Settings), fair);
            Assert.Less(StreetSaleRules.BuyChance(Fan(budget: 10), PriceTier.Fair, 20, false, m_Settings), fair, "over budget");
            Assert.Less(StreetSaleRules.BuyChance(Fan(), PriceTier.Fair, 20, true, m_Settings), fair, "an officer watching");
        }

        [Test]
        public void LoyalCustomers_BuyMoreOften()
        {
            var stranger = Fan();
            var regular = Fan();
            regular.IsKnownCustomer = true;
            regular.Loyalty = 100;
            Assert.Greater(StreetSaleRules.BuyChance(regular, PriceTier.Fair, 20, false, m_Settings),
                StreetSaleRules.BuyChance(stranger, PriceTier.Fair, 20, false, m_Settings));
        }

        // ---------------------------------------------------------------- outcomes

        [Test]
        public void Resolve_ALowBuyRollBuys()
        {
            Assert.AreEqual(OfferOutcome.Bought, StreetSaleRules.Resolve(Fan(), PriceTier.Fair, 20, false, 0.01f, 0.5f, m_Settings));
        }

        [Test]
        public void Resolve_NoSale_ThenTheReactionRollPicksReportAnnoyedOrPolite()
        {
            var loyalist = Sceptic(regime: 1f);
            var report = StreetSaleRules.ReportChance(loyalist, PriceTier.Fair, false, m_Settings);
            Assert.Greater(report, 0f);
            Assert.AreEqual(OfferOutcome.Reported, StreetSaleRules.Resolve(loyalist, PriceTier.Fair, 20, false, 0.99f, report * 0.5f, m_Settings));
            Assert.AreEqual(OfferOutcome.DeclinedAnnoyed, StreetSaleRules.Resolve(loyalist, PriceTier.Fair, 20, false, 0.99f, report + 0.001f, m_Settings));
            Assert.AreEqual(OfferOutcome.DeclinedPolitely, StreetSaleRules.Resolve(loyalist, PriceTier.Fair, 20, false, 0.99f, 0.999f, m_Settings));
        }

        [Test]
        public void RegimeFans_ReportMore_EspeciallyForThingsTheyDontLike_AndWhenWatched()
        {
            var calm = StreetSaleRules.ReportChance(Fan(regime: 0.1f), PriceTier.Fair, false, m_Settings);
            var loyal = StreetSaleRules.ReportChance(Fan(regime: 0.9f), PriceTier.Fair, false, m_Settings);
            Assert.Greater(loyal, calm);
            Assert.Greater(StreetSaleRules.ReportChance(Sceptic(regime: 0.9f), PriceTier.Fair, false, m_Settings), loyal);
            Assert.Greater(StreetSaleRules.ReportChance(Fan(regime: 0.9f), PriceTier.Greedy, false, m_Settings), loyal);
            Assert.Greater(StreetSaleRules.ReportChance(Fan(regime: 0.9f), PriceTier.Fair, true, m_Settings), loyal);
        }

        [Test]
        public void OfferingToAnOfficer_AlwaysMeansASearch()
        {
            var officer = new OfferTarget { IsOfficer = true, Likes = true, Budget = 1000 };
            Assert.AreEqual(OfferOutcome.OfficerSearch, StreetSaleRules.Resolve(officer, PriceTier.Cheap, 1, false, 0f, 0.99f, m_Settings));
        }

        [Test]
        public void Cooldown_StopsRepeatOffers()
        {
            Assert.IsFalse(StreetSaleRules.OnCooldown(double.NaN, 1.0, m_Settings), "never offered");
            Assert.IsTrue(StreetSaleRules.OnCooldown(1.0, 1.0 + 0.5 * m_Settings.CooldownHours / 24.0, m_Settings));
            Assert.IsFalse(StreetSaleRules.OnCooldown(1.0, 1.0 + 1.5 * m_Settings.CooldownHours / 24.0, m_Settings));
        }

        [Test]
        public void EveryOutcomeWithWords_HasLines()
        {
            foreach (var outcome in new[] { OfferOutcome.Bought, OfferOutcome.DeclinedPolitely, OfferOutcome.DeclinedAnnoyed, OfferOutcome.Reported, OfferOutcome.OfficerSearch, OfferOutcome.NotNow })
            {
                var lines = StreetSaleRules.LinesFor(outcome, m_Settings);
                Assert.IsNotNull(lines, outcome.ToString());
                Assert.Greater(lines.Length, 0, outcome.ToString());
                Assert.That(StreetSaleRules.PickLine(lines, 0.999f), Is.InRange(0, lines.Length - 1));
            }
        }

        // ---------------------------------------------------------------- phone conversations

        [Test]
        public void Threads_GroupBySender_NewestConversationFirst()
        {
            var keys = new List<string> { "c0", "c1", "lBig Ron", "c0" };
            var times = new List<double> { 1.0, 2.0, 1.5, 3.0 };
            var threads = PhoneThreads.Group(keys, times, null);
            Assert.AreEqual(3, threads.Count);
            Assert.AreEqual("c0", threads[0].Key, "Brock texted last");
            CollectionAssert.AreEqual(new[] { 0, 3 }, threads[0].Items);
            Assert.AreEqual("c1", threads[1].Key);
            Assert.AreEqual("lBig Ron", threads[2].Key);
        }

        [Test]
        public void Threads_CountUnreadSinceLastOpened()
        {
            var keys = new List<string> { "c0", "c0", "c0", "c1" };
            var times = new List<double> { 1.0, 2.0, 3.0, 1.0 };
            var read = new Dictionary<string, double> { { "c0", 2.0 } };
            var threads = PhoneThreads.Group(keys, times, read);
            Assert.AreEqual(1, threads.Find(t => t.Key == "c0").Unread);
            Assert.AreEqual(1, threads.Find(t => t.Key == "c1").Unread, "never opened");
            Assert.AreEqual(2, PhoneThreads.TotalUnread(threads));
        }

        [Test]
        public void Threads_SortTheirTextsByTime_EvenWhenListedOutOfOrder()
        {
            // Big Ron's local tips and the synced texts are separate lists, so items can come in any order.
            var keys = new List<string> { "lBig Ron", "lBig Ron" };
            var times = new List<double> { 5.0, 1.0 };
            CollectionAssert.AreEqual(new[] { 1, 0 }, PhoneThreads.Group(keys, times, null)[0].Items);
        }

        [Test]
        public void Preview_ShortensLongTexts()
        {
            Assert.AreEqual("Short", PhoneThreads.Preview("Short"));
            var preview = PhoneThreads.Preview(new string('a', 100), 20);
            Assert.AreEqual(20, preview.Length);
            Assert.IsTrue(preview.EndsWith("…"));
        }

        [Test]
        public void Map_PutsNorthAtTheTop()
        {
            var map = ScriptableObject.CreateInstance<MapSettings>();
            map.Center = new Vector2(0f, 0f);
            map.Size = new Vector2(100f, 200f);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), PhoneMap.ToMap(Vector3.zero, map));
            Assert.AreEqual(0f, PhoneMap.ToMap(new Vector3(0f, 0f, 100f), map).y, 1e-5, "north edge at the top");
            Assert.AreEqual(1f, PhoneMap.ToMap(new Vector3(50f, 0f, -100f), map).x, 1e-5);
            Assert.IsFalse(PhoneMap.OnMap(PhoneMap.ToMap(new Vector3(500f, 0f, 0f), map)));
            Object.DestroyImmediate(map);
        }
    }
}
