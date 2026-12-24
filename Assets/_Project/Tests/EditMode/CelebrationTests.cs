using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Tests
{
    public class CelebrationTests
    {
        [Test]
        public void NobodyClapsInFrontOfAnOfficer()
        {
            for (var i = 0; i <= 20; i++)
                Assert.AreEqual(DealMood.Gawp, CelebrationRules.Reaction(false, true, i / 20f));
        }

        [Test]
        public void BelieversAreAlwaysAppalled()
        {
            Assert.AreEqual(DealMood.Appalled, CelebrationRules.Reaction(true, false, 0f));
            Assert.AreEqual(DealMood.Appalled, CelebrationRules.Reaction(true, true, 1f));
        }

        [Test]
        public void MostPeopleClapAndSomeStare()
        {
            Assert.AreEqual(DealMood.Clap, CelebrationRules.Reaction(false, false, .5f));
            Assert.AreEqual(DealMood.Gawp, CelebrationRules.Reaction(false, false, .9f));
        }

        [Test]
        public void TheCameraNeedsRoomAndLikesACrowd()
        {
            Assert.Less(CelebrationRules.Score(1f, 3f, 0f, 5, 1f), 0f);
            Assert.Greater(CelebrationRules.Score(3f, 3f, 40f, 3, .4f), CelebrationRules.Score(3f, 3f, 40f, 0, .4f));
            Assert.Greater(CelebrationRules.Score(3f, 3f, 20f, 0, .4f), CelebrationRules.Score(3f, 3f, 60f, 0, .4f));
        }

        [Test]
        public void TheSoundsLastAsLongAsTheMoment()
        {
            foreach (var sound in new[] { SoundSynth.RankUp(), SoundSynth.Applause() })
            {
                Assert.Greater(sound.Length, 4 * SoundSynth.SampleRate);
                foreach (var sample in sound) Assert.LessOrEqual(System.Math.Abs(sample), 1f);
            }
        }
    }
}
