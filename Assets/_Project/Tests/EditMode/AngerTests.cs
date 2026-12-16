using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>The hidden anger meter: steroids fill it, time drains it.</summary>
    public class AngerTests
    {
        const double Hour = 1.0 / 24.0;

        [Test]
        public void AngerDrainsOverGameTime()
        {
            Assert.AreEqual(30f, AngerRules.At(30f, 0, 0, 1f), 1e-4f);
            Assert.AreEqual(20f, AngerRules.At(30f, 0, 10 * Hour, 1f), 1e-4f);
            Assert.AreEqual(0f, AngerRules.At(30f, 0, 100 * Hour, 1f));
            Assert.AreEqual(30f, AngerRules.At(30f, 5, 1, 1f), 1e-4f, "a clock behind the moment changes nothing");
        }

        [Test]
        public void DosesStackUpToTheTop()
        {
            var after = AngerRules.Add(30f, 0, 10 * Hour, 1f, 30f);
            Assert.AreEqual(50f, after, 1e-4f, "20 left plus 30");
            Assert.AreEqual(AngerRules.Max, AngerRules.Add(90f, 0, 0, 1f, 30f));
            Assert.AreEqual(20f, AngerRules.Add(20f, 0, 0, 1f, -5f), 1e-4f, "nothing calms you down by adding");
        }

        [Test]
        public void OnlyProductsWithAngerCount()
        {
            var steroids = ScriptableObject.CreateInstance<ProductDefinition>();
            steroids.AngerPerUnit = 30f;
            var whey = ScriptableObject.CreateInstance<ProductDefinition>();
            Assert.AreEqual(60f, AngerRules.For(steroids, 2), 1e-4f);
            Assert.AreEqual(0f, AngerRules.For(whey, 5));
            Assert.AreEqual(0f, AngerRules.For(null, 5));
            Object.DestroyImmediate(steroids);
            Object.DestroyImmediate(whey);
        }

        [Test]
        public void LevelsFollowTheThresholds()
        {
            var t = AngerRules.DefaultThresholds;
            Assert.AreEqual(AngerLevel.Calm, AngerRules.LevelFor(24f, t));
            Assert.AreEqual(AngerLevel.Grumpy, AngerRules.LevelFor(25f, t));
            Assert.AreEqual(AngerLevel.Angry, AngerRules.LevelFor(60f, t));
            Assert.AreEqual(AngerLevel.Raging, AngerRules.LevelFor(100f, t));
            Assert.AreEqual(AngerLevel.Calm, AngerRules.LevelFor(100f, null));
        }

        [Test]
        public void BuyersKeepTheirOwnMeter()
        {
            var rates = new BuyerGrowthRates(2f, angerFadePerHour: 1f);
            var buyer = new BuyerGrowth { Buyer = 3 };
            Assert.AreEqual(0f, buyer.AngerAt(0, rates));
            buyer.AddAnger(0, 30f, rates);
            buyer.AddAnger(5 * Hour, 30f, rates);
            Assert.AreEqual(55f, buyer.AngerAt(5 * Hour, rates), 1e-3f);
            Assert.AreEqual(45f, buyer.AngerAt(15 * Hour, rates), 1e-3f);
            Assert.AreEqual(0f, buyer.AngerAt(100 * Hour, rates));
        }

        static MuscleSettings Settings()
        {
            var s = ScriptableObject.CreateInstance<MuscleSettings>();
            s.DelicateWorkAnger = 50f;
            s.DealAnger = 60f;
            s.ShakeAnger = 75f;
            s.ShakeSuspicionMultiplier = 1.75f;
            return s;
        }

        [Test]
        public void Over50_NoDelicateWork()
        {
            var s = Settings();
            Assert.IsTrue(AngerRules.CanDoDelicateWork(50f, false, s));
            Assert.IsFalse(AngerRules.CanDoDelicateWork(51f, false, s));
            Assert.IsFalse(AngerRules.CanDoDelicateWork(0f, true, s), "never while out of control");
            Object.DestroyImmediate(s);
        }

        [Test]
        public void Over60_OnlyDealWithSomeoneJustAsAngry()
        {
            var s = Settings();
            Assert.IsTrue(AngerRules.CanDeal(60f, 0f, false, s));
            Assert.IsFalse(AngerRules.CanDeal(61f, 10f, false, s));
            Assert.IsFalse(AngerRules.CanDeal(80f, 60f, false, s));
            Assert.IsTrue(AngerRules.CanDeal(80f, 61f, false, s), "two angry people get on fine");
            Assert.IsFalse(AngerRules.CanDeal(100f, 100f, true, s), "nobody while out of control");
            Object.DestroyImmediate(s);
        }

        [Test]
        public void Over75_ShakingAndNoticed_At100_LoseControl()
        {
            var s = Settings();
            Assert.IsFalse(AngerRules.IsShaking(75f, s));
            Assert.IsTrue(AngerRules.IsShaking(76f, s));
            Assert.AreEqual(1f, AngerRules.SuspicionMultiplier(70f, s));
            Assert.AreEqual(1.75f, AngerRules.SuspicionMultiplier(90f, s), 1e-4f);
            Assert.AreEqual(0f, AngerRules.ShakeDegrees(70f, false, s));
            Assert.Greater(AngerRules.ShakeDegrees(99f, false, s), AngerRules.ShakeDegrees(80f, false, s));
            Assert.Greater(AngerRules.ShakeDegrees(10f, true, s), AngerRules.ShakeDegrees(99f, false, s));
            Assert.IsFalse(AngerRules.LosesControl(99f));
            Assert.IsTrue(AngerRules.LosesControl(100f));
            Object.DestroyImmediate(s);
        }
    }
}
