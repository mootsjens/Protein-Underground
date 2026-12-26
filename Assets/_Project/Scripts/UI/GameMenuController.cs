using ProteinUnderground.Networking;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Main menu (name, host, join by code), in-game HUD (join code, player count) and the
    /// Escape menu (resume, crew, leave). Both open the <see cref="SettingsScreen"/>. Reads its state from <see cref="SessionService"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public partial class GameMenuController : MonoBehaviour
    {
        const string k_Hidden = "hidden";

        VisualElement m_MainMenu, m_PauseMenu, m_Hud, m_Crosshair, m_SettingsPanel;
        TextField m_NameField, m_JoinCodeField;
        Button m_JoinOpenButton;
        VisualElement m_JoinRow;
        World.TitleTown m_Town;
        Texture2D m_Shade;
        bool m_JoinOpen;
        Button m_HostButton, m_ContinueButton, m_JoinButton, m_ResumeButton, m_LeaveButton;
        Button m_SnitchButton;
        Button m_SettingsButton, m_ControlsButton, m_QuitButton;
        SettingsScreen m_Settings;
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
            m_JoinOpenButton = root.Q<Button>("joinOpenButton");
            m_JoinRow = root.Q("joinRow");
            m_ResumeButton = root.Q<Button>("resumeButton");
            m_LeaveButton = root.Q<Button>("leaveButton");
            m_StatusLabel = root.Q<Label>("statusLabel");
            m_HudCodeLabel = root.Q<Label>("hudCodeLabel");
            m_HudPlayersLabel = root.Q<Label>("hudPlayersLabel");
            m_PauseCodeLabel = root.Q<Label>("pauseCodeLabel");
            m_SettingsPanel = root.Q("settings");
            m_SettingsButton = root.Q<Button>("settingsButton");
            m_ControlsButton = root.Q<Button>("controlsButton");
            m_QuitButton = root.Q<Button>("quitButton");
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
            m_JoinOpenButton.clicked += ToggleJoin;
            m_JoinCodeField.RegisterCallback<KeyDownEvent>(OnCodeKey, TrickleDown.TrickleDown);
            m_ResumeButton.clicked += Resume;
            if (m_SnitchButton != null) m_SnitchButton.clicked += ToggleSnitching;
            m_SettingsButton.clicked += ShowSettings;
            m_ControlsButton.clicked += ShowControls;
            m_QuitButton.clicked += Quit;
            if (m_WatchIntroButton != null) m_WatchIntroButton.clicked += PlayIntro;

            root.Q("titleShade").style.backgroundImage = m_Shade = MakeShade();
            if (!TryGetComponent(out m_Town))
                m_Town = gameObject.AddComponent<World.TitleTown>();

            m_Settings = new SettingsScreen(root, Refresh);
            BindPause(root);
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
                m_JoinOpen = true;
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
            PanelState.Paused = false;
            Days.DayDirector.QuitUnsaved -= OnQuitUnsaved;
            CloseCreator();
            m_Intro?.Dispose();
            m_Intro = null;
            m_HostButton.clicked -= OpenCreator;
            GetComponent<UIDocument>().rootVisualElement?.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            if (m_ContinueButton != null)
                m_ContinueButton.clicked -= OnContinueClicked;
            m_JoinButton.clicked -= OnJoinClicked;
            m_JoinOpenButton.clicked -= ToggleJoin;
            m_JoinCodeField.UnregisterCallback<KeyDownEvent>(OnCodeKey, TrickleDown.TrickleDown);
            m_Town.Show(false);
            Destroy(m_Shade);
            m_ResumeButton.clicked -= Resume;
            if (m_SnitchButton != null) m_SnitchButton.clicked -= ToggleSnitching;
            m_SettingsButton.clicked -= ShowSettings;
            m_ControlsButton.clicked -= ShowControls;
            m_QuitButton.clicked -= Quit;
            if (m_WatchIntroButton != null) m_WatchIntroButton.clicked -= PlayIntro;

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
            m_Settings.Tick();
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

            if (m_Settings.IsOpen && (inSession ? !m_Paused : !idle))
            {
                m_Settings.Close(); // which comes back here
                return;
            }
            var settings = m_Settings.IsOpen;
            SetVisible(m_SettingsPanel, settings);
            SetVisible(m_IntroScreen, m_Intro != null);
            SetVisible(m_MainMenu, !inSession && !settings && m_Creator == null && m_Intro == null);
            SetVisible(m_JoinRow, m_JoinOpen);
            m_Town.Show(!inSession);
            SetVisible(m_CreatorPanel, m_Creator != null);
            SetVisible(m_Hud, inSession);
            SetVisible(m_Crosshair, inSession && !m_Paused && !PanelState.IsOpen && !Player.FirstPersonController.OnFilm &&
                !(Gains.PlayerMuscle.Local && Gains.PlayerMuscle.Local.InYardSet));
            SetVisible(m_PauseMenu, inSession && m_Paused && !settings);
            RefreshPause(inSession && m_Paused && !settings);
            RefreshContinue(idle && !inSession);
            FocusForGamepad(m_Intro != null ? null
                : m_Creator != null ? m_CreatorPanel
                : settings ? m_SettingsPanel
                : !inSession ? m_MainMenu
                : m_Paused ? (m_Leaving ? m_LeavePanel : m_PauseMenu)
                : null);
            m_HostButton.SetEnabled(idle);
            m_JoinButton.SetEnabled(idle);
            m_JoinOpenButton.SetEnabled(idle);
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
                SetVisible(m_CopyButton, !service.IsOffline);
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

        /// <summary>"Join a friend" opens the line for the code; pressing it again puts it away.</summary>
        void ToggleJoin()
        {
            // Typing or on the gamepad: go back to the line above instead of losing your place.
            if (m_JoinOpen && m_JoinRow.focusController?.focusedElement is VisualElement at && m_JoinRow.Contains(at))
                m_JoinOpenButton.Focus();
            m_JoinOpen = !m_JoinOpen;
            Refresh();
            if (m_JoinOpen)
                m_JoinCodeField.schedule.Execute(() => m_JoinCodeField.Focus()).ExecuteLater(50); // once it has been laid out
        }

        void OnCodeKey(KeyDownEvent e)
        {
            if (e.keyCode is not (KeyCode.Return or KeyCode.KeypadEnter) || !m_JoinButton.enabledSelf)
                return;
            e.StopPropagation();
            OnJoinClicked();
        }

        /// <summary>Dark behind the text on the left, and nothing at all where the town is.</summary>
        static Texture2D MakeShade()
        {
            var shade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { name = "Start screen shade", wrapMode = TextureWrapMode.Clamp };
            for (var x = 0; x < shade.width; x++)
                shade.SetPixel(x, 0, new Color(0.05f, 0.06f, 0.13f, 0.68f * Mathf.SmoothStep(1f, 0f, x / (shade.width - 1f))));
            shade.Apply(false, true);
            return shade;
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
            if (m_Settings.IsOpen)
            {
                m_Settings.Back(); // to the menu it was opened from
                return;
            }
            if (m_Leaving)
            {
                Stay();
                return;
            }
            if (m_JoinOpen && !m_MainMenu.ClassListContains(k_Hidden))
            {
                ToggleJoin();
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

        void ShowSettings() => m_Settings.Open(SettingsPage.Picture);

        /// <summary>The keys are the part of the controls that people look up.</summary>
        void ShowControls() => m_Settings.Open(SettingsPage.Keys);

        /// <summary>Whoever hosts saves on the way out (DayDirector).</summary>
        static void Quit() => Application.Quit();

        void SetPaused(bool paused)
        {
            m_Paused = paused;
            PanelState.Paused = paused;
            m_Leaving = m_Unsaved = false;
            if (paused)
                NextSlogan();
            // Closing the window can bring this menu up over an open panel, which then still needs the mouse afterwards.
            var free = paused || PanelState.IsOpen;
            FirstPersonController.InputBlocked = free;
            if (FirstPersonController.Local != null)
                FirstPersonController.SetCursorLocked(!free);
            else
                FirstPersonController.SetCursorLocked(false);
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
            VisualElement first = panel == m_MainMenu
                ? (m_ContinueButton != null && !m_ContinueButton.ClassListContains(k_Hidden) ? m_ContinueButton : m_HostButton)
                : panel == m_PauseMenu ? m_ResumeButton
                : panel == m_LeavePanel ? m_StayButton
                : panel == m_CreatorPanel ? panel.Q<Button>()
                : m_Settings.FirstFocus;
            // The panel was hidden until this frame; focus once it has been laid out.
            first?.schedule.Execute(() => first.Focus()).ExecuteLater(50);
        }

        /// <summary>B / Circle (and Esc on a focused control) backs out of the settings, the leave question or the pause menu.</summary>
        void OnNavigationCancel(NavigationCancelEvent e)
        {
            // Esc already goes through the pause action; handling it here too would back out twice.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return;
            if (m_Creator != null)
                CloseCreator();
            else if (m_Settings.IsOpen)
                m_Settings.Back();
            else if (m_Leaving)
                Stay();
            else if (m_Paused)
                Resume();
            else if (m_JoinOpen && !m_MainMenu.ClassListContains(k_Hidden))
                ToggleJoin();
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element == null)
                return;
            element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
