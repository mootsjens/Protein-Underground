using NUnit.Framework;
using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Crew posters over the regime's billboards.</summary>
    public class PosterTests
    {
        RegimeSettings m_S;

        [SetUp]
        public void SetUp()
        {
            m_S = ScriptableObject.CreateInstance<RegimeSettings>();
            m_S.PosterCost = 10;
            m_S.PosterLoyaltyDrop = 0.12f;
            m_S.PosterLoyaltyFloor = 0.4f;
            m_S.PosterHeatPerHour = 0.4f;
            m_S.PaintMinHours = 10f;
            m_S.PaintMaxHours = 30f;
            m_S.PaintHeatHaste = 0.5f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_S);

        [Test]
        public void TheMask_KeepsABitPerBillboard()
        {
            var mask = PosterRules.With(0, 2, true);
            mask = PosterRules.With(mask, 0, true);
            Assert.That(PosterRules.IsCrew(mask, 2), Is.True);
            Assert.That(PosterRules.IsCrew(mask, 1), Is.False);
            Assert.That(PosterRules.Count(mask), Is.EqualTo(2));
            Assert.That(PosterRules.Count(PosterRules.With(mask, 2, false)), Is.EqualTo(1));
            Assert.That(PosterRules.With(mask, 40, true), Is.EqualTo(mask), "out of range does nothing");
        }

        [Test]
        public void Posters_MakeTheStreetLessLoyal_DownToAFloor()
        {
            Assert.That(PosterRules.LoyaltyFactor(0, m_S), Is.EqualTo(1f).Within(1e-4));
            Assert.That(PosterRules.LoyaltyFactor(2, m_S), Is.EqualTo(0.76f).Within(1e-4));
            Assert.That(PosterRules.LoyaltyFactor(10, m_S), Is.EqualTo(0.4f).Within(1e-4));
        }

        [Test]
        public void Posters_WarmTheDistrict()
        {
            Assert.That(PosterRules.HeatPerHour(3, m_S), Is.EqualTo(1.2f).Within(1e-4));
            Assert.That(PosterRules.HeatPerHour(0, m_S), Is.Zero);
        }

        [Test]
        public void ThePainters_ComeSoonerWhenTheDistrictIsHot()
        {
            Assert.That(PosterRules.PaintHours(0f, 0f, m_S), Is.EqualTo(10f).Within(1e-4));
            Assert.That(PosterRules.PaintHours(1f, 0f, m_S), Is.EqualTo(30f).Within(1e-4));
            Assert.That(PosterRules.PaintHours(1f, 100f, m_S), Is.EqualTo(15f).Within(1e-4));
        }

        [Test]
        public void Pasting_NeedsAFreeBillboardWithinReachAndTheMoney()
        {
            Assert.That(PosterRules.CanPaste(0, 1, 4, 2f, 4.5f, 50, m_S), Is.EqualTo(PasteResult.Ok));
            Assert.That(PosterRules.CanPaste(0, 4, 4, 2f, 4.5f, 50, m_S), Is.EqualTo(PasteResult.NoSuchBillboard));
            Assert.That(PosterRules.CanPaste(PosterRules.With(0, 1, true), 1, 4, 2f, 4.5f, 50, m_S), Is.EqualTo(PasteResult.AlreadyOurs));
            Assert.That(PosterRules.CanPaste(0, 1, 4, 6f, 4.5f, 50, m_S), Is.EqualTo(PasteResult.TooFar));
            Assert.That(PosterRules.CanPaste(0, 1, 4, 2f, 4.5f, 9, m_S), Is.EqualTo(PasteResult.NotEnoughMoney));
        }

        [Test]
        public void EachBillboard_HasItsOwnSlogan_AndThePaintersNameIt()
        {
            Assert.That(PosterRules.CrewSlogan(0, m_S), Is.Not.EqualTo(PosterRules.CrewSlogan(1, m_S)));
            Assert.That(PosterRules.PaintedOverText(0, "the MEAT IS DEFEAT! billboard", m_S), Does.Contain("the MEAT IS DEFEAT! billboard"));
        }
    }
}
