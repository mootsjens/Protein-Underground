using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>The garage workbench: packs every stack in your backpack that has a cover in stock.</summary>
    public class PackingBench : MonoBehaviour, IInteractable
    {
        public bool CanInteract => DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsSpawned
                                   && InventoryContainer.LocalBackpack != null;

        public string InteractionText
        {
            get
            {
                var director = DisguiseDirector.Instance;
                var state = GameState.Instance;
                var backpack = InventoryContainer.LocalBackpack;
                if (director == null || state == null || backpack == null)
                    return string.Empty;
                var packable = DisguiseRules.CountPackable(backpack.Snapshot(), director.CoverProducts(state.Catalog),
                    director.StockSnapshot(), state.Now);
                var fee = packable * director.PackFeePerStack;
                var licence = fee > 0 ? $" (blender licence: ${fee})" : string.Empty;
                return packable > 0
                    ? $"Pack {packable} {(packable == 1 ? "stack" : "stacks")} into disguises{licence}"
                    : "Workbench: nothing to disguise (buy covers from the crates)";
            }
        }

        public void Interact() => DisguiseDirector.Instance.RequestPack();
    }
}
