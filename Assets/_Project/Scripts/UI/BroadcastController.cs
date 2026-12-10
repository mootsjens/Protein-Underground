using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Player;
using ProteinUnderground.Regime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Chancellor Verdana Kale on air: a full-screen TV panel announcing a new decree. It waits for any other
    /// panel (the end-of-day summary) to close first. Display only.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class BroadcastController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_AutoCloseSeconds = 90f;

        VisualElement m_Panel;
        Label m_Header, m_Name, m_Title, m_Text, m_Effects, m_Slogan;
        Button m_Button;
        InputAction m_CloseAction;
        readonly Queue<int> m_Pending = new Queue<int>();
        bool m_Showing;
        float m_OpenedAt;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Panel = root.Q("broadcastPanel");
            m_Header = root.Q<Label>("broadcastHeader");
            m_Name = root.Q<Label>("broadcastName");
            m_Title = root.Q<Label>("broadcastTitle");
            m_Text = root.Q<Label>("broadcastText");
            m_Effects = root.Q<Label>("broadcastEffects");
            m_Slogan = root.Q<Label>("broadcastSlogan");
            m_Button = root.Q<Button>("broadcastButton");
            m_Button.clicked += Close;
            RegimeDirector.BroadcastReceived += OnBroadcast;
            m_CloseAction = new InputAction("CloseBroadcast", InputActionType.Button, "<Keyboard>/escape");
            m_CloseAction.AddBinding("<Keyboard>/enter");
            m_CloseAction.AddBinding("<Gamepad>/buttonSouth");
            m_CloseAction.performed += OnClosePerformed;
            m_CloseAction.Enable();
        }

        void OnDisable()
        {
            Close();
            m_Pending.Clear();
            m_Button.clicked -= Close;
            RegimeDirector.BroadcastReceived -= OnBroadcast;
            if (m_CloseAction != null)
            {
                m_CloseAction.performed -= OnClosePerformed;
                m_CloseAction.Disable();
                m_CloseAction.Dispose();
                m_CloseAction = null;
            }
        }

        void OnBroadcast(int decree) => m_Pending.Enqueue(decree);

        void OnClosePerformed(InputAction.CallbackContext context)
        {
            // Opened this frame by the same key press? Leave it up.
            if (m_Showing && Time.unscaledTime - m_OpenedAt > 0.3f)
                Close();
        }

        void Update()
        {
            var inGame = FirstPersonController.Local != null && RegimeDirector.Instance != null && RegimeDirector.Instance.IsSpawned;
            if (!inGame)
            {
                if (m_Showing)
                    Close();
                m_Pending.Clear();
                return;
            }
            if (m_Showing)
            {
                if (Time.unscaledTime - m_OpenedAt > k_AutoCloseSeconds)
                    Close();
                return;
            }
            if (m_Pending.Count > 0 && !PanelState.IsOpen && PanelState.TryOpen(this))
                Show(m_Pending.Dequeue());
        }

        void Show(int index)
        {
            var director = RegimeDirector.Instance;
            var decree = director != null ? director.GetDecree(index) : null;
            var s = director != null ? director.Settings : null;
            if (decree == null || s == null)
            {
                PanelState.Close(this);
                return;
            }
            var pick = Random.Range(0, 1000);
            var opening = s.Openings.Length > 0 ? s.Openings[pick % s.Openings.Length] : string.Empty;
            var closing = s.Closings.Length > 0 ? s.Closings[pick % s.Closings.Length] : string.Empty;
            m_Header.text = s.BroadcastHeader;
            m_Name.text = s.ChancellorName;
            m_Title.text = decree.DisplayName.ToUpperInvariant();
            m_Text.text = $"“{opening} {decree.BroadcastText} {closing}”";
            var normalCurfew = DayDirector.Instance != null && DayDirector.Instance.Settings != null ? DayDirector.Instance.Settings.CurfewHour : 21f;
            m_Effects.text = "IN FORCE NOW:  " + string.Join("   ·   ", RegimeModifiers.Describe(decree, normalCurfew));
            m_Slogan.text = decree.PosterSlogan.Replace('\n', ' ');
            m_Button.text = s.DismissText;
            SetVisible(m_Panel, true);
            m_Showing = true;
            m_OpenedAt = Time.unscaledTime;
            FirstPersonController.SetCursorLocked(false);
        }

        void Close()
        {
            if (!m_Showing)
                return;
            m_Showing = false;
            SetVisible(m_Panel, false);
            PanelState.Close(this);
            if (FirstPersonController.Local != null)
                FirstPersonController.SetCursorLocked(true);
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
