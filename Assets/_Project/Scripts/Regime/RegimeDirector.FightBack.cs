using System;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Regime
{
    /// <summary>Raised on the client that tried to pay an official off.</summary>
    public enum PayOffResult : byte { Ok, TooPoor, NotActive, NotABribe, Busy }

    /// <summary>
    /// Fighting back: every decree has a repeal task (paste posters over its billboards, win the street over, pay off an
    /// official, smash snitch boxes; see <see cref="RepealRules"/>). Finish it and the Ministry repeals the decree early.
    /// Repeals and acts of resistance loosen the regime's grip: on a decree day, a weakened Ministry sometimes can't agree
    /// on a new decree at all.
    /// </summary>
    public partial class RegimeDirector
    {
        readonly NetworkVariable<int> m_Resistance = new NetworkVariable<int>();

        /// <summary>Raised on the client that tried to pay an official off.</summary>
        public static event Action<PayOffResult> PayOffAnswered;

        /// <summary>Resistance points (repeals, crew posters, smashed boxes). Toward the finale.</summary>
        public int Resistance => m_Resistance.Value;

        /// <summary>How tightly the regime holds the town, 0..1.</summary>
        public float Grip => RepealRules.Grip(m_Resistance.Value);

        public RepealPlan PlanFor(DecreeDefinition decree) => RepealRules.PlanFor(decree);

        public int RepealProgress(int decree)
        {
            if (m_Reasons == null)
                return 0;
            for (var i = 0; i < m_Reasons.Count; i++)
            {
                if (m_Reasons[i].Decree == decree)
                    return m_Reasons[i].Repeal;
            }
            return 0;
        }

        public int RepealProgress(DecreeDefinition decree) =>
            decree != null && m_Settings != null ? RepealProgress(m_Settings.Decrees.IndexOf(decree)) : 0;

        void SubscribeFightBack()
        {
            m_Reasons.OnListChanged += OnReasonsChanged;
            m_Resistance.OnValueChanged += OnResistanceChanged;
        }

        void UnsubscribeFightBack()
        {
            m_Reasons.OnListChanged -= OnReasonsChanged;
            m_Resistance.OnValueChanged -= OnResistanceChanged;
        }

        void OnReasonsChanged(NetworkListEvent<DecreeReason> e) => Changed?.Invoke();
        void OnResistanceChanged(int previous, int current) => Changed?.Invoke();

        /// <summary>Host: the crew did something that fights decrees (a poster, a good deal, a smashed box). Moves on every
        /// active decree whose task it is, and repeals the ones that are done.</summary>
        public void ServerResistanceAct(RepealTask act)
        {
            if (!IsServer || !IsSpawned || m_Settings == null)
                return;
            if (act is RepealTask.Posters or RepealTask.SnitchBoxes)
                m_Resistance.Value += RepealRules.ActResistance;
            for (var i = m_Reasons.Count - 1; i >= 0; i--)
            {
                var entry = m_Reasons[i];
                var plan = RepealRules.PlanFor(GetDecree(entry.Decree));
                var progress = RepealRules.Advance(entry.Repeal, plan, act);
                if (progress == entry.Repeal)
                    continue;
                entry.Repeal = progress;
                m_Reasons[i] = entry;
                if (RepealRules.Done(progress, plan))
                    ServerForceRepeal(entry.Decree, plan);
            }
        }

        /// <summary>Host: the town grumbles a little more (Radio Gains).</summary>
        internal void ServerAddResistance(int points)
        {
            if (IsServer && points > 0)
                m_Resistance.Value += points;
        }

        void ServerForceRepeal(int decree, RepealPlan plan)
        {
            var active = ActiveIndices();
            if (!active.Remove(decree))
                return;
            ServerSetActive(active);
            m_Resistance.Value += RepealRules.RepealResistance;
            Debug.Log($"[Regime] The crew forced out '{GetDecree(decree)?.DisplayName}' ({plan.Task}). Resistance {m_Resistance.Value}.");
            RepealBroadcastRpc(decree);
        }

        // ---------------------------------------------------------------- from inside the Ministry

        /// <summary>The crew's advert on television: more orders for as long as it's on the screens.</summary>
        static readonly StreetEvent s_CrewAdvert = new StreetEvent { Id = "crew_advert", Title = "The crew's advert", OrderChanceMultiplier = World.MinistryRules.AdvertOrders };

        /// <summary>Every machine: the crew's message on the screens started or ended.</summary>
        internal void CountAgain()
        {
            RebuildModifiers();
            Changed?.Invoke();
        }

        /// <summary>Host: somebody stamped REPEALED on the newest decree, at the Minister's own desk. False when there is none.</summary>
        internal bool ServerRepealNewest()
        {
            if (!IsServer || m_Active.Count == 0)
                return false;
            var decree = m_Active[m_Active.Count - 1];
            ServerForceRepeal(decree, RepealRules.PlanFor(GetDecree(decree)));
            return true;
        }

        /// <summary>Host: the whole town heard the crew on television. Every decree that can be fought is halfway out of the door.</summary>
        internal void ServerHeardOnAir(int resistance)
        {
            if (!IsServer || m_Settings == null)
                return;
            m_Resistance.Value += resistance;
            for (var i = m_Reasons.Count - 1; i >= 0; i--)
            {
                var entry = m_Reasons[i];
                var plan = RepealRules.PlanFor(GetDecree(entry.Decree));
                if (!plan.Fightable)
                    continue;
                entry.Repeal = RepealRules.Advance(entry.Repeal, plan, plan.Task, World.MinistryRules.RepealSteps(plan.Goal));
                m_Reasons[i] = entry;
                if (RepealRules.Done(entry.Repeal, plan))
                    ServerForceRepeal(entry.Decree, plan);
            }
        }

        /// <summary>Pays off the official behind a decree whose repeal task is a bribe.</summary>
        public void RequestPayOff(int decree) => PayOffRpc(decree);

        [Rpc(SendTo.Server)]
        void PayOffRpc(int decree, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var state = GameState.Instance;
            var plan = RepealRules.PlanFor(GetDecree(decree));
            var result = PayOffResult.Ok;
            if (state == null || !m_Active.Contains(decree))
                result = PayOffResult.NotActive;
            else if (plan.Task != RepealTask.Bribe || !plan.Fightable)
                result = PayOffResult.NotABribe;
            else if (HeatDirector.FindPlayer(sender)?.IsBusy == true)
                result = PayOffResult.Busy;
            else if (!state.TrySpend(plan.Cost))
                result = PayOffResult.TooPoor;
            if (result == PayOffResult.Ok)
            {
                for (var i = 0; i < m_Reasons.Count; i++)
                {
                    if (m_Reasons[i].Decree != decree)
                        continue;
                    var entry = m_Reasons[i];
                    entry.Repeal = plan.Goal;
                    m_Reasons[i] = entry;
                }
                ServerForceRepeal(decree, plan);
            }
            PayOffAnswerRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void PayOffAnswerRpc(PayOffResult result, RpcParams rpcParams) => PayOffAnswered?.Invoke(result);

        [Rpc(SendTo.Everyone)]
        void RepealBroadcastRpc(int decree)
        {
            var d = GetDecree(decree);
            if (d == null || m_Settings == null || GameState.Instance == null)
                return;
            var plan = RepealRules.PlanFor(d);
            UI.PhoneController.PushLocalText(m_Settings.MinisterName, $"Citizens. {plan.Broadcast}", GameState.Instance.Now);
            UI.PhoneController.Toast("Decree repealed!", $"The crew forced out the {d.DisplayName}. The regime's grip is weakening.", false);
        }

        /// <summary>Host, on a decree day: the weakened Ministry sometimes can't agree on a new decree. True when it stalls.</summary>
        bool ServerStalls(int endedDay)
        {
            if (!RepealRules.Stalls(m_Resistance.Value, UnityEngine.Random.value))
                return false;
            Debug.Log($"[Regime] End of day {endedDay}: the Ministry can't agree on a decree (resistance {m_Resistance.Value}, grip {Grip:P0}).");
            StalledRpc();
            return true;
        }

        [Rpc(SendTo.Everyone)]
        void StalledRpc()
        {
            if (m_Settings != null && GameState.Instance != null)
                UI.PhoneController.PushLocalText(m_Settings.MinisterName,
                    "Citizens. There is no new decree today. The Ministry is busy repainting its billboards and counting its snitch boxes. This is not a sign of weakness.",
                    GameState.Instance.Now);
        }
    }
}
