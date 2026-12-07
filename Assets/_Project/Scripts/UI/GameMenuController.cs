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
    public class GameMenuController : MonoBehaviour
    {
        const string k_Hidden = "hidden";

        VisualElement m_MainMenu, m_PauseMenu, m_Hud, m_Crosshair, m_ControlsPanel;
        TextField m_NameField, m_JoinCodeField;
        Button m_HostButton, m_ContinueButton, m_JoinButton, m_ResumeButton, m_LeaveButton;
        Button m_ControlsButton, m_PauseControlsButton, m_ControlsBackButton;
        bool m_ShowingControls;
        Label m_ContinueInfo;
        Days.SaveData m_SavedGame;
        bool m_SaveChecked;
        Label m_StatusLabel, m_HudCodeLabel, m_HudPlayersLabel, m_PauseCodeLabel;

        InputAction m_PauseAction;
        bool m_Paused;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_MainMenu = root.Q("mainMenu");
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
            var version = root.Q<Label>("versionLabel");
            if (version != null)
                version.text = BuildInfo.Label;

            m_NameField.maxLength = PlayerProfile.MaxNameLength;
            m_NameField.value = PlayerProfile.LocalName;

            m_HostButton.clicked += OnHostClicked;
            if (m_ContinueButton != null)
                m_ContinueButton.clicked += OnContinueClicked;
            m_JoinButton.clicked += OnJoinClicked;
            m_ResumeButton.clicked += Resume;
            m_LeaveButton.clicked += OnLeaveClicked;
            if (m_ControlsButton != null) m_ControlsButton.clicked += ShowControls;
            if (m_PauseControlsButton != null) m_PauseControlsButton.clicked += ShowControls;
            if (m_ControlsBackButton != null) m_ControlsBackButton.clicked += HideControls;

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
                OnHostClicked();
            else if (options.Join)
            {
                m_JoinCodeField.value = options.JoinCode;
                OnJoinClicked();
            }
        }

        void OnDisable()
        {
            m_HostButton.clicked -= OnHostClicked;
            if (m_ContinueButton != null)
                m_ContinueButton.clicked -= OnContinueClicked;
            m_JoinButton.clicked -= OnJoinClicked;
            m_ResumeButton.clicked -= Resume;
            m_LeaveButton.clicked -= OnLeaveClicked;
            if (m_ControlsButton != null) m_ControlsButton.clicked -= ShowControls;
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
            SetVisible(m_MainMenu, !inSession && !m_ShowingControls);
            SetVisible(m_Hud, inSession);
            SetVisible(m_Crosshair, inSession && !m_Paused && !PanelState.IsOpen);
            SetVisible(m_PauseMenu, inSession && m_Paused && !m_ShowingControls);
            RefreshContinue(idle && !inSession);
            m_HostButton.SetEnabled(idle);
            m_JoinButton.SetEnabled(idle);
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
                m_HudCodeLabel.text = $"CODE: {code}";
                m_HudPlayersLabel.text = $"Players: {service.PlayerCount}/{SessionService.MaxPlayers}";
                m_PauseCodeLabel.text = service.IsHost ? $"Your join code: {code}" : $"Join code: {code}";
            }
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
                    ? $"{Economy.GameClock.Format(m_SavedGame.Time)}  ·  ${m_SavedGame.Cash}"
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

        async void OnHostClicked()
        {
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
            FirstPersonController.InputBlocked = paused;
            if (FirstPersonController.Local != null)
                FirstPersonController.SetCursorLocked(!paused);
            else
                FirstPersonController.SetCursorLocked(false);
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element == null)
                return;
            element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
