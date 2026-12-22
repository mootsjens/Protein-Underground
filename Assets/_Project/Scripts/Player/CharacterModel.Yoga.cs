using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        /// <summary>The Mandatory Mindfulness pose (see <see cref="Law.HideRules"/>), or -1. The last one is also how an officer
        /// bends down to pick up evidence.</summary>
        internal int YogaPose { get; set; } = -1;
        internal const int BendDown = 3;

        // Upper body, head, then arm, elbow, leg, knee and ankle for each side.
        readonly Quaternion[] m_YogaJoints = new Quaternion[12];
        float m_YogaWeight, m_YogaDrop;

        void ApplyYoga(float dt)
        {
            var active = YogaPose >= 0;
            if (!active && m_YogaWeight <= 0f)
                return;
            if (m_YogaWeight <= 0f)
            {
                for (var i = 0; i < m_YogaJoints.Length; i++)
                    m_YogaJoints[i] = Quaternion.identity;
                m_YogaDrop = 0f;
            }
            m_YogaWeight = Mathf.MoveTowards(m_YogaWeight, active ? 1f : 0f, dt * 2.6f);
            var ease = 1f - Mathf.Exp(-5f * dt);
            var pose = YogaPose;
            var sway = Mathf.Sin((Time.time + m_IdleOffset) * 1.3f);

            void Aim(int joint, Quaternion goal)
            {
                if (active)
                    m_YogaJoints[joint] = Quaternion.Slerp(m_YogaJoints[joint], goal, ease);
            }

            var bow = pose == BendDown ? 78f : 0f;
            Aim(0, Quaternion.Euler(bow, 0f, pose == 1 ? 2f * sway : 0f));
            Aim(1, Quaternion.Euler(pose == 0 ? -14f : pose == BendDown ? 12f : 0f, pose == 2 ? 62f : 0f, 0f));
            for (var i = 0; i < 2; i++)
            {
                float side = i * 2 - 1;
                var raise = pose switch { 0 => 158f, 1 => 168f, 2 => 90f, _ => 7f };
                var arm = Quaternion.AngleAxis(side * (raise + sway), Vector3.forward);
                // Hang straight down from a bent back.
                Aim(2 + i, pose == BendDown ? Quaternion.Euler(-bow + 5f * sway, 0f, side * 7f) : arm);
                Aim(4 + i, Quaternion.Euler(pose == 0 ? -10f : 0f, 0f, 0f));
                var leg = Quaternion.identity;
                var knee = Quaternion.identity;
                var ankle = Quaternion.identity;
                if (pose == 1 && i == 1)
                {
                    // One foot against the other thigh, knee out to the side.
                    leg = Quaternion.AngleAxis(52f, Vector3.forward) * Quaternion.AngleAxis(80f, Vector3.up);
                    knee = Quaternion.Euler(112f, 0f, 0f);
                    ankle = Quaternion.Euler(25f, 0f, 0f);
                }
                else if (pose == 2)
                {
                    leg = Quaternion.AngleAxis(side * 28f, Vector3.forward);
                    ankle = Quaternion.Inverse(leg);
                }
                Aim(6 + i, leg);
                Aim(8 + i, knee);
                Aim(10 + i, ankle);
            }
            if (active)
                m_YogaDrop = Mathf.Lerp(m_YogaDrop, pose == 2 ? 2f * Segment * (1f - Mathf.Cos(28f * Mathf.Deg2Rad)) : 0f, ease);

            var weight = Mathf.SmoothStep(0f, 1f, m_YogaWeight);
            void Set(Transform joint, int index) => joint.localRotation = Quaternion.Slerp(joint.localRotation, m_YogaJoints[index], weight);
            Set(m_UpperBody, 0);
            var waist = Vector3.up * .89f;
            m_UpperBody.localPosition = waist - m_UpperBody.localRotation * waist;
            Set(m_Head, 1);
            for (var i = 0; i < 2; i++)
            {
                Set(m_Arms[i], 2 + i);
                Set(m_Elbows[i], 4 + i);
                Set(m_Legs[i], 6 + i);
                Set(m_Knees[i], 8 + i);
                Set(m_Ankles[i], 10 + i);
            }
            var rig = m_Rig.localPosition;
            rig.y = Mathf.Lerp(rig.y, -m_YogaDrop, weight);
            m_Rig.localPosition = rig;
        }
    }
}
