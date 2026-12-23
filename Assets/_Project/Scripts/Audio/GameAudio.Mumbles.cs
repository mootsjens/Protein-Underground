using System.Collections.Generic;
using System.Threading.Tasks;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    public partial class GameAudio
    {
        const int k_Mouths = 5; // as many as there can be speech bubbles
        const float k_MumbleNear = 2.2f, k_MumbleFar = 16f, k_MumbleVolume = .6f;
        const int k_ClipSamples = MumbleSynth.Rate * 4; // room for the longest line and its last syllable

        sealed class Mouth
        {
            public AudioSource Source;
            public ModularNpc Speaker;
            public float Began;
            public Task<float[]> Voice; // still being made
            public AudioClip Clip; // one for good: destroying a clip waits for the sound card, 15 to 40 ms
            public int Length; // samples in this line, 0 when silent
        }

        readonly List<Mouth> m_Mouths = new();
        static readonly float[] s_Line = new float[k_ClipSamples];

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
            var source = mouth.Source;
            source.spatialBlend = 1f;
            source.minDistance = k_MumbleNear;
            source.maxDistance = k_MumbleFar;
            source.outputAudioMixerGroup = GroupFor(AudioBus.Voice);
            source.volume = k_MumbleVolume * BusGain(AudioBus.Voice);
            source.transform.position = speaker.SpeechPoint;
            mouth.Speaker = speaker;
            mouth.Began = Time.unscaledTime;
            // About 10 ms of work, so off the main thread.
            var timbre = speaker.Timbre;
            mouth.Voice = Task.Run(() => MumbleSynth.Speak(line, timbre));
        }

        static void StartTalking(Mouth mouth)
        {
            var voice = mouth.Voice;
            mouth.Voice = null;
            if (voice.IsFaulted)
            {
                Debug.LogException(voice.Exception);
                Hush(mouth);
                return;
            }
            var samples = voice.Result;
            mouth.Length = Mathf.Min(samples.Length, k_ClipSamples);
            System.Array.Clear(s_Line, 0, s_Line.Length); // silence over whatever was said before
            System.Array.Copy(samples, s_Line, mouth.Length);
            if (!mouth.Clip) mouth.Source.clip = mouth.Clip = AudioClip.Create("Mumble", k_ClipSamples, 1, MumbleSynth.Rate, false);
            mouth.Clip.SetData(s_Line, 0);
            mouth.Source.Play();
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
                if (mouth.Voice != null)
                {
                    if (!mouth.Voice.IsCompleted) continue;
                    StartTalking(mouth);
                }
                if (mouth.Length == 0) continue;
                if (!mouth.Speaker || !mouth.Speaker.isActiveAndEnabled || mouth.Source.timeSamples >= mouth.Length
                    || !mouth.Source.isPlaying && !AudioListener.pause)
                    Hush(mouth);
                else
                    mouth.Source.transform.position = mouth.Speaker.SpeechPoint;
            }
        }

        static void Hush(Mouth mouth)
        {
            mouth.Speaker = null;
            mouth.Voice = null;
            mouth.Length = 0;
            if (mouth.Source) mouth.Source.Stop();
        }

        void ReleaseMumbles()
        {
            foreach (var mouth in m_Mouths)
            {
                Hush(mouth);
                if (mouth.Clip) Destroy(mouth.Clip);
            }
        }
    }
}
