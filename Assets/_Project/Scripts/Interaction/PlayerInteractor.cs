using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Interaction
{
    /// <summary>
    /// Local player only: finds the interactable under the crosshair within reach and uses it
    /// on E (keyboard) or X / west button (gamepad). The HUD shows <see cref="CurrentPrompt"/>. Since 0.1.14 world labels never
    /// float: the name of what you look at (a person, a sign, a deal spot) joins the prompt when you are close enough.
    /// </summary>
    public class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] Camera m_Camera;
        [SerializeField] float m_Range = 3f;
        [SerializeField] LayerMask m_Mask = ~0;

        static readonly RaycastHit[] s_Hits = new RaycastHit[16];

        InputAction m_InteractAction, m_SecondAction;
        IInteractable m_Target;
        internal bool IsTarget(IInteractable target) => isActiveAndEnabled && IsSpawned && m_Target == target;
        Base.Furniture m_Furniture;      // movable furniture under the crosshair (0.1.16): hold E to move it
        Base.Furniture m_Pressing;       // E went down on this furniture and is still held
        float m_PressedAt;
        int m_YogaPlace = Law.HideRules.Nowhere;
        long m_PosedBeat;
        Collider m_Hit;
        Vector3 m_HitPoint;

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
            m_InteractAction = KeyBinds.Button("Interact", GameKey.Use);
            m_InteractAction.AddBinding("<Gamepad>/buttonWest");
            m_InteractAction.Enable();
            m_SecondAction = KeyBinds.Button("InteractSecond", GameKey.Second);
            m_SecondAction.AddBinding("<Gamepad>/buttonNorth");
            m_SecondAction.Enable();
        }

        public override void OnNetworkDespawn()
        {
            if (m_InteractAction != null)
            {
                KeyBinds.Forget(m_InteractAction);
                m_InteractAction.Disable();
                m_InteractAction.Dispose();
                m_InteractAction = null;
            }
            if (m_SecondAction != null)
            {
                KeyBinds.Forget(m_SecondAction);
                m_SecondAction.Disable();
                m_SecondAction.Dispose();
                m_SecondAction = null;
            }
            if (IsOwner)
                CurrentPrompt = string.Empty;
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner)
                return;

            if (Base.FurnitureMover.Active || Base.FurnitureMover.EndedThisFrame)
            {
                m_Target = null;
                m_Pressing = null;
                CurrentPrompt = Base.FurnitureMover.Prompt;
                return;
            }

            var blocked = FirstPersonController.InputBlocked || FirstPersonController.SearchLocked
                || (FirstPersonController.Local && (FirstPersonController.Local.KnockedDown || FirstPersonController.Local.Emoting));
            var rider = FirstPersonController.Local;
            var hidden = Law.PlayerHeat.Local;
            if (hidden && hidden.IsHidden)
            {
                WhileHidden(hidden, blocked);
                return;
            }
            if (rider && rider.Riding)
            {
                m_Target = null;
                m_Pressing = null;
                CurrentPrompt = blocked ? "" : rider.BikePrompt();
                return;
            }
            var muscle = Gains.PlayerMuscle.Local;
            if (muscle && muscle.InYardSet)
            {
                m_Target = null;
                m_Pressing = null;
                CurrentPrompt = blocked ? string.Empty : $"[{KeyLabel()}] Stop training";
                if (!blocked && m_InteractAction != null && m_InteractAction.WasPressedThisFrame())
                    muscle.RequestTrain(Gains.Exercise.Rest);
                else if (!blocked && !UI.PanelState.IsOpen &&
                    (KeyBinds.Pressed(GameKey.Jump) ||
                     Gamepad.current?.buttonSouth.wasPressedThisFrame == true))
                    muscle.TryRep();
                return;
            }
            if (rider && rider.HandsFull)
            {
                WithCrate(blocked);
                return;
            }
            m_Target = blocked ? null : FindTarget();
            m_Furniture = blocked || m_Hit == null ? null : m_Hit.GetComponentInParent<Base.Furniture>();
            if (m_Furniture != null && !m_Furniture.Movable)
                m_Furniture = null;
            var prompt = m_Target != null ? $"[{KeyLabel()}] {m_Target.InteractionText}" : string.Empty;
            var second = m_Target is ISecondInteractable choice && choice.CanInteractSecond ? choice : null;
            if (second != null)
                prompt += $"\n[{(UsingGamepad() ? "Y" : KeyBinds.Label(GameKey.Second))}] {second.SecondInteractionText}";
            if (m_Furniture != null)
                prompt = Combine(prompt, $"[hold {KeyLabel()}] Move the {m_Furniture.DisplayName.ToLowerInvariant()}");
            var title = blocked || m_Hit == null ? string.Empty : LabelFor(m_Hit, m_HitPoint);
            CurrentPrompt = Combine(title, prompt);
            if (!blocked && rider && string.IsNullOrEmpty(CurrentPrompt)) CurrentPrompt = rider.BikePrompt();

            if (m_InteractAction == null)
                return;
            if (second != null && m_SecondAction.WasPressedThisFrame())
            {
                second.InteractSecond();
                return;
            }
            if (m_Furniture == null)
            {
                m_Pressing = null;
                if (m_Target != null && m_InteractAction.WasPressedThisFrame())
                    m_Target.Interact();
                return;
            }
            // On furniture a tap uses it (on release) and a hold lifts it to move.
            if (m_InteractAction.WasPressedThisFrame())
            {
                m_Pressing = m_Furniture;
                m_PressedAt = Time.unscaledTime;
            }
            if (m_Pressing == null)
                return;
            var hold = Base.FurnitureDirector.Instance != null ? Base.FurnitureDirector.Instance.Settings.HoldToMoveSeconds : 0.45f;
            if (m_Pressing != m_Furniture)
                m_Pressing = null;
            else if (m_InteractAction.IsPressed() && Time.unscaledTime - m_PressedAt >= hold)
            {
                Base.FurnitureMover.Begin(m_Pressing);
                m_Pressing = null;
            }
            else if (m_InteractAction.WasReleasedThisFrame())
            {
                m_Pressing = null;
                m_Target?.Interact();
            }
        }

        /// <summary>In a bin you can only climb out. In the yoga class you keep up, and under water you count the seconds.</summary>
        void WhileHidden(Law.PlayerHeat hidden, bool blocked)
        {
            m_Target = null;
            m_Pressing = null;
            m_Furniture = null;
            CurrentPrompt = string.Empty;
            var director = Law.HeatDirector.Instance;
            if (blocked || director == null)
                return;
            if (hidden.Hiding == Law.HideKind.Pond)
            {
                var left = Mathf.Max(0, Mathf.CeilToInt((float)(hidden.BreathEnds - NetworkManager.ServerTime.Time)));
                CurrentPrompt = $"You are a duck. Air left: {left} s\nStand up to breathe";
                return;
            }
            var open = !UI.PanelState.IsOpen;
            if (hidden.Hiding == Law.HideKind.Yoga)
            {
                var beat = Law.HeatDirector.YogaBeat;
                var pose = Law.HideRules.PoseName(beat);
                if (m_YogaPlace != hidden.Hideout)
                {
                    m_YogaPlace = hidden.Hideout;
                    m_PosedBeat = beat; // the class is already in this one
                }
                var due = m_PosedBeat != beat && Law.HeatDirector.SinceYogaPose <= Law.HideRules.PoseWindow;
                CurrentPrompt = (due ? $"[{(UsingGamepad() ? "A" : KeyBinds.Label(GameKey.Jump))}] NEW POSE: {pose}!" : (Law.HeatDirector.YogaClassEnding ? $"Hold it... {pose}\nThe class is almost over" : $"Hold it... {pose}")) + $"\n[{KeyLabel()}] Leave the class";
                if (open && (KeyBinds.Pressed(GameKey.Jump) || Gamepad.current?.buttonSouth.wasPressedThisFrame == true))
                {
                    if (due) m_PosedBeat = beat;
                    director.RequestPose();
                }
            }
            else
                CurrentPrompt = $"Shhh. You are compost.\n[{KeyLabel()}] Climb out";
            if (open && m_InteractAction != null && m_InteractAction.WasPressedThisFrame())
            {
                m_YogaPlace = Law.HideRules.Nowhere;
                director.RequestLeaveHideout();
            }
        }

        /// <summary>With a Ministry crate in both arms: doors, shelves and other crates still work, and Q puts the top crate down.</summary>
        void WithCrate(bool blocked)
        {
            m_Furniture = null;
            m_Pressing = null;
            m_Target = blocked ? null : FindTarget() as IUsableWithFullHands;
            if (blocked)
            {
                CurrentPrompt = string.Empty;
                return;
            }
            var prompt = $"{Heist.HeistDirector.CarryStatus()}\n[{(UsingGamepad() ? "Y" : KeyBinds.Label(GameKey.Second))}] Put down the crate";
            CurrentPrompt = m_Target != null ? $"[{KeyLabel()}] {m_Target.InteractionText}\n{prompt}" : prompt;
            if (UI.PanelState.IsOpen || m_InteractAction == null)
                return;
            if (m_SecondAction.WasPressedThisFrame())
                Heist.HeistDirector.Instance.RequestPutDown();
            else if (m_Target != null && m_InteractAction.WasPressedThisFrame())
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
            m_Hit = nearest;
            if (nearest == null)
                return null;
            m_HitPoint = s_Hits[System.Array.FindIndex(s_Hits, 0, count, h => h.collider == nearest)].point;
            var interactable = nearest.GetComponentInParent<IInteractable>();
            return interactable != null && interactable.CanInteract ? interactable : null;
        }

        /// <summary>The label of what was hit: a person's own name, or a sign standing over the spot.</summary>
        string LabelFor(Collider hit, Vector3 point)
        {
            Transform person = null;
            var agent = hit.GetComponentInParent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
                person = agent.transform;
            else
            {
                var controller = hit.GetComponentInParent<CharacterController>();
                if (controller != null)
                    person = controller.transform;
            }
            return NameTag.Find(point, person, transform.root);
        }

        /// <summary>The label on a line above the prompt, unless the prompt already says it.</summary>
        static string Combine(string title, string prompt)
        {
            if (string.IsNullOrEmpty(title))
                return prompt;
            if (string.IsNullOrEmpty(prompt))
                return title;
            var first = title.Split(new[] { "  ·  " }, System.StringSplitOptions.None)[0];
            return prompt.IndexOf(first, System.StringComparison.OrdinalIgnoreCase) >= 0 ? prompt : $"{title}\n{prompt}";
        }

        static string KeyLabel() => UsingGamepad() ? "X" : KeyBinds.Label(GameKey.Use);

        static bool UsingGamepad()
        {
            var gamepad = Gamepad.current;
            var keyboard = Keyboard.current;
            return gamepad != null && (keyboard == null || gamepad.lastUpdateTime > keyboard.lastUpdateTime);
        }
    }
}
