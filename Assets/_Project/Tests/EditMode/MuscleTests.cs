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
                new ConsumeGain { Product = m_Data.Eggs, Verb = "eat a dozen eggs" },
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
            Assert.Less(24f * m_Settings.DecayPerGameHour, m_Settings.StageSlack, "One day off never costs a perk.");
        }

        [Test]
        public void Protein_IsWhatTheProductDoesForCustomers()
        {
            m_Data.Eggs.BuyerMuscle = 6f;
            m_Data.Milk.BuyerMuscle = 0f;
            Assert.AreEqual(6f, MuscleRules.Protein(m_Data.Eggs, m_Settings), 1e-4f);
            Assert.AreEqual(m_Settings.DefaultConsumeGain, MuscleRules.Protein(m_Data.Milk, m_Settings), 1e-4f);
            Assert.AreEqual(0f, MuscleRules.DoseGain(m_Data.Milk, m_Settings), "food is never muscle straight away");
        }

        [Test]
        public void GarageSets_CountForLessThanYardSets()
        {
            Assert.AreEqual(m_Settings.GainPerSet * m_Settings.GarageSetShare,
                MuscleRules.GarageTraining(m_Settings.SetGameMinutes, m_Settings), 1e-4f);
            Assert.Less(MuscleRules.GarageTraining(m_Settings.SetGameMinutes, m_Settings), m_Settings.GainPerSet);
        }

        // --- Growing overnight ---

        [TestCase(0f, 0f, 0f, NightVerdict.DayOff)]
        [TestCase(8f, 0f, 0f, NightVerdict.EatMore)]
        [TestCase(0f, 8f, 0f, NightVerdict.TrainMore)]
        [TestCase(12f, 5f, 5f, NightVerdict.EatMore)]
        [TestCase(5f, 12f, 5f, NightVerdict.TrainMore)]
        [TestCase(16f, 16f, 16f, NightVerdict.Perfect)]
        [TestCase(99f, 99f, 16f, NightVerdict.Perfect)]
        public void Night_GrowsTheSmallerOfTrainingAndProtein(float trained, float protein, float grown, NightVerdict verdict)
        {
            Assert.AreEqual(grown, MuscleRules.NightGrowth(0f, trained, protein, m_Settings), 1e-4f);
            Assert.AreEqual(verdict, MuscleRules.Verdict(0f, trained, protein, m_Settings));
        }

        [Test]
        public void Today_StopsAtTheLimit_WhichShrinksAsYouGrow()
        {
            Assert.AreEqual(16f, MuscleRules.NightLimit(0f, m_Settings), 1e-4f);
            Assert.AreEqual(10f, MuscleRules.NightLimit(100f, m_Settings), 1e-4f);
            Assert.AreEqual(10f, MuscleRules.NightLimit(150f, m_Settings), 1e-4f);
            Assert.AreEqual(12f, MuscleRules.AddToday(4f, 8f, 0f, m_Settings), 1e-4f);
            Assert.AreEqual(16f, MuscleRules.AddToday(12f, 22f, 0f, m_Settings), 1e-4f, "a steak too many is wasted");
            Assert.AreEqual(16f, MuscleRules.AddToday(16f, 8f, 100f, m_Settings), 1e-4f, "growing never takes today's work away");
            Assert.IsTrue(MuscleRules.IsComplete(16f, 0f, m_Settings));
            Assert.IsFalse(MuscleRules.IsComplete(15f, 0f, m_Settings));
        }

        [TestCase(1f, 25f, 2)]
        [TestCase(1f, 50f, 4)]
        [TestCase(1f, 100f, 10)]
        [TestCase(.6f, 50f, 8)]
        public void GettingBig_TakesDays(float effort, float goal, int most)
        {
            var muscle = 0f;
            var days = 0;
            while (muscle < goal && days < 60)
            {
                var today = MuscleRules.NightLimit(muscle, m_Settings) * effort;
                muscle = MuscleRules.Decay(muscle, 24, m_Settings);
                muscle = MuscleRules.Gain(muscle, MuscleRules.NightGrowth(muscle, today, today, m_Settings), m_Settings);
                days++;
            }
            Assert.That(days, Is.InRange(most - 1, most));
        }

        [Test]
        public void ALightDay_KeepsFullMuscle()
        {
            var morning = MuscleRules.Gain(MuscleRules.Decay(100f, 24, m_Settings), 4f, m_Settings);
            Assert.AreEqual(100f, morning, "half a light day's work makes up for what fades");
        }

        // --- Thresholds ---

        [TestCase(0f, MuscleStage.Noodle)]
        [TestCase(24.9f, MuscleStage.Noodle)]
        [TestCase(25f, MuscleStage.Wiry)]
        [TestCase(50f, MuscleStage.Toned)]
        [TestCase(75f, MuscleStage.Buff)]
        [TestCase(100f, MuscleStage.Unit)]
        [TestCase(150f, MuscleStage.Unit)]
        public void Stage_StartsAtItsMark(float muscle, MuscleStage stage) =>
            Assert.AreEqual(stage, MuscleRules.StageFor(MuscleStage.Noodle, muscle, m_Settings));

        [Test]
        public void Stage_HasHysteresis()
        {
            Assert.AreEqual(MuscleStage.Toned, MuscleRules.StageFor(MuscleStage.Toned, 45f, m_Settings), "Toned holds a little below its mark.");
            Assert.AreEqual(MuscleStage.Wiry, MuscleRules.StageFor(MuscleStage.Toned, 43.9f, m_Settings));
            Assert.AreEqual(MuscleStage.Unit, MuscleRules.StageFor(MuscleStage.Unit, 95f, m_Settings));
            Assert.AreEqual(MuscleStage.Buff, MuscleRules.StageFor(MuscleStage.Buff, 99.9f, m_Settings), "but it is only reached at the mark");
            Assert.AreEqual(MuscleStage.Noodle, MuscleRules.StageFor(MuscleStage.Unit, 0f, m_Settings));
        }

        [Test]
        public void EveryStage_AddsAPerk_AndKeepsTheOnesBefore()
        {
            Assert.AreEqual(1f, MuscleRules.SprintMultiplier(MuscleStage.Noodle, m_Settings));
            Assert.AreEqual(6, MuscleRules.BackpackSlots(MuscleStage.Wiry, 6, m_Settings));
            Assert.AreEqual(0f, MuscleRules.Intimidation(MuscleStage.Toned, m_Settings));
            for (var stage = MuscleStage.Wiry; stage <= MuscleStage.Unit; stage++)
            {
                Assert.Greater(MuscleRules.SprintMultiplier(stage, m_Settings), 1f);
                Assert.IsNotEmpty(MuscleRules.Perk(stage, m_Settings));
                if (stage >= MuscleStage.Toned)
                    Assert.AreEqual(8, MuscleRules.BackpackSlots(stage, 6, m_Settings));
                if (stage >= MuscleStage.Buff)
                    Assert.AreEqual(.5f, MuscleRules.Intimidation(stage, m_Settings));
            }
            Assert.AreEqual(1f, MuscleRules.SuspicionMultiplier(MuscleStage.Wiry, m_Settings));
            Assert.Greater(MuscleRules.SuspicionMultiplier(MuscleStage.Toned, m_Settings), 1f);
        }

        [Test]
        public void Buff_PeopleReportHalfAsOften()
        {
            var street = ScriptableObject.CreateInstance<Sales.StreetSaleSettings>();
            var target = new Sales.OfferTarget { RegimeLoyalty = .8f };
            var usual = Sales.StreetSaleRules.ReportChance(target, Sales.PriceTier.Fair, false, street);
            target.Intimidation = MuscleRules.Intimidation(MuscleStage.Buff, m_Settings);
            Assert.AreEqual(usual / 2f, Sales.StreetSaleRules.ReportChance(target, Sales.PriceTier.Fair, false, street), 1e-4f);
            Object.DestroyImmediate(street);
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
            Assert.AreEqual(0, MuscleRules.DealBonus(40, MuscleStage.Wiry, m_Settings));
            Assert.AreEqual(4, MuscleRules.DealBonus(40, MuscleStage.Toned, m_Settings));
            Assert.AreEqual(4, MuscleRules.DealBonus(40, MuscleStage.Buff, m_Settings));
            Assert.AreEqual(8, MuscleRules.DealBonus(40, MuscleStage.Unit, m_Settings));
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

        [Test]
        public void Save_KeepsStageTrainingAndProtein_AndReadsOlderSaves()
        {
            var data = new SaveData();
            data.Players.Add(new PlayerSave { Name = "Ana", Muscle = 95f, Toned = true, MuscleStage = (int)MuscleStage.Unit, Trained = 8f, Protein = 6f });
            var ana = SaveRules.FromJson(SaveRules.ToJson(data)).Players[0];
            Assert.AreEqual(MuscleStage.Unit, SaveRules.StageOf(ana));
            Assert.AreEqual(8f, ana.Trained);
            Assert.AreEqual(6f, ana.Protein);

            var old = SaveRules.FromJson("{\"Version\":40,\"Players\":[{\"Name\":\"Bo\",\"Muscle\":47,\"Toned\":true},{\"Name\":\"Cy\",\"Muscle\":30}]}");
            Assert.AreEqual(MuscleStage.Toned, SaveRules.StageOf(old.Players[0]));
            Assert.AreEqual(MuscleStage.Noodle, SaveRules.StageOf(old.Players[1]), "Wiry follows from the 30 muscle once it's loaded");
            Assert.AreEqual(0f, old.Players[0].Trained);
        }
    }
}
