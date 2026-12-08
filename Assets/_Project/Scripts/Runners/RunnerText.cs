using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Runners
{
    /// <summary>Words for runners on the phone and in prompts. Local only.</summary>
    public static class RunnerText
    {
        public static string Status(int customerIndex)
        {
            var director = RunnerDirector.Instance;
            var i = director != null ? director.IndexOf(customerIndex) : -1;
            return i < 0 ? "not working for you" : Status(director.Get(i));
        }

        public static string Status(in RunnerState r)
        {
            var sales = SalesDirector.Instance;
            var state = GameState.Instance;
            var order = default(Order);
            var hasOrder = sales != null && r.OrderId > 0 && sales.TryGetOrder(r.OrderId, out order);
            var to = hasOrder ? RunnerDirector.Name(order.CustomerIndex) : "a customer";
            var carrying = r.CarryQty > 0 && state != null && state.Catalog.Get(r.CarryProduct) != null
                ? state.Catalog.Get(r.CarryProduct).FormatAmount(r.CarryQty)
                : null;
            switch (r.Status)
            {
                case RunnerStatus.Idle: return "waiting at the garage";
                case RunnerStatus.ToFridge: return $"heading to the garage fridge for {to}'s order";
                case RunnerStatus.ToCustomer: return carrying != null ? $"taking {carrying} to {to}" : $"on the way to {to}";
                case RunnerStatus.Waiting:
                    return hasOrder && state != null && state.Now < order.WindowStart
                        ? $"waiting for {to} until {SalesText.Clock(order.WindowStart)}"
                        : $"waiting for {to} at {(hasOrder ? sales.SpotName(order) : "the spot")}";
                case RunnerStatus.Returning: return r.CarryCash > 0 ? $"bringing ${r.CarryCash} back to the cash drop" : "walking back to the garage";
                case RunnerStatus.Searched: return "being searched!";
                case RunnerStatus.Jailed:
                    var bail = RunnerDirector.Instance != null && RunnerDirector.Instance.Settings != null ? RunnerDirector.Instance.Settings.Bail : 0;
                    return $"in jail until day {GameClock.DayNumber(r.JailedUntil)}, {SalesText.Clock(r.JailedUntil)} (bail ${bail} at the jail desk)";
                case RunnerStatus.OffDuty: return $"staying home: no wage in the tin ({r.UnpaidDays} unpaid day{(r.UnpaidDays == 1 ? "" : "s")})";
                default: return string.Empty;
            }
        }

        /// <summary>Five dots for a 0-1 trait, for example "●●●○○".</summary>
        public static string Dots(float value)
        {
            var filled = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(value) * 5f), 0, 5);
            return new string('●', filled) + new string('○', 5 - filled);
        }

        public static string Traits(CustomerDefinition c) =>
            c == null ? string.Empty : $"Speed {Dots(c.RunnerSpeed)}  Stealth {Dots(c.RunnerStealth)}  Honesty {Dots(c.RunnerHonesty)}";

        public static string Answer(RunnerAnswer answer, string value, out bool bad)
        {
            bad = true;
            switch (answer)
            {
                case RunnerAnswer.Hired: bad = false; return $"{value} works for you now. Keep the wage tin in the garage topped up.";
                case RunnerAnswer.HireRankTooLow: return "The crew isn't known enough on the street yet (reach Hustler).";
                case RunnerAnswer.HireCrewFull: return $"Your crew is full ({value} runners at this rank). Fire someone or rank up.";
                case RunnerAnswer.HireNoCash: return $"Not enough crew cash for the ${value} signing fee.";
                case RunnerAnswer.Sent: bad = false; return $"{value} is on it.";
                case RunnerAnswer.NoFreeRunner: return "No runner is free right now.";
                case RunnerAnswer.AlreadyClaimed: return $"{value} is already on that order.";
                case RunnerAnswer.OrderNotOn: return "That order isn't on any more.";
                case RunnerAnswer.TooFar: return "Too far away.";
                case RunnerAnswer.TinIn: bad = false; return $"${value} into the wage tin.";
                case RunnerAnswer.TinOut: bad = false; return $"You took ${value} out of the wage tin.";
                case RunnerAnswer.TinEmpty: return "The wage tin is empty.";
                case RunnerAnswer.NoCash: return "The crew doesn't have that much cash.";
                case RunnerAnswer.Fired: bad = false; return $"{value} is a customer again (and a little hurt).";
                case RunnerAnswer.Bailed: bad = false; return $"{value} is out. They'll walk back to the garage.";
                case RunnerAnswer.NotJailed: return "Nobody to bail out.";
                case RunnerAnswer.CalledBack: bad = false; return $"{value} is coming back to the garage.";
                default: return "That didn't work.";
            }
        }
    }
}
