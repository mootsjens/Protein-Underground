using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    public partial class GameAudio
    {
        const int k_Mouths = 5; // as many as there can be speech bubbles
        const float k_MumbleNear = 2.2f, k_MumbleFar = 16f, k_MumbleVolume = .6f;

        sealed class Mouth
        {
            public AudioSource Source;
            public ModularNpc Speaker;
            public float Began;
        }

        readonly List<Mouth> m_Mouths = new();

        /// <summary>This person says a line in their own gibberish, on this PC only. Nothing happens out of earshot.</summary>
        public static void Mumble(ModularNpc speaker, string line)
        {
            if (Instance) Instance.StartMumble(speaker, line);
        }

        void StartMumble(ModularNpc speaker, string line)
        {
            var ear = Camera.main;
            if (!speaker || !ear || !m_Bank || string.IsNullOrEmpty(line)
                || (speaker.SpeechPoint - ear.transform.position).sqrMagnitude > k_MumbleFar * k_MumbleFar)
                return;
            var mouth = MouthFor(speaker);
            Hush(mouth);
            var samples = MumbleSynth.Speak(line, speaker.Timbre);
            var clip = AudioClip.Create("Mumble", samples.Length, 1, MumbleSynth.Rate, false);
            clip.SetData(samples, 0);
            var source = mouth.Source;
            source.clip = clip;
            source.spatialBlend = 1f;
            source.minDistance = k_MumbleNear;
            source.maxDistance = k_MumbleFar;
            source.outputAudioMixerGroup = GroupFor(AudioBus.Voice);
            source.volume = k_MumbleVolume * BusGain(AudioBus.Voice);
            source.transform.position = speaker.SpeechPoint;
            mouth.Speaker = speaker;
            mouth.Began = Time.unscaledTime;
            source.Play();
        }

        // Their own mouth if they're still talking, then a free one, then whoever has talked the longest.
        Mouth MouthFor(ModularNpc speaker)
        {
            Mouth best = null;
            foreach (var mouth in m_Mouths)
            {
                if (mouth.Speaker == speaker) return mouth;
                if (best == null || (best.Speaker && (!mouth.Speaker || mouth.Began < best.Began))) best = mouth;
            }
            if (m_Mouths.Count >= k_Mouths || best != null && !best.Speaker) return best;
            best = new Mouth { Source = NewSource($"Mumble {m_Mouths.Count}", false) };
            m_Mouths.Add(best);
            return best;
        }

        // The voice walks along with its owner.
        void UpdateMumbles()
        {
            foreach (var mouth in m_Mouths)
            {
                if (!mouth.Source.clip) continue;
                if (!mouth.Speaker || !mouth.Speaker.isActiveAndEnabled || !mouth.Source.isPlaying && !AudioListener.pause)
                    Hush(mouth);
                else
                    mouth.Source.transform.position = mouth.Speaker.SpeechPoint;
            }
        }

        static void Hush(Mouth mouth)
        {
            mouth.Speaker = null;
            var source = mouth.Source;
            if (!source) return;
            source.Stop();
            if (source.clip) Destroy(source.clip);
            source.clip = null;
        }

        void ReleaseMumbles()
        {
            foreach (var mouth in m_Mouths) Hush(mouth);
        }
    }
}
