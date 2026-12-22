using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Heist;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>The Evidence Room job: who can carry what, how slowly, what's on the shelves and when it comes back.</summary>
    public class HeistTests
    {
        static readonly HeistRules.Goods[] k_Goods =
        {
            new() { Product = 0, UnitKg = 1.5f, Price = 15, Common = true },
            new() { Product = 1, UnitKg = 1.5f, Price = 12, Common = true },
            new() { Product = 2, UnitKg = 5f, Price = 40, Common = true },
            new() { Product = 3, UnitKg = 1f, Price = 75, Common = true },
            new() { Product = 4, UnitKg = 4f, Price = 34, Common = false },
        };

        static float Kg(EvidenceLot lot) => lot.Left * k_Goods.First(g => g.Product == lot.Product).UnitKg;

        [Test]
        public void AWeakPlayerCanNeverCarryTwoCratesOrEvenOneFullOne()
        {
            Assert.Less(HeistRules.CarryLimit(0), HeistRules.FullCrateKg);
            Assert.Less(HeistRules.CarryLimit(20), HeistRules.FullCrateKg);
            Assert.AreEqual(HeistAnswer.TooHeavy, HeistRules.CanLift(0, 0, 0, HeistRules.FullCrateKg));
            Assert.AreEqual(HeistAnswer.TooWeakForTwo, HeistRules.CanLift(0, 1, 0, 0), "not even an empty second one");
            Assert.AreEqual(HeistAnswer.Ok, HeistRules.CanLift(0, 0, 0, 20), "but half a crate goes");
        }

        [Test]
        public void TheStrongerYouAreTheMoreYouCarryUpToTwoFullCrates()
        {
            for (var muscle = 0; muscle < 150; muscle += 10)
                Assert.Greater(HeistRules.CarryLimit(muscle + 10), HeistRules.CarryLimit(muscle));
            Assert.AreEqual(HeistAnswer.Ok, HeistRules.CanLift(100, 1, HeistRules.FullCrateKg, HeistRules.FullCrateKg));
            Assert.AreEqual(HeistAnswer.TooHeavy, HeistRules.CanLift(60, 1, HeistRules.FullCrateKg, HeistRules.FullCrateKg));
            Assert.AreEqual(HeistAnswer.ArmsFull, HeistRules.CanLift(150, 2, 0, 0), "never three");
        }

        [Test]
        public void CloseToYourLimitYouCrawl()
        {
            Assert.Greater(HeistRules.Pace(0, 24), .9f);
            for (var kg = 0; kg < 80; kg += 5)
                Assert.LessOrEqual(HeistRules.Pace(kg + 5, 80), HeistRules.Pace(kg, 80));
            Assert.AreEqual(HeistRules.SlowestPace, HeistRules.Pace(80, 80), .001f);
            Assert.Less(HeistRules.Pace(72, 80), .35f, "nine tenths of the limit is already hopeless");
            // Two full crates at the normal maximum are a crawl. Steroids are the only way to make them bearable.
            var two = HeistRules.FullCrateKg * 2;
            Assert.Less(HeistRules.Pace(two, HeistRules.CarryLimit(100)), .2f);
            Assert.Greater(HeistRules.Pace(two, HeistRules.CarryLimit(150)), .4f);
        }

        [Test]
        public void AGrabNeverOverfillsTheCrateOrYourArms()
        {
            foreach (var goods in k_Goods)
                for (var limit = 5f; limit <= 110; limit += 7)
                    for (var crate = 0f; crate <= HeistRules.FullCrateKg; crate += 3)
                    {
                        var units = HeistRules.Grab(goods.UnitKg, 99, crate, crate, limit);
                        Assert.GreaterOrEqual(units, 0);
                        if (units == 0) continue;
                        Assert.LessOrEqual(crate + units * goods.UnitKg, HeistRules.FullCrateKg + .02f);
                        Assert.LessOrEqual(crate + units * goods.UnitKg, limit + .02f);
                    }
            Assert.AreEqual(1, HeistRules.Grab(1.5f, 1, 0, 0, 24), "only what's left");
        }

        [Test]
        public void OnlySomeoneNearTheirLimitIsHeard()
        {
            float Range(float kg, float muscle) => HeistRules.GroanRange(HeistRules.Pace(kg, HeistRules.CarryLimit(muscle)));
            Assert.Zero(Range(20, 100), "half a crate");
            Assert.Zero(Range(40, 100), "a full one, if you're strong");
            Assert.Greater(Range(78, 100), 35, "two full crates at the normal maximum");
            Assert.Greater(Range(24, 0), 40, "a weak player overdoing it");
            Assert.Zero(Range(80, 150), "steroids make it quiet too");
        }

        [Test]
        public void CaughtWithACrateYouLoseItEvenIfYouJustPutItDown()
        {
            const ulong me = 1, friend = 2;
            var held = new CrateState { Holder = me };
            var ground = new CrateState { Holder = CrateState.Nobody };
            Assert.IsTrue(HeistRules.CaughtWith(held, me, friend, 99, false));
            Assert.IsTrue(HeistRules.CaughtWith(ground, me, me, 2, false), "dropping it in front of the officer doesn't help");
            Assert.IsFalse(HeistRules.CaughtWith(ground, me, me, HeistRules.StillYoursSeconds + 1, false), "but hiding it in time does");
            Assert.IsFalse(HeistRules.CaughtWith(ground, me, me, 2, true), "and home is home");
            Assert.IsFalse(HeistRules.CaughtWith(new CrateState { Holder = friend }, me, me, 2, false), "a friend got away with it");
        }

        [Test]
        public void ItComesBackButNotOften()
        {
            Assert.AreEqual(8, HeistRules.FirstDay(7));
            foreach (var roll in new[] { 0f, .3f, .7f, .999f, 1f })
                Assert.That(HeistRules.NextDay(10, roll), Is.InRange(16, 19));
        }

        [Test]
        public void BigRonAlwaysHasARackAndThereIsEnoughForEverybody()
        {
            foreach (var crew in new[] { 1, 2, 4 })
            {
                var total = 0f;
                for (var seed = 0; seed < 100; seed++)
                {
                    var lots = HeistRules.Stock(new System.Random(seed), k_Goods, new List<SeizedGoods>(), crew, 20);
                    Assert.AreEqual(HeistRules.Spots, lots.Count);
                    Assert.IsTrue(lots.All(l => l.Left > 0), "no empty spots");
                    Assert.AreEqual(HeistRules.RonSpots, lots.Count(l => l.Owner == EvidenceLot.BigRon));
                    Assert.IsTrue(lots.Any(l => l.Owner >= 0 && l.Owner < 20), "townspeople's goods too");
                    Assert.IsFalse(lots.Any(l => l.Product == 4), "nobody else has the crew's own powder");
                    Assert.AreEqual(lots.Count, lots.Select(l => l.Exhibit).Distinct().Count());
                    total += lots.Sum(Kg);
                }
                Assert.Greater(total / 100, crew * HeistRules.CratesPerPlayer * HeistRules.FullCrateKg, $"two crates each for {crew}");
            }
        }

        [Test]
        public void WhatTheLawTookFromYouIsOnTheShelvesOnce()
        {
            var before = new[] { ItemStack.Create(2, 3, 9), ItemStack.Create(4, 5, 9), ItemStack.Create(5, 4, 9), ItemStack.Empty };
            var after = new[] { ItemStack.Create(2, 1, 9), ItemStack.Empty, ItemStack.Create(5, 4, 9), ItemStack.Empty };
            var seized = new List<SeizedGoods>();
            HeistRules.Record(seized, before, after, new[] { true, true, true, true, true, false });
            Assert.AreEqual(2, seized.Count);
            Assert.AreEqual(2, seized.Find(s => s.Product == 2).Units);
            Assert.AreEqual(5, seized.Find(s => s.Product == 4).Units);
            HeistRules.Record(seized, before, null, new[] { true, true, true, true, true, false });
            Assert.AreEqual(5, seized.Find(s => s.Product == 2).Units);

            var lots = HeistRules.Stock(new System.Random(3), k_Goods, seized, 1, 20);
            var ours = lots.Where(l => l.Owner == EvidenceLot.Crew).ToList();
            CollectionAssert.AreEquivalent(new[] { 2, 4 }, ours.Select(l => l.Product));
            Assert.AreEqual(15, ours.Sum(l => l.Left) + seized.Sum(s => s.Units), "nothing appears or disappears");
        }

        [Test]
        public void LabelsNameTheGoodsAndTheOwner()
        {
            for (var line = 0; line < 12; line++)
                foreach (var owner in new[] { EvidenceLot.Crew, EvidenceLot.BigRon, 5 })
                {
                    var label = HeistRules.Label(new EvidenceLot { Exhibit = 14, Line = line, Owner = owner }, "Eggs", "Barry");
                    StringAssert.StartsWith("Exhibit 14: Eggs", label);
                    StringAssert.DoesNotContain("{", label);
                    if (owner == EvidenceLot.BigRon) StringAssert.Contains("Big Ron", label);
                    if (owner == 5) StringAssert.Contains("Barry", label);
                }
        }

        [Test]
        public void TheJobAndTheCratesAtHomeAreSaved()
        {
            var data = new SaveData();
            data.EvidenceRoom.Open = true;
            data.EvidenceRoom.NextDay = 17;
            data.EvidenceRoom.Lots.Add(new EvidenceLot { Product = 2, Left = 3, Exhibit = 14, Owner = EvidenceLot.BigRon });
            data.EvidenceRoom.Seized.Add(new SeizedGoods { Product = 1, Units = 6 });
            data.EvidenceRoom.Crates.Add(new CrateSave
            {
                Position = new Vector3(11, 0, -15), Delivered = true, Contents = SaveRules.FromSlots(new[] { ItemStack.Create(2, 4, 30) }),
            });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data)).EvidenceRoom;
            Assert.IsTrue(loaded.Open);
            Assert.AreEqual(17, loaded.NextDay);
            Assert.AreEqual(data.EvidenceRoom.Lots[0], loaded.Lots[0]);
            Assert.AreEqual(6, loaded.Seized[0].Units);
            Assert.IsTrue(loaded.Crates[0].Delivered);
            Assert.AreEqual(4, loaded.Crates[0].Contents[0].Quantity);

            var older = SaveRules.FromJson("{\"Version\":34}").EvidenceRoom;
            Assert.IsTrue(older == null || (!older.Open && older.NextDay == 0 && older.Crates.Count == 0));
        }

        [Test]
        public void TheRoomIsClosedAllRoundExceptForItsDoors()
        {
            var room = new GameObject("Evidence Room").AddComponent<EvidenceRoom>();
            try
            {
                room.Rebuild();
                Physics.SyncTransforms();
                var middle = new Vector3(-52.6f, 1.2f, 38);
                Assert.IsTrue(EvidenceRoom.Contains(middle));
                Assert.IsTrue(EvidenceRoom.Contains(EvidenceRoom.VentExit));
                Assert.IsFalse(EvidenceRoom.Contains(new Vector3(-47, 0, 38)), "the lobby");
                Assert.IsFalse(EvidenceRoom.Contains(new Vector3(-52.5f, 0, 46.5f)), "the cell");
                Assert.IsTrue(Physics.Linecast(middle, new Vector3(-52.6f, 1.2f, 46), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "a wall to the cell");
                Assert.IsTrue(Physics.Linecast(new Vector3(-51, 1.2f, 39.4f), new Vector3(-47, 1.2f, 39.4f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "and to the lobby");
                // The navmesh is baked with the doors out of the way.
                foreach (var door in new[] { HeistDoorKind.Quiet, HeistDoorKind.Back })
                {
                    var at = EvidenceRoom.DoorPoint(door) + Vector3.up;
                    Assert.IsFalse(Physics.CheckBox(at, new Vector3(.6f, .8f, .5f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), $"{door} door");
                }
            }
            finally { Object.DestroyImmediate(room.gameObject); }
        }
    }
}
