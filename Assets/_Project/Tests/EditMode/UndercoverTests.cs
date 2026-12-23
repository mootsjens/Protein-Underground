using System;
using NUnit.Framework;
using ProteinUnderground.Law;
using ProteinUnderground.Sales;
using ProteinUnderground.World;

namespace ProteinUnderground.Tests
{
    /// <summary>Undercover officers: whoever looks and asks two questions can always tell.</summary>
    public class UndercoverTests
    {
        const int k_Samples = 4000;

        static Func<float> Rolls(int seed)
        {
            var random = new Random(seed);
            return () => (float)random.NextDouble();
        }

        [Test]
        public void EveryOfficerShowsTwoOddThingsWhicheverTwoQuestionsYouAsk([Values(true, false)] bool clumsy)
        {
            for (var i = 0; i < k_Samples; i++)
            {
                var clues = UndercoverRules.Roll(true, clumsy, Rolls(i));
                Assert.GreaterOrEqual(UndercoverRules.Count(UndercoverRules.Seen(clues)), 1, "something to see");
                for (var skipped = 0; skipped < UndercoverRules.Questions; skipped++)
                    Assert.GreaterOrEqual(UndercoverRules.Count(clues & ~UndercoverRules.OddAnswer(skipped)), 2, $"{clues} without question {skipped}");
            }
        }

        [Test]
        public void ARealCustomerHasOneOddThingAtTheMostAndNeverABadge()
        {
            var odd = 0;
            for (var i = 0; i < k_Samples; i++)
            {
                var clues = UndercoverRules.Roll(false, i % 2 == 0, Rolls(i));
                Assert.LessOrEqual(UndercoverRules.Count(clues), 1);
                Assert.AreEqual(Clue.None, clues & Clue.Badge);
                if (clues != Clue.None)
                    odd++;
            }
            Assert.AreEqual(UndercoverRules.QuirkChance, odd / (float)k_Samples, 0.05f);
        }

        [Test]
        public void ClumsyOfficersGiveAwayMore()
        {
            for (var i = 0; i < 200; i++)
                Assert.Greater(UndercoverRules.Count(UndercoverRules.Roll(true, true, Rolls(i))),
                    UndercoverRules.Count(UndercoverRules.Roll(true, false, Rolls(i))));
            Assert.IsTrue(UndercoverRules.Clumsy(UndercoverRules.FirstDay));
            Assert.IsFalse(UndercoverRules.Clumsy(UndercoverRules.LastClumsyDay + 1));
        }

        [Test]
        public void HeatBringsMoreOfThemButNeverOnlyThem()
        {
            Assert.Less(UndercoverRules.CopChance(0f), UndercoverRules.CopChance(80f));
            Assert.Less(UndercoverRules.CopChance(500f), 0.7f);
            Assert.Greater(UndercoverRules.CopChance(0f), 0.3f);
        }

        [Test]
        public void OddLinesAndNormalLinesAreNeverTheSame()
        {
            for (var seed = 1; seed < 300; seed++)
            {
                Assert.AreNotEqual(UndercoverLines.Opening(seed, Clue.None), UndercoverLines.Opening(seed, Clue.Opening));
                for (var q = 0; q < UndercoverRules.Questions; q++)
                {
                    var normal = UndercoverLines.Answer(seed, Clue.None, q);
                    Assert.AreNotEqual(normal, UndercoverLines.Answer(seed, UndercoverRules.OddAnswer(q), q));
                    Assert.AreEqual(normal, UndercoverLines.Answer(seed, UndercoverRules.OddAnswer((q + 1) % UndercoverRules.Questions), q));
                }
            }
        }

        [Test]
        public void EveryLineCanComeUp()
        {
            for (var topic = 0; topic < 9; topic++)
            {
                var seen = 0;
                for (var seed = 1; seed < 400; seed++)
                {
                    var line = UndercoverRules.Line(seed * 7919, topic, 3);
                    Assert.That(line, Is.InRange(0, 2));
                    seen |= 1 << line;
                }
                Assert.AreEqual(7, seen, $"topic {topic}");
            }
        }

        [Test]
        public void TheLookIsTheSameEverywhereAndShowsOnlyTheClues()
        {
            for (var seed = 1; seed < 300; seed++)
            {
                var look = StrangerNpc.Look(seed, Clue.None, out var height);
                Assert.AreEqual(look, StrangerNpc.Look(seed, Clue.None, out var again));
                Assert.AreEqual(height, again);
                Assert.AreEqual(NpcAppearance.Badge.None, look.badge);
                Assert.AreEqual(NpcAppearance.Badge.Star, StrangerNpc.Look(seed, Clue.Badge, out _).badge);
                // A real beard under a fake moustache would hide the joke.
                Assert.AreEqual(NpcAppearance.Beard.CleanShaven, StrangerNpc.Look(seed, Clue.Moustache, out _).facialHair);
            }
        }

        [Test]
        public void StrangersPayMoreThanTheStreet()
        {
            Assert.AreEqual(27, UndercoverRules.Price(20));
            Assert.AreEqual(1, UndercoverRules.Price(0));
        }
    }
}
