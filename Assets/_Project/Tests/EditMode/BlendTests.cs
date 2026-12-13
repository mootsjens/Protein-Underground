using NUnit.Framework;
using ProteinUnderground.Base;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Powder;
using ProteinUnderground.Progress;
using ProteinUnderground.Runners;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.23: homemade protein powder.</summary>
    public class BlendTests
    {
        const int k_Powder = 2;
        EconomyTestData m_Data;
        ProductDefinition m_Powder;
        BlendSettings m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Powder = ScriptableObject.CreateInstance<ProductDefinition>();
            m_Powder.DisplayName = "Homemade powder";
            m_Powder.UnitName = "tub";
            m_Powder.UnitNamePlural = "tubs";
            m_Powder.UnitTakesOf = true;
            m_Powder.ShelfLifeDays = 10000f;
            m_Powder.MaxStack = 4;
            m_Data.Catalog.Products.Add(m_Powder);
            m_Settings = ScriptableObject.CreateInstance<BlendSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Powder);
            Object.DestroyImmediate(m_Settings);
        }

        BlendResult Perfect => new BlendResult { Fill = m_Settings.FillTarget };

        [Test]
        public void Score_DropsForEveryMistake()
        {
            Assert.That(BlendRules.Score(Perfect, m_Settings), Is.EqualTo(100));
            var r = Perfect;
            r.Fill = m_Settings.FillTarget + m_Settings.FillTolerance * 0.9f;
            Assert.That(BlendRules.Score(r, m_Settings), Is.EqualTo(100), "inside the line's thickness");
            r.Fill = m_Settings.FillMax;
            Assert.That(BlendRules.Score(r, m_Settings), Is.LessThan(70), "brimming over");
            r = Perfect;
            r.BurnSeconds = 3f;
            Assert.That(BlendRules.Score(r, m_Settings), Is.EqualTo(79));
            r = Perfect;
            r.DryError = m_Settings.DryBurnSeconds;
            var late = BlendRules.Score(r, m_Settings);
            r.DryError = -m_Settings.DryBurnSeconds;
            Assert.That(late, Is.LessThan(70));
            Assert.That(BlendRules.Score(r, m_Settings), Is.EqualTo(late), "early is as bad as late");
            Assert.That(BlendRules.Score(new BlendResult { BurnSeconds = 999f }, m_Settings), Is.EqualTo(1));
            Assert.That(BlendRules.Score(new BlendResult { Fill = float.NaN }, m_Settings), Is.InRange(1, 100));
        }

        [Test]
        public void TheMotor_SpinsUpAndDown_AndTheZoneStaysReachable()
        {
            var speed = 0f;
            for (var i = 0; i < 300; i++)
                speed = BlendRules.SpeedStep(speed, true, 0.02f, m_Settings);
            Assert.That(speed, Is.EqualTo(1f));
            Assert.That(BlendRules.SpeedStep(speed, false, 0.1f, m_Settings), Is.LessThan(1f));
            for (var t = 0f; t < 20f; t += 0.1f)
            {
                var zone = BlendRules.ZoneAt(t, m_Settings);
                Assert.That(zone - m_Settings.ZoneHalf, Is.GreaterThanOrEqualTo(-1e-4f));
                Assert.That(zone + m_Settings.ZoneHalf, Is.LessThanOrEqualTo(1.0001f));
                Assert.That(BlendRules.ZoneSide(zone, zone, m_Settings), Is.Zero);
                Assert.That(BlendRules.ZoneSide(1.2f, zone, m_Settings), Is.EqualTo(1));
                Assert.That(BlendRules.ZoneSide(0f, zone, m_Settings), Is.EqualTo(-1), "a stopped motor never counts as blending");
            }
            Assert.That(BlendRules.FillStep(2f, 0.1f, m_Settings), Is.GreaterThan(BlendRules.FillStep(0f, 0.1f, m_Settings)), "it pours faster the longer you hold");
        }

        [Test]
        public void ABatch_TakesFreshMilkOnly_AllOrNothing()
        {
            var slots = InventoryRules.CreateEmpty(6);
            slots[0] = ItemStack.Create(EconomyTestData.MilkIndex, 2, 1.0);
            slots[1] = ItemStack.Create(EconomyTestData.MilkIndex, 3, 5.0);
            Assert.That(BlendRules.TryTakeMilk(slots, EconomyTestData.MilkIndex, 4, 2.0), Is.False, "two of the five are spoiled");
            Assert.That(slots[1].Quantity, Is.EqualTo(3), "nothing was taken");
            Assert.That(BlendRules.TryTakeMilk(slots, EconomyTestData.MilkIndex, 4, 0.5), Is.True);
            Assert.That(slots[0].IsEmpty, Is.True, "the milk closest to spoiling goes first");
            Assert.That(slots[1].Quantity, Is.EqualTo(1));
        }

        [Test]
        public void TheTubs_MustFit_BeforeTheMilkGoesIn()
        {
            var slots = InventoryRules.CreateEmpty(2);
            slots[0] = ItemStack.Create(EconomyTestData.EggsIndex, 1, 5);
            Assert.That(BlendRules.WillFit(slots, k_Powder, 0, m_Data.Catalog, -1, m_Settings), Is.True);
            slots[1] = ItemStack.Create(EconomyTestData.EggsIndex, 1, 9);
            Assert.That(BlendRules.WillFit(slots, k_Powder, 0, m_Data.Catalog, -1, m_Settings), Is.False);
        }

        [Test]
        public void GoodWork_StretchesToAnotherTub_AndIsWorthMore()
        {
            Assert.That(BlendRules.Tubs(m_Settings.BonusTubScore - 1, m_Settings), Is.EqualTo(m_Settings.TubsPerBatch));
            Assert.That(BlendRules.Tubs(m_Settings.BonusTubScore, m_Settings), Is.EqualTo(m_Settings.TubsPerBatch + 1));
            var plain = m_Settings.Flavours[0];
            Assert.That(BlendRules.PriceChange(40, 10, plain, m_Settings), Is.EqualTo(-10));
            Assert.That(BlendRules.PriceChange(40, 50, plain, m_Settings), Is.Zero);
            Assert.That(BlendRules.PriceChange(40, 75, plain, m_Settings), Is.EqualTo(6));
            Assert.That(BlendRules.PriceChange(40, 95, plain, m_Settings), Is.EqualTo(12));
            Assert.That(BlendRules.PriceChange(40, 50, new PowderFlavour { PricePercent = 10 }, m_Settings), Is.EqualTo(4));
            Assert.That(BlendRules.PriceChange(40, 0, new PowderFlavour { PricePercent = -500 }, m_Settings), Is.EqualTo(-40), "never below free");
        }

        [Test]
        public void TheGrade_FollowsTheTub_ThroughMovingPackingAndSaving()
        {
            var bag = InventoryRules.CreateEmpty(4);
            Assert.That(InventoryRules.TryAdd(bag, k_Powder, 1, 10000, 0, m_Data.Catalog, grade: 90), Is.True);
            Assert.That(InventoryRules.TryAdd(bag, k_Powder, 1, 10000, 0, m_Data.Catalog, grade: 50), Is.True);
            Assert.That(bag[0].Grade, Is.EqualTo(70), "merged tubs average out");

            var fridge = InventoryRules.CreateEmpty(4);
            Assert.That(InventoryRules.TryMove(bag, 0, fridge, 0, 1f, 0.25f, m_Data.Catalog), Is.True);
            Assert.That(fridge[0].Grade, Is.EqualTo(70));

            fridge[1] = ItemStack.Create(EconomyTestData.EggsIndex, 1, 10); // stands in for the wrapper
            Assert.That(PackingRules.Apply(fridge, 0, 0, EconomyTestData.EggsIndex, 88, false, 0, m_Data.Catalog), Is.EqualTo(PackResult.Ok));
            var packed = System.Array.Find(fridge, s => s.IsDisguised);
            Assert.That(packed.Grade, Is.EqualTo(70), "packing doesn't change what's inside");
            Assert.That(packed.Quality, Is.EqualTo(88));

            var loaded = SaveRules.ToSlots(SaveRules.FromSlots(fridge), 4);
            CollectionAssert.AreEqual(fridge, loaded);

            var home = InventoryRules.CreateEmpty(4);
            Assert.That(RunnerRules.ReturnToFridge(home, fridge, 0, 1f, m_Data.Catalog), Is.Zero);
            Assert.That(System.Array.Find(home, s => s.IsDisguised).Grade, Is.EqualTo(70));
        }

        [Test]
        public void ADeal_IsPricedByTheTubsItTakes()
        {
            var slots = InventoryRules.CreateEmpty(4);
            slots[0] = ItemStack.Create(k_Powder, 2, 9000, grade: 90);
            slots[1] = ItemStack.Create(k_Powder, 2, 8000, grade: 30);
            Assert.That(BlendRules.GradeTaken(slots, k_Powder, 2, 0), Is.EqualTo(30), "the older tubs go first");
            Assert.That(BlendRules.GradeTaken(slots, k_Powder, 4, 0), Is.EqualTo(60));
            Assert.That(BlendRules.GradeTaken(slots, k_Powder, 5, 0), Is.Zero, "not enough");
            Assert.That(slots[0].Quantity, Is.EqualTo(2), "asking changes nothing");
        }

        [Test]
        public void Noise_CarriesFurtherAfterCurfew()
        {
            var near = new Vector3(m_Settings.HearRadius - 1f, 2f, 0f);
            var far = new Vector3(m_Settings.HearRadius + 2f, 0f, 0f);
            Assert.That(BlendRules.Hears(near, Vector3.zero, false, m_Settings), Is.True);
            Assert.That(BlendRules.Hears(far, Vector3.zero, false, m_Settings), Is.False);
            Assert.That(BlendRules.Hears(far, Vector3.zero, true, m_Settings), Is.True);
            Assert.That(BlendRules.Licence(0, m_Settings), Is.Zero, "free without the Blender Licensing Law");
            Assert.That(BlendRules.Licence(3, m_Settings), Is.EqualTo(3 * m_Settings.LicenceUnits));
        }

        [TestCase("  Iron   Broccoli ", "Iron Broccoli")]
        [TestCase("<size=900>BIG</size>", "size900BIGsize")]
        [TestCase("Whey 2 Go! & Co.", "Whey 2 Go! & Co.")]
        [TestCase("", "Plain")]
        [TestCase("<<>>", "Plain")]
        [TestCase(null, "Plain")]
        [TestCase("abcdefghijklmnopqrstuvwxyz", "abcdefghijklmnopqrstuv")]
        public void BrandNames_AreCleanedUp(string typed, string expected) =>
            Assert.That(BlendRules.CleanName(typed, "Plain"), Is.EqualTo(expected));

        [Test]
        public void TheBrand_IsWhatCustomersAskFor()
        {
            Assert.That(m_Powder.FormatAmount(2), Is.EqualTo("2 tubs of homemade powder"));
            m_Powder.Brand = "Iron Broccoli";
            Assert.That(m_Powder.FormatAmount(2), Is.EqualTo("2 tubs of Iron Broccoli"));
        }

        [Test]
        public void TheBrand_IsSaved_AndOlderSavesStillLoad()
        {
            var loaded = SaveRules.FromJson(SaveRules.ToJson(new SaveData { PowderBrand = "Iron Broccoli", PowderFlavour = 2, PowderTubsMade = 9 }));
            Assert.That(loaded.PowderBrand, Is.EqualTo("Iron Broccoli"));
            Assert.That(loaded.PowderFlavour, Is.EqualTo(2));
            Assert.That(loaded.PowderTubsMade, Is.EqualTo(9));
            var old = SaveRules.FromJson("{\"Version\":11,\"Cash\":50,\"Fridge\":[{\"Product\":1,\"Quantity\":2,\"SpoilAt\":3.0}]}");
            Assert.That(old, Is.Not.Null);
            Assert.That(BlendRules.CleanName(old.PowderBrand, "Plain"), Is.EqualTo("Plain"));
            Assert.That(SaveRules.ToSlots(old.Fridge, 2)[0].Grade, Is.Zero);
            Assert.That(BlendRules.CleanFlavour(99, m_Settings), Is.Zero);
        }

        [Test]
        public void TheBlender_NeedsTheGarageFirst()
        {
            var garage = ScriptableObject.CreateInstance<UpgradeDefinition>();
            var blender = ScriptableObject.CreateInstance<UpgradeDefinition>();
            blender.Requires = garage;
            var list = new[] { garage, blender };
            Assert.That(ProgressRules.CanBuy(list, 1, 0, 0, true, 1000), Is.EqualTo(UpgradeResult.NeedsOther));
            Assert.That(ProgressRules.CanBuy(list, 1, ProgressRules.WithUpgrade(0, 0), 0, true, 1000), Is.EqualTo(UpgradeResult.Ok));
            Object.DestroyImmediate(garage);
            Object.DestroyImmediate(blender);
            Assert.That(FurnitureRules.Explain(PlaceCheck.WrongPlace), Does.Contain("garage"));
        }

        [Test]
        public void TheGamesData_HasThePowderAtTheEnd()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>("Assets/_Project/Data/ProductCatalog.asset");
            var progress = AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset");
            Assert.That(catalog.Get(4).Id, Is.EqualTo("whey"), "saves store positions: the old products stay put");
            Assert.That(catalog.Get(11), Is.EqualTo(progress.Homemade));
            Assert.That(progress.Upgrades[6].Effect, Is.EqualTo(UpgradeEffect.Blender));
            Assert.That(progress.Upgrades[6].Requires.Effect, Is.EqualTo(UpgradeEffect.Garage));
        }
    }
}
