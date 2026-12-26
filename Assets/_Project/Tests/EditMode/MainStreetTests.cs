using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEngine;
using Object = UnityEngine.Object;
using Site = ProteinUnderground.World.ModularBuilding.Site;

namespace ProteinUnderground.Tests
{
    /// <summary>Dot's Diner (eggs under the counter) and Ration Depot No. 4 (what the queue knows).</summary>
    public class MainStreetTests
    {
        // Day 3 (the clock counts whole days from 0), at this hour.
        static double At(double hour, int day = 3) => day - 1 + hour / 24.0;

        static DinerState With(int dozens, double now)
        {
            var s = new DinerState();
            DinerRules.AddEggs(ref s, dozens, now + 5, now);
            return s;
        }

        // ---------------------------------------------------------------- the diner

        [Test]
        public void DotSellsADozenEveryHourAndAHalf()
        {
            var s = With(4, At(9));
            Assert.AreEqual(0, DinerRules.Sell(ref s, At(10.4), 10));
            Assert.AreEqual(1, DinerRules.Sell(ref s, At(10.5), 10));
            Assert.AreEqual(2, DinerRules.Sell(ref s, At(13.6), 10));
            Assert.AreEqual(1, s.Dozens);
            Assert.AreEqual(30, s.Tin);
        }

        [Test]
        public void NothingIsSoldAtNightAlsoWhenTheClockJumps()
        {
            var s = With(6, At(18));
            // Sold at 19:30, then from eight in the morning.
            Assert.AreEqual(1, DinerRules.Sell(ref s, At(7, 4), 10));
            Assert.AreEqual(5, s.Dozens);
            Assert.AreEqual(1, DinerRules.Sell(ref s, At(8, 4), 10));
        }

        [Test]
        public void SpoiledEggsAreNotServed()
        {
            var s = new DinerState();
            DinerRules.AddEggs(ref s, 3, At(11), At(9));
            Assert.AreEqual(1, DinerRules.Sell(ref s, At(19), 10));
            Assert.AreEqual(2, s.Dozens);
        }

        [Test]
        public void TheInspectorTakesWhatIsThereAndShutsHerForTheDay()
        {
            var s = With(5, At(12.5));
            s.InspectionDay = 3;
            s.Warned = true;
            Assert.IsTrue(DinerRules.ExpectsInspector(s, At(12.9)));
            Assert.AreEqual(DinerAction.TakeBack, DinerRules.MainAction(s, 3, At(12.9)), "with him on the way, E only gets eggs out");
            Assert.AreEqual(5, DinerRules.Visit(ref s, At(13)));
            Assert.AreEqual(0, s.Dozens);
            Assert.IsFalse(DinerRules.IsOpen(s, At(14)));
            Assert.AreEqual(DinerAction.None, DinerRules.MainAction(s, 3, At(14)));
            Assert.IsTrue(DinerRules.IsOpen(s, At(9, 4)));
            Assert.AreEqual(DinerAction.Give, DinerRules.MainAction(s, 3, At(9, 4)));
        }

        [Test]
        public void AnEmptyCounterIsNoCrime()
        {
            var s = new DinerState { InspectionDay = 3, Warned = true };
            Assert.AreEqual(0, DinerRules.Visit(ref s, At(13)));
            Assert.IsTrue(DinerRules.IsOpen(s, At(14)));
            Assert.IsFalse(DinerRules.ExpectsInspector(s, At(14)));
        }

        [Test]
        public void InspectionsStartOnDayThreeAndNeverComeTwoDaysRunning()
        {
            Assert.IsFalse(DinerRules.Inspects(2, 0, 100, 0));
            Assert.IsTrue(DinerRules.Inspects(3, 0, 0, .1f));
            Assert.IsFalse(DinerRules.Inspects(3, 0, 0, .3f));
            Assert.IsTrue(DinerRules.Inspects(3, 0, 100, .3f), "a hot district gets more visits");
            Assert.IsFalse(DinerRules.Inspects(6, 5, 100, 0));
            Assert.IsTrue(DinerRules.Inspects(7, 5, 100, 0));
        }

        [Test]
        public void OnlyFreshEggsLeaveTheBackpack()
        {
            const int eggs = 2;
            var slots = new[]
            {
                new ItemStack { ProductIndex = eggs, Quantity = 2, SpoilAt = 9 },
                new ItemStack { ProductIndex = eggs, Quantity = 3, SpoilAt = 1 },
                new ItemStack { ProductIndex = 5, Quantity = 4, SpoilAt = 9 },
                new ItemStack { ProductIndex = eggs, Quantity = 4, SpoilAt = 7 },
            };
            Assert.AreEqual(6, DinerRules.FreshEggs(slots, eggs, 2));
            Assert.AreEqual(5, DinerRules.TakeEggs(slots, eggs, 5, 2, out var spoilAt));
            Assert.AreEqual(7, spoilAt);
            Assert.IsTrue(slots[0].IsEmpty);
            Assert.AreEqual(3, slots[1].Quantity);
            Assert.AreEqual(4, slots[2].Quantity);
            Assert.AreEqual(1, slots[3].Quantity);
        }

        // ---------------------------------------------------------------- the queue

        static GossipFacts Everything(float notebook) => new()
        {
            InspectorToday = true, Notebook = notebook, Trend = "vanilla protein powder", Event = "National Lentil Appreciation Day",
            Buyer = "Bartholomew", BuyerLikes = "chocolate protein shakes", Loyal = "Bartholomew", DeliveryTonight = true,
        };

        [Test]
        public void EveryTipFitsInABubble()
        {
            foreach (var notebook in new[] { 0f, .5f, 1f })
                foreach (TipKind kind in Enum.GetValues(typeof(TipKind)))
                {
                    Assert.That(GossipRules.Line(kind, Everything(notebook)).Length, Is.LessThanOrEqualTo(StreetTalk.MaxLength), kind.ToString());
                    Assert.That(GossipRules.Note(kind, Everything(notebook)), Is.Not.Empty);
                }
        }

        [Test]
        public void NothingIsToldTwiceAndNothingIsMadeUp()
        {
            var random = new System.Random(4);
            var facts = Everything(.2f);
            var heard = 0;
            for (var i = 0; i < 7; i++)
            {
                var kind = GossipRules.Pick(GossipRules.Available(facts, heard), random);
                if (i == 0)
                    Assert.AreEqual(TipKind.Inspector, kind, "that one can't wait");
                Assert.AreEqual(0, heard & 1 << (int)kind);
                heard |= 1 << (int)kind;
                Assert.AreEqual(i + 1, GossipRules.Count(heard));
            }
            Assert.IsEmpty(GossipRules.Available(facts, heard));
            Assert.IsEmpty(GossipRules.Available(new GossipFacts { Notebook = -1 }, 0));
        }

        // ---------------------------------------------------------------- saves

        [Test]
        public void SavesKeepTheEggsTheTinAndTheRation()
        {
            var data = new SaveData { Diner = With(4, At(9)), RationDay = 3, GossipDay = 3, GossipHeard = 5 };
            data.Diner.Tin = 40;
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.IsTrue(data.Diner.Equals(loaded.Diner));
            Assert.AreEqual((3, 3, 5), (loaded.RationDay, loaded.GossipDay, loaded.GossipHeard));

            var old = SaveRules.FromJson("{\"Version\":38,\"Cash\":50}");
            Assert.IsNotNull(old, "a version 38 save still loads");
            Assert.IsTrue(default(DinerState).Equals(old.Diner));
            Assert.AreEqual(0, old.RationDay);
        }

        // ---------------------------------------------------------------- the rooms

        static ModularBuilding Block(Site site)
        {
            var b = new GameObject("Block").AddComponent<ModularBuilding>();
            b.width = 23.5f;
            b.depth = site == Site.RationDepot ? 27 : 38;
            b.height = 9;
            b.streets = ModularBuilding.Street.Front | ModularBuilding.Street.Right;
            b.frontage = ModularBuilding.Frontage.Shops;
            b.premises = site;
            b.Rebuild();
            Physics.SyncTransforms();
            return b;
        }

        static bool Free(ModularBuilding block, Vector3 at) => !block.GetComponentsInChildren<Collider>()
            .Any(c => c.bounds.Contains(at + Vector3.up * .4f) || c.bounds.Contains(at + Vector3.up * 1.2f));

        [TestCase(Site.Diner)]
        [TestCase(Site.RationDepot)]
        public void TheRoomIsOpenToMainStreetAndTheRestOfTheBlockIsSolid(Site site)
        {
            var block = Block(site);
            try
            {
                var pin = block.GetComponentInChildren<UI.MapPin>().transform.position;
                Assert.Greater(pin.x, block.width / 2, "the entrance is on the right-hand side");
                for (var x = pin.x; x > block.width / 2 - 2.5f; x -= .25f)
                    Assert.IsTrue(Free(block, new Vector3(x, 0, pin.z)), $"the doorway is blocked at x {x}");
                Assert.IsFalse(Free(block, Vector3.left * (block.width / 2 - 1)));
                Assert.IsFalse(Free(block, new Vector3(block.width / 2 - 2, 0, -block.depth / 2 + 1 + (site == Site.RationDepot ? 9 : 0))));
                // You can look in, so nothing low on the model itself may hide people behind the shop front.
                var body = block.transform.GetChild(0).GetComponents<BoxCollider>();
                Assert.IsFalse(body.Any(c => c.bounds.Contains(new Vector3(block.width / 2 - .1f, 1.5f, pin.z - 2.5f))));
            }
            finally { Object.DestroyImmediate(block.gameObject); }
        }

        [Test]
        public void TheLineEndsAtTheWindowAndLeavesRoomToStandInIt()
        {
            var block = Block(Site.RationDepot);
            try
            {
                for (var place = 0; place < 6; place++)
                {
                    var at = block.RationLinePlace(place);
                    Assert.IsTrue(Free(block, at), $"place {place}");
                    Assert.IsTrue(block.InRationLine(at), $"place {place}");
                    Assert.Less(at.x, block.RationLinePlace(place + 1).x, "towards the street");
                }
                Assert.IsFalse(block.InRationLine(block.GetComponentInChildren<UI.MapPin>().transform.position));
                var window = block.GetComponentInChildren<RationWindow>().GetComponent<BoxCollider>().bounds;
                Assert.Less(Vector3.Distance(window.ClosestPoint(block.RationLinePlace(0) + Vector3.up * 1.6f), block.RationLinePlace(0) + Vector3.up * 1.6f), 2.5f);
            }
            finally { Object.DestroyImmediate(block.gameObject); }
        }

        [Test]
        public void TheEntranceReplacesOneDoorOfTheRow()
        {
            foreach (var (site, side) in new[] { (Site.Laundrette, Vector3.forward), (Site.Diner, Vector3.right), (Site.RationDepot, Vector3.right) })
            {
                var block = Block(site);
                try
                {
                    var open = new List<Doorway>();
                    block.AddDoorways(open);
                    block.premises = Site.None;
                    var closed = new List<Doorway>();
                    block.AddDoorways(closed);
                    Assert.AreEqual(closed.Count - 1, open.Count, site.ToString());
                    // Which side lost one: count the doors on it.
                    int On(List<Doorway> doors) => doors.Count(d => Vector3.Dot(d.Outward, side) > .9f);
                    Assert.AreEqual(On(closed) - 1, On(open), site.ToString());
                }
                finally { Object.DestroyImmediate(block.gameObject); }
            }
        }
    }
}
