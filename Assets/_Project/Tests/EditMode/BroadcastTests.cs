using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Regime;
using UnityEngine;
using UnityEngine.Video;

namespace ProteinUnderground.Tests
{
    /// <summary>The Ministry's films on the street screens.</summary>
    public class BroadcastTests
    {
        // Two films keep their order. With pauses of 5: 5-25 the first film, 30-40 the second, then again.
        static readonly double[] s_Lengths = { 20, 10 };

        static BroadcastSchedule.Slot At(double now) => new BroadcastSchedule(s_Lengths, 5, 1).SlotAt(now);

        /// <summary>What is shown, film by film: twelve films of 10 seconds with pauses of 5.</summary>
        static int[] Shown(int seed, int count)
        {
            var schedule = new BroadcastSchedule(Enumerable.Repeat(10d, 12).ToArray(), 5, seed);
            return Enumerable.Range(0, count).Select(i => schedule.SlotAt(i * 15 + 6).Film).ToArray();
        }

        [Test]
        public void Films_AlternateWithPauses()
        {
            Assert.That(At(2).Film, Is.EqualTo(-1));
            Assert.That(At(5).Film, Is.EqualTo(0));
            Assert.That(At(24.9).Film, Is.EqualTo(0));
            Assert.That(At(25).Film, Is.EqualTo(-1));
            Assert.That(At(33).Film, Is.EqualTo(1));
            Assert.That(At(33).At, Is.EqualTo(3).Within(1e-6));
        }

        [Test]
        public void TheProgramme_StartsOver_AndARepeatIsANewShowing()
        {
            Assert.That(At(42).Film, Is.EqualTo(-1));
            Assert.That(At(46).Film, Is.EqualTo(0));
            Assert.That(At(46).At, Is.EqualTo(1).Within(1e-6));
            Assert.That(At(46).Showing, Is.Not.EqualTo(At(6).Showing));
            Assert.That(At(6).Showing, Is.EqualTo(At(20).Showing));
        }

        [Test]
        public void EveryRound_ShowsEachFilmOnce_InANewOrder()
        {
            var shown = Shown(77, 36);
            for (var round = 0; round < 3; round++)
                Assert.That(shown.Skip(round * 12).Take(12).OrderBy(f => f), Is.EqualTo(Enumerable.Range(0, 12)));
            Assert.That(shown.Take(12), Is.Not.EqualTo(shown.Skip(12).Take(12)));
            Assert.That(Shown(78, 12), Is.Not.EqualTo(shown.Take(12)));
        }

        [Test]
        public void NoFilm_IsShownTwiceInARow()
        {
            for (var seed = 1; seed <= 40; seed++)
            {
                var shown = Shown(seed, 240);
                for (var i = 1; i < shown.Length; i++)
                    Assert.That(shown[i], Is.Not.EqualTo(shown[i - 1]), $"seed {seed}, film {i}");
            }
        }

        [Test]
        public void JoiningLate_SeesTheSameFilm()
        {
            var shown = Shown(5, 60);
            var late = new BroadcastSchedule(Enumerable.Repeat(10d, 12).ToArray(), 5, 5);
            Assert.That(late.SlotAt(50 * 15 + 6).Film, Is.EqualTo(shown[50]));
        }

        [Test]
        public void NothingToShow_IsAPause()
        {
            Assert.That(new BroadcastSchedule(new double[0], 5, 1).SlotAt(10).Film, Is.EqualTo(-1));
            Assert.That(new BroadcastSchedule(null, 5, 1).SlotAt(10).Film, Is.EqualTo(-1));
            Assert.That(At(-1).Film, Is.EqualTo(-1));
        }

        [Test]
        public void TheFilms_AreInTheGame_TwoToOne_WithOneMonoTrack()
        {
            var films = Resources.LoadAll<VideoClip>("Propaganda");
            Assert.That(films.Length, Is.EqualTo(13));
            foreach (var film in films)
            {
                Assert.That(film.length, Is.InRange(10d, 30d), film.name);
                Assert.That(film.width, Is.EqualTo(film.height * 2), film.name);
                Assert.That(film.audioTrackCount, Is.EqualTo(1), film.name);
                Assert.That(film.GetAudioChannelCount(0), Is.EqualTo(1), film.name);
            }
            Assert.That(films.Select(f => f.name).Distinct().Count(), Is.EqualTo(films.Length));
        }
    }
}
