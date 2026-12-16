using NUnit.Framework;
using UnityEngine;
using ProteinUnderground.World;

namespace ProteinUnderground.Tests
{
    public class ModularBuildingTests
    {
        [Test]
        public void StreetStylesKeepTheBlockAndRoofCollisionFootprints()
        {
            var go = new GameObject("Town lot");
            try
            {
                var b = go.AddComponent<ModularBuilding>();
                b.width = 23.5f;
                b.height = 12;
                b.depth = 27;
                b.streets = ModularBuilding.Street.Front | ModularBuilding.Street.Left;
                for (int i=0;i<4;i++)
                {
                    b.roof = (ModularBuilding.Skyline)i;
                    b.frontage = (ModularBuilding.Frontage)i;
                    b.windows = (ModularBuilding.Glazing)i;
                    b.finish = (ModularBuilding.Finish)i;
                    b.rooftop = (ModularBuilding.Rooftop)i;
                    b.Rebuild();
                    var shapes = go.GetComponentsInChildren<BoxCollider>();
                    Assert.AreEqual(2,shapes.Length);
                    Assert.AreEqual(new Vector3(23.5f,12,27),shapes[0].size);
                    Assert.AreEqual(0,shapes[0].bounds.min.y,.001f);
                    Assert.AreEqual(12.3f,shapes[1].bounds.max.y,.001f);
                    Assert.AreEqual(5,go.GetComponentsInChildren<MeshRenderer>().Length);
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void DuplicateKeepsOneGeneratedBlockAndItsOwnMeshes()
        {
            var source = new GameObject("Test").AddComponent<ModularBuilding>();
            ModularBuilding copy = null;
            try
            {
                source.Rebuild();
                copy = Object.Instantiate(source);
                copy.Rebuild();
                Assert.AreEqual(1,copy.transform.childCount);
                Assert.AreNotSame(source.GetComponentInChildren<MeshFilter>().sharedMesh,
                    copy.GetComponentInChildren<MeshFilter>().sharedMesh);
            }
            finally
            {
                if (copy) Object.DestroyImmediate(copy.gameObject);
                Object.DestroyImmediate(source.gameObject);
            }
        }
    }
}
