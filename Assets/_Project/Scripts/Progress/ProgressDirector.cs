using System;
using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>Answers to one player's progress requests.</summary>
    public enum ProgressAnswer : byte
    {
        LoanPaid,
        LoanPaidOff,
        NothingOwed,
        NoCash,
        TooFar,
        UpgradeBought,
        UpgradeAlreadyOwned,
        UpgradeRankTooLow,
        UpgradeLoanNotPaid,
        UpgradeNoCash,
        Invalid,
        Washed,
        NotDusty,
        GotDusty,
        LoanTaken,
        LoanAlreadyTaken,
        UpgradeNeedsOther,
        /// <summary>Bolt &amp; Brick won't take the cash: the buyer's heat is too high.</summary>
        UpgradeCashRefused,
    }

    /// <summary>A dusty player and when the dust wears off (game time).</summary>
    public struct DustEntry : INetworkSerializable, IEquatable<DustEntry>
    {
        public ulong ClientId;
        public double Until;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref Until);
        }

        public bool Equals(DustEntry other) => ClientId == other.ClientId && Until.Equals(other.Until);
        public override bool Equals(object obj) => obj is DustEntry other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(ClientId, Until);
    }

    /// <summary>
    /// Host-owned crew progress: reputation and street rank, Big Ron's loan, the upgrades on the garage corkboard (shared
    /// by the whole crew and saved), the lookout, the forged permit and who is dusty. Clients only send requests (pay
    /// Big Ron, buy an upgrade, wash at a sink); every decision is made here with <see cref="ProgressRules"/>.
    /// </summary>
    public partial class ProgressDirector : NetworkBehaviour
    {
        const float k_LookoutTick = 1f;

        [SerializeField] ProgressSettings m_Settings;
        [Tooltip("Where Big Ron's envelope hangs in the garage (players pay there).")]
        [SerializeField] Transform m_LoanPoint;
        [Tooltip("Where Big Ron stands (0.1.18): the crew meets him there for the loan.")]
        [SerializeField] Transform m_RonPoint;
        [Tooltip("The upgrade corkboard in the garage.")]
        [SerializeField] Transform m_Board;
        [SerializeField] Transform[] m_Sinks = new Transform[0];
        [TextArea] [SerializeField] string[] m_LookoutLines =
        {
            "Psst. {name} is sniffing round the lock-up. Hide the eggs.",
            "{name} at twelve o'clock. Act vegan.",
            "Heads up: {name} is near home, eating a carrot menacingly.",
        };

        readonly NetworkVariable<int> m_Reputation = new NetworkVariable<int>();
        readonly NetworkVariable<bool> m_MapleHeights = new NetworkVariable<bool>();
        readonly NetworkVariable<bool> m_CrownPark = new NetworkVariable<bool>();
        readonly NetworkVariable<bool> m_Harbour = new NetworkVariable<bool>();
        public static bool HarbourOpen => Ready && Instance.m_Harbour.Value;
        readonly NetworkVariable<bool> m_Ministry = new NetworkVariable<bool>();
        public static bool MinistryOpen => Ready && Instance.m_Ministry.Value;
        public static bool CrownParkOpen => Ready && Instance.m_CrownPark.Value;
        public static bool MapleHeightsOpen => Ready && Instance.m_MapleHeights.Value;
        readonly NetworkVariable<int> m_LoanOwed = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_LoanDueDay = new NetworkVariable<int>(7);
        readonly NetworkVariable<bool> m_LoanPaidOff = new NetworkVariable<bool>();
        readonly NetworkVariable<bool> m_LoanTaken = new NetworkVariable<bool>();
        readonly NetworkVariable<int> m_LoanMissed = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_Upgrades = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_PermitUsedDay = new NetworkVariable<int>(-1);
        // Ron's Plan (0.1.13): the steps of the business the crew has done at least once (PlanStep flags). Host writes, saved.
        readonly NetworkVariable<int> m_Plan = new NetworkVariable<int>();
        NetworkList<DustEntry> m_Dust;

        bool m_DmitriTexted;
        int m_ReputationAtDayStart, m_RankAtDayStart;
        float m_NextLookout;
        int m_LookoutLine;
        readonly Dictionary<ulong, float> m_LookoutCooldown = new Dictionary<ulong, float>();

        public static ProgressDirector Instance { get; private set; }

        /// <summary>Anything about progress changed (reputation, loan, upgrades, dust). Fires on every machine.</summary>
        public static event Action Changed;
        /// <summary>The crew reached a new rank (index). Fires on every machine.</summary>
        public static event Action<int> RankReached;
        /// <summary>The host's answer to this player's request (value: dollars or an upgrade index).</summary>
        public static event Action<ProgressAnswer, int> Answered;
        /// <summary>Somebody bought an upgrade (index, buyer's name). Fires on every machine.</summary>
        public static event Action<int, string> UpgradeBought;

        public ProgressSettings Settings => m_Settings;
        public int Reputation => m_Reputation.Value;
        public int Rank => m_Settings != null ? RankJobRules.RankFor(m_Reputation.Value, m_Jobs.Value, m_Settings.Ranks) : 0;

        /// <summary>Ron's Plan: the steps the crew has done (paying Ron back counts once the loan is paid off).</summary>
        public PlanStep Plan => (PlanStep)m_Plan.Value | (m_LoanPaidOff.Value ? PlanStep.PayRon : PlanStep.None)
                                | (m_LoanTaken.Value ? PlanStep.MeetRon : PlanStep.None);
        /// <summary>Whether the crew has met Big Ron and taken his loan (0.1.18).</summary>
        public bool LoanTaken => m_LoanTaken.Value;
        public Transform RonPoint => m_RonPoint;
        public int LoanOwed => m_LoanOwed.Value;
        public int LoanDueDay => m_LoanDueDay.Value;
        public bool LoanPaidOff => m_LoanPaidOff.Value;
        public int LoanMissed => m_LoanMissed.Value;
        public int UpgradeMask => m_Upgrades.Value;
        public bool Owns(int upgradeIndex) => ProgressRules.Owns(m_Upgrades.Value, upgradeIndex);
        public Transform LoanPoint => m_LoanPoint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Changed = null;
            RankReached = null;
            Answered = null;
            UpgradeBought = null;
            StatueMoved = null;
            ResetSteroidStatics();
        }

        // ================================================================ static queries (any machine)

        static bool Ready => Instance != null && Instance.IsSpawned && Instance.m_Settings != null;

        public static bool Has(UpgradeEffect effect) =>
            Ready && ProgressRules.Has(Instance.m_Upgrades.Value, Instance.m_Settings.Upgrades, effect);

        /// <summary>What an owned upgrade multiplies by, 1 without it.</summary>
        public static float Factor(UpgradeEffect effect) =>
            Ready ? ProgressRules.Factor(Instance.m_Upgrades.Value, Instance.m_Settings.Upgrades, effect) : 1f;

        /// <summary>True when the crew has reached this rank (always true for rank 0, or before the director spawns).</summary>
        public static bool HasRank(int rank) => rank <= 0 || (Ready && Instance.Rank >= rank);

        /// <summary>Whey stays out of orders until the crew is known well enough for Dmitri to deal with them, and what the blender
        /// makes (powder, shakes, bars) until they own one.</summary>
        public static bool IsProductAvailable(ProductDefinition product) =>
            !Ready || product == null
            || (NeedsBlender(product) ? Has(UpgradeEffect.Blender)
                : product == Instance.m_Settings.Peptides ? Instance.Rank >= Instance.m_Settings.PeptidesRank
                : NeedsHarbour(product) ? HarbourOpen
                : World.MinistryDirector.IsSteak(product) ? World.MinistryDirector.SteakInTown
                : product == Instance.m_Settings.Steroids ? Has(UpgradeEffect.Lab)
                : product != Instance.m_Settings.Whey || Instance.Rank >= Instance.m_Settings.WheyRank);

        /// <summary>The rank peptides open at, by name (for locked listings).</summary>
        public static string PeptidesRankName => Ready ? RankNameOf(Instance.m_Settings.PeptidesRank) : string.Empty;

        public static string RankNameOf(int rank) => Ready ? ProgressRules.RankName(rank, Instance.m_Settings.Ranks) : $"{rank}";

        /// <summary>Only comes in by boat: locked until the old tunnel is open.</summary>
        public static bool NeedsHarbour(ProductDefinition product) =>
            Ready && product != null && product == Instance.m_Settings.Fish;

        /// <summary>Made at the blender: locked until the crew owns one.</summary>
        public static bool NeedsBlender(ProductDefinition product) =>
            Ready && product != null && (product == Instance.m_Settings.Homemade || Instance.m_Settings.MadeAtBlender.Contains(product));

        public static float FridgeMultiplier => Ready ? ProgressRules.FridgeRate(1f, Instance.m_Upgrades.Value, Instance.m_Settings.Upgrades) : 1f;

        public static int ExtraBackpackSlots => Ready ? ProgressRules.ExtraBackpackSlots(Instance.m_Upgrades.Value, Instance.m_Settings.Upgrades) : 0;

        public static bool IsDusty(ulong clientId)
        {
            if (!Ready || GameState.Instance == null)
                return false;
            var now = GameState.Instance.Now;
            foreach (var entry in Instance.m_Dust)
            {
                if (entry.ClientId == clientId)
                    return ProgressRules.IsDusty(now, entry.Until);
            }
            return false;
        }

        public static float DustSuspicionMultiplier(ulong clientId) =>
            IsDusty(clientId) ? Instance.m_Settings.DustSuspicionMultiplier : 1f;

        // ================================================================ life cycle

        void Awake()
        {
            m_Dust = new NetworkList<DustEntry>();
            BuildSteroidWorld();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Reputation.OnValueChanged += OnIntChanged;
            m_Jobs.OnValueChanged += OnIntChanged;
            m_LoanOwed.OnValueChanged += OnIntChanged;
            m_LoanDueDay.OnValueChanged += OnIntChanged;
            m_Upgrades.OnValueChanged += OnIntChanged;
            m_StatueSpot.OnValueChanged += OnIntChanged;
            m_Plan.OnValueChanged += OnIntChanged;
            m_SteroidStep.OnValueChanged += OnIntChanged;
            m_LoanPaidOff.OnValueChanged += OnBoolChanged;
            m_LoanTaken.OnValueChanged += OnBoolChanged;
            m_Dust.OnListChanged += OnDustChanged;
            if (IsServer)
            {
                VendorNpc.ServerBought += OnServerBoughtGoods;
                DisguiseDirector.ServerGroceryBought += OnServerBoughtPackaging;
                DisguiseDirector.ServerPacked += OnServerPacked;
                Sales.SalesDirector.ServerDealDone += OnServerDealDone;
                Sales.SalesDirector.ServerListed += OnServerListed;
                // 0.1.18: nothing is owed until someone meets Big Ron (a save overrides this when it loads).
                m_LoanTaken.Value = false;
                m_LoanOwed.Value = 0;
                m_LoanDueDay.Value = m_Settings != null ? m_Settings.LoanDueDay : 7;
                HeatDirector.ServerArrested += OnServerArrested;
            }
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            m_Reputation.OnValueChanged -= OnIntChanged;
            m_Jobs.OnValueChanged -= OnIntChanged;
            m_LoanOwed.OnValueChanged -= OnIntChanged;
            m_LoanDueDay.OnValueChanged -= OnIntChanged;
            m_Upgrades.OnValueChanged -= OnIntChanged;
            m_StatueSpot.OnValueChanged -= OnIntChanged;
            m_Plan.OnValueChanged -= OnIntChanged;
            m_SteroidStep.OnValueChanged -= OnIntChanged;
            m_LoanPaidOff.OnValueChanged -= OnBoolChanged;
            m_LoanTaken.OnValueChanged -= OnBoolChanged;
            m_Dust.OnListChanged -= OnDustChanged;
            HeatDirector.ServerArrested -= OnServerArrested;
            VendorNpc.ServerBought -= OnServerBoughtGoods;
            DisguiseDirector.ServerGroceryBought -= OnServerBoughtPackaging;
            DisguiseDirector.ServerPacked -= OnServerPacked;
            Sales.SalesDirector.ServerDealDone -= OnServerDealDone;
            Sales.SalesDirector.ServerListed -= OnServerListed;
            if (Instance == this)
                Instance = null;
        }

        void OnIntChanged(int previous, int current) => Changed?.Invoke();
        void OnBoolChanged(bool previous, bool current) => Changed?.Invoke();
        void OnDustChanged(NetworkListEvent<DustEntry> change) => Changed?.Invoke();

        // ================================================================ Ron's Plan (host)

        void OnServerBoughtGoods() => ServerCompletePlan(PlanStep.BuyGoods);
        void OnServerBoughtPackaging() => ServerCompletePlan(PlanStep.GetPackaging);
        void OnServerPacked(int units) => ServerCompletePlan(PlanStep.Pack);
        void OnServerDealDone() => ServerCompletePlan(PlanStep.Sell);
        void OnServerListed() => ServerCompletePlan(PlanStep.ListGoods);

        /// <summary>Host: marks a step of Ron's Plan done for the crew.</summary>
        public void ServerCompletePlan(PlanStep step)
        {
            if (IsServer && (m_Plan.Value & (int)step) != (int)step)
                m_Plan.Value |= (int)step;
        }

        // ================================================================ requests (clients)

        public void RequestPayLoan(int amount) => PayLoanRpc(amount);

        public void RequestTakeLoan() => TakeLoanRpc();

        [Rpc(SendTo.Server)]
        void TakeLoanRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var answer = ServerTakeLoan(sender, out var cash);
            Answer(sender, answer, cash);
        }

        public void RequestBuyUpgrade(int index) => BuyUpgradeRpc(index);

        public void RequestWash() => WashRpc();

        [Rpc(SendTo.Server)]
        void PayLoanRpc(int amount, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var answer = ServerPayLoan(sender, amount, out var paid);
            Answer(sender, answer, paid);
        }

        [Rpc(SendTo.Server)]
        void BuyUpgradeRpc(int index, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            Answer(sender, ServerBuyUpgrade(sender, index), index);
        }

        [Rpc(SendTo.Server)]
        void WashRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var atSink = false;
            foreach (var sink in m_Sinks)
            {
                if (sink != null && InteractionRules.IsClientInRange(NetworkManager, sender, sink.position))
                    atSink = true;
            }
            if (!atSink)
            {
                Answer(sender, ProgressAnswer.TooFar, 0);
                return;
            }
            Answer(sender, ServerWash(sender) ? ProgressAnswer.Washed : ProgressAnswer.NotDusty, 0);
        }

        void Answer(ulong clientId, ProgressAnswer answer, int value) =>
            AnswerRpc(answer, value, RpcTarget.Single(clientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(ProgressAnswer answer, int value, RpcParams rpcParams) => Answered?.Invoke(answer, value);

        [Rpc(SendTo.Everyone)]
        void RankUpRpc(int rank) => RankReached?.Invoke(rank);

        [Rpc(SendTo.Everyone)]
        void UpgradeBoughtRpc(int index, string buyer) => UpgradeBought?.Invoke(index, buyer);

        /// <summary>A text from one of the crew's contacts (Big Ron, Dmitri, the lookout) on every phone.</summary>
        [Rpc(SendTo.Everyone)]
        void CrewTextRpc(string sender, string text)
        {
            var now = GameState.Instance != null ? GameState.Instance.Now : 0.0;
            UI.PhoneController.PushLocalText(sender, text, now);
        }

        // ================================================================ host

        ProgressAnswer ServerTakeLoan(ulong sender, out int cash)
        {
            cash = 0;
            var state = GameState.Instance;
            if (state == null || m_Settings == null)
                return ProgressAnswer.Invalid;
            if (m_LoanTaken.Value)
                return ProgressAnswer.LoanAlreadyTaken;
            if (m_RonPoint != null && !InteractionRules.IsClientInRange(NetworkManager, sender, m_RonPoint.position))
                return ProgressAnswer.TooFar;
            var terms = ProgressRules.TakeLoan(state.Day, m_Settings);
            m_LoanTaken.Value = true;
            m_LoanOwed.Value = terms.Owed;
            m_LoanDueDay.Value = terms.DueDay;
            m_LoanPaidOff.Value = terms.Owed <= 0;
            // Ron's guy puts part of it on the crew's NutriPay card, so the co-op is open to them on day one.
            var (clean, dirty) = MoneyRules.SplitLoan(terms.Cash, state.Settings != null ? state.Settings.LoanCleanShare : 0.5f);
            state.AddClean(clean);
            state.AddCash(dirty);
            cash = terms.Cash;
            var player = HeatDirector.FindPlayer(sender);
            var name = player != null ? player.DisplayName : "Someone";
            CrewTextRpc("Big Ron", m_Settings.LoanTakenText.Replace("{name}", name).Replace("{cash}", terms.Cash.ToString())
                .Replace("{owed}", terms.Owed.ToString()).Replace("{day}", terms.DueDay.ToString()));
            Changed?.Invoke();
            return ProgressAnswer.LoanTaken;
        }

        ProgressAnswer ServerPayLoan(ulong sender, int amount, out int paid)
        {
            paid = 0;
            var state = GameState.Instance;
            if (state == null || m_Settings == null)
                return ProgressAnswer.Invalid;
            if (m_LoanPoint != null && !InteractionRules.IsClientInRange(NetworkManager, sender, m_LoanPoint.position))
                return ProgressAnswer.TooFar;
            if (m_LoanOwed.Value <= 0)
                return ProgressAnswer.NothingOwed;
            paid = ProgressRules.LoanPayment(m_LoanOwed.Value, state.Cash, amount);
            if (paid <= 0 || !state.TrySpend(paid))
            {
                paid = 0;
                return ProgressAnswer.NoCash;
            }
            m_LoanOwed.Value -= paid;
            if (m_LoanOwed.Value > 0)
                return ProgressAnswer.LoanPaid;
            m_LoanPaidOff.Value = true;
            CrewTextRpc("Big Ron", m_Settings.PaidOffText);
            ServerAddReputation(m_Settings.LoanPaidReputation);
            return ProgressAnswer.LoanPaidOff;
        }

        ProgressAnswer ServerBuyUpgrade(ulong sender, int index)
        {
            var state = GameState.Instance;
            if (state == null || m_Settings == null)
                return ProgressAnswer.Invalid;
            if (m_Board != null && !InteractionRules.IsClientInRange(NetworkManager, sender, m_Board.position))
                return ProgressAnswer.TooFar;
            switch (ProgressRules.CanBuy(m_Settings.Upgrades, index, m_Upgrades.Value, Rank, m_LoanPaidOff.Value, state))
            {
                case UpgradeResult.Ok: break;
                case UpgradeResult.AlreadyOwned: return ProgressAnswer.UpgradeAlreadyOwned;
                case UpgradeResult.RankTooLow: return ProgressAnswer.UpgradeRankTooLow;
                case UpgradeResult.LoanNotPaid: return ProgressAnswer.UpgradeLoanNotPaid;
                case UpgradeResult.NotEnoughMoney: return ProgressAnswer.UpgradeNoCash;
                case UpgradeResult.NeedsOther: return ProgressAnswer.UpgradeNeedsOther;
                default: return ProgressAnswer.Invalid;
            }
            var upgrade = m_Settings.Upgrades[index];
            if (upgrade.BlackMarket)
            {
                if (!state.TrySpend(upgrade.Cost))
                    return ProgressAnswer.UpgradeNoCash;
            }
            else
            {
                switch (state.TrySpendLegal(upgrade.Cost, sender))
                {
                    case LegalPayResult.CashRefused: return ProgressAnswer.UpgradeCashRefused;
                    case LegalPayResult.NotEnough: return ProgressAnswer.UpgradeNoCash;
                }
            }
            ServerSetUpgrades(ProgressRules.WithUpgrade(m_Upgrades.Value, index));
            var buyer = HeatDirector.FindPlayer(sender);
            UpgradeBoughtRpc(index, buyer != null ? buyer.DisplayName : "Someone");
            ServerAnnounce(upgrade.Effect);
            return ProgressAnswer.UpgradeBought;
        }

        /// <summary>Host: sets the owned upgrades and applies what they change (fridge speed, backpack slots).</summary>
        void ServerSetUpgrades(int mask)
        {
            var fridgeBefore = FridgeMultiplier;
            m_Upgrades.Value = mask;
            var fridgeAfter = FridgeMultiplier;
            var state = GameState.Instance;
            if (state != null && !Mathf.Approximately(fridgeBefore, fridgeAfter))
            {
                // Goods already in the fridge keep the fresh days they have left, at the new speed.
                var baseRate = state.Settings != null ? state.Settings.FridgeSpoilRate : 0.25f;
                foreach (var container in FindObjectsByType<InventoryContainer>())
                {
                    if (container.Kind == ContainerKind.Fridge)
                        container.ServerRebase(baseRate * fridgeBefore, baseRate * fridgeAfter, state.Now);
                }
            }
            foreach (var muscle in Gains.PlayerMuscle.All)
            {
                if (muscle != null)
                    muscle.ServerApplyBackpackSlots();
            }
        }

        /// <summary>Host: reputation, and the rank job it was earned with, if any. Both count at once, so Ron never asks for what was just done.</summary>
        public void ServerAddReputation(int delta, RankJobKind job = RankJobKind.None)
        {
            if (!IsServer || m_Settings == null || (delta == 0 && job == RankJobKind.None))
                return;
            var before = Rank;
            m_Reputation.Value = ProgressRules.AddReputation(m_Reputation.Value, delta);
            var jobs = RankJobRules.Finish(m_Jobs.Value, job, m_Settings.Ranks);
            ServerSetJobs(before, RankJobRules.Collect(jobs, ReadJobProgress(), m_Settings.Ranks));
        }

        /// <summary>Host: reputation or a finished job may have moved the crew's rank. Opens what a new one opens.</summary>
        void ServerRankMoved(int before, int after)
        {
            if (!m_MapleHeights.Value && ProgressRules.OpensMapleHeights(after, false))
            {
                m_MapleHeights.Value = true;
                CrewTextRpc("Big Ron", "Supplier! They opened the north gate for us. Follow Main Street up to Maple Heights. Look for the fountain.");
            }
            if (!m_Harbour.Value && ProgressRules.OpensHarbour(after, false))
            {
                m_Harbour.Value = true;
                CrewTextRpc("Dmitri", "Friend. The old tunnel at the rail yard, by my truck. I moved the bricks. With the truck. Other side is the Harbour. Ask for Captain Brine. He has fish. Bring a peg for the nose.");
            }
            if (!m_CrownPark.Value && ProgressRules.OpensCrownPark(after, false))
            {
                m_CrownPark.Value = true;
                CrewTextRpc("Big Ron", "Kingpin! Crown Park just opened up. Take the east path by the Maple Heights fountain. Meet your new customers by the golden broccoli statue.");
            }
            if (!m_Ministry.Value && ProgressRules.OpensMinistry(after, false))
            {
                m_Ministry.Value = true;
                CrewTextRpc("Big Ron", "LIBERATOR. My mother cried. Listen: the gate to the Ministry Quarter is open, west of the Maple Square fountain. "
                    + "By day you're a visitor. After curfew you're a burglar. He has a TV studio in there. And I've always wondered what that man eats.");
            }
            if (after > before)
                ServerRankUp(after);
            if (m_Settings.Peptides != null && before < m_Settings.PeptidesRank && after >= m_Settings.PeptidesRank)
                CrewTextRpc("Dmitri", m_Settings.DmitriPeptidesText);
            ServerCheckDmitri();
            ServerNudge();
        }

        void ServerCheckDmitri()
        {
            if (m_DmitriTexted || m_Settings == null || Rank < m_Settings.WheyRank)
                return;
            m_DmitriTexted = true;
            CrewTextRpc("Dmitri", m_Settings.DmitriIntroText);
        }

        public void ServerOnDeal(bool late, int packedQuality, int loyaltyDelta, int paid)
        {
            if (IsServer && m_Settings != null)
                ServerAddReputation(ProgressRules.DealReputation(late, packedQuality, loyaltyDelta, paid, Rank, m_Settings));
        }

        public void ServerOnStreetSale(int paid)
        {
            if (IsServer && m_Settings != null)
                ServerAddReputation(ProgressRules.StreetReputation(paid, m_Settings));
        }

        /// <summary>Host: a crate from a heist or the night boat reached home for the first time. Returns what the street thinks of that.</summary>
        public int ServerOnCrateHome()
        {
            if (!IsServer || m_Settings == null)
                return 0;
            ServerAddReputation(m_Settings.CrateHomeReputation, RankJobKind.CrateHome);
            return m_Settings.CrateHomeReputation;
        }

        public int ServerOnCrateHome(int reputation)
        {
            if (!IsServer || m_Settings == null)
                return 0;
            ServerAddReputation(reputation);
            return reputation;
        }

        void OnServerArrested(ulong clientId)
        {
            if (IsServer && m_Settings != null)
                ServerAddReputation(-m_Settings.ArrestReputationLoss);
        }

        /// <summary>Host: a player spilled powder while packing. Enough of it and they are dusty for a while.</summary>
        public void ServerOnPowderSpilled(ulong clientId, float grams)
        {
            var state = GameState.Instance;
            if (!IsServer || m_Settings == null || state == null || !ProgressRules.MakesDusty(grams, m_Settings))
                return;
            var until = ProgressRules.DustUntil(state.Now, m_Settings);
            for (var i = 0; i < m_Dust.Count; i++)
            {
                if (m_Dust[i].ClientId == clientId)
                {
                    m_Dust[i] = new DustEntry { ClientId = clientId, Until = until };
                    Answer(clientId, ProgressAnswer.GotDusty, 0);
                    return;
                }
            }
            m_Dust.Add(new DustEntry { ClientId = clientId, Until = until });
            Answer(clientId, ProgressAnswer.GotDusty, 0);
        }

        /// <summary>Host: washes a player clean. False when they were not dusty.</summary>
        public bool ServerWash(ulong clientId)
        {
            if (!IsServer)
                return false;
            for (var i = m_Dust.Count - 1; i >= 0; i--)
            {
                if (m_Dust[i].ClientId != clientId)
                    continue;
                var wasDusty = IsDusty(clientId);
                m_Dust.RemoveAt(i);
                return wasDusty;
            }
            return false;
        }

        /// <summary>Host: the forged permit, once a day. True when it is shown now.</summary>
        public bool ServerTryUsePermit()
        {
            var state = GameState.Instance;
            if (!IsServer || state == null || !ProgressRules.PermitReady(Has(UpgradeEffect.Permit), m_PermitUsedDay.Value, state.Day))
                return false;
            m_PermitUsedDay.Value = state.Day;
            return true;
        }

        /// <summary>Host: day <paramref name="endedDay"/> just ended. Checks Big Ron's deadline and fills in the summary.</summary>
        public void ServerOnDayEnded(int endedDay, ref DaySummary summary)
        {
            if (!IsServer || m_Settings == null)
                return;
            var result = ProgressRules.CheckDeadline(endedDay, m_LoanOwed.Value, m_LoanDueDay.Value, m_Settings);
            if (result.Missed)
            {
                m_LoanOwed.Value = result.Owed;
                m_LoanDueDay.Value = result.DueDay;
                m_LoanMissed.Value++;
                CrewTextRpc("Big Ron", ProgressRules.GuiltTrip(m_Settings, m_LoanMissed.Value, result.Owed, result.DueDay));
            }
            summary.ReputationStart = m_ReputationAtDayStart;
            summary.ReputationEnd = m_Reputation.Value;
            summary.RankStart = m_RankAtDayStart;
            summary.RankEnd = Rank;
            summary.LoanOwed = m_LoanOwed.Value;
            summary.LoanDueDay = m_LoanDueDay.Value;
            summary.LoanInterest = result.Interest;
            m_ReputationAtDayStart = m_Reputation.Value;
            m_RankAtDayStart = Rank;
            // Overnight the dust settles (and everyone showers).
            m_Dust.Clear();
        }

        void Update()
        {
            if (!IsServer || !IsSpawned || m_Settings == null || Time.time < m_NextLookout)
                return;
            m_NextLookout = Time.time + k_LookoutTick;
            ServerCheckJobs();
            ServerAdmireStatue();
            if (!Has(UpgradeEffect.Lookout))
                return;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || !officer.IsOnDuty)
                    continue;
                var offset = officer.transform.position - m_Settings.GarageCentre;
                offset.y = 0f;
                if (offset.magnitude > m_Settings.LookoutRadius)
                    continue;
                var key = officer.NetworkObjectId;
                if (m_LookoutCooldown.TryGetValue(key, out var until) && Time.time < until)
                {
                    m_LookoutCooldown[key] = Time.time + m_Settings.LookoutCooldownSeconds; // still lurking: keep quiet
                    continue;
                }
                m_LookoutCooldown[key] = Time.time + m_Settings.LookoutCooldownSeconds;
                var line = m_LookoutLines.Length > 0 ? m_LookoutLines[m_LookoutLine++ % m_LookoutLines.Length] : "{name} is near home.";
                CrewTextRpc("Lookout Lenny", line.Replace("{name}", officer.DisplayName));
            }
        }

        /// <summary>Host, development menu: the way to the Ministry Quarter, whatever the rank.</summary>
        public void ServerDebugOpenMinistry()
        {
            if (IsServer)
                m_MapleHeights.Value = m_Ministry.Value = true;
        }

        // ================================================================ saving (host)

        public void ServerCapture(SaveData data)
        {
            data.Reputation = m_Reputation.Value;
            data.RankJobs = m_Jobs.Value;
            data.MapleHeightsUnlocked = m_MapleHeights.Value;
            data.CrownParkUnlocked = m_CrownPark.Value;
            data.HarbourUnlocked = m_Harbour.Value;
            data.MinistryUnlocked = m_Ministry.Value;
            data.LoanOwed = m_LoanOwed.Value;
            data.LoanDueDay = m_LoanDueDay.Value;
            data.LoanPaidOff = m_LoanPaidOff.Value;
            data.LoanTaken = m_LoanTaken.Value;
            data.LoanMissed = m_LoanMissed.Value;
            data.Upgrades = m_Upgrades.Value;
            data.StatueSpot = m_StatueSpot.Value;
            data.PermitUsedDay = m_PermitUsedDay.Value;
            data.PlanSteps = m_Plan.Value;
            data.DmitriTexted = m_DmitriTexted;
            data.SteroidStep = m_SteroidStep.Value;
        }

        public void ServerLoad(SaveData data)
        {
            if (!IsServer || data == null || m_Settings == null)
                return;
            var owed = data.LoanOwed;
            var due = data.LoanDueDay;
            ProgressRules.MigrateLoan(data.Version, GameClock.DayNumber(data.Time), m_Settings, ref owed, ref due);
            m_Reputation.Value = Math.Max(0, data.Reputation);
            ServerLoadJobs(data.Version, data.RankJobs);
            m_CrownPark.Value = ProgressRules.OpensCrownPark(Rank, data.CrownParkUnlocked);
            m_Harbour.Value = ProgressRules.OpensHarbour(Rank, data.HarbourUnlocked);
            m_Ministry.Value = ProgressRules.OpensMinistry(Rank, data.MinistryUnlocked);
            m_MapleHeights.Value = m_CrownPark.Value || m_Ministry.Value || ProgressRules.OpensMapleHeights(Rank, data.MapleHeightsUnlocked);
            m_ReputationAtDayStart = m_Reputation.Value;
            m_RankAtDayStart = Rank;
            m_LoanOwed.Value = Math.Max(0, owed);
            m_LoanDueDay.Value = due;
            // Saves from before 0.1.18 always had the loan.
            m_LoanTaken.Value = data.Version < 10 || data.LoanTaken || data.LoanPaidOff;
            m_LoanPaidOff.Value = data.LoanPaidOff || (data.Version >= 3 && m_LoanTaken.Value && owed <= 0);
            m_LoanMissed.Value = Math.Max(0, data.LoanMissed);
            m_PermitUsedDay.Value = data.Version >= 3 ? data.PermitUsedDay : -1;
            m_DmitriTexted = data.DmitriTexted;
            m_Plan.Value = (int)GuideRules.Migrate(data.Version, data.PlanSteps, data.Reputation, m_LoanPaidOff.Value) & ~(int)PlanStep.PayRon;
            m_Dust.Clear();
            ServerSetUpgrades(data.Upgrades);
            m_StatueSpot.Value = StatueSpots.Clean(data.StatueSpot, World.TownAreas.IsOpen);
            m_SteroidStep.Value = data.Version >= 20 ? (int)SteroidRules.Clean(data.SteroidStep) : 0;
            ServerCheckDmitri();
        }
    }
}
