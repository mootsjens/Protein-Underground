using ProteinUnderground.Audio;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.UI;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.World
{
    public enum SewerAnswer { Invalid, TooFar, Climbed, Opened, Rusted, TooDeep, HandsFull, Strained, NothingThere, NoRoom }

    /// <summary>
    /// Host-owned: whether the crew knows about the Sewers, which grates are open and when the strainer was last emptied. The place
    /// itself is generated (<see cref="Sewers"/>) and the water follows the weather (<see cref="SewerRules"/>).
    /// </summary>
    public class SewerDirector : NetworkBehaviour
    {
        const float k_Tick = .5f;
        const string k_Whey = "whey";

        readonly NetworkVariable<bool> m_Known = new();
        readonly NetworkVariable<int> m_Grates = new();
        readonly NetworkVariable<int> m_StrainerDay = new();
        readonly NetworkVariable<double> m_BurstAt = new(-1000);

        readonly Dictionary<ulong, Vector3> m_Was = new();
        readonly Dictionary<ulong, float> m_Swept = new();
        float m_NextTick, m_NextNoise;
        bool m_Warned;

        public static SewerDirector Instance { get; private set; }
        static bool Ready => Instance != null && Instance.IsSpawned && GameState.Instance != null;

        public static bool Known => Ready && Instance.m_Known.Value;
        public static bool IsOpen(int grate) => Known && SewerRules.IsOpen(Instance.m_Grates.Value, grate);
        public static bool StrainerFull => Known && SewerRules.StrainerFull(GameState.Instance.Day, Instance.m_StrainerDay.Value);

        /// <summary>Water in the channel now (metres). The same on every machine.</summary>
        public static float Water => !Ready ? SewerRules.DryWater
            : Mathf.Max(SewerRules.Water(GameState.Instance.Now), SewerRules.Burst((GameState.Instance.Now - Instance.m_BurstAt.Value) * 24));

        public static bool InspectorOnDuty => Known && SewerRules.InspectorOnShift(DayRules.HourOfDay(GameState.Instance.Now), Water);

        void Awake() => Instance = this;
        public override void OnNetworkSpawn() => Instance = this;

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        // ================================================================ requests

        public void RequestGrate(int grate, bool below) => GrateRpc(grate, below);
        public void RequestStrainer() => StrainerRpc();

        [Rpc(SendTo.Server)]
        void GrateRpc(int grate, bool below, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            AnswerRpc(ServerUseGrate(sender, grate, below), grate, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        PlayerHeat Free(ulong sender)
        {
            foreach (var player in PlayerHeat.All)
                if (player != null && player.IsSpawned && player.OwnerClientId == sender)
                    return player.IsBusy || player.IsHidden ? null : player;
            return null;
        }

        SewerAnswer ServerUseGrate(ulong sender, int grate, bool below)
        {
            var player = Free(sender);
            if (player == null || !m_Known.Value || grate < 0 || grate >= Sewers.Grates.Length)
                return SewerAnswer.Invalid;
            var at = below ? Sewers.LadderPoint(grate) : Sewers.GratePoint(grate);
            if (SewerRules.Below(player.transform.position) != below || !InteractionRules.IsClientInRange(NetworkManager, sender, at))
                return SewerAnswer.TooFar;
            if (Heist.HeistDirector.Carrying(player))
                return SewerAnswer.HandsFull;
            var open = SewerRules.IsOpen(m_Grates.Value, grate);
            if (below && !open)
            {
                m_Grates.Value = SewerRules.Open(m_Grates.Value, grate);
                OpenedRpc(grate, player.DisplayName);
                return SewerAnswer.Opened;
            }
            if (!open)
                return SewerAnswer.Rusted;
            if (!below && Water >= SewerRules.TooDeep)
                return SewerAnswer.TooDeep;
            if (below)
                player.TeleportRpc(Sewers.TopExit(grate), Sewers.TopYaw(grate));
            else
                player.TeleportRpc(Sewers.LadderFoot(grate), Sewers.FootYaw(grate));
            m_Was.Remove(sender);
            return SewerAnswer.Climbed;
        }

        [Rpc(SendTo.Server)]
        void StrainerRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            AnswerRpc(ServerEmptyStrainer(sender), 0, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        SewerAnswer ServerEmptyStrainer(ulong sender)
        {
            var state = GameState.Instance;
            var player = Free(sender);
            if (player == null || state == null || state.Catalog == null)
                return SewerAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, Sewers.StrainerPoint) || !SewerRules.Below(player.transform.position))
                return SewerAnswer.TooFar;
            if (!StrainerFull)
                return SewerAnswer.NothingThere;
            var whey = state.Catalog.Products.Find(p => p != null && p.Id == k_Whey);
            var backpack = HeatDirector.FindBackpack(player.NetworkObject);
            if (whey == null || backpack == null)
                return SewerAnswer.Invalid;
            var slots = backpack.Snapshot();
            if (!InventoryRules.TryAdd(slots, state.Catalog.IndexOf(whey), SewerRules.Tubs(state.Day),
                    Spoilage.SpoilTimeForNew(state.Now, whey.ShelfLifeDays, backpack.SpoilRate), state.Now, state.Catalog, 0, backpack.UsableSlots))
                return SewerAnswer.NoRoom;
            backpack.ServerApply(slots);
            m_StrainerDay.Value = state.Day;
            return SewerAnswer.Strained;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(SewerAnswer answer, int grate, RpcParams rpcParams)
        {
            var good = answer is SewerAnswer.Climbed or SewerAnswer.Opened or SewerAnswer.Strained;
            if (answer != SewerAnswer.Invalid)
                GameAudio.PlayLocal(answer == SewerAnswer.Strained ? SoundId.CashOut : good ? SoundId.Knock : SoundId.DealFailed);
            switch (answer)
            {
                case SewerAnswer.Rusted:
                    PhoneController.Toast("Rusted shut", "It won't move from up here. Somebody has to push it open from below.", true);
                    break;
                case SewerAnswer.TooDeep:
                    PhoneController.Toast("Flooded", "You'd be at sea by lunch. Wait until the rain has drained away.", true);
                    break;
                case SewerAnswer.HandsFull:
                    PhoneController.Toast("Hands full", "Nobody climbs a ladder with a crate. Not twice.", true);
                    break;
                case SewerAnswer.Strained:
                    PhoneController.Toast("Down the drain, into the bag", "Sealed whey. Somebody panicked when the Ministry knocked.", false);
                    break;
                case SewerAnswer.NothingThere:
                    PhoneController.Toast("The strainer", "Lettuce. Only lettuce. Look again tomorrow.", true);
                    break;
                case SewerAnswer.NoRoom:
                    PhoneController.Toast("Backpack full", "There's whey in the strainer and no room for it in your bag. Tragic.", true);
                    break;
                case SewerAnswer.TooFar:
                    PhoneController.Toast("Too far", "Get a bit closer.", true);
                    break;
            }
        }

        [Rpc(SendTo.Everyone)]
        void OpenedRpc(int grate, string by)
        {
            if (grate >= 0 && grate < Sewers.Grates.Length)
                PhoneController.Toast("A grate is open", $"{by} opened the grate {Sewers.Grates[grate].Where}. It stays open, and it's on the map.", false);
        }

        [Rpc(SendTo.Everyone)]
        void FoundRpc() => PhoneController.PushLocalText("Big Ron",
            "Hustler! Then you're old enough to know. Behind the lock-up there's a loose sewer grate. The tunnels go under the wall, "
            + "so no checkpoint. The other grates only open from below. There's an inspector, so stay dry and stay quiet. And when it pours, get out.",
            GameState.Instance != null ? GameState.Instance.Now : 0.0);

        [Rpc(SendTo.SpecifiedInParams)]
        void SweptRpc(int lost, RpcParams rpcParams)
        {
            GameAudio.PlayLocal(SoundId.DealFailed);
            PhoneController.Toast("Flushed", "The flood spat you out by the road to Edda's. "
                + (lost > 0 ? $"{lost} item{(lost == 1 ? "" : "s")} from your backpack went on without you." : "At least your bag was empty."), true);
        }

        // ================================================================ every moment

        void Update()
        {
            if (!Ready)
                return;
            WarnLocal();
            if (!IsServer || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_Tick;
            if (!m_Known.Value)
            {
                var progress = ProgressDirector.Instance;
                if (progress == null || !progress.IsSpawned || progress.Rank < SewerRules.Rank)
                    return;
                m_Grates.Value = SewerRules.Clean(m_Grates.Value);
                m_Known.Value = true;
                FoundRpc();
            }
            var water = Water;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned)
                    continue;
                var id = player.OwnerClientId;
                var at = player.transform.position;
                var moved = m_Was.TryGetValue(id, out var was) ? (at - was).magnitude : 0f;
                m_Was[id] = at;
                if (!SewerRules.Below(at) || player.IsBusy)
                    continue;
                if (SewerRules.Sweeps(at, water))
                    ServerSweep(player);
                else if (moved > .6f && SewerRules.Depth(at, water) > .05f && player.TryGetComponent<FirstPersonController>(out var body) && !body.IsCrouching)
                    ServerSplash(at);
            }
        }

        /// <summary>Host: out at the road, minus a quarter of the bag. The water opens that grate if nobody had.</summary>
        void ServerSweep(PlayerHeat player)
        {
            var id = player.OwnerClientId;
            if (m_Swept.TryGetValue(id, out var until) && Time.time < until)
                return; // on the way out already
            m_Swept[id] = Time.time + 5f;
            var lost = 0;
            var backpack = HeatDirector.FindBackpack(player.NetworkObject);
            if (backpack != null)
            {
                var slots = backpack.Snapshot();
                lost = SewerRules.WashAway(slots);
                backpack.ServerApply(slots);
            }
            if (!SewerRules.IsOpen(m_Grates.Value, Sewers.Outfall))
                m_Grates.Value = SewerRules.Open(m_Grates.Value, Sewers.Outfall);
            player.TeleportRpc(Sewers.TopExit(Sewers.Outfall), Sewers.TopYaw(Sewers.Outfall));
            m_Was.Remove(id);
            SweptRpc(lost, RpcTarget.Single(id, RpcTargetUse.Temp));
        }

        /// <summary>Host: somebody walks through the water. The inspector comes to see who.</summary>
        void ServerSplash(Vector3 at)
        {
            if (Time.time < m_NextNoise)
                return;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || !officer.IsSewerInspector || !officer.IsOnDuty || officer.IsInvestigating
                    || Vector3.Distance(officer.transform.position, at) > SewerRules.SplashRange)
                    continue;
                officer.ServerInvestigate(at);
                m_NextNoise = Time.time + 6f;
            }
        }

        void WarnLocal()
        {
            var player = FirstPersonController.Local;
            var water = Water;
            if (water < SewerRules.Rising * .8f || !player || !SewerRules.Below(player.transform.position))
            {
                if (water < SewerRules.Rising * .8f)
                    m_Warned = false;
                return;
            }
            if (m_Warned || water < SewerRules.Rising)
                return;
            m_Warned = true;
            PhoneController.Toast("The water is rising", "Find a ladder, or wait it out in the pump room. The floor is higher there.", true);
        }

        // ================================================================ saves and the development menu

        public void ServerCapture(SaveData data)
        {
            data.SewersKnown = m_Known.Value;
            data.SewerGrates = m_Grates.Value;
            data.StrainerDay = m_StrainerDay.Value;
        }

        /// <summary>Host: a crew that is already Hustler in an older save hears about it right after loading.</summary>
        public void ServerLoad(SaveData data)
        {
            if (!IsServer || data == null)
                return;
            m_Known.Value = data.SewersKnown;
            m_Grates.Value = data.SewersKnown ? SewerRules.Clean(data.SewerGrates) : 0;
            m_StrainerDay.Value = data.StrainerDay;
            m_BurstAt.Value = -1000;
            m_Was.Clear();
            m_Swept.Clear();
        }

        public void ServerDebugFlood()
        {
            if (IsServer && GameState.Instance != null)
                m_BurstAt.Value = GameState.Instance.Now;
        }

        public void ServerDebugOpenAll()
        {
            if (!IsServer)
                return;
            m_Known.Value = true;
            m_Grates.Value = (1 << Sewers.Grates.Length) - 1;
        }

        public void ServerDebugGoDown(PlayerHeat player)
        {
            if (!IsServer || player == null)
                return;
            m_Grates.Value = SewerRules.Clean(m_Grates.Value);
            m_Known.Value = true;
            player.TeleportRpc(Sewers.LadderFoot(0), Sewers.FootYaw(0));
        }
    }
}
