using NUnit.Framework;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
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

        // What the host does during a leap, for somebody who starts moving this many seconds after it.
        static bool Caught(float distance, Vector3 running, Vector3 dodge, float reaction)
        {
            const float frame = 1 / 60f;
            var target = Vector3.forward * distance;
            float seconds = TackleRules.SecondsToReach(target, running);
            if (seconds < 0) return false;
            var way = TackleRules.Aim(target, running, seconds, Vector3.forward);
            var officer = Vector3.zero;
            var body = new Momentum { Velocity = running };
            for (float t = 0; t < TackleRules.Leap; t += frame)
            {
                target += body.Step(t >= reaction ? dodge : running, 4.5f, true, frame);
                float step = TackleRules.LeapSpeed * frame;
                if (t >= TackleRules.Takeoff && TackleRules.Contact(target - officer, way, step)) return true;
                officer += way * step;
            }
            return false;
        }

        [Test]
        public void SidesteppingInTimeDodgesTheLeap()
        {
            float far = settings.CatchDistance;
            var walk = Vector3.right * 4.5f;
            Assert.True(Caught(far, Vector3.zero, Vector3.zero, 0), "standing still");
            Assert.True(Caught(1, Vector3.zero, Vector3.zero, 0), "right in front of him");
            Assert.True(Caught(1.8f, Vector3.forward * 4.5f, Vector3.forward * 4.5f, 0), "walking straight away");
            Assert.False(Caught(far, Vector3.zero, walk, .2f), "sidestepped in time");
            Assert.False(Caught(far, Vector3.zero, -walk, .2f), "the other way works too");
            Assert.False(Caught(far, Vector3.zero, walk, .25f), "just in time");
            Assert.True(Caught(far, Vector3.zero, walk, .35f), "too late");
            Assert.False(Caught(far, Vector3.back * 4.5f, walk, .1f), "sidestepped while walking up to him");
        }

        [Test]
        public void OnlyTheLeapItselfCatchesAPlayerWhoJoined()
        {
            float end = TackleRules.LeapSpeed * TackleRules.Leap;
            Assert.True(TackleRules.InLeap(Vector3.right, Vector3.right + Vector3.forward * (end - .1f), Vector3.forward));
            Assert.False(TackleRules.InLeap(Vector3.right, Vector3.right + Vector3.forward * (end + .1f), Vector3.forward), "sliding on his stomach");
            Assert.True(TackleRules.Believable(TackleRules.Leap + .3, Vector3.forward * 2), "slow internet");
            Assert.False(TackleRules.Believable(TackleRules.Leap + TackleRules.ClaimSeconds + .1, Vector3.forward * 2), "long over");
            Assert.False(TackleRules.Believable(.3, Vector3.forward * 5), "nowhere near");
        }

        [Test]
        public void HeAimsAheadOfAPlayerWhoJoinedAndKeepsWalking()
        {
            Assert.AreEqual(Vector3.zero, TackleRules.Lead(Vector3.zero, .2f), "standing still");
            Assert.AreEqual(2.07f, TackleRules.Lead(new Vector3(4.5f, 3, 0), .1f).x, .01f);
            Assert.AreEqual(0, TackleRules.Lead(new Vector3(4.5f, 3, 0), .1f).y, "a jump doesn't count");
            Assert.AreEqual(3.87f, TackleRules.Lead(Vector3.right * 4.5f, 9).x, .01f, "a hopeless connection");
        }

        [Test]
        public void NobodyLeapsAfterSomebodyOutOfReach()
        {
            Assert.Less(TackleRules.SecondsToReach(Vector3.forward * 2, Vector3.forward * 7.5f), 0);
            Assert.Less(TackleRules.SecondsToReach(Vector3.forward * 3.4f, Vector3.forward * 4.5f), 0);
            Assert.Greater(TackleRules.SecondsToReach(Vector3.forward * settings.CatchDistance, Vector3.zero), 0);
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
            Assert.False(PursuitRules.CanStartTackle(30, 4, true, settings));
            Assert.True(PursuitRules.CanStartTackle(settings.ReactionSeconds, settings.CatchDistance, true, settings));
        }
    }
}
