using System.Text;
using System.Linq;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Street rank and Big Ron's loan on the HUD (above the muscle box), the rank-up banner, and the two garage panels:
    /// Big Ron's envelope (pay back the loan) and the upgrade corkboard. Display and requests only; the host decides.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class ProgressUIController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_BannerSeconds = 6f;
        const float k_BannerWait = 2.5f;

        enum Mode { None, Loan, Board, Tin }

        static ProgressUIController s_Instance;

        VisualElement m_Hud, m_Fill, m_Banner, m_Panel;
        Label m_RankName, m_RankValue, m_JobLine, m_LoanLine, m_DustLine, m_BannerRank, m_BannerSlogan, m_BannerUnlocks;
        Label m_PanelTitle, m_PanelSubtitle, m_PanelStatus;
        ScrollView m_Rows;
        Button m_Close;
        Mode m_Mode;
        float m_BannerUntil, m_BannerFrom;
        // A rank whose flex is still to come. The banner goes with it, or up on its own when that takes too long.
        int m_MomentRank = -1;
        float m_MomentLate;
        float m_NextRefresh;
        bool m_Dirty;
        // The crew cash the open panel was built with: when it changes the PAY and BUY buttons need rebuilding.
        int m_PanelCash = int.MinValue, m_PanelClean = int.MinValue;
        bool m_AwaitingBench;

        public static void OpenLoan() => s_Instance?.Open(Mode.Loan);

        public static void OpenBoard() => s_Instance?.Open(Mode.Board);

        public static void OpenTin() => s_Instance?.Open(Mode.Tin);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Instance = null;

        void OnEnable()
        {
            s_Instance = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("progressHud");
            m_Fill = root.Q("rankFill");
            m_RankName = root.Q<Label>("rankName");
            m_RankValue = root.Q<Label>("rankValue");
            m_JobLine = root.Q<Label>("jobLine");
            m_LoanLine = root.Q<Label>("loanLine");
            m_DustLine = root.Q<Label>("dustLine");
            m_Banner = root.Q("rankBanner");
            m_BannerRank = root.Q<Label>("bannerRank");
            m_BannerSlogan = root.Q<Label>("bannerSlogan");
            m_BannerUnlocks = root.Q<Label>("bannerUnlocks");
            m_Panel = root.Q("progressPanel");
            m_PanelTitle = root.Q<Label>("panelTitle");
            m_PanelSubtitle = root.Q<Label>("panelSubtitle");
            m_PanelStatus = root.Q<Label>("panelStatus");
            m_Rows = root.Q<ScrollView>("panelRows");
            m_Close = root.Q<Button>("panelClose");
            if (m_Close != null)
                m_Close.clicked += Close;
            ProgressDirector.Changed += OnChanged;
            ProgressDirector.RankReached += OnRankReached;
            ProgressDirector.Answered += OnAnswered;
            ProgressDirector.UpgradeBought += OnUpgradeBought;
            ProgressDirector.StatueMoved += OnStatueMoved;
            Runners.RunnerDirector.Changed += OnChanged;
            Runners.RunnerDirector.Answered += OnRunnerAnswered;
        }

        void OnDisable()
        {
            if (m_Close != null)
                m_Close.clicked -= Close;
            ProgressDirector.Changed -= OnChanged;
            ProgressDirector.RankReached -= OnRankReached;
            ProgressDirector.Answered -= OnAnswered;
            ProgressDirector.UpgradeBought -= OnUpgradeBought;
            ProgressDirector.StatueMoved -= OnStatueMoved;
            Runners.RunnerDirector.Changed -= OnChanged;
            Runners.RunnerDirector.Answered -= OnRunnerAnswered;
            if (m_Mode != Mode.None)
                Close();
            if (s_Instance == this)
                s_Instance = null;
        }

        void OnChanged() => m_Dirty = true;

        // ================================================================ per frame

        void Update()
        {
            var director = ProgressDirector.Instance;
            var state = GameState.Instance;
            var inGame = director != null && director.IsSpawned && director.Settings != null && state != null && state.IsSpawned
                         && FirstPersonController.Local != null;
            if (!inGame)
            {
                if (m_Mode != Mode.None)
                    Close();
                m_AwaitingBench = false;
                SetVisible(m_Hud, false);
                SetVisible(m_Banner, false);
                m_MomentRank = -1;
                return;
            }

            SetVisible(m_Hud, !PanelState.IsOpen && !PackingSession.IsPacking);
            if (MuscleHudController.BoxTop > 0f)
                m_Hud.style.bottom = MuscleHudController.BoxTop + 8f; // sits on top of the muscle box, however tall that is
            if (m_BannerUntil > 0f && Time.unscaledTime > m_BannerUntil)
            {
                m_BannerUntil = 0f;
                SetVisible(m_Banner, false);
            }
            UpdateMoment();

            if (m_Mode != Mode.None)
            {
                var keyboard = Keyboard.current;
                var pad = Gamepad.current;
                if ((keyboard != null && keyboard.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
                {
                    Close();
                    return;
                }
            }

            // The purchase RPC can reach another player before their synced upgrade mask.
            if (m_AwaitingBench && director.Owns(Base.HideoutRules.BenchUpgrade))
            {
                m_AwaitingBench = false;
                if (GuideRules.Current(director.Plan) == PlanStep.Pack)
                    PhoneController.GuideTo(PlanStep.Pack);
            }
            if (Time.unscaledTime < m_NextRefresh && !m_Dirty)
                return;
            m_NextRefresh = Time.unscaledTime + 0.25f;
            RefreshHud(director, state);
            if (m_Mode != Mode.None && (state.Cash != m_PanelCash || state.Clean != m_PanelClean))
                m_Dirty = true;
            if (m_Dirty && m_Mode != Mode.None)
                RebuildPanel();
            m_Dirty = false;
        }

        void RefreshHud(ProgressDirector director, GameState state)
        {
            var s = director.Settings;
            var rank = director.Rank;
            var rep = director.Reputation;
            var next = ProgressRules.ThresholdAfter(rank, s.Ranks);
            m_RankName.text = ProgressRules.RankName(rank, s.Ranks).ToUpperInvariant();
            m_RankValue.text = next >= 0 ? $"{rep}/{next} rep" : $"{rep} rep  ·  top rank";
            m_Fill.style.width = Length.Percent(ProgressRules.ProgressFrom(rank, rep, s.Ranks) * 100f);
            var job = director.JobLine(rank + 1);
            SetVisible(m_JobLine, job.Length > 0);
            m_JobLine.text = $"For {ProgressRules.RankName(rank + 1, s.Ranks)}: {job}";
            m_JobLine.EnableInClassList("job-line--waiting", director.WaitsForJob);
            m_JobLine.EnableInClassList("job-line--done", director.JobDone(rank + 1));

            m_LoanLine.text = LoanText(director, state);
            var daysLeft = ProgressRules.DaysLeft(state.Day, director.LoanDueDay);
            m_LoanLine.EnableInClassList("loan-line--late", !director.LoanPaidOff && director.LoanOwed > 0 && daysLeft <= 1);
            m_LoanLine.EnableInClassList("loan-line--paid", director.LoanPaidOff);

            var local = Unity.Netcode.NetworkManager.Singleton != null ? Unity.Netcode.NetworkManager.Singleton.LocalClientId : 0UL;
            var dusty = ProgressDirector.IsDusty(local);
            SetVisible(m_DustLine, dusty);
            if (dusty)
                m_DustLine.text = "DUSTY: wash at a sink.";
        }

        /// <summary>One line about Big Ron's loan (HUD, phone goals).</summary>
        public static string LoanText(ProgressDirector director, GameState state)
        {
            if (!director.LoanTaken)
                return ProgressRules.NoLoanText(state.Total);
            if (director.LoanPaidOff || director.LoanOwed <= 0)
                return "Big Ron's loan: paid off. Respect.";
            var daysLeft = ProgressRules.DaysLeft(state.Day, director.LoanDueDay);
            var when = daysLeft <= 1 ? "TODAY" : $"{daysLeft} days left";
            return $"Big Ron: ${director.LoanOwed} by end of day {director.LoanDueDay} ({when})";
        }

        // ================================================================ banner and notices

        void OnRankReached(int rank)
        {
            Audio.GameAudio.PrepareRankUp();
            m_MomentRank = rank;
            m_MomentLate = Time.unscaledTime + k_BannerWait;
            if (FirstPersonController.Local != null)
                FirstPersonController.Local.AwaitMoment();
        }

        void UpdateMoment()
        {
            if (m_BannerUntil > 0f)
            {
                // Slams in a little too big.
                var pop = Mathf.Clamp01((Time.unscaledTime - m_BannerFrom) / 0.3f);
                var size = Mathf.Lerp(1.7f, 1f, 1f - (1f - pop) * (1f - pop)) - 0.09f * Mathf.Sin(pop * Mathf.PI);
                m_Banner.style.scale = new Scale(new Vector3(size, size, 1f));
                m_Banner.style.opacity = Mathf.Clamp01(pop * 2.5f);
            }
            if (m_MomentRank < 0)
                return;
            var player = FirstPersonController.Local;
            if (player.Celebrating || !player.MomentWaiting)
            {
                // Over before it began, or never: the banner is all there is, once.
                if (player.Celebrating || m_MomentLate > 0f)
                    ShowBanner(m_MomentRank);
                m_MomentRank = -1;
            }
            else if (m_MomentLate > 0f && Time.unscaledTime > m_MomentLate)
            {
                m_MomentLate = 0f;
                ShowBanner(m_MomentRank);
            }
        }

        void ShowBanner(int rank)
        {
            var director = ProgressDirector.Instance;
            var s = director != null ? director.Settings : null;
            if (s == null || rank < 0 || rank >= s.Ranks.Count)
                return;
            var definition = s.Ranks[rank];
            m_BannerRank.text = definition.Name.ToUpperInvariant();
            m_BannerSlogan.text = definition.Slogan;
            m_BannerUnlocks.text = string.IsNullOrEmpty(definition.Unlocks) ? string.Empty : "Unlocked: " + definition.Unlocks.Replace("\n", "  ·  ");
            SetVisible(m_Banner, true);
            m_BannerFrom = Time.unscaledTime;
            m_Banner.style.opacity = 0f;
            m_BannerUntil = m_BannerFrom + k_BannerSeconds;
            Audio.GameAudio.RankUp();
            m_Dirty = true;
        }

        void OnAnswered(ProgressAnswer answer, int value)
        {
            var director = ProgressDirector.Instance;
            var upgrade = director != null && director.Settings != null && value >= 0 && value < director.Settings.Upgrades.Count
                ? director.Settings.Upgrades[value]
                : null;
            string text;
            var bad = false;
            switch (answer)
            {
                case ProgressAnswer.LoanPaid: text = $"You slip ${value} into Big Ron's envelope."; break;
                case ProgressAnswer.LoanPaidOff: text = $"${value} in the envelope. Big Ron's loan is PAID OFF!"; break;
                case ProgressAnswer.NothingOwed: text = "You don't owe Big Ron anything. He's almost proud."; break;
                case ProgressAnswer.NoCash: text = "The crew has no cash to pay with."; bad = true; break;
                case ProgressAnswer.TooFar: text = "Too far away."; bad = true; break;
                case ProgressAnswer.UpgradeBought: text = upgrade != null ? BoughtLine(upgrade, "You") : "Bought."; break;
                case ProgressAnswer.UpgradeAlreadyOwned: text = "The crew already has that."; break;
                case ProgressAnswer.UpgradeRankTooLow: text = "Your street rank is too low for that."; bad = true; break;
                case ProgressAnswer.UpgradeLoanNotPaid: text = "Pay off Big Ron's loan first."; bad = true; break;
                case ProgressAnswer.UpgradeNeedsOther: text = $"That needs {upgrade?.Requires?.DisplayName.ToLowerInvariant() ?? "something else"} first."; bad = true; break;
                case ProgressAnswer.UpgradeNoCash: text = "Not enough cash for that."; bad = true; break;
                case ProgressAnswer.UpgradeCashRefused: text = "Bolt & Brick won't take your cash: " + MoneyRules.CashRefusedLine + " Pay with NutriPay, or cool off first."; bad = true; break;
                case ProgressAnswer.Washed: text = "You scrub the whey off. Clean as a kale leaf."; break;
                case ProgressAnswer.NotDusty: text = "You wash your hands. Very hygienic. Very suspicious."; break;
                case ProgressAnswer.LoanTaken: text = $"Big Ron peels off ${value} from a roll the size of a grapefruit. \"Don't spend it on vegetables.\""; break;
                case ProgressAnswer.LoanAlreadyTaken: text = "\"One loan per customer. I'm generous, not stupid.\""; break;
                case ProgressAnswer.GotDusty: text = "You're covered in whey!"; bad = true; break;
                default: text = "That didn't work."; bad = true; break;
            }
            if (m_Mode != Mode.None)
            {
                m_PanelStatus.text = text;
                m_Dirty = true;
            }
            else
                PhoneController.Toast(answer == ProgressAnswer.GotDusty ? "DUSTY" : answer.ToString().StartsWith("Upgrade") ? "Bolt & Brick"
                    : answer.ToString().StartsWith("Loan") || answer == ProgressAnswer.NothingOwed ? "Big Ron" : "Home", text, bad);
        }

        void OnUpgradeBought(int index, string buyer)
        {
            var director = ProgressDirector.Instance;
            if (director == null || director.Settings == null || index < 0 || index >= director.Settings.Upgrades.Count)
                return;
            if (index == Base.HideoutRules.BenchUpgrade) m_AwaitingBench = true;
            // The buyer gets their own answer (OnAnswered); everyone else hears it here.
            var local = Unity.Netcode.NetworkManager.Singleton;
            if (local != null && local.LocalClient?.PlayerObject != null
                && local.LocalClient.PlayerObject.GetComponent<PlayerIdentity>()?.DisplayName.Value.ToString() == buyer)
                return;
            PhoneController.Toast("Bolt & Brick", BoughtLine(director.Settings.Upgrades[index], buyer), false);
            m_Dirty = true;
        }

        /// <summary>After the next rebuild, scroll the focused row back into view.</summary>
        bool m_ShowFocus;

        void OnStatueMoved(int spot, string mover)
        {
            var text = StatueSpots.MovedLine(spot, mover);
            if (m_Mode == Mode.Board)
            {
                m_PanelStatus.text = text;
                m_ShowFocus = true;
            }
            else
                PhoneController.Toast("Parks Department", text, false);
            m_Dirty = true;
        }

        // ================================================================ panels

        void Open(Mode mode)
        {
            var director = ProgressDirector.Instance;
            if (director == null || !director.IsSpawned || director.Settings == null || m_Mode != Mode.None || !PanelState.TryOpen(this))
                return;
            m_Mode = mode;
            m_PanelStatus.text = string.Empty;
            SetVisible(m_Panel, true);
            RebuildPanel();
        }

        void Close()
        {
            m_Mode = Mode.None;
            SetVisible(m_Panel, false);
            PanelState.Close(this);
        }

        void RebuildPanel()
        {
            var director = ProgressDirector.Instance;
            var state = GameState.Instance;
            if (director == null || state == null)
                return;
            m_PanelCash = state.Cash;
            m_PanelClean = state.Clean;
            var focused = m_Rows.focusController?.focusedElement as Button;
            var focusedText = focused != null ? focused.text : null;
            var focusedRow = focused != null ? focused.userData as string : null;
            m_Rows.Clear();
            if (m_Mode == Mode.Loan)
                BuildLoan(director, state);
            else if (m_Mode == Mode.Tin)
                BuildTin(state);
            else
                BuildBoard(director, state);
            m_Rows.schedule.Execute(() => RestoreFocus(focusedText, focusedRow));
        }

        void BuildLoan(ProgressDirector director, GameState state)
        {
            m_PanelTitle.text = "BIG RON'S ENVELOPE";
            if (!director.LoanTaken)
            {
                m_PanelSubtitle.text = LoanText(director, state); // nothing borrowed, so nothing paid back either
                return;
            }
            if (director.LoanPaidOff || director.LoanOwed <= 0)
            {
                m_PanelSubtitle.text = "\"Paid in full. I always knew you had it in you. Mostly.\"";
                return;
            }
            m_PanelSubtitle.text = "\"Bits at a time is fine. Never is not.\"\n\n" +
                                   $"{LoanText(director, state)}  ·  crew cash: ${state.Cash}";
            foreach (var amount in new[] { 50, 100, 250 })
            {
                if (amount < director.LoanOwed)
                    AddRow($"Pay ${amount}", string.Empty, $"PAY ${amount}", state.Cash >= amount, () => director.RequestPayLoan(amount));
            }
            var all = Mathf.Min(director.LoanOwed, state.Cash);
            AddRow(all >= director.LoanOwed ? "Pay it all back" : "Pay everything you've got",
                string.Empty,
                $"PAY ${all}", all > 0, () => director.RequestPayLoan(all));
        }

        void BuildTin(GameState state)
        {
            var runners = Runners.RunnerDirector.Instance;
            m_PanelTitle.text = "WAGE TIN";
            if (runners == null || runners.Settings == null)
            {
                m_PanelSubtitle.text = "An empty biscuit tin. Somebody ate the biscuits.";
                return;
            }
            var wages = runners.TomorrowsWages();
            m_PanelSubtitle.text = $"In the tin: ${runners.Tin}  ·  tomorrow's wages: ${wages}  ·  crew cash: ${state.Cash}";
            foreach (var amount in runners.Settings.DepositAmounts)
                AddRow($"Put in ${amount}", string.Empty, $"PUT IN ${amount}", state.Cash >= amount, () => runners.RequestTin(amount));
            var shortfall = Mathf.Max(0, wages - runners.Tin);
            if (shortfall > 0)
                AddRow("Cover tomorrow's wages", string.Empty, $"PUT IN ${shortfall}", state.Cash >= shortfall,
                    () => runners.RequestTin(shortfall));
            AddRow("Take it all out", string.Empty, $"TAKE ${runners.Tin}", runners.Tin > 0, () => runners.RequestTin(0));
        }

        void OnRunnerAnswered(Runners.RunnerAnswer answer, string value)
        {
            var text = Runners.RunnerText.Answer(answer, value, out var bad);
            if (m_Mode == Mode.Tin)
            {
                m_PanelStatus.text = text;
                m_Dirty = true;
            }
            else
                PhoneController.Toast("Crew", text, bad);
        }

        static string BoughtLine(UpgradeDefinition entry, string buyer) => entry.Kind switch
        {
            CatalogueKind.Furniture => $"{buyer} ordered a {entry.DisplayName.ToLowerInvariant()}. It's outside the lock-up door.",
            CatalogueKind.Property => $"{buyer} bought {entry.DisplayName.ToLowerInvariant()}!",
            // "The shake fountain" and "A friend at the Ministry", in the middle of a sentence.
            _ when entry.DisplayName.StartsWith("The ") || entry.DisplayName.StartsWith("A ") =>
                $"{buyer} bought {char.ToLowerInvariant(entry.DisplayName[0])}{entry.DisplayName.Substring(1)}.",
            _ => $"{buyer} bought {entry.DisplayName}.",
        };

        void BuildBoard(ProgressDirector director, GameState state)
        {
            var s = director.Settings;
            m_PanelTitle.text = "BOLT & BRICK  ·  SUPPLIES & PROPERTY";
            m_PanelSubtitle.text = $"\"No questions. Some answers.\"  ·  NutriPay: ${state.Clean}  ·  cash: ${state.Cash} (+{state.CashSurcharge * 100f:0}% at the till)";
            // Group the deeds and their conversions by rank without moving persisted upgrade bits.
            int Section(int i)
            {
                var item = s.Upgrades[i];
                if (!item) return 4;
                if (item.Effect is UpgradeEffect.WallDecor or UpgradeEffect.FloorDecor) return 3;
                if (item.Kind == CatalogueKind.Property || item.Effect is UpgradeEffect.WestGym or UpgradeEffect.EastGym
                    || item.RequiredRank >= ProgressRules.CrownParkRank)
                    return 1;
                return i >= Base.HideoutRules.BenchUpgrade ? 0 : 2;
            }
            bool decorHeading = false;
            foreach (int i in Enumerable.Range(0, s.Upgrades.Count).OrderBy(Section)
                .ThenBy(i => Section(i) == 1 ? s.Upgrades[i].RequiredRank : 0))
            {
                var upgrade = s.Upgrades[i];
                if (upgrade == null || upgrade.SoldElsewhere)
                    continue;
                var index = i;
                if (!decorHeading && Section(i) == 3)
                {
                    var heading = new Label("GARAGE DECOR   /   WALL & FLOOR");
                    heading.AddToClassList("progress-decor-heading");
                    m_Rows.Add(heading);
                    decorHeading = true;
                }
                var result = ProgressRules.CanBuy(s.Upgrades, i, director.UpgradeMask, director.Rank, director.LoanPaidOff, state);
                var kind = upgrade.Kind switch
                {
                    CatalogueKind.Furniture when upgrade.Effect == UpgradeEffect.WallDecor => "wall decor",
                    CatalogueKind.Furniture when upgrade.Effect == UpgradeEffect.FloorDecor => "floor decor",
                    CatalogueKind.Furniture => "flat-pack",
                    CatalogueKind.Property => "property",
                    _ => null,
                };
                if (upgrade.BlackMarket)
                    kind = kind != null ? kind + ", cash only" : "cash only";
                var detail = upgrade.Cost == 0 ? $"FREE  ·  {upgrade.Description}" : kind != null ? $"${upgrade.Cost}  ·  {kind}  ·  {upgrade.Description}" : $"${upgrade.Cost}  ·  {upgrade.Description}";
                switch (result)
                {
                    case UpgradeResult.AlreadyOwned:
                        if ((upgrade.Effect == UpgradeEffect.WestGym || upgrade.Effect == UpgradeEffect.EastGym)
                            && Sales.SalesDirector.Instance && Sales.SalesDirector.Instance.IsSpawned)
                        {
                            int club = upgrade.Effect == UpgradeEffect.WestGym ? Sales.MembershipRules.West : Sales.MembershipRules.East;
                            Sales.SalesDirector.Instance.NextApplicant(club, out int members);
                            detail = $"{members}/{Sales.MembershipRules.Capacity(club)} members · ${members * Sales.MembershipRules.Rate(club)}/day. Sign up buyers at reception. Members leave at zero loyalty.";
                        }
                        if (upgrade.Effect == UpgradeEffect.CrewStatue)
                        {
                            int next = StatueSpots.Next(ProgressDirector.StatueSpot, World.TownAreas.IsOpen);
                            detail = StatueSpots.StandsLine(ProgressDirector.StatueSpot, next);
                            if (next >= 0)
                            {
                                AddRow(upgrade.DisplayName, detail, "MOVE IT", true, () => director.RequestMoveStatue(next), owned: true);
                                break;
                            }
                        }
                        bool boxed = false;
                        var home = Base.FurnitureDirector.Instance;
                        if (home && upgrade.Kind == CatalogueKind.Furniture)
                            foreach (var piece in Base.Furniture.All)
                                if (piece && piece.RequiresUpgrade == index && home.IsBoxed(piece)) boxed = true;
                        AddRow(upgrade.DisplayName, boxed ? (upgrade.Effect == UpgradeEffect.WallDecor
                            ? "Collect outside your lock-up. Aim at a wall inside to hang it."
                            : "Collect outside your lock-up. Carry inside, rotate and place.") : detail,
                            boxed ? "DELIVERED" : "OWNED", false, null, owned: true);
                        break;
                    case UpgradeResult.LoanNotPaid:
                        AddRow(upgrade.DisplayName, detail, "Pay off Big Ron first", false, null);
                        break;
                    case UpgradeResult.NeedsOther:
                        AddRow(upgrade.DisplayName, detail, $"Needs {upgrade.Requires.DisplayName.ToLowerInvariant()}", false, null);
                        break;
                    case UpgradeResult.RankTooLow:
                        AddRow(upgrade.DisplayName, detail, $"Needs rank {ProgressRules.RankName(upgrade.RequiredRank, s.Ranks)}", false, null);
                        break;
                    default:
                        AddRow(upgrade.DisplayName, detail, upgrade.Cost == 0 ? "CLAIM FREE" : $"BUY ${upgrade.Cost}", result == UpgradeResult.Ok, () => director.RequestBuyUpgrade(index));
                        break;
                }
            }
        }

        void AddRow(string name, string detail, string action, bool enabled, System.Action onClick, bool owned = false)
        {
            var row = new VisualElement();
            row.AddToClassList("progress-row");
            if (owned)
                row.AddToClassList("progress-row--owned");
            var text = new VisualElement();
            text.AddToClassList("progress-row-text");
            var nameLabel = new Label(name);
            nameLabel.AddToClassList("progress-row-name");
            var detailLabel = new Label(detail);
            detailLabel.AddToClassList("progress-row-detail");
            text.Add(nameLabel);
            text.Add(detailLabel);
            row.Add(text);
            if (onClick != null)
            {
                var button = new Button(onClick) { text = action, userData = name };
                button.AddToClassList("game-button");
                button.AddToClassList("progress-row-button");
                button.SetEnabled(enabled);
                row.Add(button);
            }
            else
            {
                var stateLabel = new Label(action);
                stateLabel.AddToClassList("progress-row-state");
                row.Add(stateLabel);
            }
            m_Rows.Add(row);
        }

        void RestoreFocus(string focusedText, string focusedRow)
        {
            Button first = null;
            Button match = null, row = null;
            m_Rows.Query<Button>().ForEach(b =>
            {
                if (!b.enabledSelf)
                    return;
                first ??= b;
                if (focusedText != null && b.text == focusedText)
                    match = b;
                // Several rows can have the same words on their button.
                if (focusedRow != null && focusedRow.Equals(b.userData))
                    row = b;
            });
            var target = row ?? match ?? first ?? m_Close;
            target?.Focus();
            // The answer below the list makes the list shorter, so the row that was pressed may have slipped out of sight.
            if (row != null && m_ShowFocus)
                m_Rows.schedule.Execute(() => { if (row.panel != null) m_Rows.ScrollTo(row.parent); });
            m_ShowFocus = false;
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }

        /// <summary>The Rank tab on the phone: rank, what each rank unlocks, and the crew's goals.</summary>
        public static string RankTabText(ProgressDirector director, GameState state)
        {
            var s = director.Settings;
            var text = new StringBuilder();
            var rep = director.Reputation;
            var next = ProgressRules.ThresholdAfter(director.Rank, s.Ranks);
            text.Append($"<b>{ProgressRules.RankName(director.Rank, s.Ranks).ToUpperInvariant()}</b>  ·  {rep} rep");
            text.Append(next >= 0 ? $"  ·  {(next > rep ? next - rep + " to " : "ready for ")}{ProgressRules.RankName(director.Rank + 1, s.Ranks)}\n" : "  ·  top rank\n");
            text.Append('\n');
            text.Append("<b>GOALS</b>\n");
            text.Append(director.LoanPaidOff ? "✓ " : "• ").Append(LoanText(director, state)).Append('\n');
            if (next >= 0)
            {
                text.Append(rep >= next ? "✓ " : "• ").Append($"Reach {next} rep for {ProgressRules.RankName(director.Rank + 1, s.Ranks)}\n");
                var job = director.JobLine(director.Rank + 1);
                if (job.Length > 0)
                    text.Append(director.JobDone(director.Rank + 1) ? string.Empty : "• ").Append(job).Append('\n');
            }
            if (director.Rank >= s.WheyRank)
                text.Append("• Dmitri sells whey at the old rail yard\n");
            if (World.SewerDirector.Known)
                text.Append("• The sewers go under the wall, past the checkpoint. Open the grates from below, stay out of the water, and get out when it pours\n");
            if (s.Fish != null && ProgressDirector.HarbourOpen)
                text.Append("• Captain Brine sells fish at the Harbour, through the tunnel at the rail yard. Some nights he has a boat to unload\n");
            if (ProgressDirector.MinistryOpen)
                text.Append("• The Ministry Quarter, west of Maple Square. Buy Clerk Parsnip's key by day; after curfew, try the TV studio, the Minister's office"
                    + (World.MinistryDirector.SawTheSteak ? " and the freezer behind his bookcase\n" : ", and find out what he eats\n"));
            if (s.Peptides != null && director.Rank >= s.PeptidesRank)
                text.Append("• Peptides from Dmitri's cold box: list them on Flexlist, customers add vials to protein orders\n");
            if (s.Steroids != null)
            {
                if (director.OwnsLab)
                    text.Append("✓ The lab table: cook steroids from whey and syringes, then list them on Flexlist\n");
                else if (director.SteroidStep == SteroidStep.AskedRon)
                    text.Append("• Buy a lab table and syringes from the Professor, behind the old rail yard\n");
                else if (director.SteroidStep == SteroidStep.ReadBook)
                    text.Append("• Ask Big Ron about \"the juice\" from the old book\n");
                else if (ProgressDirector.BookAvailable)
                    text.Append("• Someone left an old book in the little free library by the Maple Heights fountain\n");
            }
            var owned = 0;
            var listed = 0;
            for (var i = 0; i < s.Upgrades.Count; i++)
            {
                if (s.Upgrades[i] == null || s.Upgrades[i].SoldElsewhere)
                    continue;
                listed++;
                if (director.Owns(i))
                    owned++;
            }
            text.Append(owned >= listed ? "✓ " : "• ").Append($"Bolt & Brick catalogue: {owned}/{listed} bought\n\n");
            text.Append("<b>RANKS</b>\n");
            for (var i = 0; i < s.Ranks.Count; i++)
            {
                var rank = s.Ranks[i];
                text.Append(i <= director.Rank ? "✓ " : "  ").Append($"<b>{rank.Name}</b> ({rank.Threshold} rep)");
                if (!string.IsNullOrEmpty(rank.Unlocks))
                    text.Append(": ").Append(rank.Unlocks.Replace("\n", ", "));
                text.Append('\n');
                var job = director.JobLine(i);
                if (job.Length > 0)
                    text.Append(director.JobDone(i) ? "      " : "      Job: ").Append(job).Append('\n');
            }
            return text.ToString();
        }
    }
}
