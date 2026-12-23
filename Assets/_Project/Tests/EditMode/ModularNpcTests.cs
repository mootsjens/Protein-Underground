using NUnit.Framework;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class ModularNpcTests
    {
        [Test]
        public void MuscleIsReversibleAndLeavesFaceIntact()
        {
            var root = new GameObject();
            try
            {
                var npc = root.AddComponent<ModularNpc>();
                npc.SetMuscle(-5);
                npc.Refresh();
                var torso = root.GetComponentInChildren<CharacterModel>().transform.Find("Rig/Upper body");
                var shirt = torso.Find("Shirt").GetComponent<MeshFilter>().sharedMesh;
                var face = torso.Find("Head/Face").GetComponent<MeshFilter>().sharedMesh;
                var slim = shirt.bounds;
                var head = face.bounds;
                npc.SetMuscle(120);
                Assert.AreEqual(100,npc.muscle);
                Assert.Greater(shirt.bounds.size.x,slim.size.x);
                Assert.AreEqual(head,face.bounds);
                npc.SetMuscle(0);
                Assert.AreEqual(slim.size.x,shirt.bounds.size.x,.0001f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ScrawnyIsThinnerThanNoMuscleAtAll()
        {
            var root = new GameObject();
            try
            {
                var npc = root.AddComponent<ModularNpc>();
                Bounds Part(string path, bool scrawny)
                {
                    npc.appearance.scrawny = scrawny;
                    npc.SetMuscle(0);
                    npc.Refresh();
                    var part = root.GetComponentInChildren<CharacterModel>().transform.Find("Rig/Upper body/" + path);
                    return part.TryGetComponent<MeshFilter>(out var mesh) ? mesh.sharedMesh.bounds : part.GetComponent<SkinnedMeshRenderer>().sharedMesh.bounds;
                }
                Assert.Less(Part("Shirt", true).size.x, Part("Shirt", false).size.x * .9f);
                Assert.Less(Part("Arm/Forearm and upper arm", true).size.x, Part("Arm/Forearm and upper arm", false).size.x * .8f);
                Assert.AreEqual(Part("Head/Face", true), Part("Head/Face", false));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ChangingOutfitsKeepsOneRigAndRestoresOriginalOnDisable()
        {
            var root = new GameObject();
            try
            {
                var npc = root.AddComponent<ModularNpc>();
                var old = root.AddComponent<MeshRenderer>();
                npc.placeholders = new Renderer[] { old };
                npc.Refresh();
                npc.appearance.hat = NpcAppearance.Hat.Officer;
                npc.Refresh();
                Assert.IsTrue(old.forceRenderingOff);
                Assert.AreEqual(1,root.GetComponentsInChildren<CharacterModel>().Length);
                Assert.IsNotNull(root.transform.Find("Character/Rig/Upper body/Head/Visor"));
                Assert.AreEqual(0,root.GetComponentsInChildren<Collider>().Length);
                npc.enabled=false;
                Assert.IsFalse(old.forceRenderingOff);
                Assert.AreEqual(0,root.transform.childCount);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
