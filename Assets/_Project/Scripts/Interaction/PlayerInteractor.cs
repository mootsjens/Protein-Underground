using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Interaction
{
    /// <summary>
    /// Local player only: finds the interactable under the crosshair within reach and uses it
    /// on E (keyboard) or X / west button (gamepad). The HUD shows <see cref="CurrentPrompt"/>.
    /// </summary>
    public class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] Camera m_Camera;
        [SerializeField] float m_Range = 3f;
        [SerializeField] LayerMask m_Mask = ~0;

        static readonly RaycastHit[] s_Hits = new RaycastHit[16];

        InputAction m_InteractAction;
        IInteractable m_Target;

        /// <summary>Prompt for the local player, such as "[E] Talk to Granny Edda", or empty.</summary>
        public static string CurrentPrompt { get; private set; } = string.Empty;

        public float Range
        {
            get => m_Range;
            set => m_Range = value;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
            {
                enabled = false;
                return;
            }
            m_InteractAction = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            m_InteractAction.AddBinding("<Gamepad>/buttonWest");
            m_InteractAction.Enable();
        }

        public override void OnNetworkDespawn()
        {
            if (m_InteractAction != null)
            {
                m_InteractAction.Disable();
                m_InteractAction.Dispose();
                m_InteractAction = null;
            }
            if (IsOwner)
                CurrentPrompt = string.Empty;
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner)
                return;

            m_Target = FirstPersonController.InputBlocked || FirstPersonController.SearchLocked ? null : FindTarget();
            CurrentPrompt = m_Target != null ? $"[{KeyLabel()}] {m_Target.InteractionText}" : string.Empty;

            if (m_Target != null && m_InteractAction != null && m_InteractAction.WasPressedThisFrame())
                m_Target.Interact();
        }

        IInteractable FindTarget()
        {
            var cam = m_Camera != null ? m_Camera : Camera.main;
            if (cam == null)
                return null;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            // The camera sits inside the player's own capsule, and looking steeply down (at low shelves) the ray can meet it:
            // take the nearest hit that is not part of this player.
            var count = Physics.RaycastNonAlloc(ray, s_Hits, m_Range, m_Mask, QueryTriggerInteraction.Collide);
            Collider nearest = null;
            var nearestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var c = s_Hits[i].collider;
                if (c.transform.root == transform.root || s_Hits[i].distance >= nearestDistance)
                    continue;
                nearest = c;
                nearestDistance = s_Hits[i].distance;
            }
            if (nearest == null)
                return null;
            var interactable = nearest.GetComponentInParent<IInteractable>();
            return interactable != null && interactable.CanInteract ? interactable : null;
        }

        static string KeyLabel()
        {
            var gamepad = Gamepad.current;
            var keyboard = Keyboard.current;
            if (gamepad != null && (keyboard == null || gamepad.lastUpdateTime > keyboard.lastUpdateTime))
                return "X";
            return "E";
        }
    }
}
