using System;

namespace ProteinUnderground.Audio
{
    /// <summary>
    /// The music as one endless stream that follows the game. Every layer runs on the same clock, so they can fade in and out
    /// without ever drifting apart. The main thread sets the targets; only the audio thread mixes. No Unity calls or allocations here.
    /// </summary>
    public sealed class ReactiveMusic
    {
        public const int Rate = SoundSynth.SampleRate;
        const int k_Control = 64;
        const float k_ControlSeconds = k_Control / (float)Rate;

        /// <summary>0 by day, 1 at night.</summary>
        public volatile float Night;
        /// <summary>0 when nobody is after you, 1 when an officer is within arm's reach.</summary>
        public volatile float Threat;
        /// <summary>Hiding: only a heartbeat is left, faster while <see cref="Threat"/> is high.</summary>
        public volatile bool Hidden;
        /// <summary>Loudness of everything, to make room for a search.</summary>
        public volatile float Level = 1f;
        volatile bool m_EscapeAsked;

        // Samples since the escape tune started; negative while it waits for the beat.
        const int k_NoEscape = int.MinValue;
        static readonly int s_TakeOver = (int)Math.Round(SoundSynth.EscapeBeats * SoundSynth.BeatSeconds * Rate);

        readonly short[][] m_Layers;
        readonly float[] m_Gain, m_Step;
        int m_Position, m_EscapeAt = k_NoEscape, m_UntilControl;
        bool m_CutOff;
        float m_Night = -1f, m_Threat, m_Level = 1f;
        float m_A, m_B, m_C, m_D, m_Between; // the last four samples, and how far the sound card is between the middle two

        /// <param name="layers">From <see cref="SoundSynth.MusicLayers"/>.</param>
        public ReactiveMusic(short[][] layers)
        {
            m_Layers = layers;
            m_Gain = new float[layers.Length];
            m_Step = new float[layers.Length];
        }

        /// <summary>Plays the escape tune from the next beat. Being chased again cuts it off.</summary>
        public void PlayEscape() => m_EscapeAsked = true;

        /// <summary>How loud a layer should be (0 to 1). Pure, so the mix can be tested without playing it.</summary>
        public static float Gain(MusicLayer layer, float night, float threat, bool hidden)
        {
            if (layer == MusicLayer.Escape)
                return 0f; // has its own clock
            if (hidden)
                return layer switch
                {
                    MusicLayer.HeartSlow => 1f,
                    MusicLayer.HeartFast => Ramp(0.6f, 0.68f, threat),
                    _ => 0f,
                };
            var chase = Ramp(0.15f, 0.35f, threat);
            return layer switch
            {
                MusicLayer.Drums => (1f - night) * (1f - chase),
                MusicLayer.Tune => (1f - night) * (1f - chase),
                MusicLayer.Bass => (1f - 0.25f * night) * (1f - chase),
                MusicLayer.Night => night * (1f - chase),
                MusicLayer.ChaseLow => Ramp(0f, 0.15f, threat) * (0.4f + 0.6f * threat),
                MusicLayer.ChaseStrings => chase * (0.65f + 0.35f * threat),
                MusicLayer.ChaseHigh => Ramp(0.4f, 0.9f, threat),
                _ => 0f,
            };
        }

        static float Ramp(float from, float to, float value)
        {
            var t = Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));
            return t * t * (3f - 2f * t);
        }

        // Moves a value towards its target so that most of the way takes this many seconds.
        static float Ease(float value, float target, float seconds) =>
            value + (target - value) * Math.Min(1f, 3f * k_ControlSeconds / seconds);

        // Sets how every gain moves over the next few samples.
        void Control()
        {
            m_Night = m_Night < 0f ? Night : Ease(m_Night, Night, 6f);
            m_Threat = Ease(m_Threat, Threat, Threat > m_Threat ? 0.7f : 2.5f);
            m_Level = Ease(m_Level, Level, 0.5f);

            if (m_EscapeAsked)
            {
                m_EscapeAsked = false;
                m_CutOff = false;
                var beat = SoundSynth.BeatSeconds * Rate;
                m_EscapeAt = -(int)(beat - m_Position % beat);
            }
            if (Threat > MusicRules.Suspicious)
                m_CutOff = true; // not so fast
            var playing = m_EscapeAt >= 0 && !m_CutOff;
            var takesOver = playing && m_EscapeAt < s_TakeOver;

            for (var k = 0; k < m_Gain.Length; k++)
            {
                float target, seconds;
                if (k == (int)MusicLayer.Escape)
                {
                    target = playing ? 1f : 0f;
                    seconds = playing ? 0.01f : 0.2f;
                }
                else
                {
                    target = takesOver ? 0f : Gain((MusicLayer)k, m_Night, m_Threat, Hidden);
                    seconds = 0.3f;
                }
                m_Step[k] = (Ease(m_Gain[k], target * m_Level, seconds) - m_Gain[k]) / k_Control;
            }
        }

        /// <summary>Fills a mono buffer of any length, at <see cref="Rate"/>.</summary>
        public void Render(float[] samples)
        {
            for (var i = 0; i < samples.Length; i++)
                samples[i] = Next();
        }

        /// <summary>Multiplies interleaved samples by the music, at the sound card's own rate. The source underneath plays a constant 1,
        /// so whatever volume Unity has already applied to it is kept.</summary>
        public void Shape(float[] samples, int channels, int outputRate)
        {
            var step = Rate / (float)outputRate;
            for (var i = 0; i + channels <= samples.Length; i += channels)
            {
                for (m_Between += step; m_Between >= 1f; m_Between -= 1f)
                {
                    m_A = m_B;
                    m_B = m_C;
                    m_C = m_D;
                    m_D = Next();
                }
                // A smooth curve through four samples (Catmull-Rom): keeps the hats crisp at 48 kHz.
                var t = m_Between;
                var v = m_B + 0.5f * t * (m_C - m_A + t * (2f * m_A - 5f * m_B + 4f * m_C - m_D + t * (3f * (m_B - m_C) + m_D - m_A)));
                for (var c = 0; c < channels; c++)
                    samples[i + c] *= v;
            }
        }

        float Next()
        {
            if (m_UntilControl-- == 0)
            {
                Control();
                m_UntilControl = k_Control - 1;
            }
            var sum = 0f;
            for (var k = 0; k < m_Layers.Length; k++)
            {
                var gain = m_Gain[k] += m_Step[k];
                if (gain < 0.0001f)
                    continue;
                var layer = m_Layers[k];
                if (k != (int)MusicLayer.Escape)
                    sum += gain * layer[m_Position % layer.Length];
                else if (m_EscapeAt >= 0 && m_EscapeAt < layer.Length)
                    sum += gain * layer[m_EscapeAt];
            }

            if (++m_Position == m_Layers[0].Length)
                m_Position = 0;
            if (m_EscapeAt != k_NoEscape)
            {
                if (++m_EscapeAt == s_TakeOver && !m_CutOff)
                    FromTheTop();
                if (m_EscapeAt >= m_Layers[(int)MusicLayer.Escape].Length)
                    m_EscapeAt = k_NoEscape;
            }
            return Limit(sum / short.MaxValue);
        }

        // The first bar starts at full strength: everything was silent, so nothing can click.
        void FromTheTop()
        {
            m_Position = 0;
            for (var k = 0; k < m_Gain.Length; k++)
                if (k != (int)MusicLayer.Escape)
                {
                    m_Gain[k] = Gain((MusicLayer)k, m_Night, m_Threat, Hidden) * m_Level;
                    m_Step[k] = 0f;
                }
        }

        // Leaves normal levels alone and rounds off the rare peak where many layers meet.
        static float Limit(float v)
        {
            const float knee = 0.75f;
            var size = Math.Abs(v);
            if (size <= knee)
                return v;
            var over = (size - knee) / (1f - knee);
            return Math.Sign(v) * (knee + (1f - knee) * over / (1f + over));
        }
    }

    /// <summary>What the game means for the music (pure).</summary>
    public static class MusicRules
    {
        public const float FarAway = 30f, OnYourHeels = 4f;
        /// <summary>Somebody nearby has a bad feeling about you: the first soft drums, under the normal music.</summary>
        public const float Suspicious = 0.12f, SuspiciousRange = 14f, SuspiciousFrom = 0.3f;

        /// <summary>How threatening an officer is who is after you: a lot more when they're close, less when they have lost you.</summary>
        public static float Threat(float distance, bool lostYou)
        {
            var near = Math.Max(0f, Math.Min(1f, (FarAway - distance) / (FarAway - OnYourHeels)));
            var threat = 0.4f + 0.6f * near;
            return lostYou ? threat * 0.75f : threat;
        }
    }

    /// <summary>Notices when a chase ends well: nobody is after you any more, and you weren't searched or arrested.</summary>
    public sealed class EscapeWatch
    {
        /// <summary>A chase has to last this long to be worth a tune. Afterwards the search gets this long to start.</summary>
        public const float WorthIt = 2f, MakeSure = 0.8f;

        float m_Chased, m_Since;

        /// <summary>Call every frame. True once, on the frame it's certain that you got away.</summary>
        public bool Step(float seconds, bool chased, bool caught)
        {
            if (caught)
            {
                Reset();
                return false;
            }
            if (chased)
            {
                m_Chased += seconds;
                m_Since = 0f;
                return false;
            }
            if (m_Chased <= 0f || (m_Since += seconds) < MakeSure)
                return false;
            var won = m_Chased >= WorthIt;
            Reset();
            return won;
        }

        public void Reset() => m_Chased = m_Since = 0f;
    }
}
