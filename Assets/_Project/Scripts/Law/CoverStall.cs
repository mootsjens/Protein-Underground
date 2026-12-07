using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>A cheap crate of empty packaging: buys a bundle of empty wrappers into your backpack.</summary>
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
                var state = GameState.Instance;
                var backpack = InventoryContainer.LocalBackpack;
                if (cover == null)
                    return string.Empty;
                var carried = state != null && backpack != null && cover.Wrapper != null
                    ? DisguiseRules.CountUnits(backpack.Snapshot(), state.Catalog.IndexOf(cover.Wrapper))
                    : 0;
                return $"Buy {cover.BundleSize} empty {cover.PluralName} (${DisguiseDirector.Instance.BundlePrice(m_CoverIndex)})  ·  you carry {carried}";
            }
        }

        public void Interact() => DisguiseDirector.Instance.RequestBuy(m_CoverIndex);
    }
}
