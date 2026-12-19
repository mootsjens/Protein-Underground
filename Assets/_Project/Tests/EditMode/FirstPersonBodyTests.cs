using NUnit.Framework;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.Tests
{
    public class FirstPersonBodyTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void OwnerSeesClothesAndLegsWithoutDuplicateArmsOrFace(int clothes)
        {
            var root = new GameObject("First person test");
            try
            {
                var model = CharacterModel.Create(root.transform, null, new CharacterLook((ushort)(clothes << 6)), true);
                model.SetPhysique(1);
                model.SetOvergrowth(1);
                var rig = model.transform.Find("Rig");
                var upper = rig.Find("Upper body");
                Assert.AreEqual(ShadowCastingMode.On, upper.Find("Shirt").GetComponent<Renderer>().shadowCastingMode);
                Assert.AreEqual(ShadowCastingMode.ShadowsOnly, upper.Find("Head/Face").GetComponent<Renderer>().shadowCastingMode);
                foreach (var part in rig.Find("Leg").GetComponentsInChildren<Renderer>())
                    Assert.AreEqual(ShadowCastingMode.On, part.shadowCastingMode, part.name);
                foreach (var part in upper.Find("Arm").GetComponentsInChildren<Renderer>())
                    Assert.AreEqual(ShadowCastingMode.ShadowsOnly, part.shadowCastingMode, part.name);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
