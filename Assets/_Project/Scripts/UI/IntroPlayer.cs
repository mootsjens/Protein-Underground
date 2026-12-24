using System;
using ProteinUnderground.Audio;
using ProteinUnderground.Networking;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Shows the intro film over the main menu: by itself the first time the game is opened on this PC, and again from "Watch intro".
    /// Hold Space, Esc, the left mouse button, or A or Start on a gamepad to skip it. If this PC can't play the film, the menu simply
    /// appears. <see cref="GameMenuController"/> owns it and calls <see cref="Tick"/> every frame.
    /// </summary>
    public sealed class IntroPlayer : IDisposable
    {
        public const string FilmPath = "Intro/intro";
        public const float HoldToSkip = 0.7f;
        const string k_SeenKey = "ProteinUnderground.IntroSeen";
        const float k_GiveUpAfter = 8f;

        readonly VisualElement m_SkipFill;
        readonly Image m_Image;
        readonly Action m_Done;
        readonly GameObject m_Projector;
        readonly VideoPlayer m_Player;
        readonly AudioSource m_Sound;
        readonly RenderTexture m_Picture;
        long m_LastFrame = -1;
        float m_Stuck, m_Held;
        bool m_Ended, m_ReleasedOnce, m_Disposed;

        /// <summary>The film plays by itself once per PC, and never when the command line goes straight into a game.</summary>
        public static bool PlaysAtLaunch(bool seen, LaunchOptions options) => !seen && !options.Host && !options.Join;

        public static bool Seen
        {
            get => PlayerPrefs.GetInt(k_SeenKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(k_SeenKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Starts the film, or returns null when there is no film or nothing to show it on.</summary>
        public static IntroPlayer TryPlay(VisualElement screen, Action done)
        {
            if (screen == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return null;
            var film = Resources.Load<VideoClip>(FilmPath);
            return film != null ? new IntroPlayer(screen, film, done) : null;
        }

        IntroPlayer(VisualElement screen, VideoClip film, Action done)
        {
            m_Done = done;
            m_Image = screen.Q<Image>("introPicture");
            m_SkipFill = screen.Q("introSkipFill");
            m_SkipFill.style.width = Length.Percent(0f);

            m_Picture = new RenderTexture((int)film.width, (int)film.height, 0) { name = "IntroPicture" };
            m_Picture.Create();
            m_Image.scaleMode = ScaleMode.ScaleToFit;
            m_Image.image = null; // black until the first frame is there

            m_Projector = new GameObject("IntroPlayer");
            m_Sound = m_Projector.AddComponent<AudioSource>();
            m_Sound.playOnAwake = false;
            m_Sound.spatialBlend = 0f;
            GameAudio.FollowBus(m_Sound, AudioBus.Voice, 1f);

            m_Player = m_Projector.AddComponent<VideoPlayer>();
            m_Player.playOnAwake = false;
            m_Player.isLooping = false;
            m_Player.skipOnDrop = true;
            m_Player.source = VideoSource.VideoClip;
            m_Player.renderMode = VideoRenderMode.RenderTexture;
            m_Player.targetTexture = m_Picture;
            m_Player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            m_Player.controlledAudioTrackCount = 1;
            m_Player.clip = film;
            m_Player.EnableAudioTrack(0, true);
            m_Player.SetTargetAudioSource(0, m_Sound);
            m_Player.errorReceived += OnError;
            m_Player.loopPointReached += OnEnd;

            GameAudio.MusicHushed = true;
            m_Player.Play(); // prepares first, then starts
        }

        void OnError(VideoPlayer player, string message)
        {
            Debug.LogWarning($"[IntroPlayer] This PC can't play the intro film, so the menu opens without it: {message}");
            m_Ended = true;
        }

        void OnEnd(VideoPlayer player) => m_Ended = true;

        public void Tick()
        {
            if (m_Disposed)
                return;
            // Capped, so time spent in another window doesn't count as a stuck film or a long press.
            var step = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            GameAudio.FollowBus(m_Sound, AudioBus.Voice, 1f);

            if (m_Player.frame != m_LastFrame)
            {
                m_LastFrame = m_Player.frame;
                m_Stuck = 0f;
                if (m_LastFrame >= 0 && m_Image.image == null)
                    m_Image.image = m_Picture;
            }
            else if ((m_Stuck += step) > k_GiveUpAfter)
            {
                Debug.LogWarning("[IntroPlayer] The intro film stopped moving, so the menu opens without it.");
                m_Ended = true;
            }

            // The press that chose "Watch intro" doesn't count towards skipping it.
            var pressed = SkipPressed();
            m_ReleasedOnce |= !pressed;
            m_Held = pressed && m_ReleasedOnce ? m_Held + step : 0f;
            m_SkipFill.style.width = Length.Percent(Mathf.Clamp01(m_Held / HoldToSkip) * 100f);

            if (!m_Ended && m_Held < HoldToSkip)
                return;
            Dispose();
            m_Done?.Invoke();
        }

        static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            return keyboard != null && (keyboard.spaceKey.isPressed || keyboard.escapeKey.isPressed)
                   || Mouse.current != null && Mouse.current.leftButton.isPressed
                   || pad != null && (pad.buttonSouth.isPressed || pad.startButton.isPressed);
        }

        public void Dispose()
        {
            if (m_Disposed)
                return;
            m_Disposed = true;
            GameAudio.MusicHushed = false;
            m_Image.image = null;
            if (m_Player != null)
            {
                m_Player.errorReceived -= OnError;
                m_Player.loopPointReached -= OnEnd;
                m_Player.Stop();
                m_Player.targetTexture = null;
            }
            if (m_Projector != null)
                UnityEngine.Object.Destroy(m_Projector);
            m_Picture.Release();
            UnityEngine.Object.Destroy(m_Picture);
        }
    }
}
