using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProteinUnderground.Progress;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Tests
{
    /// <summary>What a Kingpin and a Liberator can buy: the catalogue itself, the numbers and the words.</summary>
    public class LateGameTests
    {
        static ProgressSettings Progress => AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset");
        static RunnerSettings Runners => AssetDatabase.LoadAssetAtPath<RunnerSettings>("Assets/_Project/Data/Runners/RunnerSettings.asset");

        [TestCase(26, "cargo_bikes", UpgradeEffect.CargoBikes, 3000, 4, false)]
        [TestCase(27, "ministry_friend", UpgradeEffect.MinistryFriend, 4500, 4, true)]
        [TestCase(28, "pirate_radio", UpgradeEffect.PirateRadio, 6000, 4, true)]
        [TestCase(29, "crew_statue", UpgradeEffect.CrewStatue, 8000, 5, false)]
        [TestCase(30, "shake_fountain", UpgradeEffect.ShakeFountain, 12000, 5, false)]
        public void Catalogue_HasThem_AfterEverythingOlder(int index, string id, UpgradeEffect effect, int cost, int rank, bool blackMarket)
        {
            var entry = Progress.Upgrades[index];
            Assert.That((entry.Id, entry.Effect, entry.Cost, entry.RequiredRank, entry.BlackMarket), Is.EqualTo((id, effect, cost, rank, blackMarket)));
            Assert.That(ProgressRules.CanBuy(Progress.Upgrades, index, 0, rank - 1, true, 99999), Is.EqualTo(UpgradeResult.RankTooLow));
            Assert.That(ProgressRules.CanBuy(Progress.Upgrades, index, 0, rank, true, cost), Is.EqualTo(UpgradeResult.Ok));
            var mask = ProgressRules.WithUpgrade(0, index);
            Assert.That(ProgressRules.Owns(mask, index) && ProgressRules.Has(mask, Progress.Upgrades, effect), "it fits in the save");
        }

        [Test]
        public void Catalogue_IsFull()
        {
            Assert.That(Progress.Upgrades.Count, Is.LessThanOrEqualTo(31), "an int has room for 31: the next one needs a wider save");
            Assert.That(Progress.Upgrades.Select(u => u.Id).Distinct().Count(), Is.EqualTo(Progress.Upgrades.Count));
        }

        [Test]
        public void RankUpBanners_NameThem()
        {
            foreach (var word in new[] { "bikes", "friend", "radio" })
                StringAssert.Contains(word, Progress.Ranks[4].Unlocks);
            foreach (var word in new[] { "statue", "fountain" })
                StringAssert.Contains(word, Progress.Ranks[5].Unlocks);
        }

        [Test]
        public void Factors_AreOneUntilTheCrewOwnsThem()
        {
            var all = ProgressRules.WithUpgrade(ProgressRules.WithUpgrade(ProgressRules.WithUpgrade(ProgressRules.WithUpgrade(0, 26), 27), 28), 30);
            foreach (var (effect, factor) in new[] { (UpgradeEffect.CargoBikes, 1.35f), (UpgradeEffect.MinistryFriend, 2f), (UpgradeEffect.PirateRadio, 1.25f), (UpgradeEffect.ShakeFountain, .9f) })
            {
                Assert.That(ProgressRules.Factor(0, Progress.Upgrades, effect), Is.EqualTo(1f));
                Assert.That(ProgressRules.Factor(all, Progress.Upgrades, effect), Is.EqualTo(factor).Within(1e-4f));
            }
        }

        [Test]
        public void CargoBikes_MakeEveryRunnerFaster()
        {
            foreach (var trait in new[] { 0f, .5f, 1f })
                Assert.That(RunnerRules.WalkSpeed(trait, Runners, 1.35f), Is.EqualTo(RunnerRules.WalkSpeed(trait, Runners) * 1.35f).Within(1e-4f));
        }

        [TestCase(4, 1f, 4)]
        [TestCase(4, 1.25f, 5)]
        [TestCase(6, 1.25f, 8)]
        [TestCase(8, 1.25f, 10)]
        [TestCase(8, .5f, 8)]
        public void Radio_MakesRoomForItsOrders(int most, float factor, int expected) =>
            Assert.That(LateGameRules.OpenOrders(most, factor), Is.EqualTo(expected));

        [Test]
        public void EveryPurchase_IsAnnounced()
        {
            foreach (var entry in Progress.Upgrades)
            {
                var (sender, text) = LateGameRules.Announcement(entry.Effect, "BIG GAINS");
                Assert.That(string.IsNullOrEmpty(text), Is.EqualTo(entry.RequiredRank < 4), entry.Id);
                Assert.That(string.IsNullOrEmpty(sender), Is.EqualTo(string.IsNullOrEmpty(text)), entry.Id);
            }
            StringAssert.Contains("BIG GAINS", LateGameRules.Announcement(UpgradeEffect.CrewStatue, "BIG GAINS").text);
            StringAssert.Contains("unknown person", LateGameRules.Announcement(UpgradeEffect.CrewStatue, " ").text);
        }

        [Test]
        public void Screens_OnlyDenyWhatIsThere()
        {
            var slogans = new List<string> { "MEAT IS DEFEAT!" };
            LateGameRules.AddSlogans(slogans, false, false, false);
            Assert.That(slogans.Count, Is.EqualTo(1));
            LateGameRules.AddSlogans(slogans, true, true, true);
            Assert.That(slogans.Count, Is.EqualTo(4));
            foreach (var line in slogans.SelectMany(s => s.Split('\n')))
                Assert.That(line.Length, Is.LessThanOrEqualTo(22), line); // the widest line on the billboards already
        }

        [Test]
        public void Radio_TextsNowAndThen()
        {
            Assert.That(Enumerable.Range(1, 9).Count(LateGameRules.RadioTexts), Is.EqualTo(3));
            Assert.That(LateGameRules.RadioLine(-7), Is.Not.Empty);
        }

        [Test]
        public void Statue_CarriesTheBrand_InLettersThatFit()
        {
            Assert.That(LateGameRules.StatueName(null), Is.EqualTo("THE CREW"));
            Assert.That(LateGameRules.StatueName(" Whey Better "), Is.EqualTo("WHEY BETTER"));
            var longest = new string('W', Powder.BlendRules.MaxNameLength);
            Assert.That(LateGameRules.StatueLetters(longest), Is.LessThan(LateGameRules.StatueLetters("THE CREW")));
        }

        [Test]
        public void Statue_BelieversAreAppalled_AndNobodyShowsOffNearAnOfficer()
        {
            foreach (var roll in new[] { 0f, .5f, .99f })
            {
                Assert.That(LateGameRules.StatueMood(true, false, roll), Is.EqualTo(DealMood.Appalled));
                Assert.That(LateGameRules.StatueMood(false, true, roll), Is.EqualTo(DealMood.Gawp));
            }
            foreach (var mood in new[] { DealMood.Gawp, DealMood.Flex, DealMood.Clap, DealMood.Appalled })
                Assert.That(LateGameRules.StatueLine(mood, 3), Is.Not.Empty);
        }

        [Test]
        public void Statue_StandsClearOfThePathsThePondAndTheClass()
        {
            var spot = new Vector2(CrewStatue.Spot.x, CrewStatue.Spot.z);
            // Its square turned any way at all, and room for somebody to walk past.
            var reach = CrewStatue.Half * 1.42f;
            Assert.That(Vector2.Distance(spot, new Vector2(0f, 12f)) - reach, Is.GreaterThan(3.3f), "the bandstand's steps");
            Assert.That(Vector2.Distance(spot, new Vector2(WillowGreen.PondCentre.x, WillowGreen.PondCentre.z)) - reach, Is.GreaterThan(6f), "the pond");
            for (var i = 0; i < 8; i++)
                Assert.That(Vector2.Distance(spot, new Vector2(YogaClass.MatAt(i).x, YogaClass.MatAt(i).z)) - reach, Is.GreaterThan(5f), "a mat");
            Assert.That(18f - 2.55f / 2f - spot.y, Is.GreaterThan(CrewStatue.Half), "the north path");
            Assert.That(5.8f - 1f - spot.x, Is.GreaterThan(CrewStatue.Half), "the garden path");
        }
    }
}
