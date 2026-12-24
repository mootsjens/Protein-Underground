using NUnit.Framework;
using ProteinUnderground.Regime;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Every decree comes with the Ministry's reason, naming what the crew did.</summary>
    public class DecreeReasonTests
    {
        static readonly string[] k_ShippedIds =
        {
            "hen_registration", "dairy_danger", "early_curfew", "kale_watch", "blender_licensing", "smile_mondays",
            "egg_shape_ordinance", "lentil_levy", "informant_bounty", "sleeve_mandate", "powder_registry", "walk_dont_run", "assembly_limit", "sniffer_dogs",
        };

        DecreeDefinition m_Decree;

        [SetUp]
        public void SetUp()
        {
            m_Decree = ScriptableObject.CreateInstance<DecreeDefinition>();
            m_Decree.Id = "hen_registration";
            m_Decree.Trigger = DecreeTrigger.ProductSold;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(m_Decree);

        [Test]
        public void EveryShippedDecree_HasItsOwnLines()
        {
            foreach (var id in k_ShippedIds)
                Assert.IsTrue(DecreeReasons.HasBuiltIn(id), id);
        }

        [Test]
        public void WhenTheCrewCausedIt_TheReasonNamesTheCountAndTheBrand()
        {
            var reason = DecreeReasons.For(m_Decree, 14, "Gainz & Co", "Eggs");
            StringAssert.Contains("14", reason);
            StringAssert.Contains("Gainz & Co", reason);
            StringAssert.DoesNotContain("{", reason);
        }

        [Test]
        public void WithoutABrand_TheMinistryBlamesAHooligan()
        {
            StringAssert.Contains(DecreeReasons.NoBrand, DecreeReasons.For(m_Decree, 14, "", "Eggs"));
        }

        [Test]
        public void WhenNothingCausedIt_TheReasonIsQuiet()
        {
            var quiet = DecreeReasons.For(m_Decree, 1, "Gainz & Co", "Eggs");
            StringAssert.DoesNotContain("Gainz & Co", quiet);
            StringAssert.DoesNotContain("{", quiet);
        }

        [Test]
        public void ADecreesOwnLine_WinsOverTheBuiltInOne()
        {
            m_Decree.Reason = "{count} omelettes, {brand}.";
            Assert.AreEqual("3 omelettes, Pump Inc.", DecreeReasons.For(m_Decree, 3, "Pump Inc", "Eggs"));
        }

        [Test]
        public void AnUnknownDecree_GetsAGenericReason()
        {
            m_Decree.Id = "something_new";
            var blame = DecreeReasons.For(m_Decree, 5, "Pump Inc", "Eggs", 1);
            StringAssert.Contains("5", blame);
            StringAssert.DoesNotContain("{", blame);
            Assert.IsNotEmpty(DecreeReasons.For(m_Decree, 0, "", "", -7));
        }

        [Test]
        public void ProductNameIsLowerCase()
        {
            m_Decree.Id = "powder_registry";
            StringAssert.Contains("whey protein", DecreeReasons.For(m_Decree, 9, "Pump Inc", "Whey protein"));
        }
    }
}
