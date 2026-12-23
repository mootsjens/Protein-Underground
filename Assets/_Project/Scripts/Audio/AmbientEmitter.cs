using UnityEngine;

namespace ProteinUnderground.Audio
{
    /// <summary>
    /// Plays a sound from this spot every so often, heard in 3D (the Ministry TV's jingle). Local only: each PC
    /// keeps its own timer, so co-op players hear it at slightly different moments, which nobody notices.
    /// </summary>
    public class AmbientEmitter : MonoBehaviour
    {
        [SerializeField] SoundId m_Sound = SoundId.TvJingle;
        [SerializeField, Min(2f)] float m_EverySeconds = 40f;
        [Tooltip("Only plays while the local listener is this close (metres).")]
        [SerializeField, Min(1f)] float m_Range = 30f;

        float m_NextAt;

        void OnEnable() => m_NextAt = Time.time + Random.Range(3f, m_EverySeconds);

        void Update()
        {
            if (Time.time < m_NextAt)
                return;
            m_NextAt = Time.time + m_EverySeconds;
            // The films open with a jingle of their own.
            if (m_Sound == SoundId.TvJingle && World.PropagandaBroadcast.OnAir)
                return;
            var listener = FindListener();
            if (listener == null || (listener.transform.position - transform.position).sqrMagnitude > m_Range * m_Range)
                return;
            GameAudio.Instance?.PlayAt(m_Sound, transform.position);
        }

        static AudioListener FindListener()
        {
            foreach (var l in FindObjectsByType<AudioListener>())
                if (l.isActiveAndEnabled)
                    return l;
            return null;
        }
    }
}
