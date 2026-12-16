using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>The upgrade corkboard in the garage (opens the board panel).</summary>
    public class UpgradeBoard : MonoBehaviour, IInteractable
    {
        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned;

        public string InteractionText
        {
            get
            {
                var director = ProgressDirector.Instance;
                if (director == null || director.Settings == null)
                    return string.Empty;
                return "Upgrade board";
            }
        }

        public void Interact() => UI.ProgressUIController.OpenBoard();
    }

}
