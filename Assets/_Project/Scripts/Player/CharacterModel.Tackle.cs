using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        // Settle: from the air to the road with somebody in his arms, or back onto his feet.
        const float DiveFade = .16f, Settle = .3f, FlippedOver = .5f;

        // Angles are in degrees. Hips is the height of the hips above the road, until Rest puts the body on it.
        struct Dive
        {
            public float Weight, Pitch, Roll, Hips, Rest, Arms, Spread, Elbows, Head, Arch, Toes;
            public float LeftThigh, LeftKnee, RightThigh, RightKnee;

            public static Dive Mix(in Dive a, in Dive b, float t) => new()
            {
                Weight = Mathf.Lerp(a.Weight, b.Weight, t), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t),
                Roll = Mathf.Lerp(a.Roll, b.Roll, t), Hips = Mathf.Lerp(a.Hips, b.Hips, t),
                Rest = Mathf.Lerp(a.Rest, b.Rest, t), Arms = Mathf.Lerp(a.Arms, b.Arms, t),
                Spread = Mathf.Lerp(a.Spread, b.Spread, t), Elbows = Mathf.Lerp(a.Elbows, b.Elbows, t),
                Head = Mathf.Lerp(a.Head, b.Head, t), Arch = Mathf.Lerp(a.Arch, b.Arch, t),
                Toes = Mathf.Lerp(a.Toes, b.Toes, t),
                LeftThigh = Mathf.Lerp(a.LeftThigh, b.LeftThigh, t), LeftKnee = Mathf.Lerp(a.LeftKnee, b.LeftKnee, t),
                RightThigh = Mathf.Lerp(a.RightThigh, b.RightThigh, t), RightKnee = Mathf.Lerp(a.RightKnee, b.RightKnee, t),
            };
        }

        TacklePhase m_TacklePhase, m_DivePhase;
        float m_TackleTime, m_DiveEnded;
        Dive m_Dive, m_DiveFrom;

        internal void TacklePose(TacklePhase phase, float elapsed)
        {
            m_TacklePhase = phase;
            m_TackleTime = elapsed;
        }

        static float Rise(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        // Off one foot at a run, flat out through the air with both arms after them.
        static Dive Leaping(float t)
        {
            float push = Rise(0, .16f, t), flat = Rise(.02f, .3f, t), fall = t / TackleRules.Leap;
            return new Dive
            {
                Weight = Rise(0, .08f, t),
                Pitch = Mathf.Lerp(12, 80, flat),
                Hips = .847f + .27f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .46f)) - .3f * fall * fall,
                Arms = Mathf.Lerp(-20, -162, push), Spread = 14, Elbows = Mathf.Lerp(-70, -14, push),
                Head = -.62f * Mathf.Lerp(12, 80, flat), Arch = -9 * flat, Toes = 45 * push,
                LeftThigh = Mathf.Lerp(-58, 10, flat), LeftKnee = Mathf.Lerp(75, 16, flat),
                RightThigh = Mathf.Lerp(32, -4, flat), RightKnee = Mathf.Lerp(8, 34, flat),
            };
        }

        // Flat on his stomach, then up over one knee.
        static Dive Floored(float t, float drop, float lie, float end)
        {
            float land = Rise(0, drop, t), up = Mathf.Clamp01((t - lie) / (end - lie));
            float stand = Rise(.12f, .92f, up), kneel = Mathf.Sin(Mathf.PI * Rise(0, 1, up));
            float kick = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .42f));
            return new Dive
            {
                Weight = 1 - Rise(.72f, 1, up),
                Pitch = 87 * (1 - stand), Hips = .847f, Rest = land,
                Arms = Mathf.Lerp(-158, 0, stand) + 62 * kneel, Spread = 24 - 14 * stand, Elbows = -20 - 38 * kneel,
                Head = -34 * (1 - stand) + 20 * kick,
                Roll = 5 * kneel * Mathf.Sin(t * 13), Toes = 45 * (1 - stand),
                LeftThigh = 5 * (1 - stand) - 88 * kneel, LeftKnee = 14 * (1 - stand) + 42 * kick + 100 * kneel,
                RightThigh = -3 * (1 - stand) - 30 * kneel, RightKnee = 10 * (1 - stand) + 26 * kick + 82 * kneel,
            };
        }

        // Like jumping into a wall: straight back up and reeling.
        static Dive BouncedOff(float t)
        {
            float reel = Rise(0, .3f, t) * (1 - Rise(.5f, 1.25f, t)), step = Mathf.Sin(t * 10) * reel;
            return new Dive
            {
                Weight = 1 - Rise(1.05f, TackleRules.Recovery, t),
                Pitch = -15 * reel, Roll = 8 * Mathf.Sin(t * 8) * reel, Hips = .8f, Rest = Rise(0, Settle, t),
                Arms = -48 * reel + 26 * Mathf.Sin(t * 13) * reel, Spread = 10 + 56 * reel, Elbows = -34 * reel - 8,
                Head = 12 * reel, LeftThigh = 24 * step, RightThigh = -24 * step,
                LeftKnee = 14 * reel + 22 * Mathf.Max(0, -step), RightKnee = 14 * reel + 22 * Mathf.Max(0, step),
            };
        }

        // On top of the running pose, so he leaps without breaking stride.
        void ApplyTackle()
        {
            var phase = m_TacklePhase;
            m_TacklePhase = TacklePhase.None;
            if (phase != TacklePhase.None)
            {
                if (phase != m_DivePhase)
                {
                    if (m_DivePhase == TacklePhase.None) { m_Dive = default; FindParts(); }
                    m_DiveFrom = m_Dive;
                    m_DivePhase = phase;
                    if (phase is TacklePhase.Stumble or TacklePhase.Landed)
                        Audio.GameAudio.Instance?.Motion(Audio.MotionSound.Landing, .75f, .8f, transform.position);
                }
                float time = m_TackleTime;
                var pose = phase switch
                {
                    TacklePhase.Lunge => Leaping(time),
                    TacklePhase.Stumble => Floored(time, .13f, .72f, TackleRules.Recovery),
                    TacklePhase.Landed => Floored(time, Settle, .42f, TackleRules.LandedSeconds),
                    _ => BouncedOff(time)
                };
                // A leap can end at any point in the air. Carry on from there.
                m_Dive = phase == TacklePhase.Lunge ? pose : Dive.Mix(m_DiveFrom, pose,
                    Rise(0, phase == TacklePhase.Stumble ? .13f : Settle, time));
                m_DiveEnded = Time.time;
            }
            float weight = m_Dive.Weight * (1 - Mathf.Clamp01((Time.time - m_DiveEnded) / (m_OfficerDown ? FlippedOver : DiveFade)));
            if (weight <= 0)
            {
                m_Rig.localRotation = Quaternion.identity;
                if (phase == TacklePhase.None) m_DivePhase = TacklePhase.None;
                return;
            }

            var hips = Vector3.up * .847f;
            var tilt = Quaternion.Euler(m_Dive.Pitch, 0, m_Dive.Roll);
            m_Rig.localRotation = Quaternion.Slerp(Quaternion.identity, tilt, weight);
            m_Rig.localPosition = Vector3.Lerp(m_Rig.localPosition,
                Vector3.up * (m_Dive.Hips - m_Sink) - m_Rig.localRotation * hips, weight);
            var arch = Quaternion.Euler(m_Dive.Arch, 0, 0);
            m_UpperBody.localRotation = Quaternion.Slerp(m_UpperBody.localRotation, arch, weight);
            m_UpperBody.localPosition = Vector3.up * .89f - m_UpperBody.localRotation * (Vector3.up * .89f);
            m_Head.localRotation = Quaternion.Slerp(m_Head.localRotation, Quaternion.Euler(m_Dive.Head, 0, 0), weight);
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                m_Arms[i].localRotation = Quaternion.Slerp(m_Arms[i].localRotation,
                    Quaternion.Euler(m_Dive.Arms, 0, side * m_Dive.Spread), weight);
                m_Elbows[i].localRotation = Quaternion.Slerp(m_Elbows[i].localRotation, Quaternion.Euler(m_Dive.Elbows, 0, 0), weight);
                float thigh = i == 0 ? m_Dive.LeftThigh : m_Dive.RightThigh, knee = i == 0 ? m_Dive.LeftKnee : m_Dive.RightKnee;
                m_Legs[i].localRotation = Quaternion.Slerp(m_Legs[i].localRotation, Quaternion.Euler(thigh, 0, side * 4), weight);
                m_Knees[i].localRotation = Quaternion.Slerp(m_Knees[i].localRotation, Quaternion.Euler(knee, 0, 0), weight);
                m_Ankles[i].localRotation = Quaternion.Slerp(m_Ankles[i].localRotation, Quaternion.Euler(m_Dive.Toes, 0, 0), weight);
            }
            RestOnRoad(m_Dive.Rest * weight, transform.forward);
        }
    }
}
