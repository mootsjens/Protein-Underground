using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Progress;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>The Cashless Wellness Act (dirty cash and clean NutriPay money) and the Suds &amp; Duds laundrette.</summary>
    public class LaundryTests
    {
        [Test]
        public void LegalPriceUsesNutriPayFirst()
        {
            Assert.IsTrue(MoneyRules.TryLegal(80, 100, 0, 0.5f, out var pay));
            Assert.AreEqual(80, pay.Clean);
            Assert.AreEqual(0, pay.Dirty);
            Assert.IsFalse(pay.UsedCash);
        }

        [Test]
        public void TheRestIsPaidInCashAtTheSurcharge()
        {
            Assert.IsTrue(MoneyRules.TryLegal(100, 40, 200, 0.5f, out var pay));
            Assert.AreEqual(40, pay.Clean);
            Assert.AreEqual(60, pay.CashShare);
            Assert.AreEqual(90, pay.Dirty);
            Assert.IsTrue(pay.UsedCash);
        }

        [Test]
        public void ALegalPriceFailsWhenCashCannotCoverTheSurcharge()
        {
            Assert.IsFalse(MoneyRules.TryLegal(100, 0, 149, 0.5f, out _));
            Assert.IsTrue(MoneyRules.TryLegal(100, 0, 150, 0.5f, out _));
            Assert.AreEqual(100, MoneyRules.LegalPower(0, 150, 0.5f));
            Assert.AreEqual(99, MoneyRules.LegalPower(0, 149, 0.5f));
            Assert.AreEqual(140, MoneyRules.LegalPower(40, 150, 0.5f));
        }

        [Test]
        public void LaunderingBeatsPayingCash()
        {
            // $100 of clean money costs $118 of dirty cash through the machines, and $200 at the till.
            const float cut = 0.15f;
            var washed = 118;
            Assert.That(LaundryRules.CleanFrom(washed, cut), Is.GreaterThanOrEqualTo(100));
            var settings = ScriptableObject.CreateInstance<GameSettings>();
            Assert.That(MoneyRules.CashFor(100, settings.CashSurcharge), Is.EqualTo(200));
        }

        [Test]
        public void ShopkeepersRefuseCashFromPlayersWithTheCopsOnThem()
        {
            var settings = ScriptableObject.CreateInstance<GameSettings>();
            Assert.IsTrue(MoneyRules.TakesCash(49f, settings.CashRefusedHeat));
            Assert.IsFalse(MoneyRules.TakesCash(50f, settings.CashRefusedHeat));
            // Refused cash leaves only the NutriPay money to spend.
            Assert.AreEqual(40, MoneyRules.LegalPower(40, 300, 1f, false));
            Assert.AreEqual(190, MoneyRules.LegalPower(40, 300, 1f, true));
        }

        [Test]
        public void FinesTakeCleanMoneyFirstAndNeverMoreThanThereIs()
        {
            var pay = MoneyRules.Official(100, 30, 50);
            Assert.AreEqual(30, pay.Clean);
            Assert.AreEqual(50, pay.Dirty);
            pay = MoneyRules.Official(60, 100, 50);
            Assert.AreEqual(60, pay.Clean);
            Assert.AreEqual(0, pay.Dirty);
        }

        [Test]
        public void PayingCashAtALegalShopAddsHeat()
        {
            Assert.AreEqual(0f, MoneyRules.CashHeat(0, 3f));
            Assert.AreEqual(5f, MoneyRules.CashHeat(100, 3f), 1e-4f);
        }

        [Test]
        public void BigRonsLoanIsHalfClean()
        {
            Assert.AreEqual((150, 150), MoneyRules.SplitLoan(300, 0.5f));
            Assert.AreEqual((0, 0), MoneyRules.SplitLoan(0, 0.5f));
        }

        [Test]
        public void ARaidBagsAShareOfTheDirtyCash()
        {
            Assert.AreEqual(45, MoneyRules.Seized(300, 0.15f));
            Assert.AreEqual(0, MoneyRules.Seized(0, 0.3f));
        }

        [Test]
        public void AMachineWashesThenIsDone()
        {
            var load = new LaundryLoad { Dirty = 200, ReadyAt = LaundryRules.ReadyAt(1.0, 2f) };
            Assert.AreEqual(MachineState.Empty, LaundryRules.State(default, 1.0));
            Assert.AreEqual(MachineState.Washing, LaundryRules.State(load, 1.0 + 1.0 / 24.0));
            Assert.AreEqual(MachineState.Done, LaundryRules.State(load, 1.0 + 2.0 / 24.0));
            Assert.AreEqual(170, LaundryRules.CleanFrom(200, 0.15f));
            Assert.AreEqual(30, LaundryRules.Cut(200, 0.15f));
        }

        [Test]
        public void OneLoadHoldsAtMostTheMaximum()
        {
            Assert.AreEqual(250, LaundryRules.LoadSize(900, 250));
            Assert.AreEqual(40, LaundryRules.LoadSize(40, 250));
            Assert.AreEqual(0, LaundryRules.LoadSize(0, 250));
        }

        [Test]
        public void WashingPastTheDailyTakingsAddsHeatOnlyForTheOverage()
        {
            Assert.AreEqual(0f, LaundryRules.OverLimitHeat(0, 250, 600, 20f));
            Assert.AreEqual(0f, LaundryRules.OverLimitHeat(350, 250, 600, 20f));
            Assert.AreEqual(5f, LaundryRules.OverLimitHeat(500, 200, 600, 20f), 1e-4f);
            Assert.AreEqual(12.5f, LaundryRules.OverLimitHeat(700, 250, 600, 20f), 1e-4f);
        }

        [Test]
        public void TheMoneyAndTheMachinesAreSaved()
        {
            var data = new SaveData { Cash = 120, CleanCash = 340, LaundryDay = 3, LaundryWashedToday = 250 };
            data.LaundryLoads.Add(new LaundryLoad { Dirty = 250, ReadyAt = 2.6 });
            data.LaundryLoads.Add(default);
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(340, loaded.CleanCash);
            Assert.AreEqual(2, loaded.LaundryLoads.Count);
            Assert.AreEqual(250, loaded.LaundryLoads[0].Dirty);
            Assert.AreEqual(2.6, loaded.LaundryLoads[0].ReadyAt, 1e-9);
            Assert.IsTrue(loaded.LaundryLoads[1].IsEmpty);
            Assert.AreEqual(250, loaded.LaundryWashedToday);
        }

        [Test]
        public void AnOlderSaveHasNoCleanMoneyAndEmptyMachines()
        {
            var loaded = JsonUtility.FromJson<SaveData>("{\"Version\":29,\"Cash\":500}");
            Assert.AreEqual(500, loaded.Cash);
            Assert.AreEqual(0, loaded.CleanCash);
            Assert.AreEqual(0, loaded.LaundryLoads.Count);
        }

        [Test]
        public void ASaveFromBeforeTheLaundretteReachedMainLoadsWithNoCleanMoney()
        {
            // Version 31 saves (snitching, on main before the laundrette) have no clean-money fields.
            var loaded = SaveRules.FromJson("{\"Version\":31,\"Cash\":420}");
            Assert.IsNotNull(loaded);
            Assert.AreEqual(420, loaded.Cash);
            Assert.AreEqual(0, loaded.CleanCash);
            Assert.AreEqual(0, loaded.LaundryLoads.Count);
            Assert.That(SaveData.CurrentVersion, Is.GreaterThanOrEqualTo(32));
        }

        [Test]
        public void BlackMarketUpgradesTakeCashAndTheRestNutriPay()
        {
            UpgradeDefinition Load(string id) => AssetDatabase.LoadAssetAtPath<UpgradeDefinition>($"Assets/_Project/Data/Progress/Upgrade_{id}.asset");
            foreach (var id in new[] { "forged_permit", "lookout", "chem_lab" })
                Assert.IsTrue(Load(id).BlackMarket, id);
            foreach (var id in new[] { "garage", "south_workshop", "west_hall", "east_depot", "home_fridge", "decor_plant" })
                Assert.IsFalse(Load(id).BlackMarket, id);
        }

        [Test]
        public void CanBuyChecksTheRightMoney()
        {
            var legal = ScriptableObject.CreateInstance<UpgradeDefinition>();
            legal.Cost = 100;
            var shady = ScriptableObject.CreateInstance<UpgradeDefinition>();
            shady.Cost = 100;
            shady.BlackMarket = true;
            var list = new List<UpgradeDefinition> { legal, shady };
            Assert.IsTrue(ProgressRules.IsBlackMarket(list, 1));
            Assert.IsFalse(ProgressRules.IsBlackMarket(list, 0));
            Assert.IsFalse(ProgressRules.IsBlackMarket(list, 5));
        }
    }
}
