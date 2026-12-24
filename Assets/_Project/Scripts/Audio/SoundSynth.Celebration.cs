using System;

namespace ProteinUnderground.Audio
{
    public static partial class SoundSynth
    {
        /// <summary>The rank-up: a drum roll while the fists come up, brass on both camera cuts (0.45 and 2.5 s).</summary>
        public static float[] RankUp()
        {
            var s = Buffer(4.8f);
            var rng = new Random(39);
            for (var at = 0.02f; at < 0.42f; at += 0.045f)
                AddHat(s, at, 0.2f + 0.9f * at, rng);
            void Hit(float at, float length, float amp, params float[] chord)
            {
                AddKick(s, at, 0.75f);
                AddHat(s, at, 0.6f, rng);
                AddBrass(s, at, length, chord, amp);
            }
            Hit(0.45f, 0.42f, 0.42f, 261.63f, 523.25f, 659.25f, 783.99f);
            Hit(0.95f, 0.16f, 0.34f, 523.25f, 659.25f);
            Hit(1.15f, 0.16f, 0.34f, 587.33f, 698.46f);
            Hit(1.35f, 0.75f, 0.4f, 349.23f, 698.46f, 880f, 1046.5f);
            for (var at = 2.14f; at < 2.46f; at += 0.045f)
                AddHat(s, at, 0.3f + (at - 2.14f), rng);
            Hit(2.5f, 1.7f, 0.5f, 261.63f, 523.25f, 783.99f, 1046.5f, 1318.5f);
            AddKick(s, 2.72f, 0.6f);
            AddBell(s, 2.5f, 1.8f, 2093f, 0.22f);
            AddBell(s, 2.62f, 1.7f, 2637f, 0.18f);
            AddBell(s, 2.74f, 1.6f, 3136f, 0.16f);
            FadeEdges(s, 0.004f);
            Normalize(s, 0.89f);
            return s;
        }

        /// <summary>Seven people clapping, each in their own time. They join in one by one and trail off.</summary>
        public static float[] Applause()
        {
            const float length = 4.2f;
            var s = Buffer(length);
            var rng = new Random(11);
            for (var person = 0; person < 7; person++)
            {
                var pace = 1f / (3.3f + 1.2f * (float)rng.NextDouble());
                var pitch = 850f + 900f * (float)rng.NextDouble();
                var stop = 3.1f + 0.8f * (float)rng.NextDouble();
                for (var at = 0.1f + 0.1f * person; at < stop; at += pace * (0.93f + 0.14f * (float)rng.NextDouble()))
                {
                    var clap = Buffer(0.07f);
                    for (var i = 0; i < clap.Length; i++)
                    {
                        var t = i / (float)SampleRate;
                        clap[i] = Noise(rng) * (float)Math.Exp(-t * 85f);
                    }
                    BandPass(clap, pitch, 1.4f);
                    var amp = (0.6f + 0.4f * (float)rng.NextDouble()) * SmoothStep((length - at) / 1.6f);
                    for (int i = 0, first = Index(at); i < clap.Length && first + i < s.Length; i++)
                        s[first + i] += amp * clap[i];
                }
            }
            FadeEdges(s, 0.004f);
            Normalize(s, 0.89f);
            return s;
        }
    }
}
