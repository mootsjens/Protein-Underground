using System;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    /// <summary>
    /// The player's volume settings, one 0..1 value per bus, kept in PlayerPrefs on this PC (not synced, not
    /// in the save). The conversion to mixer decibels is plain maths with Edit Mode tests.
    /// </summary>
    public static class AudioVolumes
    {
        public const float SilentDb = -80f;
        const string k_KeyPrefix = "ProteinUnderground.Volume.";

        static readonly float[] s_Values = new float[Enum.GetValues(typeof(AudioBus)).Length];
        static bool s_Loaded;

        public static event Action Changed;

        public static float DefaultFor(AudioBus bus) => bus switch
        {
            AudioBus.Music => 0.6f,
            AudioBus.Ambience => 0.5f,
            _ => 0.8f,
        };

        public static float Get(AudioBus bus)
        {
            Load();
            return s_Values[(int)bus];
        }

        public static void Set(AudioBus bus, float value)
        {
            Load();
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(s_Values[(int)bus], value))
                return;
            s_Values[(int)bus] = value;
            PlayerPrefs.SetFloat(k_KeyPrefix + bus, value);
            Changed?.Invoke();
        }

        const string k_Background = "ProteinUnderground.SoundInBackground";

        /// <summary>Whether you still hear the game while another window is in front.</summary>
        public static bool InBackground
        {
            get => PlayerPrefs.GetInt(k_Background, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(k_Background, value ? 1 : 0);
                OnFocus(Application.isFocused);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void FollowFocus()
        {
            Application.focusChanged -= OnFocus;
            Application.focusChanged += OnFocus;
            OnFocus(Application.isFocused);
        }

        static void OnFocus(bool focused) => AudioListener.volume = focused || InBackground ? 1f : 0f;

        /// <summary>What a source on this bus plays at when there is no mixer: master times the bus.</summary>
        public static float Effective(AudioBus bus) =>
            bus == AudioBus.Master ? Get(AudioBus.Master) : Get(AudioBus.Master) * Get(bus);

        /// <summary>
        /// Slider value (0..1) to mixer decibels. Loudness is logarithmic: half the slider is -6 dB, a tenth is -20 dB,
        /// and zero is silence.
        /// </summary>
        public static float ToDecibels(float linear)
        {
            linear = Mathf.Clamp01(linear);
            return linear <= 0.0001f ? SilentDb : Mathf.Max(SilentDb, 20f * Mathf.Log10(linear));
        }

        /// <summary>The exposed mixer parameter for a bus (see docs/AUDIO_CREDITS.md for the mixer layout).</summary>
        public static string ParameterName(AudioBus bus) => bus switch
        {
            AudioBus.Music => "MusicVolume",
            AudioBus.Sfx => "SfxVolume",
            AudioBus.Ui => "UiVolume",
            AudioBus.Voice => "VoiceVolume",
            AudioBus.Ambience => "AmbienceVolume",
            _ => "MasterVolume",
        };

        static void Load()
        {
            if (s_Loaded)
                return;
            s_Loaded = true;
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
                s_Values[(int)bus] = Mathf.Clamp01(PlayerPrefs.GetFloat(k_KeyPrefix + bus, DefaultFor(bus)));
        }
    }
}
