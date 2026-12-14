using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    /// <summary>A jar on the co-op's baking shelf (0.1.28): buys one unit of an additive. Perfectly legal.</summary>
    public class AdditiveStall : MonoBehaviour, IInteractable
    {
        [Tooltip("Position in the blend settings' additives + 1.")]
        [SerializeField] int m_Extra;

        BlendAdditive Additive => BlendDirector.Instance != null ? AdditiveRules.Get(m_Extra, BlendDirector.Instance.Settings) : null;

        public bool CanInteract => BlendDirector.Instance != null && BlendDirector.Instance.IsSpawned && Additive?.Product != null;

        public string InteractionText
        {
            get
            {
                var product = Additive?.Product;
                var state = GameState.Instance;
                var backpack = InventoryContainer.LocalBackpack;
                if (product == null)
                    return string.Empty;
                var carried = state != null && backpack != null
                    ? Sales.SalesRules.CountFresh(backpack.Snapshot(), state.Catalog.IndexOf(product), state.Now) : 0;
                return $"Buy {product.DisplayName} (${product.BuyPrice})  ·  you carry {carried}\n{Additive.Line} One goes in a batch at the blender.";
            }
        }

        public void Interact() => BlendDirector.Instance.RequestBuyAdditive(m_Extra);
    }
}
