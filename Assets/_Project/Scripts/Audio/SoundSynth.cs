using System;
using System.IO;

namespace ProteinUnderground.Audio
{
    /// <summary>
    /// Synthesises the greybox sound effects and music from scratch (oscillators, noise, envelopes and a
    /// state-variable filter), so every sound in the game is our own and licence-free. Plain C#: the Editor
    /// setup writes the results to .wav files, and Edit Mode tests check them. Deterministic: the same id
    /// always gives the same samples.
    /// </summary>
    public static partial class SoundSynth
    {
        public const int SampleRate = 44100;

        /// <summary>Music for the Music bus: 24 bars at 96 BPM, exactly one minute, loops seamlessly.</summary>
        public const float MusicSeconds = 60f;

        public static float[] Generate(SoundId id)
        {
            float[] s = id switch
            {
                SoundId.PhoneBuzz => PhoneBuzz(),
                SoundId.Doorbell => Doorbell(),
                SoundId.Shutter => Shutter(),
                SoundId.RadioCrackle => RadioCrackle(),
                SoundId.TextPing => TextPing(),
                SoundId.CashIn => CashIn(),
                SoundId.CashOut => CashOut(),
                SoundId.DealFailed => DealFailed(),
                SoundId.SearchDrumroll => Drumroll(),
                SoundId.SearchClean => TaDa(),
                SoundId.SearchCaught => SadTrombone(),
                SoundId.Arrested => Siren(),
                SoundId.Whistle => Whistle(),
                SoundId.CurfewSiren => CurfewSiren(),
                SoundId.DayEnd => DayEnd(),
                SoundId.Broadcast => Fanfare(),
                SoundId.UiClick => UiClick(),
                SoundId.PackTape => PackTape(),
                SoundId.GymGrunt => Grunt(),
                SoundId.OfficerHalt => Halt(),
                SoundId.MusicLoop => MusicLoop(),
                SoundId.TvJingle => TvJingle(),
                SoundId.Glug => Glug(),
                SoundId.BlenderLoop => BlenderLoop(),
                SoundId.Knock => Knock(),
                SoundId.BoxSmash => BoxSmash(),
                _ => new float[SampleRate / 10],
            };
            if (!IsLoop(id))
                FadeEdges(s, 0.004f);
            Normalize(s, PeakFor(id));
            return s;
        }

        /// <summary>Sounds that loop: no edge fades, so the end joins the start.</summary>
        public static bool IsLoop(SoundId id) => id == SoundId.MusicLoop || id == SoundId.SearchDrumroll || id == SoundId.BlenderLoop;

        static float PeakFor(SoundId id) => id switch
        {
            SoundId.UiClick => 0.5f,
            SoundId.MusicLoop => 0.7f,
            _ => 0.89f,
        };

        // ================================================================ recipes

        static float[] Doorbell()
        {
            var s = Buffer(1.6f);
            AddBell(s, 0f, .9f, 784f, .52f);
            AddBell(s, .42f, 1.15f, 622f, .48f);
            return s;
        }

        static float[] PhoneBuzz()
        {
            // "Bzz-bzz": two short pulses of a phone's vibration motor. Soft rounded tones (no square wave: that sounds like a
            // wrong-answer buzzer) that spin up and run down, with a few overtones so small laptop speakers still carry it.
            const float length = 0.2f, spinUp = 0.03f, runDown = 0.09f;
            var s = Buffer(0.52f);
            for (var pulse = 0; pulse < 2; pulse++)
            {
                var first = Index(pulse * 0.29f);
                var phase = 0.0;
                for (int i = first, end = Index(pulse * 0.29f + length); i < end && i < s.Length; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    var power = SmoothStep(t / spinUp) * SmoothStep((length - t) / runDown);
                    phase += Lerp(120f, 168f, power) / SampleRate;
                    var c = (float)phase;
                    var tone = Sine(c) + 0.5f * Sine(2f * c) + 0.25f * Sine(3f * c) + 0.1f * Sine(4f * c);
                    s[i] += tone * power * (0.9f + 0.1f * Sine(28f * t));
                }
            }
            return s;
        }

        static float[] TextPing()
        {
            var s = Buffer(0.32f);
            AddTone(s, 0f, 0.16f, 1318.5f, 0.5f, Wave.Sine, 0.08f);
            AddTone(s, 0.09f, 0.22f, 1760f, 0.5f, Wave.Sine, 0.1f);
            return s;
        }

        static float[] CashIn()
        {
            // "Cha-ching": a metallic drawer clank, then a bright two-note bell.
            var s = Buffer(1.1f);
            var rng = new Random(7);
            for (var i = 0; i < Index(0.09f); i++)
            {
                var t = i / (float)SampleRate;
                var e = (float)Math.Exp(-t * 45f);
                s[i] += 0.5f * Noise(rng) * e;
                s[i] += 0.3f * (Sine(2400f * t) + Sine(3170f * t) + Sine(4230f * t)) * e;
            }
            AddBell(s, 0.12f, 0.95f, 1568f, 0.55f);
            AddBell(s, 0.12f, 0.95f, 2093f, 0.45f);
            AddBell(s, 0.2f, 0.85f, 2637f, 0.3f);
            return s;
        }

        static float[] CashOut()
        {
            // Money leaving: a soft note sliding down from 700 to 330 Hz, and one small coin.
            var s = Buffer(0.35f);
            var phase = 0.0;
            for (var i = 0; i < Index(0.2f); i++)
            {
                var t = i / (float)SampleRate;
                phase += Lerp(700f, 330f, t / 0.18f) / SampleRate;
                s[i] += 0.5f * (Sine((float)phase) + 0.2f * Sine(2f * (float)phase)) * Env(t, 0.2f, 0.008f, 0.08f);
            }
            AddBell(s, 0.14f, 0.2f, 2300f, 0.14f);
            return s;
        }

        static float[] DealFailed()
        {
            // "Uh-uh": two soft low notes, the second one lower. Rounded tones, so hearing it often isn't a punishment.
            var s = Buffer(0.42f);
            float[] at = { 0f, 0.17f }, notes = { 233f, 175f }, lengths = { 0.14f, 0.24f };
            for (var n = 0; n < at.Length; n++)
            {
                AddTone(s, at[n], lengths[n], notes[n], 0.5f, Wave.Triangle, 0.08f);
                AddTone(s, at[n], lengths[n], notes[n] * 2f, 0.28f, Wave.Sine, 0.08f);
                AddTone(s, at[n], lengths[n], notes[n] * 3f, 0.12f, Wave.Sine, 0.08f);
            }
            return LowPass(s, 1500f);
        }

        static float[] Drumroll()
        {
            // A 2-second snare roll that loops: 48 strokes, each a noise burst with a body tone.
            var s = Buffer(2f);
            var rng = new Random(11);
            const int strokes = 48;
            var stroke = s.Length / strokes;
            for (var k = 0; k < strokes; k++)
            {
                var amp = 0.55f + 0.25f * (float)rng.NextDouble() + (k % 2 == 0 ? 0.15f : 0f);
                for (var j = 0; j < stroke; j++)
                {
                    var t = j / (float)SampleRate;
                    var e = (float)Math.Exp(-t * 60f);
                    s[k * stroke + j] += amp * (0.7f * Noise(rng) + 0.3f * Sine(190f * t)) * e;
                }
            }
            return BandPass(s, 2500f, 0.9f);
        }

        static float[] TaDa()
        {
            var s = Buffer(1.0f);
            AddBrass(s, 0f, 0.14f, new[] { 523.25f, 659.25f, 783.99f }, 0.35f);
            AddBrass(s, 0.17f, 0.8f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.35f);
            return s;
        }

        static float[] SadTrombone()
        {
            // "Wah wah wah waaah": four falling notes, the last one wobbling.
            var s = Buffer(2.2f);
            var notes = new[] { 392f, 370f, 349.2f, 329.6f };
            var starts = new[] { 0f, 0.38f, 0.76f, 1.14f };
            var lengths = new[] { 0.34f, 0.34f, 0.34f, 1.0f };
            for (var n = 0; n < notes.Length; n++)
            {
                var phase = 0.0;
                for (int i = Index(starts[n]), end = Index(starts[n] + lengths[n]); i < end && i < s.Length; i++)
                {
                    var t = (i - Index(starts[n])) / (float)SampleRate;
                    var wobble = n == notes.Length - 1 ? 1f + 0.03f * (float)Math.Sin(2 * Math.PI * 6f * t) : 1f;
                    var bend = n == notes.Length - 1 ? 1f - 0.04f * Math.Min(1f, t / lengths[n]) : 1f;
                    phase += notes[n] * wobble * bend / SampleRate;
                    s[i] += 0.5f * Saw((float)phase) * Env(t, lengths[n], 0.03f, 0.12f);
                }
            }
            return LowPass(s, 1300f);
        }

        static float[] Siren()
        {
            // A police siren a street away: two slow rounded wails, without the piercing edge.
            var s = Buffer(1.7f);
            var phase = 0.0;
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                var f = 720f + 180f * (float)Math.Sin(2 * Math.PI * 1.25f * t - Math.PI / 2);
                phase += f / SampleRate;
                var c = (float)phase;
                s[i] = (0.6f * Sine(c) + 0.16f * Sine(2f * c) + 0.08f * Sine(3f * c)) * Env(t, 1.7f, 0.12f, 0.5f);
            }
            return LowPass(s, 1800f);
        }

        static float[] Whistle()
        {
            // A police whistle: a short and a longer blast. Two close tones beat against each other and the pea trills them, a bit
            // lower than a real one so it cuts through without hurting.
            var s = Buffer(0.62f);
            var rng = new Random(3);
            double high = 0.0, low = 0.0;
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                var blast = t < 0.16f ? Env(t, 0.16f, 0.02f, 0.05f) : t > 0.23f ? Env(t - 0.23f, 0.37f, 0.02f, 0.16f) : 0f;
                var pea = Sine(34f * t);
                high += (2080f + 90f * pea) / SampleRate;
                low += (1760f + 70f * pea) / SampleRate;
                s[i] = blast * (0.85f + 0.15f * pea) * (0.45f * Sine((float)high) + 0.35f * Sine((float)low) + 0.06f * Noise(rng));
            }
            return LowPass(s, 3500f);
        }

        static float[] CurfewSiren()
        {
            // An air-raid siren winding up, holding and winding down.
            var s = Buffer(3.6f);
            var phase = 0.0;
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                var wind = t < 1.4f ? t / 1.4f : t < 2.4f ? 1f : 1f - (t - 2.4f) / 1.2f;
                var f = Lerp(180f, 640f, SmoothStep(wind));
                phase += f / SampleRate;
                s[i] = (0.5f * Saw((float)phase) + 0.3f * Sine((float)phase * 2f)) * Env(t, 3.6f, 0.3f, 0.6f);
            }
            return LowPass(s, 1600f);
        }

        static float[] DayEnd()
        {
            // A music-box arpeggio: home time.
            var s = Buffer(1.8f);
            var notes = new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
            for (var n = 0; n < notes.Length; n++)
                AddBell(s, n * 0.16f, 1.1f, notes[n], 0.4f);
            return s;
        }

        static float[] Fanfare()
        {
            // The Ministry's fanfare: ta-ta-taaa.
            var s = Buffer(1.6f);
            AddBrass(s, 0f, 0.12f, new[] { 392f, 493.9f }, 0.4f);
            AddBrass(s, 0.16f, 0.12f, new[] { 392f, 493.9f }, 0.4f);
            AddBrass(s, 0.32f, 1.1f, new[] { 523.25f, 659.25f, 783.99f }, 0.4f);
            return s;
        }

        static float[] UiClick()
        {
            var s = Buffer(0.05f);
            AddTone(s, 0f, 0.04f, 1900f, 0.6f, Wave.Sine, 0.03f);
            return s;
        }

        static float[] PackTape()
        {
            // Parcel tape pulled off the roll: band-passed noise with a stuttering grain.
            var s = Buffer(0.55f);
            var rng = new Random(5);
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                var grain = 0.6f + 0.4f * Square(70f * t + 0.3f * (float)rng.NextDouble());
                s[i] = Noise(rng) * grain * Env(t, 0.55f, 0.02f, 0.12f);
            }
            return BandPass(s, 3200f, 1.4f);
        }

        static float[] Shutter()
        {
            // The fake "ka-chick" of a phone camera: two crisp clicks of noise, the second a little lower.
            var s = Buffer(0.22f);
            var random = new Random(41);
            float[] at = { 0.005f, 0.085f };
            for (var k = 0; k < at.Length; k++)
            {
                var first = Index(at[k]);
                for (var i = first; i < s.Length; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    var noise = (float)(random.NextDouble() * 2.0 - 1.0) * (float)Math.Exp(-t * (k == 0 ? 160f : 95f));
                    var body = Sine((k == 0 ? 2100f : 1350f) * t) * (float)Math.Exp(-t * 130f);
                    s[i] += 0.7f * noise + 0.5f * body;
                }
            }
            return s;
        }

        static float[] RadioCrackle()
        {
            // A click of the button, a burst of static with somebody mumbling in it, and the beep at the end.
            var s = Buffer(0.95f);
            var random = new Random(53);
            for (var i = 0; i < Index(0.68f); i++)
            {
                var t = i / (float)SampleRate;
                var noise = (float)(random.NextDouble() * 2.0 - 1.0);
                var words = 0.35f + 0.65f * Math.Abs(Sine(3.4f * t) * Sine(7.3f * t + 0.2f));
                s[i] += (0.32f * noise + 0.3f * Square((165f + 40f * Sine(2.3f * t)) * t) * words) * Env(t, 0.68f, 0.005f, 0.03f);
            }
            AddTone(s, 0.72f, 0.16f, 1180f, 0.4f, Wave.Sine, 0.03f);
            return LowPass(s, 2600f);
        }

        static float[] Knock()
        {
            // Three knuckle raps on a wooden front door: a hollow thump, and enough woody middle that small speakers carry it.
            var s = Buffer(0.7f);
            float[] at = { 0.01f, 0.2f, 0.39f };
            for (var k = 0; k < at.Length; k++)
            {
                var first = Index(at[k]);
                var amp = k == 2 ? 1f : 0.8f;
                for (var i = first; i < s.Length && i < first + Index(0.25f); i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    var body = 0.6f * Sine(125f * t) * (float)Math.Exp(-t * 28f) + 0.55f * Sine(236f * t) * (float)Math.Exp(-t * 32f);
                    var wood = (0.85f * Sine(430f * t) + 0.6f * Sine(745f * t)) * (float)Math.Exp(-t * 42f)
                               + 0.3f * Sine(1290f * t) * (float)Math.Exp(-t * 90f);
                    s[i] += amp * Math.Min(1f, t / 0.0015f) * (body + wood);
                }
            }
            return s;
        }

        static float[] BoxSmash()
        {
            // A tin snitch box caved in: a crunch and a dull clang, then bits of it rattling on the pavement.
            var s = Buffer(0.85f);
            var rng = new Random(61);
            for (var i = 0; i < Index(0.3f); i++)
            {
                var t = i / (float)SampleRate;
                s[i] += 0.8f * Noise(rng) * (float)Math.Exp(-t * 26f) + 0.8f * Sine(118f * t) * (float)Math.Exp(-t * 20f);
            }
            s = LowPass(s, 1500f);
            float[] at = { 0f, 0.21f, 0.33f, 0.43f, 0.5f }, pitch = { 1f, 1.7f, 1.45f, 1.9f, 1.6f }, amp = { 0.5f, 0.2f, 0.16f, 0.1f, 0.07f };
            for (var k = 0; k < at.Length; k++)
            {
                var first = Index(at[k]);
                for (var i = first; i < s.Length; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    var f = 410f * pitch[k];
                    var clang = Sine(f * t) + 0.7f * Sine(f * 1.53f * t) + 0.4f * Sine(f * 2.31f * t);
                    s[i] += amp[k] * clang * Math.Min(1f, t / 0.001f) * (float)Math.Exp(-t * (k == 0 ? 13f : 34f));
                }
            }
            return s;
        }

        static float[] Glug()
        {
            // Oat milk down the drain: bubbles that each pop upward in pitch, over a soft gurgling wash.
            var s = Buffer(0.9f);
            var rng = new Random(11);
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                s[i] = Noise(rng) * 0.12f * Env(t, 0.9f, 0.05f, 0.3f);
            }
            s = BandPass(s, 600f, 1.2f);
            float[] at = { 0.02f, 0.16f, 0.27f, 0.41f, 0.5f, 0.63f, 0.74f };
            for (var b = 0; b < at.Length; b++)
            {
                var first = Index(at[b]);
                var length = 0.07f + 0.02f * (b % 3);
                var f0 = 180f + 40f * (b % 4);
                var phase = 0f;
                for (int i = first, end = Index(at[b] + length); i < end && i < s.Length; i++)
                {
                    var t = (i - first) / (float)SampleRate;
                    phase += (f0 * (1f + 2.2f * t / length)) / SampleRate; // a bubble rises in pitch as it collapses
                    s[i] += 0.7f * Sine(phase) * Env(t, length, 0.004f, 0.03f);
                }
            }
            return s;
        }

        static float[] BlenderLoop()
        {
            // A cheap motor under load: a buzzing saw with a wobble, and the rush of liquid. Two seconds that loop: the tones fit
            // a whole number of cycles, and the noise's tail is faded into its start.
            const float seconds = 2f, overlap = 0.2f;
            var s = Buffer(seconds);
            var rng = new Random(23);
            var wash = Buffer(seconds + overlap);
            for (var i = 0; i < wash.Length; i++)
                wash[i] = Noise(rng);
            wash = BandPass(wash, 1900f, 0.9f);
            var tail = Index(overlap);
            for (var i = 0; i < s.Length; i++)
            {
                var t = i / (float)SampleRate;
                var w = wash[i];
                if (i < tail)
                    w = w * (i / (float)tail) + wash[s.Length + i] * (1f - i / (float)tail);
                var wobble = 0.8f + 0.2f * Sine(7f * t);
                s[i] = (0.4f * Saw(112f * t) + 0.22f * Saw(225f * t) + 0.16f * Sine(898f * t)) * wobble + 0.5f * w;
            }
            return s;
        }

        static float[] Grunt() => Voice(0.45f, 150f, 105f, 650f, 1080f);

        static float[] Halt() => Voice(0.38f, 210f, 170f, 730f, 1090f);

        static float[] MusicLoop()
        {
            // A sneaky minor groove that goes somewhere: six sections of 4 bars at 96 BPM, one minute before it repeats.
            // Groove, melody, chords, a breakdown without drums, the second melody, and a turnaround back to the start.
            var s = Buffer(MusicSeconds);
            var bass = Buffer(MusicSeconds);
            Tune(s, s, bass);
            for (var i = 0; i < s.Length; i++)
                s[i] += bass[i];
            return s;
        }

        const float k_Beat = 60f / 96f, k_Swing = 0.58f;

        // Roots in semitones from A, one per bar; major bars get a major third.
        static readonly int[] s_Roots = { 0, 0, 5, 0,   0, 0, 5, 7,   -4, -2, 0, 0,   5, 5, 0, 0,   0, 0, -4, -2,   5, 0, 7, 7 };
        static readonly bool[] s_Major = { false, false, false, false,   false, false, false, true,   true, true, false, false,
                                         false, false, false, false,   false, false, true, true,   false, false, true, true };

        // A root in the bass octave: E2 (82 Hz) to D3 (147 Hz).
        static int Low(int fromA) => (fromA > 5 ? fromA - 12 : fromA) - 24;

        /// <summary>The tune in three parts, so <see cref="ReactiveMusic"/> can fade them. MusicLoop is their sum.</summary>
        static void Tune(float[] drums, float[] s, float[] bass)
        {
            var rng = new Random(21);
            // Bass, per beat: the root and its fifth only, so it never argues with the chords or the melody.
            int[] walk = { 0, 0, 7, 0 }, walkBack = { 0, 7, 0, 7 };

            for (var bar = 0; bar < s_Roots.Length; bar++)
            {
                var section = bar / 4;
                var breakdown = section == 3;
                var fill = bar % 4 == 3;
                for (var b = 0; b < 4; b++)
                {
                    var t0 = (bar * 4 + b) * k_Beat;
                    var off = t0 + k_Swing * k_Beat;
                    if (!breakdown)
                    {
                        if (b % 2 == 0 || fill)
                            AddKick(drums, t0, b == 0 ? 0.85f : 0.6f);
                        AddHat(drums, off, 0.16f, rng);
                        if (b % 2 == 1)
                            AddHat(drums, t0, 0.22f, rng);
                    }
                    if (b % 2 == 1)
                        AddTone(drums, t0, 0.03f, 1500f, breakdown ? 0.07f : 0.11f, Wave.Sine, 0.02f);

                    // Bass: one round plucked note per beat and a soft pickup into the next bar; long notes in the breakdown.
                    var root = Low(s_Roots[bar]);
                    if (breakdown)
                    {
                        if (b % 2 == 0)
                            AddBass(bass, t0, k_Beat * 1.9f, Note(root + (b == 0 ? 0 : 7)), 0.42f, 1.2f);
                    }
                    else
                    {
                        AddBass(bass, t0, k_Beat * (b == 3 ? k_Swing : 0.95f), Note(root + (fill ? walkBack : walk)[b]), b == 0 ? 0.5f : 0.42f, 3.2f);
                        if (b == 3)
                            AddBass(bass, off, k_Beat * (1f - k_Swing) * 0.95f, Note(root), 0.28f, 3.2f);
                    }

                    // Short chords off the beat, from the third section on.
                    if (section >= 2 && b % 2 == 1)
                        foreach (var n in new[] { 0, s_Major[bar] ? 4 : 3, 7 })
                            AddTone(s, off, breakdown ? 0.3f : 0.14f, Note(Low(s_Roots[bar]) + 24 + n), 0.04f, Wave.Triangle, 0.1f);
                }
            }
            // The melodies: beat within the section, semitones from A4, length in beats.
            float[,] first = { { 0, 0, .5f }, { 1, 3, .5f }, { 1.58f, 5, .4f }, { 2, 7, 1.4f }, { 5, 5, .5f }, { 5.58f, 3, .4f }, { 6, 0, 1.4f },
                               { 8, 5, .5f }, { 9, 8, .5f }, { 9.58f, 7, .4f }, { 10, 5, 1.4f }, { 12, 7, .5f }, { 13, 2, .5f }, { 14, -1, 1.5f } };
            float[,] sparse = { { 0, 5, 1.5f }, { 2.58f, 8, 1.2f }, { 6, 7, 1.5f }, { 8, 3, 1.5f }, { 10.58f, 7, 1.2f }, { 14, 0, 1.5f } };
            float[,] second = { { 0, 12, .5f }, { .58f, 10, .4f }, { 1, 7, 1f }, { 3, 7, .5f }, { 3.58f, 10, .4f }, { 4, 12, 1.4f }, { 6.58f, 10, .4f },
                                { 7, 7, .8f }, { 8, 8, .5f }, { 8.58f, 7, .4f }, { 9, 3, 1.4f }, { 12, 5, .5f }, { 12.58f, 7, .4f }, { 13, 10, 1.6f } };
            float[,] home = { { 0, 5, .5f }, { 1, 8, 1f }, { 4, 3, .5f }, { 5, 7, 1f }, { 8, 11, .8f }, { 9.58f, 7, .4f }, { 10, 5, 1.4f }, { 13, 2, .5f }, { 14, -1, 1.2f } };
            AddMelody(s, first, 16, 0.12f, false);
            AddMelody(s, sparse, 48, 0.1f, true);
            AddMelody(s, second, 64, 0.11f, false);
            AddMelody(s, home, 80, 0.11f, false);

            // An upright-ish pluck: a sine that dies away, with two quiet overtones that die sooner and let small speakers follow it.
            static void AddBass(float[] s, float start, float length, float hz, float amp, float decay)
            {
                var from = Index(start);
                for (int i = from, end = Index(start + length); i < end && i < s.Length; i++)
                {
                    var t = (i - from) / (float)SampleRate;
                    var overtones = 0.35f * Sine(2f * hz * t) + 0.12f * Sine(3f * hz * t);
                    s[i] += amp * Env(t, length, 0.012f, 0.07f) * (float)Math.Exp(-t * decay) * (Sine(hz * t) + overtones * (float)Math.Exp(-t * 4f));
                }
            }

            static void AddMelody(float[] s, float[,] notes, int startBeat, float amp, bool bells)
            {
                for (var k = 0; k < notes.GetLength(0); k++)
                {
                    float at = (startBeat + notes[k, 0]) * k_Beat, length = notes[k, 2] * k_Beat, hz = Note((int)notes[k, 1]);
                    if (bells)
                        AddBell(s, at, length, hz, amp * 1.4f);
                    else
                        AddTone(s, at, length, hz, amp, Wave.Triangle, Math.Min(0.15f, length * 0.6f));
                }
            }
        }

        static float[] TvJingle()
        {
            // "MEAT IS DE-FEAT!": a chirpy state-TV ident with a glockenspiel on top.
            var s = Buffer(2.1f);
            var melody = new[] { 659.25f, 659.25f, 783.99f, 659.25f, 523.25f };
            var starts = new[] { 0f, 0.22f, 0.44f, 0.66f, 0.9f };
            var lengths = new[] { 0.18f, 0.18f, 0.18f, 0.2f, 0.7f };
            for (var n = 0; n < melody.Length; n++)
            {
                AddTone(s, starts[n], lengths[n], melody[n], 0.3f, Wave.Square, 0.08f);
                AddBell(s, starts[n], 0.5f, melody[n] * 2f, 0.2f);
            }
            AddBrass(s, 1.65f, 0.4f, new[] { 523.25f, 659.25f, 783.99f }, 0.25f);
            return LowPass(s, 5000f);
        }

        // ================================================================ building blocks

        enum Wave { Sine, Square, Saw, Triangle }

        static float[] Buffer(float seconds) => new float[Index(seconds)];

        static int Index(float seconds) => (int)Math.Round(seconds * SampleRate);

        static float Sine(float cycles) => (float)Math.Sin(2 * Math.PI * cycles);

        static float Square(float cycles) => cycles - Math.Floor(cycles) < 0.5 ? 1f : -1f;

        static float Saw(float cycles) => (float)(2 * (cycles - Math.Floor(cycles)) - 1);

        static float Triangle(float cycles) => 1f - 4f * Math.Abs(Saw(cycles) * 0.5f);

        static float Noise(Random rng) => (float)(rng.NextDouble() * 2 - 1);

        static float Lerp(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));

        static float SmoothStep(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Frequency of the note this many semitones above A4.</summary>
        static float Note(int semitones) => 440f * (float)Math.Pow(2.0, semitones / 12.0);

        /// <summary>Linear attack, flat, linear release.</summary>
        static float Env(float t, float length, float attack, float release)
        {
            if (t < 0f || t > length)
                return 0f;
            if (t < attack)
                return t / attack;
            if (t > length - release)
                return Math.Max(0f, (length - t) / release);
            return 1f;
        }

        static float Osc(Wave wave, float cycles) => wave switch
        {
            Wave.Square => Square(cycles),
            Wave.Saw => Saw(cycles),
            Wave.Triangle => Triangle(cycles),
            _ => Sine(cycles),
        };

        static void AddTone(float[] s, float start, float length, float frequency, float amp, Wave wave, float release)
        {
            var first = Index(start);
            for (int i = first, end = Index(start + length); i < end && i < s.Length; i++)
            {
                var t = (i - first) / (float)SampleRate;
                s[i] += amp * Osc(wave, frequency * t) * Env(t, length, 0.005f, release);
            }
        }

        static void AddBell(float[] s, float start, float length, float frequency, float amp)
        {
            var first = Index(start);
            for (int i = first, end = Index(start + length); i < end && i < s.Length; i++)
            {
                var t = (i - first) / (float)SampleRate;
                var e = (float)Math.Exp(-t * 5f) * Env(t, length, 0.002f, 0.05f);
                s[i] += amp * e * (Sine(frequency * t) + 0.35f * Sine(frequency * 2.76f * t) * (float)Math.Exp(-t * 9f));
            }
        }

        static void AddBrass(float[] s, float start, float length, float[] chord, float amp)
        {
            var part = Buffer(length + 0.01f);
            foreach (var f in chord)
                AddTone(part, 0f, length, f, amp / chord.Length * 1.6f, Wave.Saw, Math.Min(0.15f, length / 3f));
            part = LowPass(part, 2600f);
            var first = Index(start);
            for (var i = 0; i < part.Length && first + i < s.Length; i++)
                s[first + i] += part[i];
        }

        static void AddKick(float[] s, float start, float amp)
        {
            var first = Index(start);
            var phase = 0.0;
            for (int i = first, end = Index(start + 0.25f); i < end && i < s.Length; i++)
            {
                var t = (i - first) / (float)SampleRate;
                phase += (45f + 75f * Math.Exp(-t * 30f)) / SampleRate;
                s[i] += amp * Sine((float)phase) * (float)Math.Exp(-t * 14f);
            }
        }

        static void AddHat(float[] s, float start, float amp, Random rng)
        {
            var first = Index(start);
            var hp = 0f;
            var last = 0f;
            for (int i = first, end = Index(start + 0.05f); i < end && i < s.Length; i++)
            {
                var t = (i - first) / (float)SampleRate;
                var n = Noise(rng);
                hp = 0.9f * (hp + n - last); // crude high-pass
                last = n;
                s[i] += amp * hp * (float)Math.Exp(-t * 80f);
            }
        }

        /// <summary>A short shout: a falling sawtooth through two vowel formants.</summary>
        static float[] Voice(float length, float fromHz, float toHz, float formant1, float formant2)
        {
            var source = Buffer(length);
            var phase = 0.0;
            for (var i = 0; i < source.Length; i++)
            {
                var t = i / (float)SampleRate;
                phase += Lerp(fromHz, toHz, t / length) / SampleRate;
                source[i] = Saw((float)phase) * Env(t, length, 0.02f, 0.12f);
            }
            var a = BandPass((float[])source.Clone(), formant1, 3f);
            var b = BandPass(source, formant2, 4f);
            for (var i = 0; i < a.Length; i++)
                a[i] = a[i] + 0.6f * b[i];
            return a;
        }

        static float[] LowPass(float[] s, float cutoff)
        {
            var alpha = (float)(1 - Math.Exp(-2 * Math.PI * cutoff / SampleRate));
            var y = 0f;
            for (var i = 0; i < s.Length; i++)
            {
                y += alpha * (s[i] - y);
                s[i] = y;
            }
            return s;
        }

        /// <summary>Chamberlin state-variable filter, band-pass output. Higher q is narrower.</summary>
        static float[] BandPass(float[] s, float centre, float q)
        {
            var f = (float)(2 * Math.Sin(Math.PI * Math.Min(centre, SampleRate / 6f) / SampleRate));
            var damping = 1f / Math.Max(0.5f, q);
            float low = 0f, band = 0f;
            for (var i = 0; i < s.Length; i++)
            {
                low += f * band;
                var high = s[i] - low - damping * band;
                band += f * high;
                s[i] = band;
            }
            return s;
        }

        static void FadeEdges(float[] s, float seconds)
        {
            var n = Math.Min(Index(seconds), s.Length / 2);
            for (var i = 0; i < n; i++)
            {
                var g = i / (float)n;
                s[i] *= g;
                s[s.Length - 1 - i] *= g;
            }
        }

        public static void Normalize(float[] s, float peak)
        {
            var max = 0f;
            foreach (var v in s)
                max = Math.Max(max, Math.Abs(v));
            if (max < 1e-6f)
                return;
            var gain = peak / max;
            for (var i = 0; i < s.Length; i++)
                s[i] *= gain;
        }

        // ================================================================ .wav

        /// <summary>16-bit mono PCM .wav bytes.</summary>
        public static byte[] ToWav(float[] samples, int sampleRate = SampleRate)
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            var dataBytes = samples.Length * 2;
            w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
            w.Write(36 + dataBytes);
            w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
            w.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            w.Write(16);
            w.Write((short)1); // PCM
            w.Write((short)1); // mono
            w.Write(sampleRate);
            w.Write(sampleRate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
            w.Write(dataBytes);
            foreach (var v in samples)
                w.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, v)) * short.MaxValue));
            w.Flush();
            return stream.ToArray();
        }
    }
}
