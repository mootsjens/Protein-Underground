using System;
using NUnit.Framework;
using ProteinUnderground.Audio;

namespace ProteinUnderground.Tests
{
    public class ReactiveMusicTests
    {
        static short[][] s_Layers;

        [OneTimeSetUp]
        public void Synthesise() => s_Layers ??= SoundSynth.MusicLayers();

        static float[] Play(ReactiveMusic music, float seconds)
        {
            var samples = new float[(int)(seconds * ReactiveMusic.Rate)];
            music.Render(samples);
            return samples;
        }

        static double Loudness(float[] samples, float from = 0f)
        {
            var sum = 0.0;
            var first = (int)(from * ReactiveMusic.Rate);
            for (var i = first; i < samples.Length; i++)
                sum += samples[i] * samples[i];
            return Math.Sqrt(sum / (samples.Length - first));
        }

        [Test]
        public void EveryLayer_LoopsInStepWithTheTune()
        {
            var bar = (int)Math.Round(4 * SoundSynth.BeatSeconds * ReactiveMusic.Rate);
            foreach (MusicLayer layer in Enum.GetValues(typeof(MusicLayer)))
            {
                if (layer == MusicLayer.Escape)
                    continue;
                var length = s_Layers[(int)layer].Length;
                Assert.AreEqual(0, s_Layers[0].Length % length, $"{layer} drifts");
                Assert.IsTrue(length % bar == 0 || bar % length == 0, $"{layer} isn't whole bars");
            }
        }

        [Test]
        public void ByDay_WithNobodyAround_ItIsTheTuneUnchanged()
        {
            var music = new ReactiveMusic(s_Layers);
            Play(music, 60f); // past the fade-in, back to the first bar
            var heard = Play(music, 60f);
            var tune = SoundSynth.Generate(SoundId.MusicLoop);
            for (var i = 0; i < tune.Length; i++)
                if (Math.Abs(tune[i] - heard[i]) > 0.001f)
                    Assert.Fail($"Differs at {i / (float)ReactiveMusic.Rate:0.00} s");
        }

        [Test]
        public void NoSituation_EverClips()
        {
            foreach (var night in new[] { 0f, 1f })
                foreach (var threat in new[] { 0f, 0.12f, 0.5f, 1f })
                    foreach (var hidden in new[] { false, true })
                    {
                        var music = new ReactiveMusic(s_Layers) { Night = night, Threat = threat, Hidden = hidden };
                        var loudest = 0f;
                        foreach (var v in Play(music, 60f))
                            loudest = Math.Max(loudest, Math.Abs(v));
                        Assert.That(loudest, Is.InRange(0.1f, 0.95f), $"night {night}, threat {threat}, hidden {hidden}");
                    }
        }

        [Test]
        public void DrumsBuild_AsTheOfficerComesCloser()
        {
            float Drums(float distance)
            {
                var threat = MusicRules.Threat(distance, false);
                return ReactiveMusic.Gain(MusicLayer.ChaseLow, 0f, threat, false) + ReactiveMusic.Gain(MusicLayer.ChaseHigh, 0f, threat, false);
            }
            Assert.Greater(Drums(20f), Drums(28f));
            Assert.Greater(Drums(10f), Drums(20f));
            Assert.Greater(Drums(4f), Drums(10f));
            Assert.Less(MusicRules.Threat(10f, true), MusicRules.Threat(10f, false));
            Assert.AreEqual(0f, ReactiveMusic.Gain(MusicLayer.Tune, 0f, MusicRules.Threat(30f, false), false), 1e-4f);
        }

        [Test]
        public void Hiding_LeavesOnlyTheHeart_AndItRacesWhenHeIsClose()
        {
            foreach (MusicLayer layer in Enum.GetValues(typeof(MusicLayer)))
                if (layer != MusicLayer.HeartSlow && layer != MusicLayer.HeartFast)
                    Assert.AreEqual(0f, ReactiveMusic.Gain(layer, 1f, 1f, true), layer.ToString());
            Assert.AreEqual(1f, ReactiveMusic.Gain(MusicLayer.HeartSlow, 0f, 0f, true));
            Assert.AreEqual(0f, ReactiveMusic.Gain(MusicLayer.HeartFast, 0f, MusicRules.Threat(30f, true), true));
            Assert.AreEqual(1f, ReactiveMusic.Gain(MusicLayer.HeartFast, 0f, MusicRules.Threat(4f, true), true));
        }

        [Test]
        public void EscapeTune_TakesOver_ThenTheMusicStartsFromTheTop()
        {
            var music = new ReactiveMusic(s_Layers);
            Play(music, 10f); // ends on a beat, so the tune starts one beat later
            music.PlayEscape();
            Play(music, SoundSynth.BeatSeconds * (1 + SoundSynth.EscapeBeats) + 1f); // and its last note has rung out
            var after = Play(music, 5f);
            var tune = SoundSynth.Generate(SoundId.MusicLoop);
            for (var i = 0; i < after.Length; i++)
                Assert.AreEqual(tune[i + ReactiveMusic.Rate], after[i], 0.003f);
        }

        [Test]
        public void EscapeTune_StopsWhenYouAreChasedAgain()
        {
            var music = new ReactiveMusic(s_Layers);
            Play(music, 10f);
            music.PlayEscape();
            Play(music, 1.5f);
            music.Threat = 1f;
            Assert.Greater(Loudness(Play(music, 4f), 1f), 0.03);
        }

        [Test]
        public void Stream_ContinuesAcrossBuffers()
        {
            ReactiveMusic Make() => new ReactiveMusic(s_Layers) { Night = 0.5f, Threat = 0.7f };
            var whole = new float[8192];
            Make().Render(whole);
            var streamed = Make();
            var block = new float[512];
            for (var i = 0; i < whole.Length; i += block.Length)
            {
                streamed.Render(block);
                Assert.IsTrue(whole.AsSpan(i, block.Length).SequenceEqual(block));
            }
        }

        [TestCase(44100, 2)]
        [TestCase(48000, 2)]
        [TestCase(48000, 6)]
        public void OnAnySoundCard_ItKeepsTimeAndTheSourcesVolume(int rate, int channels)
        {
            var plain = Play(new ReactiveMusic(s_Layers), 4f);
            var shaped = new float[rate * 4 * channels];
            Array.Fill(shaped, 0.5f);
            new ReactiveMusic(s_Layers).Shape(shaped, channels, rate);
            double difference = 0, total = 0;
            for (var i = rate; i < rate * 4 - 8; i++)
            {
                var at = (i + 1) * (double)ReactiveMusic.Rate / rate - 3; // three samples of delay
                var k = (int)at;
                var expected = 0.5 * (plain[k] + (at - k) * (plain[k + 1] - plain[k]));
                difference += Math.Pow(shaped[i * channels] - expected, 2);
                total += expected * expected;
                Assert.AreEqual(shaped[i * channels], shaped[i * channels + channels - 1]);
            }
            Assert.Less(Math.Sqrt(difference / total), 0.05);
        }

        static bool Run(EscapeWatch watch, float seconds, bool chased, bool caught)
        {
            var won = false;
            for (var t = 0f; t < seconds; t += 0.05f)
                won |= watch.Step(0.05f, chased, caught);
            return won;
        }

        [Test]
        public void Escape_CountsOnce_AfterARealChase()
        {
            var watch = new EscapeWatch();
            Assert.IsFalse(Run(watch, 5f, false, false), "nothing happened");
            Assert.IsFalse(Run(watch, 5f, true, false), "still running");
            Assert.IsTrue(Run(watch, 2f, false, false));
            Assert.IsFalse(Run(watch, 5f, false, false), "only once");
        }

        [Test]
        public void Escape_DoesNotCount_WhenSearchedOrBarelyChased()
        {
            var watch = new EscapeWatch();
            Run(watch, 5f, true, false);
            Run(watch, 0.4f, false, false); // the search arrives a moment after the tackle
            Assert.IsFalse(Run(watch, 1f, false, true));
            Assert.IsFalse(Run(watch, 5f, false, false));
            Run(watch, 1f, true, false);
            Assert.IsFalse(Run(watch, 5f, false, false));
        }
    }
}
