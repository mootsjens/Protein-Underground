using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Tests
{
    public class VideoSettingsTests
    {
        static readonly Vector2Int s_Native = new(2560, 1440);
        static readonly Vector2Int[] s_Monitor =
        {
            new(640, 480), new(1280, 720), new(1280, 720), new(1920, 1080), new(1920, 1200), new(2560, 1440), new(3840, 2160),
        };

        [Test]
        public void FullScreen_OffersEveryUsableSizeOnce()
        {
            var sizes = VideoSettings.Sizes(s_Monitor, s_Native, false);
            CollectionAssert.AreEqual(new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(1920, 1200), s_Native }, sizes);
        }

        [Test]
        public void Window_IsAlwaysSmallerThanTheMonitor()
        {
            var sizes = VideoSettings.Sizes(s_Monitor, s_Native, true);
            Assert.That(sizes, Has.Count.EqualTo(3));
            Assert.That(sizes.All(s => s.x < s_Native.x && s.y < s_Native.y));
        }

        [Test]
        public void SmallMonitor_StillHasASize([Values] bool windowed)
        {
            var native = new Vector2Int(1024, 600);
            CollectionAssert.AreEqual(new[] { native }, VideoSettings.Sizes(new[] { native }, native, windowed));
        }

        [Test]
        public void KeptSize_ThatNoLongerFits_FallsBackToTheDefault()
        {
            var big = new Vector2Int(3840, 2160);
            Assert.AreEqual(s_Native, VideoSettings.Fit(big, s_Native, false));
            Assert.AreEqual(VideoSettings.Smallest, VideoSettings.Fit(big, s_Native, true));
            Assert.AreEqual(s_Native, VideoSettings.Fit(Vector2Int.zero, s_Native, false));
            Assert.AreEqual(new Vector2Int(1600, 900), VideoSettings.Fit(new Vector2Int(1600, 900), s_Native, true));
        }

        [Test]
        public void Step_GoesRound_AndFindsItsWayFromADraggedWindow()
        {
            var sizes = VideoSettings.Sizes(s_Monitor, s_Native, false);
            Assert.AreEqual(sizes[1], VideoSettings.Step(sizes, sizes[0], 1));
            Assert.AreEqual(sizes[3], VideoSettings.Step(sizes, sizes[0], -1));
            Assert.AreEqual(sizes[0], VideoSettings.Step(sizes, sizes[3], 1));
            var dragged = new Vector2Int(1500, 801);
            Assert.AreEqual(sizes[1], VideoSettings.Step(sizes, dragged, 1));
            Assert.AreEqual(sizes[0], VideoSettings.Step(sizes, dragged, -1));
            Assert.AreEqual(sizes[3], VideoSettings.Step(sizes, new Vector2Int(5000, 900), -1));
        }

        [Test]
        public void CommandLine_DecidesTheScreen_OnlyWhenItSaysSo()
        {
            Assert.IsFalse(VideoSettings.SetsScreen(new[] { "PU.exe", "-name", "Host", "-host" }));
            Assert.IsTrue(VideoSettings.SetsScreen(new[] { "PU.exe", "-host", "-screen-fullscreen", "0" }));
            Assert.IsTrue(VideoSettings.SetsScreen(new[] { "PU.exe", "-Screen-Width", "1280" }));
        }

        [Test]
        public void EveryQuality_HasItsOwnLevelInTheProject()
        {
            for (var i = 0; i < VideoSettings.Qualities; i++)
            {
                var level = System.Array.IndexOf(QualitySettings.names, VideoSettings.LevelName(i));
                Assert.That(level, Is.GreaterThanOrEqualTo(0), VideoSettings.LevelName(i));
                Assert.IsNotNull(QualitySettings.GetRenderPipelineAssetAt(level), VideoSettings.LevelName(i));
            }
            Assert.AreEqual(VideoSettings.Qualities, Enumerable.Range(0, VideoSettings.Qualities)
                .Select(i => QualitySettings.GetRenderPipelineAssetAt(System.Array.IndexOf(QualitySettings.names, VideoSettings.LevelName(i))))
                .Distinct().Count());
        }

        [Test]
        public void Menu_HasEveryRow_AndTheControlsScreenIsNotInsideThePauseMenu()
        {
            var menu = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/GameMenu.uxml").CloneTree();
            var pause = menu.Q("pauseMenu");
            foreach (var row in new[] { "videoMode", "videoSize", "videoVSync", "videoLimit", "videoQuality" })
            {
                Assert.IsNotNull(pause.Q<Button>(row + "Less"), row);
                Assert.IsNotNull(pause.Q<Button>(row + "More"), row);
                Assert.IsNotNull(pause.Q<Label>(row + "Value"), row);
            }
            // The pause menu hides while the controls show.
            Assert.IsNotNull(menu.Q("controlsPanel"));
            Assert.IsNull(pause.Q("controlsPanel"));
        }

        [Test]
        public void PlayerCamera_ShowsThePictureEffects()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var data = player.GetComponentInChildren<Camera>(true).GetComponent("UniversalAdditionalCameraData");
            Assert.IsNotNull(data);
            Assert.IsTrue(new SerializedObject(data).FindProperty("m_RenderPostProcessing").boolValue);
        }
    }
}
