using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class RegimeTests
    {
        EconomyTestData m_Data;
        RegimeSettings m_Settings;
        CoverDefinition m_Tofu;
        DecreeDefinition m_Hen, m_Dairy, m_Curfew, m_Watch, m_Blender, m_Smile;
        readonly List<Object> m_Created = new List<Object>();

        T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            m_Created.Add(asset);
            return asset;
        }

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Tofu = Make<CoverDefinition>();
            m_Tofu.PluralName = "tofu boxes";
            m_Tofu.Product = m_Data.Eggs;

            m_Hen = Make<DecreeDefinition>();
            m_Hen.Id = "hen"; m_Hen.PosterSlogan = "HEN";
            m_Hen.Trigger = DecreeTrigger.ProductSold; m_Hen.TriggerProduct = m_Data.Eggs; m_Hen.WeightPerTriggerEvent = 0.5f;
            m_Hen.ProductEffects.Add(new ProductDecreeEffect { Product = m_Data.Eggs, BuyPriceMultiplier = 1.5f, DailyLimitChange = -2 });
            m_Hen.CoverEffects.Add(new CoverDecreeEffect { Cover = m_Tofu, FlagPerUseMultiplier = 1.6f });

            m_Dairy = Make<DecreeDefinition>();
            m_Dairy.Id = "dairy"; m_Dairy.PosterSlogan = "DAIRY";
            m_Dairy.Trigger = DecreeTrigger.ProductSold; m_Dairy.TriggerProduct = m_Data.Milk; m_Dairy.WeightPerTriggerEvent = 0.5f;
            m_Dairy.ProductEffects.Add(new ProductDecreeEffect { Product = m_Data.Milk, SearchMultiplier = 1.6f });

            m_Curfew = Make<DecreeDefinition>();
            m_Curfew.Id = "curfew"; m_Curfew.PosterSlogan = "CURFEW";
            m_Curfew.Trigger = DecreeTrigger.CurfewBreaks; m_Curfew.WeightPerTriggerEvent = 1f; m_Curfew.CurfewHour = 20f;

            m_Watch = Make<DecreeDefinition>();
            m_Watch.Id = "watch"; m_Watch.PosterSlogan = "WATCH";
            m_Watch.Trigger = DecreeTrigger.DealsDone; m_Watch.ExtraOfficers = 1;

            m_Blender = Make<DecreeDefinition>();
            m_Blender.Id = "blender"; m_Blender.PosterSlogan = "BLENDER";
            m_Blender.Trigger = DecreeTrigger.CoversPacked; m_Blender.PackFeePerStack = 3;

            m_Smile = Make<DecreeDefinition>();
            m_Smile.Id = "smile"; m_Smile.PosterSlogan = "SMILE";
            m_Smile.Trigger = DecreeTrigger.None; m_Smile.WeightPerTriggerEvent = 0f;
            m_Smile.SuspicionMultiplier = 0.75f; m_Smile.FineMultiplier = 0.8f;

            m_Settings = Make<RegimeSettings>();
            m_Settings.Decrees = new List<DecreeDefinition> { m_Hen, m_Dairy, m_Curfew, m_Watch, m_Blender, m_Smile };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in m_Created)
                Object.DestroyImmediate(asset);
            m_Created.Clear();
            m_Data.Dispose();
        }

        // --- When decrees come ---

        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        [TestCase(6, true)]
        [TestCase(0, false)]
        public void DecreeDay_EveryThirdDay(int endedDay, bool expected)
        {
            Assert.AreEqual(expected, RegimeRules.IsDecreeDay(endedDay, 3));
        }

        [Test]
        public void DecreeDay_IntervalComesFromData()
        {
            Assert.IsTrue(RegimeRules.IsDecreeDay(2, 2));
            Assert.IsTrue(RegimeRules.IsDecreeDay(4, 2));
            Assert.IsFalse(RegimeRules.IsDecreeDay(3, 2));
        }

        // --- Which decree ---

        [Test]
        public void Weight_GrowsWithWhatTheTeamDid()
        {
            var activity = new TeamActivity();
            Assert.AreEqual(1f, RegimeRules.Weight(m_Hen, activity, m_Data.Catalog), 1e-4f);
            activity.RecordSale(EconomyTestData.EggsIndex, 10);
            Assert.AreEqual(6f, RegimeRules.Weight(m_Hen, activity, m_Data.Catalog), 1e-4f);
            Assert.AreEqual(1f, RegimeRules.Weight(m_Dairy, activity, m_Data.Catalog), 1e-4f, "Selling eggs says nothing about milk.");
        }

        [Test]
        public void Activity_RecordSale_CountsUnitsAndDeals()
        {
            var activity = new TeamActivity();
            activity.RecordSale(EconomyTestData.MilkIndex, 3);
            activity.RecordSale(EconomyTestData.MilkIndex, 2);
            Assert.AreEqual(5, activity.Sold(EconomyTestData.MilkIndex));
            Assert.AreEqual(0, activity.Sold(EconomyTestData.EggsIndex));
            Assert.AreEqual(2, activity.Deals);
        }

        [Test]
        public void Pick_FollowsTheWeights()
        {
            var activity = new TeamActivity();
            activity.RecordSale(EconomyTestData.EggsIndex, 100); // hen weight 51, the other five 1 each: total 56
            var hens = 0;
            for (var i = 0; i < 100; i++)
            {
                if (RegimeRules.Pick(m_Settings.Decrees, new List<int>(), -1, activity, m_Data.Catalog, i / 100f) == 0)
                    hens++;
            }
            Assert.AreEqual(92, hens, 1, "51 of 56 parts of the roll go to the Hen Registration Act.");
        }

        [Test]
        public void Pick_RollWalksThroughTheList()
        {
            var activity = new TeamActivity(); // all weights 1
            Assert.AreEqual(0, RegimeRules.Pick(m_Settings.Decrees, null, -1, activity, m_Data.Catalog, 0f));
            Assert.AreEqual(3, RegimeRules.Pick(m_Settings.Decrees, null, -1, activity, m_Data.Catalog, 0.55f));
            Assert.AreEqual(5, RegimeRules.Pick(m_Settings.Decrees, null, -1, activity, m_Data.Catalog, 0.999f));
        }

        [Test]
        public void Pick_NeverTheSameTwiceInARow()
        {
            var activity = new TeamActivity();
            activity.RecordSale(EconomyTestData.EggsIndex, 1000);
            for (var roll = 0f; roll < 1f; roll += 0.05f)
                Assert.AreNotEqual(0, RegimeRules.Pick(m_Settings.Decrees, new List<int>(), 0, activity, m_Data.Catalog, roll));
        }

        [Test]
        public void Pick_SkipsActiveDecrees()
        {
            var active = new List<int> { 1, 2, 3 };
            for (var roll = 0f; roll < 1f; roll += 0.05f)
            {
                var picked = RegimeRules.Pick(m_Settings.Decrees, active, -1, new TeamActivity(), m_Data.Catalog, roll);
                CollectionAssert.DoesNotContain(active, picked);
                Assert.GreaterOrEqual(picked, 0);
            }
        }

        [Test]
        public void Pick_NoneEligible_ReturnsMinusOne()
        {
            m_Settings.Decrees = new List<DecreeDefinition> { m_Hen };
            Assert.AreEqual(-1, RegimeRules.Pick(m_Settings.Decrees, null, 0, new TeamActivity(), m_Data.Catalog, 0.5f));
        }

        [Test]
        public void Pick_ZeroWeights_StillPicksAnEligibleOne()
        {
            foreach (var decree in m_Settings.Decrees)
                decree.BaseWeight = 0f;
            var picked = RegimeRules.Pick(m_Settings.Decrees, null, -1, new TeamActivity(), m_Data.Catalog, 0.3f);
            Assert.GreaterOrEqual(picked, 0);
        }

        // --- Enacting and expiry ---

        [Test]
        public void Enact_AtMostThree_OldestExpires()
        {
            var active = new List<int>();
            Assert.IsEmpty(RegimeRules.Enact(active, 4, 3));
            Assert.IsEmpty(RegimeRules.Enact(active, 1, 3));
            Assert.IsEmpty(RegimeRules.Enact(active, 2, 3));
            var expired = RegimeRules.Enact(active, 0, 3);
            CollectionAssert.AreEqual(new[] { 4 }, expired);
            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, active);
        }

        [Test]
        public void Enact_AlreadyActive_ChangesNothing()
        {
            var active = new List<int> { 1, 2 };
            Assert.IsEmpty(RegimeRules.Enact(active, 2, 3));
            CollectionAssert.AreEqual(new[] { 1, 2 }, active);
        }

        [Test]
        public void Expiry_RemovesTheEffect()
        {
            var active = new List<int> { 0 }; // Hen Registration: eggs cost more
            Assert.AreEqual(1.5f, Modifiers(active).PriceMultiplier(m_Data.Eggs), 1e-4f);
            RegimeRules.Enact(active, 1, 2);
            RegimeRules.Enact(active, 2, 2);
            CollectionAssert.DoesNotContain(active, 0);
            Assert.AreEqual(1f, Modifiers(active).PriceMultiplier(m_Data.Eggs), 1e-4f);
        }

        RegimeModifiers Modifiers(List<int> active)
        {
            var decrees = new List<DecreeDefinition>();
            foreach (var index in active)
                decrees.Add(m_Settings.Decrees[index]);
            return new RegimeModifiers(decrees);
        }

        // --- Effects ---

        [Test]
        public void None_ChangesNothing()
        {
            var m = RegimeModifiers.None;
            Assert.AreEqual(1f, m.PriceMultiplier(m_Data.Eggs));
            Assert.AreEqual(0, m.DailyLimitChange(m_Data.Eggs));
            Assert.AreEqual(1f, m.SearchMultiplier(m_Data.Milk));
            Assert.AreEqual(1f, m.FlagMultiplier(m_Tofu));
            Assert.AreEqual(21f, m.CurfewHour(21f));
            Assert.AreEqual(0, m.ExtraOfficers);
            Assert.AreEqual(1f, m.SuspicionMultiplier);
            Assert.AreEqual(1f, m.FineMultiplier);
            Assert.AreEqual(0, m.PackFeePerStack);
        }

        [Test]
        public void HenRegistration_EggsCostMoreAndEddaSellsFewer()
        {
            var m = new RegimeModifiers(new[] { m_Hen });
            Assert.AreEqual(1.5f, m.PriceMultiplier(m_Data.Eggs), 1e-4f);
            Assert.AreEqual(1f, m.PriceMultiplier(m_Data.Milk), 1e-4f);
            Assert.AreEqual(-2, m.DailyLimitChange(m_Data.Eggs));
            Assert.AreEqual(1.6f, m.FlagMultiplier(m_Tofu), 1e-4f);
            Assert.AreEqual(6, VendorRules.UnitPrice(m_Data.Edda.Offers[0], m.PriceMultiplier(m_Data.Eggs)), "$4 eggs become $6.");
            Assert.AreEqual(4, VendorRules.DailyLimit(m_Data.Edda.Offers[0], 8, m.DailyLimitChange(m_Data.Eggs)), "2 + 8 x 0.5 = 6, minus 2.");
        }

        [Test]
        public void DailyLimit_NeverBelowZero()
        {
            Assert.AreEqual(0, VendorRules.DailyLimit(m_Data.Edda.Offers[0], 0, -5));
        }

        [Test]
        public void Purchase_UsesTheDecreePrice()
        {
            var request = m_Data.Request(0, 2, 11);
            request.PriceMultiplier = 1.5f;
            var backpack = InventoryRules.CreateEmpty(6);
            Assert.AreEqual(PurchaseResult.NotEnoughMoney, VendorRules.TryBuy(request, backpack, m_Data.Catalog, out _));
            request.Cash = 12;
            Assert.AreEqual(PurchaseResult.Ok, VendorRules.TryBuy(request, backpack, m_Data.Catalog, out var cost));
            Assert.AreEqual(12, cost);
        }

        [Test]
        public void Purchase_DecreeLimitApplies()
        {
            var request = m_Data.Request(1, 3, 100); // milk: 4 a day
            request.DailyLimitChange = -2;
            Assert.AreEqual(PurchaseResult.DailyLimitReached, VendorRules.Validate(request, InventoryRules.CreateEmpty(6), m_Data.Catalog));
        }

        [Test]
        public void DairyDirective_MilkSearchedHarder()
        {
            var m = new RegimeModifiers(new[] { m_Dairy });
            var multipliers = m.SearchMultipliers(m_Data.Catalog);
            Assert.AreEqual(1f, multipliers[EconomyTestData.EggsIndex], 1e-4f);
            Assert.AreEqual(1.6f, multipliers[EconomyTestData.MilkIndex], 1e-4f);
            var withMilk = new[] { ItemStack.Create(EconomyTestData.MilkIndex, 2, 9.0), ItemStack.Empty };
            var withEggs = new[] { ItemStack.Create(EconomyTestData.EggsIndex, 2, 9.0), ItemStack.Empty };
            Assert.AreEqual(1.6f, m.VisibleSearchMultiplier(withMilk, m_Data.Catalog), 1e-4f);
            Assert.AreEqual(1f, m.VisibleSearchMultiplier(withEggs, m_Data.Catalog), 1e-4f);
        }

        [Test]
        public void DairyDirective_RaisesTheCheckpointChance()
        {
            var heat = Make<HeatSettings>();
            var backpack = new[] { ItemStack.Create(EconomyTestData.MilkIndex, 4, 9.0) };
            var normal = SearchRules.CheckpointChance(0f, backpack, new float[0], heat);
            var harder = SearchRules.CheckpointChance(0f, backpack, new float[0], heat,
                new RegimeModifiers(new[] { m_Dairy }).SearchMultipliers(m_Data.Catalog));
            Assert.Greater(harder, normal);
        }

        [Test]
        public void EarlyCurfew_MovesCurfewTo20()
        {
            var m = new RegimeModifiers(new[] { m_Curfew });
            Assert.AreEqual(20f, m.CurfewHour(21f));
            var days = Make<DaySettings>();
            var at2030 = 1 + 20.5 / 24.0;
            Assert.IsFalse(DayRules.IsCurfew(at2030, days));
            Assert.IsTrue(DayRules.IsCurfew(at2030, days, m.CurfewHour(days.CurfewHour)));
        }

        [Test]
        public void Curfew_EarliestDecreeWins_NeverLater()
        {
            var late = Make<DecreeDefinition>();
            late.CurfewHour = 23f;
            Assert.AreEqual(21f, new RegimeModifiers(new[] { late }).CurfewHour(21f), "A decree cannot push curfew later.");
            Assert.AreEqual(20f, new RegimeModifiers(new[] { late, m_Curfew }).CurfewHour(21f));
        }

        [Test]
        public void KaleWatch_AddsAnOfficer_BlenderLaw_AddsAPackFee()
        {
            var m = new RegimeModifiers(new[] { m_Watch, m_Blender });
            Assert.AreEqual(1, m.ExtraOfficers);
            Assert.AreEqual(3, m.PackFeePerStack);
        }

        [Test]
        public void SmileMondays_FriendlierOfficersAndSmallerFines()
        {
            var m = new RegimeModifiers(new[] { m_Smile });
            Assert.AreEqual(0.75f, m.SuspicionMultiplier, 1e-4f);
            Assert.AreEqual(0.8f, m.FineMultiplier, 1e-4f);
            var heat = Make<HeatSettings>();
            Assert.Less(SearchRules.Fine(1000, heat, m.FineMultiplier), SearchRules.Fine(1000, heat));
        }

        [Test]
        public void Effects_Stack()
        {
            var second = Make<DecreeDefinition>();
            second.ProductEffects.Add(new ProductDecreeEffect { Product = m_Data.Eggs, BuyPriceMultiplier = 2f, DailyLimitChange = -1 });
            var m = new RegimeModifiers(new[] { m_Hen, second });
            Assert.AreEqual(3f, m.PriceMultiplier(m_Data.Eggs), 1e-4f);
            Assert.AreEqual(-3, m.DailyLimitChange(m_Data.Eggs));
        }

        [Test]
        public void Describe_ListsEveryEffect()
        {
            var lines = RegimeModifiers.Describe(m_Hen, 21f);
            Assert.AreEqual(3, lines.Count);
            StringAssert.Contains("+50%", lines[0]);
            Assert.AreEqual("Edda sells 2 fewer eggs a day", lines[1]);
            Assert.AreEqual("Curfew at 20:00", RegimeModifiers.Describe(m_Curfew, 21f)[0]);
            Assert.AreEqual(1, RegimeModifiers.Describe(Make<DecreeDefinition>(), 21f).Count, "A decree that does nothing still says so.");
        }

        // --- Propaganda ---

        [Test]
        public void Slogans_DefaultsWhenNothingHappens()
        {
            var slogans = RegimeRules.Slogans(m_Settings, new DecreeDefinition[0], 0, 0f);
            CollectionAssert.AreEqual(m_Settings.DefaultSlogans, slogans);
        }

        [Test]
        public void Slogans_ActiveDecreesComeFirst_ToppedUpWithDefaults()
        {
            var slogans = RegimeRules.Slogans(m_Settings, new[] { m_Hen, m_Watch }, 0, 0f);
            Assert.AreEqual(m_Settings.MinSlogans, slogans.Count);
            CollectionAssert.AreEqual(new[] { "HEN", "WATCH", m_Settings.DefaultSlogans[0], m_Settings.DefaultSlogans[1] }, slogans,
                "Decree slogans first, topped up with regular ones so one decree does not take over every billboard.");
        }

        [Test]
        public void Slogans_ArrestsAndHeatComeFirst()
        {
            var slogans = RegimeRules.Slogans(m_Settings, new[] { m_Hen }, m_Settings.ArrestSloganThreshold, m_Settings.HeatSloganThreshold);
            Assert.AreEqual(m_Settings.ArrestSlogans[0], slogans[0]);
            CollectionAssert.Contains(slogans, m_Settings.HeatSlogans[0]);
            CollectionAssert.Contains(slogans, "HEN");
            StringAssert.Contains("REPORT YOUR NEIGHBOUR", string.Join(" ", m_Settings.ArrestSlogans));
            StringAssert.Contains("SMOOTHIE MAN", string.Join(" ", m_Settings.HeatSlogans));
        }

        [Test]
        public void Slogans_BelowThresholds_NoEventSlogans()
        {
            var slogans = RegimeRules.Slogans(m_Settings, new DecreeDefinition[0], m_Settings.ArrestSloganThreshold - 1, m_Settings.HeatSloganThreshold - 1f);
            CollectionAssert.DoesNotContain(slogans, m_Settings.ArrestSlogans[0]);
            CollectionAssert.DoesNotContain(slogans, m_Settings.HeatSlogans[0]);
        }

        [Test]
        public void SloganFor_RotatesOnTheClock_AndDisplaysDiffer()
        {
            var slogans = new List<string> { "A", "B", "C" };
            var minute = 1.0 / 1440.0;
            Assert.AreEqual("A", RegimeRules.SloganFor(slogans, 0, 0.0, 10f));
            Assert.AreEqual("A", RegimeRules.SloganFor(slogans, 0, 9.9 * minute, 10f));
            Assert.AreEqual("B", RegimeRules.SloganFor(slogans, 0, 10.1 * minute, 10f));
            Assert.AreEqual("B", RegimeRules.SloganFor(slogans, 1, 0.0, 10f));
            Assert.AreEqual(string.Empty, RegimeRules.SloganFor(new List<string>(), 0, 0.0, 10f));
        }

        // --- Saving ---

        [Test]
        public void Save_RoundTripsDecreesAndActivity()
        {
            var data = new SaveData { ActiveDecrees = new List<string> { "hen", "curfew" }, LastDecree = "curfew", ArrestsToday = 2, ArrestsYesterday = 1 };
            data.Activity.RecordSale(EconomyTestData.EggsIndex, 7);
            data.Activity.CoversPacked = 3;
            data.Activity.CurfewBreaks = 2;
            data.Activity.Arrests = 1;
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.IsNotNull(loaded);
            CollectionAssert.AreEqual(new[] { "hen", "curfew" }, loaded.ActiveDecrees);
            Assert.AreEqual("curfew", loaded.LastDecree);
            Assert.AreEqual(7, loaded.Activity.Sold(EconomyTestData.EggsIndex));
            Assert.AreEqual(1, loaded.Activity.Deals);
            Assert.AreEqual(3, loaded.Activity.CoversPacked);
            Assert.AreEqual(2, loaded.Activity.CurfewBreaks);
            Assert.AreEqual(1, loaded.Activity.Arrests);
            Assert.AreEqual(2, loaded.ArrestsToday);
            Assert.AreEqual(1, loaded.ArrestsYesterday);
        }

        [Test]
        public void Save_Version1_StillLoads_WithNoDecrees()
        {
            var json = "{\"Version\":1,\"Time\":2.3,\"Cash\":120,\"Players\":[{\"Name\":\"Ana\",\"Heat\":5}]}";
            var loaded = SaveRules.FromJson(json);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(120, loaded.Cash);
            Assert.IsEmpty(loaded.ActiveDecrees);
            Assert.AreEqual(0f, loaded.Players[0].Muscle);
            Assert.IsFalse(loaded.Players[0].Toned);
        }

        [Test]
        public void Save_FutureVersion_IsRejected()
        {
            Assert.IsNull(SaveRules.FromJson("{\"Version\":" + (SaveData.CurrentVersion + 1) + "}"));
        }
    }
}
