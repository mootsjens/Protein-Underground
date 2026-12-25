using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Regime;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Police dogs: when they are out, what they smell, and that packaging doesn't help.</summary>
    public class DogTests
    {
        HeatSettings m_Settings;

        [SetUp]
        public void SetUp() => m_Settings = ScriptableObject.CreateInstance<HeatSettings>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Settings);

        [Test]
        public void NoHeat_NoDogs()
        {
            Assert.AreEqual(0, DogRules.ForHeat(0f, 0f, 0, m_Settings));
            Assert.AreEqual(0, DogRules.ForHeat(m_Settings.DogDistrictHeat - 1f, m_Settings.DogPlayerHeat - 1f, 0, m_Settings));
        }

        [Test]
        public void EitherKindOfHeat_BringsTheDogsOut()
        {
            Assert.AreEqual(1, DogRules.ForHeat(m_Settings.DogDistrictHeat, 0f, 0, m_Settings));
            Assert.AreEqual(1, DogRules.ForHeat(0f, m_Settings.DogPlayerHeat, 0, m_Settings));
            Assert.AreEqual(2, DogRules.ForHeat(0f, 100f, 0, m_Settings));
        }

        [Test]
        public void DogsStayUntilTheHeatHasReallyDropped()
        {
            var level = m_Settings.DogPlayerHeat;
            Assert.AreEqual(1, DogRules.ForHeat(0f, level - 1f, 1, m_Settings), "just below: it stays");
            Assert.AreEqual(0, DogRules.ForHeat(0f, level - 1f, 0, m_Settings), "just below: none comes");
            Assert.AreEqual(0, DogRules.ForHeat(0f, level - m_Settings.DogHeatMargin - 1f, 1, m_Settings));
        }

        [Test]
        public void DecreesAddDogs_UpToTheKennelsLimit()
        {
            Assert.AreEqual(2, DogRules.Total(0, 2));
            Assert.AreEqual(DogRules.MaxDogs, DogRules.Total(2, 5));
        }

        [Test]
        public void OnlyBannedGoodsWithinRangeSmell()
        {
            var range = m_Settings.SmellRange;
            Assert.AreEqual(0f, DogRules.Smell(0, 1f, range));
            Assert.AreEqual(0f, DogRules.Smell(5, range + 0.1f, range));
            Assert.Greater(DogRules.Smell(5, 1f, range), DogRules.Smell(5, 6f, range), "closer");
            Assert.Greater(DogRules.Smell(12, 3f, range), DogRules.Smell(1, 3f, range), "more of it");
        }

        [Test]
        public void ScentBuildsUpAndFades()
        {
            var smell = DogRules.Smell(6, 1f, m_Settings.SmellRange);
            var scent = DogRules.StepScent(0f, smell, 0.5f, m_Settings);
            Assert.That(scent, Is.GreaterThan(DogRules.Noticed).And.LessThan(1f), "there is time to walk away");
            Assert.AreEqual(1f, DogRules.StepScent(0f, smell, 10f, m_Settings));
            Assert.Less(DogRules.StepScent(scent, 0f, 0.5f, m_Settings), scent);
            Assert.AreEqual(0f, DogRules.StepScent(scent, 0f, 20f, m_Settings));
        }

        [Test]
        public void CompostAndPondWaterHideTheSmell_AYogaMatDoesNot()
        {
            Assert.IsTrue(DogRules.Masks(HideKind.Bin));
            Assert.IsTrue(DogRules.Masks(HideKind.Pond));
            Assert.IsFalse(DogRules.Masks(HideKind.Yoga));
            Assert.IsFalse(DogRules.Masks(HideKind.None));
        }

        [Test]
        public void ADogSearch_FindsEvenPerfectlyPackedGoods()
        {
            var slots = new[] { ItemStack.Create(0, 4, 100, 1, 100), ItemStack.Create(1, 2, 100) };
            var contraband = new[] { true, false };
            Assert.AreEqual(4, SearchRules.ContrabandUnits(slots, contraband), "the tofu box still smells");
            var outcome = SearchRules.Search(slots, new[] { 1f }, () => 1f, contraband, m_Settings);
            Assert.IsTrue(outcome.Caught);
            Assert.AreEqual(4, outcome.UnitsFound);
            Assert.IsFalse(slots[1].IsEmpty, "real groceries are left alone");
        }

        [Test]
        public void EveryDogHasAName()
        {
            var names = new HashSet<string>();
            for (var i = 0; i < DogRules.MaxDogs; i++)
                names.Add(DogRules.Name(i));
            Assert.AreEqual(DogRules.MaxDogs, names.Count);
        }

        [Test]
        public void TheShippedDecrees_SendOutDogsAndSaySo()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RegimeSettings>("Assets/_Project/Data/Regime/RegimeSettings.asset");
            foreach (var (id, dogs) in new[] { ("sniffer_dogs", 2), ("powder_registry", 1) })
            {
                var decree = settings.Decrees.Find(d => d && d.Id == id);
                Assert.IsNotNull(decree, id);
                Assert.AreEqual(dogs, new RegimeModifiers(new[] { decree }).PoliceDogs, id);
                StringAssert.Contains("sniffer dog", string.Join("\n", RegimeModifiers.Describe(decree, 22f)));
            }
            Assert.AreEqual(0, RegimeModifiers.None.PoliceDogs);
        }

        [Test]
        public void BarksAndSniffsAreCleanSounds()
        {
            foreach (var sound in new[] { MotionSound.Bark, MotionSound.Sniff })
                for (var take = 0; take < 3; take++)
                {
                    var peak = 0f;
                    foreach (var v in MotionSynth.Bake(sound, take))
                    {
                        Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), $"{sound} {take}");
                        peak = Mathf.Max(peak, Mathf.Abs(v));
                    }
                    Assert.That(peak, Is.InRange(0.3f, 0.7f), $"{sound} {take}");
                }
        }
    }
}
