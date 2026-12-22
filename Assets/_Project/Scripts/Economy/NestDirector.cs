using System.Collections.Generic;
using ProteinUnderground.Law;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Host-owned: which nests have eggs (<see cref="NestRules"/>), shared by the whole crew. The nests themselves are part of the
    /// generated farm and park (<see cref="EggNest"/>) and ask this director.
    /// </summary>
    public class NestDirector : NetworkBehaviour
    {
        const string k_Eggs = "eggs";

        // Per nest: the first day it has eggs again.
        NetworkList<int> m_ReadyDay;

        public static NestDirector Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            m_ReadyDay = new NetworkList<int>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer)
                return;
            while (m_ReadyDay.Count < NestRules.Count)
                m_ReadyDay.Add(0);
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        public bool HasEggs(int nest) => IsSpawned && GameState.Instance != null && nest >= 0 && nest < m_ReadyDay.Count
                                         && NestRules.Ready(GameState.Instance.Day, m_ReadyDay[nest]);

        public void RequestTake(int nest) => TakeRpc(nest);

        [Rpc(SendTo.Server)]
        void TakeRpc(int nest, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var answer = ServerTake(sender, nest);
            AnswerRpc(answer, nest, RpcTarget.Single(sender, RpcTargetUse.Temp));
            if (answer == NestAnswer.Taken)
                TakenRpc(nest);
        }

        NestAnswer ServerTake(ulong sender, int nest)
        {
            var state = GameState.Instance;
            var spot = EggNest.Find(nest);
            if (state == null || state.Catalog == null || spot == null || nest < 0 || nest >= m_ReadyDay.Count)
                return NestAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, spot.transform.position))
                return NestAnswer.TooFar;
            if (!HasEggs(nest))
                return NestAnswer.Empty;
            var eggs = state.Catalog.Products.Find(p => p != null && p.Id == k_Eggs);
            var backpack = NetworkManager.ConnectedClients.TryGetValue(sender, out var client) && client.PlayerObject != null
                ? HeatDirector.FindBackpack(client.PlayerObject) : null;
            if (eggs == null || backpack == null)
                return NestAnswer.Invalid;
            var slots = backpack.Snapshot();
            if (!InventoryRules.TryAdd(slots, state.Catalog.IndexOf(eggs), NestRules.Dozens,
                    Spoilage.SpoilTimeForNew(state.Now, eggs.ShelfLifeDays, backpack.SpoilRate), state.Now, state.Catalog, 0, backpack.UsableSlots))
                return NestAnswer.NoRoom;
            backpack.ServerApply(slots);
            m_ReadyDay[nest] = NestRules.NextDay(state.Day, nest);
            // The park is public, and the ducks are on the payroll. Out at the farm nobody is looking.
            if (nest == EggNest.DuckNest)
                SalesDirector.ServerMarkAct(sender, IllegalAct.RobbingNest);
            return NestAnswer.Taken;
        }

        [Rpc(SendTo.Everyone)]
        void TakenRpc(int nest)
        {
            var spot = EggNest.Find(nest);
            if (spot != null)
                Flock.Alarm(spot.transform.position);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(NestAnswer answer, int nest, RpcParams rpcParams)
        {
            var ducks = nest == EggNest.DuckNest;
            Audio.GameAudio.PlayLocal(answer == NestAnswer.Taken ? Audio.SoundId.CashOut : Audio.SoundId.DealFailed);
            switch (answer)
            {
                case NestAnswer.Taken:
                    UI.PhoneController.Toast(ducks ? "Theft of state property" : "Fresh from the source", ducks
                        ? "A dozen eggs, still warm. The ducks are telling everyone. Get out of sight!"
                        : "A dozen eggs. Edda pretends not to count them.", ducks);
                    break;
                case NestAnswer.NoRoom:
                    UI.PhoneController.Toast("Backpack full", "No room for a dozen eggs, and you're not putting them in your pockets.", true);
                    break;
                case NestAnswer.Empty:
                    UI.PhoneController.Toast("Empty nest", "Somebody was here before you.", true);
                    break;
                case NestAnswer.TooFar:
                    UI.PhoneController.Toast("Too far", "Get closer to the nest.", true);
                    break;
            }
        }

        // ================================================================ saves

        public void ServerCapture(Days.SaveData data)
        {
            data.NestReady = new List<int>();
            foreach (var day in m_ReadyDay)
                data.NestReady.Add(day);
        }

        /// <summary>Host: nests an older save doesn't know are full.</summary>
        public void ServerLoad(Days.SaveData data)
        {
            if (!IsServer)
                return;
            m_ReadyDay.Clear();
            for (var i = 0; i < NestRules.Count; i++)
                m_ReadyDay.Add(data.NestReady != null && i < data.NestReady.Count ? data.NestReady[i] : 0);
        }
    }
}
