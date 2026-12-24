using System;

namespace ProteinUnderground.Audio
{
    /// <summary>One layer of the reactive music. All of them loop at the same tempo and follow the same chords.</summary>
    public enum MusicLayer
    {
        Drums, Tune, Bass, // these three together are MusicLoop
        Night,
        ChaseLow, ChaseStrings, ChaseHigh,
        HeartSlow, HeartFast,
        Escape, // plays once
    }

    // The layers of ReactiveMusic, synthesised like every other sound.
    public static partial class SoundSynth
    {
        /// <summary>One beat at 96 BPM.</summary>
        public const float BeatSeconds = k_Beat;

        /// <summary>The escape tune takes over for this many beats, then the music starts again from the top. Even, so that it is a
        /// whole number of samples.</summary>
        public const int EscapeBeats = 6;

        /// <summary>Every layer, indexed by <see cref="MusicLayer"/>. Takes a moment: call it off the main thread.</summary>
        public static short[][] MusicLayers()
        {
            float[] drums = Buffer(MusicSeconds), tune = Buffer(MusicSeconds), bass = Buffer(MusicSeconds);
            Tune(drums, tune, bass);
            // The same gain Generate gives the whole tune, so by day it sounds exactly like MusicLoop.
            var peak = 0f;
            for (var i = 0; i < drums.Length; i++)
                peak = Math.Max(peak, Math.Abs(drums[i] + tune[i] + bass[i]));
            var gain = PeakFor(SoundId.MusicLoop) / peak;

            var layers = new short[Enum.GetValues(typeof(MusicLayer)).Length][];
            layers[(int)MusicLayer.Drums] = Pack(drums, gain);
            layers[(int)MusicLayer.Tune] = Pack(tune, gain);
            layers[(int)MusicLayer.Bass] = Pack(bass, gain);
            Add(MusicLayer.Night, NightTune(), 0.36f);
            Add(MusicLayer.ChaseLow, ChaseToms(), 0.5f);
            Add(MusicLayer.ChaseStrings, ChaseStrings(), 0.3f);
            Add(MusicLayer.ChaseHigh, ChaseSnare(), 0.55f);
            Add(MusicLayer.HeartSlow, Heartbeat(0), 0.6f);
            Add(MusicLayer.HeartFast, Heartbeat(1), 0.6f);
            Add(MusicLayer.Escape, EscapeTune(), 0.7f);
            return layers;

            void Add(MusicLayer layer, float[] s, float loudest)
            {
                Normalize(s, loudest);
                layers[(int)layer] = Pack(s, 1f);
            }
        }

        static short[] Pack(float[] s, float gain)
        {
            var packed = new short[s.Length];
            for (var i = 0; i < s.Length; i++)
                packed[i] = (short)Math.Round(Math.Max(-1f, Math.Min(1f, s[i] * gain)) * short.MaxValue);
            return packed;
        }

        static float[] NightTune()
        {
            // The same chords on tiptoe: finger snaps, a plucked figure that creeps up and stops, and now and then a lonely vibraphone.
            var s = Buffer(MusicSeconds);
            var rng = new Random(31);
            for (var bar = 0; bar < s_Roots.Length; bar++)
            {
                var t0 = bar * 4 * k_Beat;
                var root = Low(s_Roots[bar]) + 12;
                var third = s_Major[bar] ? 4 : 3;
                AddSnap(s, t0 + k_Beat, 0.5f, rng);
                AddSnap(s, t0 + 3 * k_Beat, 0.6f, rng);
                if (bar % 2 == 0)
                {
                    AddPluck(s, t0, root, 0.55f);
                    AddPluck(s, t0 + k_Swing * k_Beat, root + third, 0.4f);
                    AddPluck(s, t0 + 1.0f * k_Beat, root + 7, 0.5f);
                    AddPluck(s, t0 + (2f + k_Swing) * k_Beat, root + 7, 0.35f);
                }
                else
                {
                    AddPluck(s, t0 + k_Swing * k_Beat, root + 7, 0.35f);
                    AddPluck(s, t0 + 1.0f * k_Beat, root + third, 0.45f);
                    AddPluck(s, t0 + 2f * k_Beat, root, 0.55f);
                    // Creep into the next bar from a semitone below.
                    AddPluck(s, t0 + (3f + k_Swing) * k_Beat, Low(s_Roots[(bar + 1) % s_Roots.Length]) + 11, 0.4f);
                }
            }
            // Vibraphone: bar, beat, semitones from A4, length in beats. Chord notes, with a flat fifth passing by.
            float[,] vibes = { { 1, 2, 3, 1 }, { 1, 3, 2, 1 }, { 2, 0, 0, 3 }, { 5, 2, 7, .58f }, { 5, 2.58f, 6, .42f }, { 5, 3, 5, 1 }, { 6, 0, 5, 3 },
                               { 9, 2, 5, 2 }, { 10, 0, 3, 3 }, { 13, 2, 8, 1 }, { 13, 3, 5, 1 }, { 14, 0, 3, 3 },
                               { 17, 2, 7, .58f }, { 17, 2.58f, 6, .42f }, { 17, 3, 5, 1 }, { 18, 0, 3, 3 }, { 21, 2, 3, 1 }, { 21, 3, 2, 1 }, { 22, 0, -1, 4 } };
            for (var k = 0; k < vibes.GetLength(0); k++)
            {
                var first = Index((vibes[k, 0] * 4 + vibes[k, 1]) * k_Beat);
                float length = vibes[k, 3] * k_Beat, hz = Note((int)vibes[k, 2]);
                for (int i = first, end = first + Index(length); i < end && i < s.Length; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    var shimmer = 0.75f + 0.25f * Sine(4.8f * t);
                    s[i] += 0.3f * shimmer * Env(t, length, 0.006f, Math.Min(0.25f, length * 0.5f)) * (float)Math.Exp(-t * 1.4f)
                            * (Sine(hz * t) + 0.12f * Sine(4f * hz * t) * (float)Math.Exp(-t * 9f));
                }
            }
            return s;
        }

        static float[] ChaseToms()
        {
            // Four bars of galloping toms, with a fill down the drums in the last one. Overtones let small speakers carry them.
            var s = Buffer(16 * k_Beat);
            float[] hits = { 1f, 0f, .4f, .5f,   .8f, 0f, .4f, 0f,   1f, 0f, .4f, .5f,   .8f, .4f, .5f, .6f };
            float[] pitch = { 82f, 0f, 82f, 82f,   110f, 0f, 82f, 0f,   82f, 0f, 82f, 82f,   110f, 98f, 98f, 82f };
            for (var step = 0; step < 64; step++)
            {
                var fill = step >= 56;
                var amp = fill ? 0.6f + 0.05f * (step - 56) : hits[step % 16];
                if (amp > 0f)
                    AddTom(s, step * k_Beat / 4f, fill ? 165f - 11f * (step - 56) : pitch[step % 16], amp);
            }
            return s;

            static void AddTom(float[] s, float start, float hz, float amp)
            {
                var first = Index(start);
                var phase = 0.0;
                for (int i = first, end = first + Index(0.24f); i < end; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    phase += hz * (1f + 0.7f * Math.Exp(-t * 38f)) / SampleRate;
                    var c = (float)phase;
                    s[i % s.Length] += amp * Env(t, 0.24f, 0.002f, 0.05f) * (float)Math.Exp(-t * 13f)
                                       * (Sine(c) + (0.5f * Sine(1.6f * c) + 0.3f * Sine(2.7f * c)) * (float)Math.Exp(-t * 18f));
                }
            }
        }

        static float[] ChaseStrings()
        {
            // Short nervous string notes, two per beat, on each bar's chord. The note above the root keeps nagging.
            var s = Buffer(MusicSeconds);
            int[] figure = { 0, 0, 12, 0, 1, 0, 7, 0 };
            for (var bar = 0; bar < s_Roots.Length; bar++)
                for (var n = 0; n < 8; n++)
                {
                    var step = figure[n];
                    if (step == 1 && s_Major[bar])
                        step = 2; // a semitone is too sour over the major chords
                    var hz = Note(Low(s_Roots[bar]) + step);
                    var first = Index((bar * 4 + n * 0.5f) * k_Beat);
                    var length = 0.2f;
                    for (int i = first, end = first + Index(length); i < end && i < s.Length; i++)
                    {
                        var t = (i - first) / (float)SampleRate;
                        s[i] += (n % 4 == 0 ? 1f : 0.75f) * Env(t, length, 0.012f, 0.1f) * (0.5f * Saw(hz * t) + 0.5f * Saw(hz * 1.004f * t));
                    }
                }
            return LowPass(LowPass(s, 1100f), 2200f);
        }

        static float[] ChaseSnare()
        {
            // Sixteenths on the snare and shaker with a hard backbeat: the officer is on your heels.
            var s = Buffer(16 * k_Beat);
            var rng = new Random(37);
            for (var step = 0; step < 64; step++)
            {
                var at = step * k_Beat / 4f;
                var fill = step >= 56;
                var backbeat = step % 8 == 4;
                AddSnare(at, backbeat ? 1f : fill ? 0.35f + 0.07f * (step - 56) : step % 4 == 2 ? 0.3f : 0.16f, backbeat ? 22f : 48f);
                AddHat(s, at, step % 2 == 0 ? 0.3f : 0.18f, rng);
            }
            return LowPass(s, 6000f);

            void AddSnare(float start, float amp, float decay)
            {
                var first = Index(start);
                for (int i = first, end = Math.Min(s.Length, first + Index(0.14f)); i < end; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    s[i] += amp * Env(t, 0.14f, 0.001f, 0.03f) * (float)Math.Exp(-t * decay) * (0.55f * Noise(rng) + 0.5f * Sine(196f * t));
                }
            }
        }

        static float[] Heartbeat(int onBeat)
        {
            // "Lub-dub" once every two beats. Two of these, a beat apart, make a heart that beats twice as fast.
            var s = Buffer(2 * k_Beat);
            Thump(onBeat * k_Beat, 58f, 1f);
            Thump((onBeat + 0.36f) * k_Beat, 72f, 0.62f);
            return s;

            void Thump(float start, float hz, float amp)
            {
                var first = Index(start);
                const float length = 0.26f;
                for (int i = first, end = first + Index(length); i < end; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    s[i % s.Length] += amp * Env(t, length, 0.01f, 0.08f) * (float)Math.Exp(-t * 14f)
                                       * (Sine(hz * t) + 0.6f * Sine(2f * hz * t) + 0.4f * Sine(3f * hz * t) + 0.16f * Sine(4f * hz * t));
                }
            }
        }

        static float[] EscapeTune()
        {
            // Got away: the bass trots up, the brass answers cheekily and lands on a sunny A major with a cymbal and a wink.
            var s = Buffer((EscapeBeats + 1) * k_Beat);
            var rng = new Random(43);
            float[,] run = { { 0, 0 }, { .5f, 4 }, { 1, 7 }, { 1.5f, 9 }, { 2, 12 } };
            for (var k = 0; k < run.GetLength(0); k++)
            {
                AddPluck(s, run[k, 0] * k_Beat, (int)run[k, 1] - 24, 0.8f);
                AddTone(s, run[k, 0] * k_Beat, 0.22f, Note((int)run[k, 1] - 12), 0.16f, Wave.Triangle, 0.12f);
                AddHat(s, run[k, 0] * k_Beat, 0.25f, rng);
            }
            Hit(1f, 0.16f, new[] { -5, 0, 4 }, 0.3f);
            Hit(2f, 0.13f, new[] { -5, 0, 4 }, 0.32f);
            Hit(2.33f, 0.13f, new[] { -5, 0, 4 }, 0.32f);
            Hit(2.67f, 0.13f, new[] { -3, 2, 5 }, 0.34f);
            Hit(3f, 1.1f, new[] { 0, 4, 7, 12 }, 0.42f);
            foreach (var at in new[] { 0f, 2f, 3f })
                AddKick(s, at * k_Beat, 0.55f);
            for (var i = Index(3 * k_Beat); i < s.Length; i++)
                s[i] += 0.09f * Noise(rng) * (float)Math.Exp(-(i / (float)SampleRate - 3 * k_Beat) * 5f);
            AddBell(s, 5f * k_Beat, 0.5f, Note(19), 0.22f);
            AddBell(s, 5.33f * k_Beat, 0.9f, Note(24), 0.24f);
            FadeEdges(s, 0.004f);
            return s;

            void Hit(float at, float length, int[] notes, float amp)
            {
                var chord = new float[notes.Length];
                for (var n = 0; n < notes.Length; n++)
                    chord[n] = Note(notes[n]);
                AddBrass(s, at * k_Beat, length, chord, amp);
            }
        }

        // A plucked low string, damped quickly.
        static void AddPluck(float[] s, float start, int semitones, float amp)
        {
            var hz = Note(semitones);
            var first = Index(start);
            for (int i = first, end = first + Index(0.34f); i < end && i < s.Length; i++)
            {
                var t = (i - first) / (float)SampleRate;
                s[i] += amp * Env(t, 0.34f, 0.004f, 0.08f) * (float)Math.Exp(-t * 9f)
                        * (Sine(hz * t) + (0.4f * Sine(2f * hz * t) + 0.2f * Sine(3f * hz * t)) * (float)Math.Exp(-t * 14f));
            }
        }

        // Finger snap: a tiny burst of noise with a hollow ring.
        static void AddSnap(float[] s, float start, float amp, Random rng)
        {
            var part = Buffer(0.09f);
            for (var i = 0; i < part.Length; i++)
            {
                var t = i / (float)SampleRate;
                part[i] = Env(t, 0.09f, 0.001f, 0.02f) * (float)Math.Exp(-t * 55f) * (Noise(rng) + 0.5f * Sine(1650f * t));
            }
            part = BandPass(part, 1800f, 1.6f);
            var first = Index(start);
            for (var i = 0; i < part.Length && first + i < s.Length; i++)
                s[first + i] += amp * part[i];
        }
    }
}
