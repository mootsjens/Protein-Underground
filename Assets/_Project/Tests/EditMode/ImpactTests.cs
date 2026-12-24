using System;
using NUnit.Framework;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class ImpactTests
    {
        [Test]
        public void EveryVibrationIsShortAndEndsStill()
        {
            foreach (RumbleKind kind in Enum.GetValues(typeof(RumbleKind)))
            {
                var beats = Rumble.Beats(kind);
                float end = Rumble.LengthOf(beats);
                Assert.That(end, Is.InRange(.05f, .8f), kind.ToString());
                float strongest = 0;
                for (float t = 0; t < end; t += .01f)
                {
                    var motors = Rumble.Motors(beats, t);
                    Assert.That(motors.x, Is.InRange(0, 1));
                    Assert.That(motors.y, Is.InRange(0, 1));
                    strongest = Mathf.Max(strongest, Mathf.Max(motors.x, motors.y));
                }
                Assert.Greater(strongest, .1f, kind.ToString());
                Assert.AreEqual(Vector2.zero, Rumble.Motors(beats, end + .001f), kind.ToString());
            }
        }

        [Test]
        public void ATackleHitsTwiceAndTheRoadHitsHarder()
        {
            var beats = Rumble.Beats(RumbleKind.Tackle);
            float shoulder = Rumble.Motors(beats, 0).x, road = Rumble.Motors(beats, FirstPersonController.SlamDelay).x;
            Assert.Greater(road, shoulder);
            Assert.AreEqual(Vector2.zero, Rumble.Motors(beats, .25f), "a gap between the two");
            Assert.Greater(shoulder, Rumble.Motors(Rumble.Beats(RumbleKind.Shove), 0).x);
            Assert.Greater(Rumble.Motors(Rumble.Beats(RumbleKind.Shove), 0).x, Rumble.Motors(Rumble.Beats(RumbleKind.Bite), 0).x);
        }

        [TestCase("eggs", false)]
        [TestCase("whey", false)]
        [TestCase("protein_bars", false)]
        [TestCase("milk", true)]
        [TestCase("protein_shake", true)]
        [TestCase("steroids", true)]
        public void DrinksGulpAndFoodCrunches(string product, bool drink) =>
            Assert.AreEqual(drink, FirstPersonController.IsDrink(product));
    }
}
