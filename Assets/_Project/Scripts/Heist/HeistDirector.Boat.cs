using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>
    /// The night boat at the Harbour, host-owned. Every few days Captain Brine texts in the afternoon; at seven the boat puts its crates
    /// on the quay. Picking one up pays for it. After curfew a customs officer takes the ones that are still standing on the quay, one
    /// by one. From there on they are crates like any other: carried home and unpacked (<see cref="HeistRules"/>). The rules are in
    /// <see cref="HarbourRules"/>.
    /// </summary>
    public partial class HeistDirector
    {
        const string k_Captain = "Captain Brine";

        readonly NetworkVariable<int> m_Boat = new();

        // Host only. Sold and taken are for the captain's goodbye.
        int m_NextBoatDay, m_BoatSold, m_BoatTaken;
        // The crate the customs officer is on the way to (0: none), since when they are beside it, and when they look for the next one.
        int m_CustomsWants;
        float m_CustomsBeside, m_NextCustoms;

        /// <summary>The boat is at the quay (or on its way in or out: <see cref="Harbour"/> sails it).</summary>
        public static bool NightBoatIn => Ready && Instance.m_Boat.Value == (int)BoatStage.Moored;

        /// <summary>"10 fillets of fish", for a crate with one kind of goods in it.</summary>
        internal static string Amount(int product, int units) => Product(product) is { } goods ? goods.FormatAmount(units) : $"{units} units";

        // ================================================================ host

        void ServerRunBoat()
        {
            if (!ProgressDirector.HarbourOpen || Today <= 0)
                return;
            if (m_NextBoatDay <= 0)
                m_NextBoatDay = HarbourRules.FirstDay(Today);
            var hour = DayRules.HourOfDay(GameState.Instance.Now);
            switch ((BoatStage)m_Boat.Value)
            {
                case BoatStage.None:
                    if (HarbourRules.TimeToText(Today, m_NextBoatDay, hour))
                        ServerAnnounceBoat();
                    break;
                case BoatStage.Expected:
                    if (HarbourRules.TimeToDock(hour))
                        ServerDock();
                    break;
                case BoatStage.Moored:
                    ServerCustoms();
                    break;
            }
        }

        static int CrewSize => Mathf.Max(1, PlayerHeat.All.Count);

        void ServerAnnounceBoat()
        {
            m_Boat.Value = (int)BoatStage.Expected;
            BoatTextRpc(HarbourRules.Coming(Random.Range(0, 1000), HarbourRules.Crates(CrewSize)));
        }

        void ServerDock()
        {
            m_Boat.Value = (int)BoatStage.Moored;
            m_BoatSold = m_BoatTaken = 0;
            m_CustomsWants = 0;
            var state = GameState.Instance;
            var goods = new List<HarbourRules.Goods>();
            for (var i = 0; i < state.Catalog.Products.Count; i++)
            {
                var product = state.Catalog.Products[i];
                if (product != null && ProgressDirector.IsProductAvailable(product)
                    && HarbourRules.Ships(UnitKg(product), product.BuyPrice, product.IsContraband))
                    goods.Add(new HarbourRules.Goods { Product = i, UnitKg = UnitKg(product), Price = product.BuyPrice, Fish = product.Id == "fish" });
            }
            var load = HarbourRules.Load(new System.Random(Random.Range(1, int.MaxValue)), goods, CrewSize);
            for (var i = 0; i < load.Count; i++)
            {
                var id = ++m_LastCrate;
                var fresh = Spoilage.SpoilTimeForNew(state.Now, Product(load[i].Product).ShelfLifeDays, 1f);
                m_Contents[id] = new List<ItemStack> { ItemStack.Create(load[i].Product, load[i].Units, fresh) };
                m_Crates.Add(new CrateState
                {
                    Id = id, Holder = CrateState.Nobody, Position = Harbour.CrateSpot(i), Yaw = i * 47 % 21 - 10f,
                    FromBoat = true, Price = load[i].Price, Product = load[i].Product,
                });
                ServerRecount(m_Crates.Count - 1);
            }
            DockedRpc(load.Count);
        }

        /// <summary>Host: a boat crate is paid for the first time anyone lifts it. False without the cash.</summary>
        bool ServerPay(ref CrateState crate)
        {
            if (crate.Price <= 0)
                return true;
            if (!GameState.Instance.TrySpend(crate.Price))
                return false;
            crate.Price = 0;
            m_BoatSold++;
            return true;
        }

        static OfficerNpc CustomsOfficer()
        {
            foreach (var officer in OfficerNpc.All)
                if (officer != null && officer.IsCustoms)
                    return officer;
            return null;
        }

        /// <summary>After curfew: to the nearest crate on the quay, a good look at it, and it's gone. Then the next one.</summary>
        void ServerCustoms()
        {
            if (!Curfew || Time.time < m_NextCustoms)
                return;
            // Busy with somebody: the crates are safe for as long as that takes.
            var officer = CustomsOfficer();
            if (officer == null || officer.Mode != OfficerMode.Patrol)
            {
                m_CustomsWants = 0;
                return;
            }
            var at = officer.transform.position;
            var index = m_CustomsWants > 0 ? IndexOf(m_CustomsWants) : -1;
            if (index < 0 || !Waiting(m_Crates[index]))
            {
                index = -1;
                for (var i = 0; i < m_Crates.Count; i++)
                    if (Waiting(m_Crates[i]) && (index < 0 || Vector3.Distance(m_Crates[i].Position, at) < Vector3.Distance(m_Crates[index].Position, at)))
                        index = i;
                m_CustomsWants = index < 0 ? 0 : m_Crates[index].Id;
                m_CustomsBeside = 0f;
                if (index < 0)
                    return;
                officer.ServerInvestigate(m_Crates[index].Position);
            }
            if (Vector3.Distance(m_Crates[index].Position, at) > HarbourRules.SeizeReach)
            {
                m_CustomsBeside = 0f;
                if (!officer.IsInvestigating)
                    officer.ServerInvestigate(m_Crates[index].Position);
                return;
            }
            m_CustomsBeside += k_TickSeconds;
            if (m_CustomsBeside < HarbourRules.SeizeSeconds)
                return;
            var taken = m_Crates[index];
            // What the crew had paid for turns up in the Evidence Room; the rest was still the captain's problem.
            if (taken.Price <= 0 && m_Contents.TryGetValue(taken.Id, out var contents))
                ServerRecordSeized(contents.ToArray(), null);
            ServerRemove(index);
            m_BoatTaken++;
            m_CustomsWants = 0;
            m_NextCustoms = Time.time + HarbourRules.RestSeconds;
            var left = 0;
            foreach (var crate in m_Crates)
                if (Waiting(crate))
                    left++;
            CustomsRpc(officer.DisplayName, taken.Position, left);
        }

        static bool Waiting(CrateState crate) => crate.FromBoat && !crate.IsHeld && crate.Units > 0 && Harbour.OnQuay(crate.Position);

        /// <summary>Host, at the end of the day: the boat sails, whether it sold anything or not.</summary>
        void ServerBoatLeaves()
        {
            m_CustomsWants = 0;
            if (m_Boat.Value == (int)BoatStage.None)
                return;
            m_Boat.Value = (int)BoatStage.None;
            m_NextBoatDay = HarbourRules.NextDay(Today, Random.value);
            BoatTextRpc(HarbourRules.Goodbye(m_BoatSold, m_BoatTaken));
            m_BoatSold = m_BoatTaken = 0;
        }

        /// <summary>Host (development menu): the captain texts now. With the boat already expected, it comes in now.</summary>
        public void ServerDebugBoat()
        {
            if (!IsServer)
                return;
            if (m_Boat.Value == (int)BoatStage.None)
                ServerAnnounceBoat();
            else if (m_Boat.Value == (int)BoatStage.Expected)
                ServerDock();
        }

        // ================================================================ what everyone sees

        [Rpc(SendTo.Everyone)]
        void BoatTextRpc(string text)
        {
            if (GameState.Instance != null)
                UI.PhoneController.PushLocalText(k_Captain, text, GameState.Instance.Now);
        }

        [Rpc(SendTo.Everyone)]
        void DockedRpc(int crates) =>
            UI.PhoneController.Toast("The boat is in", $"{crates} crates on the quay at the Harbour. Customs starts at curfew.", false);

        [Rpc(SendTo.Everyone)]
        void CustomsRpc(Unity.Collections.FixedString64Bytes officer, Vector3 at, int left)
        {
            GameAudio.Instance?.PlayAt(SoundId.Whistle, at + Vector3.up);
            UI.PhoneController.Toast("Customs took a crate", $"{officer} found one on the quay. {(left == 0 ? "That was the last one." : $"{left} still standing there.")}", true);
        }

        [Rpc(SendTo.Everyone)]
        void LandedRpc(Unity.Collections.FixedString64Bytes who, int product, int units, int rep)
        {
            GameAudio.PlayLocal(SoundId.CashIn);
            UI.PhoneController.Toast("Landed", $"{who} got a crate home from the boat: {Amount(product, units)} (+{rep} rep).", false);
        }
    }
}
