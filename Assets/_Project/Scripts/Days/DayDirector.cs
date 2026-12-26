using System;
using System.Collections.Generic;
using System.Linq;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Days
{
    public enum SleepResult : byte
    {
        InBed,
        LeftBed,
        TooEarly,
        NotInGarage,
        DayEnded,
    }

    /// <summary>
    /// Host-owned day cycle: curfew, going to bed, the end of the day (at 02:00 or when everyone is in bed
    /// and the host confirms), the end-of-day summary, the next morning and saving. Also loads a saved game
    /// on the host when the main menu asked for one.
    /// </summary>
    public class DayDirector : NetworkBehaviour
    {
        const float k_TickSeconds = 0.25f;
        const float k_NameWaitSeconds = 3f;
        const float k_CatchBreathSeconds = 3f; // between a chase or search and the end-of-day summary

        [SerializeField] DaySettings m_Settings;

        readonly NetworkVariable<int> m_Day = new NetworkVariable<int>(1);
        readonly NetworkVariable<int> m_Trend = new NetworkVariable<int>(DemandRules.None);
        int m_TrendDay;
        int m_DemandSeed;
        NetworkList<ulong> m_InBed;

        readonly DayLedger m_Ledger = new DayLedger();
        bool m_Started;
        bool m_Applying;
        float m_NextTick, m_CalmFrom;
        readonly HashSet<ulong> m_LetGo = new HashSet<ulong>();
        SaveData m_Loaded;
        readonly HashSet<string> m_ClaimedNames = new HashSet<string>();
        readonly HashSet<ulong> m_PlayersHandled = new HashSet<ulong>();
        readonly Dictionary<ulong, float> m_FirstSeen = new Dictionary<ulong, float>();
        double m_NextAutosaveAt = double.PositiveInfinity;
        bool m_SavedOnLeave;
        const float k_SaveAgainSeconds = 10f;
        bool m_SaveFailed, m_QuitWarned;
        float m_SaveAgainAt;
        double? m_LastSaved;

        /// <summary>Host: the window is closing, but the game couldn't be saved. The menu asks what to do; closing it again goes through.</summary>
        public static event Action QuitUnsaved;

        /// <summary>Host: the moment the last save is from, or null when this game was never saved.</summary>
        public double? LastSaved => m_LastSaved;

        public static DayDirector Instance { get; private set; }

        public DaySettings Settings => m_Settings;
        public int Day => m_Day.Value;

        // ================================================================ daily demand (0.1.25)

        static DemandSettings Demand => SalesDirector.Instance != null && SalesDirector.Instance.Settings != null ? SalesDirector.Instance.Settings.Demand : null;

        /// <summary>Today's trend on every machine, or null on a quiet day.</summary>
        public static DemandTrend Trend => Instance != null && Instance.IsSpawned ? DemandRules.Get(Instance.m_Trend.Value, Demand) : null;

        /// <summary>Today's price multiplier for this product (1 unless it's the trend).</summary>
        public static float PriceFactor(ProductDefinition product) => DemandRules.PriceFactor(product, Trend);

        /// <summary>Today's heat multiplier for deals in this product.</summary>
        public static float HeatFactor(ProductDefinition product) => DemandRules.HeatFactor(product, Trend);

        /// <summary>Host: picks the day's trend once a day (and again after a load), and texts it to everyone.</summary>
        void ServerUpdateDemand()
        {
            var demand = Demand;
            if (demand == null || m_TrendDay == m_Day.Value)
                return;
            m_TrendDay = m_Day.Value;
            if (m_DemandSeed == 0)
                m_DemandSeed = UnityEngine.Random.Range(1, int.MaxValue);
            m_Trend.Value = DemandRules.Pick(m_Day.Value, m_DemandSeed, demand, CanSell);
            if (m_Trend.Value != DemandRules.None)
                TrendTextRpc(m_Trend.Value);

            // Today's street event (0.1.33), from the same seed.
            var regime = Regime.RegimeDirector.Instance;
            if (regime != null && regime.IsSpawned && regime.Settings != null)
            {
                var r = regime.Settings;
                regime.ServerSetEvent(Regime.StreetEventRules.Pick(m_Day.Value, m_DemandSeed, r.StreetEvents.Count, r.EventChance, r.EventFirstDay));
            }
        }

        static bool CanSell(ProductDefinition product) => Progress.ProgressDirector.IsProductAvailable(product)
            && SalesDirector.Instance.SellableProducts().Contains(GameState.Instance.Catalog.IndexOf(product));

        /// <summary>Host: tomorrow's trend as things stand now, or null. A product the crew unlocks before then can still change it.</summary>
        internal DemandTrend ServerTrendTomorrow() => Demand == null || m_DemandSeed == 0 ? null
            : DemandRules.Get(DemandRules.Pick(m_Day.Value + 1, m_DemandSeed, Demand, CanSell), Demand);

        /// <summary>Host: tomorrow's street event, or null.</summary>
        internal Regime.StreetEvent ServerEventTomorrow()
        {
            var r = Regime.RegimeDirector.Instance != null ? Regime.RegimeDirector.Instance.Settings : null;
            if (r == null || m_DemandSeed == 0)
                return null;
            var pick = Regime.StreetEventRules.Pick(m_Day.Value + 1, m_DemandSeed, r.StreetEvents.Count, r.EventChance, r.EventFirstDay);
            return pick >= 0 && pick < r.StreetEvents.Count ? r.StreetEvents[pick] : null;
        }

        [Rpc(SendTo.Everyone)]
        void TrendTextRpc(int trend)
        {
            var demand = Demand;
            var t = DemandRules.Get(trend, demand);
            if (t != null && GameState.Instance != null)
                UI.PhoneController.PushLocalText(demand.Sender, t.Text, GameState.Instance.Now);
        }

        /// <summary>Every peer: the end-of-day summary.</summary>
        public static event Action<DaySummary> SummaryReceived;
        /// <summary>The client that pressed the bed, with the host's answer.</summary>
        public static event Action<SleepResult> SleepAnswered;
        /// <summary>Host only: a game was saved (path).</summary>
        public static event Action<string> ServerSaved;
        public event Action Changed;

        void Awake()
        {
            Instance = this;
            m_InBed = new NetworkList<ulong>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_InBed.OnListChanged += OnInBedChanged;
            if (IsServer)
            {
                ForgetLastGame();
                m_InBed.Clear();
                m_Loaded = SaveFile.PendingLoad;
                SaveFile.PendingLoad = null;
                m_LastSaved = m_Loaded?.Time;
                GameState.Instance.CashChanged += OnServerCashChanged;
                GameState.Instance.CleanChanged += OnServerCashChanged; // the day's money counts both balances
                SalesDirector.ServerDealDone += OnServerDeal;
                SalesDirector.ServerOrderMissed += OnServerMissed;
                HeatDirector.ServerArrested += OnServerArrested;
                SalesDirector.ServerModelCitizen += OnServerModelCitizen;
                PlayerHeat.ServerDespawning += OnServerPlayerLeaving;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
#endif
            }
        }

        /// <summary>
        /// Leaving loads the scene again (see SessionService), but hosting a second time in the same scene is still possible after
        /// a failed attempt. Without this, that game counts as already started: the save is never loaded, and the next autosave
        /// writes an empty day 1 over it.
        /// </summary>
        void ForgetLastGame()
        {
            m_Started = false;
            m_Applying = false;
            m_SavedOnLeave = false;
            m_SaveAfterLeave = m_SaveFailed = m_QuitWarned = false;
            m_LastSaved = null;
            m_NextTick = m_CalmFrom = 0f;
            m_LetGo.Clear();
            m_NextAutosaveAt = double.PositiveInfinity;
            m_Loaded = null;
            m_ClaimedNames.Clear();
            m_PlayersHandled.Clear();
            m_FirstSeen.Clear();
            m_TrendDay = 0;
            m_DemandSeed = 0;
        }

        public override void OnNetworkDespawn()
        {
            m_InBed.OnListChanged -= OnInBedChanged;
            if (IsServer)
            {
                if (GameState.Instance != null)
                {
                    GameState.Instance.CashChanged -= OnServerCashChanged;
                    GameState.Instance.CleanChanged -= OnServerCashChanged;
                }
                SalesDirector.ServerDealDone -= OnServerDeal;
                SalesDirector.ServerOrderMissed -= OnServerMissed;
                HeatDirector.ServerArrested -= OnServerArrested;
                SalesDirector.ServerModelCitizen -= OnServerModelCitizen;
                PlayerHeat.ServerDespawning -= OnServerPlayerLeaving;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
#endif
            }
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnInBedChanged(NetworkListEvent<ulong> e) => Changed?.Invoke();
        void OnServerCashChanged(int previous, int current)
        {
            if (m_Started && !m_Applying)
                m_Ledger.RecordCash(current - previous);
        }
        void OnServerDeal() => m_Ledger.RecordDeal();
        void OnServerMissed() => m_Ledger.RecordMissed();
        void OnServerArrested(ulong clientId) => m_Ledger.RecordArrest();
        void OnServerModelCitizen(string player) => m_Ledger.RecordModelCitizen(player);

        // ================================================================ reading (all peers)

        static double Now => GameState.Instance != null ? GameState.Instance.Now : 0;

        /// <summary>When curfew starts today: the settings' hour, or earlier if a decree says so.</summary>
        public float CurfewHour => m_Settings == null ? 21f : Regime.RegimeDirector.Modifiers.CurfewHour(m_Settings.CurfewHour);
        public bool IsCurfewNow => m_Settings != null && GameState.Instance != null && DayRules.IsCurfew(Now, m_Settings, CurfewHour);
        public bool CanSleepNow => m_Settings != null && DayRules.CanSleep(Now, m_Settings);
        public bool IsSafe(Vector3 position) => m_Settings != null
            && (Base.FurnitureDirector.Instance != null
                ? Base.FurnitureDirector.Instance.IsAtHome(position) || m_Settings.Jail.Contains(position + Vector3.up * 0.5f)
                : DayRules.IsSafe(position, m_Settings))
            && !(Heist.HeistDirector.NoSafetyInJail && m_Settings.Jail.Contains(position + Vector3.up * 0.5f));
        /// <summary>At home: the lock-up, or the garage once the crew owns it (0.1.17).</summary>
        public bool IsInGarage(Vector3 position) => Base.FurnitureDirector.Instance != null
            ? Base.FurnitureDirector.Instance.IsAtHome(position)
            : m_Settings != null && m_Settings.Garage.Contains(position + Vector3.up * 0.5f);
        public bool IsInBed(ulong clientId) => m_InBed.Contains(clientId);
        public int InBedCount => m_InBed.Count;

        public static int FreePlayers => PlayerHeat.All.Count(p => p != null && !p.IsJailed);

        public bool EveryoneInBed
        {
            get
            {
                var inBed = 0;
                foreach (var player in PlayerHeat.All)
                {
                    if (player != null && !player.IsJailed && m_InBed.Contains(player.OwnerClientId) && IsInGarage(player.transform.position))
                        inBed++;
                }
                return DayRules.EveryoneInBed(FreePlayers, inBed);
            }
        }

        // ================================================================ requests

        public void RequestSleep() => SleepRpc();

        [Rpc(SendTo.Server)]
        void SleepRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerSleep(sender);
            SleepAnswerRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void SleepAnswerRpc(SleepResult result, RpcParams rpcParams) => SleepAnswered?.Invoke(result);

        [Rpc(SendTo.Everyone)]
        void SummaryRpc(DaySummary summary) => SummaryReceived?.Invoke(summary);

        SleepResult ServerSleep(ulong sender)
        {
            var player = HeatDirector.FindPlayer(sender);
            if (player == null || !IsInGarage(player.transform.position))
                return SleepResult.NotInGarage;
            if (!CanSleepNow)
                return SleepResult.TooEarly;
            var isHost = sender == NetworkManager.ServerClientId;
            if (m_InBed.Contains(sender) && !(isHost && EveryoneInBed))
            {
                m_InBed.Remove(sender);
                return SleepResult.LeftBed;
            }
            if (!m_InBed.Contains(sender))
                m_InBed.Add(sender);
            // The host's press confirms the night once everyone is in.
            if (isHost && EveryoneInBed)
            {
                ServerEndDay(true);
                return SleepResult.DayEnded;
            }
            return SleepResult.InBed;
        }

        // ================================================================ host simulation

        void Update()
        {
            var state = GameState.Instance;
            if (!IsServer || !IsSpawned || state == null || !state.IsSpawned || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            if (!AllSpawned())
                return;

            if (!m_Started)
            {
                if (m_Loaded != null)
                    ServerApplyWorld(m_Loaded);
                OpenLedger();
                m_Started = true;
                m_NextAutosaveAt = SaveRules.NextAutosave(state.Now, AutosaveHours);
            }
            // Also without a save: whoever is here already must not get the things of a namesake who leaves later.
            ServerClaimPlayers();
            ServerUpdateDemand();

            var now = state.Now;
            if (now >= m_NextAutosaveAt)
                ServerTryAutosave(now);
            if ((m_SaveAfterLeave || (m_SaveFailed && Time.unscaledTime >= m_SaveAgainAt)) && !SaveRules.AutosaveBlocked(PlayerHeat.All.Any(p => p != null && p.IsSearched), AnyoneChased(), Raids.RaidDirector.IsActive))
            {
                m_SaveAfterLeave = false;
                ServerSave(patience: m_SaveFailed ? 0 : SaveFile.PlayingPatience); // no hitch every ten seconds
            }
            // The summary takes the controls away, so it waits until nobody is running from the police.
            var searched = PlayerHeat.All.Any(p => p != null && p.IsSearched);
            var chased = PlayerHeat.All.Any(p => p != null && IsChased(p.OwnerClientId));
            if (searched || chased)
                m_CalmFrom = Time.time + k_CatchBreathSeconds;
            if (searched && now >= DayRules.EndOfDay(m_Ledger.Day, m_Settings))
            {
                foreach (var player in PlayerHeat.All)
                {
                    if (player != null && player.IsSearched)
                        m_LetGo.Add(player.OwnerClientId);
                }
            }
            if (DayRules.TimeIsUp(now, m_Ledger.Day, searched, chased || Time.time < m_CalmFrom, m_Settings))
            {
                ServerEndDay(false);
                return;
            }

            // Out of the garage (or gone) is out of bed.
            for (var i = m_InBed.Count - 1; i >= 0; i--)
            {
                var player = HeatDirector.FindPlayer(m_InBed[i]);
                if (player == null || player.IsJailed || !IsInGarage(player.transform.position))
                    m_InBed.RemoveAt(i);
            }
        }

        /// <summary>Host: searched after the day was due to end. The officers leave them alone until morning: they are still out after
        /// curfew, so the next chase would start at once, and the day would go on until the last of the extra hours.</summary>
        public bool ServerLetGo(ulong clientId) => m_LetGo.Contains(clientId);

        static bool AllSpawned() =>
            SalesDirector.Instance != null && SalesDirector.Instance.IsSpawned
            && HeatDirector.Instance != null && HeatDirector.Instance.IsSpawned
            && DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsSpawned
            && (Regime.RegimeDirector.Instance == null || Regime.RegimeDirector.Instance.IsSpawned);

        void OpenLedger()
        {
            var now = Now;
            var day = DayRules.GameDay(now, m_Settings);
            CustomerTotals(out var loyalty, out var known);
            m_Ledger.Open(day, now, HeatDirector.Instance.DistrictHeat, loyalty, known);
            m_Day.Value = day;
        }

        static void CustomerTotals(out int loyaltySum, out int known)
        {
            loyaltySum = known = 0;
            var sales = SalesDirector.Instance;
            for (var i = 0; i < sales.CustomerCount; i++)
            {
                var c = sales.GetCustomerState(i);
                if (!c.Known)
                    continue;
                known++;
                loyaltySum += c.Loyalty;
            }
        }

        static IEnumerable<InventoryContainer> AllContainers() =>
            FindObjectsByType<InventoryContainer>().Where(c => c.IsSpawned);

        /// <summary>Host: ends the day now (by the clock or because everyone went to bed).</summary>
        public void ServerEndDay(bool bySleep)
        {
            if (!IsServer || !m_Started)
                return;
            var state = GameState.Instance;
            var now = state.Now;

            // Runners drop off what they carry first, so the cash counts today.
            if (Runners.RunnerDirector.Instance != null)
                Runners.RunnerDirector.Instance.ServerOnDayEnding();

            // Going to bed doesn't stop a raid: they search now, so it counts for today (0.1.30).
            if (Raids.RaidDirector.Instance != null)
                Raids.RaidDirector.Instance.ServerOnDayEnding();

            // Crates from the Evidence Room are home by now, or they're gone.
            if (Heist.HeistDirector.Instance != null)
                Heist.HeistDirector.Instance.ServerOnDayEnding();

            // New locks at the Ministry every morning.
            if (World.MinistryDirector.Instance != null)
                World.MinistryDirector.Instance.ServerOnDayEnding();
            if (World.LiberationDirector.Instance != null)
                World.LiberationDirector.Instance.ServerOnDayEnding();

            // Nor does it stop a tip about a crew member.
            SalesDirector.Instance.ServerSettleFriendTips();

            var spoiled = 0;
            foreach (var container in AllContainers())
                spoiled += DayRules.CountSpoiledBetween(container.Snapshot(), m_Ledger.StartedAt, now);
            CustomerTotals(out var loyalty, out var known);
            var dues = SalesDirector.Instance != null ? SalesDirector.Instance.ServerCollectDues() : 0;
            state.AddClean(dues); // a gym's membership dues are on the books: clean money
            var summary = m_Ledger.Close(bySleep, state.Total, HeatDirector.Instance.DistrictHeat, loyalty, known, spoiled);
            summary.GymDues = dues;
            // Big Ron's deadline is checked as the day closes, so the summary shows what is owed now.
            if (Progress.ProgressDirector.Instance != null)
                Progress.ProgressDirector.Instance.ServerOnDayEnded(summary.Day, ref summary);
            // Everyone wakes up at home, so whoever is still after them has lost them.
            OfficerNpc.ServerCallOffChases();
            SummaryRpc(summary);
            // A set of reps counts up to bedtime.
            foreach (var muscle in Gains.PlayerMuscle.All)
            {
                if (muscle != null)
                    muscle.ServerStopTraining();
            }

            // The next morning: jump the clock, release whoever has served their time, everyone wakes at home.
            var wake = DayRules.NextWake(m_Ledger.Day, m_Settings);
            if (wake > now)
                state.AdvanceTime(wake - now);
            // The night passes at once: heat and Ministry flags cool down now, so the next day's tally and the save start from the morning's values.
            HeatDirector.Instance.ServerCatchUpDecay(state.Now);
            if (DisguiseDirector.Instance != null)
                DisguiseDirector.Instance.ServerCatchUpDecay(state.Now);
            foreach (var muscle in Gains.PlayerMuscle.All)
            {
                if (muscle != null)
                    muscle.ServerSleep(state.Now);
            }
            HeatDirector.Instance.ServerReleaseDueToHome(state.Now, Home);
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || player.IsJailed)
                    continue;
                var (position, yaw) = Home(player);
                player.TeleportRpc(position, yaw);
            }
            m_InBed.Clear();
            m_LetGo.Clear();
            if (Progress.ProgressDirector.Instance != null)
                Progress.ProgressDirector.Instance.ServerOnDayEnded(m_Ledger.Day);
            // Every few days Minister Thyme reacts to what the team did, on air, the morning after.
            if (Regime.RegimeDirector.Instance != null)
                Regime.RegimeDirector.Instance.ServerOnDayEnded(m_Ledger.Day);
            // Morning wages for the runners, from the garage wage tin.
            if (Runners.RunnerDirector.Instance != null)
                Runners.RunnerDirector.Instance.ServerOnNewDay();
            OpenLedger();
            ServerSave(midDay: false);
            m_NextAutosaveAt = SaveRules.NextAutosave(state.Now, AutosaveHours);
        }

        static (Vector3, float) Home(PlayerHeat player)
        {
            var identity = player.GetComponent<PlayerIdentity>();
            if (identity != null && identity.HasSpawn)
                return (identity.SpawnPosition.Value, identity.SpawnYaw.Value);
            PlayerSpawnPoints.TryGet(0, out var position, out var yaw);
            return (position, yaw);
        }

        // ================================================================ saving and loading (host)

        /// <summary>Host: saves now. <paramref name="midDay"/>: an autosave or a save on leaving, so where everyone stands, what the
        /// runners carry and who is in the middle of a search or chase is kept too. The end-of-day save sends everyone home instead.</summary>
        public string ServerSave(bool midDay = true, int patience = SaveFile.PlayingPatience)
        {
            if (!IsServer)
                return null;
            try
            {
                var data = Capture(midDay);
                SaveFile.Write(data, patience);
                m_LastSaved = data.Time;
                m_QuitWarned = false;
                if (m_SaveFailed)
                    UI.PhoneController.Toast("GAME SAVED", "It worked this time.", false);
                m_SaveFailed = false;
                m_Loaded = data; // absent players keep their backpacks in the next save too
                m_ClaimedNames.Clear();
                foreach (var player in PlayerHeat.All)
                {
                    if (player != null)
                        m_ClaimedNames.Add(player.DisplayName.Trim().ToLowerInvariant());
                }
                ServerSaved?.Invoke(SaveFile.FilePath);
                return SaveFile.FilePath;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Saving failed: {e.Message}");
                // Tried again until it works, but said only once.
                if (!m_SaveFailed)
                    UI.PhoneController.Toast("COULDN'T SAVE", "The save file can't be written. The game keeps trying.", true);
                m_SaveFailed = true;
                m_SaveAgainAt = Time.unscaledTime + k_SaveAgainSeconds;
                return null;
            }
        }

        SaveData Capture(bool midDay)
        {
            var state = GameState.Instance;
            var data = new SaveData
            {
                Time = DayRules.SaveTime(state.Now, m_Ledger.Day, m_Settings),
                Cash = state.Cash,
                CleanCash = state.Clean,
                DistrictHeat = HeatDirector.Instance.DistrictHeat,
            };

            var present = new HashSet<string>();
            foreach (var player in PlayerHeat.All)
            {
                if (player == null)
                    continue;
                data.Players.Add(CapturePlayer(player, midDay));
                present.Add(player.DisplayName.Trim().ToLowerInvariant());
            }
            // Friends who did not join this session keep what they had.
            if (m_Loaded != null)
            {
                foreach (var absent in m_Loaded.Players)
                {
                    if (absent != null && !present.Contains(absent.Name.Trim().ToLowerInvariant()))
                        data.Players.Add(absent);
                }
            }

            var fridge = AllContainers().FirstOrDefault(c => c.Kind == ContainerKind.Fridge);
            if (fridge != null)
                data.Fridge = SaveRules.FromSlots(fridge.Snapshot());
            var shelf = AllContainers().FirstOrDefault(c => c.Kind == ContainerKind.Shelf);
            if (shelf != null)
                data.BenchShelf = SaveRules.FromSlots(shelf.Snapshot());

            var sales = SalesDirector.Instance;
            for (var i = 0; i < sales.CustomerCount; i++)
            {
                var c = sales.GetCustomerState(i);
                data.Customers.Add(SaveRules.FromCustomer(c));
            data.ListedProducts = SalesDirector.Instance.ServerCaptureListed();
            }

            sales.ServerCaptureGrowth(data);
            sales.ServerCaptureMemories(data);
            sales.ServerCaptureSnitch(data);
            sales.ServerCaptureSpecial(data);
            sales.ServerCapturePrices(data);

            foreach (var vendor in Vendors())
                data.VendorTrust.Add(vendor.Trust);

            if (Regime.RegimeDirector.Instance != null)
                Regime.RegimeDirector.Instance.ServerCapture(data);

            if (Progress.ProgressDirector.Instance != null)
                Progress.ProgressDirector.Instance.ServerCapture(data);

            if (Runners.RunnerDirector.Instance != null)
                Runners.RunnerDirector.Instance.ServerCapture(data);

            if (Base.FurnitureDirector.Instance != null)
                Base.FurnitureDirector.Instance.ServerCapture(data);

            if (Powder.BlendDirector.Instance != null)
                Powder.BlendDirector.Instance.ServerCapture(data);
            if (Raids.RaidDirector.Instance != null)
                Raids.RaidDirector.Instance.ServerCapture(data);
            if (LaundryDirector.Instance != null)
                LaundryDirector.Instance.ServerCapture(data);
            if (DinerDirector.Instance != null)
                DinerDirector.Instance.ServerCapture(data);
            if (RationDirector.Instance != null)
                RationDirector.Instance.ServerCapture(data);
            if (NestDirector.Instance != null)
                NestDirector.Instance.ServerCapture(data);
            if (World.SewerDirector.Instance != null)
                World.SewerDirector.Instance.ServerCapture(data);
            if (World.MinistryDirector.Instance != null)
                World.MinistryDirector.Instance.ServerCapture(data);
            if (World.LiberationDirector.Instance != null)
                World.LiberationDirector.Instance.ServerCapture(data);
            if (Heist.HeistDirector.Instance != null)
                Heist.HeistDirector.Instance.ServerCapture(data);
            data.DemandSeed = m_DemandSeed;

            var disguises = DisguiseDirector.Instance;
            for (var i = 0; i < disguises.CoverCount; i++)
                data.CoverFlags.Add(disguises.Flag(i));
            // Last: it adds to the cash and the fridge captured above.
            if (midDay && Runners.RunnerDirector.Instance != null)
                Runners.RunnerDirector.Instance.ServerCaptureCarried(data);
            return data;
        }

        /// <summary>One player's state. <paramref name="midDay"/>: also where they stand, and whether they are being searched or
        /// chased (then they are arrested when the game is loaded or when they come back).</summary>
        static PlayerSave CapturePlayer(PlayerHeat player, bool midDay)
        {
            var backpack = HeatDirector.FindBackpack(player.NetworkObject);
            var muscle = player.GetComponent<Gains.PlayerMuscle>();
            var saved = new PlayerSave
            {
                Bicycle = player.GetComponent<FirstPersonController>()?.SavedBike ?? Vector4.zero,
                Look = player.GetComponent<PlayerIdentity>()?.Look ?? 0,
                Muscle = muscle != null ? muscle.Muscle : 0f,
                Toned = muscle != null && muscle.Stage >= Gains.MuscleStage.Toned,
                MuscleStage = muscle != null ? (int)muscle.Stage : 0,
                Trained = muscle != null ? muscle.Trained : 0f,
                Protein = muscle != null ? muscle.Protein : 0f,
                Anger = muscle != null ? muscle.Anger : 0f,
                Name = player.DisplayName,
                Heat = player.Heat,
                Jailed = player.IsJailed,
                ReleaseAt = player.ReleaseAt,
                Backpack = backpack != null ? SaveRules.FromSlots(backpack.Snapshot()) : new List<StackSave>(),
            };
            if (midDay && !player.IsJailed)
            {
                saved.FledArrest = player.IsSearched || IsChased(player.OwnerClientId);
                saved.HasPosition = !saved.FledArrest;
                var hideout = HidingSpot.Find(player.Hideout);
                saved.Position = hideout ? hideout.Exit : player.transform.position; // not inside a bin
                saved.Yaw = player.transform.eulerAngles.y;
            }
            return saved;
        }

        static bool IsChased(ulong clientId)
        {
            // An undercover officer who is still shouting GOTCHA is after them too.
            if (StrangerNpc.Instance != null && StrangerNpc.Instance.Closing(clientId))
                return true;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer != null && officer.Pursuing(clientId))
                    return true;
            }
            return false;
        }

        static bool AnyoneChased()
        {
            if (StrangerNpc.Instance != null && StrangerNpc.Instance.Phase == StrangerPhase.Gotcha)
                return true;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer != null && officer.Mode == OfficerMode.Chase)
                    return true;
            }
            return false;
        }

        /// <summary>Host: solid ground just below, and room to stand (nothing built there since, nobody standing on it).</summary>
        static bool IsClearSpot(Vector3 position)
        {
            if (!Physics.Raycast(position + Vector3.up, Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            return !Physics.CheckCapsule(position + Vector3.up * 0.55f, position + Vector3.up * 1.45f, 0.3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        float AutosaveHours => m_Settings != null ? m_Settings.AutosaveHours : 3f;

        // ================================================================ autosave (host)

        /// <summary>Host: the autosave is due. It waits while anyone is searched or chased or a raid is on.</summary>
        void ServerTryAutosave(double now)
        {
            var searched = PlayerHeat.All.Any(p => p != null && p.IsSearched);
            if (SaveRules.AutosaveBlocked(searched, AnyoneChased(), Raids.RaidDirector.IsActive))
                return; // tried again on the next tick
            if (ServerSave() != null)
                Debug.Log($"Autosaved at {GameClock.Format(now)}.");
            m_NextAutosaveAt = SaveRules.NextAutosave(now, AutosaveHours);
        }

        /// <summary>
        /// Host: the host is leaving (back to the menu or quitting), so save now. During a raid the last autosave stands, so the
        /// raid comes again. Anyone in the middle of a search or chase is saved as caught.
        /// </summary>
        /// <returns>False when the game should have been saved but couldn't be.</returns>
        public bool ServerSaveOnLeave()
        {
            if (m_SavedOnLeave || !IsServer || !IsSpawned || !m_Started || Raids.RaidDirector.IsActive)
                return true;
            m_SavedOnLeave = ServerSave(patience: SaveFile.LeavingPatience) != null;
            if (m_SavedOnLeave)
                Debug.Log("Saved the game on leaving.");
            return m_SavedOnLeave;
        }

        /// <summary>The window is closing (see SessionService). False when the menu asks the player first.</summary>
        public bool ServerMayQuit()
        {
            // Asked only once, so the window always closes the second time. Without a screen there is nobody to ask.
            if (ServerSaveOnLeave() || m_QuitWarned || QuitUnsaved == null || Application.isBatchMode)
                return true;
            m_QuitWarned = true;
            QuitUnsaved.Invoke();
            return false;
        }

        /// <summary>Host: whether the window may close without a save. The player said so, or went back to the game.</summary>
        public void AllowUnsavedQuit(bool allow) => m_QuitWarned = allow;

#if UNITY_EDITOR
        void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingPlayMode)
                ServerSaveOnLeave();
        }
#endif

        /// <summary>
        /// Host: a friend left. Their state goes into the saved list (and the file), so they come back where they left, with what
        /// they had. Leaving in the middle of a search or chase counts as being caught.
        /// </summary>
        void OnServerPlayerLeaving(PlayerHeat player)
        {
            var manager = NetworkManager;
            if (!m_Started || player == null || manager == null || manager.ShutdownInProgress || player.OwnerClientId == NetworkManager.ServerClientId)
                return;
            try
            {
                m_Loaded ??= new SaveData();
                SaveRules.UpsertPlayer(m_Loaded, CapturePlayer(player, true));
                m_ClaimedNames.Remove(player.DisplayName.Trim().ToLowerInvariant());
                m_PlayersHandled.Remove(player.NetworkObjectId);
                m_FirstSeen.Remove(player.NetworkObjectId);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not keep {player.DisplayName}'s state: {e.Message}");
                return;
            }
            // Written at once (after their object is gone), so a host crash later does not lose it.
            m_SaveAfterLeave = true;
        }

        bool m_SaveAfterLeave;

        static IEnumerable<VendorNpc> Vendors() =>
            FindObjectsByType<VendorNpc>().OrderBy(v => v.name);

        void ServerApplyWorld(SaveData data)
        {
            m_Applying = true;
            try
            {
                // 0.1.12: the crates are gone, so their empty wrappers become the store-bought packaging they stood for.
                if (data.Version < 6 && DisguiseDirector.Instance != null && DisguiseDirector.Instance.CratesRetired)
                {
                    DisguiseDirector.Instance.CrateToStore(GameState.Instance.Catalog, out var from, out var to);
                    var swapped = SaveRules.ReplaceProducts(data, from, to);
                    if (swapped > 0)
                        Debug.Log($"Older save: {swapped} crate wrappers became store-bought packaging.");
                }
                // 0.1.17: the crew starts in the lock-up; an older save with progress keeps the garage, laid out as it was.
                if (Base.FurnitureDirector.Instance != null
                    && Base.HideoutRules.Migrate(data, Base.FurnitureDirector.Instance.GarageUpgrade, Base.FurnitureDirector.Instance.LegacyPieces()))
                    Debug.Log("Older save: the crew keeps the garage, with everything where it stood.");
                // Resolve pre-lock-up garage poses first. Grant the former defaults before loading the upgrade mask.
                foreach (var piece in Base.Furniture.All)
                    if (piece) Base.HideoutRules.KeepStarterFurniture(data,piece.Id,piece.DefaultPosition,piece.DefaultYaw);
                GameState.Instance.ServerLoad(data.Time, data.Cash, data.CleanCash);
                HeatDirector.Instance.ServerResetDecay(); // the clock just jumped to the saved time; that is not time passing
                foreach (var muscle in Gains.PlayerMuscle.All)
                {
                    if (muscle != null)
                        muscle.ServerResetClock();
                }
                if (Regime.RegimeDirector.Instance != null)
                    Regime.RegimeDirector.Instance.ServerLoad(data);
                HeatDirector.Instance.ServerDebugSetDistrictHeat(data.DistrictHeat);
                // Before the fridge: buying the fridge upgrade rebases what is in it, and the saved fridge is already right.
                if (Progress.ProgressDirector.Instance != null)
                    Progress.ProgressDirector.Instance.ServerLoad(data);

                // Furniture first (0.1.16): the fridge and the bench shelf move with their pieces.
                if (Base.FurnitureDirector.Instance != null)
                    Base.FurnitureDirector.Instance.ServerLoad(data);
                if (Powder.BlendDirector.Instance != null)
                    Powder.BlendDirector.Instance.ServerLoad(data);
                if (Raids.RaidDirector.Instance != null)
                    Raids.RaidDirector.Instance.ServerLoad(data);
                if (LaundryDirector.Instance != null)
                    LaundryDirector.Instance.ServerLoad(data);
                if (DinerDirector.Instance != null)
                    DinerDirector.Instance.ServerLoad(data);
                if (RationDirector.Instance != null)
                    RationDirector.Instance.ServerLoad(data);
                if (NestDirector.Instance != null)
                    NestDirector.Instance.ServerLoad(data);
                if (World.SewerDirector.Instance != null)
                    World.SewerDirector.Instance.ServerLoad(data);
                if (World.MinistryDirector.Instance != null)
                    World.MinistryDirector.Instance.ServerLoad(data);
                if (World.LiberationDirector.Instance != null)
                    World.LiberationDirector.Instance.ServerLoad(data);
                if (Heist.HeistDirector.Instance != null)
                    Heist.HeistDirector.Instance.ServerLoad(data);
                m_DemandSeed = data.DemandSeed; // 0 in older saves: a new one is drawn
                m_TrendDay = 0;

                var fridge = AllContainers().FirstOrDefault(c => c.Kind == ContainerKind.Fridge);
                if (fridge != null)
                    fridge.ServerApply(SaveRules.ToSlots(data.Fridge, fridge.Capacity));
                var shelf = AllContainers().FirstOrDefault(c => c.Kind == ContainerKind.Shelf);
                if (shelf != null)
                    shelf.ServerApply(SaveRules.ToSlots(data.BenchShelf, shelf.Capacity));

                SalesDirector.Instance.ServerLoadListed(data.Version, data.ListedProducts);
                SalesDirector.Instance.ServerLoadPrices(data.ListPrices);
                SalesDirector.Instance.ServerLoadCustomers(data.Customers
                    .Select(SaveRules.ToCustomer)
                    .ToList());
                SalesDirector.Instance.ServerLoadGrowth(data.BuyerGrowth, data.NextGymInspection);
                SalesDirector.Instance.ServerLoadMemories(data.Memories);
                SalesDirector.Instance.ServerLoadSnitch(data);
                SalesDirector.Instance.ServerLoadSpecial(data);
                if (Runners.RunnerDirector.Instance != null)
                    Runners.RunnerDirector.Instance.ServerLoad(data);

                var vendors = Vendors().ToList();
                for (var i = 0; i < vendors.Count && i < data.VendorTrust.Count; i++)
                    vendors[i].ServerSetTrust(data.VendorTrust[i]);

                DisguiseDirector.Instance.ServerLoad(data.CoverFlags);
                Debug.Log($"Loaded the saved game: {GameClock.Format(data.Time)}, ${data.Cash}, {data.Players.Count} saved players.");
            }
            finally
            {
                m_Applying = false;
            }
        }

        /// <summary>Gives each player their saved backpack, heat and jail time, matched by name, once their name has arrived.</summary>
        void ServerClaimPlayers()
        {
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || m_PlayersHandled.Contains(player.NetworkObjectId))
                    continue;
                if (!m_FirstSeen.TryGetValue(player.NetworkObjectId, out var seen))
                    m_FirstSeen[player.NetworkObjectId] = seen = Time.time;
                var identity = player.GetComponent<PlayerIdentity>();
                var nameArrived = identity == null || identity.DisplayName.Value.ToString() != $"Player {identity.Slot.Value + 1}";
                if (!nameArrived && Time.time - seen < k_NameWaitSeconds)
                    continue;
                m_PlayersHandled.Add(player.NetworkObjectId);

                var saved = SaveRules.ClaimPlayer(m_Loaded, player.DisplayName, m_ClaimedNames);
                if (saved == null)
                    continue; // somebody new: an empty backpack
                if (identity != null)
                    identity.ServerRestoreLook(saved.Look);
                player.GetComponent<FirstPersonController>()?.RestoreBike(saved.Bicycle);
                var backpack = HeatDirector.FindBackpack(player.NetworkObject);
                if (backpack != null)
                    backpack.ServerApply(SaveRules.ToSlots(saved.Backpack, backpack.Capacity));
                player.ServerSetHeat(saved.Heat);
                var muscle = player.GetComponent<Gains.PlayerMuscle>();
                if (muscle != null)
                {
                    muscle.ServerLoad(saved.Muscle, SaveRules.StageOf(saved), saved.Trained, saved.Protein);
                    muscle.ServerLoadAnger(saved.Anger);
                }
                if (saved.Jailed && saved.ReleaseAt > Now)
                    HeatDirector.Instance.ServerJailOnLoad(player, saved.ReleaseAt);
                else if (saved.FledArrest)
                    HeatDirector.Instance.ServerArrestOnReturn(player); // left mid-search or mid-chase: caught on return
                else if (SaveRules.TryRestorePosition(saved, m_Settings != null ? m_Settings.Jail : default, out var position, out var yaw)
                         && IsClearSpot(position))
                    player.TeleportRpc(position, yaw); // back where they stood; otherwise they stay at their spawn point
            }
        }
    }
}
