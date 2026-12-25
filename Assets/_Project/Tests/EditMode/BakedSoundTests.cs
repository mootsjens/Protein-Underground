using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.Base;

namespace ProteinUnderground.Tests
{
    public class BakedSoundTests
    {
        [Test]
        public void InTheBackground_EverySound_IsTheSameAsMadeOnTheSpot()
        {
            Assert.IsTrue(BakedSounds.Prepare().Wait(TimeSpan.FromSeconds(30)));
            foreach (MotionSound sound in Enum.GetValues(typeof(MotionSound)))
                for (var take = 0; take < BakedSounds.Takes; take++)
                    Same((sound, take), MotionSynth.Bake(sound, take));
            foreach (var style in new[] { DoorStyle.Shutter, DoorStyle.Sliding, DoorStyle.Hinged })
                Same((style, true), DoorSound.Generate(style, true));
            foreach (var id in new[] { SoundId.Doorbell, SoundId.Shutter, SoundId.RadioCrackle, SoundId.BoxSmash })
                Same(id, SoundSynth.Generate(id));
        }

        static void Same(object sound, IReadOnlyList<float> expected)
        {
            Assert.IsTrue(BakedSounds.TryGet(sound, out var samples), sound.ToString());
            CollectionAssert.AreEqual(expected, samples, sound.ToString());
        }
    }
}
