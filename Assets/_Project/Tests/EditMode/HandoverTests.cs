using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Tests
{
    /// <summary>Handing goods over: drag from your bag into the buyer's until they have what was agreed.</summary>
    public class HandoverTests
    {
        const int k_Eggs = 0, k_Milk = 1, k_Peptides = 2;

        static ItemStack[] Bag() => new[]
        {
            ItemStack.Create(k_Eggs, 2, 5),
            ItemStack.Create(k_Eggs, 3, 5),
            ItemStack.Create(k_Milk, 4, 5),
            ItemStack.Create(k_Peptides, 1, 5),
            ItemStack.Empty,
        };

        static HandoverRules Rules(params HandoverNeed[] needs) => new HandoverRules(needs, 5);

        [Test]
        public void AClick_PassesOneUnit_ADrag_PassesWhatTheyStillNeed()
        {
            var bag = Bag();
            var rules = Rules(new HandoverNeed(k_Eggs, 4));
            Assert.That(rules.Give(bag, 0, 1, 0, out var moved), Is.EqualTo(GiveResult.Given));
            Assert.That(moved, Is.EqualTo(1));
            Assert.That(rules.Give(bag, 1, int.MaxValue, 0, out moved), Is.EqualTo(GiveResult.Given));
            Assert.That(moved, Is.EqualTo(3), "the whole stack fits what's left");
            Assert.That(rules.IsComplete(bag), Is.True);
            Assert.That(rules.Give(bag, 0, 1, 0, out _), Is.EqualTo(GiveResult.Enough));
        }

        [Test]
        public void TheWrongProduct_IsRefused()
        {
            var rules = Rules(new HandoverNeed(k_Eggs, 2));
            Assert.That(rules.Give(Bag(), 2, 1, 0, out _), Is.EqualTo(GiveResult.NotWanted));
            Assert.That(rules.Give(Bag(), 4, 1, 0, out _), Is.EqualTo(GiveResult.Empty));
        }

        [Test]
        public void NeverMoreThanTheStackHolds()
        {
            var bag = Bag();
            var rules = Rules(new HandoverNeed(k_Eggs, 5));
            rules.Give(bag, 0, int.MaxValue, 0, out var moved);
            Assert.That(moved, Is.EqualTo(2));
            Assert.That(rules.Give(bag, 0, 1, 0, out _), Is.EqualTo(GiveResult.Empty), "that stack is all across");
            Assert.That(rules.IsComplete(bag), Is.False);
        }

        [Test]
        public void SpoiledGoods_CantBeHandedOver()
        {
            var bag = Bag();
            bag[0] = ItemStack.Create(k_Eggs, 2, 0.5);
            Assert.That(Rules(new HandoverNeed(k_Eggs, 1)).Give(bag, 0, 1, 1.0, out _), Is.EqualTo(GiveResult.Empty));
        }

        [Test]
        public void PeptidesAndProtein_BothHaveToGoAcross()
        {
            var bag = Bag();
            var rules = Rules(new HandoverNeed(k_Eggs, 2), new HandoverNeed(k_Peptides, 1));
            rules.Give(bag, 0, int.MaxValue, 0, out _);
            Assert.That(rules.IsComplete(bag), Is.False, "the vial is still in your bag");
            rules.Give(bag, 3, 1, 0, out _);
            Assert.That(rules.IsComplete(bag), Is.True);
        }

        [Test]
        public void TakingBack_PutsAUnitBackInYourBag()
        {
            var bag = Bag();
            var rules = Rules(new HandoverNeed(k_Eggs, 2));
            Assert.That(rules.TakeBack(0), Is.False);
            rules.Give(bag, 0, 2, 0, out _);
            Assert.That(rules.TakeBack(0), Is.True);
            Assert.That(rules.Remaining(k_Eggs, bag), Is.EqualTo(1));
        }

        [Test]
        public void RepeatedNeeds_AddUp_AndNothingIsNeverComplete()
        {
            var rules = Rules(new HandoverNeed(k_Eggs, 1), new HandoverNeed(k_Eggs, 2), new HandoverNeed(k_Milk, 0));
            Assert.That(rules.Needs.Count, Is.EqualTo(1));
            Assert.That(rules.Needed(k_Eggs), Is.EqualTo(3));
            Assert.That(Rules().IsComplete(Bag()), Is.False);
        }
    
        [Test]
        public void AnOfficerWhoSawTheDeal_FindsPackedGoodsToo()
        {
            var slots = new[] { ItemStack.Create(k_Eggs, 2, 5, cover: 1, quality: 90), ItemStack.Create(k_Milk, 3, 5), ItemStack.Empty };
            var contraband = new[] { true, false, true };
            Assert.That(SearchRules.ContrabandUnits(slots, contraband), Is.EqualTo(2), "packed eggs count; the oat milk doesn't");
            Assert.That(SearchRules.ContrabandUnits(new[] { ItemStack.Empty }, contraband), Is.Zero);
        }
    }
}
