using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// A display at the Green Leaf Co-op (0.1.11): buys a bundle of a cover's groceries (silken tofu, oat milk, kale smoothies) into
    /// your backpack. Legal, the only packaging since the crates went (0.1.12), and it fools officers better. Buying a lot in one day
    /// gets the cashier talking (and adds heat).
    /// </summary>
    public class GroceryStall : MonoBehaviour, IInteractable
    {
        [SerializeField] int m_CoverIndex;

        CoverDefinition Cover => DisguiseDirector.Instance != null ? DisguiseDirector.Instance.GetCover(m_CoverIndex) : null;

        public bool CanInteract => DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsSpawned && Cover != null && Cover.Grocery != null;

        public string InteractionText
        {
            get
            {
                var cover = Cover;
                var state = GameState.Instance;
                var backpack = InventoryContainer.LocalBackpack;
                if (cover == null || cover.Grocery == null)
                    return string.Empty;
                var carried = state != null && backpack != null ? DisguiseRules.CountUnits(backpack.Snapshot(), state.Catalog.IndexOf(cover.Grocery)) : 0;
                var price = DisguiseDirector.Instance.GroceryBundlePrice(m_CoverIndex);
                var use = cover.NeedsPouring ? "pour it out at the lock-up sink, pack in the carton" : "nest eggs under it at the workbench";
                return $"Buy {cover.GroceryBundle} {cover.Grocery.DisplayName.ToLowerInvariant()} (${price})  ·  you carry {carried}\n" +
                       $"Legal. Real packaging fools officers better: {use}.";
            }
        }

        public void Interact() => DisguiseDirector.Instance.RequestBuyGrocery(m_CoverIndex);
    }
}
