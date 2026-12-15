using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.9: hired runners. Offers, hiring limits, wages and quitting, fridge pick-ups, searches, skimming, saves.</summary>
    public class RunnerTests
    {
        const double k_Now = 2.4; // day 3, about 09:36
        static readonly bool[] k_Contraband = { true, true };

        RunnerSettings m_Settings;
        EconomyTestData m_Data;
        readonly List<Object> m_Created = new List<Object>();

        CustomerDefinition Customer(float speed = 0.5f, float stealth = 0.5f, float honesty = 0.8f, int wage = 25, int fee = 0)
        {
            var c = ScriptableObject.CreateInstance<CustomerDefinition>();
            c.CanRun = true;
            c.RunnerSpeed = speed;
            c.RunnerStealth = stealth;
            c.RunnerHonesty = honesty;
            c.RunnerWage = wage;
            c.RunnerSigningFee = fee;
            m_Created.Add(c);
            return c;
        }

        [SetUp]
        public void SetUp()
        {
            m_Settings = ScriptableObject.CreateInstance<RunnerSettings>();
            m_Created.Add(m_Settings);
            m_Data = new EconomyTestData();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in m_Created)
                Object.DestroyImmediate(asset);
            m_Created.Clear();
            m_Data.Dispose();
        }

        // ---------------------------------------------------------------- offers and hiring

        [Test]
        public void Offer_NeedsAKnownLoyalCustomer_AtHustler_Once()
        {
            var c = Customer();
            Assert.That(RunnerRules.ShouldOffer(c, true, 60, 1, false, false, m_Settings), Is.True);
            Assert.That(RunnerRules.ShouldOffer(c, true, 59, 1, false, false, m_Settings), Is.False, "not loyal enough");
            Assert.That(RunnerRules.ShouldOffer(c, true, 90, 0, false, false, m_Settings), Is.False, "a Scrawny crew gets no offers");
            Assert.That(RunnerRules.ShouldOffer(c, false, 90, 1, false, false, m_Settings), Is.False, "strangers don't offer");
            Assert.That(RunnerRules.ShouldOffer(c, true, 90, 1, true, false, m_Settings), Is.False, "offers once");
            Assert.That(RunnerRules.ShouldOffer(c, true, 90, 1, false, true, m_Settings), Is.False, "already working for you");
            c.CanRun = false;
            Assert.That(RunnerRules.ShouldOffer(c, true, 90, 1, false, false, m_Settings), Is.False);
        }

        [Test]
        public void MaxRunners_ByRank()
        {
            Assert.That(RunnerRules.MaxRunners(0, m_Settings), Is.EqualTo(0));
            Assert.That(RunnerRules.MaxRunners(1, m_Settings), Is.EqualTo(1));
            Assert.That(RunnerRules.MaxRunners(2, m_Settings), Is.EqualTo(2));
            Assert.That(RunnerRules.MaxRunners(3, m_Settings), Is.EqualTo(3), "0.1.32: Distributor");
            Assert.That(RunnerRules.MaxRunners(4, m_Settings), Is.EqualTo(4), "Kingpin");
            Assert.That(RunnerRules.MaxRunners(9, m_Settings), Is.EqualTo(4), "ranks past the table use the last entry");
            Assert.That(RunnerRules.MaxRunners(-1, m_Settings), Is.EqualTo(0));
        }

        [Test]
        public void CanHire_ChecksInOrder()
        {
            var c = Customer(fee: 20);
            Assert.That(RunnerRules.CanHire(c, true, false, 0, 1, 20, m_Settings), Is.EqualTo(HireResult.Ok));
            Assert.That(RunnerRules.CanHire(c, false, false, 0, 1, 20, m_Settings), Is.EqualTo(HireResult.NotOffered));
            Assert.That(RunnerRules.CanHire(c, true, true, 1, 1, 20, m_Settings), Is.EqualTo(HireResult.AlreadyHired));
            Assert.That(RunnerRules.CanHire(c, true, false, 0, 0, 20, m_Settings), Is.EqualTo(HireResult.RankTooLow));
            Assert.That(RunnerRules.CanHire(c, true, false, 1, 1, 20, m_Settings), Is.EqualTo(HireResult.CrewFull));
            Assert.That(RunnerRules.CanHire(c, true, false, 1, 2, 20, m_Settings), Is.EqualTo(HireResult.Ok), "Supplier: two runners");
            Assert.That(RunnerRules.CanHire(c, true, false, 2, 2, 999, m_Settings), Is.EqualTo(HireResult.CrewFull));
            Assert.That(RunnerRules.CanHire(c, true, false, 0, 1, 19, m_Settings), Is.EqualTo(HireResult.NotEnoughMoney));
            Assert.That(RunnerRules.CanHire(null, true, false, 0, 1, 20, m_Settings), Is.EqualTo(HireResult.Unknown));
        }

        [Test]
        public void OfferBits_SetAndClear()
        {
            var mask = RunnerRules.WithBit(0, 3);
            mask = RunnerRules.WithBit(mask, 7);
            Assert.That(RunnerRules.HasBit(mask, 3) && RunnerRules.HasBit(mask, 7), Is.True);
            Assert.That(RunnerRules.HasBit(mask, 4), Is.False);
            mask = RunnerRules.WithoutBit(mask, 3);
            Assert.That(RunnerRules.HasBit(mask, 3), Is.False);
            Assert.That(RunnerRules.WithBit(mask, 70), Is.EqualTo(mask), "out of range is ignored");
        }

        [Test]
        public void SuspicionKeys_DontClashWithClients()
        {
            var key = RunnerRules.SuspicionKey(5);
            Assert.That(RunnerRules.IsRunnerKey(key), Is.True);
            Assert.That(RunnerRules.IsRunnerKey(0UL) || RunnerRules.IsRunnerKey(12345UL), Is.False);
            Assert.That(RunnerRules.CustomerFromKey(key), Is.EqualTo(5));
        }

        // ---------------------------------------------------------------- wages

        [Test]
        public void Wage_PaidFromTheTin()
        {
            var tin = 60;
            var outcome = RunnerRules.PayWage(ref tin, 25, 2, m_Settings);
            Assert.That(outcome.Paid, Is.True);
            Assert.That(outcome.UnpaidDays, Is.EqualTo(0), "a paid day resets the streak");
            Assert.That(tin, Is.EqualTo(35));
        }

        [Test]
        public void Wage_Unpaid_RefusesThenQuitsAfterThreeDays()
        {
            var tin = 10;
            var day1 = RunnerRules.PayWage(ref tin, 25, 0, m_Settings);
            Assert.That(day1.Paid || day1.Quits, Is.False);
            Assert.That(tin, Is.EqualTo(10), "a short tin pays nothing");
            var day2 = RunnerRules.PayWage(ref tin, 25, day1.UnpaidDays, m_Settings);
            Assert.That(day2.Quits, Is.False);
            var day3 = RunnerRules.PayWage(ref tin, 25, day2.UnpaidDays, m_Settings);
            Assert.That(day3.UnpaidDays, Is.EqualTo(3));
            Assert.That(day3.Quits, Is.True);
        }

        [Test]
        public void TomorrowsWages_AddUp()
        {
            Assert.That(RunnerRules.TotalWages(new[] { 25, 40, -5 }), Is.EqualTo(65));
            Assert.That(RunnerRules.TotalWages(new int[0]), Is.EqualTo(0));
        }

        // ---------------------------------------------------------------- jobs

        [Test]
        public void WalkSpeed_GrowsWithTheTrait()
        {
            Assert.That(RunnerRules.WalkSpeed(1f, m_Settings), Is.GreaterThan(RunnerRules.WalkSpeed(0.1f, m_Settings)));
            Assert.That(RunnerRules.WalkSpeed(0f, m_Settings), Is.EqualTo(m_Settings.BaseWalkSpeed));
        }

        [Test]
        public void Auto_TakesUnclaimedAcceptedOrders_ThatOpenSoon()
        {
            var order = new Order { State = OrderState.Accepted, WindowStart = k_Now + SalesRules.Hours(1f), WindowEnd = k_Now + SalesRules.Hours(2f) };
            Assert.That(RunnerRules.AutoTakes(order, k_Now, false, m_Settings), Is.True);
            Assert.That(RunnerRules.AutoTakes(order, k_Now, true, m_Settings), Is.False, "someone else's job");
            Assert.That(RunnerRules.AutoTakes(order, k_Now - SalesRules.Hours(3f), false, m_Settings), Is.False, "too early");
            Assert.That(RunnerRules.AutoTakes(order, k_Now + SalesRules.Hours(3f), false, m_Settings), Is.False, "window closed");
            order.State = OrderState.Pending;
            Assert.That(RunnerRules.AutoTakes(order, k_Now, false, m_Settings), Is.False, "you accept orders, not runners");
        }

        [Test]
        public void Take_PackedFirst_AllOrNothing_PackedOnlyByDefault()
        {
            var fridge = InventoryRules.CreateEmpty(4);
            fridge[0] = ItemStack.Create(0, 3, k_Now + 2.0);
            fridge[1] = ItemStack.Create(0, 2, k_Now + 3.0, cover: 1, quality: 80);
            fridge[2] = ItemStack.Create(1, 4, k_Now + 1.0);

            Assert.That(RunnerRules.TryTakeForOrder(fridge, 0, 3, k_Now, true, 0.5f, out _), Is.False, "only 2 packed");
            Assert.That(fridge[1].Quantity, Is.EqualTo(2), "nothing taken on a failure");

            Assert.That(RunnerRules.TryTakeForOrder(fridge, 0, 3, k_Now, false, 0.5f, out var carried), Is.True);
            Assert.That(carried.Length, Is.EqualTo(2));
            Assert.That(carried[0].IsDisguised, Is.True, "packed goods go first");
            Assert.That(carried[0].Quantity + carried[1].Quantity, Is.EqualTo(3));
            Assert.That(fridge[1].IsEmpty, Is.True);
            Assert.That(fridge[0].Quantity, Is.EqualTo(2));
            Assert.That(fridge[2].Quantity, Is.EqualTo(4), "other products stay");

            Assert.That(RunnerRules.TryTakeForOrder(fridge, 0, 1, k_Now, true, 0.5f, out _), Is.False, "no packed left");
        }

        [Test]
        public void Take_RebasesSpoiling_AndReturnPutsItBack()
        {
            var fridge = InventoryRules.CreateEmpty(2);
            fridge[0] = ItemStack.Create(0, 2, k_Now + 2.0, cover: 1, quality: 90);
            Assert.That(RunnerRules.TryTakeForOrder(fridge, 0, 2, k_Now, true, 0.5f, out var carried), Is.True);
            Assert.That(carried[0].SpoilAt, Is.LessThan(k_Now + 2.0), "out of the fridge, it spoils at the normal rate");

            Assert.That(RunnerRules.ReturnToFridge(fridge, carried, k_Now, 0.5f, m_Data.Catalog), Is.EqualTo(0));
            Assert.That(fridge[0].Quantity + fridge[1].Quantity, Is.EqualTo(2));
            var back = fridge[0].IsEmpty ? fridge[1] : fridge[0];
            Assert.That(back.SpoilAt, Is.EqualTo(k_Now + 2.0).Within(1e-6), "and slows down again in the fridge");
            Assert.That(back.IsDisguised, Is.True);
        }

        // ---------------------------------------------------------------- officers

        [Test]
        public void Notice_RawWorstThenPackedThenCash_StealthHelps()
        {
            var raw = new[] { ItemStack.Create(0, 1, k_Now + 1) };
            var packed = new[] { ItemStack.Create(0, 1, k_Now + 1, 1, 80) };
            Assert.That(RunnerRules.Carry(raw, 0, k_Contraband), Is.EqualTo(RunnerCarry.Raw));
            Assert.That(RunnerRules.Carry(packed, 50, k_Contraband), Is.EqualTo(RunnerCarry.Packed));
            Assert.That(RunnerRules.Carry(null, 50, k_Contraband), Is.EqualTo(RunnerCarry.Cash));
            Assert.That(RunnerRules.Carry(null, 0, k_Contraband), Is.EqualTo(RunnerCarry.Nothing));

            float N(RunnerCarry c, float stealth, float personal = 1f) => RunnerRules.NoticeMultiplier(c, stealth, personal, m_Settings);
            Assert.That(N(RunnerCarry.Raw, 0.5f), Is.GreaterThan(N(RunnerCarry.Packed, 0.5f)));
            Assert.That(N(RunnerCarry.Packed, 0.5f), Is.GreaterThan(N(RunnerCarry.Cash, 0.5f)));
            Assert.That(N(RunnerCarry.Nothing, 0f), Is.EqualTo(0f), "an empty-handed runner is just a citizen");
            Assert.That(N(RunnerCarry.Packed, 0.95f), Is.LessThan(N(RunnerCarry.Packed, 0.2f)));
            Assert.That(N(RunnerCarry.Packed, 0.6f, 0.2f), Is.LessThan(N(RunnerCarry.Packed, 0.6f)), "nobody searches a granny");
        }

        [Test]
        public void Search_TalkOut_Clean_CashTaken_Caught()
        {
            var packed = new[] { ItemStack.Create(0, 1, k_Now + 1, 1, 80) };
            var raw = new[] { ItemStack.Create(0, 1, k_Now + 1) };
            var protection = new[] { 1f };

            Assert.That(RunnerRules.Search(raw, 40, 1f, protection, () => 0.1f, k_Contraband, null, m_Settings),
                Is.EqualTo(RunnerSearchResult.TalkedOut), "a stealthy runner talks their way out on a low roll");
            Assert.That(RunnerRules.Search(raw, 40, 0f, protection, () => 0.1f, k_Contraband, null, m_Settings),
                Is.EqualTo(RunnerSearchResult.Caught), "with no stealth, raw goods are found");
            Assert.That(RunnerRules.Search(packed, 0, 0f, protection, () => 0.5f, k_Contraband, null, m_Settings),
                Is.EqualTo(RunnerSearchResult.Clean), "well-packed goods pass");
            Assert.That(RunnerRules.Search(packed, 40, 0f, protection, () => 0.5f, k_Contraband, null, m_Settings),
                Is.EqualTo(RunnerSearchResult.CashTaken), "the cash is still 'evidence'");
            Assert.That(RunnerRules.Search(null, 0, 0f, protection, () => 0.5f, k_Contraband, null, m_Settings),
                Is.EqualTo(RunnerSearchResult.Clean));
        }

        [Test]
        public void Caught_HeatScalesWithTheRunner_JailForADay()
        {
            Assert.That(RunnerRules.CaughtHeat(3f, m_Settings), Is.EqualTo(m_Settings.CaughtDistrictHeat * 3f), "a caught officer is a scandal");
            Assert.That(RunnerRules.JailUntil(k_Now, m_Settings), Is.EqualTo(k_Now + 1.0).Within(1e-9));
        }

        // ---------------------------------------------------------------- honesty

        [Test]
        public void Skim_HonestNever_DishonestSometimes_Capped()
        {
            Assert.That(RunnerRules.Skim(100, 1f, 0f, 1f, m_Settings), Is.EqualTo(0), "an honest runner never skims");
            Assert.That(RunnerRules.Skim(100, 0.3f, 0.9f, 1f, m_Settings), Is.EqualTo(0), "not every day");
            var taken = RunnerRules.Skim(100, 0.3f, 0f, 1f, m_Settings);
            Assert.That(taken, Is.GreaterThan(0));
            Assert.That(taken, Is.LessThanOrEqualTo(Mathf.RoundToInt(100 * m_Settings.SkimMaxShare)));
            Assert.That(RunnerRules.Skim(0, 0f, 0f, 1f, m_Settings), Is.EqualTo(0));
        }

        [Test]
        public void Lines_FillPlaceholders()
        {
            var line = RunnerRules.Line(new[] { "{name} took {amount} to {customer} at {spot}: ${cash}, wage {wage}. {officer}" }, 5,
                "Priya", "Brock", "2 eggs", "the bins", 30, 35);
            Assert.That(line, Is.EqualTo("Priya took 2 eggs to Brock at the bins: $30, wage 35. An officer"));
            Assert.That(RunnerRules.Line(null, 0), Is.Empty);
        }

        // ---------------------------------------------------------------- saves

        [Test]
        public void Migration_V3HasNoRunners()
        {
            var json = "{\"Version\":3,\"Day\":4}";
            var data = SaveRules.FromJson(json);
            Assert.That(data, Is.Not.Null, "a version 3 save still loads");
            Assert.That(data.Runners == null || data.Runners.Count == 0, Is.True);
            var packedOnly = false;
            var tin = 77;
            RunnerRules.Migrate(data.Version, ref packedOnly, ref tin);
            Assert.That(packedOnly, Is.True);
            Assert.That(tin, Is.EqualTo(0));

            packedOnly = false;
            tin = 77;
            RunnerRules.Migrate(4, ref packedOnly, ref tin);
            Assert.That(packedOnly, Is.False, "version 4 keeps what was saved");
            Assert.That(tin, Is.EqualTo(77));
        }

        [Test]
        public void Save_RoundTripsRunners()
        {
            var data = new SaveData { Version = SaveData.CurrentVersion, WageTin = 85, RunnersPackedOnly = false, RunnerOffers = 0b1010 };
            data.Runners = new List<RunnerSave> { new RunnerSave { Customer = 3, UnpaidDays = 1, Auto = false, JailedUntil = 4.5, OffDuty = true } };
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.That(loaded.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.WageTin, Is.EqualTo(85));
            Assert.That(loaded.RunnersPackedOnly, Is.False);
            Assert.That(loaded.RunnerOffers, Is.EqualTo(0b1010));
            Assert.That(loaded.Runners.Count, Is.EqualTo(1));
            var r = loaded.Runners[0];
            Assert.That((r.Customer, r.UnpaidDays, r.Auto, r.JailedUntil, r.OffDuty), Is.EqualTo((3, 1, false, 4.5, true)));
        }
    }
}
