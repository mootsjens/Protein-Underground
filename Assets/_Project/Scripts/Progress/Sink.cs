using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>A sink (garage, Edda's kitchen): washes spilled whey off, and pours out oat milk and kale smoothies from the
    /// co-op so their rinsed cartons can be packed with (0.1.11). Since 0.1.15 you tip each carton out by hand
    /// (<see cref="UI.SinkSession"/>).</summary>
    public class Sink : MonoBehaviour, IInteractable
    {
        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned && !UI.SinkSession.IsPouring;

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
                    ? $"Pour out {pourable}"
                    : "Sink";
            }
        }

        public void Interact()
        {
            var manager = NetworkManager.Singleton;
            if (manager != null && !ProgressDirector.IsDusty(manager.LocalClientId) && Pourable(out _) > 0)
            {
                var tooAngry = Gains.PlayerMuscle.LocalDelicateBlock();
                if (tooAngry != null)
                {
                    UI.PhoneController.Toast("Too angry", tooAngry, true);
                    return;
                }
                if (!UI.SinkSession.Begin(transform.parent != null ? transform.parent : transform))
                    Law.DisguiseDirector.Instance?.RequestPour(); // no sink view in this scene: the old one-press pour
            }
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
