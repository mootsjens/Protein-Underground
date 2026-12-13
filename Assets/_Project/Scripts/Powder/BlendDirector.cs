using System;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    public enum BlendAnswer : byte
    {
        /// <summary>The blender is yours: the view may open.</summary>
        Started,
        /// <summary>The milk is in and the licence paid: switch it on.</summary>
        MilkIn,
        /// <summary>Tubs in the backpack (value = tubs, grade = how good).</summary>
        Made,
        /// <summary>The session is over (left, wandered off, searched, or the day ended).</summary>
        Ended,
        InUse,
        Busy,
        TooFar,
        NeedMilk,
        NoCash,
        NoRoom,
        TooFast,
        Invalid,
    }

    /// <summary>Who can hear the blender right now.</summary>
    public enum BlendNoise : byte
    {
        Quiet,
        /// <summary>It's after curfew: the neighbours are complaining.</summary>
        Neighbours,
        /// <summary>An officer hears it.</summary>
        Officer,
    }

    /// <summary>
    /// Homemade protein powder (0.1.23), owned by the host: who is at the blender, the milk that goes in and the tubs that come
    /// out, the noise and who hears it, and the crew's brand. Clients play the hands-on job locally
    /// (<see cref="UI.BlendSession"/>) and only send requests; the rules are in <see cref="BlendRules"/>.
    /// </summary>
    public class BlendDirector : NetworkBehaviour
    {
        const ulong k_Free = ulong.MaxValue;
        const float k_TickSeconds = 0.5f;

        [SerializeField] BlendSettings m_Settings;
        [SerializeField] ProductDefinition m_Milk;
        [SerializeField] ProductDefinition m_Powder;
        [SerializeField] BlenderStation m_Station;

        readonly NetworkVariable<ulong> m_User = new NetworkVariable<ulong>(k_Free);
        readonly NetworkVariable<bool> m_Motor = new NetworkVariable<bool>();
        readonly NetworkVariable<BlendNoise> m_Noise = new NetworkVariable<BlendNoise>();
        readonly NetworkVariable<int> m_Flavour = new NetworkVariable<int>();
        readonly NetworkVariable<FixedString128Bytes> m_Brand = new NetworkVariable<FixedString128Bytes>();
        readonly NetworkVariable<int> m_TubsMade = new NetworkVariable<int>();

        // Host only.
        bool m_MilkIn;
        float m_MilkInAt;
        float m_NextTick;

        public static BlendDirector Instance { get; private set; }

        /// <summary>The brand, the flavour or who is blending changed. Fires on every machine.</summary>
        public static event Action Changed;
        /// <summary>The host's answer to this player (answer, tubs, grade).</summary>
        public static event Action<BlendAnswer, int, int> Answered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Changed = null;
            Answered = null;
        }

        public BlendSettings Settings => m_Settings;
        public ProductDefinition Milk => m_Milk;
        public ProductDefinition Powder => m_Powder;
        public ulong? User => m_User.Value != k_Free ? m_User.Value : (ulong?)null;
        public bool MotorRunning => m_Motor.Value;
        public BlendNoise Noise => m_Noise.Value;
        public int FlavourIndex => m_Flavour.Value;
        public PowderFlavour Flavour => m_Settings != null && m_Settings.Flavours.Length > 0
            ? m_Settings.Flavours[BlendRules.CleanFlavour(m_Flavour.Value, m_Settings)] : null;
        public string Brand => m_Brand.Value.Length > 0 ? m_Brand.Value.ToString() : m_Settings != null ? m_Settings.DefaultBrand : string.Empty;
        public int TubsMade => m_TubsMade.Value;
        /// <summary>What the Blender Licensing Law charges for a batch right now.</summary>
        public int Licence => BlendRules.Licence(Regime.RegimeDirector.Modifiers.PackFeePerStack, m_Settings);

        // ================================================================ asked by the rest of the game

        static bool Ready => Instance != null && Instance.IsSpawned && Instance.m_Settings != null;

        public static bool IsHomemade(ProductDefinition product) => product != null && Instance != null && product == Instance.m_Powder;

        /// <summary>Whether this player is at the blender (an officer who walks in on it needs no second look).</summary>
        public static bool IsBlending(ulong clientId) => Ready && Instance.m_User.Value == clientId;

        /// <summary>What the grade and the flavour add to (or take off) the agreed price; 0 for everything else.</summary>
        public static int PriceChange(ProductDefinition product, int price, int grade) =>
            Ready && IsHomemade(product) ? BlendRules.PriceChange(price, grade, Instance.Flavour, Instance.m_Settings) : 0;

        /// <summary>Heat from selling this product, with the flavour's smell in it.</summary>
        public static float HeatWeight(ProductDefinition product) => product == null ? 1f
            : product.HeatWeight * (Ready && IsHomemade(product) && Instance.Flavour != null ? Instance.Flavour.HeatMultiplier : 1f);

        // ================================================================ life cycle

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_User.OnValueChanged += OnUserChanged;
            m_Flavour.OnValueChanged += OnFlavourChanged;
            m_Brand.OnValueChanged += OnBrandChanged;
            if (IsServer)
                ServerLoad(null);
            ApplyBrand();
        }

        public override void OnNetworkDespawn()
        {
            m_User.OnValueChanged -= OnUserChanged;
            m_Flavour.OnValueChanged -= OnFlavourChanged;
            m_Brand.OnValueChanged -= OnBrandChanged;
            if (m_Powder != null)
                m_Powder.Brand = null;
            if (Instance == this)
                Instance = null;
        }

        void OnUserChanged(ulong previous, ulong current) => Changed?.Invoke();
        void OnFlavourChanged(int previous, int current) => Changed?.Invoke();
        void OnBrandChanged(FixedString128Bytes previous, FixedString128Bytes current) => ApplyBrand();

        /// <summary>Every machine: the product goes by the crew's name for it everywhere.</summary>
        void ApplyBrand()
        {
            if (m_Powder != null)
                m_Powder.Brand = m_Settings != null && Brand != m_Settings.DefaultBrand ? Brand : null;
            Changed?.Invoke();
        }

        // ================================================================ requests (clients)

        public void RequestStart() => StartRpc();
        public void RequestMilkIn() => MilkInRpc();
        public void RequestMotor(bool on) => MotorRpc(on);
        public void RequestFinish(int score) => FinishRpc(score);
        public void RequestEnd() => EndRpc();
        public void RequestBrand(string brand, int flavour) =>
            BrandRpc(BlendRules.CleanName(brand, m_Settings != null ? m_Settings.DefaultBrand : "Powder"), flavour);

        [Rpc(SendTo.Server)]
        void StartRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            Answer(sender, ServerStart(sender));
        }

        [Rpc(SendTo.Server)]
        void MilkInRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            Answer(sender, ServerMilkIn(sender));
        }

        [Rpc(SendTo.Server)]
        void MotorRpc(bool on, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == m_User.Value)
                m_Motor.Value = on && m_MilkIn;
        }

        [Rpc(SendTo.Server)]
        void FinishRpc(int score, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            score = Mathf.Clamp(score, 1, 100);
            var answer = ServerFinish(sender, score, out var tubs);
            Answer(sender, answer, tubs, score);
        }

        [Rpc(SendTo.Server)]
        void EndRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == m_User.Value)
                ServerEnd();
        }

        [Rpc(SendTo.Server)]
        void BrandRpc(FixedString128Bytes brand, int flavour)
        {
            if (m_Settings == null || !Progress.ProgressDirector.Has(Progress.UpgradeEffect.Blender))
                return;
            m_Brand.Value = BlendRules.CleanName(brand.ToString(), m_Settings.DefaultBrand); // never trust the client's text
            m_Flavour.Value = BlendRules.CleanFlavour(flavour, m_Settings);
        }

        void Answer(ulong clientId, BlendAnswer answer, int tubs = 0, int grade = 0) =>
            AnswerRpc(answer, tubs, grade, RpcTarget.Single(clientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(BlendAnswer answer, int tubs, int grade, RpcParams rpcParams) => Answered?.Invoke(answer, tubs, grade);

        [Rpc(SendTo.Everyone)]
        void FirstBatchRpc()
        {
            if (GameState.Instance != null && m_Settings != null)
                UI.PhoneController.PushLocalText("Big Ron", m_Settings.FirstBatchText, GameState.Instance.Now);
        }

        // ================================================================ host

        bool AtBlender(ulong clientId) =>
            m_Station != null && m_Station.Usable && InteractionRules.IsClientInRange(NetworkManager, clientId, m_Station.transform.position);

        InventoryContainer Backpack(ulong clientId) =>
            NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                ? HeatDirector.FindBackpack(client.PlayerObject) : null;

        BlendAnswer ServerStart(ulong sender)
        {
            var state = GameState.Instance;
            var player = HeatDirector.FindPlayer(sender);
            var backpack = Backpack(sender);
            if (state == null || player == null || backpack == null || m_Settings == null)
                return BlendAnswer.Invalid;
            if (!AtBlender(sender))
                return BlendAnswer.TooFar;
            if (player.IsBusy || (DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsWrapping(sender)))
                return BlendAnswer.Busy;
            if (m_User.Value != k_Free)
                return m_User.Value == sender ? BlendAnswer.Busy : BlendAnswer.InUse;
            if (Sales.SalesRules.CountFresh(backpack.Snapshot(), state.Catalog.IndexOf(m_Milk), state.Now) < m_Settings.MilkPerBatch)
                return BlendAnswer.NeedMilk;
            m_MilkIn = false;
            m_User.Value = sender;
            return BlendAnswer.Started;
        }

        BlendAnswer ServerMilkIn(ulong sender)
        {
            var state = GameState.Instance;
            var backpack = Backpack(sender);
            if (m_User.Value != sender || m_MilkIn || state == null || backpack == null)
                return BlendAnswer.Invalid;
            if (!AtBlender(sender))
                return BlendAnswer.TooFar;
            var slots = backpack.Snapshot();
            if (!BlendRules.TryTakeMilk(slots, state.Catalog.IndexOf(m_Milk), m_Settings.MilkPerBatch, state.Now))
                return BlendAnswer.NeedMilk;
            if (!BlendRules.WillFit(slots, state.Catalog.IndexOf(m_Powder), state.Now, state.Catalog, backpack.UsableSlots, m_Settings))
                return BlendAnswer.NoRoom;
            if (!state.TrySpend(Licence))
                return BlendAnswer.NoCash;
            backpack.ServerApply(slots);
            m_MilkIn = true;
            m_MilkInAt = Time.time;
            return BlendAnswer.MilkIn;
        }

        BlendAnswer ServerFinish(ulong sender, int score, out int tubs)
        {
            tubs = 0;
            var state = GameState.Instance;
            var backpack = Backpack(sender);
            if (m_User.Value != sender || !m_MilkIn || state == null || backpack == null)
                return BlendAnswer.Invalid;
            if (!AtBlender(sender))
                return BlendAnswer.TooFar;
            if (Time.time - m_MilkInAt < m_Settings.MinBatchSeconds)
                return BlendAnswer.TooFast;
            var made = BlendRules.Tubs(score, m_Settings);
            var slots = backpack.Snapshot();
            var spoilAt = Spoilage.SpoilTimeForNew(state.Now, m_Powder.ShelfLifeDays, backpack.SpoilRate);
            if (!InventoryRules.TryAdd(slots, state.Catalog.IndexOf(m_Powder), made, spoilAt, state.Now, state.Catalog, 0,
                    backpack.UsableSlots, 0, score))
                return BlendAnswer.NoRoom;
            backpack.ServerApply(slots);
            m_MilkIn = false;
            m_Motor.Value = false;
            m_Noise.Value = BlendNoise.Quiet;
            tubs = made;
            var first = m_TubsMade.Value == 0;
            m_TubsMade.Value += made;
            if (first)
                FirstBatchRpc();
            return BlendAnswer.Made;
        }

        void ServerEnd()
        {
            var user = m_User.Value;
            m_User.Value = k_Free;
            m_Motor.Value = false;
            m_Noise.Value = BlendNoise.Quiet;
            m_MilkIn = false; // milk already in the jug is wasted
            if (user != k_Free && NetworkManager.ConnectedClients.ContainsKey(user))
                Answer(user, BlendAnswer.Ended);
        }

        void Update()
        {
            if (!IsServer || !IsSpawned || m_User.Value == k_Free || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            var player = HeatDirector.FindPlayer(m_User.Value);
            if (player == null || player.IsBusy || !NetworkManager.ConnectedClients.ContainsKey(m_User.Value) || !AtBlender(m_User.Value))
            {
                ServerEnd();
                return;
            }
            m_Noise.Value = m_Motor.Value ? ServerMakeNoise(player) : BlendNoise.Quiet;
        }

        /// <summary>The motor ran for a tick: officers in earshot come looking, and after curfew the whole street complains.</summary>
        BlendNoise ServerMakeNoise(PlayerHeat player)
        {
            var days = Days.DayDirector.Instance;
            var curfew = days != null && days.IsCurfewNow;
            var heard = false;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || officer.Mode != OfficerMode.Patrol
                    || !BlendRules.Hears(officer.transform.position, m_Station.transform.position, curfew, m_Settings))
                    continue;
                heard = true;
                officer.ServerAddSuspicion(player.OwnerClientId, m_Settings.SuspicionPerSecond * k_TickSeconds);
            }
            var heat = HeatDirector.Instance;
            if (heard)
                heat?.ServerAddHeat(player, m_Settings.HeatPerSecond * k_TickSeconds);
            if (curfew)
                heat?.ServerAddDistrictHeat(m_Settings.CurfewDistrictHeatPerSecond * k_TickSeconds);
            return heard ? BlendNoise.Officer : curfew ? BlendNoise.Neighbours : BlendNoise.Quiet;
        }

        // ================================================================ saving (host)

        public void ServerCapture(Days.SaveData data)
        {
            data.PowderBrand = Brand;
            data.PowderFlavour = m_Flavour.Value;
            data.PowderTubsMade = m_TubsMade.Value;
        }

        /// <summary>Host: the saved brand (version 12); null or an older save starts with the plain label.</summary>
        public void ServerLoad(Days.SaveData data)
        {
            if (!IsServer || m_Settings == null)
                return;
            if (m_User.Value != k_Free)
                ServerEnd();
            m_Brand.Value = BlendRules.CleanName(data?.PowderBrand, m_Settings.DefaultBrand);
            m_Flavour.Value = BlendRules.CleanFlavour(data?.PowderFlavour ?? 0, m_Settings);
            m_TubsMade.Value = Math.Max(0, data?.PowderTubsMade ?? 0);
        }
    }
}
