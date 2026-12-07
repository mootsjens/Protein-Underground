using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// A cheap crate of empty packaging: buys a bundle of empty wrappers into your backpack. The crates in the garage sell at
    /// <see cref="CoverDefinition.Price"/>; Granny Edda's at the farm at <see cref="CoverDefinition.FarmPrice"/>, with a remark.
    /// </summary>
    public class CoverStall : MonoBehaviour, IInteractable
    {
        [SerializeField] int m_CoverIndex;
        [Tooltip("Granny Edda's crate at the farm: dearer, and she has something to say about it.")]
        [SerializeField] bool m_AtFarm;
        [Tooltip("Shown with the price (Edda's remark).")]
        [SerializeField] string m_Line;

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
                var price = DisguiseDirector.Instance.BundlePrice(m_CoverIndex, m_AtFarm);
                var line = string.IsNullOrEmpty(m_Line) ? string.Empty : $"\n{m_Line}";
                return $"Buy {cover.BundleSize} empty {cover.PluralName} (${price})  ·  you carry {carried}{line}";
            }
        }

        public void Interact() => DisguiseDirector.Instance.RequestBuy(m_CoverIndex, m_AtFarm);
    }
}
