using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>A passer-by. What they like, their budget and their loyalty to the regime stay hidden.</summary>
    [Serializable]
    public class CitizenProfile
    {
        public string DisplayName = "Citizen";
        public Color Color = Color.gray;
        [Tooltip("The part of town they live in and stroll through.")]
        public World.TownArea Area;
        public List<ProductDefinition> Likes = new List<ProductDefinition>();
        [Tooltip("The most they will pay for one offer.")]
        [Min(1)] public int Budget = 30;
        [Tooltip("0 = hates the regime, 1 = would report their own gran.")]
        [Range(0f, 1f)] public float RegimeLoyalty = 0.3f;
        [Tooltip("A true believer: photographs and reports anything illegal they notice, every time. Never buys, and can't be talked out of it.")]
        public bool AlwaysSnitches;
    }

    /// <summary>The wandering citizens (0.1.6). Index matches CitizenNpc.m_CitizenIndex.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Citizen Roster", fileName = "CitizenRoster")]
    public class CitizenRoster : ScriptableObject
    {
        public List<CitizenProfile> Citizens = new List<CitizenProfile>();

        public int Count => Citizens.Count;
        public CitizenProfile Get(int index) => index >= 0 && index < Citizens.Count ? Citizens[index] : null;
    }

    /// <summary>Anyone a player can walk up to and offer goods to: citizens, customers and (unwisely) officers.</summary>
    public interface IOfferTarget
    {
        Unity.Netcode.NetworkObject NetworkObject { get; }
        string OfferName { get; }
        /// <summary>Host only: the hidden facts that decide the answer.</summary>
        OfferTarget ServerOfferTarget(ProductDefinition product, int productIndex);
        /// <summary>Host only: index into the customer roster when this is a customer, else -1.</summary>
        int CustomerIndex { get; }
    }

    /// <summary>Local: opens the offer panel. The UI listens; the world objects only raise it.</summary>
    public static class StreetOffer
    {
        public static event Action<IOfferTarget> OpenRequested;

        public static void Open(IOfferTarget target)
        {
            var tooAngry = SalesDirector.LocalDealBlock(target);
            if (tooAngry != null)
            {
                UI.PhoneController.Toast("Too angry", tooAngry, true);
                return;
            }
            OpenRequested?.Invoke(target);
        }

        /// <summary>Every sale starts with handing the goods over: the UI listens and calls <see cref="HandoverRequest.Done"/>.</summary>
        public static event Action<HandoverRequest> HandoverRequested;

        public static void Handover(HandoverRequest request) => HandoverRequested?.Invoke(request);

        public static bool Likes(List<ProductDefinition> likes, ProductDefinition product) =>
            product != null && likes != null && likes.Contains(product);
    }

    /// <summary>A sale waiting for its goods: who gets them, what they get, and what to send the host once they have it all.</summary>
    public sealed class HandoverRequest
    {
        public string BuyerName = string.Empty;
        public Unity.Netcode.NetworkObject Buyer;
        public List<HandoverNeed> Needs = new List<HandoverNeed>();
        public Action Done;
    }
}
