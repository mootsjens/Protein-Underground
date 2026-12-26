using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    public enum LawNotice : byte
    {
        DealSeen,
        WavedThrough,
        Fled,
        Released,
        Bailed,
        CurfewSeen,
        /// <summary>A search found a pile of empty wrappers (other = the officer line index).</summary>
        LooseWrappers,
        /// <summary>The forged permit was shown at the checkpoint (once a day).</summary>
        PermitShown,
        /// <summary>An officer saw them running or cycling under the Walk, Don't Run Act.</summary>
        RunningSeen,
        /// <summary>An officer saw them in a group larger than the Assembly Limit (other = the group size).</summary>
        AssemblySeen,
        /// <summary>The host said no to a hiding place (other = <see cref="HideRefusal"/>).</summary>
        HideRefused,
        /// <summary>An officer pulled them out of their hiding place (other = <see cref="HideKind"/>).</summary>
        HideoutFound,
        /// <summary>Out of step with the yoga class (other = 1 when an officer saw it).</summary>
        Wobbled,
        /// <summary>Had to come up for air in the pond.</summary>
        OutOfBreath,
        /// <summary>The officer chasing them called another one over.</summary>
        BackupCalled,
        /// <summary>An officer went to write up the food they threw.</summary>
        LureTaken,
        /// <summary>Lost the officers while hidden (other = <see cref="HideKind"/>).</summary>
        SlippedAway,
        /// <summary>A police dog is getting interested in them (other = which dog).</summary>
        DogScent,
        /// <summary>A police dog found what they're carrying (other = which dog).</summary>
        DogFound,
        /// <summary>The first police dogs are out on the street (for everybody).</summary>
        DogsOut,
        /// <summary>An officer who has only just written up thrown food saw another piece land, and let it lie.</summary>
        LureIgnored,
    }

    /// <summary>
    /// Host-owned law enforcement: district heat, heat decay, searches (by patrol officers and at the
    /// checkpoint), fines, arrests, jail time and bail. Every decision is made here with the pure rules in
    /// <see cref="HeatRules"/>, <see cref="SearchRules"/> and <see cref="JailRules"/>; clients only ask for bail.
    /// </summary>
    public partial class HeatDirector : NetworkBehaviour
    {
        const float k_TickSeconds = 0.2f;

        [SerializeField] HeatSettings m_Settings;
        [SerializeField] Transform m_JailCell;
        [SerializeField] Transform m_JailDoor;
        [SerializeField] Transform m_JailDesk;
        [Tooltip("Walking into this box (world space) is walking through the checkpoint.")]
        [SerializeField] Vector3 m_CheckpointCentre = new Vector3(0f, 1f, -64f);
        [SerializeField] Vector3 m_CheckpointSize = new Vector3(14f, 4f, 3f);
        [SerializeField] OfficerNpc m_CheckpointOfficer;

        readonly NetworkVariable<float> m_DistrictHeat = new NetworkVariable<float>();

        class Search
        {
            public PlayerHeat Target;
            public OfficerNpc Officer;
            public SearchKind Kind;
            public float EndsAt;
            /// <summary>The forged permit was shown: the search treats the player as low heat.</summary>
            public bool Permit;
        }

        readonly List<Search> m_Searches = new List<Search>();
        readonly Dictionary<ulong, bool> m_InGate = new Dictionary<ulong, bool>();
        readonly HashSet<ulong> m_StoryChecked = new HashSet<ulong>(); // The Kevin Job: players whose day-one checkpoint check is done
        readonly Dictionary<ulong, float> m_GateCooldownUntil = new Dictionary<ulong, float>();
        double m_LastDecayAt = double.NaN;
        float m_NextTick;

        public static HeatDirector Instance { get; private set; }

        public HeatSettings Settings => m_Settings;
        public float DistrictHeat => m_DistrictHeat.Value;
        public Vector3 JailDeskPosition => m_JailDesk != null ? m_JailDesk.position : transform.position;
        public Bounds CheckpointBounds => new Bounds(m_CheckpointCentre, m_CheckpointSize);

        /// <summary>Every peer: a search ended (player, verdict, units confiscated, fine, line index).</summary>
        public static event Action<ulong, SearchVerdict, int, int, int> SearchResolved;
        /// <summary>Every peer: something worth a notification happened to a player (player, kind, other player).</summary>
        public static event Action<ulong, LawNotice, ulong> NoticeReceived;
        /// <summary>The client that asked to pay bail, with the host's answer.</summary>
        public static event Action<BailResult> BailAnswered;
        public event Action Changed;

        void Awake() => Instance = this;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_DistrictHeat.OnValueChanged += OnDistrictChanged;
            m_StoryChecked.Clear();
            m_HeatDogs = m_DogsWanted = DebugDogs = 0;
        }

        public override void OnNetworkDespawn() => m_DistrictHeat.OnValueChanged -= OnDistrictChanged;

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnDistrictChanged(float previous, float current) => Changed?.Invoke();

        public static InventoryContainer FindBackpack(NetworkObject player)
        {
            if (player == null)
                return null;
            foreach (var container in player.GetComponentsInChildren<InventoryContainer>())
            {
                if (container.Kind == ContainerKind.Backpack)
                    return container;
            }
            return null;
        }

        public static PlayerHeat FindPlayer(ulong clientId)
        {
            foreach (var player in PlayerHeat.All)
            {
                if (player != null && player.OwnerClientId == clientId)
                    return player;
            }
            return null;
        }

        public static bool[] ContrabandMask() =>
            GameState.Instance != null && GameState.Instance.Catalog != null ? GameState.Instance.Catalog.ContrabandMask() : null;

        static float[] CurrentProtections() =>
            DisguiseDirector.Instance != null ? DisguiseDirector.Instance.Protections() : new float[0];

        public static bool CarriesUndisguised(PlayerHeat player)
        {
            if (Heist.HeistDirector.Carrying(player))
                return true; // a crate that says MINISTRY on it
            var backpack = player != null ? FindBackpack(player.NetworkObject) : null;
            return backpack != null && SearchRules.CarriesUndisguised(backpack.Snapshot(), ContrabandMask());
        }

        // ================================================================ heat (host)

        public void ServerAddHeat(PlayerHeat player, float amount) => ServerAddHeat(player, amount, 1f);

        /// <param name="districtShare">How much of the district's part counts: a friend at the Ministry loses some of it.</param>
        void ServerAddHeat(PlayerHeat player, float amount, float districtShare)
        {
            if (!IsServer || player == null || amount <= 0f || World.LiberationDirector.OnTheDay)
                return;
            player.ServerSetHeat(HeatRules.Add(player.Heat, amount));
            m_DistrictHeat.Value = HeatRules.Add(m_DistrictHeat.Value, HeatRules.DistrictGain(amount, m_Settings) * districtShare);
        }

        /// <summary>The district's part of the heat of a deal.</summary>
        static float DealShare => Progress.ProgressDirector.Has(Progress.UpgradeEffect.MinistryFriend) ? Progress.LateGameRules.FriendDistrictHeat : 1f;

        /// <summary>Host: a player finished a deal at a position. Officers who see it get very suspicious.</summary>
        public void ServerReportDeal(ulong clientId, Vector3 position, float heatScale = 1f)
        {
            var player = FindPlayer(clientId);
            if (!IsServer || player == null)
                return;
            var seen = false;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || !officer.IsOnDuty || !officer.CanSee(position + Vector3.up * 1.2f))
                    continue;
                seen = true;
                officer.ServerAddSuspicion(clientId, m_Settings.DealSeenSuspicion);
                officer.ServerWitnessed(clientId);
            }
            ServerAddHeat(player, m_Settings.DealHeat * Mathf.Max(0f, heatScale) + (seen ? m_Settings.DealSeenHeat : 0f), DealShare);
            if (seen)
                NoticeRpc(clientId, LawNotice.DealSeen, clientId);
        }

        /// <summary>Host (0.1.9): district heat that belongs to no player, for example a runner caught by an officer.</summary>
        public void ServerAddDistrictHeat(float amount)
        {
            if (IsServer && amount > 0f)
                m_DistrictHeat.Value = HeatRules.Add(m_DistrictHeat.Value, amount);
        }

        /// <summary>Host (0.1.9): a runner finished a deal. It warms up the district, and officers who see it get suspicious of the runner.</summary>
        public void ServerReportRunnerDeal(ulong suspicionKey, Vector3 position, float heatScale = 1f)
        {
            if (!IsServer)
                return;
            var seen = false;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || !officer.IsOnDuty || !officer.CanSee(position + Vector3.up * 1.2f))
                    continue;
                seen = true;
                officer.ServerAddSuspicion(suspicionKey, m_Settings.DealSeenSuspicion);
            }
            ServerAddDistrictHeat(HeatRules.DistrictGain(m_Settings.DealHeat * Mathf.Max(0f, heatScale) + (seen ? m_Settings.DealSeenHeat : 0f), m_Settings) * DealShare);
        }

        /// <summary>Host (0.1.30): a raid found nothing, and the district relaxes.</summary>
        public void ServerCoolDistrict(float amount)
        {
            if (IsServer && amount > 0f)
                m_DistrictHeat.Value = HeatRules.Add(m_DistrictHeat.Value, -amount);
        }

        /// <summary>Host (0.1.30): taken away in a raid. Their backpack stays behind as evidence.</summary>
        public void ServerRaidArrest(PlayerHeat target)
        {
            var backpack = target != null ? FindBackpack(target.NetworkObject) : null;
            if (IsServer && backpack != null && !target.IsJailed)
                ServerArrest(target, backpack);
        }

        /// <summary>Host (autosave): they left in the middle of a search or a chase, so they are caught the moment they come back.</summary>
        public void ServerArrestOnReturn(PlayerHeat target)
        {
            var backpack = target != null ? FindBackpack(target.NetworkObject) : null;
            if (IsServer && backpack != null && !target.IsJailed)
                ServerArrest(target, backpack);
        }

        public static float[] ProtectionsNow() => CurrentProtections();

        /// <summary>Host hook for milestone 6: a player was seen out after curfew.</summary>
        /// <param name="cooldownSeconds">Real seconds before the same player is reported again.</param>
        /// <returns>True when the break was counted (not still in the cooldown).</returns>
        public bool ServerReportCurfewBreak(ulong clientId, float cooldownSeconds = 30f)
        {
            var player = FindPlayer(clientId);
            if (!IsServer || player == null)
                return false;
            if (m_CurfewCooldownUntil.TryGetValue(clientId, out var until) && Time.time < until)
                return false;
            m_CurfewCooldownUntil[clientId] = Time.time + cooldownSeconds;
            ServerAddHeat(player, m_Settings.CurfewHeat);
            NoticeRpc(clientId, LawNotice.CurfewSeen, clientId);
            ServerCurfewBroken?.Invoke(clientId);
            return true;
        }

        readonly Dictionary<ulong, float> m_CurfewCooldownUntil = new Dictionary<ulong, float>();

        /// <summary>Host only: a player was arrested (for the day's summary).</summary>
        public static event Action<ulong> ServerArrested;

        /// <summary>Host only: an officer reported a player out after curfew.</summary>
        public static event Action<ulong> ServerCurfewBroken;

        /// <summary>Host: releases everyone whose jail time is up and sends them home instead of to the jail door.</summary>
        public void ServerReleaseDueToHome(double now, Func<PlayerHeat, (Vector3 position, float yaw)> home)
        {
            if (!IsServer)
                return;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsJailed || !JailRules.ShouldRelease(now, player.ReleaseAt))
                    continue;
                player.ServerRelease();
                player.ServerSetHeat(JailRules.HeatAfterRelease(player.Heat, m_Settings));
                var (position, yaw) = home(player);
                player.TeleportRpc(position, yaw);
                NoticeRpc(player.OwnerClientId, LawNotice.Released, player.OwnerClientId);
            }
        }

        /// <summary>Host: puts a player back in the cell when a saved game is loaded.</summary>
        public void ServerJailOnLoad(PlayerHeat player, double releaseAt)
        {
            if (!IsServer || player == null)
                return;
            var line = UnityEngine.Random.Range(0, Mathf.Max(1, m_Settings.JailLines.Length));
            player.ServerJail(releaseAt, line);
            if (m_JailCell != null)
                player.TeleportRpc(m_JailCell.position, m_JailCell.eulerAngles.y);
        }

        /// <summary>Host: a player ran away from an officer who wanted to search them.</summary>
        public void ServerReportFled(PlayerHeat player)
        {
            if (!IsServer || player == null)
                return;
            var hidden = player.IsHidden;
            ServerAddHeat(player, m_Settings.FledHeat * (hidden ? HideRules.CleanGetawayHeat : 1f));
            NoticeRpc(player.OwnerClientId, hidden ? LawNotice.SlippedAway : LawNotice.Fled,
                hidden ? (ulong)player.Hiding : player.OwnerClientId);
        }

        // ================================================================ searches (host)

        public bool IsSearching(OfficerNpc officer)
        {
            foreach (var search in m_Searches)
            {
                if (search.Officer == officer)
                    return true;
            }
            return false;
        }

        public bool ServerStartSearch(PlayerHeat target, OfficerNpc officer, SearchKind kind, bool permit = false)
        {
            if (!IsServer || target == null || officer == null || !officer.IsOnDuty || target.IsBusy || IsSearching(officer))
                return false;
            // Out of control with rage: whoever grabs them hits the floor instead.
            var rage = target.GetComponent<Gains.PlayerMuscle>();
            if (rage != null && rage.IsOutOfControl)
            {
                rage.ServerKnockedDown(officer);
                return false;
            }
            var line = UnityEngine.Random.Range(0, Mathf.Max(1, m_Settings.SearchLines.Length));
            target.ServerStartSearch(officer.transform.position, kind, line);
            Heist.HeistDirector.ServerStopped(target);
            officer.ServerBeginSearch(target);
            m_Searches.Add(new Search { Target = target, Officer = officer, Kind = kind, EndsAt = Time.time + m_Settings.SearchSeconds, Permit = permit });
            return true;
        }

        void ServerFinishSearch(Search search)
        {
            var target = search.Target;
            var state = GameState.Instance;
            var backpack = target != null ? FindBackpack(target.NetworkObject) : null;
            if (target == null || state == null || backpack == null)
            {
                if (search.Officer != null)
                    search.Officer.ServerEndSearch(false);
                return;
            }

            var heatBefore = search.Permit ? 0f : target.Heat; // the permit says "model citizen"
            var slots = backpack.Snapshot();
            var contraband = ContrabandMask();
            var tooManyWrappers = SearchRules.TooManyWrappers(slots, contraband, m_Settings);
            // The Kevin Job (0.1.31): on day one's story, packed goods always get through, and anything in the open is taken
            // without a fine, heat or a cell.
            var story = Progress.StoryMission.Active;
            var outcome = SearchRules.Search(slots, CurrentProtections(), story ? (Func<float>)(() => 0f)
                : search.Kind == SearchKind.Sniffed ? () => 1f // no packaging fools a dog
                : () => UnityEngine.Random.value,
                contraband, m_Settings, Powder.BlendDirector.SearchFactors);
            var verdict = SearchVerdict.Clean;
            var fine = 0;
            var units = outcome.UnitsFound;
            // Seen handing goods over: no cover story works. Anything illegal on you, and you go to jail. (Not on day one's story,
            // which keeps its gentle rules.) The normal search above worked on a copy, so this looks at the whole bag again.
            // The same goes for a crate from the Ministry's own Evidence Room: crate, backpack, fine and a cell.
            var withCrate = Heist.HeistDirector.ServerWasCaughtCarrying(target.OwnerClientId, out var crateUnits);
            // An undercover officer has the goods in his own pocket: he needs nothing more.
            var trapped = search.Officer != null && search.Officer.HoldsEvidence;
            if (withCrate || (search.Kind == SearchKind.Witnessed && !story
                && (trapped || SearchRules.ContrabandUnits(backpack.Snapshot(), contraband) > 0)))
            {
                fine = state.PayOfficial(SearchRules.Fine(state.Total, m_Settings, Regime.RegimeDirector.Modifiers.FineMultiplier));
                ServerAddHeat(target, m_Settings.FailedSearchHeat);
                units = ServerArrest(target, backpack) + crateUnits;
                target.ServerEndSearch();
                if (search.Officer != null)
                    search.Officer.ServerEndSearch(true);
                var caughtLine = UnityEngine.Random.Range(0, Mathf.Max(1, m_Settings.CaughtLines.Length));
                SearchResultRpc(target.OwnerClientId, SearchVerdict.Arrested, units, fine, caughtLine);
                return;
            }
            if (outcome.Caught)
            {
                Heist.HeistDirector.ServerRecordSeized(backpack.Snapshot(), slots);
                backpack.ServerApply(slots);
                verdict = SearchVerdict.Caught;
            }
            if (outcome.Caught && !story)
            {
                fine = state.PayOfficial(SearchRules.Fine(state.Total, m_Settings, Regime.RegimeDirector.Modifiers.FineMultiplier));
                ServerAddHeat(target, m_Settings.FailedSearchHeat);
                if (SearchRules.ShouldArrest(heatBefore, m_Settings))
                {
                    units += ServerArrest(target, backpack);
                    verdict = SearchVerdict.Arrested;
                }
            }

            target.ServerEndSearch();
            if (search.Officer != null)
                search.Officer.ServerEndSearch(outcome.Caught);
            // A pile of empty wrappers proves nothing, but the officer makes a note of it.
            if (tooManyWrappers && verdict != SearchVerdict.Arrested)
            {
                ServerAddHeat(target, m_Settings.LooseWrapperHeat);
                var wrapperLine = UnityEngine.Random.Range(0, Mathf.Max(1, m_Settings.LooseWrapperLines.Length));
                NoticeRpc(target.OwnerClientId, LawNotice.LooseWrappers, (ulong)wrapperLine);
            }
            var lines = outcome.Caught ? m_Settings.CaughtLines : m_Settings.CleanLines;
            var line = UnityEngine.Random.Range(0, Mathf.Max(1, lines.Length));
            SearchResultRpc(target.OwnerClientId, verdict, units, fine, line);
        }

        [Rpc(SendTo.Everyone)]
        void SearchResultRpc(ulong clientId, SearchVerdict verdict, int units, int fine, int line) =>
            SearchResolved?.Invoke(clientId, verdict, units, fine, line);

        [Rpc(SendTo.Everyone)]
        void NoticeRpc(ulong clientId, LawNotice notice, ulong other) => NoticeReceived?.Invoke(clientId, notice, other);

        // ================================================================ jail (host)

        /// <summary>Takes everything, moves the player to the cell and starts the jail timer. Returns units taken.</summary>
        int ServerArrest(PlayerHeat target, InventoryContainer backpack)
        {
            var slots = backpack.Snapshot();
            var units = SearchRules.ConfiscateAll(slots, ContrabandMask());
            Heist.HeistDirector.ServerStopped(target);
            Heist.HeistDirector.ServerWasCaughtCarrying(target.OwnerClientId, out _); // settled: they're in the cell
            Heist.HeistDirector.ServerRecordSeized(backpack.Snapshot(), slots);
            backpack.ServerApply(slots);
            var now = GameState.Instance != null ? GameState.Instance.Now : 0;
            var line = UnityEngine.Random.Range(0, Mathf.Max(1, m_Settings.JailLines.Length));
            target.ServerJail(JailRules.ReleaseTime(now, m_Settings), line);
            if (m_JailCell != null)
                target.TeleportRpc(m_JailCell.position, m_JailCell.eulerAngles.y);
            ServerArrested?.Invoke(target.OwnerClientId);
            return units;
        }

        void ServerRelease(PlayerHeat target, bool bailed, ulong payer)
        {
            target.ServerRelease();
            target.ServerSetHeat(JailRules.HeatAfterRelease(target.Heat, m_Settings));
            if (m_JailDoor != null)
                target.TeleportRpc(m_JailDoor.position, m_JailDoor.eulerAngles.y);
            NoticeRpc(target.OwnerClientId, bailed ? LawNotice.Bailed : LawNotice.Released, payer);
        }

        /// <summary>Host, Protein Liberation Day: everybody is out of the cells, and nobody is being looked for.</summary>
        public void ServerAmnesty()
        {
            if (!IsServer)
                return;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned)
                    continue;
                if (player.IsJailed)
                    ServerRelease(player, false, player.OwnerClientId);
                player.ServerSetHeat(0f);
            }
        }

        /// <summary>Host (the Evidence Room job): out of the cell through the vent, and hotter for it.</summary>
        public void ServerBreakOut(PlayerHeat prisoner, Vector3 position, float yaw, float heat)
        {
            if (!IsServer || prisoner == null || !prisoner.IsJailed)
                return;
            prisoner.ServerRelease();
            ServerAddHeat(prisoner, heat);
            prisoner.TeleportRpc(position, yaw);
        }

        public void RequestBail(ulong prisonerClientId) => BailRpc(prisonerClientId);

        [Rpc(SendTo.Server)]
        void BailRpc(ulong prisonerClientId, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var prisoner = FindPlayer(prisonerClientId);
            var state = GameState.Instance;
            var atDesk = InteractionRules.IsClientInRange(NetworkManager, sender, JailDeskPosition);
            var result = JailRules.CheckBail(sender, prisonerClientId, prisoner != null && prisoner.IsJailed, atDesk,
                state != null ? state.Total : 0, m_Settings);
            if (result == BailResult.Ok)
            {
                if (state.TryPayOfficial(m_Settings.Bail))
                    ServerRelease(prisoner, true, sender);
                else
                    result = BailResult.NotEnoughCash;
            }
            BailAnswerRpc(result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void BailAnswerRpc(BailResult result, RpcParams rpcParams) => BailAnswered?.Invoke(result);

        // ================================================================ host simulation

        void Update()
        {
            var state = GameState.Instance;
            ClientWarnPublicOrder();
            if (!IsServer || !IsSpawned || state == null || !state.IsSpawned || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            var now = state.Now;

            DecayHeat(now);
            if (!World.LiberationDirector.OnTheDay)
                ServerCheckPublicOrder();
            ServerTickHideouts();
            ServerTickLures();
            if (!World.LiberationDirector.OnTheDay)
                ServerTickDogs();

            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned) continue;
                player.ServerCheckGesture();
                if (player.IsJailed && JailRules.ShouldRelease(now, player.ReleaseAt))
                    ServerRelease(player, false, player.OwnerClientId);
            }

            for (var i = m_Searches.Count - 1; i >= 0; i--)
            {
                var search = m_Searches[i];
                if (search.Target == null || !search.Target.IsSpawned)
                {
                    if (search.Officer != null)
                        search.Officer.ServerEndSearch(false);
                    m_Searches.RemoveAt(i);
                    continue;
                }
                if (Time.time < search.EndsAt)
                    continue;
                m_Searches.RemoveAt(i);
                ServerFinishSearch(search);
            }

            CheckCheckpoint();
        }

        /// <summary>Host: decays heat up to <paramref name="now"/> straight away (after the clock jumps overnight).</summary>
        public void ServerCatchUpDecay(double now) => DecayHeat(now, true);

        /// <summary>Host: forget the last decay time (after loading a save, which moves the clock).</summary>
        public void ServerResetDecay() => m_LastDecayAt = double.NaN;

        void DecayHeat(double now, bool force = false)
        {
            if (double.IsNaN(m_LastDecayAt) || now < m_LastDecayAt)
            {
                m_LastDecayAt = now;
                return;
            }
            var hours = (now - m_LastDecayAt) * 24.0;
            if (hours <= 0.0 || (hours < 0.1 && !force)) // write about every 6 game minutes (5 real seconds)
                return;
            m_LastDecayAt = now;
            foreach (var player in PlayerHeat.All)
            {
                if (player != null && player.Heat > 0f && !player.IsSearched)
                    player.ServerSetHeat(HeatRules.Decay(player.Heat, hours, m_Settings.PersonalDecayPerHour));
            }
            if (m_DistrictHeat.Value > 0f)
                m_DistrictHeat.Value = HeatRules.Decay(m_DistrictHeat.Value, hours, m_Settings.DistrictDecayPerHour);
        }

        void CheckCheckpoint()
        {
            var bounds = CheckpointBounds;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null)
                    continue;
                var id = player.OwnerClientId;
                var inside = bounds.Contains(player.transform.position + Vector3.up * 0.5f);
                m_InGate.TryGetValue(id, out var wasInside);
                m_InGate[id] = inside;
                if (!inside || wasInside || player.IsBusy || (m_CheckpointOfficer && !m_CheckpointOfficer.AtCheckpoint))
                    continue;
                if (m_GateCooldownUntil.TryGetValue(id, out var until) && Time.time < until)
                    continue;
                m_GateCooldownUntil[id] = Time.time + m_Settings.CheckpointCooldownSeconds;

                var backpack = FindBackpack(player.NetworkObject);
                var slots = backpack != null ? backpack.Snapshot() : new ItemStack[0];
                var multipliers = Regime.RegimeDirector.Modifiers.SearchMultipliers(GameState.Instance != null ? GameState.Instance.Catalog : null);
                var chance = SearchRules.CheckpointChance(player.Heat, slots, CurrentProtections(), m_Settings, multipliers, ContrabandMask());
                // The forged permit (an upgrade): once a day, the first check where it helps treats the player as low heat.
                var lowHeatChance = SearchRules.CheckpointChance(0f, slots, CurrentProtections(), m_Settings, multipliers, ContrabandMask());
                // Somebody told on them: they're picked out more often, permit or not.
                var watched = Sales.SalesDirector.ServerWatchMultiplier(player);
                chance = Mathf.Min(m_Settings.CheckpointMaxChance, chance * watched);
                lowHeatChance = Mathf.Min(m_Settings.CheckpointMaxChance, lowHeatChance * watched);
                var permit = lowHeatChance < chance && Progress.ProgressDirector.Instance != null && Progress.ProgressDirector.Instance.ServerTryUsePermit();
                if (permit)
                {
                    chance = lowHeatChance;
                    NoticeRpc(id, LawNotice.PermitShown, id);
                }
                // The Kevin Job (0.1.31): the first time you walk through with packed goods on day one, the officer checks, and
                // the packing holds. That's the lesson.
                if (Progress.StoryMission.Active && SearchRules.StoryCheckpoint(slots, ContrabandMask()) && m_StoryChecked.Add(id))
                    chance = 1f;
                if (m_CheckpointOfficer != null && UnityEngine.Random.value < chance &&
                    ServerStartSearch(player, m_CheckpointOfficer, SearchKind.Checkpoint, permit))
                    continue;
                NoticeRpc(id, LawNotice.WavedThrough, id);
            }
        }

        // ================================================================ debug (host)

        public void ServerDebugSetHeat(ulong clientId, float heat)
        {
            var player = FindPlayer(clientId);
            if (IsServer && player != null)
                player.ServerSetHeat(heat);
        }

        public void ServerDebugSetDistrictHeat(float heat)
        {
            if (IsServer)
                m_DistrictHeat.Value = HeatRules.Clamp(heat);
        }
    }
}
