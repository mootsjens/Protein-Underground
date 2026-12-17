using NUnit.Framework;
using UnityEngine;
using ProteinUnderground.World;

namespace ProteinUnderground.Tests
{
    public sealed class DoorwayTests
    {
        static readonly Vector2 Everywhere = Vector2.one * 1000f;

        [Test]
        public void HouseDoorSitsJustOutsideTheFrontAndFacesTheStreet()
        {
            var house = new GameObject("Door test house").AddComponent<ModularHouse>();
            try
            {
                house.transform.SetPositionAndRotation(new Vector3(10, 0, 5), Quaternion.Euler(0, 90, 0));
                house.Rebuild();
                var doors = Doorways.Within(-Everywhere, Everywhere).FindAll(d => d.Building == house);
                Assert.AreEqual(1, doors.Count);
                Assert.Less(Vector3.Distance(house.transform.TransformPoint(0, 0, 4.75f), doors[0].Position), .01f);
                Assert.Greater(Vector3.Dot(house.transform.forward, doors[0].Outward), .99f);
                Assert.Less(Vector3.Distance(house.transform.TransformPoint(0, 0, 4.15f), doors[0].Inside), .01f);
            }
            finally { Object.DestroyImmediate(house.gameObject); }
            Assert.IsEmpty(Doorways.Within(-Everywhere, Everywhere).FindAll(d => d.Building == house));
        }

        [Test]
        public void BlockDoorsAreOnTheOutsideOfEveryElevation()
        {
            var block = new GameObject("Door test block").AddComponent<ModularBuilding>();
            try
            {
                block.width = 23.5f;
                block.depth = 27;
                block.frontage = ModularBuilding.Frontage.Mixed;
                block.Rebuild();
                var doors = Doorways.Within(-Everywhere, Everywhere).FindAll(d => d.Building == block);
                Assert.Greater(doors.Count, 4);
                foreach (var door in doors)
                {
                    var p = door.Position;
                    bool outside = Mathf.Abs(p.x) > block.width / 2 || Mathf.Abs(p.z) > block.depth / 2;
                    Assert.IsTrue(outside, $"Door at {p} is inside the block");
                    Assert.AreEqual(1f, door.Outward.magnitude, .001f);
                    // Stepping outward from the door moves away from the middle of the block.
                    Assert.Greater(Vector3.Dot(door.Outward, new Vector3(p.x, 0, p.z)), 0f);
                }
            }
            finally { Object.DestroyImmediate(block.gameObject); }
        }
    }
}
