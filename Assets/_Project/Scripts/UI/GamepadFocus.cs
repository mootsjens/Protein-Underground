using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Gamepad players have no mouse pointer, so whenever a panel is up (the cursor is free) and a gamepad is
    /// connected, this keeps keyboard/gamepad focus on a visible button: the d-pad or left stick moves between
    /// buttons and A presses. It covers every panel (phone, shop, storage, summary, broadcast, menus) without
    /// each controller managing focus. The panel drawn on top wins; buttons with a preferred class (ACCEPT on
    /// the phone) are picked first.
    /// </summary>
    public class GamepadFocus : MonoBehaviour
    {
        static readonly string[] k_Preferred = { "order-button--accept", "game-button--host" };

        readonly List<UIDocument> m_Documents = new List<UIDocument>();
        readonly List<VisualElement> m_Candidates = new List<VisualElement>();
        float m_NextCheck;

        void Update()
        {
            if (Time.unscaledTime < m_NextCheck)
                return;
            m_NextCheck = Time.unscaledTime + 0.15f;
            if (Gamepad.current == null || UnityEngine.Cursor.lockState == CursorLockMode.Locked)
                return;

            m_Documents.Clear();
            m_Documents.AddRange(FindObjectsByType<UIDocument>());
            m_Documents.Sort((a, b) => b.sortingOrder.CompareTo(a.sortingOrder));
            foreach (var doc in m_Documents)
            {
                var root = doc.rootVisualElement;
                if (root?.panel == null)
                    continue;
                if (IsUsable(root.panel.focusController.focusedElement as VisualElement))
                    return; // something on screen already has focus
                var target = FirstFocusable(root);
                if (target != null)
                {
                    target.Focus();
                    return;
                }
            }
        }

        VisualElement FirstFocusable(VisualElement root)
        {
            m_Candidates.Clear();
            root.Query<VisualElement>().Where(e => (e is Button || e is Slider) && IsUsable(e)).ToList(m_Candidates);
            if (m_Candidates.Count == 0)
                return null;
            foreach (var cls in k_Preferred)
                foreach (var e in m_Candidates)
                    if (e.ClassListContains(cls))
                        return e;
            return m_Candidates[0];
        }

        /// <summary>On screen, shown, enabled and focusable (hidden panels have no size).</summary>
        static bool IsUsable(VisualElement e)
        {
            if (e == null || !e.focusable || !e.enabledInHierarchy || !e.visible)
                return false;
            var bounds = e.worldBound;
            if (bounds.width < 1f || bounds.height < 1f || float.IsNaN(bounds.width))
                return false;
            for (var p = e; p != null; p = p.parent)
                if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.opacity < 0.01f)
                    return false;
            return true;
        }
    }
}
