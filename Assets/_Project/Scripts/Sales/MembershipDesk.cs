using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    public sealed class MembershipDesk : MonoBehaviour, IInteractable
    {
        internal int Club;
        internal static MembershipDesk Find(int club)
        {
            foreach (var desk in FindObjectsByType<MembershipDesk>())
                if (desk.Club == club && desk.isActiveAndEnabled) return desk;
            return null;
        }

        public bool CanInteract => SalesDirector.Instance && SalesDirector.Instance.IsSpawned;
        public string InteractionText
        {
            get
            {
                var sales = SalesDirector.Instance;
                int next = sales.NextApplicant(Club, out var members);
                int cap = MembershipRules.Capacity(Club), rate = MembershipRules.Rate(Club);
                string tally = $"{members}/{cap} members · ${members * rate}/day";
                if (members >= cap) return tally + " · Sold out";
                return next >= 0 ? $"Sign {sales.Roster.Get(next).DisplayName} for ${rate}/day · {tally}"
                    : $"{tally} · Need a buyer with {MembershipRules.Loyalty(Club)}+ loyalty and no membership";
            }
        }

        public void Interact()
        {
            var sales = SalesDirector.Instance;
            int next = sales.NextApplicant(Club, out _);
            if (next >= 0) sales.SubscribeRpc(Club, next);
        }
    }
}
