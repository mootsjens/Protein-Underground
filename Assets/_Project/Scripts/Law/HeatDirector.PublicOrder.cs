using System.Collections.Generic;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// Public-order decrees: the Walk, Don't Run Act (no sprinting or cycling in public) and the Assembly Limit (no more than
    /// N players together in public). Breaking one costs heat only when an officer sees it.
    /// Home, the jail, the road out and Edda's farm (south of the checkpoint) are not public.
    /// Nor is anywhere else <see cref="Days.DayDirector.IsSafe"/> calls safe.
    /// </summary>
    public partial class HeatDirector
    {
        readonly Dictionary<ulong, float> m_PublicOrderCaughtAt = new Dictionary<ulong, float>();
        readonly List<PlayerHeat> m_OrderPlayers = new List<PlayerHeat>();
        readonly List<Vector3> m_OrderPositions = new List<Vector3>();
        readonly List<bool> m_OrderPublic = new List<bool>();
        bool m_RunningWarned;

        bool InPublic(PlayerHeat player) =>
            player != null && !player.IsBusy && !World.SewerRules.Below(player.transform.position)
            && PublicOrderRules.InTown(player.transform.position, CheckpointBounds)
            && (Days.DayDirector.Instance == null || !Days.DayDirector.Instance.IsSafe(player.transform.position));

        /// <summary>Host, every tick.</summary>
        void ServerCheckPublicOrder()
        {
            var regime = Regime.RegimeDirector.Modifiers;
            var noRunning = regime.NoRunning;
            var limit = regime.AssemblyLimit;
            if (!noRunning && limit <= 0)
                return;

            m_OrderPlayers.Clear();
            m_OrderPositions.Clear();
            m_OrderPublic.Clear();
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned)
                    continue;
                m_OrderPlayers.Add(player);
                m_OrderPositions.Add(player.transform.position);
                m_OrderPublic.Add(InPublic(player));
            }

            for (var i = 0; i < m_OrderPlayers.Count; i++)
            {
                var player = m_OrderPlayers[i];
                if (!m_OrderPublic[i])
                    continue;
                var controller = player.GetComponent<FirstPersonController>();
                if (PublicOrderRules.BreaksRunningBan(noRunning, controller != null && controller.IsHurrying, true))
                    ServerCaughtBreakingOrder(player, LawNotice.RunningSeen, 0);
                var group = PublicOrderRules.GroupSize(m_OrderPositions, m_OrderPublic, i, m_Settings.AssemblyRadius);
                if (PublicOrderRules.BreaksAssembly(group, limit))
                    ServerCaughtBreakingOrder(player, LawNotice.AssemblySeen, (ulong)group);
            }
        }

        void ServerCaughtBreakingOrder(PlayerHeat player, LawNotice notice, ulong detail)
        {
            var id = player.OwnerClientId;
            m_PublicOrderCaughtAt.TryGetValue(id, out var last);
            if (last > 0f && !PublicOrderRules.CooledDown(Time.time, last, m_Settings.PublicOrderCooldownSeconds))
                return;
            OfficerNpc witness = null;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer != null && officer.IsSpawned && officer.ServerSees(player))
                {
                    witness = officer;
                    break;
                }
            }
            if (witness == null)
                return;
            m_PublicOrderCaughtAt[id] = Time.time;
            ServerAddHeat(player, m_Settings.PublicOrderHeat);
            witness.ServerAddSuspicion(id, m_Settings.PublicOrderSuspicion);
            NoticeRpc(id, notice, detail);
        }

        /// <summary>This PC: the first time the local player hurries in public under the act, a reminder of the law.</summary>
        void ClientWarnPublicOrder()
        {
            if (!IsSpawned)
                return;
            var noRunning = Regime.RegimeDirector.Modifiers.NoRunning;
            if (!noRunning)
            {
                m_RunningWarned = false;
                return;
            }
            var local = PlayerHeat.Local;
            var controller = FirstPersonController.Local;
            if (m_RunningWarned || local == null || controller == null || !controller.IsHurrying || !InPublic(local))
                return;
            m_RunningWarned = true;
            UI.PhoneController.Toast("Walk, Don't Run Act",
                "Running and cycling in public are now against the law. If an officer sees you hurrying, your heat goes up.", true);
        }
    }
}
