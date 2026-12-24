using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Feedback that makes things feel like they happened: floating "+$48" when the team's cash changes, a
    /// coloured screen-edge flash when a search or a deal ends, and the camera closing in while an officer
    /// searches you or widening while you sprint. Local presentation only, worked out from synced state and the existing one-shot RPCs.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class JuiceController : MonoBehaviour
    {
        const float k_PopSeconds = 1.6f;
        const float k_PopRise = 46f;
        const float k_FlashSeconds = 0.7f;
        const float k_QuietAfterJoinSeconds = 2f;

        [Tooltip("How much the field of view narrows while you are being searched (degrees).")]
        [SerializeField, Range(0f, 30f)] float m_SearchZoom = 14f;
        [SerializeField, Min(0.5f)] float m_ZoomSpeed = 4f;

        struct Pop
        {
            public Label Label;
            public float Born;
        }

        VisualElement m_Flash, m_Pops;
        readonly List<Pop> m_Active = new List<Pop>();
        float m_FlashStart = -10f;
        GameState m_State;
        float m_QuietUntil;
        Camera m_Camera;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Flash = root.Q("flash");
            m_Pops = root.Q("cashPops");
            HeatDirector.SearchResolved += OnSearchResolved;
            SalesDirector.DealResolved += OnDealResolved;
        }

        void OnDisable()
        {
            HeatDirector.SearchResolved -= OnSearchResolved;
            SalesDirector.DealResolved -= OnDealResolved;
            SetState(null);
            RestoreFov();
        }

        void Update()
        {
            var state = GameState.Instance != null && GameState.Instance.IsSpawned ? GameState.Instance : null;
            if (state != m_State)
                SetState(state);

            AnimatePops();
            AnimateFlash();
            UpdateView();
        }

        // ================================================================ cash pop-ups

        void SetState(GameState state)
        {
            if (m_State != null)
                m_State.CashChanged -= OnCashChanged;
            m_State = state;
            if (m_State != null)
            {
                m_State.CashChanged += OnCashChanged;
                m_QuietUntil = Time.time + k_QuietAfterJoinSeconds;
            }
            else
                ClearPops();
        }

        void OnCashChanged(int previous, int current)
        {
            if (Time.time < m_QuietUntil || m_Pops == null || current == previous)
                return;
            var delta = current - previous;
            var label = new Label(delta > 0 ? $"+${delta}" : $"-${-delta}") { pickingMode = PickingMode.Ignore };
            label.AddToClassList("cash-pop");
            label.EnableInClassList("cash-pop--loss", delta < 0);
            m_Pops.Add(label);
            m_Active.Add(new Pop { Label = label, Born = Time.time });
            Place(label, 0f);
        }

        void AnimatePops()
        {
            for (var i = m_Active.Count - 1; i >= 0; i--)
            {
                var t = (Time.time - m_Active[i].Born) / k_PopSeconds;
                if (t >= 1f)
                {
                    m_Active[i].Label.RemoveFromHierarchy();
                    m_Active.RemoveAt(i);
                    continue;
                }
                Place(m_Active[i].Label, t);
            }
        }

        static void Place(Label label, float t)
        {
            var ease = 1f - (1f - t) * (1f - t);
            label.style.top = 40f - k_PopRise * ease;
            label.style.opacity = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            var pop = t < 0.12f ? 1f + 0.35f * (1f - t / 0.12f) : 1f;
            label.style.scale = new Scale(new Vector2(pop, pop));
        }

        void ClearPops()
        {
            foreach (var pop in m_Active)
                pop.Label.RemoveFromHierarchy();
            m_Active.Clear();
        }

        // ================================================================ screen flash

        void OnSearchResolved(ulong clientId, SearchVerdict verdict, int units, int fine, int line)
        {
            if (PlayerHeat.Local == null || PlayerHeat.Local.OwnerClientId != clientId)
                return;
            var caught = verdict == SearchVerdict.Caught || verdict == SearchVerdict.Arrested;
            Flash(caught ? new Color(0.9f, 0.12f, 0.08f) : new Color(0.3f, 0.85f, 0.3f));
        }

        void OnDealResolved(DealResult result, int payment, int tip)
        {
            if (result == DealResult.Ok)
                Flash(new Color(0.95f, 0.8f, 0.2f));
        }

        void Flash(Color color)
        {
            if (m_Flash == null)
                return;
            m_Flash.style.borderTopColor = m_Flash.style.borderBottomColor =
                m_Flash.style.borderLeftColor = m_Flash.style.borderRightColor = color;
            m_Flash.style.backgroundColor = new Color(color.r, color.g, color.b, 0.12f);
            m_FlashStart = Time.time;
        }

        void AnimateFlash()
        {
            if (m_Flash == null)
                return;
            var t = (Time.time - m_FlashStart) / k_FlashSeconds;
            m_Flash.style.opacity = t >= 1f ? 0f : 0.85f * (1f - t);
        }

        // ================================================================ field of view

        void UpdateView()
        {
            var player = FirstPersonController.Local;
            var camera = player != null ? player.GetComponentInChildren<Camera>() : null;
            if (camera != m_Camera)
            {
                RestoreFov();
                m_Camera = camera;
                RestoreFovTo(m_Camera);
            }
            if (m_Camera == null)
                return;
            var searched = PlayerHeat.Local != null && PlayerHeat.Local.IsSearched;
            var target = FirstPersonController.FieldOfView;
            if (searched) target -= m_SearchZoom;
            else if (!PhoneController.CameraUp) target += player.SpeedView; // a phone doesn't zoom out because you run
            m_Camera.fieldOfView = Mathf.Lerp(m_Camera.fieldOfView, target, 1f - Mathf.Exp(-m_ZoomSpeed * Time.unscaledDeltaTime));
        }

        void RestoreFov()
        {
            RestoreFovTo(m_Camera);
            m_Camera = null;
        }

        static void RestoreFovTo(Camera camera)
        {
            if (camera != null)
                camera.fieldOfView = FirstPersonController.FieldOfView;
        }
    }
}
