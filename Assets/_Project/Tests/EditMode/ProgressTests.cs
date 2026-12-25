using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.8: reputation and ranks, Big Ron's loan, upgrades, whey, powder packing, dust and save migration.</summary>
    public class ProgressTests
    {
        [TestCase(0, false, false)]
        [TestCase(1, false, false)]
        [TestCase(2, false, true)]
        [TestCase(1, true, true)]
        public void MapleHeights_UnlocksAtSupplierAndStaysOpen(int rank, bool unlocked, bool expected)
        {
            Assert.AreEqual(expected, ProgressRules.OpensMapleHeights(rank, unlocked));
        }

        ProgressSettings m_Settings;
        readonly List<Object> m_Created = new List<Object>();

        T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            m_Created.Add(asset);
            return asset;
        }

        UpgradeDefinition Upgrade(UpgradeEffect effect, int cost, int rank, bool loan, float value = 1f)
        {
            var upgrade = Create<UpgradeDefinition>();
            upgrade.Effect = effect;
            upgrade.Cost = cost;
            upgrade.RequiredRank = rank;
            upgrade.RequiresLoanPaid = loan;
            upgrade.Value = value;
            return upgrade;
        }

        [SetUp]
        public void SetUp()
        {
            m_Settings = Create<ProgressSettings>();
            m_Settings.Ranks = new List<RankDefinition>
            {
                new RankDefinition { Name = "Scrawny", Threshold = 0 },
                new RankDefinition { Name = "Hustler", Threshold = 60 },
                new RankDefinition { Name = "Supplier", Threshold = 200 },
            };
            m_Settings.Upgrades = new List<UpgradeDefinition>
            {
                Upgrade(UpgradeEffect.Fridge, 150, 0, true, 0.5f),
                Upgrade(UpgradeEffect.Backpack, 200, 0, true, 2f),
                Upgrade(UpgradeEffect.Lookout, 180, 1, false),
                Upgrade(UpgradeEffect.PackingSpot, 220, 1, false),
                Upgrade(UpgradeEffect.Permit, 350, 2, false),
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in m_Created)
                Object.DestroyImmediate(asset);
            m_Created.Clear();
        }

        // ---------------------------------------------------------------- ranks

        [TestCase(0, 0)]
        [TestCase(59, 0)]
        [TestCase(60, 1)]
        [TestCase(199, 1)]
        [TestCase(200, 2)]
        [TestCase(5000, 2)]
        public void RankFor_UsesThresholds(int reputation, int rank) =>
            Assert.AreEqual(rank, ProgressRules.RankFor(reputation, m_Settings.Ranks));

        [Test]
        public void RankProgress_IsShareOfTheCurrentRank()
        {
            Assert.AreEqual(0.5f, ProgressRules.RankProgress(30, m_Settings.Ranks), 0.001f);
            Assert.AreEqual(0.5f, ProgressRules.RankProgress(130, m_Settings.Ranks), 0.001f);
            Assert.AreEqual(1f, ProgressRules.RankProgress(250, m_Settings.Ranks));
            Assert.AreEqual(60, ProgressRules.NextThreshold(10, m_Settings.Ranks));
            Assert.AreEqual(-1, ProgressRules.NextThreshold(250, m_Settings.Ranks));
        }

        [Test]
        public void DealReputation_RewardsOnTimeWellPackedHappyDeals()
        {
            var s = m_Settings;
            Assert.AreEqual(s.DealReputation, ProgressRules.DealReputation(true, 0, -2, 0, 0, s));
            Assert.AreEqual(s.DealReputation + s.OnTimeReputation, ProgressRules.DealReputation(false, 60, 0, 0, 0, s));
            Assert.AreEqual(s.DealReputation + s.OnTimeReputation + s.WellPackedReputation + s.HappyCustomerReputation,
                ProgressRules.DealReputation(false, s.WellPackedQuality, 3, 0, 0, s));
        }

        [TestCase(-50, 0, 0)]
        [TestCase(19, 0, 0)]
        [TestCase(20, 1, 1)]
        [TestCase(79, 3, 3)]
        [TestCase(80, 4, 3)]
        [TestCase(160, 8, 3)]
        [TestCase(5000, 8, 3)]
        public void Reputation_FollowsTheSizeOfTheSale(int paid, int order, int street)
        {
            var s = m_Settings;
            (s.DollarsPerReputation, s.MostSizeReputation, s.MostStreetSizeReputation, s.DoubleSizeRank) = (20, 8, 3, 4);
            Assert.AreEqual(s.DealReputation + order, ProgressRules.DealReputation(true, 0, -2, paid, 3, s), "a late, loose order still counts for its size");
            Assert.AreEqual(s.DealReputation + 2 * order, ProgressRules.DealReputation(true, 0, -2, paid, 4, s), "a Kingpin's orders count double");
            Assert.AreEqual(s.StreetSaleReputation + street, ProgressRules.StreetReputation(paid, s));
        }

        [Test]
        public void Reputation_NeverDropsBelowZero()
        {
            Assert.AreEqual(0, ProgressRules.AddReputation(5, -m_Settings.ArrestReputationLoss));
            Assert.AreEqual(12, ProgressRules.AddReputation(20, -8));
        }

        [Test]
        public void PackedQuality_IsTheWorstUnitTakenAndZeroWhenUnpacked()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = ItemStack.Create(0, 2, 5.0, 1, 95);
            slots[1] = ItemStack.Create(0, 2, 3.0, 1, 70); // spoils first: taken first
            Assert.AreEqual(70, ProgressRules.PackedQuality(slots, 0, 2, 1.0));
            Assert.AreEqual(70, ProgressRules.PackedQuality(slots, 0, 3, 1.0));
            slots[1] = ItemStack.Create(0, 2, 3.0, 0, 0); // unpacked
            Assert.AreEqual(0, ProgressRules.PackedQuality(slots, 0, 1, 1.0));
            Assert.AreEqual(-1, ProgressRules.PackedQuality(slots, 0, 9, 1.0));
        }

        // ---------------------------------------------------------------- Big Ron's loan

        [Test]
        public void LoanPayment_NeverMoreThanOwedOrHeld()
        {
            Assert.AreEqual(50, ProgressRules.LoanPayment(500, 300, 50));
            Assert.AreEqual(300, ProgressRules.LoanPayment(500, 300, 1000));
            Assert.AreEqual(120, ProgressRules.LoanPayment(120, 300, 500));
            Assert.AreEqual(0, ProgressRules.LoanPayment(500, 0, 50));
            Assert.AreEqual(0, ProgressRules.LoanPayment(0, 300, 50));
            Assert.AreEqual(0, ProgressRules.LoanPayment(500, 300, -5));
        }

        [Test]
        public void Deadline_NotMissedBeforeTheDueDayEnds()
        {
            var result = ProgressRules.CheckDeadline(6, 500, 7, m_Settings);
            Assert.IsFalse(result.Missed);
            Assert.AreEqual(500, result.Owed);
            Assert.AreEqual(7, result.DueDay);
        }

        [Test]
        public void Deadline_MissedAddsInterestAndExtends_NeverGameOver()
        {
            m_Settings.LateInterestPercent = 10f;
            m_Settings.ExtensionDays = 3;
            var result = ProgressRules.CheckDeadline(7, 455, 7, m_Settings);
            Assert.IsTrue(result.Missed);
            Assert.AreEqual(46, result.Interest); // 10% rounded up
            Assert.AreEqual(501, result.Owed);
            Assert.AreEqual(10, result.DueDay);
            // A tiny debt still costs at least a dollar.
            Assert.AreEqual(1, ProgressRules.CheckDeadline(7, 3, 7, m_Settings).Interest);
        }

        [Test]
        public void Deadline_PaidOffLoanIsNeverMissed() =>
            Assert.IsFalse(ProgressRules.CheckDeadline(30, 0, 7, m_Settings).Missed);

        [Test]
        public void DaysLeft_CountsToday()
        {
            Assert.AreEqual(7, ProgressRules.DaysLeft(1, 7));
            Assert.AreEqual(1, ProgressRules.DaysLeft(7, 7));
            Assert.AreEqual(0, ProgressRules.DaysLeft(8, 7));
        }

        [Test]
        public void GuiltTrip_FillsInAmountAndDay()
        {
            m_Settings.GuiltTrips = new[] { "First: ${owed} by {day}.", "Second: ${owed} by {day}." };
            Assert.AreEqual("First: $550 by 10.", ProgressRules.GuiltTrip(m_Settings, 1, 550, 10));
            Assert.AreEqual("Second: $605 by 13.", ProgressRules.GuiltTrip(m_Settings, 2, 605, 13));
            Assert.AreEqual("First: $1 by 2.", ProgressRules.GuiltTrip(m_Settings, 3, 1, 2));
        }

        // ---------------------------------------------------------------- upgrades

        [Test]
        public void CanBuy_ChecksOwnedLoanRankAndCash()
        {
            var u = m_Settings.Upgrades;
            Assert.AreEqual(UpgradeResult.LoanNotPaid, ProgressRules.CanBuy(u, 0, 0, 2, false, 9999));
            Assert.AreEqual(UpgradeResult.Ok, ProgressRules.CanBuy(u, 0, 0, 0, true, 150));
            Assert.AreEqual(UpgradeResult.NotEnoughMoney, ProgressRules.CanBuy(u, 0, 0, 0, true, 149));
            Assert.AreEqual(UpgradeResult.AlreadyOwned, ProgressRules.CanBuy(u, 0, ProgressRules.WithUpgrade(0, 0), 0, true, 9999));
            Assert.AreEqual(UpgradeResult.RankTooLow, ProgressRules.CanBuy(u, 2, 0, 0, false, 9999));
            Assert.AreEqual(UpgradeResult.Ok, ProgressRules.CanBuy(u, 2, 0, 1, false, 180));
            Assert.AreEqual(UpgradeResult.RankTooLow, ProgressRules.CanBuy(u, 4, 0, 1, true, 9999));
            Assert.AreEqual(UpgradeResult.Unknown, ProgressRules.CanBuy(u, 9, 0, 2, true, 9999));
            Assert.AreEqual(UpgradeResult.Unknown, ProgressRules.CanBuy(u, -1, 0, 2, true, 9999));
        }

        [Test]
        public void UpgradeEffects_FollowTheOwnedMask()
        {
            var u = m_Settings.Upgrades;
            Assert.AreEqual(0.25f, ProgressRules.FridgeRate(0.25f, 0, u), 0.0001f);
            Assert.AreEqual(0, ProgressRules.ExtraBackpackSlots(0, u));
            Assert.IsFalse(ProgressRules.Has(0, u, UpgradeEffect.Lookout));

            var mask = ProgressRules.WithUpgrade(ProgressRules.WithUpgrade(ProgressRules.WithUpgrade(0, 0), 1), 2);
            Assert.AreEqual(0.125f, ProgressRules.FridgeRate(0.25f, mask, u), 0.0001f);
            Assert.AreEqual(2, ProgressRules.ExtraBackpackSlots(mask, u));
            Assert.IsTrue(ProgressRules.Has(mask, u, UpgradeEffect.Lookout));
            Assert.IsFalse(ProgressRules.Has(mask, u, UpgradeEffect.Permit));
        }

        [Test]
        public void BetterFridge_KeepsTheFreshDaysLeft()
        {
            // 2 fresh days left at the old fridge speed become 4 days of game time at half the speed.
            var spoilAt = Spoilage.Rebase(10.0 + 2.0 / 0.25, 10.0, 0.25f, 0.125f);
            Assert.AreEqual(10.0 + 2.0 / 0.125, spoilAt, 0.0001);
        }

        [Test]
        public void Permit_OncePerDay()
        {
            Assert.IsFalse(ProgressRules.PermitReady(false, -1, 3));
            Assert.IsTrue(ProgressRules.PermitReady(true, -1, 3));
            Assert.IsFalse(ProgressRules.PermitReady(true, 3, 3));
            Assert.IsTrue(ProgressRules.PermitReady(true, 3, 4));
        }

        // ---------------------------------------------------------------- whey

        [Test]
        public void WheyOrders_OnlyOnceUnlocked()
        {
            using var data = new EconomyTestData();
            var whey = Create<ProductDefinition>();
            whey.DisplayName = "Whey protein";
            whey.BaseSellPrice = 48;
            whey.ShelfLifeDays = 10000f;
            data.Catalog.Products.Add(whey);
            var sales = Create<SalesSettings>();
            var gymBro = Create<CustomerDefinition>();
            gymBro.WantedProducts = new List<ProductDefinition> { whey };
            gymBro.MinQuantity = gymBro.MaxQuantity = 1;
            gymBro.BudgetPerOrder = 200;

            System.Predicate<ProductDefinition> locked = p => p != whey;
            Assert.IsFalse(SalesRules.TryCreateOrder(1, 0, gymBro, data.Catalog, 1.3, -1, sales, 0f, 0f, 0.5f, 0f, out _, locked));
            Assert.IsTrue(SalesRules.TryCreateOrder(1, 0, gymBro, data.Catalog, 1.3, -1, sales, 0f, 0f, 0.5f, 0f, out var order));
            Assert.AreEqual(data.Catalog.IndexOf(whey), order.ProductIndex);

            // A customer who wants eggs and whey orders eggs while whey is locked, whatever the roll.
            gymBro.WantedProducts.Add(data.Eggs);
            for (var roll = 0f; roll <= 1f; roll += 0.1f)
            {
                Assert.IsTrue(SalesRules.TryCreateOrder(1, 0, gymBro, data.Catalog, 1.3, -1, sales, roll, 0f, 0.5f, 0f, out order, locked));
                Assert.AreEqual(EconomyTestData.EggsIndex, order.ProductIndex);
            }
        }

        [Test]
        public void Whey_PaysMoreAndNeverSpoils()
        {
            using var data = new EconomyTestData();
            var whey = Create<ProductDefinition>();
            whey.BuyPrice = 20;
            whey.BaseSellPrice = 48;
            whey.ShelfLifeDays = 10000f;
            whey.HeatWeight = 2f;
            Assert.IsTrue(whey.NeverSpoils);
            Assert.IsFalse(data.Eggs.NeverSpoils);
            Assert.Greater(whey.BaseSellPrice - whey.BuyPrice, data.Eggs.BaseSellPrice - data.Eggs.BuyPrice);
            var street = Create<StreetSaleSettings>();
            Assert.Greater(StreetSaleRules.TotalPrice(whey, PriceTier.Fair, 1, street), StreetSaleRules.TotalPrice(data.Eggs, PriceTier.Fair, 1, street));
            // A month on, a tub bought today is still fresh.
            var spoilAt = Spoilage.SpoilTimeForNew(1.0, whey.ShelfLifeDays, 1f);
            Assert.IsFalse(Spoilage.IsSpoiled(ItemStack.Create(0, 1, spoilAt), 31.0));
        }

        // ---------------------------------------------------------------- powder packing and dust

        [Test]
        public void PowderScore_PerfectBagIsFlawless()
        {
            var s = Create<PackingSettings>();
            var perfect = new PowderPack { Grams = s.TargetGrams, Spilled = 0f, SealCoverage = 1f, LabelError = 0f };
            Assert.AreEqual(100, PackingRules.PowderScore(perfect, s));
            var withinTolerance = perfect;
            withinTolerance.Grams = s.TargetGrams + s.GramsTolerance;
            Assert.AreEqual(100, PackingRules.PowderScore(withinTolerance, s));
        }

        [Test]
        public void PowderScore_LosesForWeightSpillSealAndLabel()
        {
            var s = Create<PackingSettings>();
            var perfect = new PowderPack { Grams = s.TargetGrams, SealCoverage = 1f };
            var heavy = perfect;
            heavy.Grams = s.TargetGrams + s.GramsTolerance + 40f;
            Assert.AreEqual(100 - Mathf.RoundToInt(40f * s.PenaltyPerGramOff), PackingRules.PowderScore(heavy, s));
            var spilled = perfect;
            spilled.Spilled = 20f;
            Assert.AreEqual(100 - Mathf.RoundToInt(20f * s.PenaltyPerGramSpilled), PackingRules.PowderScore(spilled, s));
            var open = perfect;
            open.SealCoverage = 0.5f;
            Assert.AreEqual(100 - Mathf.RoundToInt(0.5f * s.PowderSealPenalty), PackingRules.PowderScore(open, s));
            var crooked = perfect;
            crooked.LabelError = 1f;
            Assert.AreEqual(100 - Mathf.RoundToInt(s.PowderLabelPenalty), PackingRules.PowderScore(crooked, s));
            var disaster = new PowderPack { Grams = 0f, Spilled = 500f, SealCoverage = 0f, LabelError = 1f };
            Assert.AreEqual(1, PackingRules.PowderScore(disaster, s));
        }

        [Test]
        public void Dust_FromABigSpillUntilItWearsOff()
        {
            m_Settings.DustSpillGrams = 15f;
            m_Settings.DustHours = 4f;
            Assert.IsFalse(ProgressRules.MakesDusty(0f, m_Settings));
            Assert.IsFalse(ProgressRules.MakesDusty(14.9f, m_Settings));
            Assert.IsTrue(ProgressRules.MakesDusty(15f, m_Settings));
            var until = ProgressRules.DustUntil(2.5, m_Settings);
            Assert.IsTrue(ProgressRules.IsDusty(2.5 + 3.9 / 24.0, until));
            Assert.IsFalse(ProgressRules.IsDusty(2.5 + 4.1 / 24.0, until));
        }

        // ---------------------------------------------------------------- saves

        [Test]
        public void Version2Save_LoadsAndGetsTheLoan()
        {
            var v2 = "{\"Version\":2,\"Time\":8.3,\"Cash\":420,\"Players\":[],\"VendorTrust\":[3]}";
            var data = SaveRules.FromJson(v2);
            Assert.IsNotNull(data);
            Assert.AreEqual(2, data.Version);
            Assert.AreEqual(420, data.Cash);
            Assert.AreEqual(0, data.Reputation);
            Assert.AreEqual(0, data.Upgrades);

            var owed = data.LoanOwed;
            var due = data.LoanDueDay;
            ProgressRules.MigrateLoan(data.Version, GameClock.DayNumber(data.Time), m_Settings, ref owed, ref due);
            Assert.AreEqual(m_Settings.LoanAmount, owed);
            Assert.AreEqual(11, due); // saved on day 9: three days to pay, counting today
            Assert.AreEqual(3, ProgressRules.DaysLeft(9, due));

            // An early save keeps the normal deadline.
            owed = 0;
            due = 0;
            ProgressRules.MigrateLoan(2, 2, m_Settings, ref owed, ref due);
            Assert.AreEqual(m_Settings.LoanDueDay, due);
        }

        [Test]
        public void Version3Save_KeepsProgress()
        {
            var data = new SaveData { Reputation = 77, LoanOwed = 120, LoanDueDay = 7, Upgrades = 5, PermitUsedDay = 4, DmitriTexted = true };
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.AreEqual(SaveData.CurrentVersion, loaded.Version);
            Assert.AreEqual(77, loaded.Reputation);
            Assert.AreEqual(5, loaded.Upgrades);
            Assert.IsTrue(loaded.DmitriTexted);
            var owed = loaded.LoanOwed;
            var due = loaded.LoanDueDay;
            ProgressRules.MigrateLoan(loaded.Version, 3, m_Settings, ref owed, ref due);
            Assert.AreEqual(120, owed);
            Assert.AreEqual(7, due);
        }

        [Test]
        public void FutureSave_IsRefused() =>
            Assert.IsNull(SaveRules.FromJson("{\"Version\":99,\"Cash\":1}"));
    }
}
