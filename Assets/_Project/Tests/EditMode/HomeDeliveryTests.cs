using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Sales;
using UnityEditor;

namespace ProteinUnderground.Tests
{
    public class HomeDeliveryTests
    {
        [TestCase("1 Willow Lane", false, false, true)]
        [TestCase("2 Maple Avenue", false, false, false)]
        [TestCase("7 Maple Square", true, false, true)]
        [TestCase("4 Crown Avenue", true, false, false)]
        [TestCase("4 Crown Avenue", true, true, true)]
        [TestCase("", true, true, false)]
        public void RespectsDistrictGates(string address, bool maple, bool crown, bool available)
        {
            Assert.AreEqual(available, SalesRules.DeliveryAvailable(address, maple, crown));
        }

        [TestCase("1 Willow Lane", 4)]
        [TestCase("7 Maple Square", 6)]
        [TestCase("1 Crown Avenue", 10)]
        public void TipsOnlyForOnTimeDeliveries(string address, int amount)
        {
            var order = new Order { Price = 40, SpotIndex = Order.DeliverySpot };
            Assert.AreEqual(amount, SalesRules.DeliveryTip(order, address));
            Assert.Zero(SalesRules.DeliveryTip(order, address, true));
            order.SpotIndex = -1;
            Assert.Zero(SalesRules.DeliveryTip(order, address));
            order.SpotIndex = 0;
            Assert.Zero(SalesRules.DeliveryTip(order, address));
        }

        [Test]
        public void BuyersCanTravelHomeEarlyButOnlyAnswerDuringTheWindow()
        {
            var settings = UnityEngine.ScriptableObject.CreateInstance<SalesSettings>();
            try
            {
                var order = new Order { Id = 1, SpotIndex = Order.DeliverySpot, WindowStart = .5, WindowEnd = .6 };
                Assert.IsFalse(SalesRules.CustomerShouldBeAtMeeting(order, .4, settings));
                order.State = OrderState.Accepted;
                Assert.IsTrue(SalesRules.CustomerShouldBeAtMeeting(order, .4, settings));
                Assert.AreEqual(DealResult.TooEarly, SalesRules.ValidateDeal(order, .4, settings, 0, true, null, null));
                Assert.IsFalse(SalesRules.CustomerShouldBeAtMeeting(order, .9, settings));
                order.SpotIndex = 0;
                Assert.IsFalse(SalesRules.CustomerShouldBeAtMeeting(order, .4, settings));
            }
            finally { UnityEngine.Object.DestroyImmediate(settings); }
        }

        [Test]
        public void CustomersHaveAHomeAndShareItWithAtMostOne()
        {
            var seen = new Dictionary<string, int>();
            foreach (var guid in AssetDatabase.FindAssets("t:CustomerDefinition", new[] { "Assets/_Project/Data/Customers" }))
            {
                var customer = AssetDatabase.LoadAssetAtPath<CustomerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(SalesRules.DeliveryAvailable(customer.HomeAddress, true, true), customer.name);
                seen[customer.HomeAddress] = seen.GetValueOrDefault(customer.HomeAddress) + 1;
                Assert.LessOrEqual(seen[customer.HomeAddress], 2, customer.HomeAddress); // the step and the door frame have room for two
            }
            Assert.IsNotEmpty(seen);
        }
    }
}
