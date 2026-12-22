using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// Cashier Fern at the Green Leaf Co-op (0.1.29): talk to her and buy everything the co-op sells from one screen. Legal, the only
    /// packaging in town, and it fools officers. Buying a lot in one day gets her talking (and adds heat).
    /// </summary>
    public class CoopCounter : MonoBehaviour, IInteractable, IShop
    {
        static DisguiseDirector Director => DisguiseDirector.Instance;
        static GrocerySettings Settings => Director != null ? Director.GrocerySettings : null;

        public event Action<PurchaseResult, string> Answered;

        void OnEnable() => DisguiseDirector.CoopAnswered += OnAnswered;
        void OnDisable() => DisguiseDirector.CoopAnswered -= OnAnswered;

        public bool CanInteract => IsOpen;
        public string InteractionText => "Shop at the Green Leaf Co-op";
        public void Interact() => Shops.Open(this);

        public string ShopName => "Green Leaf Co-op";
        public string Motto => "Plants. Peace. Compliance.";
        public string Keeper => Settings != null ? Settings.CashierName : "Cashier";
        public string Theme => "coop";
        public string Badge => Settings != null ? $"Packaging today: {Director.LocalBoughtToday} of {Settings.FreeUnitsPerDay}" : string.Empty;
        public string Locked => null;
        public bool IsOpen => Director != null && Director.IsSpawned && Settings != null;
        public Vector3 Position => transform.position;

        public string Greeting() => Settings != null ? Pick(Settings.GreetingLines) : string.Empty;
        public List<ShopItem> Items() => Director.CoopItems();
        public void OnOpened() => Director.RequestCoopStatus();
        public void RequestCheckout(int[] basket) => Director.RequestCoopCheckout(basket);

        public string Warning(List<ShopItem> items, int[] basket)
        {
            var units = ShopRules.PackagingUnits(items, basket);
            return units > 0 && GroceryRules.Noticed(Director.LocalBoughtToday, units, Settings)
                ? $"More than {Settings.FreeUnitsPerDay} pieces of packaging a day gets noticed: +{GroceryRules.BuyHeat(Director.LocalBoughtToday, units, Settings):0.#} heat."
                : null;
        }

        void OnAnswered(PurchaseResult result, bool noticed)
        {
            var s = Settings;
            if (s == null)
                return;
            Answered?.Invoke(result, result switch
            {
                PurchaseResult.Ok => Pick(noticed ? s.NoticedLines : s.ThanksLines),
                PurchaseResult.NotEnoughMoney => s.NoCashLine,
                PurchaseResult.BackpackFull => s.NoRoomLine,
                PurchaseResult.TooFarAway => s.TooFarLine,
                PurchaseResult.CashRefused => "Fern glances at the door. " + MoneyRules.CashRefusedLine,
                _ => "Our system is down. It's a notebook. It fell on the floor.",
            });
        }

        static string Pick(string[] lines) => lines == null || lines.Length == 0 ? string.Empty : lines[UnityEngine.Random.Range(0, lines.Length)];
    }
}
