using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// The garage workbench: wraps every stack in your backpack at once, using the empty wrappers you carry
    /// (one per unit). Anywhere else, wrapping is slow and done by hand (see <see cref="UI.WrapController"/>).
    /// </summary>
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
                var slots = backpack.Snapshot();
                var covers = director.CoverProducts(state.Catalog);
                var wrappers = director.WrapperProducts(state.Catalog);
                var packable = DisguiseRules.CountPackable(slots, covers, wrappers, state.Now);
                var fee = packable * director.PackFeePerStack;
                var licence = fee > 0 ? $" (blender licence: ${fee})" : string.Empty;
                if (packable > 0)
                    return $"Wrap {packable} {(packable == 1 ? "stack" : "stacks")} at the bench{licence}";
                for (var i = 0; i < slots.Length; i++)
                {
                    if (DisguiseRules.CheckWrap(slots, i, covers, wrappers, state.Now, out _) == DisguiseRules.WrapCheck.NeedWrappers)
                        return "Workbench: not enough empty wrappers (buy them at the crates)";
                }
                return "Workbench: nothing to wrap";
            }
        }

        public void Interact() => DisguiseDirector.Instance.RequestPack();
    }
}
