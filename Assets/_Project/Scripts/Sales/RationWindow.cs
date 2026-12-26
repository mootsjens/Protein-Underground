using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Window one at the ration depot, the only one that has ever been open. The host decides (<see cref="RationDirector"/>).</summary>
    public class RationWindow : MonoBehaviour, IInteractable
    {
        public static RationWindow Instance { get; private set; }

        void OnEnable() => Instance = this;
        void OnDisable()
        {
            if (Instance == this)
                Instance = null;
        }

        static RationDirector Director => RationDirector.Instance != null && RationDirector.Instance.IsSpawned ? RationDirector.Instance : null;

        public bool CanInteract => Director != null;

        public string InteractionText => Director == null ? string.Empty
            : !RationDirector.Open ? $"Window one (opens at {GossipRules.Opens:00}:00)"
            : Director.HadRation ? "Window one (the crew has had today's ration)"
            : "Collect the crew's ration";

        public void Interact() => Director?.RequestRation();
    }
}
