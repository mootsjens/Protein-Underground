using System;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>Turns synced facts into the words shown on the phone. Local only.</summary>
    public static class SalesText
    {
        public static string Clock(double gameTime)
        {
            var minutes = (int)Math.Floor(SalesRules.HourOfDay(gameTime) * 60);
            return $"{minutes / 60:00}:{minutes % 60:00}";
        }

        /// <summary>The meeting window; a special order is for another day, so it says which.</summary>
        public static string Window(in Order order) =>
            $"{(order.IsSpecial ? $"Day {GameClock.DayNumber(order.WindowStart)}, " : string.Empty)}{Clock(order.WindowStart)}–{Clock(order.WindowEnd)}";

        public static string Amount(in Order order, ProductCatalog catalog)
        {
            var product = catalog.Get(order.ProductIndex);
            return product != null ? product.FormatAmount(order.Quantity) : $"{order.Quantity} units";
        }

        public static string OrderLine(CustomerDefinition customer, in Order order, ProductCatalog catalog, string spotName)
        {
            var lines = order.IsSpecial ? customer.SpecialLines : customer.OrderLines;
            var template = lines != null && lines.Length > 0
                ? lines[Math.Abs(order.Id) % lines.Length]
                : order.IsSpecial ? "Big one: {amount}. ${price}, and ${bonus} on top if you're on time. {spot}, {time}."
                : "Need {amount}. ${price}? {spot}, {time}.";
            return template
                .Replace("{amount}", Amount(order, catalog))
                .Replace("{price}", order.Price.ToString())
                .Replace("{bonus}", order.Bonus.ToString())
                .Replace("{spot}", spotName)
                .Replace("{time}", Window(order));
        }

        public static string MessageLine(in PhoneMessage message, CustomerRoster roster, SalesDirector director, ProductCatalog catalog)
        {
            var customer = roster.Get(message.CustomerIndex);
            if (customer == null)
                return string.Empty;
            director.TryGetOrder(message.OrderId, out var order);
            switch (message.Kind)
            {
                case MessageKind.OrderRequest:
                    return order.Id > 0 ? OrderLine(customer, order, catalog, director.SpotName(order)) : "(old order)";
                case MessageKind.CounterAccepted: return $"Fine. ${message.Value}. Don't make me regret this.";
                case MessageKind.CounterWalkedAway: return $"${message.Value}?! I want protein, not a mortgage. Forget it.";
                case MessageKind.CounterRefused: return "Ha. No. Original price or nothing.";
                case MessageKind.DealDone when order.IsSpecial:
                    return $"{customer.ThanksLine} And ${order.Bonus} on top, as promised." +
                           (message.Value > 0 ? $" (+${message.Value} extra: this was the good stuff)"
                               : message.Value < 0 ? $" (I knocked off ${-message.Value} though. Not your best batch.)" : string.Empty);
                case MessageKind.DealDone:
                    var sold = catalog.Get(order.ProductIndex);
                    if (order.Id > 0 && Powder.BlendDirector.IsMade(sold))
                        return message.Value > 0 ? $"{customer.ThanksLine} (+${message.Value}: {sold.SaleName} is the good stuff)"
                            : message.Value < 0 ? $"Honestly? Not your best work, this {sold.SaleName}. I knocked off ${-message.Value}." : customer.ThanksLine;
                    return message.Value > 0 ? $"{customer.ThanksLine} (+${message.Value} tip for the freshness)" : customer.ThanksLine;
                case MessageKind.DealLate: return customer.LateLine;
                case MessageKind.Missed: return customer.AnnoyedLine;
                case MessageKind.Ignored: return "Guess you're busy. Never mind.";
                case MessageKind.Spooked:
                    return message.Value > 0
                        ? $"{customer.SpookedLine} (Back at the spot around {message.Value / 60:00}:{message.Value % 60:00}, the deal's still on.)"
                        : customer.SpookedLine;
                case MessageKind.StreetContact: return "Keeping your number. I'll text when I need more.";
                case MessageKind.StreetReferral:
                    var citizen = director.Citizens != null ? director.Citizens.Get(message.Value) : null;
                    return customer.IntroLine.Replace("{referrer}", citizen != null ? citizen.DisplayName : "Someone on the street");
                case MessageKind.Referral:
                    var referrer = roster.Get(message.Value);
                    return customer.IntroLine.Replace("{referrer}", referrer != null ? referrer.DisplayName : "A friend");
                case MessageKind.RunnerOffer:
                    return customer.RunnerPitch + (message.Value > 0
                        ? $" (Signing fee: ${message.Value}. Wage: ${customer.RunnerWage} a day.)"
                        : $" (No signing fee. Wage: ${customer.RunnerWage} a day.)");
                default: return string.Empty;
            }
        }

        public static string DealResultLine(DealResult result)
        {
            switch (result)
            {
                case DealResult.TooEarly: return "Too early. They're not ready yet.";
                case DealResult.TooLate: return "Too late. They've gone home.";
                case DealResult.WrongPlace: return "This isn't the meeting spot.";
                case DealResult.CustomerNotThere: return "They're not here yet.";
                case DealResult.MissingStock: return "You don't have enough in your backpack.";
                case DealResult.SpoiledStock: return "They won't take spoiled stock. Nobody wants sad eggs.";
                case DealResult.NotAccepted: return "That order isn't on any more.";
                default: return "That didn't work.";
            }
        }
    }
}
