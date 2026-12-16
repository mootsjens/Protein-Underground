using NUnit.Framework;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Tests
{
    public class SpoilageTests
    {
        const float k_Fridge = 0.25f;

        [Test]
        public void Milk_OutsideTheFridge_SpoilsAfterThreeDays()
        {
            var spoilAt = Spoilage.SpoilTimeForNew(1.0, 3f, Spoilage.NormalRate);
            var milk = ItemStack.Create(1, 1, spoilAt);

            Assert.AreEqual(4.0, spoilAt, 1e-9);
            Assert.IsFalse(Spoilage.IsSpoiled(milk, 3.99));
            Assert.IsTrue(Spoilage.IsSpoiled(milk, 4.0));
        }

        [Test]
        public void Milk_InTheFridge_LastsFourTimesLonger()
        {
            var spoilAt = Spoilage.SpoilTimeForNew(1.0, 3f, k_Fridge);
            var milk = ItemStack.Create(1, 1, spoilAt);

            Assert.AreEqual(13.0, spoilAt, 1e-9);
            Assert.IsFalse(Spoilage.IsSpoiled(milk, 12.9));
            Assert.IsTrue(Spoilage.IsSpoiled(milk, 13.0));
        }

        [Test]
        public void MovingIntoTheFridge_StretchesOnlyTheTimeLeft()
        {
            // Eggs bought at day 0 spoil at day 5. After 1 day in the backpack, 4 fresh days are left.
            var spoilAt = Spoilage.Rebase(5.0, 1.0, Spoilage.NormalRate, k_Fridge);
            Assert.AreEqual(1.0 + 16.0, spoilAt, 1e-9);
        }

        [Test]
        public void MovingOutOfTheFridge_ShrinksTheTimeLeft()
        {
            // 8 fridge days left equals 2 normal days left.
            var spoilAt = Spoilage.Rebase(10.0, 2.0, k_Fridge, Spoilage.NormalRate);
            Assert.AreEqual(4.0, spoilAt, 1e-9);
        }

        [Test]
        public void RoundTrip_ThroughTheFridge_KeepsTheSameFreshness()
        {
            var inFridge = Spoilage.Rebase(5.0, 1.0, Spoilage.NormalRate, k_Fridge);
            var back = Spoilage.Rebase(inFridge, 1.0, k_Fridge, Spoilage.NormalRate);
            Assert.AreEqual(5.0, back, 1e-9);
        }

        [Test]
        public void SpoiledStack_StaysSpoiled_WhenMovedIntoTheFridge()
        {
            var spoilAt = Spoilage.Rebase(3.0, 4.0, Spoilage.NormalRate, k_Fridge);
            Assert.IsTrue(Spoilage.IsSpoiled(ItemStack.Create(0, 1, spoilAt), 4.0));
        }

        [Test]
        public void FreshDaysLeft_IsMeasuredAtNormalSpeed()
        {
            var inFridge = ItemStack.Create(0, 1, 9.0);
            Assert.AreEqual(2.0, Spoilage.FreshDaysLeft(inFridge, 1.0, k_Fridge), 1e-9);
            Assert.AreEqual(0.0, Spoilage.FreshDaysLeft(inFridge, 10.0, k_Fridge), 1e-9);
        }

        [Test]
        public void EmptySlot_IsNeverSpoiled()
        {
            Assert.IsFalse(Spoilage.IsSpoiled(ItemStack.Empty, 1000));
        }

        [Test]
        public void GameClock_StartsAtDayOneSevenAm()
        {
            Assert.AreEqual("Day 1  07:00", GameClock.Format(7.0 / 24.0));
            Assert.AreEqual("Day 2  13:30", GameClock.Format(1.0 + 13.5 / 24.0));
        }
    }
}
