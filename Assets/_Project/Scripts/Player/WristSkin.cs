using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// The skin over a wrist you see in your own hands: one smooth bend from the forearm into the palm, whichever way the
    /// hand is turned. It is redrawn only when the hand moves or the arm grows.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class WristSkin : MonoBehaviour
    {
        internal const int Sides = 24, Rows = 17;
        // Where it starts on the forearm and ends in the palm, both just under the skin.
        const float ArmY = -.45f, HandY = -.037f;
        Mesh m_Mesh;
        Transform m_Hand;
        Vector3 m_Elbow, m_At, m_Size;
        Quaternion m_Turn;
        float m_Grown, m_Drawn = float.NaN;
        int m_Side;
        readonly Vector3[] m_Points = new Vector3[Sides * Rows];

        internal static int[] Triangles()
        {
            var all = new int[(Rows - 1) * Sides * 6];
            int n = 0;
            for (int row = 1; row < Rows; row++)
                for (int i = 0; i < Sides; i++)
                {
                    int here = row * Sides + i, next = row * Sides + (i + 1) % Sides;
                    all[n++] = here - Sides; all[n++] = here; all[n++] = next;
                    all[n++] = here - Sides; all[n++] = next; all[n++] = next - Sides;
                }
            return all;
        }

        internal void Bind(Mesh mesh, Transform hand, int side)
        {
            m_Mesh = mesh;
            m_Hand = hand;
            m_Side = side;
            m_Elbow = transform.parent.localPosition;
            mesh.MarkDynamic();
        }

        internal void Grow(float t)
        {
            m_Grown = t;
            Draw();
        }

        void LateUpdate() => Draw();

        void Draw()
        {
            if (!m_Hand || !m_Mesh || (m_Drawn == m_Grown && m_At == m_Hand.localPosition && m_Turn.Equals(m_Hand.localRotation) && m_Size == m_Hand.localScale)) return;
            m_Drawn = m_Grown; m_At = m_Hand.localPosition; m_Turn = m_Hand.localRotation; m_Size = m_Hand.localScale;

            float up = Mathf.InverseLerp(-.488f, -.39f, ArmY);
            Vector3 low = new Vector3(.02f * m_Side, -.488f, .018f), high = new Vector3(.012f * m_Side, -.39f, .002f);
            var forearm = new Vector2(Mathf.Lerp(.021f, .031f, up), Mathf.Lerp(.022f, .033f, up));
            var strong = new Vector2(Mathf.Lerp(.029f, .051f, up), Mathf.Lerp(.029f, .054f, up));
            forearm = Vector2.LerpUnclamped(forearm, strong, m_Grown);
            float s = m_Size.x;
            var palm = new Vector2(.0332f, .021f) * s;
            Vector3 armEnd = Vector3.Lerp(low, high, up) - m_Elbow, handEnd = m_At + m_Turn * new Vector3(0, HandY * s, 0);
            Vector3 a = handEnd + (m_At - handEnd) * .82f, b = armEnd + (m_At - armEnd) * .82f;

            // Carry the palm's frame along the bend, then work off what is left of the turn on the way.
            Vector3 along = m_Turn * Vector3.up, x = m_Turn * Vector3.right;
            var frames = new (Vector3 at, Vector3 x, Vector3 z)[Rows];
            for (int row = 0; row < Rows; row++)
            {
                float t = row / (Rows - 1f), q = 1 - t;
                var tangent = (3 * q * q * (a - handEnd) + 6 * q * t * (b - a) + 3 * t * t * (armEnd - b)).normalized;
                x = Quaternion.FromToRotation(along, tangent) * x;
                along = tangent;
                frames[row] = (q * q * q * handEnd + 3 * q * q * t * a + 3 * q * t * t * b + t * t * t * armEnd, x, Vector3.Cross(x, along));
            }
            float turn = Vector3.SignedAngle(x, Vector3.ProjectOnPlane(Vector3.right, along), along);
            if (turn > 90) turn -= 180;
            else if (turn < -90) turn += 180;

            for (int row = 0; row < Rows; row++)
            {
                float t = row / (Rows - 1f), ease = Mathf.SmoothStep(0, 1, t);
                // Both ends dip under the skin they grow out of, so no edge shows.
                float lift = Mathf.Lerp(-.0016f, .0007f, Mathf.InverseLerp(0, .18f, Mathf.Min(t, 1 - t)));
                // The narrow part of a wrist, a little above the heel of the hand.
                var size = Vector2.Lerp(palm, forearm, ease);
                size = Vector2.Lerp(size, Vector2.LerpUnclamped(new Vector2(.0245f, .0215f), new Vector2(.031f, .029f), m_Grown), 4 * t * (1 - t) * .85f) + Vector2.one * lift;
                var spin = Quaternion.AngleAxis(turn * ease, Vector3.Cross(frames[row].z, frames[row].x));
                Vector3 across = spin * frames[row].x, deep = spin * frames[row].z;
                for (int i = 0; i < Sides; i++)
                {
                    float angle = i * 2 * Mathf.PI / Sides;
                    m_Points[row * Sides + i] = frames[row].at + across * (Mathf.Cos(angle) * size.x) + deep * (Mathf.Sin(angle) * size.y);
                }
            }
            m_Mesh.vertices = m_Points;
            m_Mesh.RecalculateNormals();
            m_Mesh.RecalculateBounds();
        }
    }
}
