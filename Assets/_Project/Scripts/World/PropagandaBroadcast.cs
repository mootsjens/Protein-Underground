using System;
using ProteinUnderground.Audio;
using ProteinUnderground.Economy;
using ProteinUnderground.Regime;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

namespace ProteinUnderground.World
{
    /// <summary>
    /// Ministry TV on air: plays the films in Resources/Propaganda, shuffled, on every <see cref="PropagandaDisplay"/> at once.
    /// One player and one texture feed all the screens, and the sound comes from the screen nearest to you. The timing follows the
    /// network clock (<see cref="BroadcastSchedule"/>), so co-op players watch together. Presentation only. If a film can't play on
    /// this PC, the screens keep showing slogans.
    /// </summary>
    public sealed class PropagandaBroadcast : MonoBehaviour
    {
        const string k_Folder = "Propaganda";
        const float k_PauseSeconds = 14f;
        const float k_WatchDistance = 90f;
        const float k_NearDistance = 5f, k_FarDistance = 26f;
        const float k_Volume = 0.6f;
        const double k_MaxDrift = 0.75;
        const float k_SeekEvery = 5f;
        const double k_TooLateToJoin = 2;

        static PropagandaBroadcast s_Instance;

        VideoClip[] m_Films;
        double[] m_Lengths;
        BroadcastSchedule m_Schedule;
        VideoPlayer m_Player;
        AudioSource m_Sound;
        RenderTexture m_Picture;
        Material m_Material;
        AudioListener m_Listener;
        long m_Showing = -1;
        bool m_Started, m_Broken;
        float m_NextLook, m_NextSeek;

        /// <summary>A film is on the screens right now; otherwise they show their slogans.</summary>
        public static bool OnAir { get; private set; }

        /// <summary>What a screen shows while <see cref="OnAir"/>.</summary>
        public static Material Picture => s_Instance != null ? s_Instance.m_Material : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            s_Instance = null;
            OnAir = false;
        }

        /// <summary>The first screen to wake up switches the station on.</summary>
        public static void Ensure()
        {
            if (s_Instance != null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;
            s_Instance = new GameObject("PropagandaBroadcast").AddComponent<PropagandaBroadcast>();
        }

        void Awake()
        {
            m_Films = Resources.LoadAll<VideoClip>(k_Folder);
            Array.Sort(m_Films, (a, b) => string.CompareOrdinal(a.name, b.name));
            m_Lengths = Array.ConvertAll(m_Films, film => film.length);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (m_Films.Length == 0 || shader == null)
            {
                enabled = false;
                return;
            }

            // Mipmaps: from down the street the captions would shimmer without them.
            m_Picture = new RenderTexture((int)m_Films[0].width, (int)m_Films[0].height, 0)
            {
                name = "MinistryTvPicture", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
            m_Picture.Create();
            m_Material = new Material(shader) { name = "MinistryTvPicture" };
            m_Material.SetTexture("_BaseMap", m_Picture);

            m_Sound = gameObject.AddComponent<AudioSource>();
            m_Sound.playOnAwake = false;
            m_Sound.spatialBlend = 1f;
            m_Sound.rolloffMode = AudioRolloffMode.Linear;
            m_Sound.dopplerLevel = 0f;
            m_Sound.minDistance = k_NearDistance;
            m_Sound.maxDistance = k_FarDistance;

            m_Player = gameObject.AddComponent<VideoPlayer>();
            m_Player.playOnAwake = false;
            m_Player.isLooping = false;
            m_Player.waitForFirstFrame = true;
            m_Player.skipOnDrop = true;
            m_Player.source = VideoSource.VideoClip;
            m_Player.renderMode = VideoRenderMode.RenderTexture;
            m_Player.targetTexture = m_Picture;
            m_Player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            m_Player.controlledAudioTrackCount = 1;
            m_Player.errorReceived += OnError;
        }

        void OnDestroy()
        {
            if (m_Player != null)
                m_Player.errorReceived -= OnError;
            if (m_Picture != null)
            {
                m_Picture.Release();
                Destroy(m_Picture);
            }
            if (m_Material != null)
                Destroy(m_Material);
            if (s_Instance != this)
                return;
            s_Instance = null;
            OnAir = false;
        }

        void OnError(VideoPlayer player, string message)
        {
            Debug.LogWarning($"[PropagandaBroadcast] This PC can't play the Ministry's films, so the screens keep to slogans: {message}");
            m_Broken = true;
        }

        void Update()
        {
            if (Time.unscaledTime >= m_NextLook)
            {
                m_NextLook = Time.unscaledTime + 0.25f;
                FollowListener();
            }

            var slot = Programme();
            if (slot.Showing != m_Showing)
                Switch(slot);
            if (m_Showing >= 0 && m_Player.isPrepared)
            {
                if (!m_Started)
                {
                    m_Started = true;
                    if (slot.At > k_MaxDrift)
                        Seek(slot.At);
                    m_Player.Play();
                }
                else if (m_Player.isPlaying && Time.unscaledTime >= m_NextSeek && Math.Abs(m_Player.time - slot.At) > k_MaxDrift)
                    Seek(slot.At);
            }
            OnAir = m_Started && m_Player.isPlaying && m_Player.frame > 0;
        }

        /// <summary>What should be on now: nothing outside a game, with every screen far away, or when only the last moments are left.</summary>
        BroadcastSchedule.Slot Programme()
        {
            var network = NetworkManager.Singleton;
            if (m_Broken || MinistryDirector.ScreensTaken || m_Nearest == null || network == null || !network.IsListening ||
                GameState.Instance == null || !GameState.Instance.IsSpawned)
                return BroadcastSchedule.Pause;
            var seed = GameState.Instance.ProgrammeSeed;
            if (m_Schedule == null || m_Schedule.Seed != seed)
                m_Schedule = new BroadcastSchedule(m_Lengths, k_PauseSeconds, seed);
            var slot = m_Schedule.SlotAt(network.ServerTime.Time);
            if (slot.Film >= 0 && slot.Showing != m_Showing && m_Lengths[slot.Film] - slot.At < k_TooLateToJoin)
                return BroadcastSchedule.Pause;
            return slot;
        }

        void Switch(BroadcastSchedule.Slot slot)
        {
            m_Showing = slot.Showing;
            m_Started = false;
            m_Player.Stop();
            if (slot.Film < 0)
                return;
            m_Player.clip = m_Films[slot.Film];
            m_Player.EnableAudioTrack(0, true);
            m_Player.SetTargetAudioSource(0, m_Sound);
            m_Player.Prepare();
        }

        void Seek(double at)
        {
            m_NextSeek = Time.unscaledTime + k_SeekEvery;
            if (m_Player.canSetTime)
                m_Player.time = at;
        }

        PropagandaDisplay m_Nearest;

        /// <summary>The sound sits at the nearest screen that isn't pasted over. Two screens are equally loud where it changes over.</summary>
        void FollowListener()
        {
            if (m_Listener == null || !m_Listener.isActiveAndEnabled)
            {
                m_Listener = null;
                foreach (var listener in FindObjectsByType<AudioListener>())
                    if (listener.isActiveAndEnabled)
                        m_Listener = listener;
            }
            m_Nearest = m_Listener != null ? PropagandaDisplay.NearestScreen(m_Listener.transform.position, k_WatchDistance) : null;
            if (m_Nearest != null)
                transform.position = m_Nearest.ScreenCentre;
            GameAudio.FollowBus(m_Sound, AudioBus.Voice, k_Volume);
        }
    }
}
