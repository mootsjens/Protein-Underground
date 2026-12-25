using System;
using System.Collections.Generic;
using System.Linq;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Sales;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Regime
{
    /// <summary>
    /// Minister Basil Thyme's regime. The host keeps the active decrees (synced as indices into the settings'
    /// list), watches what the team does, and at the end of every few days enacts a decree that reacts to it.
    /// Every peer works out the decrees' combined effect (<see cref="Modifiers"/>) and the propaganda slogans
    /// from the synced state.
    /// </summary>
    public partial class RegimeDirector : NetworkBehaviour
    {
        [SerializeField] RegimeSettings m_Settings;

        NetworkList<int> m_Active;
        readonly NetworkVariable<int> m_LastPicked = new NetworkVariable<int>(-1);
        readonly NetworkVariable<int> m_RecentArrests = new NetworkVariable<int>();
        // Today's street event (0.1.33), an index into the settings' list or -1. Picked by the day director with the trend.
        readonly NetworkVariable<int> m_Event = new NetworkVariable<int>(StreetEventRules.None);
        // Clerk Parsnip (0.1.33): one lost decree per decree. Not saved: a loaded game can bribe him again.
        readonly NetworkVariable<bool> m_RepealUsed = new NetworkVariable<bool>();

        // Host only.
        readonly TeamActivity m_Activity = new TeamActivity();
        int m_ArrestsToday, m_ArrestsYesterday;

        static RegimeModifiers s_Modifiers = RegimeModifiers.None;
        List<string> m_Slogans = new List<string>();
        float m_SlogansBuiltAt = -10f;

        public static RegimeDirector Instance { get; private set; }

        /// <summary>The combined effect of the active decrees (none when there is no regime in the scene).</summary>
        public static RegimeModifiers Modifiers => s_Modifiers;

        public RegimeSettings Settings => m_Settings;
        public int ActiveCount => m_Active != null ? m_Active.Count : 0;
        public int RecentArrests => m_RecentArrests.Value;
        public TeamActivity Activity => m_Activity;

        /// <summary>Whether Clerk Parsnip has already lost a decree since the last one came in.</summary>
        public bool RepealUsed => m_RepealUsed.Value;

        /// <summary>Raised on the client that asked Clerk Parsnip, with his answer.</summary>
        public static event Action<RepealResult> RepealAnswered;

        /// <summary>Today's street event, or null.</summary>
        public StreetEvent Event =>
            m_Settings != null && m_Event.Value >= 0 && m_Event.Value < m_Settings.StreetEvents.Count ? m_Settings.StreetEvents[m_Event.Value] : null;

        /// <summary>Raised on every peer when the active decrees change.</summary>
        public static event Action Changed;

        /// <summary>Raised on every peer when Minister Thyme goes on air with a new decree (its index).</summary>
        public static event Action<int> BroadcastReceived;

        void Awake()
        {
            Instance = this;
            m_Active = new NetworkList<int>();
            m_Reasons = new NetworkList<DecreeReason>();
            m_PaintAt = new double[PosterRules.MaxPosters];
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Active.OnListChanged += OnActiveChanged;
            m_Event.OnValueChanged += OnEventChanged;
            SubscribeFightBack();
            s_BroadcastReasons.Clear(); // static, so the last game's would still be here
            RebuildModifiers();
            if (IsServer)
            {
                SalesDirector.ServerSold += OnServerSold;
                DisguiseDirector.ServerPacked += OnServerPacked;
                HeatDirector.ServerCurfewBroken += OnServerCurfewBroken;
                HeatDirector.ServerArrested += OnServerArrested;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Active.OnListChanged -= OnActiveChanged;
            m_Event.OnValueChanged -= OnEventChanged;
            UnsubscribeFightBack();
            SalesDirector.ServerSold -= OnServerSold;
            DisguiseDirector.ServerPacked -= OnServerPacked;
            HeatDirector.ServerCurfewBroken -= OnServerCurfewBroken;
            HeatDirector.ServerArrested -= OnServerArrested;
            s_Modifiers = RegimeModifiers.None;
            Changed?.Invoke();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                s_Modifiers = RegimeModifiers.None;
            }
            base.OnDestroy();
        }

        void OnActiveChanged(NetworkListEvent<int> change)
        {
            RebuildModifiers();
            Changed?.Invoke();
        }

        void OnEventChanged(int previous, int current)
        {
            RebuildModifiers();
            Changed?.Invoke();
        }

        void RebuildModifiers()
        {
            // Today's street event counts like one more decree.
            var decrees = ActiveDecrees();
            if (Event != null)
                decrees.Add(Event.AsDecree());
            if (World.MinistryDirector.OnScreens == World.CrewMessage.Advert)
                decrees.Add(s_CrewAdvert.AsDecree());
            s_Modifiers = new RegimeModifiers(decrees);
            m_SlogansBuiltAt = -10f;
        }

        public DecreeDefinition GetDecree(int index) =>
            m_Settings != null && index >= 0 && index < m_Settings.Decrees.Count ? m_Settings.Decrees[index] : null;

        /// <summary>Active decrees, oldest first.</summary>
        public List<DecreeDefinition> ActiveDecrees()
        {
            var list = new List<DecreeDefinition>();
            if (m_Active == null)
                return list;
            for (var i = 0; i < m_Active.Count; i++)
            {
                var decree = GetDecree(m_Active[i]);
                if (decree != null)
                    list.Add(decree);
            }
            return list;
        }

        /// <summary>The day that ends with the next decree.</summary>
        public int NextDecreeDay(int currentDay)
        {
            var every = m_Settings != null ? Math.Max(1, m_Settings.DecreeEveryDays) : 3;
            return ((currentDay + every - 1) / every) * every;
        }

        // ---------------------------------------------------------------- propaganda (every peer)

        /// <summary>The slogan for a display right now. All peers agree, because it depends only on synced state.</summary>
        public string SloganFor(int displaySlot)
        {
            var state = GameState.Instance;
            if (m_Settings == null || state == null || !state.IsSpawned)
                return string.Empty;
            if (World.MinistryDirector.ScreensTaken)
                return World.MinistryDirector.Slogan(displaySlot);
            if (Time.unscaledTime - m_SlogansBuiltAt > 1f)
            {
                var heat = HeatDirector.Instance != null && HeatDirector.Instance.IsSpawned ? HeatDirector.Instance.DistrictHeat : 0f;
                m_Slogans = RegimeRules.Slogans(m_Settings, ActiveDecrees(), m_RecentArrests.Value, heat);
                Progress.LateGameRules.AddSlogans(m_Slogans, Progress.ProgressDirector.Has(Progress.UpgradeEffect.PirateRadio),
                    Progress.ProgressDirector.Has(Progress.UpgradeEffect.CrewStatue), Progress.ProgressDirector.Has(Progress.UpgradeEffect.ShakeFountain));
                m_SlogansBuiltAt = Time.unscaledTime;
            }
            return RegimeRules.SloganFor(m_Slogans, displaySlot, state.Now, m_Settings.SloganGameMinutes);
        }

        // ---------------------------------------------------------------- host

        void OnServerSold(int product, int units, ulong seller) => m_Activity.RecordSale(product, units);
        void OnServerPacked(int stacks) => m_Activity.CoversPacked += stacks;
        void OnServerCurfewBroken(ulong clientId) => m_Activity.CurfewBreaks++;

        void OnServerArrested(ulong clientId)
        {
            m_Activity.Arrests++;
            m_ArrestsToday++;
            m_RecentArrests.Value = m_ArrestsToday + m_ArrestsYesterday;
        }

        /// <summary>
        /// Host, at the end of a day (after the clock moved to the next morning): on a decree day the Ministry picks
        /// a decree that reacts to what the team did, and Minister Thyme announces it. Returns the decree index or -1.
        /// </summary>
        public int ServerOnDayEnded(int endedDay)
        {
            if (!IsServer || m_Settings == null)
                return -1;
            m_ArrestsYesterday = m_ArrestsToday;
            m_ArrestsToday = 0;
            m_RecentArrests.Value = m_ArrestsYesterday;

            ServerExpireDecrees(endedDay);
            if (!RegimeRules.IsDecreeDay(endedDay, m_Settings.DecreeEveryDays))
                return -1;
            if (ServerStalls(endedDay))
                return -1;
            var catalog = GameState.Instance != null ? GameState.Instance.Catalog : null;
            var active = ActiveIndices();
            var picked = RegimeRules.Pick(m_Settings.Decrees, active, m_LastPicked.Value, m_Activity, catalog, UnityEngine.Random.value);
            if (picked < 0)
                return -1;
            var weights = m_Settings.Decrees.Select((d, i) => RegimeRules.IsEligible(i, active, m_LastPicked.Value)
                ? $"{d.DisplayName} {RegimeRules.Weight(d, m_Activity, catalog):0.#}"
                : $"{d.DisplayName} (not eligible)");
            Debug.Log($"[Regime] End of day {endedDay}: the Ministry enacts '{GetDecree(picked).DisplayName}'. Weights: {string.Join(", ", weights)}");
            var reason = ServerReason(picked, m_Activity);
            ServerEnact(picked, reason);
            m_Activity.Clear();
            BroadcastRpc(picked, ToFixed(reason));
            return picked;
        }

        /// <summary>Host: puts a decree in force now (the oldest expires past the limit). <paramref name="reason"/>: what the Ministry
        /// says caused it; null for a quiet one.</summary>
        public void ServerEnact(int decree, string reason = null)
        {
            if (!IsServer || GetDecree(decree) == null)
                return;
            var active = ActiveIndices();
            RegimeRules.Enact(active, decree, m_Settings.MaxActive);
            ServerSetActive(active);
            m_LastPicked.Value = decree;
            m_RepealUsed.Value = false; // a new decree: Clerk Parsnip takes envelopes again
            var today = GameState.Instance != null ? GameState.Instance.Day : 0;
            ServerSetReason(decree, reason ?? ServerReason(decree, null), RegimeRules.EndsAfterDay(today, GetDecree(decree).DurationDays));
        }

        /// <summary>Host, at the end of a day: decrees with a set length that run out today end, with a word from the Ministry.</summary>
        void ServerExpireDecrees(int endedDay)
        {
            var active = ActiveIndices();
            var ended = active.Where(d => RegimeRules.RunsOut(EndsAfterDay(d), endedDay)).ToList();
            if (ended.Count == 0)
                return;
            foreach (var decree in ended)
            {
                active.Remove(decree);
                Debug.Log($"[Regime] '{GetDecree(decree)?.DisplayName}' ran out at the end of day {endedDay}.");
            }
            ServerSetActive(active);
            foreach (var decree in ended)
                ExpiredRpc(decree);
        }

        [Rpc(SendTo.Everyone)]
        void ExpiredRpc(int decree)
        {
            var d = GetDecree(decree);
            if (d != null && m_Settings != null && GameState.Instance != null)
                UI.PhoneController.PushLocalText(m_Settings.MinisterName, $"The {d.DisplayName} has ended. Citizens behaved adequately. Do not get used to it.", GameState.Instance.Now);
        }

        /// <summary>Asks Clerk Parsnip to lose an active decree's paperwork, for an envelope of crew cash.</summary>
        public void RequestRepeal(int decree) => RepealRpc(decree);

        [Rpc(SendTo.Server)]
        void RepealRpc(int decree, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var state = GameState.Instance;
            var active = ActiveIndices();
            var progress = Progress.ProgressDirector.Instance;
            var result = m_Settings == null || state == null ? RepealResult.NotActive
                : RegimeRules.CheckRepeal(m_RepealUsed.Value, progress != null ? progress.Rank : 0, m_Settings.RepealRank,
                    active.Contains(decree), state.Cash, m_Settings.RepealCost);
            if (result == RepealResult.Ok && state.TrySpend(m_Settings.RepealCost))
            {
                active.Remove(decree);
                ServerSetActive(active);
                m_RepealUsed.Value = true;
                Debug.Log($"[Regime] Clerk Parsnip loses the paperwork for '{GetDecree(decree).DisplayName}' (${m_Settings.RepealCost}).");
                RepealedRpc(decree);
            }
            else if (result == RepealResult.Ok)
                result = RepealResult.TooPoor;
            RepealAnswerRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void RepealAnswerRpc(RepealResult result, RpcParams rpcParams) => RepealAnswered?.Invoke(result);

        [Rpc(SendTo.Everyone)]
        void RepealedRpc(int decree)
        {
            var d = GetDecree(decree);
            if (d != null && m_Settings != null && GameState.Instance != null)
                UI.PhoneController.PushLocalText(m_Settings.ClerkName, m_Settings.RepealText.Replace("{decree}", d.DisplayName), GameState.Instance.Now);
        }

        List<int> ActiveIndices()
        {
            var list = new List<int>();
            for (var i = 0; i < m_Active.Count; i++)
                list.Add(m_Active[i]);
            return list;
        }

        void ServerSetActive(List<int> active)
        {
            m_Active.Clear();
            foreach (var index in active)
                m_Active.Add(index);
            ServerPruneReasons();
        }

        /// <summary>Host, each morning (and after a load): today's street event, texted to everyone when there is one.</summary>
        public void ServerSetEvent(int index)
        {
            if (!IsServer || m_Settings == null)
                return;
            m_Event.Value = index >= 0 && index < m_Settings.StreetEvents.Count ? index : StreetEventRules.None;
            if (m_Event.Value != StreetEventRules.None)
                EventTextRpc(m_Event.Value);
        }

        [Rpc(SendTo.Everyone)]
        void EventTextRpc(int index)
        {
            var e = m_Settings != null && index >= 0 && index < m_Settings.StreetEvents.Count ? m_Settings.StreetEvents[index] : null;
            if (e == null || GameState.Instance == null)
                return;
            var normalCurfew = Days.DayDirector.Instance != null && Days.DayDirector.Instance.Settings != null ? Days.DayDirector.Instance.Settings.CurfewHour : 21f;
            UI.PhoneController.PushLocalText(m_Settings.EventSender, StreetEventRules.Announcement(e, normalCurfew), GameState.Instance.Now);
        }

        /// <summary>Host: replays the broadcast for a decree (for testing).</summary>
        public void ServerBroadcast(int decree)
        {
            if (IsServer && GetDecree(decree) != null)
                BroadcastRpc(decree, ToFixed(ReasonFor(decree)));
        }

        [Rpc(SendTo.Everyone)]
        void BroadcastRpc(int decree, FixedString512Bytes reason)
        {
            s_BroadcastReasons[decree] = reason.ToString();
            BroadcastReceived?.Invoke(decree);
        }

        // ---------------------------------------------------------------- saving (host)

        public void ServerCapture(Days.SaveData data)
        {
            data.ActiveDecrees = ActiveDecrees().Select(d => d.Id).ToList();
            var last = GetDecree(m_LastPicked.Value);
            data.LastDecree = last != null ? last.Id : string.Empty;
            data.Activity = m_Activity.Copy();
            data.ArrestsToday = m_ArrestsToday;
            data.ArrestsYesterday = m_ArrestsYesterday;
            ServerCapturePosters(data);
            CaptureReasons(data);
            data.Resistance = m_Resistance.Value;
        }

        public void ServerLoad(Days.SaveData data)
        {
            if (!IsServer || m_Settings == null || data == null)
                return;
            var active = new List<int>();
            foreach (var id in data.ActiveDecrees ?? new List<string>())
            {
                var index = m_Settings.Decrees.FindIndex(d => d != null && d.Id == id);
                if (index >= 0 && !active.Contains(index))
                    active.Add(index);
            }
            ServerSetActive(active);
            LoadReasons(data);
            m_Resistance.Value = Math.Max(0, data.Resistance);
            m_LastPicked.Value = m_Settings.Decrees.FindIndex(d => d != null && d.Id == data.LastDecree);
            m_Activity.Clear();
            if (data.Activity != null)
            {
                m_Activity.UnitsSold.AddRange(data.Activity.UnitsSold);
                m_Activity.CoversPacked = data.Activity.CoversPacked;
                m_Activity.CurfewBreaks = data.Activity.CurfewBreaks;
                m_Activity.Deals = data.Activity.Deals;
                m_Activity.Arrests = data.Activity.Arrests;
            }
            ServerLoadPosters(data);
            m_ArrestsToday = data.ArrestsToday;
            m_ArrestsYesterday = data.ArrestsYesterday;
            m_RecentArrests.Value = m_ArrestsToday + m_ArrestsYesterday;
        }
    }
}
