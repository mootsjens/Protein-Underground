using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Angry customers kick off (steroids). Now and then an Angry or Raging regular goes for the nearest Ministry billboard or
    /// officer. It heats the district, but nearby officers drop what they're doing, including a chase, to break it up. That
    /// can be the crew's chance. An officer who reaches the fight questions the customer, who loses some of their gains.
    /// Letting it out calms them down a bit either way.
    /// </summary>
    public partial class SalesDirector
    {
        readonly Dictionary<int, double> m_RageCooldown = new Dictionary<int, double>();
        static readonly List<Vector3> s_Boards = new List<Vector3>();
        static readonly List<Vector3> s_Officers = new List<Vector3>();
        static readonly List<Law.OfficerNpc> s_OfficerList = new List<Law.OfficerNpc>();

        /// <summary>Host: a customer kicked off (customer index, what they went for). For effects and sounds.</summary>
        public static event Action<int, RageTarget> ServerRageStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRageStatics() => ServerRageStarted = null;

        /// <summary>Host, from the growth tick: maybe this customer kicks off now.</summary>
        void ServerMaybeRage(int customer, AngerLevel level, double now, double hours)
        {
            if (m_Settings == null || level < AngerLevel.Angry)
                return;
            if (m_RageCooldown.TryGetValue(customer, out var until) && now < until)
                return;
            if (UnityEngine.Random.value >= RageRules.OutburstChance(level, hours, m_Settings))
                return;
            var npc = CustomerNpc.Find(customer);
            if (npc == null || !npc.ServerCanRage)
                return;

            s_Boards.Clear();
            foreach (var board in World.PropagandaDisplay.Billboards)
                s_Boards.Add(board != null ? board.transform.position : new Vector3(9999f, 0f, 9999f));
            s_Officers.Clear();
            s_OfficerList.Clear();
            foreach (var officer in Law.OfficerNpc.All)
            {
                if (officer == null || !officer.IsOnDuty)
                    continue;
                s_Officers.Add(officer.transform.position);
                s_OfficerList.Add(officer);
            }
            var target = RageRules.PickTarget(npc.transform.position, s_Boards, s_Officers, m_Settings.RageTargetRadius, out var index);
            var spot = target == RageTarget.Billboard ? s_Boards[index]
                : target == RageTarget.Officer ? s_Officers[index]
                : npc.transform.position;
            if (!npc.ServerStartRage(spot, m_Settings.RageSeconds))
                return;

            m_RageCooldown[customer] = now + m_Settings.RageCooldownHours / 24.0;
            Law.HeatDirector.Instance?.ServerAddDistrictHeat(RageRules.Heat(target, m_Settings));
            ServerAddMessage(customer, MessageKind.Rage, 0, (int)target);

            // The officer they went for comes first, then the nearest others.
            var sent = 0;
            if (target == RageTarget.Officer && s_OfficerList[index].ServerRespondToBrawl(npc, m_Settings.RageStatementSeconds))
                sent++;
            while (sent < m_Settings.RageOfficersSent)
            {
                Law.OfficerNpc best = null;
                var bestDistance = m_Settings.RageOfficerRadius;
                foreach (var officer in s_OfficerList)
                {
                    if (officer == null || !officer.CanRespondToBrawl)
                        continue;
                    var distance = Vector3.Distance(officer.transform.position, spot);
                    if (distance <= bestDistance)
                    {
                        best = officer;
                        bestDistance = distance;
                    }
                }
                if (best == null || !best.ServerRespondToBrawl(npc, m_Settings.RageStatementSeconds))
                    break;
                sent++;
            }
            ServerRageStarted?.Invoke(customer, target);
        }

        /// <summary>Host: the outburst is over. They let some anger out; if an officer got there, they were questioned too.</summary>
        public void ServerRageEnded(int customer, bool caught)
        {
            var state = GameState.Instance;
            if (!IsServer || state == null)
                return;
            var now = state.Now;
            var rates = BuyerGrowthRates.Current;
            var index = GrowthIndex(customer);
            if (index < 0)
                return;
            var growth = m_Growth[index];
            growth.Anger = RageRules.Vented(growth.AngerAt(now, rates), m_Settings);
            growth.AngerSince = now;
            if (caught)
            {
                var law = Law.HeatDirector.Instance;
                var heat = law != null ? law.Settings : null;
                growth.Questioned(now, heat != null ? heat.QuestionBonusLost : 0.5f, rates);
                if (customer < m_CustomerStates.Count)
                    ServerAddMessage(customer, MessageKind.Questioned, 0, 0);
            }
            m_Growth[index] = growth;
            var level = AngerLevelOf(growth.AngerAt(now, rates));
            ServerBuyerAngerChanged?.Invoke(customer, level);
        }
    }
}
