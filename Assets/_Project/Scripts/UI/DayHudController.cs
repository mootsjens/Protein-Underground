using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The day HUD: a curfew banner, answers from the bed, and the end-of-day summary that every player
    /// sees. Display only.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class DayHudController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_NoticeSeconds = 4f;

        VisualElement m_Hud, m_SummaryPanel, m_SummaryRows;
        Label m_Banner, m_Notice, m_SummaryTitle, m_SummaryFlavour;
        Button m_SummaryButton;
        InputAction m_CloseAction;
        float m_NoticeUntil;
        float m_SummaryUntil;
        bool m_SummaryShown;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("dayHud");
            m_SummaryPanel = root.Q("summaryPanel");
            m_SummaryRows = root.Q("summaryRows");
            m_Banner = root.Q<Label>("dayBanner");
            m_Notice = root.Q<Label>("dayNotice");
            m_SummaryTitle = root.Q<Label>("summaryTitle");
            m_SummaryFlavour = root.Q<Label>("summaryFlavour");
            m_SummaryButton = root.Q<Button>("summaryButton");
            m_SummaryButton.clicked += CloseSummary;
            DayDirector.SummaryReceived += OnSummary;
            DayDirector.SleepAnswered += OnSleepAnswered;
            m_CloseAction = new InputAction("CloseSummary", InputActionType.Button, "<Keyboard>/escape");
            m_CloseAction.AddBinding("<Keyboard>/enter");
            m_CloseAction.AddBinding("<Gamepad>/buttonSouth");
            m_CloseAction.performed += OnClosePerformed;
            m_CloseAction.Enable();
        }

        void OnDisable()
        {
            CloseSummary();
            m_SummaryButton.clicked -= CloseSummary;
            DayDirector.SummaryReceived -= OnSummary;
            DayDirector.SleepAnswered -= OnSleepAnswered;
            if (m_CloseAction != null)
            {
                m_CloseAction.performed -= OnClosePerformed;
                m_CloseAction.Disable();
                m_CloseAction.Dispose();
                m_CloseAction = null;
            }
        }

        void OnClosePerformed(InputAction.CallbackContext context)
        {
            // Not when the same press only closes the pause menu or the phone in front of it.
            if (m_SummaryShown && PanelState.IsOpenBy(this))
                CloseSummary();
        }

        void Update()
        {
            var director = DayDirector.Instance;
            var state = GameState.Instance;
            var local = PlayerHeat.Local;
            var inGame = FirstPersonController.Local != null && director != null && director.IsSpawned && state != null && state.IsSpawned;
            SetVisible(m_Hud, inGame);
            if (!inGame)
            {
                if (m_SummaryShown)
                    CloseSummary();
                return;
            }

            UpdateBanner(director, state, local);
            SetVisible(m_Notice, Time.unscaledTime < m_NoticeUntil);

            if (m_SummaryShown)
            {
                // It waits until the pause menu closes, or it would come and go unseen.
                SetVisible(m_SummaryPanel, !PanelState.Paused);
                if (PanelState.Paused)
                {
                    m_SummaryUntil += Time.unscaledDeltaTime;
                    return;
                }
                // Another panel (the phone) may have been open when the night came; take over once it closes.
                if (!PanelState.IsOpenBy(this))
                    PanelState.TryOpen(this);
                if (Time.unscaledTime >= m_SummaryUntil)
                    CloseSummary();
            }
        }

        void UpdateBanner(DayDirector director, GameState state, PlayerHeat local)
        {
            var s = director.Settings;
            var now = state.Now;
            var hour = DayRules.HourOfDay(now);
            string text = null;
            var curfew = DayRules.IsCurfew(now, s, director.CurfewHour);
            var curfewClass = false;
            var safeClass = false;
            if (local != null && local.IsJailed)
            {
                // The jail panel already says when you get out; no banner on top of it.
            }
            else if (World.LiberationDirector.Banner is { } march && !(curfew && !World.LiberationDirector.OnTheDay))
            {
                text = march;
                safeClass = true;
            }
            else if (curfew)
            {
                var safe = local != null && director.IsSafe(local.transform.position);
                var end = DayRules.EndOfDay(director.Day, s) - now;
                text = safe
                    ? end > 0 ? $"Curfew. Safe inside. Day ends in {JailRules.FormatTimeLeft(end)}." : "Curfew. Safe inside. Day ends when nobody is being chased."
                    : "CURFEW. Get home!";
                curfewClass = !safe;
                safeClass = safe;
            }
            else
            {
                var curfewHour = director.CurfewHour;
                var untilCurfew = curfewHour - hour;
                if (untilCurfew > 0 && untilCurfew <= 1.0)
                    text = $"Curfew at {Mathf.FloorToInt(curfewHour):00}:{Mathf.RoundToInt(curfewHour % 1f * 60f):00} (in {JailRules.FormatTimeLeft(untilCurfew / 24.0)})";
            }
            SetVisible(m_Banner, text != null);
            if (text == null)
                return;
            m_Banner.text = text;
            m_Banner.EnableInClassList("day-banner--curfew", curfewClass);
            m_Banner.EnableInClassList("day-banner--safe", safeClass);
        }

        void OnSleepAnswered(SleepResult result)
        {
            var director = DayDirector.Instance;
            var text = result switch
            {
                SleepResult.InBed => director != null && director.IsServer
                    ? "In bed. Press again to end the day."
                    : "In bed. Waiting for the host.",
                SleepResult.LeftBed => "You got out of bed.",
                SleepResult.TooEarly => $"Too early. Beds open at {(director != null ? director.Settings.SleepFromHour : 18):00}:00.",
                SleepResult.NotInGarage => "You can only sleep at home.",
                _ => null,
            };
            if (text == null)
                return;
            m_Notice.text = text;
            m_NoticeUntil = Time.unscaledTime + k_NoticeSeconds;
        }

        void OnSummary(DaySummary summary)
        {
            var director = DayDirector.Instance;
            m_SummaryTitle.text = $"END OF DAY {summary.Day}";
            m_SummaryFlavour.text = summary.EndedBySleep
                ? "Everyone hit the sack. The Ministry's night shift found the streets empty and suspiciously quiet."
                : "Long past midnight. You blacked out mid-thought and woke up in the lock-up, smelling faintly of protein.";
            m_SummaryRows.Clear();
            AddRow(summary.GymDues > 0 ? $"Earned (incl. ${summary.GymDues} gym dues)" : "Money earned", $"${summary.Earned}", summary.Earned > 0 ? 1 : 0);
            AddRow("Money spent", $"${summary.Spent}", summary.Spent > 0 ? -1 : 0);
            AddRow("Profit", $"{(summary.Profit >= 0 ? "+" : "-")}${Mathf.Abs(summary.Profit)}", System.Math.Sign(summary.Profit));
            AddRow("Team cash", $"${summary.CashAtEnd}", 0);
            AddRow("Deals done", summary.Deals.ToString(), summary.Deals > 0 ? 1 : 0);
            AddRow("Deals missed", summary.Missed.ToString(), summary.Missed > 0 ? -1 : 0);
            AddRow("Stock spoiled", $"{summary.Spoiled} units", summary.Spoiled > 0 ? -1 : 0);
            var heatDelta = summary.DistrictHeatEnd - summary.DistrictHeatStart;
            AddRow("Heat in the Burrows", $"{Mathf.RoundToInt(summary.DistrictHeatStart)} → {Mathf.RoundToInt(summary.DistrictHeatEnd)}",
                heatDelta > 0.5f ? -1 : heatDelta < -0.5f ? 1 : 0);
            var satisfaction = summary.LoyaltyChange > 0 ? "happier" : summary.LoyaltyChange < 0 ? "grumpier" : "about the same";
            AddRow("Customers", $"{satisfaction} ({(summary.LoyaltyChange >= 0 ? "+" : "")}{summary.LoyaltyChange} loyalty)",
                System.Math.Sign(summary.LoyaltyChange));
            if (summary.NewCustomers > 0)
                AddRow("New customers", summary.NewCustomers.ToString(), 1);
            AddRow("Arrests", summary.Arrests.ToString(), summary.Arrests > 0 ? -1 : 0);
            if (summary.ModelCitizens > 0)
                AddRow("The Ministry is pleased", summary.ModelCitizens == 1
                    ? "1 crew member was a model citizen today"
                    : $"{summary.ModelCitizens} crew members were model citizens today", -1);
            // 0.1.8: street rank and Big Ron's loan.
            var progress = Progress.ProgressDirector.Instance;
            if (progress != null && progress.Settings != null)
            {
                var ranks = progress.Settings.Ranks;
                var gained = summary.ReputationEnd - summary.ReputationStart;
                var rankBefore = summary.RankStart;
                var rankAfter = summary.RankEnd;
                var next = Progress.ProgressRules.ThresholdAfter(rankAfter, ranks);
                var bar = Bar(Progress.ProgressRules.ProgressFrom(rankAfter, summary.ReputationEnd, ranks));
                AddRow(rankAfter > rankBefore ? "Street rank (RANK UP!)" : "Street rank",
                    $"{Progress.ProgressRules.RankName(rankAfter, ranks)} {bar} {summary.ReputationEnd}{(next >= 0 ? "/" + next : string.Empty)} rep ({(gained >= 0 ? "+" : "")}{gained})",
                    gained > 0 ? 1 : gained < 0 ? -1 : 0);
                var job = progress.JobLine(rankAfter + 1);
                if (job.Length > 0)
                    AddRow($"Job for {Progress.ProgressRules.RankName(rankAfter + 1, ranks)}", job, progress.JobDone(rankAfter + 1) ? 1 : 0);
                if (summary.LoanOwed > 0)
                    AddRow(summary.LoanInterest > 0 ? $"Big Ron's loan (missed! +${summary.LoanInterest} interest)" : "Big Ron's loan",
                        $"${summary.LoanOwed} by end of day {summary.LoanDueDay}", summary.LoanInterest > 0 ? -1 : 0);
                else
                    AddRow("Big Ron's loan", "paid off", 1);
            }
            m_SummaryButton.text = $"START DAY {summary.Day + 1}";

            SetVisible(m_SummaryPanel, !PanelState.Paused);
            m_SummaryShown = true;
            m_SummaryUntil = Time.unscaledTime + (director != null ? director.Settings.SummarySeconds : 25f);
            PanelState.TryOpen(this);
        }

        /// <summary>A small text progress bar.</summary>
        static string Bar(float fraction)
        {
            var filled = Mathf.Clamp(Mathf.RoundToInt(fraction * 8f), 0, 8);
            return "[" + new string('|', filled) + new string('.', 8 - filled) + "]";
        }

        void AddRow(string label, string value, int mood)
        {
            var row = new VisualElement();
            row.AddToClassList("summary-row");
            var left = new Label(label);
            left.AddToClassList("summary-label");
            var right = new Label(value);
            right.AddToClassList("summary-value");
            right.EnableInClassList("summary-value--good", mood > 0);
            right.EnableInClassList("summary-value--bad", mood < 0);
            row.Add(left);
            row.Add(right);
            m_SummaryRows.Add(row);
        }

        void CloseSummary()
        {
            m_SummaryShown = false;
            SetVisible(m_SummaryPanel, false);
            PanelState.Close(this);
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
