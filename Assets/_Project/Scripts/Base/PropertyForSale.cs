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

        internal void Configure(int upgrade, string placeName)
        {
            m_Upgrade = upgrade;
            m_PlaceName = placeName;
        }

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
                        return $"FOR SALE: {m_PlaceName}, ${entry.Cost}. Pay off Big Ron first";
                    case UpgradeResult.RankTooLow:
                        return $"FOR SALE: {m_PlaceName}, ${entry.Cost}. Needs rank {ProgressRules.RankName(entry.RequiredRank, director.Settings.Ranks)}";
                    case UpgradeResult.NeedsOther:
                        return $"Buy {entry.Requires.DisplayName} first";
                    case UpgradeResult.NotEnoughMoney:
                        return $"FOR SALE: {m_PlaceName}, ${entry.Cost}";
                    default:
                        return $"Buy {m_PlaceName} for ${entry.Cost}";
                }
            }
        }

        public void Interact() => ProgressDirector.Instance?.RequestBuyUpgrade(m_Upgrade);
    }
}
