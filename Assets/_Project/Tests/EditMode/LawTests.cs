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
        public void PackApply_PacksOneUnitWithOneWrapper_AndKeepsTheQuality()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = Stack(k_Eggs, 3);
            slots[1] = Stack(k_TofuBoxes, 4);
            Assert.That(PackingRules.Apply(slots, 0, 0, k_TofuBoxes, 88, false, k_Now, m_Data.Catalog), Is.EqualTo(PackResult.Ok));
            Assert.That(slots[0].Quantity, Is.EqualTo(2), "one dozen taken out of the plain stack");
            Assert.That(slots[1].Quantity, Is.EqualTo(3), "one box used");
            var packed = System.Array.FindIndex(slots, s => s.IsDisguised);
            Assert.That(packed, Is.GreaterThanOrEqualTo(0));
            Assert.That(slots[packed].Quantity, Is.EqualTo(1));
            Assert.That(slots[packed].CoverIndex, Is.EqualTo(0));
            Assert.That(slots[packed].Quality, Is.EqualTo(88));
        }

        [Test]
        public void PackApply_MergesPackedUnits_AndAveragesTheirQuality()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = Stack(k_Eggs, 2);
            slots[1] = Stack(k_TofuBoxes, 4);
            PackingRules.Apply(slots, 0, 0, k_TofuBoxes, 100, false, k_Now, m_Data.Catalog);
            PackingRules.Apply(slots, 0, 0, k_TofuBoxes, 50, false, k_Now, m_Data.Catalog);
            Assert.That(slots[0].IsEmpty, Is.True);
            var packed = System.Array.FindIndex(slots, s => s.IsDisguised);
            Assert.That(slots[packed].Quantity, Is.EqualTo(2));
            Assert.That(slots[packed].Quality, Is.EqualTo(75), "the average of 100 and 50");
            Assert.That(ItemStack.MergeQuality(90, 3, 50, 1), Is.EqualTo(80));
        }

        [Test]
        public void PackApply_RuinedDozen_IsThrownAway_ButKeepsItsBox()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Stack(k_Eggs, 1);
            slots[1] = Stack(k_TofuBoxes, 2);
            Assert.That(PackingRules.Apply(slots, 0, 0, k_TofuBoxes, 1, true, k_Now, m_Data.Catalog), Is.EqualTo(PackResult.Ruined));
            Assert.That(slots[0].IsEmpty, Is.True, "an omelette now");
            Assert.That(slots[1].Quantity, Is.EqualTo(2), "the box was never used");
        }

        [Test]
        public void PackApply_WithoutTheRightWrapper_ChangesNothing()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Stack(k_Milk, 2);
            slots[1] = Stack(k_TofuBoxes, 3);
            Assert.That(PackingRules.Apply(slots, 0, 1, k_OatCartons, 90, false, k_Now, m_Data.Catalog), Is.EqualTo(PackResult.NoWrapper));
            Assert.That(slots[0].Quantity, Is.EqualTo(2));
            Assert.That(slots[1].Quantity, Is.EqualTo(3));
        }

        [Test]
        public void PackApply_TakesFromTheSmallestWrapperStackFirst()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = Stack(k_TofuBoxes, 10);
            slots[1] = Stack(k_TofuBoxes, 1);
            slots[2] = Stack(k_Eggs, 2);
            PackingRules.Apply(slots, 2, 0, k_TofuBoxes, 90, false, k_Now, m_Data.Catalog);
            Assert.That(slots[1].IsDisguised || slots[1].IsEmpty, Is.True, "the small stack is used up first, freeing a slot");
            Assert.That(slots[0].Quantity, Is.EqualTo(10));
        }

        [Test]
        public void PackValidate_TheHostRefusesBadRequests()
        {
            var slots = InventoryRules.CreateEmpty(5);
            slots[0] = Stack(k_Eggs, 2);
            slots[1] = Stack(k_TofuBoxes, 1);
            slots[2] = Stack(k_Milk, 1);
            slots[3] = Stack(k_Eggs, 1, cover: 1);
            slots[4] = ItemStack.Create(k_Eggs, 1, 0.1); // spoiled at k_Now
            PackResult Check(int slot, int cover, bool atBench = true, float seconds = 10f) =>
                PackingRules.Validate(slots, slot, cover, k_CoverProducts, k_Wrappers, atBench, seconds, 6f, k_Now);

            Assert.That(Check(0, 0), Is.EqualTo(PackResult.Ok));
            Assert.That(Check(0, 0, atBench: false), Is.EqualTo(PackResult.NotAtBench));
            Assert.That(Check(0, 0, seconds: 2f), Is.EqualTo(PackResult.TooFast), "nobody nests a dozen eggs in 2 seconds");
            Assert.That(Check(0, 1), Is.EqualTo(PackResult.NoProduct), "eggs don't go in oat-milk cartons");
            Assert.That(Check(1, 0), Is.EqualTo(PackResult.NoProduct), "empty boxes can't be packed");
            Assert.That(Check(-1, 0), Is.EqualTo(PackResult.NoProduct));
            Assert.That(Check(2, 1), Is.EqualTo(PackResult.NoWrapper), "no oat-milk cartons carried");
            Assert.That(Check(3, 0), Is.EqualTo(PackResult.AlreadyWrapped));
            Assert.That(Check(4, 0), Is.EqualTo(PackResult.Spoiled));
            slots[1] = ItemStack.Empty;
            Assert.That(Check(0, 0), Is.EqualTo(PackResult.NoWrapper));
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
            Assert.That(DisguiseRules.CheckWrap(slots, 1, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.NeedWrappers),
                "milk can't go in tofu boxes");
            Assert.That(DisguiseRules.CheckWrap(slots, 0, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.AlreadyWrapped));
            Assert.That(DisguiseRules.CheckWrap(slots, 3, k_CoverProducts, k_Wrappers, k_Now, out _), Is.EqualTo(DisguiseRules.WrapCheck.NoCover),
                "the boxes themselves can't be packed");
        }

        [Test]
        public void CarryingWrappers_ProtectsNothing_UntilTheGoodsArePacked()
        {
            var slots = InventoryRules.CreateEmpty(3);
            slots[0] = Stack(k_Eggs, 1);
            slots[1] = Stack(k_TofuBoxes, 10);
            var protection = new[] { 1f, 1f }; // a perfect cover, if it were used

            Assert.That(SearchRules.CarriesUndisguised(slots, k_Contraband), Is.True, "boxes in the bag hide nothing");
            var unwrapped = (ItemStack[])slots.Clone();
            var outcome = SearchRules.Search(unwrapped, protection, () => 0f, k_Contraband);
            Assert.That(outcome.Caught, Is.True);
            Assert.That(outcome.UnitsFound, Is.EqualTo(1), "only the eggs are taken");
            Assert.That(unwrapped[1].Quantity, Is.EqualTo(10), "empty boxes are not confiscated");

            Assert.That(PackingRules.Apply(slots, 0, 0, k_TofuBoxes, 90, false, k_Now, m_Data.Catalog), Is.EqualTo(PackResult.Ok));
            Assert.That(SearchRules.CarriesUndisguised(slots, k_Contraband), Is.False);
            Assert.That(SearchRules.Search(slots, protection, () => 0.5f, k_Contraband).Caught, Is.False, "packed eggs pass");
        }

        // ---------------------------------------------------------------- packing scores

        [Test]
        public void MilkScore_RewardsAFullCleanStraightCarton()
        {
            var s = ScriptableObject.CreateInstance<PackingSettings>();
            var perfect = new MilkPack { Fill = s.TargetFill, SealCoverage = 1f, StampError = 0f };
            Assert.That(PackingRules.MilkScore(perfect, s), Is.EqualTo(100), "95 + a straight stamp");
            perfect.StampError = -1f;
            Assert.That(PackingRules.MilkScore(perfect, s), Is.EqualTo(95), "the stamp is optional");

            var underfilled = perfect;
            underfilled.Fill = s.TargetFill - s.FillTolerance - 0.1f; // 10% short beyond the tolerance
            Assert.That(PackingRules.MilkScore(underfilled, s), Is.EqualTo(70));
            var spilled = perfect;
            spilled.Spilled = 0.05f;
            Assert.That(PackingRules.MilkScore(spilled, s), Is.EqualTo(80));
            var crooked = perfect;
            crooked.Crooked = true;
            crooked.SealCoverage = 0.6f;
            Assert.That(PackingRules.MilkScore(crooked, s), Is.EqualTo(65), "95 - 20 crooked - 10 for a 40% open seal");
            var awful = new MilkPack { Fill = 0.2f, Spilled = 1f, Crooked = true, StampError = -1f };
            Assert.That(PackingRules.MilkScore(awful, s), Is.EqualTo(1), "never below 1");
            Object.DestroyImmediate(s);
        }

        [Test]
        public void EggScore_LosesForCracksDripsAndACrookedLabel()
        {
            var s = ScriptableObject.CreateInstance<PackingSettings>();
            Assert.That(PackingRules.EggScore(new EggPack(), s), Is.EqualTo(100));
            Assert.That(PackingRules.EggScore(new EggPack { Cracked = 2, UnwipedDrips = 1, LabelError = 0.5f }, s), Is.EqualTo(100 - 14 - 6 - 8),
                "7 per crack, 6 per unwiped drip, half of 15 for the label (rounded)");
            Assert.That(PackingRules.IsRuined(5, s), Is.False);
            Assert.That(PackingRules.IsRuined(6, s), Is.True, "six cracked eggs ruin the dozen");
            Object.DestroyImmediate(s);
        }

        [Test]
        public void Grades_PickTheHighestBandReached()
        {
            var s = ScriptableObject.CreateInstance<PackingSettings>();
            Assert.That(PackingRules.GradeFor(100, s).Name, Is.EqualTo("Flawless"));
            Assert.That(PackingRules.GradeFor(95, s).Line, Is.EqualTo("Flawless. Even the Ministry would eat this."));
            Assert.That(PackingRules.GradeFor(94, s).Name, Is.EqualTo("Neat"));
            Assert.That(PackingRules.GradeFor(60, s).Name, Is.EqualTo("Passable"));
            Assert.That(PackingRules.GradeFor(39, s).Line, Is.EqualTo("This tofu is leaking yolk."));
            Object.DestroyImmediate(s);
        }

        [Test]
        public void Practice_LoosensAfterEnoughUnits_AndTheWobbleStaysInRange()
        {
            var s = ScriptableObject.CreateInstance<PackingSettings>();
            Assert.That(PackingRules.PracticeScale(9, s), Is.EqualTo(1f));
            Assert.That(PackingRules.PracticeScale(10, s), Is.EqualTo(1.25f).Within(1e-4));
            Assert.That(PackingRules.WobbleError(0f, s), Is.EqualTo(0f));
            Assert.That(PackingRules.WobbleError(-s.WobbleDegrees, s), Is.EqualTo(1f));
            for (var t = 0f; t < 2f; t += 0.07f)
                Assert.That(Mathf.Abs(PackingRules.WobbleAngle(t, s)), Is.LessThanOrEqualTo(s.WobbleDegrees + 1e-3f));
            Object.DestroyImmediate(s);
        }

        [Test]
        public void PackQuality_ChangesHowWellACoverFoolsASearch()
        {
            m_Settings.LowPackQuality = 40;
            m_Settings.LowPackProtectionFactor = 0.5f;
            m_Settings.HighPackQuality = 85;
            m_Settings.HighPackProtectionBonus = 0.05f;
            Assert.That(PackingRules.QualityProtection(0.8f, 39, m_Settings), Is.EqualTo(0.4f).Within(1e-4), "sloppy packing is found more often");
            Assert.That(PackingRules.QualityProtection(0.8f, 70, m_Settings), Is.EqualTo(0.8f).Within(1e-4));
            Assert.That(PackingRules.QualityProtection(0.8f, 85, m_Settings), Is.EqualTo(0.85f).Within(1e-4), "great packing, a small bonus");
            Assert.That(PackingRules.QualityProtection(0.98f, 99, m_Settings), Is.EqualTo(1f), "capped");
            Assert.That(PackingRules.QualityProtection(0.8f, 10, null), Is.EqualTo(0.8f), "no settings, no change");

            // A roll of 0.6 passes a neat box (0.85) and a plain one (0.8), but not a sloppy one (0.4).
            var sloppy = InventoryRules.CreateEmpty(1);
            sloppy[0] = ItemStack.Create(k_Eggs, 1, 5.0, 1, 30);
            Assert.That(SearchRules.Search((ItemStack[])sloppy.Clone(), new[] { 0.8f }, () => 0.6f, k_Contraband, m_Settings).Caught, Is.True);
            var neat = InventoryRules.CreateEmpty(1);
            neat[0] = ItemStack.Create(k_Eggs, 1, 5.0, 1, 90);
            Assert.That(SearchRules.Search((ItemStack[])neat.Clone(), new[] { 0.8f }, () => 0.6f, k_Contraband, m_Settings).Caught, Is.False);

            // The checkpoint also notices sloppy packing (a lower protection means a higher chance).
            m_Settings.CheckpointBaseChance = 0f;
            m_Settings.CheckpointChancePerHeat = 0f;
            m_Settings.CheckpointChancePerDisguisedUnit = 0.1f;
            var neatChance = SearchRules.CheckpointChance(0f, neat, new[] { 0.8f }, m_Settings, null, k_Contraband);
            var sloppyChance = SearchRules.CheckpointChance(0f, sloppy, new[] { 0.8f }, m_Settings, null, k_Contraband);
            Assert.That(sloppyChance, Is.GreaterThan(neatChance));
        }

        [Test]
        public void WrapperBundles_CostMoreAtTheFarm()
        {
            Assert.That(DisguiseRules.BundleCost(1f, 10), Is.EqualTo(10), "garage crate");
            Assert.That(DisguiseRules.BundleCost(1.5f, 10), Is.EqualTo(15), "Granny Edda's mark-up");
            Assert.That(DisguiseRules.BundleCost(1.25f, 10), Is.EqualTo(12), "rounded to whole dollars");
            Assert.That(DisguiseRules.BundleCost(1.5f, 0), Is.EqualTo(0));
            Assert.That(DisguiseRules.BundleCost(-2f, 10), Is.EqualTo(0), "never pays you");
        }

        [Test]
        public void LeavingThePackingView_RestoresThePose_UnlessThePlayerWasMovedAway()
        {
            var bench = new Vector3(19.6f, 0.06f, 3.8f);
            Assert.That(PackingRules.ShouldRestorePose(bench, bench, 2.5f), Is.True, "Esc or a finished pack: back by the bench");
            Assert.That(PackingRules.ShouldRestorePose(bench, bench + new Vector3(1.5f, 0f, 0.4f), 2.5f), Is.True,
                "nudged (or pushed into a wall): put back exactly");
            Assert.That(PackingRules.ShouldRestorePose(bench, new Vector3(-50f, 0f, 40f), 2.5f), Is.False, "hauled to jail: stay there");
            Assert.That(PackingRules.ShouldRestorePose(bench, bench + new Vector3(0f, 0f, -9f), 2.5f), Is.False, "sent to bed: stay there");
        }

        [Test]
        public void ItemStack_QualityOnlyForPackedGoods_AndOldSavesCountAsPassable()
        {
            Assert.That(ItemStack.Create(k_Eggs, 1, 5.0, 0, 90).Quality, Is.EqualTo(0), "plain goods have no packing quality");
            var legacy = ItemStack.Create(k_Eggs, 1, 5.0, 1);
            Assert.That(legacy.PackQuality, Is.EqualTo(ItemStack.LegacyQuality));
            Assert.That(ItemStack.Create(k_Eggs, 1, 5.0, 1, 90).PackQuality, Is.EqualTo(90));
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
