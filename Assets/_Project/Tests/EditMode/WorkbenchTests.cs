using NUnit.Framework;
using ProteinUnderground.Law;
using Surface = ProteinUnderground.Law.PackingRules.Surface;

namespace ProteinUnderground.Tests
{
    public class WorkbenchTests
    {
        [Test]
        public void UpgradeOnlyAffectsRonsBench()
        {
            Assert.That(PackingRules.SurfaceFor(1, false), Is.EqualTo(Surface.Rickety));
            Assert.That(PackingRules.SurfaceFor(1, true), Is.EqualTo(Surface.Reinforced));
            foreach (int id in new[] { -1, 0, 2, 4, 7 })
                Assert.That(PackingRules.SurfaceFor(id, true), Is.EqualTo(Surface.Standard));
        }

        [Test]
        public void PressingIncreasesSwayButTargetsStayWithinReach()
        {
            float min = 0, max = 0;
            for (int i = 0; i < 600; i++)
            {
                float t = i / 60f;
                var full = PackingRules.BenchDrift(Surface.Rickety, t, 1f);
                var idle = PackingRules.BenchDrift(Surface.Rickety, t, 0f);
                Assert.That(idle.x, Is.EqualTo(full.x * .45f).Within(.00001f));
                Assert.That(full.x, Is.InRange(-.0161f, .0161f));
                Assert.That(full.y, Is.InRange(-.0061f, .0061f));
                if (full.x < min) min = full.x;
                if (full.x > max) max = full.x;
            }
            Assert.That(min, Is.LessThan(-.01f));
            Assert.That(max, Is.GreaterThan(.01f));
        }

        [Test]
        public void StableTablesHaveZeroSway()
        {
            foreach (var surface in new[] { Surface.Standard, Surface.Reinforced })
                Assert.That(PackingRules.BenchDrift(surface, .23f, 1f).sqrMagnitude, Is.Zero);
        }

        [Test]
        public void PracticeStillHelpsOnBothBenches()
        {
            foreach (var surface in new[] { Surface.Rickety, Surface.Reinforced })
                Assert.That(PackingRules.Precision(surface, 1.2f), Is.GreaterThan(PackingRules.Precision(surface, 1f)));
            Assert.That(PackingRules.Precision(Surface.Standard, 1.2f), Is.EqualTo(1.2f));
            Assert.That(PackingRules.Precision(Surface.Reinforced, 1f),
                Is.GreaterThan(1.5f * PackingRules.Precision(Surface.Rickety, 1f)));
        }

        [Test]
        public void ReinforcementSlowsStampAndLabelTiming()
        {
            Assert.That(PackingRules.AlignmentTime(Surface.Rickety, 1f), Is.GreaterThan(1f));
            Assert.That(PackingRules.AlignmentTime(Surface.Standard, 1f), Is.EqualTo(1f));
            Assert.That(PackingRules.AlignmentTime(Surface.Reinforced, 1f), Is.LessThan(1f));
        }

        [Test]
        public void TofuCanBeFullyScoopedEvenAtMinimumTearSetting()
        {
            Assert.That(PackingRules.TearLimit(1.05f, PackingRules.Precision(Surface.Rickety, 1f)),
                Is.InRange(1.01f, 1.049f));
        }
    }
}
