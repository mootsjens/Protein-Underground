using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// First-person movement for the local player. Movement is owner-authoritative (trusted co-op):
    /// the owner moves its own CharacterController and an owner-authority NetworkTransform shares the result.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public partial class FirstPersonController : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] Transform m_CameraRoot;
        [SerializeField] Camera m_Camera;
        [SerializeField] AudioListener m_AudioListener;
        [SerializeField] Transform m_Body;

        [Header("Movement")]
        [SerializeField] float m_WalkSpeed = 4.5f;
        [SerializeField] float m_SprintSpeed = 7.5f;
        [SerializeField] float m_CrouchSpeed = 2.2f;
        [SerializeField] float m_JumpHeight = 1.2f;
        [SerializeField] float m_Gravity = -20f;

        [Header("Look")]
        [SerializeField] float m_MouseSensitivity = 0.12f;
        [SerializeField] float m_StickDegreesPerSecond = 160f;
        [SerializeField] float m_MaxPitch = 85f;

        [Header("Crouch")]
        [SerializeField] float m_StandHeight = 1.8f;
        [SerializeField] float m_CrouchHeight = 1.1f;
        [SerializeField] float m_CrouchTransitionSpeed = 6f;
        [SerializeField] float m_EyeBelowTop = 0.15f;

        /// <summary>Set by menus: while true the local player ignores move and look input.</summary>
        public static bool InputBlocked { get; set; }

        /// <summary>Set while an officer searches the local player: no moving, looking or interacting.</summary>
        public static bool SearchLocked { get; set; }

        /// <summary>Set while the local player trains at the gym: no moving, but looking around is fine.</summary>
        public static bool TrainingLocked { get; set; }

        /// <summary>Sprint speed is multiplied by this (a Toned player runs faster).</summary>
        public static float SprintMultiplier { get; set; } = 1f;

        /// <summary>Camera shake in degrees (anger): 0 for none. A stand-in until the real shaking visuals.</summary>
        public static float ShakeDegrees { get; set; }

        /// <summary>The local (owned) player, if one is spawned.</summary>
        public static FirstPersonController Local { get; private set; }

        /// <summary>Crouch pose, written by the owner (part of owner-authoritative movement) so others see it.</summary>
        readonly NetworkVariable<bool> m_Crouching = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // Sprinting with somewhere to go (the Walk, Don't Run Act). Owner-written: the host only reads it.
        readonly NetworkVariable<bool> m_Hurrying = new NetworkVariable<bool>(false,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Sprinting, or cycling faster than walking pace, right now, on every peer.</summary>
        public bool IsHurrying => m_Hurrying.Value;

        /// <summary>Ministry crates in both arms, on every peer: no sprinting, jumping, cycling, emotes or holding anything else.</summary>
        internal bool HandsFull => Heist.HeistDirector.Carrying(this);

        CharacterController m_Controller;
        NetworkTransform m_NetworkTransform;
        PlayerIdentity m_Identity;

        InputAction m_Move, m_LookMouse, m_LookStick, m_Jump, m_Sprint, m_Crouch;
        readonly List<GameObject> m_DisabledSceneCameras = new List<GameObject>();

        const float k_FallRescueHeight = -50f;
        float m_Yaw, m_Pitch, m_VerticalVelocity, m_CurrentHeight, m_LastGrounded;
        Momentum m_Momentum;
        Latch m_SprintLatch, m_CrouchLatch;
        bool m_SpawnApplied;

        void Awake()
        {
            m_Controller = GetComponent<CharacterController>();
            m_NetworkTransform = GetComponent<NetworkTransform>();
            m_Identity = GetComponent<PlayerIdentity>();
            riderHeat = GetComponent<Law.PlayerHeat>();
            riderMuscle = GetComponent<Gains.PlayerMuscle>();
            m_CurrentHeight = m_StandHeight;
        }

        public override void OnNetworkSpawn()
        {
            m_Crouching.OnValueChanged += OnCrouchingChanged;
            ApplyBodyPose(m_Crouching.Value ? m_CrouchHeight : m_StandHeight);

            var owner = IsOwner;
            if (m_Camera != null) m_Camera.enabled = owner;
            if (m_AudioListener != null) m_AudioListener.enabled = owner;
            if (!owner)
                return;

            Local = this;
            BindHandActions();
            InputBlocked = false;
            SearchLocked = false;
            TrainingLocked = false;
            SprintMultiplier = 1f;
            ShakeDegrees = 0f;
            m_Yaw = transform.eulerAngles.y;
            // Only hide the fallback capsule. CharacterModel owns visibility for the clothing and limbs.
            if (m_Body && m_Body.TryGetComponent<Renderer>(out var capsule))
                capsule.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            CreateInput();
            TakeOverSceneCamera();
            SetCursorLocked(true);
        }

        public override void OnNetworkDespawn()
        {
            UnbindHandActions();
            EndEmote();
            EndFall();
            ReleaseBike();
            RemoveDecoy();
            m_Crouching.OnValueChanged -= OnCrouchingChanged;
            if (Local != this)
                return;

            Local = null;
            Rumble.Stop();
            InputBlocked = false;
            SearchLocked = false;
            TrainingLocked = false;
            SprintMultiplier = 1f;
            ShakeDegrees = 0f;
            DisposeInput();
            RestoreSceneCamera();
            SetCursorLocked(false);
        }

        public override void OnDestroy()
        {
            if (Local == this)
            {
                Local = null;
                DisposeInput();
                RestoreSceneCamera();
            }
            ReleaseBike();
            RemoveDecoy();
            base.OnDestroy();
        }

        void Update()
        {
            if (!IsSpawned) return;
            CheckBike();
            ShowHiding();
            UpdateImpacts();
            if (IsServer && Riding && ((riderHeat && riderHeat.IsBusy) || (riderMuscle && riderMuscle.IsTraining))) Park();
            if (!IsOwner) { DrawBike(); return; }

            if (!m_SpawnApplied)
            {
                if (m_Identity == null || !m_Identity.HasSpawn)
                    return;
                TeleportTo(m_Identity.SpawnPosition.Value, m_Identity.SpawnYaw.Value);
                m_SpawnApplied = true;
            }

            // Fell out of the world (through a gap or a bad collider): back to your spawn point, never stuck falling.
            if (transform.position.y < k_FallRescueHeight && m_Identity != null && m_Identity.HasSpawn)
                TeleportTo(m_Identity.SpawnPosition.Value, m_Identity.SpawnYaw.Value);

            if (KnockedDown && SearchLocked && !m_Tackled) EndFall();
            var blocked = InputBlocked || SearchLocked || KnockedDown;
            UpdateEmote(blocked);
            UpdateMoment(blocked);
            UpdateHeldSlot(blocked || Riding || TrainingLocked || HandsFull || (riderHeat && riderHeat.IsHidden));
            int visual = CurrentVisual();
            if (m_HandVisual.Value != visual) m_HandVisual.Value = visual;
            UpdateLook(blocked || Celebrating || (Gains.PlayerMuscle.Local && Gains.PlayerMuscle.Local.InYardSet));
            var rooted = blocked || TrainingLocked || TuckedAway;
            BikeInput(rooted || Emoting);
            if (Riding || TuckedAway || KnockedDown) m_CrouchLatch.Clear();
            // A menu doesn't make you stand up when one press keeps you down: an officer could be looking.
            var inMenu = InputBlocked && !SearchLocked && !TrainingLocked;
            UpdateCrouch(!Riding && (rooted ? inMenu && ControlSettings.ToggleCrouch && m_CrouchLatch.On
                : m_CrouchLatch.Read(m_Crouch, ControlSettings.ToggleCrouch)));
            HidingView();
            if (Riding) Ride(rooted);
            else if (TuckedAway) StayPut();
            else UpdateMovement(rooted);
            if (Riding || TuckedAway) m_Momentum = default;
            DrawBike();
            if (KnockedDown) UpdateFall();
        }

        /// <summary>Moves the owner to a point without interpolating through the world on other screens.</summary>
        public void TeleportTo(Vector3 position, float yaw)
        {
            EndEmote();
            ResetMotion();
            if (Riding && IsOwner) DismountRpc();
            EndFall();
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            m_Controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            m_Controller.enabled = true;
            m_Yaw = yaw;
            m_Pitch = 0f;
            m_VerticalVelocity = 0f;
            m_Momentum = default;
            m_SpawnApplied = true; // a teleport from the host (a saved spot) must not be undone by the first spawn placement
            if (m_NetworkTransform != null && m_NetworkTransform.CanCommitToTransform)
                m_NetworkTransform.Teleport(position, rotation, transform.localScale);
        }

        /// <summary>Turns the view towards a point; <paramref name="t"/> is how far to turn this call (1 = all the way).</summary>
        public void FaceTowards(Vector3 point, float t)
        {
            var eye = m_CameraRoot != null ? m_CameraRoot.position : transform.position + Vector3.up * 1.6f;
            var offset = point - eye;
            var flat = new Vector2(offset.x, offset.z).magnitude;
            if (flat < 0.05f)
                return;
            var yaw = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
            var pitch = Mathf.Clamp(-Mathf.Atan2(offset.y, flat) * Mathf.Rad2Deg, -m_MaxPitch, m_MaxPitch);
            t = Mathf.Clamp01(t);
            m_Yaw = Mathf.LerpAngle(m_Yaw, yaw, t);
            m_Pitch = Mathf.Lerp(m_Pitch, pitch, t);
        }

        // Late workout framing lasts one frame. UpdateLook and UpdateCrouch restore the original view.
        internal void WatchSet(Vector3 eye, Vector3 target)
        {
            if (m_CameraRoot)
                m_CameraRoot.SetPositionAndRotation(eye, Quaternion.LookRotation(target-eye));
        }

        void UpdateLook(bool blocked)
        {
            if (!blocked)
            {
                var mouse = m_LookMouse.ReadValue<Vector2>() * (m_MouseSensitivity * MouseSensitivity);
                var stick = m_LookStick.ReadValue<Vector2>() * (m_StickDegreesPerSecond * ControlSettings.StickSpeed * Time.deltaTime);
                var delta = mouse + stick;
                if (ControlSettings.InvertLook) delta.y = -delta.y;
                if (!Riding) m_Yaw += delta.x;
                m_Pitch = Mathf.Clamp(m_Pitch - delta.y, -m_MaxPitch, m_MaxPitch);
            }

            transform.rotation = Quaternion.Euler(0f, m_Yaw, 0f);
            if (m_CameraRoot != null)
            {
                var shake = ShakeDegrees;
                var t = Time.time * 23f;
                m_CameraRoot.localRotation = shake > 0f
                    ? Quaternion.Euler(m_Pitch + (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * shake, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * shake,
                        (Mathf.PerlinNoise(t, 5.1f) - 0.5f) * shake)
                    : Quaternion.Euler(m_Pitch, 0f, 0f);
            }
        }

        void UpdateCrouch(bool wantsCrouch)
        {
            var crouched = wantsCrouch || (m_Crouching.Value && !HasHeadroom());
            if (crouched != m_Crouching.Value)
                m_Crouching.Value = crouched;

            var target = crouched ? m_CrouchHeight : m_StandHeight;
            m_CurrentHeight = Mathf.MoveTowards(m_CurrentHeight, target, m_CrouchTransitionSpeed * Time.deltaTime);
            m_Controller.height = m_CurrentHeight;
            m_Controller.center = new Vector3(0f, m_CurrentHeight * 0.5f, 0f);
            if (m_CameraRoot != null)
                m_CameraRoot.localPosition = new Vector3(0f, m_CurrentHeight - m_EyeBelowTop, 0f);
            ApplyBodyPose(m_CurrentHeight);
        }

        bool HasHeadroom()
        {
            // A ray that starts inside our own capsule does not hit it.
            var origin = transform.position + Vector3.up * (m_CurrentHeight - 0.05f);
            var distance = m_StandHeight - m_CurrentHeight + 0.1f;
            return !Physics.SphereCast(origin, m_Controller.radius * 0.9f, Vector3.up, out _, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        void UpdateMovement(bool blocked)
        {
            var input = blocked ? Vector2.zero : Vector2.ClampMagnitude(m_Move.ReadValue<Vector2>(), 1f);
            var grounded = m_Controller.isGrounded;
            if (grounded && m_VerticalVelocity < 0f)
                m_VerticalVelocity = -2f;

            var crouched = m_Crouching.Value;
            // Nobody sprints through a duck pond, or through a sewer.
            var wading = World.WillowPond.Depth(transform.position);
            var wantsSprint = !blocked && m_SprintLatch.Read(m_Sprint, ControlSettings.ToggleSprint);
            if (crouched || input.sqrMagnitude < 0.01f)
                m_SprintLatch.Clear();
            var sprinting = wading < World.WillowPond.NoSprint && wantsSprint && !crouched && !HandsFull && input.y > 0.1f;
            var pace = World.WillowPond.PaceFor(wading);
            if (HandsFull)
                pace *= Heist.HeistDirector.PaceOf(OwnerClientId);
            var speed = pace * (crouched ? m_CrouchSpeed : sprinting ? m_SprintSpeed * SprintMultiplier : m_WalkSpeed);
            var hurrying = sprinting && grounded;
            if (m_Hurrying.Value != hurrying)
                m_Hurrying.Value = hurrying;

            if (!blocked && m_Jump.WasPressedThisFrame())
                m_CrouchLatch.Clear();
            if (!blocked && grounded && !crouched && !HandsFull && m_Jump.WasPressedThisFrame())
                m_VerticalVelocity = Mathf.Sqrt(m_JumpHeight * -2f * m_Gravity);
            m_VerticalVelocity += m_Gravity * Time.deltaTime;

            // An officer, a fall or a workout stops you dead. Opening a menu lets you finish your step.
            if (SearchLocked || KnockedDown || TrainingLocked)
                m_Momentum = default;
            if (grounded)
                m_LastGrounded = Time.time;
            // Losing touch for a moment on stairs or a bump isn't a jump.
            var firm = grounded || (m_VerticalVelocity <= 0f && Time.time - m_LastGrounded < 0.12f);
            var wanted = (transform.right * input.x + transform.forward * input.y) * speed;
            var step = m_Momentum.Step(wanted, m_WalkSpeed * pace, firm, Time.deltaTime);
            var from = transform.position;
            var touched = m_Controller.Move(step + Vector3.up * (m_VerticalVelocity * Time.deltaTime));
            if ((touched & CollisionFlags.Sides) != 0)
                m_Momentum.Blocked(step, transform.position - from, Time.deltaTime);
        }

        void OnCrouchingChanged(bool previous, bool current)
        {
            if (!IsOwner)
                ApplyBodyPose(current ? m_CrouchHeight : m_StandHeight);
        }

        void ApplyBodyPose(float height)
        {
            if (m_Body == null)
                return;
            // The body is a 2 m capsule mesh: scale it to the current height and keep its feet on the ground.
            m_Body.localScale = new Vector3(m_Body.localScale.x, height * 0.5f, m_Body.localScale.z);
            m_Body.localPosition = new Vector3(0f, height * 0.5f, 0f);
        }

        void CreateInput()
        {
            m_Move = new InputAction("Move", InputActionType.Value);
            m_Move.AddCompositeBinding("2DVector")
                .With("Up", KeyBinds.Path(KeyBinds.Get(GameKey.Forward))).With("Down", KeyBinds.Path(KeyBinds.Get(GameKey.Back)))
                .With("Left", KeyBinds.Path(KeyBinds.Get(GameKey.Left))).With("Right", KeyBinds.Path(KeyBinds.Get(GameKey.Right)));
            // Binding 0 is the composite itself, its four parts come after it.
            KeyBinds.Track(m_Move, 1, GameKey.Forward);
            KeyBinds.Track(m_Move, 2, GameKey.Back);
            KeyBinds.Track(m_Move, 3, GameKey.Left);
            KeyBinds.Track(m_Move, 4, GameKey.Right);
            m_Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            m_Move.AddBinding("<Gamepad>/leftStick");

            m_LookMouse = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
            m_LookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

            m_Jump = KeyBinds.Button("Jump", GameKey.Jump);
            m_Jump.AddBinding("<Gamepad>/buttonSouth");

            m_Sprint = KeyBinds.Button("Sprint", GameKey.Sprint);
            m_Sprint.AddBinding("<Gamepad>/leftStickPress");

            m_Crouch = KeyBinds.Button("Crouch", GameKey.Crouch);
            m_Crouch.AddBinding("<Gamepad>/buttonEast");

            foreach (var action in AllActions())
                action.Enable();
        }

        void DisposeInput()
        {
            foreach (var action in AllActions())
            {
                if (action == null)
                    continue;
                KeyBinds.Forget(action);
                action.Disable();
                action.Dispose();
            }
            m_Move = m_LookMouse = m_LookStick = m_Jump = m_Sprint = m_Crouch = null;
        }

        IEnumerable<InputAction> AllActions()
        {
            yield return m_Move;
            yield return m_LookMouse;
            yield return m_LookStick;
            yield return m_Jump;
            yield return m_Sprint;
            yield return m_Crouch;
        }

        void TakeOverSceneCamera()
        {
            m_DisabledSceneCameras.Clear();
            foreach (var sceneCamera in FindObjectsByType<Camera>())
            {
                if (sceneCamera == m_Camera || !sceneCamera.CompareTag("MainCamera"))
                    continue;
                sceneCamera.gameObject.SetActive(false);
                m_DisabledSceneCameras.Add(sceneCamera.gameObject);
            }
            if (m_Camera != null)
                m_Camera.tag = "MainCamera";
        }

        void RestoreSceneCamera()
        {
            foreach (var sceneCamera in m_DisabledSceneCameras)
            {
                if (sceneCamera != null)
                    sceneCamera.SetActive(true);
            }
            m_DisabledSceneCameras.Clear();
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
