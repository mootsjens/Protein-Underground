using UnityEngine;

namespace ProteinUnderground.Player
{
    public partial class FirstPersonController
    {
        const float SlideTime = .42f;
        internal const float FallDuration = 1.85f;
        bool m_Tackled;
        float m_FallEnd, m_SlideFraction;
        Vector3 m_Shove;

        public bool KnockedDown => Time.time < m_FallEnd;

        // Pick a clear landing on the nearer side, or use the opposite side beside a wall.
        internal Vector3 ClearSide(Vector3 preferred)
        {
            float Room(Vector3 direction)
            {
                var feet = transform.position;
                float radius = m_Controller.radius;
                float distance = 1.55f;
                if (Physics.CapsuleCast(feet + Vector3.up * (radius + .1f),
                    feet + Vector3.up * (m_Controller.height - radius), radius,
                    direction, out var hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    distance = Mathf.Max(0, hit.distance - .08f);
                if (!Physics.Raycast(feet + direction * distance + Vector3.up * .45f, Vector3.down,
                    out var ground, .95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    ground.normal.y < .7f) return 0;
                return distance;
            }
            float near = Room(preferred);
            if (near >= 1.1f) return preferred * near;
            float far = Room(-preferred);
            return preferred * (near >= far ? near : -far);
        }

        internal void FallSideways(Vector3 motion, bool tackled = false)
        {
            m_Tackled = tackled;
            m_Shove = motion;
            m_SlideFraction = 0;
            m_FallEnd = Time.time + FallDuration;
            if (m_Identity && m_Identity.Model) m_Identity.Model.BeginFall(motion.normalized, m_FallEnd, tackled);
            FeelBlow(tackled);
        }

        void EndFall()
        {
            if (m_FallEnd <= 0) return;
            m_FallEnd = m_SlamAt = 0;
            if (m_Identity && m_Identity.Model) m_Identity.Model.CancelFall();
        }

        internal static float FallWeight(float remaining) =>
            Mathf.SmoothStep(0, 1, (FallDuration - remaining) / .43f) * Mathf.SmoothStep(0, 1, remaining / .75f);

        void UpdateFall()
        {
            float remaining = m_FallEnd - Time.time;
            float t = Mathf.Clamp01((FallDuration - remaining + Time.deltaTime) / SlideTime);
            float fraction = 1 - (1 - t) * (1 - t);
            if (fraction > m_SlideFraction) m_Controller.Move(m_Shove * (fraction - m_SlideFraction));
            m_SlideFraction = fraction;
            if (!m_CameraRoot) return;
            float weight = FallWeight(remaining);
            float side = Vector3.Dot(transform.right, m_Shove.normalized);
            // The eyes end up where the head lies, not over the hips. Never inside a wall.
            var way = m_Shove.normalized;
            float back = Physics.Raycast(transform.position + Vector3.up * .32f, way, out var wall, .85f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, wall.distance - .25f) : .6f;
            m_CameraRoot.localPosition = Vector3.up * Mathf.Lerp(m_CurrentHeight - m_EyeBelowTop, .32f, weight)
                + transform.InverseTransformDirection(way) * (back * weight);
            m_CameraRoot.localRotation = Quaternion.Euler(Mathf.Lerp(m_Pitch, -8, weight), 0, -side * 43 * weight);
        }
    }
}
