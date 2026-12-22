using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Dealers: trust, the client list of eight, the bag, the cut and saves.</summary>
    public class DealerTests
    {
        const double k_Now = 2.4;
        RunnerSettings m_Settings;
        CustomerDefinition m_Customer;
        EconomyTestData m_Data;

        [SetUp]
        public void SetUp()
        {
            m_Settings = ScriptableObject.CreateInstance<RunnerSettings>();
            m_Customer = ScriptableObject.CreateInstance<CustomerDefinition>();
            m_Customer.CanRun = true;
            m_Data = new EconomyTestData();
            m_Customer.WantedProducts.Add(m_Data.Eggs);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(m_Settings);
            Object.DestroyImmediate(m_Customer);
            m_Data.Dispose();
        }

        bool Offers(int loyalty = 80, int rank = 2, bool known = true, bool offered = false, bool dealing = false, int dealers = 0) =>
            DealerRules.ShouldOffer(m_Customer, known, loyalty, rank, offered, dealing, dealers, m_Settings);

        [Test]
        public void Offer_TakesMoreTrustThanRunning()
        {
            Assert.That(m_Settings.DealerLoyalty, Is.GreaterThan(m_Settings.OfferLoyalty));
            Assert.IsTrue(Offers());
            Assert.IsFalse(Offers(loyalty: 79));
            Assert.IsFalse(Offers(rank: 1));
            Assert.IsFalse(Offers(known: false));
            Assert.IsFalse(Offers(offered: true));
            Assert.IsFalse(Offers(dealing: true));
            Assert.IsFalse(Offers(dealers: 1), "one dealer is enough");
        }

        [Test]
        public void Starting_NeedsAnOfferAndAFreePlace()
        {
            Assert.AreEqual(HireResult.Ok, DealerRules.CanStart(m_Customer, true, false, 0, 1));
            Assert.AreEqual(HireResult.NotOffered, DealerRules.CanStart(m_Customer, false, false, 0, 1));
            Assert.AreEqual(HireResult.AlreadyHired, DealerRules.CanStart(m_Customer, true, true, 1, 1));
            Assert.AreEqual(HireResult.CrewFull, DealerRules.CanStart(m_Customer, true, false, 1, 1));
            Assert.AreEqual(HireResult.Unknown, DealerRules.CanStart(null, true, false, 0, 1));
        }

        [Test]
        public void TheList_HoldsEight_AndNoMore()
        {
            long list = 0;
            for (var c = 0; c < 8; c++)
            {
                Assert.AreEqual(AssignResult.Ok, DealerRules.CanAssign(list, c, true, false, false, m_Settings.MaxClients));
                list = RunnerRules.WithBit(list, c);
            }
            Assert.AreEqual(8, DealerRules.Count(list));
            Assert.AreEqual(AssignResult.ListFull, DealerRules.CanAssign(list, 8, true, false, false, m_Settings.MaxClients));
            Assert.AreEqual(AssignResult.AlreadyOnList, DealerRules.CanAssign(list, 3, true, false, false, m_Settings.MaxClients));
        }

        [Test]
        public void TheList_RefusesStrangersStaffAndAnotherDealersCustomers()
        {
            Assert.AreEqual(AssignResult.Stranger, DealerRules.CanAssign(0, 2, false, false, false, 8));
            Assert.AreEqual(AssignResult.WorksForYou, DealerRules.CanAssign(0, 2, true, true, false, 8));
            Assert.AreEqual(AssignResult.OtherDealer, DealerRules.CanAssign(0, 2, true, false, true, 8));
        }

        [Test]
        public void ASavedList_IsCheckedAgain()
        {
            var clean = DealerRules.CleanClients(-1L, 16, 8, c => c != 0 && c != 5);
            Assert.AreEqual(8, DealerRules.Count(clean));
            Assert.IsFalse(RunnerRules.HasBit(clean, 0));
            Assert.IsFalse(RunnerRules.HasBit(clean, 5));
            Assert.IsFalse(RunnerRules.HasBit(clean, 20));
        }

        [Test]
        public void TheCut_IsAFifth_AndNeverMoreThanTheSale()
        {
            Assert.AreEqual(20, DealerRules.Cut(100, m_Settings.DealerCut));
            Assert.AreEqual(9, DealerRules.Cut(45, m_Settings.DealerCut));
            Assert.AreEqual(0, DealerRules.Cut(0, .2f));
            Assert.AreEqual(0, DealerRules.Cut(-5, .2f));
            Assert.AreEqual(30, DealerRules.Cut(30, 4f));
        }

        [Test]
        public void ASale_ShrinksToWhatIsInTheBag()
        {
            var bag = InventoryRules.CreateEmpty(4);
            bag[0] = ItemStack.Create(0, 2, k_Now + 1);
            bag[1] = ItemStack.Create(0, 4, k_Now - 1); // spoiled
            Assert.AreEqual(2, DealerRules.FreshUnits(bag, k_Now));
            Assert.IsTrue(DealerRules.Stocks(bag, m_Customer, m_Data.Catalog, k_Now));
            var order = new Order { Id = 1, ProductIndex = 0, Quantity = 4, Price = 60, Peptides = 1, PeptidePrice = 50 };
            Assert.IsTrue(DealerRules.FitToStock(ref order, bag, 1, k_Now));
            Assert.AreEqual(2, order.Quantity);
            Assert.AreEqual(30, order.Price);
            Assert.AreEqual(0, order.Peptides);
            Assert.AreEqual(0, order.PeptidePrice);

            order = new Order { Id = 2, ProductIndex = 1, Quantity = 1, Price = 12 };
            Assert.IsFalse(DealerRules.FitToStock(ref order, bag, -1, k_Now), "no milk in there");
            bag[0] = ItemStack.Empty;
            Assert.IsFalse(DealerRules.Stocks(bag, m_Customer, m_Data.Catalog, k_Now), "only spoiled eggs left");
        }

        [Test]
        public void Save_RoundTripsTheDealer()
        {
            var bag = InventoryRules.CreateEmpty(8);
            bag[2] = ItemStack.Create(1, 3, 4.5, cover: 1, quality: 77);
            var data = new SaveData { DealerOffers = 1L << 14 };
            data.Runners.Add(new RunnerSave { Customer = 10, Dealer = true, Clients = 0b1011, Cash = 140, Stock = SaveRules.FromSlots(bag) });
            var loaded = SaveRules.FromJson(SaveRules.ToJson(data));
            Assert.AreEqual(1L << 14, loaded.DealerOffers);
            var dealer = loaded.Runners.Single();
            Assert.IsTrue(dealer.Dealer);
            Assert.AreEqual(0b1011, dealer.Clients);
            Assert.AreEqual(140, dealer.Cash);
            Assert.IsTrue(bag.SequenceEqual(SaveRules.ToSlots(dealer.Stock, 8)));
        }

        [Test]
        public void AnOlderSave_HasRunnersButNoDealer()
        {
            var loaded = SaveRules.FromJson("{\"Version\":28,\"Runners\":[{\"Customer\":3,\"UnpaidDays\":1,\"Auto\":true}]}");
            Assert.IsNotNull(loaded);
            Assert.AreEqual(3, loaded.Runners.Single().Customer);
            Assert.IsFalse(loaded.Runners[0].Dealer);
            Assert.AreEqual(0, loaded.Runners[0].Cash);
            Assert.AreEqual(0L, loaded.DealerOffers);
        }

        [Test]
        public void Texts_AreFilledIn()
        {
            foreach (var lines in new[] { m_Settings.DealerOfferLines, m_Settings.DealerHiredLines, m_Settings.DealerLowLines,
                         m_Settings.DealerMissingLines, m_Settings.DealerCashLines, m_Settings.DealerSkimLines })
            {
                Assert.IsNotEmpty(lines);
                for (var i = 0; i < lines.Length; i++)
                    Assert.That(RunnerRules.Line(lines, i, "Mo", "Kevin", "eggs", "", 300), Is.Not.Empty.And.Not.Contain("{"));
            }
        }

        [Test]
        public void TheScene_HasABagForEveryDealer()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RunnerSettings>("Assets/_Project/Data/Runners/RunnerSettings.asset");
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Burrows.unity");
            try
            {
                var bags = new List<InventoryContainer>();
                foreach (var root in scene.GetRootGameObjects())
                    bags.AddRange(root.GetComponentsInChildren<InventoryContainer>(true).Where(c => c.Kind == ContainerKind.Dealer));
                Assert.AreEqual(settings.MaxDealers, bags.Count);
                foreach (var bag in bags)
                {
                    Assert.IsFalse(bag.Installed, "raids don't search it as furniture");
                    Assert.IsNotNull(bag.GetComponent<Unity.Netcode.NetworkObject>());
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
