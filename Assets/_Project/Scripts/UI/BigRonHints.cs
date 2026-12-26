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
    /// 0.1.31: in a new game, day one is a story mission instead, The Kevin Job (<see cref="StoryMission"/>): Ron briefs each step of
    /// the plan as a part of the job and points the way, and the tips that would repeat him wait until the job is done.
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
            new Hint { Hour = 7.05f, Text = "Morning, rookie. Big Ron. You've got $100, a lock-up the size of a wardrobe, and me." },
            new Hint { Hour = 7.15f, Text = "Oh, and I lent you $500. Pay it back by the end of day 7." },
            new Hint { Hour = 7.3f, Text = "Step one: Granny Edda's farm, south through the checkpoint. Eggs and milk." },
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

        // The Kevin Job (0.1.31): day one's story, per game.
        bool m_StoryThisGame;      // the story ran in this game, so Ron briefs every step until the job is done
        bool m_StoryNow;           // and it's still running
        PlanStep m_Briefed;        // steps Ron has briefed
        PlanStep m_PendingBriefing;
        double m_BriefingAt;
        bool m_MinistrySent, m_Called, m_SearchPassedSent, m_SearchCaughtSent, m_NigelSent;
        double m_DareAt = double.MaxValue, m_EatAt = double.MaxValue;
        bool m_DareSent, m_EatSent, m_Ate, m_Repped, m_AteReplied, m_RepReplied;
        string m_Reply; // Ron's answer to something the player just did (a set on his bench, eating an egg)

        // Story chapters (0.1.32), after the first sale.
        int m_LastChapter = -1;    // the chapter this player last saw; -1 until the chapters show in this game
        int m_LastChapterDone = -1, m_LastJacked;
        string m_ChapterIntro;
        double m_ChapterIntroAt;
        Func<string, bool> m_OwnsUpgrade;
        double m_NigelAt = double.MaxValue;
        GuideObservation m_Last;

        void OnEnable()
        {
            Instance = this;
            m_TipsSent = ReadSent();
            ProgressDirector.RankReached += OnRankReached;
            Regime.RegimeDirector.BroadcastReceived += OnDecree;
            HeatDirector.SearchResolved += OnSearchResolved;
            Gains.PlayerMuscle.Answered += OnMuscleAnswered;
        }

        void OnDisable()
        {
            ProgressDirector.RankReached -= OnRankReached;
            Regime.RegimeDirector.BroadcastReceived -= OnDecree;
            HeatDirector.SearchResolved -= OnSearchResolved;
            Gains.PlayerMuscle.Answered -= OnMuscleAnswered;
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
                m_StoryThisGame = m_StoryNow = false;
                m_Briefed = m_PendingBriefing = PlanStep.None;
                m_MinistrySent = m_Called = m_SearchPassedSent = m_SearchCaughtSent = m_NigelSent = false;
                m_NigelAt = double.MaxValue;
                m_DareAt = m_EatAt = double.MaxValue;
                m_DareSent = m_EatSent = m_Ate = m_Repped = m_AteReplied = m_RepReplied = false;
                m_Reply = null;
                m_LastChapter = m_LastChapterDone = -1;
                m_ChapterIntro = null;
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

            // Only once the crew's plan has arrived: a loaded game that sold long ago must not look like day one.
            m_StoryNow = m_Guide != null && progress != null && progress.IsSpawned && GuideRules.StoryActive(plan, StoryMission.Skipped);
            m_StoryThisGame |= m_StoryNow;
            var observation = Observe(state, plan);
            observation.Story = m_StoryNow;
            m_Last = observation;

            var canSend = m_Guide == null || GuideRules.CanSend(PhoneController.UnreadFrom(m_Sender), state.Now, m_LastSentAt, m_Guide.PatienceMinutes);
            if (m_StoryThisGame ? UpdateStory(state, plan, observation) : SendWelcome(state, canSend))
                return;
            if (UpdateChapters(state, plan))
                return;
            if (m_Guide == null || !canSend)
                return;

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

        /// <summary>
        /// The Kevin Job (0.1.31), instead of the welcome texts: the Ministry's morning alert, then Ron's briefing for each step as
        /// it comes up (with the way there on the HUD), a call when an officer gets close to goods in the open, and Nosy Nigel
        /// once the job is done. Returns true when it sent something this frame.
        /// </summary>
        bool UpdateStory(GameState state, PlanStep plan, in GuideObservation observation)
        {
            var now = state.Now;
            if (!m_MinistrySent)
            {
                m_MinistrySent = true;
                m_BriefingAt = now + m_Guide.BriefingDelayMinutes / 1440.0;
                if (plan == PlanStep.None && GameClock.DayNumber(now) == 1 && !string.IsNullOrEmpty(m_Guide.MinistryAlert))
                {
                    PhoneController.PushLocalText(m_Guide.MinistrySender, m_Guide.MinistryAlert, now);
                    return true;
                }
            }

            var step = GuideRules.BriefingDue(plan, m_Briefed);
            if (step != m_PendingBriefing)
            {
                // A new step: Ron texts about it a few minutes later (the first one right after the Ministry).
                m_PendingBriefing = step;
                if (step != PlanStep.None && m_Briefed != PlanStep.None)
                    m_BriefingAt = now + m_Guide.BriefingDelayMinutes / 1440.0;
            }
            if (step != PlanStep.None && now >= m_BriefingAt)
            {
                m_Briefed |= step;
                var index = Array.IndexOf(GuideRules.Steps, step);
                if (index >= 0 && index < m_Guide.Briefings.Length && !string.IsNullOrEmpty(m_Guide.Briefings[index]))
                    Send(m_Guide.Briefings[index], now);
                PhoneController.GuideTo(step);
                // Ron's asides come a little after the briefing: the bench dare with the trip to Edda, an egg with the trip to Fern.
                if (step == PlanStep.BuyGoods)
                    m_DareAt = now + m_Guide.AsideDelayMinutes / 1440.0;
                if (step == PlanStep.GetPackaging)
                    m_EatAt = now + m_Guide.AsideDelayMinutes / 1440.0;
                if (step == PlanStep.PayRon && m_NigelAt == double.MaxValue)
                    m_NigelAt = now + m_Guide.NigelDelayMinutes / 1440.0;
                return true;
            }

            if (m_Reply != null)
            {
                Send(m_Reply, now);
                m_Reply = null;
                return true;
            }
            if (m_StoryNow && !m_DareSent && now >= m_DareAt)
            {
                m_DareSent = true;
                if (!m_Repped)
                    Send(m_Guide.DareLine, now);
                return true;
            }
            if (m_StoryNow && !m_EatSent && now >= m_EatAt && (observation.CarryingUnpacked || observation.HasPacked))
            {
                m_EatSent = true;
                if (!m_Ate)
                    Send(m_Guide.EatLine, now);
                return true;
            }

            if (!m_NigelSent && now >= m_NigelAt)
            {
                m_NigelSent = true;
                Send(m_Guide.NigelLine, now);
                return true;
            }

            if (!m_Called && GuideRules.WalkByCall(m_StoryNow, observation.CarryingUnpacked, NearestOfficer(), m_Guide.WalkByRange))
            {
                m_Called = true;
                Send(m_Guide.WalkByCall, now);
                return true;
            }
            return false;
        }

        /// <summary>
        /// The story's chapters (0.1.32): when the crew finishes one, Ron says so, Minister Thyme goes on TV, and a little later
        /// Ron starts the next. What was already done when this player first sees the chapters (a loaded game) passes quietly.
        /// </summary>
        bool UpdateChapters(GameState state, PlanStep plan)
        {
            var chapters = m_Guide != null ? m_Guide.Chapters : null;
            if (chapters == null || chapters.Length == 0 || !ChapterRules.Showing(plan))
                return false;
            var progress = ReadChapterProgress();
            var current = ChapterRules.Current(chapters, progress);
            var done = current < chapters.Length ? ChapterRules.DoneCount(chapters[current], progress) : 0;
            if (current != m_LastChapter || done != m_LastChapterDone || progress.Jacked != m_LastJacked)
                PhoneController.Refresh();
            m_LastChapterDone = done;
            m_LastJacked = progress.Jacked;
            if (m_LastChapter < 0 || current < m_LastChapter)
            {
                // First look in this game, or a rank lost to an arrest: no fanfare.
                m_LastChapter = current;
                return false;
            }
            var now = state.Now;
            if (current > m_LastChapter)
            {
                var ended = chapters[m_LastChapter];
                m_LastChapter++; // one chapter at a time
                var brand = Powder.BlendDirector.Instance != null ? Powder.BlendDirector.Instance.Brand : string.Empty;
                Send(ChapterRules.Fill(ended.Outro, brand), now);
                if (!string.IsNullOrEmpty(ended.BroadcastTitle))
                    BroadcastController.ShowSpecial(ended.BroadcastTitle, ChapterRules.Fill(ended.BroadcastText, brand), ended.BroadcastSlogan);
                m_ChapterIntro = m_LastChapter < chapters.Length ? chapters[m_LastChapter].Intro : null;
                m_ChapterIntroAt = now + m_Guide.ChapterGapMinutes / 1440.0;
                return true;
            }
            if (m_ChapterIntro != null && now >= m_ChapterIntroAt)
            {
                Send(m_ChapterIntro, now);
                m_ChapterIntro = null;
                return true;
            }
            return false;
        }

        ChapterProgress ReadChapterProgress()
        {
            var progress = ProgressDirector.Instance;
            var blend = Powder.BlendDirector.Instance;
            var runners = Runners.RunnerDirector.Instance;
            m_OwnsUpgrade ??= OwnsUpgrade;
            var (jacked, regulars) = Sales.SalesDirector.Jacked;
            return new ChapterProgress
            {
                LoanPaid = progress != null && progress.LoanPaidOff,
                Rank = progress != null ? progress.Rank : 0,
                HasBrand = blend != null && blend.IsSpawned && blend.HasBrand,
                Runners = runners != null && runners.IsSpawned ? runners.Count : 0,
                Owns = m_OwnsUpgrade,
                Jobs = progress != null ? progress.Jobs : 0,
                Told = World.MinistryDirector.Told,
                SteakHome = World.MinistryDirector.SteakHome,
                Fed = World.LiberationDirector.Fed,
                Jacked = jacked,
                Regulars = regulars,
            };
        }

        static bool OwnsUpgrade(string id)
        {
            var progress = ProgressDirector.Instance;
            var upgrades = progress != null && progress.Settings != null ? progress.Settings.Upgrades : null;
            if (upgrades == null)
                return false;
            for (var i = 0; i < upgrades.Count; i++)
            {
                if (upgrades[i] != null && upgrades[i].Id == id)
                    return progress.Owns(i);
            }
            return false;
        }

        /// <summary>The current chapter at the end of Ron's chat, in place of the plan, once the first sale is made.</summary>
        VisualElement BuildChapterCard()
        {
            var chapters = m_Guide.Chapters;
            var progress = ReadChapterProgress();
            var current = ChapterRules.Current(chapters, progress);
            var card = new VisualElement();
            card.AddToClassList("plan-card");
            if (current >= chapters.Length)
            {
                var end = new Label("THE STORY SO FAR");
                end.AddToClassList("plan-title");
                card.Add(end);
                var line = new Label(World.LiberationDirector.Story);
                line.AddToClassList("plan-step");
                line.AddToClassList("plan-step--done");
                card.Add(line);
                return card;
            }
            var chapter = chapters[current];
            var goals = chapter.Goals ?? new ChapterGoal[0];
            var title = new Label($"CHAPTER {current + 1} · {chapter.Title}  ·  {ChapterRules.DoneCount(chapter, progress)}/{goals.Length}");
            title.AddToClassList("plan-title");
            card.Add(title);
            foreach (var goal in goals)
            {
                var done = ChapterRules.IsDone(goal, progress);
                var count = goal.Kind == ChapterGoalKind.JackTheRegulars && !done ? $" ({progress.Jacked} of {progress.Regulars})" : string.Empty;
                var line = new Label($"{(done ? "✓" : "•")}  {goal.Text}{count}");
                line.AddToClassList("plan-step");
                line.EnableInClassList("plan-step--done", done);
                card.Add(line);
            }
            return card;
        }

        static float NearestOfficer()
        {
            var me = FirstPersonController.Local;
            var nearest = float.MaxValue;
            if (me == null)
                return nearest;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer != null)
                    nearest = Mathf.Min(nearest, Vector3.Distance(officer.transform.position, me.transform.position));
            }
            return nearest;
        }

        void OnMuscleAnswered(Gains.MuscleAnswer answer, int value, float gain)
        {
            if (m_Guide == null || !m_StoryNow)
                return;
            if (answer == Gains.MuscleAnswer.Ate)
            {
                m_Ate = true;
                // Ron only answers if he told you to (or you beat him to it after the dare).
                if (!m_AteReplied && m_EatSent)
                {
                    m_AteReplied = true;
                    m_Reply = m_Guide.AteLine;
                }
            }
            else if (answer == Gains.MuscleAnswer.YardFinished)
            {
                m_Repped = true;
                if (!m_RepReplied && m_DareSent)
                {
                    m_RepReplied = true;
                    m_Reply = m_Guide.RepLine;
                }
            }
        }

        void OnSearchResolved(ulong clientId, SearchVerdict verdict, int units, int fine, int line)
        {
            var network = Unity.Netcode.NetworkManager.Singleton;
            if (m_Guide == null || !m_StoryNow || network == null || clientId != network.LocalClientId || GameState.Instance == null)
                return;
            if (verdict == SearchVerdict.Clean && m_Last.HasPacked && !m_SearchPassedSent)
            {
                m_SearchPassedSent = true;
                Send(m_Guide.SearchPassedLine, GameState.Instance.Now);
            }
            else if (verdict == SearchVerdict.Caught && !m_SearchCaughtSent)
            {
                m_SearchCaughtSent = true;
                Send(m_Guide.SearchCaughtLine, GameState.Instance.Now);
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
            if (string.IsNullOrEmpty(text))
                return;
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
            if (ChapterRules.Showing(plan) && m_Guide.Chapters != null && m_Guide.Chapters.Length > 0)
                return BuildChapterCard();
            // During day one's story the plan is the job: its own title and Ron's words for the steps.
            var story = m_StoryThisGame && m_Guide.MissionSteps != null && m_Guide.MissionSteps.Length >= GuideRules.Steps.Length;
            var steps = story ? m_Guide.MissionSteps : m_Guide.PlanSteps;
            var card = new VisualElement();
            card.AddToClassList("plan-card");
            var title = new Label($"{(story ? m_Guide.MissionTitle : m_Guide.PlanTitle)}  ·  {GuideRules.DoneCount(plan)}/{GuideRules.Steps.Length}");
            title.AddToClassList("plan-title");
            card.Add(title);
            var current = GuideRules.Current(plan);
            for (var i = 0; i < GuideRules.Steps.Length && i < steps.Length; i++)
            {
                var step = GuideRules.Steps[i];
                var done = GuideRules.IsDone(plan, step);
                if (step == current)
                {
                    var (label, open) = actionFor(step);
                    var action = new Button(open) { text = $"»  {steps[i]}\n{label}" };
                    action.AddToClassList("plan-step");
                    action.AddToClassList("plan-action");
                    card.Add(action);
                    continue;
                }
                var line = new Label($"{(done ? "✓" : "•")}  {steps[i]}");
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
