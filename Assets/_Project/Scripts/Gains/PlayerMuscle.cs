using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Gains
{
    public enum MuscleAnswer : byte
    {
        TrainingStarted,
        TrainingStopped,
        TrainingDone,
        TooFar,
        Busy,
        Ate,
        NothingToEat,
        BecameToned,
        LostGains,
    }

    /// <summary>
    /// One player's muscle, on the player prefab. The host writes the value and the stage; the owner rides along
    /// (no moving while training, faster sprint when Toned) and every peer widens the capsule of a Toned player.
    /// </summary>
    public class PlayerMuscle : NetworkBehaviour
    {
        const float k_TickSeconds = 0.5f;
        const float k_BaseWidth = 0.7f;

        static readonly List<PlayerMuscle> s_All = new List<PlayerMuscle>();

        readonly NetworkVariable<float> m_Muscle = new NetworkVariable<float>();
        readonly NetworkVariable<MuscleStage> m_Stage = new NetworkVariable<MuscleStage>();
        readonly NetworkVariable<bool> m_Training = new NetworkVariable<bool>();
        readonly NetworkVariable<double> m_TrainingUntil = new NetworkVariable<double>();

        Transform m_Body;
        float m_Width = 1f;
        float m_NextTick;
        double m_LastTickAt = double.NaN;
        InputAction m_EatAction;

        public static IReadOnlyList<PlayerMuscle> All => s_All;
        public static PlayerMuscle Local { get; private set; }

        public float Muscle => m_Muscle.Value;
        public MuscleStage Stage => m_Stage.Value;
        public bool IsTraining => m_Training.Value;
        public double TrainingUntil => m_TrainingUntil.Value;

        /// <summary>Raised on the asking client with the host's answer (and a product index for <see cref="MuscleAnswer.Ate"/>).</summary>
        public static event Action<MuscleAnswer, int> Answered;

        static MuscleSettings Settings => MuscleConfig.Settings;

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this))
                s_All.Add(this);
            m_Body = transform.Find("Body");
            if (IsOwner)
            {
                Local = this;
                m_EatAction = new InputAction("Eat", InputActionType.Button, "<Keyboard>/f");
                m_EatAction.AddBinding("<Gamepad>/dpad/up");
                m_EatAction.performed += OnEatPerformed;
                m_EatAction.Enable();
            }
            m_Width = Settings != null ? MuscleRules.WidthScale(m_Stage.Value, Settings) : 1f;
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            if (Local == this)
            {
                Local = null;
                FirstPersonController.TrainingLocked = false;
                FirstPersonController.SprintMultiplier = 1f;
            }
            if (m_EatAction != null)
            {
                m_EatAction.performed -= OnEatPerformed;
                m_EatAction.Disable();
                m_EatAction.Dispose();
                m_EatAction = null;
            }
        }

        void Update()
        {
            var s = Settings;
            if (!IsSpawned || s == null)
                return;

            // Presentation on every peer: a Toned player is visibly wider, and bobs while training.
            var targetWidth = MuscleRules.WidthScale(m_Stage.Value, s);
            m_Width = Mathf.MoveTowards(m_Width, targetWidth, Time.deltaTime * 0.8f);
            if (m_Body != null)
            {
                var scale = m_Body.localScale;
                m_Body.localScale = new Vector3(k_BaseWidth * m_Width, scale.y, k_BaseWidth * m_Width);
                // Reps: rock forward and back (the controller owns the body's height and position).
                var rep = m_Training.Value ? Mathf.Sin(Time.time * 5f) * 14f : 0f;
                m_Body.localRotation = Quaternion.Euler(rep, 0f, 0f);
            }

            if (IsOwner)
            {
                FirstPersonController.TrainingLocked = m_Training.Value;
                FirstPersonController.SprintMultiplier = MuscleRules.SprintMultiplier(m_Stage.Value, s);
            }

            if (IsServer && Time.time >= m_NextTick)
            {
                m_NextTick = Time.time + k_TickSeconds;
                if (GameState.Instance != null && GameState.Instance.IsSpawned)
                    ServerTick(GameState.Instance.Now, false);
                ApplyBackpackSlots(); // also catches the backpack spawning after this component
            }
        }

        // ================================================================ requests

        public void RequestTrain() => TrainRpc();

        public void RequestEat() => EatRpc();

        void OnEatPerformed(InputAction.CallbackContext context)
        {
            if (!IsOwner || PanelState.IsOpen || FirstPersonController.InputBlocked || FirstPersonController.SearchLocked)
                return;
            RequestEat();
        }

        [Rpc(SendTo.Server)]
        void TrainRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (sender != OwnerClientId)
                return;
            AnswerRpc(ServerTrain(), -1, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void EatRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (sender != OwnerClientId)
                return;
            var answer = ServerEat(out var product);
            AnswerRpc(answer, product, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(MuscleAnswer answer, int product, RpcParams rpcParams) => Answered?.Invoke(answer, product);

        MuscleAnswer ServerTrain()
        {
            var s = Settings;
            var state = GameState.Instance;
            if (s == null || state == null)
                return MuscleAnswer.Busy;
            var now = state.Now;
            if (m_Training.Value)
            {
                ServerTick(now, false);
                m_Training.Value = false;
                return MuscleAnswer.TrainingStopped;
            }
            var heat = GetComponent<PlayerHeat>();
            if (heat != null && heat.IsBusy)
                return MuscleAnswer.Busy;
            var bench = GymBench.Instance;
            if (bench == null || !InteractionRules.IsClientInRange(NetworkManager, OwnerClientId, bench.transform.position))
                return MuscleAnswer.TooFar;
            ServerTick(now, true); // settle decay up to now first, so the set starts counting from now
            m_TrainingUntil.Value = now + s.SetGameMinutes / (24.0 * 60.0);
            m_Training.Value = true;
            return MuscleAnswer.TrainingStarted;
        }

        MuscleAnswer ServerEat(out int productIndex)
        {
            productIndex = -1;
            var s = Settings;
            var state = GameState.Instance;
            var heat = GetComponent<PlayerHeat>();
            if (s == null || state == null || (heat != null && heat.IsBusy))
                return MuscleAnswer.Busy;
            var backpack = HeatDirector.FindBackpack(NetworkObject);
            if (backpack == null)
                return MuscleAnswer.NothingToEat;
            var slots = backpack.Snapshot();
            var index = MuscleRules.PickConsumable(slots, state.Now, state.Catalog != null ? state.Catalog.ContrabandMask() : null);
            productIndex = MuscleRules.TakeOne(slots, index);
            if (productIndex < 0)
                return MuscleAnswer.NothingToEat;
            backpack.ServerApply(slots);
            ServerAdd(MuscleRules.ConsumeGain(state.Catalog.Get(productIndex), s));
            return MuscleAnswer.Ate;
        }

        // ================================================================ host simulation

        /// <summary>Host: muscle up to <paramref name="now"/>: training adds, otherwise it decays.</summary>
        public void ServerTick(double now, bool force)
        {
            var s = Settings;
            if (!IsServer || s == null)
                return;
            if (double.IsNaN(m_LastTickAt) || now < m_LastTickAt)
            {
                m_LastTickAt = now;
                return;
            }
            var heat = GetComponent<PlayerHeat>();
            if (m_Training.Value && heat != null && heat.IsBusy)
                m_Training.Value = false; // an officer interrupted the set
            var elapsed = now - m_LastTickAt;
            if (elapsed <= 0 || (elapsed < 1.0 / (24 * 60) && !force && !m_Training.Value))
                return;
            m_LastTickAt = now;

            var muscle = m_Muscle.Value;
            if (m_Training.Value)
            {
                var until = Math.Min(now, m_TrainingUntil.Value);
                var trainedFrom = now - elapsed;
                var trained = Math.Max(0, until - trainedFrom);
                muscle = MuscleRules.Gain(muscle, MuscleRules.TrainingGain(trained * 24 * 60, s), s);
                muscle = MuscleRules.Decay(muscle, (elapsed - trained) * 24, s);
                if (now >= m_TrainingUntil.Value)
                {
                    m_Training.Value = false;
                    AnswerRpc(MuscleAnswer.TrainingDone, -1, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
                }
            }
            else
            {
                muscle = MuscleRules.Decay(muscle, elapsed * 24, s);
            }
            ServerSet(muscle);
        }

        /// <summary>Host: stops a set at the end of the day (it counts up to then).</summary>
        public void ServerStopTraining()
        {
            if (IsServer && m_Training.Value)
            {
                if (GameState.Instance != null)
                    ServerTick(GameState.Instance.Now, true);
                m_Training.Value = false;
            }
        }

        public void ServerAdd(float amount)
        {
            var s = Settings;
            if (IsServer && s != null)
                ServerSet(MuscleRules.Gain(m_Muscle.Value, amount, s));
        }

        /// <summary>Host: restores muscle from a save (the decay clock starts again from now).</summary>
        public void ServerLoad(float muscle, bool toned)
        {
            if (!IsServer || Settings == null)
                return;
            m_Stage.Value = toned ? MuscleStage.Toned : MuscleStage.Noodle;
            m_LastTickAt = double.NaN;
            ServerSet(muscle);
            ApplyBackpackSlots();
        }

        /// <summary>Host: forget the last tick (the clock was moved by loading a save).</summary>
        public void ServerResetClock() => m_LastTickAt = double.NaN;

        void ServerSet(float muscle)
        {
            var s = Settings;
            m_Muscle.Value = MuscleRules.Clamp(muscle, s);
            var before = m_Stage.Value;
            var after = MuscleRules.StageFor(before, m_Muscle.Value, s);
            if (after == before)
                return;
            m_Stage.Value = after;
            ApplyBackpackSlots();
            AnswerRpc(after == MuscleStage.Toned ? MuscleAnswer.BecameToned : MuscleAnswer.LostGains, -1,
                RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Host: usable backpack slots from muscle and the crew's bigger-backpack upgrade.</summary>
        public void ServerApplyBackpackSlots() => ApplyBackpackSlots();

        void ApplyBackpackSlots()
        {
            var s = Settings;
            var backpack = HeatDirector.FindBackpack(NetworkObject);
            if (s == null || backpack == null || !backpack.IsSpawned || backpack.Capacity == 0)
                return;
            var usable = Mathf.Min(backpack.Capacity, MuscleRules.BackpackSlots(m_Stage.Value, backpack.BaseSlots, s) + Progress.ProgressDirector.ExtraBackpackSlots);
            if (backpack.UsableSlots != usable)
                backpack.ServerSetUsableSlots(usable);
        }

        public static PlayerMuscle Find(ulong clientId)
        {
            foreach (var muscle in s_All)
            {
                if (muscle != null && muscle.OwnerClientId == clientId)
                    return muscle;
            }
            return null;
        }
    }
}
