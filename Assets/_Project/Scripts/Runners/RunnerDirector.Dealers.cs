using System;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Runners
{
    /// <summary>
    /// Dealers: a customer who trusts the crew enough sells for it. They carry their own bag, which the crew fills in person, meet
    /// the customers the crew picked (up to eight), keep a cut and hold the rest of the cash until somebody collects it.
    /// They walk, get searched and go to jail exactly like runners do.
    /// </summary>
    public partial class RunnerDirector
    {
        const float k_DealerRange = 4.5f;

        [Tooltip("One bag per dealer. Each follows the dealer who carries it.")]
        [SerializeField] InventoryContainer[] m_Bags = Array.Empty<InventoryContainer>();

        readonly NetworkVariable<long> m_DealerOffered = new NetworkVariable<long>();

        public int MaxDealers => m_Settings == null ? 0 : Mathf.Min(m_Settings.MaxDealers, m_Bags.Length);
        public int Dealers => CountOf(true);
        /// <summary>The crew without its dealers: only these count towards the most runners you can hire.</summary>
        public int RunnerCount => CountOf(false);
        public bool HasOfferedToDeal(int customerIndex) => RunnerRules.HasBit(m_DealerOffered.Value, customerIndex);

        int CountOf(bool dealers)
        {
            var count = 0;
            for (var i = 0; i < Count; i++)
                if (m_Runners[i].IsDealer == dealers) count++;
            return count;
        }

        public static bool IsDealer(int customerIndex) =>
            Instance != null && Instance.IndexOf(customerIndex) is >= 0 and var i && Instance.m_Runners[i].IsDealer;

        /// <summary>A sale the dealer arranged: not something the crew has to answer, deliver or be reminded of.</summary>
        public static bool IsDealerOrder(int orderId) =>
            Instance != null && Instance.RunnerOnOrder(orderId) is >= 0 and var i && Instance.m_Runners[i].IsDealer;

        /// <summary>The dealer this customer is on the list of, or -1 (their roster index).</summary>
        public int DealerOf(int customerIndex)
        {
            for (var i = 0; i < Count; i++)
                if (m_Runners[i].IsDealer && RunnerRules.HasBit(m_Runners[i].Clients, customerIndex))
                    return m_Runners[i].CustomerIndex;
            return -1;
        }

        /// <summary>Whether a dealer looks after this customer now. While the dealer is in jail they text the crew again.</summary>
        public static bool BuysFromDealer(int customerIndex)
        {
            var dealer = Instance != null ? Instance.DealerOf(customerIndex) : -1;
            return dealer >= 0 && Instance.m_Runners[Instance.IndexOf(dealer)].Status != RunnerStatus.Jailed;
        }

        public InventoryContainer BagOf(in RunnerState r) => r.IsDealer && r.Bag <= m_Bags.Length ? m_Bags[r.Bag - 1] : null;

        /// <summary>What they have on them: a dealer's whole bag, or the goods for a runner's one order.</summary>
        ItemStack[] Held(in RunnerState r, Brain brain)
        {
            var bag = BagOf(r);
            return bag != null ? Compact(bag.Snapshot()) : brain.Carried;
        }

        void ServerClearHeld(in RunnerState r, Brain brain)
        {
            brain.Carried = Array.Empty<ItemStack>();
            var bag = BagOf(r);
            if (bag != null)
                bag.ServerApply(InventoryRules.CreateEmpty(bag.Capacity));
        }

        /// <summary>Everywhere: the bags go where their dealers go, so the usual "are you close enough" checks work.</summary>
        void FollowDealers()
        {
            for (var i = 0; i < Count; i++)
            {
                var bag = BagOf(m_Runners[i]);
                var npc = bag != null ? CustomerNpc.Find(m_Runners[i].CustomerIndex) : null;
                if (npc != null)
                    bag.transform.position = npc.transform.position;
            }
        }

        /// <summary>Whether this bag can be opened: somebody carries it, and no officer has hold of them.</summary>
        public static bool BagOpen(InventoryContainer bag)
        {
            var i = Instance != null ? Instance.CarrierOf(bag) : -1;
            return i >= 0 && Instance.m_Runners[i].CanBeMet;
        }

        int CarrierOf(InventoryContainer bag)
        {
            for (var i = 0; i < Count; i++)
                if (bag != null && BagOf(m_Runners[i]) == bag) return i;
            return -1;
        }

        /// <summary>Host: somebody is filling or emptying a bag. The dealer stands still for them.</summary>
        internal static void ServerBagTouched(InventoryContainer bag)
        {
            var i = Instance != null ? Instance.CarrierOf(bag) : -1;
            if (i >= 0)
                Instance.ServerWaitForCrew(Instance.m_Runners[i].CustomerIndex);
        }

        void ServerWaitForCrew(int customerIndex) => BrainOf(customerIndex).PauseUntil = Time.time + m_Settings.DealerWaitSeconds;

        // ================================================================ requests (clients)

        public void RequestDealer(int customerIndex) => DealerRpc(customerIndex);
        public void RequestAssign(int dealer, int customer, bool on) => AssignRpc(dealer, customer, on);

        /// <summary>Local: walk up to the dealer. Takes the crew's cash and opens their bag.</summary>
        public void MeetDealer(int customerIndex)
        {
            var i = IndexOf(customerIndex);
            var bag = i >= 0 ? BagOf(m_Runners[i]) : null;
            if (bag == null || !m_Runners[i].CanBeMet)
                return;
            CollectRpc(customerIndex);
            StorageInteractable.Open(bag);
        }

        /// <summary>The prompt when you look at your dealer.</summary>
        public string MeetText(int customerIndex)
        {
            var r = m_Runners[IndexOf(customerIndex)];
            if (!r.CanBeMet)
                return $"{Name(customerIndex)} (your dealer): {RunnerText.Status(r)}";
            return r.CarryCash > 0 ? $"Take ${r.CarryCash} from {Name(customerIndex)} and open the bag" : $"Open {Name(customerIndex)}'s bag (your dealer)";
        }

        [Rpc(SendTo.Server)]
        void DealerRpc(int customerIndex, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            switch (DealerRules.CanStart(Customer(customerIndex), HasOfferedToDeal(customerIndex), IsDealer(customerIndex), Dealers, MaxDealers))
            {
                case HireResult.Ok: break;
                case HireResult.CrewFull: Answer(sender, RunnerAnswer.DealersFull); return;
                default: Answer(sender, RunnerAnswer.HireInvalid); return;
            }
            ServerStartDealing(customerIndex);
            Answer(sender, RunnerAnswer.NowDealing, Name(customerIndex));
        }

        void ServerStartDealing(int customerIndex)
        {
            var bag = 1;
            for (var i = 0; i < Count; i++)
                if (m_Runners[i].Bag == bag) { bag++; i = -1; }
            var at = IndexOf(customerIndex);
            if (at >= 0)
                ServerFinishJob(at, false); // a runner moving up drops off what they had first
            else
            {
                m_Runners.Add(new RunnerState { CustomerIndex = customerIndex, CarryProduct = -1 });
                m_Most.Value = Mathf.Max(m_Most.Value, Count);
                m_Brains[customerIndex] = new Brain();
                SalesDirector.Instance?.ServerCancelOpenOrders(customerIndex);
                at = IndexOf(customerIndex);
            }
            SetState(at, s =>
            {
                s.Bag = (byte)bag;
                s.Clients = 0;
                s.Auto = true;
                s.UnpaidDays = 0;
                if (s.Status == RunnerStatus.OffDuty)
                    s.Status = RunnerStatus.Idle;
                return s;
            });
            ServerDropFromLists(customerIndex);
            ServerText(customerIndex, RunnerRules.Line(m_Settings.DealerHiredLines, m_LinePick++));
        }

        /// <summary>Somebody who works for the crew doesn't buy from its dealers.</summary>
        void ServerDropFromLists(int customerIndex)
        {
            for (var i = 0; i < Count; i++)
                SetState(i, s => { s.Clients = RunnerRules.WithoutBit(s.Clients, customerIndex); return s; });
        }

        [Rpc(SendTo.Server)]
        void AssignRpc(int dealer, int customer, bool on, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerAssignClient(dealer, customer, on);
            if (result != AssignResult.Ok)
                Answer(sender, result == AssignResult.ListFull ? RunnerAnswer.ListFull : RunnerAnswer.CantAssign,
                    result == AssignResult.ListFull ? m_Settings.MaxClients.ToString() : Name(customer));
        }

        AssignResult ServerAssignClient(int dealer, int customer, bool on)
        {
            var i = IndexOf(dealer);
            var sales = SalesDirector.Instance;
            if (i < 0 || !m_Runners[i].IsDealer || sales == null || Customer(customer) == null)
                return AssignResult.NotADealer;
            if (!on)
            {
                // The crew takes them back, and with them a sale that hadn't happened yet.
                if (RunnerRules.HasBit(m_Runners[i].Clients, customer) && sales.TryGetOrder(m_Runners[i].OrderId, out var order)
                    && order.CustomerIndex == customer)
                    sales.ServerCancelOrder(order.Id);
                SetState(i, s => { s.Clients = RunnerRules.WithoutBit(s.Clients, customer); return s; });
                return AssignResult.Ok;
            }
            var result = DealerRules.CanAssign(m_Runners[i].Clients, customer, sales.GetCustomerState(customer).Known, IsEmployed(customer),
                DealerOf(customer) is >= 0 and var other && other != dealer, m_Settings.MaxClients);
            if (result == AssignResult.Ok)
                SetState(i, s => { s.Clients = RunnerRules.WithBit(s.Clients, customer); return s; });
            return result;
        }

        [Rpc(SendTo.Server)]
        void CollectRpc(int dealer, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var i = IndexOf(dealer);
            var npc = CustomerNpc.Find(dealer);
            if (i < 0 || npc == null || !m_Runners[i].IsDealer || !m_Runners[i].CanBeMet)
                return;
            if (!InRange(sender, npc.transform.position, k_DealerRange))
            {
                Answer(sender, RunnerAnswer.TooFar);
                return;
            }
            ServerWaitForCrew(dealer);
            var cash = m_Runners[i].CarryCash;
            if (cash <= 0)
                return;
            var brain = BrainOf(dealer);
            GameState.Instance.AddCash(cash);
            SetCarry(i, brain, 0);
            Answer(sender, RunnerAnswer.Collected, cash.ToString());
            if (brain.Skim > 0)
                ServerText(dealer, RunnerRules.Line(m_Settings.DealerSkimLines, m_LinePick++));
            brain.Skim = 0;
            brain.CashTexted = false;
        }

        // ================================================================ host

        void ServerCheckDealerOffers(SalesDirector sales, int rank)
        {
            for (var c = 0; c < sales.CustomerCount; c++)
            {
                var known = sales.GetCustomerState(c);
                if (Dealers < MaxDealers && DealerRules.ShouldOffer(sales.Roster.Get(c), known.Known, known.Loyalty, rank, HasOfferedToDeal(c),
                        IsDealer(c), Dealers, m_Settings))
                    ServerOfferToDeal(c);
            }
        }

        void ServerOfferToDeal(int customerIndex)
        {
            m_DealerOffered.Value = RunnerRules.WithBit(m_DealerOffered.Value, customerIndex);
            SalesDirector.Instance.ServerAddRunnerMessage(customerIndex, MessageKind.DealerOffer, 0);
        }

        /// <summary>Host: one think of a dealer who is free to work: find a customer, walk over, sell, and come home.</summary>
        void ServerDealerThink(int i, RunnerState r, Brain brain, CustomerDefinition customer, NavMeshAgent agent, Vector3 position, double now)
        {
            var sales = SalesDirector.Instance;
            var bag = BagOf(r);
            if (bag == null)
                return;
            SetCarry(i, brain, r.CarryCash);
            if (Time.time < brain.PauseUntil)
            {
                if (agent.hasPath)
                    agent.ResetPath();
                return;
            }

            if (r.Status == RunnerStatus.Idle)
            {
                var curfew = DayDirector.Instance != null && DayDirector.Instance.IsCurfewNow;
                if (r.Auto && !curfew && Time.time >= brain.NextOrderTry)
                {
                    brain.NextOrderTry = Time.time + k_TickSeconds;
                    var stock = bag.Snapshot();
                    if (sales.ServerDealerOrder(r.Clients, stock, now, out var orderId, out var wanting))
                    {
                        brain.DetourTexted = false;
                        SetState(i, s => { s.OrderId = orderId; s.Status = RunnerStatus.ToCustomer; return s; });
                        return;
                    }
                    if (wanting >= 0 && now >= brain.NextStockText)
                    {
                        brain.NextStockText = now + SalesRules.Hours(m_Settings.DealerTextHours);
                        ServerText(r.CustomerIndex, DealerLine(m_Settings.DealerMissingLines, wanting, WantedNames(wanting), 0));
                    }
                }
                if (m_CrewCorner != null)
                    GoTo(agent, m_CrewCorner.position + CornerOffset(i));
                return;
            }

            if (!sales.TryGetOrder(r.OrderId, out var order) || order.State != OrderState.Accepted)
            {
                ServerDealerFree(i);
                return;
            }
            if (r.Status == RunnerStatus.ToCustomer)
            {
                if (!Detour(i, brain, agent, position, customer)
                    && WalkTo(agent, position, sales.SpotPosition(order), Mathf.Max(1f, sales.Settings.MeetingRadius * 0.6f)))
                    SetState(i, s => { s.Status = RunnerStatus.Waiting; return s; });
                return;
            }
            if (agent.hasPath)
                agent.ResetPath();
            if (now < order.WindowStart)
                return;
            var slots = bag.Snapshot();
            switch (sales.ServerRunnerDeal(order.Id, slots, position, RunnerRules.SuspicionKey(r.CustomerIndex), out var payment, true))
            {
                case DealResult.Ok:
                    bag.ServerApply(slots);
                    sales.ServerStaffMeal(r.CustomerIndex, order.ProductIndex);
                    ServerDealerPaid(i, brain, customer, payment, DealerRules.FreshUnits(slots, now));
                    ServerDealerFree(i);
                    return;
                case DealResult.WrongPlace:
                    SetState(i, s => { s.Status = RunnerStatus.ToCustomer; return s; });
                    return;
                case DealResult.TooEarly:
                case DealResult.CustomerNotThere:
                    return;
                default: // sold out on the way, or too late
                    sales.ServerCancelOrder(order.Id);
                    ServerDealerFree(i);
                    return;
            }
        }

        void ServerDealerPaid(int i, Brain brain, CustomerDefinition customer, int payment, int unitsLeft)
        {
            var r = m_Runners[i];
            var crews = payment - DealerRules.Cut(payment, m_Settings.DealerCut);
            var skim = RunnerRules.Skim(crews, customer != null ? customer.RunnerHonesty : 1f, UnityEngine.Random.value, UnityEngine.Random.value, m_Settings);
            brain.Skim += skim;
            var cash = r.CarryCash + crews - skim;
            SetCarry(i, brain, cash);
            if (unitsLeft > m_Settings.DealerLowStock)
                brain.LowTexted = false;
            else if (!brain.LowTexted)
            {
                brain.LowTexted = true;
                ServerText(r.CustomerIndex, DealerLine(m_Settings.DealerLowLines, -1, string.Empty, cash));
            }
            if (cash >= m_Settings.DealerCashReminder && !brain.CashTexted)
            {
                brain.CashTexted = true;
                ServerText(r.CustomerIndex, DealerLine(m_Settings.DealerCashLines, -1, string.Empty, cash));
            }
        }

        void ServerDealerFree(int i) => SetState(i, s => { s.OrderId = 0; s.Status = RunnerStatus.Idle; return s; });

        string DealerLine(string[] lines, int customer, string goods, int cash) =>
            RunnerRules.Line(lines, m_LinePick++, string.Empty, customer >= 0 ? Name(customer) : string.Empty, goods, string.Empty, cash);

        /// <summary>What a customer buys, of what the crew can sell by now.</summary>
        public static string WantedNames(int customerIndex)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var product in Customer(customerIndex).WantedProducts)
                if (product != null && Progress.ProgressDirector.IsProductAvailable(product) && !names.Contains(product.SaleName.ToLowerInvariant()))
                    names.Add(product.SaleName.ToLowerInvariant());
            return names.Count == 0 ? "something" : string.Join(" or ", names);
        }

        // ================================================================ saves and testing (host)

        void ServerLoadDealers(SaveData data)
        {
            m_DealerOffered.Value = data.DealerOffers; // 0 in saves from before version 29
            foreach (var bag in m_Bags)
                if (bag != null) bag.ServerApply(InventoryRules.CreateEmpty(bag.Capacity));
        }

        void ServerLoadDealer(ref RunnerState r, RunnerSave saved)
        {
            if (!saved.Dealer || Dealers >= m_Bags.Length)
                return;
            r.Bag = (byte)(Dealers + 1);
            r.CarryCash = Mathf.Max(0, saved.Cash);
            r.Clients = saved.Clients;
            var bag = BagOf(r);
            if (bag != null)
                bag.ServerApply(SaveRules.ToSlots(saved.Stock, bag.Capacity));
        }

        /// <summary>After everybody is loaded: nobody on a list who works for the crew or was never met.</summary>
        void ServerCheckLists()
        {
            var sales = SalesDirector.Instance;
            for (var i = 0; i < Count && sales != null; i++)
                SetState(i, s =>
                {
                    s.Clients = DealerRules.CleanClients(s.Clients, sales.CustomerCount, m_Settings.MaxClients,
                        c => sales.GetCustomerState(c).Known && !IsEmployed(c));
                    return s;
                });
        }

        /// <summary>Host only (testing, F9): the next customer who could deal trusts you completely and offers now.</summary>
        public bool ServerDebugDealerOffer(int customerIndex = -1)
        {
            var sales = SalesDirector.Instance;
            if (!IsServer || sales == null)
                return false;
            for (var c = 0; c < sales.CustomerCount; c++)
            {
                if (customerIndex >= 0 && c != customerIndex || !(sales.GetCustomerState(c).Known || c == customerIndex) || IsDealer(c) || HasOfferedToDeal(c))
                    continue;
                sales.ServerDebugTrust(c, m_Settings.DealerLoyalty);
                ServerOfferToDeal(c);
                return true;
            }
            return false;
        }

        /// <summary>Host only (testing, F9): everybody on a dealer's list wants something now.</summary>
        public void ServerDebugClientsDue()
        {
            for (var c = 0; IsServer && c < SalesDirector.Instance.CustomerCount; c++)
                if (DealerOf(c) >= 0) SalesDirector.Instance.ServerDebugDue(c);
        }
    }
}
