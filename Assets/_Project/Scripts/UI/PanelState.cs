using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The one gameplay panel that is open (shop, storage, phone). While one is open, player input
    /// is blocked and the cursor is free. Escape closes the panel before it can open the pause menu.
    /// </summary>
    public static class PanelState
    {
        static object s_Owner;
        static int s_ClosedFrame = -1;

        public static bool IsOpen => s_Owner != null;

        public static bool IsOpenBy(object owner) => s_Owner != null && s_Owner == owner;

        /// <summary>True while a panel is open, or on the frame one was closed (so the same Escape press doesn't pause).</summary>
        public static bool BlocksPause => IsOpen || s_ClosedFrame == Time.frameCount || Base.FurnitureMover.BlocksPause
                                          || PhoneController.CameraBlocksPause;

        /// <summary>True while the pause menu is up. Nothing opens over it: closing that would give the controls back under the menu.</summary>
        public static bool Paused { get; set; }

        public static bool TryOpen(object owner)
        {
            if (Paused || (s_Owner != null && s_Owner != owner))
                return false;
            s_Owner = owner;
            FirstPersonController.InputBlocked = true;
            FirstPersonController.SetCursorLocked(false);
            return true;
        }

        public static void Close(object owner)
        {
            if (s_Owner == null || s_Owner != owner)
                return;
            s_Owner = null;
            s_ClosedFrame = Time.frameCount;
            FirstPersonController.InputBlocked = Paused;
            if (FirstPersonController.Local != null && !Paused)
                FirstPersonController.SetCursorLocked(true);
        }

        /// <summary>The scene is being loaded again, so whatever panel was open goes with it.</summary>
        public static void Forget()
        {
            s_Owner = null;
            Paused = false;
            FirstPersonController.InputBlocked = false;
        }
    }
}
