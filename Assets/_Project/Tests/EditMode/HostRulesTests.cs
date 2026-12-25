using NUnit.Framework;
using ProteinUnderground.Networking;

namespace ProteinUnderground.Tests
{
    public class HostRulesTests
    {
        [TestCase(false, false, false, 0f, HostStep.Wait)]
        [TestCase(false, false, false, 7.9f, HostStep.Wait)]
        [TestCase(false, false, false, 8f, HostStep.Offline)]
        [TestCase(true, false, false, 0.1f, HostStep.Offline)]
        [TestCase(true, true, false, 0.1f, HostStep.Online)]
        [TestCase(true, true, true, 3f, HostStep.Online)]
        [TestCase(true, true, true, 60f, HostStep.Online)]
        public void Next_GoesAheadOffline_WhenServicesRefuseOrTakeTooLong(bool answered, bool session, bool started, float waited, HostStep expected) =>
            Assert.AreEqual(expected, HostRules.Next(answered, session, started, waited));

        [Test]
        public void Next_WorldAlreadyStarted_WaitsLonger_ThenNeedsANewScene()
        {
            Assert.AreEqual(HostStep.Wait, HostRules.Next(false, false, true, 8f));
            Assert.AreEqual(HostStep.OfflineInNewScene, HostRules.Next(false, false, true, HostRules.PatienceSeconds + HostRules.StartedExtraSeconds));
            Assert.AreEqual(HostStep.OfflineInNewScene, HostRules.Next(true, false, true, 3f));
        }

        [Test]
        public void Texts_SayOffline_InsteadOfACode()
        {
            Assert.AreEqual("OFFLINE", HostRules.HudCode(true, "ABC123"));
            Assert.AreEqual("Friends can't join this game.", HostRules.HudPlayers(true, 1, 4));
            Assert.AreEqual("OFFLINE: friends can't join this game.", HostRules.PauseCode(true, true, "ABC123"));
        }

        [Test]
        public void Texts_Online_AreAsBefore()
        {
            Assert.AreEqual("CODE: ABC123", HostRules.HudCode(false, "ABC123"));
            Assert.AreEqual("Players: 2/4", HostRules.HudPlayers(false, 2, 4));
            Assert.AreEqual("Your join code: ABC123", HostRules.PauseCode(false, true, "ABC123"));
            Assert.AreEqual("Join code: ABC123", HostRules.PauseCode(false, false, "ABC123"));
        }

        [Test]
        public void IsOldSelf_OnlyTheSameAccount()
        {
            Assert.IsTrue(HostRules.IsOldSelf("abc", "abc", false), "back after a crash");
            Assert.IsFalse(HostRules.IsOldSelf("abc", "def", false), "somebody else, whatever their name");
            Assert.IsFalse(HostRules.IsOldSelf("abc", "abc", true), "the host never goes");
            Assert.IsFalse(HostRules.IsOldSelf("", "", false), "no accounts offline");
            Assert.IsFalse(HostRules.IsOldSelf(null, null, false));
        }

        [Test]
        public void LaunchOptions_TestServices()
        {
            var options = LaunchOptions.Parse(new[] { "game.exe", "-services", "hang", "-patience", "1.5" });
            Assert.AreEqual(TestServices.Hang, options.Services);
            Assert.AreEqual(1.5f, options.Patience);
            options = LaunchOptions.Parse(new[] { "game.exe", "-services", "maybe", "-patience", "soon" });
            Assert.AreEqual(TestServices.Normal, options.Services);
            Assert.AreEqual(HostRules.PatienceSeconds, options.Patience);
            Assert.AreEqual(TestServices.Normal, LaunchOptions.Parse(new[] { "game.exe" }).Services);
        }
    }
}
