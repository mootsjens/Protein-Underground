using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The five that get you arrested as they are: whey, a shake, milk, peptides and steroids.</summary>
    internal sealed partial class Wares
    {
        void WheyTub()
        {
            const float r = .073f;
            m.Turn(0x1E2740, default, default, 40, (0, .001f), (0, .066f), (.005f, r), (.126f, r), (.134f, .069f), (.142f, .067f));
            m.Turn(Gold, default, default, 40, (.017f, r + .0002f), (.018f, r + .0012f), (.113f, r + .0012f), (.114f, r + .0002f));
            foreach (float y in new[] { .022f, .1045f })
                m.Turn(0xE0892B, default, default, 40, (y, r + .0011f), (y + .0005f, r + .0018f), (y + .0045f, r + .0018f), (y + .005f, r + .0011f));
            // A lid with grips.
            m.Turn(0x2A3553, default, default, 40, (.138f, .067f), (.139f, .0725f), (.166f, .0725f), (.17f, .069f), (.17f, .062f), (.168f, .06f), (.168f, .0001f));
            for (int i = 0; i < 36; i++) m.Box(Quaternion.Euler(0, i * 10, 0) * new Vector3(0, .1525f, .0726f), new(.0052f, .021f, .003f), 0x3D4B70, .001f, new(0, i * 10, 0));
            m.Turn(Gold, new(0, .1681f, 0), default, 30, (0, .034f), (.0008f, .033f), (.0008f, .0001f));
            Around("WHEY", .0615f, r + .0022f, .0265f, 0x1E2740, 0, .24f);
            Around("GAINS INSIDE", .0355f, r + .0022f, .0088f, 0x1E2740, 0, .2f);
            Dumbbell(.0935f, r + .0022f, .9f, 0x1E2740);
        }

        void Dumbbell(float y, float z, float size, int colour)
        {
            m.Box(new(0, y, z), new(.03f * size, .003f * size, .0026f), colour, .0008f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(s * .0145f * size, y, z - .0006f), new(.0042f * size, .0155f * size, .0034f), colour, .0008f);
                m.Box(new(s * .0195f * size, y, z - .0014f), new(.0036f * size, .0105f * size, .0034f), colour, .0008f);
            }
        }

        void Shaker()
        {
            // Frosted, half full, with the spring ball that wakes the neighbours.
            const float r = .043f;
            m.Turn(0xE8A98B, default, default, 34, (0, .001f), (0, .034f), (.005f, .037f), (.088f, .0412f));
            m.Turn(0xF7E3D3, default, default, 34, (.088f, .0412f), (.126f, r));
            m.Turn(0xE8A98B, default, default, 34, (.0865f, .0412f), (.088f, .0418f), (.0895f, .0413f));
            for (int i = 1; i < 6; i++)
            {
                float y = .02f + i * .0165f, at = Mathf.Lerp(.0375f, r, y / .126f);
                foreach (float a in new[] { 62f, -118f }) m.Box(Quaternion.Euler(0, a, 0) * new Vector3(0, y, at), new(i % 2 == 0 ? .016f : .01f, .0014f, .0012f), 0xB8583A, .0003f, new(0, a, 0));
            }
            const int cap = 0xE0502F;
            m.Turn(cap, default, default, 34, (.121f, .0425f), (.122f, .0462f), (.142f, .0462f), (.147f, .0435f), (.15f, .036f), (.15f, .0001f));
            for (int i = 0; i < 30; i++) m.Box(Quaternion.Euler(0, i * 12, 0) * new Vector3(0, .1325f, .0461f), new(.0042f, .0155f, .0024f), 0xF07251, .001f, new(0, i * 12, 0));
            // The spout with its flip top, and a loop to carry it by.
            m.Turn(Night, new(0, .149f, .02f), default, 22, (0, .0125f), (.012f, .0118f), (.0145f, .0145f), (.02f, .0145f), (.021f, .013f), (.021f, .0001f));
            m.Box(new(0, .1665f, -.001f), new(.012f, .0055f, .03f), Night, .002f);
            m.Tube(Night, .0032f, new(0, .1495f, -.026f), new(0, .163f, -.0315f), new(0, .169f, -.021f), new(0, .1675f, -.012f));
            m.Turn(cap, default, default, 34, (.029f, .0386f), (.03f, .0394f), (.077f, .0416f), (.078f, .0408f));
            Around("SHAKE", .0545f, .0412f, .0128f, Cream, 0, .24f);
            Around("IT OFF", .0395f, .0404f, .0078f, Cream, 0, .2f);
            Dumbbell(.0708f, .0418f, .62f, Cream);
        }

        void MilkBottle()
        {
            const float r = .043f;
            m.Turn(White, default, default, 40, (0, .001f), (0, .036f), (.004f, .041f), (.01f, r), (.1f, r), (.114f, .0395f), (.131f, .029f), (.143f, .0245f), (.155f, .0235f));
            m.Turn(0xCBE6EA, default, default, 34, (.152f, .0235f), (.1535f, .0268f), (.1575f, .0268f), (.159f, .0235f));
            m.Turn(Gold, default, default, 34, (.157f, .0238f), (.1575f, .0262f), (.1665f, .0258f), (.171f, .0225f), (.172f, .0001f));
            for (int i = 0; i < 22; i++) m.Box(Quaternion.Euler(0, i * 16.36f, 0) * new Vector3(0, .1622f, .026f), new(.0026f, .009f, .0016f), 0xE0952B, .0006f, new(0, i * 16.36f, 0));
            m.Turn(Blue, default, default, 40, (.016f, r), (.017f, r + .0009f), (.092f, r + .0009f), (.093f, r));
            foreach (float y in new[] { .0205f, .086f })
                m.Turn(Gold, default, default, 40, (y, r + .0008f), (y + .0004f, r + .0014f), (y + .0026f, r + .0014f), (y + .003f, r + .0008f));
            Around("MILK", .0475f, r + .0018f, .0168f, White, 0, .25f);
            Around("REAL THING", .0305f, r + .0018f, .0062f, Gold, 0, .19f);
            // A cow, looking at you.
            float z = r + .0014f;
            m.Oval(new(0, .0712f, z), new(.0082f, .0086f, .0022f), White, 14);
            m.Oval(new(0, .0662f, z + .0012f), new(.0062f, .0038f, .0022f), 0xF2A9A0, 12);
            m.Oval(new(-.0042f, .0745f, z + .001f), new(.0034f, .0044f, .0016f), Night, 10);
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(s * .0112f, .0752f, z - .0008f), new(.0044f, .0024f, .0016f), s < 0 ? Night : White, 10, new(0, 0, -s * 18));
                m.Oval(new(s * .0034f, .0728f, z + .0024f), new(.0011f, .0014f, .0008f), s < 0 ? White : Night, 8);
                m.Oval(new(s * .0024f, .0662f, z + .0032f), new(.0009f, .0012f, .0006f), 0xB8645E, 6);
            }
        }

        void Peptides()
        {
            // A little glass vial with a crimped cap, and the ice pack it came with.
            const float r = .0265f;
            m.Turn(0xBFE0E8, default, default, 34, (0, .001f), (0, .0225f), (.003f, r), (.062f, r), (.071f, .021f), (.0755f, .0135f), (.081f, .0135f));
            m.Turn(0xF3C6DA, default, default, 34, (.0055f, r), (.0056f, r + .0003f), (.013f, r + .0003f), (.0131f, r));
            m.Turn(0xC4CCD2, default, default, 30, (.079f, .0135f), (.08f, .0172f), (.092f, .0172f), (.0935f, .016f), (.0935f, .01f));
            for (int i = 0; i < 24; i++) m.Box(Quaternion.Euler(0, i * 15, 0) * new Vector3(0, .0822f, .0172f), new(.0021f, .0038f, .0014f), 0x97A4AD, .0005f, new(0, i * 15, 0));
            m.Turn(0xC23F7E, new(0, .0932f, 0), default, 26, (0, .0125f), (.0055f, .0125f), (.0065f, .0115f), (.0065f, .0001f));
            m.Turn(White, default, default, 34, (.0165f, r), (.0172f, r + .0007f), (.0568f, r + .0007f), (.0575f, r));
            m.Turn(0xC23F7E, default, default, 34, (.0478f, r + .0006f), (.0482f, r + .0011f), (.0556f, r + .0011f), (.056f, r + .0006f));
            Around("PEP", .0375f, r + .0015f, .0125f, 0xC23F7E, 0, .24f);
            Around("TIDES", .0245f, r + .0015f, .0078f, 0xC23F7E, 0, .22f);
            Around("KEEP COLD", .0519f, r + .0018f, .0042f, White, 0, .19f);
            m.Box(new(-.0165f, .0665f, .0172f), new(.0022f, .006f, .0012f), White, .0005f, new(-35, -44, 0));
        }

        void Steroids()
        {
            // An amber pill bottle. The bull on it has had some.
            const float r = .029f;
            const int amber = 0xC9651F, label = 0xF7E9C9, bull = 0x6B2A1E;
            m.Turn(amber, default, default, 34, (0, .001f), (0, .0262f), (.0025f, r), (.07f, r), (.0755f, .0265f), (.078f, .0252f));
            m.Turn(White, default, default, 34, (.076f, .0252f), (.0768f, .0302f), (.0965f, .0302f), (.099f, .028f), (.099f, .0001f));
            for (int i = 0; i < 28; i++) m.Box(Quaternion.Euler(0, i * 12.857f, 0) * new Vector3(0, .0866f, .0302f), new(.0032f, .0165f, .0018f), 0xE3DCC8, .0007f, new(0, i * 12.857f, 0));
            m.Turn(label, default, default, 34, (.007f, r), (.0078f, r + .0007f), (.0632f, r + .0007f), (.064f, r));
            m.Turn(Red, default, default, 34, (.0092f, r + .0006f), (.0096f, r + .0011f), (.0196f, r + .0011f), (.02f, r + .0006f));
            Around("ROIDS", .0275f, r + .0015f, .0082f, bull, 0, .25f);
            Around("FOR CATTLE", .0146f, r + .0018f, .0045f, White, 0, .21f);
            float z = r + .0008f;
            m.Oval(new(0, .0478f, z), new(.0078f, .0088f, .0022f), bull, 14);
            m.Oval(new(0, .0412f, z + .001f), new(.0056f, .0038f, .0024f), 0xD9A08C, 12);
            foreach (int s in new[] { -1, 1 })
            {
                m.Tube(Cream, .0014f, new(s * .0062f, .0532f, z), new(s * .0118f, .0538f, z - .0012f), new(s * .0128f, .0595f, z - .0014f));
                m.Oval(new(s * .0032f, .0492f, z + .002f), new(.0014f, .0012f, .0009f), Cream, 8);
                m.Box(new(s * .0032f, .0512f, z + .0022f), new(.0044f, .001f, .0012f), Night, .0003f, new(0, 0, s * 24));
                m.Oval(new(s * .002f, .0412f, z + .0034f), new(.0009f, .0012f, .0006f), bull, 6);
            }
            m.Tube(Gold, .0007f, new(-.002f, .0402f, z + .0036f), new(-.0022f, .0374f, z + .0038f), new(0, .0362f, z + .0038f), new(.0022f, .0374f, z + .0038f), new(.002f, .0402f, z + .0036f));
        }
    }
}
