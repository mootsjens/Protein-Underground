using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Player
{
    // The things you hold that are not a packet, a tub or a bottle. The owner sees the -Z side.
    internal sealed partial class HandProp
    {
        /// <summary>Two sides of something thin.</summary>
        static void Thin(FarmMesh m, int front, int back, int across, int along, System.Func<float, float, Vector3> shape)
        {
            m.Sheet(front, across, along, shape);
            m.Sheet(back, across, along, (u, v) => shape(1 - u, v));
        }

        static void DrawPhone(FarmMesh m)
        {
            // Held upright: the screen faces its owner, the lens everybody else.
            m.Box(new(0, .075f, 0), new(.078f, .152f, .0105f), Ink, .0045f);
            m.Box(new(0, .075f, 0), new(.0795f, .1535f, .0055f), 0x4B5B6B, .0025f);
            m.Box(new(.0402f, .098f, 0), new(.002f, .021f, .0035f), 0x6E7F8F, .0008f);
            m.Box(new(-.0402f, .104f, 0), new(.002f, .013f, .0035f), 0x6E7F8F, .0008f);
            const float z = -.0054f;
            m.Box(new(0, .075f, z), new(.0715f, .1445f, .001f), 0x0E141B, .0004f);
            // Wallpaper: the sun coming up over a dumbbell.
            Fade(-.069f, .069f, new[] { 0x2C4F8A, 0x4668A5, 0x7D7FB8, 0xC78BA6, 0xF0A583, 0xF7C27B });
            m.Oval(new(0, .062f, z - .0007f), new(.0165f, .0165f, .0004f), 0xFFE6A6, 22);
            m.Oval(new(-.014f, .012f, z - .0008f), new(.019f, .0135f, .0004f), 0x2C5C58, 18);
            m.Oval(new(.018f, .0105f, z - .0009f), new(.0155f, .0165f, .0004f), 0x23484D, 18);
            m.Box(new(0, .0095f, z - .0011f), new(.0685f, .0085f, .0004f), 0x1C3A42, 0);
            // Clock and signal.
            Say("11:02", .1185f, .0135f, 0xFFFFFF, .17f);
            Say("STAY WEAK. STAY COMPLIANT.", .1062f, .0036f, 0xE4ECF5, .17f);
            Say("KALE-TEL", .1395f, .0036f, 0xDCE6F0, .19f, .022f);
            for (int i = 0; i < 4; i++) m.Box(new(.0215f + i * .0021f, .1385f + i * .0004f, z - .0011f), new(.0013f, .0018f + i * .0009f, .0004f), i < 2 ? 0xFFFFFF : 0x8296AE, 0);
            m.Box(new(-.0275f, .1395f, z - .0011f), new(.0068f, .0034f, .0004f), 0x8FE07C, 0);
            // One unread message, and it is Ron.
            m.Box(new(0, .09f, z - .0011f), new(.061f, .0165f, .0005f), 0xF5F7F2, .0002f);
            m.Oval(new(-.024f, .09f, z - .0016f), new(.0052f, .0052f, .0004f), 0xD9472F, 14);
            m.Box(new(-.024f, .09f, z - .002f), new(.0062f, .0011f, .0003f), 0xFFFFFF, 0);
            foreach (int s in new[] { -1, 1 }) m.Box(new(-.024f + s * .0026f, .09f, z - .002f), new(.0013f, .0042f, .0003f), 0xFFFFFF, 0);
            Say("BIG RON", .0934f, .0042f, Ink, .2f, .03f, .0055f);
            Say("GOT ANY EGGS?", .0868f, .0035f, 0x4C5C6B, .18f, .036f, .0055f);
            int[] apps = { 0x4DB6AC, 0xF2B632, 0xD9472F, 0x5B8DEF, 0x7FBE6A, 0xB177C4, 0xF08A4B, 0xE9EEF2 };
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i % 4 - 1.5f) * .0155f, i < 4 ? .034f : .0185f, z - .0014f);
                m.Box(c, new(.0112f, .0112f, .0006f), apps[i], .0003f);
                var on = c + Vector3.back * .0006f;
                int mark = i == 7 ? Ink : 0xFFFFFF;
                switch (i)
                {
                    case 0: m.Oval(on, new(.0032f, .0026f, .0003f), mark, 12); m.Box(on + new Vector3(-.0018f, -.0026f, 0), new(.0016f, .0016f, .0003f), mark, 0); break;
                    case 1: m.Oval(on, new(.0018f, .0038f, .0003f), 0x5E9A4B, 10); break;
                    case 2: m.Box(on, new(.0066f, .0013f, .0003f), mark, 0); m.Box(on, new(.0013f, .0066f, .0003f), mark, 0); break;
                    case 3: for (int k = -1; k <= 1; k++) m.Box(on + new Vector3(k * .0021f, k * .0006f, 0), new(.0013f, .0034f + k * .0012f, .0003f), mark, 0); break;
                    case 4: m.Box(on, new(.0062f, .0042f, .0003f), mark, 0); m.Oval(on + Vector3.back * .0002f, new(.0014f, .0014f, .0003f), 0x487653, 10); break;
                    case 5: m.Oval(on, new(.0036f, .0036f, .0003f), mark, 14); m.Box(on + new Vector3(0, .0011f, -.0004f), new(.0008f, .0024f, .0003f), Ink, 0); break;
                    case 6: m.Oval(on + Vector3.up * .001f, new(.0026f, .0026f, .0003f), mark, 12); m.Box(on + Vector3.down * .0024f, new(.0012f, .0028f, .0003f), mark, 0); break;
                    default: m.Oval(on, new(.0032f, .0032f, .0003f), 0x8296AE, 12); m.Oval(on + Vector3.back * .0002f, new(.0014f, .0014f, .0003f), 0xE9EEF2, 10); break;
                }
            }
            m.Box(new(0, .1425f, z - .0012f), new(.014f, .0024f, .0004f), 0x0E141B, .0001f);
            m.Box(new(0, .0058f, z - .0013f), new(.022f, .0011f, .0003f), 0xFFFFFF, 0);
            // The back: two lenses, a lamp and a sticker.
            m.Box(new(-.02f, .128f, .0062f), new(.027f, .034f, .004f), 0x46586A, .0018f);
            foreach (float y in new[] { .136f, .121f })
            {
                m.Turn(0x8A98A5, new(-.024f, y, .008f), new(90, 0, 0), 16, (0, .0064f), (.0016f, .006f), (.0016f, .0046f));
                m.Oval(new(-.024f, y, .0085f), new(.0047f, .0047f, .0008f), 0x0B1016, 14);
                m.Oval(new(-.0255f, y + .0016f, .0092f), new(.0011f, .0011f, .0003f), 0x9FC4D8, 8);
            }
            m.Oval(new(-.0125f, .1365f, .0083f), new(.0024f, .0024f, .0009f), Cream, 10);
            m.Oval(new(.012f, .052f, .0055f), new(.0135f, .0135f, .0006f), Gold, 20);
            m.Write("I LIFT", new(.012f, .052f, .0064f), Vector3.left, Vector3.up, .0058f, Ink, .22f, 0, .023f);

            void Fade(float bottom, float top, int[] sky)
            {
                float step = .1385f / sky.Length;
                for (int i = 0; i < sky.Length; i++)
                    m.Box(new(0, .144f - (i + .5f) * step, z - .0005f), new(.0685f, step + .0002f, .0004f), sky[i], 0);
            }
            void Say(string text, float y, float height, int colour, float weight, float fit = .06f, float x = 0) =>
                m.Write(text, new(text == "KALE-TEL" ? -.0095f : x, y, z - .0018f), Vector3.right, Vector3.up, height, colour, weight, 0, fit);
        }

        static void DrawNotebook(FarmMesh m)
        {
            // Open at a page full of names. Most of them are yours.
            m.Box(new(0, .075f, -.004f), new(.2f, .15f, .008f), Pine, .003f);
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(new(side * .049f, .075f, .003f), new(.09f, .138f, .009f), Cream, .003f);
                for (int i = 0; i < 6; i++)
                    m.Box(new(side * .049f, .125f - i * .02f, .0078f), new(.07f - i % 3 * .012f, .004f, .0006f), Ink, 0);
            }
        }

        static void DrawPhoto(FarmMesh m)
        {
            // A snapshot of a customer who was told to look normal. Both sides, so that anyone can see who it is.
            m.Box(new(0, .062f, 0), new(.1f, .122f, .003f), 0xFBF8F0, .001f);
            foreach (int side in new[] { -1, 1 })
            {
                m.Space(new(0, 0, 0), side > 0 ? 0 : 180);
                Vector3 P(float x, float y, float z) => new(x, y, .0017f + z);
                m.Box(P(0, .071f, 0), new(.084f, .084f, .0006f), 0x9CC7D3, 0);
                m.Box(P(0, .0415f, .0004f), new(.084f, .025f, .0004f), 0xB7A58A, 0);
                m.Box(P(0, .073f, .0003f), new(.084f, .04f, .0004f), 0xB4573C, 0); // the wall of the old gym
                for (int r = 0; r < 5; r++) for (int i = 0; i < 5; i++)
                    if ((i + r * 2) % 3 != 0) m.Box(P(-.034f + i * .0165f + (r % 2) * .004f, .0565f + r * .008f, .0006f), new(.0145f, .0062f, .0003f), (i + r) % 2 == 0 ? 0xC4694A : 0xA44C36, 0);
                m.Box(P(.0255f, .0835f, .0008f), new(.027f, .0125f, .0004f), 0x24654D, 0);
                m.Write("YOGA", P(.0255f, .0835f, .0012f), Vector3.left, Vector3.up, .0062f, Cream, .2f);
                // Shoulders that do not fit in the picture, let alone in a cardigan.
                m.Oval(P(-.004f, .046f, .0012f), new(.0255f, .022f, .0008f), 0xC7523B, 22);
                foreach (int s in new[] { -1, 1 })
                {
                    m.Oval(P(-.004f + s * .0225f, .051f, .0014f), new(.0115f, .0135f, .0008f), 0xD8664B, 16);
                    m.Oval(P(-.004f + s * .0275f, .0385f, .0013f), new(.0078f, .0125f, .0008f), 0xE8B78E, 14, new(0, 0, s * 8));
                    m.Box(P(-.004f + s * .0085f, .0445f, .0021f), new(.0016f, .0285f, .0003f), Cream, 0);
                    m.Oval(P(-.004f + s * .0118f, .0855f, .0014f), new(.0026f, .0036f, .0006f), 0xD9A379, 10);
                }
                m.Box(P(-.004f, .0675f, .0013f), new(.0125f, .012f, .0006f), 0xD9A379, 0);
                m.Oval(P(-.004f, .0835f, .0016f), new(.0112f, .0138f, .0008f), 0xE8B78E, 20);
                m.Oval(P(-.004f, .0935f, .0022f), new(.0118f, .0058f, .0008f), 0x3D2B22, 16);
                m.Box(P(-.004f, .0905f, .0029f), new(.0255f, .0022f, .0004f), 0x3D2B22, 0); // a cap, pulled down
                foreach (int s in new[] { -1, 1 })
                {
                    m.Box(P(-.004f + s * .0047f, .0855f, .0026f), new(.0078f, .0046f, .0005f), Ink, .0002f);
                    m.Box(P(-.004f + s * .0058f, .0866f, .003f), new(.002f, .0009f, .0002f), 0x9FC4D8, 0);
                }
                m.Box(P(-.004f, .0862f, .0026f), new(.003f, .0012f, .0005f), Ink, 0);
                m.Oval(P(-.004f, .0788f, .0025f), new(.0062f, .0021f, .0005f), 0x3D2B22, 12);
                // Somebody at the Ministry has been at it with a pen.
                var ring = new Vector3[25];
                for (int i = 0; i < 25; i++) { float a = i * Mathf.PI * 2.06f / 24; ring[i] = P(-.004f + Mathf.Cos(a) * (.0205f + i * .00006f), .0835f + Mathf.Sin(a) * .0212f, .0034f); }
                m.Tube(0xD6372B, .0009f, ring);
                m.Write("BULKY?", P(0, .0145f, 0), Vector3.left, new Vector3(-.05f, 1, 0).normalized, .0115f, 0xD6372B, .18f, .8f, .07f);
                m.Oval(P(-.034f, .1145f, .0004f), new(.0042f, .0042f, .0022f), 0xD6372B, 12);
            }
            m.Space(default);
        }

        static void DrawFish(FarmMesh m)
        {
            // Nose to +Z. A mackerel that was not registered with anyone.
            const int back = 0x3E7391, flank = 0x86B3C6, belly = 0xF1EFE2, fin = 0x5C93AB, finDark = 0x3A6A85;
            float Tall(float t) => .0505f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t * .93f + .035f), .72f)), .78f);
            Vector3 Skin(float a, float t, float grow = 1)
            {
                // t: tail to nose. Rounder below, narrower above.
                float z = Mathf.Lerp(-.108f, .142f, t), h = Tall(t) * grow, w = h * .74f;
                return new(Mathf.Cos(a) * w, .047f + Mathf.Sin(a) * h * (Mathf.Sin(a) > 0 ? 1 : .92f), z);
            }
            // Around +Z from the tail: three bands of colour, one skin.
            Band(back, 38, 142); Band(flank, -24, 38); Band(flank, 142, 204); Band(belly, 204, 336);
            void Band(int colour, float from, float to) =>
                m.Sheet(colour, Mathf.Max(6, (int)((to - from) / 9)), 34, (u, v) => Skin(Mathf.Lerp(from, to, u) * Mathf.Deg2Rad, 1 - v));
            // Stripes over the back.
            for (int i = 0; i < 8; i++)
            {
                float t = .2f + i * .068f;
                var wave = new Vector3[9];
                for (int k = 0; k < 9; k++) wave[k] = Skin((52 + k * 9.5f) * Mathf.Deg2Rad, t + .012f * Mathf.Sin(k * 1.6f + i), 1.012f);
                m.Tube(0x24506B, .0021f, wave);
            }
            foreach (int s in new[] { -1, 1 })
            {
                float A(float deg) => (s > 0 ? deg : 180 - deg) * Mathf.Deg2Rad;
                // Gill, eye, mouth, side fin.
                var gill = new Vector3[9];
                for (int k = 0; k < 9; k++) gill[k] = Skin(A(-44 + k * 11.5f), .765f - .035f * Mathf.Sin(k / 8f * Mathf.PI), 1.01f);
                m.Tube(finDark, .0019f, gill);
                var eye = Skin(A(24), .885f);
                m.Oval(eye, new(.0045f, .0098f, .0098f), Cream, 16, new(0, s * -24, 0));
                m.Oval(eye + new Vector3(s * .0032f, 0, .0014f), new(.0034f, .0058f, .0058f), 0x10161C, 14, new(0, s * -24, 0));
                m.Oval(eye + new Vector3(s * .0058f, .0024f, .0032f), new(.0012f, .0018f, .0018f), 0xFFFFFF, 8);
                m.Tube(finDark, .0014f, Skin(A(-20), .995f, 1.03f), Skin(A(-16), .955f, 1.02f), Skin(A(-24), .925f, 1.015f));
                var root = Skin(A(-8), .7f);
                Fin(root, new Vector3(s * .55f, -.34f, -.76f).normalized, new Vector3(s * .1f, .92f, -.3f).normalized, .048f, .026f, s);
                Fin(Skin(A(-68), .56f), new Vector3(s * .3f, -.72f, -.62f).normalized, new Vector3(0, .5f, -.86f).normalized, .026f, .018f, s);
                // Tail: two lobes of one fan.
                Thin(m, fin, finDark, 7, 10, (u, v) =>
                {
                    float spread = u * .046f * v * (1.1f + .35f * v), length = v * (.052f - .021f * (1 - u) + .003f * Mathf.Sin(u * 26));
                    return new(.0022f * Mathf.Sin(u * 22) * v, .047f + s * (spread + .004f * (1 - v)), -.103f - length);
                });
            }
            // Back fin with spines, and a small one underneath.
            Thin(m, fin, finDark, 16, 5, (u, v) => { float t = Mathf.Lerp(.34f, .68f, u), up = (.026f * Mathf.Sin(Mathf.Pow(u, .7f) * Mathf.PI * .92f + .12f) + .0022f * Mathf.Sin(u * 50)) * v; var at = Skin(Mathf.PI * .5f, t); return at + new Vector3(0, up - .002f, -up * .5f); });
            Thin(m, fin, finDark, 8, 4, (u, v) => { float t = Mathf.Lerp(.16f, .29f, u); var at = Skin(-Mathf.PI * .5f, t); return at + new Vector3(0, -.017f * Mathf.Sin(u * 2.6f + .3f) * v + .002f, -.012f * v); });

            void Fin(Vector3 root, Vector3 along, Vector3 up, float length, float width, int s)
            {
                Thin(m, fin, finDark, 7, 8, (u, v) =>
                {
                    float half = (u - .5f) * width * (.45f + .75f * Mathf.Sin(v * 2.3f)) * (1 - .25f * v), tip = length * v * (1 - .22f * Mathf.Abs(u - .3f));
                    return root + along * tip + up * half + new Vector3(s * .0016f * Mathf.Sin(u * 20) * v, 0, 0);
                });
            }
        }

        static void DrawSteak(FarmMesh m)
        {
            // A T-bone, medium illegal.
            static float Edge(float a) => .84f + .13f * Mathf.Cos(2 * a) + .055f * Mathf.Cos(3 * a + .5f) - .1f * Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 78) / 22, 2));
            Vector3 At(float a, float k, float y) { float r = Edge(a) * k; return new(Mathf.Cos(a) * r * .106f, y, Mathf.Sin(a) * r * .083f); }
            Layer(0xF4DFC0, 1, .002f, .025f); // fat
            Layer(0xB6322F, .9f, .023f, .0305f); // meat
            void Layer(int colour, float size, float low, float high)
            {
                m.Sheet(colour, 48, 8, (u, v) =>
                {
                    float a = -u * Mathf.PI * 2, bulge = Mathf.Sin(v * Mathf.PI);
                    return At(a, size * (.95f + .05f * bulge), Mathf.Lerp(low, high, v));
                });
                m.Sheet(colour, 48, 8, (u, v) => { float a = -u * Mathf.PI * 2, k = 1 - v; return At(a, size * .95f * k, high + .0035f * (1 - k * k * k * k)); });
                if (low < .01f) m.Sheet(colour, 48, 1, (u, v) => At(-u * Mathf.PI * 2, size * .95f * v, low));
            }
            // The bone: a bar across one end and a stem down the middle.
            const float top = .0342f;
            m.Tube(0xFBF3DD, .0068f, new(-.036f, top - .001f, .0485f), new(-.012f, top, .0465f), new(.012f, top, .0465f), new(.038f, top - .001f, .0475f));
            m.Tube(0xFBF3DD, .0062f, new(.001f, top, .047f), new(.0035f, top + .0004f, .02f), new(.001f, top, -.006f), new(-.004f, top - .001f, -.024f));
            foreach (int s in new[] { -1, 1 }) m.Oval(new(s * .037f, top - .0005f, .0482f), new(.0092f, .0072f, .0092f), 0xF6E9C8, 12);
            m.Oval(new(.002f, top + .0062f, .034f), new(.0026f, .0008f, .0085f), 0xD98F78, 10);
            // Marbling, and a darker edge where it met the grill.
            var veins = new (float x, float z, float turn, float size)[] { (-.058f, .004f, 25, 1), (-.044f, -.03f, -20, 1.2f), (-.032f, .018f, 60, .8f), (.045f, .004f, -35, 1.1f), (.032f, -.03f, 15, 1.2f), (.058f, .022f, 70, .7f), (.012f, -.045f, -10, .9f), (-.066f, -.014f, 80, .7f) };
            foreach (var (x, z, turn, size) in veins)
            {
                var q = Quaternion.Euler(0, turn, 0);
                var c = new Vector3(x, .0335f, z);
                m.Tube(0xF0C2B0, .0011f, c + q * new Vector3(-.013f * size, -.0008f, .002f), c + q * new Vector3(-.004f * size, .0002f, -.002f), c + q * new Vector3(.005f * size, .0002f, .0018f), c + q * new Vector3(.014f * size, -.0008f, -.001f));
            }
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                var q = Quaternion.Euler(0, 38, 0);
                Vector3 c = q * new Vector3(0, .0336f, i * .0235f);
                float half = .046f - Mathf.Abs(i) * .008f;
                m.Tube(0x7E1F22, .0016f, c + q * new Vector3(-half, -.0012f, 0), c + q * new Vector3(-half * .4f, .0001f, 0), c + q * new Vector3(half * .4f, .0001f, 0), c + q * new Vector3(half, -.0012f, 0));
            }
        }
    }
}
