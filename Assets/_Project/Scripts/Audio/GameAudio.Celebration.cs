using System.Threading.Tasks;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    public partial class GameAudio
    {
        // Made once, off the main thread, when the first rank-up is on its way.
        static Task<(float[] fanfare, float[] applause)> s_CelebrationSamples;
        readonly SoundBank.Entry m_RankUp = new() { Volume = .7f, PitchJitter = 0f }, m_Applause = new() { PitchJitter = .03f };

        public static void PrepareRankUp() =>
            s_CelebrationSamples ??= Task.Run(() => (SoundSynth.RankUp(), SoundSynth.Applause()));

        /// <summary>The fanfare that goes with the flex and the banner.</summary>
        public static void RankUp()
        {
            if (!Instance || !Instance.m_Bank) return;
            Instance.LoadCelebration();
            Instance.PlayClip(Instance.m_RankUp, null, 1f);
        }

        /// <summary>This many people clap here.</summary>
        public static void Applaud(Vector3 where, int people)
        {
            if (!Instance || !Instance.m_Bank || people <= 0) return;
            Instance.LoadCelebration();
            Instance.m_Applause.Volume = Mathf.Min(.75f, .27f + .08f * people);
            Instance.PlayClip(Instance.m_Applause, where, 1f);
        }

        void LoadCelebration()
        {
            if (m_RankUp.Clip) return;
            PrepareRankUp();
            var (fanfare, applause) = s_CelebrationSamples.Result;
            m_RankUp.Clip = Loaded("Rank up", fanfare);
            m_Applause.Clip = Loaded("Applause", applause);
        }

        static AudioClip Loaded(string label, float[] samples)
        {
            var clip = AudioClip.Create(label, samples.Length, 1, SoundSynth.SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void ReleaseCelebration()
        {
            if (m_RankUp.Clip) Destroy(m_RankUp.Clip);
            if (m_Applause.Clip) Destroy(m_Applause.Clip);
        }
    }
}
