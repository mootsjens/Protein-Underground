using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Raids;
using ProteinUnderground.UI;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Raids (0.1.30): when they come, what they find and what it costs.</summary>
    public class RaidTests
    {
        RaidSettings m_S;
        HeatSettings m_Heat;

        [SetUp]
        public void SetUp()
        {
            m_S = ScriptableObject.CreateInstance<RaidSettings>();
            m_Heat = ScriptableObject.CreateInstance<HeatSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_S);
            Object.DestroyImmediate(m_Heat);
        }

        static ItemStack Stack(int product, int quantity, int cover = 0) => ItemStack.Create(product, quantity, 5.0, cover, cover > 0 ? 70 : 0);

        [Test]
        public void Case_GrowsWhileHot_ShrinksWhileQuiet()
        {
            Assert.That(RaidRules.StepCase(1f, m_S.HotHeat, 0.5, m_S), Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(RaidRules.StepCase(1f, m_S.HotHeat - 1f, 1.0, m_S), Is.EqualTo(1f - m_S.CoolPerHour).Within(0.001f));
            Assert.That(RaidRules.StepCase(0.1f, 0f, 10.0, m_S), Is.EqualTo(0f));
            Assert.That(RaidRules.StepCase(2.9f, 100f, 0.9, m_S), Is.EqualTo(m_S.HoursToRaid));
            Assert.That(RaidRules.StepCase(0f, 100f, 8.0, m_S), Is.EqualTo(1f), "A night in one step is worth an hour at most");
        }

        [Test]
        public void Raid_ComesOnlyWhenTheCaseIsFull_ItIsHotEnough_AndTheHourIsRight()
        {
            var full = m_S.HoursToRaid;
            Assert.IsTrue(RaidRules.ShouldRaid(full, 50f, 3, 0, 12.0, m_S));
            Assert.IsFalse(RaidRules.ShouldRaid(full - 0.5f, 50f, 3, 0, 12.0, m_S), "case not full");
            Assert.IsFalse(RaidRules.ShouldRaid(full, m_S.MinimumHeat - 1f, 3, 0, 12.0, m_S), "too quiet");
            Assert.IsFalse(RaidRules.ShouldRaid(full, 50f, 2, 0, 12.0, m_S), "too early in the game");
            Assert.IsFalse(RaidRules.ShouldRaid(full, 50f, 5, 6, 12.0, m_S), "one has just been");
            Assert.IsFalse(RaidRules.ShouldRaid(full, 50f, 3, 0, 23.0, m_S), "the Minister is asleep");
            Assert.That(RaidRules.NextRaidDay(5, m_S), Is.EqualTo(5 + m_S.DaysBetweenRaids));
        }

        [Test]
        public void Nigel_WritesDownNoiseAndGoods_AndCanBePaid()
        {
            Assert.That(RaidRules.NigelNotes(false, false, false, 10f, m_S), Is.EqualTo(0f));
            Assert.That(RaidRules.NigelNotes(true, true, false, 10f, m_S), Is.GreaterThan(RaidRules.NigelNotes(true, false, false, 10f, m_S)));
            Assert.That(RaidRules.NigelNotes(false, false, true, 10f, m_S), Is.EqualTo(10f * m_S.NigelSeesPerSecond).Within(0.001f));
            Assert.That(RaidRules.HushPrice(0, m_S), Is.EqualTo(m_S.HushPrice));
            Assert.That(RaidRules.HushPrice(1, m_S), Is.EqualTo(m_S.HushPrice + m_S.HushPriceStep));
            Assert.That(RaidRules.HushPrice(100, m_S), Is.EqualTo(m_S.HushPriceMax));
            Assert.That(RaidRules.AfterHush(1f, m_S), Is.EqualTo(0f));
        }

        [Test]
        public void Floorboard_IsSafeTheFirstTime_ThenLessAndLess()
        {
            Assert.That(RaidRules.StashChance(0, m_S), Is.EqualTo(0f));
            Assert.That(RaidRules.StashChance(1, m_S), Is.EqualTo(m_S.StashChancePerRaid).Within(0.001f));
            Assert.That(RaidRules.StashChance(2, m_S), Is.GreaterThan(RaidRules.StashChance(1, m_S)));
            Assert.That(RaidRules.StashChance(50, m_S), Is.EqualTo(m_S.StashChanceMax).Within(0.001f));
        }

        [Test]
        public void ContrabandUnits_CountsPackedGoods_NotGroceries()
        {
            var mask = new[] { true, true, false };
            var slots = new[] { Stack(0, 3), Stack(1, 2, 1), Stack(2, 4), ItemStack.Empty };
            Assert.That(RaidRules.ContrabandUnits(slots, mask), Is.EqualTo(5));
        }

        [Test]
        public void Verdict_DependsOnHowMuch_AndTheBlenderCounts()
        {
            Assert.That(RaidRules.Judge(0, false, m_S), Is.EqualTo(RaidVerdict.Clean));
            Assert.That(RaidRules.Judge(1, false, m_S), Is.EqualTo(RaidVerdict.Some));
            Assert.That(RaidRules.Judge(0, true, m_S), Is.EqualTo(RaidVerdict.Some));
            Assert.That(RaidRules.Judge(m_S.BigFindUnits, false, m_S), Is.EqualTo(RaidVerdict.Big));
            Assert.That(RaidRules.Judge(m_S.BigFindUnits - m_S.BlenderEvidenceUnits, true, m_S), Is.EqualTo(RaidVerdict.Big));
        }

        [Test]
        public void Fine_IsNothingWhenClean_AndMoreForABigFind()
        {
            Assert.That(RaidRules.Fine(RaidVerdict.Clean, 1000, m_Heat, 1f, m_S), Is.EqualTo(0));
            var some = RaidRules.Fine(RaidVerdict.Some, 1000, m_Heat, 1f, m_S);
            var big = RaidRules.Fine(RaidVerdict.Big, 1000, m_Heat, 1f, m_S);
            Assert.That(some, Is.EqualTo(200));
            Assert.That(big, Is.EqualTo(350));
            Assert.That(RaidRules.Fine(RaidVerdict.Big, 5, m_Heat, 1f, m_S), Is.EqualTo(5), "never more than there is");
        }

        [Test]
        public void Arrest_OnlyOnABigFind_TheOneCarryingTheMost()
        {
            Assert.That(RaidRules.WhoIsArrested(RaidVerdict.Some, new[] { 3, 5 }), Is.EqualTo(-1));
            Assert.That(RaidRules.WhoIsArrested(RaidVerdict.Big, new[] { 3, 5, 5 }), Is.EqualTo(1));
            Assert.That(RaidRules.WhoIsArrested(RaidVerdict.Big, new[] { 0, 0 }), Is.EqualTo(-1), "it was all in the fridge");
            Assert.That(RaidRules.WhoIsArrested(RaidVerdict.Big, new int[0]), Is.EqualTo(-1));
        }

        [Test]
        public void Place_IsLikelierTheMoreThereIsToFind()
        {
            Assert.That(RaidRules.PickPlace(new[] { 3, 1 }, 0f), Is.EqualTo(0));
            Assert.That(RaidRules.PickPlace(new[] { 3, 1 }, 0.74f), Is.EqualTo(0));
            Assert.That(RaidRules.PickPlace(new[] { 3, 1 }, 0.76f), Is.EqualTo(1));
            Assert.That(RaidRules.PickPlace(new[] { 3, 0 }, 1f), Is.EqualTo(0));
            Assert.That(RaidRules.PickPlace(new[] { 0, 0 }, 0.5f), Is.EqualTo(-1));
        }

        [Test]
        public void Countdown_ReadsLikeAClock()
        {
            Assert.That(RaidRules.Countdown(60), Is.EqualTo("1:00"));
            Assert.That(RaidRules.Countdown(46.2), Is.EqualTo("0:47"));
            Assert.That(RaidRules.Countdown(-3), Is.EqualTo("0:00"));
        }

        [Test]
        public void Report_SaysWhatItCost()
        {
            var text = RaidHud.Describe(new RaidReport { Verdict = RaidVerdict.Some, Units = 3, Fine = 40, Blender = true, Arrested = RaidReport.Nobody });
            Assert.That(text, Does.Contain("3 confiscated").And.Contain("$40 fine").And.Contain("blender"));
            Assert.That(text, Does.Not.Contain("floorboard").And.Not.Contain("handcuffs"));
        }

        [Test]
        public void Save_KeepsTheCaseAndTheFloorboard_AndOlderSavesHaveNone()
        {
            var data = new SaveData { RaidCase = 1.25f, NextRaidDay = 7, NigelPaid = 2, BlenderDirty = true };
            data.Stashes.Add(new StashSave { Survived = 2, Slots = SaveRules.FromSlots(new[] { Stack(0, 3), ItemStack.Empty }) });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.RaidCase, Is.EqualTo(1.25f));
            Assert.That(loaded.NextRaidDay, Is.EqualTo(7));
            Assert.That(loaded.NigelPaid, Is.EqualTo(2));
            Assert.IsTrue(loaded.BlenderDirty);
            Assert.That(loaded.Stashes[0].Survived, Is.EqualTo(2));
            Assert.That(SaveRules.ToSlots(loaded.Stashes[0].Slots, 4)[0].Quantity, Is.EqualTo(3));

            var old = SaveRules.FromJson("{\"Version\":17,\"Cash\":50}");
            Assert.That(old.RaidCase, Is.EqualTo(0f));
            Assert.That(old.Stashes, Is.Empty);
            Assert.IsFalse(old.BlenderDirty);
        }
    }
}
