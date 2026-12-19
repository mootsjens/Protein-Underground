using NUnit.Framework;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class PursuitTests
    {
        HeatSettings settings;
        [SetUp] public void SetUp() => settings = ScriptableObject.CreateInstance<HeatSettings>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(settings);

        [Test]
        public void OfficersOutrunWalkingButLeaveRoomToSprint()
        {
            Assert.Greater(PursuitRules.Speed(0, settings), 4.5f);
            Assert.Less(PursuitRules.Speed(100, settings), 7.5f);
            Assert.Greater(PursuitRules.Speed(100, settings), PursuitRules.Speed(0, settings));
        }

        [Test]
        public void TackleUsesCommittedLaneAndSweptReach()
        {
            Assert.True(TackleRules.Contact(Vector3.forward * 1.5f, Vector3.forward, 1.2f));
            Assert.False(TackleRules.Contact(Vector3.forward * 1.5f, Vector3.forward, .1f));
            Assert.False(TackleRules.Contact(Vector3.forward + Vector3.right, Vector3.forward, 2));
            Assert.False(TackleRules.Contact(Vector3.back * .2f, Vector3.forward, 2));
            Assert.False(TackleRules.Contact(Vector3.forward + Vector3.up, Vector3.forward, 2));
        }

        [Test]
        public void StrengthImprovesResistanceWithoutGuaranteeingIt()
        {
            Assert.False(TackleRules.Resists(0, 0));
            Assert.False(TackleRules.Resists(.25f, .4f));
            Assert.True(TackleRules.Resists(.8f, .4f));
            Assert.False(TackleRules.Resists(1, .8f));
        }

        [Test]
        public void HeatExtendsSearchWithinBounds()
        {
            Assert.AreEqual(7, PursuitRules.HideSeconds(-1, settings));
            Assert.AreEqual(9.5f, PursuitRules.HideSeconds(50, settings));
            Assert.AreEqual(12, PursuitRules.HideSeconds(110, settings));
        }

        [Test]
        public void TackleRequiresAVisiblePlayerAfterWarning()
        {
            Assert.False(PursuitRules.CanStartTackle(0, 1, true, settings));
            Assert.False(PursuitRules.CanStartTackle(2, 1, false, settings));
            Assert.False(PursuitRules.CanStartTackle(30, 3, true, settings));
            Assert.True(PursuitRules.CanStartTackle(settings.ReactionSeconds, settings.CatchDistance, true, settings));
        }
    }
}
