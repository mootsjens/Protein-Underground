using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        TacklePhase m_TacklePhase;
        float m_TackleTime;

        internal void TacklePose(TacklePhase phase, float elapsed)
        {
            m_TacklePhase = phase;
            m_TackleTime = elapsed;
        }

        // Applied over locomotion so a running officer plants, reaches and then recovers his footing.
        void ApplyTackle()
        {
            var phase = m_TacklePhase;
            m_TacklePhase = TacklePhase.None;
            float time = m_TackleTime;
            bool winding = phase == TacklePhase.Windup;
            bool diving = phase == TacklePhase.Lunge;
            bool recoil = phase == TacklePhase.Rebuffed;
            bool caught = phase == TacklePhase.Landed;
            float weight = winding ? Mathf.SmoothStep(0, 1, time / .24f) : diving ? 1 :
                1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.24f, caught ? .65f : TackleRules.Recovery, time));
            float reach = winding ? 0 : diving ? Mathf.SmoothStep(0, 1, time / .14f) : 1;
            float stumble = winding || diving || caught ? 0 : Mathf.SmoothStep(0, 1, time / .23f);
            float pitch = Mathf.Lerp(24, 55, reach) - (recoil ? 84 : 14) * stumble;
            float roll = stumble * (recoil ? -9 : 13) * Mathf.Sin(time * 9);
            var pivot = Vector3.up * .89f;
            var tilt = Quaternion.Euler(pitch, -12 + 16 * reach, roll);
            m_UpperBody.localRotation = Quaternion.Slerp(m_UpperBody.localRotation, tilt, weight);
            m_UpperBody.localPosition = pivot - m_UpperBody.localRotation * pivot;
            m_Head.localRotation = Quaternion.Slerp(m_Head.localRotation, Quaternion.Euler(-pitch * .72f,0,0), weight);
            float drop = Mathf.Lerp(.16f, .225f, reach) - .115f * stumble;
            m_Rig.localPosition = Vector3.Lerp(m_Rig.localPosition, Vector3.down * drop, weight);

            for (int i = 0; i < 2; i++)
            {
                int side = 2*i-1;
                float spread = Mathf.Lerp(24, 10, reach) + stumble * 53;
                var arm = Quaternion.Euler(Mathf.Lerp(16, -124, reach) + 108 * stumble, 0, side * spread);
                m_Arms[i].localRotation = Quaternion.Slerp(m_Arms[i].localRotation, arm, weight);
                m_Elbows[i].localRotation = Quaternion.Slerp(m_Elbows[i].localRotation,
                    Quaternion.Euler(-72 + 53 * reach - 30 * stumble, 0, 0), weight);

                // Solve the knees from a low, split stance. The trailing foot catches up on a miss.
                float step = stumble * Mathf.Sin(time * 10) * Mathf.Clamp01(1 - time);
                float back = side * (.2f + .1f * reach - .16f * stumble + .17f * step);
                float lift = Mathf.Max(0, side * step) * .14f;
                float down = Segment * 2 - drop - lift;
                float bend = Mathf.Acos(Mathf.Clamp01(Mathf.Sqrt(back * back + down * down) / (2 * Segment))) * Mathf.Rad2Deg;
                float thigh = Mathf.Atan2(back, down) * Mathf.Rad2Deg - bend;
                m_Legs[i].localRotation = Quaternion.Slerp(m_Legs[i].localRotation, Quaternion.Euler(thigh,0,side*6), weight);
                m_Knees[i].localRotation = Quaternion.Slerp(m_Knees[i].localRotation, Quaternion.Euler(bend*2,0,0), weight);
                m_Ankles[i].localRotation = Quaternion.Slerp(m_Ankles[i].localRotation, Quaternion.Euler(-thigh-bend*2,0,0), weight);
            }
        }
    }
}
