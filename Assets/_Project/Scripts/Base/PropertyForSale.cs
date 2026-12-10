using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Progress;
using UnityEngine;

namespace ProteinUnderground.Base
{
    /// <summary>
    /// The "FOR SALE" sign on a place the crew can buy (the garage's rolled-down door, 0.1.17). E buys it from crew cash;
    /// the host checks it like any catalogue entry (<see cref="ProgressDirector.RequestBuyUpgrade"/>).
    /// </summary>
    public class PropertyForSale : MonoBehaviour, IInteractable
    {
        [Tooltip("The catalogue entry (upgrade index) that buys this place.")]
        [SerializeField] int m_Upgrade = -1;
        [SerializeField] string m_PlaceName = "the garage";

        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned && m_Upgrade >= 0;

        public string InteractionText
        {
            get
            {
                var director = ProgressDirector.Instance;
                var state = GameState.Instance;
                if (director == null || state == null || director.Settings == null || m_Upgrade >= director.Settings.Upgrades.Count)
                    return string.Empty;
                var entry = director.Settings.Upgrades[m_Upgrade];
                switch (ProgressRules.CanBuy(director.Settings.Upgrades, m_Upgrade, director.UpgradeMask, director.Rank, director.LoanPaidOff, state.Cash))
                {
                    case UpgradeResult.AlreadyOwned:
                        return $"{m_PlaceName} is yours";
                    case UpgradeResult.LoanNotPaid:
                        return $"FOR SALE: {m_PlaceName}, ${entry.Cost}. The landlord won't talk to you while you owe Big Ron";
                    case UpgradeResult.RankTooLow:
                        return $"FOR SALE: {m_PlaceName}, ${entry.Cost}. The landlord wants a name on the street first (rank {ProgressRules.RankName(entry.RequiredRank, director.Settings.Ranks)})";
                    case UpgradeResult.NotEnoughMoney:
                        return $"FOR SALE: {m_PlaceName}, ${entry.Cost} (the crew has ${state.Cash})";
                    default:
                        return $"Buy {m_PlaceName} for ${entry.Cost} (crew cash)";
                }
            }
        }

        public void Interact() => ProgressDirector.Instance?.RequestBuyUpgrade(m_Upgrade);
    }
}
