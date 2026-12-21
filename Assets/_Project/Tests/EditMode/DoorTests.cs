using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.Base;
using ProteinUnderground.Raids;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class DoorTests
    {
        [Test]
        public void UnownedPropertyNeverOpens()
        {
            Assert.IsFalse(DoorRules.ShouldOpen(false,true,true,true,true));
            Assert.IsFalse(DoorRules.ShouldOpen(false,false,true,false,false));
        }

        [Test]
        public void WalkingPastDoesNotUnlockAPrivateDoor()
        {
            Assert.IsFalse(DoorRules.ShouldOpen(true,false,false,true,false));
            Assert.IsTrue(DoorRules.ShouldOpen(true,true,false,false,false));
        }

        [Test]
        public void CloseWaitsUntilEveryoneClearsTheDoorway()
        {
            Assert.IsTrue(DoorRules.ShouldOpen(true,false,false,true,true));
            Assert.IsFalse(DoorRules.ShouldOpen(true,false,false,false,true));
            Assert.IsTrue(DoorRules.ShouldOpen(true,false,true,false,false));
        }

        [Test]
        public void OnlyTheRaidedEntranceIsHeldAndItStaysOpenForDeparture()
        {
            Assert.IsFalse(DoorRules.HeldByRaid(1,1,RaidPhase.Warning,4));
            Assert.IsTrue(DoorRules.HeldByRaid(1,1,RaidPhase.Warning,2));
            Assert.IsTrue(DoorRules.HeldByRaid(4,4,RaidPhase.Search,8));
            Assert.IsTrue(DoorRules.HeldByRaid(4,4,RaidPhase.Leaving,1));
            Assert.IsFalse(DoorRules.HeldByRaid(2,4,RaidPhase.Search,2));
            Assert.IsFalse(DoorRules.HeldByRaid(4,4,RaidPhase.None,0));
        }

        [Test]
        public void WideGarageUsesBothJambsAndBothSides()
        {
            Assert.IsTrue(DoorRules.Near(new Vector3(4.18f,0,1),8,1.2f));
            Assert.IsTrue(DoorRules.Near(new Vector3(-4.18f,0,-1),8,1.2f));
            Assert.IsFalse(DoorRules.Near(new Vector3(8,0,2),8,4));
            Assert.IsFalse(DoorRules.Near(new Vector3(0,5,0),8,4));
        }

        [Test]
        public void FarmDoorProtectsItsActiveSwingArc()
        {
            Assert.IsTrue(DoorRules.InSweep(new Vector3(-.7f,0,-1.4f),1.58f,false));
            Assert.IsFalse(DoorRules.InSweep(new Vector3(-.7f,0,-1.4f),1.58f,true));
            Assert.IsTrue(DoorRules.InSweep(new Vector3(.1f,0,.85f),1.58f,true));
            Assert.IsFalse(DoorRules.InSweep(new Vector3(2,0,.1f),1.58f,true));
        }

        [Test]
        public void ShutterRetractsWithoutNegativeHeight()
        {
            Assert.AreEqual(3.7f,DoorRules.Exposed(3.7f,-.1f));
            Assert.AreEqual(1.85f,DoorRules.Exposed(3.7f,.5f));
            Assert.AreEqual(0,DoorRules.Exposed(3.7f,1.1f));
        }

        [Test]
        public void SaveMaskKeepsOnlyPropertyChoices()
        {
            Assert.AreEqual(19,DoorRules.PropertyMask(19 | (1<<24) | (1<<26),5));
            Assert.AreEqual(0,DoorRules.PropertyMask(0,5));
            Assert.AreEqual(0,DoorRules.PropertyMask(-1,0));
        }

        [Test]
        public void DoorSoundsAreAudibleAndBounded()
        {
            foreach (var style in new[] { DoorStyle.Hinged, DoorStyle.Shutter, DoorStyle.Sliding })
            foreach (bool opening in new[] { true,false })
            {
                var samples = DoorSound.Generate(style,opening);
                float peak = 0;
                foreach (float sample in samples) peak = System.Math.Max(peak,System.Math.Abs(sample));
                Assert.That(peak,Is.InRange(.6f,.7f));
                Assert.That(System.Math.Abs(samples[^1]),Is.LessThan(.005f));
            }
        }
    }
}
