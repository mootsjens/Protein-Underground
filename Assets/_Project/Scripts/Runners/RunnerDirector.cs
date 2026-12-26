using System;
using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Runners
{
    /// <summary>One hired runner. Synced in a NetworkList; the host is the only writer.</summary>
    public struct RunnerState : INetworkSerializable, IEquatable<RunnerState>
    {
        public int CustomerIndex;
        public RunnerStatus Status;
        /// <summary>The order they are on (0: none).</summary>
        public int OrderId;
        public int UnpaidDays;
        public double JailedUntil;
        public bool Auto;
        public int CarryProduct;
        public int CarryQty;
        /// <summary>For a dealer: the crew's money they hold until somebody collects it.</summary>
        public int CarryCash;
        /// <summary>Which bag a dealer carries (from 1); 0 for a runner.</summary>
        public byte Bag;
        /// <summary>The customers a dealer sells to, a bit per roster index.</summary>
        public long Clients;

        public bool IsDealer => Bag > 0;
        /// <summary>Whether the crew can walk up to them: not while an officer has hold of them.</summary>
        public bool CanBeMet => Status != RunnerStatus.Searched && Status != RunnerStatus.Jailed;

        public bool OnJob => OrderId > 0 || Status == RunnerStatus.ToFridge || Status == RunnerStatus.ToCustomer
                             || Status == RunnerStatus.Waiting || Status == RunnerStatus.Returning;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref CustomerIndex);
            serializer.SerializeValue(ref Status);
            serializer.SerializeValue(ref OrderId);
            serializer.SerializeValue(ref UnpaidDays);
            serializer.SerializeValue(ref JailedUntil);
            serializer.SerializeValue(ref Auto);
            serializer.SerializeValue(ref CarryProduct);
            serializer.SerializeValue(ref CarryQty);
            serializer.SerializeValue(ref CarryCash);
            serializer.SerializeValue(ref Bag);
            serializer.SerializeValue(ref Clients);
        }

        public bool Equals(RunnerState o) =>
            CustomerIndex == o.CustomerIndex && Status == o.Status && OrderId == o.OrderId && UnpaidDays == o.UnpaidDays
            && JailedUntil.Equals(o.JailedUntil) && Auto == o.Auto && CarryProduct == o.CarryProduct && CarryQty == o.CarryQty
            && CarryCash == o.CarryCash && Bag == o.Bag && Clients == o.Clients;

        public override bool Equals(object obj) => obj is RunnerState o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(CustomerIndex, Status, OrderId);
    }

    /// <summary>What an officer needs to know about a runner (host).</summary>
    public struct RunnerTarget
    {
        public int CustomerIndex;
        public ulong Key;
        public Vector3 Position;
        public float Multiplier;
        public bool Busy;
    }

    public enum RunnerAnswer : byte
    {
        Hired,
        HireRankTooLow,
        HireCrewFull,
        HireNoCash,
        HireInvalid,
        Sent,
        NoFreeRunner,
        AlreadyClaimed,
        OrderNotOn,
        TooFar,
        TinIn,
        TinOut,
        TinEmpty,
        NoCash,
        Fired,
        Bailed,
        NotJailed,
        CalledBack,
        NowDealing,
        DealersFull,
        ListFull,
        CantAssign,
        Collected,
        BagNotEmpty,
    }

    /// <summary>
    /// 0.1.9: hired runners. Loyal customers offer to deliver for the crew; the host walks them (their own customer NPC) from
    /// the garage fridge to the meeting spot and back to the cash drop, pays their wages from the garage wage tin each
    /// morning, and lets officers notice, chase and search them. Clients only send requests.
    /// </summary>
    public partial class RunnerDirector : NetworkBehaviour
    {
        const float k_ArriveDistance = 1.8f;
        const float k_TickSeconds = 1f;
        const float k_TinRange = 3.5f;
        const float k_DeskRange = 4f;

        [SerializeField] RunnerSettings m_Settings;
        [Tooltip("The garage fridge: runners take their stock from it.")]
        [SerializeField] InventoryContainer m_Fridge;
        [SerializeField] Transform m_CashDrop;
        [SerializeField] Transform m_CrewCorner;
        [SerializeField] Transform m_WageTin;
        [SerializeField] Transform m_JailCell;
        [SerializeField] Transform m_JailDesk;

        NetworkList<RunnerState> m_Runners;
        readonly NetworkVariable<int> m_Tin = new NetworkVariable<int>();
        readonly NetworkVariable<bool> m_PackedOnly = new NetworkVariable<bool>(true);
        readonly NetworkVariable<long> m_Offered = new NetworkVariable<long>();
        readonly NetworkVariable<int> m_Most = new NetworkVariable<int>();

        class Brain
        {
            public ItemStack[] Carried = Array.Empty<ItemStack>();
            public int Skim;
            public float DetourUntil;
            public Vector3 DetourTarget;
            public bool DetourTexted;
            public float NextDetourCheck;
            public int SkipOrderId;
            public RunnerStatus ResumeStatus;
            public float SearchEndsAt = -1f;
            public OfficerNpc SearchOfficer;
            public bool WarpedToCell;
            // Dealers.
            public float PauseUntil;
            public float NextOrderTry;
            public double NextStockText;
            public bool LowTexted;
            public bool CashTexted;
        }

        readonly Dictionary<int, Brain> m_Brains = new Dictionary<int, Brain>();
        float m_NextTick;
        int m_LinePick;

        public static RunnerDirector Instance { get; private set; }
        public static event Action Changed;
        /// <summary>Raised on the client that sent a request, with the host's answer and a name or amount.</summary>
        public static event Action<RunnerAnswer, string> Answered;

        public RunnerSettings Settings => m_Settings;
        public int Tin => m_Tin.Value;
        public bool PackedOnly => m_PackedOnly.Value;
        public int Count => m_Runners != null ? m_Runners.Count : 0;
        /// <summary>The most people the crew has ever had working for it: the story doesn't go back when somebody leaves.</summary>
        public int Most => m_Most.Value;
        public RunnerState Get(int i) => m_Runners[i];
        public Vector3 TinPosition => m_WageTin != null ? m_WageTin.position : Vector3.zero;

        public static bool IsEmployed(int customerIndex) => Instance != null && Instance.IndexOf(customerIndex) >= 0;

        public bool HasOffered(int customerIndex) => RunnerRules.HasBit(m_Offered.Value, customerIndex);

        public int IndexOf(int customerIndex)
        {
            if (m_Runners == null)
                return -1;
            for (var i = 0; i < m_Runners.Count; i++)
            {
                if (m_Runners[i].CustomerIndex == customerIndex)
                    return i;
            }
            return -1;
        }

        /// <summary>The runner on this order, or -1.</summary>
        public int RunnerOnOrder(int orderId)
        {
            if (m_Runners == null || orderId <= 0)
                return -1;
            for (var i = 0; i < m_Runners.Count; i++)
            {
                if (m_Runners[i].OrderId == orderId)
                    return i;
            }
            return -1;
        }

        public int FreeRunner()
        {
            for (var i = 0; i < Count; i++)
            {
                var r = m_Runners[i];
                if (r.Status == RunnerStatus.Idle && r.OrderId == 0 && !r.IsDealer)
                    return i;
            }
            return -1;
        }

        public int TomorrowsWages()
        {
            var total = 0;
            for (var i = 0; i < Count; i++)
                total += m_Runners[i].IsDealer ? 0 : Customer(m_Runners[i].CustomerIndex)?.RunnerWage ?? 0; // dealers live off their cut
            return total;
        }

        public int MaxRunners => RunnerRules.MaxRunners(ProgressDirector.Instance != null ? ProgressDirector.Instance.Rank : 0, m_Settings);

        public static CustomerDefinition Customer(int index) =>
            SalesDirector.Instance != null && SalesDirector.Instance.Roster != null ? SalesDirector.Instance.Roster.Get(index) : null;

        /// <summary>The customer's name without a description in brackets ("Officer Gary (off duty)" is "Officer Gary").</summary>
        public static string Name(int index)
        {
            var name = Customer(index)?.DisplayName;
            if (string.IsNullOrEmpty(name))
                return "Runner";
            var bracket = name.IndexOf(" (", StringComparison.Ordinal);
            return bracket > 0 ? name.Substring(0, bracket) : name;
        }

        void Awake()
        {
            Instance = this;
            m_Runners = new NetworkList<RunnerState>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Runners.OnListChanged += OnRunnersChanged;
            m_Tin.OnValueChanged += OnIntChanged;
            m_PackedOnly.OnValueChanged += OnBoolChanged;
            m_DealerOffered.OnValueChanged += OnLongChanged;
        }

        public override void OnNetworkDespawn()
        {
            m_Runners.OnListChanged -= OnRunnersChanged;
            m_Tin.OnValueChanged -= OnIntChanged;
            m_PackedOnly.OnValueChanged -= OnBoolChanged;
            m_DealerOffered.OnValueChanged -= OnLongChanged;
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnRunnersChanged(NetworkListEvent<RunnerState> e) => Changed?.Invoke();
        void OnIntChanged(int a, int b) => Changed?.Invoke();
        void OnLongChanged(long a, long b) => Changed?.Invoke();
        void OnBoolChanged(bool a, bool b) => Changed?.Invoke();

        // ================================================================ requests (clients)

        public void RequestHire(int customerIndex) => HireRpc(customerIndex);
        public void RequestFire(int customerIndex) => FireRpc(customerIndex);
        public void RequestSend(int orderId) => SendRpc(orderId);
        public void RequestCallBack(int customerIndex) => CallBackRpc(customerIndex);
        public void RequestAuto(int customerIndex, bool auto) => AutoRpc(customerIndex, auto);
        public void RequestPackedOnly(bool packedOnly) => PackedOnlyRpc(packedOnly);
        /// <summary>Positive: put that much crew cash in the tin. Zero or less: take it all out.</summary>
        public void RequestTin(int amount) => TinRpc(amount);
        public void RequestBail(int customerIndex) => BailRpc(customerIndex);

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(RunnerAnswer answer, string value, RpcParams rpcParams) => Answered?.Invoke(answer, value);

        void Answer(ulong client, RunnerAnswer answer, string value = "") =>
            AnswerRpc(answer, value ?? string.Empty, RpcTarget.Single(client, RpcTargetUse.Temp));

        [Rpc(SendTo.Server)]
        void HireRpc(int customerIndex, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var customer = Customer(customerIndex);
            var state = GameState.Instance;
            if (customer == null || state == null || m_Settings == null)
            {
                Answer(sender, RunnerAnswer.HireInvalid);
                return;
            }
            var rank = ProgressDirector.Instance != null ? ProgressDirector.Instance.Rank : 0;
            var result = RunnerRules.CanHire(customer, HasOffered(customerIndex), IndexOf(customerIndex) >= 0, RunnerCount, rank, state.Cash, m_Settings);
            switch (result)
            {
                case HireResult.Ok:
                    break;
                case HireResult.RankTooLow: Answer(sender, RunnerAnswer.HireRankTooLow); return;
                case HireResult.CrewFull: Answer(sender, RunnerAnswer.HireCrewFull, MaxRunners.ToString()); return;
                case HireResult.NotEnoughMoney: Answer(sender, RunnerAnswer.HireNoCash, customer.RunnerSigningFee.ToString()); return;
                default: Answer(sender, RunnerAnswer.HireInvalid); return;
            }
            if (customer.RunnerSigningFee > 0 && !state.TrySpend(customer.RunnerSigningFee))
            {
                Answer(sender, RunnerAnswer.HireNoCash, customer.RunnerSigningFee.ToString());
                return;
            }
            ServerHire(customerIndex);
            Answer(sender, RunnerAnswer.Hired, customer.DisplayName);
        }

        void ServerHire(int customerIndex)
        {
            m_Runners.Add(new RunnerState { CustomerIndex = customerIndex, Status = RunnerStatus.Idle, Auto = true, CarryProduct = -1 });
            m_Most.Value = Mathf.Max(m_Most.Value, Count);
            m_Brains[customerIndex] = new Brain();
            ServerDropFromLists(customerIndex);
            SalesDirector.Instance?.ServerCancelOpenOrders(customerIndex);
            ServerText(customerIndex, RunnerRules.Line(m_Settings.HiredLines, m_LinePick++));
        }

        [Rpc(SendTo.Server)]
        void FireRpc(int customerIndex, RpcParams rpcParams = default)
        {
            var i = IndexOf(customerIndex);
            if (i < 0)
                return;
            if (m_Runners[i].IsDealer)
            {
                // Their bag goes on to the next dealer, so it has to be emptied first. The cash comes back with them.
                if (Held(m_Runners[i], BrainOf(customerIndex)).Length > 0)
                {
                    Answer(rpcParams.Receive.SenderClientId, RunnerAnswer.BagNotEmpty, Name(customerIndex));
                    return;
                }
                GameState.Instance?.AddCash(m_Runners[i].CarryCash);
            }
            ServerFinishJob(i, true);
            ServerText(customerIndex, RunnerRules.Line(m_Settings.FiredLines, m_LinePick++));
            ServerRemove(i, m_Settings.FireLoyaltyLoss);
            Answer(rpcParams.Receive.SenderClientId, RunnerAnswer.Fired, Name(customerIndex));
        }

        void ServerRemove(int i, int loyaltyLoss)
        {
            var customerIndex = m_Runners[i].CustomerIndex;
            m_Runners.RemoveAt(i);
            m_Brains.Remove(customerIndex);
            var sales = SalesDirector.Instance;
            if (sales != null)
            {
                sales.ServerChangeLoyaltyBy(customerIndex, -loyaltyLoss);
                sales.ServerResumeOrders(customerIndex);
            }
            // They can offer again once they like you enough.
            m_Offered.Value = RunnerRules.WithoutBit(m_Offered.Value, customerIndex);
            m_DealerOffered.Value = RunnerRules.WithoutBit(m_DealerOffered.Value, customerIndex);
        }

        [Rpc(SendTo.Server)]
        void SendRpc(int orderId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var sales = SalesDirector.Instance;
            if (sales == null || !sales.TryGetOrder(orderId, out var order) || order.State != OrderState.Accepted)
            {
                Answer(sender, RunnerAnswer.OrderNotOn);
                return;
            }
            if (RunnerOnOrder(orderId) >= 0)
            {
                Answer(sender, RunnerAnswer.AlreadyClaimed, Name(m_Runners[RunnerOnOrder(orderId)].CustomerIndex));
                return;
            }
            var i = FreeRunner();
            if (i < 0)
            {
                Answer(sender, RunnerAnswer.NoFreeRunner);
                return;
            }
            ServerAssign(i, orderId);
            Answer(sender, RunnerAnswer.Sent, Name(m_Runners[i].CustomerIndex));
        }

        void ServerAssign(int i, int orderId)
        {
            var r = m_Runners[i];
            r.OrderId = orderId;
            r.Status = RunnerStatus.ToFridge;
            m_Runners[i] = r;
            var brain = BrainOf(r.CustomerIndex);
            brain.DetourTexted = false;
        }

        [Rpc(SendTo.Server)]
        void CallBackRpc(int customerIndex, RpcParams rpcParams = default)
        {
            var i = IndexOf(customerIndex);
            if (i < 0 || !m_Runners[i].OnJob || m_Runners[i].IsDealer)
                return;
            var r = m_Runners[i];
            BrainOf(customerIndex).SkipOrderId = r.OrderId;
            r.OrderId = 0;
            r.Status = RunnerStatus.Returning;
            m_Runners[i] = r;
            Answer(rpcParams.Receive.SenderClientId, RunnerAnswer.CalledBack, Name(customerIndex));
        }

        [Rpc(SendTo.Server)]
        void AutoRpc(int customerIndex, bool auto)
        {
            var i = IndexOf(customerIndex);
            if (i < 0)
                return;
            var r = m_Runners[i];
            r.Auto = auto;
            m_Runners[i] = r;
        }

        [Rpc(SendTo.Server)]
        void PackedOnlyRpc(bool packedOnly) => m_PackedOnly.Value = packedOnly;

        [Rpc(SendTo.Server)]
        void TinRpc(int amount, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var state = GameState.Instance;
            if (state == null || m_WageTin == null || !InRange(sender, m_WageTin.position, k_TinRange))
            {
                Answer(sender, RunnerAnswer.TooFar);
                return;
            }
            if (amount > 0)
            {
                if (!state.TrySpend(amount))
                {
                    Answer(sender, RunnerAnswer.NoCash);
                    return;
                }
                m_Tin.Value += amount;
                Answer(sender, RunnerAnswer.TinIn, amount.ToString());
                return;
            }
            if (m_Tin.Value <= 0)
            {
                Answer(sender, RunnerAnswer.TinEmpty);
                return;
            }
            var all = m_Tin.Value;
            m_Tin.Value = 0;
            state.AddCash(all);
            Answer(sender, RunnerAnswer.TinOut, all.ToString());
        }

        [Rpc(SendTo.Server)]
        void BailRpc(int customerIndex, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var i = IndexOf(customerIndex);
            var state = GameState.Instance;
            if (i < 0 || state == null || m_Runners[i].Status != RunnerStatus.Jailed)
            {
                Answer(sender, RunnerAnswer.NotJailed);
                return;
            }
            if (m_JailDesk != null && !InRange(sender, m_JailDesk.position, k_DeskRange))
            {
                Answer(sender, RunnerAnswer.TooFar);
                return;
            }
            if (!state.TryPayOfficial(m_Settings.Bail))
            {
                Answer(sender, RunnerAnswer.NoCash);
                return;
            }
            ServerRelease(i, true);
            Answer(sender, RunnerAnswer.Bailed, Name(customerIndex));
        }

        bool InRange(ulong client, Vector3 point, float range) =>
            NetworkManager.ConnectedClients.TryGetValue(client, out var c) && c.PlayerObject != null
            && Vector3.Distance(c.PlayerObject.transform.position, point) <= range;

        // ================================================================ texts

        [Rpc(SendTo.Everyone)]
        void TextRpc(int customerIndex, string text, double time, bool dealer) =>
            UI.PhoneController.PushLocalText($"{Name(customerIndex)} ({(dealer ? "dealer" : "runner")})", text, time);

        void ServerText(int customerIndex, string text)
        {
            if (!string.IsNullOrEmpty(text))
                TextRpc(customerIndex, text, GameState.Instance != null ? GameState.Instance.Now : 0, IsDealer(customerIndex));
        }

        string Line(string[] lines, int customerIndex, in Order order = default, int cash = 0, string officer = "")
        {
            var state = GameState.Instance;
            var sales = SalesDirector.Instance;
            var product = order.Id > 0 && state != null ? state.Catalog.Get(order.ProductIndex) : null;
            return RunnerRules.Line(lines, m_LinePick++, Name(customerIndex),
                order.Id > 0 ? Name(order.CustomerIndex) : string.Empty,
                product != null ? product.FormatAmount(order.Quantity) : "the goods",
                order.Id > 0 && sales != null ? sales.SpotName(order) : string.Empty, cash, m_Settings.Bail, officer);
        }

        // ================================================================ host: offers, searches, auto jobs

        void Update()
        {
            if (IsSpawned)
                FollowDealers();
            if (!IsServer || !IsSpawned || m_Settings == null || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            ServerCheckOffers();
            ServerResolveSearches();
        }

        void ServerCheckOffers()
        {
            var sales = SalesDirector.Instance;
            var progress = ProgressDirector.Instance;
            if (sales == null || progress == null || !progress.IsSpawned)
                return;
            ServerCheckDealerOffers(sales, progress.Rank);
            for (var c = 0; c < sales.CustomerCount; c++)
            {
                var customer = sales.Roster.Get(c);
                var known = sales.GetCustomerState(c);
                if (!RunnerRules.ShouldOffer(customer, known.Known, known.Loyalty, progress.Rank, HasOffered(c), IndexOf(c) >= 0, m_Settings))
                    continue;
                m_Offered.Value = RunnerRules.WithBit(m_Offered.Value, c);
                sales.ServerAddRunnerMessage(c, MessageKind.RunnerOffer, customer.RunnerSigningFee);
            }
        }

        Brain BrainOf(int customerIndex)
        {
            if (!m_Brains.TryGetValue(customerIndex, out var brain))
                m_Brains[customerIndex] = brain = new Brain();
            return brain;
        }

        void SetState(int i, Func<RunnerState, RunnerState> change)
        {
            var before = m_Runners[i];
            var after = change(before);
            if (!before.Equals(after))
                m_Runners[i] = after;
        }

        void SetCarry(int i, Brain brain, int cash)
        {
            var product = -1;
            var qty = 0;
            foreach (var stack in Held(m_Runners[i], brain))
            {
                if (stack.IsEmpty)
                    continue;
                product = stack.ProductIndex;
                qty += stack.Quantity;
            }
            SetState(i, r =>
            {
                r.CarryProduct = product;
                r.CarryQty = qty;
                r.CarryCash = cash;
                return r;
            });
        }

        /// <summary>
        /// Host: drives a customer NPC who works for the crew. Called by <see cref="CustomerNpc"/> every think; returns false
        /// when that customer is not a runner (and acts as a customer).
        /// </summary>
        public static bool ServerDrive(CustomerNpc npc, NavMeshAgent agent)
        {
            var director = Instance;
            if (director == null || !director.IsServer || !director.IsSpawned || director.m_Settings == null)
                return false;
            var i = director.IndexOf(npc.CustomerIndex);
            if (i < 0)
                return false;
            director.ServerThink(i, npc, agent);
            return true;
        }

        void ServerThink(int i, CustomerNpc npc, NavMeshAgent agent)
        {
            var state = GameState.Instance;
            var sales = SalesDirector.Instance;
            if (state == null || sales == null)
                return;
            var r = m_Runners[i];
            var customer = Customer(r.CustomerIndex);
            var brain = BrainOf(r.CustomerIndex);
            var now = state.Now;
            var position = npc.transform.position;
            agent.speed = RunnerRules.WalkSpeed(customer != null ? customer.RunnerSpeed : 0.5f, m_Settings,
                Progress.ProgressDirector.Factor(Progress.UpgradeEffect.CargoBikes));
            if (r.Status != RunnerStatus.Jailed)
                brain.WarpedToCell = false;
            if (agent.isStopped && r.Status != RunnerStatus.Searched)
                agent.isStopped = false;

            if (r.IsDealer && r.Status is RunnerStatus.Idle or RunnerStatus.ToCustomer or RunnerStatus.Waiting)
            {
                ServerDealerThink(i, r, brain, customer, agent, position, now);
                return;
            }
            sales.TryGetOrder(r.OrderId, out var order);
            var orderOn = r.OrderId > 0 && order.State == OrderState.Accepted;

            switch (r.Status)
            {
                case RunnerStatus.Jailed:
                    if (!brain.WarpedToCell && m_JailCell != null && NavMesh.SamplePosition(m_JailCell.position, out var cell, 3f, NavMesh.AllAreas))
                    {
                        agent.Warp(cell.position);
                        brain.WarpedToCell = true;
                    }
                    if (now >= r.JailedUntil)
                        ServerRelease(i, false);
                    return;

                case RunnerStatus.Searched:
                    if (agent.hasPath)
                        agent.ResetPath();
                    agent.isStopped = true;
                    return;

                case RunnerStatus.OffDuty:
                    GoTo(agent, customer != null ? sales.HangoutOf(r.CustomerIndex) : position);
                    return;

                case RunnerStatus.Idle:
                    if (r.OrderId > 0)
                    {
                        SetState(i, s => { s.Status = RunnerStatus.ToFridge; return s; });
                        return;
                    }
                    if (r.Auto && TryAutoJob(i, now))
                        return;
                    if (m_CrewCorner != null)
                        GoTo(agent, m_CrewCorner.position + CornerOffset(i));
                    return;

                case RunnerStatus.ToFridge:
                    if (!orderOn)
                    {
                        SetState(i, s => { s.OrderId = 0; s.Status = RunnerStatus.Idle; return s; });
                        return;
                    }
                    if (m_Fridge == null || !WalkTo(agent, position, m_Fridge.transform.position, k_ArriveDistance + 0.6f))
                        return;
                    var fridge = m_Fridge.Snapshot();
                    if (!RunnerRules.TryTakeForOrder(fridge, order, sales != null ? sales.PeptideIndex : -1, now, m_PackedOnly.Value,
                            m_Fridge.SpoilRate, out var carried))
                    {
                        ServerText(r.CustomerIndex, Line(m_Settings.NoStockLines, r.CustomerIndex, order));
                        brain.SkipOrderId = order.Id;
                        SetState(i, s => { s.OrderId = 0; s.Status = RunnerStatus.Idle; return s; });
                        return;
                    }
                    m_Fridge.ServerApply(fridge);
                    brain.Carried = carried;
                    brain.Skim = 0;
                    SetCarry(i, brain, 0);
                    SetState(i, s => { s.Status = RunnerStatus.ToCustomer; return s; });
                    ServerText(r.CustomerIndex, Line(m_Settings.PickupLines, r.CustomerIndex, order));
                    return;

                case RunnerStatus.ToCustomer:
                case RunnerStatus.Waiting:
                    if (!orderOn)
                    {
                        if (order.Id > 0 && order.State != OrderState.Completed)
                            ServerText(r.CustomerIndex, Line(m_Settings.CancelledLines, r.CustomerIndex, order));
                        SetState(i, s => { s.OrderId = 0; s.Status = RunnerStatus.Returning; return s; });
                        return;
                    }
                    var spot = sales.SpotPosition(order);
                    if (r.Status == RunnerStatus.ToCustomer)
                    {
                        if (Detour(i, brain, agent, position, customer))
                            return;
                        if (WalkTo(agent, position, spot, Mathf.Max(1f, sales.Settings.MeetingRadius * 0.6f)))
                            SetState(i, s => { s.Status = RunnerStatus.Waiting; return s; });
                        return;
                    }
                    if (agent.hasPath)
                        agent.ResetPath();
                    if (now < order.WindowStart)
                        return;
                    var result = sales.ServerRunnerDeal(order.Id, brain.Carried, position, RunnerRules.SuspicionKey(r.CustomerIndex), out var payment);
                    if (result == DealResult.Ok)
                    {
                        brain.Carried = Compact(brain.Carried);
                        sales.ServerChangeLoyaltyBy(r.CustomerIndex, m_Settings.TrustPerDelivery); // working for you builds trust too
                        sales.ServerStaffMeal(r.CustomerIndex, order.ProductIndex);
                        brain.Skim = RunnerRules.Skim(payment, customer != null ? customer.RunnerHonesty : 1f, UnityEngine.Random.value,
                            UnityEngine.Random.value, m_Settings);
                        SetCarry(i, brain, payment);
                        brain.DetourTexted = false;
                        ServerText(r.CustomerIndex, Line(m_Settings.HandoverLines, r.CustomerIndex, order, payment));
                        SetState(i, s => { s.OrderId = 0; s.Status = RunnerStatus.Returning; return s; });
                    }
                    else if (result == DealResult.MissingStock || result == DealResult.SpoiledStock || result == DealResult.TooLate
                             || result == DealResult.NotAccepted || result == DealResult.NoSuchOrder)
                    {
                        ServerText(r.CustomerIndex, Line(m_Settings.CancelledLines, r.CustomerIndex, order));
                        SetState(i, s => { s.OrderId = 0; s.Status = RunnerStatus.Returning; return s; });
                    }
                    else if (result == DealResult.WrongPlace)
                    {
                        SetState(i, s => { s.Status = RunnerStatus.ToCustomer; return s; });
                    }
                    return; // too early or the customer is not there yet: wait

                case RunnerStatus.Returning:
                    if (m_CashDrop == null)
                        return;
                    if (Detour(i, brain, agent, position, customer))
                        return;
                    if (!WalkTo(agent, position, m_CashDrop.position, k_ArriveDistance))
                        return;
                    ServerDropOff(i, brain, true);
                    SetState(i, s => { s.Status = RunnerStatus.Idle; return s; });
                    return;
            }
        }

        static Vector3 CornerOffset(int i) => new Vector3((i % 3) * 0.9f, 0f, (i / 3) * 0.9f);

        bool TryAutoJob(int i, double now)
        {
            var sales = SalesDirector.Instance;
            var brain = BrainOf(m_Runners[i].CustomerIndex);
            var days = DayDirector.Instance;
            if (days != null && days.IsCurfewNow)
                return false;
            for (var o = 0; o < sales.OrderCount; o++)
            {
                var order = sales.GetOrderAt(o);
                if (order.Id == brain.SkipOrderId || !RunnerRules.AutoTakes(order, now, RunnerOnOrder(order.Id) >= 0, m_Settings))
                    continue;
                // Only jobs the fridge can cover, so an empty fridge does not send them back and forth.
                if (m_Fridge == null || !RunnerRules.TryTakeForOrder(m_Fridge.Snapshot(), order, sales.PeptideIndex, now,
                        m_PackedOnly.Value, m_Fridge.SpoilRate, out _))
                    continue;
                ServerAssign(i, order.Id);
                return true;
            }
            return false;
        }

        static ItemStack[] Compact(ItemStack[] stacks)
        {
            var list = new List<ItemStack>();
            foreach (var s in stacks)
            {
                if (!s.IsEmpty)
                    list.Add(s);
            }
            return list.ToArray();
        }

        /// <summary>Puts the runner's cash in the drop (minus what they skimmed) and any goods back in the fridge.</summary>
        void ServerDropOff(int i, Brain brain, bool text)
        {
            var r = m_Runners[i];
            var state = GameState.Instance;
            if (state == null)
                return;
            var cash = Mathf.Max(0, r.CarryCash - brain.Skim);
            if (cash > 0)
                state.AddCash(cash);
            if (brain.Carried.Length > 0 && m_Fridge != null)
            {
                var fridge = m_Fridge.Snapshot();
                RunnerRules.ReturnToFridge(fridge, brain.Carried, state.Now, m_Fridge.SpoilRate, state.Catalog);
                m_Fridge.ServerApply(fridge);
            }
            if (text && r.CarryCash > 0)
                ServerText(r.CustomerIndex, Line(brain.Skim > 0 ? m_Settings.SkimmedDoneLines : m_Settings.DoneLines, r.CustomerIndex, default, cash));
            brain.Carried = Array.Empty<ItemStack>();
            brain.Skim = 0;
            SetCarry(i, brain, 0);
        }

        /// <summary>Stops whatever job they are on: goods back in the fridge, cash in the drop (end of day, fired).</summary>
        void ServerFinishJob(int i, bool text)
        {
            var brain = BrainOf(m_Runners[i].CustomerIndex);
            if (m_Runners[i].IsDealer) // keeps the bag and the cash
                SalesDirector.Instance?.ServerCancelOrder(m_Runners[i].OrderId);
            else
                ServerDropOff(i, brain, text);
            SetState(i, s =>
            {
                s.OrderId = 0;
                if (s.Status != RunnerStatus.Jailed && s.Status != RunnerStatus.OffDuty)
                    s.Status = RunnerStatus.Idle;
                return s;
            });
        }

        bool Detour(int i, Brain brain, NavMeshAgent agent, Vector3 position, CustomerDefinition customer)
        {
            if (Time.time < brain.DetourUntil)
            {
                GoTo(agent, brain.DetourTarget);
                return true;
            }
            var r = m_Runners[i];
            if (Time.time < brain.NextDetourCheck || (r.CarryQty <= 0 && r.CarryCash <= 0))
                return false;
            brain.NextDetourCheck = Time.time + 2f;
            OfficerNpc near = null;
            var best = m_Settings.DetourRadius;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || !officer.IsOnDuty || officer.Mode == OfficerMode.Post)
                    continue;
                var d = Vector3.Distance(officer.transform.position, position);
                if (d < best)
                {
                    best = d;
                    near = officer;
                }
            }
            if (near == null || UnityEngine.Random.value >= RunnerRules.DetourChance(customer != null ? customer.RunnerStealth : 0.5f))
                return false;
            var away = position - near.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = Vector3.forward;
            var target = position + away.normalized * 9f + Vector3.Cross(away.normalized, Vector3.up) * 4f;
            if (!NavMesh.SamplePosition(target, out var hit, 5f, NavMesh.AllAreas))
                return false;
            brain.DetourTarget = hit.position;
            brain.DetourUntil = Time.time + m_Settings.DetourSeconds;
            brain.NextDetourCheck = brain.DetourUntil + 4f;
            if (!brain.DetourTexted)
            {
                brain.DetourTexted = true;
                ServerText(r.CustomerIndex, Line(m_Settings.DetourLines, r.CustomerIndex, default, 0, near.DisplayName));
            }
            GoTo(agent, brain.DetourTarget);
            return true;
        }

        static bool WalkTo(NavMeshAgent agent, Vector3 position, Vector3 target, float arrive)
        {
            if (Flat(position, target) <= arrive)
            {
                if (agent.hasPath)
                    agent.ResetPath();
                return true;
            }
            GoTo(agent, target);
            return false;
        }

        static void GoTo(NavMeshAgent agent, Vector3 target)
        {
            if (!agent.isOnNavMesh || !NavMesh.SamplePosition(target, out var hit, 3f, NavMesh.AllAreas))
                return;
            if (!agent.hasPath || Flat(agent.destination, hit.position) > 0.5f)
                agent.SetDestination(hit.position);
        }

        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // ================================================================ host: officers

        /// <summary>Host: every runner an officer could be suspicious of.</summary>
        public void ServerTargets(List<RunnerTarget> into)
        {
            into.Clear();
            if (!IsServer || m_Settings == null)
                return;
            var contraband = HeatDirector.ContrabandMask();
            var days = DayDirector.Instance;
            for (var i = 0; i < Count; i++)
            {
                var r = m_Runners[i];
                var npc = CustomerNpc.Find(r.CustomerIndex);
                var customer = Customer(r.CustomerIndex);
                if (npc == null || customer == null)
                    continue;
                var brain = BrainOf(r.CustomerIndex);
                var carry = RunnerRules.Carry(Held(r, brain), r.CarryCash, contraband);
                var position = npc.transform.position;
                into.Add(new RunnerTarget
                {
                    CustomerIndex = r.CustomerIndex,
                    Key = RunnerRules.SuspicionKey(r.CustomerIndex),
                    Position = position,
                    Multiplier = RunnerRules.NoticeMultiplier(carry, customer.RunnerStealth, customer.RunnerNoticeMultiplier, m_Settings),
                    Busy = r.Status == RunnerStatus.Searched || r.Status == RunnerStatus.Jailed || r.Status == RunnerStatus.OffDuty
                           || (days != null && days.IsSafe(position)),
                });
            }
        }

        /// <summary>Host: where a runner an officer is chasing is, and whether they can still be stopped.</summary>
        public bool ServerTryGetTarget(int customerIndex, out Vector3 position, out bool busy)
        {
            position = default;
            busy = true;
            var i = IndexOf(customerIndex);
            var npc = CustomerNpc.Find(customerIndex);
            if (i < 0 || npc == null)
                return false;
            position = npc.transform.position;
            var status = m_Runners[i].Status;
            busy = status == RunnerStatus.Searched || status == RunnerStatus.Jailed || status == RunnerStatus.OffDuty;
            return true;
        }

        /// <summary>Host: an officer caught up with a runner. They stop; the search ends a few seconds later.</summary>
        public bool ServerStartRunnerSearch(int customerIndex, OfficerNpc officer)
        {
            var i = IndexOf(customerIndex);
            var npc = CustomerNpc.Find(customerIndex);
            var heat = HeatDirector.Instance;
            if (!IsServer || i < 0 || npc == null || officer == null || heat == null)
                return false;
            var r = m_Runners[i];
            if (r.Status == RunnerStatus.Searched || r.Status == RunnerStatus.Jailed || r.Status == RunnerStatus.OffDuty)
                return false;
            var brain = BrainOf(customerIndex);
            brain.ResumeStatus = r.Status;
            brain.SearchOfficer = officer;
            brain.SearchEndsAt = Time.time + heat.Settings.SearchSeconds;
            brain.DetourUntil = 0f;
            SetState(i, s => { s.Status = RunnerStatus.Searched; return s; });
            officer.ServerBeginRunnerSearch(customerIndex, npc.transform.position);
            return true;
        }

        void ServerResolveSearches()
        {
            var heat = HeatDirector.Instance;
            var state = GameState.Instance;
            for (var i = Count - 1; i >= 0; i--)
            {
                var r = m_Runners[i];
                if (r.Status != RunnerStatus.Searched)
                    continue;
                var brain = BrainOf(r.CustomerIndex);
                if (brain.SearchEndsAt < 0f || Time.time < brain.SearchEndsAt || heat == null || state == null)
                    continue;
                ServerFinishSearch(i, brain, heat, state);
            }
        }

        void ServerFinishSearch(int i, Brain brain, HeatDirector heat, GameState state)
        {
            var r = m_Runners[i];
            var customer = Customer(r.CustomerIndex);
            var officer = brain.SearchOfficer;
            var officerName = officer != null ? officer.DisplayName : "An officer";
            var carried = (ItemStack[])Held(r, brain).Clone();
            var result = RunnerRules.Search(carried, r.CarryCash, customer != null ? customer.RunnerStealth : 0f, HeatDirector.ProtectionsNow(),
                () => UnityEngine.Random.value, HeatDirector.ContrabandMask(), heat.Settings, m_Settings, Powder.BlendDirector.SearchFactors);
            brain.SearchEndsAt = -1f;
            brain.SearchOfficer = null;
            var caught = result == RunnerSearchResult.Caught;
            if (officer != null)
                officer.ServerEndSearch(caught);

            switch (result)
            {
                case RunnerSearchResult.TalkedOut:
                case RunnerSearchResult.Clean:
                    if (result == RunnerSearchResult.TalkedOut)
                        ServerText(r.CustomerIndex, Line(m_Settings.TalkedOutLines, r.CustomerIndex, default, 0, officerName));
                    SetState(i, s => { s.Status = brain.ResumeStatus; return s; });
                    break;
                case RunnerSearchResult.CashTaken:
                    brain.Skim = 0;
                    SetCarry(i, brain, 0);
                    ServerText(r.CustomerIndex, Line(m_Settings.CashTakenLines, r.CustomerIndex, default, 0, officerName));
                    SetState(i, s => { s.Status = brain.ResumeStatus; return s; });
                    break;
                case RunnerSearchResult.Caught:
                    Heist.HeistDirector.ServerRecordSeized(Held(r, brain), carried);
                    ServerClearHeld(r, brain);
                    if (r.IsDealer)
                        SalesDirector.Instance?.ServerCancelOrder(r.OrderId);
                    brain.Skim = 0;
                    SetCarry(i, brain, 0);
                    heat.ServerAddDistrictHeat(RunnerRules.CaughtHeat(customer != null ? customer.RunnerCaughtHeatMultiplier : 1f, m_Settings));
                    ServerText(r.CustomerIndex, Line(m_Settings.CaughtLines, r.CustomerIndex, default, 0, officerName));
                    var until = RunnerRules.JailUntil(state.Now, m_Settings);
                    SetState(i, s =>
                    {
                        s.Status = RunnerStatus.Jailed;
                        s.OrderId = 0;
                        s.JailedUntil = until;
                        return s;
                    });
                    break;
            }
        }

        void ServerRelease(int i, bool bailed)
        {
            var r = m_Runners[i];
            var npc = CustomerNpc.Find(r.CustomerIndex);
            if (npc != null && m_JailDesk != null && npc.TryGetComponent<NavMeshAgent>(out var agent) && agent.isOnNavMesh
                && NavMesh.SamplePosition(m_JailDesk.position, out var hit, 4f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            BrainOf(r.CustomerIndex).WarpedToCell = false;
            SetState(i, s => { s.Status = RunnerStatus.Idle; s.JailedUntil = 0; return s; });
            if (bailed)
                ServerText(r.CustomerIndex, RunnerRules.Line(m_Settings.BailedLines, m_LinePick++));
        }

        // ================================================================ host: days

        /// <summary>Host: the day is ending. Runners drop what they carry (cash counts today) and head home.</summary>
        public void ServerOnDayEnding()
        {
            if (!IsServer)
                return;
            for (var i = 0; i < Count; i++)
                ServerFinishJob(i, false);
        }

        /// <summary>Host: the next morning. Wages from the tin; unpaid runners stay home, and quit after too many days.</summary>
        public void ServerOnNewDay()
        {
            if (!IsServer || m_Settings == null || GameState.Instance == null)
                return;
            var now = GameState.Instance.Now;
            var tin = m_Tin.Value;
            for (var i = Count - 1; i >= 0; i--)
            {
                var r = m_Runners[i];
                if (r.Status == RunnerStatus.Jailed)
                {
                    if (now >= r.JailedUntil)
                        ServerRelease(i, false);
                    else
                        continue; // no wage in a cell, no strike either
                }
                var wage = r.IsDealer ? 0 : Customer(r.CustomerIndex)?.RunnerWage ?? 0;
                var outcome = r.IsDealer ? new WageOutcome { Paid = true } : RunnerRules.PayWage(ref tin, wage, r.UnpaidDays, m_Settings);
                if (outcome.Quits)
                {
                    ServerText(r.CustomerIndex, RunnerRules.Line(m_Settings.QuitLines, m_LinePick++));
                    ServerRemove(i, m_Settings.QuitLoyaltyLoss);
                    continue;
                }
                if (!outcome.Paid)
                    ServerText(r.CustomerIndex, RunnerRules.Line(m_Settings.UnpaidLines, m_LinePick++));
                SetState(i, s =>
                {
                    s.UnpaidDays = outcome.UnpaidDays;
                    s.Status = outcome.Paid ? RunnerStatus.Idle : RunnerStatus.OffDuty;
                    s.OrderId = 0;
                    return s;
                });
                // They start the day at the garage (or at home when not working).
                var npc = CustomerNpc.Find(r.CustomerIndex);
                var start = outcome.Paid && m_CrewCorner != null ? m_CrewCorner.position + CornerOffset(i) : npc != null ? npc.Hangout : (Vector3?)null;
                if (npc != null && start.HasValue && npc.TryGetComponent<NavMeshAgent>(out var agent) && agent.isOnNavMesh
                    && NavMesh.SamplePosition(start.Value, out var hit, 3f, NavMesh.AllAreas))
                    agent.Warp(hit.position);
            }
            m_Tin.Value = tin;
        }

        // ================================================================ saves (host)

        public void ServerCapture(SaveData data)
        {
            data.WageTin = m_Tin.Value;
            data.RunnersPackedOnly = m_PackedOnly.Value;
            data.RunnerOffers = m_Offered.Value;
            data.MostRunners = m_Most.Value;
            data.DealerOffers = m_DealerOffered.Value;
            data.Runners.Clear();
            for (var i = 0; i < Count; i++)
            {
                var r = m_Runners[i];
                data.Runners.Add(new RunnerSave
                {
                    Customer = r.CustomerIndex,
                    UnpaidDays = r.UnpaidDays,
                    Auto = r.Auto,
                    JailedUntil = r.Status == RunnerStatus.Jailed ? r.JailedUntil : 0,
                    OffDuty = r.Status == RunnerStatus.OffDuty,
                    Dealer = r.IsDealer,
                    Clients = r.Clients,
                    Cash = r.IsDealer ? r.CarryCash : 0,
                    Stock = BagOf(r) != null ? SaveRules.FromSlots(BagOf(r).Snapshot()) : new List<StackSave>(),
                });
            }
        }

        /// <summary>
        /// Host, mid-day save (autosave): a runner's job does not survive a reload, so what they carry is saved as if they had
        /// dropped it off: goods in the saved fridge, cash (less any skim) in the saved cash. Nothing changes in the game.
        /// </summary>
        public void ServerCaptureCarried(SaveData data)
        {
            var state = GameState.Instance;
            if (!IsServer || state == null || data == null)
                return;
            ItemStack[] fridge = null;
            for (var i = 0; i < Count; i++)
            {
                var r = m_Runners[i];
                if (r.IsDealer || !m_Brains.TryGetValue(r.CustomerIndex, out var brain) || brain == null)
                    continue; // a dealer's bag and cash are saved with the dealer
                data.Cash += Mathf.Max(0, r.CarryCash - brain.Skim);
                if (brain.Carried.Length == 0 || m_Fridge == null)
                    continue;
                fridge ??= SaveRules.ToSlots(data.Fridge, m_Fridge.Capacity);
                RunnerRules.ReturnToFridge(fridge, brain.Carried, state.Now, m_Fridge.SpoilRate, state.Catalog);
            }
            if (fridge != null)
                data.Fridge = SaveRules.FromSlots(fridge);
        }

        public void ServerLoad(SaveData data)
        {
            if (!IsServer)
                return;
            var packedOnly = data.RunnersPackedOnly;
            var tin = data.WageTin;
            RunnerRules.Migrate(data.Version, ref packedOnly, ref tin);
            m_PackedOnly.Value = packedOnly;
            m_Tin.Value = Mathf.Max(0, tin);
            m_Offered.Value = data.Version >= 4 ? data.RunnerOffers : 0;
            m_Runners.Clear();
            m_Brains.Clear();
            m_Most.Value = Mathf.Max(0, data.MostRunners);
            ServerLoadDealers(data);
            if (data.Version < 4 || data.Runners == null)
                return;
            foreach (var saved in data.Runners)
            {
                if (Customer(saved.Customer) == null || IndexOf(saved.Customer) >= 0)
                    continue;
                var loaded = new RunnerState
                {
                    CustomerIndex = saved.Customer,
                    UnpaidDays = saved.UnpaidDays,
                    Auto = saved.Auto,
                    JailedUntil = saved.JailedUntil,
                    Status = saved.JailedUntil > 0 ? RunnerStatus.Jailed : saved.OffDuty ? RunnerStatus.OffDuty : RunnerStatus.Idle,
                    CarryProduct = -1,
                };
                ServerLoadDealer(ref loaded, saved);
                m_Runners.Add(loaded);
            }
            m_Most.Value = Mathf.Max(m_Most.Value, Count); // saves before version 43
            ServerCheckLists();
        }

        // ================================================================ debug (host)

        /// <summary>Host only (testing): makes a customer offer now and hires them, ignoring loyalty, rank and fee.</summary>
        public bool ServerDebugHire(int customerIndex)
        {
            if (!IsServer || Customer(customerIndex) == null || IndexOf(customerIndex) >= 0)
                return false;
            m_Offered.Value = RunnerRules.WithBit(m_Offered.Value, customerIndex);
            ServerHire(customerIndex);
            return true;
        }

        public void ServerDebugSetTin(int amount)
        {
            if (IsServer)
                m_Tin.Value = Mathf.Max(0, amount);
        }
    }
}
