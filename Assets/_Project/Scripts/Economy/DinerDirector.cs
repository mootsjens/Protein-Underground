using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Host-owned: Dot's Diner on Main Street (<see cref="DinerRules"/>). The counter itself is part of the generated building
    /// (<see cref="DinerCounter"/>) and asks this director for everything.
    /// </summary>
    public class DinerDirector : NetworkBehaviour
    {
        const string k_Eggs = "eggs", k_Sender = "Dot (diner)";
        const float k_TickSeconds = 0.5f;

        enum Text : byte { Hello, Warning, AllClear, Seized, Spoiled }

        readonly NetworkVariable<DinerState> m_State = new NetworkVariable<DinerState>();
        float m_NextTick;

        public static DinerDirector Instance { get; private set; }

        public DinerState State => m_State.Value;

        /// <summary>What Dot pays for a dozen today.</summary>
        public static int PriceNow => Sales.DemandRules.Apply(DinerRules.Price, Days.DayDirector.PriceFactor(Eggs));

        static ProductDefinition Eggs => GameState.Instance != null && GameState.Instance.Catalog != null
            ? GameState.Instance.Catalog.Products.Find(p => p != null && p.Id == k_Eggs) : null;
        static int EggIndex => Eggs != null ? GameState.Instance.Catalog.IndexOf(Eggs) : -1;

        void Awake() => Instance = this;
        public override void OnNetworkSpawn() => Instance = this;

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        // ================================================================ what the counter shows (every peer)

        /// <summary>Fresh dozens the local player has on them.</summary>
        public static int LocalEggs()
        {
            var backpack = InventoryContainer.LocalBackpack;
            return backpack != null && EggIndex >= 0 ? DinerRules.FreshEggs(backpack.Snapshot(), EggIndex, GameState.Instance.Now) : 0;
        }

        public void Request(DinerAction action) => UseRpc(action);

        // ================================================================ host

        void Update()
        {
            var state = GameState.Instance;
            if (!IsServer || !IsSpawned || state == null || !state.IsSpawned || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            var now = state.Now;
            var day = state.Day;
            var hour = (now - System.Math.Floor(now)) * 24.0;
            var s = m_State.Value;

            if (!s.Met && day >= 2 && hour >= 9 && hour < DinerRules.Closes)
            {
                s.Met = true;
                TextRpc(Text.Hello, 0);
            }
            if (s.RolledDay != day && hour >= 7)
            {
                s.RolledDay = day;
                var heat = HeatDirector.Instance != null ? HeatDirector.Instance.DistrictHeat : 0f;
                // Nobody inspects a counter the crew doesn't know about yet.
                if (s.Met && hour < DinerRules.WarnHour && DinerRules.Inspects(day, s.InspectionDay, heat, Random.value))
                    ServerBook(ref s, day);
            }
            // Sold by one o'clock is sold, so the sales come first.
            DinerRules.Sell(ref s, now, PriceNow);
            if (s.InspectionDay == day && !s.Warned && hour >= DinerRules.WarnHour)
            {
                s.Warned = true;
                TextRpc(Text.Warning, 0);
            }
            if (s.InspectionDay == day && s.Warned && !s.Visited && hour >= DinerRules.VisitHour)
            {
                var found = DinerRules.Visit(ref s, now);
                if (found > 0 && HeatDirector.Instance != null)
                    HeatDirector.Instance.ServerAddDistrictHeat(DinerRules.SeizedHeat);
                TextRpc(found > 0 ? Text.Seized : Text.AllClear, found);
            }
            if (s.Dozens > 0 && now >= s.SpoilAt)
            {
                TextRpc(Text.Spoiled, s.Dozens);
                s.Dozens = 0;
            }
            if (!s.Equals(m_State.Value))
                m_State.Value = s;
        }

        static void ServerBook(ref DinerState s, int day)
        {
            s.InspectionDay = day;
            s.Warned = false;
            s.Visited = false;
        }

        [Rpc(SendTo.Server)]
        void UseRpc(DinerAction action, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var answer = ServerUse(sender, action, out var amount);
            AnswerRpc(answer, amount, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        DinerAnswer ServerUse(ulong sender, DinerAction action, out int amount)
        {
            amount = 0;
            var state = GameState.Instance;
            var counter = DinerCounter.Instance;
            var eggs = EggIndex;
            if (state == null || counter == null || eggs < 0)
                return DinerAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, counter.transform.position))
                return DinerAnswer.TooFar;
            var player = HeatDirector.FindPlayer(sender);
            var backpack = player != null && !player.IsBusy ? HeatDirector.FindBackpack(player.NetworkObject) : null;
            if (backpack == null)
                return DinerAnswer.Invalid;
            var now = state.Now;
            var s = m_State.Value;
            DinerRules.Sell(ref s, now, PriceNow);
            var slots = backpack.Snapshot();
            var answer = DinerAnswer.Invalid;
            switch (action)
            {
                case DinerAction.Collect:
                    amount = s.Tin;
                    s.Tin = 0;
                    state.AddCash(amount);
                    answer = DinerAnswer.Collected;
                    break;
                case DinerAction.Give when s.ClosedDay == state.Day:
                    answer = DinerAnswer.Closed;
                    break;
                case DinerAction.Give when s.Dozens >= DinerRules.Capacity:
                    answer = DinerAnswer.Full;
                    break;
                case DinerAction.Give:
                    amount = DinerRules.TakeEggs(slots, eggs, DinerRules.Capacity - s.Dozens, now, out var spoilAt);
                    answer = amount > 0 ? DinerAnswer.Given : DinerAnswer.NoEggs;
                    if (amount > 0)
                    {
                        backpack.ServerApply(slots);
                        DinerRules.AddEggs(ref s, amount, spoilAt, now);
                    }
                    break;
                case DinerAction.TakeBack:
                    // As many as fit in the bag.
                    while (amount < s.Dozens && InventoryRules.TryAdd(slots, eggs, 1, s.SpoilAt, now, state.Catalog, 0, backpack.UsableSlots))
                        amount++;
                    answer = s.Dozens <= 0 ? DinerAnswer.NoEggs : amount > 0 ? DinerAnswer.TakenBack : DinerAnswer.NoRoom;
                    if (amount > 0)
                    {
                        backpack.ServerApply(slots);
                        s.Dozens -= amount;
                    }
                    break;
            }
            m_State.Value = s;
            return answer;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(DinerAnswer answer, int amount, RpcParams rpcParams)
        {
            var dozen = $"{amount} dozen";
            switch (answer)
            {
                case DinerAnswer.Given:
                    UI.PhoneController.Toast("Under the counter", $"{dozen} eggs slide out of sight. \"Chickpea surprise is back on the menu.\"", false);
                    break;
                case DinerAnswer.TakenBack:
                    UI.PhoneController.Toast("Back in the bag", $"{dozen} eggs. \"I never saw them. I never see anything, hon.\"", false);
                    break;
                case DinerAnswer.Collected:
                    UI.PhoneController.Toast("The napkin tin", amount > 0 ? $"+${amount} in cash. It smells of toast." : "Only napkins in here.", amount <= 0);
                    break;
                case DinerAnswer.NoEggs:
                    UI.PhoneController.Toast("No eggs", "\"You're patting your pockets, hon. There's nothing in them.\"", true);
                    break;
                case DinerAnswer.Full:
                    UI.PhoneController.Toast("Full", "\"Any more under here and the counter starts clucking.\"", true);
                    break;
                case DinerAnswer.Closed:
                    UI.PhoneController.Toast("Closed by order", "\"They've shut me for today. Tomorrow I'm a law-abiding diner again.\"", true);
                    break;
                case DinerAnswer.NoRoom:
                    UI.PhoneController.Toast("Bag's full", "Make some room before you take the eggs back.", true);
                    break;
                case DinerAnswer.TooFar:
                    UI.PhoneController.Toast("Too far", "Come up to the counter.", true);
                    break;
            }
        }

        [Rpc(SendTo.Everyone)]
        void TextRpc(Text text, int dozens)
        {
            if (GameState.Instance == null)
                return;
            UI.PhoneController.PushLocalText(k_Sender, text switch
            {
                Text.Hello => $"Dot here, from the diner across from your lock-up. Today's special is chickpea surprise and I'm all out of surprise. Slide eggs under my counter and I'll sell them for you, ${DinerRules.Price} a dozen in the napkin tin. We never spoke.",
                Text.Warning => "Table four is booked for one o'clock. Man with a clipboard, party of one, no friends. If there are eggs under my counter by then, get them out.",
                Text.AllClear => "He had the lentil loaf and left a tip. The tip was \"smile less\". Counter's clear, bring the eggs back.",
                Text.Seized => $"He dropped his fork, looked under the counter and found {dozens} dozen eggs. I said they were decorative. I'm shut until tomorrow and the whole street is talking.",
                _ => $"Those {dozens} dozen went off, hon. I've had to call it a gas leak.",
            }, GameState.Instance.Now);
        }

        /// <summary>Host, for testing: the table is booked for today, and Dot texts straight away. On the second call he sits down.</summary>
        public void ServerDebugInspector()
        {
            if (!IsServer || GameState.Instance == null)
                return;
            var now = GameState.Instance.Now;
            var s = m_State.Value;
            if (DinerRules.ExpectsInspector(s, now))
            {
                var found = DinerRules.Visit(ref s, now);
                TextRpc(found > 0 ? Text.Seized : Text.AllClear, found);
            }
            else
            {
                ServerBook(ref s, GameState.Instance.Day);
                s.Met = s.Warned = true;
                TextRpc(Text.Warning, 0);
            }
            m_State.Value = s;
        }

        // ================================================================ saves

        public void ServerCapture(Days.SaveData data) => data.Diner = m_State.Value;

        public void ServerLoad(Days.SaveData data)
        {
            if (IsServer)
                m_State.Value = data.Diner;
        }
    }
}
