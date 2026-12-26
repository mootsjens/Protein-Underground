using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProteinUnderground.Audio
{
    // The start screen's own tune: a love song to the town, slow and a little homesick. It borrows the climbing notes of the game's
    // music and turns them from sneaky to warm.
    public static partial class SoundSynth
    {
        const float k_SlowBeat = 60f / 76f;
        const int k_TitleBars = 20;

        /// <summary>The title tune's length: 20 bars at 76 BPM, a little over a minute. It loops.</summary>
        public const float TitleSeconds = k_TitleBars * 4 * k_SlowBeat;

        // Chords as semitones from A4, low to high. C major, with a borrowed F minor before it goes home.
        static readonly int[][] s_TitleChords =
        {
            C, G, Am, F,   C, Em, F, G,   Am, Em, F, C,   F, Em, Dm, G,   F, Fm, C, G,
        };
        static int[] C => new[] { -21, -9, -5, -2, 3 };
        static int[] G => new[] { -26, -10, -7, -2, 2 };
        static int[] Am => new[] { -24, -9, -5, 0, 3 };
        static int[] F => new[] { -28, -9, -4, 0, 3 };
        static int[] Em => new[] { -29, -10, -5, -2, 2 };
        static int[] Dm => new[] { -19, -7, -4, 0, 5 };
        static int[] Fm => new[] { -28, -9, -4, -1, 3 };

        // The melody: beat, semitones from A4, length in beats.
        static readonly float[,] s_TitleTune =
        {
            { 16, 3, 1 }, { 17, 5, 1 }, { 18, 7, 2 }, { 20, 10, 1.5f }, { 21.5f, 7, 2.4f }, { 24, 8, 1.5f }, { 25.5f, 7, .5f }, { 26, 5, 1 }, { 27, 3, 1 }, { 28, 5, 3.6f },
            { 32, 12, 1.5f }, { 33.5f, 10, .5f }, { 34, 7, 2 }, { 36, 10, 1.5f }, { 37.5f, 7, 2.4f }, { 40, 8, 1 }, { 41, 7, 1 }, { 42, 5, 1 }, { 43, 3, 1 }, { 44, 7, 3.6f },
            { 48, 0, 1 }, { 49, 3, 1 }, { 50, 8, 2 }, { 52, 7, 1.5f }, { 53.5f, 5, .5f }, { 54, 2, 2 }, { 56, 5, 1 }, { 57, 8, 1 }, { 58, 12, 2 }, { 60, 10, 1.5f }, { 61.5f, 8, .5f }, { 62, 5, 1.8f },
            { 64, 12, 1.5f }, { 65.5f, 10, .5f }, { 66, 8, 2 }, { 68, 11, 1.5f }, { 69.5f, 8, 2.4f }, { 72, 7, 3 }, { 75, 5, 1 }, { 76, 2, 3.2f },
        };

        /// <summary>The start screen's tune in stereo (left, right, left, ...). Takes a moment: call it off the main thread.</summary>
        public static float[] TitleTheme()
        {
            float[] pad = Buffer(TitleSeconds), wide = Buffer(TitleSeconds), left = Buffer(TitleSeconds), right = Buffer(TitleSeconds), middle = Buffer(TitleSeconds);
            var rng = new Random(76);
            // The same few notes come back in every bar, so each is made only once.
            var harp = new Dictionary<int, float[]>();
            Parallel.Invoke(() => Strings(pad, 0.9978f), () => Strings(wide, 1.0022f), () =>
            {
                for (var bar = 0; bar < k_TitleBars; bar++)
                {
                    var chord = s_TitleChords[bar];
                    var t0 = bar * 4 * k_SlowBeat;
                    // A harp rolls up the chord and back down, passed from one ear to the other.
                    int[] roll = { 1, 2, 3, 4, 5, 4, 3, 2 };
                    for (var k = 0; k < roll.Length; k++)
                    {
                        var note = roll[k] == 5 ? chord[2] + 12 : chord[roll[k]];
                        var at = t0 + k * 0.5f * k_SlowBeat;
                        Mix(k % 2 == 0 ? left : right, at, Harp(harp, note), 0.13f);
                        Mix(k % 2 == 0 ? right : left, at, Harp(harp, note), 0.06f);
                    }

                    // The bass and a soft brush come in with the melody.
                    Mix(middle, t0, Harp(harp, chord[0]), 0.3f);
                    if (bar < 4)
                        continue;
                    Mix(middle, t0 + 2 * k_SlowBeat, Harp(harp, chord[0] + (chord[0] < -24 ? 12 : 7)), 0.2f);
                    if (bar < 8)
                        continue;
                    for (var b = 0; b < 4; b++)
                        AddHat(b % 2 == 0 ? left : right, t0 + b * k_SlowBeat, b % 2 == 1 ? 0.045f : 0.02f, rng);
                }

                for (var k = 0; k < s_TitleTune.GetLength(0); k++)
                {
                    float at = s_TitleTune[k, 0] * k_SlowBeat, length = s_TitleTune[k, 2] * k_SlowBeat;
                    var note = (int)s_TitleTune[k, 1];
                    AddWhistle(middle, at, length, Note(note), 0.15f);
                    // From the second verse on, a music box plays along an octave up.
                    if (s_TitleTune[k, 0] >= 32)
                        AddBell(right, at, Math.Min(1.4f, length + 0.4f), Note(note + 12), 0.035f);
                }
            });

            for (var i = 0; i < left.Length; i++)
            {
                left[i] += middle[i] + pad[i];
                right[i] += middle[i] + wide[i];
            }
            Parallel.Invoke(() => left = Hall(left, 0), () => right = Hall(right, 23));

            var s = new float[left.Length * 2];
            for (var i = 0; i < left.Length; i++)
            {
                s[2 * i] = left[i];
                s[2 * i + 1] = right[i];
            }
            Normalize(s, 0.42f); // as loud as the music in the game
            return s;
        }

        // The title tune's notes ring past the end of the loop into its beginning, so nothing is cut off.
        static void AddWrapped(float[] s, int at, float v) => s[at % s.Length] += v;

        // A low-pass that has already heard the end of the loop when it starts.
        static void Soften(float[] s, float cutoff)
        {
            var alpha = (float)(1 - Math.Exp(-2 * Math.PI * cutoff / SampleRate));
            var y = 0f;
            for (var i = s.Length - 2000; i < s.Length; i++)
                y += alpha * (s[i] - y);
            for (var i = 0; i < s.Length; i++)
                s[i] = y += alpha * (s[i] - y);
        }

        static void Mix(float[] s, float start, float[] note, float amp)
        {
            var first = Index(start);
            for (var i = 0; i < note.Length; i++)
                AddWrapped(s, first + i, amp * note[i]);
        }

        // The strings under everything, for one ear: each ear hears them a little out of tune with the other.
        static void Strings(float[] s, float detune)
        {
            var made = new Dictionary<int, float[]>();
            for (var bar = 0; bar < k_TitleBars; bar++)
            {
                var chord = s_TitleChords[bar];
                for (var n = 1; n < chord.Length; n++)
                {
                    if (!made.TryGetValue(chord[n], out var note))
                        made[chord[n]] = note = Bowed(4.6f * k_SlowBeat, Note(chord[n]) * detune);
                    Mix(s, bar * 4 * k_SlowBeat, note, 0.05f);
                }
            }
            Soften(s, 1500f);
            Soften(s, 2200f);
        }

        // A slow bowed note: swells in and fades under the next chord.
        static float[] Bowed(float length, float hz)
        {
            var s = new float[Index(length)];
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                var swell = SmoothStep(t / 0.7f) * SmoothStep((length - t) / 0.9f);
                s[i] = swell * Saw(hz * t + 0.012f * Sine(4.6f * t));
            }
            return s;
        }

        static float[] Harp(Dictionary<int, float[]> made, int semitones)
        {
            if (made.TryGetValue(semitones, out var s))
                return s;
            var hz = Note(semitones);
            made[semitones] = s = new float[Index(1.9f)];
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                var v = Sine(hz * t) + (0.45f * Sine(2f * hz * t) + 0.18f * Sine(3f * hz * t)) * (float)Math.Exp(-t * 6f);
                s[i] = Env(t, 1.9f, 0.004f, 0.3f) * (float)Math.Exp(-t * 2.4f) * v;
            }
            return s;
        }

        // Somebody whistling on the way home: nearly a pure tone, with breath in the start and a slow wobble.
        static void AddWhistle(float[] s, float start, float length, float hz, float amp)
        {
            var first = Index(start);
            var phase = 0.0;
            for (int i = 0, end = Index(length + 0.12f); i < end; i++)
            {
                var t = i / (float)SampleRate;
                var wobble = 0.006f * Sine(5.1f * t) * SmoothStep((t - 0.25f) / 0.5f);
                phase += hz * (1f + wobble - 0.02f * (float)Math.Exp(-t * 28f)) / SampleRate;
                var c = (float)(phase - Math.Floor(phase));
                AddWrapped(s, first + i, amp * SmoothStep(t / 0.07f) * SmoothStep((length + 0.12f - t) / 0.16f)
                                         * (Sine(c) + 0.14f * Sine(2f * c) + 0.05f * Sine(3f * c)));
            }
        }

        // A warm room: echoes that lose their edge each time round. Played twice, so the loop starts with the end's echo.
        static float[] Hall(float[] dry, int spread)
        {
            int[] combs = { 1557, 1617, 1491, 1422 }, smooth = { 225, 556 };
            var wet = new float[dry.Length];
            foreach (var comb in combs)
            {
                var line = new float[comb + spread];
                var dull = 0f;
                var at = 0;
                for (var round = 0; round < 2; round++)
                    for (var i = 0; i < dry.Length; i++)
                    {
                        var echo = line[at];
                        dull = echo * 0.65f + dull * 0.35f;
                        line[at] = dry[i] + dull * 0.84f;
                        if (++at == line.Length)
                            at = 0;
                        if (round == 1)
                            wet[i] += echo * 0.25f;
                    }
            }
            foreach (var size in smooth)
            {
                var line = new float[size + spread];
                var smoothed = new float[wet.Length];
                var at = 0;
                for (var round = 0; round < 2; round++)
                    for (var i = 0; i < wet.Length; i++)
                    {
                        float echo = line[at], v = wet[i];
                        line[at] = v + echo * 0.5f;
                        if (++at == line.Length)
                            at = 0;
                        if (round == 1)
                            smoothed[i] = echo - v * 0.5f;
                    }
                wet = smoothed;
            }
            for (var i = 0; i < wet.Length; i++)
                wet[i] = dry[i] + wet[i] * 0.3f;
            return wet;
        }
    }
}
