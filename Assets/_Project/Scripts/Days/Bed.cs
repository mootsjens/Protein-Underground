using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Days
{
    /// <summary>
    /// The garage bed. Players get in (or out) of bed; once everyone free is in bed, the host's press
    /// ends the day.
    /// </summary>
    public class Bed : MonoBehaviour, IInteractable
    {
        static DayDirector Director => DayDirector.Instance;

        public bool CanInteract => Director != null && Director.IsSpawned && PlayerHeat.Local != null && !PlayerHeat.Local.IsJailed;

        public string InteractionText
        {
            get
            {
                var director = Director;
                var local = PlayerHeat.Local;
                if (director == null || local == null)
                    return string.Empty;
                if (!director.CanSleepNow)
                    return $"Bed: too early to sleep (from {director.Settings.SleepFromHour:00}:00)";
                var count = $"{director.InBedCount}/{DayDirector.FreePlayers} in bed";
                var isHost = director.IsServer;
                if (isHost && director.EveryoneInBed)
                    return "End the day: everyone is in bed";
                if (director.IsInBed(local.OwnerClientId))
                    return isHost ? $"Waiting for the others ({count}). Get out of bed" : $"Get out of bed ({count}, the host ends the day)";
                return $"Sleep ({count})";
            }
        }

        public void Interact() => Director.RequestSleep();
    }
}
