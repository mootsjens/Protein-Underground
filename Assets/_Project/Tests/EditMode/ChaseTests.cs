using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    public class ChaseTests
    {
        [Test]
        public void EveryHidingPlaceHasItsOwnKind()
        {
            Assert.AreEqual(HideKind.None, HideRules.KindOf(HideRules.Nowhere));
            Assert.AreEqual(HideKind.Bin, HideRules.KindOf(0));
            Assert.AreEqual(HideKind.Bin, HideRules.KindOf(HideRules.FirstMat - 1));
            Assert.AreEqual(HideKind.Yoga, HideRules.KindOf(HideRules.FirstMat));
            Assert.AreEqual(HideKind.Yoga, HideRules.KindOf(HideRules.Pond - 1));
            Assert.AreEqual(HideKind.Pond, HideRules.KindOf(HideRules.Pond));
            Assert.AreEqual(HideKind.None, HideRules.KindOf(HideRules.Pond + 1));
        }

        [Test]
        public void HotterPlayersAreLookedForHarderButNeverForCertain()
        {
            Assert.AreEqual(0.3f, HideRules.BinCheckChance(0f), 0.001f);
            Assert.AreEqual(0.7f, HideRules.BinCheckChance(100f), 0.001f);
            Assert.Less(HideRules.BinCheckChance(20f), HideRules.BinCheckChance(80f));
            Assert.Less(HideRules.BinCheckChance(500f), 1f);
        }

        [Test]
        public void BreathRunsOutUnderWaterAndComesBack()
        {
            var breath = HideRules.Breath;
            for (var t = 0f; t < HideRules.Breath + 0.5f; t += 0.2f)
                breath = HideRules.StepBreath(breath, true, 0.2f);
            Assert.AreEqual(0f, breath);
            Assert.Less(HideRules.StepBreath(breath, false, 1f), HideRules.BreathToDive);
            Assert.GreaterOrEqual(HideRules.StepBreath(breath, false, 2f), HideRules.BreathToDive);
            Assert.AreEqual(HideRules.Breath, HideRules.StepBreath(breath, false, 60f));
        }

        [Test]
        public void ThePondIsDeepEnoughToHideIn() => Assert.Greater(WillowPond.Level, HideRules.DiveDepth);

        [Test]
        public void TheClassChangesPoseTogetherAndGivesYouTime()
        {
            var start = HideRules.Beat(700.01);
            Assert.AreEqual(start + 1, HideRules.Beat(700.01 + HideRules.PoseSeconds));
            Assert.AreNotEqual(HideRules.PoseOf(start), HideRules.PoseOf(start + 1));
            Assert.That(HideRules.PoseOf(-3), Is.InRange(0, HideRules.PoseCount - 1));
            Assert.IsTrue(HideRules.InTime(HideRules.PoseWindow));
            Assert.IsFalse(HideRules.InTime(HideRules.PoseSeconds - 0.1f));
            Assert.AreEqual(1.5f, HideRules.SincePose(HideRules.PoseSeconds * 10 + 1.5), 0.001f);
        }

        [Test]
        public void JoiningJustBeforeAPoseChangeIsForgiven()
        {
            var change = HideRules.PoseSeconds * 10.0;
            Assert.AreEqual(10, HideRules.BeatOnJoining(change + 0.1), "the pose going on");
            Assert.AreEqual(10, HideRules.BeatOnJoining(change - 0.2), "about to change: not yet");
            Assert.AreEqual(9, HideRules.BeatOnJoining(change - HideRules.SettleIn - 0.5), "time enough to join in");
        }

        [Test]
        public void TheSignShowsTheWeek()
        {
            var week = YogaRules.Timetable();
            Assert.AreEqual(7, week.Length);
            Assert.AreEqual("Monday 16-17", week[0]);
            Assert.AreEqual("Tuesday 12-13 and 18-19", week[1]);
            StringAssert.StartsWith("Sunday", week[6]);
            Assert.AreEqual("Monday", GameClock.Weekday(0), "day 1 is a Monday");
            Assert.AreEqual("Monday", GameClock.Weekday(14));
            for (var day = 0; day < 7; day++)
            {
                var starts = YogaRules.StartsOn(day);
                Assert.That(starts.Length, Is.InRange(1, 2));
                Assert.GreaterOrEqual(starts[0] - YogaRules.Walking, 7, "nobody comes before the town wakes up");
                Assert.LessOrEqual(starts[^1] + YogaRules.Length + YogaRules.Walking, 21, "everybody is home before curfew");
                if (starts.Length == 2)
                    Assert.Greater(starts[1] - YogaRules.Walking, starts[0] + YogaRules.Length + YogaRules.Walking, "one class is gone before the next comes");
            }
        }

        [Test]
        public void ClassesAreCancelledInTheRain()
        {
            int held = 0, cancelled = 0;
            for (var day = 0; day < 140; day++)
                foreach (var start in YogaRules.StartsOn(day))
                {
                    var off = YogaRules.IsCancelled(day, start);
                    if (off) cancelled++; else held++;
                    var on = false;
                    var rain = false;
                    for (var hour = start + 0.01; hour < start + YogaRules.Length; hour += 0.1)
                    {
                        on |= YogaRules.IsOn(day + hour / 24.0);
                        rain |= Weather.For(Weather.Forecast(Weather.Period(day + hour / 24.0))).Rain > 0f;
                    }
                    Assert.AreEqual(!off, on, $"day {day}, {start}:00");
                    Assert.IsFalse(on && rain, $"yoga in the rain on day {day}, {start}:00");
                    if (off)
                        StringAssert.Contains("RAIN", YogaRules.RainNotice(day));
                }
            Assert.Greater(cancelled, 0);
            Assert.Greater(held, cancelled, "most classes go on");
        }

        [Test]
        public void MostOfTheDayThereIsNoClass()
        {
            var start = YogaRules.NextStart(3.0);
            Assert.IsFalse(YogaRules.IsOn(start - 0.001));
            Assert.IsTrue(YogaRules.IsOn(start + 0.001));
            Assert.IsFalse(YogaRules.IsOn(start + YogaRules.Length / 24.0 + 0.001));
        }

        [Test]
        public void PeopleBringTheirMatAndTakeItHome()
        {
            for (var order = 0; order < YogaClass.People; order++)
            {
                YogaRules.Attendee(-YogaRules.Walking, order, YogaClass.People, out var away, out var rolledOut);
                Assert.GreaterOrEqual(away, YogaRules.LongestWalk(YogaClass.People) - 0.01f);
                Assert.AreEqual(0f, rolledOut);
                foreach (var hours in new[] { 0.001, YogaRules.Length / 2, YogaRules.Length - 0.001 })
                {
                    YogaRules.Attendee(hours, order, YogaClass.People, out away, out rolledOut);
                    Assert.AreEqual(0f, away);
                    Assert.AreEqual(1f, rolledOut, 0.001f);
                }
                YogaRules.Attendee(YogaRules.Length + YogaRules.Walking, order, YogaClass.People, out away, out rolledOut);
                Assert.GreaterOrEqual(away, YogaRules.LongestWalk(YogaClass.People) - 0.01f);
                Assert.AreEqual(0f, rolledOut);
            }
        }

        [Test]
        public void EverybodyCanWalkHomeInTime()
        {
            var go = new GameObject("Class");
            try
            {
                Assert.LessOrEqual(go.AddComponent<YogaClass>().LongestWalk(), YogaRules.LongestWalk(YogaClass.People));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ASecondOfficerRunsAheadOfYou()
        {
            var player = new Vector3(10, 0, 0);
            var running = new Vector3(0, 0, 7);
            Assert.AreEqual(player, HideRules.CutOff(player, running, 3f, 6f), "close by: straight at you");
            var ahead = HideRules.CutOff(player, running, 15f, 6f);
            Assert.Greater(ahead.z, 5f);
            Assert.LessOrEqual(HideRules.CutOff(player, running, 500f, 6f).z, 7 * 1.8f + 0.01f);
            Assert.AreEqual(player, HideRules.CutOff(player, Vector3.zero, 15f, 6f));
        }

        [Test]
        public void BinsStandApartAndFitTheirNumbers()
        {
            var go = new GameObject("Bins");
            try
            {
                var bins = go.AddComponent<CompostBins>().bins;
                Assert.That(bins.Length, Is.InRange(5, HideRules.FirstMat));
                for (var i = 0; i < bins.Length; i++)
                    for (var j = i + 1; j < bins.Length; j++)
                        Assert.Greater(Vector2.Distance(bins[i], bins[j]), 5f, $"bins {i} and {j}");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MatsDontOverlap()
        {
            var mats = Enumerable.Range(0, 8).Select(YogaClass.MatAt).ToArray();
            for (var i = 0; i < mats.Length; i++)
                for (var j = i + 1; j < mats.Length; j++)
                    Assert.IsTrue(Mathf.Abs(mats[i].x - mats[j].x) > 1.85f || Mathf.Abs(mats[i].z - mats[j].z) > 0.8f, $"mats {i} and {j}");
        }

        [TestCase(false)]
        [TestCase(false, LureSight.Missed, LureSight.Missed)]
        [TestCase(true, LureSight.Missed, LureSight.Wise, LureSight.Wise)]
        [TestCase(false, LureSight.Wise, LureSight.Fooled)]
        [TestCase(false, LureSight.Fooled, LureSight.Wise)]
        public void ThrownFood_IsSeenThrough_OnlyWhenNobodyFallsForIt(bool expected, params LureSight[] officers) =>
            Assert.That(HideRules.SawThrough(officers), Is.EqualTo(expected));
    }
}
