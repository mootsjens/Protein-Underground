using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        // Which way the legs step compared to the body: 1 forward, -1 backward, and turned sideways when strafing.
        float m_Ahead = 1, m_LegTurn;
        bool m_Backing;
        // Long dresses make for short steps, or the knees come through the cloth.
        float m_StepReach = 1;

        Gait GaitNow => new Gait(m_Speed / Mathf.Max(.01f, transform.lossyScale.y), m_StepReach);

        // Players can walk backward and sideways while they look ahead.
        void AdvancePlayer(Vector3 delta, float distance, float dt)
        {
            float scale = Mathf.Max(.01f, transform.lossyScale.y);
            float turn = 0;
            if (distance > .001f)
            {
                var way = transform.InverseTransformDirection(delta) / distance;
                if (way.z < -.25f) m_Backing = true;
                else if (way.z > -.1f) m_Backing = false;
                if (m_Backing) way = -way;
                turn = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -70, 70);
                m_Ahead = Mathf.MoveTowards(m_Ahead, (m_Backing ? -1 : 1) * Mathf.Max(0, way.z), dt * 6);
                m_Stride = GaitNow.Advance(m_Stride, (m_Backing ? -distance : distance) / scale);
            }
            m_LegTurn = Mathf.MoveTowards(m_LegTurn, turn * m_Swing, dt * 420);
        }

        // Positive shoulder angles point behind the body. Each arm goes forward with the opposite leg.
        Quaternion SwingArm(int side, in Gait gait, float breath, out float bend)
        {
            float run = gait.Run;
            float speed = m_Speed / Mathf.Max(.01f, transform.lossyScale.y);
            float forward = side * Mathf.Sin(m_Stride);
            // The forearm is heavier than it looks and arrives a moment later.
            float late = side * Mathf.Sin(m_Stride - .4f);
            float stroll = Mathf.Lerp(8, 21, Mathf.InverseLerp(.4f, 2, speed));
            float shoulder = Mathf.Lerp(3, 19, run) - forward * Mathf.Lerp(stroll, 27 + 11 * gait.Sprint, run);
            // Loose and nearly straight on a walk, close to a right angle on a run.
            bend = Mathf.Lerp(9, Mathf.Lerp(18 + 9 * late, 76 + 12 * gait.Sprint + 13 * late, run), m_Swing);
            // Hands swing a little towards the middle, without crossing it.
            float inward = Mathf.Lerp(6, Mathf.Lerp(12, 24 + 8 * forward, run), m_Swing);
            float spread = Mathf.Lerp(6.5f + side * .6f, Mathf.Lerp(8, 12, run), m_Swing) + 3 * m_Physique * m_Swing + .35f * breath;
            return Quaternion.Euler(Mathf.Lerp(side, shoulder, m_Swing) - .45f * breath, 0, side * spread)
                * Quaternion.AngleAxis(-side * inward, Vector3.up);
        }
    }
}
