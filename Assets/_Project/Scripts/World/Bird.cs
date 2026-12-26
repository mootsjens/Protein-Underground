using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>A hen, rooster, duck or duckling in a few moving parts. Faces +Z. A hen's origin is under its feet, a duck's is on
    /// the waterline.</summary>
    public sealed class Bird : MonoBehaviour
    {
        const int Beak = 0xF0982F, Comb = 0xD2382F, Eye = 0x23242C, Pale = 0xFFF1C7;

        readonly Transform[] wings = new Transform[2], legs = new Transform[2];
        Transform body, head;
        float stride, beat;

        public bool Swims { get; private set; }
        public bool Crows { get; private set; }
        public float Size { get; private set; } = 1;

        static Bird Make(string name, Transform root, float size, bool swims)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            go.transform.localScale = Vector3.one * size;
            var bird = go.AddComponent<Bird>();
            bird.Swims = swims;
            bird.Size = size;
            bird.body = new GameObject("Body") { hideFlags = HideFlags.DontSave }.transform;
            bird.body.SetParent(go.transform, false);
            return bird;
        }

        // Geometry is drawn around the joint, then hung where the joint belongs.
        static Transform Part(FarmMesh m, string name, Transform parent, Vector3 joint)
        {
            var part = m.Batch(name);
            part.SetParent(parent, false);
            part.localPosition = joint;
            return part;
        }

        internal static Bird Hen(FarmMesh m, Transform root, int coat, int wing) => Fowl(m, root, coat, wing, wing, .82f, false);

        internal static Bird Rooster(FarmMesh m, Transform root) => Fowl(m, root, 0xB4502A, 0x7A2E22, 0x1F4F4A, 1.02f, true);

        static Bird Fowl(FarmMesh m, Transform root, int coat, int wing, int tail, float size, bool rooster)
        {
            var bird = Make(rooster ? "Rooster" : "Hen", root, size, false);
            bird.Crows = rooster;
            var hip = new Vector3(0, .24f, 0);
            m.Oval(new Vector3(0, .36f, 0) - hip, new(.205f, .215f, .29f), coat, 18);
            m.Oval(new Vector3(0, .43f, .15f) - hip, new(.15f, .19f, .16f), rooster ? 0xE39A3A : coat, 16, new(-20, 0, 0));
            for (int i = -2; i <= 2; i++)
                m.Oval(new Vector3(.045f * i, .5f + (rooster ? .1f : .02f), -.27f) - hip,
                    new(.035f, rooster ? .24f : .145f, .07f), i % 2 == 0 ? tail : wing, 10, new(rooster ? -42 : -34, 0, -7 * i));
            Part(m, "Plumage", bird.body, hip);

            m.Oval(new(0, .045f, .015f), new(.085f, .13f, .09f), rooster ? 0xE39A3A : coat, 14);
            m.Oval(new(0, .15f, .035f), new(.087f, .087f, .092f), coat, 14);
            m.Oval(new(0, .14f, .145f), new(.028f, .024f, .062f), Beak, 8);
            m.Oval(new(0, .085f, .11f), new(.02f, rooster ? .058f : .035f, .024f), Comb, 8);
            for (int i = 0; i < 3; i++)
                m.Oval(new(0, .235f + (i == 1 ? .02f : 0) + (rooster ? .02f : 0), .075f - .05f * i), new(.016f, rooster ? .058f : .036f, .034f), Comb, 8);
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(.073f * s, .165f, .08f), new(.02f, .026f, .026f), Pale, 8);
                m.Oval(new(.085f * s, .165f, .088f), new(.012f, .017f, .017f), Eye, 8);
            }
            bird.head = Part(m, "Head", bird.body, new(0, .55f, .2f));

            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                m.Oval(new(.012f * s, -.1f, -.05f), new(.04f, .13f, .19f), wing, 14, new(-12, 0, 0));
                bird.wings[i] = Part(m, "Wing", bird.body, new(.19f * s, .48f, .03f));
                m.Tube(Beak, .014f, Vector3.zero, new Vector3(0, -.2f, 0));
                foreach (int toe in new[] { -1, 0, 1 })
                    m.Tube(Beak, .011f, new Vector3(0, -.205f, 0), new Vector3(.045f * toe, -.215f, .085f));
                m.Tube(Beak, .01f, new Vector3(0, -.205f, 0), new Vector3(0, -.215f, -.045f));
                bird.legs[i] = Part(m, "Leg", bird.transform, new(.085f * s, .225f, 0));
            }
            bird.Pose(0, 0, 0, 0, 0);
            return bird;
        }

        internal static Bird Duck(FarmMesh m, Transform root, bool drake)
        {
            var bird = Make(drake ? "Drake" : "Duck", root, 1, true);
            int coat = drake ? 0xD9D6CB : 0xA97B4E, breast = drake ? 0x6E3D2C : 0xBE9263, wing = drake ? 0x9FA29F : 0x82593A;
            Swimmer(m, bird, coat, breast, wing, drake ? 0x1E6B4C : 0x9A6E45, drake);
            return bird;
        }

        internal static Bird Duckling(FarmMesh m, Transform root)
        {
            var bird = Make("Duckling", root, .42f, true);
            Swimmer(m, bird, 0xF6D053, 0xF9DE7B, 0xC79A3B, 0xF6D053, false);
            return bird;
        }

        static void Swimmer(FarmMesh m, Bird bird, int coat, int breast, int wing, int hood, bool drake)
        {
            m.Oval(new(0, .06f, -.01f), new(.17f, .145f, .29f), coat, 18);
            m.Oval(new(0, .08f, .17f), new(.135f, .13f, .13f), breast, 14);
            m.Oval(new(0, .14f, -.27f), new(.085f, .05f, .12f), drake ? 0x2B2C30 : wing, 12, new(28, 0, 0));
            Part(m, "Plumage", bird.body, Vector3.zero);
            m.Oval(new(0, .05f, .01f), new(.06f, .12f, .065f), hood, 12);
            if (drake) m.Oval(new(0, .0f, .008f), new(.069f, .022f, .074f), 0xF4F1E4, 12);
            m.Oval(new(0, .16f, .035f), new(.082f, .08f, .098f), hood, 14);
            m.Oval(new(0, .137f, .155f), new(.043f, .018f, .078f), drake ? 0xE2C545 : Beak, 10);
            foreach (int s in new[] { -1, 1 })
                m.Oval(new(.071f * s, .18f, .075f), new(.012f, .017f, .017f), Eye, 8);
            bird.head = Part(m, "Head", bird.body, new(0, .16f, .22f));
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                m.Oval(new(.01f * s, -.035f, -.09f), new(.035f, .085f, .2f), wing, 14, new(8, 0, 0));
                if (hood != coat) Speculum(m, s);
                bird.wings[i] = Part(m, "Wing", bird.body, new(.15f * s, .14f, .04f));
            }
            bird.Pose(0, 0, 0, 0, 0);
        }

        /// <summary>The shining bar on a duck's wing: blue feathers between two white edges, lying on the curve of the wing.</summary>
        static void Speculum(FarmMesh m, int side)
        {
            var wing = new Vector3(.035f, .085f, .2f);
            var tilt = Quaternion.Euler(8, 0, 0);
            void Bar(int colour, float from, float to, float low, float high, float off) => m.Sheet(colour, 8, 8, (u, v) =>
            {
                if (side < 0) u = 1 - u;
                // Slanted, and rounded off towards both ends.
                float round = Mathf.Sqrt(Mathf.Clamp01(1 - Mathf.Pow(Mathf.Abs(v * 2 - 1), 5) * .8f));
                float y = Mathf.Lerp(low, high, .5f + (u - .5f) * round), z = Mathf.Lerp(from, to, v) + (y + .012f) * .55f;
                float x = wing.x * Mathf.Sqrt(Mathf.Max(.01f, 1 - y * y / (wing.y * wing.y) - z * z / (wing.z * wing.z))) + off;
                return new Vector3(.01f * side, -.035f, -.09f) + tilt * new Vector3(x * side, y, z);
            });
            Bar(0xF4F1E4, -.098f, .018f, -.044f, .02f, .0012f);
            Bar(0x22252F, -.09f, .01f, -.039f, .015f, .002f);
            for (int i = 0; i < 5; i++)
                Bar(i % 2 == 0 ? 0x3B62B4 : 0x2F7FB5, -.088f + i * .0192f, -.0695f + i * .0192f, -.036f, .012f, .003f);
        }

        /// <summary>One frame. <paramref name="metres"/> moved since the last; <paramref name="dip"/> beak down to the ground or
        /// under the water, <paramref name="flap"/> and <paramref name="sleep"/> from 0 to 1.</summary>
        public void Pose(float metres, float dip, float flap, float sleep, float seconds)
        {
            if (!body) return;
            stride = Mathf.Repeat(stride + metres / (Size * .085f), Mathf.PI * 2);
            beat = Mathf.Repeat(beat + seconds * 38, Mathf.PI * 2);
            bool moving = seconds > 0 && metres / seconds > .08f;
            float lift = flap * (.55f + .55f * Mathf.Sin(beat));
            for (int i = 0; i < 2; i++)
                wings[i].localRotation = Quaternion.Euler(0, 0, (i * 2 - 1) * 100 * lift);
            if (Swims)
            {
                // Tail up, head under: the whole duck tips over.
                body.localRotation = Quaternion.Euler(72 * dip, 0, moving ? 2.5f * Mathf.Sin(stride) : 0);
                head.localRotation = Quaternion.Euler(24 * dip, 150 * sleep, 0);
                head.localPosition = new Vector3(0, .16f - .05f * sleep, .22f - .1f * sleep);
                return;
            }
            body.localRotation = Quaternion.Euler(38 * dip - 9 * flap, 0, moving ? 3 * Mathf.Sin(stride) : 0);
            body.localPosition = new Vector3(0, -.03f * dip, 0);
            // A hen's head stays put while the body catches up, then jerks forward.
            float jerk = moving ? Mathf.PingPong(stride / Mathf.PI, 1) : .5f;
            head.localPosition = new Vector3(0, .55f - .1f * dip, .17f + .06f * jerk + .05f * dip);
            head.localRotation = Quaternion.Euler(62 * dip, 0, 0);
            for (int i = 0; i < 2; i++)
                legs[i].localRotation = Quaternion.Euler(moving ? 34 * Mathf.Sin(stride + i * Mathf.PI) : 0, 0, 0);
        }
    }
}
