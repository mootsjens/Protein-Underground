using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class DoorwayTests
    {
        [Test]
        public void HouseDoorTurnsWithTheHouseAndIsAHome()
        {
            var go = new GameObject("House");
            try
            {
                go.transform.SetPositionAndRotation(new Vector3(10, 0, 5), Quaternion.Euler(0, 90, 0));
                var doors = new List<Doorway>();
                go.AddComponent<ModularHouse>().AddDoorways(doors);
                Assert.AreEqual(1, doors.Count);
                Assert.Less(Vector3.Distance(new Vector3(14.25f, 0, 5), doors[0].Position), .01f);
                Assert.Greater(Vector3.Dot(Vector3.right, doors[0].Outward), .99f);
                Assert.IsTrue(doors[0].Home);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void BlocksHaveADoorInEveryBayOnTheWallExceptFernsCounter()
        {
            var go = new GameObject("Block");
            try
            {
                var block = go.AddComponent<ModularBuilding>();
                block.width = 16;
                block.depth = 12;
                var doors = new List<Doorway>();
                block.AddDoorways(doors);
                Assert.AreEqual(6, doors.Count, "two bays front and back, one on each side");
                foreach (var door in doors)
                {
                    float half = Mathf.Abs(door.Outward.z) > .5f ? block.depth / 2 : block.width / 2;
                    Assert.AreEqual(half + .2f, Vector3.Dot(door.Position, door.Outward), .01f, "on the wall, just outside");
                    float along = Mathf.Abs(Vector3.Cross(door.Outward, door.Position).y);
                    float span = Mathf.Abs(door.Outward.z) > .5f ? block.width : block.depth;
                    Assert.Less(along, span / 2 - .5f, "inside its own wall");
                }

                block.coop = true;
                doors.Clear();
                block.AddDoorways(doors);
                Assert.AreEqual(5, doors.Count);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ShopsAreErrandsAndApartmentLobbiesAreHomes()
        {
            var go = new GameObject("Block");
            try
            {
                var block = go.AddComponent<ModularBuilding>();
                var doors = new List<Doorway>();
                block.frontage = ModularBuilding.Frontage.Shops;
                block.streets = ModularBuilding.Street.Front | ModularBuilding.Street.Right | ModularBuilding.Street.Back | ModularBuilding.Street.Left;
                block.AddDoorways(doors);
                Assert.IsTrue(doors.TrueForAll(d => !d.Home));

                doors.Clear();
                block.frontage = ModularBuilding.Frontage.Apartments;
                block.AddDoorways(doors);
                Assert.IsTrue(doors.TrueForAll(d => d.Home));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void NobodyWalksIntoTheMinistersResidence()
        {
            var go = new GameObject("Estate");
            try
            {
                var estate = go.AddComponent<ModularEstate>();
                var doors = new List<Doorway>();
                estate.AddDoorways(doors);
                Assert.AreEqual(1, doors.Count);
                estate.villainResidence = true;
                doors.Clear();
                estate.AddDoorways(doors);
                Assert.AreEqual(0, doors.Count);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
