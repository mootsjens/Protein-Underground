using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>A sink (garage, Edda's kitchen): washes spilled whey off, and pours out oat milk and kale smoothies from the
    /// co-op so their rinsed cartons can be packed with (0.1.11).</summary>
    public class Sink : MonoBehaviour, IInteractable
    {
        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned;

        public string InteractionText
        {
            get
            {
                var manager = NetworkManager.Singleton;
                var dusty = manager != null && ProgressDirector.IsDusty(manager.LocalClientId);
                if (dusty)
                    return "Wash the whey off";
                var pourable = Pourable(out var per);
                return pourable > 0
                    ? $"Pour out {Mathf.Min(pourable, per)} of your {pourable} (oat milk, kale smoothies) and keep the cartons"
                    : "Sink (you're clean; oat milk from the Green Leaf Co-op gets poured out here)";
            }
        }

        public void Interact()
        {
            var manager = NetworkManager.Singleton;
            if (manager != null && !ProgressDirector.IsDusty(manager.LocalClientId) && Pourable(out _) > 0)
                Law.DisguiseDirector.Instance?.RequestPour();
            else
                ProgressDirector.Instance?.RequestWash();
        }

        static int Pourable(out int perPour)
        {
            perPour = 1;
            var director = Law.DisguiseDirector.Instance;
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            if (director == null || state == null || backpack == null)
                return 0;
            perPour = director.GrocerySettings != null ? director.GrocerySettings.PourUnitsPerUse : 1;
            return Law.GroceryRules.Pourable(backpack.Snapshot(), director.GroceryProducts(state.Catalog), director.StoreWrapperProducts(state.Catalog));
        }
    }
}
