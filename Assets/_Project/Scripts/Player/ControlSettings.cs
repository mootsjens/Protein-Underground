using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Player
{
    /// <summary>How the player steers, besides the mouse speed and the keys. Kept in PlayerPrefs on this PC.</summary>
    public static class ControlSettings
    {
        const string k_Stick = "ProteinUnderground.StickSpeed", k_Invert = "ProteinUnderground.InvertLook";
        const string k_Sprint = "ProteinUnderground.ToggleSprint", k_Crouch = "ProteinUnderground.ToggleCrouch";
        public const float MinStick = .3f, MaxStick = 3;

        static float? s_Stick;
        static bool? s_Invert, s_Sprint, s_Crouch;

        /// <summary>Times the normal speed of the right stick.</summary>
        public static float StickSpeed
        {
            get => s_Stick ??= Mathf.Clamp(PlayerPrefs.GetFloat(k_Stick, 1), MinStick, MaxStick);
            set => PlayerPrefs.SetFloat(k_Stick, (s_Stick = Mathf.Clamp(value, MinStick, MaxStick)).Value);
        }

        /// <summary>Pushing up looks down, for the mouse and the stick.</summary>
        public static bool InvertLook { get => Read(ref s_Invert, k_Invert); set => Keep(ref s_Invert, k_Invert, value); }
        /// <summary>One press starts sprinting, until you stop walking or press again.</summary>
        public static bool ToggleSprint { get => Read(ref s_Sprint, k_Sprint); set => Keep(ref s_Sprint, k_Sprint, value); }
        /// <summary>One press crouches, the next one stands up. So does a jump.</summary>
        public static bool ToggleCrouch { get => Read(ref s_Crouch, k_Crouch); set => Keep(ref s_Crouch, k_Crouch, value); }

        static bool Read(ref bool? kept, string key) => kept ??= PlayerPrefs.GetInt(key, 0) != 0;

        static void Keep(ref bool? kept, string key, bool value)
        {
            kept = value;
            PlayerPrefs.SetInt(key, value ? 1 : 0);
        }
    }

    /// <summary>A button you hold down, or press once for on and once for off.</summary>
    public struct Latch
    {
        bool m_On;

        /// <summary>Pressed once and still on.</summary>
        public bool On => m_On;

        public bool Read(InputAction button, bool toggle) => Read(button.IsPressed(), button.WasPressedThisFrame(), toggle);

        public bool Read(bool held, bool pressed, bool toggle)
        {
            if (!toggle)
            {
                m_On = false;
                return held;
            }
            if (pressed)
                m_On = !m_On;
            return m_On;
        }

        public void Clear() => m_On = false;
    }
}
