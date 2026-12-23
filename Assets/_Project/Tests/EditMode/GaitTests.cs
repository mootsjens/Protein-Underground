using NUnit.Framework;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class GaitTests
    {
        static readonly float[] Speeds = { .5f, 1.1f, 1.3f, 2f, 2.8f, 4.5f, 6.25f, 7.5f };

        [Test]
        public void PlantedFootTracksDistanceAtDifferentSpeedsAndScales()
        {
            foreach (float height in new[] { .85f, 1f, 1.15f })
            foreach (float speed in Speeds)
            {
                var gait = new Gait(speed / height);
                float distance = speed / 60, stride = 0;
                int samples = 0;
                for (int frame = 0; frame < 240; frame++)
                {
                    float next = gait.Advance(stride, distance / height);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var before = gait.Step(stride, side);
                        var after = gait.Step(next, side);
                        // A foot that lifted and landed again in between starts in front.
                        if (!before.Planted || !after.Planted || after.Sole < before.Sole) continue;
                        Assert.AreEqual(distance, (after.Sole - before.Sole) * height, .0005f, $"{speed} m/s, side {side}");
                        samples++;
                    }
                    stride = next;
                }
                Assert.Greater(samples, 60);
            }
        }

        [Test]
        public void WalkersKeepAFootDown_AndRunnersFly()
        {
            bool Flies(float speed)
            {
                var gait = new Gait(speed);
                for (int i = 0; i < 200; i++)
                {
                    float stride = i * .01f * Mathf.PI;
                    if (!gait.Step(stride, -1).Planted && !gait.Step(stride, 1).Planted) return true;
                }
                return false;
            }
            Assert.IsFalse(Flies(.5f));
            Assert.IsFalse(Flies(1.3f));
            Assert.IsTrue(Flies(4.5f));
            Assert.IsTrue(Flies(7.5f));
            Assert.AreEqual(0, new Gait(1.3f).Run, .001f);
            Assert.AreEqual(1, new Gait(4.5f).Run, .001f);
        }

        [Test]
        public void FeetMoveSmoothly_StayAboveGround_AndMirrorEachOther()
        {
            const int count = 720;
            foreach (float speed in Speeds)
            {
                var gait = new Gait(speed);
                var last = gait.Step(0, 1);
                for (int i = 1; i <= count; i++)
                {
                    float stride = i * 2 * Mathf.PI / count;
                    var foot = gait.Step(stride, 1);
                    Assert.AreEqual(last.Back, foot.Back, .02f, $"{speed} m/s, {i}");
                    Assert.AreEqual(last.Lift, foot.Lift, .02f, $"{speed} m/s, {i}");
                    Assert.AreEqual(last.Pitch, foot.Pitch, 6, $"{speed} m/s, {i}");
                    Assert.GreaterOrEqual(foot.Lift, -.0001f);
                    var other = gait.Step(stride + Mathf.PI, -1);
                    Assert.AreEqual(foot.Back, other.Back, .002f);
                    last = foot;
                }
            }
        }

        [Test]
        public void FeetLandWhenTheStepSoundPlays()
        {
            // FirstPersonController.FollowStride plays a step when the sign of cos(stride) changes.
            foreach (float speed in Speeds)
            {
                var gait = new Gait(speed);
                Assert.IsFalse(gait.Step(-Mathf.PI / 2 - .01f, 1).Planted);
                Assert.IsTrue(gait.Step(-Mathf.PI / 2 + .01f, 1).Planted);
                Assert.IsFalse(gait.Step(Mathf.PI / 2 - .01f, -1).Planted);
                Assert.IsTrue(gait.Step(Mathf.PI / 2 + .01f, -1).Planted);
            }
        }

        [Test]
        public void KneesNeverLock()
        {
            const float full = .76f;
            Assert.AreEqual(.6f, Gait.SoftLength(.6f, full), .0001f);
            for (float length = .5f; length < 1; length += .01f)
            {
                Assert.Less(Gait.SoftLength(length, full), full);
                Assert.Greater(Gait.SoftLength(length + .01f, full), Gait.SoftLength(length, full) - .00001f);
            }
        }
    }
}
