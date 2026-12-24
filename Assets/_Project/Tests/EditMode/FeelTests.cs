using System;
using NUnit.Framework;
using ProteinUnderground.Audio;

namespace ProteinUnderground.Tests
{
    public class SoundSynthTests
    {
        [Test]
        public void EverySound_IsAudible_AndNeverClips()
        {
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                var s = SoundSynth.Generate(id);
                Assert.Greater(s.Length, SoundSynth.SampleRate / 50, $"{id} is too short");
                var peak = 0f;
                foreach (var v in s)
                {
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), $"{id} has a bad sample");
                    peak = Math.Max(peak, Math.Abs(v));
                }
                Assert.Greater(peak, 0.3f, $"{id} is nearly silent");
                Assert.LessOrEqual(peak, 0.9f, $"{id} would clip");
            }
        }

        [Test]
        public void Generate_IsDeterministic()
        {
            CollectionAssert.AreEqual(SoundSynth.Generate(SoundId.CashIn), SoundSynth.Generate(SoundId.CashIn));
        }

        [Test]
        public void Music_IsExactlyOneMinute_SoItLoopsOnTheBeat()
        {
            Assert.AreEqual((int)Math.Round(SoundSynth.MusicSeconds * SoundSynth.SampleRate), SoundSynth.Generate(SoundId.MusicLoop).Length);
            Assert.IsTrue(SoundSynth.IsLoop(SoundId.MusicLoop));
            Assert.IsTrue(SoundSynth.IsLoop(SoundId.SearchDrumroll));
            Assert.IsFalse(SoundSynth.IsLoop(SoundId.CashIn));
        }

        [Test]
        public void CashOut_SlidesDown_ButNeverToAThud()
        {
            // Around the end of the slide (0.13 to 0.18 s) the note is still 330 to 430 Hz: about 19 rising zero crossings.
            var s = SoundSynth.Generate(SoundId.CashOut);
            var crossings = 0;
            for (var i = (int)(0.13f * SoundSynth.SampleRate); i < (int)(0.18f * SoundSynth.SampleRate); i++)
                if (s[i - 1] < 0f && s[i] >= 0f)
                    crossings++;
            Assert.GreaterOrEqual(crossings, 15);
        }

        [Test]
        public void OneShots_StartAndEndAtSilence()
        {
            var s = SoundSynth.Generate(SoundId.Whistle);
            Assert.AreEqual(0f, s[0], 1e-4f);
            Assert.AreEqual(0f, s[s.Length - 1], 1e-4f);
        }

        [Test]
        public void ToWav_WritesA16BitMonoHeader()
        {
            var samples = new[] { 0f, 1f, -1f, 0.5f };
            var wav = SoundSynth.ToWav(samples, 22050);
            Assert.AreEqual(44 + samples.Length * 2, wav.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            Assert.AreEqual("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
            Assert.AreEqual(1, BitConverter.ToInt16(wav, 22), "channels");
            Assert.AreEqual(22050, BitConverter.ToInt32(wav, 24), "sample rate");
            Assert.AreEqual(16, BitConverter.ToInt16(wav, 34), "bits");
            Assert.AreEqual(samples.Length * 2, BitConverter.ToInt32(wav, 40), "data size");
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(wav, 46));
            Assert.AreEqual(-short.MaxValue, BitConverter.ToInt16(wav, 48));
        }

        [Test]
        public void SoundBank_DefaultsPutEachSoundOnTheRightBus()
        {
            Assert.AreEqual(AudioBus.Music, SoundBank.Default(SoundId.MusicLoop).Bus);
            Assert.AreEqual(AudioBus.Ui, SoundBank.Default(SoundId.UiClick).Bus);
            Assert.AreEqual(AudioBus.Ui, SoundBank.Default(SoundId.PhoneBuzz).Bus);
            Assert.AreEqual(AudioBus.Voice, SoundBank.Default(SoundId.OfficerHalt).Bus);
            Assert.AreEqual(AudioBus.Sfx, SoundBank.Default(SoundId.Whistle).Bus);
        }
    }

    public class AudioVolumeTests
    {
        [Test]
        public void ToDecibels_FullIsZero_ZeroIsSilent()
        {
            Assert.AreEqual(0f, AudioVolumes.ToDecibels(1f), 1e-4f);
            Assert.AreEqual(AudioVolumes.SilentDb, AudioVolumes.ToDecibels(0f));
            Assert.AreEqual(-6.02f, AudioVolumes.ToDecibels(0.5f), 0.01f);
            Assert.AreEqual(-20f, AudioVolumes.ToDecibels(0.1f), 0.01f);
        }

        [Test]
        public void ToDecibels_ClampsOutOfRangeValues()
        {
            Assert.AreEqual(0f, AudioVolumes.ToDecibels(3f), 1e-4f);
            Assert.AreEqual(AudioVolumes.SilentDb, AudioVolumes.ToDecibels(-1f));
        }

        [Test]
        public void EveryBus_HasItsOwnMixerParameter()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
                Assert.IsTrue(names.Add(AudioVolumes.ParameterName(bus)), $"{bus} shares a parameter");
            Assert.AreEqual("MasterVolume", AudioVolumes.ParameterName(AudioBus.Master));
            Assert.AreEqual("SfxVolume", AudioVolumes.ParameterName(AudioBus.Sfx));
        }
    }

    public class PlaytestLogTests
    {
        [Test]
        public void Line_HasRealTimeGameTimeAndText()
        {
            var line = PlaytestLog.Line(new DateTime(2026, 12, 7, 15, 4, 5), "Day 1  07:15", "Order #1 from Brock");
            Assert.AreEqual("2026-12-07 15:04:05 | Day 1  07:15  | Order #1 from Brock", line);
        }

        [Test]
        public void Line_OnTheMenu_SaysMenu_AndStaysOnOneLine()
        {
            var line = PlaytestLog.Line(new DateTime(2026, 1, 2, 3, 4, 5), null, "Could not host:\nno internet");
            StringAssert.Contains("| menu ", line);
            StringAssert.DoesNotContain("\n", line);
            StringAssert.EndsWith("Could not host: no internet", line);
        }

        [Test]
        public void DaySummary_ShowsProfitWithSign()
        {
            var text = PlaytestLog.DaySummary(2, 50, 80, 120, 3, 1, 0, 0, 10f, 22f, 1, true);
            StringAssert.Contains("DAY 2 SUMMARY: profit -$30 (earned $50, spent $80), cash $120", text);
            StringAssert.Contains("district heat 10 -> 22, ended by sleeping", text);
        }

        [Test]
        public void Search_MentionsLossesOnlyWhenThereAreAny()
        {
            Assert.AreEqual("Search: Ron CLEAN", PlaytestLog.Search("Ron", "CLEAN", 0, 0));
            Assert.AreEqual("Search: Ron CAUGHT, 3 unit(s) taken, fine $25", PlaytestLog.Search("Ron", "CAUGHT", 3, 25));
        }

        [Test]
        public void Cash_ShowsTheChangeAndTheNewTotal()
        {
            Assert.AreEqual("Cash +$48 -> $148", PlaytestLog.Cash(100, 148));
            Assert.AreEqual("Cash -$20 -> $80", PlaytestLog.Cash(100, 80));
        }
    }
}
