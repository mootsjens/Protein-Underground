using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    public enum RationAnswer : byte { Served, Queue, AlreadyHad, Closed, NoRoom, TooFar, Invalid }

    /// <summary>
    /// Host-owned: the ration depot on Main Street. Players who stand in line with the neighbours overhear things worth knowing
    /// (<see cref="GossipRules"/>), and once a day the clerk hands the crew its ration: groceries you can pack with.
    /// </summary>
    public class RationDirector : NetworkBehaviour
    {
        const float k_TickSeconds = 0.5f;
        const string k_Notes = "Heard in the queue";

        readonly NetworkVariable<int> m_RationDay = new NetworkVariable<int>();

        // Host: per player, how long they have been in line and when they were last seen in it.
        readonly Dictionary<ulong, (float waited, float seen)> m_InLine = new Dictionary<ulong, (float, float)>();
        readonly System.Random m_Random = new System.Random();
        int m_HeardDay, m_Heard;
        float m_NextTick, m_NextTip;

        public static RationDirector Instance { get; private set; }

        /// <summary>The crew has had today's ration.</summary>
        public bool HadRation => GameState.Instance != null && m_RationDay.Value == GameState.Instance.Day;

        static double Hour => GameState.Instance != null ? DayRules.HourOfDay(GameState.Instance.Now) : 0;
        public static bool Open => GossipRules.IsOpen(Hour);

        void Awake() => Instance = this;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_InLine.Clear();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        // ================================================================ standing in line (host)

        void Update()
        {
            if (!IsServer || !IsSpawned || GameState.Instance == null || !GameState.Instance.IsSpawned || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            var depot = ModularBuilding.Find(ModularBuilding.Site.RationDepot);
            if (!depot || !Open)
            {
                m_InLine.Clear();
                return;
            }
            var listener = false;
            Vector3 ears = default;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                var known = m_InLine.TryGetValue(client.ClientId, out var wait);
                if (player && depot.InRationLine(player.transform.position))
                {
                    m_InLine[client.ClientId] = wait = (known ? wait.waited + k_TickSeconds : 0f, Time.time);
                    if (wait.waited >= GossipRules.FirstTipSeconds)
                    {
                        listener = true;
                        ears = player.transform.position;
                    }
                }
                else if (known && Time.time - wait.seen > GossipRules.GraceSeconds)
                    m_InLine.Remove(client.ClientId);
            }
            if (listener && Time.time >= m_NextTip && ServerTip(ears))
                m_NextTip = Time.time + GossipRules.TipGapSeconds;
        }

        bool ServerTip(Vector3 ears)
        {
            var day = GameState.Instance.Day;
            if (m_HeardDay != day)
            {
                m_HeardDay = day;
                m_Heard = 0;
            }
            if (GossipRules.Count(m_Heard) >= GossipRules.TipsPerDay)
                return false;
            var speaker = CitizenNpc.ServerInDepotLine(ears);
            if (!speaker)
                return false;
            var facts = ServerFacts(day, speaker);
            var available = GossipRules.Available(facts, m_Heard);
            if (available.Count == 0)
                return false;
            var kind = GossipRules.Pick(available, m_Random);
            if (!SalesDirector.Instance.ServerSpeak(speaker.Voice, GossipRules.Line(kind, facts)))
                return false;
            m_Heard |= 1 << (int)kind;
            HeardRpc(GossipRules.Note(kind, facts));
            return true;
        }

        /// <summary>What is true right now. The neighbours are picked per day, so the queue doesn't change its mind.</summary>
        GossipFacts ServerFacts(int day, CitizenNpc speaker)
        {
            var now = GameState.Instance.Now;
            var diner = DinerDirector.Instance;
            var raids = Raids.RaidDirector.Instance;
            var facts = new GossipFacts
            {
                InspectorToday = diner != null && diner.State.InspectionDay == day && !diner.State.Visited && Hour < DinerRules.VisitHour,
                DeliveryTonight = Heist.HeistDirector.DeliveryTonight,
                Notebook = raids != null && raids.IsSpawned ? raids.CaseShare : -1f,
            };
            if (DayDirector.Instance != null)
            {
                facts.Trend = DayDirector.Instance.ServerTrendTomorrow()?.Product.SaleNameInText;
                facts.Event = DayDirector.Instance.ServerEventTomorrow()?.Title;
            }
            var citizens = SalesDirector.Instance.Citizens;
            if (citizens == null || citizens.Count == 0)
                return facts;
            for (var n = 0; n < citizens.Count; n++)
            {
                var index = (n + day * 5) % citizens.Count;
                var citizen = citizens.Get(index);
                if (index == speaker.CitizenIndex || citizen.Area != TownArea.Burrows || citizen.AlwaysSnitches)
                    continue;
                if (facts.Loyal == null && citizen.RegimeLoyalty >= .5f)
                    facts.Loyal = StreetTalk.ShortName(citizen.DisplayName);
                var likes = citizen.Likes.Find(p => p != null && Progress.ProgressDirector.IsProductAvailable(p));
                if (facts.Buyer != null || citizen.RegimeLoyalty > .35f || likes == null)
                    continue;
                facts.Buyer = StreetTalk.ShortName(citizen.DisplayName);
                facts.BuyerLikes = likes.SaleNameInText;
            }
            return facts;
        }

        /// <summary>The whole crew gets the note: that's what the friend in the queue is for.</summary>
        [Rpc(SendTo.Everyone)]
        void HeardRpc(string note)
        {
            if (GameState.Instance != null)
                UI.PhoneController.PushLocalText(k_Notes, note, GameState.Instance.Now);
        }

        // ================================================================ the window

        public void RequestRation() => RationRpc();

        [Rpc(SendTo.Server)]
        void RationRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var answer = ServerRation(sender, out var product);
            AnswerRpc(answer, product, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        RationAnswer ServerRation(ulong sender, out int product)
        {
            product = -1;
            var state = GameState.Instance;
            var window = RationWindow.Instance;
            if (state == null || window == null)
                return RationAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, window.transform.position))
                return RationAnswer.TooFar;
            if (!Open)
                return RationAnswer.Closed;
            if (HadRation)
                return RationAnswer.AlreadyHad;
            // With nobody in line there is nothing to wait for.
            var waited = m_InLine.TryGetValue(sender, out var wait) ? wait.waited : 0f;
            if (waited < GossipRules.ServeSeconds && CitizenNpc.ServerDepotLineLength > 0)
                return RationAnswer.Queue;
            var player = HeatDirector.FindPlayer(sender);
            var backpack = player != null && !player.IsBusy ? HeatDirector.FindBackpack(player.NetworkObject) : null;
            var ration = Ration(state.Day);
            if (backpack == null || ration == null)
                return RationAnswer.Invalid;
            product = state.Catalog.IndexOf(ration);
            var slots = backpack.Snapshot();
            if (product < 0 || !InventoryRules.TryAdd(slots, product, GossipRules.RationUnits,
                    Spoilage.SpoilTimeForNew(state.Now, ration.ShelfLifeDays, backpack.SpoilRate), state.Now, state.Catalog, 0, backpack.UsableSlots))
                return RationAnswer.NoRoom;
            backpack.ServerApply(slots);
            m_RationDay.Value = state.Day;
            return RationAnswer.Served;
        }

        /// <summary>Another grocery every day: whatever the co-op sells to pack with.</summary>
        static ProductDefinition Ration(int day)
        {
            var disguises = DisguiseDirector.Instance;
            if (disguises == null)
                return null;
            var groceries = new List<ProductDefinition>();
            for (var i = 0; i < disguises.CoverCount; i++)
                if (disguises.GetCover(i)?.Grocery is { } grocery && !groceries.Contains(grocery))
                    groceries.Add(grocery);
            return groceries.Count == 0 ? null : groceries[day % groceries.Count];
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(RationAnswer answer, int product, RpcParams rpcParams)
        {
            var goods = GameState.Instance != null && GameState.Instance.Catalog != null ? GameState.Instance.Catalog.Get(product) : null;
            switch (answer)
            {
                case RationAnswer.Served:
                    UI.PhoneController.Toast("Today's ration", $"{(goods != null ? goods.FormatAmount(GossipRules.RationUnits) : "Something beige")}. \"Enjoyment is not included.\"", false);
                    break;
                case RationAnswer.Queue:
                    UI.PhoneController.Toast("Join the line", "\"We are now serving 12. The line starts behind you.\" Stand with the others for a bit.", true);
                    break;
                case RationAnswer.AlreadyHad:
                    UI.PhoneController.Toast("Stamped already", "\"One ration book, one ration. Hunger resumes tomorrow.\"", true);
                    break;
                case RationAnswer.Closed:
                    UI.PhoneController.Toast("Window closed", $"Rations from {GossipRules.Opens:00}:00 to {GossipRules.Closes:00}:00. Hope is available at all hours.", true);
                    break;
                case RationAnswer.NoRoom:
                    UI.PhoneController.Toast("Bag's full", "\"I can't hold it for you. I'm not allowed to hold anything.\"", true);
                    break;
                case RationAnswer.TooFar:
                    UI.PhoneController.Toast("Too far", "Come up to window one.", true);
                    break;
            }
        }

        // ================================================================ saves

        public void ServerCapture(SaveData data)
        {
            data.RationDay = m_RationDay.Value;
            data.GossipDay = m_HeardDay;
            data.GossipHeard = m_Heard;
        }

        public void ServerLoad(SaveData data)
        {
            if (!IsServer)
                return;
            m_RationDay.Value = data.RationDay;
            m_HeardDay = data.GossipDay;
            m_Heard = data.GossipHeard;
        }
    }
}
