using NUnit.Framework;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class DayNightLightingTests
    {
        [Test]
        public void SkyAndShadowsWrapAtMidnight()
        {
            Vector3 Moon(float hour) => DayNightLighting.Orbit(hour, 20, 6, 38, 140) * Vector3.back;
            Assert.Less(Vector3.Distance(Moon(23.999f), Moon(0)), .001f);
            Assert.That(Moon(1).y, Is.EqualTo(Mathf.Sin(38 * Mathf.Deg2Rad)).Within(.001f));
            Assert.Less(Moon(13).y, 0);
            Assert.Greater((DayNightLighting.Orbit(13, 6, 20, 62, -40) * Vector3.back).y, .85f);
        }

        [Test]
        public void LateRoomsStayLitWhileOtherHouseholdsSleep()
        {
            Assert.AreEqual(1, DayNightLighting.WindowLevel(19,.1f));
            Assert.AreEqual(0, DayNightLighting.WindowLevel(19,.8f));
            Assert.AreEqual(1, DayNightLighting.WindowLevel(1,.1f));
            Assert.AreEqual(0, DayNightLighting.WindowLevel(1,.6f));
            for (int i = 0; i < 100; i++)
            {
                float seed = i * .01f;
                Assert.AreEqual(0, DayNightLighting.WindowLevel(13, seed));
                Assert.AreEqual(1, DayNightLighting.WindowLevel(21, seed));
                Assert.AreEqual(DayNightLighting.WindowLevel(0, seed), DayNightLighting.WindowLevel(24, seed));
            }
        }

        [TestCase(6.49f, true)]
        [TestCase(6.5f, false)]
        [TestCase(19.49f, false)]
        [TestCase(19.5f, true)]
        [TestCase(0f, true)]
        public void LampsKeepTheirSchedule(float hour, bool lit) =>
            Assert.AreEqual(lit, DayNightLighting.LampsLit(hour, 19.5f, 6.5f));
    }
}
