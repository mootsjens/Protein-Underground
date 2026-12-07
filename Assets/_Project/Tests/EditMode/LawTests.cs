using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class LawTests
    {
        const int k_Eggs = EconomyTestData.EggsIndex;
        const int k_Milk = EconomyTestData.MilkIndex;
        const double k_Now = 0.5;

        EconomyTestData m_Data;
        HeatSettings m_Settings;
        CoverDefinition m_Tofu;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Settings = ScriptableObject.CreateInstance<HeatSettings>();
            m_Tofu = ScriptableObject.CreateInstance<CoverDefinition>();
            m_Tofu.Product = m_Data.Eggs;
            m_Tofu.Protection = 0.8f;
            m_Tofu.FlaggedProtectionLoss = 0.75f;
            m_Tofu.FlagPerUse = 12f;
            m_Tofu.FlagDecayPerDay = 30f;
            m_Tofu.WarningLevel = 50f;
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Settings);
            Object.DestroyImmediate(m_Tofu);
        }

        static ItemStack Stack(int product, int quantity, int cover = 0) => ItemStack.Create(product, quantity, 5.0, cover);

        // ---------------------------------------------------------------- heat

        [Test]
        public void Heat_GainIsClampedTo100()
        {
            Assert.That(HeatRules.Add(30f, 25f), Is.EqualTo(55f));
            Assert.That(HeatRules.Add(90f, 25f), Is.EqualTo(100f));
            Assert.That(HeatRules.Add(10f, -50f), Is.EqualTo(0f));
        }

        [Test]
        public void Heat_DecaysPerGameHourAndNeverBelowZero()
        {
            Assert.That(HeatRules.Decay(50f, 2.0, 3f), Is.EqualTo(44f).Within(1e-4));
            Assert.That(HeatRules.Decay(5f, 10.0, 3f), Is.EqualTo(0f));
            Assert.That(HeatRules.Decay(20f, -1.0, 3f), Is.EqualTo(20f), "time going backwards does not add heat");
        }

        [Test]
        public void Heat_DistrictGetsAShareOfPersonalGains()
        {
            m_Settings.DistrictShare = 0.35f;
            Assert.That(HeatRules.DistrictGain(20f, m_Settings), Is.EqualTo(7f).Within(1e-4));
            Assert.That(HeatRules.DistrictGain(-5f, m_Settings), Is.EqualTo(0f));
        }

        [Test]
        public void Heat_HotDistrictMakesOfficersNoticeFasterAndCallsTheReserve()
        {
            m_Settings.DistrictNoticeMultiplier = 2f;
            m_Settings.ExtraOfficerHeat = 40f;
            Assert.That(HeatRules.NoticeMultiplier(0f, m_Settings), Is.EqualTo(1f));
            Assert.That(HeatRules.NoticeMultiplier(50f, m_Settings), Is.EqualTo(1.5f).Within(1e-4));
            Assert.That(HeatRules.NoticeMultiplier(100f, m_Settings), Is.EqualTo(2f).Within(1e-4));
            Assert.That(HeatRules.ReserveOfficerOnDuty(39f, m_Settings), Is.False);
            Assert.That(HeatRules.ReserveOfficerOnDuty(40f, m_Settings), Is.True);
        }

        [Test]
        public void Suspicion_BuildsWhileSeenFasterWhenHotAndFadesOtherwise()
        {
            m_Settings.SuspicionPerSecond = 0.25f;
            m_Settings.SuspicionDecayPerSecond = 0.1f;
            Assert.That(HeatRules.StepSuspicion(0f, true, 2f, 1f, m_Settings), Is.EqualTo(0.5f).Within(1e-4));
            Assert.That(HeatRules.StepSuspicion(0f, true, 2f, 2f, m_Settings), Is.EqualTo(1f).Within(1e-4));
            Assert.That(HeatRules.StepSuspicion(0.5f, false, 2f, 1f, m_Settings), Is.EqualTo(0.3f).Within(1e-4));
            Assert.That(HeatRules.StepSuspicion(0.9f, true, 10f, 1f, m_Settings), Is.EqualTo(1f), "never above full");
        }

        [Test]
        public void VisionCone_RangeAndAngle()
        {
            var eye = Vector3.zero;
            Assert.That(HeatRules.InVisionCone(eye, Vector3.forward, new Vector3(0f, 0f, 10f), 14f, 70f), Is.True);
            Assert.That(HeatRules.InVisionCone(eye, Vector3.forward, new Vector3(0f, 0f, 20f), 14f, 70f), Is.False, "too far");
            Assert.That(HeatRules.InVisionCone(eye, Vector3.forward, new Vector3(10f, 0f, 2f), 14f, 70f), Is.False, "outside the cone");
            Assert.That(HeatRules.InVisionCone(eye, Vector3.forward, new Vector3(0f, 0f, -5f), 14f, 70f), Is.False, "behind");
        }

        // ---------------------------------------------------------------- covers

        [Test]
        public void Cover_FlagLowersProtection()
        {
            Assert.That(DisguiseRules.EffectiveProtection(m_Tofu, 0f), Is.EqualTo(0.8f).Within(1e-4));
            Assert.That(DisguiseRules.EffectiveProtection(m_Tofu, 100f), Is.EqualTo(0.2f).Within(1e-4));
            Assert.That(DisguiseRules.EffectiveProtection(m_Tofu, 50f), Is.EqualTo(0.5f).Within(1e-4));
        }

        [Test]
        public void Cover_FlagRisesWithUseDecaysOverDaysAndWarnsOnce()
        {
            var flag = DisguiseRules.AddUses(40f, 1, m_Tofu.FlagPerUse);
            Assert.That(flag, Is.EqualTo(52f));
            Assert.That(DisguiseRules.CrossedWarning(40f, flag, m_Tofu.WarningLevel), Is.True);
            Assert.That(DisguiseRules.CrossedWarning(flag, DisguiseRules.AddUses(flag, 1, 12f), m_Tofu.WarningLevel), Is.False);
            Assert.That(DisguiseRules.AddUses(95f, 3, 12f), Is.EqualTo(100f));
            Assert.That(DisguiseRules.Decay(52f, 1.0, m_Tofu.FlagDecayPerDay), Is.EqualTo(22f).Within(1e-4));
            Assert.That(DisguiseRules.Decay(10f, 2.0, 30f), Is.EqualTo(0f));
        }

        // Empty wrappers are their own (harmless) products in these tests: index 2 tofu boxes, 3 oat-milk cartons.
        const int k_TofuBoxes = 2;
        const int k_OatCartons = 3;
        static readonly int[] k_CoverProducts = { k_Eggs, k_Milk };
        static readonly int[] k_Wrappers = { k_TofuBoxes, k_OatCartons };
        static readonly bool[] k_Contraband = { true, true, false, false };

        [Test]
        public void Pack_WrapsEachStackWithOneWrapperPerUnitFromTheBackpack()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = Stack(k_Eggs, 2);
            slots[1] = Stack(k_Milk, 3);
            slots[2] = Stack(k_Eggs, 3);
            slots[3] = ItemStack.Create(k_Eggs, 1, 0.1); // spoiled at k_Now
            slots[4] = Stack(k_TofuBoxes, 4);
            var uses = DisguiseRules.Pack(slots, k_CoverProducts, k_Wrappers, k_Now);

            Assert.That(uses, Is.EqualTo(new[] { 1, 0 }));
            Assert.That(slots[0].IsDisguised && slots[0].CoverIndex == 0, Is.True, "2 eggs wrapped in 2 tofu boxes");
            Assert.That(slots[1].IsDisguised, Is.False, "no oat milk cartons carried");
            Assert.That(slots[2].IsDisguised, Is.False, "3 eggs need 3 boxes and only 2 are left");
            Assert.That(slots[3].IsDisguised, Is.False, "spoiled goods are not worth a box");
            Assert.That(slots[4].Quantity, Is.EqualTo(2), "2 of the 4 empty boxes used");
        }

        [Test]
        public void CarryingWrappers_ProtectsNothing_UntilTheStackIsWrapped()
        {
            var slots = InventoryRules.CreateEmpty(3);
            slots[0] = Stack(k_Eggs, 2);
            slots[1] = Stack(k_TofuBoxes, 10);
            var protection = new[] { 1f, 1f }; // a perfect cover, if it were used

            Assert.That(SearchRules.CarriesUndisguised(slots, k_Contraband), Is.True, "boxes in the bag hide nothing");
            var unwrapped = (ItemStack[])slots.Clone();
            var outcome = SearchRules.Search(unwrapped, protection, () => 0f, k_Contraband);
            Assert.That(outcome.Caught, Is.True);
            Assert.That(outcome.UnitsFound, Is.EqualTo(2), "only the eggs are taken");
            Assert.That(unwrapped[1].Quantity, Is.EqualTo(10), "empty boxes are not confiscated");

            Assert.That(DisguiseRules.TryWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out var cover), Is.True);
            Assert.That(cover, Is.EqualTo(0));
            Assert.That(SearchRules.CarriesUndisguised(slots, k_Contraband), Is.False);
            Assert.That(SearchRules.Search(slots, protection, () => 0.5f, k_Contraband).Caught, Is.False, "wrapped eggs pass");
        }

        [Test]
        public void TryWrap_NeedsTheRightWrapper_AndEnoughOfThem()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Stack(k_Milk, 2);
            slots[1] = Stack(k_TofuBoxes, 10);
            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.NeedWrappers),
                "milk can't go in tofu boxes");
            Assert.That(DisguiseRules.TryWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out _), Is.False);
            Assert.That(slots[1].Quantity, Is.EqualTo(10), "nothing used when wrapping fails");

            slots[2] = Stack(k_OatCartons, 1);
            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.NeedWrappers),
                "one carton is not enough for 2 litres");
            slots[3] = Stack(k_OatCartons, 1);
            Assert.That(DisguiseRules.TryWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out var cover), Is.True, "two half-used stacks together are enough");
            Assert.That(cover, Is.EqualTo(1));
            Assert.That(slots[2].IsEmpty && slots[3].IsEmpty, Is.True, "both carton stacks used up");

            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.AlreadyWrapped),
                "no unwrapping or double wrapping");
            Assert.That(DisguiseRules.CheckWrap(slots, 1, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.NoCover),
                "the boxes themselves can't be wrapped");
            Assert.That(DisguiseRules.CheckWrap(slots, 2, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.Nothing));
        }

        [Test]
        public void TryWrap_TakesFromTheSmallestWrapperStackFirst()
        {
            var slots = InventoryRules.CreateEmpty(3);
            slots[0] = Stack(k_TofuBoxes, 10);
            slots[1] = Stack(k_TofuBoxes, 3);
            slots[2] = Stack(k_Eggs, 4);
            Assert.That(DisguiseRules.TryWrap(slots, 2, k_CoverProducts, k_Wrappers, k_Now, out _), Is.True);
            Assert.That(slots[1].IsEmpty, Is.True, "the small stack is used up first, freeing a slot");
            Assert.That(slots[0].Quantity, Is.EqualTo(9));
        }

        [Test]
        public void NextWrappable_SkipsWhatCantBeWrapped()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Stack(k_Eggs, 1, cover: 1);
            slots[1] = Stack(k_Milk, 2);
            slots[2] = Stack(k_Eggs, 2);
            slots[3] = Stack(k_TofuBoxes, 2);
            Assert.That(DisguiseRules.NextWrappable(slots, k_CoverProducts, k_Wrappers, k_Now), Is.EqualTo(2));
            Assert.That(DisguiseRules.CountPackable(slots, k_CoverProducts, k_Wrappers, k_Now), Is.EqualTo(1));
            Assert.That(slots[3].Quantity, Is.EqualTo(2), "counting does not use anything");
        }

        [Test]
        public void WrapSeconds_IsPerUnit()
        {
            m_Settings.WrapSecondsPerUnit = 1.5f;
            Assert.That(DisguiseRules.WrapSeconds(4, m_Settings), Is.EqualTo(6f).Within(1e-4));
            Assert.That(DisguiseRules.WrapSeconds(0, m_Settings), Is.EqualTo(1.5f).Within(1e-4));
        }

        [Test]
        public void Wrappers_AddNothingToTheCheckpointChance_ButAPileIsNoticed()
        {
            m_Settings.CheckpointBaseChance = 0.05f;
            m_Settings.CheckpointChancePerUnit = 0.1f;
            m_Settings.LooseWrapperThreshold = 8;
            var slots = InventoryRules.CreateEmpty(2);
            slots[0] = Stack(k_TofuBoxes, 7);
            Assert.That(SearchRules.CheckpointChance(0f, slots, new float[2], m_Settings, null, k_Contraband), Is.EqualTo(0.05f).Within(1e-4));
            Assert.That(SearchRules.TooManyWrappers(slots, k_Contraband, m_Settings), Is.False);
            slots[1] = Stack(k_OatCartons, 1);
            Assert.That(SearchRules.LooseWrapperUnits(slots, k_Contraband), Is.EqualTo(8));
            Assert.That(SearchRules.TooManyWrappers(slots, k_Contraband, m_Settings), Is.True, "8 empty wrappers: 'a lot of tofu boxes for one person'");
            Assert.That(SearchRules.Search(slots, new float[2], () => 0f, k_Contraband).Caught, Is.False, "but carrying them is not a crime");
        }

        [Test]
        public void ContrabandMask_MarksEmptyWrappersAsHarmless()
        {
            var boxes = ScriptableObject.CreateInstance<ProductDefinition>();
            boxes.IsContraband = false;
            boxes.MaxStack = 10;
            m_Data.Catalog.Products.Add(boxes);
            try
            {
                Assert.That(m_Data.Catalog.ContrabandMask(), Is.EqualTo(new[] { true, true, false }));
                var slots = InventoryRules.CreateEmpty(1);
                Assert.That(InventoryRules.TryAdd(slots, 2, 10, 9999.0, k_Now, m_Data.Catalog), Is.True, "wrappers are ordinary backpack items");
            }
            finally
            {
                Object.DestroyImmediate(boxes);
            }
        }

        [Test]
        public void ConfiscateAll_TakesWrappersToo_ButCountsOnlyContraband()
        {
            var slots = InventoryRules.CreateEmpty(2);
            slots[0] = Stack(k_Eggs, 2);
            slots[1] = Stack(k_TofuBoxes, 5);
            Assert.That(SearchRules.ConfiscateAll(slots, k_Contraband), Is.EqualTo(2));
            Assert.That(slots[1].IsEmpty, Is.True);
        }

        [Test]
        public void Disguised_StacksDoNotMergeWithPlainOnesButStillSell()
        {
            var slots = InventoryRules.CreateEmpty(3);
            slots[0] = Stack(k_Eggs, 1, cover: 1);
            Assert.That(InventoryRules.TryAdd(slots, k_Eggs, 1, 5.0, k_Now, m_Data.Catalog), Is.True);
            Assert.That(slots[0].Quantity, Is.EqualTo(1), "a plain stack does not jump into the tofu box");
            Assert.That(slots[1].Quantity, Is.EqualTo(1));

            Assert.That(Sales.SalesRules.CountFresh(slots, k_Eggs, k_Now), Is.EqualTo(2), "disguised stock still counts for deals");
            Assert.That(Sales.SalesRules.TryTakeFresh(slots, k_Eggs, 2, k_Now, Spoilage.NormalRate, 5f, out _), Is.True);
        }

        [Test]
        public void Disguised_StackKeepsItsCoverWhenMoved()
        {
            var from = InventoryRules.CreateEmpty(2);
            var to = InventoryRules.CreateEmpty(2);
            from[0] = Stack(k_Milk, 2, cover: 2);
            Assert.That(InventoryRules.TryMove(from, 0, to, k_Now, 1f, 0.25f, m_Data.Catalog), Is.True);
            Assert.That(to[0].Cover, Is.EqualTo(2));
        }

        // ---------------------------------------------------------------- checkpoint and search

        [Test]
        public void Checkpoint_ChanceGrowsWithHeatAndUndisguisedGoods()
        {
            m_Settings.CheckpointBaseChance = 0.05f;
            m_Settings.CheckpointChancePerHeat = 0.006f;
            m_Settings.CheckpointChancePerUnit = 0.1f;
            m_Settings.CheckpointChancePerDisguisedUnit = 0.1f;
            m_Settings.CheckpointMaxChance = 0.95f;
            var empty = InventoryRules.CreateEmpty(3);
            var protection = new[] { 0.8f };

            Assert.That(SearchRules.CheckpointChance(0f, empty, protection, m_Settings), Is.EqualTo(0.05f).Within(1e-4));
            Assert.That(SearchRules.CheckpointChance(50f, empty, protection, m_Settings), Is.EqualTo(0.35f).Within(1e-4));

            var plain = InventoryRules.CreateEmpty(3);
            plain[0] = Stack(k_Eggs, 2);
            Assert.That(SearchRules.CheckpointChance(0f, plain, protection, m_Settings), Is.EqualTo(0.25f).Within(1e-4));

            var hidden = InventoryRules.CreateEmpty(3);
            hidden[0] = Stack(k_Eggs, 2, cover: 1);
            Assert.That(SearchRules.CheckpointChance(0f, hidden, protection, m_Settings), Is.EqualTo(0.09f).Within(1e-4),
                "a good cover hides most of the risk");
            Assert.That(SearchRules.CheckpointChance(0f, hidden, new[] { 0.2f }, m_Settings), Is.EqualTo(0.21f).Within(1e-4),
                "a flagged cover hides much less");

            var loaded = InventoryRules.CreateEmpty(3);
            loaded[0] = Stack(k_Eggs, 4);
            loaded[1] = Stack(k_Milk, 4);
            Assert.That(SearchRules.CheckpointChance(100f, loaded, protection, m_Settings), Is.EqualTo(0.95f), "capped");
        }

        [Test]
        public void Search_FindsPlainGoodsAndMissesWellHiddenOnes()
        {
            var slots = InventoryRules.CreateEmpty(3);
            slots[0] = Stack(k_Eggs, 2, cover: 1);
            slots[1] = Stack(k_Milk, 3);
            var outcome = SearchRules.Search(slots, new[] { 0.8f }, () => 0.5f); // 0.5 < 0.8: the box fools them

            Assert.That(outcome.Caught, Is.True);
            Assert.That(outcome.UnitsFound, Is.EqualTo(3));
            Assert.That(slots[1].IsEmpty, Is.True, "plain milk confiscated");
            Assert.That(slots[0].Quantity, Is.EqualTo(2), "tofu box kept");

            var flagged = InventoryRules.CreateEmpty(1);
            flagged[0] = Stack(k_Eggs, 2, cover: 1);
            var second = SearchRules.Search(flagged, new[] { 0.2f }, () => 0.5f);
            Assert.That(second.Caught, Is.True, "a flagged cover is seen through");
            Assert.That(flagged[0].IsEmpty, Is.True);
        }

        [Test]
        public void Search_CleanBackpackIsClean()
        {
            var slots = InventoryRules.CreateEmpty(3);
            slots[0] = Stack(k_Eggs, 1, cover: 1);
            var outcome = SearchRules.Search(slots, new[] { 0.9f }, () => 0.1f);
            Assert.That(outcome.Caught, Is.False);
            Assert.That(outcome.UnitsFound, Is.EqualTo(0));
            Assert.That(slots[0].Quantity, Is.EqualTo(1));
        }

        [Test]
        public void Fine_IsAShareWithAMinimumAndNeverMoreThanTheTeamHas()
        {
            m_Settings.FineShare = 0.2f;
            m_Settings.MinimumFine = 10;
            Assert.That(SearchRules.Fine(200, m_Settings), Is.EqualTo(40));
            Assert.That(SearchRules.Fine(30, m_Settings), Is.EqualTo(10), "minimum fine");
            Assert.That(SearchRules.Fine(6, m_Settings), Is.EqualTo(6), "never more than the team has");
            Assert.That(SearchRules.Fine(0, m_Settings), Is.EqualTo(0));
            Assert.That(SearchRules.Fine(-5, m_Settings), Is.EqualTo(0), "never negative");
        }

        [Test]
        public void Arrest_OnlyAtOrAboveTheThreshold()
        {
            m_Settings.ArrestHeat = 70f;
            Assert.That(SearchRules.ShouldArrest(69.9f, m_Settings), Is.False);
            Assert.That(SearchRules.ShouldArrest(70f, m_Settings), Is.True);
        }

        [Test]
        public void Arrest_ConfiscatesEverythingIncludingDisguises()
        {
            var slots = InventoryRules.CreateEmpty(3);
            slots[0] = Stack(k_Eggs, 2, cover: 1);
            slots[1] = Stack(k_Milk, 3);
            Assert.That(SearchRules.ConfiscateAll(slots), Is.EqualTo(5));
            Assert.That(SearchRules.UndisguisedUnits(slots), Is.EqualTo(0));
            Assert.That(slots[0].IsEmpty && slots[1].IsEmpty, Is.True);
        }

        // ---------------------------------------------------------------- jail and bail

        [Test]
        public void Jail_ReleaseAfterTheJailHoursWithLessHeat()
        {
            m_Settings.JailHours = 3f;
            m_Settings.ReleaseHeatFactor = 0.5f;
            var releaseAt = JailRules.ReleaseTime(1.0, m_Settings);
            Assert.That(releaseAt, Is.EqualTo(1.125).Within(1e-9));
            Assert.That(JailRules.ShouldRelease(1.1, releaseAt), Is.False);
            Assert.That(JailRules.ShouldRelease(1.125, releaseAt), Is.True);
            Assert.That(JailRules.HeatAfterRelease(80f, m_Settings), Is.EqualTo(40f));
        }

        [Test]
        public void Bail_FriendAtTheDeskWithEnoughCash()
        {
            m_Settings.Bail = 40;
            Assert.That(JailRules.CheckBail(2, 1, true, true, 100, m_Settings), Is.EqualTo(BailResult.Ok));
            Assert.That(JailRules.CheckBail(2, 1, true, true, 39, m_Settings), Is.EqualTo(BailResult.NotEnoughCash));
            Assert.That(JailRules.CheckBail(2, 1, false, true, 100, m_Settings), Is.EqualTo(BailResult.NotJailed));
            Assert.That(JailRules.CheckBail(1, 1, true, true, 100, m_Settings), Is.EqualTo(BailResult.OwnBail));
            Assert.That(JailRules.CheckBail(2, 1, true, false, 100, m_Settings), Is.EqualTo(BailResult.TooFar));
        }

        [Test]
        public void Jail_TimeLeftText()
        {
            Assert.That(JailRules.FormatTimeLeft(2.25 / 24.0), Is.EqualTo("2h 15m"));
            Assert.That(JailRules.FormatTimeLeft(0.5 / 24.0), Is.EqualTo("30m"));
            Assert.That(JailRules.FormatTimeLeft(-1), Is.EqualTo("0m"));
        }
    }
}
