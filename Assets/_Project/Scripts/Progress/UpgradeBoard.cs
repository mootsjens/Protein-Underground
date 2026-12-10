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
                var owned = 0;
                for (var i = 0; i < director.Settings.Upgrades.Count; i++)
                {
                    if (director.Owns(i))
                        owned++;
                }
                return $"Upgrade board  ·  {owned}/{director.Settings.Upgrades.Count} bought";
            }
        }

        public void Interact() => UI.ProgressUIController.OpenBoard();
    }

}
