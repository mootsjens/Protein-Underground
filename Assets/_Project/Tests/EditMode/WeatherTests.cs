using System;
using NUnit.Framework;
using ProteinUnderground.Audio;
using ProteinUnderground.World;

namespace ProteinUnderground.Tests
{
    public class WeatherTests
    {
        /// <summary>The scene is saved without fog and the game switches it on, so Unity would leave fog out of builds by itself.</summary>
        [Test]
        public void Builds_KeepTheFogTheGameUses()
        {
            var settings = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            Assert.AreEqual(1, settings.FindProperty("m_FogStripping").intValue, "Custom, not Automatic");
            Assert.IsTrue(settings.FindProperty("m_FogKeepExp2").boolValue, "DayNightLighting uses ExponentialSquared");
        }

        /// <summary>Otherwise the letters of far-off signs hang in the fog without their boards.</summary>
        [Test]
        public void SignLettering_FadesIntoTheFog()
        {
            var shader = UnityEngine.Shader.Find("ProteinUnderground/WorldText");
            Assert.IsTrue(shader.keywordSpace.FindKeyword("FOG_EXP2").isValid);
        }

        [Test]
        public void OutlookMatchesTheClockAcrossDays()
        {
            Assert.AreEqual(1,Weather.Period(7.0/24));
            Assert.AreEqual("Clear now   ·   Cloudy at 12:00",Weather.Outlook(1));
            var seen = new System.Collections.Generic.HashSet<WeatherKind>();
            for (int i=0;i<600;i++)
            {
                var kind = Weather.Forecast(i);
                seen.Add(kind);
                var expected = Weather.For(kind);
                var afterLoad = Weather.At((i+.75)/6);
                Assert.AreEqual(expected,afterLoad);
                if (kind == WeatherKind.Fog) Assert.AreEqual(1,i%6);
                Assert.IsTrue(Weather.Outlook(i).StartsWith(kind.ToString()));
            }
            Assert.AreEqual(Enum.GetValues(typeof(WeatherKind)).Length,seen.Count);
        }

        [Test]
        public void TransitionsAreContinuousAndWaterOutlastsRain()
        {
            bool drying = false;
            for (int i=1;i<=120;i++)
            {
                var before = Weather.At(i/6.0-.000001);
                var after = Weather.At(i/6.0+.000001);
                Assert.AreEqual(before.Cloud,after.Cloud,.0001f);
                Assert.AreEqual(before.Rain,after.Rain,.0001f);
                Assert.AreEqual(before.Wet,after.Wet,.0001f);
                var later = Weather.At((i+.2)/6);
                if (before.Rain > 0 && later.Rain == 0)
                {
                    Assert.Greater(later.Wet,0);
                    drying = true;
                }
            }
            Assert.IsTrue(drying);
        }

        [Test]
        public void ThunderFollowsTheFlashAndTheMixHasHeadroom()
        {
            var audio = new AmbientSynth(78) { Rain = 1, Wind = 1, Water = 1, Pan = .65f };
            var samples = new float[AmbientSynth.Rate*2/20];
            double flash = -20, rumble = -20;
            double peak = 0;
            for (int i=0;i<47*20;i++)
            {
                double seconds = i/20.0;
                float light = Weather.Lightning(seconds,out var sound);
                if (light > .5f && flash < 0) flash = seconds;
                if (sound > .5f && rumble < 0) rumble = seconds;
                audio.Thunder = sound;
                audio.Render(samples);
                foreach (var sample in samples) peak = Math.Max(peak,Math.Abs(sample));
            }
            Assert.Greater(flash,0);
            Assert.That(rumble-flash,Is.InRange(1,5));
            Assert.That(peak,Is.InRange(.05,.9));
        }
    }
}
