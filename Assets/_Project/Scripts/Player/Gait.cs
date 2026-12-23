using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// How people walk, jog and sprint, in unscaled rig metres. The stride is an angle: 2 pi is one step with each foot.
    /// The right foot lands at -pi/2 and the left one at pi/2, so sin(stride) swings the arms and cos(stride) tells the supporting side.
    /// A planted foot moves back exactly as far as the body advances, so shoes never skate over the pavement.
    /// </summary>
    public readonly struct Gait
    {
        // The sole seen from the ankle, which sits this far above the ground.
        const float Ankle = .087f, Heel = .065f, Toe = .112f;
        const float Tau = 2 * Mathf.PI;

        /// <summary>Distance covered by one step with each foot.</summary>
        public readonly float Length;
        /// <summary>The part of the stride each foot is on the ground. Below a half there is a moment with both feet in the air.</summary>
        public readonly float Duty;
        /// <summary>0 while walking, 1 when running.</summary>
        public readonly float Run;
        /// <summary>0 at an easy jog, 1 flat out.</summary>
        public readonly float Sprint;
        readonly float m_Reach;

        /// <param name="reach">Below 1 for short steps, as in a long dress.</param>
        public Gait(float speed, float reach = 1)
        {
            m_Reach = reach;
            Length = (.75f + .47f * speed) * reach;
            Duty = Mathf.Min(.6f, (.72f + .15f * Mathf.InverseLerp(1, 5, speed)) * reach / Length);
            Run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.47f, .32f, Duty));
            Sprint = Mathf.InverseLerp(3.5f, 7.5f, speed);
        }

        public float Advance(float stride, float distance) => Mathf.Repeat(stride + distance / Length * Tau, Tau);

        /// <summary>One foot at one moment. <see cref="Pitch"/> is in degrees, toes down.</summary>
        public readonly struct Foot
        {
            public readonly bool Planted;
            /// <summary>Where the sole is planted, behind the hips.</summary>
            public readonly float Sole;
            /// <summary>The ankle, behind the hips and above where it stands at rest.</summary>
            public readonly float Back, Lift;
            public readonly float Pitch;

            public Foot(bool planted, float sole, float back, float lift, float pitch)
            {
                Planted = planted;
                Sole = sole;
                Back = back;
                Lift = lift;
                Pitch = pitch;
            }
        }

        float Front => -Mathf.Lerp(.46f, .37f, Run) * Duty * Length;
        float StrikePitch => Mathf.Lerp(-17, -5, Run) * m_Reach;
        float PushPitch => Mathf.Lerp(38, 52, Run) * m_Reach;

        public Foot Step(float stride, int side)
        {
            float phase = Mathf.Repeat(stride / Tau + (side > 0 ? .25f : .75f), 1);
            if (phase < Duty)
            {
                float t = phase / Duty;
                // Land on the heel, roll flat, then push off over the toes.
                float push = Mathf.InverseLerp(Mathf.Lerp(.55f, .4f, Run), 1, t);
                float pitch = StrikePitch * Mathf.SmoothStep(1, 0, t / .2f) + PushPitch * push * push;
                return Roll(true, Front + phase * Length, pitch);
            }

            float u = (phase - Duty) / (1 - Duty);
            var from = Roll(false, Front + Duty * Length, PushPitch);
            var to = Roll(false, Front, StrikePitch);
            // Keep some of the ground's speed at both ends. The foot trails before it comes through and pulls back before it lands.
            float speed = .5f * Length * (1 - Duty);
            float trail = Mathf.Min(speed, Mathf.Lerp(.3f, .6f, Run)), pull = Mathf.Min(speed, Mathf.Lerp(.06f, .14f, Run));
            float rest = 1 - u;
            float back = from.Back * rest * rest * (1 + 2 * u) + to.Back * u * u * (3 - 2 * u)
                + u * rest * (trail * rest - pull * u);
            // The heel kicks up early in the swing, higher the faster they go.
            float kick = Mathf.Sin(Mathf.PI * Mathf.Pow(u, .8f));
            kick *= kick;
            float lift = Mathf.Lerp(from.Lift, to.Lift, Mathf.SmoothStep(0, 1, u))
                + kick * Mathf.Lerp(.035f, .17f + .15f * Sprint, Run) * m_Reach;
            float tilt = Mathf.Lerp(PushPitch, StrikePitch, Mathf.SmoothStep(0, 1, u / .85f))
                + kick * Mathf.Lerp(0, 22 + 16 * Sprint, Run);
            return new Foot(false, back, back, lift, tilt);
        }

        // Tilt the foot about the edge that touches the ground.
        static Foot Roll(bool planted, float sole, float pitch)
        {
            float edge = pitch < 0 ? -Heel : Toe;
            float angle = pitch * Mathf.Deg2Rad;
            float height = Ankle * Mathf.Cos(angle) + edge * Mathf.Sin(angle);
            float ahead = Ankle * Mathf.Sin(angle) - edge * Mathf.Cos(angle);
            return new Foot(planted, sole, sole - ahead - edge, height - Ankle, pitch);
        }

        /// <summary>Knees give a little before a leg is straight, so they never lock or snap.</summary>
        public static float SoftLength(float length, float full)
        {
            float give = .98f * full, room = .017f * full;
            return length <= give ? length : give + room * (1 - Mathf.Exp((give - length) / room));
        }

        /// <summary>How far the hips are below standing height. Walkers rise over the standing leg. Runners sink into it and fly between steps.</summary>
        public float HipDrop(float stride)
        {
            float step = Mathf.Repeat(2 * (stride / Tau + .25f), 1);
            float lowest = Mathf.Lerp(.04f, Duty, Run);
            float wave = Mathf.Cos(Tau * (step - lowest));
            return Mathf.Lerp(.032f, .07f, Run) + wave * Mathf.Lerp(.025f, .026f, Run);
        }
    }
}
