using System;
using System.IO;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Networking;
using ProteinUnderground.Regime;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground
{
    /// <summary>
    /// Writes playtest_log.txt next to the save on this PC (every player, host or not): sessions, day
    /// summaries, searches, arrests, deals, missed orders, decrees and cash changes. Testers send it with their
    /// answers. Plain text, appended as things happen, so a crash loses nothing.
    /// </summary>
    public class PlaytestLogger : MonoBehaviour
    {
        GameState m_State;
        bool m_InSession;
        string m_LastStatus = string.Empty;

        public static string FilePath => Path.Combine(Application.persistentDataPath, PlaytestLog.FileName);

        void OnEnable()
        {
            SalesDirector.MessageReceived += OnPhoneMessage;
            SalesDirector.DealResolved += OnDealResolved;
            SalesDirector.OfferResolved += OnOfferResolved;
            HeatDirector.SearchResolved += OnSearchResolved;
            Raids.RaidDirector.Reported += OnRaid;
            HeatDirector.NoticeReceived += OnNotice;
            DayDirector.SummaryReceived += OnSummary;
            RegimeDirector.BroadcastReceived += OnBroadcast;
        }

        void OnDisable()
        {
            SalesDirector.MessageReceived -= OnPhoneMessage;
            SalesDirector.DealResolved -= OnDealResolved;
            SalesDirector.OfferResolved -= OnOfferResolved;
            HeatDirector.SearchResolved -= OnSearchResolved;
            Raids.RaidDirector.Reported -= OnRaid;
            HeatDirector.NoticeReceived -= OnNotice;
            DayDirector.SummaryReceived -= OnSummary;
            RegimeDirector.BroadcastReceived -= OnBroadcast;
            SetState(null);
        }

        void OnApplicationQuit()
        {
            if (m_InSession)
                Write(PlaytestLog.SessionEnd("game closed"));
        }

        void Update()
        {
            var service = SessionService.Instance;
            var inSession = service != null && service.Phase == SessionPhase.InSession;
            if (inSession && !m_InSession)
                Write(PlaytestLog.SessionStart(BuildInfo.Label, service.IsHost, service.JoinCode, service.PlayerCount, PlayerProfile.LocalName));
            else if (!inSession && m_InSession)
                Write(PlaytestLog.SessionEnd(service != null ? service.Status : string.Empty));
            m_InSession = inSession;

            var state = GameState.Instance != null && GameState.Instance.IsSpawned ? GameState.Instance : null;
            if (state != m_State)
                SetState(state);

            // Failures to host or join, so testers' logs show them too.
            var status = service != null && service.Phase == SessionPhase.Idle ? service.Status : string.Empty;
            if (status != m_LastStatus && status.StartsWith("Could not"))
                Write(status);
            m_LastStatus = status;
        }

        void SetState(GameState state)
        {
            if (m_State != null)
            {
                m_State.CashChanged -= OnCashChanged;
                m_State.CleanChanged -= OnCleanChanged;
            }
            m_State = state;
            if (m_State != null)
            {
                m_State.CashChanged += OnCashChanged;
                m_State.CleanChanged += OnCleanChanged;
            }
        }

        void OnCashChanged(int previous, int current) => Write(PlaytestLog.Cash(previous, current));
        void OnCleanChanged(int previous, int current) => Write(PlaytestLog.Clean(previous, current));

        void OnPhoneMessage(PhoneMessage message)
        {
            var director = SalesDirector.Instance;
            var customer = director != null && director.Roster != null ? director.Roster.Get(message.CustomerIndex) : null;
            var name = customer != null ? customer.DisplayName : $"customer {message.CustomerIndex}";
            switch (message.Kind)
            {
                case MessageKind.OrderRequest: Write($"Order #{message.OrderId} from {name}"); break;
                case MessageKind.DealDone: Write($"Deal done: order #{message.OrderId} for {name}, tip ${message.Value}"); break;
                case MessageKind.DealLate: Write($"Deal late: order #{message.OrderId} for {name}"); break;
                case MessageKind.DustHooked:
                case MessageKind.DustWantsScoop:
                case MessageKind.DustTooWeak:
                case MessageKind.DustCraving:
                case MessageKind.DustOverIt: Write($"Pump Dust: {name} {message.Kind}"); break;
                case MessageKind.Shrinking:
                case MessageKind.Questioned: Write($"Muscle economy: {name} {message.Kind}"); break;
                case MessageKind.Missed: Write($"MISSED order #{message.OrderId} from {name}"); break;
                case MessageKind.Ignored: Write($"Order #{message.OrderId} from {name} went unanswered"); break;
                case MessageKind.Spooked: Write($"{name} got spooked (order #{message.OrderId})"); break;
                case MessageKind.Referral: Write($"New customer {name} by referral"); break;
                case MessageKind.StreetContact: Write($"New customer {name} from a street sale"); break;
                case MessageKind.StreetReferral: Write($"New customer {name}, passed on by someone on the street"); break;
                case MessageKind.CounterAccepted: Write($"{name} accepted the haggle on order #{message.OrderId}"); break;
                case MessageKind.CounterWalkedAway: Write($"{name} walked away: ${message.Value} asked for order #{message.OrderId}"); break;
                case MessageKind.CounterRefused: Write($"{name} refused the haggle on order #{message.OrderId}"); break;
            }
        }

        void OnOfferResolved(OfferOutcome outcome, int payment, int line, bool liked) =>
            Write(payment > 0 ? $"My street offer: {outcome}, +${payment}" : $"My street offer: {outcome}{(liked ? string.Empty : " (didn't like it)")}");

        void OnDealResolved(DealResult result, int payment, int tip)
        {
            if (result != DealResult.Ok)
                Write($"My deal failed: {result}");
        }

        void OnSearchResolved(ulong clientId, SearchVerdict verdict, int units, int fine, int line)
        {
            var player = HeatDirector.FindPlayer(clientId);
            var who = player != null ? player.DisplayName : $"player {clientId}";
            Write(PlaytestLog.Search(who, verdict.ToString().ToUpperInvariant(), units, fine));
        }

        void OnRaid(Raids.RaidReport report) =>
            Write($"Raid: {report.Verdict}, {report.Units} unit(s) taken, fine ${report.Fine}{(report.Blender ? ", blender" : string.Empty)}{(report.Stash ? ", floorboard" : string.Empty)}");

        void OnNotice(ulong clientId, LawNotice notice, ulong other)
        {
            var player = HeatDirector.FindPlayer(clientId);
            var who = player != null ? player.DisplayName : $"player {clientId}";
            Write(notice == LawNotice.DogsOut ? "Law: police dogs are out" : $"Law: {who} {notice}");
        }

        void OnSummary(DaySummary s) =>
            Write(PlaytestLog.DaySummary(s.Day, s.Earned, s.Spent, s.CashAtEnd, s.Deals, s.Missed, s.Spoiled, s.Arrests,
                s.DistrictHeatStart, s.DistrictHeatEnd, s.NewCustomers, s.EndedBySleep));

        void OnBroadcast(int decree)
        {
            var director = RegimeDirector.Instance;
            var definition = director != null ? director.GetDecree(decree) : null;
            Write($"DECREE: {(definition != null ? definition.DisplayName : $"#{decree}")}");
        }

        void Write(string text)
        {
            try
            {
                var path = FilePath;
                if (File.Exists(path) && new FileInfo(path).Length > PlaytestLog.MaxBytes)
                {
                    var old = Path.Combine(Application.persistentDataPath, PlaytestLog.OldFileName);
                    if (File.Exists(old))
                        File.Delete(old);
                    File.Move(path, old);
                }
                var gameTime = GameState.Instance != null && GameState.Instance.IsSpawned ? GameClock.Format(GameState.Instance.Now) : null;
                File.AppendAllText(path, PlaytestLog.Line(DateTime.Now, gameTime, text) + Environment.NewLine);
            }
            catch (Exception e)
            {
                // Never let the log break the game (read-only folder, full disk, two copies writing at once).
                Debug.LogWarning($"[PlaytestLogger] Could not write the playtest log: {e.Message}");
                enabled = false;
            }
        }
    }
}
