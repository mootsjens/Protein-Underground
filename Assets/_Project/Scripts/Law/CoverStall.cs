using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>A cheap crate of empty packaging: buys a bundle of one cover for the team.</summary>
    public class CoverStall : MonoBehaviour, IInteractable
    {
        [SerializeField] int m_CoverIndex;

        CoverDefinition Cover => DisguiseDirector.Instance != null ? DisguiseDirector.Instance.GetCover(m_CoverIndex) : null;

        public bool CanInteract => DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsSpawned && Cover != null;

        public string InteractionText
        {
            get
            {
                var cover = Cover;
                if (cover == null)
                    return string.Empty;
                var stock = DisguiseDirector.Instance.Stock(m_CoverIndex);
                return $"Buy {cover.BundleSize} {cover.PluralName} (${DisguiseDirector.Instance.BundlePrice(m_CoverIndex)})  ·  team has {stock}";
            }
        }

        public void Interact() => DisguiseDirector.Instance.RequestBuy(m_CoverIndex);
    }
}
