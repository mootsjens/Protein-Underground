using NUnit.Framework;
using ProteinUnderground.Progress;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.13: Ron's Plan and when Big Ron texts which tip.</summary>
    public class GuideTests
    {
        [Test]
        public void ThePlan_GoesInOrder_AndIsCompleteWithAllSevenSteps()
        {
            var plan = PlanStep.None;
            Assert.That(GuideRules.Current(plan), Is.EqualTo(PlanStep.MeetRon), "0.1.18: first, meet Big Ron for the loan");
            plan |= PlanStep.MeetRon;
            Assert.That(GuideRules.Current(plan), Is.EqualTo(PlanStep.BuyGoods));
            plan |= PlanStep.BuyGoods | PlanStep.Pack;
            Assert.That(GuideRules.Current(plan), Is.EqualTo(PlanStep.GetPackaging), "the first step not done, even if a later one is");
            Assert.That(GuideRules.DoneCount(plan), Is.EqualTo(3));
            plan |= PlanStep.GetPackaging | PlanStep.Sell;
            Assert.That(GuideRules.Current(plan), Is.EqualTo(PlanStep.ListGoods), "0.1.19: put it up on Flexlist before anyone texts");
            plan |= PlanStep.ListGoods;
            Assert.That(GuideRules.IsComplete(plan), Is.False);
            Assert.That(GuideRules.Current(plan), Is.EqualTo(PlanStep.PayRon));
            plan |= PlanStep.PayRon;
            Assert.That(GuideRules.IsComplete(plan), Is.True);
            Assert.That(GuideRules.Current(plan), Is.EqualTo(PlanStep.None));
        }

        [Test]
        public void OlderSaves_WithAName_HaveTheBasicsDone()
        {
            Assert.That(GuideRules.Migrate(6, 0, 0, false), Is.EqualTo(PlanStep.ListGoods), "a crew that never sold anything starts the plan");
            Assert.That(GuideRules.Migrate(6, 0, 40, false), Is.EqualTo(PlanStep.BuyGoods | PlanStep.GetPackaging | PlanStep.Pack | PlanStep.Sell | PlanStep.ListGoods));
            Assert.That(GuideRules.Migrate(5, 0, 40, true), Is.EqualTo(GuideRules.All));
            Assert.That(GuideRules.Migrate(7, (int)PlanStep.BuyGoods, 40, false), Is.EqualTo(PlanStep.BuyGoods | PlanStep.ListGoods), "version 7 keeps what was saved");
        }

        [Test]
        public void Tips_ComeWhenUseful_InOrder_AndOnlyOnce()
        {
            var o = new GuideObservation { Hour = 8f };
            long sent = 0;
            Assert.That(GuideRules.NextTip(o, sent), Is.Null, "nothing to say yet");

            o.CarryingUnpacked = true;
            Assert.That(GuideRules.NextTip(o, sent), Is.EqualTo(GuideTip.CarryingUnpacked));
            sent = GuideRules.MarkSent(sent, GuideTip.CarryingUnpacked);
            Assert.That(GuideRules.NextTip(o, sent), Is.EqualTo(GuideTip.NeedPackaging), "unpacked and nothing to pack with");
            sent = GuideRules.MarkSent(sent, GuideTip.NeedPackaging);
            Assert.That(GuideRules.NextTip(o, sent), Is.Null);

            o.HasPourable = true;
            o.HasStorePackaging = true;
            Assert.That(GuideRules.NextTip(o, sent), Is.EqualTo(GuideTip.PourItOut));
            sent = GuideRules.MarkSent(sent, GuideTip.PourItOut);
            Assert.That(GuideRules.NextTip(o, sent), Is.EqualTo(GuideTip.StockTheShelf));
            sent = GuideRules.MarkSent(sent, GuideTip.StockTheShelf);
            Assert.That(GuideRules.WasSent(sent, GuideTip.PourItOut), Is.True);
            Assert.That(GuideRules.NextTip(o, sent), Is.Null, "each tip once");
        }

        [Test]
        public void AfterThePlan_RonStopsTeaching_ButStillWarns()
        {
            var o = new GuideObservation { Plan = GuideRules.All, CarryingUnpacked = true, HasPacked = true, PendingOrder = true, Hour = 9f };
            Assert.That(GuideRules.NextTip(o, 0), Is.EqualTo(GuideTip.PlanDone));
            var sent = GuideRules.MarkSent(0, GuideTip.PlanDone);
            Assert.That(GuideRules.NextTip(o, sent), Is.Null, "no teaching tips once the plan is done");
            o.Heat = 30f;
            Assert.That(GuideRules.NextTip(o, sent), Is.EqualTo(GuideTip.HeatRising));
            o.Jailed = true;
            Assert.That(GuideRules.NextTip(o, sent), Is.EqualTo(GuideTip.Jailed), "jail comes first");
        }

        [Test]
        public void OneUnreadTextAtATime_UnlessItHasWaitedLongEnough()
        {
            const double now = 1.5;
            Assert.That(GuideRules.CanSend(0, now, now, 45f), Is.True);
            Assert.That(GuideRules.CanSend(1, now, now - 10.0 / 1440.0, 45f), Is.False);
            Assert.That(GuideRules.CanSend(1, now, now - 50.0 / 1440.0, 45f), Is.True);
        }

        [Test]
        public void TheKevinJob_RunsUntilTheFirstSale_UnlessSkipped()
        {
            Assert.That(GuideRules.StoryActive(PlanStep.None, false), Is.True, "0.1.31: a new game starts with Big Ron's job");
            Assert.That(GuideRules.StoryActive(PlanStep.MeetRon | PlanStep.BuyGoods | PlanStep.ListGoods, false), Is.True);
            Assert.That(GuideRules.StoryActive(PlanStep.None, true), Is.False, "I know the drill");
            Assert.That(GuideRules.StoryActive(PlanStep.Sell, false), Is.False, "a crew that has sold has done the job (and older saves)");
        }

        [Test]
        public void TheKevinJob_RonBriefsEachStepOnce_InPlanOrder()
        {
            var plan = PlanStep.None;
            var briefed = PlanStep.None;
            Assert.That(GuideRules.BriefingDue(plan, briefed), Is.EqualTo(PlanStep.MeetRon));
            briefed |= PlanStep.MeetRon;
            Assert.That(GuideRules.BriefingDue(plan, briefed), Is.EqualTo(PlanStep.None), "once per step");
            plan |= PlanStep.MeetRon;
            Assert.That(GuideRules.BriefingDue(plan, briefed), Is.EqualTo(PlanStep.BuyGoods));
            plan |= PlanStep.BuyGoods | PlanStep.GetPackaging | PlanStep.Pack | PlanStep.ListGoods | PlanStep.Sell;
            Assert.That(GuideRules.BriefingDue(plan, briefed), Is.EqualTo(PlanStep.PayRon), "steps done in one go skip straight to the current one");
            Assert.That(GuideRules.BriefingDue(GuideRules.All, briefed), Is.EqualTo(PlanStep.None));
        }

        [Test]
        public void TheKevinJob_KeepsTheTipsHisBriefingsAlreadySay()
        {
            var o = new GuideObservation { Hour = 8f, CarryingUnpacked = true, Story = true };
            Assert.That(GuideRules.NextTip(o, 0), Is.Null, "Ron's briefing already said to pack it");
            o.HasPourable = true;
            Assert.That(GuideRules.NextTip(o, 0), Is.EqualTo(GuideTip.PourItOut), "the story doesn't cover pouring out oat milk");
            o.Story = false;
            Assert.That(GuideRules.NextTip(o, 0), Is.EqualTo(GuideTip.CarryingUnpacked), "after the job the tips come as before");
        }

        [Test]
        public void TheKevinJob_RonCallsWhenAnOfficerIsCloseToGoodsInTheOpen()
        {
            Assert.That(GuideRules.WalkByCall(true, true, 10f, 14f), Is.True);
            Assert.That(GuideRules.WalkByCall(true, false, 10f, 14f), Is.False, "nothing in the open");
            Assert.That(GuideRules.WalkByCall(true, true, 30f, 14f), Is.False, "too far away");
            Assert.That(GuideRules.WalkByCall(false, true, 10f, 14f), Is.False, "not during the story");
        }

        [Test]
        public void TheKevinJob_CheckpointChecksPackedGoods_OnlyWithNothingInTheOpen()
        {
            var packed = ProteinUnderground.Economy.ItemStack.Create(0, 12, 5.0, cover: 1, quality: 80);
            var open = ProteinUnderground.Economy.ItemStack.Create(0, 12, 5.0);
            var empty = ProteinUnderground.Economy.ItemStack.Empty;
            Assert.That(ProteinUnderground.Law.SearchRules.StoryCheckpoint(new[] { packed, empty }), Is.True);
            Assert.That(ProteinUnderground.Law.SearchRules.StoryCheckpoint(new[] { packed, open }), Is.False, "eggs in the open: a real search, not the lesson");
            Assert.That(ProteinUnderground.Law.SearchRules.StoryCheckpoint(new[] { empty }), Is.False, "nothing to check");
        }
    }
}
