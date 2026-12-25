using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Where the crew's statue can stand: which spots are on offer, what is said about them, and that nothing is in the way.</summary>
    public class StatueSpotTests
    {
        static Func<TownArea, bool> Open(params TownArea[] areas) => area => area == TownArea.Burrows || areas.Contains(area);
        static readonly Func<TownArea, bool> s_Everything = _ => true;

        [Test]
        public void Numbers_AreInSaves_SoTheyNeverChange()
        {
            Assert.That(StatueSpots.All[0].Name, Is.EqualTo("Willow Green"));
            Assert.That(StatueSpots.All[1].Name, Is.EqualTo("Maple Square"));
            Assert.That(StatueSpots.All[2].Name, Is.EqualTo("the Ministry"));
            Assert.That(StatueSpots.All[0].Position, Is.EqualTo(new Vector3(-84f, 0f, 0f) + CrewStatue.Spot), "where it always stood");
        }

        [Test]
        public void Next_GoesRoundEverySpot()
        {
            var seen = new List<int>();
            for (int i = 0, at = 0; i < StatueSpots.All.Length; i++)
                seen.Add(at = StatueSpots.Next(at, s_Everything));
            Assert.That(seen, Is.EqualTo(new[] { 1, 2, 0 }));
        }

        [Test]
        public void Next_SkipsWhatIsStillClosed()
        {
            Assert.That(StatueSpots.Next(0, Open()), Is.EqualTo(-1), "nowhere to go");
            Assert.That(StatueSpots.Next(0, Open(TownArea.Ministry)), Is.EqualTo(2));
            Assert.That(StatueSpots.Next(1, Open(TownArea.MapleHeights)), Is.EqualTo(0));
            Assert.That(StatueSpots.Next(99, s_Everything), Is.EqualTo(1), "a number that means nothing counts as Willow Green");
        }

        [TestCase(-1, false)]
        [TestCase(0, true)]
        [TestCase(2, true)]
        [TestCase(3, false)]
        [TestCase(int.MaxValue, false)]
        public void OnlyRealSpots_AreAvailable(int spot, bool expected)
        {
            Assert.That(StatueSpots.Available(spot, s_Everything), Is.EqualTo(expected));
            Assert.That(StatueSpots.Clean(spot, s_Everything), Is.EqualTo(expected ? spot : 0));
        }

        [Test]
        public void ASpotBehindAClosedGate_IsNot()
        {
            Assert.That(StatueSpots.Available(2, Open(TownArea.MapleHeights)), Is.False);
            Assert.That(StatueSpots.Clean(2, Open(TownArea.MapleHeights)), Is.Zero);
        }

        [Test]
        public void EverySpot_IsInTheAreaWhoseGateItWaitsFor()
        {
            foreach (var spot in StatueSpots.All)
                Assert.That(TownAreas.At(spot.Position), Is.EqualTo(spot.Area), spot.Name);
        }

        [Test]
        public void Save_KeepsTheSpot_AndOlderSavesHaveItOnWillowGreen()
        {
            Assert.That(SaveRules.FromJson(SaveRules.ToJson(new SaveData { StatueSpot = 2 })).StatueSpot, Is.EqualTo(2));
            var old = SaveRules.ToJson(new SaveData { Reputation = 7 }).Replace("StatueSpot", "NotThereYet");
            Assert.That(old, Does.Contain("NotThereYet"));
            var loaded = SaveRules.FromJson(old);
            Assert.That((loaded.StatueSpot, loaded.Reputation), Is.EqualTo((0, 7)));
        }

        [Test]
        public void Words_NameTheSpot()
        {
            Assert.That(StatueSpots.StandsLine(0, -1), Is.EqualTo("Stands on Willow Green."));
            Assert.That(StatueSpots.StandsLine(0, 1), Does.Contain("next stop: Maple Square."));
            Assert.That(StatueSpots.StandsLine(1, 2), Does.StartWith("Stands in Maple Square.").And.Contain("next stop: the Ministry."));
            for (var i = 0; i < StatueSpots.All.Length; i++)
                Assert.That(StatueSpots.MovedLine(i, "Ron"), Does.StartWith("Ron moved the statue. ").And.Length.LessThan(190));
            Assert.That(StatueSpots.MovedLine(0, " "), Does.StartWith("Someone"));
            Assert.That(StatueSpots.MovedLine(99, "Ron"), Is.EqualTo(StatueSpots.MovedLine(0, "Ron")));
        }

        [Test]
        public void MapleSquare_HasRoomAroundIt() => HasRoom<MapleHeights>(1, new Vector3(0f, 0f, 64f), m => m.Rebuild());

        [Test]
        public void TheMinistry_HasRoomAroundIt()
        {
            HasRoom<Ministry>(2, Vector3.zero, m => m.Rebuild());
            var at = StatueSpots.All[2].Position;
            Assert.That(at.z - CrewStatue.Half, Is.GreaterThan(Ministry.Axis + 3.2f), "off the carpet");
            var round = Ministry.SquareRound;
            for (var i = 0; i < round.Length; i++)
                Assert.That(FromLine(at, round[i], round[(i + 1) % round.Length]), Is.GreaterThan(CrewStatue.Half * 1.42f + 1.5f), $"Captain Chicory's round, leg {i}");
            foreach (var place in new[] { Ministry.GatePoint, Ministry.StatuePoint, Ministry.MeetingPoint, Ministry.SquareStation })
                Assert.That(Vector3.Distance(at, place), Is.GreaterThan(4f), place.ToString());
        }

        static float FromLine(Vector3 p, Vector3 a, Vector3 b) =>
            Vector3.Distance(p, a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude));

        // Nothing solid where it stands, nor within a walkway's width in front of it and on both sides.
        static void HasRoom<T>(int index, Vector3 origin, Action<T> build) where T : GeneratedModel
        {
            var go = new GameObject("Town under test");
            try
            {
                go.transform.position = origin;
                build(go.AddComponent<T>());
                Physics.SyncTransforms();
                var spot = StatueSpots.All[index];
                var turn = Quaternion.Euler(0f, spot.Yaw, 0f);
                var room = new Bounds(spot.Position + Vector3.up * 2.4f, Vector3.zero);
                foreach (var x in new[] { -1f, 1f })
                    foreach (var z in new[] { -CrewStatue.Half, CrewStatue.Half + 1.5f })
                        room.Encapsulate(spot.Position + turn * new Vector3(x * (CrewStatue.Half + 1.3f), 0f, z) + Vector3.up * 2.4f);
                room.Expand(new Vector3(0f, 4f, 0f));
                foreach (var box in go.GetComponentsInChildren<BoxCollider>().Where(b => b.enabled && !b.isTrigger))
                    Assert.IsFalse(room.Intersects(box.bounds), $"{spot.Name}: {box.bounds}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Model_HasItsThreeMetals_StandsOnItsFeet_AndIsTwiceLifeSize()
        {
            var mesh = Resources.Load<Mesh>("CrewStatue");
            Assert.That(mesh, Is.Not.Null);
            Assert.That(mesh.subMeshCount, Is.EqualTo(3), "bronze, patina, dark: needs CrewStatue.mtl next to the OBJ");
            var counts = Enumerable.Range(0, 3).Select(i => mesh.GetSubMesh(i).indexCount).ToArray();
            Assert.That(counts[0], Is.GreaterThan(counts[1] + counts[2]), "skin comes first");
            Assert.That(mesh.GetSubMesh(1).bounds.max.y, Is.LessThan(2f), "then the trunks");
            Assert.That(mesh.GetSubMesh(2).bounds.max.y, Is.GreaterThan(2.7f), "then the hair (only the fists are higher)");
            Assert.That(mesh.bounds.min.y, Is.EqualTo(0f).Within(.01f));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(3f).Within(.05f));
            Assert.That(Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.z), Is.LessThan(CrewStatue.Half), "nothing sticks out over the plinth's foot");
        }
    }
}
