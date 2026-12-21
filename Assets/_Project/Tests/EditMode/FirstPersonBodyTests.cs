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
        public void OwnerSeesBothRestingArmsAndClothesButNotFace(int clothes)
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
                int arms = 0;
                foreach (Transform limb in upper)
                {
                    if (limb.name != "Arm") continue;
                    arms++;
                    foreach (var part in limb.GetComponentsInChildren<Renderer>())
                        Assert.AreEqual(ShadowCastingMode.On, part.shadowCastingMode, part.name);
                }
                Assert.AreEqual(2, arms);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
