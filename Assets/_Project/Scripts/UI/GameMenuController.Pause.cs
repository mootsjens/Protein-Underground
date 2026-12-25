using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Networking;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>The pause menu: the day and the money, who is in the crew, and leaving only after a question.</summary>
    public partial class GameMenuController
    {
        const float k_CrewSeconds = 0.5f;
        const long k_CopiedMilliseconds = 1500;

        VisualElement m_PausePanel, m_LeavePanel, m_CrewList;
        Label m_PauseDay, m_PauseMoney, m_PauseSlogan, m_LeaveTitle, m_LeaveText;
        Button m_CopyButton, m_StayButton, m_GoButton, m_KeepButton;
        /// <summary>m_Unsaved: they wanted to leave, but the game couldn't be saved.</summary>
        bool m_Leaving, m_ToDesktop, m_Unsaved;
        float m_NextCrew;
        int m_Slogan;

        void BindPause(VisualElement root)
        {
            m_PausePanel = root.Q("pausePanel");
            m_LeavePanel = root.Q("leavePanel");
            m_CrewList = root.Q("crewList");
            m_PauseDay = root.Q<Label>("pauseDayLabel");
            m_PauseMoney = root.Q<Label>("pauseMoneyLabel");
            m_PauseSlogan = root.Q<Label>("pauseSlogan");
            m_LeaveTitle = root.Q<Label>("leaveTitle");
            m_LeaveText = root.Q<Label>("leaveText");
            m_CopyButton = root.Q<Button>("copyCodeButton");
            m_StayButton = root.Q<Button>("leaveStayButton");
            m_GoButton = root.Q<Button>("leaveGoButton");

            root.Q<Button>("pauseSettingsButton").clicked += ShowSettings;
            root.Q<Button>("pauseControlsButton").clicked += ShowControls;
            root.Q<Button>("pauseQuitButton").clicked += () => AskToLeave(true);
            m_LeaveButton.clicked += () => AskToLeave(false);
            m_KeepButton = root.Q<Button>("leaveKeepButton");
            m_StayButton.clicked += () =>
            {
                if (m_Unsaved)
                    Go(false); // it says TRY AGAIN now
                else
                    Stay();
            };
            m_GoButton.clicked += () => Go(m_Unsaved);
            m_KeepButton.clicked += Stay;
            Days.DayDirector.QuitUnsaved += OnQuitUnsaved;
            m_CopyButton.clicked += CopyCode;
            m_Slogan = Random.Range(0, MenuRules.Slogans.Length);
        }

        void NextSlogan()
        {
            m_NextCrew = 0f;
            m_Slogan = (m_Slogan + 1) % MenuRules.Slogans.Length;
            m_PauseSlogan.text = MenuRules.Slogans[m_Slogan];
        }

        void RefreshPause(bool shown)
        {
            if (!shown)
                return;
            SetVisible(m_PausePanel, !m_Leaving);
            SetVisible(m_LeavePanel, m_Leaving);
            if (m_Leaving)
            {
                // Read again every frame: a chase can start while they think about it.
                m_LeaveText.text = m_Unsaved ? UnsavedText() : LeaveText();
                return;
            }
            RefreshSnitching(true);
            var state = GameState.Instance;
            var ready = state != null && state.IsSpawned;
            m_PauseDay.text = ready ? GameClock.Format(state.Now) : string.Empty;
            m_PauseMoney.text = ready ? $"${state.Cash} cash  ·  ${state.Clean} NutriPay" : string.Empty;
            if (Time.unscaledTime < m_NextCrew)
                return;
            m_NextCrew = Time.unscaledTime + k_CrewSeconds;
            ShowCrew();
        }

        void ShowCrew()
        {
            var crew = new List<PlayerIdentity>(FindObjectsByType<PlayerIdentity>());
            crew.RemoveAll(p => !p.IsSpawned || p.Slot.Value < 0);
            crew.Sort((a, b) => a.Slot.Value.CompareTo(b.Slot.Value));
            m_CrewList.Clear();
            foreach (var player in crew)
            {
                var row = new VisualElement();
                row.AddToClassList("crew-row");
                var dot = new VisualElement();
                dot.AddToClassList("crew-dot");
                dot.style.backgroundColor = PlayerIdentity.Palette[player.Slot.Value % PlayerIdentity.Palette.Length];
                row.Add(dot);
                var name = new Label(player.DisplayName.Value.ToString()) { enableRichText = false };
                name.AddToClassList("crew-name");
                row.Add(name);
                var host = player.OwnerClientId == NetworkManager.ServerClientId;
                var note = new Label(player.IsOwner ? host ? "you, host" : "you" : host ? "host" : string.Empty);
                note.AddToClassList("crew-note");
                row.Add(note);
                m_CrewList.Add(row);
            }
        }

        void CopyCode()
        {
            var service = SessionService.Instance;
            if (service == null || service.IsOffline)
                return;
            GUIUtility.systemCopyBuffer = service.JoinCode;
            m_CopyButton.text = "COPIED!";
            m_CopyButton.schedule.Execute(() => m_CopyButton.text = "COPY").ExecuteLater(k_CopiedMilliseconds);
        }

        // ================================================================ leaving

        static string LeaveText()
        {
            var service = SessionService.Instance;
            var me = FirstPersonController.Local;
            var law = PlayerHeat.Local;
            // Who is really connected: the online service still counts a friend for minutes after they have quit.
            var net = NetworkManager.Singleton;
            var friends = net != null && net.IsServer ? net.ConnectedClientsIds.Count - 1 : 0;
            return MenuRules.LeaveText(service != null && service.IsHost, friends,
                Raids.RaidDirector.IsActive, (law != null && law.IsSearched) || (me != null && me.Hunted));
        }

        static string UnsavedText()
        {
            var last = Days.DayDirector.Instance != null ? Days.DayDirector.Instance.LastSaved : null;
            return MenuRules.UnsavedText(last is double time ? GameClock.Format(time) : null);
        }

        void AskToLeave(bool toDesktop)
        {
            m_Leaving = true;
            m_ToDesktop = toDesktop;
            ShowLeave(false);
        }

        void ShowLeave(bool unsaved)
        {
            m_Unsaved = unsaved;
            m_LeaveTitle.text = unsaved ? "THE GAME ISN'T SAVED" : m_ToDesktop ? "QUIT TO DESKTOP?" : "LEAVE THE GAME?";
            m_StayButton.text = unsaved ? "TRY AGAIN" : "STAY";
            m_GoButton.text = (m_ToDesktop ? "QUIT" : "LEAVE") + (unsaved ? " ANYWAY" : string.Empty);
            SetVisible(m_KeepButton, unsaved);
            if (unsaved)
                m_StayButton.Focus(); // a second press on A must not land on LEAVE ANYWAY
        }

        /// <summary>The window was closed (Alt+F4, the cross) and the game couldn't be saved.</summary>
        void OnQuitUnsaved()
        {
            m_Settings.Close();
            if (!m_Paused)
                SetPaused(true);
            m_Leaving = m_ToDesktop = true;
            ShowLeave(true);
            Refresh();
        }

        void Stay()
        {
            if (!m_Unsaved)
            {
                m_Leaving = false;
                return;
            }
            // KEEP PLAYING: back to the game. Closing the window later asks again.
            if (Days.DayDirector.Instance != null)
                Days.DayDirector.Instance.AllowUnsavedQuit(false);
            SetPaused(false);
        }

        /// <summary>Saves first, and only leaves without a save when the player says so.</summary>
        async void Go(bool anyway)
        {
            var days = Days.DayDirector.Instance;
            if (days != null && !anyway && !days.ServerSaveOnLeave())
            {
                ShowLeave(true);
                return;
            }
            if (days != null)
                days.AllowUnsavedQuit(true);
            if (m_ToDesktop)
            {
                Quit();
                return;
            }
            SetPaused(false);
            if (SessionService.Instance != null)
                await SessionService.Instance.LeaveAsync();
        }
    }
}
