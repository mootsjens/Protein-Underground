using System.Collections.Generic;
using ProteinUnderground.Base;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Raids;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Who trains when, what it does for them, and the Ministry's wellness inspections of the crew's gyms.</summary>
    public partial class SalesDirector
    {
        readonly NetworkVariable<int> m_InspectedClub = new();
        /// <summary>Server time (real seconds) at which the inspector walks in.</summary>
        readonly NetworkVariable<double> m_InspectionAt = new();
        readonly NetworkVariable<bool> m_GymCleared = new();

        // Host only.
        int m_NextInspectionDay;
        bool m_InspectionJudged, m_SeenGoods;
        readonly HashSet<int> m_SeenMembers = new();
        readonly HashSet<ulong> m_SeenPlayers = new();

        /// <summary>The gym being inspected, from the warning until the inspector is gone, or 0.</summary>
        internal int InspectedClub => IsSpawned ? m_InspectedClub.Value : 0;
        /// <summary>Seconds since the inspector walked in; negative during the warning.</summary>
        internal float InspectionClock => (float)(NetworkManager.ServerTime.Time - m_InspectionAt.Value);
        internal bool CanClearGym(int club) => InspectedClub == club && !m_GymCleared.Value && InspectionClock < GymRules.RoundSeconds;

        // ================================================================ development menu (F9)

        float m_TestWorkoutsUntil = -1;

        /// <summary>Host: every member may set off now, whatever the hour.</summary>
        internal void ServerTestWorkouts()
        {
            if (IsServer) m_TestWorkoutsUntil = Time.time + 60;
        }

        internal void ServerTestInspection() =>
            ServerStartInspection(Open(MembershipRules.West) ? MembershipRules.West : MembershipRules.East);

        // ================================================================ workouts

        internal bool ServerWantsWorkout(int customer, double now, out MembershipDesk desk)
        {
            desk = null;
            var c = GetCustomerState(customer);
            var days = DayDirector.Instance;
            if (c.GymMembership == 0 || !days || !days.IsSpawned || days.IsCurfewNow || !Open(c.GymMembership)
                || (Time.time > m_TestWorkoutsUntil && !GymRules.TimeToTrain(customer, days.Day, c.LastWorkout, DayRules.HourOfDay(now)))
                || InspectedClub == c.GymMembership || HasOrderSoon(customer, now)) return false;
            desk = MembershipDesk.Find(c.GymMembership);
            return desk;
        }

        internal bool ServerMustLeaveGym(int customer, int club, double now)
        {
            var days = DayDirector.Instance;
            return GetCustomerState(customer).GymMembership != club || !Open(club) || (days && days.IsCurfewNow)
                || Runners.RunnerDirector.IsEmployed(customer) || TryGetMeetingOrder(customer, now, out _)
                || (InspectedClub == club && m_GymCleared.Value);
        }

        bool HasOrderSoon(int customer, double now)
        {
            foreach (var order in m_Orders)
                if (order.CustomerIndex == customer && order.State == OrderState.Accepted
                    && order.WindowStart - now < SalesRules.Hours(GymRules.ClearBeforeOrderHours)) return true;
            return false;
        }

        internal void ServerFinishedSet(int customer, double now)
        {
            var state = GetCustomerState(customer);
            state.LastWorkout = DayDirector.Instance ? DayDirector.Instance.Day : state.LastWorkout;
            m_CustomerStates[customer] = state;
            int index = GrowthIndex(customer);
            if (index < 0) return;
            var growth = m_Growth[index];
            if (growth.Train(now, GymRules.GrowthHoursPerSet, BuyerGrowthRates.Current)) m_Growth[index] = growth;
        }

        // ================================================================ inspections

        void ServerInspectionTick(double now)
        {
            var days = DayDirector.Instance;
            if (!days || !days.IsSpawned) return;
            if (InspectedClub != 0)
            {
                ServerRunInspection();
                return;
            }
            int west = Members(MembershipRules.West), east = Members(MembershipRules.East);
            if (west + east == 0) return;
            if (m_NextInspectionDay == 0) m_NextInspectionDay = days.Day + 2;
            var raids = RaidDirector.Instance;
            if (!GymRules.InspectionDue(days.Day, m_NextInspectionDay, DayRules.HourOfDay(now)) || days.IsCurfewNow
                || (raids && raids.Phase != RaidPhase.None)) return;
            ServerStartInspection(east == 0 || (west > 0 && Random.value < .5f) ? MembershipRules.West : MembershipRules.East);
        }

        int Members(int club)
        {
            int count = 0;
            if (!Open(club)) return 0;
            foreach (var c in m_CustomerStates) if (c.GymMembership == club) count++;
            return count;
        }

        internal void ServerStartInspection(int club)
        {
            if (!IsServer || InspectedClub != 0 || !MembershipDesk.Find(club)) return;
            m_InspectionJudged = m_SeenGoods = false;
            m_SeenMembers.Clear();
            m_SeenPlayers.Clear();
            m_GymCleared.Value = false;
            m_InspectionAt.Value = NetworkManager.ServerTime.Time + GymRules.WarningSeconds;
            m_InspectedClub.Value = club;
            InspectionWarningRpc(club);
        }

        void ServerRunInspection()
        {
            float clock = InspectionClock;
            var desk = MembershipDesk.Find(InspectedClub);
            if (!desk || clock >= GymRules.RoundSeconds + GymRules.LeaveSeconds)
            {
                if (!m_InspectionJudged) m_NextInspectionDay = GymRules.NextInspectionDay(DayDirector.Instance.Day, Random.value);
                m_InspectedClub.Value = 0;
                return;
            }
            if (clock < 0 || m_InspectionJudged) return;
            if (clock < GymRules.RoundSeconds)
            {
                ServerLookAround(desk);
                return;
            }
            m_InspectionJudged = true;
            m_NextInspectionDay = GymRules.NextInspectionDay(DayDirector.Instance.Day, Random.value);
            var state = GameState.Instance;
            var heat = HeatDirector.Instance;
            int members = m_SeenMembers.Count;
            int fine = GymRules.Fine(members, m_SeenGoods, Regime.RegimeDirector.Modifiers.FineMultiplier, state.Total);
            if (fine > 0) state.PayOfficial(fine);
            if (heat)
            {
                if (members == 0 && !m_SeenGoods) heat.ServerCoolDistrict(GymRules.CleanRelief);
                else heat.ServerAddDistrictHeat(members * GymRules.HeatPerMember + (m_SeenGoods ? GymRules.HeatForGoods : 0));
                foreach (var id in m_SeenPlayers)
                {
                    var player = HeatDirector.FindPlayer(id);
                    if (player) heat.ServerAddHeat(player, GymRules.HeatForGoods);
                }
            }
            InspectionResultRpc(InspectedClub, members, m_SeenGoods, fine);
        }

        /// <summary>Everything in plain sight during the round counts: huge members, open goods in storage and on players.</summary>
        void ServerLookAround(MembershipDesk desk)
        {
            var heat = HeatDirector.Instance;
            var furniture = FurnitureDirector.Instance;
            if (!heat || !furniture) return;
            double now = GameState.Instance.Now;
            foreach (var npc in CustomerNpc.All)
                if (npc && npc.GymClub == desk.Club && GrowthAt(npc.CustomerIndex, now) >= heat.Settings.ConspicuousBonus)
                    m_SeenMembers.Add(npc.CustomerIndex);
            int area = furniture.AreaAt(desk.transform.position);
            if (area < 0) return;
            foreach (var player in PlayerHeat.All)
                if (player && !player.IsBusy && furniture.AreaAt(player.transform.position) == area && HeatDirector.CarriesUndisguised(player))
                {
                    m_SeenPlayers.Add(player.OwnerClientId);
                    m_SeenGoods = true;
                }
            if (m_SeenGoods) return;
            var contraband = HeatDirector.ContrabandMask();
            foreach (var container in FindObjectsByType<InventoryContainer>())
                if (container.IsSpawned && container.Installed && container.Kind != ContainerKind.Backpack && container.Kind != ContainerKind.Stash
                    && furniture.AreaAt(container.transform.position) == area
                    && SearchRules.CarriesUndisguised(container.Snapshot(), contraband))
                {
                    m_SeenGoods = true;
                    return;
                }
        }

        /// <summary>Host: bedtime. The inspector goes home too, and comes back another day.</summary>
        void ServerCancelInspection()
        {
            if (InspectedClub == 0) return;
            if (!m_InspectionJudged && DayDirector.Instance) m_NextInspectionDay = DayDirector.Instance.Day + 1;
            m_InspectedClub.Value = 0;
        }

        [Rpc(SendTo.Server)]
        internal void ClearGymRpc(int club, RpcParams args = default)
        {
            var desk = MembershipDesk.Find(club);
            if (!CanClearGym(club) || !desk
                || !InteractionRules.IsClientInRange(NetworkManager, args.Receive.SenderClientId, desk.transform.position)) return;
            m_GymCleared.Value = true;
        }

        static string ClubName(int club) => club == MembershipRules.West ? "Westside Gym" : "Eastside Club";

        [Rpc(SendTo.Everyone)]
        void InspectionWarningRpc(int club)
        {
            if (!GameState.Instance) return;
            Audio.GameAudio.PlayLocal(Audio.SoundId.Whistle);
            UI.PhoneController.PushLocalText("Big Ron", $"Wellness inspector's walking to the {ClubName(club)}. One minute. "
                + "Big members go out the door, open goods go out of sight. Reception can send everyone home.", GameState.Instance.Now);
        }

        [Rpc(SendTo.Everyone)]
        void InspectionResultRpc(int club, int members, bool goods, int fine)
        {
            if (!GameState.Instance) return;
            bool clean = members == 0 && !goods;
            Audio.GameAudio.PlayLocal(clean ? Audio.SoundId.SearchClean : Audio.SoundId.SearchCaught);
            string found = members > 0 ? $"{members} citizen{(members == 1 ? "" : "s")} with unlicensed shoulders" : "";
            if (goods) found += (found.Length > 0 ? " and " : "") + "protein in plain sight";
            UI.PhoneController.PushLocalText("Wellness Inspectorate", clean
                ? $"The {ClubName(club)} has passed. Nobody was sweating, growing or enjoying themselves. Exemplary."
                : $"Inspection of the {ClubName(club)}: {found}. The fine is ${fine}. Please exercise less.", GameState.Instance.Now);
        }
    }
}
