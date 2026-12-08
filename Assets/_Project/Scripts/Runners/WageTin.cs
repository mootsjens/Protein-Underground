using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Runners
{
    /// <summary>The wage tin on the garage shelf: put crew cash in for the runners' wages, or take it back out.</summary>
    public class WageTin : MonoBehaviour, IInteractable
    {
        public bool CanInteract => RunnerDirector.Instance != null && RunnerDirector.Instance.IsSpawned;

        public string InteractionText
        {
            get
            {
                var director = RunnerDirector.Instance;
                if (director == null)
                    return string.Empty;
                return director.Count > 0
                    ? $"Wage tin  ·  ${director.Tin} inside, tomorrow's wages ${director.TomorrowsWages()}"
                    : $"Wage tin  ·  ${director.Tin} inside (for runners)";
            }
        }

        public void Interact() => UI.ProgressUIController.OpenTin();
    }
}
