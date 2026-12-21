using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>The phone's side of dealers: their offer, and on the CREW tab their bag, the cash they hold and who they sell to.</summary>
    public partial class PhoneController
    {
        static string DealerTerms(RunnerDirector runners, CustomerDefinition customer) =>
            $"{RunnerText.Traits(customer)}\nKeeps {Mathf.RoundToInt(runners.Settings.DealerCut * 100f)}% of every sale, no wage. " +
            $"Sells to up to {runners.Settings.MaxClients} customers from a bag you fill.";

        static Button DealerButton(RunnerDirector runners, int customer)
        {
            var free = runners.Dealers < runners.MaxDealers;
            return OrderButton(free ? "MAKE THEM YOUR DEALER" : "YOU HAVE A DEALER", "order-button--accept", () => runners.RequestDealer(customer), free);
        }

        void AddDealerOffer(VisualElement bubble, int customerIndex)
        {
            var runners = RunnerDirector.Instance;
            var customer = RunnerDirector.Customer(customerIndex);
            if (runners == null || !runners.IsSpawned || customer == null)
                return;
            var card = new VisualElement();
            card.AddToClassList("order-card");
            var status = new Label();
            status.AddToClassList("order-status");
            card.Add(status);
            if (RunnerDirector.IsDealer(customerIndex))
            {
                status.text = "DEALS FOR YOU";
                status.AddToClassList("order-status--done");
            }
            else if (!runners.HasOfferedToDeal(customerIndex))
            {
                status.text = "Offer withdrawn";
                status.AddToClassList("order-status--bad");
            }
            else
            {
                status.text = DealerTerms(runners, customer);
                status.style.whiteSpace = WhiteSpace.Normal;
                var row = new VisualElement();
                row.AddToClassList("order-buttons");
                row.Add(DealerButton(runners, customerIndex));
                card.Add(row);
            }
            bubble.Add(card);
        }

        VisualElement DealerBox(string title, string text, Color colour)
        {
            var box = new VisualElement();
            box.AddToClassList("contact");
            box.style.borderLeftColor = colour;
            var name = new Label(title);
            name.AddToClassList("contact-name");
            box.Add(name);
            var bio = new Label(text);
            bio.AddToClassList("contact-bio");
            box.Add(bio);
            m_Scroll.Add(box);
            return box;
        }

        void BuildDealers(RunnerDirector runners, SalesDirector director, GameState state)
        {
            for (var i = 0; i < runners.Count; i++)
            {
                var r = runners.Get(i);
                var customer = RunnerDirector.Customer(r.CustomerIndex);
                if (!r.IsDealer || customer == null)
                    continue;
                var dealer = r.CustomerIndex;
                var count = DealerRules.Count(r.Clients);
                var box = DealerBox($"DEALER · {customer.DisplayName}",
                    $"{DealerTerms(runners, customer)}\nNow: {RunnerText.Status(r)}\nBag: {BagLine(runners.BagOf(r), state)}\n" +
                    $"Holds ${r.CarryCash} of yours. Walk up to them to fill the bag and take the cash.", customer.Color);
                var buttons = new VisualElement();
                buttons.AddToClassList("crew-buttons");
                buttons.Add(OrderButton(r.Auto ? "SELLING: ON" : "SELLING: OFF", null, () => runners.RequestAuto(dealer, !r.Auto), true));
                buttons.Add(OrderButton("FIRE", "order-button--decline", () => runners.RequestFire(dealer), true));
                box.Add(buttons);

                var heading = new Label($"Sells to {count}/{runners.Settings.MaxClients}. Tap a name to add or remove it. They stop texting you.");
                heading.AddToClassList("map-note");
                box.Add(heading);
                foreach (var on in new[] { true, false })
                for (var c = 0; c < director.Roster.Count; c++)
                {
                    if (RunnerRules.HasBit(r.Clients, c) != on || !director.GetCustomerState(c).Known || RunnerDirector.IsEmployed(c)
                        || (!on && runners.DealerOf(c) >= 0))
                        continue;
                    var index = c;
                    var add = !on;
                    var row = new Button(() => runners.RequestAssign(dealer, index, add))
                    {
                        text = $"{(on ? "ON THE LIST" : "+ ADD")} · {RunnerDirector.Name(c)} · wants {RunnerDirector.WantedNames(c)}",
                    };
                    row.AddToClassList("map-row");
                    row.EnableInClassList("map-row--active", on);
                    row.SetEnabled(on || count < runners.Settings.MaxClients);
                    box.Add(row);
                }
            }

            for (var c = 0; c < director.Roster.Count; c++)
            {
                if (!runners.HasOfferedToDeal(c) || RunnerDirector.IsDealer(c))
                    continue;
                var customer = director.Roster.Get(c);
                var box = DealerBox($"{customer.DisplayName} wants to deal for you", DealerTerms(runners, customer), new Color(0.98f, 0.84f, 0.27f));
                var buttons = new VisualElement();
                buttons.AddToClassList("crew-buttons");
                buttons.Add(DealerButton(runners, c));
                box.Add(buttons);
            }
        }

        static string BagLine(InventoryContainer bag, GameState state)
        {
            if (bag == null)
                return "empty";
            var totals = new SortedDictionary<int, int>();
            for (var i = 0; i < bag.Capacity; i++)
            {
                var stack = bag.Get(i);
                if (stack.IsEmpty || Spoilage.IsSpoiled(stack, state.Now))
                    continue;
                totals.TryGetValue(stack.ProductIndex, out var units);
                totals[stack.ProductIndex] = units + stack.Quantity;
            }
            var parts = new List<string>();
            foreach (var pair in totals)
                parts.Add(state.Catalog.Get(pair.Key).FormatAmount(pair.Value));
            return parts.Count == 0 ? "empty" : string.Join(", ", parts);
        }
    }
}
