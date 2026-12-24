using UnityEngine;

namespace ProteinUnderground.Audio
{
    /// <summary>
    /// Mixes the reactive music straight into the AudioSource on the same object. A streamed AudioClip would be simpler, but Unity
    /// reads those half a second ahead, which is far too late for a heartbeat when you jump into a bin.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class MusicStream : MonoBehaviour
    {
        volatile ReactiveMusic m_Music;
        volatile int m_OutputRate = ReactiveMusic.Rate;

        /// <summary>Call again whenever the sound card may have changed.</summary>
        internal void Follow(ReactiveMusic music)
        {
            m_OutputRate = AudioSettings.outputSampleRate;
            m_Music = music;
        }

        void OnAudioFilterRead(float[] data, int channels) => m_Music?.Shape(data, channels, m_OutputRate);
    }
}
