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
        static readonly double[] s_Lengths = { 20, 10 }; // with pauses of 5: 5-25 the first film, 30-40 the second, then again

        static BroadcastSchedule.Slot At(double now) => BroadcastSchedule.SlotAt(now, s_Lengths, 5);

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
        public void NothingToShow_IsAPause()
        {
            Assert.That(BroadcastSchedule.SlotAt(10, new double[0], 5).Film, Is.EqualTo(-1));
            Assert.That(BroadcastSchedule.SlotAt(10, null, 5).Film, Is.EqualTo(-1));
            Assert.That(BroadcastSchedule.SlotAt(-1, s_Lengths, 5).Film, Is.EqualTo(-1));
        }

        [Test]
        public void TheFilms_AreInTheGame_TwoToOne_WithOneMonoTrack()
        {
            var films = Resources.LoadAll<VideoClip>("Propaganda");
            Assert.That(films.Length, Is.EqualTo(6));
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
