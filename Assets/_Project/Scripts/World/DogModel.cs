using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>A Ministry sniffer dog in a few moving parts: a shepherd in a green vest and a very small cap. Faces +Z, origin
    /// under its feet.</summary>
    public sealed class DogModel : MonoBehaviour
    {
        const int Tan = 0xC98A4A, Light = 0xE2B27A, Dark = 0x33292B, Nose = 0x17151A, Tongue = 0xE2747C,
            Vest = 0x2F7D4B, Trim = 0xF2D36B, Cream = 0xFFF1CF, Leaf = 0x7CC04B, Cap = 0x24563A;
        const float HipHeight = .52f, HipBack = -.25f, Shoulder = .5f;

        readonly List<Object> owned = new();
        // Front left, front right, back left, back right.
        readonly Transform[] legs = new Transform[4], shins = new Transform[4], paws = new Transform[4];
        Transform body, head, jaw, tail;
        float stride, breath;

        /// <summary>Where the lead is clipped on.</summary>
        public Vector3 Collar => head.TransformPoint(0, .118f, -.088f);

        /// <summary>A slack lead lies over its back instead of hanging through it.</summary>
        public Vector3 OverBody(Vector3 point)
        {
            const float radius = .185f;
            Vector3 hips = body.position, chest = body.TransformPoint(0, 0, .45f), along = chest - hips, to = point - hips;
            float flat = along.x * along.x + along.z * along.z;
            var spine = hips + along * (flat > 1e-4f ? Mathf.Clamp01((to.x * along.x + to.z * along.z) / flat) : 1);
            float x = point.x - spine.x, z = point.z - spine.z, high = radius * radius - x * x - z * z;
            if (high > 0) point.y = Mathf.Max(point.y, spine.y + Mathf.Sqrt(high));
            return point;
        }

        /// <summary>One pose. All from 0 to 1 except <see cref="Turn"/> (degrees the head looks aside).</summary>
        public struct Pose
        {
            public float Sit, NoseDown, Bark, Wag, Chew, Turn;
        }

        internal static DogModel Create(string name)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            var dog = go.AddComponent<DogModel>();
            dog.Build();
            return dog;
        }

        void OnDestroy()
        {
            foreach (var asset in owned)
                if (asset) Destroy(asset);
        }

        // Geometry is drawn around the joint, then hung where the joint belongs.
        static Transform Part(FarmMesh m, string name, Transform parent, Vector3 joint)
        {
            var part = m.Batch(name);
            part.SetParent(parent, false);
            part.localPosition = joint;
            return part;
        }

        void Build()
        {
            var m = new FarmMesh(transform, owned);
            // The body turns around the hips, so it can sit down.
            m.Oval(new(0, -.01f, .03f), new(.128f, .15f, .17f), Tan, 18);
            m.Oval(new(0, -.005f, .22f), new(.122f, .135f, .28f), Tan, 18);
            m.Oval(new(0, -.01f, .42f), new(.124f, .162f, .165f), Tan, 20);
            m.Oval(new(0, -.05f, .448f), new(.092f, .132f, .15f), Light, 18);
            // The foot of the neck: a ball around its joint, so the two stay joined however the head is held.
            m.Oval(new(0, .1f, .53f), new(.114f, .116f, .116f), Tan, 20);
            m.Oval(new(0, .06f, .47f), new(.115f, .13f, .13f), Tan, 20);
            m.Oval(new(0, .118f, .508f), new(.1f, .112f, .112f), Dark, 18);
            m.Oval(new(0, .045f, .17f), new(.118f, .115f, .33f), Dark, 18);
            m.Oval(new(0, .012f, .31f), new(.147f, .172f, .135f), Vest, 20);
            // Over the seams where the vest goes into the coat.
            m.Oval(new(0, .008f, .232f), new(.128f, .153f, .013f), Trim, 20);
            m.Oval(new(0, -.006f, .372f), new(.135f, .174f, .013f), Trim, 20);
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(.143f * s, .035f, .31f), new(.008f, .052f, .052f), Cream, 14);
                m.Oval(new(.149f * s, .035f, .31f), new(.006f, .034f, .02f), Leaf, 10, new(35, 0, 0));
            }
            body = Part(m, "Body", transform, new(0, HipHeight, HipBack));

            // Wide at the shoulders, narrow under the ears.
            m.Profile(Tan, 180, (-.05f, .1f, .104f, -.008f), (0, .113f, .116f, 0), (.06f, .1f, .108f, .018f), (.12f, .084f, .095f, .042f),
                (.18f, .073f, .084f, .066f), (.24f, .067f, .076f, .088f));
            m.Profile(Dark, 180, (-.05f, .088f, .1f, -.02f), (0, .1f, .112f, -.012f), (.06f, .087f, .103f, .004f), (.12f, .073f, .089f, .027f),
                (.18f, .063f, .078f, .051f), (.24f, .058f, .07f, .073f));
            m.Oval(new(0, .078f, .025f), new(.105f, .02f, .116f), 0xC23B32, 18, new(24, 0, 0));
            m.Oval(new(0, .038f, .138f), new(.022f, .024f, .009f), Trim, 10);
            m.Oval(new(0, .245f, .1f), new(.092f, .085f, .102f), Tan, 16);
            m.Oval(new(0, .265f, .075f), new(.08f, .072f, .092f), Dark, 14);
            m.Oval(new(0, .217f, .225f), new(.047f, .037f, .105f), Dark, 14);
            m.Oval(new(0, .232f, .322f), new(.024f, .02f, .02f), Nose, 10);
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(.05f * s, .213f, .135f), new(.045f, .045f, .06f), Light, 12);
                m.Oval(new(.07f * s, .37f, .055f), new(.033f, .083f, .017f), Dark, 12, new(-6, -14 * s, -12 * s));
                m.Oval(new(.071f * s, .362f, .066f), new(.019f, .058f, .012f), 0xD99A86, 10, new(-6, -14 * s, -12 * s));
                m.Oval(new(.04f * s, .268f, .183f), new(.019f, .021f, .012f), Cream, 12);
                m.Oval(new(.039f * s, .267f, .192f), new(.012f, .015f, .008f), Nose, 10);
                m.Oval(new(.043f * s, .273f, .199f), new(.004f, .004f, .003f), 0xFFFFFF, 8);
                m.Oval(new(.042f * s, .298f, .176f), new(.02f, .008f, .011f), Light, 8, new(0, 0, 14 * s));
            }
            // Regulation headgear, sized for a turnip.
            m.Oval(new(0, .338f, .085f), new(.058f, .034f, .062f), Cap, 16);
            m.Oval(new(0, .322f, .147f), new(.045f, .007f, .032f), Nose, 14, new(12, 0, 0));
            m.Oval(new(0, .342f, .144f), new(.011f, .016f, .006f), Leaf, 8);
            head = Part(m, "Head", body, new(0, .1f, .53f));

            m.Oval(new(0, -.012f, .072f), new(.034f, .014f, .082f), Dark, 12);
            m.Oval(new(0, .003f, .085f), new(.021f, .007f, .075f), Tongue, 10);
            jaw = Part(m, "Jaw", head, new(0, .197f, .15f));

            m.Oval(new(0, -.05f, -.14f), new(.036f, .04f, .175f), Dark, 12, new(-24, 0, 0));
            m.Oval(new(0, -.115f, -.27f), new(.026f, .03f, .075f), Tan, 10, new(-24, 0, 0));
            tail = Part(m, "Tail", body, new(0, .05f, -.12f));

            for (int i = 0; i < 4; i++)
            {
                int s = i % 2 * 2 - 1;
                bool front = i < 2;
                m.Oval(new(0, -.1f, 0), front ? new(.05f, .15f, .062f) : new(.056f, .165f, .088f), Tan, 12);
                legs[i] = Part(m, "Leg", front ? body : transform,
                    front ? new(.088f * s, -.02f, Shoulder - .04f) : new(.092f * s, HipHeight - .02f, HipBack));
                float length = front ? .26f : .27f;
                m.Oval(new(0, -length * .47f, 0), new(.039f, length * .55f, .044f), Light, 10);
                shins[i] = Part(m, "Shin", legs[i], new(0, front ? -.24f : -.25f, 0));
                m.Oval(new(0, 0, .028f), new(.048f, .024f, .066f), Light, 12);
                paws[i] = Part(m, "Paw", shins[i], new(0, .022f - length, 0));
            }
            m.Finish();
            Apply(default, 0, 0);
        }

        /// <summary>One frame. <paramref name="metres"/> moved since the last one, below zero when it walks backwards.</summary>
        internal void Apply(in Pose pose, float metres, float seconds)
        {
            float speed = seconds > 0 ? Mathf.Abs(metres) / seconds : 0;
            float run = Mathf.InverseLerp(2.6f, 5.5f, speed), going = Mathf.Clamp01(speed / .8f) * (1 - pose.Sit);
            stride = Mathf.Repeat(stride + metres / Mathf.Lerp(.115f, .3f, run), Mathf.PI * 2);
            breath += seconds;
            float down = pose.NoseDown * (1 - pose.Sit);
            float pitch = 16 * down - 49.5f * pose.Sit + run * 7 * Mathf.Sin(stride) - 5 * pose.Bark;
            // Walking, the body is lowest when the legs are furthest apart; at a run it takes off.
            float spread = Mathf.Abs(Mathf.Sin(stride));
            float bounce = going * Mathf.Lerp(-.038f * spread, .045f, run) * spread + .018f * pose.Bark;
            body.localPosition = new Vector3(0, HipHeight - .36f * pose.Sit + bounce, HipBack);
            body.localRotation = Quaternion.Euler(pitch, 0, 0);

            // Nose to the ground, swinging from side to side; otherwise the head stays level whatever the body does.
            float sweep = down * 16 * Mathf.Sin(breath * 5);
            float nibble = pose.Chew * 6 * Mathf.Sin(breath * 17);
            head.localRotation = Quaternion.Euler(-pitch + 106 * down - 14 * pose.Bark + nibble, 0, 0)
                * Quaternion.Euler(0, pose.Turn * (1 - down) + sweep, 0);
            float pant = (1 - down) * (.35f + .3f * Mathf.Sin(breath * 11));
            jaw.localRotation = Quaternion.Euler(Mathf.Max(30 * pose.Bark, Mathf.Max(9 * pant, 13 * pose.Chew * (1 + Mathf.Sin(breath * 17)))), 0, 0);
            tail.localRotation = Quaternion.Euler(Mathf.Lerp(-8, 38, Mathf.Max(pose.Wag, run)) - pitch * .6f + 38 * pose.Sit,
                (5 + 34 * pose.Wag) * Mathf.Sin(breath * Mathf.Lerp(3, 17, pose.Wag)), 0);

            // However low the chest is, the elbows bend back until the front paws are on the ground.
            float shoulder = HipHeight - .36f * pose.Sit - (Shoulder - .04f) * Mathf.Sin(pitch * Mathf.Deg2Rad) - .02f;
            float fold = Mathf.Acos(Mathf.Clamp((shoulder - .024f) / .478f, .5f, 1)) * Mathf.Rad2Deg * (1 - run);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                // Diagonal pairs when trotting; front and back together at a gallop.
                float trot = i is 0 or 3 ? 0 : Mathf.PI, gallop = front ? i * .5f : Mathf.PI + (i - 2) * .5f;
                float swing = Mathf.Sin(stride + Mathf.Lerp(trot, gallop, run)) * going * Mathf.Lerp(24, 44, run);
                float lift = Mathf.Max(0, Mathf.Cos(stride + Mathf.Lerp(trot, gallop, run))) * going * Mathf.Lerp(28, 60, run);
                float thigh, shin;
                if (front)
                {
                    thigh = fold - swing;
                    shin = Mathf.Lerp(lift, -lift, fold / 20) - 2 * fold; // a bent leg comes up by bending further
                    legs[i].localRotation = Quaternion.Euler(thigh - pitch, 0, 0);
                }
                else
                {
                    legs[i].localPosition = new Vector3(legs[i].localPosition.x, HipHeight - .02f - .36f * pose.Sit + bounce, HipBack);
                    thigh = Mathf.Lerp(-18 - swing, -122, pose.Sit);
                    shin = Mathf.Lerp(34 + lift, 122, pose.Sit);
                    legs[i].localRotation = Quaternion.Euler(thigh, pose.Sit * (i == 2 ? -18 : 18), 0);
                }
                shins[i].localRotation = Quaternion.Euler(shin, 0, 0);
                // Flat on the ground; the toes hang when the leg is up.
                paws[i].localRotation = Quaternion.Euler(-thigh - shin + .6f * lift, 0, 0);
            }
        }
    }
}
