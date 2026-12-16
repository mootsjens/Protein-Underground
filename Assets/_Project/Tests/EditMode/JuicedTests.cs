using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Steroids take players and buyers past the normal muscle maximum; nothing else does.</summary>
    public class JuicedTests
    {
        MuscleSettings m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_Settings = ScriptableObject.CreateInstance<MuscleSettings>();
            m_Settings.MaxMuscle = 100f;
            m_Settings.JuicedExtraMuscle = 50f;
            m_Settings.JuicedDecayMultiplier = 3f;
            m_Settings.DecayPerGameHour = 0.5f;
            m_Settings.SuspicionMultiplier = 1.35f;
            m_Settings.SuspicionAtMaxMuscle = 2.5f;
            m_Settings.SuspicionAtJuicedLimit = 3.5f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Settings);

        [Test]
        public void FoodAndTrainingStopAtTheMax_SteroidsGoPastIt()
        {
            Assert.AreEqual(100f, MuscleRules.Gain(95f, 20f, m_Settings));
            Assert.AreEqual(112f, MuscleRules.Gain(100f, 12f, m_Settings, true));
            Assert.AreEqual(150f, MuscleRules.Gain(145f, 12f, m_Settings, true), "never past the juiced limit");
            Assert.AreEqual(130f, MuscleRules.Gain(130f, 8f, m_Settings), "training doesn't add to juice, nor take it away");
            Assert.AreEqual(150f, MuscleRules.Limit(m_Settings));
        }

        [Test]
        public void TheJuiceWearsOffFasterThanNormalMuscle()
        {
            // 1.5 an hour above the max: 30 juice is gone in 20 hours, then the normal 0.5 an hour.
            Assert.AreEqual(115f, MuscleRules.Decay(130f, 10, m_Settings), 1e-4f);
            Assert.AreEqual(100f, MuscleRules.Decay(130f, 20, m_Settings), 1e-4f);
            Assert.AreEqual(95f, MuscleRules.Decay(130f, 30, m_Settings), 1e-4f);
            Assert.AreEqual(55f, MuscleRules.Decay(60f, 10, m_Settings), 1e-4f, "below the max nothing changes");
        }

        [Test]
        public void OvergrowthRunsFromTheMaxToTheLimit()
        {
            Assert.AreEqual(0f, MuscleRules.Overgrowth(80f, m_Settings));
            Assert.AreEqual(0f, MuscleRules.Overgrowth(100f, m_Settings));
            Assert.AreEqual(0.5f, MuscleRules.Overgrowth(125f, m_Settings), 1e-4f);
            Assert.AreEqual(1f, MuscleRules.Overgrowth(150f, m_Settings));
            Assert.IsTrue(MuscleRules.IsJuiced(101f, m_Settings));
            Assert.IsFalse(MuscleRules.IsJuiced(100f, m_Settings));
            Assert.AreEqual(1f, MuscleRules.Physique(140f, m_Settings), "the normal physique tops out; overgrowth is on top");
        }

        [Test]
        public void JuicedPlayersAreNoticedEvenSooner()
        {
            Assert.AreEqual(2.5f, MuscleRules.SuspicionMultiplier(100f, MuscleStage.Toned, m_Settings), 1e-4f);
            Assert.AreEqual(3f, MuscleRules.SuspicionMultiplier(125f, MuscleStage.Toned, m_Settings), 1e-4f);
            Assert.AreEqual(3.5f, MuscleRules.SuspicionMultiplier(150f, MuscleStage.Toned, m_Settings), 1e-4f);
        }

        [Test]
        public void FIsKeptForFoodUntilYouAreMaxedOut()
        {
            const double now = 0;
            var slots = new[]
            {
                ItemStack.Create(0, 2, 5), // steroids, spoil sooner
                ItemStack.Create(1, 2, 9), // whey
            };
            var contraband = new[] { true, true };
            var juice = new[] { true, false };
            Assert.AreEqual(1, MuscleRules.PickConsumable(slots, now, contraband, juice, false), "below the max: the food first");
            Assert.AreEqual(0, MuscleRules.PickConsumable(slots, now, contraband, juice, true), "at the max: the dose");
            slots[1] = ItemStack.Empty;
            Assert.AreEqual(0, MuscleRules.PickConsumable(slots, now, contraband, juice, false), "only a dose left: take it");
        }

        static readonly BuyerGrowthRates k_Rates = new BuyerGrowthRates(1000f, 1000f, 0f);

        [Test]
        public void BuyersGoPastTheMaxOnlyOnSteroids()
        {
            var buyer = new BuyerGrowth { Buyer = 0 };
            buyer.Purchase(0, new BuyerDose(140f, 1000f, 0f), k_Rates);
            Assert.AreEqual(BuyerGrowth.Max, buyer.At(1, k_Rates), "protein stops at the max");
            buyer.Purchase(1, new BuyerDose(30f, 1000f, 0f, true), k_Rates);
            Assert.AreEqual(130f, buyer.At(2, k_Rates), 1e-3f);
            buyer.Purchase(2, new BuyerDose(14f, 1000f, 0f), k_Rates);
            Assert.AreEqual(130f, buyer.At(3, k_Rates), 1e-3f, "protein on top keeps the juice, adds nothing");
            buyer.Purchase(3, new BuyerDose(60f, 1000f, 0f, true), k_Rates);
            Assert.AreEqual(BuyerGrowth.Limit, buyer.At(4, k_Rates), "never past the limit");
            Assert.AreEqual(1f, BuyerGrowth.Overgrowth(buyer.At(4, k_Rates)));
            Assert.AreEqual(0f, BuyerGrowth.Overgrowth(90f));
        }
    }
}
