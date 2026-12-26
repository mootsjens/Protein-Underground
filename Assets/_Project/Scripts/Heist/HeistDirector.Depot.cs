using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>
    /// The big delivery at Ration Depot No. 4, host-owned. Every few days the depot gets its groceries: the queue knows in the morning,
    /// Big Ron texts in the afternoon. At curfew the shutter comes down (it does every night) and the crates stand in the hall. Forcing
    /// the shutter is loud; inside, Clerk Turnip sleeps at window one. From there on they are crates like any other. The rules are in
    /// <see cref="DepotRules"/>, the shutter and the hall in <see cref="ModularBuilding"/>.
    /// </summary>
    public partial class HeistDirector
    {
        readonly NetworkVariable<int> m_Delivery = new();
        readonly NetworkVariable<bool> m_DepotShut = new();
        readonly NetworkVariable<int> m_Clerk = new();

        // Host only.
        int m_NextDeliveryDay, m_DeliveryHome, m_EvidenceDay;
        bool m_DepotForced;
        float m_LastNoise = -100f, m_NextRing, m_LastSteps;
        readonly Dictionary<ulong, (Vector3 at, float running)> m_Steps = new();

        DeliveryStage Delivery => (DeliveryStage)m_Delivery.Value;

        /// <summary>The shutter is down (it's still on its way up for a moment after that).</summary>
        public static bool DepotIsShut => Ready && Instance.m_DepotShut.Value;
        /// <summary>There is something in there worth forcing the shutter for.</summary>
        public static bool DeliveryIsIn => Ready && Instance.Delivery == DeliveryStage.In;
        public static bool DeliveryTonight => Ready && Instance.Delivery is DeliveryStage.Planned or DeliveryStage.Announced;
        public static ClerkSleep Clerk => Ready ? (ClerkSleep)Instance.m_Clerk.Value : ClerkSleep.Awake;

        static ModularBuilding Depot => ModularBuilding.Find(ModularBuilding.Site.RationDepot);
        static double Hour => GameState.Instance != null ? DayRules.HourOfDay(GameState.Instance.Now) : 12;
        /// <summary>Outside office hours, by the clock.</summary>
        public static bool DepotNight => DepotRules.IsShut(Hour, DayDirector.Instance != null ? DayDirector.Instance.CurfewHour : 21);

        /// <summary>The depot has closed and this place is inside it: people who only hang around there go and stand in the street.</summary>
        public static bool ShutsOut(Vector3 at, out Vector3 street)
        {
            street = default;
            if (!Ready || !DepotNight || Depot is not { } depot || !depot || !depot.InDepot(at))
                return false;
            street = depot.DepotStreetPoint;
            return true;
        }

        // ================================================================ host

        void ServerRunDepot()
        {
            var depot = Depot;
            if (!depot || Today <= 0)
                return;
            var night = DepotNight;
            if (!night)
                m_DepotForced = false;
            var shut = night && !m_DepotForced;
            // Nobody gets locked in or squashed: it waits for the last one. (Players can always open it from the inside.)
            if (m_DepotShut.Value != shut && (!shut || !SomebodyInTheWay(depot)))
                m_DepotShut.Value = shut;

            if (m_NextDeliveryDay <= 0)
                m_NextDeliveryDay = DepotRules.FirstDay(Today);
            switch (Delivery)
            {
                case DeliveryStage.None:
                    var otherJob = m_EvidenceDay == Today || m_Boat.Value != (int)BoatStage.None
                        || (ProgressDirector.HarbourOpen && Today >= m_NextBoatDay);
                    if (DepotRules.TimeToPlan(Today, m_NextDeliveryDay, Hour, otherJob))
                        m_Delivery.Value = (int)DeliveryStage.Planned;
                    break;
                case DeliveryStage.Planned:
                    if (Hour >= DepotRules.TextHour || Hour < DepotRules.PlanHour)
                        ServerAnnounceDelivery();
                    break;
                case DeliveryStage.Announced:
                    // If somebody won't leave, the truck doesn't wait all night.
                    if (night && (m_DepotShut.Value || DepotRules.IsShut(Hour, DepotRules.LatestDelivery)))
                        ServerDeliver(depot);
                    break;
                case DeliveryStage.In:
                    ServerWatchSteps(depot);
                    break;
            }
        }

        static bool SomebodyInTheWay(ModularBuilding depot)
        {
            bool Inside(Component npc) => npc != null && depot.InDepot(npc.transform.position);
            foreach (var citizen in CitizenNpc.All)
                if (Inside(citizen)) return true;
            foreach (var customer in CustomerNpc.All)
                if (Inside(customer)) return true;
            foreach (var officer in OfficerNpc.All)
                if (Inside(officer)) return true;
            foreach (var player in PlayerHeat.All)
                if (player != null && Vector3.Distance(player.transform.position, depot.DepotDoorPoint) < 1.8f) return true;
            return false;
        }

        void ServerAnnounceDelivery()
        {
            m_Delivery.Value = (int)DeliveryStage.Announced;
            DeliveryTextRpc(DepotRules.Tip(Random.Range(0, 1000), DepotRules.Crates(CrewSize)));
        }

        /// <summary>The groceries the co-op sells to pack with.</summary>
        static List<(int product, float unitKg)> Groceries()
        {
            var groceries = new List<(int, float)>();
            var disguises = DisguiseDirector.Instance;
            for (var i = 0; disguises != null && i < disguises.CoverCount; i++)
                if (disguises.GetCover(i)?.Grocery is { } grocery && GameState.Instance.Catalog.IndexOf(grocery) is >= 0 and var index
                    && !groceries.Exists(g => g.Item1 == index))
                    groceries.Add((index, UnitKg(grocery)));
            return groceries;
        }

        void ServerDeliver(ModularBuilding depot)
        {
            m_Delivery.Value = (int)DeliveryStage.In;
            m_DeliveryHome = 0;
            m_Clerk.Value = (int)ClerkSleep.Asleep;
            var now = GameState.Instance.Now;
            var load = DepotRules.Load(new System.Random(Random.Range(1, int.MaxValue)), Groceries(), CrewSize);
            for (var i = 0; i < load.Count; i++)
            {
                var id = ++m_LastCrate;
                var fresh = Spoilage.SpoilTimeForNew(now, Product(load[i].Product).ShelfLifeDays, 1f);
                m_Contents[id] = new List<ItemStack> { ItemStack.Create(load[i].Product, load[i].Units, fresh) };
                m_Crates.Add(new CrateState
                {
                    Id = id, Holder = CrateState.Nobody, Position = depot.DepotCrateSpot(i), Yaw = depot.transform.eulerAngles.y + 90f + i * 47 % 21 - 10f,
                    FromDepot = true, Product = load[i].Product,
                });
                ServerRecount(m_Crates.Count - 1);
            }
            DeliveredRpc(load.Count);
        }

        static void ServerCallOfficers(Vector3 to)
        {
            foreach (var officer in OfficerNpc.All)
                if (officer != null && Vector3.Distance(officer.transform.position, to) < DepotRules.NoiseRange)
                    officer.ServerInvestigate(to);
        }

        /// <summary>Who is running in the hall? And is the bell due again?</summary>
        void ServerWatchSteps(ModularBuilding depot)
        {
            var passed = Time.time - m_LastSteps;
            m_LastSteps = Time.time;
            var anybody = false;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned)
                    continue;
                var id = player.OwnerClientId;
                var at = player.transform.position;
                if (player.IsBusy || !depot.InDepot(at))
                {
                    m_Steps.Remove(id);
                    continue;
                }
                anybody = true;
                var running = 0f;
                if (m_Steps.TryGetValue(id, out var before) && passed is > 0f and < 1f)
                {
                    var step = at - before.at;
                    step.y = 0f;
                    running = step.magnitude / passed > DepotRules.RunningSpeed ? before.running + passed : 0f;
                }
                m_Steps[id] = (at, running);
                if (running >= DepotRules.RunningSeconds)
                    ServerNoiseInDepot(player);
            }
            if (Clerk == ClerkSleep.Stirring && Time.time - m_LastNoise > DepotRules.CalmSeconds)
                m_Clerk.Value = (int)ClerkSleep.Asleep;
            if (anybody && Clerk == ClerkSleep.Awake && Time.time >= m_NextRing)
                ServerRing(depot);
        }

        /// <summary>Host: somebody ran, or groaned under a crate. The clerk hears it if they're in the hall with him.</summary>
        void ServerNoiseInDepot(PlayerHeat player)
        {
            var depot = Depot;
            if (Delivery != DeliveryStage.In || !depot || !depot.InDepot(player.transform.position))
                return;
            var was = Clerk;
            var now = DepotRules.Hear(was, Time.time - m_LastNoise);
            if (now == was)
                return;
            m_LastNoise = Time.time;
            m_Clerk.Value = (int)now;
            if (now == ClerkSleep.Stirring)
            {
                StirRpc();
                return;
            }
            HeatDirector.Instance.ServerAddHeat(player, DepotRules.BellHeat);
            ServerRing(depot);
        }

        void ServerRing(ModularBuilding depot)
        {
            m_NextRing = Time.time + DepotRules.RingSeconds;
            ServerCallOfficers(depot.DepotDoorPoint);
            BellRpc();
        }

        public void RequestShutter() => ShutterRpc();

        [Rpc(SendTo.Server)]
        void ShutterRpc(RpcParams rpcParams = default) =>
            Answer(rpcParams.Receive.SenderClientId, ServerShutter(rpcParams.Receive.SenderClientId));

        HeistAnswer ServerShutter(ulong sender)
        {
            var depot = Depot;
            if (!depot || !ServerCanReach(sender, depot.DepotDoorPoint, out var player))
                return HeistAnswer.TooFar;
            if (!m_DepotShut.Value)
                return HeistAnswer.Ok;
            var job = Delivery == DeliveryStage.In;
            if (!job && !depot.InDepot(player.transform.position))
                return HeistAnswer.NothingInside;
            m_DepotForced = true;
            m_DepotShut.Value = false;
            if (!job)
                return HeistAnswer.Ok; // only somebody who fell asleep on the bench
            HeatDirector.Instance.ServerAddHeat(player, DepotRules.ShutterHeat);
            ServerCallOfficers(depot.DepotDoorPoint);
            ForcedRpc(depot.DepotDoorPoint);
            return HeistAnswer.Ok;
        }

        /// <summary>Host: a crate from the depot reached home for the first time.</summary>
        void ServerDeliveryHome(PlayerHeat player, CrateState crate)
        {
            m_DeliveryHome++;
            var progress = ProgressDirector.Instance;
            var rep = progress != null ? progress.ServerOnCrateHome(DepotRules.CrateHomeReputation) : 0;
            HeatDirector.Instance.ServerAddDistrictHeat(DepotRules.CrateHomeHeat);
            RationsHomeRpc(player.DisplayName, crate.Product, crate.Units, crate.Units * GroceryPrice(crate.Product), rep);
        }

        static int GroceryPrice(int product)
        {
            var disguises = DisguiseDirector.Instance;
            for (var i = 0; disguises != null && i < disguises.CoverCount; i++)
                if (disguises.GetCover(i) is { } cover && cover.Grocery != null && cover.Grocery == Product(product))
                    return cover.GroceryPrice;
            return 0;
        }

        /// <summary>Host, at the end of the day: whatever still stood in the hall goes into the storeroom.</summary>
        void ServerDeliveryEnds()
        {
            m_Steps.Clear();
            m_DepotForced = false;
            if (Delivery == DeliveryStage.None)
                return;
            if (Delivery != DeliveryStage.Planned)
                DeliveryTextRpc(DepotRules.Ended(m_DeliveryHome, Clerk == ClerkSleep.Awake));
            m_Delivery.Value = (int)DeliveryStage.None;
            m_Clerk.Value = (int)ClerkSleep.Asleep;
            m_NextDeliveryDay = DepotRules.NextDay(Today, Random.value);
            m_DeliveryHome = 0;
        }

        void ServerCaptureDepot(HeistSave save)
        {
            save.Delivery = m_Delivery.Value;
            save.NextDeliveryDay = m_NextDeliveryDay;
            save.DeliveryHome = m_DeliveryHome;
            save.DepotForced = m_DepotForced;
            save.Clerk = m_Clerk.Value;
        }

        void ServerLoadDepot(HeistSave save)
        {
            m_Delivery.Value = save.Delivery;
            m_NextDeliveryDay = save.NextDeliveryDay;
            m_DeliveryHome = save.DeliveryHome;
            m_DepotForced = save.DepotForced;
            m_Clerk.Value = save.Clerk;
            m_EvidenceDay = 0;
            m_Steps.Clear();
            m_DepotShut.Value = DepotNight && !m_DepotForced;
        }

        /// <summary>Host (development menu): tonight, and Ron texts right away.</summary>
        public void ServerDebugDelivery()
        {
            if (IsServer && Delivery is DeliveryStage.None or DeliveryStage.Planned)
                ServerAnnounceDelivery();
        }

        // ================================================================ what everyone sees

        [Rpc(SendTo.Everyone)]
        void DeliveryTextRpc(string text)
        {
            if (GameState.Instance != null)
                UI.PhoneController.PushLocalText("Big Ron", text, GameState.Instance.Now);
        }

        [Rpc(SendTo.Everyone)]
        void DeliveredRpc(int crates) =>
            UI.PhoneController.Toast("The depot is shut", $"{crates} crates of groceries in the hall, and one sleeping clerk.", false);

        [Rpc(SendTo.Everyone)]
        void ForcedRpc(Vector3 at)
        {
            GameAudio.Instance?.PlayAt(SoundId.Whistle, at + Vector3.up);
            if (PlayerHeat.Local != null && Vector3.Distance(PlayerHeat.Local.transform.position, at) < 12f)
                UI.PhoneController.Toast("SCREEEECH!", "The whole street heard that shutter. Officers are coming to look.", true);
        }

        [Rpc(SendTo.Everyone)]
        void StirRpc()
        {
            if (DepotShutter.ClerkNpc is { } clerk)
                UI.SpeechBubbles.Say(clerk, DepotRules.Stirs, 3f);
            if (NearClerk)
                UI.PhoneController.Toast("Shhh!", "Clerk Turnip heard something. Walk, don't run.", true);
        }

        [Rpc(SendTo.Everyone)]
        void BellRpc()
        {
            if (DepotShutter.ClerkNpc is not { } clerk)
                return;
            GameAudio.Instance?.PlayAt(SoundId.Doorbell, clerk.transform.position + Vector3.up);
            UI.SpeechBubbles.Say(clerk, DepotRules.Wakes, 3.5f);
            if (NearClerk)
                UI.PhoneController.Toast("DING DING DING!", "Clerk Turnip is awake and rings the bell. Get out of there!", true);
        }

        static bool NearClerk => PlayerHeat.Local != null && Depot is { } depot && depot && depot.InDepot(PlayerHeat.Local.transform.position);

        [Rpc(SendTo.Everyone)]
        void RationsHomeRpc(Unity.Collections.FixedString64Bytes who, int product, int units, int worth, int rep)
        {
            GameAudio.PlayLocal(SoundId.CashIn);
            UI.PhoneController.Toast("Rations liberated", $"{who} got {Amount(product, units)} home. The co-op wants ${worth} for that (+{rep} rep).", false);
        }
    }
}
