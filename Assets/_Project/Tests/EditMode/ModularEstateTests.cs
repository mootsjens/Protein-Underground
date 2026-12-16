using NUnit.Framework;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class ModularEstateTests
    {
        [Test]
        public void OnlyKingpinsAndPreviousOwnersHaveAccess()
        {
            Assert.IsFalse(ProgressRules.OpensCrownPark(3,false));
            Assert.IsTrue(ProgressRules.OpensCrownPark(4,false));
            Assert.IsTrue(ProgressRules.OpensCrownPark(5,false));
            Assert.IsTrue(ProgressRules.OpensCrownPark(2,true));
        }

        [Test]
        public void ResidenceDetailsPreserveTheOriginalLotCollisions()
        {
            var estate=new GameObject("Residence test").AddComponent<ModularEstate>();
            try
            {
                estate.twinTowers=true;
                estate.Rebuild();
                var original=System.Array.ConvertAll(estate.GetComponentsInChildren<BoxCollider>(),b=>b.bounds);
                estate.villainResidence=true;
                estate.Rebuild();
                Assert.AreEqual(3,estate.GetComponentsInChildren<MeshRenderer>().Length);
                CollectionAssert.AreEqual(original,System.Array.ConvertAll(estate.GetComponentsInChildren<BoxCollider>(),b=>b.bounds));
            }
            finally { Object.DestroyImmediate(estate.gameObject); }
        }

        [Test]
        public void RoofAndDrivewayChangesKeepOneLotAndAClearEntrance()
        {
            var estate=new GameObject("Estate test").AddComponent<ModularEstate>();
            try
            {
                for(int i=0;i<4;i++)
                {
                    estate.roof=(ModularEstate.Crown)i;
                    estate.portico=(ModularEstate.Entrance)(i%3);
                    estate.garage=i>0;
                    estate.garageOnLeft=i%2==0;
                    estate.twinTowers=i>=2;
                    estate.Rebuild();
                    Assert.AreEqual(2,estate.GetComponentsInChildren<MeshRenderer>().Length);
                    var blocks=estate.GetComponentsInChildren<BoxCollider>();
                    Assert.AreEqual(i==0?14:13,blocks.Length);
                    foreach(var box in blocks)
                    {
                        Assert.IsFalse(box.bounds.Contains(new Vector3(0,1,10)));
                        if (estate.garage) Assert.IsFalse(box.bounds.Contains(new Vector3(estate.garageOnLeft?-6.25f:6.25f,1,10.7f)));
                    }
                }
            }
            finally { Object.DestroyImmediate(estate.gameObject); }
        }
    }
}
