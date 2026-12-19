using System;
using NUnit.Framework;
using ProteinUnderground.Audio;

namespace ProteinUnderground.Tests
{
    public class AmbientTests
    {
        [Test]
        public void StreamContinuesAcrossArbitraryBufferBoundaries()
        {
            var continuous = new AmbientSynth(42) { Day = 1, Green = 1 };
            var streamed = new AmbientSynth(42) { Day = 1, Green = 1 };
            var whole = new float[16384];
            continuous.Render(whole);
            var block = new float[512];
            for (int i = 0; i < whole.Length; i += block.Length)
            {
                streamed.Render(block);
                Assert.IsTrue(whole.AsSpan(i,block.Length).SequenceEqual(block));
            }
        }

        [TestCase(1,1,0,0)]
        [TestCase(0,1,0,0)]
        [TestCase(1,0,1,0)]
        [TestCase(1,0,.65f,1)]
        public void QuietStereoWithHeadroomAndShelter(float day, float green, float yard, float water)
        {
            var synth = new AmbientSynth(350) { Day = day, Green = green, Yard = yard, Water = water, Pan = .65f };
            var samples = new float[AmbientSynth.Rate*2];
            double energy = 0, peak = 0, width = 0;
            for (int s = 0; s < 35; s++)
            {
                synth.Render(samples);
                for (int i = 0; i < samples.Length; i++)
                {
                    var v = samples[i];
                    peak = Math.Max(peak,Math.Abs(v));
                    energy += v*v;
                    if (i%2 == 0) width += Math.Abs(v-samples[i+1]);
                }
            }
            Assert.Greater(width,1);
            Assert.Less(peak,.5);
            double rms = Math.Sqrt(energy/(35*samples.Length));
            Assert.That(rms,Is.InRange(.004,.03));
            synth.Shelter = 1;
            for (int s = 0; s < 5; s++) synth.Render(samples);
            double indoors = 0;
            foreach (var v in samples) indoors += v*v;
            Assert.Less(Math.Sqrt(indoors/samples.Length),rms*.5);
        }
    }
}
