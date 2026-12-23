using System;
using NUnit.Framework;
using ProteinUnderground.Audio;

namespace ProteinUnderground.Tests
{
    public class MumbleTests
    {
        static MumbleVoice Voice(float size = .25f, bool scrawny = false, int seed = 4711) => MumbleVoice.For(seed, size, false, false, scrawny);

        [TestCase("You are looking BIG, bro.")]
        [TestCase("Hmm.")]
        [TestCase("Is that... FLAVOUR?")]
        [TestCase("24!")]
        [TestCase("A very long speech about turnips, ducks, knees, the Ministry, more turnips, other ducks and everybody's other knee, which hurts.")]
        public void LinesAreAudibleHaveHeadroomAndEndInSilence(string line)
        {
            var samples = MumbleSynth.Speak(line, Voice());
            var peak = 0f;
            foreach (var v in samples)
            {
                Assert.IsFalse(float.IsNaN(v));
                peak = Math.Max(peak, Math.Abs(v));
            }
            Assert.That(peak, Is.InRange(.3f, .85f));
            Assert.Zero(samples[0]);
            Assert.Zero(samples[^1]);
            Assert.LessOrEqual(samples.Length / (float)MumbleSynth.Rate, MumbleSynth.Longest + .3f);
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("...")]
        public void NothingToSayIsSilent(string line)
        {
            foreach (var v in MumbleSynth.Speak(line, Voice()))
                Assert.Zero(v);
        }

        [Test]
        public void EveryPcHearsTheSame()
        {
            CollectionAssert.AreEqual(MumbleSynth.Speak("Act natural.", Voice()), MumbleSynth.Speak("Act natural.", Voice()));
        }

        [Test]
        public void MuscleMakesItDeeperAndLentilsMakeItThinner()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var usual = Voice(.2f, seed: seed);
                var huge = Voice(1f, seed: seed);
                var thin = Voice(0f, true, seed);
                Assert.Less(huge.Pitch, usual.Pitch * .85f);
                Assert.Less(huge.Tract, usual.Tract);
                Assert.Greater(thin.Pitch, usual.Pitch * 1.2f);
                Assert.Greater(thin.Tract, usual.Tract);
                Assert.LessOrEqual(Voice(1.5f, seed: seed).Pitch, huge.Pitch);
            }
        }

        [Test]
        public void LongerLinesHaveMoreSyllables()
        {
            Assert.AreEqual(1, MumbleSynth.CountSyllables("Bro.", Voice()));
            Assert.AreEqual(4, MumbleSynth.CountSyllables("Act natural", Voice()));
            Assert.Greater(MumbleSynth.CountSyllables("Did that pigeon see us?", Voice()), 4);
        }

        [Test]
        public void WordsRunTogetherWithoutGaps()
        {
            foreach (var line in new[] { "You are looking BIG bro", "Did that pigeon see us?", "Keep your voice down!" })
            {
                var samples = MumbleSynth.Speak(line, Voice());
                const int window = MumbleSynth.Rate / 50; // 20 ms
                for (var from = window * 4; from < samples.Length - window * 7; from += window)
                {
                    var loudest = 0f;
                    for (var i = from; i < from + window; i++) loudest = Math.Max(loudest, Math.Abs(samples[i]));
                    Assert.Greater(loudest, .04f, $"{line}: a hole at {from / (float)MumbleSynth.Rate:F2} s");
                }
            }
        }
    }
}
