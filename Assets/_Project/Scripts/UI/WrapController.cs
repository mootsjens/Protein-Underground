using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Wrapping goods by hand, away from the garage workbench. While the local player carries an unwrapped
    /// stack and enough empty wrappers for it, a hint offers "Hold R" (Y on a gamepad). Holding it asks the
    /// host to start, keeps the player in place, shows a progress bar and plays parcel tape; letting go early
    /// cancels. The host times the wrap and decides the result (<see cref="DisguiseDirector"/>); this is only
    /// the local input and presentation.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class WrapController : MonoBehaviour
    {
        const float k_TapeEverySeconds = 1.1f;
        const float k_AnswerGraceSeconds = 3f;
        const float k_MessageSeconds = 2.5f;

        enum Phase
        {
            Idle,
            Asking,
            Wrapping,
        }

        InputAction m_Wrap;
        VisualElement m_Box, m_Bar, m_Fill;
        Label m_Hint;
        Phase m_Phase;
        float m_StartedAt, m_Duration, m_NextTape, m_MessageUntil;
        string m_Message;

        /// <summary>True while the local player is wrapping (or waiting for the host to start).</summary>
        public static bool IsWrapping { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsWrapping = false;

        void OnEnable()
        {
            m_Wrap = new InputAction("Wrap", InputActionType.Button, "<Keyboard>/r");
            m_Wrap.AddBinding("<Gamepad>/buttonNorth");
            m_Wrap.Enable();
            BuildUi(GetComponent<UIDocument>().rootVisualElement);
            DisguiseDirector.RequestAnswered += OnAnswer;
        }

        void OnDisable()
        {
            DisguiseDirector.RequestAnswered -= OnAnswer;
            m_Wrap?.Disable();
            m_Wrap?.Dispose();
            m_Wrap = null;
            m_Box?.RemoveFromHierarchy();
            Stop();
        }

        void BuildUi(VisualElement root)
        {
            m_Box = new VisualElement { name = "wrap", pickingMode = PickingMode.Ignore };
            m_Box.style.position = Position.Absolute;
            m_Box.style.left = 0;
            m_Box.style.right = 0;
            m_Box.style.top = Length.Percent(57);
            m_Box.style.alignItems = Align.Center;

            m_Hint = new Label { pickingMode = PickingMode.Ignore };
            m_Hint.style.fontSize = 17;
            m_Hint.style.color = new Color(1f, 0.95f, 0.8f);
            m_Hint.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            m_Hint.style.paddingLeft = m_Hint.style.paddingRight = 10;
            m_Hint.style.paddingTop = m_Hint.style.paddingBottom = 4;
            m_Hint.style.borderTopLeftRadius = m_Hint.style.borderTopRightRadius = 4;
            m_Hint.style.borderBottomLeftRadius = m_Hint.style.borderBottomRightRadius = 4;
            m_Box.Add(m_Hint);

            m_Bar = new VisualElement { pickingMode = PickingMode.Ignore };
            m_Bar.style.width = 260;
            m_Bar.style.height = 14;
            m_Bar.style.marginTop = 6;
            m_Bar.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            m_Bar.style.borderTopWidth = m_Bar.style.borderBottomWidth = 2;
            m_Bar.style.borderLeftWidth = m_Bar.style.borderRightWidth = 2;
            var edge = new Color(0.95f, 0.85f, 0.55f);
            m_Bar.style.borderTopColor = m_Bar.style.borderBottomColor = edge;
            m_Bar.style.borderLeftColor = m_Bar.style.borderRightColor = edge;
            m_Fill = new VisualElement { pickingMode = PickingMode.Ignore };
            m_Fill.style.height = Length.Percent(100);
            m_Fill.style.width = 0;
            m_Fill.style.backgroundColor = new Color(0.75f, 0.6f, 0.95f);
            m_Bar.Add(m_Fill);
            m_Box.Add(m_Bar);

            root.Add(m_Box);
            m_Box.style.display = DisplayStyle.None;
        }

        void Update()
        {
            var director = DisguiseDirector.Instance;
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            var settings = HeatDirector.Instance != null ? HeatDirector.Instance.Settings : null;
            if (director == null || !director.IsSpawned || state == null || backpack == null || settings == null)
            {
                Stop();
                Show(null, false, 0f);
                return;
            }

            var free = !FirstPersonController.InputBlocked && !FirstPersonController.SearchLocked && !FirstPersonController.TrainingLocked
                       && !PanelState.IsOpen && UnityEngine.Cursor.lockState == CursorLockMode.Locked
                       && (PlayerHeat.Local == null || !PlayerHeat.Local.IsBusy);
            var held = m_Wrap != null && m_Wrap.IsPressed();

            if (m_Phase != Phase.Idle)
            {
                if (!held || !free)
                {
                    Stop(); // first, so the host's "cancelled" answer (instant on the host) is not shown as an interruption
                    director.RequestCancelWrap();
                }
                else if (m_Phase == Phase.Wrapping && Time.time > m_StartedAt + m_Duration + k_AnswerGraceSeconds)
                    Stop(); // the host never answered (left the game?)
            }

            if (m_Phase == Phase.Wrapping)
            {
                if (Time.time >= m_NextTape)
                {
                    m_NextTape = Time.time + k_TapeEverySeconds;
                    Audio.GameAudio.PlayLocal(Audio.SoundId.PackTape);
                }
                var progress = Mathf.Clamp01((Time.time - m_StartedAt) / Mathf.Max(0.01f, m_Duration));
                Show($"Wrapping... keep holding [{KeyLabel()}]", true, progress);
                return;
            }
            if (m_Phase == Phase.Asking)
            {
                Show("Wrapping...", true, 0f);
                return;
            }

            if (Time.unscaledTime < m_MessageUntil)
            {
                Show(m_Message, false, 0f);
                return;
            }

            var slots = backpack.Snapshot();
            var covers = director.CoverProducts(state.Catalog);
            var wrappers = director.WrapperProducts(state.Catalog);
            var slot = free ? DisguiseRules.NextWrappable(slots, covers, wrappers, state.Now) : -1;
            if (slot < 0)
            {
                Show(null, false, 0f);
                return;
            }
            var stack = slots[slot];
            var product = state.Catalog.Get(stack.ProductIndex);
            var cover = director.GetCover(DisguiseRules.CoverFor(stack.ProductIndex, covers));
            var seconds = DisguiseRules.WrapSeconds(stack.Quantity, settings);
            Show($"Hold [{KeyLabel()}]: wrap {product?.FormatAmount(stack.Quantity)} in {cover?.PluralName} ({seconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)}s)", false, 0f);

            if (m_Wrap.WasPressedThisFrame())
            {
                m_Phase = Phase.Asking;
                m_Duration = seconds;
                IsWrapping = true;
                FirstPersonController.WrapLocked = true;
                director.RequestStartWrap(slot);
            }
        }

        void OnAnswer(CoverRequestResult result, int coverIndex, int count)
        {
            switch (result)
            {
                case CoverRequestResult.WrapStarted when m_Phase == Phase.Asking:
                    m_Phase = Phase.Wrapping;
                    m_StartedAt = Time.time;
                    m_NextTape = Time.time;
                    break;
                case CoverRequestResult.WrapStarted:
                    break; // let go before the host answered: the cancel is already on its way
                case CoverRequestResult.WrapCancelled when m_Phase != Phase.Idle:
                    Stop();
                    Flash("Wrapping interrupted.");
                    break;
                case CoverRequestResult.Wrapped:
                case CoverRequestResult.NeedWrappers:
                case CoverRequestResult.NothingToPack:
                case CoverRequestResult.Busy:
                case CoverRequestResult.Invalid:
                case CoverRequestResult.NotEnoughCash:
                    if (m_Phase != Phase.Idle)
                        Stop();
                    break;
            }
        }

        void Stop()
        {
            m_Phase = Phase.Idle;
            IsWrapping = false;
            FirstPersonController.WrapLocked = false;
        }

        void Flash(string message)
        {
            m_Message = message;
            m_MessageUntil = Time.unscaledTime + k_MessageSeconds;
        }

        void Show(string hint, bool bar, float progress)
        {
            if (m_Box == null)
                return;
            var visible = !string.IsNullOrEmpty(hint);
            m_Box.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible)
                return;
            m_Hint.text = hint;
            m_Bar.style.display = bar ? DisplayStyle.Flex : DisplayStyle.None;
            m_Fill.style.width = Length.Percent(progress * 100f);
        }

        static string KeyLabel()
        {
            var gamepad = Gamepad.current;
            var keyboard = Keyboard.current;
            if (gamepad != null && (keyboard == null || gamepad.lastUpdateTime > keyboard.lastUpdateTime))
                return "Y";
            return "R";
        }
    }
}
