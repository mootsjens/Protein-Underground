using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>Peptides: a premium add-on that only ever goes on top of protein.</summary>
    public class PeptideTests
    {
        const int k_Eggs = EconomyTestData.EggsIndex;
        EconomyTestData m_Data;
        SalesSettings m_S;
        ProductDefinition m_Peptides;
        int m_PeptideIndex;

        [SetUp]
        public void SetUp()
        {
            m_Data = new EconomyTestData();
            m_Peptides = ScriptableObject.CreateInstance<ProductDefinition>();
            m_Peptides.DisplayName = "Peptides";
            m_Peptides.UnitName = "vial";
            m_Peptides.UnitNamePlural = "vials";
            m_Peptides.UnitTakesOf = true;
            m_Peptides.BaseSellPrice = 75;
            m_Peptides.ShelfLifeDays = 4f;
            m_Peptides.MaxStack = 6;
            m_Peptides.BuyerMuscle = 18f;
            m_Peptides.SoldWithProtein = true;
            m_Peptides.ProteinBoost = 0.5f;
            m_Data.Catalog.Products.Add(m_Peptides);
            m_PeptideIndex = m_Data.Catalog.IndexOf(m_Peptides);
            m_S = ScriptableObject.CreateInstance<SalesSettings>();
            m_S.Peptides = m_Peptides;
            m_S.PeptideChance = 0.3f;
            m_S.PeptideLoyaltyBonus = 0.35f;
            m_S.PeptideBudgetShare = 1.6f;
            m_S.MaxPeptideVials = 2;
        }

        [TearDown]
        public void TearDown()
        {
            m_Data.Dispose();
            Object.DestroyImmediate(m_Peptides);
            Object.DestroyImmediate(m_S);
        }

        Order AcceptedOrder(int eggs, int vials)
        {
            var order = new Order
            {
                Id = 1, CustomerIndex = 0, ProductIndex = k_Eggs, Quantity = eggs, Price = 30,
                WindowStart = 0.4, WindowEnd = 0.6, State = OrderState.Accepted,
            };
            PeptideRules.AddTo(ref order, vials, 75);
            return order;
        }

        ItemStack[] Backpack(int eggs, int vials)
        {
            var slots = InventoryRules.CreateEmpty(4);
            if (eggs > 0)
                slots[0] = ItemStack.Create(k_Eggs, eggs, 5, 0, 0, 0);
            if (vials > 0)
                slots[1] = ItemStack.Create(m_PeptideIndex, vials, 4, 0, 0, 0);
            return slots;
        }

        // ---------------------------------------------------------------- who asks

        [Test]
        public void PeptidesAreNeverOrderedOnTheirOwn()
        {
            Assert.That(PeptideRules.VialsWanted(m_Peptides, 500, 100, 75, 1f, m_S, 0f), Is.Zero);
            Assert.That(PeptideRules.CanCarryAddOn(m_Data.Eggs), Is.True);
            Assert.That(PeptideRules.CanCarryAddOn(m_Peptides), Is.False);
        }

        [Test]
        public void VialsFollowTheBudget()
        {
            Assert.That(PeptideRules.Affordable(100, 75, m_S), Is.EqualTo(2), "160 to spend: two vials");
            Assert.That(PeptideRules.Affordable(50, 75, m_S), Is.EqualTo(1));
            Assert.That(PeptideRules.Affordable(30, 75, m_S), Is.Zero, "Kevin can't");
            Assert.That(PeptideRules.Affordable(1000, 75, m_S), Is.EqualTo(2), "never more than the most per order");
        }

        [Test]
        public void RegularsAskMoreOften_ASteepPriceLess()
        {
            var stranger = PeptideRules.Chance(0, 1f, m_S);
            var regular = PeptideRules.Chance(100, 1f, m_S);
            Assert.That(stranger, Is.EqualTo(0.3f).Within(1e-4));
            Assert.That(regular, Is.EqualTo(0.65f).Within(1e-4));
            Assert.That(PeptideRules.Chance(100, 0.5f, m_S), Is.EqualTo(regular * 0.5f).Within(1e-4));
            Assert.That(PeptideRules.VialsWanted(m_Data.Eggs, 100, 0, 75, 1f, m_S, 0.29f), Is.EqualTo(2));
            Assert.That(PeptideRules.VialsWanted(m_Data.Eggs, 100, 0, 75, 1f, m_S, 0.31f), Is.Zero);
        }

        [Test]
        public void AddTo_SetsVialsAndTheirPrice()
        {
            var order = AcceptedOrder(2, 2);
            Assert.That(order.Peptides, Is.EqualTo(2));
            Assert.That(order.PeptidePrice, Is.EqualTo(150));
            Assert.That(order.TotalPrice, Is.EqualTo(180));
        }

        // ---------------------------------------------------------------- the deal

        [Test]
        public void NoVials_NoDeal()
        {
            var order = AcceptedOrder(2, 1);
            Assert.That(SalesRules.ValidateDeal(order, 0.5, m_S, 0f, true, Backpack(2, 0), m_Data.Catalog), Is.EqualTo(DealResult.MissingStock));
            Assert.That(SalesRules.ValidateDeal(order, 0.5, m_S, 0f, true, Backpack(2, 1), m_Data.Catalog), Is.EqualTo(DealResult.Ok));
        }

        [Test]
        public void SpoiledVials_SaySo()
        {
            var order = AcceptedOrder(2, 1);
            var slots = Backpack(2, 0);
            slots[1] = ItemStack.Create(m_PeptideIndex, 1, 0.1, 0, 0, 0); // spoiled before the deal
            Assert.That(SalesRules.ValidateDeal(order, 0.5, m_S, 0f, true, slots, m_Data.Catalog), Is.EqualTo(DealResult.SpoiledStock));
        }

        [Test]
        public void ADeal_TakesProteinAndVials_AndPaysForBoth()
        {
            var order = AcceptedOrder(2, 2);
            var slots = Backpack(3, 3);
            Assert.That(SalesRules.TryCompleteDeal(ref order, slots, 0.5, 1f, m_Data.Catalog, m_S, out var outcome), Is.True);
            Assert.That(SalesRules.CountFresh(slots, k_Eggs, 0.5), Is.EqualTo(1));
            Assert.That(SalesRules.CountFresh(slots, m_PeptideIndex, 0.5), Is.EqualTo(1));
            Assert.That(outcome.PeptidePayment, Is.EqualTo(150));
            Assert.That(outcome.Payment, Is.EqualTo(30 + outcome.Tip + 150));
        }

        [Test]
        public void ADealWithoutTheVials_TakesNothing()
        {
            var order = AcceptedOrder(2, 2);
            var slots = Backpack(2, 1);
            Assert.That(SalesRules.TryCompleteDeal(ref order, slots, 0.5, 1f, m_Data.Catalog, m_S, out _), Is.False);
            Assert.That(SalesRules.CountFresh(slots, k_Eggs, 0.5), Is.EqualTo(2), "the eggs stay in the bag");
            Assert.That(order.State, Is.EqualTo(OrderState.Accepted));
        }

        [Test]
        public void AnOrderWithoutPeptides_WorksAsBefore()
        {
            var order = AcceptedOrder(2, 0);
            var slots = Backpack(2, 0);
            Assert.That(SalesRules.TryCompleteDeal(ref order, slots, 0.5, 1f, m_Data.Catalog, m_S, out var outcome), Is.True);
            Assert.That(outcome.PeptidePayment, Is.Zero);
            Assert.That(outcome.Payment, Is.EqualTo(30 + outcome.Tip));
        }

        // ---------------------------------------------------------------- muscle

        [Test]
        public void PeptidesBoostTheProteinTheyCameWith()
        {
            m_Data.Eggs.BuyerMuscle = 6f;
            Assert.That(PeptideRules.ProteinMuscle(m_Data.Eggs, 2, m_Peptides, 0), Is.EqualTo(12f).Within(1e-4));
            Assert.That(PeptideRules.ProteinMuscle(m_Data.Eggs, 2, m_Peptides, 1), Is.EqualTo(18f).Within(1e-4));
            Assert.That(BuyerDose.For(m_Peptides, 1).Gain, Is.GreaterThan(BuyerDose.For(m_Data.Eggs, 2).Gain), "one vial beats a dozen eggs");
        }

        // ---------------------------------------------------------------- runners

        [Test]
        public void ARunner_TakesBothOrNothing()
        {
            var order = AcceptedOrder(2, 1);
            var fridge = Backpack(2, 0);
            Assert.That(RunnerRules.TryTakeForOrder(fridge, order, m_PeptideIndex, 0.5, false, 1f, out _), Is.False);
            Assert.That(SalesRules.CountFresh(fridge, k_Eggs, 0.5), Is.EqualTo(2), "no vials: the eggs stay in the fridge");

            fridge = Backpack(2, 2);
            Assert.That(RunnerRules.TryTakeForOrder(fridge, order, m_PeptideIndex, 0.5, false, 1f, out var carried), Is.True);
            Assert.That(SalesRules.CountFresh(carried, k_Eggs, 0.5), Is.EqualTo(2));
            Assert.That(SalesRules.CountFresh(carried, m_PeptideIndex, 0.5), Is.EqualTo(1));
            Assert.That(SalesRules.CountFresh(fridge, m_PeptideIndex, 0.5), Is.EqualTo(1));
        }
    }
}
