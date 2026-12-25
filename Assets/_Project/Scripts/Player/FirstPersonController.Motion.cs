using ProteinUnderground.Audio;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public partial class FirstPersonController
    {
        const string BobKey = "ProteinUnderground.CameraBob";
        public const float DefaultBob = .45f;
        static float? bobSetting;
        public static float CameraBob
        {
            get => bobSetting ??= Mathf.Clamp01(PlayerPrefs.GetFloat(BobKey,DefaultBob));
            set
            {
                bobSetting = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(BobKey,bobSetting.Value);
            }
        }

        const string SensitivityKey = "ProteinUnderground.MouseSensitivity", ViewKey = "ProteinUnderground.FieldOfView";
        public const float MinSensitivity = .2f, MaxSensitivity = 3, MinView = 60, MaxView = 95, DefaultView = 70;
        // How much wider the view gets at a normal sprint. Stronger or angrier players run faster and see a little more of it.
        const float SprintView = 8, MostSprintView = 11;
        static float? sensitivitySetting, viewSetting;

        /// <summary>Times the normal mouse speed.</summary>
        public static float MouseSensitivity
        {
            get => sensitivitySetting ??= Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey,1),MinSensitivity,MaxSensitivity);
            set
            {
                sensitivitySetting = Mathf.Clamp(value,MinSensitivity,MaxSensitivity);
                PlayerPrefs.SetFloat(SensitivityKey,sensitivitySetting.Value);
            }
        }

        /// <summary>The player's own choice, in degrees from top to bottom.</summary>
        public static float FieldOfView
        {
            get => viewSetting ??= Mathf.Clamp(PlayerPrefs.GetFloat(ViewKey,DefaultView),MinView,MaxView);
            set
            {
                viewSetting = Mathf.Clamp(value,MinView,MaxView);
                PlayerPrefs.SetFloat(ViewKey,viewSetting.Value);
            }
        }

        /// <summary>Degrees to add to the view for the speed above a walk that they really have, so not against a wall.</summary>
        internal float SpeedView => SpeedViewAt(m_Momentum.Velocity.magnitude,m_WalkSpeed,m_SprintSpeed);

        public static float SpeedViewAt(float speed, float walk, float sprint) =>
            Mathf.Clamp(SprintView*(speed-walk)/(sprint-walk),0,MostSprintView);

        DayNightLighting motionSky;
        bool strideReady, rightSupport, leftGround;
        float airTime, impact, settle, exertion, nextBreath, lastFoot, flight;
        internal float AirPose => flight;

        internal void ResetMotion()
        {
            strideReady = leftGround = false;
            airTime = impact = settle = exertion = nextBreath = flight = 0;
        }

        // Called directly by the animated body after it advances its stride.
        // Contacts come from the returning leg meeting the ground, not a separate timer.
        internal float FollowStride(float stride, float swing, float speed, float distance, float physique)
        {
            float dt = Time.deltaTime;
            if (!IsSpawned || Riding || distance > 1.5f || (IsOwner &&
                (InputBlocked || TrainingLocked || KnockedDown || SearchLocked || Emoting)))
            {
                ResetMotion();
                return 0;
            }
            if (dt <= 0) return 0;
            bool grounded = IsOwner ? m_Controller.isGrounded :
                Physics.Raycast(transform.position+Vector3.up*.2f,Vector3.down,.37f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            bool moving = distance > .12f*dt && swing > .08f;
            float pace = Mathf.InverseLerp(m_WalkSpeed,m_SprintSpeed,speed);
            bool support = Mathf.Cos(stride)>0;
            bool contact = strideReady && support != rightSupport && moving && grounded;
            rightSupport = support;
            strideReady = grounded;
            if (!grounded)
            {
                airTime += dt;
                leftGround |= airTime > .1f;
            }
            bool landed = leftGround && grounded;
            if (landed)
            {
                impact = Mathf.Clamp01((IsOwner ? -m_VerticalVelocity : airTime*10)/8);
                settle = 0;
            }
            if (grounded) { leftGround = false; airTime = 0; }
            flight = Mathf.MoveTowards(flight,grounded ? 0 : 1,dt*9);
            if (landed || (contact && Time.time-lastFoot>.14f))
            {
                lastFoot = Time.time;
                FootContact(landed ? 0 : support ? 1 : -1,pace,physique,landed ? impact : 0);
            }

            // Compress knees and hips on impact and ease back to standing.
            settle = Mathf.Min(1,settle+dt/.32f);
            float compression = impact*Mathf.Sin(settle*Mathf.PI)*(1-settle)*1.7f;
            if (IsOwner)
            {
                float amplitude = m_Crouching.Value ? .45f : 1;
                float bob = swing*amplitude*(1-flight);
                float lateral = Mathf.Sin(stride)*(.009f+.008f*pace);
                float vertical = Mathf.Cos(2*stride)*(.014f+.012f*pace);
                if (m_CameraRoot)
                    m_CameraRoot.localPosition += CameraBob*new Vector3(lateral*bob,vertical*bob-.082f*compression,0);
                bool sprint = moving && grounded && IsHurrying;
                exertion = Mathf.MoveTowards(exertion,sprint ? 1 : 0,dt/(sprint ? 5 : 7));
                if (exertion > .18f && Time.time >= nextBreath)
                {
                    GameAudio.Instance?.Motion(MotionSound.Breath,.19f*exertion,.86f+.22f*exertion);
                    nextBreath = Time.time + Mathf.Lerp(2.15f,1.25f,exertion);
                }
            }
            return compression;
        }

        void FootContact(int side,float pace,float physique,float landing)
        {
            var foot = transform.position + transform.right*(side*.12f);
            if (!Physics.Raycast(foot+Vector3.up*.3f,Vector3.down,out var hit,.65f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
            var point = hit.point;
            float depth = WillowPond.Depth(point);
            if (depth > .03f)
            {
                float splash = (.45f+.3f*pace+.12f*Mathf.Clamp01(physique)+.4f*landing)*(m_Crouching.Value ? .5f : 1);
                WillowPond.Ripple(point,.7f+.6f*landing);
                GameAudio.Instance?.Motion(MotionSound.Splash,splash,1.08f-.2f*Mathf.Min(1,depth/WillowPond.Level),IsOwner ? (Vector3?)null : point);
                return;
            }
            var renderer = hit.collider.GetComponent<Renderer>();
            var material = renderer ? renderer.sharedMaterial : null;
            var surface = Footing.Surface(point,hit.collider.name,material ? material.name : string.Empty);
            float mass = Mathf.Clamp01(physique);
            float gain = (.37f+.12f*pace+.11f*mass+.16f*landing)*(m_Crouching.Value ? .42f : 1);
            float pitch = 1.04f-.17f*mass+.05f*pace;
            Vector3? source = IsOwner ? null : point;
            var audio = GameAudio.Instance;
            if (audio)
            {
                audio.Motion(surface,gain,pitch,source);
                if (landing>0) audio.Motion(MotionSound.Landing,.62f*landing,pitch,source);
                if (IsOwner && landing>.55f) Rumble.Play(RumbleKind.Landing,landing);
                if (IsOwner) audio.Motion(MotionSound.Cloth,gain*.19f,.92f+.21f*pace);
            }
            if (!motionSky) motionSky = FindAnyObjectByType<DayNightLighting>();
            if (!motionSky || !motionSky.isActiveAndEnabled) return;
            float wet = Footing.Puddle(point,motionSky.Conditions.Wet);
            if (wet<=0 || Physics.Raycast(point+Vector3.up*1.5f,Vector3.up,9,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
            motionSky.Splash(point,wet*(.64f+.22f*pace+.35f*landing));
            if (audio) audio.Motion(MotionSound.Splash,wet*gain*.56f,pitch,source);
        }
    }
}
