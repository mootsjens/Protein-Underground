using UnityEngine;

namespace ProteinUnderground.Audio
{
    public partial class GameAudio
    {
        const int Variants = BakedSounds.Takes;
        readonly SoundBank.Entry[,] m_Motion = new SoundBank.Entry[System.Enum.GetValues(typeof(MotionSound)).Length,Variants];
        readonly System.Random m_Takes = new System.Random();

        internal void Motion(MotionSound sound, float volume, float pitch, Vector3? position = null)
        {
            if (!m_Bank || volume <= .001f) return;
            int take = m_Takes.Next(Variants);
            var entry = m_Motion[(int)sound,take];
            if (entry == null)
            {
                if (!BakedSounds.TryGet((sound,take),out var samples)) return;
                var clip = AudioClip.Create(sound.ToString(),samples.Length,1,MotionSynth.Rate,false);
                clip.SetData(samples,0);
                m_Motion[(int)sound,take] = entry = new SoundBank.Entry
                {
                    Bus = AudioBus.Sfx, Clip = clip, PitchJitter = .045f
                };
            }
            entry.Volume = volume;
            PlayClip(entry,position,pitch);
        }

        void ReleaseMotion()
        {
            foreach (var entry in m_Motion)
                if (entry != null && entry.Clip) Destroy(entry.Clip);
        }
    }
}
