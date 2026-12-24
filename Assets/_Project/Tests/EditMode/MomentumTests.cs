using NUnit.Framework;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class MomentumTests
    {
        const float Walk = 4.5f, Sprint = 7.5f;

        static float Run(ref Momentum body, Vector3 wanted, float seconds, int fps = 60, bool grounded = true)
        {
            var travelled = Vector3.zero;
            for (int i = 0; i < Mathf.RoundToInt(seconds * fps); i++) travelled += body.Step(wanted, Walk, grounded, 1f / fps);
            return travelled.magnitude;
        }

        [Test]
        public void WalkingIsQuickButASprintBuildsUp()
        {
            var body = new Momentum();
            Run(ref body, Vector3.forward * Walk, .1f);
            Assert.AreEqual(Walk, body.Velocity.z, .001f);
            Run(ref body, Vector3.forward * Sprint, .25f);
            Assert.That(body.Velocity.z, Is.InRange(5.7f, 6.3f));
            Run(ref body, Vector3.forward * Sprint, .3f);
            Assert.AreEqual(Sprint, body.Velocity.z, .001f);
        }

        [Test]
        public void StoppingTakesAStepNotASlide()
        {
            var body = new Momentum { Velocity = Vector3.forward * Walk };
            Assert.Less(Run(ref body, Vector3.zero, 1), .4f);
            Assert.AreEqual(Vector3.zero, body.Velocity);
            body.Velocity = Vector3.forward * Sprint;
            Assert.That(Run(ref body, Vector3.zero, 1), Is.InRange(.5f, 1f));
        }

        [Test]
        public void ASidestepOutOfASprintIsQuick()
        {
            var body = new Momentum { Velocity = Vector3.forward * Sprint };
            Run(ref body, Vector3.right * Walk, .15f);
            Assert.AreEqual(Walk, body.Velocity.x, .01f);
            Assert.AreEqual(0, body.Velocity.z, .01f);
        }

        [Test]
        public void AWallTakesTheSpeedThatWentIntoIt()
        {
            var body = new Momentum { Velocity = new Vector3(3, 0, 4) };
            var meant = body.Velocity * .02f;
            body.Blocked(meant, new Vector3(meant.x, -.04f, 0), .02f);
            Assert.AreEqual(3, body.Velocity.x, .001f);
            Assert.AreEqual(0, body.Velocity.z, .001f);
        }

        [Test]
        public void AJumpKeepsMostOfItsSpeed()
        {
            var body = new Momentum { Velocity = Vector3.forward * Sprint };
            Run(ref body, Vector3.right * Walk, .1f, 60, false);
            Assert.Greater(body.Velocity.z, 5.5f);
        }

        [Test]
        public void TheFrameRateDoesNotChangeTheDistance()
        {
            Momentum slow = default, fast = default;
            float at30 = Run(ref slow, Vector3.forward * Sprint, 1, 30), at240 = Run(ref fast, Vector3.forward * Sprint, 1, 240);
            Assert.AreEqual(at30, at240, .12f);
        }

        [Test]
        public void TheViewWidensOnlyAboveAWalk()
        {
            Assert.Zero(FirstPersonController.SpeedViewAt(0, Walk, Sprint));
            Assert.Zero(FirstPersonController.SpeedViewAt(Walk, Walk, Sprint));
            Assert.AreEqual(8, FirstPersonController.SpeedViewAt(Sprint, Walk, Sprint), .001f);
            Assert.LessOrEqual(FirstPersonController.SpeedViewAt(20, Walk, Sprint), 12);
        }
    }
}
