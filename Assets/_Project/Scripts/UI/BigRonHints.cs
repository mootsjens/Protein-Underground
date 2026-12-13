using System;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Big Ron, the guide (0.1.13). On the first morning he texts a short welcome at set times. After that he texts when a tip
    /// becomes useful (unpacked goods in your backpack, your first oat milk, your first order, rising heat...), each tip once per
    /// player (remembered on this PC), and only one unread text at a time. His phone chat ends with Ron's Plan, the crew's
    /// checklist (synced by the host in <see cref="ProgressDirector.Plan"/>). Once the plan is done he stops teaching and comments
    /// on decrees, rank-ups and district heat instead. Everything here is local presentation; nothing is synced.
    /// </summary>
    public class BigRonHints : MonoBehaviour
    {
        [Serializable]
        public class Hint
        {
            [Range(0f, 24f)] public float Hour;
            [TextArea(2, 5)] public string Text;
        }

        const string k_SentKey = "Guide.Sent";

        public static BigRonHints Instance { get; private set; }

        [SerializeField] string m_Sender = "Big Ron";
        [Tooltip("Tips older than this (game minutes) when a player arrives are skipped.")]
        [SerializeField] float m_FreshMinutes = 30f;
        [SerializeField] GuideSettings m_Guide;
        [SerializeField] Hint[] m_Hints =
        {
            new Hint { Hour = 7.05f, Text = "Morning, rookie. Big Ron. You've got $100, a lock-up the size of a wardrobe, and me. Open my chat (Tab): my plan for you is at the bottom." },
            new Hint { Hour = 7.15f, Text = "Oh, and I lent you $500. Pay it back by the end of day 7, at my envelope in the lock-up (E)." },
            new Hint { Hour = 7.3f, Text = "Step one: Granny Edda's farm, south through the checkpoint gate. Eggs and milk. Walk up and press E." },
        };

        public string Sender => m_Sender;

        bool[] m_Sent;
        bool m_InGame;
        long m_TipsSent;
        double m_LastSentAt = double.NegativeInfinity;
        double m_LastCommentAt = double.NegativeInfinity;
        int m_HeatCommentDay = -1;
        int m_LastDecreeCount = -1;
        int m_LastRank = -1;
        PlanStep m_LastPlan = (PlanStep)(-1);
        string m_PendingComment;

        void OnEnable()
        {
            Instance = this;
            m_TipsSent = ReadSent();
            ProgressDirector.RankReached += OnRankReached;
            Regime.RegimeDirector.BroadcastReceived += OnDecree;
        }

        void OnDisable()
        {
            ProgressDirector.RankReached -= OnRankReached;
            Regime.RegimeDirector.BroadcastReceived -= OnDecree;
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            var state = GameState.Instance;
            var inGame = FirstPersonController.Local != null && state != null && state.IsSpawned;
            if (inGame != m_InGame)
            {
                m_InGame = inGame;
                m_Sent = new bool[m_Hints.Length]; // a new game starts the welcome again
                m_LastSentAt = double.NegativeInfinity;
                m_LastCommentAt = double.NegativeInfinity;
                m_PendingComment = null;
                m_LastPlan = (PlanStep)(-1);
            }
            if (!inGame)
                return;

            var progress = ProgressDirector.Instance;
            var plan = progress != null && progress.IsSpawned ? progress.Plan : PlanStep.None;
            if (plan != m_LastPlan)
            {
                m_LastPlan = plan;
                PhoneController.Refresh();
            }

            var canSend = m_Guide == null || GuideRules.CanSend(PhoneController.UnreadFrom(m_Sender), state.Now, m_LastSentAt, m_Guide.PatienceMinutes);
            if (SendWelcome(state, canSend))
                return;
            if (m_Guide == null || !canSend)
                return;

            var observation = Observe(state, plan);
            var tip = GuideRules.NextTip(observation, m_TipsSent);
            if (tip.HasValue)
            {
                m_TipsSent = GuideRules.MarkSent(m_TipsSent, tip.Value);
                PlayerPrefs.SetString(k_SentKey, m_TipsSent.ToString());
                var index = (int)tip.Value;
                if (index < m_Guide.Tips.Length && !string.IsNullOrEmpty(m_Guide.Tips[index]))
                    Send(m_Guide.Tips[index], state.Now);
                return;
            }

            // Once the plan is done, Ron comments instead of teaching.
            if (!GuideRules.IsComplete(plan))
                return;
            if (m_PendingComment == null && HeatDirector.Instance != null && HeatDirector.Instance.DistrictHeat >= m_Guide.DistrictHeatComment
                && m_HeatCommentDay != state.Day)
            {
                m_HeatCommentDay = state.Day;
                m_PendingComment = Pick(m_Guide.DistrictHeatLines);
            }
            if (m_PendingComment != null && (state.Now - m_LastCommentAt) * 1440.0 >= m_Guide.CommentGapMinutes)
            {
                Send(m_PendingComment, state.Now);
                m_LastCommentAt = state.Now;
                m_PendingComment = null;
            }
        }

        /// <summary>The first morning's clock texts (day 1 only, fresh ones only for a late joiner).</summary>
        bool SendWelcome(GameState state, bool canSend)
        {
            if (GameClock.DayNumber(state.Now) != 1)
                return false;
            var hour = DayRules.HourOfDay(state.Now);
            for (var i = 0; i < m_Hints.Length; i++)
            {
                if (m_Sent[i] || hour < m_Hints[i].Hour)
                    continue;
                var ageMinutes = (hour - m_Hints[i].Hour) * 60.0;
                if (ageMinutes > m_FreshMinutes)
                {
                    m_Sent[i] = true; // too late for this one
                    continue;
                }
                // The welcome texts come in order, close together: they don't wait for the previous one to be read.
                m_Sent[i] = true;
                Send(m_Hints[i].Text, state.Now);
                return true;
            }
            return false;
        }

        void Send(string text, double now)
        {
            PhoneController.PushLocalText(m_Sender, text, now);
            m_LastSentAt = now;
        }

        GuideObservation Observe(GameState state, PlanStep plan)
        {
            var o = new GuideObservation { Plan = plan, Hour = (float)DayRules.HourOfDay(state.Now), Rank = ProgressDirector.Instance != null ? ProgressDirector.Instance.Rank : 0 };
            var heat = PlayerHeat.Local;
            if (heat != null)
            {
                o.Heat = heat.Heat;
                o.Jailed = heat.IsJailed;
            }
            var backpack = InventoryContainer.LocalBackpack;
            var disguise = DisguiseDirector.Instance;
            if (backpack != null && disguise != null)
            {
                var slots = backpack.Snapshot();
                var store = disguise.StoreWrapperProducts(state.Catalog);
                var groceries = disguise.GroceryProducts(state.Catalog);
                foreach (var s in slots)
                {
                    if (s.IsEmpty)
                        continue;
                    var product = state.Catalog.Get(s.ProductIndex);
                    if (s.IsDisguised)
                        o.HasPacked = true;
                    else if (product != null && product.IsContraband)
                        o.CarryingUnpacked = true;
                    if (Array.IndexOf(store, s.ProductIndex) >= 0)
                        o.HasStorePackaging = true;
                    if (Array.IndexOf(store, s.ProductIndex) >= 0 || Array.IndexOf(groceries, s.ProductIndex) >= 0)
                        o.HasPackaging = true;
                }
                o.HasPourable = GroceryRules.Pourable(slots, groceries, store) > 0;
                var shelf = Bench.BenchShelf.Instance;
                if (!o.HasPackaging && shelf != null)
                {
                    var wrappers = disguise.WrapperProducts(state.Catalog);
                    foreach (var s in shelf.Container.Snapshot())
                    {
                        if (!s.IsEmpty && Bench.BenchShelfRules.IsPackaging(s, wrappers, store))
                            o.HasPackaging = true;
                    }
                }
            }
            var sales = Sales.SalesDirector.Instance;
            if (sales != null && sales.IsSpawned)
            {
                for (var i = 0; i < sales.OrderCount; i++)
                {
                    if (sales.GetOrderAt(i).State == Sales.OrderState.Pending)
                        o.PendingOrder = true;
                }
            }
            return o;
        }

        void OnRankReached(int rank)
        {
            var progress = ProgressDirector.Instance;
            if (m_Guide == null || progress == null || !GuideRules.IsComplete(progress.Plan) || rank == m_LastRank)
                return;
            m_LastRank = rank;
            var ranks = progress.Settings != null ? progress.Settings.Ranks : null;
            var name = ranks != null && rank >= 0 && rank < ranks.Count ? ranks[rank].Name : "a big deal";
            m_PendingComment = Pick(m_Guide.RankLines)?.Replace("{rank}", name);
        }

        void OnDecree(int index)
        {
            var progress = ProgressDirector.Instance;
            var regime = Regime.RegimeDirector.Instance;
            if (m_Guide == null || progress == null || regime == null || !GuideRules.IsComplete(progress.Plan))
                return;
            var decree = regime.GetDecree(index);
            if (decree != null)
                m_PendingComment = Pick(m_Guide.DecreeLines)?.Replace("{decree}", decree.DisplayName);
        }

        static string Pick(string[] lines) =>
            lines == null || lines.Length == 0 ? null : lines[UnityEngine.Random.Range(0, lines.Length)];

        static long ReadSent() => long.TryParse(PlayerPrefs.GetString(k_SentKey, "0"), out var v) ? v : 0;

        public bool HasPlan => m_Guide != null && ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned;

        /// <summary>Ron's Plan at the end of his phone chat.</summary>
        public VisualElement BuildPlanCard(Func<PlanStep, (string label, Action open)> actionFor)
        {
            if (!HasPlan)
                return null;
            var plan = ProgressDirector.Instance.Plan;
            var card = new VisualElement();
            card.AddToClassList("plan-card");
            var title = new Label($"{m_Guide.PlanTitle}  ·  {GuideRules.DoneCount(plan)}/{GuideRules.Steps.Length}");
            title.AddToClassList("plan-title");
            card.Add(title);
            var current = GuideRules.Current(plan);
            for (var i = 0; i < GuideRules.Steps.Length && i < m_Guide.PlanSteps.Length; i++)
            {
                var step = GuideRules.Steps[i];
                var done = GuideRules.IsDone(plan, step);
                if (step == current)
                {
                    var (label, open) = actionFor(step);
                    var action = new Button(open) { text = $"»  {m_Guide.PlanSteps[i]}\n{label}" };
                    action.AddToClassList("plan-step");
                    action.AddToClassList("plan-action");
                    card.Add(action);
                    continue;
                }
                var line = new Label($"{(done ? "✓" : "•")}  {m_Guide.PlanSteps[i]}");
                line.AddToClassList("plan-step");
                line.EnableInClassList("plan-step--done", done);
                card.Add(line);
            }
            if (current == PlanStep.None)
            {
                var doneLine = new Label(m_Guide.PlanDoneLine);
                doneLine.AddToClassList("plan-step");
                doneLine.AddToClassList("plan-step--done");
                card.Add(doneLine);
            }
            return card;
        }
    }
}
