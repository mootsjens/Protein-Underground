using System;

namespace ProteinUnderground.Progress
{
    /// <summary>The steps of Ron's Plan (0.1.13), the crew's first run through the business. Kept by the host, saved.</summary>
    [Flags]
    public enum PlanStep
    {
        None = 0,
        BuyGoods = 1,
        GetPackaging = 2,
        Pack = 4,
        Sell = 8,
        PayRon = 16,
        /// <summary>Meet Big Ron for the loan (0.1.18): the crew starts with nothing.</summary>
        MeetRon = 32,
        /// <summary>Put something up for sale on Flexlist (0.1.19): customers only text about what's listed.</summary>
        ListGoods = 64,
    }

    /// <summary>Big Ron's teaching texts, in the order he checks them. Each is sent once per player (remembered on their PC).</summary>
    public enum GuideTip
    {
        CarryingUnpacked = 0,
        NeedPackaging = 1,
        PourItOut = 2,
        StockTheShelf = 3,
        FirstPacked = 4,
        FirstOrder = 5,
        HeatRising = 6,
        Curfew = 7,
        Jailed = 8,
        PlanDone = 9,
        FirstSale = 10,
        Runners = 11,
        Gym = 12,
    }

    /// <summary>What the local player's game looks like right now, as far as Ron's tips care.</summary>
    public struct GuideObservation
    {
        public bool CarryingUnpacked;  // protein in the backpack that isn't packed
        public bool HasPackaging;      // store packaging or groceries in the backpack, or packaging on the bench shelf
        public bool HasPourable;       // oat milk or kale smoothies still to pour out
        public bool HasStorePackaging; // poured cartons, bags or silken tofu in the backpack
        public bool HasPacked;         // packed goods in the backpack
        public bool PendingOrder;      // a customer's order waiting for an answer
        public float Heat;
        public float Hour;
        public bool Jailed;
        public int Rank;
        public PlanStep Plan;
    }

    /// <summary>Ron's Plan and when Big Ron texts what (pure).</summary>
    public static class GuideRules
    {
        public static readonly PlanStep[] Steps = { PlanStep.MeetRon, PlanStep.BuyGoods, PlanStep.GetPackaging, PlanStep.Pack, PlanStep.ListGoods, PlanStep.Sell, PlanStep.PayRon };
        public const PlanStep All = PlanStep.MeetRon | PlanStep.BuyGoods | PlanStep.GetPackaging | PlanStep.Pack | PlanStep.ListGoods | PlanStep.Sell | PlanStep.PayRon;

        public const float HeatTipAt = 25f;
        public const float CurfewTipHour = 20f;
        public const float GymTipHour = 12f;
        public const int RunnerTipRank = 1; // Hustler: runners start offering

        public static bool IsDone(PlanStep plan, PlanStep step) => (plan & step) == step;

        public static bool IsComplete(PlanStep plan) => (plan & All) == All;

        /// <summary>The first step not done yet, in order; None once the plan is complete.</summary>
        public static PlanStep Current(PlanStep plan)
        {
            foreach (var step in Steps)
            {
                if (!IsDone(plan, step))
                    return step;
            }
            return PlanStep.None;
        }

        public static int DoneCount(PlanStep plan)
        {
            var n = 0;
            foreach (var step in Steps)
            {
                if (IsDone(plan, step))
                    n++;
            }
            return n;
        }

        /// <summary>The plan of a loaded game. Before version 7 there was no plan: a crew with any reputation has clearly done the basics.</summary>
        public static PlanStep Migrate(int version, int saved, int reputation, bool loanPaidOff)
        {
            var plan = version >= 7 ? (PlanStep)saved & All : reputation > 0 ? PlanStep.BuyGoods | PlanStep.GetPackaging | PlanStep.Pack | PlanStep.Sell : PlanStep.None;
            // Paying Ron back means you met him (0.1.18).
            // Saves from before Flexlist (version 11) have everything listed already.
            if (version < 11)
                plan |= PlanStep.ListGoods;
            return loanPaidOff ? plan | PlanStep.PayRon | PlanStep.MeetRon : plan;
        }

        public static bool WasSent(long sent, GuideTip tip) => (sent & (1L << (int)tip)) != 0;

        public static long MarkSent(long sent, GuideTip tip) => sent | (1L << (int)tip);

        /// <summary>
        /// The tip Ron should send now, or null. Teaching tips stop once the plan is complete (he only comments after that);
        /// warnings about heat, curfew and jail come once to everyone.
        /// </summary>
        public static GuideTip? NextTip(in GuideObservation o, long sent)
        {
            var learning = !IsComplete(o.Plan);
            if (Due(GuideTip.Jailed, o.Jailed, sent))
                return GuideTip.Jailed;
            if (learning)
            {
                if (Due(GuideTip.CarryingUnpacked, o.CarryingUnpacked, sent))
                    return GuideTip.CarryingUnpacked;
                if (Due(GuideTip.NeedPackaging, o.CarryingUnpacked && !o.HasPackaging, sent))
                    return GuideTip.NeedPackaging;
                if (Due(GuideTip.PourItOut, o.HasPourable, sent))
                    return GuideTip.PourItOut;
                if (Due(GuideTip.StockTheShelf, o.HasStorePackaging, sent))
                    return GuideTip.StockTheShelf;
                if (Due(GuideTip.FirstPacked, o.HasPacked, sent))
                    return GuideTip.FirstPacked;
                if (Due(GuideTip.FirstOrder, o.PendingOrder && (o.HasPacked || IsDone(o.Plan, PlanStep.Pack)), sent)) // once there is something to sell
                    return GuideTip.FirstOrder;
                if (Due(GuideTip.FirstSale, IsDone(o.Plan, PlanStep.Sell), sent))
                    return GuideTip.FirstSale;
            }
            if (Due(GuideTip.Runners, o.Rank >= RunnerTipRank, sent))
                return GuideTip.Runners;
            if (Due(GuideTip.Gym, IsDone(o.Plan, PlanStep.Sell) && o.Hour >= GymTipHour && o.Hour < CurfewTipHour, sent))
                return GuideTip.Gym;
            if (Due(GuideTip.HeatRising, o.Heat >= HeatTipAt, sent))
                return GuideTip.HeatRising;
            if (Due(GuideTip.Curfew, o.Hour >= CurfewTipHour, sent))
                return GuideTip.Curfew;
            if (Due(GuideTip.PlanDone, !learning, sent))
                return GuideTip.PlanDone;
            return null;
        }

        static bool Due(GuideTip tip, bool condition, long sent) => condition && !WasSent(sent, tip);

        /// <summary>
        /// One unread text from Ron at a time: the next waits until his chat has been read, or until the last one has been
        /// waiting <paramref name="patienceMinutes"/> game minutes (it popped up on screen anyway).
        /// </summary>
        public static bool CanSend(int ronUnread, double now, double lastSentAt, float patienceMinutes)
        {
            if (ronUnread <= 0)
                return true;
            return (now - lastSentAt) * 24.0 * 60.0 >= patienceMinutes;
        }
    }
}
