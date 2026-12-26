using UnityEngine;

namespace ProteinUnderground.World
{
    // What the regime would rather you did not carry.
    internal sealed partial class Wares
    {
        void ZipBag()
        {
            // A clear bag, two thirds full, with a label that fools nobody.
            var p = Bag(.066f, .15f, .034f, 0xF3EDDD, .09f);
            m.Sheet(0xDCE7E8, 26, 6, (u, v) => { var at = p.Around(u * .5f + .5f, Mathf.Lerp(.104f, .1465f, v), 1.006f); return at + Vector3.forward * .0008f; });
            m.Sheet(0xDCE7E8, 26, 6, (u, v) => { var at = p.Around(u * .5f, Mathf.Lerp(.104f, .1465f, v), 1.006f); return at + Vector3.back * .0008f; });
            // The powder has slid to one side.
            m.Sheet(0xFFFDF4, 22, 3, (u, v) => { float x = Mathf.Lerp(-.058f, .058f, u), y = .099f + .008f * Mathf.Sin(u * 5) + v * .007f; return new(x, y, p.Front(x, y) + .0011f); });
            for (int s = -1; s <= 1; s += 2) m.Box(new(0, .1475f, s * .0032f), new(.131f, .0032f, .0032f), Blue, .001f);
            m.Box(new(0, .153f, 0), new(.129f, .0085f, .0036f), 0xC9D9DC, .001f);
            m.Box(new(.054f, .1475f, 0), new(.013f, .0098f, .0105f), Red, .002f);
            m.Sheet(Cream, 14, 8, (u, v) => { float x = (u - .5f) * .096f, y = .055f + (v - .5f) * .055f - x * .055f; return new(x, y, p.Front(x, y) + .0014f); });
            Print(p, "NOT", .072f, .0135f, Red, .05f, .2f, .0026f);
            Print(p, "PROTEIN", .0535f, .0155f, Ink, .084f, .2f, .0026f);
            Print(p, "LOVE, GRAN", .0365f, .0085f, Ink, .07f, .18f, .0026f);
            m.Box(new(-.043f, .079f, p.Front(-.043f, .079f) + .0022f), new(.022f, .008f, .0008f), 0xDCCB8C, 0, new(0, -14, 38));
            m.Box(new(.043f, .0835f, p.Front(.043f, .0835f) + .0022f), new(.022f, .008f, .0008f), 0xDCCB8C, 0, new(0, 14, -38));
        }

        void Bars()
        {
            // Two in their wrappers and one with a bite out of it.
            Wrapper(new(0, .0135f, -.019f), .172f, .0135f, .0185f, Red, 0xA8352B);
            Wrapper(new(0, .0135f, .02f), .172f, .0135f, .0185f, Gold, 0xD18E28);
            m.Write("MIGHTY BAR", new(0, .0135f, .0396f), Vector3.left, Vector3.up, .0115f, Ink, .22f, 0, .115f);
            // The top one: wrapper on the left half, peeled into petals.
            const float y = .0405f;
            m.Box(new(.034f, y, .001f), new(.083f, .021f, .033f), Choc, .005f, new(0, 5, 0));
            for (int i = 0; i < 9; i++)
                m.Oval(new Vector3(.034f, y + .011f, .001f) + Quaternion.Euler(0, 5, 0) * new Vector3(-.032f + .062f * Mathf.Repeat(i * .7549f, 1), 0, -.011f + .022f * Mathf.Repeat(i * .5698f, 1)), new(.0042f, .0028f, .0036f), i % 2 == 0 ? 0xD9A05A : 0xB87F45, 8, new(0, i * 40, 0));
            for (int i = 0; i < 4; i++) m.Oval(new(.0745f, y + .004f - (i % 2) * .008f, -.013f + i * .0075f), new(.004f, .0055f, .0052f), i % 2 == 0 ? 0xE0B36A : 0xC98F4C, 9);
            var turn = Quaternion.Euler(0, 5, 0);
            m.Sheet(Red, 24, 10, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, c = Mathf.Cos(a), s = Mathf.Sin(a), end = Mathf.Clamp01((v - .1f) * 7);
                float yy = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .6f) * .0125f * Mathf.Lerp(.12f, 1, end), zz = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .6f) * .0185f;
                return new Vector3(0, y, 0) + turn * new Vector3(Mathf.Lerp(-.08f, .008f, v), yy, -zz);
            });
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60 + 20;
                var q = turn * Quaternion.Euler(a, 0, 0);
                Thin(0xEFE7DA, 0xC2412F, 3, 5, (u, v) => new Vector3(0, y, 0) + q * new Vector3(.006f + v * .017f, .0135f + v * v * .013f, (u - .5f) * .018f * (1 - v * .75f)));
            }
            m.Write("MIGHTY", new Vector3(-.036f, y, 0) + turn * new Vector3(0, 0, .0193f), turn * Vector3.left, Vector3.up, .0105f, Cream, .22f);
        }

        void PumpDust()
        {
            const int pink = 0xE0559F, deep = 0xA32C70;
            var p = Bag(.0665f, .158f, .035f, pink);
            m.Box(new(0, .152f, 0), new(.131f, .017f, .0062f), deep, .002f);
            foreach (int s in new[] { -1, 1 }) m.Oval(new(s * .0f, .152f, s * .0032f), new(.013f, .004f, .0008f), Night, 14);
            Label(p, .128f, .03f, .031f, deep);
            Print(p, "PUMP", .121f, .021f, Cream, .1f, .26f, .0012f);
            Print(p, "DUST", .032f, .0185f, Gold, .086f, .26f);
            // Lightning, because of course.
            float z = p.Front(0, .075f) + .002f;
            Vector3[] bolt = { new(.012f, .108f, z), new(-.016f, .108f, z), new(-.024f, .077f, z), new(-.007f, .077f, z), new(-.013f, .05f, z), new(.022f, .086f, z), new(.004f, .086f, z) };
            Bolt(1.32f, Night, 0); Bolt(1, Gold, .0014f);
            void Bolt(float k, int colour, float off)
            {
                Vector3 B(int i) { var c = new Vector3(-.001f, .079f, z); var at = c + (bolt[i] - c) * k; at.z = z + off; return at; }
                m.Panel(B(1), B(6), B(0), B(0), colour); m.Panel(B(2), B(6), B(1), B(1), colour);
                m.Panel(B(2), B(3), B(6), B(6), colour); m.Panel(B(3), B(4), B(5), B(5), colour); m.Panel(B(3), B(5), B(6), B(6), colour);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = (i % 2 == 0 ? 1 : -1) * (.037f + .006f * (i % 3)), y = .058f + i * .0075f;
                m.Oval(new(x, y, p.Front(x, y) + .001f), new(.0022f + .0008f * (i % 3), .0022f + .0008f * (i % 3), .001f), 0xFFD0E8, 8);
            }
        }

        void Beetroot()
        {
            const int purple = 0x8E2A55, paper = 0xE9D3B0;
            var p = Bag(.0665f, .15f, .035f, paper);
            // Paper bag, folded over and held by a tin tie.
            m.Box(new(0, .151f, .0005f), new(.13f, .021f, .0095f), 0xD6BC92, .003f);
            m.Box(new(0, .1505f, .0062f), new(.137f, .0058f, .003f), purple, .001f);
            Label(p, .1f, .029f, .029f, purple);
            Print(p, "BEETROOT", .033f, .0125f, Cream, .092f, .22f);
            Print(p, "POWDER", .0205f, .0068f, 0xF0B9CC, .05f, .19f);
            // The beetroot itself, half out of the label.
            float z = p.Front(0, .075f);
            m.Sheet(0xA8336B, 24, 16, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, t = v, r = .027f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.55f))));
                if (t < .32f) r = Mathf.Max(r * (t / .32f), .0012f + t * .006f);
                return new(Mathf.Cos(a) * r, .045f + t * .055f, z + Mathf.Sin(a) * r * .45f);
            });
            for (int i = 0; i < 3; i++) m.Tube(0xC25586, .0007f, new(-.017f + i * .003f, .075f + i * .007f, z + .0098f), new(.002f, .073f + i * .007f, z + .0128f), new(.018f - i * .003f, .075f + i * .007f, z + .0094f));
            foreach (var (lean, tall) in new[] { (-27, .036f), (4, .044f), (31, .034f) })
            {
                var q = Quaternion.Euler(0, 0, lean);
                var foot = new Vector3(0, .097f, z + .002f);
                m.Tube(0xC2437C, .0021f, foot, foot + q * new Vector3(0, tall * .7f, .002f));
                m.Oval(foot + q * new Vector3(0, tall * .78f, .002f), new(.0085f, tall * .42f, .003f), lean == 4 ? 0x5DA04B : 0x468C46, 12, new(0, 0, lean));
                m.Tube(0xC2437C, .0009f, foot + q * new Vector3(0, tall * .5f, .0052f), foot + q * new Vector3(0, tall * 1.08f, .0044f));
            }
        }

        void Cinnamon()
        {
            // A spice jar: glass, sprinkler lid, and two sticks tied on.
            const int spice = 0xA9592B, glass = 0xDCE9E6;
            m.Turn(glass, default, default, 26, (0, .001f), (0, .031f), (.005f, .035f), (.008f, .0352f));
            m.Turn(spice, default, default, 26, (.008f, .0352f), (.092f, .0352f), (.097f, .034f));
            m.Turn(glass, default, default, 26, (.097f, .0342f), (.107f, .0338f), (.115f, .029f), (.118f, .0275f));
            m.Turn(Night, default, default, 26, (.116f, .029f), (.117f, .032f), (.139f, .032f), (.143f, .0295f), (.143f, .0001f));
            for (int i = 0; i < 22; i++) m.Box(Quaternion.Euler(0, i * 360f / 22, 0) * new Vector3(0, .128f, .032f), new(.0036f, .018f, .0024f), 0x3D4652, .0008f, new(0, i * 360f / 22, 0));
            for (int i = 0; i < 7; i++) m.Oval(new(i == 0 ? 0 : Mathf.Cos(i * 1.047f) * .014f, .1433f, i == 0 ? 0 : Mathf.Sin(i * 1.047f) * .014f), new(.0032f, .0006f, .0032f), 0x11161B, 9);
            m.Turn(Cream, default, default, 26, (.028f, .0354f), (.029f, .036f), (.074f, .036f), (.075f, .0354f));
            m.Turn(Red, default, default, 26, (.0705f, .0361f), (.071f, .0364f), (.0735f, .0364f), (.074f, .0361f));
            Around("CINNAMON", .056f, .0366f, .0098f, 0x6B2F18, 0, .22f);
            Around("GOOD FOR THE HEART", .042f, .0366f, .0042f, Ink);
            foreach (int s in new[] { -1, 1 })
            {
                float x = -.0445f - (s > 0 ? .0f : .0075f), z = s * .0055f + .004f;
                m.Turn(0x8A4826, new(x, .012f, z), new(0, 0, s * 2), 12, (0, .0062f), (.105f, .0062f));
                foreach (float y in new[] { .012f, .117f })
                    for (int i = 0; i < 2; i++) m.Oval(new(x - s * (y - .012f) * .035f, y, z), new(.0060f - i * .0028f, .0006f, .0060f - i * .0028f), i == 0 ? 0xC98350 : 0x5F2E18, 12);
            }
            m.Tube(0xE9D9A8, .0016f, new(.0f, .085f, .0365f), new(-.026f, .085f, .0265f), new(-.0445f, .085f, .0165f), new(-.0605f, .085f, .003f), new(-.0445f, .085f, -.0105f), new(-.026f, .085f, -.0265f), new(0, .085f, -.0365f), new(.026f, .085f, -.0265f), new(.0365f, .085f, 0), new(.026f, .085f, .0265f), new(0, .085f, .0365f));
        }

        void OatSack()
        {
            const int jute = 0xC9A268, dark = 0xA9814A;
            Vector3 Body(float u, float t, float k)
            {
                float a = -u * Mathf.PI * 2, r = Mathf.Lerp(.052f, .064f, Mathf.Sin(Mathf.Clamp01(t * 1.25f) * Mathf.PI * .6f));
                r *= 1 + .035f * Mathf.Sin(a * 5 + t * 4) * t;
                return new(Mathf.Cos(a) * r * k, t * .108f, Mathf.Sin(a) * r * .66f * k);
            }
            m.Sheet(jute, 36, 14, (u, v) => Body(u, v < .001f ? 0 : v, v < .001f ? 0 : 1));
            // Rolled rim, and what is in it heaped on top.
            for (int roll = 0; roll < 2; roll++)
            {
                var rim = new Vector3[37];
                for (int i = 0; i < 37; i++) rim[i] = Body(i / 36f, 1, 1.02f - roll * .02f) + Vector3.up * (roll * .0095f - .003f);
                m.Tube(roll == 0 ? dark : 0xD9B57C, .0062f, rim);
            }
            m.Sheet(0xEBD29B, 26, 8, (u, v) => { var at = Body(u, 1, 1 - v); return new(at.x, .106f + .026f * Mathf.Sin(v * Mathf.PI * .5f), at.z); });
            for (int i = 0; i < 44; i++)
            {
                float a = i * 2.399f, k = Mathf.Sqrt(i / 44f) * .92f;
                m.Oval(new(Mathf.Cos(a) * k * .057f, .1075f + .026f * Mathf.Sin((1 - k) * Mathf.PI * .5f), Mathf.Sin(a) * k * .036f), new(.0058f, .0016f, .0038f), i % 3 == 0 ? 0xF7E7BE : i % 3 == 1 ? 0xDDB970 : 0xEFD79F, 8, new(i * 31 % 40 - 20, i * 50, i * 17 % 40 - 20));
            }
            // Printed on the cloth.
            float z = .0425f;
            m.Sheet(0xE6CD9A, 14, 6, (u, v) => { var at = Body(.75f + (.5f - u) * .3f, .22f + v * .5f, 1); return at + Vector3.forward * .0011f; });
            m.Write("OAT", new(0, .062f, z + .0028f), Vector3.left, Vector3.up, .0185f, 0x5B3E20, .25f);
            m.Write("FIBRE", new(0, .042f, z + .0024f), Vector3.left, Vector3.up, .0125f, 0x5B3E20, .23f);
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 4; i++) m.Oval(new(s * (.031f + .0032f * i), .042f + i * .0085f, .0405f - i * .0017f), new(.0028f, .0062f, .0016f), 0x8A6430, 9, new(0, s * 18, -s * 30));
        }

        void Pollen()
        {
            // A honey jar in a cotton cap.
            const int glass = 0xE6EFE4;
            m.Turn(glass, default, default, 28, (0, .001f), (0, .041f), (.006f, .047f), (.012f, .048f));
            m.Turn(0xF0AE2C, default, default, 28, (.012f, .0482f), (.082f, .0482f), (.086f, .0465f));
            m.Turn(glass, default, default, 28, (.086f, .0468f), (.094f, .045f), (.103f, .037f), (.108f, .036f));
            for (int i = 0; i < 90; i++)
            {
                float a = i * 2.399f, y = .014f + .068f * Mathf.Repeat(i * .7549f, 1);
                m.Oval(new(Mathf.Cos(a) * .0476f, y, Mathf.Sin(a) * .0476f), new(.0036f, .0034f, .0036f), i % 4 == 0 ? 0xFFD562 : i % 4 == 1 ? 0xE08F1F : i % 4 == 2 ? 0xFFC23C : 0xD97B25, 7);
            }
            // Cloth with a frill, string and all.
            m.Sheet(Red, 60, 12, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, t = 1 - v, wave = Mathf.Sin(a * 14);
                float r = t < .62f ? .0405f * Mathf.Sin(t / .62f * Mathf.PI * .5f) : Mathf.Lerp(.0405f, .0575f, (t - .62f) / .38f) + wave * .0032f * (t - .62f) / .38f;
                float y = t < .62f ? .124f - .006f * Mathf.Pow(t / .62f, 6) : .118f - .031f * Mathf.Pow((t - .62f) / .38f, .8f);
                return new(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            });
            m.Sheet(0xF3D9C4, 60, 3, (u, v) => { float a = u * Mathf.PI * 2, wave = Mathf.Sin(a * 14); float r = Mathf.Lerp(.04f, .0565f, 1 - v) + wave * .003f * (1 - v); return new(Mathf.Cos(a) * r, Mathf.Lerp(.0865f, .112f, v), Mathf.Sin(a) * r); });
            for (int i = 0; i < 26; i++) { float a = i * 2.399f, k = .036f * Mathf.Sqrt(i / 26f); m.Oval(new(Mathf.Cos(a) * k, .1238f - .004f * Mathf.Pow(k / .036f, 5), Mathf.Sin(a) * k), new(.0026f, .0008f, .0026f), Cream, 8); }
            m.Turn(Cream, default, default, 26, (.109f, .0405f), (.1095f, .0428f), (.1135f, .0428f), (.114f, .0405f));
            m.Tube(Cream, .0013f, new(.004f, .111f, .043f), new(.014f, .108f, .053f), new(.017f, .097f, .06f));
            m.Tube(Cream, .0013f, new(.004f, .111f, .043f), new(-.006f, .106f, .053f), new(-.007f, .094f, .06f));
            // A bee on the label.
            m.Turn(Cream, new(0, .05f, .0478f), new(90, 0, 0), 26, (0, .024f), (.0035f, .023f), (.0035f, .0001f));
            var c = new Vector3(0, .054f, .0525f);
            m.Oval(c, new(.0115f, .0078f, .0024f), Gold, 14);
            foreach (float x in new[] { -.0045f, .0015f }) m.Box(c + new Vector3(x, 0, .0018f), new(.0026f, .0138f, .0018f), Ink, .0006f);
            m.Oval(c + new Vector3(.0105f, .001f, 0), new(.0048f, .0052f, .0024f), Ink, 10);
            foreach (int s in new[] { -1, 1 }) m.Oval(c + new Vector3(-.001f + s * .004f, .0095f, 0), new(.0036f, .0062f, .0014f), 0xBFDCE4, 10, new(0, 0, -s * 26));
            m.Write("POLLEN", new(0, .0378f, .0518f), Vector3.left, Vector3.up, .0062f, Ink, .2f);
        }

        void MossJar()
        {
            // Screw jar with air holes. What glows is in Glow().
            const int glass = 0xCFE4DC;
            m.Turn(glass, default, default, 28, (0, .001f), (0, .042f), (.005f, .048f), (.014f, .0485f));
            m.Turn(0x3E3428, default, default, 28, (.014f, .0486f), (.028f, .0486f), (.031f, .046f), (.031f, .0001f));
            for (int i = 0; i < 4; i++)
            {
                // Open between the ribs, so that the light gets out.
                float a = i * 90 + 45;
                var q = Quaternion.Euler(0, a, 0);
                m.Box(q * new Vector3(0, .063f, .0478f), new(.007f, .068f, .0022f), glass, .001f, new(0, a, 0));
            }
            m.Turn(glass, default, default, 28, (.093f, .0465f), (.0935f, .0486f), (.1f, .0475f), (.108f, .041f), (.111f, .04f));
            m.Turn(glass, default, default, 28, (.111f, .038f), (.1f, .0448f), (.0935f, .0465f));
            m.Turn(0x8D979A, default, default, 28, (.109f, .0405f), (.11f, .0445f), (.126f, .0445f), (.129f, .042f), (.129f, .0001f));
            for (int i = 0; i < 26; i++) m.Box(Quaternion.Euler(0, i * 360f / 26, 0) * new Vector3(0, .118f, .0445f), new(.004f, .012f, .002f), 0xB4BDBF, .0006f, new(0, i * 360f / 26, 0));
            foreach (var (x, z) in new[] { (0f, 0f), (.018f, .008f), (-.015f, .012f), (.004f, -.02f), (-.017f, -.012f) }) m.Oval(new(x, .1292f, z), new(.0032f, .0007f, .0032f), 0x15191C, 9);
            // Tag on a string.
            m.Tube(Cream, .0013f, new(.012f, .108f, .0405f), new(.014f, .1f, .0505f), new(.012f, .092f, .0535f));
            m.Box(new(.01f, .074f, .0528f), new(.043f, .034f, .0012f), Cream, .0004f, new(-4, 0, 6));
            var up = Quaternion.Euler(-4, 0, 6) * Vector3.up; var right = Quaternion.Euler(-4, 0, 6) * Vector3.left;
            m.Write("MOSS", new Vector3(.01f, .074f, .0538f) + up * .006f, right, up, .0092f, Pine, .21f, .4f);
            m.Write("DO NOT LICK", new Vector3(.01f, .074f, .0538f) - up * .0065f, right, up, .0046f, Red, .19f, .4f, .038f);
        }

        void Creatine()
        {
            // Older than the regime. The label has gone the colour of tea, the lid does not sit straight.
            const int tub = 0x5E7F93, label = 0xD9C79B, dust = 0xC7BDA6;
            m.Turn(tub, default, default, 32, (0, .001f), (0, .056f), (.006f, .062f), (.108f, .062f), (.116f, .058f));
            m.Turn(label, default, default, 32, (.018f, .0622f), (.019f, .063f), (.092f, .063f), (.093f, .0622f));
            m.Turn(0xB8763C, default, default, 32, (.0835f, .0631f), (.084f, .0635f), (.0885f, .0635f), (.089f, .0631f));
            var lid = new Vector3(0, .115f, 0); var tilt = new Vector3(5, 0, -4);
            m.Turn(0x3E5361, lid, tilt, 32, (-.004f, .06f), (-.002f, .0665f), (.019f, .0665f), (.023f, .063f), (.023f, .0001f));
            for (int i = 0; i < 30; i++) { var q = Quaternion.Euler(tilt) * Quaternion.Euler(0, i * 12, 0); m.Box(lid + q * new Vector3(0, .008f, .0665f), new(.0055f, .017f, .0028f), 0x546D7C, .001f, q.eulerAngles); }
            var top = Quaternion.Euler(tilt);
            // Dust, with a finger drawn through it.
            m.Oval(lid + top * new Vector3(0, .0232f, 0), new(.057f, .0016f, .057f), dust, 26, tilt);
            m.Tube(0x4A606E, .0032f, lid + top * new Vector3(-.026f, .0238f, .006f), lid + top * new Vector3(-.006f, .0238f, .021f), lid + top * new Vector3(.028f, .0238f, -.018f));
            Around("CREATINE", .062f, .0638f, .0118f, 0x6A4A2C, 0, .22f, .6f);
            Around("EST. 1987", .046f, .0638f, .0062f, 0x8A6A44, 0, .19f, .5f);
            // A strongman from when that was allowed.
            foreach (int s in new[] { -1, 1 })
            {
                m.Tube(0x8A5A36, .0022f, new(0, .0725f, .0632f), new(s * .0085f, .0732f, .0628f), new(s * .0098f, .0795f, .0622f));
                m.Oval(new(s * .0118f, .0805f, .0624f), new(.0036f, .0036f, .0012f), 0x4F3522, 9);
            }
            m.Tube(0x4F3522, .0009f, new(-.012f, .0805f, .0632f), new(.012f, .0805f, .0632f));
            m.Oval(new(0, .0772f, .0634f), new(.0026f, .003f, .0012f), 0x8A5A36, 9);
            m.Oval(new(0, .0715f, .0634f), new(.0048f, .0036f, .0012f), 0x8A5A36, 10);
            // A torn corner, a stain, a cobweb between tub and lid.
            m.Blot(new Vector3(.031f, .03f, .0555f), new Vector3(-.87f, 0, .49f), Vector3.up, .021f, .022f, 0xB99A66, 3);
            m.Blot(new Vector3(-.0385f, .084f, .0506f), new Vector3(-.79f, 0, -.61f), Vector3.up, .026f, .02f, tub, 5);
            var web = new Vector3(.056f, .137f, .012f);
            for (int i = 0; i < 4; i++) m.Tube(0xF1EFE8, .0006f, web, new(.0625f - i * .0014f, .108f - i * .003f, .022f - i * .012f));
            for (int k = 1; k < 4; k++)
            {
                var arc = new Vector3[4];
                for (int i = 0; i < 4; i++) arc[i] = Vector3.Lerp(web, new(.0625f - i * .0014f, .108f - i * .003f, .022f - i * .012f), k * .27f);
                m.Tube(0xF1EFE8, .0005f, arc);
            }
            for (int i = 0; i < 12; i++) { float a = i * 2.1f, y = .012f + .09f * Mathf.Repeat(i * .7549f, 1); m.Oval(new(Mathf.Cos(a) * .0632f, y, Mathf.Sin(a) * .0632f), new(.004f, .0026f, .004f), dust, 8); }
        }

        void Syringes()
        {
            // An open case with a red cross that has been to art school.
            const int shell = 0x2F7FA8, foam = 0x2A3038;
            m.Box(new(0, .0105f, .004f), new(.172f, .021f, .07f), shell, .005f);
            m.Box(new(0, .0212f, .004f), new(.158f, .002f, .057f), foam, .0008f);
            var lean = Quaternion.Euler(-18, 0, 0);
            Vector3 L(float x, float y, float z) => new Vector3(0, .02f, -.031f) + lean * new Vector3(x, y, z);
            m.Box(L(0, .032f, 0), new(.172f, .066f, .0085f), shell, .004f, lean.eulerAngles);
            m.Box(L(0, .032f, .0044f), new(.158f, .053f, .0012f), 0xE9F2F0, .0005f, lean.eulerAngles);
            m.Box(L(.05f, .035f, .0056f), new(.009f, .028f, .0012f), Red, .0004f, lean.eulerAngles);
            m.Box(L(.05f, .035f, .0056f), new(.028f, .009f, .0012f), Red, .0004f, lean.eulerAngles);
            m.Write("VITAMINS", L(-.022f, .042f, .0056f), Vector3.left, lean * Vector3.up, .0135f, Ink, .22f, 0, .088f);
            m.Write("PROBABLY", L(-.022f, .025f, .0056f), Vector3.left, lean * Vector3.up, .008f, 0x65757E, .2f, 0, .06f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Turn(0xC9D4D3, new(s * .055f - .009f, .0205f, -.0335f), new(0, 0, -90), 10, (0, .0035f), (.018f, .0035f));
                m.Box(new(s * .05f, .0115f, .0398f), new(.016f, .011f, .003f), 0xD8B25A, .001f);
            }
            Needle(-.0085f, 0x8EE06A); Needle(.0095f, 0xF2B632); Needle(.0245f, 0xF29BB2);

            void Needle(float z, int brew)
            {
                // Along the case: plunger to the left as you look at it, cap on the needle.
                var at = new Vector3(.062f, .0268f, z); var along = new Vector3(0, 0, 90);
                m.Turn(0xE4EDEE, at, along, 14, (0, .001f), (0, .0066f), (.0022f, .0066f), (.0022f, .002f), (.026f, .002f));
                m.Turn(0xE4EDEE, at, along, 14, (.022f, .0082f), (.0245f, .0082f), (.0245f, .0052f), (.034f, .0052f));
                m.Turn(Ink, at, along, 14, (.034f, .0053f), (.038f, .0053f));
                m.Turn(brew, at, along, 14, (.038f, .0052f), (.078f, .0052f));
                m.Turn(0xE4EDEE, at, along, 14, (.078f, .0052f), (.082f, .0024f), (.086f, .0024f));
                m.Turn(0xE8863C, at, along, 12, (.085f, .0034f), (.115f, .0026f), (.118f, .0001f));
                for (int i = 0; i < 5; i++) m.Box(new(.062f - .044f - i * .007f, .032f, z), new(.0007f, .0006f, i % 2 == 0 ? .005f : .003f), Ink, 0);
            }
        }
    }
}
