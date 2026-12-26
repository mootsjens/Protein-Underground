using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Heist;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Tests
{
    /// <summary>The big delivery at Ration Depot No. 4: when it comes, what is in it, the shutter and the sleeping clerk.</summary>
    public class DepotHeistTests
    {
        static readonly (int product, float unitKg)[] k_Groceries =
        {
            (4, HeistRules.UnitKg("silken_tofu", 0)), (5, HeistRules.UnitKg("oat_milk", 0)), (7, HeistRules.UnitKg("kale_smoothie", 0)),
        };

        // ---------------------------------------------------------------- when

        [Test]
        public void ADeliveryComesEveryFourToSixDaysAndNeverNextToAnotherJob()
        {
            for (var roll = 0f; roll <= 1f; roll += .05f)
                Assert.That(DepotRules.NextDay(10, roll), Is.InRange(14, 16));
            Assert.Greater(DepotRules.FirstDay(1), 1, "not on the first day");
            Assert.IsFalse(DepotRules.TimeToPlan(4, 5, 9, false), "not today");
            Assert.IsFalse(DepotRules.TimeToPlan(5, 5, 6.5, false), "too early");
            Assert.IsTrue(DepotRules.TimeToPlan(5, 5, 9, false));
            Assert.IsFalse(DepotRules.TimeToPlan(5, 5, 9, true), "the boat comes tonight");
            Assert.IsTrue(DepotRules.TimeToPlan(6, 5, 9, false), "then a day later");
            Assert.IsFalse(DepotRules.TimeToPlan(5, 5, 21, false), "too late for tonight");
        }

        [Test]
        public void TheDepotIsShutFromCurfewUntilItOpensAndNeverDuringOfficeHours()
        {
            Assert.IsFalse(DepotRules.IsShut(20.9, 21));
            Assert.IsTrue(DepotRules.IsShut(21, 21));
            Assert.IsTrue(DepotRules.IsShut(1, 21), "after midnight");
            Assert.IsTrue(DepotRules.IsShut(7.5, 21));
            for (var hour = 0.0; hour < 24; hour += .25)
                foreach (var curfew in new[] { 17.0, 19, 21, 23 })
                    Assert.IsFalse(GossipRules.IsOpen(hour) && DepotRules.IsShut(hour, curfew), $"{hour} with curfew at {curfew}");
        }

        // ---------------------------------------------------------------- the crates

        [Test]
        public void EveryLoadHasEveryGroceryAndACrateABeginnerCanCarryQuietly()
        {
            foreach (var crew in new[] { 1, 2, 4, 8 })
                for (var seed = 0; seed < 20; seed++)
                {
                    var load = DepotRules.Load(new System.Random(seed), k_Groceries, crew);
                    Assert.AreEqual(DepotRules.Crates(crew), load.Count);
                    Assert.That(load.Count, Is.InRange(3, DepotRules.MostCrates));
                    CollectionAssert.AreEquivalent(k_Groceries.Select(g => g.product), load.Select(c => c.Product).Distinct());
                    Assert.IsTrue(load.All(c => c.Units >= 20), "worth the trip");
                }
            Assert.IsEmpty(DepotRules.Load(new System.Random(1), new List<(int, float)>(), 2));
            var weak = HeistRules.CarryLimit(0);
            Assert.AreEqual(0f, HeistRules.GroanRange(HeistRules.Pace(DepotRules.LightKg, weak)), "a light crate is silent");
            Assert.Greater(HeistRules.GroanRange(HeistRules.Pace(DepotRules.HeavyKg, weak)), 0f, "a heavy one isn't");
            Assert.AreEqual(HeistAnswer.Ok, HeistRules.CanLift(0, 0, 0, DepotRules.HeavyKg), "but it can be lifted");
            Assert.AreEqual(0f, HeistRules.GroanRange(HeistRules.Pace(DepotRules.HeavyKg, HeistRules.CarryLimit(40))), "some gym helps");
        }

        [Test]
        public void ItIsASmallerCrimeThanTheEvidenceRoom()
        {
            Assert.Less(DepotRules.CrateHomeHeat, HarbourRules.CrateHomeHeat);
            Assert.Less(DepotRules.ShutterHeat, 8f);
        }

        // ---------------------------------------------------------------- the clerk

        [Test]
        public void TheClerkGivesOneWarning()
        {
            Assert.AreEqual(ClerkSleep.Stirring, DepotRules.Hear(ClerkSleep.Asleep, 100));
            Assert.AreEqual(ClerkSleep.Stirring, DepotRules.Hear(ClerkSleep.Stirring, DepotRules.StirSeconds * .5f), "time to stop running");
            Assert.AreEqual(ClerkSleep.Awake, DepotRules.Hear(ClerkSleep.Stirring, DepotRules.StirSeconds + 1));
            Assert.AreEqual(ClerkSleep.Awake, DepotRules.Hear(ClerkSleep.Awake, 100), "and he stays up");
            Assert.That(DepotRules.RunningSpeed, Is.InRange(4.6f, 7.4f), "between walking and sprinting");
        }

        // ---------------------------------------------------------------- texts

        [Test]
        public void RonExplainsTheJobAndTheClerkFitsInABubble()
        {
            for (var line = 0; line < 6; line++)
            {
                var tip = DepotRules.Tip(line, 5);
                StringAssert.Contains("5 crates", tip);
                StringAssert.Contains("shutter", tip);
                StringAssert.Contains("Don't run", tip);
                StringAssert.DoesNotContain("{", tip);
            }
            StringAssert.Contains("One crate", DepotRules.Ended(1, false));
            StringAssert.Contains("bell", DepotRules.Ended(3, true));
            StringAssert.Contains("You left them", DepotRules.Ended(0, true));
            foreach (var line in DepotRules.Snores.Append(DepotRules.Stirs).Append(DepotRules.Wakes))
                Assert.That(line.Length, Is.LessThanOrEqualTo(StreetTalk.MaxLength));
        }

        [Test]
        public void TheQueueOnlyMentionsADeliveryThatComes()
        {
            Assert.IsEmpty(GossipRules.Available(new GossipFacts { Notebook = -1 }, 0));
            CollectionAssert.AreEqual(new[] { TipKind.Delivery }, GossipRules.Available(new GossipFacts { Notebook = -1, DeliveryTonight = true }, 0));
            Assert.AreEqual(6, (int)TipKind.Delivery, "last, or a save remembers the wrong tips");
        }

        // ---------------------------------------------------------------- saves

        [Test]
        public void AJobHalfwayIsSavedAndOlderSavesHaveNone()
        {
            var data = new SaveData();
            data.EvidenceRoom.Delivery = (int)DeliveryStage.In;
            data.EvidenceRoom.NextDeliveryDay = 9;
            data.EvidenceRoom.DeliveryHome = 2;
            data.EvidenceRoom.DepotForced = true;
            data.EvidenceRoom.Clerk = (int)ClerkSleep.Awake;
            data.EvidenceRoom.Crates.Add(new CrateSave { FromDepot = true, Contents = new List<StackSave>() });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data)).EvidenceRoom;
            Assert.AreEqual(((int)DeliveryStage.In, 9, 2, true, (int)ClerkSleep.Awake),
                (loaded.Delivery, loaded.NextDeliveryDay, loaded.DeliveryHome, loaded.DepotForced, loaded.Clerk));
            Assert.IsTrue(loaded.Crates[0].FromDepot);

            var old = SaveRules.FromJson("{\"Version\":39,\"Cash\":50,\"EvidenceRoom\":{\"NextDay\":7,\"Crates\":[{\"FromBoat\":true}]}}");
            Assert.IsNotNull(old, "a version 39 save still loads");
            Assert.AreEqual(7, old.EvidenceRoom.NextDay);
            Assert.AreEqual((int)DeliveryStage.None, old.EvidenceRoom.Delivery);
            Assert.AreEqual(0, old.EvidenceRoom.NextDeliveryDay, "not planned yet");
            Assert.IsFalse(old.EvidenceRoom.Crates[0].FromDepot);
        }

        // ---------------------------------------------------------------- the hall

        [Test]
        public void TheCratesStandClearInTheHallAndTheShutterIsOpenByDay()
        {
            var block = new GameObject("Block").AddComponent<ModularBuilding>();
            try
            {
                block.width = 23.5f;
                block.depth = 27;
                block.height = 9;
                block.streets = ModularBuilding.Street.Front | ModularBuilding.Street.Right;
                block.frontage = ModularBuilding.Frontage.Shops;
                block.premises = ModularBuilding.Site.RationDepot;
                block.Rebuild();
                var solid = block.GetComponentsInChildren<BoxCollider>().Where(c => c.enabled && !c.GetComponent<RationWindow>()).ToList();
                var spots = Enumerable.Range(0, DepotRules.MostCrates).Select(block.DepotCrateSpot).ToList();
                foreach (var spot in spots)
                {
                    Assert.IsTrue(block.InDepot(spot));
                    Assert.IsFalse(block.InRationLine(spot), "not in the way of the queue");
                    Assert.AreEqual(1, spots.Count(s => Vector3.Distance(s, spot) < .9f), "apart from each other");
                    var room = new Bounds(spot + Vector3.up * .2f, new Vector3(.7f, .3f, .7f));
                    Assert.IsFalse(solid.Any(c => c.bounds.Intersects(room)), $"something stands at {spot}");
                }
                Assert.IsTrue(block.InDepot(block.RationLinePlace(0)));
                Assert.IsFalse(block.InDepot(block.GetComponentInChildren<UI.MapPin>().transform.position), "the street");
                var shutter = block.GetComponentInChildren<DepotShutter>();
                Assert.IsFalse(shutter.GetComponent<BoxCollider>().enabled);
                Assert.Less(Vector3.Distance(shutter.transform.position, block.DepotDoorPoint), .05f);
                Assert.Greater(shutter.GetComponent<BoxCollider>().size.x, 2f);
            }
            finally { Object.DestroyImmediate(block.gameObject); }
        }
    }
}
