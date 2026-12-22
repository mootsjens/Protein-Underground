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
            var pink = order.Dust <= 0 ? string.Empty : order.Dust == DustRules.Pinch ? " The pink one, please. You know the one."
                : " THE PINK ONE. A full scoop. A pinch does nothing any more.";
            var peptides = order.Peptides <= 0 ? string.Empty
                : $" Oh, and {PeptideRules.Amount(catalog.Get(PeptideIndex(catalog)), order.Peptides)}. ${order.PeptidePrice} extra for those. Cold, please.";
            return template
                .Replace("{amount}", Amount(order, catalog))
                .Replace("{price}", order.Price.ToString())
                .Replace("{bonus}", order.Bonus.ToString())
                .Replace("{spot}", spotName)
                .Replace("{time}", Window(order)) + pink + peptides
                + (order.IsDelivery ? $" Ring my doorbell. I'll tip ${SalesRules.DeliveryTip(order, spotName)} if you're on time." : "");
        }

        static int PeptideIndex(ProductCatalog catalog) =>
            SalesDirector.Instance != null ? PeptideRules.Index(catalog, SalesDirector.Instance.Settings) : -1;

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
                case MessageKind.DustHooked: return "What did you PUT in that? I alphabetised my whole street. The next one has to be the pink one.";
                case MessageKind.DustWantsScoop: return "The pink one's gone quiet. I can't even hear colours any more. Next time: a SCOOP.";
                case MessageKind.DustTooWeak: return message.Value > 0 ? "A pinch? I felt nothing. I need a scoop." : "This isn't pink. Why isn't it PINK?";
                case MessageKind.DustCraving: return "WHERE IS THE PINK ONE. I'm at your garage. I'm doing angry push-ups against your door. People are WATCHING.";
                case MessageKind.Shrinking: return "My sleeves fit again. MY SLEEVES FIT AGAIN. When can you drop off more?";
                case MessageKind.Questioned: return "Two officers stopped me for \"excessive shoulders\". Took my shaker. I said it was lentils. They did not believe me. Lie low.";
                case MessageKind.DustOverIt: return "I slept. I ate a carrot. I think I'm over the pink stuff. Who WAS I?";
                case MessageKind.ArcBeat:
                    var arc = customer.ArcLines ?? new string[0];
                    if (message.Value < 0 || message.Value >= arc.Length)
                        return string.Empty;
                    return arc[message.Value] + (ArcRules.IsLast(message.Value, arc.Length) ? ArcRules.GiftLine(customer.ArcGift, customer.ArcGiftAmount) : string.Empty);
                case MessageKind.Rage:
                    switch ((RageTarget)message.Value)
                    {
                        case RageTarget.Officer: return "AN OFFICER TOLD ME TO \"CALM DOWN\". SO I CALMED HIM DOWN. INTO A HEDGE. Might need to lie low for a bit.";
                        case RageTarget.Billboard: return "THE BILLBOARD SMILED AT ME. NOBODY SMILES AT ME. It's in pieces now. The cops are on their way, I can hear them.";
                        default: return "I'M FINE. I'M SO FINE. I JUST YELLED AT A PIGEON FOR TEN MINUTES. Cops are coming over, which is a bit much.";
                    }
                case MessageKind.SizeBeat:
                    var size = customer.SizeLines ?? new string[0];
                    return message.Value >= 0 && message.Value < size.Length ? size[message.Value] : string.Empty;
                case MessageKind.CounterRefused: return "Ha. No. Original price or nothing.";
                case MessageKind.DealDone when order.IsSpecial:
                    return $"{customer.ThanksLine} And ${order.Bonus} on top, as promised." +
                           (message.Value > 0 ? $" (+${message.Value})"
                               : message.Value < 0 ? $" (-${-message.Value})" : string.Empty);
                case MessageKind.DealDone:
                    var sold = catalog.Get(order.ProductIndex);
                    if (order.Id > 0 && Powder.BlendDirector.IsMade(sold))
                        return message.Value > 0 ? $"{customer.ThanksLine} (+${message.Value})"
                            : message.Value < 0 ? $"Honestly? Not your best work, this {sold.SaleName}. I knocked off ${-message.Value}." : customer.ThanksLine;
                    return message.Value > 0 ? $"{customer.ThanksLine} (+${message.Value} tip)" : customer.ThanksLine;
                case MessageKind.DealLate: return customer.LateLine;
                case MessageKind.Missed: return customer.AnnoyedLine;
                case MessageKind.Ignored: return "Guess you're busy. Never mind.";
                case MessageKind.Spooked:
                    return message.Value > 0
                        ? $"{customer.SpookedLine} (Back around {message.Value / 60:00}:{message.Value % 60:00}.)"
                        : customer.SpookedLine;
                case MessageKind.StreetContact: return "Keeping your number. I'll text when I need more.";
                case MessageKind.StreetReferral:
                    var citizen = director.Citizens != null ? director.Citizens.Get(message.Value) : null;
                    return customer.IntroLine.Replace("{referrer}", citizen != null ? citizen.DisplayName : "Someone on the street");
                case MessageKind.Referral:
                    var referrer = roster.Get(message.Value);
                    return customer.IntroLine.Replace("{referrer}", referrer != null ? referrer.DisplayName : "A friend");
                case MessageKind.DealerOffer:
                    var dealing = Runners.RunnerDirector.Instance != null ? Runners.RunnerDirector.Instance.Settings : null;
                    return dealing == null ? string.Empty : Runners.RunnerRules.Line(dealing.DealerOfferLines, message.CustomerIndex);
                case MessageKind.RunnerOffer:
                    return customer.RunnerPitch + (message.Value > 0
                        ? $" (${message.Value} to sign, ${customer.RunnerWage} a day.)"
                        : $" (${customer.RunnerWage} a day.)");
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
                case DealResult.SpoiledStock: return "They won't take spoiled stock.";
                case DealResult.NotAccepted: return "That order isn't on any more.";
                case DealResult.TooAngry: return "You're too wound up. They backed away from you.";
                default: return "That didn't work.";
            }
        }
    }
}
