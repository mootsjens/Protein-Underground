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
        /// <summary>Reached a bigger stage; the value is the <see cref="MuscleStage"/>.</summary>
        StageUp,
        /// <summary>Dropped to a smaller stage; the value is the <see cref="MuscleStage"/>.</summary>
        StageDown,
        StationOccupied,
        YardFinished,
        TooHeavy,
        /// <summary>A dose took them past the normal maximum (steroids).</summary>
        BecameJuiced,
        /// <summary>Enough protein for today: nothing was eaten.</summary>
        Full,
        /// <summary>Woke up; the value is the <see cref="NightVerdict"/> and the gain is what the night added.</summary>
        Grew,
    }

    /// <summary>
    /// One player's muscle, on the player prefab. The host writes the value and the stage; the owner rides along
    /// (no moving while training, faster sprint from Wiry) and every peer displays the same physique.
    /// </summary>
    public partial class PlayerMuscle : NetworkBehaviour
    {
        const float k_TickSeconds = 0.5f;

        static readonly List<PlayerMuscle> s_All = new List<PlayerMuscle>();

        readonly NetworkVariable<float> m_Muscle = new NetworkVariable<float>();
        readonly NetworkVariable<MuscleStage> m_Stage = new NetworkVariable<MuscleStage>();
        // Today's training and protein. The night turns the smaller of the two into muscle, and both start again.
        readonly NetworkVariable<float> m_Trained = new NetworkVariable<float>();
        readonly NetworkVariable<float> m_Protein = new NetworkVariable<float>();
        readonly NetworkVariable<Exercise> m_Exercise = new NetworkVariable<Exercise>();
        readonly NetworkVariable<double> m_TrainingUntil = new NetworkVariable<double>();
        readonly NetworkVariable<float> m_LastPress = new NetworkVariable<float>(-1f);
        readonly NetworkVariable<int> m_Hits = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_LoadIndex = new NetworkVariable<int>(YardGym.Standard);
        readonly NetworkVariable<float> m_HalfWindow = new NetworkVariable<float>();
        // Snapshot at set start/end. Every peer can derive fatigue without per-frame writes.
        readonly NetworkVariable<float> m_Fatigue = new NetworkVariable<float>();
        readonly NetworkVariable<double> m_RestStarted = new NetworkVariable<double>();
        // Hidden anger (steroids): the value at a moment; every machine works out the rest from the game clock.
        readonly NetworkVariable<float> m_Anger = new NetworkVariable<float>();
        readonly NetworkVariable<double> m_AngerSince = new NetworkVariable<double>();
        AngerLevel m_AngerLevel;
        float m_SetGain;
        int m_LastSentRep = -1;
        double m_LastSentSet;

        Transform m_Body;
        PlayerIdentity m_Identity;
        float m_NextTick;
        double m_LastTickAt = double.NaN;
        InputAction m_EatAction;

        public static IReadOnlyList<PlayerMuscle> All => s_All;
        public static PlayerMuscle Local { get; private set; }

        public float Muscle => m_Muscle.Value;
        public MuscleStage Stage => m_Stage.Value;
        public float Trained => m_Trained.Value;
        public float Protein => m_Protein.Value;
        /// <summary>Food does nothing more for them today, and little ever: F takes a dose first.</summary>
        internal bool WantsDose => Stage == MuscleStage.Unit && Settings && MuscleRules.IsComplete(Protein, Muscle, Settings);
        public Exercise CurrentExercise => m_Exercise.Value;
        public bool IsTraining => CurrentExercise != Exercise.Rest;
        public bool InYardSet => CurrentExercise is Exercise.BenchPress or Exercise.DumbbellCurl;
        public float SetProgress => IsTraining && Settings && GameState.Instance && Settings.SetGameMinutes > 0
            ? Mathf.Clamp01(1 - (float)((TrainingUntil - GameState.Instance.Now) * 1440 / Settings.SetGameMinutes))
            : 0;
        public double TrainingUntil => m_TrainingUntil.Value;
        internal float RepClock => YardGym.RepTime(CurrentExercise, SetProgress);
        internal float LastPress => m_LastPress.Value;
        internal int Hits => m_Hits.Value;
        internal int LoadIndex => m_LoadIndex.Value;
        internal float Fatigue => InYardSet
            ? YardGym.FatigueAfter(m_Fatigue.Value, LoadIndex, Mathf.FloorToInt(RepClock))
            : RestingFatigue();

        float RestingFatigue()
        {
            var state = GameState.Instance;
            if (!state || !state.Settings) return 0;
            float seconds = (float)((state.Now - m_RestStarted.Value) * state.Settings.RealSecondsPerGameDay);
            return YardGym.RecoveredFatigue(m_Fatigue.Value, seconds);
        }

        internal float RepFatigue(int rep) => YardGym.FatigueAfter(m_Fatigue.Value, LoadIndex, rep);
        internal float ZoneFor(int rep) => YardGym.TiredWindow(m_HalfWindow.Value, RepFatigue(rep));
        internal float WindowFor(int rep) => YardGym.TimingWindow(m_HalfWindow.Value, RepFatigue(rep));
        internal float TargetFor(int rep) => YardGym.RepTarget(CurrentExercise, rep, TrainingUntil);
        internal bool CleanRep(int rep) => Mathf.FloorToInt(LastPress) == rep &&
            YardGym.OnTarget(LastPress, TargetFor(rep), WindowFor(rep));

        /// <summary>The value is a product index for Ate, a clean rep count for YardFinished, a stage or a night's verdict.</summary>
        public static event Action<MuscleAnswer, int, float> Answered;

        /// <summary>
        /// Host: a player's hidden anger moved to another level (up after a dose, down as it wears off). Nothing listens yet: this
        /// is where angry behaviour goes.
        /// </summary>
        public static event Action<PlayerMuscle, AngerLevel> ServerAngerChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAngerStatics() => ServerAngerChanged = null;

        /// <summary>Hidden anger now (0-100), on any machine. Never shown to the player.</summary>
        public float Anger => GameState.Instance != null && Settings != null
            ? AngerRules.At(m_Anger.Value, m_AngerSince.Value, GameState.Instance.Now, Settings.AngerFadePerHour)
            : 0f;

        public AngerLevel AngerLevel => Settings != null ? AngerRules.LevelFor(Anger, Settings.AngerThresholds) : AngerLevel.Calm;

        /// <summary>Host: makes the player angrier (or sets it outright when loading).</summary>
        public void ServerAddAnger(float amount)
        {
            var s = Settings;
            var state = GameState.Instance;
            if (!IsServer || s == null || state == null || amount <= 0f)
                return;
            m_Anger.Value = AngerRules.Add(m_Anger.Value, m_AngerSince.Value, state.Now, s.AngerFadePerHour, amount);
            m_AngerSince.Value = state.Now;
            ServerCheckAnger();
            if (AngerRules.LosesControl(m_Anger.Value))
                ServerLoseControl();
        }

        public void ServerLoadAnger(float anger)
        {
            if (!IsServer)
                return;
            m_Anger.Value = Mathf.Clamp(anger, 0f, AngerRules.Max);
            m_AngerSince.Value = GameState.Instance != null ? GameState.Instance.Now : 0.0;
            m_AngerLevel = AngerLevel;
        }

        void ServerCheckAnger()
        {
            var level = AngerLevel;
            if (level == m_AngerLevel)
                return;
            m_AngerLevel = level;
            ServerAngerChanged?.Invoke(this, level);
        }

        static MuscleSettings Settings => MuscleConfig.Settings;

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this))
                s_All.Add(this);
            m_Body = transform.Find("Body");
            if (IsOwner)
            {
                Local = this;
                m_EatAction = KeyBinds.Button("Eat", GameKey.Eat);
                m_EatAction.AddBinding("<Gamepad>/dpad/up");
                m_EatAction.performed += OnEatPerformed;
                m_EatAction.Enable();
            }
            m_Identity = GetComponent<PlayerIdentity>();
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
                KeyBinds.Forget(m_EatAction);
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

            if (m_Identity != null)
            {
                m_Identity.SetPhysique(MuscleRules.Physique(Muscle, s));
                m_Identity.SetOvergrowth(MuscleRules.Overgrowth(Muscle, s));
                if (m_Identity.Model)
                    m_Identity.Model.Workout = InYardSet ? this : null;
            }
            if (m_Body != null)
            {
                // Reps: rock forward and back (the controller owns the body's height and position).
                var rep = CurrentExercise == Exercise.Garage ? Mathf.Sin(Time.time * 5f) * 14f : 0f;
                m_Body.localRotation = Quaternion.Euler(rep, 0f, 0f);
            }

            if (IsOwner)
            {
                FirstPersonController.TrainingLocked = IsTraining;
                FirstPersonController.SprintMultiplier = MuscleRules.SprintMultiplier(m_Stage.Value, s)
                                                         * (IsOutOfControl ? s.LoseControlSprintMultiplier : 1f);
                FirstPersonController.ShakeDegrees = AngerRules.ShakeDegrees(Anger, IsOutOfControl, s);
            }

            if (IsServer && Time.time >= m_NextTick)
            {
                m_NextTick = Time.time + k_TickSeconds;
                if (GameState.Instance != null && GameState.Instance.IsSpawned)
                    ServerTick(GameState.Instance.Now, false);
                ServerCheckControl();
                ApplyBackpackSlots(); // also catches the backpack spawning after this component
            }
        }

        // ================================================================ requests

        public void RequestTrain(Exercise exercise = Exercise.Garage, int load = YardGym.Standard) => TrainRpc(exercise, load);

        public void RequestEat() => EatRpc();

        internal void TryRep()
        {
            if (!IsOwner || !InYardSet || SetProgress < (CurrentExercise == Exercise.BenchPress ? YardGym.RackFraction : 0f))
                return;
            float press = RepClock;
            int rep = Mathf.FloorToInt(press);
            if (rep >= YardGym.Reps || (TrainingUntil == m_LastSentSet && rep <= m_LastSentRep)) return;
            m_LastSentSet = TrainingUntil;
            m_LastSentRep = rep;
            RepRpc(TrainingUntil, press);
        }

        [Rpc(SendTo.Server)]
        void RepRpc(double setEnd, float press, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId || !InYardSet ||
                setEnd != TrainingUntil || !GameState.Instance || !Settings) return;
            ServerTick(GameState.Instance.Now, false); // recheck range, interruptions and expiry
            if (!InYardSet || !YardGym.CanAttempt(RepClock, press, LastPress)) return;
            m_LastPress.Value = press;
            if (!CleanRep(Mathf.FloorToInt(press))) return;
            m_Hits.Value++;
            ServerTrained(YardGym.GainPerRep(Settings.GainPerSet, LoadIndex));
        }

        void OnEatPerformed(InputAction.CallbackContext context)
        {
            if (!IsOwner || PanelState.IsOpen || FirstPersonController.InputBlocked || FirstPersonController.SearchLocked)
                return;
            RequestEat();
        }

        [Rpc(SendTo.Server)]
        void TrainRpc(Exercise exercise, int load, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (sender != OwnerClientId)
                return;
            var answer = ServerTrain(exercise, load);
            SendTrainingAnswer(answer);
        }

        void SendTrainingAnswer(MuscleAnswer answer)
        {
            bool yard = answer == MuscleAnswer.YardFinished;
            AnswerRpc(answer, yard ? Hits : -1, yard || answer == MuscleAnswer.TrainingDone ? m_SetGain : 0, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void EatRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (sender != OwnerClientId)
                return;
            var answer = ServerEat(out var product);
            AnswerRpc(answer, product, 0, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(MuscleAnswer answer, int value, float gain, RpcParams rpcParams) => Answered?.Invoke(answer, value, gain);

        MuscleAnswer ServerTrain(Exercise exercise, int load)
        {
            var s = Settings;
            var state = GameState.Instance;
            if (s == null || state == null)
                return MuscleAnswer.Busy;
            var now = state.Now;
            if (IsTraining)
            {
                bool yard = InYardSet;
                ServerTick(now, false);
                EndTraining(now);
                return yard ? MuscleAnswer.YardFinished : MuscleAnswer.TrainingStopped;
            }
            var heat = GetComponent<PlayerHeat>();
            if (heat != null && heat.IsBusy)
                return MuscleAnswer.Busy;
            var station = YardGym.Find(exercise, transform.position);
            Component target = exercise == Exercise.Garage ? GymBench.Instance : station;
            if (!target || !target.gameObject.activeInHierarchy ||
                (target.TryGetComponent<Base.Furniture>(out var piece) && !piece.Available) ||
                !InteractionRules.IsClientInRange(NetworkManager, OwnerClientId, target.transform.position))
                return MuscleAnswer.TooFar;
            if (station && station.Occupied)
                return MuscleAnswer.StationOccupied;
            ServerTick(now, true); // settle decay up to now first, so the set starts counting from now
            float strength = MuscleRules.Physique(Muscle, s);
            if (station && !YardGym.CanLift(load, strength))
                return MuscleAnswer.TooHeavy;
            m_HalfWindow.Value = station ? YardGym.HalfWindow(load, strength) : 0;
            if (station) m_Fatigue.Value = RestingFatigue();
            m_TrainingUntil.Value = now + s.SetGameMinutes / (24.0 * 60.0);
            m_LastPress.Value = -1f;
            m_Hits.Value = 0;
            m_LoadIndex.Value = station ? load : YardGym.Standard;
            m_SetGain = 0;
            m_Exercise.Value = exercise;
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
            var index = MuscleRules.PickConsumable(slots, state.Now, state.Catalog != null ? state.Catalog.ContrabandMask() : null,
                state.Catalog != null ? state.Catalog.BreaksCapMask() : null, WantsDose);
            var eaten = index >= 0 ? slots[index] : ItemStack.Empty;
            var next = eaten.IsEmpty || state.Catalog == null ? null : state.Catalog.Get(eaten.ProductIndex);
            if (next != null && !next.BreaksMuscleCap && MuscleRules.IsComplete(Protein, Muscle, s))
                return MuscleAnswer.Full; // don't waste good contraband
            productIndex = MuscleRules.TakeOne(slots, index);
            if (productIndex < 0)
                return MuscleAnswer.NothingToEat;
            backpack.ServerApply(slots);
            var product = state.Catalog.Get(productIndex);
            var juicedBefore = MuscleRules.IsJuiced(Muscle, s);
            if (product != null && product.BreaksMuscleCap)
                ServerAdd(MuscleRules.DoseGain(product, s), true);
            else
                m_Protein.Value = MuscleRules.AddToday(Protein, MuscleRules.Protein(product, s), Muscle, s);
            var sales = Sales.SalesDirector.Instance;
            ServerAddAnger(AngerRules.For(product, 1)
                           + Sales.RageRules.FromGoods(Powder.BlendDirector.AngerOf(eaten.Extra), eaten.Dust, 1, sales != null ? sales.Settings : null));
            return !juicedBefore && MuscleRules.IsJuiced(Muscle, s) ? MuscleAnswer.BecameJuiced : MuscleAnswer.Ate;
        }

        // ================================================================ host simulation

        void EndTraining(double now)
        {
            if (InYardSet)
            {
                // A tap costs effort even if the player stops before the animation finishes.
                int reps = Mathf.Max(Mathf.FloorToInt(RepClock), Mathf.FloorToInt(LastPress) + 1);
                m_Fatigue.Value = YardGym.FatigueAfter(m_Fatigue.Value, LoadIndex, reps);
                m_RestStarted.Value = Math.Min(now, TrainingUntil);
            }
            m_Exercise.Value = Exercise.Rest;
        }

        void ServerTrained(float amount)
        {
            var before = Trained;
            m_Trained.Value = MuscleRules.AddToday(before, amount, Muscle, Settings);
            m_SetGain += Trained - before;
        }

        /// <summary>Host: muscle up to <paramref name="now"/>: it fades, and a garage set counts as training.</summary>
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
            if (IsTraining && heat != null && heat.IsBusy)
                EndTraining(now); // an officer interrupted the set
            if (InYardSet)
            {
                var gym = YardGym.Find(CurrentExercise, transform.position);
                if (!gym || !gym.isActiveAndEnabled ||
                    !InteractionRules.IsClientInRange(NetworkManager, OwnerClientId, gym.transform.position))
                    EndTraining(now);
            }
            var elapsed = now - m_LastTickAt;
            if (elapsed <= 0 || (elapsed < 1.0 / (24 * 60) && !force && !IsTraining))
                return;
            m_LastTickAt = now;

            var muscle = m_Muscle.Value;
            if (IsTraining)
            {
                var until = Math.Min(now, m_TrainingUntil.Value);
                var trainedFrom = now - elapsed;
                var trained = Math.Max(0, until - trainedFrom);
                // Yard reps are counted immediately by RepRpc, never by elapsed time.
                if (!InYardSet)
                    ServerTrained(MuscleRules.GarageTraining(trained * 24 * 60, s));
                muscle = MuscleRules.Decay(muscle, (elapsed - trained) * 24, s);
                if (now >= m_TrainingUntil.Value)
                {
                    var answer = InYardSet ? MuscleAnswer.YardFinished : MuscleAnswer.TrainingDone;
                    EndTraining(now);
                    SendTrainingAnswer(answer);
                }
            }
            else
            {
                muscle = MuscleRules.Decay(muscle, elapsed * 24, s);
            }
            ServerSet(muscle);
            ServerCheckAnger(); // calming down
        }

        /// <summary>
        /// Host: the night is over (the clock is already at the morning). A night's fading first, then the day's training and
        /// protein turn into muscle, so the stage is settled once.
        /// </summary>
        public void ServerSleep(double now)
        {
            var s = Settings;
            if (!IsServer || s == null)
                return;
            var hours = double.IsNaN(m_LastTickAt) ? 0 : Math.Max(0, now - m_LastTickAt) * 24;
            m_LastTickAt = now;
            var rested = MuscleRules.Decay(Muscle, hours, s);
            var verdict = MuscleRules.Verdict(Muscle, Trained, Protein, s);
            var grown = MuscleRules.Gain(rested, MuscleRules.NightGrowth(Muscle, Trained, Protein, s), s);
            m_Trained.Value = 0;
            m_Protein.Value = 0;
            ServerSet(grown);
            ServerCheckAnger();
            if (verdict != NightVerdict.DayOff)
                AnswerRpc(MuscleAnswer.Grew, (int)verdict, grown - rested, RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp));
        }

        /// <summary>Host: stops a set at the end of the day (it counts up to then).</summary>
        public void ServerStopTraining()
        {
            if (IsServer && IsTraining)
            {
                if (GameState.Instance != null)
                    ServerTick(GameState.Instance.Now, true);
                EndTraining(GameState.Instance ? GameState.Instance.Now : TrainingUntil);
            }
        }

        /// <summary>Host: muscle straight away.</summary>
        /// <param name="breaksCap">Steroids: the gain can go past the maximum.</param>
        void ServerAdd(float amount, bool breaksCap)
        {
            var s = Settings;
            if (IsServer && s != null)
                ServerSet(MuscleRules.Gain(m_Muscle.Value, amount, s, breaksCap));
        }

        /// <summary>Past the normal maximum (steroids).</summary>
        public bool IsJuiced => Settings != null && MuscleRules.IsJuiced(Muscle, Settings);

        /// <summary>0 at or below the maximum, 1 at the juiced limit.</summary>
        public float Overgrowth => Settings != null ? MuscleRules.Overgrowth(Muscle, Settings) : 0f;

        /// <summary>Host: restores muscle from a save (the decay clock starts again from now).</summary>
        public void ServerLoad(float muscle, MuscleStage stage, float trained = 0f, float protein = 0f)
        {
            if (!IsServer || Settings == null)
                return;
            m_Exercise.Value = Exercise.Rest;
            m_Fatigue.Value = 0;
            m_Stage.Value = stage;
            m_Trained.Value = Mathf.Max(0f, trained);
            m_Protein.Value = Mathf.Max(0f, protein);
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
            AnswerRpc(after > before ? MuscleAnswer.StageUp : MuscleAnswer.StageDown, (int)after, 0,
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
            if (TryGetComponent<FirstPersonController>(out var rider) && rider.Riding)
                usable = Mathf.Min(backpack.Capacity, usable + FirstPersonController.BasketSlots);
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
