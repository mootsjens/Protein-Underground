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
        public void ExtraStrengthIsReversibleAndLeavesTheFaceAlone(int clothes)
        {
            var root=new GameObject("Growth test");
            try
            {
                var model=CharacterModel.Create(root.transform,null,new CharacterLook((ushort)(clothes<<6)));
                var torso=model.transform.Find("Rig/Upper body");
                var face=torso.Find("Head/Face").GetComponent<MeshFilter>().sharedMesh;
                var shirt=torso.Find("Shirt");
                var thinChest=shirt.GetComponent<MeshFilter>().sharedMesh.bounds;
                var originalFace=face.vertices;
                var arm=torso.Find("Arm/Forearm and upper arm").GetComponent<SkinnedMeshRenderer>();
                arm.SetBlendShapeWeight(0,72);

                // Below Toned everybody keeps the simple shapes.
                model.SetPhysique(.4f);
                Assert.IsTrue(arm.enabled);
                Assert.IsTrue(shirt.GetComponent<Renderer>().enabled);

                model.SetPhysique(1);
                var sculpted=System.Array.Find(torso.Find("Arm").GetComponentsInChildren<SkinnedMeshRenderer>(true),
                    part=>part.name.StartsWith("Sculpted arm"));
                var chest=System.Array.Find(torso.GetComponentsInChildren<SkinnedMeshRenderer>(true),
                    part=>part.name.StartsWith("Sculpted shirt"));
                Assert.IsTrue(sculpted.enabled);
                Assert.IsTrue(chest.enabled);
                Assert.IsFalse(arm.enabled);
                Assert.IsFalse(shirt.GetComponent<Renderer>().enabled);
                CollectionAssert.AreEqual(arm.bones,sculpted.bones);
                Assert.AreEqual(sculpted.bones.Length,sculpted.sharedMesh.bindposes.Length);
                Assert.AreEqual(chest.bones.Length,chest.sharedMesh.bindposes.Length);
                Assert.AreEqual(72,sculpted.GetBlendShapeWeight(0));
                Assert.AreEqual(0,sculpted.GetBlendShapeWeight(1));
                Assert.AreEqual(100,sculpted.GetBlendShapeWeight(2));

                model.SetOvergrowth(.5f);
                Assert.AreEqual(50,sculpted.GetBlendShapeWeight(1));
                Assert.AreEqual(50,chest.GetBlendShapeWeight(1));
                CollectionAssert.AreEqual(originalFace,face.vertices);

                model.SetOvergrowth(0);
                model.SetPhysique(0);
                Assert.IsTrue(arm.enabled);
                Assert.IsTrue(shirt.GetComponent<Renderer>().enabled);
                Assert.IsFalse(sculpted.enabled);
                Assert.IsFalse(chest.enabled);
                Assert.AreEqual(thinChest,shirt.GetComponent<MeshFilter>().sharedMesh.bounds);
                Assert.AreEqual(72,arm.GetBlendShapeWeight(0));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
