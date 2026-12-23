using System;
using System.Collections.Generic;

namespace ProteinUnderground.Audio
{
    /// <summary>What makes one person's mumbling theirs. The same person sounds the same on every PC.</summary>
    public readonly struct MumbleVoice
    {
        /// <summary>Hz.</summary>
        public readonly float Pitch;
        /// <summary>Under 1: a big chest and a deep, dark voice. Over 1: a small, thin one.</summary>
        public readonly float Tract;
        /// <summary>Syllables per second.</summary>
        public readonly float Pace;

        public MumbleVoice(float pitch, float tract, float pace)
        {
            Pitch = Math.Clamp(pitch, 62f, 340f);
            Tract = Math.Clamp(tract, .74f, 1.34f);
            Pace = Math.Clamp(pace, 2.9f, 6.5f);
        }

        /// <param name="seed">Anything fixed about the person, so neighbours differ.</param>
        /// <param name="size">0 for no muscle, 1 for as big as protein gets you, more on steroids.</param>
        /// <param name="gruff">A beard, or anything else that sounds like gravel.</param>
        /// <param name="light">A lighter voice to begin with.</param>
        /// <param name="scrawny">Lives on lentils: high, thin and in a hurry.</param>
        public static MumbleVoice For(int seed, float size, bool gruff, bool light, bool scrawny)
        {
            // Close seeds must not give close voices.
            var mixed = unchecked((uint)seed * 2654435761u);
            mixed ^= mixed >> 15;
            var a = (mixed & 1023) / 1023f;
            var b = (mixed >> 10 & 1023) / 1023f;
            var pitch = light ? 185f + 50f * a : gruff ? 98f + 30f * a : 118f + 62f * a;
            var tract = (light ? 1.1f : gruff ? .94f : 1f) + .06f * (b - .5f);
            var pace = 4.1f + .8f * b;
            if (scrawny)
                return new MumbleVoice(215f + .45f * (pitch - 98f), tract * 1.17f, pace + .9f);
            size = Math.Clamp(size, 0f, 1.5f);
            return new MumbleVoice(pitch * (1f - .34f * size), tract * (1f - .16f * size), pace - .8f * size);
        }
    }

    /// <summary>
    /// Turns a line of text into gibberish with the rhythm of that line: a buzz through three moving resonances, one syllable for every
    /// group of vowels. Questions go up at the end, shouting is higher. No recordings, no words. The same line and voice give the same samples.
    /// </summary>
    public static class MumbleSynth
    {
        public const int Rate = 24000;
        public const float Longest = 4f;
        const float Tau = MathF.PI * 2f;
        const int Block = 24; // samples between filter updates

        enum Onset { Soft, Stop, Hiss, Hum }

        struct Syllable
        {
            public float Start, Length, Loud, Pitch;
            public float F1, F2, F3;
            public Onset Onset;
            public bool Hummed;
        }

        /// <summary>The syllables that fit in <paramref name="longest"/> seconds: how many, for tests and timing.</summary>
        public static int CountSyllables(string line, MumbleVoice voice, float longest = Longest) => Plan(line, voice, longest, out _).Count;

        static List<Syllable> Plan(string line, MumbleVoice voice, float longest, out float end)
        {
            var plan = new List<Syllable>();
            var beat = 1f / voice.Pace;
            var at = .01f;
            line ??= string.Empty;
            var sentence = 0; // index of the first syllable of this sentence
            void EndSentence(char mark)
            {
                var count = plan.Count - sentence;
                for (var k = 0; k < count; k++)
                {
                    var s = plan[sentence + k];
                    var along = count == 1 ? 1f : k / (count - 1f);
                    // Speech drifts down. A question turns up on the last two syllables.
                    s.Pitch *= 1.07f - .15f * along;
                    if (mark == '?' && k >= count - 2) s.Pitch *= k == count - 1 ? 1.42f : 1.12f;
                    if (mark == '!') { s.Pitch *= 1.13f; s.Loud *= 1.2f; }
                    if (k == count - 1) s.Length *= 1.5f;
                    plan[sentence + k] = s;
                }
                sentence = plan.Count;
            }

            var i = 0;
            while (i < line.Length && at < longest - beat * 1.5f)
            {
                var c = line[i];
                if (!char.IsLetterOrDigit(c))
                {
                    if (c is '.' or '!' or '?' && plan.Count > sentence)
                    {
                        EndSentence(c);
                        at += beat * .95f;
                    }
                    else if (c is ',' or ':' or ';') at += beat * .45f;
                    i++;
                    continue;
                }
                var from = i;
                while (i < line.Length && (char.IsLetterOrDigit(line[i]) || line[i] == '\'')) i++;
                var word = line.Substring(from, i - from);
                var shouted = word.Length > 1 && word == word.ToUpperInvariant() && word != word.ToLowerInvariant();
                var any = false;
                for (var j = 0; j < word.Length && at < longest - beat * 1.5f; j++)
                {
                    var vowel = VowelOf(word[j]);
                    if (vowel == '\0' && (any || j < word.Length - 1)) continue;
                    // The silent e, except in "the" and "me".
                    if (any && j == word.Length - 1 && char.ToLowerInvariant(word[j]) == 'e') continue;
                    var s = new Syllable
                    {
                        Start = at, Loud = (any ? .82f : 1f) * (shouted ? 1.25f : 1f),
                        Length = beat * (.86f + .28f * Wobble(plan.Count * 7 + word.Length)),
                        Pitch = (any ? .97f : 1.05f) * (.9f + .2f * Wobble(plan.Count * 13 + word[j])) * (shouted ? 1.16f : 1f),
                        Onset = j > 0 ? OnsetOf(word[j - 1]) : Onset.Soft,
                        Hummed = vowel == '\0',
                    };
                    (s.F1, s.F2, s.F3) = Mouth(vowel);
                    s.F1 *= voice.Tract;
                    s.F2 *= voice.Tract;
                    s.F3 *= voice.Tract;
                    plan.Add(s);
                    at += s.Length;
                    any = true;
                    while (j + 1 < word.Length && VowelOf(word[j + 1]) != '\0') j++;
                }
            }
            EndSentence(i < line.Length ? '.' : line.Length > 0 ? line[^1] : '.');
            end = plan.Count == 0 ? .05f : plan[^1].Start + plan[^1].Length + .04f;
            return plan;
        }

        static float Wobble(int n)
        {
            var x = unchecked((uint)n * 2246822519u);
            x ^= x >> 13;
            return (x & 255) / 255f;
        }

        static char VowelOf(char c) => char.ToLowerInvariant(c) switch
        {
            'a' or '4' or '8' => 'a', 'e' or '7' => 'e', 'i' or 'y' or '5' or '9' => 'i', 'o' or '1' => 'o', 'u' or '2' or '0' => 'u',
            '3' or '6' => 'i', _ => '\0'
        };

        static Onset OnsetOf(char c) => char.ToLowerInvariant(c) switch
        {
            'b' or 'p' or 'd' or 't' or 'g' or 'k' or 'c' or 'q' => Onset.Stop,
            's' or 'f' or 'z' or 'h' or 'x' or 'v' => Onset.Hiss,
            'm' or 'n' => Onset.Hum,
            _ => Onset.Soft
        };

        // Real vowels, pulled a little towards "uh": nobody here opens their mouth properly.
        static (float, float, float) Mouth(char vowel)
        {
            var (a, b, c) = vowel switch
            {
                'a' => (750f, 1250f, 2500f), 'e' => (490f, 1850f, 2520f), 'i' => (310f, 2150f, 2900f),
                'o' => (470f, 880f, 2430f), 'u' => (330f, 820f, 2300f), _ => (250f, 1050f, 2200f)
            };
            return (a + .18f * (500f - a), b + .18f * (1450f - b), c);
        }

        struct Resonance
        {
            float gain, b1, b2, y1, y2;

            public void Tune(float hz, float width)
            {
                var r = MathF.Exp(-MathF.PI * width / Rate);
                var turn = Tau * MathF.Min(hz, Rate * .45f) / Rate;
                b1 = 2f * r * MathF.Cos(turn);
                b2 = -r * r;
                gain = (1f - r) * MathF.Sqrt(1f - 2f * r * MathF.Cos(2f * turn) + r * r);
            }

            public float Next(float x)
            {
                var y = gain * x + b1 * y1 + b2 * y2;
                y2 = y1;
                y1 = y;
                return y;
            }
        }

        public static float[] Speak(string line, MumbleVoice voice, float longest = Longest)
        {
            var plan = Plan(line, voice, longest, out var end);
            var samples = new float[(int)(Rate * end) + 1];
            if (plan.Count == 0)
                return samples;
            var random = new Random(plan.Count * 31 + (int)voice.Pitch);
            Resonance r1 = default, r2 = default, r3 = default;
            float f1 = plan[0].F1, f2 = plan[0].F2, f3 = plan[0].F3;
            float pitch = voice.Pitch * plan[0].Pitch, phase = 0, soft = 0, muffled = 0, level = 0, hiss = 0, wantLevel = 0, wantHiss = 0, last = 0;
            var now = 0;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = i / (float)Rate;
                if (i % Block == 0)
                {
                    while (now + 1 < plan.Count && t >= plan[now + 1].Start) now++;
                    var s = plan[now];
                    var x = t - s.Start;
                    const float glide = Block / (Rate * .042f);
                    f1 += glide * (s.F1 - f1);
                    f2 += glide * (s.F2 - f2);
                    f3 += glide * (s.F3 - f3);
                    pitch += .45f * glide * (voice.Pitch * s.Pitch * (.96f + .1f * MathF.Sin(MathF.PI * Math.Clamp(x / s.Length, 0f, 1f))) - pitch);
                    r1.Tune(f1, 85f);
                    r2.Tune(f2, 115f);
                    r3.Tune(f3, 190f);
                    // The voice never stops inside a sentence: it only dips for a consonant and slides on. Silence is for full stops.
                    var pause = now + 1 >= plan.Count || plan[now + 1].Start > s.Start + s.Length + .01f;
                    var opening = MathF.Min(.05f, s.Length * .3f);
                    var closed = x < opening;
                    wantLevel = x < 0f || pause && x > s.Length - .05f ? 0f : closed ? s.Onset switch { Onset.Stop => .38f, Onset.Hiss => .45f, Onset.Hum => .65f, _ => .88f } : 1f;
                    wantLevel *= s.Loud * (s.Hummed ? .7f : 1f);
                    wantHiss = x < 0f ? 0f : s.Onset switch
                    {
                        Onset.Hiss when closed => .06f,
                        Onset.Stop when x > opening - .012f && x < opening + .008f => .05f,
                        _ => .006f
                    };
                }
                level += .0026f * (wantLevel - level);
                hiss += .006f * (wantHiss - hiss);
                var step = pitch / Rate;
                phase += step;
                if (phase >= 1f) phase -= 1f;
                // A sawtooth with its corner rounded off, or it whistles.
                var buzz = 1f - 2f * phase;
                if (phase < step) { var p = phase / step; buzz += p + p - p * p - 1f; }
                else if (phase > 1f - step) { var p = (phase - 1f) / step; buzz += p * p + p + p + 1f; }
                soft += .24f * (buzz - soft);
                var noise = (float)random.NextDouble() * 2f - 1f;
                var source = soft * level + noise * .05f * level;
                var v = r1.Next(source) + .62f * r2.Next(source) + .3f * r3.Next(source) + .1f * soft * level;
                v += (noise - last) * .5f * hiss;
                last = noise;
                // Through a scarf.
                muffled += .52f * (v - muffled);
                samples[i] = muffled * MathF.Min(1f, i / 200f) * MathF.Min(1f, (samples.Length - 1 - i) / 400f);
            }
            SoundSynth.Normalize(samples, .7f);
            return samples;
        }
    }
}
