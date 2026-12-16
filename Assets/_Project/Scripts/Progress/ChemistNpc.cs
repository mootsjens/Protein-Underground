using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>The Professor: lab tables and syringes, but only for someone Big Ron sent.</summary>
    public class ChemistNpc : MonoBehaviour, IInteractable, IShop
    {
        public ProgressSettings Settings;

        int m_Greeting;

        public event Action<PurchaseResult, string> Answered;

        void OnEnable() => ProgressDirector.ChemistAnswered += OnAnswered;
        void OnDisable() => ProgressDirector.ChemistAnswered -= OnAnswered;
        void OnAnswered(PurchaseResult result, string line) => Answered?.Invoke(result, line);

        static ProgressDirector Director => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned ? ProgressDirector.Instance : null;

        bool Deals => Director != null && SteroidRules.ChemistDeals(Director.SteroidStep);

        public bool CanInteract => Director != null;

        public string InteractionText => Deals ? $"Shop with {Keeper}" : $"Talk to the man with the hair";

        public void Interact()
        {
            if (!Deals)
            {
                UI.PhoneController.Toast(Keeper, Settings != null ? Settings.ChemistLockedLine : "Ferns.", false);
                return;
            }
            Shops.Open(this);
        }

        public string ShopName => "The Professor's Shed";
        public string Motto => "Ferns. And the other ferns.";
        public string Keeper => Settings != null ? Settings.ChemistName : "The Professor";
        public string Theme => "lab";
        public string Badge => "Ron sent you";
        public string Locked => Deals ? null : Settings != null ? Settings.ChemistLockedLine : "Ferns.";
        public bool IsOpen => Director != null;
        public Vector3 Position => transform.position;

        public string Greeting()
        {
            var lines = Settings != null ? Settings.ChemistGreetings : null;
            return lines == null || lines.Length == 0 ? string.Empty : lines[m_Greeting++ % lines.Length];
        }

        public List<ShopItem> Items() => Director != null ? Director.ChemistItems() : new List<ShopItem>();

        public string Warning(List<ShopItem> items, int[] basket)
        {
            if (items == null || basket == null)
                return null;
            for (var i = 0; i < items.Count && i < basket.Length; i++)
            {
                if (basket[i] > 0 && items[i].Product != null && items[i].Product.Id == "lab-table")
                    return "Comes flat-packed to your door. Put it up anywhere in your place.";
            }
            return null;
        }

        public void OnOpened() { }

        public void RequestCheckout(int[] basket) => Director?.RequestChemistCheckout(basket);

        void Update()
        {
            var local = Player.FirstPersonController.Local;
            if (local == null)
                return;
            var to = local.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 36f || to.sqrMagnitude < 0.01f)
                return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 90f * Time.deltaTime);
        }
    }
}
