using NUnit.Framework;
using ProteinUnderground.Regime;

namespace ProteinUnderground.Tests
{
    /// <summary>0.1.33: street events, one day at a time.</summary>
    public class StreetEventTests
    {
        [Test]
        public void NoEvents_BeforeTheFirstDay_OrWithoutAny()
        {
            Assert.That(StreetEventRules.Pick(1, 42, 7, 1f, 2), Is.EqualTo(StreetEventRules.None), "day one is the Kevin Job");
            Assert.That(StreetEventRules.Pick(5, 42, 0, 1f, 2), Is.EqualTo(StreetEventRules.None));
            Assert.That(StreetEventRules.Pick(5, 42, 7, 0f, 2), Is.EqualTo(StreetEventRules.None), "chance 0: never");
        }

        [Test]
        public void TheSameSeed_GivesTheSameDay_AndNeverTheSameEventTwiceInARow()
        {
            for (var seed = 1; seed < 40; seed++)
            {
                var yesterday = StreetEventRules.None;
                for (var day = 2; day < 30; day++)
                {
                    var today = StreetEventRules.Pick(day, seed, 7, 1f, 2);
                    Assert.That(today, Is.InRange(0, 6), "chance 1: always an event");
                    Assert.That(today, Is.EqualTo(StreetEventRules.Pick(day, seed, 7, 1f, 2)), "a loaded game gets the same event");
                    Assert.That(today, Is.Not.EqualTo(yesterday), $"seed {seed}, day {day}");
                    yesterday = today;
                }
            }
        }

        [Test]
        public void AnEvent_WorksLikeADecree_AndSaysWhatItDoes()
        {
            var drizzle = new StreetEvent { Id = "drizzle", Title = "Drizzle", Text = "It's drizzling.", SuspicionMultiplier = 0.7f };
            var decree = drizzle.AsDecree();
            Assert.That(decree.SuspicionMultiplier, Is.EqualTo(0.7f));
            Assert.That(decree.BaseWeight, Is.EqualTo(0f), "never picked as a real decree");
            Assert.That(drizzle.AsDecree(), Is.SameAs(decree), "made once");
            Assert.That(new RegimeModifiers(new[] { decree }).SuspicionMultiplier, Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(StreetEventRules.Announcement(drizzle, 21f), Does.StartWith("It's drizzling.").And.Contain("friendlier"));
        }

        [Test]
        public void APowerCut_MakesTheBlenderQuieter_AndARivalCrewTakesOrders()
        {
            var cut = new StreetEvent { Id = "power_cut", NoiseMultiplier = 0.4f };
            var rival = new StreetEvent { Id = "rival_crew", OrderChanceMultiplier = 0.6f };
            var both = new RegimeModifiers(new[] { cut.AsDecree(), rival.AsDecree() });
            Assert.That(both.NoiseMultiplier, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(both.OrderChanceMultiplier, Is.EqualTo(0.6f).Within(0.001f));
            var settings = UnityEngine.ScriptableObject.CreateInstance<ProteinUnderground.Powder.BlendSettings>();
            Assert.That(ProteinUnderground.Powder.BlendRules.HearRadius(false, settings, 0.4f), Is.EqualTo(settings.HearRadius * 0.4f).Within(0.001f));
        }

        [Test]
        public void ClerkParsnip_LosesOneDecreePerDecree_ForAPrice_FromSupplier()
        {
            Assert.That(RegimeRules.CheckRepeal(false, 2, 2, true, 300, 300), Is.EqualTo(RepealResult.Ok));
            Assert.That(RegimeRules.CheckRepeal(false, 1, 2, true, 999, 300), Is.EqualTo(RepealResult.RankTooLow));
            Assert.That(RegimeRules.CheckRepeal(false, 2, 2, false, 999, 300), Is.EqualTo(RepealResult.NotActive));
            Assert.That(RegimeRules.CheckRepeal(true, 2, 2, true, 999, 300), Is.EqualTo(RepealResult.AlreadyUsed));
            Assert.That(RegimeRules.CheckRepeal(false, 2, 2, true, 299, 300), Is.EqualTo(RepealResult.TooPoor));
        }
    }
}
