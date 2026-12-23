using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        // Which way the legs step compared to the body: 1 forward, -1 backward, and turned sideways when strafing.
        float m_Ahead = 1, m_LegTurn;
        // Knees and toes turn this far towards a sideways step. The feet still travel the whole way round.
        const float MaxLegTurn = 75;
        bool m_Backing;
        // Long dresses make for short steps, or the knees come through the cloth.
        float m_StepReach = 1;

        // Steps are measured along the ground. Crouching players are only squashed in height.
        float StrideScale => Mathf.Max(.01f, transform.lossyScale.z);
        Gait GaitNow => new Gait(m_Speed / StrideScale, m_StepReach);

        // Legs come to rest a little slower than they set off. The stride keeps its shape until then, or arms and feet snap back.
        void FollowPace(float speed, float swing, float rise, float dt)
        {
            if (speed > .05f || m_Swing == 0) m_Speed = Mathf.Lerp(m_Speed, speed, 1 - Mathf.Exp(-18 * dt));
            m_Swing = Mathf.MoveTowards(m_Swing, swing, dt * (swing < m_Swing ? 4 : rise));
        }

        // Navigation and the character controller both hover a few centimetres above the pavement. Stand on it instead.
        float m_Sink;

        float Sink(float dt)
        {
            if (!Application.isPlaying || m_Seated || !(m_Npc || Wearer)) return 0;
            var origin = transform.position;
            float scale = Mathf.Max(.01f, transform.lossyScale.y);
            if (Physics.Raycast(origin + Vector3.up * .32f, Vector3.down, out var hit, .46f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.point.y - origin.y < .08f)
                m_Sink = Mathf.MoveTowards(m_Sink, (origin.y - hit.point.y) / scale, dt * .6f);
            return m_Sink;
        }

        // Players can walk backward and sideways while they look ahead.
        void AdvancePlayer(Vector3 delta, float distance, float dt)
        {
            float turn = 0;
            if (distance > .001f)
            {
                var way = transform.InverseTransformDirection(delta) / distance;
                if (way.z < -.25f) m_Backing = true;
                else if (way.z > -.1f) m_Backing = false;
                if (m_Backing) way = -way;
                turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                m_Ahead = Mathf.MoveTowards(m_Ahead, (m_Backing ? -1 : 1) * Mathf.Max(0, way.z), dt * 6);
                m_Stride = GaitNow.Advance(m_Stride, (m_Backing ? -distance : distance) / StrideScale);
            }
            m_LegTurn = Mathf.MoveTowards(m_LegTurn, turn * m_Swing, dt * 480);
        }

        // Positive shoulder angles point behind the body. Each arm goes forward with the opposite leg.
        Quaternion SwingArm(int side, in Gait gait, float breath, out float bend)
        {
            float run = gait.Run;
            float speed = m_Speed / StrideScale;
            float forward = side * Mathf.Sin(m_Stride);
            // The forearm is heavier than it looks and arrives a moment later.
            float late = side * Mathf.Sin(m_Stride - .4f);
            float stroll = Mathf.Lerp(8, 21, Mathf.InverseLerp(.4f, 2, speed));
            float shoulder = Mathf.Lerp(3, 19, run) - forward * Mathf.Lerp(stroll, 27 + 11 * gait.Sprint, run);
            // Loose and nearly straight on a walk, close to a right angle on a run.
            bend = Mathf.Lerp(9, Mathf.Lerp(18 + 9 * late, 76 + 12 * gait.Sprint + 13 * late, run), m_Swing);
            // Hands swing towards the middle in front and pass the hips on the outside.
            float inward = Mathf.Lerp(6, Mathf.Lerp(12, 16 + 15 * forward, run), m_Swing);
            float spread = Mathf.Lerp(6.5f + side * .6f, Mathf.Lerp(8, 12, run), m_Swing) + 3 * m_Physique * m_Swing + .35f * breath;
            return Quaternion.Euler(Mathf.Lerp(side, shoulder, m_Swing) - .45f * breath, 0, side * spread)
                * Quaternion.AngleAxis(-side * inward, Vector3.up);
        }
    }
}
