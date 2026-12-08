using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>A sink: washes spilled whey off (garage, Edda's kitchen).</summary>
    public class Sink : MonoBehaviour, IInteractable
    {
        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned;

        public string InteractionText
        {
            get
            {
                var manager = NetworkManager.Singleton;
                var dusty = manager != null && ProgressDirector.IsDusty(manager.LocalClientId);
                return dusty ? "Wash the whey off" : "Sink (you're clean)";
            }
        }

        public void Interact() => ProgressDirector.Instance?.RequestWash();
    }
}
