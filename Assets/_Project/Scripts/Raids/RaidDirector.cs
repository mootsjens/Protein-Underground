using System;
using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Base;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Powder;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Raids
{
    public enum HushAnswer : byte
    {
        Paid,
        NothingWritten,
        NoCash,
        TooFar,
        TooLate,
    }

    /// <summary>How a raid ended, sent to everyone.</summary>
    public struct RaidReport : INetworkSerializable
    {
        public const ulong Nobody = ulong.MaxValue;

        public RaidVerdict Verdict;
        public int Place;
        public int Units;
        public int Fine;
        public bool Blender;
        public bool Stash;
        public ulong Arrested;
        public int Line;
        public int Answers;
        public int Saved;
        /// <summary>Dirty cash the officers bagged (0.1.31).</summary>
        public int CashSeized;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Verdict);
            serializer.SerializeValue(ref Place);
            serializer.SerializeValue(ref Units);
            serializer.SerializeValue(ref Fine);
            serializer.SerializeValue(ref Blender);
            serializer.SerializeValue(ref Stash);
            serializer.SerializeValue(ref Arrested);
            serializer.SerializeValue(ref Line);
            serializer.SerializeValue(ref Answers);
            serializer.SerializeValue(ref CashSeized);
            serializer.SerializeValue(ref Saved);
        }
    }

    /// <summary>
    /// Raids on the crew's home (0.1.30), owned by the host. Heat that stays high (and Nosy Nigel's notebook) builds a case; when it's
    /// full a tip comes in, and a minute later Minister Basil Thyme's squad searches one of the crew's places: storage, the blender,
    /// and everyone who was home. The host checks the crew’s poses as each part of the search unfolds.
    /// </summary>
    public class RaidDirector : NetworkBehaviour
    {
        const float k_TickSeconds = 0.25f;

        [SerializeField] RaidSettings m_Settings;

        readonly NetworkVariable<RaidPhase> m_Phase = new NetworkVariable<RaidPhase>();
        /// <summary>Server time (real seconds) at which the phase ends.</summary>
        readonly NetworkVariable<double> m_PhaseEndsAt = new NetworkVariable<double>();
        readonly NetworkVariable<int> m_Place = new NetworkVariable<int>();
        /// <summary>The case in hours, rounded, for Nigel's notebook.</summary>
        readonly NetworkVariable<float> m_ShownCase = new NetworkVariable<float>();
        readonly NetworkVariable<int> m_HushPaid = new NetworkVariable<int>();

        readonly NetworkVariable<int> m_Pattern = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_Answers = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_Seized = new NetworkVariable<int>();
        readonly NetworkVariable<bool> m_BoardFound = new NetworkVariable<bool>();
        readonly NetworkVariable<ulong> m_Responder = new NetworkVariable<ulong>(RaidReport.Nobody);
        int m_Checked;

        internal PlayerHeat Responder => m_Responder.Value == RaidReport.Nobody ? null : HeatDirector.FindPlayer(m_Responder.Value);

        public int Answers => m_Answers.Value;
        public int Seized => m_Seized.Value;
        public bool BoardFound => m_BoardFound.Value;
        public int Stage => InspectionRules.Stage(SecondsLeft, Settings.SearchSeconds);
        internal FlexPose RequestedPose(int stage) => InspectionRules.Cue(m_Pattern.Value, stage) switch
        {
            0 => FlexPose.DoubleBiceps,
            1 => FlexPose.Archer,
            2 => FlexPose.LatSpread,
            _ => FlexPose.Wave
        };

        // Host only.
        float m_Case;
        int m_NextRaidDay;
        bool m_HintSent;
        bool m_BlenderEvidence;
        float m_NextTick;
        double m_LastNow = double.NaN;
        readonly HashSet<ulong> m_Inside = new HashSet<ulong>();

        public static RaidDirector Instance { get; private set; }

        /// <summary>Every peer: a raid is over.</summary>
        public static event Action<RaidReport> Reported;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Reported = null;
        }

        public RaidSettings Settings => m_Settings != null ? m_Settings : RaidSettings.Fallback;
        public RaidPhase Phase => IsSpawned ? m_Phase.Value : RaidPhase.None;
        public int Place => m_Place.Value;
        public double SecondsLeft => IsSpawned ? Math.Max(0, m_PhaseEndsAt.Value - NetworkManager.ServerTime.Time) : 0;
        /// <summary>How full Nigel's notebook is (0-1).</summary>
        public float CaseShare => Mathf.Clamp01(m_ShownCase.Value / Settings.HoursToRaid);
        public int HushPrice => RaidRules.HushPrice(m_HushPaid.Value, Settings);

        /// <summary>A raid is on its way or in the building.</summary>
        public static bool IsActive => Instance != null && (Instance.Phase == RaidPhase.Warning || Instance.Phase == RaidPhase.Search);
        public static bool IsSearching => Instance != null && Instance.Phase == RaidPhase.Search;

        /// <summary>Where they're coming: "your lock-up".</summary>
        public string PlaceName => NameOf(m_Place.Value);

        static string NameOf(int place)
        {
            var area = FurnitureDirector.Instance != null ? FurnitureDirector.Instance.GetArea(place) : null;
            return area != null ? $"your {area.Name.ToLowerInvariant()}" : "your place";
        }

        public static bool InPlace(Vector3 position, int place) =>
            FurnitureDirector.Instance != null && FurnitureDirector.Instance.AreaAt(position) == place;

        /// <summary>Whether officers are going through this container right now: nothing goes in or out.</summary>
        public static bool Blocks(InventoryContainer container) =>
            IsSearching && container.Kind != ContainerKind.Backpack && InPlace(container.transform.position, Instance.Place);

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Phase.OnValueChanged += OnPhaseChanged;
        }

        public override void OnNetworkDespawn()
        {
            m_Phase.OnValueChanged -= OnPhaseChanged;
            if (Instance == this)
                Instance = null;
        }

        void OnPhaseChanged(RaidPhase previous, RaidPhase current)
        {
            if (current == RaidPhase.Warning)
                GameAudio.PlayLocal(SoundId.CurfewSiren);
            else if (current == RaidPhase.Search)
            {
                GameAudio.PlayLocal(SoundId.Whistle);
                GameAudio.PlayLocal(SoundId.OfficerHalt);
            }
        }

        // ================================================================ host

        void Update()
        {
            var state = GameState.Instance;
            if (!IsServer || !IsSpawned || state == null || !state.IsSpawned || Time.time < m_NextTick
                || HeatDirector.Instance == null || !HeatDirector.Instance.IsSpawned || FurnitureDirector.Instance == null)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            if (World.LiberationDirector.OnTheDay)
                return;
            if (m_Phase.Value == RaidPhase.None)
                ServerBuildCase(state.Now);
            else
                ServerRunRaid();
        }

        static int Today(double now) => DayDirector.Instance != null ? DayDirector.Instance.Day : GameClock.DayNumber(now);

        static float HottestNow()
        {
            var heat = HeatDirector.Instance.DistrictHeat;
            foreach (var player in PlayerHeat.All)
            {
                if (player != null)
                    heat = Mathf.Max(heat, player.Heat);
            }
            return heat;
        }

        void ServerBuildCase(double now)
        {
            var s = Settings;
            var hours = double.IsNaN(m_LastNow) || now < m_LastNow ? 0 : (now - m_LastNow) * 24.0;
            m_LastNow = now;
            var heat = HottestNow();
            var days = DayDirector.Instance;
            var blender = BlendDirector.Instance;
            m_Case = RaidRules.StepCase(m_Case, heat, hours, s);
            m_Case = Mathf.Min(s.HoursToRaid, m_Case + RaidRules.NigelNotes(blender != null && blender.IsSpawned && blender.MotorRunning,
                days != null && days.IsCurfewNow, NigelSeesGoods(), k_TickSeconds, s));
            ShowCase();

            var day = Today(now);
            if (m_Case < s.HoursToRaid * 0.25f)
                m_HintSent = false;
            else if (!m_HintSent && m_Case >= s.HoursToRaid * 0.5f && heat >= s.MinimumHeat && RaidRules.DayAllowed(day, m_NextRaidDay, s))
            {
                m_HintSent = true;
                TextRpc(false, UnityEngine.Random.Range(0, 1000), 0);
            }
            if (RaidRules.ShouldRaid(m_Case, heat, day, m_NextRaidDay, DayRules.HourOfDay(now), s) && DayDirector.FreePlayers > 0)
                ServerStartRaid();
        }

        void ShowCase()
        {
            var shown = Mathf.Round(m_Case * 10f) / 10f;
            if (!Mathf.Approximately(shown, m_ShownCase.Value))
                m_ShownCase.Value = shown;
        }

        bool NigelSeesGoods()
        {
            var nigel = NosyNigel.Instance;
            if (nigel == null)
                return false;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || player.IsBusy || Vector3.Distance(player.transform.position, nigel.transform.position) > Settings.NigelRange
                    || FurnitureDirector.Instance.IsAtHome(player.transform.position))
                    continue;
                if (HeatDirector.CarriesUndisguised(player))
                    return true;
            }
            return false;
        }

        /// <summary>One of the crew's places: the more there is to find (Nigel has seen you carry it in), the likelier.</summary>
        int ServerPlace()
        {
            var weights = new int[FurnitureDirector.Instance.AreaCount];
            var contraband = HeatDirector.ContrabandMask();
            foreach (var container in FindObjectsByType<InventoryContainer>())
            {
                if (!container.IsSpawned || !container.Installed || container.Kind == ContainerKind.Backpack || container.Kind == ContainerKind.Stash)
                    continue;
                var area = FurnitureDirector.Instance.AreaAt(container.transform.position);
                if (area >= 0)
                    weights[area] += RaidRules.ContrabandUnits(container.Snapshot(), contraband) + (container.Kind == ContainerKind.Fridge ? 2 : 0);
            }
            var blender = BlendDirector.Instance;
            for (var i = 0; blender != null && i < weights.Length; i++)
            {
                if (blender.IsIn(i))
                    weights[i] += blender.IsEvidence ? Settings.BlenderEvidenceUnits : 1;
            }
            for (var i = 0; i < weights.Length; i++)
                weights[i] += Heist.HeistDirector.UnitsIn(i);
            return Mathf.Max(0, RaidRules.PickPlace(weights, UnityEngine.Random.value));
        }

        /// <summary>Host: the tip comes in now (also for tests).</summary>
        public void ServerStartRaid()
        {
            if (!IsServer || m_Phase.Value != RaidPhase.None)
                return;
            m_Place.Value = ServerPlace();
            m_Inside.Clear();
            m_BlenderEvidence = false;
            m_Checked = 0;
            m_Responder.Value = RaidReport.Nobody;
            m_Answers.Value = 0;
            m_Seized.Value = 0;
            m_BoardFound.Value = false;
            m_Pattern.Value = UnityEngine.Random.Range(0,24);
            SetPhase(RaidPhase.Warning, Settings.WarningSeconds * Progress.ProgressDirector.Factor(Progress.UpgradeEffect.MinistryFriend));
            TextRpc(true, UnityEngine.Random.Range(0, 1000), m_Place.Value);
        }

        void SetPhase(RaidPhase phase, float seconds)
        {
            m_PhaseEndsAt.Value = NetworkManager.ServerTime.Time + seconds;
            m_Phase.Value = phase;
        }

        void ServerRunRaid()
        {
            if (m_Phase.Value == RaidPhase.Search)
            {
                ServerNoteWhoIsHome();
                ResolveThrough(Stage);
            }
            if (NetworkManager.ServerTime.Time < m_PhaseEndsAt.Value)
                return;
            switch (m_Phase.Value)
            {
                case RaidPhase.Warning:
                    ServerOpenTheDoor();
                    SetPhase(RaidPhase.Search, Settings.SearchSeconds);
                    break;
                case RaidPhase.Search:
                    ServerFinish();
                    SetPhase(RaidPhase.Leaving, Settings.LeaveSeconds);
                    break;
                default:
                    ServerReset();
                    break;
            }
        }

        void ServerReset()
        {
            m_Phase.Value = RaidPhase.None;
            m_LastNow = double.NaN;
            m_HintSent = false;
        }

        /// <summary>What can't be undone any more once they're in: the blender as it stands, and who was home.</summary>
        void ServerOpenTheDoor()
        {
            m_BlenderEvidence = BlendDirector.Instance != null && BlendDirector.Instance.ServerSeizeBlender(m_Place.Value);
            ServerNoteWhoIsHome();
        }

        void ServerNoteWhoIsHome()
        {
            foreach (var player in PlayerHeat.All)
            {
                if (player != null && !player.IsBusy && InPlace(player.transform.position, m_Place.Value))
                    m_Inside.Add(player.OwnerClientId);
            }
        }

        internal void ServerPose(ulong clientId, FlexPose pose)
        {
            if (!IsServer || Phase != RaidPhase.Search || pose == FlexPose.Relaxed) return;
            var stage = Stage;
            if (stage >= InspectionRules.Count || InspectionRules.Result(Answers, stage) != InspectionRules.Pending) return;
            var player = HeatDirector.FindPlayer(clientId);
            if (!player || player.IsBusy || !InPlace(player.transform.position, Place)) return;
            m_Inside.Add(clientId);
            ResolveThrough(stage);
            m_Responder.Value = clientId;
            m_Answers.Value = InspectionRules.Answer(Answers, stage, pose == RequestedPose(stage));
        }

        // The clock can jump over more than one check on a slow frame or at bedtime.
        void ResolveThrough(int completed)
        {
            while (InspectionRules.TryComplete(ref m_Checked, completed, out var check))
            {
                m_Answers.Value = InspectionRules.Answer(Answers, check, false);
                if (check != InspectionRules.Bags) SearchRoom(check == InspectionRules.Floorboards);
            }
        }

        /// <summary>Host: something big went missing from the Ministry, and Nigel's notebook gets a lot thicker.</summary>
        public void ServerAddToCase(float share)
        {
            if (!IsServer || m_Phase.Value != RaidPhase.None)
                return;
            m_Case = Mathf.Min(Settings.HoursToRaid, m_Case + Mathf.Max(0f, share) * Settings.HoursToRaid);
            ShowCase();
        }

        /// <summary>Host: the crew's file at the Ministry went through the shredder.</summary>
        public void ServerLoseCase()
        {
            if (!IsServer || m_Phase.Value != RaidPhase.None)
                return;
            m_Case = 0f;
            ShowCase();
        }

        void SearchRoom(bool boards)
        {
            // Crates with the Ministry's own stamp on them: they don't need to search for those.
            if (!boards)
                m_Seized.Value += Heist.HeistDirector.ServerRaid(Place);
            var contraband = HeatDirector.ContrabandMask();
            var protections = HeatDirector.ProtectionsNow();
            foreach (var container in FindObjectsByType<InventoryContainer>())
            {
                if (!container.IsSpawned || !container.Installed || container.Kind == ContainerKind.Backpack ||
                    !InPlace(container.transform.position, Place)) continue;
                var stash = container.GetComponent<HideoutStash>();
                if ((stash != null) != boards) continue;
                var slots = container.Snapshot();
                if (stash != null)
                {
                    if (RaidRules.ContrabandUnits(slots, contraband) == 0) continue;
                    var risk = InspectionRules.BoardRisk(RaidRules.StashChance(stash.Survived, Settings), Answers);
                    if (UnityEngine.Random.value >= risk)
                    {
                        stash.ServerSetSurvived(stash.Survived + 1);
                        continue;
                    }
                    stash.ServerSetSurvived(0);
                    m_BoardFound.Value = true;
                }
                m_Seized.Value += Search(container, slots, protections, contraband, HeatDirector.Instance.Settings, boards ? 0 : Answers);
            }
        }

        void ServerFinish()
        {
            ServerNoteWhoIsHome();
            ResolveThrough(InspectionRules.Count);
            var s = Settings;
            var heat = HeatDirector.Instance;
            var state = GameState.Instance;
            var contraband = HeatDirector.ContrabandMask();
            var protections = HeatDirector.ProtectionsNow();
            var report = new RaidReport { Place = Place, Blender = m_BlenderEvidence, Stash = BoardFound, Units = Seized,
                Answers = Answers, Arrested = RaidReport.Nobody, Line = UnityEngine.Random.Range(0, 1000) };

            // Everyone who was home: searched if they stayed, reported if they ran.
            var home = new List<PlayerHeat>();
            var found = new List<int>();
            foreach (var id in m_Inside)
            {
                var player = HeatDirector.FindPlayer(id);
                if (player == null || player.IsJailed)
                    continue;
                if (!InPlace(player.transform.position, report.Place))
                {
                    heat.ServerReportFled(player);
                    continue;
                }
                var backpack = HeatDirector.FindBackpack(player.NetworkObject);
                var units = backpack != null ? Search(backpack, backpack.Snapshot(), protections, contraband, heat.Settings) : 0;
                home.Add(player);
                found.Add(units);
                report.Units += units;
            }

            report.Verdict = RaidRules.Judge(report.Units, report.Blender, s);
            int normal = RaidRules.Fine(report.Verdict, state.Total, heat.Settings, Regime.RegimeDirector.Modifiers.FineMultiplier, s);
            report.Fine = InspectionRules.Fine(normal, Answers);
            report.Saved = normal - report.Fine;
            if (report.Fine > 0)
                report.Fine = state.PayOfficial(report.Fine);
            // Cash nobody can explain goes in an evidence bag too (the Cashless Wellness Act). Clean money is on the record and stays.
            if (report.Verdict != RaidVerdict.Clean)
                report.CashSeized = state.TakeCash(MoneyRules.Seized(state.Cash, report.Verdict == RaidVerdict.Big ? s.BigCashSeized : s.SomeCashSeized));

            if (report.Verdict == RaidVerdict.Clean)
            {
                heat.ServerCoolDistrict(s.CleanDistrictRelief + (InspectionRules.Result(Answers, InspectionRules.Bags) == InspectionRules.Passed ? 5f : 0f));
                foreach (var player in home)
                    player.ServerSetHeat(HeatRules.Add(player.Heat, -s.CleanPlayerRelief));
            }
            else
            {
                var gain = report.Verdict == RaidVerdict.Big ? s.BigHeat : s.SomeHeat;
                foreach (var player in home)
                    heat.ServerAddHeat(player, gain);
                if (home.Count == 0)
                    heat.ServerAddDistrictHeat(gain);
            }
            var arrested = RaidRules.WhoIsArrested(report.Verdict, found.ToArray());
            if (arrested >= 0)
            {
                report.Arrested = home[arrested].OwnerClientId;
                heat.ServerRaidArrest(home[arrested]);
            }

            m_Case = 0f;
            ShowCase();
            m_NextRaidDay = RaidRules.NextRaidDay(Today(state.Now), s);
            ReportRpc(report);
        }

        static int Search(InventoryContainer container, ItemStack[] slots, float[] protections, bool[] contraband, HeatSettings settings, int answers = 0)
        {
            var outcome = SearchRules.Search(slots, protections, () => InspectionRules.CoverRoll(UnityEngine.Random.value, answers), contraband, settings, BlendDirector.SearchFactors);
            if (outcome.Caught)
            {
                Heist.HeistDirector.ServerRecordSeized(container.Snapshot(), slots);
                container.ServerApply(slots);
            }
            return outcome.UnitsFound;
        }

        /// <summary>Host: the day ends in the middle of a raid. Going to bed doesn't stop them: they search now.</summary>
        public void ServerOnDayEnding()
        {
            if (!IsServer || m_Phase.Value == RaidPhase.None)
                return;
            if (m_Phase.Value == RaidPhase.Warning)
                ServerOpenTheDoor();
            if (m_Phase.Value != RaidPhase.Leaving)
                ServerFinish();
            ServerReset();
        }

        // ================================================================ everyone

        [Rpc(SendTo.Everyone)]
        void TextRpc(bool warning, int line, int place)
        {
            var s = Settings;
            if (GameState.Instance == null)
                return;
            var text = SearchRules.Pick(warning ? s.WarningTexts : s.HintTexts, line).Replace("{place}", NameOf(place));
            UI.PhoneController.PushLocalText(warning ? s.TipSender : s.MinisterName, text, GameState.Instance.Now);
        }

        [Rpc(SendTo.Everyone)]
        void ReportRpc(RaidReport report)
        {
            GameAudio.PlayLocal(report.Verdict == RaidVerdict.Clean ? SoundId.SearchClean : SoundId.SearchCaught);
            Reported?.Invoke(report);
        }

        /// <summary>What the Minister says about it.</summary>
        public string LineFor(RaidReport report) => SearchRules.Pick(report.Verdict == RaidVerdict.Clean ? Settings.CleanTexts
            : report.Verdict == RaidVerdict.Some ? Settings.SomeTexts : Settings.BigTexts, report.Line);

        // ================================================================ Nosy Nigel

        public void RequestHush() => HushRpc();

        [Rpc(SendTo.Server)]
        void HushRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var price = HushPrice;
            HushAnswerRpc(ServerHush(sender, price), price, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        HushAnswer ServerHush(ulong sender, int price)
        {
            if (NosyNigel.Instance == null || !InteractionRules.IsClientInRange(NetworkManager, sender, NosyNigel.Instance.transform.position))
                return HushAnswer.TooFar;
            if (m_Phase.Value != RaidPhase.None)
                return HushAnswer.TooLate;
            if (CaseShare < 0.03f)
                return HushAnswer.NothingWritten;
            if (!GameState.Instance.TrySpend(price))
                return HushAnswer.NoCash;
            m_Case = RaidRules.AfterHush(m_Case, Settings);
            m_HushPaid.Value++;
            ShowCase();
            return HushAnswer.Paid;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void HushAnswerRpc(HushAnswer answer, int price, RpcParams rpcParams)
        {
            var text = answer switch
            {
                HushAnswer.Paid => $"Nigel eats a page of his notebook and pockets ${price}. \"My memory isn't what it was.\"",
                HushAnswer.NothingWritten => "\"Nothing to report, dear. But I'm here all day.\"",
                HushAnswer.NoCash => $"Nigel wants ${price}. \"I'm nosy, not cheap.\"",
                HushAnswer.TooLate => "\"Too late for that, dear. They're coming. I've put the kettle on.\"",
                _ => "Too far away.",
            };
            GameAudio.PlayLocal(answer == HushAnswer.Paid ? SoundId.CashOut : SoundId.DealFailed);
            var hud = FindAnyObjectByType<UI.LawHudController>();
            if (hud != null)
                hud.Push(text, answer != HushAnswer.Paid && answer != HushAnswer.NothingWritten);
        }

        // ================================================================ saving (version 18)

        public void ServerCapture(SaveData data)
        {
            data.RaidCase = m_Case;
            data.NextRaidDay = m_NextRaidDay;
            data.NigelPaid = m_HushPaid.Value;
            data.Stashes.Clear();
            foreach (var stash in HideoutStash.All)
                data.Stashes.Add(new StashSave { Survived = stash.Survived, Slots = SaveRules.FromSlots(stash.Container.Snapshot()) });
            data.BlenderDirty = BlendDirector.Instance != null && BlendDirector.Instance.IsDirty;
        }

        /// <summary>Host: after the furniture and the blender are loaded.</summary>
        public void ServerLoad(SaveData data)
        {
            if (!IsServer)
                return;
            ServerReset();
            m_Case = Mathf.Clamp(data.RaidCase, 0f, Settings.HoursToRaid);
            m_NextRaidDay = data.NextRaidDay;
            m_HushPaid.Value = Math.Max(0, data.NigelPaid);
            ShowCase();
            for (var i = 0; i < HideoutStash.All.Count; i++)
            {
                var stash = HideoutStash.All[i];
                var saved = data.Stashes != null && i < data.Stashes.Count ? data.Stashes[i] : new StashSave();
                stash.ServerSetSurvived(saved.Survived);
                stash.Container.ServerApply(SaveRules.ToSlots(saved.Slots, stash.Container.Capacity));
            }
            if (BlendDirector.Instance != null)
                BlendDirector.Instance.ServerSetDirty(data.BlenderDirty);
        }
    }
}
