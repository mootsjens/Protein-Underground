using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>The duck pond's water, where the birds may go, and the two nests with free eggs.</summary>
    public class PondAndHenTests
    {
        [Test]
        public void WaterIsDeepInTheMiddleAndDryOnTheBankAndJetty()
        {
            Assert.AreEqual(WillowPond.Level, WillowPond.DepthAt(Vector3.zero), .0001f);
            Assert.Zero(WillowPond.DepthAt(new Vector3(0, 0, 5)));
            Assert.Zero(WillowPond.DepthAt(new Vector3(0, .72f, -2.5f)), "on the jetty");
            Assert.AreEqual(1, WillowPond.PaceFor(0));
            Assert.AreEqual(WillowPond.SlowestPace, WillowPond.PaceFor(WillowPond.Level), .0001f);
        }

        [Test]
        public void YouStandInThePondAndNotOnTheWater()
        {
            var park = new GameObject("Willow Green").AddComponent<WillowGreen>();
            try
            {
                park.transform.position = new Vector3(500, 0, 500);
                park.Rebuild();
                Physics.SyncTransforms();
                var centre = park.transform.TransformPoint(WillowGreen.PondCentre);
                // Everything solid between the banks is the bank, the jetty or the islet. Open water holds nobody.
                foreach (var spot in new[] { new Vector3(1.6f, 0, 0), new Vector3(0, 0, -.8f), new Vector3(-1.9f, 0, -1), new Vector3(1.3f, 0, 1.6f) })
                    Assert.IsFalse(Physics.Raycast(centre + spot + Vector3.up * 2, Vector3.down, 1.95f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), $"something to stand on at {spot}");
                for (int i = 0; i < 24; i++)
                {
                    if (i == 12) continue; // the jetty
                    var rim = Quaternion.Euler(0, i * 15, 0) * Vector3.forward * 3.7f * WillowPond.Lobe(i * 15 * Mathf.Deg2Rad);
                    Assert.IsTrue(Physics.Raycast(centre + rim + Vector3.up * 2, Vector3.down, out var hit, 2,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "the bank goes all the way round");
                    Assert.Greater(hit.point.y, WillowPond.Level, "and holds the water in");
                }
                Assert.IsTrue(Physics.Raycast(centre + new Vector3(0, 2, -2.5f), Vector3.down, out var deck, 2));
                Assert.Greater(deck.point.y, WillowPond.Level);
            }
            finally { Object.DestroyImmediate(park.gameObject); }
        }

        [Test]
        public void TheBankIsGentleEnoughToWalkUp()
        {
            for (int i = 0; i < 72; i++)
            {
                float lobe = WillowPond.Lobe(i * 5 * Mathf.Deg2Rad);
                Assert.Less(Mathf.Atan2(.54f, .7f * lobe) * Mathf.Rad2Deg, 43, "outside");
                Assert.Less(Mathf.Atan2(.54f, .85f * lobe) * Mathf.Rad2Deg, 43, "inside");
            }
        }

        [Test]
        public void DucksStayInTheWaterAndOffTheIslet()
        {
            for (float x = -5; x <= 5; x += .25f)
            for (float z = -5; z <= 5; z += .25f)
            {
                var p = FlockRules.Keep(FlockKind.Ducks, new Vector3(x, 0, z));
                Assert.Greater(WillowPond.DepthAt(p), .2f, $"({x}, {z}) ended up on land at {p}");
                Assert.Greater((p - WillowGreen.Islet).magnitude, 1.05f, $"({x}, {z}) ended up on the islet");
                Assert.IsFalse(Mathf.Abs(p.x) < .9f && p.z < -1.7f, $"({x}, {z}) ended up under the jetty at {p}");
            }
        }

        [Test]
        public void HensRunAwayAndStayInTheYardEvenInACorner()
        {
            var yard = FlockRules.Yard;
            foreach (var hen in new[] { new Vector3(38, .03f, -154), new Vector3(yard.xMin, .03f, yard.yMin), new Vector3(yard.xMax, .03f, yard.yMax) })
                for (int yaw = 0; yaw < 360; yaw += 30)
                {
                    var threat = hen + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 1.2f;
                    var goal = FlockRules.Escape(FlockKind.Hens, hen, threat, 2.6f);
                    Assert.IsTrue(goal.x >= yard.xMin && goal.x <= yard.xMax && goal.z >= yard.yMin && goal.z <= yard.yMax);
                    Assert.Greater((goal - hen).magnitude, .8f, "never frozen to the spot");
                }
        }

        [Test]
        public void HensLayDailyAndDucksEverySecondDay()
        {
            Assert.IsTrue(NestRules.Ready(1, 0), "full in a new game");
            Assert.IsFalse(NestRules.Ready(3, NestRules.NextDay(3, EggNest.Henhouse)));
            Assert.IsTrue(NestRules.Ready(4, NestRules.NextDay(3, EggNest.Henhouse)));
            Assert.IsFalse(NestRules.Ready(4, NestRules.NextDay(3, EggNest.DuckNest)));
            Assert.IsTrue(NestRules.Ready(5, NestRules.NextDay(3, EggNest.DuckNest)));
        }

        [Test]
        public void NestsAreSavedAndFullInOlderSaves()
        {
            var data = new SaveData { NestReady = new List<int> { 4, 6 } };
            CollectionAssert.AreEqual(new[] { 4, 6 }, SaveRules.FromJson(SaveRules.ToJson(data)).NestReady);
            Assert.That(SaveRules.FromJson("{\"Version\":33}").NestReady, Is.Null.Or.Empty);
        }
    }
}
