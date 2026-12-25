using ProteinUnderground.Audio;
using ProteinUnderground.Networking;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Main menu (name, host, join by code), in-game HUD (join code, player count) and the
    /// Escape menu (resume, leave). Reads its state from <see cref="SessionService"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public partial class GameMenuController : MonoBehaviour
    {
        const string k_Hidden = "hidden";

        VisualElement m_MainMenu, m_PauseMenu, m_Hud, m_Crosshair, m_ControlsPanel;
        TextField m_NameField, m_JoinCodeField;
        Button m_HostButton, m_ContinueButton, m_JoinButton, m_ResumeButton, m_LeaveButton;
        Button m_SnitchButton;
        Button m_ControlsButton, m_PauseControlsButton, m_ControlsBackButton;
        bool m_ShowingControls;
        VisualElement m_CreatorPanel;
        CharacterCreator m_Creator;
        VisualElement m_IntroScreen;
        Button m_WatchIntroButton;
        IntroPlayer m_Intro;
        Label m_ContinueInfo;
        Days.SaveData m_SavedGame;
        bool m_SaveChecked;
        Label m_StatusLabel, m_HudCodeLabel, m_HudPlayersLabel, m_PauseCodeLabel;

        InputAction m_PauseAction;
        bool m_Paused;

        static readonly AudioBus[] k_VolumeBuses = { AudioBus.Master, AudioBus.Music, AudioBus.Sfx, AudioBus.Ui, AudioBus.Voice, AudioBus.Ambience };
        static readonly string[] k_VolumeNames = { "volumeMaster", "volumeMusic", "volumeSfx", "volumeUi", "volumeVoice", "volumeAmbience" };
        readonly Slider[] m_VolumeSliders = new Slider[k_VolumeBuses.Length];
        readonly Label[] m_VolumeValues = new Label[k_VolumeBuses.Length];
        VisualElement m_FocusedPanel;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_MainMenu = root.Q("mainMenu");
            m_CreatorPanel = root.Q("creator");
            m_PauseMenu = root.Q("pauseMenu");
            m_Hud = root.Q("hud");
            m_Crosshair = root.Q("crosshair");
            m_NameField = root.Q<TextField>("nameField");
            m_JoinCodeField = root.Q<TextField>("joinCodeField");
            m_HostButton = root.Q<Button>("hostButton");
            m_ContinueButton = root.Q<Button>("continueButton");
            m_ContinueInfo = root.Q<Label>("continueInfo");
            m_JoinButton = root.Q<Button>("joinButton");
            m_ResumeButton = root.Q<Button>("resumeButton");
            m_LeaveButton = root.Q<Button>("leaveButton");
            m_StatusLabel = root.Q<Label>("statusLabel");
            m_HudCodeLabel = root.Q<Label>("hudCodeLabel");
            m_HudPlayersLabel = root.Q<Label>("hudPlayersLabel");
            m_PauseCodeLabel = root.Q<Label>("pauseCodeLabel");
            m_ControlsPanel = root.Q("controlsPanel");
            m_ControlsButton = root.Q<Button>("controlsButton");
            m_PauseControlsButton = root.Q<Button>("pauseControlsButton");
            m_ControlsBackButton = root.Q<Button>("controlsBackButton");
            m_SnitchButton = root.Q<Button>("friendSnitchButton");
            m_IntroScreen = root.Q("introFilm");
            m_WatchIntroButton = root.Q<Button>("watchIntroButton");
            var version = root.Q<Label>("versionLabel");
            if (version != null)
                version.text = BuildInfo.Label;

            m_NameField.maxLength = PlayerProfile.MaxNameLength;
            m_NameField.value = PlayerProfile.LocalName;

            m_HostButton.clicked += OpenCreator;
            if (m_ContinueButton != null)
                m_ContinueButton.clicked += OnContinueClicked;
            m_JoinButton.clicked += OnJoinClicked;
            m_ResumeButton.clicked += Resume;
            m_LeaveButton.clicked += OnLeaveClicked;
            if (m_SnitchButton != null) m_SnitchButton.clicked += ToggleSnitching;
            if (m_ControlsButton != null) m_ControlsButton.clicked += ShowControls;
            if (m_WatchIntroButton != null) m_WatchIntroButton.clicked += PlayIntro;
            if (m_PauseControlsButton != null) m_PauseControlsButton.clicked += ShowControls;
            if (m_ControlsBackButton != null) m_ControlsBackButton.clicked += HideControls;

            BindVolumeSliders(root);
            BindVideo(root);
            var bob = root.Q<Slider>("cameraBob");
            if (bob != null)
            {
                var value = root.Q<Label>("cameraBobValue");
                bob.SetValueWithoutNotify(FirstPersonController.CameraBob);
                ShowVolume(value,bob.value);
                bob.RegisterValueChangedCallback(e =>
                {
                    FirstPersonController.CameraBob = e.newValue;
                    ShowVolume(value,e.newValue);
                });
            }
            BindSetting(root, "mouseSensitivity", FirstPersonController.MouseSensitivity,
                v => FirstPersonController.MouseSensitivity = v, v => $"{v:0.00}x");
            BindSetting(root, "fieldOfView", FirstPersonController.FieldOfView,
                v => FirstPersonController.FieldOfView = v, v => $"{Mathf.RoundToInt(v)}\u00b0");
            var rumble = root.Q<Slider>("rumble");
            if (rumble != null)
            {
                var value = root.Q<Label>("rumbleValue");
                rumble.SetValueWithoutNotify(Rumble.Strength);
                ShowVolume(value, rumble.value);
                rumble.RegisterValueChangedCallback(e =>
                {
                    Rumble.Strength = e.newValue;
                    ShowVolume(value, e.newValue);
                    Rumble.Play(RumbleKind.Shrug); // so they can feel what they picked
                });
            }
            root.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel);

            m_PauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            m_PauseAction.AddBinding("<Gamepad>/start");
            m_PauseAction.performed += OnPausePerformed;
            m_PauseAction.Enable();

            Refresh();
        }

        static bool s_LaunchOptionsUsed;

        /// <summary>Applies -name, -host and -join from the command line once per run (see LaunchOptions).</summary>
        void Start()
        {
            if (s_LaunchOptionsUsed)
                return;
            s_LaunchOptionsUsed = true;
            var options = LaunchOptions.Current;
            if (options.Name.Length > 0)
                m_NameField.value = options.Name;
            if (options.Host)
                StartNewGame(PlayerProfile.Look);
            else if (options.Join)
            {
                m_JoinCodeField.value = options.JoinCode;
                OnJoinClicked();
            }
            else if (IntroPlayer.PlaysAtLaunch(IntroPlayer.Seen, options))
                PlayIntro();
        }

        void PlayIntro()
        {
            if (m_Intro != null || SessionService.Instance == null || SessionService.Instance.Phase != SessionPhase.Idle)
                return;
            m_Intro = IntroPlayer.TryPlay(m_IntroScreen, () => m_Intro = null);
            if (m_Intro != null)
                IntroPlayer.Seen = true; // before it plays: a PC that crashes on the film gets the menu next time
            Refresh();
        }

        void OnDisable()
        {
            CloseCreator();
            m_Intro?.Dispose();
            m_Intro = null;
            m_HostButton.clicked -= OpenCreator;
            GetComponent<UIDocument>().rootVisualElement?.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            if (m_ContinueButton != null)
                m_ContinueButton.clicked -= OnContinueClicked;
            m_JoinButton.clicked -= OnJoinClicked;
            m_ResumeButton.clicked -= Resume;
            m_LeaveButton.clicked -= OnLeaveClicked;
            if (m_SnitchButton != null) m_SnitchButton.clicked -= ToggleSnitching;
            if (m_ControlsButton != null) m_ControlsButton.clicked -= ShowControls;
            if (m_WatchIntroButton != null) m_WatchIntroButton.clicked -= PlayIntro;
            if (m_PauseControlsButton != null) m_PauseControlsButton.clicked -= ShowControls;
            if (m_ControlsBackButton != null) m_ControlsBackButton.clicked -= HideControls;

            if (m_PauseAction != null)
            {
                m_PauseAction.performed -= OnPausePerformed;
                m_PauseAction.Disable();
                m_PauseAction.Dispose();
                m_PauseAction = null;
            }
        }

        void Update()
        {
            m_Intro?.Tick();
            Refresh();

            // Re-capture the mouse after a click when playing (for example after alt-tabbing).
            var inGame = FirstPersonController.Local != null;
            if (inGame && !m_Paused && !PanelState.BlocksPause && UnityEngine.Cursor.lockState != CursorLockMode.Locked
                && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                FirstPersonController.SetCursorLocked(true);
            }
        }

        void Refresh()
        {
            var service = SessionService.Instance;
            var phase = service != null ? service.Phase : SessionPhase.Idle;
            var inSession = phase == SessionPhase.InSession;
            var idle = phase == SessionPhase.Idle;
            if (!inSession && m_Paused)
                SetPaused(false);

            if (!inSession && !idle && m_ShowingControls)
                m_ShowingControls = false;
            if (inSession && !m_Paused)
                m_ShowingControls = false;
            SetVisible(m_ControlsPanel, m_ShowingControls);
            SetVisible(m_IntroScreen, m_Intro != null);
            SetVisible(m_MainMenu, !inSession && !m_ShowingControls && m_Creator == null && m_Intro == null);
            SetVisible(m_CreatorPanel, m_Creator != null);
            SetVisible(m_Hud, inSession);
            SetVisible(m_Crosshair, inSession && !m_Paused && !PanelState.IsOpen && !Player.FirstPersonController.OnFilm &&
                !(Gains.PlayerMuscle.Local && Gains.PlayerMuscle.Local.InYardSet));
            SetVisible(m_PauseMenu, inSession && m_Paused && !m_ShowingControls);
            RefreshSnitching(inSession && m_Paused);
            RefreshContinue(idle && !inSession);
            FocusForGamepad(m_Intro != null ? null
                : m_Creator != null ? m_CreatorPanel
                : m_ShowingControls ? m_ControlsPanel
                : !inSession ? m_MainMenu
                : m_Paused ? m_PauseMenu
                : null);
            m_HostButton.SetEnabled(idle);
            m_JoinButton.SetEnabled(idle);
            m_WatchIntroButton?.SetEnabled(idle);
            m_NameField.SetEnabled(idle);
            m_JoinCodeField.SetEnabled(idle);
            m_LeaveButton.SetEnabled(inSession);

            if (service == null)
            {
                m_StatusLabel.text = "SessionService missing from the scene.";
                return;
            }

            m_StatusLabel.text = service.Status;
            if (inSession)
            {
                var code = service.JoinCode;
                m_HudCodeLabel.text = HostRules.HudCode(service.IsOffline, code);
                m_HudPlayersLabel.text = HostRules.HudPlayers(service.IsOffline, service.PlayerCount, SessionService.MaxPlayers);
                m_PauseCodeLabel.text = HostRules.PauseCode(service.IsOffline, service.IsHost, code);
            }
        }

        /// <summary>"Friends can snitch": the host's switch. Everyone else sees how it's set.</summary>
        void RefreshSnitching(bool paused)
        {
            if (m_SnitchButton == null || !paused)
                return;
            var sales = Sales.SalesDirector.Instance;
            var ready = sales != null && sales.IsSpawned;
            SetVisible(m_SnitchButton, ready);
            if (!ready)
                return;
            m_SnitchButton.SetEnabled(sales.IsServer);
            m_SnitchButton.text = $"FRIENDS CAN SNITCH: {(sales.FriendsCanSnitch ? "ON" : "OFF")}{(sales.IsServer ? string.Empty : " (HOST)")}";
        }

        void ToggleSnitching()
        {
            var sales = Sales.SalesDirector.Instance;
            if (sales != null && sales.IsSpawned)
                sales.ServerSetFriendsCanSnitch(!sales.FriendsCanSnitch);
        }

        /// <summary>"Continue" shows when there is a save; the file is read again each time the menu comes back.</summary>
        void RefreshContinue(bool onMenu)
        {
            if (m_ContinueButton == null)
                return;
            if (!onMenu)
            {
                m_SaveChecked = false;
                return;
            }
            if (!m_SaveChecked)
            {
                m_SaveChecked = true;
                m_SavedGame = Days.SaveFile.Read();
                m_ContinueInfo.text = m_SavedGame != null
                    ? $"{Economy.GameClock.Format(m_SavedGame.Time)}  ·  ${m_SavedGame.Cash} cash, ${m_SavedGame.CleanCash} NutriPay"
                    : string.Empty;
            }
            var hasSave = m_SavedGame != null;
            SetVisible(m_ContinueButton, hasSave);
            SetVisible(m_ContinueInfo, hasSave);
            m_HostButton.EnableInClassList("game-button--secondary", hasSave);
            m_ContinueButton.SetEnabled(SessionService.Instance != null && SessionService.Instance.Phase == SessionPhase.Idle);
        }

        async void OnContinueClicked()
        {
            var saved = Days.SaveFile.Read();
            if (saved == null)
            {
                m_SaveChecked = false;
                return;
            }
            PlayerProfile.LocalName = m_NameField.value;
            Days.SaveFile.PendingLoad = saved;
            if (SessionService.Instance != null)
                await SessionService.Instance.HostAsync();
        }

        void OpenCreator()
        {
            if (m_Creator != null || SessionService.Instance == null || SessionService.Instance.Phase != SessionPhase.Idle)
                return;
            m_Creator = new CharacterCreator(m_CreatorPanel, StartNewGame, CloseCreator);
            Refresh();
        }

        void CloseCreator()
        {
            m_Creator?.Dispose();
            m_Creator = null;
        }

        async void StartNewGame(ushort look)
        {
            CloseCreator();
            PlayerProfile.Look = look;
            Days.SaveFile.PendingLoad = null; // a fresh game; it is saved over the old one at the end of its first day
            PlayerProfile.LocalName = m_NameField.value;
            if (SessionService.Instance != null)
                await SessionService.Instance.HostAsync();
        }

        async void OnJoinClicked()
        {
            PlayerProfile.LocalName = m_NameField.value;
            if (SessionService.Instance != null)
                await SessionService.Instance.JoinAsync(m_JoinCodeField.value);
        }

        async void OnLeaveClicked()
        {
            SetPaused(false);
            if (SessionService.Instance != null)
                await SessionService.Instance.LeaveAsync();
        }

        void OnPausePerformed(InputAction.CallbackContext context)
        {
            if (m_Intro != null)
                return; // held down, it skips the film
            if (m_Creator != null)
            {
                CloseCreator();
                return;
            }
            if (m_ShowingControls)
            {
                HideControls(); // back to the menu it was opened from
                return;
            }
            var service = SessionService.Instance;
            if (service == null || service.Phase != SessionPhase.InSession)
                return;
            // Escape first closes an open shop or storage panel; only then does it pause.
            if (!m_Paused && PanelState.BlocksPause)
                return;
            SetPaused(!m_Paused);
        }

        void Resume() => SetPaused(false);

        void ShowControls() => m_ShowingControls = true;

        void HideControls() => m_ShowingControls = false;

        void SetPaused(bool paused)
        {
            m_Paused = paused;
            if (paused)
                ReadScreen();
            FirstPersonController.InputBlocked = paused;
            if (FirstPersonController.Local != null)
                FirstPersonController.SetCursorLocked(!paused);
            else
                FirstPersonController.SetCursorLocked(false);
        }

        // ================================================================ sound

        void BindVolumeSliders(VisualElement root)
        {
            for (var i = 0; i < k_VolumeBuses.Length; i++)
            {
                var bus = k_VolumeBuses[i];
                var slider = root.Q<Slider>(k_VolumeNames[i]);
                var value = root.Q<Label>(k_VolumeNames[i] + "Value");
                m_VolumeSliders[i] = slider;
                m_VolumeValues[i] = value;
                if (slider == null)
                    continue;
                slider.SetValueWithoutNotify(AudioVolumes.Get(bus));
                ShowVolume(value, slider.value);
                slider.RegisterValueChangedCallback(e =>
                {
                    AudioVolumes.Set(bus, e.newValue);
                    ShowVolume(value, e.newValue);
                });
            }
        }

        static void BindSetting(VisualElement root, string name, float current, System.Action<float> set, System.Func<float, string> show)
        {
            var slider = root.Q<Slider>(name);
            var label = root.Q<Label>(name + "Value");
            if (slider == null)
                return;
            slider.SetValueWithoutNotify(current);
            if (label != null)
                label.text = show(current);
            slider.RegisterValueChangedCallback(e =>
            {
                set(e.newValue);
                if (label != null)
                    label.text = show(e.newValue);
            });
        }

        static void ShowVolume(Label label, float value)
        {
            if (label != null)
                label.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }

        // ================================================================ gamepad

        /// <summary>
        /// When a menu appears and a gamepad is connected, put focus on its first button so the d-pad or left
        /// stick can move between controls and A presses. Mouse players never see a focus ring they didn't ask for.
        /// </summary>
        void FocusForGamepad(VisualElement panel)
        {
            if (panel == m_FocusedPanel)
                return;
            m_FocusedPanel = panel;
            if (panel == null || Gamepad.current == null)
                return;
            var first = panel == m_MainMenu
                ? (m_ContinueButton != null && !m_ContinueButton.ClassListContains(k_Hidden) ? m_ContinueButton : m_HostButton)
                : panel == m_PauseMenu ? m_ResumeButton
                : panel == m_CreatorPanel ? panel.Q<Button>()
                : m_ControlsBackButton;
            // The panel was hidden until this frame; focus once it has been laid out.
            first?.schedule.Execute(() => first.Focus()).ExecuteLater(50);
        }

        /// <summary>B / Circle (and Esc on a focused control) backs out of the controls screen or the pause menu.</summary>
        void OnNavigationCancel(NavigationCancelEvent e)
        {
            // Esc already goes through the pause action; handling it here too would back out twice.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return;
            if (m_Creator != null)
                CloseCreator();
            else if (m_ShowingControls)
                HideControls();
            else if (m_Paused)
                Resume();
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element == null)
                return;
            element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
