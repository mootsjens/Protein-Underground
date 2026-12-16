using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>Big Ron's envelope pinned up in the garage: pay back his loan here (opens the envelope panel).</summary>
    public class LoanEnvelope : MonoBehaviour, IInteractable
    {
        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned;

        public string InteractionText
        {
            get
            {
                var director = ProgressDirector.Instance;
                var state = GameState.Instance;
                if (director == null || state == null)
                    return string.Empty;
                if (!director.LoanTaken)
                    return "Big Ron's envelope";
                return director.LoanPaidOff || director.LoanOwed <= 0
                    ? "Big Ron's envelope (paid off)"
                    : $"Pay Big Ron  ·  ${director.LoanOwed} owed";
            }
        }

        public void Interact() => UI.ProgressUIController.OpenLoan();
    }

}
