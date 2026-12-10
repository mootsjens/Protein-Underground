using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Runners;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>The jail front desk: pay bail for a jailed friend, or (0.1.9) for a jailed runner.</summary>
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

        static int JailedRunner
        {
            get
            {
                var runners = RunnerDirector.Instance;
                if (runners == null || !runners.IsSpawned)
                    return -1;
                for (var i = 0; i < runners.Count; i++)
                {
                    if (runners.Get(i).Status == RunnerStatus.Jailed)
                        return runners.Get(i).CustomerIndex;
                }
                return -1;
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
                if (prisoner != null)
                    return $"Pay bail for {prisoner.DisplayName} (${bail})";
                var runner = JailedRunner;
                if (runner >= 0)
                    return $"Pay bail for {RunnerDirector.Name(runner)}, your runner (${RunnerDirector.Instance.Settings.Bail})";
                return "Front desk: \"Nobody to bail out. Yet.\"";
            }
        }

        public void Interact()
        {
            var prisoner = Prisoner;
            if (prisoner != null)
            {
                HeatDirector.Instance.RequestBail(prisoner.OwnerClientId);
                return;
            }
            var runner = JailedRunner;
            if (runner >= 0)
                RunnerDirector.Instance.RequestBail(runner);
        }
    }
}
