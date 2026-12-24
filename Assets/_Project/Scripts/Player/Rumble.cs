using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Player
{
    public enum RumbleKind { Tackle, Shove, Shrug, Landing, Bite, Gulp }

    /// <summary>
    /// Vibration of the controller somebody is playing with. A controller that only lies on the desk stays still. Goes by real
    /// time, and always lets go of the motors: when it's over, when the window loses focus and when the game closes.
    /// </summary>
    public sealed class Rumble : MonoBehaviour
    {
        // Low is the heavy motor, high the light buzzing one. Seconds, and 0 to 1.
        public readonly struct Beat
        {
            public readonly float At, Length, Low, High;
            public Beat(float at, float length, float low, float high) => (At, Length, Low, High) = (at, length, low, high);
            public float End => At + Length;
        }

        const string k_Key = "ProteinUnderground.Vibration";
        static Rumble s_Instance;
        static float? s_Strength;

        Beat[] m_Beats;
        float m_Started, m_Scale;
        bool m_OnPad;
        Gamepad m_Shaking;

        /// <summary>The player's own setting, 0 (off) to 1, kept on this PC.</summary>
        public static float Strength
        {
            get => s_Strength ??= Mathf.Clamp01(PlayerPrefs.GetFloat(k_Key, 1));
            set
            {
                s_Strength = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(k_Key, s_Strength.Value);
            }
        }

        static readonly Beat[] s_Tackle =
            { new(0, .13f, .7f, .55f), new(FirstPersonController.SlamDelay, .34f, 1, .6f) };
        static readonly Beat[] s_Shove =
            { new(0, .1f, .35f, .3f), new(FirstPersonController.SlamDelay, .22f, .6f, .3f) };
        static readonly Beat[] s_Shrug = { new(0, .2f, .55f, .4f) };
        static readonly Beat[] s_Landing = { new(0, .12f, .4f, .1f) };
        static readonly Beat[] s_Bite = { new(0, .06f, .06f, .32f), new(.18f, .06f, .04f, .24f) };
        static readonly Beat[] s_Gulp = { new(.03f, .09f, .16f, .04f), new(.22f, .08f, .12f, .03f) };

        public static Beat[] Beats(RumbleKind kind) => kind switch
        {
            RumbleKind.Tackle => s_Tackle,
            RumbleKind.Shove => s_Shove,
            RumbleKind.Shrug => s_Shrug,
            RumbleKind.Landing => s_Landing,
            RumbleKind.Bite => s_Bite,
            _ => s_Gulp
        };

        /// <summary>Both motors at this moment. Each beat hits at full strength and fades out.</summary>
        public static Vector2 Motors(Beat[] beats, float time)
        {
            var motors = Vector2.zero;
            foreach (var beat in beats)
            {
                float t = (time - beat.At) / beat.Length;
                if (t < 0 || t >= 1) continue;
                motors = Vector2.Max(motors, new Vector2(beat.Low, beat.High) * (1 - t * t));
            }
            return motors;
        }

        public static float LengthOf(Beat[] beats) => beats[^1].End;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (s_Instance) return;
            var holder = new GameObject("Rumble") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(holder);
            s_Instance = holder.AddComponent<Rumble>();
        }

        public static void Play(RumbleKind kind, float scale = 1)
        {
            if (s_Instance) s_Instance.Begin(Beats(kind), scale);
        }

        /// <summary>Lets go at once. Needed before a scene load: that holds up Update, and the motors would run on.</summary>
        public static void Stop()
        {
            if (s_Instance) s_Instance.Release();
        }

        void Begin(Beat[] beats, float scale)
        {
            if (!m_OnPad || Strength <= 0 || !Application.isFocused) return;
            // A bite never cuts a tackle short.
            float now = Time.unscaledTime - m_Started;
            if (m_Beats != null && now < LengthOf(m_Beats) && beats[0].Low * scale < m_Beats[0].Low * m_Scale) return;
            m_Beats = beats;
            m_Scale = Mathf.Clamp01(scale);
            m_Started = Time.unscaledTime;
        }

        void Update()
        {
            var pad = Gamepad.current;
            m_OnPad = pad != null && (Touched(pad) || m_OnPad && !KeysTouched());
            if (m_Beats == null) return;
            float time = Time.unscaledTime - m_Started;
            if (!m_OnPad || time >= LengthOf(m_Beats))
            {
                Release();
                return;
            }
            if (m_Shaking != null && m_Shaking != pad) Still();
            var motors = Motors(m_Beats, time) * (m_Scale * Strength);
            m_Shaking = pad;
            pad.SetMotorSpeeds(motors.x, motors.y);
        }

        // Sticks drift and PlayStation pads report all the time, so only a real press or push counts.
        static bool Touched(Gamepad pad)
        {
            if (pad.leftStick.ReadValue().sqrMagnitude > .09f || pad.rightStick.ReadValue().sqrMagnitude > .09f
                || pad.leftTrigger.ReadValue() > .3f || pad.rightTrigger.ReadValue() > .3f || pad.dpad.ReadValue() != Vector2.zero)
                return true;
            return pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed
                || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed || pad.leftStickButton.isPressed
                || pad.rightStickButton.isPressed || pad.startButton.isPressed || pad.selectButton.isPressed;
        }

        static bool KeysTouched() => Keyboard.current?.anyKey.isPressed == true || Mouse.current != null &&
            (Mouse.current.leftButton.isPressed || Mouse.current.delta.ReadValue().sqrMagnitude > 9);

        void Release()
        {
            m_Beats = null;
            Still();
        }

        void Still()
        {
            if (m_Shaking != null && m_Shaking.added) m_Shaking.ResetHaptics();
            m_Shaking = null;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) Release();
        }

        void OnDisable() => Release();
    }
}
