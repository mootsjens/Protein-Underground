using ProteinUnderground.Economy;
using ProteinUnderground.Progress;
using Unity.Netcode;

namespace ProteinUnderground.Sales
{
    public static class MembershipRules
    {
        // Zero is also the value read from a pre-gym save.
        public const int West = 1, East = 2;
        public static int Capacity(int club) => club == West ? 3 : club == East ? 5 : 0;
        public static int Rate(int club) => club == West ? 105 : club == East ? 135 : 0;
        public static int Loyalty(int club) => club == East ? 30 : 10;

        public static bool CanJoin(CustomerState customer, int club, int count) =>
            count >= 0 && count < Capacity(club) && customer.GymMembership == 0 &&
            customer.Known && customer.Deals > 0 && customer.Loyalty >= Loyalty(club);

        public static int Renewal(CustomerState customer, bool open) =>
            open && customer.Known && customer.Loyalty > 0 ? Rate(customer.GymMembership) : 0;
    }

    public partial class SalesDirector
    {
        static bool Open(int club) => club switch
        {
            MembershipRules.West => ProgressDirector.Has(UpgradeEffect.WestHall) && ProgressDirector.Has(UpgradeEffect.WestGym),
            MembershipRules.East => ProgressDirector.Has(UpgradeEffect.EastDepot) && ProgressDirector.Has(UpgradeEffect.EastGym),
            _ => false
        };

        internal int NextApplicant(int club, out int members)
        {
            members = 0;
            int next = -1;
            for (int i = 0; i < CustomerCount; i++)
            {
                var c = GetCustomerState(i);
                if (c.GymMembership == club) members++;
                // Leave regulars with higher loyalty available for the premium club.
                if (MembershipRules.CanJoin(c, club, members) && m_Roster.Get(i) &&
                    (next < 0 || c.Loyalty < GetCustomerState(next).Loyalty)) next = i;
            }
            return members < MembershipRules.Capacity(club) ? next : -1;
        }

        [Rpc(SendTo.Server)]
        internal void SubscribeRpc(int club, int customer, RpcParams args = default)
        {
            if (!Open(club) || customer < 0 || customer != NextApplicant(club, out _)) return;
            var desk = MembershipDesk.Find(club);
            if (!desk || !InteractionRules.IsClientInRange(NetworkManager, args.Receive.SenderClientId, desk.transform.position)) return;
            var state = GetCustomerState(customer);
            state.GymMembership = club;
            m_CustomerStates[customer] = state;
            JoinedRpc(customer, club);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void JoinedRpc(int customer, int club)
        {
            var person = m_Roster.Get(customer);
            if (person) UI.PhoneController.Toast("Memberships", $"{person.DisplayName} joined for ${MembershipRules.Rate(club)}/day.", false);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void MembershipEndedRpc(int customer)
        {
            var person = m_Roster.Get(customer);
            if (person) UI.PhoneController.Toast("Memberships", $"{person.DisplayName} cancelled. A spot is available.", true);
        }

        internal int ServerCollectDues()
        {
            if (!IsServer) return 0;
            ServerCancelInspection();
            int dues = 0;
            for (int i = 0; i < CustomerCount; i++)
            {
                var c = GetCustomerState(i);
                if (c.GymMembership == 0) continue;
                int fee = MembershipRules.Renewal(c, Open(c.GymMembership));
                if (fee == 0)
                {
                    c.GymMembership = 0;
                    m_CustomerStates[i] = c;
                    MembershipEndedRpc(i);
                }
                dues += fee;
            }
            return dues;
        }
    }
}
