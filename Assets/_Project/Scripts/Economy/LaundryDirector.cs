using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Host-owned state of the Suds &amp; Duds laundrette (<see cref="LaundryRules"/>): what is in each washing machine and how much went
    /// through them today. The machines themselves are part of the generated building (<see cref="WashingMachine"/>) and ask this
    /// director for everything.
    /// </summary>
    public class LaundryDirector : NetworkBehaviour
    {
        [Tooltip("Washing machines in the laundrette. The building has this many; keep them the same.")]
        [SerializeField, Min(1)] int m_Machines = 4;
        [Tooltip("Most dirty cash in one wash.")]
        [SerializeField, Min(1)] int m_MaxLoad = 250;
        [Tooltip("Wanda's cut of every wash (0.15 = 15%).")]
        [SerializeField, Range(0f, 1f)] float m_Cut = 0.15f;
        [Tooltip("Game hours a wash takes.")]
        [SerializeField, Min(0f)] float m_WashHours = 2f;
        [Tooltip("Dirty cash the laundrette can plausibly take in a day before the Ministry notices.")]
        [SerializeField, Min(0)] int m_DailyLimit = 600;
        [Tooltip("Above the daily limit: one point of district heat per this many dollars washed.")]
        [SerializeField, Min(1f)] float m_DollarsPerHeat = 20f;

        NetworkList<LaundryLoad> m_Loads;
        readonly NetworkVariable<int> m_Day = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_WashedToday = new NetworkVariable<int>();

        public static LaundryDirector Instance { get; private set; }

        public int Machines => m_Machines;
        public int MaxLoad => m_MaxLoad;
        public float Cut => m_Cut;
        public float WashHours => m_WashHours;
        public int DailyLimit => m_DailyLimit;
        /// <summary>Dirty cash washed today, on every peer.</summary>
        public int WashedToday => GameState.Instance != null && m_Day.Value == GameState.Instance.Day ? m_WashedToday.Value : 0;

        /// <summary>Host: a wash went in or came out (for the playtest log).</summary>
        public event System.Action<int, int> ServerWashed;

        void Awake()
        {
            Instance = this;
            m_Loads = new NetworkList<LaundryLoad>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
                ServerResize();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void ServerResize()
        {
            while (m_Loads.Count < m_Machines)
                m_Loads.Add(default);
            while (m_Loads.Count > m_Machines)
                m_Loads.RemoveAt(m_Loads.Count - 1);
        }

        public LaundryLoad Load(int machine) => m_Loads != null && machine >= 0 && machine < m_Loads.Count ? m_Loads[machine] : default;

        public MachineState State(int machine) =>
            LaundryRules.State(Load(machine), GameState.Instance != null ? GameState.Instance.Now : 0);

        public void RequestUse(int machine) => UseRpc(machine);

        [Rpc(SendTo.Server)]
        void UseRpc(int machine, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var answer = ServerUse(sender, machine, out var amount, out var heat);
            AnswerRpc(answer, amount, heat, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        LaundryAnswer ServerUse(ulong sender, int machine, out int amount, out bool heat)
        {
            amount = 0;
            heat = false;
            var state = GameState.Instance;
            if (state == null || m_Loads == null || machine < 0 || machine >= m_Loads.Count)
                return LaundryAnswer.Invalid;
            var spot = WashingMachine.Find(machine);
            if (spot != null && !InteractionRules.IsClientInRange(NetworkManager, sender, spot.transform.position))
                return LaundryAnswer.TooFar;
            var load = m_Loads[machine];
            switch (LaundryRules.State(load, state.Now))
            {
                case MachineState.Washing:
                    return LaundryAnswer.StillWashing;
                case MachineState.Done:
                    amount = LaundryRules.CleanFrom(load.Dirty, m_Cut);
                    state.AddClean(amount);
                    m_Loads[machine] = default;
                    ServerWashed?.Invoke(0, amount);
                    return LaundryAnswer.Collected;
            }
            amount = state.TakeCash(LaundryRules.LoadSize(state.Cash, m_MaxLoad));
            if (amount <= 0)
                return LaundryAnswer.NoCash;
            if (m_Day.Value != state.Day)
            {
                m_Day.Value = state.Day;
                m_WashedToday.Value = 0;
            }
            var extra = LaundryRules.OverLimitHeat(m_WashedToday.Value, amount, m_DailyLimit, m_DollarsPerHeat);
            m_WashedToday.Value += amount;
            m_Loads[machine] = new LaundryLoad { Dirty = amount, ReadyAt = LaundryRules.ReadyAt(state.Now, m_WashHours) };
            if (extra > 0f && Law.HeatDirector.Instance != null)
            {
                Law.HeatDirector.Instance.ServerAddDistrictHeat(extra);
                heat = true;
            }
            ServerWashed?.Invoke(amount, 0);
            return LaundryAnswer.Loaded;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(LaundryAnswer answer, int amount, bool heat, RpcParams rpcParams)
        {
            switch (answer)
            {
                case LaundryAnswer.Loaded:
                    UI.PhoneController.Toast("Spin cycle", heat
                        ? $"${amount} of dirty cash is in. \"That's more than this place takes in a week, love. The Ministry reads my books, you know.\""
                        : $"${amount} of dirty cash is in. Back clean in {m_WashHours:0.#} hours, less Wanda's {m_Cut * 100f:0}%.", heat);
                    break;
                case LaundryAnswer.Collected:
                    UI.PhoneController.Toast("Fresh and clean", $"+${amount} on the crew's NutriPay card, as laundrette takings.", false);
                    break;
                case LaundryAnswer.StillWashing:
                    UI.PhoneController.Toast("Still spinning", "Wanda slaps your hand. \"You don't open a machine mid-cycle.\"", true);
                    break;
                case LaundryAnswer.NoCash:
                    UI.PhoneController.Toast("Nothing to wash", "The crew has no dirty cash right now.", true);
                    break;
                case LaundryAnswer.TooFar:
                    UI.PhoneController.Toast("Too far", "Stand at the machine.", true);
                    break;
            }
        }

        // ================================================================ saves

        public void ServerCapture(Days.SaveData data)
        {
            data.LaundryLoads = new List<LaundryLoad>();
            if (m_Loads != null)
                foreach (var load in m_Loads)
                    data.LaundryLoads.Add(load);
            data.LaundryDay = m_Day.Value;
            data.LaundryWashedToday = m_WashedToday.Value;
        }

        public void ServerLoad(Days.SaveData data)
        {
            if (!IsServer || m_Loads == null)
                return;
            m_Loads.Clear();
            for (var i = 0; i < m_Machines; i++)
                m_Loads.Add(data.LaundryLoads != null && i < data.LaundryLoads.Count ? data.LaundryLoads[i] : default);
            m_Day.Value = data.LaundryDay;
            m_WashedToday.Value = data.LaundryWashedToday;
        }
    }
}
