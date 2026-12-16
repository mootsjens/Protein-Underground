using NUnit.Framework;
using ProteinUnderground.Networking;

namespace ProteinUnderground.Tests
{
    public class LaunchOptionsTests
    {
        [Test]
        public void Parse_NoArguments_DoesNothing()
        {
            var options = LaunchOptions.Parse(new[] { "ProteinUnderground.exe" });
            Assert.IsFalse(options.Host);
            Assert.IsFalse(options.Join);
            Assert.AreEqual("", options.Name);
            Assert.AreEqual("", options.Profile);
        }

        [Test]
        public void Parse_HostWithName()
        {
            var options = LaunchOptions.Parse(new[] { "game.exe", "-name", "Ron", "-HOST" });
            Assert.IsTrue(options.Host);
            Assert.IsFalse(options.Join);
            Assert.AreEqual("Ron", options.Name);
        }

        [Test]
        public void Parse_JoinCode_IsUpperCased()
        {
            var options = LaunchOptions.Parse(new[] { "game.exe", "-join", " abc123 ", "-profile", "two" });
            Assert.IsTrue(options.Join);
            Assert.AreEqual("ABC123", options.JoinCode);
            Assert.AreEqual("two", options.Profile);
        }

        [Test]
        public void Parse_FlagWithoutValue_IsIgnored()
        {
            var options = LaunchOptions.Parse(new[] { "game.exe", "-join", "-name" });
            Assert.IsFalse(options.Join);
            Assert.AreEqual("", options.Name);
        }

        [Test]
        public void Parse_HostWins_OverJoin()
        {
            var options = LaunchOptions.Parse(new[] { "game.exe", "-join", "ABC", "-host" });
            Assert.IsTrue(options.Host);
            Assert.IsFalse(options.Join);
        }

        [Test]
        public void SanitizeProfile_KeepsSafeCharactersOnly()
        {
            Assert.AreEqual("player_2-b", LaunchOptions.SanitizeProfile("player_2-b!? é"));
            Assert.AreEqual(30, LaunchOptions.SanitizeProfile(new string('a', 40)).Length);
            Assert.AreEqual("", LaunchOptions.SanitizeProfile(null));
        }
    }
}
