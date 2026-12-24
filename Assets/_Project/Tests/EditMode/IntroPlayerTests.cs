using NUnit.Framework;
using ProteinUnderground.Networking;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;

namespace ProteinUnderground.Tests
{
    /// <summary>The intro film shown the first time the game is opened.</summary>
    public class IntroPlayerTests
    {
        [Test]
        public void PlaysByItself_OnlyTheFirstTime()
        {
            var normal = LaunchOptions.Parse(new[] { "game.exe" });
            Assert.That(IntroPlayer.PlaysAtLaunch(false, normal), Is.True);
            Assert.That(IntroPlayer.PlaysAtLaunch(true, normal), Is.False);
        }

        [Test]
        public void NeverHoldsUp_AGameStartedFromTheCommandLine()
        {
            Assert.That(IntroPlayer.PlaysAtLaunch(false, LaunchOptions.Parse(new[] { "game.exe", "-host" })), Is.False);
            Assert.That(IntroPlayer.PlaysAtLaunch(false, LaunchOptions.Parse(new[] { "game.exe", "-join", "ABC123" })), Is.False);
        }

        [Test]
        public void TheFilm_IsInTheGame_Widescreen_WithSound()
        {
            var film = Resources.Load<VideoClip>(IntroPlayer.FilmPath);
            Assert.That(film, Is.Not.Null);
            Assert.That(film.length, Is.InRange(90d, 110d));
            Assert.That(film.width * 9, Is.EqualTo(film.height * 16));
            Assert.That(film.audioTrackCount, Is.EqualTo(1));
        }

        [Test]
        public void TheMenu_HasEverythingTheFilmNeeds()
        {
            var menu = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/GameMenu.uxml").CloneTree();
            Assert.That(menu.Q<Button>("watchIntroButton"), Is.Not.Null);
            var screen = menu.Q("introFilm");
            Assert.That(screen, Is.Not.Null);
            Assert.That(screen.Q<Image>("introPicture"), Is.Not.Null);
            Assert.That(screen.Q("introSkipFill"), Is.Not.Null);
        }
    }
}
