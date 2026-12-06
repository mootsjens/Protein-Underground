using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>The jail front desk: pay bail for a jailed friend.</summary>
    public class JailDesk : MonoBehaviour, IInteractable
    {
        PlayerHeat Prisoner
        {
            get
            {
                foreach (var player in PlayerHeat.All)
                {
                    if (player != null && player.IsJailed && player != PlayerHeat.Local)
                        return player;
                }
                return null;
            }
        }

        public bool CanInteract => HeatDirector.Instance != null && HeatDirector.Instance.IsSpawned && PlayerHeat.Local != null
                                   && !PlayerHeat.Local.IsJailed;

        public string InteractionText
        {
            get
            {
                var prisoner = Prisoner;
                var bail = HeatDirector.Instance != null ? HeatDirector.Instance.Settings.Bail : 0;
                return prisoner != null
                    ? $"Pay bail for {prisoner.DisplayName} (${bail})"
                    : "Front desk: \"Nobody to bail out. Yet.\"";
            }
        }

        public void Interact()
        {
            var prisoner = Prisoner;
            if (prisoner != null)
                HeatDirector.Instance.RequestBail(prisoner.OwnerClientId);
        }
    }
}
