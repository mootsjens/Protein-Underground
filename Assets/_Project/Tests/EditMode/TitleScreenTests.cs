using System;
using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class TitleScreenTests
    {
        [Test]
        public void Day_RunsForwards_AndLoopsWithoutAJump()
        {
            var last = TitleTown.HourAt(0f);
            Assert.That(last, Is.InRange(17f, 19.5f), "it opens on a low evening sun");
            var hours = 0f;
            for (var t = 0.5f; t <= 450f; t += 0.5f)
            {
                var hour = TitleTown.HourAt(t);
                var step = Mathf.Repeat(hour - last, 24f);
                Assert.That(step, Is.InRange(0f, 0.1f), $"at {t} s");
                hours += step;
                last = hour;
            }
            Assert.AreEqual(24f, hours, 0.05f);
        }

        [Test]
        public void Camera_DriftsSlowly_AndStaysAboveTheRoofs()
        {
            var last = TitleTown.ViewAt(0f);
            for (var t = 0.1f; t < 240f; t += 0.1f)
            {
                var view = TitleTown.ViewAt(t);
                Assert.Less(Vector3.Distance(view.position, last.position), 0.2f, $"at {t} s");
                Assert.Less(Quaternion.Angle(view.rotation, last.rotation), 0.3f, $"at {t} s");
                Assert.Greater(view.position.y, 30f);
                last = view;
            }
        }

        [Test]
        public void Tune_LoopsWithoutAClick_AndNeverClips()
        {
            var s = SoundSynth.TitleTheme();
            Assert.AreEqual(2 * (int)Math.Round(SoundSynth.TitleSeconds * SoundSynth.SampleRate), s.Length);
            var peak = 0f;
            foreach (var v in s)
                peak = Math.Max(peak, Math.Abs(v));
            Assert.That(peak, Is.InRange(0.3f, 0.5f));
            for (var ear = 0; ear < 2; ear++)
                Assert.Less(Math.Abs(s[ear] - s[s.Length - 2 + ear]), 0.02f, "the end joins the start");
        }
    }
}
