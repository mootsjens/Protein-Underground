using System.Collections.Generic;
using NUnit.Framework;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Tests
{
    /// <summary>Daily routines and what people say in the street.</summary>
    public class StreetTalkTests
    {
        const int k_Citizens = 20, k_FirstBeliever = 14;
        static bool Believer(int i) => i >= k_FirstBeliever;

        [Test]
        public void EverybodyIsHomeAtNight_AndOutDuringTheDay()
        {
            for (var i = 0; i < k_Citizens; i++)
            {
                foreach (var hour in new[] { 0.0, 3, 6.9, 20.8, 23.9 })
                    Assert.AreEqual(Duty.Home, CitizenRoutine.At(i, Believer(i), hour), $"citizen {i} at {hour}");
                var seen = new HashSet<Duty>();
                for (var hour = 7.0; hour < 21; hour += .1)
                    seen.Add(CitizenRoutine.At(i, Believer(i), hour));
                Assert.IsTrue(seen.Contains(Duty.Stroll) && seen.Contains(Duty.Shop) && seen.Contains(Duty.Lunch), $"citizen {i}");
            }
        }

        [Test]
        public void TheStreetsAreNeverEmptyInTheDaytime()
        {
            for (var hour = 9.0; hour < 19; hour += .25)
            {
                var out_ = 0;
                for (var i = 0; i < k_Citizens; i++)
                    if (CitizenRoutine.At(i, Believer(i), hour) is Duty.Stroll or Duty.Shop or Duty.Lunch)
                        out_++;
                Assert.GreaterOrEqual(out_, 6, $"at {hour}");
            }
        }

        [Test]
        public void RoutinesAreTheSameEveryDay_AndPeopleOnOneShiftDontMoveAsOne()
        {
            Assert.AreEqual(CitizenRoutine.At(3, false, 10), CitizenRoutine.At(3, false, 10));
            Assert.AreEqual(CitizenRoutine.ShiftOf(3, false), CitizenRoutine.ShiftOf(4, false));
            Assert.AreNotEqual(CitizenRoutine.StartOf(3, false, Duty.Work), CitizenRoutine.StartOf(4, false, Duty.Work));
            for (var i = 0; i < 50; i++)
                Assert.LessOrEqual(System.Math.Abs(CitizenRoutine.Lateness(i)), CitizenRoutine.Drift + .001f);
            Assert.Less(CitizenRoutine.StartOf(14, true, Duty.Work), 0, "believers don't work, they watch");
        }

        [TestCase(0f, SizeStage.Usual)]
        [TestCase(12f, SizeStage.Firmer)]
        [TestCase(40f, SizeStage.Big)]
        [TestCase(100f, SizeStage.Huge)]
        [TestCase(130f, SizeStage.Juiced)]
        public void SizeStagesFollowWhatTheCrewSold(float bonus, SizeStage expected) => Assert.AreEqual(expected, StreetTalk.StageOf(bonus));

        static IEnumerable<string[]> Everything()
        {
            foreach (var pool in new[] { StreetTalk.Random, StreetTalk.Town, StreetTalk.Rain, StreetTalk.Believers, StreetTalk.Bros })
                foreach (var talk in pool)
                    yield return talk;
            foreach (SizeStage stage in System.Enum.GetValues(typeof(SizeStage)))
                foreach (var believer in new[] { false, true })
                    foreach (var talk in StreetTalk.SizeLines(stage, believer))
                        yield return talk;
            foreach (var pool in new[] { StreetTalk.Alone, StreetTalk.Queue, StreetTalk.Lunch, StreetTalk.ToWork, StreetTalk.Homeward,
                         StreetTalk.PlayerLines(.5f, false), StreetTalk.PlayerLines(1f, false), StreetTalk.PlayerLines(1f, true) })
                foreach (var line in pool)
                    yield return new[] { line };
        }

        [Test]
        public void EveryLineFitsInABubble()
        {
            foreach (var talk in Everything())
            {
                Assert.That(talk.Length, Is.InRange(1, 5), talk[0]);
                foreach (var line in talk)
                {
                    Assert.IsNotEmpty(line);
                    Assert.LessOrEqual(line.Length, StreetTalk.MaxLength, line);
                    Assert.IsFalse(line.Replace("{you}", "").Contains("{"), line);
                }
            }
        }

        [Test]
        public void ThereIsALotToTalkAbout_AndNothingTwice()
        {
            var openers = new HashSet<string>();
            foreach (var talk in StreetTalk.Random)
                Assert.IsTrue(openers.Add(talk[0]), talk[0]);
            foreach (var talk in StreetTalk.Town)
                Assert.IsTrue(openers.Add(talk[0]), talk[0]);
            Assert.GreaterOrEqual(openers.Count, 75);
        }

        [Test]
        public void TheSmallerOneComplimentsTheBiggerOne()
        {
            var random = new System.Random(4);
            var compliments = new HashSet<string>();
            foreach (var talk in StreetTalk.SizeLines(SizeStage.Big, false))
                compliments.Add(talk[0]);
            Assert.IsTrue(compliments.Contains("You are looking BIG, bro."));
            var count = 0;
            for (var i = 0; i < 400; i++)
            {
                var lines = StreetTalk.Gossip(new StreetTalk.Topic { FirstSize = SizeStage.Big }, random, null, out var swap);
                if (!compliments.Contains(lines[0]))
                    continue;
                count++;
                Assert.IsTrue(swap, "the second person, who is small, speaks first");
            }
            Assert.That(count, Is.InRange(180, 300), "most of the time, not always");
        }

        [Test]
        public void NobodyMentionsMuscleBeforeThereIsAny()
        {
            var random = new System.Random(8);
            var size = new HashSet<string>();
            foreach (SizeStage stage in System.Enum.GetValues(typeof(SizeStage)))
                foreach (var talk in StreetTalk.SizeLines(stage, false))
                    size.Add(talk[0]);
            for (var i = 0; i < 500; i++)
                Assert.IsFalse(size.Contains(StreetTalk.Gossip(default, random, null, out _)[0]));
            Assert.IsNull(StreetTalk.PlayerLines(.1f, false));
            Assert.IsNotNull(StreetTalk.PlayerLines(.6f, false));
        }

        [Test]
        public void NewsIsFilledIn_AndRecentTalkIsNotRepeated()
        {
            var random = new System.Random(2);
            var heard = false;
            for (var i = 0; i < 300; i++)
            {
                var lines = StreetTalk.Gossip(new StreetTalk.Topic { News = TownNews.Decree, NewsAbout = "Lentil Levy" }, random, null, out _);
                foreach (var line in lines)
                {
                    Assert.IsFalse(line.Contains("{what}"), line);
                    heard |= line.Contains("Lentil Levy");
                }
            }
            Assert.IsTrue(heard);
            var recent = new List<string>();
            var last = new HashSet<string>();
            for (var i = 0; i < 40; i++)
                Assert.IsTrue(last.Add(StreetTalk.Pick(StreetTalk.Random, random, recent)[0]), "heard that one already");
        }

        [Test]
        public void ASmallPoolGoesRoundBeforeALineComesBack()
        {
            var random = new System.Random(5);
            var recent = new List<string>();
            var lastHeard = new Dictionary<string, int>();
            for (var i = 0; i < StreetTalk.Queue.Length * 6; i++)
            {
                var line = StreetTalk.Pick(StreetTalk.Queue, random, recent);
                if (lastHeard.TryGetValue(line, out var before))
                    Assert.AreEqual(StreetTalk.Queue.Length, i - before, line);
                lastHeard[line] = i;
            }
        }

        [TestCase("Gym-Bro Kyle", "Kyle")]
        [TestCase("Mrs Pumpernickel", "Mrs Pumpernickel")]
        [TestCase("Tiny Tim (6'5\")", "Tim")]
        [TestCase("Officer Gary (off duty)", "Gary")]
        [TestCase("Doris from Accounts", "Doris")]
        [TestCase("Barnaby Goldsworth III", "Barnaby")]
        [TestCase("Brock", "Brock")]
        public void NeighboursUseShortNames(string name, string expected) => Assert.AreEqual(expected, StreetTalk.ShortName(name));

        [Test]
        public void ACitizensHouseIsDarkInTheEveningUntilSomeoneIsHome()
        {
            Assert.AreEqual(0, CitizenRoutine.WindowLevel(19, true, false));
            Assert.AreEqual(1, CitizenRoutine.WindowLevel(19, true, true));
            Assert.AreEqual(-1, CitizenRoutine.WindowLevel(19, false, false), "nobody we know lives there");
            Assert.AreEqual(-1, CitizenRoutine.WindowLevel(23, true, true), "bedtime follows the clock");
        }
    }
}
