using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// A world label (a name, a place, a price). Since 0.1.14 nothing floats: the text is never drawn in the world. Instead the
    /// local player's crosshair prompt shows it when they look at the thing it belongs to from close enough to interact
    /// (<see cref="Interaction.PlayerInteractor"/>). Scripts may still change the TextMesh's text (a customer's name).
    /// </summary>
    public class NameTag : MonoBehaviour
    {
        static readonly List<NameTag> s_All = new List<NameTag>();

        TextMesh m_Text;
        Renderer m_Renderer;

        /// <summary>The label's text on one line, or empty.</summary>
        public string Text => m_Text != null && !string.IsNullOrWhiteSpace(m_Text.text) ? m_Text.text.Trim().Replace("\n", "  ·  ") : string.Empty;

        void Awake()
        {
            m_Text = GetComponent<TextMesh>();
            m_Renderer = GetComponent<Renderer>();
            Hide();
        }

        void OnEnable() => s_All.Add(this);

        void OnDisable() => s_All.Remove(this);

        void LateUpdate() => Hide();

        void Hide()
        {
            if (m_Renderer != null && m_Renderer.enabled)
                m_Renderer.enabled = false;
        }

        /// <summary>
        /// The label for what the player is looking at: one under <paramref name="root"/> (a person carries their own name) or
        /// else the nearest one standing over <paramref name="point"/> (a sign above a crate, a spot's name over the pavement).
        /// </summary>
        public static string Find(Vector3 point, Transform root, Transform ignore, float radius = 1.6f, float height = 3.2f)
        {
            NameTag best = null;
            var bestDistance = float.MaxValue;
            foreach (var tag in s_All)
            {
                if (tag == null || string.IsNullOrEmpty(tag.Text) || (ignore != null && tag.transform.IsChildOf(ignore)))
                    continue;
                if (root != null && tag.transform.IsChildOf(root))
                    return tag.Text;
                var offset = tag.transform.position - point;
                var flat = new Vector2(offset.x, offset.z).magnitude;
                if (flat > radius || offset.y < -0.6f || offset.y > height || flat >= bestDistance)
                    continue;
                best = tag;
                bestDistance = flat;
            }
            return best != null ? best.Text : string.Empty;
        }
    }
}
