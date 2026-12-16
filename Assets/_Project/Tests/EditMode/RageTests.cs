using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Gains;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Angry customers kick off: when, and at what.</summary>
    public class RageTests
    {
        SalesSettings m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_Settings = ScriptableObject.CreateInstance<SalesSettings>();
            m_Settings.AngryOutburstPerHour = 0.05f;
            m_Settings.RagingOutburstPerHour = 0.3f;
            m_Settings.RageHeat = 4f;
            m_Settings.RageVent = 40f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Settings);

        [Test]
        public void OnlyAngryPeopleKickOff_RagingOnesMoreOften()
        {
            Assert.AreEqual(0f, RageRules.OutburstChance(AngerLevel.Calm, 5, m_Settings));
            Assert.AreEqual(0f, RageRules.OutburstChance(AngerLevel.Grumpy, 5, m_Settings));
            Assert.AreEqual(0.05f, RageRules.OutburstChance(AngerLevel.Angry, 1, m_Settings), 1e-4f);
            Assert.AreEqual(0.3f, RageRules.OutburstChance(AngerLevel.Raging, 1, m_Settings), 1e-4f);
            Assert.Greater(RageRules.OutburstChance(AngerLevel.Raging, 3, m_Settings), RageRules.OutburstChance(AngerLevel.Raging, 1, m_Settings));
            Assert.AreEqual(0f, RageRules.OutburstChance(AngerLevel.Raging, 0, m_Settings));
        }

        [Test]
        public void TheyGoForWhateverIsClosest()
        {
            var from = Vector3.zero;
            var boards = new List<Vector3> { new Vector3(10f, 4f, 0f), new Vector3(50f, 0f, 0f) };
            var officers = new List<Vector3> { new Vector3(0f, 0f, 6f) };
            Assert.AreEqual(RageTarget.Officer, RageRules.PickTarget(from, boards, officers, 30f, out var index));
            Assert.AreEqual(0, index);
            officers[0] = new Vector3(0f, 0f, 20f);
            Assert.AreEqual(RageTarget.Billboard, RageRules.PickTarget(from, boards, officers, 30f, out index));
            Assert.AreEqual(0, index, "height doesn't count: billboards are up on poles");
            Assert.AreEqual(RageTarget.Nothing, RageRules.PickTarget(from, boards, officers, 5f, out index));
            Assert.AreEqual(-1, index);
        }

        [Test]
        public void HittingAnOfficerIsHotter_AndLettingItOutCalmsThemDown()
        {
            Assert.AreEqual(4f, RageRules.Heat(RageTarget.Billboard, m_Settings));
            Assert.AreEqual(8f, RageRules.Heat(RageTarget.Officer, m_Settings));
            Assert.AreEqual(40f, RageRules.Vented(80f, m_Settings));
            Assert.AreEqual(0f, RageRules.Vented(30f, m_Settings));
        }

        [Test]
        public void OnlyAggressiveGoodsMakePeopleAngry()
        {
            m_Settings.AngerPerDustDose = 5f;
            Assert.AreEqual(0f, RageRules.FromGoods(0f, 0, 3, m_Settings), "plain protein: nobody gets angry");
            Assert.AreEqual(24f, RageRules.FromGoods(8f, 0, 3, m_Settings), 1e-4f, "ancient creatine");
            Assert.AreEqual(20f, RageRules.FromGoods(0f, 2, 2, m_Settings), 1e-4f, "a scoop of Pump Dust in each");
            Assert.AreEqual(0f, RageRules.FromGoods(8f, 2, 0, m_Settings));
        }

        [Test]
        public void TheAdditivesAngerIsAveragedOverWhatWasSold()
        {
            var settings = ScriptableObject.CreateInstance<ProteinUnderground.Powder.BlendSettings>();
            settings.Additives = new[]
            {
                new ProteinUnderground.Powder.BlendAdditive { AngerPerUnit = 8f },
            };
            var slots = new[]
            {
                ProteinUnderground.Economy.ItemStack.Create(0, 1, 10, extra: 1),
                ProteinUnderground.Economy.ItemStack.Create(0, 1, 11),
            };
            var effect = ProteinUnderground.Powder.AdditiveRules.Taken(slots, 0, 2, 0, 0, settings);
            Assert.AreEqual(4f, effect.Anger, 1e-4f);
            Object.DestroyImmediate(settings);
        }
    }
}
