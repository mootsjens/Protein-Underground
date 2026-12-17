using NUnit.Framework;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class OfficerPatrolTests
    {
        [Test]
        public void StrongerPlayersResistMoreRollsAndEventuallyEveryShove()
        {
            Assert.IsFalse(OfficerNpc.ResistsShove(0, 0));
            Assert.IsFalse(OfficerNpc.ResistsShove(.2f, .4f));
            Assert.IsTrue(OfficerNpc.ResistsShove(.4f, .4f));
            Assert.IsFalse(OfficerNpc.ResistsShove(.4f, .6f));
            Assert.IsFalse(OfficerNpc.ResistsShove(.79f, 1));
            Assert.IsTrue(OfficerNpc.ResistsShove(.8f, 1));
            Assert.IsTrue(OfficerNpc.ResistsShove(1, 1));
        }

        [Test]
        public void GestureMustBeAimedAtTheOfficer()
        {
            var player = new Vector3(8, 0, -3);
            var facing = Vector3.right;
            Assert.IsTrue(HeatRules.GestureDirectedAt(player, facing, player + new Vector3(5, 1, 2)));
            Assert.IsFalse(HeatRules.GestureDirectedAt(player, facing, player + Vector3.forward));
            Assert.IsFalse(HeatRules.GestureDirectedAt(player, facing, player - facing));
        }

        [Test]
        public void OnlyPlayersInThePatrolLaneBlockIt()
        {
            Vector3 forward = new Vector3(1, 0, 1).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            Assert.IsTrue(OfficerNpc.BlocksPath(forward, forward));
            Assert.IsTrue(OfficerNpc.BlocksPath(forward + side * .5f, forward));
            Assert.IsFalse(OfficerNpc.BlocksPath(forward + side * .8f, forward));
            Assert.IsFalse(OfficerNpc.BlocksPath(-forward, forward));
            Assert.IsFalse(OfficerNpc.BlocksPath(forward * 2, forward));
            Assert.IsFalse(OfficerNpc.BlocksPath(forward + Vector3.up * 3, forward));
        }

        [Test]
        public void ExistingTriggerBecomesOneSolidCapsule()
        {
            var officer = new GameObject();
            try
            {
                var old = officer.AddComponent<CapsuleCollider>();
                old.isTrigger = true;
                OfficerNpc.EnsureHitbox(officer);
                OfficerNpc.EnsureHitbox(officer);
                Assert.AreEqual(1, officer.GetComponents<Collider>().Length);
                Assert.IsFalse(old.isTrigger);
                Assert.AreEqual(0, old.center.y - old.height / 2, .001f);
                Assert.Greater(old.height, 1.6f);
            }
            finally { Object.DestroyImmediate(officer); }
        }
    }
}
