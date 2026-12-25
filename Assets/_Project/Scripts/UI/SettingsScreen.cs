using System;
using System.Collections.Generic;
using System.Globalization;
using ProteinUnderground.Audio;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    public enum SettingsPage { Picture, Sound, Controls, Keys }

    /// <summary>
    /// The settings, opened from the main menu and from the pause menu: a page each for picture, sound, controls and keys.
    /// Everything works straight away and is kept on this PC. Fills the empty pages in GameMenu.uxml.
    /// </summary>
    public sealed partial class SettingsScreen
    {
        const string k_Hidden = "hidden";
        /// <summary>Changing the screen makes it flicker, so wait until the player stops clicking through the sizes.</summary>
        const long k_ScreenDelay = 600;

        static readonly string[] s_PageHelp =
        {
            "How the Burrows look. The Ministry recommends grey.",
            "How the Burrows sound. The Ministry recommends silence.",
            "How you move and look around.",
            "Pick a key, then press the new one. If it was already in use, the two swap places.",
        };

        readonly VisualElement m_Panel;
        readonly Action m_Closed;
        readonly Label m_Help;
        readonly Button m_Reset;
        readonly Button[] m_Tabs = new Button[4];
        readonly VisualElement[] m_Pages = new VisualElement[4];
        /// <summary>One for every row: shows the setting as it is now.</summary>
        readonly List<Action> m_Show = new();
        readonly IVisualElementScheduledItem m_ScreenChange;

        bool m_PickedWindowed, m_SeenWindowed;
        Vector2Int m_PickedSize, m_SeenSize;

        public bool IsOpen { get; private set; }
        public SettingsPage Page { get; private set; }

        /// <summary>What a gamepad starts on.</summary>
        public VisualElement FirstFocus => m_Tabs[(int)Page];

        public SettingsScreen(VisualElement root, Action closed)
        {
            m_Panel = root.Q("settings");
            m_Closed = closed;
            m_Help = m_Panel.Q<Label>("settingsHelp");
            m_Reset = m_Panel.Q<Button>("settingsReset");
            m_Reset.clicked += ResetPage;
            m_Panel.Q<Button>("settingsBack").clicked += Close;
            for (var i = 0; i < m_Tabs.Length; i++)
            {
                var page = (SettingsPage)i;
                m_Tabs[i] = m_Panel.Q<Button>("settingsTab" + page);
                m_Tabs[i].clicked += () => Turn(page);
                m_Tabs[i].RegisterCallback<FocusInEvent>(e => EnterTabs(page, e.relatedTarget as VisualElement));
                m_Pages[i] = m_Panel.Q("settingsPage" + page);
            }

            m_ScreenChange = root.schedule.Execute(() => VideoSettings.SetScreen(m_PickedWindowed, m_PickedSize));
            m_ScreenChange.Pause();

            BuildPicture(m_Pages[(int)SettingsPage.Picture]);
            BuildSound(m_Pages[(int)SettingsPage.Sound]);
            BuildControls(m_Pages[(int)SettingsPage.Controls]);
            BuildKeys((ScrollView)m_Pages[(int)SettingsPage.Keys]);
            ReadScreen();
            Turn(SettingsPage.Picture);
        }

        public void Open(SettingsPage page)
        {
            IsOpen = true;
            ReadScreen();
            ((ScrollView)m_Pages[(int)SettingsPage.Keys]).scrollOffset = Vector2.zero;
            Turn(page);
        }

        public void Close()
        {
            StopListening();
            if (!IsOpen)
                return;
            IsOpen = false;
            PlayerPrefs.Save(); // not only when the game closes: a crash would lose it
            m_Closed?.Invoke();
        }

        /// <summary>Esc or B: first out of picking a key, then out of the settings.</summary>
        public void Back()
        {
            if (!StopListening())
                Close();
        }

        /// <summary>Every frame while it is open.</summary>
        public void Tick()
        {
            if (!IsOpen)
                return;
            // Alt+Enter, or dragging the window's edge. The menu itself may not change shape, so look at the screen.
            if (m_SeenWindowed != VideoSettings.Windowed || m_SeenSize != VideoSettings.Size)
                ReadScreen();
            if (Listen())
                return;
            var pad = Gamepad.current;
            if (pad == null)
                return;
            var turn = (pad.rightShoulder.wasPressedThisFrame ? 1 : 0) - (pad.leftShoulder.wasPressedThisFrame ? 1 : 0);
            if (turn == 0)
                return;
            Turn((SettingsPage)VideoSettings.Wrap((int)Page + turn, m_Tabs.Length));
            FirstFocus.Focus();
        }

        void Turn(SettingsPage page)
        {
            StopListening();
            Page = page;
            for (var i = 0; i < m_Tabs.Length; i++)
            {
                m_Tabs[i].EnableInClassList("settings-tab--on", i == (int)page);
                m_Pages[i].EnableInClassList(k_Hidden, i != (int)page);
            }
            m_Reset.text = $"RESET {page.ToString().ToUpperInvariant()}";
            Help(null);
            ShowAll();
        }

        /// <summary>Up from the rows goes to the nearest tab, which may be another page's. Start on the one that is open.</summary>
        void EnterTabs(SettingsPage tab, VisualElement from)
        {
            if (tab == Page || from == null || Array.IndexOf(m_Tabs, from) >= 0 || Mouse.current is { leftButton: { isPressed: true } })
                return;
            m_Panel.schedule.Execute(() => FirstFocus.Focus());
        }

        void ShowAll()
        {
            foreach (var show in m_Show)
                show();
        }

        void Help(string text) => m_Help.text = string.IsNullOrEmpty(text) ? s_PageHelp[(int)Page] : text;

        // ================================================================ the pages

        void BuildPicture(VisualElement page)
        {
            Title(page, "SCREEN");
            Choice(page, "videoMode", "Display", "Full screen, or a window you can drag around.",
                () => m_PickedWindowed ? "Window" : "Full screen", _ =>
                {
                    m_PickedWindowed = !m_PickedWindowed;
                    m_PickedSize = VideoSettings.Fit(Vector2Int.zero, VideoSettings.Native, m_PickedWindowed);
                    m_ScreenChange.ExecuteLater(k_ScreenDelay);
                });
            Choice(page, "videoSize", "Resolution", "Lower runs faster, higher looks sharper.",
                () => $"{m_PickedSize.x} x {m_PickedSize.y}", step =>
                {
                    m_PickedSize = VideoSettings.Step(VideoSettings.Sizes(m_PickedWindowed), m_PickedSize, step);
                    m_ScreenChange.ExecuteLater(k_ScreenDelay);
                });
            Choice(page, "videoVSync", "V-Sync", "Keeps pace with your monitor, so the picture never tears.",
                () => OnOff(VideoSettings.VSync), _ => VideoSettings.VSync = !VideoSettings.VSync);
            Choice(page, "videoLimit", "Frame limit", "Fewer frames keep your PC cooler and quieter. Needs V-Sync off.",
                () => VideoSettings.VSync ? "Set by V-Sync"
                    : VideoSettings.FrameLimit == VideoSettings.Unlimited ? "Unlimited" : $"{VideoSettings.FrameLimit} fps",
                step =>
                {
                    var limits = VideoSettings.FrameLimits;
                    VideoSettings.FrameLimit = limits[VideoSettings.Wrap(Array.IndexOf(limits, VideoSettings.FrameLimit) + step, limits.Length)];
                }, () => !VideoSettings.VSync);
            Choice(page, "videoQuality", "Graphics", "Try Medium or Low if the game stutters.",
                () => VideoSettings.QualityName(VideoSettings.Quality),
                step => VideoSettings.Quality = VideoSettings.Wrap(VideoSettings.Quality + step, VideoSettings.Qualities));

            Title(page, "CAMERA");
            Slide(page, "fieldOfView", "Field of view", "How much you see at once. Wider can help if you get motion sick.",
                FirstPersonController.MinView, FirstPersonController.MaxView,
                () => FirstPersonController.FieldOfView, v => FirstPersonController.FieldOfView = v, v => $"{Mathf.RoundToInt(v)}\u00b0");
            Slide(page, "cameraBob", "Camera bob", "How much the view bounces with your steps. 0% keeps it still.",
                0, 1, () => FirstPersonController.CameraBob, v => FirstPersonController.CameraBob = v, Percent);
        }

        void BuildSound(VisualElement page)
        {
            Title(page, "VOLUME");
            Volume(page, AudioBus.Master, "Master", "Everything at once.");
            Volume(page, AudioBus.Music, "Music", "The soundtrack of your crimes.");
            Volume(page, AudioBus.Ambience, "Ambience", "Weather, birds and crickets.");
            Volume(page, AudioBus.Sfx, "Effects", "Footsteps, tackles, doors and chewing.");
            Volume(page, AudioBus.Ui, "Phone + menus", "Texts, buzzing and buttons.");
            Volume(page, AudioBus.Voice, "Voices", "Townsfolk, officers and the Minister's films.");
            Title(page, "OTHER WINDOWS");
            Choice(page, "soundBackground", "Play in background", "Whether you still hear the game while you're in another window.",
                () => OnOff(AudioVolumes.InBackground), _ => AudioVolumes.InBackground = !AudioVolumes.InBackground);
        }

        void BuildControls(VisualElement page)
        {
            Title(page, "LOOKING AROUND");
            Slide(page, "mouseSensitivity", "Mouse speed", "How fast you turn with the mouse.",
                FirstPersonController.MinSensitivity, FirstPersonController.MaxSensitivity,
                () => FirstPersonController.MouseSensitivity, v => FirstPersonController.MouseSensitivity = v, Times);
            Slide(page, "stickSpeed", "Stick speed", "How fast you turn with a gamepad.",
                ControlSettings.MinStick, ControlSettings.MaxStick,
                () => ControlSettings.StickSpeed, v => ControlSettings.StickSpeed = v, Times);
            Choice(page, "invertLook", "Invert up and down", "Push up to look down, for the mouse and the gamepad.",
                () => OnOff(ControlSettings.InvertLook), _ => ControlSettings.InvertLook = !ControlSettings.InvertLook);
            Title(page, "MOVING");
            Choice(page, "toggleSprint", "Sprint", "Hold the key, or press it once and keep going until you stop walking.",
                () => HoldOrPress(ControlSettings.ToggleSprint), _ => ControlSettings.ToggleSprint = !ControlSettings.ToggleSprint);
            Choice(page, "toggleCrouch", "Crouch", "Hold the key, or press it once to crouch and again to stand up.",
                () => HoldOrPress(ControlSettings.ToggleCrouch), _ => ControlSettings.ToggleCrouch = !ControlSettings.ToggleCrouch);
            Title(page, "GAMEPAD");
            Slide(page, "rumble", "Vibration", "How hard the controller shakes when you are tackled, land hard, eat or drink.",
                0, 1, () => Rumble.Strength, v =>
                {
                    Rumble.Strength = v;
                    Rumble.Play(RumbleKind.Shrug); // so they can feel what they picked
                }, Percent);
        }

        void ResetPage()
        {
            StopListening();
            switch (Page)
            {
                case SettingsPage.Picture:
                    VideoSettings.VSync = true;
                    VideoSettings.FrameLimit = VideoSettings.Unlimited;
                    VideoSettings.Quality = VideoSettings.Qualities - 1;
                    m_PickedWindowed = false;
                    m_PickedSize = VideoSettings.Native;
                    m_ScreenChange.ExecuteLater(0);
                    FirstPersonController.FieldOfView = FirstPersonController.DefaultView;
                    FirstPersonController.CameraBob = FirstPersonController.DefaultBob;
                    break;
                case SettingsPage.Sound:
                    foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
                        AudioVolumes.Set(bus, AudioVolumes.DefaultFor(bus));
                    AudioVolumes.InBackground = true;
                    break;
                case SettingsPage.Controls:
                    FirstPersonController.MouseSensitivity = ControlSettings.StickSpeed = Rumble.Strength = 1;
                    ControlSettings.InvertLook = ControlSettings.ToggleSprint = ControlSettings.ToggleCrouch = false;
                    break;
                case SettingsPage.Keys:
                    KeyBinds.ResetAll();
                    break;
            }
            ShowAll();
            Help("Back to how it came out of the box.");
        }

        void ReadScreen()
        {
            m_PickedWindowed = m_SeenWindowed = VideoSettings.Windowed;
            m_PickedSize = m_SeenSize = VideoSettings.Size;
            ShowAll();
        }

        // ================================================================ rows

        static string OnOff(bool on) => on ? "On" : "Off";
        static string HoldOrPress(bool press) => press ? "Press once" : "Hold";
        static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";
        static string Times(float value) => value.ToString("0.00", CultureInfo.InvariantCulture) + "x";

        static void Title(VisualElement page, string text) => page.Add(Text(text, "settings-title"));

        static Label Text(string text, string look, string name = null)
        {
            var label = new Label(text) { name = name };
            label.AddToClassList(look);
            return label;
        }

        VisualElement Row(VisualElement page, string name, string title, string help)
        {
            var row = new VisualElement { name = name };
            row.AddToClassList("settings-row");
            row.Add(Text(title, "settings-name"));
            // The line at the bottom explains whatever the mouse or the gamepad is on.
            if (help != null)
                row.RegisterCallback<PointerEnterEvent>(_ => Help(help));
            row.RegisterCallback<FocusInEvent>(_ =>
            {
                row.AddToClassList("settings-row--focus");
                if (help != null)
                    Help(help);
            });
            row.RegisterCallback<FocusOutEvent>(_ => row.RemoveFromClassList("settings-row--focus"));
            page.Add(row);
            return row;
        }

        void Volume(VisualElement page, AudioBus bus, string title, string help) =>
            Slide(page, "volume" + bus, title, help, 0, 1, () => AudioVolumes.Get(bus), v => AudioVolumes.Set(bus, v), Percent);

        void Slide(VisualElement page, string name, string title, string help, float low, float high,
            Func<float> get, Action<float> set, Func<float, string> show)
        {
            var row = Row(page, name + "Row", title, help);
            var slider = new Slider(low, high) { name = name, fill = true };
            slider.AddToClassList("settings-slider");
            var value = Text(string.Empty, "settings-value", name + "Value");
            row.Add(slider);
            row.Add(value);
            slider.RegisterValueChangedCallback(e =>
            {
                set(e.newValue);
                value.text = show(e.newValue);
            });
            m_Show.Add(() =>
            {
                slider.SetValueWithoutNotify(get());
                value.text = show(slider.value);
            });
        }

        /// <summary>
        /// A value with an arrow either side. The mouse clicks the arrows. For a gamepad or the arrow keys the whole row is one
        /// stop: left and right change it, just like a slider.
        /// </summary>
        void Choice(VisualElement page, string name, string title, string help, Func<string> show, Action<int> change, Func<bool> usable = null)
        {
            var row = Row(page, name, title, help);
            row.focusable = true;
            var value = Text(string.Empty, "settings-choice", name + "Value");

            void Step(int step)
            {
                change(step);
                ShowAll(); // V-Sync decides about the frame limit too
            }

            Button Arrow(string part, string text, int step)
            {
                var button = new Button(() => Step(step)) { name = name + part, text = text, focusable = false };
                button.AddToClassList("game-button");
                button.AddToClassList("settings-arrow");
                return button;
            }

            row.Add(Arrow("Less", "<", -1));
            row.Add(value);
            row.Add(Arrow("More", ">", 1));
            row.RegisterCallback<NavigationMoveEvent>(e =>
            {
                var step = e.direction == NavigationMoveEvent.Direction.Right ? 1
                    : e.direction == NavigationMoveEvent.Direction.Left ? -1 : 0;
                if (step == 0)
                    return;
                Step(step);
                e.StopPropagation();
                row.focusController?.IgnoreEvent(e); // stay on this row
            });
            row.RegisterCallback<NavigationSubmitEvent>(_ => Step(1));
            m_Show.Add(() =>
            {
                value.text = show();
                row.SetEnabled(usable == null || usable());
            });
        }
    }
}
