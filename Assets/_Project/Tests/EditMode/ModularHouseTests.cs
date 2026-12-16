using NUnit.Framework;
using UnityEngine;
using House = ProteinUnderground.World.ModularHouse;

namespace ProteinUnderground.Tests
{
    public sealed class ModularHouseTests
    {
        [Test]
        public void Duplicate_GeneratesIndependentPartsOnce()
        {
            var source = new GameObject("Original").AddComponent<House>();
            House copy = null;
            try
            {
                source.Rebuild();
                copy = Object.Instantiate(source);
                copy.paint = House.Paint.Sage;
                copy.Rebuild();
                Assert.AreEqual(1,copy.transform.childCount);
                Assert.AreEqual(4,copy.GetComponentsInChildren<MeshRenderer>().Length);
                Assert.AreNotSame(source.GetComponentInChildren<MeshFilter>().sharedMesh,
                    copy.GetComponentInChildren<MeshFilter>().sharedMesh);
                Assert.AreEqual(House.Paint.Honey,source.paint);
            }
            finally
            {
                if (copy) Object.DestroyImmediate(copy.gameObject);
                Object.DestroyImmediate(source.gameObject);
            }
        }

        [Test]
        public void Rebuild_ReplacesGeometryAndPreservesAuthoredChildren()
        {
            var root = new GameObject("Test house");
            try
            {
                var marker = new GameObject("Spawn point");
                marker.transform.SetParent(root.transform, false);
                var house = root.AddComponent<House>();
                house.Rebuild();
                var previous = root.GetComponentInChildren<MeshFilter>().sharedMesh;
                house.garage = House.Garage.None;
                house.porch = House.Porch.None;
                house.fence = House.Fence.None;
                house.decorations = House.Detail.None;
                house.Rebuild();
                Assert.IsTrue(previous == null);
                Assert.AreEqual(2, root.transform.childCount);
                Assert.AreSame(root.transform, marker.transform.parent);
                Assert.AreEqual(1, root.GetComponentsInChildren<BoxCollider>().Length);
                house.enabled = false;
                Assert.AreEqual(1, root.transform.childCount);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Variations_HaveRoofCoverageAndOpenDriveways()
        {
            var root = new GameObject("Test house");
            try
            {
                var house = root.AddComponent<House>();
                for (int i=0; i<12; ++i)
                {
                    house.twoStoreys = i < 6;
                    house.walls = (House.Wall)(i%6);
                    house.roof = (House.Roof)(i%5);
                    house.paint = (House.Paint)(i%10);
                    house.windows = (House.Window)(i%6);
                    house.garage = (House.Garage)(i%3+1);
                    house.garageOnLeft = i%2==0;
                    house.door = (House.Door)(i%4);
                    house.porch = (House.Porch)(i%5);
                    house.gutters = (House.Gutter)(i%4);
                    house.chimney = (House.Chimney)(i%4);
                    house.fence = (House.Fence)(i%4);
                    house.decorations = (House.Detail)31;
                    house.Rebuild();
                    Assert.AreEqual(1,root.transform.childCount);
                    var meshes = root.GetComponentsInChildren<MeshFilter>();
                    Assert.AreEqual(4, meshes.Length);
                    foreach (var part in meshes) Assert.Greater(part.sharedMesh.vertexCount,0);
                    var roof = meshes[1].sharedMesh.bounds;
                    Assert.Greater(roof.size.x,10);
                    Assert.Greater(roof.size.z,8);
                    Assert.Greater(roof.max.y,house.twoStoreys ? 6 : 3.25f);
                    float garageX = house.garageOnLeft ? -7.4f : 7.4f;
                    foreach (var box in root.GetComponentsInChildren<BoxCollider>())
                    {
                        var bounds = new Bounds(box.center,box.size);
                        Assert.IsFalse(bounds.Contains(new Vector3(garageX,1,8)));
                        Assert.IsFalse(bounds.Contains(new Vector3(0,1,8)));
                    }
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
