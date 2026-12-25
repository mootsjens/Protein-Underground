using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>The picture settings in the Escape menu (see <see cref="VideoSettings"/>): a row each, with a button either side.</summary>
    public partial class GameMenuController
    {
        /// <summary>Changing the screen makes it flicker, so wait until the player stops clicking through the sizes.</summary>
        const long k_ScreenDelay = 600;

        VisualElement m_VideoBox;
        IVisualElementScheduledItem m_ScreenChange;
        bool m_PickedWindowed;
        Vector2Int m_PickedSize;

        void BindVideo(VisualElement root)
        {
            m_VideoBox = root.Q("videoBox");
            if (m_VideoBox == null)
                return;
            m_ScreenChange = m_VideoBox.schedule.Execute(() => VideoSettings.SetScreen(m_PickedWindowed, m_PickedSize));
            m_ScreenChange.Pause();
            BindRow("videoMode", _ =>
            {
                m_PickedWindowed = !m_PickedWindowed;
                m_PickedSize = VideoSettings.Fit(Vector2Int.zero, VideoSettings.Native, m_PickedWindowed);
                m_ScreenChange.ExecuteLater(k_ScreenDelay);
            });
            BindRow("videoSize", step =>
            {
                m_PickedSize = VideoSettings.Step(VideoSettings.Sizes(m_PickedWindowed), m_PickedSize, step);
                m_ScreenChange.ExecuteLater(k_ScreenDelay);
            });
            BindRow("videoVSync", _ => VideoSettings.VSync = !VideoSettings.VSync);
            BindRow("videoLimit", step =>
            {
                var limits = VideoSettings.FrameLimits;
                VideoSettings.FrameLimit = limits[VideoSettings.Wrap(Array.IndexOf(limits, VideoSettings.FrameLimit) + step, limits.Length)];
            });
            BindRow("videoQuality", step =>
                VideoSettings.Quality = VideoSettings.Wrap(VideoSettings.Quality + step, VideoSettings.Qualities));
            // Alt+Enter, or dragging the window's edge.
            root.RegisterCallback<GeometryChangedEvent>(_ => ReadScreen());
            ReadScreen();
        }

        void BindRow(string row, Action<int> change)
        {
            m_VideoBox.Q<Button>(row + "Less").clicked += () => { change(-1); ShowVideo(); };
            var more = m_VideoBox.Q<Button>(row + "More");
            more.clicked += () => { change(1); ShowVideo(); };
            // Nothing is further right, so the focus would jump to LEAVE GAME, just before the player presses A again.
            more.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction != NavigationMoveEvent.Direction.Right)
                    return;
                e.StopPropagation();
                more.focusController.IgnoreEvent(e);
            });
        }

        void ReadScreen()
        {
            if (m_VideoBox == null)
                return;
            m_PickedWindowed = VideoSettings.Windowed;
            m_PickedSize = VideoSettings.Size;
            ShowVideo();
        }

        void ShowVideo()
        {
            void Show(string row, string text) => m_VideoBox.Q<Label>(row + "Value").text = text;
            Show("videoMode", m_PickedWindowed ? "Window" : "Full screen");
            Show("videoSize", $"{m_PickedSize.x} x {m_PickedSize.y}");
            Show("videoVSync", VideoSettings.VSync ? "On" : "Off");
            var limit = VideoSettings.FrameLimit;
            Show("videoLimit", VideoSettings.VSync ? "Set by V-Sync" : limit == VideoSettings.Unlimited ? "Unlimited" : $"{limit} fps");
            Show("videoQuality", VideoSettings.QualityName(VideoSettings.Quality));
            m_VideoBox.Q("videoLimit").SetEnabled(!VideoSettings.VSync);
        }
    }
}
