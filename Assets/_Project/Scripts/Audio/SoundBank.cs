using System;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    /// <summary>Every sound the game plays. The Editor setup makes one clip per id.</summary>
    public enum SoundId
    {
        PhoneBuzz,
        TextPing,
        CashIn,
        CashOut,
        DealFailed,
        SearchDrumroll,
        SearchClean,
        SearchCaught,
        Arrested,
        Whistle,
        CurfewSiren,
        DayEnd,
        Broadcast,
        UiClick,
        PackTape,
        GymGrunt,
        OfficerHalt,
        MusicLoop,
        TvJingle,
        Glug,
        BlenderLoop,
        Knock, // 21: SoundBank.asset points this at Knock.wav
        Doorbell, // no bank entry: GameAudio synthesises the chime
        Shutter, // a phone camera; synthesised too
        RadioCrackle, // a police radio in the wrong coat; synthesised too
        BoxSmash, // a snitch box caved in; synthesised too
    }

    /// <summary>The mixer group (and volume slider) a sound belongs to. Master is above all four.</summary>
    public enum AudioBus
    {
        Master,
        Music,
        Sfx,
        Ui,
        Voice,
        Ambience,
    }

    /// <summary>The clip, loudness and bus of every sound. Tuning lives here, not in code.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SoundId Id;
            public AudioClip Clip;
            public AudioBus Bus = AudioBus.Sfx;
            [Range(0f, 1f)] public float Volume = 0.8f;
            [Tooltip("Random pitch change each time it plays, so repeats don't sound identical.")]
            [Range(0f, 0.3f)] public float PitchJitter = 0.05f;
            [Tooltip("The same sound can't start again within this many seconds.")]
            [Min(0f)] public float MinInterval = 0.05f;
        }

        public Entry[] Entries = Array.Empty<Entry>();

        [Header("World sounds")]
        [Tooltip("3D sounds are full volume up to this distance (metres)...")]
        [Min(0.5f)] public float NearDistance = 4f;
        [Tooltip("...and silent beyond this one.")]
        [Min(1f)] public float FarDistance = 30f;

        public Entry Find(SoundId id)
        {
            foreach (var e in Entries)
                if (e != null && e.Id == id)
                    return e;
            return null;
        }

        /// <summary>Default bus, volume and pitch jitter for each sound; the setup writes these once.</summary>
        public static Entry Default(SoundId id)
        {
            var e = new Entry { Id = id };
            switch (id)
            {
                case SoundId.MusicLoop: e.Bus = AudioBus.Music; e.Volume = 0.35f; e.PitchJitter = 0f; break;
                case SoundId.Shutter: e.Volume = 0.8f; e.PitchJitter = 0.04f; break;
                case SoundId.RadioCrackle: e.Volume = 0.55f; e.MinInterval = 1f; break;
                case SoundId.UiClick: e.Bus = AudioBus.Ui; e.Volume = 0.45f; e.PitchJitter = 0.08f; break;
                case SoundId.TextPing: e.Bus = AudioBus.Ui; e.Volume = 0.6f; e.PitchJitter = 0f; break;
                case SoundId.PhoneBuzz: e.Bus = AudioBus.Ui; e.Volume = 0.7f; e.PitchJitter = 0f; e.MinInterval = 0.8f; break;
                case SoundId.GymGrunt: e.Bus = AudioBus.Voice; e.Volume = 0.7f; e.PitchJitter = 0.15f; e.MinInterval = 0.6f; break;
                case SoundId.OfficerHalt: e.Bus = AudioBus.Voice; e.Volume = 0.85f; e.PitchJitter = 0.1f; break;
                case SoundId.SearchDrumroll: e.Volume = 0.55f; e.PitchJitter = 0f; break;
                case SoundId.CurfewSiren: e.Volume = 0.6f; e.PitchJitter = 0f; break;
                case SoundId.Broadcast: e.Volume = 0.75f; e.PitchJitter = 0f; break;
                case SoundId.DayEnd: e.Volume = 0.7f; e.PitchJitter = 0f; break;
                case SoundId.TvJingle: e.Volume = 0.8f; e.PitchJitter = 0f; break;
                case SoundId.BlenderLoop: e.Volume = 0.6f; e.PitchJitter = 0f; break;
                case SoundId.DealFailed: e.Volume = 0.6f; e.PitchJitter = 0.03f; e.MinInterval = 0.2f; break;
                case SoundId.Whistle: e.Volume = 0.5f; e.PitchJitter = 0.03f; e.MinInterval = 1f; break;
                case SoundId.Arrested: e.Volume = 0.5f; e.PitchJitter = 0f; break;
                case SoundId.Knock: e.PitchJitter = 0.06f; e.MinInterval = 0.3f; break;
                case SoundId.CashIn: e.Volume = 0.75f; e.PitchJitter = 0.04f; e.MinInterval = 0.25f; break;
                case SoundId.CashOut: e.Volume = 0.35f; e.MinInterval = 0.15f; break;
            }
            return e;
        }
    }
}
