using NUnit.Framework;
using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Hot players are noticed from further away; big players get taken in sooner.</summary>
    public class SightTests
    {
        HeatSettings m_Heat;
        MuscleSettings m_Muscle;

        [SetUp]
        public void SetUp()
        {
            m_Heat = ScriptableObject.CreateInstance<HeatSettings>();
            m_Heat.VisionRange = 14f;
            m_Heat.HeatVisionBonus = 1f;
            m_Muscle = ScriptableObject.CreateInstance<MuscleSettings>();
            m_Muscle.MaxMuscle = 100f;
            m_Muscle.SuspicionMultiplier = 1.35f;
            m_Muscle.SuspicionAtMaxMuscle = 2.5f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Heat);
            Object.DestroyImmediate(m_Muscle);
        }

        [Test]
        public void TheHotterYouAre_TheFurtherTheySeeYou()
        {
            Assert.That(HeatRules.VisionRangeFor(0f, m_Heat), Is.EqualTo(14f).Within(1e-4));
            Assert.That(HeatRules.VisionRangeFor(50f, m_Heat), Is.EqualTo(21f).Within(1e-4));
            Assert.That(HeatRules.VisionRangeFor(100f, m_Heat), Is.EqualTo(28f).Within(1e-4));
            Assert.That(HeatRules.VisionRangeFor(500f, m_Heat), Is.EqualTo(28f).Within(1e-4), "heat is capped at 100");
        }

        [Test]
        public void TheBiggerYouAre_TheSoonerTheyComeForYou()
        {
            Assert.That(MuscleRules.SuspicionMultiplier(0f, MuscleStage.Noodle, m_Muscle), Is.EqualTo(1f).Within(1e-4));
            Assert.That(MuscleRules.SuspicionMultiplier(50f, MuscleStage.Noodle, m_Muscle), Is.EqualTo(1.75f).Within(1e-4));
            Assert.That(MuscleRules.SuspicionMultiplier(100f, MuscleStage.Toned, m_Muscle), Is.EqualTo(2.5f).Within(1e-4));
            Assert.That(MuscleRules.SuspicionMultiplier(10f, MuscleStage.Toned, m_Muscle), Is.EqualTo(1.35f).Within(1e-4), "Toned never less than before");
        }
    }
}
