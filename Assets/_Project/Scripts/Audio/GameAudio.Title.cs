using System.Threading.Tasks;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    // The start screen has a tune of its own. It fades out when a game starts and the game's music takes over.
    public partial class GameAudio
    {
        const float k_TitleIn = 1.5f, k_TitleOut = 2.5f;

        // Made once per run, in the background, like the other layers.
        static Task<float[]> s_TitleSamples;

        AudioSource m_Title;
        AudioClip m_TitleClip;
        float m_TitleLevel;

        void PrepareTitle()
        {
            if (m_TitleClip != null)
                return;
            s_TitleSamples ??= Task.Run(SoundSynth.TitleTheme);
            if (!s_TitleSamples.IsCompletedSuccessfully)
                return;
            var samples = s_TitleSamples.Result;
            m_TitleClip = AudioClip.Create("Title music", samples.Length / 2, 2, SoundSynth.SampleRate, false);
            m_TitleClip.SetData(samples, 0);
            m_Title = NewSource("Title music", true);
        }

        void ReleaseTitle()
        {
            if (m_TitleClip != null)
                Destroy(m_TitleClip);
        }

        void UpdateTitle()
        {
            var wanted = m_State == null;
            if (wanted)
                PrepareTitle();
            // Without the reactive music there is one plain tune, which would play straight through this one.
            if (m_MusicFailed)
                m_Music.mute = wanted;
            var entry = m_Bank != null ? m_Bank.Find(SoundId.MusicLoop) : null;
            if (m_Title == null || entry == null)
                return;

            if (s_MusicHushed)
                m_TitleLevel = 0f; // the intro film has music of its own; afterwards this starts from the top
            else
                m_TitleLevel = Mathf.MoveTowards(m_TitleLevel, wanted ? 1f : 0f, Time.unscaledDeltaTime / (wanted ? k_TitleIn : k_TitleOut));
            if (m_TitleLevel <= 0f)
            {
                if (m_Title.isPlaying)
                    m_Title.Stop();
                return;
            }
            m_Title.clip = m_TitleClip;
            m_Title.outputAudioMixerGroup = GroupFor(entry.Bus);
            m_Title.volume = entry.Volume * BusGain(entry.Bus) * m_TitleLevel;
            if (!m_Title.isPlaying && !AudioListener.pause)
                m_Title.Play();
        }
    }
}
