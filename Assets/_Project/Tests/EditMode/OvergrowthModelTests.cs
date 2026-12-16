using NUnit.Framework;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class OvergrowthModelTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ExtraStrengthIsReversibleAndRespectsSleeves(int clothes)
        {
            var root=new GameObject("Growth test");
            try
            {
                var model=CharacterModel.Create(root.transform,null,new CharacterLook((ushort)(clothes<<6)));
                model.SetPhysique(1);
                var torso=model.transform.Find("Rig/Upper body");
                var face=torso.Find("Head/Face").GetComponent<MeshFilter>().sharedMesh;
                var shirt=torso.Find("Shirt").GetComponent<MeshFilter>().sharedMesh;
                var originalFace=face.vertices;
                var originalChest=shirt.bounds;
                var arm=torso.Find("Arm/Forearm and upper arm").GetComponent<SkinnedMeshRenderer>();
                arm.SetBlendShapeWeight(0,72);
                model.SetOvergrowth(.5f);
                var half=shirt.bounds.size.x;
                Assert.Greater(half,originalChest.size.x);
                model.SetOvergrowth(1);
                Assert.Greater(shirt.bounds.size.x,half);
                CollectionAssert.AreEqual(originalFace,face.vertices);
                var detail=torso.Find("Arm/Sculpted arm");
                if(clothes==2)
                {
                    Assert.IsNull(detail);
                    Assert.IsTrue(arm.enabled);
                }
                else
                {
                    var skin=detail.GetComponent<SkinnedMeshRenderer>();
                    Assert.IsTrue(skin.enabled);
                    Assert.IsFalse(arm.enabled);
                    CollectionAssert.AreEqual(arm.bones,skin.bones);
                    Assert.AreEqual(72,skin.GetBlendShapeWeight(0));
                    Assert.AreEqual(100,skin.GetBlendShapeWeight(1));
                    model.SetOvergrowth(.5f);
                    Assert.AreEqual(50,skin.GetBlendShapeWeight(1));
                }
                model.SetOvergrowth(0);
                Assert.IsTrue(arm.enabled);
                Assert.AreEqual(originalChest,shirt.bounds);
                Assert.AreEqual(72,arm.GetBlendShapeWeight(0));
                if(detail) Assert.IsFalse(detail.GetComponent<SkinnedMeshRenderer>().enabled);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
