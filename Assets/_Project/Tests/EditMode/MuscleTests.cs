using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class MuscleTests
    {
        EconomyTestData m_Data;
        MuscleSettings m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Settings = ScriptableObject.CreateInstance<MuscleSettings>();
            m_Settings.ConsumeGains = new List<ConsumeGain>
            {
                new ConsumeGain { Product = m_Data.Eggs, Gain = 1.5f, Verb = "eat 1 egg" },
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Settings);
            m_Data.Dispose();
        }

        // --- Gain and decay ---

        [TestCase(Exercise.BenchPress)]
        [TestCase(Exercise.DumbbellCurl)]
        public void YardTiming_TracksEachTurnaround(Exercise exercise)
        {
            float half = YardGym.HalfWindow(3, .65f);
            for (int rep = 0; rep < YardGym.Reps; rep++)
            {
                float target = YardGym.RepTarget(exercise, rep, .345);
                Assert.AreEqual(target, YardGym.RepTarget(exercise, rep, .345));
                Assert.AreNotEqual(target, YardGym.RepTarget(exercise, rep + 1, .345));
                float centre = rep + target;
                Assert.IsTrue(YardGym.OnTarget(centre, target, half));
                Assert.IsTrue(YardGym.OnTarget(centre - half, target, half));
                Assert.IsTrue(YardGym.OnTarget(centre + half, target, half));
                Assert.IsFalse(YardGym.OnTarget(centre - half - .001f, target, half));
                Assert.IsFalse(YardGym.OnTarget(centre + half + .001f, target, half));
            }
        }

        [TestCase(0, 0f)]
        [TestCase(1, .15f)]
        [TestCase(2, .40f)]
        [TestCase(3, .65f)]
        public void YardWeights_StrengthUnlocksAndWidensWindow(int load, float threshold)
        {
            Assert.IsFalse(YardGym.CanLift(load, threshold - .001f));
            Assert.IsTrue(YardGym.CanLift(load, threshold));
            var half = YardGym.HalfWindow(load, threshold);
            var mastered = YardGym.HalfWindow(load, 1f);
            Assert.Greater(mastered, half);
            float tap = .5f + (half + mastered) / 2;
            Assert.IsFalse(YardGym.OnTarget(tap, .5f, half));
            Assert.IsTrue(YardGym.OnTarget(tap, .5f, mastered));
        }

        [Test]
        public void YardWeights_TighterWindowsPayMore()
        {
            Assert.IsFalse(YardGym.ValidLoad(-1));
            Assert.IsFalse(YardGym.ValidLoad(YardGym.LoadCount));
            Assert.AreEqual(0f, YardGym.GainPerRep(8, 99));
            Assert.AreEqual(.8f, YardGym.GainPerRep(8, YardGym.Standard));
            for (int load = 1; load < YardGym.LoadCount; load++)
            {
                Assert.Greater(YardGym.GainPerRep(8, load), YardGym.GainPerRep(8, load - 1));
                Assert.Less(YardGym.HalfWindow(load, 1), YardGym.HalfWindow(load - 1, 1));
            }
            Assert.Less(YardGym.HalfWindow(3, 1), .05f);
        }

        [Test]
        public void YardFatigue_StacksAcrossSetsAndRecoversOverTime()
        {
            float light = YardGym.FatigueAfter(0, 0, 10);
            float heavy = YardGym.FatigueAfter(0, 3, 10);
            Assert.AreEqual(.4f, light, .0001f);
            Assert.AreEqual(.7f, heavy, .0001f);
            Assert.AreEqual(1f, YardGym.FatigueAfter(heavy, 0, 10));
            Assert.AreEqual(.5f, YardGym.RecoveredFatigue(heavy, 6), .0001f);
            Assert.AreEqual(0f, YardGym.RecoveredFatigue(heavy, 22));
            float fresh = YardGym.HalfWindow(3, .65f);
            Assert.IsTrue(YardGym.OnTarget(.512f, .5f, fresh));
            Assert.IsFalse(YardGym.OnTarget(.512f, .5f, YardGym.TiredWindow(fresh, heavy)));
            Assert.AreEqual(fresh * .45f, YardGym.TiredWindow(fresh, 1), .000001f);
            Assert.AreEqual(fresh / 4, YardGym.TimingWindow(fresh, 1), .000001f);
        }

        [TestCase(.325f)]
        [TestCase(.5f)]
        [TestCase(.675f)]
        public void YardFatigue_MarkerAndScoringAgreeAcrossTrack(float target)
        {
            const float fresh = .085f;
            foreach (float fatigue in new[] { 0f, .25f, .5f, .75f, 1f })
            {
                float half = YardGym.TimingWindow(fresh, fatigue);
                float zone = YardGym.TiredWindow(fresh, fatigue);
                Assert.AreEqual(target, YardGym.MarkerPhase(target, target, fatigue));
                Assert.AreEqual(target + zone, YardGym.MarkerPhase(target + half, target, fatigue), .000001f);
                Assert.AreEqual(target - zone, YardGym.MarkerPhase(target - half, target, fatigue), .000001f);
                float previous = -1;
                for (int i = 0; i <= 1000; i++)
                {
                    float phase = i / 1000f;
                    float marker = YardGym.MarkerPhase(phase, target, fatigue);
                    Assert.Greater(marker, previous);
                    Assert.AreEqual(YardGym.OnTarget(phase, target, half), YardGym.OnTarget(marker, target, zone));
                    previous = marker;
                }
            }
        }

        [Test]
        public void YardTiming_OnePressPerRepWithLimitedNetworkDelay()
        {
            Assert.IsTrue(YardGym.CanAttempt(.57f, .57f, -1f));
            Assert.IsFalse(YardGym.CanAttempt(.57f, .57f, .15f));
            Assert.IsTrue(YardGym.CanAttempt(1.51f, 1.43f, .15f));
            Assert.IsFalse(YardGym.CanAttempt(1.7f, 1.43f, .15f));
            Assert.IsFalse(YardGym.CanAttempt(1.1f, 1.43f, .15f));
            Assert.IsFalse(YardGym.CanAttempt(10, 10, 9.43f));
        }

        [Test]
        public void Training_AFullSetGivesGainPerSet()
        {
            Assert.AreEqual(m_Settings.GainPerSet, MuscleRules.TrainingGain(m_Settings.SetGameMinutes, m_Settings), 1e-4f);
            Assert.AreEqual(m_Settings.GainPerSet / 2f, MuscleRules.TrainingGain(m_Settings.SetGameMinutes / 2f, m_Settings), 1e-4f);
            Assert.AreEqual(0f, MuscleRules.TrainingGain(-5, m_Settings));
        }

        [Test]
        public void Gain_ClampsAtMax_AndIgnoresNegatives()
        {
            Assert.AreEqual(m_Settings.MaxMuscle, MuscleRules.Gain(98f, 10f, m_Settings));
            Assert.AreEqual(20f, MuscleRules.Gain(20f, -5f, m_Settings));
        }

        [Test]
        public void Decay_IsSlow_AndStopsAtZero()
        {
            Assert.AreEqual(60f - 24f * m_Settings.DecayPerGameHour, MuscleRules.Decay(60f, 24, m_Settings), 1e-4f);
            Assert.AreEqual(0f, MuscleRules.Decay(1f, 1000, m_Settings));
            Assert.Less(24f * m_Settings.DecayPerGameHour, m_Settings.GainPerSet * 2f, "A day off costs less than two sets.");
        }

        [Test]
        public void Consume_UsesTheProductGain_OrTheDefault()
        {
            Assert.AreEqual(1.5f, MuscleRules.ConsumeGain(m_Data.Eggs, m_Settings), 1e-4f);
            Assert.AreEqual(m_Settings.DefaultConsumeGain, MuscleRules.ConsumeGain(m_Data.Milk, m_Settings), 1e-4f);
        }

        [Test]
        public void TonedFromTraining_TakesSeveralSets()
        {
            var muscle = 0f;
            var sets = 0;
            var stage = MuscleStage.Noodle;
            while (stage == MuscleStage.Noodle && sets < 100)
            {
                muscle = MuscleRules.Gain(muscle, MuscleRules.TrainingGain(m_Settings.SetGameMinutes, m_Settings), m_Settings);
                stage = MuscleRules.StageFor(stage, muscle, m_Settings);
                sets++;
            }
            Assert.AreEqual(MuscleStage.Toned, stage);
            Assert.AreEqual(7, sets, "50 muscle at 8 a set.");
        }

        // --- Thresholds ---

        [Test]
        public void Stage_HasHysteresis()
        {
            Assert.AreEqual(MuscleStage.Noodle, MuscleRules.StageFor(MuscleStage.Noodle, 49.9f, m_Settings));
            Assert.AreEqual(MuscleStage.Toned, MuscleRules.StageFor(MuscleStage.Noodle, 50f, m_Settings));
            Assert.AreEqual(MuscleStage.Toned, MuscleRules.StageFor(MuscleStage.Toned, 45f, m_Settings), "Toned holds a little below the threshold.");
            Assert.AreEqual(MuscleStage.Noodle, MuscleRules.StageFor(MuscleStage.Toned, 43.9f, m_Settings));
        }

        [Test]
        public void Toned_GivesSlotsAndSprint_ButDrawsSuspicion()
        {
            Assert.AreEqual(6, MuscleRules.BackpackSlots(MuscleStage.Noodle, 6, m_Settings));
            Assert.AreEqual(8, MuscleRules.BackpackSlots(MuscleStage.Toned, 6, m_Settings));
            Assert.AreEqual(1f, MuscleRules.SprintMultiplier(MuscleStage.Noodle, m_Settings));
            Assert.Greater(MuscleRules.SprintMultiplier(MuscleStage.Toned, m_Settings), 1f);
            Assert.AreEqual(1f, MuscleRules.SuspicionMultiplier(MuscleStage.Noodle, m_Settings));
            Assert.Greater(MuscleRules.SuspicionMultiplier(MuscleStage.Toned, m_Settings), 1f);
        }

        [Test]
        public void Physique_FollowsMuscleAcrossBothStagesAndClampsAtTheConfiguredMaximum()
        {
            m_Settings.MaxMuscle = 120;
            Assert.AreEqual(0f, MuscleRules.Physique(-1, m_Settings));
            Assert.AreEqual(.25f, MuscleRules.Physique(30, m_Settings));
            Assert.AreEqual(.75f, MuscleRules.Physique(90, m_Settings));
            Assert.AreEqual(1f, MuscleRules.Physique(120, m_Settings));
            Assert.AreEqual(1f, MuscleRules.Physique(140, m_Settings));
        }

        [Test]
        public void Toned_CustomersHaggleLess()
        {
            Assert.AreEqual(0, MuscleRules.DealBonus(40, MuscleStage.Noodle, m_Settings));
            Assert.AreEqual(4, MuscleRules.DealBonus(40, MuscleStage.Toned, m_Settings));
        }

        // --- Eating your own product ---

        [Test]
        public void PickConsumable_TheFreshStackThatSpoilsFirst()
        {
            var slots = new[]
            {
                ItemStack.Create(EconomyTestData.MilkIndex, 2, 3.0),
                ItemStack.Create(EconomyTestData.EggsIndex, 1, 0.5), // spoiled at now = 1
                ItemStack.Create(EconomyTestData.EggsIndex, 3, 2.0, 1), // disguised still counts
                ItemStack.Empty,
            };
            Assert.AreEqual(2, MuscleRules.PickConsumable(slots, 1.0));
            Assert.AreEqual(-1, MuscleRules.PickConsumable(new[] { ItemStack.Empty, slots[1] }, 1.0));
        }

        [Test]
        public void PickConsumable_NeverEatsEmptyWrappers()
        {
            const int tofuBoxes = 2;
            var contraband = new[] { true, true, false };
            var slots = new[]
            {
                ItemStack.Create(tofuBoxes, 10, 1.5), // spoils "first", but it is cardboard
                ItemStack.Create(EconomyTestData.EggsIndex, 1, 3.0),
            };
            Assert.AreEqual(1, MuscleRules.PickConsumable(slots, 1.0, contraband));
            Assert.AreEqual(-1, MuscleRules.PickConsumable(new[] { slots[0] }, 1.0, contraband));
        }

        [Test]
        public void TakeOne_RemovesOneUnit()
        {
            var slots = new[] { ItemStack.Create(EconomyTestData.EggsIndex, 2, 3.0) };
            Assert.AreEqual(EconomyTestData.EggsIndex, MuscleRules.TakeOne(slots, 0));
            Assert.AreEqual(1, slots[0].Quantity);
            Assert.AreEqual(EconomyTestData.EggsIndex, MuscleRules.TakeOne(slots, 0));
            Assert.IsTrue(slots[0].IsEmpty);
            Assert.AreEqual(-1, MuscleRules.TakeOne(slots, 0));
        }

        // --- Capacity ---

        [Test]
        public void UsableSlots_LimitWherePickupsGo()
        {
            var slots = InventoryRules.CreateEmpty(8);
            for (var i = 0; i < 6; i++)
                Assert.IsTrue(InventoryRules.TryAdd(slots, EconomyTestData.MilkIndex, 4, 2.0, 0.1, m_Data.Catalog, 0, 6));
            Assert.IsFalse(InventoryRules.TryAdd(slots, EconomyTestData.MilkIndex, 1, 2.0, 0.1, m_Data.Catalog, 0, 6), "A Noodle's 6 slots are full.");
            Assert.IsTrue(slots[6].IsEmpty && slots[7].IsEmpty);
            Assert.IsTrue(InventoryRules.TryAdd(slots, EconomyTestData.MilkIndex, 4, 2.0, 0.1, m_Data.Catalog, 0, 8), "Toned opens slots 7 and 8.");
            Assert.IsFalse(slots[6].IsEmpty);
        }

        [Test]
        public void BackToNoodle_ItemsKept_ButNewPickupsBlocked()
        {
            var slots = InventoryRules.CreateEmpty(8);
            slots[7] = ItemStack.Create(EconomyTestData.EggsIndex, 2, 3.0); // picked up while Toned
            Assert.IsTrue(InventoryRules.IsOverloaded(slots, 6, m_Data.Catalog));
            Assert.IsFalse(InventoryRules.IsOverloaded(slots, 8, m_Data.Catalog));
            Assert.IsFalse(InventoryRules.TryAdd(slots, EconomyTestData.EggsIndex, 1, 3.0, 0.1, m_Data.Catalog, 0, 6),
                "Room in the first six slots, but the backpack is over a Noodle's capacity.");
            Assert.AreEqual(2, slots[7].Quantity, "Nothing is lost.");
            Assert.IsFalse(InventoryRules.CanAdd(slots, EconomyTestData.EggsIndex, 1, 3.0, 0.1, m_Data.Catalog, 6));

            // Moving the extra stack out clears the overload.
            slots[7] = ItemStack.Empty;
            Assert.IsFalse(InventoryRules.IsOverloaded(slots, 6, m_Data.Catalog));
            Assert.IsTrue(InventoryRules.TryAdd(slots, EconomyTestData.EggsIndex, 1, 3.0, 0.1, m_Data.Catalog, 0, 6));
        }

        [Test]
        public void NoUsableLimit_WholeContainer()
        {
            var slots = InventoryRules.CreateEmpty(8);
            slots[7] = ItemStack.Create(EconomyTestData.EggsIndex, 2, 3.0);
            Assert.IsFalse(InventoryRules.IsOverloaded(slots, -1, m_Data.Catalog));
        }

        [Test]
        public void Purchase_RespectsUsableSlots()
        {
            var backpack = InventoryRules.CreateEmpty(8);
            for (var i = 0; i < 6; i++)
                backpack[i] = ItemStack.Create(EconomyTestData.MilkIndex, 4, 2.0);
            var request = m_Data.Request(0, 1, 100);
            request.BackpackUsable = 6;
            Assert.AreEqual(PurchaseResult.BackpackFull, VendorRules.Validate(request, backpack, m_Data.Catalog));
            request.BackpackUsable = 8;
            Assert.AreEqual(PurchaseResult.Ok, VendorRules.Validate(request, backpack, m_Data.Catalog));
        }

        // --- Saving ---

        [Test]
        public void Save_RoundTripsMuscle()
        {
            var data = new SaveData();
            data.Players.Add(new PlayerSave { Name = "Ana", Muscle = 47.5f, Toned = true });
            data.Players.Add(new PlayerSave { Name = "Bo", Muscle = 12f, Toned = false });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.AreEqual(47.5f, loaded.Players[0].Muscle, 1e-4f);
            Assert.IsTrue(loaded.Players[0].Toned, "47.5 is below Toned's 50 but above 44: the stage must be saved, not recomputed.");
            Assert.AreEqual(12f, loaded.Players[1].Muscle, 1e-4f);
            Assert.IsFalse(loaded.Players[1].Toned);
        }
    }
}
