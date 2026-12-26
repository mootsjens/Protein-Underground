using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using ProteinUnderground.Regime;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;

namespace ProteinUnderground.Audio
{
    /// <summary>
    /// Plays every sound on this PC. Sound is presentation: nothing here is synced. It listens to the synced
    /// state and one-shot RPCs the game already has (phone texts, cash, searches, notices, the clock, the
    /// summary, broadcasts) and decides locally what to play. Each sound goes to its bus's mixer group when the
    /// GameMixer exists; without one, the bus volumes are applied to the sources directly.
    /// </summary>
    public partial class GameAudio : MonoBehaviour
    {
        const int k_PoolSize = 12;
        const float k_QuietAfterJoinSeconds = 2f;

        [SerializeField] SoundBank m_Bank;
        [Tooltip("Optional. Assigned by the setup when Assets/_Project/Audio/GameMixer.mixer exists.")]
        [SerializeField] AudioMixer m_Mixer;
        [SerializeField] AudioMixerGroup m_MusicGroup;
        [SerializeField] AudioMixerGroup m_SfxGroup;
        [SerializeField] AudioMixerGroup m_UiGroup;
        [SerializeField] AudioMixerGroup m_VoiceGroup;

        public static GameAudio Instance { get; private set; }

        readonly List<AudioSource> m_Pool = new List<AudioSource>();
        readonly Dictionary<SoundId, float> m_LastPlayed = new Dictionary<SoundId, float>();
        readonly HashSet<VisualElement> m_HookedRoots = new HashSet<VisualElement>();
        AudioSource m_Music, m_Drumroll;
        bool m_MixerOk;
        int m_NextPool;

        GameState m_State;
        float m_QuietUntil;
        bool m_WasSearched, m_WasCurfew, m_WasJailed;
        bool m_HaveCurfew;

        public SoundBank Bank => m_Bank;
        public bool UsesMixer => m_MixerOk;

        void Awake()
        {
            Instance = this;
            for (var i = 0; i < k_PoolSize; i++)
                m_Pool.Add(NewSource($"Voice {i}", false));
            m_Music = NewSource("Music", true);
            m_Drumroll = NewSource("Drumroll", true);
        }

        void OnEnable()
        {
            AudioVolumes.Changed += ApplyVolumes;
            SalesDirector.MessageReceived += OnPhoneMessage;
            SalesDirector.DealResolved += OnDealResolved;
            HeatDirector.SearchResolved += OnSearchResolved;
            HeatDirector.NoticeReceived += OnNotice;
            DayDirector.SummaryReceived += OnSummary;
            RegimeDirector.BroadcastReceived += OnBroadcast;
            DisguiseDirector.RequestAnswered += OnCoverAnswer;
            PlayerMuscle.Answered += OnMuscleAnswer;
        }

        void OnDisable()
        {
            AudioVolumes.Changed -= ApplyVolumes;
            SalesDirector.MessageReceived -= OnPhoneMessage;
            SalesDirector.DealResolved -= OnDealResolved;
            HeatDirector.SearchResolved -= OnSearchResolved;
            HeatDirector.NoticeReceived -= OnNotice;
            DayDirector.SummaryReceived -= OnSummary;
            RegimeDirector.BroadcastReceived -= OnBroadcast;
            DisguiseDirector.RequestAnswered -= OnCoverAnswer;
            PlayerMuscle.Answered -= OnMuscleAnswer;
            SetState(null);
            StopAmbience();
        }

        // Sounds with no entry in the bank asset, made from code (see BakedSounds).
        readonly Dictionary<SoundId, AudioClip> m_Synthesised = new();

        void OnDestroy()
        {
            ReleaseMotion();
            ReleaseDoorSounds();
            ReleaseMumbles();
            ReleaseCelebration();
            foreach (var clip in m_Synthesised.Values) if (clip) Destroy(clip);
            m_Synthesised.Clear();
            if (m_AmbientClip) Destroy(m_AmbientClip);
            ReleaseMusic();
            ReleaseTitle();
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            PrepareTitle(); // first: it's the first thing anyone hears
            BakedSounds.Prepare();
            ApplyVolumes();
            StartMusic();
        }

        void Update()
        {
            HookUiDocuments();
            UpdateMumbles();

            var state = GameState.Instance != null && GameState.Instance.IsSpawned ? GameState.Instance : null;
            if (state != m_State)
                SetState(state);
            UpdateAmbience();
            UpdateMusic();
            UpdateTitle();
            if (m_State == null)
            {
                m_WasSearched = m_WasJailed = m_HaveCurfew = false;
                StopDrumroll();
                return;
            }

            // The local player's search: a drumroll and the officer's shout while it lasts.
            var heat = PlayerHeat.Local;
            var searched = heat != null && heat.IsSearched;
            if (searched && !m_WasSearched)
            {
                PlayAt(SoundId.OfficerHalt, heat.SearcherPosition);
                StartDrumroll();
            }
            else if (!searched && m_WasSearched)
                StopDrumroll();
            m_WasSearched = searched;

            var jailed = heat != null && heat.IsJailed;
            if (jailed && !m_WasJailed)
                Play(SoundId.Arrested);
            m_WasJailed = jailed;

            // Curfew starts: the siren, once.
            var days = DayDirector.Instance;
            var curfew = days != null && days.IsCurfewNow;
            if (m_HaveCurfew && curfew && !m_WasCurfew && Time.time > m_QuietUntil)
                Play(SoundId.CurfewSiren);
            m_WasCurfew = curfew;
            m_HaveCurfew = days != null;
        }

        // ================================================================ playing

        /// <summary>Plays a sound on this PC only. Safe to call when there is no GameAudio in the scene.</summary>
        public static void PlayLocal(SoundId id) => Instance?.Play(id);

        public void Play(SoundId id) => PlayInternal(id, null);

        public void PlayAt(SoundId id, Vector3 position) => PlayInternal(id, position);

        void PlayInternal(SoundId id, Vector3? position)
        {
            var entry = m_Bank != null ? m_Bank.Find(id) : null;
            if (id is SoundId.Doorbell or SoundId.Shutter or SoundId.RadioCrackle or SoundId.BoxSmash && m_Bank && (entry == null || !entry.Clip))
            {
                if (!m_Synthesised.TryGetValue(id, out var clip) || !clip)
                {
                    if (!BakedSounds.TryGet(id, out var samples))
                        return;
                    m_Synthesised[id] = clip = AudioClip.Create(id.ToString(), samples.Length, 1, SoundSynth.SampleRate, false);
                    clip.SetData(samples, 0);
                }
                entry = SoundBank.Default(id);
                entry.Clip = clip;
            }
            if (entry == null || entry.Clip == null)
                return;
            if (m_LastPlayed.TryGetValue(id, out var last) && Time.unscaledTime - last < entry.MinInterval)
                return;
            m_LastPlayed[id] = Time.unscaledTime;
            PlayClip(entry, position, 1f);
        }

        SoundBank.Entry m_MoveCall, m_AngryCall;

        public void OfficerMove(Vector3 position, bool angry)
        {
            ref var call = ref (angry ? ref m_AngryCall : ref m_MoveCall);
            call ??= new SoundBank.Entry
            {
                Clip = Resources.Load<AudioClip>(angry ? "OfficerMoveAgain" : "OfficerMove"), Bus = AudioBus.Voice,
                Volume = 1f, PitchJitter = angry ? 0 : .035f
            };
            if (m_Bank && call.Clip) PlayClip(call, position, angry ? .88f : .84f);
        }

        void PlayClip(SoundBank.Entry entry, Vector3? position, float pitch)
        {
            var source = NextFreeSource();
            source.transform.position = position ?? Vector3.zero;
            source.spatialBlend = position.HasValue ? 1f : 0f;
            source.minDistance = m_Bank.NearDistance;
            source.maxDistance = m_Bank.FarDistance;
            source.outputAudioMixerGroup = GroupFor(entry.Bus);
            source.volume = entry.Volume * BusGain(entry.Bus);
            source.pitch = pitch + Random.Range(-entry.PitchJitter, entry.PitchJitter);
            source.clip = entry.Clip;
            source.Play();
        }

        AudioSource NextFreeSource()
        {
            for (var i = 0; i < m_Pool.Count; i++)
            {
                var source = m_Pool[(m_NextPool + i) % m_Pool.Count];
                if (!source.isPlaying)
                {
                    m_NextPool = (m_NextPool + i + 1) % m_Pool.Count;
                    return source;
                }
            }
            // All busy: steal the next one in turn (the oldest, roughly).
            var stolen = m_Pool[m_NextPool];
            m_NextPool = (m_NextPool + 1) % m_Pool.Count;
            return stolen;
        }

        static bool s_MusicHushed;

        /// <summary>Holds the music while the intro film plays, which has its own.</summary>
        public static bool MusicHushed
        {
            get => s_MusicHushed;
            set
            {
                if (s_MusicHushed == value)
                    return;
                s_MusicHushed = value;
                if (Instance == null || Instance.m_Music == null)
                    return;
                if (value)
                    Instance.m_Music.Pause();
                else
                    Instance.StartMusic();
            }
        }

        void StartDrumroll() => StartLoop(m_Drumroll, SoundId.SearchDrumroll);

        void StopDrumroll()
        {
            if (m_Drumroll != null && m_Drumroll.isPlaying)
                m_Drumroll.Stop();
        }

        void StartLoop(AudioSource source, SoundId id, AudioClip clip = null)
        {
            var entry = m_Bank != null ? m_Bank.Find(id) : null;
            if (clip == null)
                clip = entry?.Clip;
            if (source == null || entry == null || clip == null)
                return;
            source.clip = clip;
            source.outputAudioMixerGroup = GroupFor(entry.Bus);
            source.volume = entry.Volume * BusGain(entry.Bus);
            if (!source.isPlaying)
                source.Play();
        }

        /// <summary>Plays a looping world sound (the blender) on the caller's own source, with this bank's loudness and bus.</summary>
        public void PlayLoopOn(AudioSource source, SoundId id)
        {
            if (m_Bank == null)
                return;
            source.minDistance = m_Bank.NearDistance;
            source.maxDistance = m_Bank.FarDistance;
            StartLoop(source, id);
        }

        /// <summary>
        /// Gives a source fed by a VideoPlayer (the Ministry's films) the loudness of a bus. Call it now and then, so it follows the
        /// volume sliders. Not through the mixer: in Unity 6000.6 a film's sound goes silent as soon as its source has a mixer group.
        /// </summary>
        public static void FollowBus(AudioSource source, AudioBus bus, float volume)
        {
            source.volume = volume * AudioVolumes.Effective(bus);
        }

        AudioSource NewSource(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            return source;
        }

        // ================================================================ volume and routing

        AudioMixerGroup GroupFor(AudioBus bus)
        {
            if (!m_MixerOk)
                return null;
            return bus switch
            {
                AudioBus.Music => m_MusicGroup,
                AudioBus.Ui => m_UiGroup,
                AudioBus.Voice => m_VoiceGroup,
                _ => m_SfxGroup,
            };
        }

        /// <summary>With a mixer the groups carry the volume; without one each source does.</summary>
        float BusGain(AudioBus bus) => m_MixerOk ? 1f : AudioVolumes.Effective(bus);

        void ApplyVolumes()
        {
            m_MixerOk = m_Mixer != null && m_MusicGroup != null && m_SfxGroup != null && m_UiGroup != null && m_VoiceGroup != null;
            if (m_MixerOk)
            {
                foreach (AudioBus bus in System.Enum.GetValues(typeof(AudioBus)))
                {
                    // The procedural stream applies its own master and ambience gains.
                    if (bus == AudioBus.Ambience) continue;
                    if (!m_Mixer.SetFloat(AudioVolumes.ParameterName(bus), AudioVolumes.ToDecibels(AudioVolumes.Get(bus))))
                    {
                        Debug.LogWarning($"[GameAudio] GameMixer has no exposed parameter '{AudioVolumes.ParameterName(bus)}'. " +
                                         "Volumes are set on the sources instead.");
                        m_MixerOk = false;
                        break;
                    }
                }
            }
            // Loops keep playing, so give them the new volume and routing straight away.
            if (m_Music != null && m_Music.isPlaying)
                StartMusic();
            if (m_Drumroll != null && m_Drumroll.isPlaying)
                StartLoop(m_Drumroll, SoundId.SearchDrumroll);
        }

        // ================================================================ game events

        void SetState(GameState state)
        {
            if (m_State != null)
                m_State.CashChanged -= OnCashChanged;
            m_State = state;
            if (m_State != null)
            {
                m_State.CashChanged += OnCashChanged;
                m_QuietUntil = Time.time + k_QuietAfterJoinSeconds; // a new or loaded game sets the cash: no cha-ching
            }
        }

        void OnCashChanged(int previous, int current)
        {
            if (Time.time < m_QuietUntil)
                return;
            if (current > previous)
                Play(SoundId.CashIn);
            else if (current < previous)
                Play(SoundId.CashOut);
        }

        void OnPhoneMessage(PhoneMessage message)
        {
            if (Time.time < m_QuietUntil)
                return;
            switch (message.Kind)
            {
                case MessageKind.OrderRequest:
                case MessageKind.Referral:
                    Play(SoundId.PhoneBuzz);
                    break;
                case MessageKind.DealDone:
                    break; // the cash sound says it
                default:
                    Play(SoundId.TextPing);
                    break;
            }
        }

        void OnDealResolved(DealResult result, int payment, int tip)
        {
            if (result != DealResult.Ok)
                Play(SoundId.DealFailed);
        }

        void OnSearchResolved(ulong clientId, SearchVerdict verdict, int units, int fine, int line)
        {
            if (!IsLocal(clientId))
                return;
            StopDrumroll();
            switch (verdict)
            {
                case SearchVerdict.WavedThrough:
                case SearchVerdict.Clean:
                    Play(SoundId.SearchClean);
                    break;
                case SearchVerdict.Caught:
                    Play(SoundId.SearchCaught);
                    break;
                case SearchVerdict.Arrested:
                    Play(SoundId.SearchCaught); // the siren follows when the jail state arrives
                    break;
            }
        }

        void OnNotice(ulong clientId, LawNotice notice, ulong other)
        {
            if (!IsLocal(clientId))
                return;
            switch (notice)
            {
                case LawNotice.DealSeen:
                case LawNotice.CurfewSeen:
                case LawNotice.HideoutFound:
                case LawNotice.BackupCalled:
                    Play(SoundId.Whistle);
                    break;
                case LawNotice.Wobbled when other == 1:
                    Play(SoundId.Whistle);
                    break;
                case LawNotice.OutOfBreath:
                    Motion(MotionSound.Breath, 0.5f, 1.15f);
                    break;
                case LawNotice.Released:
                case LawNotice.Bailed:
                    Play(SoundId.TextPing);
                    break;
            }
        }

        void OnSummary(DaySummary summary)
        {
            StopDrumroll();
            m_EscapeWatch.Reset(); // the day ended the chase, not you
            Play(SoundId.DayEnd);
        }

        void OnBroadcast(int decree) => Play(SoundId.Broadcast);

        void OnCoverAnswer(CoverRequestResult result, int coverIndex, int count)
        {
            // The packing view plays its own sounds for each unit; here only the refusals.
            if (result == CoverRequestResult.SpotTaken || result == CoverRequestResult.NeedWrappers)
                Play(SoundId.DealFailed);
        }

        void OnMuscleAnswer(MuscleAnswer answer, int value, float gain)
        {
            if (answer == MuscleAnswer.TrainingStarted || answer == MuscleAnswer.BecameToned)
                Play(SoundId.GymGrunt);
        }

        static bool IsLocal(ulong clientId) =>
            PlayerHeat.Local != null && PlayerHeat.Local.OwnerClientId == clientId;

        // ================================================================ UI clicks

        /// <summary>Every button in every UI document clicks, without each controller wiring it up.</summary>
        void HookUiDocuments()
        {
            if (Time.frameCount % 30 != 0)
                return;
            foreach (var doc in FindObjectsByType<UIDocument>())
            {
                var root = doc.rootVisualElement;
                if (root == null || m_HookedRoots.Contains(root))
                    continue;
                m_HookedRoots.Add(root);
                root.RegisterCallback<ClickEvent>(OnUiClick, TrickleDown.TrickleDown);
                root.RegisterCallback<NavigationSubmitEvent>(OnUiSubmit, TrickleDown.TrickleDown);
            }
        }

        void OnUiClick(ClickEvent e)
        {
            if (e.target is Button button && button.enabledInHierarchy)
                Play(SoundId.UiClick);
        }

        void OnUiSubmit(NavigationSubmitEvent e)
        {
            if (e.target is Button button && button.enabledInHierarchy)
                Play(SoundId.UiClick);
        }
    }
}
